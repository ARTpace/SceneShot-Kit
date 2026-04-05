// 文件名: ScreenshotUtility.cs
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public enum ImageFormat { PNG, JPG, TGA }

[System.Serializable]
public class TransparentOptions
{
    public bool enabled = false;
    public Color whiteBackground = Color.white;
    public Color blackBackground = Color.black;
    [Range(0f, 1f)]
    public float alphaThreshold = 0.005f;
    [Range(0f, 1f)]
    public float alphaSmoothStrength = 0.3f;
    public bool autoCorrectBackgroundBleed = true;
    [Range(1, 8)]
    public int antiAliasLevel = 1;

    public static TransparentOptions Default => new TransparentOptions()
    {
        enabled = false,
        whiteBackground = Color.white,
        blackBackground = Color.black,
        alphaThreshold = 0.005f,
        alphaSmoothStrength = 0.3f,
        autoCorrectBackgroundBleed = true,
        antiAliasLevel = 1
    };
}

public static class ScreenshotUtility
{
    private const string ISOLATION_LAYER_NAME = "Screenshot_IsolationLayer";

    #region 公开API - 普通截图（无透明）

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, ImageFormat format, bool isolate, GameObject objectToIsolate, bool transparentBackground, bool showSuccessDialog = true)
    {
        CaptureScreenshot(camera, width, height, savePath, format, isolate, new List<GameObject> { objectToIsolate }, transparentBackground, showSuccessDialog);
    }

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, ImageFormat format, bool isolate, GameObject objectToIsolate, bool transparentBackground, int expandTop, int expandBottom, int expandLeft, int expandRight, bool showSuccessDialog = true)
    {
        CaptureScreenshot(camera, width, height, savePath, format, isolate, new List<GameObject> { objectToIsolate }, transparentBackground, expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
    }

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, ImageFormat format, bool isolate, List<GameObject> objectsToIsolate, bool transparentBackground, bool showSuccessDialog = true)
    {
        CaptureScreenshot(camera, width, height, savePath, format, isolate, objectsToIsolate, transparentBackground, 0, 0, 0, 0, showSuccessDialog);
    }

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, ImageFormat format, bool isolate, List<GameObject> objectsToIsolate, bool transparentBackground, int expandTop, int expandBottom, int expandLeft, int expandRight, bool showSuccessDialog = true)
    {
        if (transparentBackground)
        {
            CaptureScreenshotTransparent(camera, width, height, savePath, format, TransparentOptions.Default, isolate, objectsToIsolate, expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
            return;
        }

        if (!ValidateCamera(camera, isolate, objectsToIsolate)) return;

        int totalWidth = width + expandLeft + expandRight;
        int totalHeight = height + expandTop + expandBottom;
        
        if (!ValidateTextureSize(totalWidth, totalHeight)) return;

        CheckAndCreateLayer(ISOLATION_LAYER_NAME);
        int isolationLayer = LayerMask.NameToLayer(ISOLATION_LAYER_NAME);

        var state = new CameraState(camera);
        var originalLayers = new Dictionary<GameObject, int>();

        try
        {
            if (isolate && objectsToIsolate != null && objectsToIsolate.Count > 0)
            {
                foreach (GameObject obj in objectsToIsolate)
                    if (obj != null) SetLayerRecursively(obj, isolationLayer, originalLayers);
                camera.cullingMask = 1 << isolationLayer;
            }

            AdjustCameraForExpand(camera, width, height, totalWidth, totalHeight);

            Texture2D screenshot = RenderCameraToTextureOptimized(camera, totalWidth, totalHeight, 1, CameraClearFlags.Skybox, camera.backgroundColor);

            state.Restore(camera);
            SaveTexture(screenshot, format, savePath, showSuccessDialog, totalWidth, totalHeight);
            UnityEngine.Object.DestroyImmediate(screenshot);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"截图失败: {e.Message}");
            EditorUtility.DisplayDialog("保存失败", $"截图过程中发生错误。\n错误: {e.Message}", "确定");
        }
        finally
        {
            RestoreLayers(originalLayers);
            state.Restore(camera);
            RenderTexture.active = null;
            AssetDatabase.Refresh();
        }
    }

    #endregion

    #region 公开API - 透明截图（优化版双底色算法）

    public static void CaptureScreenshotTransparent(
        Camera camera,
        int width,
        int height,
        string savePath,
        ImageFormat format,
        TransparentOptions transparent,
        bool isolate,
        GameObject objectToIsolate,
        int expandTop, int expandBottom, int expandLeft, int expandRight,
        bool showSuccessDialog = true)
    {
        CaptureScreenshotTransparent(camera, width, height, savePath, format, transparent,
            isolate, new List<GameObject> { objectToIsolate },
            expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
    }

    public static void CaptureScreenshotTransparent(
        Camera camera,
        int width,
        int height,
        string savePath,
        ImageFormat format,
        TransparentOptions transparent,
        bool isolate,
        List<GameObject> objectsToIsolate,
        int expandTop, int expandBottom, int expandLeft, int expandRight,
        bool showSuccessDialog = true)
    {
        if (!ValidateCamera(camera, isolate, objectsToIsolate)) return;

        if (format == ImageFormat.JPG)
        {
            EditorUtility.DisplayDialog("错误", "JPG 格式不支持透明通道，请使用 PNG 或 TGA。", "确定");
            return;
        }

        if (transparent == null) transparent = TransparentOptions.Default;

        int totalWidth = width + expandLeft + expandRight;
        int totalHeight = height + expandTop + expandBottom;
        
        if (!ValidateTextureSize(totalWidth, totalHeight)) return;

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        CheckAndCreateLayer(ISOLATION_LAYER_NAME);
        int isolationLayer = LayerMask.NameToLayer(ISOLATION_LAYER_NAME);

        var state = new CameraState(camera);
        var originalLayers = new Dictionary<GameObject, int>();
        Camera[] otherCameras = Camera.allCameras.Where(c => c != camera && c.enabled).ToArray();

        Texture2D defaultTex = null;
        Texture2D whiteTex = null;
        Texture2D blackTex = null;
        Texture2D result = null;

        try
        {
            foreach (var c in otherCameras) c.enabled = false;

            if (isolate && objectsToIsolate != null && objectsToIsolate.Count > 0)
            {
                foreach (GameObject obj in objectsToIsolate)
                    if (obj != null) SetLayerRecursively(obj, isolationLayer, originalLayers);
                camera.cullingMask = 1 << isolationLayer;
            }

            AdjustCameraForExpand(camera, width, height, totalWidth, totalHeight);
            float originalFov = camera.fieldOfView;
            float originalOrthoSize = camera.orthographicSize;

            defaultTex = RenderCameraToTextureOptimized(camera, totalWidth, totalHeight,
                transparent.antiAliasLevel, CameraClearFlags.SolidColor, new Color(0, 0, 0, 0));

            camera.fieldOfView = originalFov;
            camera.orthographicSize = originalOrthoSize;

            whiteTex = RenderCameraToTextureOptimized(camera, totalWidth, totalHeight,
                transparent.antiAliasLevel, CameraClearFlags.SolidColor, transparent.whiteBackground);

            camera.fieldOfView = originalFov;
            camera.orthographicSize = originalOrthoSize;

            blackTex = RenderCameraToTextureOptimized(camera, totalWidth, totalHeight,
                transparent.antiAliasLevel, CameraClearFlags.SolidColor, transparent.blackBackground);

            result = ComputeAlphaOptimized(defaultTex, whiteTex, blackTex, transparent);

            DestroyTex(defaultTex);
            DestroyTex(whiteTex);
            DestroyTex(blackTex);

            SaveTexture(result, format, savePath, showSuccessDialog, totalWidth, totalHeight);

            stopwatch.Stop();
            Debug.Log($"[透明截图] 完成! 耗时: {stopwatch.ElapsedMilliseconds}ms, 尺寸: {totalWidth}x{totalHeight}, 已保存至: {savePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[透明截图] 失败: {e.Message}\n{e.StackTrace}");
            EditorUtility.DisplayDialog("错误", $"截图失败:\n{e.Message}", "确定");
        }
        finally
        {
            DestroyTex(defaultTex);
            DestroyTex(whiteTex);
            DestroyTex(blackTex);
            DestroyTex(result);

            foreach (var c in otherCameras) c.enabled = true;
            RestoreLayers(originalLayers);
            state.Restore(camera);
            RenderTexture.active = null;
            AssetDatabase.Refresh();
        }
    }

    #endregion

    #region 优化核心 - 渲染和像素处理

    private static Texture2D RenderCameraToTextureOptimized(
        Camera cam, int width, int height, int antiAlias,
        CameraClearFlags clearFlags, Color bgColor)
    {
        RenderTextureFormat rtFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32)
            ? RenderTextureFormat.ARGB32 : RenderTextureFormat.Default;

        RenderTexture rt = new RenderTexture(width, height, 24, rtFormat);
        rt.antiAliasing = antiAlias;
        rt.Create();

        RenderTexture prevTarget = cam.targetTexture;
        CameraClearFlags prevClear = cam.clearFlags;
        Color prevBg = cam.backgroundColor;

        cam.targetTexture = rt;
        cam.clearFlags = clearFlags;
        cam.backgroundColor = bgColor;
        cam.Render();

        RenderTexture.active = rt;

        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply(false, false);

        cam.targetTexture = prevTarget;
        cam.clearFlags = prevClear;
        cam.backgroundColor = prevBg;
        RenderTexture.active = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);

        return tex;
    }

    private static Texture2D ComputeAlphaOptimized(
        Texture2D defaultTex, Texture2D whiteTex, Texture2D blackTex,
        TransparentOptions opt)
    {
        int width = defaultTex.width;
        int height = defaultTex.height;
        int pixelCount = width * height;

        Color32[] defaultPixels = defaultTex.GetPixels32();
        Color32[] whitePixels = whiteTex.GetPixels32();
        Color32[] blackPixels = blackTex.GetPixels32();
        Color32[] resultPixels = new Color32[pixelCount];

        float threshold = opt.alphaThreshold;
        float smoothStrength = opt.alphaSmoothStrength;
        bool autoCorrect = opt.autoCorrectBackgroundBleed;

        float whiteBgR = opt.whiteBackground.r;
        float whiteBgG = opt.whiteBackground.g;
        float whiteBgB = opt.whiteBackground.b;
        float blackBgR = opt.blackBackground.r;
        float blackBgG = opt.blackBackground.g;
        float blackBgB = opt.blackBackground.b;

        float threshold255 = threshold * 255f;
        float smoothRange = threshold255 * 10f;

        System.Threading.Tasks.Parallel.For(0, height, y =>
        {
            int rowStart = y * width;
            for (int x = 0; x < width; x++)
            {
                int idx = rowStart + x;

                Color32 def = defaultPixels[idx];
                Color32 wPix = whitePixels[idx];
                Color32 bPix = blackPixels[idx];

                float alphaR = 255f - (wPix.r - bPix.r);
                float alphaG = 255f - (wPix.g - bPix.g);
                float alphaB = 255f - (wPix.b - bPix.b);

                float alpha = Mathf.Min(alphaR, Mathf.Min(alphaG, alphaB));
                alpha = Mathf.Clamp(alpha, 0f, 255f);

                if (alpha < threshold255)
                {
                    resultPixels[idx] = new Color32(def.r, def.g, def.b, 0);
                    continue;
                }

                if (smoothStrength > 0f && alpha < smoothRange)
                {
                    float blend = Mathf.InverseLerp(threshold255, smoothRange, alpha);
                    alpha = Mathf.Lerp(0f, alpha, blend * (1f - smoothStrength) + (1f - smoothStrength) * 0.5f);
                }

                byte finalAlpha = (byte)Mathf.Clamp(alpha, 0, 255);

                if (autoCorrect && alpha > 0.5f && alpha < 254.5f)
                {
                    float t = alpha / 255f;
                    float invT = 1f - t;

                    float correctedR = (def.r * t + (whiteBgR + blackBgR) * 0.5f * invT);
                    float correctedG = (def.g * t + (whiteBgG + blackBgG) * 0.5f * invT);
                    float correctedB = (def.b * t + (whiteBgB + blackBgB) * 0.5f * invT);

                    resultPixels[idx] = new Color32(
                        (byte)Mathf.Clamp(correctedR, 0, 255),
                        (byte)Mathf.Clamp(correctedG, 0, 255),
                        (byte)Mathf.Clamp(correctedB, 0, 255),
                        finalAlpha
                    );
                }
                else
                {
                    resultPixels[idx] = new Color32(def.r, def.g, def.b, finalAlpha);
                }
            }
        });

        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        result.SetPixels32(resultPixels);
        result.Apply(false, false);
        return result;
    }

    #endregion

    #region 辅助类和方法

    private class CameraState
    {
        public int cullingMask;
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
        public RenderTexture targetTexture;
        public float orthographicSize;
        public float fieldOfView;

        public CameraState(Camera cam)
        {
            cullingMask = cam.cullingMask;
            clearFlags = cam.clearFlags;
            backgroundColor = cam.backgroundColor;
            targetTexture = cam.targetTexture;
            orthographicSize = cam.orthographicSize;
            fieldOfView = cam.fieldOfView;
        }

        public void Restore(Camera cam)
        {
            cam.cullingMask = cullingMask;
            cam.clearFlags = clearFlags;
            cam.backgroundColor = backgroundColor;
            cam.targetTexture = targetTexture;
            cam.orthographicSize = orthographicSize;
            cam.fieldOfView = fieldOfView;
        }
    }

    private static bool ValidateCamera(Camera camera, bool isolate, List<GameObject> objectsToIsolate)
    {
        if (camera == null)
        {
            EditorUtility.DisplayDialog("错误", "必须指定一个相机来进行截图。", "确定");
            return false;
        }
        if (isolate && (objectsToIsolate == null || objectsToIsolate.Count == 0 || objectsToIsolate.Contains(null)))
        {
            EditorUtility.DisplayDialog("错误", "开启了「对象聚焦」功能，但未指定要聚焦的对象。", "确定");
            return false;
        }
        return true;
    }

    private static bool ValidateTextureSize(int width, int height)
    {
        int maxSize = SystemInfo.maxTextureSize;
        if (width > maxSize || height > maxSize)
        {
            EditorUtility.DisplayDialog("分辨率过大", 
                $"请求的截图分辨率 ({width}x{height}) 超过了GPU支持的最大纹理尺寸 ({maxSize}x{maxSize})。\n\n" +
                $"请降低分辨率倍率或减小外扩像素值。", 
                "确定");
            return false;
        }
        return true;
    }

    private static void AdjustCameraForExpand(Camera camera, int baseWidth, int baseHeight, int totalWidth, int totalHeight)
    {
        if (camera.orthographic)
        {
            float scaleY = totalHeight / (float)baseHeight;
            camera.orthographicSize *= scaleY;
        }
        else
        {
            float scaleY = totalHeight / (float)baseHeight;
            camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2f) * scaleY) * Mathf.Rad2Deg;
        }
    }

    private static void SaveTexture(Texture2D tex, ImageFormat format, string savePath, bool showDialog, int width, int height)
    {
        Texture2D finalTex = tex;
        bool needsDestroy = false;
        
        try
        {
            bool enableWatermark = EditorPrefs.GetBool("Screenshot_EnableWatermark", false);
            bool enableComposer = EditorPrefs.GetBool("Screenshot_EnableComposer", false);
            
            if (enableWatermark || enableComposer)
            {
                finalTex = ApplyPostProcessing(tex, enableWatermark, enableComposer);
                needsDestroy = true;
            }
            
            byte[] bytes;
            switch (format)
            {
                case ImageFormat.JPG: bytes = finalTex.EncodeToJPG(95); break;
                case ImageFormat.TGA: bytes = finalTex.EncodeToTGA(); break;
                default: bytes = finalTex.EncodeToPNG(); break;
            }
            File.WriteAllBytes(savePath, bytes);
            Debug.Log($"截图成功! 格式: {format}, 分辨率: {width}x{height}, 已保存至: {savePath}");
            if (showDialog) ShowScreenshotSuccessDialog(savePath, width, height);
        }
        finally
        {
            if (needsDestroy && finalTex != null && finalTex != tex)
            {
                UnityEngine.Object.DestroyImmediate(finalTex);
            }
        }
    }

    private static Texture2D ApplyPostProcessing(Texture2D sourceTex, bool applyWatermark, bool applyComposer)
    {
        Texture2D result = sourceTex;
        bool intermediateNeedsDestroy = false;
        
        try
        {
            if (applyWatermark)
            {
                result = ApplyWatermark(result);
                intermediateNeedsDestroy = true;
            }
            
            if (applyComposer)
            {
                Texture2D composed = ApplyComposer(result);
                if (intermediateNeedsDestroy && result != sourceTex)
                {
                    UnityEngine.Object.DestroyImmediate(result);
                }
                result = composed;
            }
        }
        catch
        {
            if (intermediateNeedsDestroy && result != sourceTex)
            {
                UnityEngine.Object.DestroyImmediate(result);
            }
            throw;
        }
        
        return result;
    }

    private static Texture2D ApplyWatermark(Texture2D sourceTex)
    {
        string watermarkPath = EditorPrefs.GetString("Screenshot_WatermarkTexturePath", "");
        if (string.IsNullOrEmpty(watermarkPath) || !File.Exists(watermarkPath))
            return sourceTex;
        
        byte[] watermarkBytes = File.ReadAllBytes(watermarkPath);
        Texture2D watermarkTex = new Texture2D(2, 2);
        watermarkTex.LoadImage(watermarkBytes);
        
        int position = EditorPrefs.GetInt("Screenshot_WatermarkPosition", 3);
        float scale = EditorPrefs.GetFloat("Screenshot_WatermarkScale", 0.15f);
        float opacity = EditorPrefs.GetFloat("Screenshot_WatermarkOpacity", 0.8f);
        int margin = EditorPrefs.GetInt("Screenshot_WatermarkMargin", 20);
        
        int watermarkWidth = Mathf.RoundToInt(sourceTex.width * scale);
        int watermarkHeight = Mathf.RoundToInt(watermarkTex.height * ((float)watermarkWidth / watermarkTex.width));
        
        Texture2D scaledWatermark = ScaleTexture(watermarkTex, watermarkWidth, watermarkHeight);
        UnityEngine.Object.DestroyImmediate(watermarkTex);
        
        Color[] sourcePixels = sourceTex.GetPixels();
        Color[] watermarkPixels = scaledWatermark.GetPixels();
        
        int startX = 0, startY = 0;
        switch (position)
        {
            case 0: startX = margin; startY = sourceTex.height - watermarkHeight - margin; break;
            case 1: startX = sourceTex.width - watermarkWidth - margin; startY = sourceTex.height - watermarkHeight - margin; break;
            case 2: startX = margin; startY = margin; break;
            case 3: startX = sourceTex.width - watermarkWidth - margin; startY = margin; break;
            case 4: startX = (sourceTex.width - watermarkWidth) / 2; startY = (sourceTex.height - watermarkHeight) / 2; break;
        }
        
        for (int y = 0; y < watermarkHeight; y++)
        {
            for (int x = 0; x < watermarkWidth; x++)
            {
                int sourceIndex = (startY + y) * sourceTex.width + (startX + x);
                if (sourceIndex >= 0 && sourceIndex < sourcePixels.Length)
                {
                    Color watermarkColor = watermarkPixels[y * watermarkWidth + x];
                    float alpha = watermarkColor.a * opacity;
                    sourcePixels[sourceIndex] = Color.Lerp(sourcePixels[sourceIndex], watermarkColor, alpha);
                }
            }
        }
        
        Texture2D result = new Texture2D(sourceTex.width, sourceTex.height);
        result.SetPixels(sourcePixels);
        result.Apply();
        
        UnityEngine.Object.DestroyImmediate(scaledWatermark);
        return result;
    }

    private static Texture2D ApplyComposer(Texture2D sourceTex)
    {
        string framePath = EditorPrefs.GetString("Screenshot_DeviceFrameTexturePath", "");
        if (string.IsNullOrEmpty(framePath) || !File.Exists(framePath))
            return sourceTex;
        
        byte[] frameBytes = File.ReadAllBytes(framePath);
        Texture2D frameTex = new Texture2D(2, 2);
        frameTex.LoadImage(frameBytes);
        
        float screenX = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaX", 0.1f);
        float screenY = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaY", 0.1f);
        float screenWidth = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaWidth", 0.8f);
        float screenHeight = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaHeight", 0.8f);
        
        int destX = Mathf.RoundToInt(screenX * frameTex.width);
        int destY = Mathf.RoundToInt(screenY * frameTex.height);
        int destWidth = Mathf.RoundToInt(screenWidth * frameTex.width);
        int destHeight = Mathf.RoundToInt(screenHeight * frameTex.height);
        
        Texture2D scaledScreenshot = ScaleTexture(sourceTex, destWidth, destHeight);
        
        Color[] framePixels = frameTex.GetPixels();
        Color[] screenshotPixels = scaledScreenshot.GetPixels();
        
        for (int y = 0; y < destHeight; y++)
        {
            for (int x = 0; x < destWidth; x++)
            {
                int frameIndex = (destY + y) * frameTex.width + (destX + x);
                int screenshotIndex = y * destWidth + x;
                
                if (frameIndex >= 0 && frameIndex < framePixels.Length && screenshotIndex < screenshotPixels.Length)
                {
                    Color screenshotColor = screenshotPixels[screenshotIndex];
                    framePixels[frameIndex] = screenshotColor;
                }
            }
        }
        
        Texture2D result = new Texture2D(frameTex.width, frameTex.height);
        result.SetPixels(framePixels);
        result.Apply();
        
        UnityEngine.Object.DestroyImmediate(frameTex);
        UnityEngine.Object.DestroyImmediate(scaledScreenshot);
        return result;
    }

    private static Texture2D ScaleTexture(Texture2D source, int targetWidth, int targetHeight)
    {
        Texture2D result = new Texture2D(targetWidth, targetHeight, TextureFormat.RGBA32, false);
        
        for (int y = 0; y < targetHeight; y++)
        {
            float v = (float)y / targetHeight;
            for (int x = 0; x < targetWidth; x++)
            {
                float u = (float)x / targetWidth;
                Color pixel = source.GetPixelBilinear(u, v);
                result.SetPixel(x, y, pixel);
            }
        }
        result.Apply();
        return result;
    }

    private static void SetLayerRecursively(GameObject obj, int newLayer, Dictionary<GameObject, int> originalLayers)
    {
        if (obj == null || originalLayers.ContainsKey(obj)) return;
        originalLayers[obj] = obj.layer;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, newLayer, originalLayers);
    }

    private static void RestoreLayers(Dictionary<GameObject, int> originalLayers)
    {
        foreach (var pair in originalLayers)
            if (pair.Key != null) pair.Key.layer = pair.Value;
    }

    private static void CheckAndCreateLayer(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);
        if (layer == -1)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < 32; i++)
            {
                SerializedProperty layerProp = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layerProp.stringValue))
                {
                    layerProp.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    break;
                }
            }
        }
    }

    private static void DestroyTex(Texture2D tex)
    {
        if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ShowScreenshotSuccessDialog(string savePath, int width, int height)
    {
        string folderPath = Path.GetDirectoryName(savePath);
        string fileName = Path.GetFileName(savePath);
        int multiplier = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", 1);
        
        string message = $"📸 截图成功!\n\n" +
                         $"📁 文件: {fileName}\n" +
                         $"📐 分辨率: {width} x {height}\n" +
                         $"🔍 倍率: {multiplier}x\n" +
                         $"📂 路径: {folderPath}\n\n" +
                         $"点击「打开路径」查看文件";
        
        bool result = EditorUtility.DisplayDialog("✅ 截图成功", message, "打开路径", "好的");
        if (result)
        {
            try
            {
                if (Directory.Exists(folderPath))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
                    {
                        FileName = folderPath,
                        UseShellExecute = true
                    });
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"打开文件夹失败: {e.Message}");
            }
        }
    }

    #endregion
}
