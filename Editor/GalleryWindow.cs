// File: Assets/Editor/ScreenshotGallery/GalleryWindow.cs
using UnityEngine;
using UnityEditor;
using UnityEditor.UIElements; // For UIElements related to Editor
using UnityEngine.UIElements; // For UIElements core functionalities
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;

public class GalleryWindow : EditorWindow
{
    // UIElements相关的成员
    private ScrollView _scrollView;
    private VisualElement _galleryContainer;
    private Image _largePreviewImage;
    private Label _largePreviewFileName;
    private Button _deleteButton;
    private List<ScreenshotManager.ScreenshotData> _selectedScreenshots = new List<ScreenshotManager.ScreenshotData>();
    private Texture2D _originalTexture;
    private Texture2D _processedTexture;
    
    // 新增UI成员
    private Label _statsLabel;
    private Label _previewTitle;
    private VisualElement _detailsPanel;
    private Label _fileNameLabel;
    private Label _fileSizeLabel;
    private Label _captureTimeLabel;
    private Label _resolutionLabel;

    // Multi-selection members
    private VisualElement _selectionRect;
    private Vector2 _dragStartPosition;
    private bool _isDraggingSelectionRect = false;
    private ScreenshotManager.ScreenshotData _lastClickedScreenshot;
    private List<Texture2D> _multiPreviewTextures = new List<Texture2D>();

    private bool _isInitialized = false;
    private Slider _sizeSlider;
    private float _currentThumbnailSize;
    private const string ThumbnailSizePrefKey = "ScreenshotGallery_ThumbnailSize";
    private DropdownField _folderDropdown;
    private string _currentFolderPath;
    private const string CurrentFolderPrefKey = "ScreenshotGallery_CurrentFolder";

    // [MenuItem("Tools/Screenshot Gallery")]
    public static void ShowWindow()
    {
        GalleryWindow window = GetWindow<GalleryWindow>("Screenshot Gallery");
        window.minSize = new Vector2(400, 400);
        window.maxSize = new Vector2(Screen.currentResolution.width, Screen.currentResolution.height);
    }

    private void OnEnable()
    {
        // 注册事件，当截图保存时刷新窗口
        ScreenshotTaker.OnScreenshotSaved += OnScreenshotSavedHandler;
        _currentThumbnailSize = EditorPrefs.GetFloat(ThumbnailSizePrefKey, 160f);
        _currentFolderPath = EditorPrefs.GetString(CurrentFolderPrefKey, ScreenshotManager.GetFolders().FirstOrDefault());
        CreateGUI();
        _isInitialized = false; // Reset on enable
    }

    private void OnFocus()
    {
        // Load screenshots when the window gets focus for the first time
        if (!_isInitialized)
        {
            LoadAndDisplayScreenshots();
            _isInitialized = true;
        }
    }

    private void OnDisable()
    {
        // 取消注册事件，避免内存泄露
        ScreenshotTaker.OnScreenshotSaved -= OnScreenshotSavedHandler;
        EditorPrefs.SetFloat(ThumbnailSizePrefKey, _currentThumbnailSize);
        EditorPrefs.SetString(CurrentFolderPrefKey, _currentFolderPath);
        
        // 清理纹理资源
        CleanupTextures();
        
        // 清理截图管理器资源
        ScreenshotManager.Dispose();
    }

    private void OnScreenshotSavedHandler(string filePath)
    {
        // 当有新的截图保存时，增量添加
        UnityEngine.Debug.Log("GalleryWindow: Received new screenshot notification. Adding incrementally...");
        AddNewScreenshotToView(filePath);
    }

    private void CreateGUI()
    {
        VisualElement root = rootVisualElement;
        root.Clear();

        // 加载现代化样式表
        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ThirdParty/Model/ScreenshotGallery/Editor/GalleryStyles.uss");
        if (styleSheet != null)
        {
            root.styleSheets.Add(styleSheet);
        }

        root.AddToClassList("main-layout");

        var splitView = new TwoPaneSplitView(0, 350, TwoPaneSplitViewOrientation.Horizontal);
        root.Add(splitView);

        // --- 左侧：截图缩略图列表 ---
        VisualElement leftPanel = new VisualElement();
        leftPanel.style.minWidth = 250;
        splitView.Add(leftPanel);

        // 注册外部文件拖拽事件
        leftPanel.RegisterCallback<DragUpdatedEvent>(OnDragUpdate);
        leftPanel.RegisterCallback<DragPerformEvent>(OnDragPerform);

        // 标题区域
        VisualElement header = new VisualElement();
        header.AddToClassList("card-header");
        leftPanel.Add(header);

        Label titleLabel = new Label("📸 截图图库");
        titleLabel.AddToClassList("card-header");
        header.Add(titleLabel);

        // 统计信息
        _statsLabel = new Label("加载中...");
        _statsLabel.AddToClassList("info-label");
        header.Add(_statsLabel);
        
        // 支持格式提示
        Label formatLabel = new Label("支持格式: PNG, JPG, TGA, BMP, EXR, GIF");
        formatLabel.AddToClassList("info-label");
        formatLabel.style.fontSize = 11;
        formatLabel.style.opacity = 0.7f;
        header.Add(formatLabel);

        // 文件夹管理
        VisualElement folderManagementContainer = new VisualElement();
        folderManagementContainer.AddToClassList("folder-management-container");
        leftPanel.Add(folderManagementContainer);

        _folderDropdown = new DropdownField("文件夹", ScreenshotManager.GetFolders(), _currentFolderPath);
        _folderDropdown.RegisterValueChangedCallback(OnFolderChanged);
        _folderDropdown.formatSelectedValueCallback = FormatFolderPath;
        _folderDropdown.formatListItemCallback = FormatFolderPath;
        _folderDropdown.style.flexGrow = 1;
        folderManagementContainer.Add(_folderDropdown);

        VisualElement folderButtons = new VisualElement { style = { flexDirection = FlexDirection.Row } };
        folderManagementContainer.Add(folderButtons);

        Button addFolderButton = new Button(AddFolder) { tooltip = "添加文件夹" };
        addFolderButton.Add(new Image { image = EditorGUIUtility.IconContent("d_Toolbar Plus").image, scaleMode = ScaleMode.ScaleToFit });
        addFolderButton.AddToClassList("folder-button");
        folderButtons.Add(addFolderButton);

        Button removeFolderButton = new Button(RemoveFolder) { tooltip = "移除当前文件夹" };
        removeFolderButton.Add(new Image { image = EditorGUIUtility.IconContent("d_Toolbar Minus").image, scaleMode = ScaleMode.ScaleToFit });
        removeFolderButton.AddToClassList("folder-button");
        folderButtons.Add(removeFolderButton);

        // 尺寸调整滑块
        VisualElement sliderContainer = new VisualElement();
        sliderContainer.AddToClassList("slider-container");
        leftPanel.Add(sliderContainer);

        Label sizeLabel = new Label("缩略图尺寸");
        sizeLabel.AddToClassList("info-label");
        sliderContainer.Add(sizeLabel);

        _sizeSlider = new Slider(80, 320) { value = _currentThumbnailSize };
        _sizeSlider.RegisterValueChangedCallback(OnThumbnailSizeChanged);
        _sizeSlider.AddToClassList("size-slider");
        sliderContainer.Add(_sizeSlider);

        // 操作按钮区域
        VisualElement buttonContainer = new VisualElement();
        buttonContainer.style.flexDirection = FlexDirection.Row;
        buttonContainer.style.paddingLeft = 16;
        buttonContainer.style.paddingRight = 16;
        buttonContainer.style.paddingTop = 12;
        buttonContainer.style.paddingBottom = 12;
        buttonContainer.style.borderBottomWidth = 1;
        buttonContainer.style.borderBottomColor = new Color(0.24f, 0.24f, 0.24f);
        leftPanel.Add(buttonContainer);

        Button refreshButton = new Button(LoadAndDisplayScreenshots);
        refreshButton.style.flexDirection = FlexDirection.Row;
        refreshButton.style.alignItems = Align.Center;
        refreshButton.style.justifyContent = Justify.Center;
        refreshButton.Add(new Image { image = EditorGUIUtility.IconContent("d_Refresh").image, scaleMode = ScaleMode.ScaleToFit });
        refreshButton.Add(new Label(" 刷新"));
        refreshButton.AddToClassList("action-button");
        refreshButton.style.flexGrow = 1;
        buttonContainer.Add(refreshButton);

        Button openFolderButton = new Button(OpenScreenshotFolder);
        openFolderButton.style.flexDirection = FlexDirection.Row;
        openFolderButton.style.alignItems = Align.Center;
        openFolderButton.style.justifyContent = Justify.Center;
        openFolderButton.Add(new Image { image = EditorGUIUtility.IconContent("d_FolderOpened").image, scaleMode = ScaleMode.ScaleToFit });
        openFolderButton.Add(new Label(" 打开文件夹"));
        openFolderButton.AddToClassList("action-button");
        openFolderButton.style.flexGrow = 1;
        buttonContainer.Add(openFolderButton);

        // 截图列表
        _scrollView = new ScrollView(ScrollViewMode.Vertical);
        _scrollView.style.flexGrow = 1;
        _scrollView.style.paddingTop = 8;
        _scrollView.style.paddingBottom = 8;
        leftPanel.Add(_scrollView);

        _galleryContainer = new VisualElement();
        _galleryContainer.AddToClassList("gallery-container");
        _scrollView.Add(_galleryContainer);

        // Register pointer events for marquee selection on the container
        _galleryContainer.RegisterCallback<PointerDownEvent>(OnPointerDown);
        _galleryContainer.RegisterCallback<PointerMoveEvent>(OnPointerMove);
        _galleryContainer.RegisterCallback<PointerUpEvent>(OnPointerUp);

        // Add selection rectangle for marquee select
        // Add it to scrollView instead of _galleryContainer to ensure it's on top
        _selectionRect = new VisualElement();
        _selectionRect.AddToClassList("selection-rect");
        _selectionRect.style.display = DisplayStyle.None; // Initially hidden
        _selectionRect.style.position = Position.Absolute; // Ensure absolute positioning
        _scrollView.Add(_selectionRect);

        // --- 右侧：大图预览和详情 ---
        VisualElement rightPanel = new VisualElement();
        rightPanel.AddToClassList("content-area");
        splitView.Add(rightPanel);

        // 预览标题
        VisualElement previewHeader = new VisualElement();
        previewHeader.AddToClassList("card-header");
        previewHeader.style.flexDirection = FlexDirection.Row;
        previewHeader.style.justifyContent = Justify.SpaceBetween;
        previewHeader.style.alignItems = Align.Center;
        rightPanel.Add(previewHeader);

        _previewTitle = new Label("📷 图片预览");
        _previewTitle.AddToClassList("card-header");
        _previewTitle.style.borderBottomWidth = 0; // Remove border from title
        _previewTitle.style.marginBottom = 0; // Remove margin from title
        previewHeader.Add(_previewTitle);

        _deleteButton = new Button(OnDeleteButtonClicked)
        {
            tooltip = "删除截图"
        };
        _deleteButton.Add(new Image { image = EditorGUIUtility.IconContent("d_TreeEditor.Trash").image, scaleMode = ScaleMode.ScaleToFit });
        _deleteButton.AddToClassList("delete-button-icon");
        _deleteButton.SetEnabled(false);
        previewHeader.Add(_deleteButton);

        // 预览区域
        _largePreviewImage = new Image();
        _largePreviewImage.AddToClassList("large-preview-image");
        _largePreviewImage.style.flexGrow = 1;
        rightPanel.Add(_largePreviewImage);

        // 预览说明
        Label previewHint = new Label("点击左侧缩略图查看大图");
        previewHint.style.fontSize = 12;
        previewHint.style.color = new Color(0.6f, 0.6f, 0.6f);
        previewHint.style.paddingTop = 8;
        previewHint.style.paddingBottom = 8;
        previewHint.style.unityTextAlign = TextAnchor.MiddleCenter;
        rightPanel.Add(previewHint);

        // 顶部图标按钮区域
        VisualElement iconButtonsContainer = new VisualElement();
        iconButtonsContainer.style.flexDirection = FlexDirection.Row;
        iconButtonsContainer.style.justifyContent = Justify.FlexEnd;
        iconButtonsContainer.style.paddingTop = 8;
        iconButtonsContainer.style.paddingBottom = 8;
        iconButtonsContainer.style.paddingRight = 8;
        rightPanel.Add(iconButtonsContainer);

        Button grayscaleIconButton = new Button(() => ConvertToGrayscale())
        {
            text = "B/W",
            tooltip = "将图片转换为黑白效果"
        };
        grayscaleIconButton.AddToClassList("icon-button");
        grayscaleIconButton.style.width = 40;
        grayscaleIconButton.style.height = 40;
        grayscaleIconButton.style.marginLeft = 4;
        grayscaleIconButton.style.fontSize = 11;
        iconButtonsContainer.Add(grayscaleIconButton);

        Button resetIconButton = new Button(() => ResetOriginalImage())
        {
            tooltip = "恢复原始图片"
        };
        resetIconButton.Add(new Image { image = EditorGUIUtility.IconContent("d_preAudioLoopOff").image, scaleMode = ScaleMode.ScaleToFit });
        resetIconButton.AddToClassList("icon-button");
        resetIconButton.style.width = 40;
        resetIconButton.style.height = 40;
        resetIconButton.style.marginLeft = 4;
        iconButtonsContainer.Add(resetIconButton);

        // 详情面板
        _detailsPanel = new VisualElement();
        _detailsPanel.AddToClassList("card");
        _detailsPanel.style.display = DisplayStyle.None;
        rightPanel.Add(_detailsPanel);

        // 文件信息
        _fileNameLabel = new Label();
        _fileNameLabel.AddToClassList("info-value");
        _detailsPanel.Add(new Label("文件名:"));
        _detailsPanel.Add(_fileNameLabel);

        _fileSizeLabel = new Label();
        _fileSizeLabel.AddToClassList("info-value");
        _detailsPanel.Add(new Label("文件大小:"));
        _detailsPanel.Add(_fileSizeLabel);

        _captureTimeLabel = new Label();
        _captureTimeLabel.AddToClassList("info-value");
        _detailsPanel.Add(new Label("拍摄时间:"));
        _detailsPanel.Add(_captureTimeLabel);

        _resolutionLabel = new Label();
        _resolutionLabel.AddToClassList("info-value");
        _detailsPanel.Add(new Label("分辨率:"));
        _detailsPanel.Add(_resolutionLabel);

    }

    private void LoadAndDisplayScreenshots()
    {
        _galleryContainer.Clear();
        _selectedScreenshots.Clear();
        _largePreviewImage.image = null;
        _previewTitle.text = "📷 图片预览";
        _deleteButton.SetEnabled(false);
        _detailsPanel.style.display = DisplayStyle.None;

        ScreenshotManager.LoadAllScreenshots(_currentFolderPath, () =>
        {
            UpdateStats();

            if (ScreenshotManager.Screenshots.Count == 0)
            {
                var emptyLabel = new Label("📷 缩略图区域\n\n暂无截图，开始游戏后使用截图工具拍摄第一张图片吧！");
                emptyLabel.AddToClassList("empty-state");
                _galleryContainer.Add(emptyLabel);
                return;
            }

            var groupedScreenshots = ScreenshotManager.Screenshots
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

        Image thumbnailImage = new Image 
        { 
            image = screenshotData.Thumbnail,
            scaleMode = ScaleMode.ScaleToFit 
        };
        thumbnailImage.AddToClassList("thumbnail-image");
        thumbnailContainer.Add(thumbnailImage);
        
        // 初始化时设置正确的尺寸和比例
        if (screenshotData.Thumbnail != null)
        {
            float aspectRatio = (float)screenshotData.Thumbnail.width / screenshotData.Thumbnail.height;
            if (aspectRatio > 0 && !float.IsInfinity(aspectRatio) && !float.IsNaN(aspectRatio))
            {
                thumbnailContainer.style.width = _currentThumbnailSize;
                thumbnailContainer.style.height = _currentThumbnailSize / aspectRatio;
                thumbnailImage.style.width = Length.Percent(100);
                thumbnailImage.style.height = Length.Percent(100);
            }
            else
            {
                // 如果宽高比无效，使用默认方形
                thumbnailContainer.style.width = _currentThumbnailSize;
                thumbnailContainer.style.height = _currentThumbnailSize;
            }
        }

        thumbnailContainer.RegisterCallback<MouseEnterEvent>(evt =>
        {
            var data = thumbnailContainer.userData as ScreenshotManager.ScreenshotData;
            if (!_selectedScreenshots.Contains(data))
            {
                thumbnailContainer.style.backgroundColor = new Color(0.3f, 0.3f, 0.3f);
            }
        });

        thumbnailContainer.RegisterCallback<MouseLeaveEvent>(evt =>
        {
            var data = thumbnailContainer.userData as ScreenshotManager.ScreenshotData;
            if (!_selectedScreenshots.Contains(data))
            {
                thumbnailContainer.style.backgroundColor = new Color(0.15f, 0.15f, 0.15f);
            }
        });

        thumbnailContainer.RegisterCallback<MouseDownEvent>(evt =>
        {
            var screenshotData = thumbnailContainer.userData as ScreenshotManager.ScreenshotData;
            if (evt.button == 0) // 左键点击
            {
                HandleSelection(screenshotData, evt.ctrlKey || evt.commandKey, evt.shiftKey);
                
                // 仅在单选时开始拖拽
                if (_selectedScreenshots.Count == 1)
                {
                    StartDragOperation(screenshotData, evt.mousePosition);
                }
                evt.StopPropagation();
            }
            else if (evt.button == 1) // 右键点击
            {
                // 如果右键点击的对象不在当前选择中，则只选择它
                if (!_selectedScreenshots.Contains(screenshotData))
                {
                    _selectedScreenshots.Clear();
                    _selectedScreenshots.Add(screenshotData);
                    UpdateRightPanel();
                    UpdateThumbnailSelection();
                }
                ShowThumbnailContextMenu(evt, screenshotData);
            }
        });

        // 添加拖拽事件处理
        thumbnailContainer.RegisterCallback<DragPerformEvent>(evt =>
        {
            // 处理拖拽完成事件
            evt.StopPropagation();
        });

        thumbnailContainer.RegisterCallback<DragExitedEvent>(evt =>
        {
            // 处理拖拽退出事件
            evt.StopPropagation();
        });

        return thumbnailContainer;
    }

    /// <summary>
    /// 开始拖拽操作，将截图文件拖拽到Project窗口创建资产
    /// </summary>
    private void StartDragOperation(ScreenshotManager.ScreenshotData screenshotData, Vector2 mousePosition)
    {
        if (screenshotData == null || !File.Exists(screenshotData.FilePath))
        {
            UnityEngine.Debug.LogWarning("Drag canceled: Screenshot data is null or file does not exist.");
            return;
        }

        try
        {
            // 准备拖拽操作
            DragAndDrop.PrepareStartDrag();

            // 仅设置文件路径，以支持拖拽到Project窗口创建新资产
            DragAndDrop.paths = new string[] { screenshotData.FilePath };
            DragAndDrop.objectReferences = new UnityEngine.Object[0]; // 明确清空对象引用

            // 设置拖拽的视觉效果和标题
            string dragTitle = Path.GetFileName(screenshotData.FilePath);
            DragAndDrop.StartDrag(dragTitle);
            
            UnityEngine.Debug.Log($"开始拖拽文件: {dragTitle}");
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"拖拽操作失败: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private void AddNewScreenshotToView(string filePath)
    {
        ScreenshotManager.AddNewScreenshot(filePath);
        var newData = ScreenshotManager.Screenshots.FirstOrDefault(s => s.FilePath == filePath);

        if (newData != null)
        {
            // 移除空状态提示
            var emptyLabel = _galleryContainer.Q<Label>(className: "empty-state");
            if (emptyLabel != null)
            {
                _galleryContainer.Remove(emptyLabel);
            }

            // 检查是否需要新的日期头
            var dateString = newData.CaptureTime.Date.ToString("yyyy-MM-dd");
            var dateHeader = _galleryContainer.Query<Label>(className: "date-header")
                .Where(l => l.text == dateString)
                .First();
            
            if (dateHeader == null)
            {
                AddDateHeader(newData.CaptureTime.Date, true);
            }

            // 找到或创建对应的网格
            var grid = _galleryContainer.Q<VisualElement>(className: "thumbnail-grid");
            if (grid == null)
            {
                grid = CreateThumbnailsGrid();
                _galleryContainer.Insert(1, grid); // 插入到日期头之后
            }

            var thumbnailElement = CreateThumbnailElement(newData);
            grid.Insert(0, thumbnailElement); // 插入到网格最前面
            UpdateThumbnailSizes(_currentThumbnailSize);
            UpdateStats();
        }
    }

    private void AddDateHeader(System.DateTime date, bool atTop = false)
    {
        Label dateHeader = new Label(date.ToString("yyyy-MM-dd"));
        dateHeader.AddToClassList("date-header");
        if (atTop)
            _galleryContainer.Insert(0, dateHeader);
        else
            _galleryContainer.Add(dateHeader);
    }

    private VisualElement CreateThumbnailsGrid()
    {
        VisualElement thumbnailsGrid = new VisualElement();
        thumbnailsGrid.AddToClassList("thumbnail-grid");
        return thumbnailsGrid;
    }

    private void HandleSelection(ScreenshotManager.ScreenshotData clickedData, bool isCtrlOrCmd, bool isShift)
    {
        if (isShift && _lastClickedScreenshot != null && _selectedScreenshots.Count > 0)
        {
            var allThumbnails = _galleryContainer.Query<VisualElement>(className: "thumbnail-container").ToList();
            var allData = allThumbnails.Select(t => t.userData as ScreenshotManager.ScreenshotData).ToList();

            int lastClickedIndex = allData.IndexOf(_lastClickedScreenshot);
            int clickedIndex = allData.IndexOf(clickedData);

            if (lastClickedIndex != -1 && clickedIndex != -1)
            {
                if (!isCtrlOrCmd)
                {
                    _selectedScreenshots.Clear();
                }

                int startIndex = Mathf.Min(lastClickedIndex, clickedIndex);
                int endIndex = Mathf.Max(lastClickedIndex, clickedIndex);

                for (int i = startIndex; i <= endIndex; i++)
                {
                    if (!_selectedScreenshots.Contains(allData[i]))
                    {
                        _selectedScreenshots.Add(allData[i]);
                    }
                }
            }
        }
        else if (isCtrlOrCmd)
        {
            if (_selectedScreenshots.Contains(clickedData))
            {
                _selectedScreenshots.Remove(clickedData);
            }
            else
            {
                _selectedScreenshots.Add(clickedData);
            }
            _lastClickedScreenshot = clickedData;
        }
        else
        {
            _selectedScreenshots.Clear();
            _selectedScreenshots.Add(clickedData);
            _lastClickedScreenshot = clickedData;
        }

        UpdateRightPanel();
        UpdateThumbnailSelection();
    }

    private void UpdateRightPanel()
    {
        var rightPanel = _largePreviewImage.parent;
        var multiPreviewContainer = rightPanel.Q<ScrollView>("multi-preview-container");

        if (_selectedScreenshots.Count > 1)
        {
            // Multi-selection view
            CleanupTextures();
            _largePreviewImage.image = null;
            _largePreviewImage.style.display = DisplayStyle.None;
            _detailsPanel.style.display = DisplayStyle.None;

            if (multiPreviewContainer == null)
            {
                multiPreviewContainer = new ScrollView { name = "multi-preview-container" };
                multiPreviewContainer.AddToClassList("multi-preview-container");
                rightPanel.Insert(1, multiPreviewContainer); // Insert after header
            }
            multiPreviewContainer.Clear();
            multiPreviewContainer.style.display = DisplayStyle.Flex;

            var imageContainer = new VisualElement();
            imageContainer.AddToClassList("multi-preview-list");
            multiPreviewContainer.Add(imageContainer);

            foreach (var screenshot in _selectedScreenshots.OrderBy(s => s.CaptureTime))
            {
                var newTex = ScreenshotManager.LoadImageFromFile(screenshot.FilePath);
                if (newTex != null)
                {
                    _multiPreviewTextures.Add(newTex); // Track for cleanup
                    
                    // Calculate aspect ratio to set appropriate size
                    float aspectRatio = (float)newTex.width / newTex.height;
                    float maxWidth = 800f; // Maximum width for preview images
                    float maxHeight = 400f; // Maximum height for preview images
                    
                    float width, height;
                    if (aspectRatio > maxWidth / maxHeight)
                    {
                        // Image is wider, constrain by width
                        width = maxWidth;
                        height = maxWidth / aspectRatio;
                    }
                    else
                    {
                        // Image is taller, constrain by height
                        height = maxHeight;
                        width = maxHeight * aspectRatio;
                    }
                    
                    var previewImage = new Image
                    {
                        image = newTex,
                        scaleMode = ScaleMode.ScaleToFit
                    };
                    previewImage.AddToClassList("multi-preview-item-large");
                    previewImage.style.width = width;
                    previewImage.style.height = height;
                    imageContainer.Add(previewImage);
                }
            }

            _previewTitle.text = $"已选择 {_selectedScreenshots.Count} 张图片";
            _deleteButton.SetEnabled(true);
            _deleteButton.tooltip = $"删除选中的 {_selectedScreenshots.Count} 张图片";
        }
        else if (_selectedScreenshots.Count == 1)
        {
            // Single selection view
            if (multiPreviewContainer != null)
            {
                multiPreviewContainer.style.display = DisplayStyle.None;
            }
            _largePreviewImage.style.display = DisplayStyle.Flex;
            DisplaySingleScreenshotDetails(_selectedScreenshots[0]);
        }
        else
        {
            // No selection view
            if (multiPreviewContainer != null)
            {
                multiPreviewContainer.style.display = DisplayStyle.None;
            }
            CleanupTextures();
            _largePreviewImage.image = null;
            _largePreviewImage.style.display = DisplayStyle.Flex;
            _detailsPanel.style.display = DisplayStyle.None;
            _previewTitle.text = "📷 图片预览";
            _deleteButton.SetEnabled(false);
        }
    }

    private void DisplaySingleScreenshotDetails(ScreenshotManager.ScreenshotData screenshotData)
    {
        if (screenshotData == null) return;
        
        // 清理之前的预览图和纹理
        CleanupTextures();
        
        try
        {
            Texture2D newTexture = ScreenshotManager.LoadImageFromFile(screenshotData.FilePath);
            if (newTexture != null)
            {
                _originalTexture = newTexture;
                _processedTexture = null;
                _largePreviewImage.image = newTexture;
                _previewTitle.text = Path.GetFileName(screenshotData.FilePath);
                _deleteButton.SetEnabled(true);

                // 显示详情面板
                _detailsPanel.style.display = DisplayStyle.Flex;

                // 更新详细信息
                _fileNameLabel.text = Path.GetFileName(screenshotData.FilePath);

                // 获取文件大小
                FileInfo fileInfo = new FileInfo(screenshotData.FilePath);
                _fileSizeLabel.text = FormatFileSize(fileInfo.Length);

                // 拍摄时间
                _captureTimeLabel.text = screenshotData.CaptureTime.ToString("yyyy-MM-dd HH:mm:ss");

                // 分辨率 - 使用已加载的纹理
                _resolutionLabel.text = $"{newTexture.width} × {newTexture.height}";
            }
            else
            {
                _previewTitle.text = "加载失败";
                _deleteButton.SetEnabled(false);
                _detailsPanel.style.display = DisplayStyle.None;
            }

            // 更新缩略图选中状态
            UpdateThumbnailSelection();
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error selecting screenshot: {ex.Message}");
            _previewTitle.text = "加载错误";
            _deleteButton.SetEnabled(false);
            _detailsPanel.style.display = DisplayStyle.None;
        }
    }

    private void ConvertToGrayscale()
    {
        if (_originalTexture == null || _selectedScreenshots.Count != 1)
            return;

        try
        {
            Texture2D readableTexture = _originalTexture;
            
            // 检查纹理是否可读
            if (!_originalTexture.isReadable)
            {
                // 创建可读的纹理副本
                readableTexture = new Texture2D(_originalTexture.width, _originalTexture.height, TextureFormat.RGBA32, false);
                
                // 复制像素数据
                RenderTexture rt = RenderTexture.GetTemporary(_originalTexture.width, _originalTexture.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(_originalTexture, rt);
                RenderTexture.active = rt;
                
                readableTexture.ReadPixels(new Rect(0, 0, _originalTexture.width, _originalTexture.height), 0, 0);
                readableTexture.Apply();
                
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
            }

            // 清理之前的处理纹理
            if (_processedTexture != null && _processedTexture != _originalTexture)
            {
                UnityEngine.Object.DestroyImmediate(_processedTexture);
            }

            // 创建新的灰度纹理
            _processedTexture = new Texture2D(readableTexture.width, readableTexture.height, TextureFormat.RGBA32, false);
            
            // 获取原始像素
            Color[] pixels = readableTexture.GetPixels();
            Color[] grayscalePixels = new Color[pixels.Length];

            // 转换为灰度
            for (int i = 0; i < pixels.Length; i++)
            {
                float grayValue = pixels[i].grayscale;
                grayscalePixels[i] = new Color(grayValue, grayValue, grayValue, pixels[i].a);
            }

            // 应用灰度像素
            _processedTexture.SetPixels(grayscalePixels);
            _processedTexture.Apply();

            // 更新显示
            _largePreviewImage.image = _processedTexture;
            
            // 清理临时可读纹理
            if (readableTexture != _originalTexture)
            {
                UnityEngine.Object.DestroyImmediate(readableTexture);
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error converting to grayscale: {ex.Message}");
        }
    }

    private void ResetOriginalImage()
    {
        if (_originalTexture != null)
        {
            // 清理处理纹理
            if (_processedTexture != null && _processedTexture != _originalTexture)
            {
                UnityEngine.Object.DestroyImmediate(_processedTexture);
            }

            _processedTexture = null;
            _largePreviewImage.image = _originalTexture;
        }
    }

    private void CleanupTextures()
    {
        if (_largePreviewImage.image != null)
        {
            var oldTexture = _largePreviewImage.image as Texture2D;
            if (oldTexture != null)
            {
                UnityEngine.Object.DestroyImmediate(oldTexture);
            }
            _largePreviewImage.image = null;
        }

        if (_originalTexture != null)
        {
            UnityEngine.Object.DestroyImmediate(_originalTexture);
            _originalTexture = null;
        }

        if (_processedTexture != null && _processedTexture != _originalTexture)
        {
            UnityEngine.Object.DestroyImmediate(_processedTexture);
            _processedTexture = null;
        }

        foreach (var tex in _multiPreviewTextures)
        {
            if (tex != null)
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
        _multiPreviewTextures.Clear();
    }

    /// <summary>
    /// 创建适合拖拽的纹理副本
    /// </summary>
    private Texture2D CreateDraggableTexture(Texture2D sourceTexture)
    {
        if (sourceTexture == null) return null;

        try
        {
            // 创建新的纹理副本
            Texture2D draggableTexture = new Texture2D(sourceTexture.width, sourceTexture.height, TextureFormat.RGBA32, false);
            
            // 复制像素数据
            RenderTexture rt = RenderTexture.GetTemporary(sourceTexture.width, sourceTexture.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(sourceTexture, rt);
            RenderTexture.active = rt;
            draggableTexture.ReadPixels(new Rect(0, 0, sourceTexture.width, sourceTexture.height), 0, 0);
            draggableTexture.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            
            // 设置适合拖拽的属性
            draggableTexture.name = sourceTexture.name + "_Draggable";
            draggableTexture.filterMode = FilterMode.Bilinear;
            draggableTexture.wrapMode = TextureWrapMode.Clamp;
            
            // 隐藏在Hierarchy中，避免混乱
            draggableTexture.hideFlags = HideFlags.HideAndDontSave;
            
            return draggableTexture;
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"创建可拖拽纹理失败: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 验证纹理是否适合拖拽操作
    /// </summary>
    private bool IsTextureSuitableForDrag(Texture2D texture)
    {
        if (texture == null) return false;
        
        // 检查纹理尺寸
        if (texture.width <= 0 || texture.height <= 0)
        {
            UnityEngine.Debug.LogWarning("纹理尺寸无效，无法拖拽");
            return false;
        }
        
        // 检查纹理是否过大
        const int maxDragSize = 8192; // 拖拽纹理的最大尺寸
        if (texture.width > maxDragSize || texture.height > maxDragSize)
        {
            UnityEngine.Debug.LogWarning($"纹理尺寸过大 ({texture.width}x{texture.height})，可能影响拖拽性能");
        }
        
        return true;
    }

    private void ShowThumbnailContextMenu(MouseDownEvent evt, ScreenshotManager.ScreenshotData screenshotData)
    {
        if (screenshotData == null) return;

        var menu = new GenericMenu();
        
        // 删除图片
        menu.AddItem(new GUIContent("删除图片"), false, () => 
        {
            DeleteScreenshot(screenshotData);
        });
        
        // 在资源管理器中打开
        menu.AddItem(new GUIContent("在资源管理器中打开"), false, () => 
        {
            string folderPath = Path.GetDirectoryName(screenshotData.FilePath);
            if (Directory.Exists(folderPath))
            {
                EditorUtility.RevealInFinder(screenshotData.FilePath);
            }
        });
        
        // 复制文件路径
        menu.AddItem(new GUIContent("复制文件路径"), false, () => 
        {
            EditorGUIUtility.systemCopyBuffer = screenshotData.FilePath;
        });
        
        // 复制文件名
        menu.AddItem(new GUIContent("复制文件名"), false, () => 
        {
            EditorGUIUtility.systemCopyBuffer = Path.GetFileName(screenshotData.FilePath);
        });

        // 批量删除
        if (_selectedScreenshots.Count > 1)
        {
            menu.AddItem(new GUIContent($"删除选中的 {_selectedScreenshots.Count} 张图片"), false, () => 
            {
                DeleteSelectedScreenshots();
            });
        }
        
        // 重命名
        menu.AddItem(new GUIContent("重命名..."), false, () => 
        {
            RenameScreenshot(screenshotData);
        });
        
        // 打开图片
        menu.AddItem(new GUIContent("打开图片"), false, () => 
        {
            if (File.Exists(screenshotData.FilePath))
            {
                System.Diagnostics.Process.Start(screenshotData.FilePath);
            }
        });
        
        // 显示图片属性
        menu.AddItem(new GUIContent("属性"), false, () => 
        {
            ShowScreenshotProperties(screenshotData);
        });

        menu.ShowAsContext();
        evt.StopPropagation();
    }

    private void DeleteScreenshot(ScreenshotManager.ScreenshotData screenshotData)
    {
        if (screenshotData == null) return;

        bool confirmDelete = EditorUtility.DisplayDialog(
            "确认删除",
            $"确定要删除图片 \"{Path.GetFileName(screenshotData.FilePath)}\" 吗？\n此操作无法撤销。",
            "删除",
            "取消"
        );

        if (confirmDelete)
        {
            try
            {
                // 从UI中移除
                var elementToRemove = _galleryContainer.Query<VisualElement>()
                    .Where(ve => ve.userData == screenshotData)
                    .First();
                
                if (elementToRemove != null)
                {
                    var parentGrid = elementToRemove.parent;
                    parentGrid.Remove(elementToRemove);
                    // 如果网格空了，也移除它和它的日期头
                    if (parentGrid.childCount == 0)
                    {
                        var header = parentGrid.parent.Q<Label>(className: "date-header");
                        if(header != null) header.parent.Remove(header);
                        parentGrid.parent.Remove(parentGrid);
                    }
                }

                // 从管理器删除
                ScreenshotManager.DeleteScreenshot(screenshotData);

                // 如果删除的是当前选中的图片，从选择中移除
                if (_selectedScreenshots.Contains(screenshotData))
                {
                    _selectedScreenshots.Remove(screenshotData);
                }
                
                UpdateRightPanel();
                UpdateStats();

                if (ScreenshotManager.Screenshots.Count == 0)
                {
                     var emptyLabel = new Label("📷 缩略图区域\n\n暂无截图，开始游戏后使用截图工具拍摄第一张图片吧！");
                    emptyLabel.AddToClassList("empty-state");
                    _galleryContainer.Add(emptyLabel);
                }
            }
            catch (System.Exception ex)
            {
                EditorUtility.DisplayDialog("删除失败", $"删除图片时发生错误：\n{ex.Message}", "确定");
            }
        }
    }

    private void RenameScreenshot(ScreenshotManager.ScreenshotData screenshotData)
    {
        if (screenshotData == null) return;

        string currentName = Path.GetFileNameWithoutExtension(screenshotData.FilePath);
        string newName = EditorUtility.SaveFilePanel(
            "重命名图片",
            Path.GetDirectoryName(screenshotData.FilePath),
            currentName,
            Path.GetExtension(screenshotData.FilePath).TrimStart('.')
        );

        if (!string.IsNullOrEmpty(newName) && newName != screenshotData.FilePath)
        {
            try
            {
                File.Move(screenshotData.FilePath, newName);
                LoadAndDisplayScreenshots();
            }
            catch (System.Exception ex)
            {
                EditorUtility.DisplayDialog("重命名失败", $"重命名图片时发生错误：\n{ex.Message}", "确定");
            }
        }
    }

    private void ShowScreenshotProperties(ScreenshotManager.ScreenshotData screenshotData)
    {
        if (screenshotData == null) return;

        FileInfo fileInfo = new FileInfo(screenshotData.FilePath);
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"文件名: {Path.GetFileName(screenshotData.FilePath)}");
        sb.AppendLine($"文件路径: {screenshotData.FilePath}");
        sb.AppendLine($"文件大小: {FormatFileSize(fileInfo.Length)}");
        sb.AppendLine($"拍摄时间: {screenshotData.CaptureTime:yyyy-MM-dd HH:mm:ss}");
        
        Texture2D texture = ScreenshotManager.LoadImageFromFile(screenshotData.FilePath);
        if (texture != null)
        {
            sb.AppendLine($"分辨率: {texture.width} × {texture.height}");
            UnityEngine.Object.DestroyImmediate(texture);
        }
        
        sb.AppendLine($"最后修改时间: {fileInfo.LastWriteTime:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"创建时间: {fileInfo.CreationTime:yyyy-MM-dd HH:mm:ss}");

        EditorUtility.DisplayDialog("图片属性", sb.ToString(), "确定");
    }

    private void OnThumbnailSizeChanged(ChangeEvent<float> evt)
    {
        _currentThumbnailSize = evt.newValue;
        UpdateThumbnailSizes(_currentThumbnailSize);
    }

    private void UpdateThumbnailSizes(float size)
    {
        if (_galleryContainer == null) return;
        
        try
        {
            _galleryContainer.Query<VisualElement>(className: "thumbnail-container").ForEach(container =>
            {
                if (container == null) return;

                var image = container.Q<Image>();
                var screenshotData = container.userData as ScreenshotManager.ScreenshotData;

                if (image != null && screenshotData != null && screenshotData.Thumbnail != null)
                {
                    // 根据图片宽高比计算并设置容器尺寸
                    float aspectRatio = (float)screenshotData.Thumbnail.width / screenshotData.Thumbnail.height;
                    
                    // 确保宽高比有效
                    if (aspectRatio > 0 && !float.IsInfinity(aspectRatio) && !float.IsNaN(aspectRatio))
                    {
                        container.style.width = size;
                        // 根据宽度和宽高比计算高度
                        container.style.height = size / aspectRatio;
                        
                        // 确保图片填充整个容器
                        image.style.width = Length.Percent(100);
                        image.style.height = Length.Percent(100);
                        
                        // 调试信息（可选）
                        // UnityEngine.Debug.Log($"Thumbnail: {screenshotData.Thumbnail.width}x{screenshotData.Thumbnail.height}, Aspect: {aspectRatio:F2}, Container: {size}x{size / aspectRatio:F2}");
                    }
                    else
                    {
                        // 如果宽高比无效，使用默认方形
                        container.style.width = size;
                        container.style.height = size;
                        UnityEngine.Debug.LogWarning($"Invalid aspect ratio for thumbnail: {aspectRatio}");
                    }
                }
            });
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogWarning($"Error updating thumbnail sizes: {ex.Message}");
        }
    }

    private void UpdateThumbnailSelection()
    {
        if (_galleryContainer == null) return;
        
        try
        {
            _galleryContainer.Query<VisualElement>(className: "thumbnail-container").ForEach(container =>
            {
                if (container == null) return;
                
                var data = container.userData as ScreenshotManager.ScreenshotData;
                if (_selectedScreenshots.Contains(data))
                {
                    container.AddToClassList("selected-thumbnail-container");
                }
                else
                {
                    container.RemoveFromClassList("selected-thumbnail-container");
                }
            });
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogWarning($"Error updating thumbnail selection: {ex.Message}");
        }
    }

    private void UpdateStats()
    {
        int count = ScreenshotManager.Screenshots.Count;
        if (count == 0)
        {
            _statsLabel.text = "暂无截图";
        }
        else
        {
            long totalSize = 0;
            foreach (var screenshot in ScreenshotManager.Screenshots)
            {
                if (File.Exists(screenshot.FilePath))
                {
                    totalSize += new FileInfo(screenshot.FilePath).Length;
                }
            }
            _statsLabel.text = $"共 {count} 张截图 | {FormatFileSize(totalSize)}";
        }
    }

    private static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    private void OpenScreenshotFolder()
    {
        if (Directory.Exists(_currentFolderPath))
        {
            // 直接打开文件夹（Windows系统）
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
            {
                FileName = _currentFolderPath,
                UseShellExecute = true
            });
        }
        else
        {
            EditorUtility.DisplayDialog("提示", "文件夹不存在。", "确定");
        }
    }

    private void OnFolderChanged(ChangeEvent<string> evt)
    {
        _currentFolderPath = evt.newValue;
        LoadAndDisplayScreenshots();
    }

    private void AddFolder()
    {
        string path = EditorUtility.OpenFolderPanel("选择截图文件夹", "", "");
        if (!string.IsNullOrEmpty(path))
        {
            ScreenshotManager.AddFolder(path);
            UpdateFolderDropdown();
            _folderDropdown.value = path;
        }
    }

    private void RemoveFolder()
    {
        if (EditorUtility.DisplayDialog("移除文件夹", $"确定要移除文件夹 '{_currentFolderPath}' 吗？\n（这不会删除实际文件）", "移除", "取消"))
        {
            ScreenshotManager.RemoveFolder(_currentFolderPath);
            UpdateFolderDropdown();
            _folderDropdown.value = ScreenshotManager.GetFolders().FirstOrDefault();
        }
    }

    private void UpdateFolderDropdown()
    {
        _folderDropdown.choices = ScreenshotManager.GetFolders();
    }

    private string FormatFolderPath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return "(No Path)";
        return Path.GetFileName(path);
    }

    private void OnDeleteButtonClicked()
    {
        if (_selectedScreenshots.Count > 0)
        {
            DeleteSelectedScreenshots();
        }
    }

    private void DeleteSelectedScreenshots()
    {
        if (_selectedScreenshots.Count == 0) return;

        bool confirmDelete = EditorUtility.DisplayDialog(
            "确认删除",
            $"确定要删除选中的 {_selectedScreenshots.Count} 张图片吗？\n此操作无法撤销。",
            "删除",
            "取消"
        );

        if (confirmDelete)
        {
            var toDelete = new List<ScreenshotManager.ScreenshotData>(_selectedScreenshots);
            foreach (var screenshotData in toDelete)
            {
                try
                {
                    // 从UI中移除
                    var elementToRemove = _galleryContainer.Query<VisualElement>()
                        .Where(ve => ve.userData == screenshotData)
                        .First();
                    
                    if (elementToRemove != null)
                    {
                        var parentGrid = elementToRemove.parent;
                        parentGrid.Remove(elementToRemove);
                        if (parentGrid.childCount == 0)
                        {
                            var header = parentGrid.parent.Q<Label>(className: "date-header");
                            if(header != null && header.parent != null) header.parent.Remove(header);
                            if(parentGrid.parent != null) parentGrid.parent.Remove(parentGrid);
                        }
                    }

                    // 从管理器删除
                    ScreenshotManager.DeleteScreenshot(screenshotData);
                }
                catch (System.Exception ex)
                {
                    UnityEngine.Debug.LogError($"删除图片 {Path.GetFileName(screenshotData.FilePath)} 时失败: {ex.Message}");
                }
            }

            _selectedScreenshots.Clear();
            UpdateRightPanel();
            UpdateStats();

            if (ScreenshotManager.Screenshots.Count == 0)
            {
                var emptyLabel = new Label("📷 缩略图区域\n\n暂无截图，开始游戏后使用截图工具拍摄第一张图片吧！");
                emptyLabel.AddToClassList("empty-state");
                _galleryContainer.Add(emptyLabel);
            }
        }
    }

    #region External Drag and Drop

    private void OnDragUpdate(DragUpdatedEvent evt)
    {
        bool isDraggingFiles = DragAndDrop.paths != null && DragAndDrop.paths.Length > 0;
        if (isDraggingFiles)
        {
            // 检查是否至少有一个是图片文件
            bool hasImageFile = DragAndDrop.paths.Any(path => 
                File.Exists(path) && IsImageFile(path));

            if (hasImageFile)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                return;
            }
        }
        DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
    }

    private void OnDragPerform(DragPerformEvent evt)
    {
        string[] paths = DragAndDrop.paths;
        if (paths == null || paths.Length == 0)
            return;

        var imagePaths = paths.Where(p => File.Exists(p) && IsImageFile(p)).ToList();
        if (imagePaths.Any())
        {
            DragAndDrop.AcceptDrag();
            bool anyFileChanged = false;

            foreach (var path in imagePaths)
            {
                try
                {
                    string fileName = Path.GetFileName(path);
                    string destPath = Path.Combine(_currentFolderPath, fileName);

                    // 直接复制并覆盖同名文件
                    File.Copy(path, destPath, true);
                    anyFileChanged = true;
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"无法从外部拖入图片 '{Path.GetFileName(path)}': {ex.Message}");
                }
            }

            // 如果有任何文件被成功拖入或覆盖，则刷新整个图库
            if (anyFileChanged)
            {
                LoadAndDisplayScreenshots();
            }
        }
    }

    private bool IsImageFile(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        string[] supportedExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".tga", ".gif" };
        return supportedExtensions.Contains(extension);
    }

    #endregion

    #region 拖拽支持工具方法

    /// <summary>
    /// 截图拖拽信息结构体
    /// </summary>
    public struct ScreenshotDragInfo
    {
        public string FilePath;
        public string FileName;
        public Texture2D Texture;
        public long FileSize;
        public Vector2 TextureSize;
        public DateTime CaptureTime;
    }

    /// <summary>
    /// 检查当前拖拽操作是否包含截图数据
    /// </summary>
    /// <param name="paths">拖拽的路径列表</param>
    /// <returns>是否包含截图数据</returns>
    public static bool IsScreenshotDrag(List<string> paths)
    {
        if (paths == null || paths.Count == 0)
            return false;

        foreach (var path in paths)
        {
            if (string.IsNullOrEmpty(path))
                continue;

            // 检查文件扩展名是否为图片格式
            string extension = Path.GetExtension(path).ToLower();
            string[] imageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".tga", ".tif", ".tiff" };
            
            if (Array.Exists(imageExtensions, ext => ext == extension))
            {
                // 检查文件是否在截图管理器的文件夹中
                var folders = ScreenshotManager.GetFolders();
                foreach (var folder in folders)
                {
                    if (path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// 从拖拽数据中获取截图文件路径
    /// </summary>
    /// <param name="paths">拖拽的路径列表</param>
    /// <returns>截图文件路径，如果没有找到则返回null</returns>
    public static string GetDraggedScreenshotPath(List<string> paths)
    {
        if (paths == null || paths.Count == 0)
            return null;

        foreach (var path in paths)
        {
            if (string.IsNullOrEmpty(path))
                continue;

            // 检查文件扩展名是否为图片格式
            string extension = Path.GetExtension(path).ToLower();
            string[] imageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".tga", ".tif", ".tiff" };
            
            if (Array.Exists(imageExtensions, ext => ext == extension))
            {
                // 检查文件是否在截图管理器的文件夹中
                var folders = ScreenshotManager.GetFolders();
                foreach (var folder in folders)
                {
                    if (path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                    {
                        return path;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 从拖拽数据中获取截图信息
    /// </summary>
    /// <param name="paths">拖拽的路径列表</param>
    /// <returns>截图拖拽信息</returns>
    public static ScreenshotDragInfo GetDraggedScreenshotInfo(List<string> paths)
    {
        string filePath = GetDraggedScreenshotPath(paths);
        if (string.IsNullOrEmpty(filePath))
            return new ScreenshotDragInfo();

        try
        {
            var screenshotData = ScreenshotManager.Screenshots.FirstOrDefault(s => s.FilePath == filePath);
            if (screenshotData.FilePath == null)
            {
                // 如果在截图管理器中找不到，尝试从文件创建基本信息
                if (File.Exists(filePath))
                {
                    var fileInfo = new FileInfo(filePath);
                    var texture = ScreenshotManager.LoadImageFromFile(filePath);
                    
                    return new ScreenshotDragInfo
                    {
                        FilePath = filePath,
                        FileName = Path.GetFileName(filePath),
                        Texture = texture,
                        FileSize = fileInfo.Length,
                        TextureSize = texture != null ? new Vector2(texture.width, texture.height) : Vector2.zero,
                        CaptureTime = fileInfo.CreationTime
                    };
                }
                return new ScreenshotDragInfo();
            }

            return new ScreenshotDragInfo
            {
                FilePath = screenshotData.FilePath,
                FileName = Path.GetFileName(screenshotData.FilePath),
                Texture = screenshotData.Thumbnail,
                FileSize = new FileInfo(screenshotData.FilePath).Length,
                TextureSize = new Vector2(screenshotData.Thumbnail.width, screenshotData.Thumbnail.height),
                CaptureTime = screenshotData.CaptureTime
            };
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogWarning($"获取截图拖拽信息时发生错误: {ex.Message}");
            return new ScreenshotDragInfo();
        }
    }

    /// <summary>
    /// 从拖拽数据中获取纹理
    /// </summary>
    /// <param name="paths">拖拽的路径列表</param>
    /// <returns>纹理对象</returns>
    public static Texture2D GetDraggedTexture(List<string> paths)
    {
        var dragInfo = GetDraggedScreenshotInfo(paths);
        return dragInfo.Texture;
    }

    /// <summary>
    /// 检查拖拽的纹理是否适合用于材质插槽
    /// </summary>
    /// <param name="texture">要检查的纹理</param>
    /// <returns>是否适合</returns>
    public static bool IsTextureSuitableForMaterialSlot(Texture2D texture)
    {
        if (texture == null)
            return false;

        // 检查纹理尺寸是否为2的幂次方（大多数材质插槽要求）
        bool isPowerOfTwo = Mathf.IsPowerOfTwo(texture.width) && Mathf.IsPowerOfTwo(texture.height);
        
        // 检查纹理大小是否合理（不超过8192x8192）
        bool isReasonableSize = texture.width <= 8192 && texture.height <= 8192;
        
        // 检查纹理是否可读
        bool isReadable = texture.isReadable;

        return isPowerOfTwo && isReasonableSize && isReadable;
    }

    /// <summary>
    /// 创建适合材质插槽的纹理副本
    /// </summary>
    /// <param name="sourceTexture">源纹理</param>
    /// <returns>适合材质插槽的纹理副本</returns>
    public static Texture2D CreateMaterialSuitableTexture(Texture2D sourceTexture)
    {
        if (sourceTexture == null)
            return null;

        try
        {
            // 如果源纹理已经适合，直接返回副本
            if (IsTextureSuitableForMaterialSlot(sourceTexture))
            {
                return CreateTextureCopy(sourceTexture);
            }

            // 否则创建调整后的纹理
            int newWidth = Mathf.ClosestPowerOfTwo(sourceTexture.width);
            int newHeight = Mathf.ClosestPowerOfTwo(sourceTexture.height);

            // 限制最大尺寸
            newWidth = Mathf.Min(newWidth, 2048);
            newHeight = Mathf.Min(newHeight, 2048);

            Texture2D newTexture = new Texture2D(newWidth, newHeight, TextureFormat.RGBA32, false);
            newTexture.name = sourceTexture.name + "_MaterialReady";
            
            // 使用高质量缩放
            RenderTexture rt = RenderTexture.GetTemporary(newWidth, newHeight, 0, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Bilinear;
            
            Graphics.Blit(sourceTexture, rt);
            
            RenderTexture.active = rt;
            newTexture.ReadPixels(new Rect(0, 0, newWidth, newHeight), 0, 0);
            newTexture.Apply(false, false);
            
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);

            // 设置纹理属性
            newTexture.filterMode = FilterMode.Bilinear;
            newTexture.wrapMode = TextureWrapMode.Repeat;
            newTexture.anisoLevel = 4;

            return newTexture;
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogWarning($"创建材质适合纹理时发生错误: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 创建纹理的副本
    /// </summary>
    /// <param name="source">源纹理</param>
    /// <returns>纹理副本</returns>
    private static Texture2D CreateTextureCopy(Texture2D source)
    {
        if (source == null)
            return null;

        try
        {
            Texture2D copy = new Texture2D(source.width, source.height, source.format, false);
            copy.name = source.name + "_Copy";
            
            // 复制像素数据
            Color32[] pixels = source.GetPixels32();
            copy.SetPixels32(pixels);
            copy.Apply(false, false);
            
            // 复制属性
            copy.filterMode = source.filterMode;
            copy.wrapMode = source.wrapMode;
            copy.anisoLevel = source.anisoLevel;
            
            return copy;
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogWarning($"创建纹理副本时发生错误: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 获取拖拽操作的显示名称
    /// </summary>
    /// <param name="paths">拖拽的路径列表</param>
    /// <returns>显示名称</returns>
    public static string GetDragDisplayName(List<string> paths)
    {
        var dragInfo = GetDraggedScreenshotInfo(paths);
        if (string.IsNullOrEmpty(dragInfo.FileName))
            return "截图";
            
        return dragInfo.FileName;
    }

    /// <summary>
    /// 获取拖拽操作的提示信息
    /// </summary>
    /// <param name="paths">拖拽的路径列表</param>
    /// <returns>提示信息</returns>
    public static string GetDragTooltip(List<string> paths)
    {
        var dragInfo = GetDraggedScreenshotInfo(paths);
        if (string.IsNullOrEmpty(dragInfo.FilePath))
            return "无效的截图数据";

        return $"{dragInfo.FileName}\n尺寸: {dragInfo.TextureSize.x}x{dragInfo.TextureSize.y}\n大小: {FormatFileSize(dragInfo.FileSize)}\n时间: {dragInfo.CaptureTime:yyyy-MM-dd HH:mm:ss}";
    }

    #endregion

    #region Marquee Selection

    private void OnPointerDown(PointerDownEvent evt)
    {
        // This is a check to see if the click was on a thumbnail.
        // If so, we should not start a marquee selection.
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

        if (isClickOnThumbnail)
        {
            return;
        }

        // Proceed with marquee selection if the click was on the background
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

            // Convert selection rect to gallery container local space for thumbnail overlap checking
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
            UpdateRightPanel(); // Final update after selection is done
        }
    }

    private void UpdateSelectionWithRect(Rect selectionRect)
    {
        var allThumbnails = _galleryContainer.Query<VisualElement>(className: "thumbnail-container").ToList();
        foreach (var thumbnail in allThumbnails)
        {
            var data = thumbnail.userData as ScreenshotManager.ScreenshotData;
            if (data == null) continue;

            bool isOverlapping = thumbnail.layout.Overlaps(selectionRect);

            if (isOverlapping)
            {
                if (!_selectedScreenshots.Contains(data))
                {
                    _selectedScreenshots.Add(data);
                }
            }
            // Note: This simple implementation does not deselect items that are no longer in the rect during the drag.
            // A more robust implementation would handle that, possibly based on modifier keys.
        }
        UpdateThumbnailSelection();
    }

    #endregion
}
