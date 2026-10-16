using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using System.IO;

namespace SceneShotKit
{
public class ImagePreviewPopup : EditorWindow
{
    private ScreenshotManager.ScreenshotData _screenshotData;
    private Texture2D _previewTexture;
    private System.Action onDeleteCallback;
    
    public static void ShowPreview(ScreenshotManager.ScreenshotData screenshotData, System.Action onDeleteCallback = null)
    {
        if (screenshotData == null || !File.Exists(screenshotData.FilePath))
        {
            Debug.LogWarning("无法预览：截图数据无效或文件不存在");
            return;
        }
        
        var window = CreateInstance<ImagePreviewPopup>();
        window._screenshotData = screenshotData;
        window.onDeleteCallback = onDeleteCallback;
        window.titleContent = new GUIContent("📷 图片预览");
        window.minSize = new Vector2(400, 300);
        window.maxSize = new Vector2(Screen.currentResolution.width - 100, Screen.currentResolution.height - 100);
        window.position = new Rect(
            (Screen.currentResolution.width - 900) / 2,
            (Screen.currentResolution.height - 700) / 2,
            900, 700
        );
        window.ShowModal();
    }
    
    private void CreateGUI()
    {
        var root = rootVisualElement;
        root.style.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        root.style.paddingTop = 8;
        root.style.paddingBottom = 8;
        root.style.paddingLeft = 8;
        root.style.paddingRight = 8;
        
        // 顶部工具栏
        var toolbar = new VisualElement();
        toolbar.style.flexDirection = FlexDirection.Row;
        toolbar.style.justifyContent = Justify.SpaceBetween;
        toolbar.style.alignItems = Align.Center;
        toolbar.style.paddingBottom = 8;
        toolbar.style.borderBottomWidth = 1;
        toolbar.style.borderBottomColor = new Color(0.24f, 0.24f, 0.24f);
        toolbar.style.marginBottom = 8;
        root.Add(toolbar);
        
        // 文件名
        var fileNameLabel = new Label(Path.GetFileName(_screenshotData.FilePath));
        fileNameLabel.style.fontSize = 14;
        fileNameLabel.style.color = Color.white;
        fileNameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        toolbar.Add(fileNameLabel);
        
        // 按钮容器
        var buttonContainer = new VisualElement();
        buttonContainer.style.flexDirection = FlexDirection.Row;
        buttonContainer.style.alignItems = Align.Center;
        toolbar.Add(buttonContainer);
        
        // 打开文件夹按钮
        var openFolderBtn = new Button(() => {
            string folder = Path.GetDirectoryName(_screenshotData.FilePath);
            EditorUtility.RevealInFinder(folder);
        }) { text = "📂" };
        openFolderBtn.style.width = 32;
        openFolderBtn.style.height = 28;
        openFolderBtn.style.marginRight = 4;
        openFolderBtn.tooltip = "在文件夹中显示";
        buttonContainer.Add(openFolderBtn);
        
        // 删除按钮
        var deleteBtn = new Button(OnDelete) { text = "🗑️" };
        deleteBtn.style.width = 32;
        deleteBtn.style.height = 28;
        deleteBtn.style.marginRight = 4;
        deleteBtn.tooltip = "删除图片";
        deleteBtn.style.backgroundColor = new Color(0.6f, 0.2f, 0.2f);
        buttonContainer.Add(deleteBtn);
        
        // 关闭按钮
        var closeBtn = new Button(Close) { text = "✕" };
        closeBtn.style.width = 32;
        closeBtn.style.height = 28;
        closeBtn.tooltip = "关闭预览";
        buttonContainer.Add(closeBtn);
        
        // 图片预览区域
        var previewContainer = new VisualElement();
        previewContainer.style.flexGrow = 1;
        previewContainer.style.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
        previewContainer.style.borderTopLeftRadius = 8;
        previewContainer.style.borderTopRightRadius = 8;
        previewContainer.style.borderBottomLeftRadius = 8;
        previewContainer.style.borderBottomRightRadius = 8;
        previewContainer.style.overflow = Overflow.Hidden;
        previewContainer.style.alignItems = Align.Center;
        previewContainer.style.justifyContent = Justify.Center;
        root.Add(previewContainer);
        
        // 加载图片
        _previewTexture = ScreenshotManager.LoadImageFromFile(_screenshotData.FilePath);
        if (_previewTexture != null)
        {
            var previewImage = new Image { image = _previewTexture };
            previewImage.style.maxWidth = Length.Percent(100);
            previewImage.style.maxHeight = Length.Percent(100);
            previewImage.scaleMode = ScaleMode.ScaleToFit;
            previewContainer.Add(previewImage);
        }
        else
        {
            var errorLabel = new Label("无法加载图片");
            errorLabel.style.color = Color.red;
            errorLabel.style.fontSize = 16;
            previewContainer.Add(errorLabel);
        }
        
        // 底部信息栏
        var infoBar = new VisualElement();
        infoBar.style.flexDirection = FlexDirection.Row;
        infoBar.style.justifyContent = Justify.SpaceBetween;
        infoBar.style.paddingTop = 8;
        infoBar.style.borderTopWidth = 1;
        infoBar.style.borderTopColor = new Color(0.24f, 0.24f, 0.24f);
        infoBar.style.marginTop = 8;
        root.Add(infoBar);
        
        // 分辨率
        string resolution = _previewTexture != null ? $"{_previewTexture.width} × {_previewTexture.height}" : "未知";
        var resolutionLabel = new Label($"📐 {resolution}");
        resolutionLabel.style.color = new Color(0.7f, 0.7f, 0.7f);
        resolutionLabel.style.fontSize = 12;
        infoBar.Add(resolutionLabel);
        
        // 文件大小
        var fileInfo = new FileInfo(_screenshotData.FilePath);
        string fileSize = FormatFileSize(fileInfo.Length);
        var sizeLabel = new Label($"💾 {fileSize}");
        sizeLabel.style.color = new Color(0.7f, 0.7f, 0.7f);
        sizeLabel.style.fontSize = 12;
        infoBar.Add(sizeLabel);
        
        // 拍摄时间
        var timeLabel = new Label($"🕐 {fileInfo.CreationTime:yyyy-MM-dd HH:mm:ss}");
        timeLabel.style.color = new Color(0.7f, 0.7f, 0.7f);
        timeLabel.style.fontSize = 12;
        infoBar.Add(timeLabel);
        
        // 注册键盘事件
        root.RegisterCallback<KeyDownEvent>(OnKeyDown);
        root.focusable = true;
        root.Focus();
    }
    
    private void OnKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Escape)
        {
            Close();
        }
        else if (evt.keyCode == KeyCode.Delete)
        {
            OnDelete();
        }
    }
    
    private void OnDelete()
    {
        if (_screenshotData == null || !File.Exists(_screenshotData.FilePath))
            return;
        
        bool confirm = EditorUtility.DisplayDialog(
            "确认删除",
            $"确定要删除这张图片吗？\n\n{Path.GetFileName(_screenshotData.FilePath)}",
            "删除", "取消"
        );
        
        if (confirm)
        {
            try
            {
                File.Delete(_screenshotData.FilePath);
                string metaPath = _screenshotData.FilePath + ".meta";
                if (File.Exists(metaPath))
                    File.Delete(metaPath);
                
                onDeleteCallback?.Invoke();
                Close();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"删除失败: {e.Message}");
            }
        }
    }
    
    private static string FormatFileSize(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB" };
        int i = 0;
        double size = bytes;
        while (size >= 1024 && i < suffixes.Length - 1)
        {
            size /= 1024;
            i++;
        }
        return $"{size:0.##} {suffixes[i]}";
    }
    
    private void OnDestroy()
    {
        if (_previewTexture != null)
        {
            DestroyImmediate(_previewTexture);
            _previewTexture = null;
        }
    }
}


}