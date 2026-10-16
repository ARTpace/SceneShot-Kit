using UnityEditor;
using UnityEngine;
using UnityEditor.Overlays; // 引入Overlay相关的命名空间
using UnityEngine.UIElements; // 引入UIElements相关的命名空间
using System.IO; // 引入IO相关的命名空间，用于文件和目录操作
using System.Collections.Generic; // 引入泛型集合命名空间

/// <summary>
/// 在场景视图中创建一个浮动工具栏，提供截图、设置、打开图库和创建相机的功能。
/// 
/// 当用户选择浮动面板样式时启用，否则禁用
/// </summary>
namespace SceneShotKit
{
[Overlay(typeof(SceneView), "Scene Shot Panel", true)]
public class SceneViewScreenshotOverlay : Overlay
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
    private static Texture2D createCameraIcon; // 创建相机按钮图标
    
    private Label multiplierLabel; // 倍率标签引用
    private int lastMultiplierValue = -1; // 上次的倍率值，用于检测变化
    private Button timedScreenshotButton; // 定时截图按钮引用
    private bool lastTimedScreenshotState = false; // 上次的定时截图状态，用于检测变化
    private float timedProgress = 0f; // 定时截图进度 (0-1)
    private VisualElement timedButtonContainer; // 定时按钮容器

    /// <summary>
    /// 静态构造函数，在类加载时执行一次，用于加载图标资源。
    /// </summary>
    static SceneViewScreenshotOverlay()
    {
        // 使用Unity内置的图标资源，确保图标的可靠性
        cameraIcon = EditorGUIUtility.IconContent("d_Image Icon").image as Texture2D;
        settingsIcon = EditorGUIUtility.IconContent("d_SettingsIcon@2x").image as Texture2D;
        galleryIcon = EditorGUIUtility.IconContent("d_FolderOpened Icon").image as Texture2D;
        createCameraIcon = EditorGUIUtility.IconContent("d_Camera Icon").image as Texture2D; // 加载创建相机图标
    }
    
    /// <summary>
    /// 构造函数，注册更新事件
    /// </summary>
    public SceneViewScreenshotOverlay()
    {
        EditorApplication.update += OnEditorUpdate;
    }
    
    /// <summary>
    /// 析构函数，取消注册更新事件
    /// </summary>
    ~SceneViewScreenshotOverlay()
    {
        EditorApplication.update -= OnEditorUpdate;
    }
    
    /// <summary>
    /// 编辑器更新回调，用于同步倍率显示和定时截图状态
    /// </summary>
    private void OnEditorUpdate()
    {
        // 同步倍率显示
        if (multiplierLabel != null)
        {
            int currentMultiplier = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);
            if (currentMultiplier != lastMultiplierValue)
            {
                lastMultiplierValue = currentMultiplier;
                multiplierLabel.text = $"{currentMultiplier}x";
            }
        }
        
        // 同步定时截图按钮状态和进度
        if (timedButtonContainer != null)
        {
            bool currentTimedState = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
            if (currentTimedState != lastTimedScreenshotState)
            {
                lastTimedScreenshotState = currentTimedState;
                UpdateTimedButtonVisibility();
            }

            // 更新进度
            if (currentTimedState)
            {
                UpdateTimedProgress();
            }
        }
    }

    /// <summary>
    /// 更新定时截图进度
    /// </summary>
    private void UpdateTimedProgress()
    {
        int hours = EditorPrefs.GetInt("Screenshot_TimedHours", 0);
        int minutes = EditorPrefs.GetInt("Screenshot_TimedMinutes", 0);
        int seconds = EditorPrefs.GetInt("Screenshot_TimedSeconds", 30);
        float totalInterval = hours * 3600 + minutes * 60 + seconds;

        if (totalInterval <= 0)
        {
            timedProgress = 0f;
            return;
        }

        double lastCaptureTime = TimedScreenshotManager.GetLastCaptureTime();
        double currentTime = EditorApplication.timeSinceStartup;
        double elapsed = currentTime - lastCaptureTime;

        timedProgress = Mathf.Clamp01((float)(elapsed / totalInterval));
        
        // 触发重绘
        timedButtonContainer?.MarkDirtyRepaint();
    }

    /// <summary>
    /// 创建并返回Overlay的UI内容。
    /// </summary>
    /// <returns>包含所有UI控件的VisualElement</returns>
    public override VisualElement CreatePanelContent()
    {
        // 创建根容器
        var root = new VisualElement();
        root.style.flexDirection = FlexDirection.Row; // 设置为水平布局
        root.style.paddingTop = 5;
        root.style.paddingBottom = 5;
        root.style.paddingLeft = 5;
        root.style.paddingRight = 5;

        // 1. 创建截图按钮
        var screenshotButton = new Button(PerformSceneViewScreenshot)
        {
            tooltip = "截取场景编辑视图" // 设置鼠标悬停提示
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
        root.Add(screenshotButton);

        // 2. 创建打开设置面板的按钮
        var openToolButton = new Button(OpenScreenshotPanel)
        {
            tooltip = "打开高级截图面板"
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
        root.Add(openToolButton);

        // 3. 创建打开图库的按钮
        var openGalleryButton = new Button(OpenGalleryWindow)
        {
            tooltip = "打开截图画廊"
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
        root.Add(openGalleryButton);

        // 4. 创建"从视角创建相机"的按钮
        var createCameraButton = new Button(CreateCameraFromSceneView)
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
        root.Add(createCameraButton);

        // 5. 创建定时截图开关按钮（带环形进度条）
        timedButtonContainer = new VisualElement();
        timedButtonContainer.style.width = 32;
        timedButtonContainer.style.height = 32;
        timedButtonContainer.style.marginLeft = 6;
        timedButtonContainer.style.position = Position.Relative;

        timedScreenshotButton = new Button(ToggleTimedScreenshot)
        {
            tooltip = GetLocalizedString("定时截图", "Timed Screenshot")
        };
        SetupButtonStyle(timedScreenshotButton, 0);
        
        var timedIcon = new Image { image = EditorGUIUtility.IconContent("UnityEditor.AnimationWindow@2x").image, scaleMode = ScaleMode.ScaleToFit };
        SetupIconStyle(timedIcon);
        timedScreenshotButton.Add(timedIcon);
        timedButtonContainer.Add(timedScreenshotButton);

        // 环形进度条
        var progressRing = new IMGUIContainer(() =>
        {
            if (!EditorPrefs.GetBool("Screenshot_EnableTimed", false)) return;
            
            Rect rect = GUILayoutUtility.GetRect(32, 32);
            DrawCircularProgress(rect, timedProgress, new Color(1.0f, 0.6f, 0.2f, 0.9f));
        });
        progressRing.style.position = Position.Absolute;
        progressRing.style.left = 0;
        progressRing.style.top = 0;
        progressRing.style.width = 32;
        progressRing.style.height = 32;
        progressRing.pickingMode = PickingMode.Ignore;
        timedButtonContainer.Add(progressRing);

        lastTimedScreenshotState = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
        UpdateTimedButtonVisibility();
        root.Add(timedButtonContainer);

        // 6. 创建倍数调节标签
        multiplierLabel = new Label
        {
            text = GetCurrentMultiplierText(),
            tooltip = "点击切换分辨率倍数 (1x/2x/3x)"
        };
        SetupMultiplierLabelStyle(multiplierLabel);
        multiplierLabel.RegisterCallback<MouseDownEvent>(evt => ToggleMultiplier(multiplierLabel));
        root.Add(multiplierLabel);
        lastMultiplierValue = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);

        return root;
    }

    /// <summary>
    /// 获取当前倍率的显示文本
    /// </summary>
    private string GetCurrentMultiplierText()
    {
        ResolutionMultiplier multiplier = (ResolutionMultiplier)EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);
        return $"{(int)multiplier}x";
    }

    /// <summary>
    /// 切换截图倍率 (1x -> 2x -> 3x -> 1x)
    /// </summary>
    private void ToggleMultiplier(Label label)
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
        
        if (label != null)
        {
            label.text = $"{(int)currentMultiplier}x";
        }
    }

    /// <summary>
    /// 设置倍率标签的样式
    /// </summary>
    private void SetupMultiplierLabelStyle(Label label)
    {
        label.style.width = 32;
        label.style.height = 32;
        label.style.marginLeft = 6;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.color = new Color(0.85f, 0.9f, 1f, 0.95f);
        label.style.backgroundColor = new Color(0.2f, 0.22f, 0.25f, 0.7f);
        label.style.borderTopLeftRadius = 8;
        label.style.borderTopRightRadius = 8;
        label.style.borderBottomLeftRadius = 8;
        label.style.borderBottomRightRadius = 8;
        label.style.fontSize = 14;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        
        label.RegisterCallback<MouseEnterEvent>(evt => label.style.backgroundColor = new Color(0.25f, 0.28f, 0.32f, 0.8f));
        label.RegisterCallback<MouseLeaveEvent>(evt => label.style.backgroundColor = new Color(0.2f, 0.22f, 0.25f, 0.7f));
    }

    /// <summary>
    /// 辅助方法，用于统一设置按钮样式。
    /// </summary>
    private void SetupButtonStyle(Button button, float marginLeft = 0)
    {
        button.style.width = 32;
        button.style.height = 32;
        button.style.marginLeft = marginLeft;
        button.style.paddingLeft = 0;
        button.style.paddingRight = 0;
        button.style.paddingTop = 0;
        button.style.paddingBottom = 0;
        button.style.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.75f);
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
    }

    /// <summary>
    /// 辅助方法，用于统一设置图标样式。
    /// </summary>
    private void SetupIconStyle(Image image)
    {
        image.style.width = 20;
        image.style.height = 20;
    }

    /// <summary>
    /// 执行场景视图的截图操作，并使用高级面板中设置的图像格式。
    /// </summary>
    private void PerformSceneViewScreenshot()
    {
        SceneView currentSceneView = SceneView.lastActiveSceneView;
        if (currentSceneView == null)
        {
            EditorUtility.DisplayDialog("错误", "没有活动的场景视图。", "确定");
            return;
        }

        Camera sceneCamera = currentSceneView.camera;
        if (sceneCamera == null)
        {
            EditorUtility.DisplayDialog("错误", "无法获取场景视图相机。", "确定");
            return;
        }

        int width = (int)currentSceneView.position.width;
        int height = (int)currentSceneView.position.height;
        int multiplier = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", 1);
        width *= multiplier;
        height *= multiplier;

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
                Debug.Log($"[SceneViewOverlay] 批量模式，保存的对象ID: {objectsIdStrings}");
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
                                Debug.Log($"[SceneViewOverlay] 解析对象: {idString}, 结果: {(obj != null ? obj.name : "null")}");
                                if (obj is GameObject go)
                                {
                                    objectsToIsolate.Add(go);
                                }
                            }
                            else
                            {
                                Debug.LogWarning($"[SceneViewOverlay] 无法解析 ID: {idString}");
                            }
                        }
                    }
                }
            }
            else
            {
                string objectIdString = EditorPrefs.GetString("Screenshot_ObjectToIsolate", "");
                Debug.Log($"[SceneViewOverlay] 单对象模式，保存的对象ID: {objectIdString}");
                if (!string.IsNullOrEmpty(objectIdString))
                {
                    if (GlobalObjectId.TryParse(objectIdString, out GlobalObjectId globalId))
                    {
                        UnityEngine.Object obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
                        Debug.Log($"[SceneViewOverlay] 解析对象: {objectIdString}, 结果: {(obj != null ? obj.name : "null")}");
                        objectToIsolate = obj as GameObject;
                    }
                    else
                    {
                        Debug.LogWarning($"[SceneViewOverlay] 无法解析 ID: {objectIdString}");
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
                    string batchFileName = $"SceneViewScreenshot_{timestamp}_obj{screenshotCount:D2}_{safeObjectName}.{extension}";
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
                        ScreenshotUtility.CaptureScreenshotTransparent(sceneCamera, width, height, batchFullPath, format, transOpt, true, obj, expandTop, expandBottom, expandLeft, expandRight, false);
                    }
                    else
                    {
                        ScreenshotUtility.CaptureScreenshot(sceneCamera, width, height, batchFullPath, format, true, obj, false, expandTop, expandBottom, expandLeft, expandRight, false);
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
                    $"📸 批量截图完成!\n\n✅ 共生成 {screenshotCount} 张截图\n📐 分辨率: {width} x {height}\n🔍 倍率: {multiplier}x\n📂 保存路径:\n{saveFolderPath}\n\n🔧 当前模式:\n{modeInfo}\n\n点击「打开路径」查看文件",
                    $"📸 Batch screenshot complete!\n\n✅ Generated {screenshotCount} screenshots\n📐 Resolution: {width} x {height}\n🔍 Multiplier: {multiplier}x\n📂 Save path:\n{saveFolderPath}\n\n🔧 Current mode:\n{modeInfo}\n\nClick 'Open Path' to view files"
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
        string fileName = $"SceneViewScreenshot_{System.DateTime.Now:yyyyMMddHHmmss}.{extension}";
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
            ScreenshotUtility.CaptureScreenshotTransparent(sceneCamera, width, height, fullPath, format, transOpt, isolateObject, objectToIsolate, expandTop, expandBottom, expandLeft, expandRight, true);
        }
        else
        {
            ScreenshotUtility.CaptureScreenshot(sceneCamera, width, height, fullPath, format, isolateObject, objectToIsolate, false, expandTop, expandBottom, expandLeft, expandRight, true);
        }
    }

    /// <summary>
    /// 打开高级截图设置面板。
    /// </summary>
    private void OpenScreenshotPanel()
    {
        ScreenshotPanel.ShowWindow();
    }

    /// <summary>
    /// 打开截图画廊窗口。
    /// </summary>
    private void OpenGalleryWindow()
    {
        GalleryWindow.ShowWindow();
    }

    /// <summary>
    /// 根据当前场景视图的视角创建一个新的相机，通过克隆现有相机来确保所有设置（包括后处理）都被复制。
    /// </summary>
    private void CreateCameraFromSceneView()
    {
        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null)
        {
            EditorUtility.DisplayDialog("错误", "没有活动的场景视图。", "确定");
            return;
        }

        // 查找一个模板相机，优先使用主相机
        Camera templateCamera = Camera.main;
        if (templateCamera == null)
        {
            // 如果没有主相机，查找场景中的任意一个启用的相机
            Camera[] allCameras = Object.FindObjectsOfType<Camera>();
            foreach (var cam in allCameras)
            {
                if (cam.enabled)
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
            cameraObject.name = "SceneView Camera (Clone)";

            // 步骤3: 将新相机的位置和旋转设置为与场景视图一致
            cameraObject.transform.position = sceneView.camera.transform.position;
            cameraObject.transform.rotation = sceneView.camera.transform.rotation;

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
            cameraObject = new GameObject("SceneView Camera");
            cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = sceneView.camera.transform.position;
            cameraObject.transform.rotation = sceneView.camera.transform.rotation;
            Debug.LogWarning("场景中未找到任何可用的相机作为模板，将创建一个使用默认参数的相机。");
        }

        // 注册撤销操作
        Undo.RegisterCreatedObjectUndo(cameraObject, "Create SceneView Camera");

        // 在Hierarchy中选中新创建的相机
        Selection.activeObject = cameraObject;

        // 提示用户
        Debug.Log("已在当前场景视角创建新相机。");
    }

    /// <summary>
    /// 切换定时截图开关
    /// </summary>
    private void ToggleTimedScreenshot()
    {
        bool currentState = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
        bool newState = !currentState;
        EditorPrefs.SetBool("Screenshot_EnableTimed", newState);
        
        // 重置计时器，重新开始计时
        TimedScreenshotManager.ResetTimer();
        
        // 更新按钮可见性
        UpdateTimedButtonVisibility();
        
        // 显示提示
        string message = newState 
            ? GetLocalizedString("定时截图已启用", "Timed Screenshot Enabled") 
            : GetLocalizedString("定时截图已禁用", "Timed Screenshot Disabled");
        Debug.Log($"[SceneShot] {message}");
    }

    /// <summary>
    /// 更新定时截图按钮的可见性
    /// </summary>
    private void UpdateTimedButtonVisibility()
    {
        if (timedScreenshotButton == null) return;
        
        bool isEnabled = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
        if (isEnabled)
        {
            // 启用状态：使用浅绿色背景
            timedScreenshotButton.style.backgroundColor = new Color(0.3f, 0.5f, 0.35f, 0.6f);
        }
        else
        {
            // 禁用状态：使用默认按钮背景色
            timedScreenshotButton.style.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.75f);
        }
        
        // 进度条会根据状态自动显示/隐藏
        timedButtonContainer?.MarkDirtyRepaint();
    }

    /// <summary>
    /// 绘制环形进度条
    /// </summary>
    private void DrawCircularProgress(Rect rect, float progress, Color color)
    {
        if (progress <= 0f) return;

        float thickness = 4f;
        float radius = Mathf.Min(rect.width, rect.height) / 2f - thickness / 2f;
        Vector2 center = rect.center;

        // 绘制环形进度条
        Handles.BeginGUI();
        Handles.color = color;

        // 从顶部开始（12点钟方向）
        float startAngle = 90f;
        float endAngle = startAngle - (progress * 360f);

        // 使用 Handles.DrawAAPolyLine 绘制圆弧
        int segments = Mathf.CeilToInt(progress * 60);
        Vector3[] points = new Vector3[segments + 1];

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(startAngle, endAngle, (float)i / segments) * Mathf.Deg2Rad;
            points[i] = new Vector3(
                center.x + Mathf.Cos(angle) * radius,
                center.y + Mathf.Sin(angle) * radius,
                0
            );
        }

        Handles.DrawAAPolyLine(thickness, points);
        Handles.EndGUI();
    }
}


}