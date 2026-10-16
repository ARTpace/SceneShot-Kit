using UnityEngine;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor.PackageManager;

namespace SceneShotKit
{
public class GalleryWindow : EditorWindow
{
    // ── 包路径辅助：兼容 UPM (Packages/) 和传统 (Assets/) 两种安装方式 ──────────
    private static string GetPackageRelativePath(string relativePath)
    {
        // 尝试通过当前脚本文件所在目录推断包根目录
        var packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(GalleryWindow).Assembly);
        if (packageInfo != null)
        {
            // UPM 包：assetPath 形如 "Packages/com.sceneshotkit.editor"
            return $"{packageInfo.assetPath}/{relativePath}";
        }
        // 兜底：传统 Assets/ 安装路径
        return $"Assets/ThirdParty/Model/ScreenshotGallery/{relativePath}";
    }
    // ─────────────────────────────────────────────────────────────────────────
    private ScrollView _scrollView;
    private VisualElement _galleryContainer;
    private List<ScreenshotManager.ScreenshotData> _selectedScreenshots = new List<ScreenshotManager.ScreenshotData>();
    
    private Label _statsLabel;
    private bool _isInitialized = false;
    private Slider _sizeSlider;
    private float _currentThumbnailSize;
    private const string ThumbnailSizePrefKey = "ScreenshotGallery_ThumbnailSize";
    
    private Language _currentLanguage;
    private Dictionary<string, Dictionary<Language, string>> _localizedStrings;
    private Button _languageBtn;
    private DropdownField _folderDropdown;
    private string _currentFolderPath;
    private const string CurrentFolderPrefKey = "ScreenshotGallery_CurrentFolder";
    
    private bool _showFavoritesOnly = false;
    private Button _favoriteFilterBtn;
    
    private VisualElement _previewOverlay;
    private VisualElement _previewContainer;
    private Image _previewImage;
    private Label _previewInfo;
    private ScreenshotManager.ScreenshotData _currentPreviewData;
    
    private VisualElement _selectionRect;
    private Vector2 _dragStartPosition;
    private bool _isDraggingSelectionRect = false;

    public static void ShowWindow()
    {
        GalleryWindow window = GetWindow<GalleryWindow>();
        window.titleContent = new GUIContent("Screenshot Gallery");
        window.minSize = new Vector2(500, 400);
    }
    
    private void UpdateWindowTitle()
    {
        titleContent = new GUIContent(GetLocalizedString("Gallery"));
    }

    private void OnEnable()
    {
        ScreenshotTaker.OnScreenshotSaved += OnScreenshotSavedHandler;
        _currentThumbnailSize = EditorPrefs.GetFloat(ThumbnailSizePrefKey, 160f);
        _currentFolderPath = EditorPrefs.GetString(CurrentFolderPrefKey, ScreenshotManager.GetFolders().FirstOrDefault());
        _currentLanguage = (Language)EditorPrefs.GetInt("Screenshot_Language", (int)Language.English);
        InitializeLocalizedStrings();
        UpdateWindowTitle();
        CreateGUI();
        _isInitialized = false;
    }

    private void OnFocus()
    {
        if (!_isInitialized)
        {
            LoadAndDisplayScreenshots();
            _isInitialized = true;
        }
    }

    private void OnDisable()
    {
        ScreenshotTaker.OnScreenshotSaved -= OnScreenshotSavedHandler;
        EditorPrefs.SetFloat(ThumbnailSizePrefKey, _currentThumbnailSize);
        EditorPrefs.SetString(CurrentFolderPrefKey, _currentFolderPath);
        ScreenshotManager.Dispose();
    }

    private void OnScreenshotSavedHandler(string filePath)
    {
        AddNewScreenshotToView(filePath);
    }

    private void CreateGUI()
    {
        VisualElement root = rootVisualElement;
        root.Clear();
        root.style.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        
        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(GetPackageRelativePath("Editor/GalleryStyles.uss"));
        if (styleSheet != null)
        {
            root.styleSheets.Add(styleSheet);
        }
        
        // 顶部工具栏
        var toolbar = CreateToolbar();
        root.Add(toolbar);
        
        // 缩略图网格区域
        _scrollView = new ScrollView(ScrollViewMode.Vertical);
        _scrollView.style.flexGrow = 1;
        root.Add(_scrollView);
        
        _galleryContainer = new VisualElement();
        _galleryContainer.AddToClassList("gallery-container");
        _scrollView.Add(_galleryContainer);
        
        // 选择框
        _selectionRect = new VisualElement();
        _selectionRect.AddToClassList("selection-rect");
        _selectionRect.style.display = DisplayStyle.None;
        _selectionRect.style.position = Position.Absolute;
        _scrollView.Add(_selectionRect);
        
        // 创建预览覆盖层
        CreatePreviewOverlay(root);
        
        // 注册事件
        _galleryContainer.RegisterCallback<PointerDownEvent>(OnPointerDown);
        _galleryContainer.RegisterCallback<PointerMoveEvent>(OnPointerMove);
        _galleryContainer.RegisterCallback<PointerUpEvent>(OnPointerUp);
        
        // 拖拽支持
        _scrollView.RegisterCallback<DragUpdatedEvent>(OnDragUpdate);
        _scrollView.RegisterCallback<DragPerformEvent>(OnDragPerform);
        
        // 键盘事件
        root.RegisterCallback<KeyDownEvent>(OnKeyDown);
    }
    
    private void CreatePreviewOverlay(VisualElement root)
    {
        _previewOverlay = new VisualElement();
        _previewOverlay.style.position = Position.Absolute;
        _previewOverlay.style.left = 0;
        _previewOverlay.style.top = 0;
        _previewOverlay.style.right = 0;
        _previewOverlay.style.bottom = 0;
        _previewOverlay.style.backgroundColor = new Color(0, 0, 0, 0.85f);
        _previewOverlay.style.display = DisplayStyle.None;
        _previewOverlay.style.alignItems = Align.Center;
        _previewOverlay.style.justifyContent = Justify.Center;
        
        _previewOverlay.RegisterCallback<MouseDownEvent>(evt => {
            if (evt.target == _previewOverlay)
            {
                ClosePreview();
            }
        });
        
        var previewContent = new VisualElement();
        previewContent.style.alignItems = Align.Center;
        previewContent.style.justifyContent = Justify.Center;
        previewContent.style.maxWidth = Length.Percent(90);
        previewContent.style.maxHeight = Length.Percent(90);
        
        _previewContainer = new VisualElement();
        _previewContainer.style.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
        _previewContainer.style.borderTopLeftRadius = 8;
        _previewContainer.style.borderTopRightRadius = 8;
        _previewContainer.style.borderBottomLeftRadius = 8;
        _previewContainer.style.borderBottomRightRadius = 8;
        _previewContainer.style.overflow = Overflow.Hidden;
        _previewContainer.style.alignItems = Align.Center;
        _previewContainer.style.justifyContent = Justify.Center;
        previewContent.Add(_previewContainer);
        
        _previewImage = new Image();
        _previewImage.scaleMode = ScaleMode.ScaleToFit;
        _previewImage.style.maxWidth = Length.Percent(100);
        _previewImage.style.maxHeight = Length.Percent(100);
        _previewContainer.Add(_previewImage);
        
        var infoBar = new VisualElement();
        infoBar.style.flexDirection = FlexDirection.Row;
        infoBar.style.justifyContent = Justify.SpaceBetween;
        infoBar.style.alignItems = Align.Center;
        infoBar.style.paddingLeft = 12;
        infoBar.style.paddingRight = 12;
        infoBar.style.paddingTop = 8;
        infoBar.style.paddingBottom = 8;
        infoBar.style.backgroundColor = new Color(0.12f, 0.12f, 0.14f);
        infoBar.style.borderBottomLeftRadius = 8;
        infoBar.style.borderBottomRightRadius = 8;
        infoBar.style.width = Length.Percent(100);
        previewContent.Add(infoBar);
        
        _previewInfo = new Label();
        _previewInfo.style.color = new Color(0.8f, 0.8f, 0.8f);
        _previewInfo.style.fontSize = 12;
        infoBar.Add(_previewInfo);
        
        var closeBtn = new Button(ClosePreview) { text = GetLocalizedString("Close") };
        closeBtn.style.width = 60;
        closeBtn.style.height = 24;
        infoBar.Add(closeBtn);
        
        _previewOverlay.Add(previewContent);
        root.Add(_previewOverlay);
    }
    
    private void OnKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Escape && _previewOverlay.style.display == DisplayStyle.Flex)
        {
            ClosePreview();
            evt.StopPropagation();
        }
    }
    
    private VisualElement CreateToolbar()
    {
        var toolbar = new VisualElement();
        toolbar.style.flexDirection = FlexDirection.Row;
        toolbar.style.alignItems = Align.Center;
        toolbar.style.paddingLeft = 12;
        toolbar.style.paddingRight = 12;
        toolbar.style.paddingTop = 8;
        toolbar.style.paddingBottom = 8;
        toolbar.style.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
        toolbar.style.borderBottomWidth = 1;
        toolbar.style.borderBottomColor = new Color(0.24f, 0.24f, 0.24f);
        
        // 标题
        var titleLabel = new Label(GetLocalizedString("Gallery"));
        titleLabel.style.fontSize = 16;
        titleLabel.style.color = Color.white;
        titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        titleLabel.style.marginRight = 16;
        toolbar.Add(titleLabel);
        
        // 统计信息
        _statsLabel = new Label(GetLocalizedString("Loading"));
        _statsLabel.style.fontSize = 12;
        _statsLabel.style.color = new Color(0.7f, 0.7f, 0.7f);
        _statsLabel.style.marginRight = 16;
        toolbar.Add(_statsLabel);
        
        // 弹性空间
        var spacer = new VisualElement();
        spacer.style.flexGrow = 1;
        toolbar.Add(spacer);
        
        // 文件夹选择
        _folderDropdown = new DropdownField(GetLocalizedString("Folder"), ScreenshotManager.GetFolders(), _currentFolderPath);
        _folderDropdown.RegisterValueChangedCallback(OnFolderChanged);
        _folderDropdown.formatSelectedValueCallback = FormatFolderPath;
        _folderDropdown.formatListItemCallback = FormatFolderPath;
        _folderDropdown.style.width = 200;
        _folderDropdown.style.marginRight = 8;
        toolbar.Add(_folderDropdown);
        
        // 常用路径按钮
        var desktopBtn = new Button(() => SelectCommonPath("Desktop")) { tooltip = GetLocalizedString("Desktop") };
        var desktopIcon = EditorGUIUtility.IconContent("d_BuildSettings.Standalone.Small");
        if (desktopIcon != null && desktopIcon.image != null)
        {
            desktopBtn.style.backgroundImage = desktopIcon.image as Texture2D;
        }
        else
        {
            desktopBtn.text = "D";
        }
        desktopBtn.style.width = 28;
        desktopBtn.style.height = 24;
        desktopBtn.style.marginRight = 2;
        toolbar.Add(desktopBtn);
        
        var picturesBtn = new Button(() => SelectCommonPath("Pictures")) { tooltip = GetLocalizedString("Pictures") };
        var picturesIcon = EditorGUIUtility.IconContent("d_Texture Icon");
        if (picturesIcon != null && picturesIcon.image != null)
        {
            picturesBtn.style.backgroundImage = picturesIcon.image as Texture2D;
        }
        else
        {
            picturesBtn.text = "P";
        }
        picturesBtn.style.width = 28;
        picturesBtn.style.height = 24;
        picturesBtn.style.marginRight = 2;
        toolbar.Add(picturesBtn);
        
        var projectBtn = new Button(() => SelectCommonPath("Project")) { tooltip = GetLocalizedString("Project") };
        var projectIcon = EditorGUIUtility.IconContent("d_FolderOpened Icon");
        if (projectIcon != null && projectIcon.image != null)
        {
            projectBtn.style.backgroundImage = projectIcon.image as Texture2D;
        }
        else
        {
            projectBtn.text = "F";
        }
        projectBtn.style.width = 28;
        projectBtn.style.height = 24;
        projectBtn.style.marginRight = 8;
        toolbar.Add(projectBtn);
        
        // 添加文件夹按钮
        var addFolderBtn = new Button(AddFolder) { tooltip = GetLocalizedString("Add Folder") };
        addFolderBtn.text = "+";
        addFolderBtn.style.width = 28;
        addFolderBtn.style.height = 24;
        addFolderBtn.style.marginRight = 4;
        toolbar.Add(addFolderBtn);
        
        // 移除文件夹按钮
        var removeFolderBtn = new Button(RemoveFolder) { tooltip = GetLocalizedString("Remove Folder") };
        removeFolderBtn.text = "-";
        removeFolderBtn.style.width = 28;
        removeFolderBtn.style.height = 24;
        removeFolderBtn.style.marginRight = 8;
        toolbar.Add(removeFolderBtn);
        
        // 缩略图尺寸滑块
        var sizeLabel = new Label(GetLocalizedString("Size") + ":");
        sizeLabel.style.fontSize = 12;
        sizeLabel.style.color = new Color(0.7f, 0.7f, 0.7f);
        sizeLabel.style.marginRight = 4;
        toolbar.Add(sizeLabel);
        
        _sizeSlider = new Slider(80, 320) { value = _currentThumbnailSize };
        _sizeSlider.RegisterValueChangedCallback(OnThumbnailSizeChanged);
        _sizeSlider.style.width = 100;
        _sizeSlider.style.marginRight = 8;
        toolbar.Add(_sizeSlider);
        
        // 收藏筛选按钮
        _favoriteFilterBtn = new Button(ToggleFavoriteFilter);
        _favoriteFilterBtn.tooltip = GetLocalizedString("Show Favorites");
        UpdateFavoriteFilterButton();
        _favoriteFilterBtn.style.width = 28;
        _favoriteFilterBtn.style.height = 24;
        _favoriteFilterBtn.style.marginRight = 4;
        toolbar.Add(_favoriteFilterBtn);
        
        // 刷新按钮
        var refreshBtn = new Button(LoadAndDisplayScreenshots);
        refreshBtn.tooltip = GetLocalizedString("Refresh");
        var refreshIcon = EditorGUIUtility.IconContent("d_Refresh");
        if (refreshIcon != null && refreshIcon.image != null)
        {
            refreshBtn.style.backgroundImage = refreshIcon.image as Texture2D;
        }
        else
        {
            refreshBtn.text = "R";
        }
        refreshBtn.style.width = 28;
        refreshBtn.style.height = 24;
        refreshBtn.style.marginRight = 4;
        toolbar.Add(refreshBtn);
        
        // 清除缓存按钮
        var clearCacheBtn = new Button(ClearCacheAndRefresh);
        clearCacheBtn.tooltip = GetLocalizedString("Clear Cache");
        var clearIcon = EditorGUIUtility.IconContent("d_TreeEditor.Trash");
        if (clearIcon != null && clearIcon.image != null)
        {
            clearCacheBtn.style.backgroundImage = clearIcon.image as Texture2D;
        }
        else
        {
            clearCacheBtn.text = "C";
        }
        clearCacheBtn.style.width = 28;
        clearCacheBtn.style.height = 24;
        clearCacheBtn.style.marginRight = 4;
        toolbar.Add(clearCacheBtn);
        
        // 打开文件夹按钮
        var openFolderBtn = new Button(OpenScreenshotFolder);
        openFolderBtn.tooltip = GetLocalizedString("Open Folder");
        var folderIcon = EditorGUIUtility.IconContent("d_FolderOpened Icon");
        if (folderIcon != null && folderIcon.image != null)
        {
            openFolderBtn.style.backgroundImage = folderIcon.image as Texture2D;
        }
        else
        {
            openFolderBtn.text = "F";
        }
        openFolderBtn.style.width = 28;
        openFolderBtn.style.height = 24;
        toolbar.Add(openFolderBtn);
        
        // 语言切换按钮
        _languageBtn = new Button(ToggleLanguage);
        _languageBtn.text = _currentLanguage == Language.English ? "EN" : "中文";
        _languageBtn.tooltip = GetLocalizedString("Language");
        _languageBtn.style.width = 36;
        _languageBtn.style.height = 24;
        _languageBtn.style.marginLeft = 8;
        toolbar.Add(_languageBtn);
        
        return toolbar;
    }

    private void LoadAndDisplayScreenshots()
    {
        _galleryContainer.Clear();
        _selectedScreenshots.Clear();

        ScreenshotManager.LoadAllScreenshots(_currentFolderPath, () =>
        {
            UpdateStats();

            var filteredScreenshots = _showFavoritesOnly 
                ? ScreenshotManager.Screenshots.Where(s => s.IsFavorite).ToList() 
                : ScreenshotManager.Screenshots.ToList();

            if (filteredScreenshots.Count == 0)
            {
                string emptyMsg = _showFavoritesOnly 
                    ? GetLocalizedString("No Favorites") 
                    : GetLocalizedString("No Screenshots");
                var emptyLabel = new Label(emptyMsg);
                emptyLabel.AddToClassList("empty-state");
                _galleryContainer.Add(emptyLabel);
                return;
            }

            var groupedScreenshots = filteredScreenshots
                .GroupBy(s => s.CaptureTime.Date)
                .OrderByDescending(g => g.Key);

            foreach (var group in groupedScreenshots)
            {
                AddDateHeader(group.Key);
                VisualElement thumbnailsGrid = CreateThumbnailsGrid();
                _galleryContainer.Add(thumbnailsGrid);

                foreach (var screenshotData in group)
                {
                    var thumbnailContainer = CreateThumbnailElement(screenshotData);
                    thumbnailsGrid.Add(thumbnailContainer);
                }
            }

            UpdateThumbnailSizes(_currentThumbnailSize);
        });
    }

    private VisualElement CreateThumbnailElement(ScreenshotManager.ScreenshotData screenshotData)
    {
        VisualElement thumbnailContainer = new VisualElement();
        thumbnailContainer.AddToClassList("thumbnail-container");
        thumbnailContainer.userData = screenshotData;
        
        thumbnailContainer.style.height = _currentThumbnailSize;
        thumbnailContainer.style.marginRight = 8;
        thumbnailContainer.style.marginBottom = 8;
        thumbnailContainer.style.position = Position.Relative;
        thumbnailContainer.style.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
        thumbnailContainer.style.borderTopWidth = 2;
        thumbnailContainer.style.borderBottomWidth = 2;
        thumbnailContainer.style.borderLeftWidth = 2;
        thumbnailContainer.style.borderRightWidth = 2;
        thumbnailContainer.style.borderTopColor = new Color(0.22f, 0.25f, 0.32f);
        thumbnailContainer.style.borderBottomColor = new Color(0.22f, 0.25f, 0.32f);
        thumbnailContainer.style.borderLeftColor = new Color(0.22f, 0.25f, 0.32f);
        thumbnailContainer.style.borderRightColor = new Color(0.22f, 0.25f, 0.32f);
        thumbnailContainer.style.borderTopLeftRadius = 8;
        thumbnailContainer.style.borderTopRightRadius = 8;
        thumbnailContainer.style.borderBottomLeftRadius = 8;
        thumbnailContainer.style.borderBottomRightRadius = 8;
        
        float aspectRatio = 16f / 9f;
        if (screenshotData.OriginalWidth > 0 && screenshotData.OriginalHeight > 0)
        {
            aspectRatio = (float)screenshotData.OriginalWidth / screenshotData.OriginalHeight;
        }
        else if (screenshotData.Thumbnail != null && screenshotData.Thumbnail.width > 0 && screenshotData.Thumbnail.height > 0)
        {
            aspectRatio = (float)screenshotData.Thumbnail.width / screenshotData.Thumbnail.height;
        }
        thumbnailContainer.style.width = _currentThumbnailSize * aspectRatio;

        Image thumbnailImage = new Image 
        { 
            image = screenshotData.Thumbnail,
            scaleMode = ScaleMode.ScaleToFit 
        };
        thumbnailImage.AddToClassList("thumbnail-image");
        thumbnailImage.style.width = Length.Percent(100);
        thumbnailImage.style.height = Length.Percent(100);
        thumbnailContainer.Add(thumbnailImage);

        Button zoomBtn = new Button(() => OpenPreview(screenshotData));
        zoomBtn.AddToClassList("zoom-btn");
        zoomBtn.style.position = Position.Absolute;
        zoomBtn.style.right = 4;
        zoomBtn.style.bottom = 4;
        zoomBtn.style.width = 28;
        zoomBtn.style.height = 28;
        zoomBtn.style.opacity = 0;
        zoomBtn.style.backgroundColor = new Color(0.2f, 0.2f, 0.25f, 0.9f);
        zoomBtn.style.borderTopLeftRadius = 4;
        zoomBtn.style.borderTopRightRadius = 4;
        zoomBtn.style.borderBottomLeftRadius = 4;
        zoomBtn.style.borderBottomRightRadius = 4;
        zoomBtn.style.borderTopWidth = 0;
        zoomBtn.style.borderBottomWidth = 0;
        zoomBtn.style.borderLeftWidth = 0;
        zoomBtn.style.borderRightWidth = 0;
        zoomBtn.tooltip = GetLocalizedString("Zoom Preview");
        var zoomIcon = EditorGUIUtility.IconContent("d_ViewToolZoom");
        if (zoomIcon != null && zoomIcon.image != null)
        {
            zoomBtn.style.backgroundImage = zoomIcon.image as Texture2D;
        }
        else
        {
            zoomBtn.text = "+";
            zoomBtn.style.fontSize = 16;
        }
        thumbnailContainer.Add(zoomBtn);
        
        Button favoriteBtn = null;
        favoriteBtn = new Button(() => ToggleFavorite(screenshotData, favoriteBtn));
        favoriteBtn.AddToClassList("favorite-btn");
        favoriteBtn.style.position = Position.Absolute;
        favoriteBtn.style.right = 36;
        favoriteBtn.style.bottom = 4;
        favoriteBtn.style.width = 28;
        favoriteBtn.style.height = 28;
        favoriteBtn.style.opacity = 0;
        favoriteBtn.style.backgroundColor = new Color(0.2f, 0.2f, 0.25f, 0.9f);
        favoriteBtn.style.borderTopLeftRadius = 4;
        favoriteBtn.style.borderTopRightRadius = 4;
        favoriteBtn.style.borderBottomLeftRadius = 4;
        favoriteBtn.style.borderBottomRightRadius = 4;
        favoriteBtn.style.borderTopWidth = 0;
        favoriteBtn.style.borderBottomWidth = 0;
        favoriteBtn.style.borderLeftWidth = 0;
        favoriteBtn.style.borderRightWidth = 0;
        favoriteBtn.tooltip = GetLocalizedString("Favorite");
        UpdateFavoriteButton(favoriteBtn, screenshotData.IsFavorite);
        thumbnailContainer.Add(favoriteBtn);

        thumbnailContainer.RegisterCallback<MouseEnterEvent>(evt =>
        {
            var data = thumbnailContainer.userData as ScreenshotManager.ScreenshotData;
            if (!_selectedScreenshots.Contains(data))
            {
                thumbnailContainer.style.backgroundColor = new Color(0.3f, 0.3f, 0.35f);
            }
            zoomBtn.style.opacity = 1;
            favoriteBtn.style.opacity = 1;
        });

        thumbnailContainer.RegisterCallback<MouseLeaveEvent>(evt =>
        {
            var data = thumbnailContainer.userData as ScreenshotManager.ScreenshotData;
            if (!_selectedScreenshots.Contains(data))
            {
                thumbnailContainer.style.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
            }
            zoomBtn.style.opacity = 0;
            favoriteBtn.style.opacity = 0;
        });

        thumbnailContainer.RegisterCallback<MouseDownEvent>(evt =>
        {
            var data = thumbnailContainer.userData as ScreenshotManager.ScreenshotData;
            if (evt.button == 0)
            {
                HandleSelection(data, evt.ctrlKey || evt.commandKey, evt.shiftKey);
                
                if (evt.clickCount == 2)
                {
                    OpenPreview(data);
                }
                
                evt.StopPropagation();
            }
            else if (evt.button == 1)
            {
                if (!_selectedScreenshots.Contains(data))
                {
                    _selectedScreenshots.Clear();
                    _selectedScreenshots.Add(data);
                    UpdateThumbnailSelection();
                }
                ShowThumbnailContextMenu(evt, data);
            }
        });

        return thumbnailContainer;
    }
    
    private void OpenPreview(ScreenshotManager.ScreenshotData screenshotData)
    {
        if (screenshotData == null || !File.Exists(screenshotData.FilePath)) return;
        
        _currentPreviewData = screenshotData;
        
        Texture2D fullImage = LoadFullImage(screenshotData.FilePath);
        if (fullImage != null)
        {
            _previewImage.image = fullImage;
            
            float aspectRatio = (float)fullImage.width / fullImage.height;
            float maxWidth = rootVisualElement.resolvedStyle.width * 0.85f;
            float maxHeight = rootVisualElement.resolvedStyle.height * 0.8f;
            
            float width = fullImage.width;
            float height = fullImage.height;
            
            if (width > maxWidth)
            {
                width = maxWidth;
                height = width / aspectRatio;
            }
            if (height > maxHeight)
            {
                height = maxHeight;
                width = height * aspectRatio;
            }
            
            _previewContainer.style.width = width;
            _previewContainer.style.height = height;
            
            string sizeInfo = $"{fullImage.width} x {fullImage.height}";
            string timeInfo = screenshotData.CaptureTime.ToString("yyyy-MM-dd HH:mm");
            _previewInfo.text = $"{sizeInfo}  |  {timeInfo}  |  {Path.GetFileName(screenshotData.FilePath)}";
        }
        
        _previewOverlay.style.display = DisplayStyle.Flex;
    }
    
    private void ClosePreview()
    {
        _previewOverlay.style.display = DisplayStyle.None;
        
        if (_previewImage.image != null && _previewImage.image != _currentPreviewData?.Thumbnail)
        {
            UnityEngine.Object.DestroyImmediate(_previewImage.image);
        }
        _previewImage.image = null;
        _currentPreviewData = null;
    }
    
    private Texture2D LoadFullImage(string filePath)
    {
        try
        {
            byte[] fileData = File.ReadAllBytes(filePath);
            Texture2D texture = new Texture2D(2, 2);
            if (texture.LoadImage(fileData))
            {
                texture.name = Path.GetFileNameWithoutExtension(filePath);
                return texture;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"加载图片失败: {e.Message}");
        }
        return null;
    }

    private void HandleSelection(ScreenshotManager.ScreenshotData screenshotData, bool isCtrlPressed, bool isShiftPressed)
    {
        if (isCtrlPressed)
        {
            if (_selectedScreenshots.Contains(screenshotData))
            {
                _selectedScreenshots.Remove(screenshotData);
            }
            else
            {
                _selectedScreenshots.Add(screenshotData);
            }
        }
        else if (isShiftPressed && _selectedScreenshots.Count > 0)
        {
            var allScreenshots = ScreenshotManager.Screenshots;
            int lastSelectedIndex = -1;
            int currentIndex = -1;
            
            for (int i = 0; i < allScreenshots.Count; i++)
            {
                if (allScreenshots[i] == _selectedScreenshots[_selectedScreenshots.Count - 1])
                    lastSelectedIndex = i;
                if (allScreenshots[i] == screenshotData)
                    currentIndex = i;
            }

            if (lastSelectedIndex >= 0 && currentIndex >= 0)
            {
                int start = Mathf.Min(lastSelectedIndex, currentIndex);
                int end = Mathf.Max(lastSelectedIndex, currentIndex);

                for (int i = start; i <= end; i++)
                {
                    if (!_selectedScreenshots.Contains(allScreenshots[i]))
                    {
                        _selectedScreenshots.Add(allScreenshots[i]);
                    }
                }
            }
        }
        else
        {
            _selectedScreenshots.Clear();
            _selectedScreenshots.Add(screenshotData);
        }

        UpdateThumbnailSelection();
    }

    private void UpdateThumbnailSelection()
    {
        var allThumbnails = _galleryContainer.Query<VisualElement>(className: "thumbnail-container").ToList();
        foreach (var thumbnail in allThumbnails)
        {
            var data = thumbnail.userData as ScreenshotManager.ScreenshotData;
            if (_selectedScreenshots.Contains(data))
            {
                thumbnail.AddToClassList("selected-thumbnail-container");
                thumbnail.style.backgroundColor = new Color(0.2f, 0.4f, 0.8f);
                thumbnail.style.borderTopWidth = 3;
                thumbnail.style.borderBottomWidth = 3;
                thumbnail.style.borderLeftWidth = 3;
                thumbnail.style.borderRightWidth = 3;
                thumbnail.style.borderTopColor = new Color(0.3f, 0.6f, 1f);
                thumbnail.style.borderBottomColor = new Color(0.3f, 0.6f, 1f);
                thumbnail.style.borderLeftColor = new Color(0.3f, 0.6f, 1f);
                thumbnail.style.borderRightColor = new Color(0.3f, 0.6f, 1f);
            }
            else
            {
                thumbnail.RemoveFromClassList("selected-thumbnail-container");
                thumbnail.style.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
                thumbnail.style.borderTopWidth = 2;
                thumbnail.style.borderBottomWidth = 2;
                thumbnail.style.borderLeftWidth = 2;
                thumbnail.style.borderRightWidth = 2;
                thumbnail.style.borderTopColor = new Color(0.22f, 0.25f, 0.32f);
                thumbnail.style.borderBottomColor = new Color(0.22f, 0.25f, 0.32f);
                thumbnail.style.borderLeftColor = new Color(0.22f, 0.25f, 0.32f);
                thumbnail.style.borderRightColor = new Color(0.22f, 0.25f, 0.32f);
            }
        }
    }

    private void AddDateHeader(DateTime date)
    {
        string dateFormat = _currentLanguage == Language.Chinese ? "yyyy年MM月dd日" : "MMMM dd, yyyy";
        Label dateHeader = new Label(date.ToString(dateFormat));
        dateHeader.AddToClassList("date-header");
        _galleryContainer.Add(dateHeader);
    }

    private VisualElement CreateThumbnailsGrid()
    {
        VisualElement grid = new VisualElement();
        grid.AddToClassList("thumbnail-grid");
        grid.style.flexDirection = FlexDirection.Row;
        grid.style.flexWrap = Wrap.Wrap;
        grid.style.justifyContent = Justify.FlexStart;
        grid.style.alignItems = Align.FlexStart;
        grid.style.alignContent = Align.FlexStart;
        return grid;
    }

    private void UpdateThumbnailSizes(float size)
    {
        _currentThumbnailSize = size;
        var allThumbnails = _galleryContainer.Query<VisualElement>(className: "thumbnail-container").ToList();
        foreach (var thumbnail in allThumbnails)
        {
            var data = thumbnail.userData as ScreenshotManager.ScreenshotData;
            thumbnail.style.height = size;
            thumbnail.style.marginRight = 8;
            thumbnail.style.marginBottom = 8;
            
            float aspectRatio = 16f / 9f;
            if (data != null && data.OriginalWidth > 0 && data.OriginalHeight > 0)
            {
                aspectRatio = (float)data.OriginalWidth / data.OriginalHeight;
            }
            else if (data != null && data.Thumbnail != null && data.Thumbnail.width > 0 && data.Thumbnail.height > 0)
            {
                aspectRatio = (float)data.Thumbnail.width / data.Thumbnail.height;
            }
            thumbnail.style.width = size * aspectRatio;
        }
    }

    private void OnThumbnailSizeChanged(ChangeEvent<float> evt)
    {
        UpdateThumbnailSizes(evt.newValue);
    }

    private void UpdateStats()
    {
        int count = _showFavoritesOnly 
            ? ScreenshotManager.Screenshots.Count(s => s.IsFavorite) 
            : ScreenshotManager.Screenshots.Count;
        string suffix = _showFavoritesOnly ? $" ({GetLocalizedString("Favorites")})" : "";
        _statsLabel.text = $"{GetLocalizedString("Total")} {count} {suffix}";
    }
    
    private void ToggleFavoriteFilter()
    {
        _showFavoritesOnly = !_showFavoritesOnly;
        UpdateFavoriteFilterButton();
        LoadAndDisplayScreenshots();
    }
    
    private void UpdateFavoriteFilterButton()
    {
        var starIcon = EditorGUIUtility.IconContent(_showFavoritesOnly ? "d_Favorite" : "d_Favorite");
        if (starIcon != null && starIcon.image != null)
        {
            _favoriteFilterBtn.style.backgroundImage = starIcon.image as Texture2D;
        }
        else
        {
            _favoriteFilterBtn.text = _showFavoritesOnly ? "★" : "☆";
        }
        _favoriteFilterBtn.style.backgroundColor = _showFavoritesOnly 
            ? new Color(0.8f, 0.6f, 0.2f, 0.5f) 
            : new Color(0.2f, 0.2f, 0.25f, 0.5f);
        _favoriteFilterBtn.tooltip = _showFavoritesOnly ? GetLocalizedString("Show All") : GetLocalizedString("Show Favorites");
    }
    
    private void ToggleFavorite(ScreenshotManager.ScreenshotData data, Button btn)
    {
        ScreenshotManager.ToggleFavorite(data);
        UpdateFavoriteButton(btn, data.IsFavorite);
        
        if (_showFavoritesOnly && !data.IsFavorite)
        {
            LoadAndDisplayScreenshots();
        }
    }
    
    private void UpdateFavoriteButton(Button btn, bool isFavorite)
    {
        var starIcon = EditorGUIUtility.IconContent(isFavorite ? "d_Favorite" : "d_Favorite");
        if (starIcon != null && starIcon.image != null)
        {
            btn.style.backgroundImage = starIcon.image as Texture2D;
        }
        else
        {
            btn.text = isFavorite ? "★" : "☆";
            btn.style.fontSize = 14;
        }
        btn.style.backgroundColor = isFavorite 
            ? new Color(0.9f, 0.7f, 0.2f, 0.9f) 
            : new Color(0.2f, 0.2f, 0.25f, 0.9f);
        btn.tooltip = isFavorite ? GetLocalizedString("Unfavorite") : GetLocalizedString("Favorite");
    }

    private void SelectCommonPath(string pathType)
    {
        string targetPath = "";
        
        switch (pathType)
        {
            case "Desktop":
                targetPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "UnityScreenshots");
                break;
            case "Pictures":
                targetPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "UnityScreenshots");
                break;
            case "Project":
                targetPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Screenshots");
                break;
        }
        
        if (!string.IsNullOrEmpty(targetPath))
        {
            if (!Directory.Exists(targetPath))
            {
                Directory.CreateDirectory(targetPath);
            }
            
            if (!ScreenshotManager.GetFolders().Contains(targetPath))
            {
                ScreenshotManager.AddFolder(targetPath);
                RefreshFolderDropdown();
            }
            
            _currentFolderPath = targetPath;
            EditorPrefs.SetString(CurrentFolderPrefKey, _currentFolderPath);
            _folderDropdown.value = targetPath;
            LoadAndDisplayScreenshots();
        }
    }

    private void OnFolderChanged(ChangeEvent<string> evt)
    {
        _currentFolderPath = evt.newValue;
        EditorPrefs.SetString(CurrentFolderPrefKey, _currentFolderPath);
        LoadAndDisplayScreenshots();
    }

    private string FormatFolderPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return GetLocalizedString("Select Folder") + "...";
        return new DirectoryInfo(path).Name;
    }

    private void AddFolder()
    {
        string path = EditorUtility.OpenFolderPanel(GetLocalizedString("Select Folder"), "", "");
        if (!string.IsNullOrEmpty(path))
        {
            ScreenshotManager.AddFolder(path);
            RefreshFolderDropdown();
            _currentFolderPath = path;
            EditorPrefs.SetString(CurrentFolderPrefKey, _currentFolderPath);
            LoadAndDisplayScreenshots();
        }
    }

    private void RemoveFolder()
    {
        if (ScreenshotManager.GetFolders().Count <= 1)
        {
            EditorUtility.DisplayDialog(GetLocalizedString("Tip"), GetLocalizedString("Keep One Folder"), GetLocalizedString("Confirm"));
            return;
        }
        ScreenshotManager.RemoveFolder(_currentFolderPath);
        RefreshFolderDropdown();
        _currentFolderPath = ScreenshotManager.GetFolders().FirstOrDefault();
        EditorPrefs.SetString(CurrentFolderPrefKey, _currentFolderPath);
        LoadAndDisplayScreenshots();
    }

    private void RefreshFolderDropdown()
    {
        _folderDropdown.choices = ScreenshotManager.GetFolders();
        _folderDropdown.value = _currentFolderPath;
    }

    private void OpenScreenshotFolder()
    {
        if (Directory.Exists(_currentFolderPath))
        {
            EditorUtility.RevealInFinder(_currentFolderPath);
        }
    }
    
    private void ClearCacheAndRefresh()
    {
        bool confirm = EditorUtility.DisplayDialog(
            GetLocalizedString("Clear Cache"),
            GetLocalizedString("Clear Cache Confirm"),
            GetLocalizedString("Confirm"), GetLocalizedString("Cancel")
        );
        
        if (confirm)
        {
            ScreenshotManager.ClearThumbnailCache();
            LoadAndDisplayScreenshots();
        }
    }

    private void ShowThumbnailContextMenu(MouseDownEvent evt, ScreenshotManager.ScreenshotData screenshotData)
    {
        var menu = new GenericMenu();
        
        menu.AddItem(new GUIContent(GetLocalizedString("Open Preview")), false, () => OpenPreview(screenshotData));
        menu.AddItem(new GUIContent(GetLocalizedString("Show in Folder")), false, () => {
            EditorUtility.RevealInFinder(screenshotData.FilePath);
        });
        menu.AddSeparator("");
        
        if (_selectedScreenshots.Count > 1)
        {
            menu.AddItem(new GUIContent($"{GetLocalizedString("Delete Selected")} {_selectedScreenshots.Count}"), false, DeleteSelectedScreenshots);
        }
        else
        {
            menu.AddItem(new GUIContent(GetLocalizedString("Delete")), false, () => DeleteScreenshot(screenshotData));
        }
        
        menu.ShowAsContext();
    }

    private void DeleteScreenshot(ScreenshotManager.ScreenshotData screenshotData)
    {
        if (screenshotData == null || !File.Exists(screenshotData.FilePath)) return;
        
        bool confirm = EditorUtility.DisplayDialog(
            GetLocalizedString("Confirm Delete"),
            $"{GetLocalizedString("Confirm Delete Single")}\n\n{Path.GetFileName(screenshotData.FilePath)}",
            GetLocalizedString("Delete"), GetLocalizedString("Cancel")
        );
        
        if (confirm)
        {
            try
            {
                File.Delete(screenshotData.FilePath);
                string metaPath = screenshotData.FilePath + ".meta";
                if (File.Exists(metaPath)) File.Delete(metaPath);
                LoadAndDisplayScreenshots();
            }
            catch (Exception e)
            {
                Debug.LogError($"Delete failed: {e.Message}");
            }
        }
    }

    private void DeleteSelectedScreenshots()
    {
        if (_selectedScreenshots.Count == 0) return;
        
        bool confirm = EditorUtility.DisplayDialog(
            GetLocalizedString("Confirm Delete"),
            $"{GetLocalizedString("Confirm Delete Multiple")}",
            GetLocalizedString("Delete"), GetLocalizedString("Cancel")
        );
        
        if (confirm)
        {
            int deletedCount = 0;
            foreach (var screenshot in _selectedScreenshots.ToList())
            {
                try
                {
                    if (File.Exists(screenshot.FilePath))
                    {
                        File.Delete(screenshot.FilePath);
                        string metaPath = screenshot.FilePath + ".meta";
                        if (File.Exists(metaPath)) File.Delete(metaPath);
                        deletedCount++;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"删除失败 {Path.GetFileName(screenshot.FilePath)}: {e.Message}");
                }
            }
            _selectedScreenshots.Clear();
            LoadAndDisplayScreenshots();
        }
    }

    private void AddNewScreenshotToView(string filePath)
    {
        if (!File.Exists(filePath)) return;
        
        var newScreenshot = ScreenshotManager.AddScreenshot(filePath);
        if (newScreenshot == null) return;
        
        var emptyLabel = _galleryContainer.Q<Label>(className: "empty-state");
        if (emptyLabel != null)
        {
            _galleryContainer.Remove(emptyLabel);
        }
        
        string dateFormat = _currentLanguage == Language.Chinese ? "yyyy年MM月dd日" : "MMMM dd, yyyy";
        var dateHeader = _galleryContainer.Query<Label>(className: "date-header")
            .Where(h => h.text == newScreenshot.CaptureTime.Date.ToString(dateFormat))
            .First();
        
        var grid = _galleryContainer.Q<VisualElement>(className: "thumbnail-grid");
        
        if (dateHeader == null)
        {
            AddDateHeader(newScreenshot.CaptureTime.Date);
            grid = CreateThumbnailsGrid();
            _galleryContainer.Add(grid);
        }
        else
        {
            grid = dateHeader.parent.Q<VisualElement>(className: "thumbnail-grid");
        }
        
        var thumbnailContainer = CreateThumbnailElement(newScreenshot);
        if (grid != null)
        {
            grid.Insert(0, thumbnailContainer);
        }
        
        UpdateStats();
    }

    #region Marquee Selection

    private void OnPointerDown(PointerDownEvent evt)
    {
        var clickedElement = evt.target as VisualElement;
        bool isClickOnThumbnail = false;
        while (clickedElement != null && clickedElement != _galleryContainer)
        {
            if (clickedElement.ClassListContains("thumbnail-container"))
            {
                isClickOnThumbnail = true;
                break;
            }
            clickedElement = clickedElement.parent;
        }

        if (isClickOnThumbnail) return;

        _dragStartPosition = _scrollView.WorldToLocal(evt.position);
        _selectionRect.style.left = _dragStartPosition.x;
        _selectionRect.style.top = _dragStartPosition.y;
        _selectionRect.style.width = 0;
        _selectionRect.style.height = 0;
        _selectionRect.style.display = DisplayStyle.Flex;
        _isDraggingSelectionRect = true;
        
        if (!evt.ctrlKey && !evt.shiftKey)
        {
            _selectedScreenshots.Clear();
            UpdateThumbnailSelection();
        }

        _galleryContainer.CapturePointer(evt.pointerId);
        evt.StopPropagation();
    }

    private void OnPointerMove(PointerMoveEvent evt)
    {
        if (_isDraggingSelectionRect && _galleryContainer.HasPointerCapture(evt.pointerId))
        {
            Vector2 currentMousePosition = _scrollView.WorldToLocal(evt.position);
            
            float left = Mathf.Min(_dragStartPosition.x, currentMousePosition.x);
            float top = Mathf.Min(_dragStartPosition.y, currentMousePosition.y);
            float width = Mathf.Abs(_dragStartPosition.x - currentMousePosition.x);
            float height = Mathf.Abs(_dragStartPosition.y - currentMousePosition.y);

            _selectionRect.style.left = left;
            _selectionRect.style.top = top;
            _selectionRect.style.width = width;
            _selectionRect.style.height = height;

            Vector2 galleryTopLeft = _scrollView.LocalToWorld(new Vector2(left, top));
            Vector2 galleryLocalTopLeft = _galleryContainer.WorldToLocal(galleryTopLeft);
            Rect galleryLocalRect = new Rect(galleryLocalTopLeft.x, galleryLocalTopLeft.y, width, height);
            
            UpdateSelectionWithRect(galleryLocalRect);
            evt.StopPropagation();
        }
    }

    private void OnPointerUp(PointerUpEvent evt)
    {
        if (_isDraggingSelectionRect && _galleryContainer.HasPointerCapture(evt.pointerId))
        {
            _isDraggingSelectionRect = false;
            _selectionRect.style.display = DisplayStyle.None;
            _galleryContainer.ReleasePointer(evt.pointerId);
            evt.StopPropagation();
        }
    }

    private void UpdateSelectionWithRect(Rect selectionRect)
    {
        var allThumbnails = _galleryContainer.Query<VisualElement>(className: "thumbnail-container").ToList();
        foreach (var thumbnail in allThumbnails)
        {
            var data = thumbnail.userData as ScreenshotManager.ScreenshotData;
            if (data == null) continue;
            
            Vector2 thumbPos = thumbnail.layout.position;
            Vector2 thumbSize = thumbnail.layout.size;
            Rect thumbRect = new Rect(thumbPos, thumbSize);
            
            if (selectionRect.Overlaps(thumbRect))
            {
                if (!_selectedScreenshots.Contains(data))
                {
                    _selectedScreenshots.Add(data);
                }
            }
            else
            {
                _selectedScreenshots.Remove(data);
            }
        }
        UpdateThumbnailSelection();
    }

    #endregion

    #region Drag and Drop

    private void OnDragUpdate(DragUpdatedEvent evt)
    {
        if (DragAndDrop.paths != null && DragAndDrop.paths.Length > 0)
        {
            bool hasValidFiles = DragAndDrop.paths.Any(p => 
                p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                p.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                p.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                p.EndsWith(".tga", StringComparison.OrdinalIgnoreCase) ||
                p.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase) ||
                p.EndsWith(".exr", StringComparison.OrdinalIgnoreCase));
            
            if (hasValidFiles)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            }
        }
    }

    private void OnDragPerform(DragPerformEvent evt)
    {
        if (DragAndDrop.paths != null && DragAndDrop.paths.Length > 0)
        {
            int copiedCount = 0;
            foreach (var sourcePath in DragAndDrop.paths)
            {
                string ext = Path.GetExtension(sourcePath).ToLower();
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tga" || ext == ".bmp" || ext == ".exr")
                {
                    try
                    {
                        string destPath = Path.Combine(_currentFolderPath, Path.GetFileName(sourcePath));
                        if (sourcePath != destPath)
                        {
                            File.Copy(sourcePath, destPath, true);
                        }
                        copiedCount++;
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"复制文件失败: {e.Message}");
                    }
                }
            }
            
            if (copiedCount > 0)
            {
                LoadAndDisplayScreenshots();
            }
        }
    }

    #endregion
    
    #region Localization
    
    private void InitializeLocalizedStrings()
    {
        _localizedStrings = new Dictionary<string, Dictionary<Language, string>>();
        
        AddLocalizedString("Gallery", "Screenshot Gallery", "截图图库");
        AddLocalizedString("Loading", "Loading...", "加载中...");
        AddLocalizedString("Total", "Total", "共");
        AddLocalizedString("Favorites", "Favorites", "收藏");
        AddLocalizedString("Folder", "Folder", "文件夹");
        AddLocalizedString("Size", "Size", "尺寸");
        AddLocalizedString("Refresh", "Refresh", "刷新");
        AddLocalizedString("Clear Cache", "Clear Cache", "清除缓存");
        AddLocalizedString("Open Folder", "Open Folder", "打开文件夹");
        AddLocalizedString("Add Folder", "Add Folder", "添加文件夹");
        AddLocalizedString("Remove Folder", "Remove Folder", "移除文件夹");
        AddLocalizedString("Desktop", "Desktop", "桌面");
        AddLocalizedString("Pictures", "Pictures", "图片");
        AddLocalizedString("Project", "Project", "项目");
        AddLocalizedString("Show Favorites", "Show Favorites", "显示收藏");
        AddLocalizedString("Show All", "Show All", "显示全部");
        AddLocalizedString("Favorite", "Favorite", "收藏");
        AddLocalizedString("Unfavorite", "Unfavorite", "取消收藏");
        AddLocalizedString("Zoom Preview", "Zoom Preview", "放大预览");
        AddLocalizedString("Close", "Close", "关闭");
        AddLocalizedString("Delete", "Delete", "删除");
        AddLocalizedString("Cancel", "Cancel", "取消");
        AddLocalizedString("Confirm", "Confirm", "确定");
        AddLocalizedString("Open Preview", "Open Preview", "打开预览");
        AddLocalizedString("Show in Folder", "Show in Folder", "在文件夹中显示");
        AddLocalizedString("Delete Selected", "Delete Selected", "删除选中的");
        AddLocalizedString("Confirm Delete", "Confirm Delete", "确认删除");
        AddLocalizedString("Confirm Delete Single", "Are you sure you want to delete this image?", "确定要删除这张图片吗？");
        AddLocalizedString("Confirm Delete Multiple", "Are you sure you want to delete selected images?", "确定要删除选中的图片吗？");
        AddLocalizedString("Clear Cache Confirm", "Are you sure you want to clear the thumbnail cache?\n\nThis will regenerate all thumbnails to maintain correct image proportions.", "确定要清除缩略图缓存吗？\n\n这将重新生成所有缩略图以保持正确的图片比例。");
        AddLocalizedString("No Screenshots", "No screenshots\n\nUse the screenshot tool to capture your first image!", "暂无截图\n\n开始游戏后使用截图工具拍摄第一张图片吧！");
        AddLocalizedString("No Favorites", "No favorites\n\nClick the star button on thumbnails to add favorites", "暂无收藏\n\n点击图片右下角的星标按钮添加收藏");
        AddLocalizedString("Select Folder", "Select Folder", "选择文件夹");
        AddLocalizedString("Language", "Language", "语言");
        AddLocalizedString("Tip", "Tip", "提示");
        AddLocalizedString("Keep One Folder", "At least one folder must be kept", "至少需要保留一个文件夹");
    }
    
    private void AddLocalizedString(string key, string english, string chinese)
    {
        _localizedStrings[key] = new Dictionary<Language, string>();
        _localizedStrings[key][Language.English] = english;
        _localizedStrings[key][Language.Chinese] = chinese;
    }
    
    private string GetLocalizedString(string key)
    {
        if (_localizedStrings.ContainsKey(key) && _localizedStrings[key].ContainsKey(_currentLanguage))
        {
            return _localizedStrings[key][_currentLanguage];
        }
        return key;
    }
    
    private void ToggleLanguage()
    {
        _currentLanguage = (_currentLanguage == Language.English) ? Language.Chinese : Language.English;
        EditorPrefs.SetInt("Screenshot_Language", (int)_currentLanguage);
        UpdateLanguageButton();
        RebuildUI();
    }
    
    private void UpdateLanguageButton()
    {
        if (_languageBtn != null)
        {
            _languageBtn.text = _currentLanguage == Language.English ? "EN" : "中文";
            _languageBtn.tooltip = GetLocalizedString("Language");
        }
    }
    
    private void RebuildUI()
    {
        UpdateWindowTitle();
        CreateGUI();
        LoadAndDisplayScreenshots();
    }
    
    #endregion
}


}