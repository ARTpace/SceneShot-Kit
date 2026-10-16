using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements; // 引入UIElements相关的命名空间
using System.IO; // 引入IO相关的命名空间，用于文件和目录操作
using System.Reflection; // 引入反射命名空间
using System.Collections.Generic;
using UnityEditor.SceneManagement; // 引入场景管理相关的命名空间
using UnityEngine.Rendering; // 引入渲染相关的命名空间
using UnityEngine.Rendering.Universal; // 引入URP相关的命名空间

/// <summary>
/// 在游戏视图中创建一个浮动工具栏，提供截图、设置、打开图库和创建相机的功能。
/// 使用反射来访问GameView并添加UI元素。
/// </summary>
namespace SceneShotKit
{
[InitializeOnLoad] // 确保在Unity启动时初始化
public static class GameViewScreenshotOverlay
{
    // 语言设置
    private static bool IsChineseLanguage => EditorPrefs.GetInt("Screenshot_Language", 0) == 1;
    
    // 本地化字符串获取
    private static string GetLocalizedString(string chinese, string english)
    {
        return IsChineseLanguage ? chinese : english;
    }
    // 定义静态变量来存储按钮图标
    private static Texture2D cameraIcon; // 截图按钮图标
    private static Texture2D settingsIcon; // 设置按钮图标
    private static Texture2D galleryIcon; // 图库按钮图标
    // private static Texture2D createCameraIcon; // 创建相机按钮图标 - 已移除
    private static Texture2D freeCamIcon; // 自由相机按钮图标
    private static Texture2D grayscaleIcon; // 黑白效果图标
    private static GameViewFreeCameraController freeCameraController; // 自由相机控制器

    private static bool isInitialized = false;
    private static VisualElement toolbarContainer;
    private static object currentGameView;
    private static Label multiplierLabel; // 用于显示倍率的标签
    private static VisualElement buttonsContainer; // 用于容纳除切换按钮外的所有按钮
    private static Button toggleButton; // 展开/折叠按钮
    private static Button openToolButton; // 设置按钮的引用
    private static Button openGalleryButton; // 图库按钮的引用
    private static bool isPanelOpen = false; // 截图面板是否打开
    private static bool isGalleryOpen = false; // 图库是否打开
    private static bool isGrayscaleEnabled = false; // 用于跟踪黑白效果的状态
    private static Button grayscaleButton; // 黑白效果按钮
    private static Button freeCamButton; // 自由相机按钮
    private static bool wasColorAdjustmentsAddedByTool = false; // 标记是否是工具添加的
    private static VolumeProfile activeProfile = null; // 缓存当前操作的Profile

    /// <summary>
    /// 静态构造函数，在类加载时执行一次，用于初始化。
    /// </summary>
    static GameViewScreenshotOverlay()
    {
        // 延迟初始化，确保Unity编辑器完全加载
        EditorApplication.delayCall += Initialize;
        // 注册场景切换事件
        EditorSceneManager.sceneClosing += OnSceneClosing;
        // 注册播放模式状态变化事件
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    /// <summary>
    /// 初始化工具栏
    /// </summary>
    private static void Initialize()
    {
        if (isInitialized)
            return;

        // 加载图标资源
        LoadIcons();
        
        // 监听编辑器更新事件
        EditorApplication.update += OnEditorUpdate;
        
        isInitialized = true;
    }

    /// <summary>
    /// 加载图标资源
    /// </summary>
    private static void LoadIcons()
    {
        // 使用Unity内置的图标资源，确保图标的可靠性
        cameraIcon = EditorGUIUtility.IconContent("d_Image Icon").image as Texture2D;
        settingsIcon = EditorGUIUtility.IconContent("d_SettingsIcon@2x").image as Texture2D;
        galleryIcon = EditorGUIUtility.IconContent("d_FolderOpened Icon").image as Texture2D;
        // createCameraIcon = EditorGUIUtility.IconContent("d_Camera Icon").image as Texture2D; // 已移除
        freeCamIcon = EditorGUIUtility.IconContent("d_ViewToolOrbit").image as Texture2D; // 使用一个合适的内置图标
        grayscaleIcon = EditorGUIUtility.IconContent("d_SceneViewFX").image as Texture2D; // 黑白效果图标
    }

    /// <summary>
    /// 编辑器更新回调，用于检测GameView并添加工具栏
    /// </summary>
    private static void OnEditorUpdate()
    {
        // 检测快捷键 Ctrl+G
        Event e = Event.current;
        if (e != null && e.type == EventType.KeyDown && e.control && e.keyCode == KeyCode.G)
        {
            ToggleGrayscaleEffect();
            e.Use(); // 消耗事件，防止其他地方响应
        }

        var gameView = GetActiveGameView();
        if (gameView != null && gameView != currentGameView)
        {
            currentGameView = gameView;
            AddToolbarToGameView(gameView);
        }

        // 实时更新UI状态
        if (multiplierLabel != null && multiplierLabel.text != GetCurrentMultiplierText())
        {
            multiplierLabel.text = GetCurrentMultiplierText();
        }
        UpdateToggleButtonsState();
        // OnEditorUpdate不再需要处理展开/折叠的UI更新，因为状态在创建时和点击时已经设置好
    }

    /// <summary>
    /// 向GameView添加工具栏
    /// </summary>
    private static void AddToolbarToGameView(object gameView)
    {
        try
        {
            // 获取GameView的rootVisualElement
            var rootVisualElement = GetRootVisualElement(gameView);
            if (rootVisualElement == null)
                return;

            // 移除之前可能存在的工具栏
            RemoveExistingToolbar(rootVisualElement);

            // 创建工具栏容器
            toolbarContainer = CreateToolbar();
            
            // 将工具栏添加到GameView的根元素
            rootVisualElement.Add(toolbarContainer);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"添加GameView工具栏时出错: {e.Message}");
        }
    }

    /// <summary>
    /// 获取GameView的rootVisualElement
    /// </summary>
    private static VisualElement GetRootVisualElement(object gameView)
    {
        try
        {
            // 使用反射获取rootVisualElement属性
            var propertyInfo = gameView.GetType().GetProperty("rootVisualElement");
            if (propertyInfo != null)
            {
                return propertyInfo.GetValue(gameView) as VisualElement;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"获取GameView rootVisualElement时出错: {e.Message}");
        }
        return null;
    }

    /// <summary>
    /// 移除已存在的工具栏
    /// </summary>
    private static void RemoveExistingToolbar(VisualElement root)
    {
        var existingToolbar = root.Q("GameViewScreenshotToolbar");
        if (existingToolbar != null)
        {
            root.Remove(existingToolbar);
        }
    }

    /// <summary>
    /// 创建工具栏UI
    /// </summary>
    private static VisualElement CreateToolbar()
    {
        // 创建根容器
        var root = new VisualElement();
        root.name = "GameViewScreenshotToolbar";
        root.style.flexDirection = FlexDirection.Row;
        root.style.paddingTop = 5;
        root.style.paddingBottom = 5;
        root.style.paddingLeft = 5;
        root.style.paddingRight = 5;
        root.style.position = Position.Absolute;
        root.style.bottom = 10;
        root.style.left = 10;
        root.style.backgroundColor = new Color(0.12f, 0.13f, 0.14f, 0.85f); // 更现代的深色背景
        root.style.borderTopLeftRadius = 16;
        root.style.borderTopRightRadius = 16;
        root.style.borderBottomLeftRadius = 16;
        root.style.borderBottomRightRadius = 16;

        // 创建展开/折叠按钮
        bool isExpanded = EditorPrefs.GetBool("ScreenshotToolbar_IsExpanded", true);
        toggleButton = new Button(ToggleExpandCollapse)
        {
            text = isExpanded ? "◀" : "▶",
            tooltip = "展开/折叠工具栏"
        };
        SetupToggleButtonStyle(toggleButton);
        root.Add(toggleButton);

        // 创建用于容纳其他按钮的容器
        buttonsContainer = new VisualElement { style = {
            flexDirection = FlexDirection.Row,
            alignItems = Align.Center,
            overflow = Overflow.Hidden, // 隐藏溢出的内容
            transitionDuration = new List<TimeValue> { new TimeValue(0.3f, TimeUnit.Second) },
            transitionProperty = new List<StylePropertyName> { new StylePropertyName("opacity"), new StylePropertyName("transform") },
            transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutCubic) }
        }};
        root.Add(buttonsContainer);

        // 1. 创建截图按钮
        var screenshotButton = new Button(PerformGameViewScreenshot)
        {
            tooltip = "截取游戏视图"
        };
        SetupButtonStyle(screenshotButton);
        if (cameraIcon != null)
        {
            var cameraImage = new Image { image = cameraIcon, scaleMode = ScaleMode.ScaleToFit };
            SetupIconStyle(cameraImage);
            screenshotButton.Add(cameraImage);
        }
        else
        {
            screenshotButton.text = "📷";
        }
        buttonsContainer.Add(screenshotButton);

        // 1.5. 创建并添加倍率切换按钮
        multiplierLabel = new Label
        {
            text = GetCurrentMultiplierText(),
            tooltip = "点击切换截图倍率 (1x, 2x, 3x)"
        };
        SetupMultiplierLabelStyle(multiplierLabel);
        multiplierLabel.RegisterCallback<MouseDownEvent>(evt => ToggleMultiplier());
        buttonsContainer.Add(multiplierLabel);

        // 2. 创建打开设置面板的按钮
        openToolButton = new Button(ToggleScreenshotPanel)
        {
            tooltip = "打开/关闭高级截图面板"
        };
        SetupButtonStyle(openToolButton, 6);
        if (settingsIcon != null)
        {
            var settingsImage = new Image { image = settingsIcon, scaleMode = ScaleMode.ScaleToFit };
            SetupIconStyle(settingsImage);
            openToolButton.Add(settingsImage);
        }
        else
        {
            openToolButton.text = "⚙️";
        }
        buttonsContainer.Add(openToolButton);

        // 3. 创建打开图库的按钮
        openGalleryButton = new Button(ToggleGalleryWindow)
        {
            tooltip = "打开/关闭截图画廊"
        };
        SetupButtonStyle(openGalleryButton, 6);
        if (galleryIcon != null)
        {
            var galleryImage = new Image { image = galleryIcon, scaleMode = ScaleMode.ScaleToFit };
            SetupIconStyle(galleryImage);
            openGalleryButton.Add(galleryImage);
        }
        else
        {
            openGalleryButton.text = "🖼️";
        }
        buttonsContainer.Add(openGalleryButton);

        // 4. 创建"从视角创建相机"的按钮 - 已移除
        /*
        var createCameraButton = new Button(CreateCameraFromGameView)
        {
            tooltip = "在当前视角创建相机"
        };
        SetupButtonStyle(createCameraButton, 6);
        if (createCameraIcon != null)
        {
            var createCameraImage = new Image { image = createCameraIcon, scaleMode = ScaleMode.ScaleToFit };
            SetupIconStyle(createCameraImage);
            createCameraButton.Add(createCameraImage);
        }
        else
        {
            createCameraButton.text = "📹";
        }
        buttonsContainer.Add(createCameraButton);
        */

        // 5. 创建黑白效果切换按钮
        grayscaleButton = new Button(ToggleGrayscaleEffect)
        {
            tooltip = "切换场景黑白效果 (Ctrl+G)"
        };
        SetupButtonStyle(grayscaleButton, 6);
        if (grayscaleIcon != null)
        {
            var grayscaleImage = new Image { image = grayscaleIcon, scaleMode = ScaleMode.ScaleToFit };
            SetupIconStyle(grayscaleImage);
            grayscaleButton.Add(grayscaleImage);
        }
        else
        {
            grayscaleButton.text = "B&W"; // 后备文本
        }
        buttonsContainer.Add(grayscaleButton);

        // 6. 创建自由相机切换按钮
        freeCamButton = new Button(ToggleFreeCam)
        {
            tooltip = "切换Game视窗漫游"
        };
        SetupButtonStyle(freeCamButton, 6);
        if (freeCamIcon != null)
        {
            var freeCamImage = new Image { image = freeCamIcon, scaleMode = ScaleMode.ScaleToFit };
            SetupIconStyle(freeCamImage);
            freeCamButton.Add(freeCamImage);
        }
        else
        {
            freeCamButton.text = "FC";
        }
        buttonsContainer.Add(freeCamButton);

        // 根据保存的状态设置初始可见性
        UpdateButtonsContainer(isExpanded, false); // false表示初始化时不需要动画

        // 立即更新一次按钮状态
        UpdateToggleButtonsState();

        return root;
    }

    /// <summary>
    /// 辅助方法，用于统一设置按钮样式。
    /// </summary>
    private static void SetupButtonStyle(Button button, float marginLeft = 0)
    {
        button.style.width = 32;
        button.style.height = 32;
        button.style.marginLeft = marginLeft;
        button.style.paddingLeft = 0;
        button.style.paddingRight = 0;
        button.style.paddingTop = 0;
        button.style.paddingBottom = 0;
        button.style.backgroundColor = Color.clear;
        button.style.borderTopLeftRadius = 16;
        button.style.borderTopRightRadius = 16;
        button.style.borderBottomLeftRadius = 16;
        button.style.borderBottomRightRadius = 16;
        button.style.borderLeftWidth = 0;
        button.style.borderRightWidth = 0;
        button.style.borderTopWidth = 0;
        button.style.borderBottomWidth = 0;
        button.style.alignItems = Align.Center;
        button.style.justifyContent = Justify.Center;

        // 添加过渡效果
        button.style.transitionDuration = new List<TimeValue> { new TimeValue(0.1f, TimeUnit.Second) };
        // 只对transform应用过渡，避免背景色变化时闪烁
        button.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("transform") };
        button.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOut) };

        // 注册事件回调
        button.RegisterCallback<MouseEnterEvent>(evt => OnButtonEnter(button));
        button.RegisterCallback<MouseLeaveEvent>(evt => OnButtonLeave(button));
        button.RegisterCallback<MouseDownEvent>(evt => OnButtonDown(button));
        button.RegisterCallback<MouseUpEvent>(evt => OnButtonUp(button));
    }

    private static void OnButtonEnter(Button button)
    {
        // For all buttons, scale up on hover.
        button.style.scale = new Scale(new Vector3(1.1f, 1.1f, 1f));

        // Only apply hover color to non-toggle buttons.
        bool isToggleButton = button == openToolButton || button == openGalleryButton || button == grayscaleButton || button == freeCamButton;
        if (!isToggleButton)
        {
            button.style.backgroundColor = new Color(0.25f, 0.26f, 0.28f, 0.85f);
        }
    }

    private static void OnButtonLeave(Button button)
    {
        // For all buttons, scale down on leave.
        button.style.scale = new Scale(Vector3.one);

        // Only reset color for non-toggle buttons.
        bool isToggleButton = button == openToolButton || button == openGalleryButton || button == grayscaleButton || button == freeCamButton;
        if (!isToggleButton)
        {
            button.style.backgroundColor = Color.clear;
        }
    }

    private static void OnButtonDown(Button button)
    {
        // For all buttons, scale down slightly on press.
        button.style.scale = new Scale(new Vector3(1.0f, 1.0f, 1f));
        
        // Only apply pressed color to non-toggle buttons.
        bool isToggleButton = button == openToolButton || button == openGalleryButton || button == grayscaleButton || button == freeCamButton;
        if (!isToggleButton)
        {
            button.style.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        }
    }

    private static void OnButtonUp(Button button)
    {
        // When mouse is released, restore the hover scale. 
        // If the mouse has left the button, OnButtonLeave will handle scaling back to normal.
        button.style.scale = new Scale(new Vector3(1.1f, 1.1f, 1f));

        // For non-toggle buttons, restore the hover color.
        bool isToggleButton = button == openToolButton || button == openGalleryButton || button == grayscaleButton || button == freeCamButton;
        if (!isToggleButton)
        {
            button.style.backgroundColor = new Color(0.25f, 0.26f, 0.28f, 0.85f);
        }
    }

    /// <summary>
    /// 辅助方法，用于统一设置图标样式。
    /// </summary>
    private static void SetupIconStyle(Image image)
    {
        image.style.width = 20;
        image.style.height = 20;
    }

    /// <summary>
    /// 执行游戏视图的截图操作，并使用高级面板中设置的图像格式。
    /// </summary>
    private static void PerformGameViewScreenshot()
    {
        // 获取主相机或当前渲染游戏视图的相机
        Camera gameCamera = Camera.main;
        if (gameCamera == null)
        {
            // 如果没有主相机，查找场景中的任意一个启用的相机
            Camera[] allCameras = Object.FindObjectsOfType<Camera>();
            foreach (var cam in allCameras)
            {
                if (cam.enabled && cam.targetTexture == null)
                {
                    gameCamera = cam;
                    break;
                }
            }
        }

        if (gameCamera == null)
        {
            EditorUtility.DisplayDialog("错误", "无法获取游戏视图相机。", "确定");
            return;
        }

        // 获取游戏视图的实际设置尺寸
        Vector2 gameViewSize = GetGameViewSize();

        // 从EditorPrefs读取分辨率倍率设置
        ResolutionMultiplier multiplier = (ResolutionMultiplier)EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);
        int scale = (int)multiplier;

        int width = (int)gameViewSize.x * scale;
        int height = (int)gameViewSize.y * scale;

        // 从EditorPrefs读取共享的设置
        SceneShotImageFormat format = (SceneShotImageFormat)EditorPrefs.GetInt("Screenshot_ImageFormat", (int)SceneShotImageFormat.PNG);
        bool transparentBackground = EditorPrefs.GetBool("Screenshot_TransparentBackground", false);
        bool isolateObject = EditorPrefs.GetBool("Screenshot_IsolateObject", false);
        bool useBatchMode = EditorPrefs.GetBool("Screenshot_UseBatchMode", false);
        bool enableExpand = EditorPrefs.GetBool("Screenshot_EnableExpand", false);
        int expandTop = enableExpand ? EditorPrefs.GetInt("Screenshot_ExpandTop", 0) : 0;
        int expandBottom = enableExpand ? EditorPrefs.GetInt("Screenshot_ExpandBottom", 0) : 0;
        int expandLeft = enableExpand ? EditorPrefs.GetInt("Screenshot_ExpandLeft", 0) : 0;
        int expandRight = enableExpand ? EditorPrefs.GetInt("Screenshot_ExpandRight", 0) : 0;
        string extension = format.ToString().ToLower();

        // 加载对象隔离设置
        GameObject objectToIsolate = null;
        List<GameObject> objectsToIsolate = new List<GameObject>();
        if (isolateObject)
        {
            if (useBatchMode)
            {
                string objectsIdStrings = EditorPrefs.GetString("Screenshot_ObjectsToIsolate", "");
                Debug.Log($"[GameViewOverlay] 批量模式，保存的对象ID: {objectsIdStrings}");
                if (!string.IsNullOrEmpty(objectsIdStrings))
                {
                    string[] idStrings = objectsIdStrings.Split(';');
                    foreach (string idString in idStrings)
                    {
                        if (!string.IsNullOrEmpty(idString))
                        {
                            if (GlobalObjectId.TryParse(idString, out GlobalObjectId globalId))
                            {
                                UnityEngine.Object obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
                                Debug.Log($"[GameViewOverlay] 解析对象: {idString}, 结果: {(obj != null ? obj.name : "null")}");
                                if (obj is GameObject go)
                                {
                                    objectsToIsolate.Add(go);
                                }
                            }
                            else
                            {
                                Debug.LogWarning($"[GameViewOverlay] 无法解析 ID: {idString}");
                            }
                        }
                    }
                }
            }
            else
            {
                string objectIdString = EditorPrefs.GetString("Screenshot_ObjectToIsolate", "");
                Debug.Log($"[GameViewOverlay] 单对象模式，保存的对象ID: {objectIdString}");
                if (!string.IsNullOrEmpty(objectIdString))
                {
                    if (GlobalObjectId.TryParse(objectIdString, out GlobalObjectId globalId))
                    {
                        UnityEngine.Object obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
                        Debug.Log($"[GameViewOverlay] 解析对象: {objectIdString}, 结果: {(obj != null ? obj.name : "null")}");
                        objectToIsolate = obj as GameObject;
                    }
                    else
                    {
                        Debug.LogWarning($"[GameViewOverlay] 无法解析 ID: {objectIdString}");
                    }
                }
            }
        }

        string saveFolderPath = ScreenshotTaker.GetScreenshotFolderPath();
        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
        }

        // 批量模式：为每个对象单独截图
        if (isolateObject && useBatchMode && objectsToIsolate.Count > 0)
        {
            int screenshotCount = 0;
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            
            foreach (GameObject obj in objectsToIsolate)
            {
                if (obj != null)
                {
                    screenshotCount++;
                    string safeObjectName = string.Join("_", obj.name.Split(Path.GetInvalidFileNameChars()));
                    string batchFileName = $"GameViewScreenshot_{timestamp}_obj{screenshotCount:D2}_{safeObjectName}.{extension}";
                    string batchFullPath = Path.Combine(saveFolderPath, batchFileName);

                    if (transparentBackground)
                    {
                        TransparentOptions transOpt = new TransparentOptions
                        {
                            enabled = true,
                            alphaThreshold = EditorPrefs.GetFloat("Screenshot_AlphaThreshold", 0.005f),
                            alphaSmoothStrength = EditorPrefs.GetFloat("Screenshot_AlphaSmooth", 0.3f),
                            autoCorrectBackgroundBleed = EditorPrefs.GetBool("Screenshot_AutoCorrectBg", true),
                            antiAliasLevel = EditorPrefs.GetInt("Screenshot_AntiAlias", 1),
                            whiteBackground = Color.white,
                            blackBackground = Color.black
                        };
                        ScreenshotUtility.CaptureScreenshotTransparent(gameCamera, width, height, batchFullPath, format, transOpt, true, obj, expandTop, expandBottom, expandLeft, expandRight, false);
                    }
                    else
                    {
                        ScreenshotUtility.CaptureScreenshot(gameCamera, width, height, batchFullPath, format, true, obj, false, expandTop, expandBottom, expandLeft, expandRight, false);
                    }
                }
            }
            
            if (screenshotCount > 0)
            {
                bool enableWatermark = EditorPrefs.GetBool("Screenshot_EnableWatermark", false);
                bool enableComposer = EditorPrefs.GetBool("Screenshot_EnableComposer", false);
                
                string modeInfo = "";
                if (transparentBackground) modeInfo += GetLocalizedString("🎨 透明背景", "🎨 Transparent Background") + "\n";
                if (isolateObject) modeInfo += GetLocalizedString("🎯 对象聚焦", "🎯 Focus Object") + "\n";
                if (enableExpand) modeInfo += GetLocalizedString("📐 外扩截图", "📐 Expand Screenshot") + "\n";
                if (enableWatermark) modeInfo += GetLocalizedString("🏷️ 水印", "🏷️ Watermark") + "\n";
                if (enableComposer) modeInfo += GetLocalizedString("📱 合成图", "📱 Device Frame") + "\n";
                if (string.IsNullOrEmpty(modeInfo)) modeInfo = GetLocalizedString("标准模式", "Standard Mode");
                else modeInfo = modeInfo.TrimEnd('\n');
                
                string message = GetLocalizedString(
                    $"📸 批量截图完成!\n\n✅ 共生成 {screenshotCount} 张截图\n📐 分辨率: {width} x {height}\n🔍 倍率: {scale}x\n📂 保存路径:\n{saveFolderPath}\n\n🔧 当前模式:\n{modeInfo}\n\n点击「打开路径」查看文件",
                    $"📸 Batch screenshot complete!\n\n✅ Generated {screenshotCount} screenshots\n📐 Resolution: {width} x {height}\n🔍 Multiplier: {scale}x\n📂 Save path:\n{saveFolderPath}\n\n🔧 Current mode:\n{modeInfo}\n\nClick 'Open Path' to view files"
                );
                
                bool openFolder = EditorUtility.DisplayDialog(
                    GetLocalizedString("✅ 批量截图完成", "✅ Batch Screenshot Complete"),
                    message,
                    GetLocalizedString("打开路径", "Open Path"),
                    GetLocalizedString("好的", "OK")
                );
                if (openFolder)
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
                    {
                        FileName = saveFolderPath,
                        UseShellExecute = true
                    });
                }
            }
            return;
        }

        // 单对象模式
        string fileName = $"GameViewScreenshot_{System.DateTime.Now:yyyyMMddHHmmss}.{extension}";
        string fullPath = Path.Combine(saveFolderPath, fileName);

        if (transparentBackground)
        {
            TransparentOptions transOpt = new TransparentOptions
            {
                enabled = true,
                alphaThreshold = EditorPrefs.GetFloat("Screenshot_AlphaThreshold", 0.005f),
                alphaSmoothStrength = EditorPrefs.GetFloat("Screenshot_AlphaSmooth", 0.3f),
                autoCorrectBackgroundBleed = EditorPrefs.GetBool("Screenshot_AutoCorrectBg", true),
                antiAliasLevel = EditorPrefs.GetInt("Screenshot_AntiAlias", 1),
                whiteBackground = Color.white,
                blackBackground = Color.black
            };
            ScreenshotUtility.CaptureScreenshotTransparent(gameCamera, width, height, fullPath, format, transOpt, isolateObject, objectToIsolate, expandTop, expandBottom, expandLeft, expandRight, true);
        }
        else
        {
            ScreenshotUtility.CaptureScreenshot(gameCamera, width, height, fullPath, format, isolateObject, objectToIsolate, false, expandTop, expandBottom, expandLeft, expandRight, true);
        }
    }

    /// <summary>
    /// 获取当前活动的GameView实例
    /// </summary>
    /// <returns>GameView实例，如果没有找到则返回null</returns>
    private static object GetActiveGameView()
    {
        // 通过反射获取GameView类型
        System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
        if (gameViewType == null)
            return null;

        // 获取所有打开的GameView窗口
        var gameViews = Resources.FindObjectsOfTypeAll(gameViewType);
        foreach (var gameView in gameViews)
        {
            // 检查是否是活动的GameView
            var property = gameViewType.GetProperty("hasFocus");
            if (property != null && (bool)property.GetValue(gameView, null))
            {
                return gameView;
            }
        }

        // 如果没有找到有焦点的GameView，返回第一个找到的
        if (gameViews.Length > 0)
        {
            return gameViews[0];
        }

        return null;
    }

    /// <summary>
    /// 获取GameView的实际设置尺寸。此方法优先通过反射查询GameView的配置分辨率，如果失败则尝试其他后备方案。
    /// </summary>
    /// <returns>GameView的尺寸向量</returns>
    private static Vector2 GetGameViewSize()
    {
        try
        {
            // 主要方法：通过反射直接查询GameView的选定分辨率配置
            var gameViewSizesType = System.Type.GetType("UnityEditor.GameViewSizes,UnityEditor");
            var singleType = typeof(ScriptableSingleton<>).MakeGenericType(gameViewSizesType);
            var instanceProp = singleType.GetProperty("instance");
            var gameViewSizes = instanceProp.GetValue(null, null);

            var currentGroup = gameViewSizesType.GetProperty("currentGroup").GetValue(gameViewSizes, null);
            var selectedIndexProp = gameViewSizesType.GetProperty("selectedIndex", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var selectedIndex = (int)selectedIndexProp.GetValue(gameViewSizes, null);

            var groupType = currentGroup.GetType();
            var getGameViewSize = groupType.GetMethod("GetGameViewSize");
            var gameViewSize = getGameViewSize.Invoke(currentGroup, new object[] { selectedIndex });

            var gvSizeType = gameViewSize.GetType();
            var width = (int)gvSizeType.GetProperty("width").GetValue(gameViewSize, null);
            var height = (int)gvSizeType.GetProperty("height").GetValue(gameViewSize, null);

            // 检查是否是 "Aspect Ratio" 类型，如果是，则无法获取固定分辨率
            var sizeTypeProp = gvSizeType.GetProperty("sizeType").GetValue(gameViewSize, null).ToString();
            if (sizeTypeProp == "AspectRatio")
            {
                 // 对于动态宽高比，我们必须依赖GameView的实际渲染尺寸
                 Debug.LogWarning("当前GameView设置为动态宽高比(Aspect Ratio)，将尝试获取实际渲染尺寸。");
                 return GetGameViewRenderedSize();
            }

            if (width > 0 && height > 0)
            {
                Debug.Log($"通过GameViewSizes成功获取固定分辨率: {width}x{height}");
                return new Vector2(width, height);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"通过GameViewSizes获取分辨率失败: {e.Message}。将尝试后备方案。");
        }

        // 如果主要方法失败，或者设置的是动态宽高比，则使用后备方案
        return GetGameViewRenderedSize();
    }

    /// <summary>
    /// 后备方法：获取GameView的实际渲染尺寸，适用于动态宽高比或反射失败的情况。
    /// </summary>
    private static Vector2 GetGameViewRenderedSize()
    {
        try
        {
            var gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
            var gameView = GetActiveGameView();
            if (gameView != null)
            {
                // 这个属性通常能反映GameView最终渲染的像素尺寸
                var prop = gameViewType.GetProperty("targetSize", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (prop != null)
                {
                    var size = (Vector2)prop.GetValue(gameView, null);
                    if (size.x > 0 && size.y > 0)
                    {
                        Debug.Log($"后备方案：通过targetSize属性获取GameView渲染尺寸: {size.x}x{size.y}");
                        return size;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"获取GameView渲染尺寸(targetSize)时出错: {e.Message}，将使用屏幕尺寸作为最终后备方案。");
        }

        // 最终后备方案
        Debug.LogWarning("所有获取GameView尺寸的方法都已失败，使用屏幕尺寸作为最终方案。");
        return new Vector2(Screen.width, Screen.height);
    }

    /// <summary>
    /// 打开或关闭高级截图设置面板。
    /// </summary>
    private static void ToggleScreenshotPanel()
    {
        if (EditorWindow.HasOpenInstances<ScreenshotPanel>())
        {
            EditorWindow.GetWindow<ScreenshotPanel>().Close();
        }
        else
        {
            ScreenshotPanel.ShowWindow();
        }
    }

    /// <summary>
    /// 打开或关闭截图画廊窗口。
    /// </summary>
    private static void ToggleGalleryWindow()
    {
        if (EditorWindow.HasOpenInstances<GalleryWindow>())
        {
            EditorWindow.GetWindow<GalleryWindow>().Close();
        }
        else
        {
            GalleryWindow.ShowWindow();
        }
    }

    /// <summary>
    /// 切换自由相机模式
    /// </summary>
    private static void ToggleFreeCam()
    {
        bool shouldBeActive = !EditorApplication.isPlaying;

        if (shouldBeActive)
        {
            // 如果当前不在播放模式，则设置标志并进入播放模式
            EditorPrefs.SetBool("StartFreeCamOnPlay", true);
            EditorApplication.EnterPlaymode();
        }
        else
        {
            // 如果当前正在播放模式，则退出播放模式
            // 退出播放模式会自动重置状态，但我们也可以手动调用以确保一致性
            if (GameViewFreeCameraController.Instance != null)
            {
                GameViewFreeCameraController.Instance.DisableFreeCam();
            }
            EditorApplication.ExitPlaymode();
        }
    }

    /// <summary>
    /// 更新开关按钮的视觉状态
    /// </summary>
    private static void UpdateToggleButtonsState()
    {
        Color activeColor = new Color(0.3f, 0.5f, 0.9f, 0.85f); // 激活状态的颜色
        Color inactiveColor = Color.clear;

        if (openToolButton != null)
        {
            isPanelOpen = EditorWindow.HasOpenInstances<ScreenshotPanel>();
            openToolButton.style.backgroundColor = isPanelOpen ? activeColor : inactiveColor;
        }

        if (openGalleryButton != null)
        {
            isGalleryOpen = EditorWindow.HasOpenInstances<GalleryWindow>();
            openGalleryButton.style.backgroundColor = isGalleryOpen ? activeColor : inactiveColor;
        }

        if (freeCamButton != null)
        {
            bool isActive = EditorApplication.isPlaying && GameViewFreeCameraController.Instance != null && GameViewFreeCameraController.Instance.IsFreeCamActive();
            freeCamButton.style.backgroundColor = isActive ? activeColor : inactiveColor;
        }
    }

    /// <summary>
    /// 根据当前游戏视图的视角创建一个新的相机，通过克隆现有相机来确保所有设置（包括后处理）都被复制。
    /// </summary>
    /*
    private static void CreateCameraFromGameView()
    {
        // 获取主相机或当前渲染游戏视图的相机
        Camera templateCamera = Camera.main;
        if (templateCamera == null)
        {
            // 如果没有主相机，查找场景中的任意一个启用的相机
            Camera[] allCameras = Object.FindObjectsOfType<Camera>();
            foreach (var cam in allCameras)
            {
                if (cam.enabled && cam.targetTexture == null)
                {
                    templateCamera = cam;
                    break;
                }
            }
        }

        GameObject cameraObject;

        // 如果找到了模板相机，则直接实例化它
        if (templateCamera != null)
        {
            // 步骤1: 克隆整个GameObject以保证所有组件和设置都被复制
            cameraObject = Object.Instantiate(templateCamera.gameObject);
            // 步骤2: 将克隆的相机放在与模板相同的父级下
            cameraObject.transform.SetParent(templateCamera.transform.parent, true);
            cameraObject.name = "GameView Camera (Clone)";

            // 步骤3: 将新相机的位置和旋转设置为与游戏视图相机一致
            cameraObject.transform.position = templateCamera.transform.position;
            cameraObject.transform.rotation = templateCamera.transform.rotation;

            // 步骤4: 如果克隆的相机带有MainCamera标签，移除它以避免冲突
            if (cameraObject.CompareTag("MainCamera"))
            {
                cameraObject.tag = "Untagged";
                Debug.Log("已移除克隆相机的 'MainCamera' 标签以避免冲突。");
            }
            
            // 步骤5: 确保克隆出来的对象是激活的，并且其相机组件是启用的
            cameraObject.SetActive(true);
            Camera clonedCamera = cameraObject.GetComponent<Camera>();
            if (clonedCamera != null)
            {
                clonedCamera.enabled = true;
            }

            Debug.Log($"已克隆相机 '{templateCamera.name}' 并继承其所有组件和设置。");
        }
        else
        {
            // 如果没有模板，创建一个带默认相机的新GameObject作为后备方案
            cameraObject = new GameObject("GameView Camera");
            cameraObject.AddComponent<Camera>();
            // 由于没有模板相机，我们使用默认位置
            cameraObject.transform.position = Vector3.zero;
            cameraObject.transform.rotation = Quaternion.identity;
            Debug.LogWarning("场景中未找到任何可用的相机作为模板，将创建一个使用默认参数的相机。");
        }

        // 注册撤销操作
        Undo.RegisterCreatedObjectUndo(cameraObject, "Create GameView Camera");

        // 在Hierarchy中选中新创建的相机
        Selection.activeObject = cameraObject;

        // 提示用户
        Debug.Log("已在当前游戏视图视角创建新相机。");
    }
    */

    /// <summary>
    /// 设置倍率标签的样式
    /// </summary>
    private static void SetupMultiplierLabelStyle(Label label)
    {
        label.style.width = 32;
        label.style.height = 32;
        label.style.marginLeft = 2;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.color = new Color(0.85f, 0.9f, 1f, 0.95f); // 更明亮的淡蓝色字体
        label.style.backgroundColor = new Color(0.2f, 0.22f, 0.25f, 0.7f); // 更深的蓝灰色背景
        label.style.borderTopLeftRadius = 8;
        label.style.borderTopRightRadius = 8;
        label.style.borderBottomLeftRadius = 8;
        label.style.borderBottomRightRadius = 8;
        label.style.fontSize = 14;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        
        // 添加悬停效果
        label.RegisterCallback<MouseEnterEvent>(evt => label.style.backgroundColor = new Color(0.25f, 0.28f, 0.32f, 0.8f));
        label.RegisterCallback<MouseLeaveEvent>(evt => label.style.backgroundColor = new Color(0.2f, 0.22f, 0.25f, 0.7f));
    }

    /// <summary>
    /// 获取当前倍率的显示文本
    /// </summary>
    private static string GetCurrentMultiplierText()
    {
        ResolutionMultiplier multiplier = (ResolutionMultiplier)EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);
        return $"{(int)multiplier}x";
    }

    /// <summary>
    /// 切换截图倍率 (1x -> 2x -> 3x -> 1x)
    /// </summary>
    private static void ToggleMultiplier()
    {
        ResolutionMultiplier currentMultiplier = (ResolutionMultiplier)EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);
        
        switch (currentMultiplier)
        {
            case ResolutionMultiplier.x1:
                currentMultiplier = ResolutionMultiplier.x2;
                break;
            case ResolutionMultiplier.x2:
                currentMultiplier = ResolutionMultiplier.x3;
                break;
            case ResolutionMultiplier.x3:
                currentMultiplier = ResolutionMultiplier.x1;
                break;
        }
        
        EditorPrefs.SetInt("Screenshot_ResolutionMultiplier", (int)currentMultiplier);
        
        if (multiplierLabel != null)
        {
            multiplierLabel.text = $"{(int)currentMultiplier}x";
        }
    }

    /// <summary>
    /// 切换工具栏的展开/折叠状态
    /// </summary>
    private static void ToggleExpandCollapse()
    {
        bool isExpanded = !EditorPrefs.GetBool("ScreenshotToolbar_IsExpanded", true);
        EditorPrefs.SetBool("ScreenshotToolbar_IsExpanded", isExpanded);
        UpdateButtonsContainer(isExpanded, true); // true表示需要动画
    }

    /// <summary>
    /// 更新按钮容器的可见性和动画
    /// </summary>
    private static void UpdateButtonsContainer(bool isExpanded, bool withAnimation)
    {
        if (buttonsContainer == null) return;

        if (withAnimation)
        {
            // 启用动画
            buttonsContainer.style.transitionDuration = new List<TimeValue> { new TimeValue(0.3f, TimeUnit.Second) };
        }
        else
        {
            // 禁用动画
            buttonsContainer.style.transitionDuration = new List<TimeValue> { new TimeValue(0, TimeUnit.Second) };
        }

        if (isExpanded)
        {
            buttonsContainer.style.opacity = 1;
            buttonsContainer.style.scale = new Scale(Vector3.one);
            buttonsContainer.style.translate = new Translate(new Length(0, LengthUnit.Pixel), new Length(0, LengthUnit.Pixel));
            buttonsContainer.pickingMode = PickingMode.Position;
            // 使用Auto来恢复自动宽度
            buttonsContainer.style.width = StyleKeyword.Auto;
        }
        else
        {
            buttonsContainer.style.opacity = 0;
            buttonsContainer.style.scale = new Scale(new Vector3(0.9f, 0.9f, 1f));
            buttonsContainer.style.translate = new Translate(new Length(-20, LengthUnit.Pixel), new Length(0, LengthUnit.Pixel));
            buttonsContainer.pickingMode = PickingMode.Ignore;
            // 设置为0以隐藏
            buttonsContainer.style.width = 0;
        }

        if (toggleButton != null)
        {
            toggleButton.text = isExpanded ? "◀" : "▶";
        }
    }

    /// <summary>
    /// 设置展开/折叠按钮的样式
    /// </summary>
    private static void SetupToggleButtonStyle(Button button)
    {
        button.style.width = 24;
        button.style.height = 32;
        button.style.marginRight = 2;
        button.style.backgroundColor = Color.clear;
        button.style.borderTopWidth = 0;
        button.style.borderBottomWidth = 0;
        button.style.borderLeftWidth = 0;
        button.style.borderRightWidth = 0;
        button.style.color = Color.white;
        button.style.fontSize = 12;
        button.style.unityTextAlign = TextAnchor.MiddleCenter;
    }

    /// <summary>
    /// 切换黑白效果
    /// </summary>
    private static void ToggleGrayscaleEffect()
    {
        isGrayscaleEnabled = !isGrayscaleEnabled;

        // 如果是关闭效果，直接调用清理方法
        if (!isGrayscaleEnabled)
        {
            CleanupGrayscaleEffect();
            return;
        }

        // --- 开启效果的逻辑 ---
        var volumes = Object.FindObjectsOfType<Volume>();
        activeProfile = null;
        ColorAdjustments colorAdjustments = null;

        // 优先寻找全局的、没有触发器的Volume
        foreach (var volume in volumes)
        {
            if (volume.isGlobal && volume.GetComponent<Collider>() == null && volume.profile != null)
            {
                activeProfile = volume.profile;
                break;
            }
        }
        // 如果没找到，就用场景里第一个带Profile的Volume
        if (activeProfile == null)
        {
            foreach (var volume in volumes)
            {
                if (volume.profile != null)
                {
                    activeProfile = volume.profile;
                    break;
                }
            }
        }

        if (activeProfile == null)
        {
            EditorUtility.DisplayDialog("错误", "场景中未找到任何有效的Volume Profile。", "确定");
            isGrayscaleEnabled = false;
            return;
        }

        // 尝试获取ColorAdjustments
        if (!activeProfile.TryGet(out colorAdjustments))
        {
            // 如果没有，就添加一个新的
            colorAdjustments = activeProfile.Add<ColorAdjustments>(true);
            wasColorAdjustmentsAddedByTool = true;
            Debug.Log("自动添加 'Color Adjustments' 到Volume Profile。");
        }
        else
        {
            wasColorAdjustmentsAddedByTool = false;
        }

        // 设置饱和度
        colorAdjustments.saturation.overrideState = true;
        colorAdjustments.saturation.value = -100f;

        UpdateGrayscaleButtonState();
        RepaintGameView();
    }

    /// <summary>
    /// 在场景关闭时清理效果
    /// </summary>
    private static void OnSceneClosing(UnityEngine.SceneManagement.Scene scene, bool removingScene)
    {
        if (isGrayscaleEnabled)
        {
            Debug.Log("场景切换，自动清理黑白效果。");
            CleanupGrayscaleEffect();
        }
    }

    /// <summary>
    /// 清理黑白效果
    /// </summary>
    private static void CleanupGrayscaleEffect()
    {
        if (activeProfile != null && activeProfile.TryGet(out ColorAdjustments colorAdjustments))
        {
            if (wasColorAdjustmentsAddedByTool)
            {
                activeProfile.Remove<ColorAdjustments>();
                Debug.Log("自动移除由工具添加的 'Color Adjustments'。");
            }
            else
            {
                // 如果是原本就存在的，只恢复其状态
                colorAdjustments.saturation.overrideState = false;
                colorAdjustments.saturation.value = 0f;
            }
        }

        // 重置所有状态
        isGrayscaleEnabled = false;
        wasColorAdjustmentsAddedByTool = false;
        activeProfile = null;
        
        UpdateGrayscaleButtonState();
        RepaintGameView();
    }

    /// <summary>
    /// 更新按钮的视觉状态
    /// </summary>
    private static void UpdateGrayscaleButtonState()
    {
        if (grayscaleButton != null)
        {
            Color activeColor = new Color(0.3f, 0.5f, 0.9f, 0.85f); // 激活状态的颜色
            grayscaleButton.style.backgroundColor = isGrayscaleEnabled ? activeColor : Color.clear;
        }
    }

    /// <summary>
    /// 重绘GameView以立即看到效果
    /// </summary>
    private static void RepaintGameView()
    {
        var gameView = GetActiveGameView();
        if (gameView != null)
        {
            (gameView as EditorWindow).Repaint();
        }
    }

    /// <summary>
    /// 响应播放模式状态的变化
    /// </summary>
    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        // 当进入播放模式或退出播放模式时，强制刷新工具栏
        if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
        {
            // 清除当前的GameView缓存，以便OnEditorUpdate重新获取
            currentGameView = null;
            
            // 延迟调用以确保GameView已经准备好
            EditorApplication.delayCall += () =>
            {
                var gameView = GetActiveGameView();
                if (gameView != null)
                {
                    AddToolbarToGameView(gameView);
                }
                UpdateToggleButtonsState(); // 确保按钮状态在模式切换后刷新
            };
        }
    }
}

/// <summary>
/// 辅助类，用于在进入播放模式后初始化自由相机。
/// </summary>
[InitializeOnLoad]
public static class FreeCamInitializer
{
    static FreeCamInitializer()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            if (EditorPrefs.GetBool("StartFreeCamOnPlay", false))
            {
                EditorPrefs.SetBool("StartFreeCamOnPlay", false);
                // 延迟一帧确保场景加载完毕
                EditorApplication.update += EnableFreeCamOnNextFrame;
            }
        }
    }

    private static void EnableFreeCamOnNextFrame()
    {
        EditorApplication.update -= EnableFreeCamOnNextFrame;

        // 现在我们直接创建实例，而不是寻找它
        if (GameViewFreeCameraController.Instance == null)
        {
            var controllerGO = new GameObject("GameViewFreeCameraController");
            controllerGO.AddComponent<GameViewFreeCameraController>();
            // Awake() 将设置实例
        }

        // 再次检查实例是否已创建
        if (GameViewFreeCameraController.Instance != null)
        {
            GameViewFreeCameraController.Instance.EnableFreeCam();
        }
        else
        {
            Debug.LogError("创建GameViewFreeCameraController实例失败。");
        }
    }
}


}