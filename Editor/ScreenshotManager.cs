// File: Assets/Editor/ScreenshotGallery/ScreenshotManager.cs
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class ScreenshotManager
{
    public class ScreenshotData
    {
        public string FilePath;
        public Texture2D Thumbnail;
        public System.DateTime CaptureTime;
        public string CachePath;
    }

    private static List<ScreenshotData> _screenshots = new List<ScreenshotData>();
    public static IReadOnlyList<ScreenshotData> Screenshots => _screenshots.AsReadOnly();

    private static List<string> _screenshotFolders = new List<string>();
    private const string FoldersPrefKey = "ScreenshotGallery_Folders";
    private static readonly string ThumbnailCacheFolder = "Library/ScreenshotGalleryCache";

    static ScreenshotManager()
    {
        LoadFolders();
        if (!Directory.Exists(ThumbnailCacheFolder))
        {
            Directory.CreateDirectory(ThumbnailCacheFolder);
        }
    }

    public static void LoadAllScreenshots(string folderPath, System.Action onComplete)
    {
        ClearScreenshots(); // 清理旧数据

        if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
        {
            onComplete?.Invoke();
            return;
        }

        string[] extensions = { "*.png", "*.jpg", "*.jpeg", "*.tga", "*.bmp", "*.exr", "*.gif" };
        List<string> allFiles = new List<string>();
        foreach (string ext in extensions)
        {
            try
            {
                allFiles.AddRange(Directory.GetFiles(folderPath, ext));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Failed to get files with pattern {ext}: {e.Message}");
            }
        }

        if (allFiles.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        // 按创建时间排序
        var sortedFiles = allFiles
            .Select(f => new { Path = f, CreationTime = File.GetCreationTime(f) })
            .OrderByDescending(x => x.CreationTime)
            .ToList();

        foreach (var file in sortedFiles)
        {
            var data = LoadScreenshotData(file.Path);
            if (data != null)
            {
                _screenshots.Add(data);
            }
        }

        onComplete?.Invoke();
    }

    public static ScreenshotData LoadScreenshotData(string filePath)
    {
        if (!File.Exists(filePath)) return null;

        FileInfo fileInfo = new FileInfo(filePath);
        if (fileInfo.Length > 50 * 1024 * 1024) // 50MB 限制
        {
            Debug.LogWarning($"Skipping large file: {filePath}");
            return null;
        }

        string cachePath = GetCachePath(filePath);
        Texture2D thumbnail = null;

        if (File.Exists(cachePath) && File.GetLastWriteTime(cachePath) >= fileInfo.LastWriteTime)
        {
            thumbnail = LoadImageFromFile(cachePath);
        }
        else
        {
            Texture2D sourceTexture = LoadImageFromFile(filePath);
            if (sourceTexture != null)
            {
                thumbnail = CreateThumbnail(sourceTexture, 128, 128);
                if (thumbnail != null)
                {
                    SaveThumbnailToCache(thumbnail, cachePath);
                }
                UnityEngine.Object.DestroyImmediate(sourceTexture);
            }
        }

        if (thumbnail != null)
        {
            return new ScreenshotData
            {
                FilePath = filePath,
                Thumbnail = thumbnail,
                CaptureTime = fileInfo.CreationTime,
                CachePath = cachePath
            };
        }
        return null;
    }
    
    private static void LoadFolders()
    {
        string savedFolders = EditorPrefs.GetString(FoldersPrefKey, "");
        if (!string.IsNullOrEmpty(savedFolders))
        {
            _screenshotFolders = new List<string>(savedFolders.Split('|'));
        }
        EnsureDefaultFolder();
    }

    private static void SaveFolders()
    {
        EditorPrefs.SetString(FoldersPrefKey, string.Join("|", _screenshotFolders));
    }

    public static List<string> GetFolders()
    {
        return new List<string>(_screenshotFolders);
    }

    public static void AddFolder(string folderPath)
    {
        if (!_screenshotFolders.Contains(folderPath))
        {
            _screenshotFolders.Add(folderPath);
            SaveFolders();
        }
    }

    public static void RemoveFolder(string folderPath)
    {
        _screenshotFolders.Remove(folderPath);
        SaveFolders();
        EnsureDefaultFolder();
    }

    public static void EnsureDefaultFolder()
    {
        if (_screenshotFolders.Count == 0)
        {
            string defaultPath = ScreenshotTaker.GetScreenshotFolderPath();
            if (!Directory.Exists(defaultPath))
            {
                Directory.CreateDirectory(defaultPath);
            }
            _screenshotFolders.Add(defaultPath);
            SaveFolders();
        }
    }

    public static Texture2D LoadImageFromFile(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        try
        {
            byte[] fileData = File.ReadAllBytes(filePath);
            if (fileData == null || fileData.Length == 0)
                return null;

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(fileData))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                return null;
            }
            
            // 检查纹理尺寸是否超出Unity限制
            const int maxTextureSize = 16384; // Unity大多数平台的最大纹理尺寸
            if (texture.width <= 0 || texture.height <= 0 || 
                texture.width > maxTextureSize || texture.height > maxTextureSize)
            {
                UnityEngine.Debug.LogWarning($"Image dimensions out of range: {texture.width}x{texture.height} for file: {filePath}");
                UnityEngine.Object.DestroyImmediate(texture);
                return null;
            }

            texture.name = Path.GetFileNameWithoutExtension(filePath);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            
            return texture;
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError($"Error loading image {filePath}: {e.Message}");
            return null;
        }
    }

    private static Texture2D CreateThumbnail(Texture2D source, int width, int height)
    {
        if (source == null) return null;

        RenderTexture rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);

        Texture2D thumbnail = new Texture2D(width, height, TextureFormat.ARGB32, false);
        RenderTexture.active = rt;
        thumbnail.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        thumbnail.Apply();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);

        return thumbnail;
    }

    private static string GetCachePath(string filePath)
    {
        string fileName = Path.GetFileName(filePath);
        string hash = (filePath).GetHashCode().ToString("x");
        return Path.Combine(ThumbnailCacheFolder, $"{fileName}_{hash}.png");
    }

    private static void SaveThumbnailToCache(Texture2D thumbnail, string cachePath)
    {
        byte[] bytes = thumbnail.EncodeToPNG();
        File.WriteAllBytes(cachePath, bytes);
    }

    public static void AddNewScreenshot(string filePath)
    {
        var newData = LoadScreenshotData(filePath);
        if (newData != null)
        {
            _screenshots.Insert(0, newData); // 插入到列表顶部
        }
    }

    public static void DeleteScreenshot(ScreenshotData dataToDelete)
    {
        if (dataToDelete == null) return;

        // 从内存列表中移除
        _screenshots.Remove(dataToDelete);

        // 销毁Texture2D以释放内存
        if (dataToDelete.Thumbnail != null)
        {
            UnityEngine.Object.DestroyImmediate(dataToDelete.Thumbnail);
        }

        // 删除缓存
        if (File.Exists(dataToDelete.CachePath))
        {
            File.Delete(dataToDelete.CachePath);
        }

        // 删除原始文件
        if (File.Exists(dataToDelete.FilePath))
        {
            File.Delete(dataToDelete.FilePath);
            Debug.Log("Screenshot deleted: " + dataToDelete.FilePath);
        }
    }

    public static void ClearScreenshots()
    {
        foreach (var screenshot in _screenshots)
        {
            if (screenshot.Thumbnail != null)
            {
                UnityEngine.Object.DestroyImmediate(screenshot.Thumbnail);
            }
        }
        _screenshots.Clear();
    }

    public static void Dispose()
    {
        ClearScreenshots();
    }
}
