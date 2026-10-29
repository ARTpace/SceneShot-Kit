// 文件名: ScreenshotUtility.cs
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SceneShotKit
{
public enum SceneShotImageFormat { PNG, JPG, TGA, EXR }

public enum WatermarkPosition { TopLeft, TopRight, BottomLeft, BottomRight, Center }

public enum PanoramaFormat { Cubemap, Equirectangular }

public enum IsolateMode { Include, Exclude }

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

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, SceneShotImageFormat format, bool isolate, GameObject objectToIsolate, bool transparentBackground, bool showSuccessDialog = true)
    {
        CaptureScreenshot(camera, width, height, savePath, format, isolate, new List<GameObject> { objectToIsolate }, transparentBackground, showSuccessDialog);
    }

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, SceneShotImageFormat format, bool isolate, GameObject objectToIsolate, bool transparentBackground, int expandTop, int expandBottom, int expandLeft, int expandRight, bool showSuccessDialog = true)
    {
        CaptureScreenshot(camera, width, height, savePath, format, isolate, new List<GameObject> { objectToIsolate }, transparentBackground, expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
    }

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, SceneShotImageFormat format, bool isolate, List<GameObject> objectsToIsolate, bool transparentBackground, bool showSuccessDialog = true)
    {
        CaptureScreenshot(camera, width, height, savePath, format, isolate, objectsToIsolate, transparentBackground, 0, 0, 0, 0, showSuccessDialog);
    }

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, SceneShotImageFormat format, bool isolate, List<GameObject> objectsToIsolate, bool transparentBackground, int expandTop, int expandBottom, int expandLeft, int expandRight, bool showSuccessDialog = true)
    {
        CaptureScreenshot(camera, width, height, savePath, format, isolate, objectsToIsolate, IsolateMode.Include, transparentBackground, expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
    }

    public static void CaptureScreenshot(Camera camera, int width, int height, string savePath, SceneShotImageFormat format, bool isolate, List<GameObject> objectsToIsolate, IsolateMode isolateMode, bool transparentBackground, int expandTop, int expandBottom, int expandLeft, int expandRight, bool showSuccessDialog = true)
    {
        if (transparentBackground)
        {
            CaptureScreenshotTransparent(camera, width, height, savePath, format, TransparentOptions.Default, isolate, objectsToIsolate, isolateMode, expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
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
        int originalCullingMask = camera.cullingMask;

        try
        {
            if (isolate && objectsToIsolate != null && objectsToIsolate.Count > 0)
            {
                if (isolateMode == IsolateMode.Include)
                {
                    foreach (GameObject obj in objectsToIsolate)
                        if (obj != null) SetLayerRecursively(obj, isolationLayer, originalLayers);
                    camera.cullingMask = 1 << isolationLayer;
                }
                else
                {
                    foreach (GameObject obj in objectsToIsolate)
                        if (obj != null) SetLayerRecursively(obj, isolationLayer, originalLayers);
                    camera.cullingMask = originalCullingMask & ~(1 << isolationLayer);
                }
            }

            if (isolate && isolateMode == IsolateMode.Include)
                FrameObjects(camera, objectsToIsolate, width, height);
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
            camera.cullingMask = originalCullingMask;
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
        SceneShotImageFormat format,
        TransparentOptions transparent,
        bool isolate,
        GameObject objectToIsolate,
        int expandTop, int expandBottom, int expandLeft, int expandRight,
        bool showSuccessDialog = true)
    {
        CaptureScreenshotTransparent(camera, width, height, savePath, format, transparent,
            isolate, new List<GameObject> { objectToIsolate }, IsolateMode.Include,
            expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
    }

    public static void CaptureScreenshotTransparent(
        Camera camera,
        int width,
        int height,
        string savePath,
        SceneShotImageFormat format,
        TransparentOptions transparent,
        bool isolate,
        List<GameObject> objectsToIsolate,
        int expandTop, int expandBottom, int expandLeft, int expandRight,
        bool showSuccessDialog = true)
    {
        CaptureScreenshotTransparent(camera, width, height, savePath, format, transparent,
            isolate, objectsToIsolate, IsolateMode.Include,
            expandTop, expandBottom, expandLeft, expandRight, showSuccessDialog);
    }

    public static void CaptureScreenshotTransparent(
        Camera camera,
        int width,
        int height,
        string savePath,
        SceneShotImageFormat format,
        TransparentOptions transparent,
        bool isolate,
        List<GameObject> objectsToIsolate,
        IsolateMode isolateMode,
        int expandTop, int expandBottom, int expandLeft, int expandRight,
        bool showSuccessDialog = true)
    {
        if (!ValidateCamera(camera, isolate, objectsToIsolate)) return;

        if (format == SceneShotImageFormat.JPG)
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
        int originalCullingMask = camera.cullingMask;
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
                
                if (isolateMode == IsolateMode.Include)
                {
                    camera.cullingMask = 1 << isolationLayer;
                }
                else
                {
                    camera.cullingMask = originalCullingMask & ~(1 << isolationLayer);
                }
            }

            if (isolate && isolateMode == IsolateMode.Include)
                FrameObjects(camera, objectsToIsolate, width, height);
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

            if (isolate && isolateMode == IsolateMode.Include &&
                FrameVisiblePixels(camera, result, width, height, expandLeft, expandBottom))
            {
                // 根据真实轮廓重新渲染，避免直接放大低分辨率像素而损失图标细节。
                DestroyTex(defaultTex);
                DestroyTex(whiteTex);
                DestroyTex(blackTex);
                DestroyTex(result);
                defaultTex = RenderCameraToTextureOptimized(camera, totalWidth, totalHeight,
                    transparent.antiAliasLevel, CameraClearFlags.SolidColor, new Color(0, 0, 0, 0));
                whiteTex = RenderCameraToTextureOptimized(camera, totalWidth, totalHeight,
                    transparent.antiAliasLevel, CameraClearFlags.SolidColor, transparent.whiteBackground);
                blackTex = RenderCameraToTextureOptimized(camera, totalWidth, totalHeight,
                    transparent.antiAliasLevel, CameraClearFlags.SolidColor, transparent.blackBackground);
                result = ComputeAlphaOptimized(defaultTex, whiteTex, blackTex, transparent);
            }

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
            camera.cullingMask = originalCullingMask;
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
        public Vector3 position;
        public float farClipPlane;
        public Rect rect;
        public float aspect;
        public bool usePhysicalProperties;
        public Vector2 lensShift;
        public Matrix4x4 projectionMatrix;

        public CameraState(Camera cam)
        {
            cullingMask = cam.cullingMask;
            clearFlags = cam.clearFlags;
            backgroundColor = cam.backgroundColor;
            targetTexture = cam.targetTexture;
            orthographicSize = cam.orthographicSize;
            fieldOfView = cam.fieldOfView;
            position = cam.transform.position;
            farClipPlane = cam.farClipPlane;
            rect = cam.rect;
            aspect = cam.aspect;
            usePhysicalProperties = cam.usePhysicalProperties;
            lensShift = cam.lensShift;
            projectionMatrix = cam.projectionMatrix;
        }

        public void Restore(Camera cam)
        {
            cam.cullingMask = cullingMask;
            cam.clearFlags = clearFlags;
            cam.backgroundColor = backgroundColor;
            cam.targetTexture = targetTexture;
            cam.usePhysicalProperties = usePhysicalProperties;
            cam.lensShift = lensShift;
            cam.orthographicSize = orthographicSize;
            cam.fieldOfView = fieldOfView;
            cam.transform.position = position;
            cam.farClipPlane = farClipPlane;
            cam.rect = rect;
            // 保留自动宽高比/投影；只有原值不同于自动值时才恢复手动覆盖。
            cam.ResetAspect();
            if (!Mathf.Approximately(cam.aspect, aspect)) cam.aspect = aspect;
            cam.ResetProjectionMatrix();
            if (cam.projectionMatrix != projectionMatrix) cam.projectionMatrix = projectionMatrix;
        }
    }

    // 在相机朝向下拟合可见 Renderer，避免物件轴心偏移和截图宽高比导致取景错误。
    private static void FrameObjects(Camera camera, List<GameObject> objects, int width, int height)
    {
        var corners = new List<Vector3>();
        Quaternion inverseRotation = Quaternion.Inverse(camera.transform.rotation);
        Vector3 origin = camera.transform.position;
        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;
        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;
            foreach (Renderer renderer in obj.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                Bounds bounds = GetScreenshotBounds(renderer);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                        (i & 1) == 0 ? -1f : 1f,
                        (i & 2) == 0 ? -1f : 1f,
                        (i & 4) == 0 ? -1f : 1f));
                    Vector3 point = inverseRotation * (corner - origin);
                    corners.Add(point);
                    min = Vector3.Min(min, point);
                    max = Vector3.Max(max, point);
                }
            }
        }
        if (corners.Count == 0)
        {
            Debug.LogWarning("[对象聚焦] 没有可见 Renderer，保留原相机取景。");
            return;
        }

        const float padding = 1.1f;
        float aspect = width / (float)height;
        // 取景公式使用居中的标准投影，渲染必须使用同一画幅，不能沿用源相机的偏移投影。
        float fieldOfView = camera.fieldOfView;
        camera.usePhysicalProperties = false;
        camera.lensShift = Vector2.zero;
        camera.fieldOfView = fieldOfView;
        camera.rect = new Rect(0f, 0f, 1f, 1f);
        camera.aspect = aspect;
        camera.ResetProjectionMatrix();
        Vector3 center = (min + max) * 0.5f;
        Vector3 extents = (max - min) * 0.5f;
        float distance = extents.z + camera.nearClipPlane + 0.01f;
        if (camera.orthographic)
        {
            camera.orthographicSize = Mathf.Max(0.01f, Mathf.Max(extents.y, extents.x / aspect) * padding);
        }
        else
        {
            float tanVertical = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            float tanHorizontal = tanVertical * aspect;
            foreach (Vector3 corner in corners)
            {
                Vector3 point = corner - center;
                distance = Mathf.Max(distance, Mathf.Max(
                    Mathf.Abs(point.x) * padding / tanHorizontal,
                    Mathf.Abs(point.y) * padding / tanVertical) - point.z);
            }
        }
        camera.transform.position = origin + camera.transform.rotation * (center - Vector3.forward * distance);
        camera.farClipPlane = Mathf.Max(camera.farClipPlane, distance + extents.z + 0.01f);
    }

    private static bool FrameVisiblePixels(Camera camera, Texture2D image,
        int baseWidth, int baseHeight, int expandLeft, int expandBottom)
    {
        Color32[] pixels = image.GetPixels32();
        int minX = image.width, minY = image.height, maxX = -1, maxY = -1;
        for (int y = 0; y < image.height; y++)
        {
            for (int x = 0; x < image.width; x++)
            {
                if (pixels[y * image.width + x].a == 0) continue;
                minX = Mathf.Min(minX, x);
                minY = Mathf.Min(minY, y);
                maxX = Mathf.Max(maxX, x);
                maxY = Mathf.Max(maxY, y);
            }
        }
        if (maxX < minX || maxY < minY) return false;

        // 对投影输出的齐次坐标缩放和移动画幅，不改变深度或物件外观。
        const float padding = 1.1f;
        float scale = Mathf.Min(baseWidth / ((maxX - minX + 1) * padding),
            baseHeight / ((maxY - minY + 1) * padding));
        float centerX = (minX + maxX + 1f) / image.width - 1f;
        float centerY = (minY + maxY + 1f) / image.height - 1f;
        float targetX = (2f * expandLeft + baseWidth) / image.width - 1f;
        float targetY = (2f * expandBottom + baseHeight) / image.height - 1f;
        Matrix4x4 framing = Matrix4x4.identity;
        framing.m00 = scale;
        framing.m11 = scale;
        framing.m03 = targetX - scale * centerX;
        framing.m13 = targetY - scale * centerY;
        camera.projectionMatrix = framing * camera.projectionMatrix;
        return true;
    }

    private static Bounds GetScreenshotBounds(Renderer renderer)
    {
        Bounds original = renderer.bounds;
        Bounds bounds = original;
        // 场景 Shader 按 saturate(positionOS.y / _VATiltMaxHeight) 施加世界空间偏移。
        // GPU 变形不更新 Renderer.bounds，合并位移两端才能同时覆盖画幅和裁剪深度。
        foreach (Material material in renderer.sharedMaterials)
        {
            if (material == null || material.IsKeywordEnabled("_VERTEX_ANIMATION_OFF") ||
                !material.HasProperty("_VATiltEnable") || material.GetFloat("_VATiltEnable") <= 0.5f ||
                !material.HasProperty("_VATiltTranslate")) continue;

            Vector3 offset = material.GetVector("_VATiltTranslate");
            bounds.Encapsulate(original.min + offset);
            bounds.Encapsulate(original.max + offset);
        }
        return bounds;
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
        camera.aspect = totalWidth / (float)totalHeight;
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

    private static void SaveTexture(Texture2D tex, SceneShotImageFormat format, string savePath, bool showDialog, int width, int height)
    {
        Texture2D finalTex = tex;
        bool needsDestroy = false;
        
        try
        {
            bool enableWatermark = EditorPrefs.GetBool("Screenshot_EnableWatermark", false);
            bool enableComposer = EditorPrefs.GetBool("Screenshot_EnableComposer", false);
            bool enableGuideLines = EditorPrefs.GetBool("SceneShotKit_GuideLine_IncludeInScreenshot", false);
            
            if (enableWatermark || enableComposer || enableGuideLines)
            {
                finalTex = ApplyPostProcessing(tex, enableWatermark, enableComposer, enableGuideLines);
                needsDestroy = true;
            }
            
            byte[] bytes;
            switch (format)
            {
                case SceneShotImageFormat.JPG: bytes = finalTex.EncodeToJPG(95); break;
                case SceneShotImageFormat.TGA: bytes = finalTex.EncodeToTGA(); break;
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

    private static Texture2D ApplyPostProcessing(Texture2D sourceTex, bool applyWatermark, bool applyComposer, bool applyGuideLines)
    {
        Texture2D result = sourceTex;
        bool intermediateNeedsDestroy = false;
        
        try
        {
            if (applyGuideLines)
            {
                result = ApplyGuideLines(result);
                intermediateNeedsDestroy = true;
            }
            
            if (applyWatermark)
            {
                Texture2D watermarked = ApplyWatermark(result);
                if (intermediateNeedsDestroy && result != sourceTex)
                {
                    UnityEngine.Object.DestroyImmediate(result);
                }
                result = watermarked;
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

    /// <summary>
    /// 在截图上应用辅助线
    /// </summary>
    private static Texture2D ApplyGuideLines(Texture2D sourceTex)
    {
        // 创建可写的纹理副本
        Texture2D result = new Texture2D(sourceTex.width, sourceTex.height, TextureFormat.RGBA32, false);
        result.SetPixels(sourceTex.GetPixels());
        
        // 加载辅助线设置
        SceneShotKit.GuideLineSettings settings = new SceneShotKit.GuideLineSettings();
        settings.LoadFromEditorPrefs("SceneShotKit_GuideLine");
        
        // 绘制辅助线
        SceneShotKit.GuideLineRenderer.DrawOnTexture(result, settings);
        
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

    private static Texture2D ApplyWatermark(Texture2D sourceTex, Texture2D watermarkTexture, WatermarkPosition position, float scale, float opacity, int margin)
    {
        if (watermarkTexture == null || sourceTex == null)
            return sourceTex;
        
        int watermarkWidth = Mathf.RoundToInt(sourceTex.width * scale);
        int watermarkHeight = Mathf.RoundToInt(watermarkTexture.height * ((float)watermarkWidth / watermarkTexture.width));
        
        Texture2D scaledWatermark = ScaleTexture(watermarkTexture, watermarkWidth, watermarkHeight);
        
        Color[] sourcePixels = sourceTex.GetPixels();
        Color[] watermarkPixels = scaledWatermark.GetPixels();
        
        int startX = 0, startY = 0;
        switch (position)
        {
            case WatermarkPosition.TopLeft: startX = margin; startY = sourceTex.height - watermarkHeight - margin; break;
            case WatermarkPosition.TopRight: startX = sourceTex.width - watermarkWidth - margin; startY = sourceTex.height - watermarkHeight - margin; break;
            case WatermarkPosition.BottomLeft: startX = margin; startY = margin; break;
            case WatermarkPosition.BottomRight: startX = sourceTex.width - watermarkWidth - margin; startY = margin; break;
            case WatermarkPosition.Center: startX = (sourceTex.width - watermarkWidth) / 2; startY = (sourceTex.height - watermarkHeight) / 2; break;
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
        
        Texture2D result = new Texture2D(sourceTex.width, sourceTex.height, TextureFormat.RGBA32, false);
        result.SetPixels(sourcePixels);
        result.Apply();
        
        UnityEngine.Object.DestroyImmediate(scaledWatermark);
        return result;
    }

    private static Texture2D CalculateAlphaChannel(Texture2D whiteTex, Texture2D blackTex, TransparentOptions options)
    {
        int width = whiteTex.width;
        int height = whiteTex.height;
        
        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        
        Color[] whitePixels = whiteTex.GetPixels();
        Color[] blackPixels = blackTex.GetPixels();
        Color[] resultPixels = new Color[whitePixels.Length];
        
        for (int i = 0; i < whitePixels.Length; i++)
        {
            Color white = whitePixels[i];
            Color black = blackPixels[i];
            
            float alpha = 1f - (white.r - black.r);
            alpha = Mathf.Clamp01(alpha);
            
            if (alpha < options.alphaThreshold)
            {
                alpha = 0f;
            }
            
            Color finalColor;
            if (alpha > 0.001f)
            {
                finalColor = new Color(
                    black.r / alpha,
                    black.g / alpha,
                    black.b / alpha,
                    alpha
                );
            }
            else
            {
                finalColor = new Color(0, 0, 0, 0);
            }
            
            resultPixels[i] = finalColor;
        }
        
        result.SetPixels(resultPixels);
        result.Apply();
        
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

    #region 全景截图

    public static void CapturePanorama(Camera camera, int resolution, PanoramaFormat format, string savePath, SceneShotImageFormat imageFormat, 
        bool isolateObject = false, List<GameObject> objectsToIsolate = null, IsolateMode isolateMode = IsolateMode.Include,
        Texture2D watermarkTexture = null, WatermarkPosition watermarkPosition = WatermarkPosition.BottomRight,
        float watermarkScale = 0.15f, float watermarkOpacity = 0.8f, int watermarkMargin = 20,
        bool transparentBackground = false, TransparentOptions transparentOptions = null,
        bool showSuccessDialog = true)
    {
        if (camera == null)
        {
            Debug.LogError("全景截图失败: 相机为空");
            return;
        }

        if (transparentOptions == null)
        {
            transparentOptions = TransparentOptions.Default;
        }

        string directory = Path.GetDirectoryName(savePath);
        string baseFileName = Path.GetFileNameWithoutExtension(savePath);
        string extension = imageFormat.ToString().ToLower();

        int faceSize = resolution / 4;
        if (faceSize < 64) faceSize = 64;

        Texture2D[] cubemapFaces;
        
        if (transparentBackground)
        {
            cubemapFaces = RenderCubemapFacesTransparent(camera, faceSize, isolateObject, objectsToIsolate, isolateMode, transparentOptions);
        }
        else
        {
            cubemapFaces = RenderCubemapFaces(camera, faceSize, isolateObject, objectsToIsolate, isolateMode);
        }

        if (format == PanoramaFormat.Cubemap)
        {
            for (int i = 0; i < 6; i++)
            {
                if (watermarkTexture != null)
                {
                    cubemapFaces[i] = ApplyWatermark(cubemapFaces[i], watermarkTexture, watermarkPosition, watermarkScale, watermarkOpacity, watermarkMargin);
                }
            }
            SaveCubemapFaces(cubemapFaces, directory, baseFileName, extension, imageFormat);
            
            if (showSuccessDialog)
            {
                string transInfo = transparentBackground ? " (透明背景)" : "";
                string message = $"🌐 全景截图完成!\n\n" +
                                 $"📐 格式: Cubemap (6张图){transInfo}\n" +
                                 $"📏 分辨率: {faceSize} × {faceSize} (每张)\n" +
                                 $"📂 路径: {directory}\n\n" +
                                 $"点击「打开路径」查看文件";
                
                bool result = EditorUtility.DisplayDialog("✅ 全景截图完成", message, "打开路径", "好的");
                if (result) OpenFolder(directory);
            }
        }
        else
        {
            int panoramaWidth = resolution;
            int panoramaHeight = resolution / 2;
            
            Texture2D panorama = ConvertCubemapToEquirectangular(cubemapFaces, panoramaWidth, panoramaHeight, transparentBackground);
            
            if (watermarkTexture != null)
            {
                panorama = ApplyWatermark(panorama, watermarkTexture, watermarkPosition, watermarkScale, watermarkOpacity, watermarkMargin);
            }
            
            string panoramaPath = Path.Combine(directory, $"{baseFileName}_panorama.{extension}");
            SaveTextureToFile(panorama, panoramaPath, imageFormat);
            
            UnityEngine.Object.DestroyImmediate(panorama);

            if (showSuccessDialog)
            {
                string transInfo = transparentBackground ? " (透明背景)" : "";
                string message = $"🌐 全景截图完成!\n\n" +
                                 $"📐 格式: Equirectangular (2:1){transInfo}\n" +
                                 $"📏 分辨率: {panoramaWidth} × {panoramaHeight}\n" +
                                 $"📂 路径: {directory}\n\n" +
                                 $"点击「打开路径」查看文件";
                
                bool result = EditorUtility.DisplayDialog("✅ 全景截图完成", message, "打开路径", "好的");
                if (result) OpenFolder(directory);
            }
        }

        for (int i = 0; i < cubemapFaces.Length; i++)
        {
            if (cubemapFaces[i] != null)
                UnityEngine.Object.DestroyImmediate(cubemapFaces[i]);
        }
    }

    private static Texture2D[] RenderCubemapFacesTransparent(Camera camera, int faceSize, bool isolateObject, List<GameObject> objectsToIsolate, IsolateMode isolateMode, TransparentOptions options)
    {
        Texture2D[] whiteFaces = RenderCubemapFaces(camera, faceSize, isolateObject, objectsToIsolate, isolateMode, Color.white);
        Texture2D[] blackFaces = RenderCubemapFaces(camera, faceSize, isolateObject, objectsToIsolate, isolateMode, Color.black);
        
        Texture2D[] transparentFaces = new Texture2D[6];
        
        for (int i = 0; i < 6; i++)
        {
            transparentFaces[i] = CalculateAlphaChannel(whiteFaces[i], blackFaces[i], options);
            UnityEngine.Object.DestroyImmediate(whiteFaces[i]);
            UnityEngine.Object.DestroyImmediate(blackFaces[i]);
        }
        
        return transparentFaces;
    }

    private static Texture2D[] RenderCubemapFaces(Camera camera, int faceSize, bool isolateObject = false, List<GameObject> objectsToIsolate = null, IsolateMode isolateMode = IsolateMode.Include, Color? backgroundColor = null)
    {
        Texture2D[] faces = new Texture2D[6];
        
        GameObject tempCameraObj = null;
        Camera renderCamera = camera;
        bool useTempCamera = false;

        if (camera == null)
        {
            tempCameraObj = new GameObject("TempPanoramaCamera");
            renderCamera = tempCameraObj.AddComponent<Camera>();
            useTempCamera = true;
        }

        Vector3 originalPosition = renderCamera.transform.position;
        Quaternion originalRotation = renderCamera.transform.rotation;
        float originalFOV = renderCamera.fieldOfView;
        float originalNearClip = renderCamera.nearClipPlane;
        float originalFarClip = renderCamera.farClipPlane;
        CameraClearFlags originalClearFlags = renderCamera.clearFlags;
        Color originalBackgroundColor = renderCamera.backgroundColor;
        RenderTexture originalTargetTexture = renderCamera.targetTexture;
        int originalCullingMask = renderCamera.cullingMask;

        const string ISOLATION_LAYER_NAME = "Screenshot_IsolationLayer";
        int isolationLayer = LayerMask.NameToLayer(ISOLATION_LAYER_NAME);
        var originalLayers = new Dictionary<GameObject, int>();

        if (isolateObject && objectsToIsolate != null && objectsToIsolate.Count > 0 && isolationLayer >= 0)
        {
            foreach (GameObject obj in objectsToIsolate)
            {
                if (obj != null) SetLayerRecursively(obj, isolationLayer, originalLayers);
            }
            
            if (isolateMode == IsolateMode.Include)
            {
                renderCamera.cullingMask = 1 << isolationLayer;
            }
            else
            {
                renderCamera.cullingMask = originalCullingMask & ~(1 << isolationLayer);
            }
        }

        renderCamera.fieldOfView = 90f;
        renderCamera.aspect = 1f;
        renderCamera.nearClipPlane = 0.01f;
        renderCamera.farClipPlane = 10000f;
        
        if (backgroundColor.HasValue)
        {
            renderCamera.clearFlags = CameraClearFlags.SolidColor;
            renderCamera.backgroundColor = backgroundColor.Value;
        }
        else
        {
            renderCamera.clearFlags = CameraClearFlags.Skybox;
        }

        Vector3[] directions = new Vector3[]
        {
            new Vector3(1, 0, 0),   // +X 右
            new Vector3(-1, 0, 0),  // -X 左
            new Vector3(0, 1, 0),   // +Y 上
            new Vector3(0, -1, 0),  // -Y 下
            new Vector3(0, 0, 1),   // +Z 前
            new Vector3(0, 0, -1)   // -Z 后
        };

        Vector3[] upVectors = new Vector3[]
        {
            new Vector3(0, 1, 0),   // +X
            new Vector3(0, 1, 0),   // -X
            new Vector3(0, 0, -1),  // +Y
            new Vector3(0, 0, 1),   // -Y
            new Vector3(0, 1, 0),   // +Z
            new Vector3(0, 1, 0)    // -Z
        };

        string[] faceNames = { "_Right", "_Left", "_Up", "_Down", "_Front", "_Back" };

        RenderTexture rt = new RenderTexture(faceSize, faceSize, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 8;

        for (int i = 0; i < 6; i++)
        {
            renderCamera.transform.rotation = Quaternion.LookRotation(directions[i], upVectors[i]);
            renderCamera.targetTexture = rt;
            
            renderCamera.Render();
            
            RenderTexture.active = rt;
            faces[i] = new Texture2D(faceSize, faceSize, TextureFormat.RGB24, false);
            faces[i].ReadPixels(new Rect(0, 0, faceSize, faceSize), 0, 0);
            faces[i].Apply();
            RenderTexture.active = null;
        }

        renderCamera.targetTexture = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);

        renderCamera.transform.position = originalPosition;
        renderCamera.transform.rotation = originalRotation;
        renderCamera.fieldOfView = originalFOV;
        renderCamera.nearClipPlane = originalNearClip;
        renderCamera.farClipPlane = originalFarClip;
        renderCamera.clearFlags = originalClearFlags;
        renderCamera.backgroundColor = originalBackgroundColor;
        renderCamera.targetTexture = originalTargetTexture;
        renderCamera.cullingMask = originalCullingMask;

        if (isolateObject && originalLayers.Count > 0)
        {
            foreach (var kvp in originalLayers)
            {
                if (kvp.Key != null)
                    kvp.Key.layer = kvp.Value;
            }
        }

        if (useTempCamera && tempCameraObj != null)
        {
            UnityEngine.Object.DestroyImmediate(tempCameraObj);
        }

        return faces;
    }

    private static void SaveCubemapFaces(Texture2D[] faces, string directory, string baseFileName, string extension, SceneShotImageFormat format = SceneShotImageFormat.PNG)
    {
        string[] faceNames = { "_Right", "_Left", "_Up", "_Down", "_Front", "_Back" };
        
        for (int i = 0; i < 6; i++)
        {
            string facePath = Path.Combine(directory, $"{baseFileName}{faceNames[i]}.{extension}");
            byte[] bytes;
            switch (format)
            {
                case SceneShotImageFormat.JPG:
                    bytes = faces[i].EncodeToJPG(95);
                    break;
                case SceneShotImageFormat.TGA:
                    bytes = faces[i].EncodeToTGA();
                    break;
                case SceneShotImageFormat.EXR:
                    bytes = faces[i].EncodeToEXR(Texture2D.EXRFlags.CompressZIP);
                    break;
                default:
                    bytes = faces[i].EncodeToPNG();
                    break;
            }
            File.WriteAllBytes(facePath, bytes);
        }
        
        AssetDatabase.Refresh();
    }

    private static Texture2D ConvertCubemapToEquirectangular(Texture2D[] cubemapFaces, int width, int height, bool transparent = false)
    {
        TextureFormat format = transparent ? TextureFormat.RGBA32 : TextureFormat.RGB24;
        Texture2D panorama = new Texture2D(width, height, format, false);
        
        int faceSize = cubemapFaces[0].width;
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width;
                float v = 1f - (float)y / height;
                
                float theta = u * 2f * Mathf.PI;
                float phi = v * Mathf.PI;
                
                Vector3 dir = new Vector3(
                    Mathf.Sin(phi) * Mathf.Cos(theta),
                    Mathf.Cos(phi),
                    Mathf.Sin(phi) * Mathf.Sin(theta)
                );
                
                Color color = SampleCubemap(cubemapFaces, dir, faceSize);
                panorama.SetPixel(x, y, color);
            }
        }
        
        panorama.Apply();
        return panorama;
    }

    private static Color SampleCubemap(Texture2D[] faces, Vector3 direction, int faceSize)
    {
        float absX = Mathf.Abs(direction.x);
        float absY = Mathf.Abs(direction.y);
        float absZ = Mathf.Abs(direction.z);
        
        int faceIndex;
        float u, v;
        
        if (absX >= absY && absX >= absZ)
        {
            if (direction.x > 0)
            {
                faceIndex = 0; // +X Right
                u = (-direction.z / absX + 1f) / 2f;
                v = (direction.y / absX + 1f) / 2f;
            }
            else
            {
                faceIndex = 1; // -X Left
                u = (direction.z / absX + 1f) / 2f;
                v = (direction.y / absX + 1f) / 2f;
            }
        }
        else if (absY >= absX && absY >= absZ)
        {
            if (direction.y > 0)
            {
                faceIndex = 2; // +Y Up
                u = (direction.x / absY + 1f) / 2f;
                v = (-direction.z / absY + 1f) / 2f;
            }
            else
            {
                faceIndex = 3; // -Y Down
                u = (direction.x / absY + 1f) / 2f;
                v = (direction.z / absY + 1f) / 2f;
            }
        }
        else
        {
            if (direction.z > 0)
            {
                faceIndex = 4; // +Z Front
                u = (direction.x / absZ + 1f) / 2f;
                v = (direction.y / absZ + 1f) / 2f;
            }
            else
            {
                faceIndex = 5; // -Z Back
                u = (-direction.x / absZ + 1f) / 2f;
                v = (direction.y / absZ + 1f) / 2f;
            }
        }
        
        int pixelX = Mathf.Clamp(Mathf.FloorToInt(u * faceSize), 0, faceSize - 1);
        int pixelY = Mathf.Clamp(Mathf.FloorToInt(v * faceSize), 0, faceSize - 1);
        
        return faces[faceIndex].GetPixel(pixelX, pixelY);
    }

    private static void SaveTextureToFile(Texture2D texture, string path, SceneShotImageFormat format)
    {
        byte[] bytes;
        switch (format)
        {
            case SceneShotImageFormat.JPG:
                bytes = texture.EncodeToJPG(95);
                break;
            case SceneShotImageFormat.TGA:
                bytes = texture.EncodeToTGA();
                break;
            case SceneShotImageFormat.EXR:
                bytes = texture.EncodeToEXR(Texture2D.EXRFlags.CompressZIP);
                break;
            default:
                bytes = texture.EncodeToPNG();
                break;
        }
        
        File.WriteAllBytes(path, bytes);
        AssetDatabase.Refresh();
    }

    private static void OpenFolder(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"打开文件夹失败: {e.Message}");
        }
    }

    #endregion
}


}
