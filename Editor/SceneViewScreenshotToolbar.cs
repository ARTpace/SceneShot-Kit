using UnityEditor;
using UnityEngine;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine.UIElements;
using System.IO;
using System.Collections.Generic;

namespace SceneShotKit
{
    /// <summary>
    /// 工具栏元素 ID 定义
    /// </summary>
    public static class SceneViewScreenshotToolbarIds
    {
        public const string ScreenshotButton = "SceneShotKit/ScreenshotButton";
        public const string SettingsButton = "SceneShotKit/SettingsButton";
        public const string GalleryButton = "SceneShotKit/GalleryButton";
        public const string CreateCameraButton = "SceneShotKit/CreateCameraButton";
        public const string TimedScreenshotButton = "SceneShotKit/TimedScreenshotButton";
        public const string MultiplierLabel = "SceneShotKit/MultiplierLabel";
        public const string GuideLineButton = "SceneShotKit/GuideLineButton";
        public const string GuideLineTypeDropdown = "SceneShotKit/GuideLineTypeDropdown";
    }

    /// <summary>
    /// 截图按钮 - ToolbarOverlay 元素
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.ScreenshotButton, typeof(SceneView))]
    public class ScreenshotToolbarButton : EditorToolbarButton
    {
        private static Texture2D cameraIcon;

        public ScreenshotToolbarButton()
        {
            if (cameraIcon == null)
                cameraIcon = EditorGUIUtility.IconContent("d_Image Icon").image as Texture2D;

            icon = cameraIcon;
            tooltip = GetLocalizedString("截取场景编辑视图", "Take Scene View Screenshot");
            clicked += OnClick;
        }

        private void OnClick()
        {
            SceneViewScreenshotToolbar.PerformSceneViewScreenshot();
        }

        private static string GetLocalizedString(string chinese, string english)
        {
            return EditorPrefs.GetInt("Screenshot_Language", 0) == 1 ? chinese : english;
        }
    }

    /// <summary>
    /// 设置按钮 - ToolbarOverlay 元素
    /// 点击打开/关闭设置面板，打开时按钮高亮绿色
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.SettingsButton, typeof(SceneView))]
    public class ScreenshotSettingsToolbarButton : EditorToolbarButton
    {
        private static Texture2D settingsIcon;
        private bool lastWindowOpenState = false;

        public ScreenshotSettingsToolbarButton()
        {
            if (settingsIcon == null)
                settingsIcon = EditorGUIUtility.IconContent("d_SettingsIcon@2x").image as Texture2D;

            icon = settingsIcon;
            UpdateTooltip();
            clicked += OnClick;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnEditorUpdate()
        {
            bool currentState = IsWindowOpen();
            if (currentState != lastWindowOpenState)
            {
                lastWindowOpenState = currentState;
                UpdateTooltip();
                UpdateButtonVisual();
            }
        }

        private void OnClick()
        {
            ScreenshotPanel[] windows = Resources.FindObjectsOfTypeAll<ScreenshotPanel>();
            if (windows.Length > 0)
            {
                // 窗口已打开，关闭它
                windows[0].Close();
            }
            else
            {
                // 窗口未打开，打开它
                ScreenshotPanel.ShowWindow();
            }
        }

        private bool IsWindowOpen()
        {
            ScreenshotPanel[] windows = Resources.FindObjectsOfTypeAll<ScreenshotPanel>();
            return windows.Length > 0;
        }

        private void UpdateTooltip()
        {
            bool isChinese = EditorPrefs.GetInt("Screenshot_Language", 0) == 1;
            bool isOpen = IsWindowOpen();
            if (isOpen)
                tooltip = isChinese ? "设置面板 (已打开 - 点击关闭)" : "Settings Panel (Open - Click to Close)";
            else
                tooltip = isChinese ? "设置面板 (已关闭 - 点击打开)" : "Settings Panel (Closed - Click to Open)";
        }

        private void UpdateButtonVisual()
        {
            bool isOpen = IsWindowOpen();
            if (isOpen)
            {
                style.backgroundColor = new Color(0.2f, 0.5f, 0.2f, 0.9f);
            }
            else
            {
                style.backgroundColor = StyleKeyword.Null;
            }
        }

        private static string GetLocalizedString(string chinese, string english)
        {
            return EditorPrefs.GetInt("Screenshot_Language", 0) == 1 ? chinese : english;
        }
    }

    /// <summary>
    /// 图库按钮 - ToolbarOverlay 元素
    /// 点击打开/关闭图库窗口，打开时按钮高亮绿色
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.GalleryButton, typeof(SceneView))]
    public class ScreenshotGalleryToolbarButton : EditorToolbarButton
    {
        private static Texture2D galleryIcon;
        private bool lastWindowOpenState = false;

        public ScreenshotGalleryToolbarButton()
        {
            if (galleryIcon == null)
                galleryIcon = EditorGUIUtility.IconContent("d_FolderOpened Icon").image as Texture2D;

            icon = galleryIcon;
            UpdateTooltip();
            clicked += OnClick;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnEditorUpdate()
        {
            bool currentState = IsWindowOpen();
            if (currentState != lastWindowOpenState)
            {
                lastWindowOpenState = currentState;
                UpdateTooltip();
                UpdateButtonVisual();
            }
        }

        private void OnClick()
        {
            GalleryWindow[] windows = Resources.FindObjectsOfTypeAll<GalleryWindow>();
            if (windows.Length > 0)
            {
                // 窗口已打开，关闭它
                windows[0].Close();
            }
            else
            {
                // 窗口未打开，打开它
                GalleryWindow.ShowWindow();
            }
        }

        private bool IsWindowOpen()
        {
            GalleryWindow[] windows = Resources.FindObjectsOfTypeAll<GalleryWindow>();
            return windows.Length > 0;
        }

        private void UpdateTooltip()
        {
            bool isChinese = EditorPrefs.GetInt("Screenshot_Language", 0) == 1;
            bool isOpen = IsWindowOpen();
            if (isOpen)
                tooltip = isChinese ? "截图画廊 (已打开 - 点击关闭)" : "Screenshot Gallery (Open - Click to Close)";
            else
                tooltip = isChinese ? "截图画廊 (已关闭 - 点击打开)" : "Screenshot Gallery (Closed - Click to Open)";
        }

        private void UpdateButtonVisual()
        {
            bool isOpen = IsWindowOpen();
            if (isOpen)
            {
                style.backgroundColor = new Color(0.2f, 0.5f, 0.2f, 0.9f);
            }
            else
            {
                style.backgroundColor = StyleKeyword.Null;
            }
        }

        private static string GetLocalizedString(string chinese, string english)
        {
            return EditorPrefs.GetInt("Screenshot_Language", 0) == 1 ? chinese : english;
        }
    }

    /// <summary>
    /// 创建相机按钮 - ToolbarOverlay 元素
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.CreateCameraButton, typeof(SceneView))]
    public class ScreenshotCreateCameraToolbarButton : EditorToolbarButton
    {
        private static Texture2D createCameraIcon;

        public ScreenshotCreateCameraToolbarButton()
        {
            if (createCameraIcon == null)
                createCameraIcon = EditorGUIUtility.IconContent("d_Camera Icon").image as Texture2D;

            icon = createCameraIcon;
            tooltip = GetLocalizedString("在当前视角创建相机", "Create Camera from Current View");
            clicked += OnClick;
        }

        private void OnClick()
        {
            SceneViewScreenshotToolbar.CreateCameraFromSceneView();
        }

        private static string GetLocalizedString(string chinese, string english)
        {
            return EditorPrefs.GetInt("Screenshot_Language", 0) == 1 ? chinese : english;
        }
    }

    /// <summary>
    /// 定时截图按钮 - ToolbarOverlay 元素
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.TimedScreenshotButton, typeof(SceneView))]
    public class TimedScreenshotToolbarElement : EditorToolbarButton
    {
        private static Texture2D timedIcon;
        private static Texture2D timedIconActive;
        private bool lastTimedState = false;

        public TimedScreenshotToolbarElement()
        {
            // 加载图标
            if (timedIcon == null)
                timedIcon = EditorGUIUtility.IconContent("UnityEditor.AnimationWindow@2x").image as Texture2D;
            if (timedIconActive == null)
                timedIconActive = EditorGUIUtility.IconContent("Animation.Play").image as Texture2D;

            icon = timedIcon;
            UpdateTooltip();
            clicked += OnClick;

            // 注册更新
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnEditorUpdate()
        {
            bool currentState = EditorPrefs.GetBool("Screenshot_EnableTimed", false);

            // 状态变化时更新
            if (currentState != lastTimedState)
            {
                lastTimedState = currentState;
                UpdateTooltip();
                UpdateButtonVisual();
            }
        }

        private void OnClick()
        {
            bool currentState = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
            EditorPrefs.SetBool("Screenshot_EnableTimed", !currentState);

            if (!currentState)
            {
                TimedScreenshotManager.StartTimedCapture();
            }
            else
            {
                TimedScreenshotManager.StopTimedCapture();
            }

            UpdateTooltip();
            UpdateButtonVisual();
        }

        private void UpdateTooltip()
        {
            bool isChinese = EditorPrefs.GetInt("Screenshot_Language", 0) == 1;
            bool isEnabled = EditorPrefs.GetBool("Screenshot_EnableTimed", false);

            if (isEnabled)
                tooltip = isChinese ? "定时截图 (已启用 - 点击关闭)" : "Timed Screenshot (Enabled - Click to Stop)";
            else
                tooltip = isChinese ? "定时截图 (已禁用 - 点击启用)" : "Timed Screenshot (Disabled - Click to Start)";
        }

        private void UpdateButtonVisual()
        {
            bool isEnabled = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
            if (isEnabled)
            {
                style.backgroundColor = new Color(0.2f, 0.5f, 0.2f, 0.9f);
            }
            else
            {
                style.backgroundColor = StyleKeyword.Null; // 恢复默认样式
            }
        }
    }

    /// <summary>
    /// 倍率切换标签 - ToolbarOverlay 元素
    /// 使用 EditorToolbarDropdown 样式与其他工具栏按钮统一
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.MultiplierLabel, typeof(SceneView))]
    public class ScreenshotMultiplierToolbarElement : EditorToolbarDropdown
    {
        private int lastMultiplierValue = -1;

        public ScreenshotMultiplierToolbarElement()
        {
            text = "1x";
            tooltip = GetLocalizedString("点击切换分辨率倍数 (1x/2x/3x)", "Click to toggle resolution multiplier (1x/2x/3x)");

            clicked += OnClick;

            // 注册更新
            EditorApplication.update += OnEditorUpdate;
            OnEditorUpdate();
        }

        private void OnEditorUpdate()
        {
            int currentMultiplier = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", 1);
            if (currentMultiplier != lastMultiplierValue)
            {
                lastMultiplierValue = currentMultiplier;
                text = $"{currentMultiplier}x";
            }
        }

        private void OnClick()
        {
            int currentMultiplier = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", 1);
            currentMultiplier = currentMultiplier >= 3 ? 1 : currentMultiplier + 1;
            EditorPrefs.SetInt("Screenshot_ResolutionMultiplier", currentMultiplier);
            text = $"{currentMultiplier}x";
        }

        private static string GetLocalizedString(string chinese, string english)
        {
            return EditorPrefs.GetInt("Screenshot_Language", 0) == 1 ? chinese : english;
        }
    }

    /// <summary>
    /// 辅助线开关按钮 - ToolbarOverlay 元素
    /// 点击切换辅助线显示开关
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.GuideLineButton, typeof(SceneView))]
    public class GuideLineToolbarButton : EditorToolbarButton
    {
        private static Texture2D guideLineIcon;
        private bool lastEnabledState = false;

        public GuideLineToolbarButton()
        {
            if (guideLineIcon == null)
                guideLineIcon = EditorGUIUtility.IconContent("Grid Icon").image as Texture2D;

            icon = guideLineIcon;
            UpdateTooltip();
            clicked += OnClick;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnEditorUpdate()
        {
            bool currentState = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
            if (currentState != lastEnabledState)
            {
                lastEnabledState = currentState;
                UpdateTooltip();
                UpdateButtonVisual();
            }
        }

        private void OnClick()
        {
            bool currentState = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
            bool newState = !currentState;
            EditorPrefs.SetBool("SceneShotKit_GuideLine_Enabled", newState);

            // 如果启用，默认在 SceneView 中显示
            if (newState)
            {
                EditorPrefs.SetBool("SceneShotKit_GuideLine_ShowInSceneView", true);
            }

            SceneView.RepaintAll();
            GameViewGuideLineOverlay.Refresh();

            UpdateTooltip();
            UpdateButtonVisual();
        }

        private void UpdateTooltip()
        {
            bool isChinese = EditorPrefs.GetInt("Screenshot_Language", 0) == 1;
            bool isEnabled = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
            int guideType = EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", (int)GuideLineType.RuleOfThirds);
            string typeName = GetGuideLineTypeName((GuideLineType)guideType, isChinese);

            if (isEnabled)
                tooltip = isChinese ? $"辅助线 (已启用 - {typeName})" : $"Guide Lines (Enabled - {typeName})";
            else
                tooltip = isChinese ? "辅助线 (已禁用 - 点击启用)" : "Guide Lines (Disabled - Click to Enable)";
        }

        private void UpdateButtonVisual()
        {
            bool isEnabled = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
            if (isEnabled)
            {
                style.backgroundColor = new Color(0.2f, 0.5f, 0.2f, 0.9f);
            }
            else
            {
                style.backgroundColor = StyleKeyword.Null;
            }
        }

        private string GetGuideLineTypeName(GuideLineType type, bool isChinese)
        {
            if (isChinese)
            {
                switch (type)
                {
                    case GuideLineType.None: return "无";
                    case GuideLineType.RuleOfThirds: return "三分法";
                    case GuideLineType.CenterCross: return "中心十字";
                    case GuideLineType.GoldenRatio: return "黄金分割";
                    case GuideLineType.Diagonal: return "对角线";
                    case GuideLineType.Grid: return "网格";
                    case GuideLineType.SafeArea: return "安全区域";
                    default: return "";
                }
            }
            else
            {
                switch (type)
                {
                    case GuideLineType.None: return "None";
                    case GuideLineType.RuleOfThirds: return "Rule of Thirds";
                    case GuideLineType.CenterCross: return "Center Cross";
                    case GuideLineType.GoldenRatio: return "Golden Ratio";
                    case GuideLineType.Diagonal: return "Diagonal";
                    case GuideLineType.Grid: return "Grid";
                    case GuideLineType.SafeArea: return "Safe Area";
                    default: return "";
                }
            }
        }
    }

    /// <summary>
    /// 辅助线类型选择下拉 - ToolbarOverlay 元素
    /// 点击弹出菜单快速切换辅助线类型
    /// </summary>
    [EditorToolbarElement(SceneViewScreenshotToolbarIds.GuideLineTypeDropdown, typeof(SceneView))]
    public class GuideLineTypeToolbarElement : EditorToolbarDropdown
    {
        private int lastGuideType = -1;
        private int lastLanguage = -1;

        public GuideLineTypeToolbarElement()
        {
            clicked += OnClick;
            EditorApplication.update += OnEditorUpdate;
            OnEditorUpdate();
        }

        private void OnEditorUpdate()
        {
            int currentType = EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", (int)GuideLineType.RuleOfThirds);
            int currentLanguage = EditorPrefs.GetInt("Screenshot_Language", 0);
            if (currentType != lastGuideType || currentLanguage != lastLanguage)
            {
                lastGuideType = currentType;
                lastLanguage = currentLanguage;
                text = GetGuideLineTypeShortName((GuideLineType)currentType, currentLanguage == 1);
                tooltip = currentLanguage == 1 ? "点击切换辅助线类型" : "Click to switch guide line type";
            }
        }

        private void OnClick()
        {
            bool isChinese = EditorPrefs.GetInt("Screenshot_Language", 0) == 1;
            GenericMenu menu = new GenericMenu();

            var types = new GuideLineType[]
            {
                GuideLineType.RuleOfThirds,
                GuideLineType.CenterCross,
                GuideLineType.GoldenRatio,
                GuideLineType.Diagonal,
                GuideLineType.Grid,
                GuideLineType.SafeArea
            };

            int currentType = EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", (int)GuideLineType.RuleOfThirds);

            foreach (var type in types)
            {
                GuideLineType capturedType = type;
                string name = GetGuideLineTypeName(type, isChinese);
                bool isSelected = currentType == (int)type;
                menu.AddItem(new GUIContent(name), isSelected, () =>
                {
                    EditorPrefs.SetInt("SceneShotKit_GuideLine_Type", (int)capturedType);
                    // 如果当前未启用，自动启用
                    if (!EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false))
                    {
                        EditorPrefs.SetBool("SceneShotKit_GuideLine_Enabled", true);
                        EditorPrefs.SetBool("SceneShotKit_GuideLine_ShowInSceneView", true);
                    }
                    SceneView.RepaintAll();
                    GameViewGuideLineOverlay.Refresh();
                });
            }

            menu.ShowAsContext();
        }

        private string GetGuideLineTypeShortName(GuideLineType type, bool isChinese)
        {
            if (isChinese)
            {
                switch (type)
                {
                    case GuideLineType.RuleOfThirds: return "三分法";
                    case GuideLineType.CenterCross: return "中心十字";
                    case GuideLineType.GoldenRatio: return "黄金分割";
                    case GuideLineType.Diagonal: return "对角线";
                    case GuideLineType.Grid: return "网格";
                    case GuideLineType.SafeArea: return "安全区域";
                    default: return "无";
                }
            }
            else
            {
                switch (type)
                {
                    case GuideLineType.RuleOfThirds: return "Thirds";
                    case GuideLineType.CenterCross: return "Cross";
                    case GuideLineType.GoldenRatio: return "Golden";
                    case GuideLineType.Diagonal: return "Diagonal";
                    case GuideLineType.Grid: return "Grid";
                    case GuideLineType.SafeArea: return "Safe";
                    default: return "None";
                }
            }
        }

        private string GetGuideLineTypeName(GuideLineType type, bool isChinese)
        {
            if (isChinese)
            {
                switch (type)
                {
                    case GuideLineType.RuleOfThirds: return "三分法（九宫格）";
                    case GuideLineType.CenterCross: return "中心十字线";
                    case GuideLineType.GoldenRatio: return "黄金分割";
                    case GuideLineType.Diagonal: return "对角线";
                    case GuideLineType.Grid: return "网格线";
                    case GuideLineType.SafeArea: return "安全区域";
                    default: return "无";
                }
            }
            else
            {
                switch (type)
                {
                    case GuideLineType.RuleOfThirds: return "Rule of Thirds";
                    case GuideLineType.CenterCross: return "Center Cross";
                    case GuideLineType.GoldenRatio: return "Golden Ratio";
                    case GuideLineType.Diagonal: return "Diagonal";
                    case GuideLineType.Grid: return "Grid";
                    case GuideLineType.SafeArea: return "Safe Area";
                    default: return "None";
                }
            }
        }
    }

    /// <summary>
    /// Scene View 截图工具栏 - ToolbarOverlay 实现
    /// 支持水平/垂直/面板布局，在顶部栏会像 View Options 一样展开显示
    /// </summary>
    [Overlay(typeof(SceneView), "Scene Shot Toolbar", true, defaultDockZone = DockZone.TopToolbar, defaultDockPosition = DockPosition.Top)]
    [Icon("d_Image Icon")]
    public class SceneViewScreenshotToolbar : ToolbarOverlay
    {
        // 构造函数传入所有工具栏元素 ID
        public SceneViewScreenshotToolbar() : base(
            SceneViewScreenshotToolbarIds.ScreenshotButton,
            SceneViewScreenshotToolbarIds.SettingsButton,
            SceneViewScreenshotToolbarIds.GalleryButton,
            SceneViewScreenshotToolbarIds.CreateCameraButton,
            SceneViewScreenshotToolbarIds.TimedScreenshotButton,
            SceneViewScreenshotToolbarIds.MultiplierLabel,
            SceneViewScreenshotToolbarIds.GuideLineButton,
            SceneViewScreenshotToolbarIds.GuideLineTypeDropdown
        )
        {
        }
        
        #region 功能实现

        /// <summary>
        /// 执行场景视图截图
        /// </summary>
        public static void PerformSceneViewScreenshot()
        {
            SceneView currentSceneView = SceneView.lastActiveSceneView;
            if (currentSceneView == null)
            {
                EditorUtility.DisplayDialog("Error", "No active Scene View.", "OK");
                return;
            }

            Camera sceneCamera = currentSceneView.camera;
            if (sceneCamera == null)
            {
                EditorUtility.DisplayDialog("Error", "Cannot get Scene View camera.", "OK");
                return;
            }

            int width = (int)currentSceneView.position.width;
            int height = (int)currentSceneView.position.height;
            int multiplier = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", 1);
            width *= multiplier;
            height *= multiplier;

            // 从 EditorPrefs 读取设置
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
                    if (!string.IsNullOrEmpty(objectsIdStrings))
                    {
                        string[] idStrings = objectsIdStrings.Split(';');
                        foreach (string idString in idStrings)
                        {
                            if (!string.IsNullOrEmpty(idString) && GlobalObjectId.TryParse(idString, out GlobalObjectId globalId))
                            {
                                UnityEngine.Object obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
                                if (obj is GameObject go)
                                    objectsToIsolate.Add(go);
                            }
                        }
                    }
                }
                else
                {
                    string objectIdString = EditorPrefs.GetString("Screenshot_ObjectToIsolate", "");
                    if (!string.IsNullOrEmpty(objectIdString) && GlobalObjectId.TryParse(objectIdString, out GlobalObjectId globalId))
                    {
                        objectToIsolate = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId) as GameObject;
                    }
                }
            }

            string saveFolderPath = ScreenshotTaker.GetScreenshotFolderPath();
            if (!Directory.Exists(saveFolderPath))
                Directory.CreateDirectory(saveFolderPath);

            // 批量模式
            if (isolateObject && useBatchMode && objectsToIsolate.Count > 0)
            {
                int screenshotCount = 0;
                string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");

                foreach (GameObject obj in objectsToIsolate)
                {
                    if (obj == null) continue;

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

                if (screenshotCount > 0)
                {
                    bool enableWatermark = EditorPrefs.GetBool("Screenshot_EnableWatermark", false);
                    bool enableComposer = EditorPrefs.GetBool("Screenshot_EnableComposer", false);
                    ShowScreenshotNotification(screenshotCount, saveFolderPath, enableWatermark, enableComposer);
                }
            }
            // 单对象模式
            else if (isolateObject && objectToIsolate != null)
            {
                string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string safeObjectName = string.Join("_", objectToIsolate.name.Split(Path.GetInvalidFileNameChars()));
                string fileName = $"SceneViewScreenshot_{timestamp}_{safeObjectName}.{extension}";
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
                    ScreenshotUtility.CaptureScreenshotTransparent(sceneCamera, width, height, fullPath, format, transOpt, true, objectToIsolate, expandTop, expandBottom, expandLeft, expandRight, false);
                }
                else
                {
                    ScreenshotUtility.CaptureScreenshot(sceneCamera, width, height, fullPath, format, true, objectToIsolate, false, expandTop, expandBottom, expandLeft, expandRight, false);
                }

                bool enableWatermark = EditorPrefs.GetBool("Screenshot_EnableWatermark", false);
                bool enableComposer = EditorPrefs.GetBool("Screenshot_EnableComposer", false);
                ShowScreenshotNotification(1, saveFolderPath, enableWatermark, enableComposer);
            }
            // 普通模式
            else
            {
                string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string fileName = $"SceneViewScreenshot_{timestamp}.{extension}";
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
                    ScreenshotUtility.CaptureScreenshotTransparent(sceneCamera, width, height, fullPath, format, transOpt, false, new List<GameObject>(), expandTop, expandBottom, expandLeft, expandRight, false);
                }
                else
                {
                    ScreenshotUtility.CaptureScreenshot(sceneCamera, width, height, fullPath, format, false, new List<GameObject>(), false, expandTop, expandBottom, expandLeft, expandRight, false);
                }

                bool enableWatermark = EditorPrefs.GetBool("Screenshot_EnableWatermark", false);
                bool enableComposer = EditorPrefs.GetBool("Screenshot_EnableComposer", false);
                ShowScreenshotNotification(1, saveFolderPath, enableWatermark, enableComposer);
            }
        }

        /// <summary>
        /// 从当前视角创建相机
        /// </summary>
        public static void CreateCameraFromSceneView()
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                Debug.LogWarning("[SceneShotKit] No active Scene View.");
                return;
            }

            Camera camera = sceneView.camera;
            if (camera == null)
            {
                Debug.LogWarning("[SceneShotKit] Cannot get Scene View camera.");
                return;
            }

            GameObject cameraObject = new GameObject("SceneView Camera");
            Camera newCamera = cameraObject.AddComponent<Camera>();
            newCamera.transform.position = camera.transform.position;
            newCamera.transform.rotation = camera.transform.rotation;
            newCamera.fieldOfView = camera.fieldOfView;

            Undo.RegisterCreatedObjectUndo(cameraObject, "Create Camera from Scene View");
            Selection.activeGameObject = cameraObject;

            Debug.Log($"[SceneShotKit] Camera created: {cameraObject.name}");
        }

        /// <summary>
        /// 显示截图完成通知（与 Overlay 统一格式）
        /// </summary>
        private static void ShowScreenshotNotification(int count, string folderPath, bool watermark, bool composer)
        {
            bool isChinese = EditorPrefs.GetInt("Screenshot_Language", 0) == 1;
            int multiplier = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", 1);
            int width = 0, height = 0;

            // 获取当前 SceneView 尺寸计算分辨率
            SceneView currentSceneView = SceneView.lastActiveSceneView;
            if (currentSceneView != null)
            {
                width = (int)currentSceneView.position.width * multiplier;
                height = (int)currentSceneView.position.height * multiplier;
            }

            // 读取其他模式设置
            bool transparentBackground = EditorPrefs.GetBool("Screenshot_TransparentBackground", false);
            bool isolateObject = EditorPrefs.GetBool("Screenshot_IsolateObject", false);
            bool enableExpand = EditorPrefs.GetBool("Screenshot_EnableExpand", false);

            // 构建模式信息
            string modeInfo = "";
            if (transparentBackground) modeInfo += isChinese ? "🎨 透明背景\n" : "🎨 Transparent Background\n";
            if (isolateObject) modeInfo += isChinese ? "🎯 对象聚焦\n" : "🎯 Focus Object\n";
            if (enableExpand) modeInfo += isChinese ? "📐 外扩截图\n" : "📐 Expand Screenshot\n";
            if (watermark) modeInfo += isChinese ? "🏷️ 水印\n" : "🏷️ Watermark\n";
            if (composer) modeInfo += isChinese ? "📱 合成图\n" : "📱 Device Frame\n";
            if (string.IsNullOrEmpty(modeInfo)) modeInfo = isChinese ? "标准模式" : "Standard Mode";
            else modeInfo = modeInfo.TrimEnd('\n');

            string title = isChinese ? "✅ 截图完成" : "✅ Screenshot Complete";
            string message;

            if (count > 1)
            {
                message = isChinese
                    ? $"📸 批量截图完成!\n\n✅ 共生成 {count} 张截图\n📐 分辨率: {width} x {height}\n🔍 倍率: {multiplier}x\n📂 保存路径:\n{folderPath}\n\n🔧 当前模式:\n{modeInfo}\n\n点击「打开路径」查看文件"
                    : $"📸 Batch screenshot complete!\n\n✅ Generated {count} screenshots\n📐 Resolution: {width} x {height}\n🔍 Multiplier: {multiplier}x\n📂 Save path:\n{folderPath}\n\n🔧 Current mode:\n{modeInfo}\n\nClick 'Open Path' to view files";
            }
            else
            {
                message = isChinese
                    ? $"📸 截图成功!\n\n✅ 已生成 1 张截图\n📐 分辨率: {width} x {height}\n🔍 倍率: {multiplier}x\n📂 保存路径:\n{folderPath}\n\n🔧 当前模式:\n{modeInfo}\n\n点击「打开路径」查看文件"
                    : $"📸 Screenshot successful!\n\n✅ Generated 1 screenshot\n📐 Resolution: {width} x {height}\n🔍 Multiplier: {multiplier}x\n📂 Save path:\n{folderPath}\n\n🔧 Current mode:\n{modeInfo}\n\nClick 'Open Path' to view files";
            }

            bool openFolder = EditorUtility.DisplayDialog(
                title,
                message,
                isChinese ? "打开路径" : "Open Path",
                isChinese ? "好的" : "OK"
            );

            if (openFolder)
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
                {
                    FileName = folderPath,
                    UseShellExecute = true
                });
            }
        }

        #endregion
    }
}
