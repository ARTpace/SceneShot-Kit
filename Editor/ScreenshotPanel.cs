// 文件名: ScreenshotPanel.cs
using UnityEngine;
using UnityEditor;

using System.IO;
using System.Collections.Generic;
using System;

// 定义分辨率倍率的枚举
namespace SceneShotKit
{
public enum ResolutionMultiplier
{
    x1 = 1,
    x2 = 2,
    x3 = 3
}

// 定义语言枚举
public enum Language
{
    English,
    Chinese
}

public class ScreenshotPanel : EditorWindow
{
    private const string VERSION = "1.1.0";
    
    // --- 字段 ---
    private Camera cameraToUse;
    private Vector2Int imageSize = new Vector2Int(1920, 1080);
    private string saveFolderPath = "";
    private string fileName = "Screenshot";
    private SceneShotImageFormat imageFormat = SceneShotImageFormat.PNG;
    private ResolutionMultiplier resolutionMultiplier = ResolutionMultiplier.x1;
    private bool isolateObject = false;
    private IsolateMode isolateMode = IsolateMode.Include;
    private GameObject objectToIsolate;
    private List<GameObject> objectsToIsolate = new List<GameObject>();
    private bool useBatchMode = false;
    [SerializeField] private bool useFocusAngles = false;
    [SerializeField] private List<float> focusAngles = new List<float>();
    private bool useGameViewSize = false;
    private bool transparentBackground = false;
    private List<Vector2Int> presetSizes = new List<Vector2Int>();
    private Vector2 scrollPosition;
    
    // 外扩截图参数
    private bool enableExpand = false; // 外扩功能开关
    private int expandTop = 0;
    private int expandBottom = 0;
    private int expandLeft = 0;
    private int expandRight = 0;
    private bool postProcessingEnabled = true; // 后效开关状态

    // --- 透明截图参数 ---
    private float dualAlphaThreshold = 0.005f;
    private float dualAlphaSmooth = 0.3f;
    private bool autoCorrectBackgroundBleed = true;
    private int antiAliasLevel = 1;

    // --- 水印/LOGO 参数 ---
    private bool enableWatermark = false;
    private Texture2D watermarkTexture;
    private WatermarkPosition watermarkPosition = WatermarkPosition.BottomRight;
    private float watermarkScale = 0.15f;
    private float watermarkOpacity = 0.8f;
    private int watermarkMargin = 20;

    // --- 合成图参数 ---
    private bool enableComposer = false;
    private Texture2D deviceFrameTexture;
    private Rect deviceScreenArea = new Rect(0.1f, 0.1f, 0.8f, 0.8f); // 设备屏幕区域（归一化坐标）

    // --- 全景截图参数 ---
    private bool enablePanorama = false;
    private PanoramaFormat panoramaFormat = PanoramaFormat.Equirectangular;
    private int panoramaResolution = 4096; // 全景图分辨率（宽度）
    private enum PanoramaResolutionPreset { Preview_2048, Standard_4096, HD_8192, Custom }
    private PanoramaResolutionPreset panoramaResolutionPreset = PanoramaResolutionPreset.Standard_4096;

    // --- 定时截图参数 ---
    private bool enableTimedScreenshot = false;
    private TimedScreenshotTarget timedTarget = TimedScreenshotTarget.Scene;
    private int timedHours = 0;
    private int timedMinutes = 0;
    private int timedSeconds = 30;
    private bool detectActivity = true;
    private bool useSmartDetection = true;
    private float idleThreshold = 3f;
    private enum TimedScreenshotTarget { Game, Scene }

    private Language currentLanguage; // 当前语言
    private Dictionary<string, Dictionary<Language, string>> localizedStrings; // 本地化字符串字典

    // --- 样式和颜色 ---
    private static class Styles
    {
        public static GUIStyle headerStyle;
        public static GUIStyle subHeaderStyle;
        public static GUIStyle sectionHeaderStyle;
        public static GUIStyle cardStyle;
        public static GUIStyle buttonStyle;
        public static GUIStyle bigButtonStyle;
        public static GUIStyle languageButtonStyle;
        public static GUIStyle miniLabelStyle;

        static Styles()
        {
            headerStyle = new GUIStyle(EditorStyles.largeLabel)
            {
                fontSize = 20, // 增大标题字体
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                margin = new RectOffset(0, 0, 10, 10),
                normal = { textColor = Colors.textColor }
            };

            subHeaderStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                fontSize = 13, // 增大副标题字体
                wordWrap = true,
                margin = new RectOffset(0, 0, 0, 15),
                normal = { textColor = new Color(0.7f, 0.7f, 0.7f) }
            };

            sectionHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 16, // 增大章节标题字体
                margin = new RectOffset(4, 0, 10, 8),
                normal = { textColor = Colors.textColor }
            };
            
            cardStyle = new GUIStyle("HelpBox")
            {
                padding = new RectOffset(15, 15, 15, 15),
                margin = new RectOffset(10, 10, 5, 5)
            };

            buttonStyle = new GUIStyle("button")
            {
                padding = new RectOffset(10, 10, 6, 6),
                fontSize = 13 // 增大按钮字体
            };

            bigButtonStyle = new GUIStyle("button")
            {
                fontSize = 15, // 增大大按钮字体
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(10, 10, 12, 12),
                margin = new RectOffset(10, 10, 15, 10)
            };
            
            miniLabelStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 13, // 增大迷你标签字体
                normal = { textColor = Colors.textColor }
            };
            
            languageButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                padding = new RectOffset(5, 5, 2, 2),
                normal = { textColor = Colors.textColor }
            };
            
            // 创建1x1像素的纹理用于设置按钮背景颜色
            Texture2D hoverBackground = new Texture2D(1, 1);
            hoverBackground.SetPixel(0, 0, Colors.accentColor * 0.8f);
            hoverBackground.Apply();
            
            Texture2D activeBackground = new Texture2D(1, 1);
            activeBackground.SetPixel(0, 0, Colors.accentColor);
            activeBackground.Apply();
            
            languageButtonStyle.hover.background = hoverBackground;
            languageButtonStyle.active.background = activeBackground;
        }
    }

    // 快速开关后效的方法
    private void TogglePostProcessing(bool enabled)
    {
        // 查找场景中所有的后效组件
        Component[] postProcessComponents = FindObjectsOfType<Component>();
        List<Component> postProcessingComponents = new List<Component>();

        // 识别后效组件
        foreach (var component in postProcessComponents)
        {
            string componentType = component.GetType().ToString();
            if (componentType.Contains("PostProcessVolume") || 
                componentType.Contains("Volume") || 
                componentType.Contains("PostProcessLayer"))
            {
                postProcessingComponents.Add(component);
            }
        }

        if (postProcessingComponents.Count > 0)
        {
            // 启用或禁用后效组件
            foreach (var component in postProcessingComponents)
            {
                EditorUtility.SetDirty(component.gameObject);
                MonoBehaviour monoBehaviour = component as MonoBehaviour;
                if (monoBehaviour != null)
                {
                    monoBehaviour.enabled = enabled;
                }
                else
                {
                    // 对于不是MonoBehaviour的组件（如Volume），设置其enabled属性
                    var enabledProperty = component.GetType().GetProperty("enabled");
                    if (enabledProperty != null && enabledProperty.CanWrite)
                    {
                        enabledProperty.SetValue(component, enabled, null);
                    }
                }
            }
            Debug.Log(enabled ? "已启用场景后效" : "已禁用场景后效");
        }
        else
        {
            Debug.Log(enabled ? "未在场景中找到后效组件" : "未在场景中找到后效组件");
        }
    }

    private static class Colors
    {
        public static readonly Color backgroundColor = new Color(0.16f, 0.17f, 0.18f);
        public static readonly Color primaryColor = new Color(0.22f, 0.23f, 0.25f);
        public static readonly Color accentColor = new Color(0.3f, 0.5f, 0.9f);
        public static readonly Color textColor = new Color(0.9f, 0.9f, 0.9f);
        public static readonly Color successColor = new Color(0.2f, 0.7f, 0.4f);
        public static readonly Color warningColor = new Color(0.9f, 0.6f, 0.2f);
    }

    [MenuItem("Tools/场景/SceneShot Pro")]
    public static void ShowWindow()
    {
        GetWindow<ScreenshotPanel>("SceneShot Pro");
    }

    private void OnEnable()
    {
        // 初始化本地化字符串
        InitializeLocalizedStrings();
        
        // 加载设置
        imageFormat = (SceneShotImageFormat)EditorPrefs.GetInt("Screenshot_ImageFormat", (int)SceneShotImageFormat.PNG);
        resolutionMultiplier = (ResolutionMultiplier)EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);
        saveFolderPath = EditorPrefs.GetString("Screenshot_SavePath", ScreenshotTaker.GetScreenshotFolderPath());
        fileName = EditorPrefs.GetString("Screenshot_FileName", "Screenshot");
        
        // 外扩截图参数
        enableExpand = EditorPrefs.GetBool("Screenshot_EnableExpand", false);
        expandTop = EditorPrefs.GetInt("Screenshot_ExpandTop", 0);
        expandBottom = EditorPrefs.GetInt("Screenshot_ExpandBottom", 0);
        expandLeft = EditorPrefs.GetInt("Screenshot_ExpandLeft", 0);
        expandRight = EditorPrefs.GetInt("Screenshot_ExpandRight", 0);
        
        // 加载语言设置
        currentLanguage = (Language)EditorPrefs.GetInt("Screenshot_Language", (int)Language.English);

        // 透明背景设置
        transparentBackground = EditorPrefs.GetBool("Screenshot_TransparentBackground", false);

        // 透明截图参数
        dualAlphaThreshold = EditorPrefs.GetFloat("Screenshot_AlphaThreshold", 0.005f);
        dualAlphaSmooth = EditorPrefs.GetFloat("Screenshot_AlphaSmooth", 0.3f);
        autoCorrectBackgroundBleed = EditorPrefs.GetBool("Screenshot_AutoCorrectBg", true);
        antiAliasLevel = EditorPrefs.GetInt("Screenshot_AntiAlias", 1);

        // 对象隔离设置
        isolateObject = EditorPrefs.GetBool("Screenshot_IsolateObject", false);
        isolateMode = (IsolateMode)EditorPrefs.GetInt("Screenshot_IsolateMode", (int)IsolateMode.Include);
        useBatchMode = EditorPrefs.GetBool("Screenshot_UseBatchMode", false);
        LoadObjectsToIsolate();

        // 水印设置
        enableWatermark = EditorPrefs.GetBool("Screenshot_EnableWatermark", false);
        watermarkPosition = (WatermarkPosition)EditorPrefs.GetInt("Screenshot_WatermarkPosition", (int)WatermarkPosition.BottomRight);
        watermarkScale = EditorPrefs.GetFloat("Screenshot_WatermarkScale", 0.15f);
        watermarkOpacity = EditorPrefs.GetFloat("Screenshot_WatermarkOpacity", 0.8f);
        watermarkMargin = EditorPrefs.GetInt("Screenshot_WatermarkMargin", 20);
        LoadWatermarkTexture();

        // 合成图设置
        enableComposer = EditorPrefs.GetBool("Screenshot_EnableComposer", false);
        LoadDeviceFrameTexture();
        LoadDeviceScreenArea();

        // 定时截图设置
        enableTimedScreenshot = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
        timedTarget = (TimedScreenshotTarget)EditorPrefs.GetInt("Screenshot_TimedTarget", (int)TimedScreenshotTarget.Scene);
        timedHours = EditorPrefs.GetInt("Screenshot_TimedHours", 0);
        timedMinutes = EditorPrefs.GetInt("Screenshot_TimedMinutes", 0);
        timedSeconds = EditorPrefs.GetInt("Screenshot_TimedSeconds", 30);
        detectActivity = EditorPrefs.GetBool("Screenshot_DetectActivity", true);
        useSmartDetection = EditorPrefs.GetBool("Screenshot_UseSmartDetection", true);
        idleThreshold = EditorPrefs.GetFloat("Screenshot_IdleThreshold", 3f);

        if (Camera.main != null)
        {
            cameraToUse = Camera.main;
        }
    }

    private void LoadWatermarkTexture()
    {
        string path = EditorPrefs.GetString("Screenshot_WatermarkTexturePath", "");
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            byte[] bytes = File.ReadAllBytes(path);
            watermarkTexture = new Texture2D(2, 2);
            watermarkTexture.LoadImage(bytes);
        }
    }

    private void LoadDeviceFrameTexture()
    {
        string path = EditorPrefs.GetString("Screenshot_DeviceFrameTexturePath", "");
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            byte[] bytes = File.ReadAllBytes(path);
            deviceFrameTexture = new Texture2D(2, 2);
            deviceFrameTexture.LoadImage(bytes);
        }
    }

    private void LoadDeviceScreenArea()
    {
        float x = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaX", 0.1f);
        float y = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaY", 0.1f);
        float width = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaWidth", 0.8f);
        float height = EditorPrefs.GetFloat("Screenshot_DeviceScreenAreaHeight", 0.8f);
        deviceScreenArea = new Rect(x, y, width, height);
    }

    private void LoadObjectsToIsolate()
    {
        // 加载单个对象（使用 GlobalObjectId 支持场景对象）
        string objectIdString = EditorPrefs.GetString("Screenshot_ObjectToIsolate", "");
        Debug.Log($"[ScreenshotPanel] LoadObjectsToIsolate - 单对象ID: {objectIdString}");
        if (!string.IsNullOrEmpty(objectIdString))
        {
            if (GlobalObjectId.TryParse(objectIdString, out GlobalObjectId globalId))
            {
                UnityEngine.Object obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
                objectToIsolate = obj as GameObject;
                Debug.Log($"[ScreenshotPanel] 加载单个对象: {(objectToIsolate != null ? objectToIsolate.name : "null")}");
                if (objectToIsolate == null && globalId.identifierType == 1)
                {
                    // 场景对象可能需要等待场景加载
                    Debug.Log($"[ScreenshotPanel] 场景对象暂未加载，GlobalObjectId: {objectIdString}");
                }
            }
            else
            {
                Debug.LogWarning($"[ScreenshotPanel] 无法解析 GlobalObjectId: {objectIdString}");
            }
        }

        // 加载对象列表
        objectsToIsolate.Clear();
        string objectsIdStrings = EditorPrefs.GetString("Screenshot_ObjectsToIsolate", "");
        Debug.Log($"[ScreenshotPanel] LoadObjectsToIsolate - 批量对象ID: {objectsIdStrings}");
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
                        if (obj is GameObject go)
                        {
                            objectsToIsolate.Add(go);
                        }
                    }
                }
            }
            Debug.Log($"[ScreenshotPanel] 加载批量对象数量: {objectsToIsolate.Count}");
        }
    }

    private void SaveObjectToIsolate()
    {
        if (objectToIsolate != null)
        {
            GlobalObjectId globalId = GlobalObjectId.GetGlobalObjectIdSlow(objectToIsolate);
            EditorPrefs.SetString("Screenshot_ObjectToIsolate", globalId.ToString());
            Debug.Log($"[ScreenshotPanel] 保存单个对象: {objectToIsolate.name}, GlobalObjectId: {globalId}");
        }
        else
        {
            EditorPrefs.SetString("Screenshot_ObjectToIsolate", "");
            Debug.Log("[ScreenshotPanel] 清空单个对象引用");
        }
    }

    private void SaveObjectsToIsolate()
    {
        List<string> idStrings = new List<string>();
        foreach (GameObject obj in objectsToIsolate)
        {
            if (obj != null)
            {
                GlobalObjectId globalId = GlobalObjectId.GetGlobalObjectIdSlow(obj);
                idStrings.Add(globalId.ToString());
                Debug.Log($"[ScreenshotPanel] 保存批量对象: {obj.name}, GlobalObjectId: {globalId}");
            }
        }
        string savedString = string.Join(";", idStrings);
        EditorPrefs.SetString("Screenshot_ObjectsToIsolate", savedString);
        Debug.Log($"[ScreenshotPanel] 保存批量对象列表: {savedString}");
    }

    private void OnDisable()
    {
        // 保存设置（注意：resolutionMultiplier 已在修改时实时保存，这里不再覆盖）
        EditorPrefs.SetInt("Screenshot_ImageFormat", (int)imageFormat);
        // EditorPrefs.SetInt("Screenshot_ResolutionMultiplier", (int)resolutionMultiplier); // 已在修改时保存
        EditorPrefs.SetString("Screenshot_SavePath", saveFolderPath);
        EditorPrefs.SetString("Screenshot_FileName", fileName);
        EditorPrefs.SetInt("Screenshot_ImageSizeX", imageSize.x);
        EditorPrefs.SetInt("Screenshot_ImageSizeY", imageSize.y);
        EditorPrefs.SetBool("Screenshot_UseGameViewSize", useGameViewSize);

        // 外扩截图参数
        EditorPrefs.SetBool("Screenshot_EnableExpand", enableExpand);
        EditorPrefs.SetInt("Screenshot_ExpandTop", expandTop);
        EditorPrefs.SetInt("Screenshot_ExpandBottom", expandBottom);
        EditorPrefs.SetInt("Screenshot_ExpandLeft", expandLeft);
        EditorPrefs.SetInt("Screenshot_ExpandRight", expandRight);

        // 保存语言设置
        EditorPrefs.SetInt("Screenshot_Language", (int)currentLanguage);

        // 透明背景设置
        EditorPrefs.SetBool("Screenshot_TransparentBackground", transparentBackground);

        // 透明截图参数
        EditorPrefs.SetFloat("Screenshot_AlphaThreshold", dualAlphaThreshold);
        EditorPrefs.SetFloat("Screenshot_AlphaSmooth", dualAlphaSmooth);
        EditorPrefs.SetBool("Screenshot_AutoCorrectBg", autoCorrectBackgroundBleed);
        EditorPrefs.SetInt("Screenshot_AntiAlias", antiAliasLevel);

        // 水印设置
        EditorPrefs.SetBool("Screenshot_EnableWatermark", enableWatermark);
        EditorPrefs.SetInt("Screenshot_WatermarkPosition", (int)watermarkPosition);
        EditorPrefs.SetFloat("Screenshot_WatermarkScale", watermarkScale);
        EditorPrefs.SetFloat("Screenshot_WatermarkOpacity", watermarkOpacity);
        EditorPrefs.SetInt("Screenshot_WatermarkMargin", watermarkMargin);

        // 合成图设置
        EditorPrefs.SetBool("Screenshot_EnableComposer", enableComposer);
        EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaX", deviceScreenArea.x);
        EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaY", deviceScreenArea.y);
        EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaWidth", deviceScreenArea.width);
        EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaHeight", deviceScreenArea.height);

        // 定时截图设置
        EditorPrefs.SetBool("Screenshot_EnableTimed", enableTimedScreenshot);
        EditorPrefs.SetInt("Screenshot_TimedTarget", (int)timedTarget);
        EditorPrefs.SetInt("Screenshot_TimedHours", timedHours);
        EditorPrefs.SetInt("Screenshot_TimedMinutes", timedMinutes);
        EditorPrefs.SetInt("Screenshot_TimedSeconds", timedSeconds);
        EditorPrefs.SetBool("Screenshot_DetectActivity", detectActivity);
        EditorPrefs.SetBool("Screenshot_UseSmartDetection", useSmartDetection);
        EditorPrefs.SetFloat("Screenshot_IdleThreshold", idleThreshold);
    }

    private void OnInspectorUpdate()
    {
        if (enableTimedScreenshot)
        {
            Repaint();
        }
    }
    
    // ================================================================
    // GUI
    // ================================================================
    private void OnGUI()
    {
        // 同步外部修改的设置（如从 Overlay 修改的倍数）
        resolutionMultiplier = (ResolutionMultiplier)EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", (int)ResolutionMultiplier.x1);
        enableTimedScreenshot = EditorPrefs.GetBool("Screenshot_EnableTimed", false);
        
        // 设置背景和文本颜色
        EditorGUI.DrawRect(new Rect(0, 0, position.width, position.height), Colors.backgroundColor);
        GUI.contentColor = Colors.textColor;

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        DrawHeader();
        
        DrawSection("Profiler.Video", "🎥", GetLocalizedString("Camera Settings"), DrawCameraSettings);
        DrawSection("EditorSettings Icon", "⚙️", GetLocalizedString("Basic Settings"), DrawBasicSettings);
        DrawSection("Favorite Icon", "🎯", GetLocalizedString("Advanced Features"), DrawAdvancedFeatures);
        DrawSection("SaveAs@2x", "💾", GetLocalizedString("Save Settings"), DrawSaveSettings);

        DrawValidationSummary();
        DrawQuickActions();
        
        // 版本号 - 底部
        EditorGUILayout.Space(5);
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        GUILayout.Label($"v{VERSION}", Styles.miniLabelStyle);
        GUILayout.Space(5);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndScrollView();
    }

    private GUIContent GetIconContent(string iconName, string fallbackEmoji, string text)
    {
        GUIContent icon = null;
        Debug.unityLogger.logEnabled = false;
        if (!string.IsNullOrEmpty(iconName))
        {
            icon = EditorGUIUtility.IconContent(iconName);
        }
        Debug.unityLogger.logEnabled = true;
        
        if (icon != null && icon.image != null)
        {
            icon.text = " " + text;
            return icon;
        }
        else
        {
            return new GUIContent(fallbackEmoji + " " + text);
        }
    }

    private void DrawSection(string iconName, string fallbackEmoji, string titleText, Action drawContent)
    {
        GUIContent title = GetIconContent(iconName, fallbackEmoji, titleText);
        EditorGUILayout.LabelField(title, Styles.sectionHeaderStyle);
        EditorGUILayout.BeginVertical(Styles.cardStyle);
        drawContent();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(2);
    }

    // 初始化本地化字符串
    private void InitializeLocalizedStrings()
    {
        localizedStrings = new Dictionary<string, Dictionary<Language, string>>();
        
        // 通用
        AddLocalizedString("SceneShot Pro", "SceneShot Pro", "SceneShot Pro");
        AddLocalizedString("Camera Settings", "Camera Settings", "相机设置");
        AddLocalizedString("Basic Settings", "Basic Settings", "基础设置");
        AddLocalizedString("Advanced Features", "Advanced Features", "高级功能");
        AddLocalizedString("Save Settings", "Save Settings", "保存设置");
        AddLocalizedString("Resolution", "Resolution", "分辨率");
        AddLocalizedString("Image Format", "Image Format", "图片格式");
        AddLocalizedString("Save", "Save", "保存");
        AddLocalizedString("Capture", "Capture", "截图");
        AddLocalizedString("Select Folder", "Select Folder", "选择文件夹");
        AddLocalizedString("File Name", "File Name", "文件名");
        
        // 相机设置
        AddLocalizedString("Screenshot Camera", "Screenshot Camera", "截图相机");
        AddLocalizedString("Quick Selection", "Quick Selection", "快捷选择");
        AddLocalizedString("Scene Cameras", "Scene Cameras", "场景相机");
        AddLocalizedString("More Cameras", "More Cameras", "更多相机");
        AddLocalizedString("Select this camera for screenshot", "Select this camera for screenshot", "选择此相机进行截图");
        AddLocalizedString("View all scene cameras", "View all scene cameras", "查看所有场景相机");
        AddLocalizedString("No cameras found in the scene", "No cameras found in the scene", "场景中没有找到相机");
        AddLocalizedString("Scene Post-processing", "Scene Post-processing", "场景后效");
        AddLocalizedString("PP On", "PP On", "后效");
        AddLocalizedString("PP Off", "PP Off", "后效");
        
        // 基础设置
        AddLocalizedString("Sync Game View Resolution", "Sync Game View Resolution", "同步Game视窗分辨率");
        AddLocalizedString("Resolution Multiplier", "Resolution Multiplier", "分辨率倍率");
        AddLocalizedString("Click to cycle resolution multiplier (x1, x2, x3)", "Click to cycle resolution multiplier (x1, x2, x3)", "点击切换分辨率倍率 (x1, x2, x3)");
        AddLocalizedString("Game View Size", "Game View Size", "GAME视窗尺寸");
        AddLocalizedString("Use Game View Size", "Use Game View Size for screenshot", "使用GAME视窗尺寸截图");
        AddLocalizedString("Presets", "Presets", "预设");
        AddLocalizedString("Image Format", "Image Format", "图片格式");
        
        // 高级功能
        AddLocalizedString("Object Isolation Mode", "Focus Object", "对象聚焦");
        AddLocalizedString("Batch Mode", "Batch Mode", "批量模式");
        AddLocalizedString("Target Objects List", "Target Objects List", "目标对象列表");
        AddLocalizedString("Remove this object from the list", "Remove this object from the list", "从列表中移除此对象");
        AddLocalizedString("Add Object", "Add Object", "添加对象");
        AddLocalizedString("Manually add an object to the list", "Manually add an object to the list", "手动添加一个对象到列表");
        AddLocalizedString("Target Object", "Target Object", "目标对象");
        AddLocalizedString("Please select an object to isolate for screenshot.", "Please select an object to focus.", "请选择要聚焦的对象。");
        AddLocalizedString("Transparent Background", "Transparent Background", "透明背景");
        AddLocalizedString("JPG format does not support transparent background.", "JPG format does not support transparent background.", "JPG格式不支持透明背景。");
        AddLocalizedString("Dual Color Algorithm", "Dual Color Algorithm (Precise)", "双底色算法（精确透明）");
        AddLocalizedString("White BG Color", "White Background Color", "白底背景颜色");
        AddLocalizedString("Black BG Color", "Black Background Color", "黑底背景颜色");
        AddLocalizedString("Alpha Threshold", "Alpha Threshold", "Alpha 裁切阈值");
        AddLocalizedString("Edge Smooth Strength", "Edge Smooth Strength", "边缘平滑强度");
        AddLocalizedString("Auto Correct BG Bleed", "Auto Correct BG Color Bleed", "自动校正背景色溢出");
        AddLocalizedString("Anti-alias Level", "Anti-aliasing Level", "抗锯齿级别");
        AddLocalizedString("Render Pass Count", "Render Pass Count", "渲染次数");
        AddLocalizedString("Expand Screenshot", "Expand Screenshot", "外扩截图");
        AddLocalizedString("Adjust the expanded area of the screenshot", "Adjust the expanded area of the screenshot", "调整截图的外扩区域");
        AddLocalizedString("Expand Pixel Settings", "Expand Pixel Settings", "外扩像素设置");
        AddLocalizedString("Top Expand", "Top Expand", "顶部外扩:");
        AddLocalizedString("Bottom Expand", "Bottom Expand", "底部外扩:");
        AddLocalizedString("Left Expand", "Left Expand", "左侧外扩:");
        AddLocalizedString("Right Expand", "Right Expand", "右侧外扩:");
        AddLocalizedString("Clear Expand", "Clear Expand", "清空外扩");
        AddLocalizedString("Reset all expansion values to 0", "Reset all expansion values to 0", "将所有外扩值重置为0");
        AddLocalizedString("Symmetric Expand", "Symmetric Expand", "对称外扩");
        AddLocalizedString("Left and right equal, top and bottom equal", "Left and right equal, top and bottom equal", "左右相等，上下相等");
        AddLocalizedString("Total resolution after expansion", "Total resolution after expansion", "外扩后总分辨率:");
        
        // 保存设置
        AddLocalizedString("Save Path", "Save Path", "保存路径");
        AddLocalizedString("Browse Folder", "Browse Folder", "浏览文件夹");
        AddLocalizedString("Select Save Folder", "Select Save Folder", "选择保存文件夹");
        AddLocalizedString("Common Paths", "Common Paths", "常用路径");
        AddLocalizedString("Desktop", "Desktop", "桌面");
        AddLocalizedString("Select desktop as save path", "Select desktop as save path", "选择桌面作为保存路径");
        AddLocalizedString("Pictures", "Pictures", "图片");
        AddLocalizedString("Select Pictures folder as save path", "Select Pictures folder as save path", "选择图片文件夹作为保存路径");
        AddLocalizedString("Project", "Project", "项目");
        AddLocalizedString("Select project folder as save path", "Select project folder as save path", "选择项目文件夹作为保存路径");
        AddLocalizedString("File Name", "File Name", "文件名");
        AddLocalizedString("File Name Preview", "File Name Preview", "文件名预览:");
        
        // 操作按钮
        AddLocalizedString("Capture Now", "Capture Now", "开始截图");
        
        // 验证提示
        AddLocalizedString("Please complete the following settings first:", "Please complete the following settings first:", "请先完成以下设置:");
        AddLocalizedString("Specify a screenshot camera", "Specify a screenshot camera", "指定一个截图相机");
        AddLocalizedString("Select a save folder", "Select a save folder", "选择一个保存文件夹");
        AddLocalizedString("Enter a file name prefix", "Enter a file name prefix", "输入文件名前缀");
        AddLocalizedString("Batch Mode: Select at least one target object", "Batch Mode: Select at least one target object", "批量模式：至少选择一个目标对象");
        AddLocalizedString("Batch Mode: Remove empty objects from the list", "Batch Mode: Remove empty objects from the list", "批量模式：移除列表中的空对象");
        AddLocalizedString("Single Object Mode: Select a target object", "Single Object Mode: Select a target object", "单对象模式：选择一个目标对象");
        AddLocalizedString("Resolution must be a positive number", "Resolution must be a positive number", "分辨率必须为正数");
        
        // 其他
        AddLocalizedString("Language", "Language", "语言");
        AddLocalizedString("English", "English", "英语");
        AddLocalizedString("Chinese", "Chinese", "中文");
        AddLocalizedString("Switch Language", "Switch Language", "切换语言");
        AddLocalizedString("Save current size as custom preset", "Save current size as custom preset", "保存当前尺寸为自定义预设");
        AddLocalizedString("Manage custom presets", "Manage custom presets", "管理自定义预设");
        AddLocalizedString("Delete", "Delete", "删除");
        AddLocalizedString("Cancel", "Cancel", "取消");
        AddLocalizedString("Confirm Delete", "Confirm Delete", "确认删除");
        AddLocalizedString("Are you sure you want to delete preset", "Are you sure you want to delete preset", "确定要删除预设");
        AddLocalizedString("Success", "Success", "成功");
        AddLocalizedString("Preset saved successfully", "Preset saved successfully", "已保存预设:");
        AddLocalizedString("Tip", "Tip", "提示");
        AddLocalizedString("Preset already exists or is invalid", "Preset already exists or is invalid", "该预设已存在或无效。");
        
        // 水印/LOGO 功能
        AddLocalizedString("Watermark/LOGO", "🏷️ Watermark/LOGO", "🏷️ 水印/LOGO");
        AddLocalizedString("Watermark Tooltip", "Overlay watermark image on screenshot", "在截图上叠加水印图片");
        AddLocalizedString("Watermark Image", "Watermark Image", "水印图片");
        AddLocalizedString("Position", "Position", "位置");
        AddLocalizedString("Scale", "Scale", "大小");
        AddLocalizedString("Opacity", "Opacity", "透明度");
        AddLocalizedString("Margin", "Margin", "边距");
        AddLocalizedString("Watermark Select Warning", "Please select a watermark image (PNG with transparency recommended)", "请选择水印图片（建议使用带透明通道的 PNG）");
        
        // 合成图功能
        AddLocalizedString("Device Frame", "📱 Device Frame", "📱 合成图");
        AddLocalizedString("Device Frame Tooltip", "Embed screenshot into device frame (e.g., phone bezel)", "将截图嵌入设备外壳（如手机边框）");
        AddLocalizedString("Device Frame Image", "Device Frame Image", "设备外壳图片");
        AddLocalizedString("Screen Area", "Screen Area (Normalized 0-1)", "屏幕区域（归一化坐标 0-1）");
        AddLocalizedString("X Position", "X Position", "X 位置");
        AddLocalizedString("Y Position", "Y Position", "Y 位置");
        AddLocalizedString("Width", "Width", "宽度");
        AddLocalizedString("Height", "Height", "高度");
        AddLocalizedString("Device Frame Select Warning", "Please select a device frame image (e.g., iPhone bezel)", "请选择设备外壳图片（如 iPhone 边框）");
        
        // 全景截图
        AddLocalizedString("Panorama", "Panorama", "全景截图");
        AddLocalizedString("Panorama Tooltip", "Capture 360° panoramic screenshots for VR and Skybox", "拍摄 360° 全景截图，用于 VR 和 Skybox");
        AddLocalizedString("Panorama Format", "Format", "格式");
        AddLocalizedString("Cubemap", "Cubemap (6 images)", "Cubemap (6张图)");
        AddLocalizedString("Equirectangular", "Equirectangular (2:1)", "Equirectangular (2:1)");
        AddLocalizedString("Panorama Resolution", "Resolution", "分辨率");
        AddLocalizedString("Panorama Resolution Preset", "Preset", "预设");
        AddLocalizedString("Preview 2048", "Preview (2048)", "预览 (2048)");
        AddLocalizedString("Standard 4096", "Standard (4096)", "标准 (4096)");
        AddLocalizedString("HD 8192", "HD (8192)", "高清 (8192)");
        AddLocalizedString("Custom Resolution", "Custom", "自定义");
        AddLocalizedString("Panorama Resolution Width", "Width", "宽度");
        AddLocalizedString("Panorama Output Info", "Output: {0} × {1}", "输出: {0} × {1}");
        AddLocalizedString("Panorama Cubemap Info", "6 images × {0} × {0}", "6 张图 × {0} × {0}");
        AddLocalizedString("Panorama Capture Complete", "✅ Panorama Capture Complete", "✅ 全景截图完成");
        AddLocalizedString("Panorama Capture Message", "🌐 Panorama screenshot complete!\n\n📐 Format: {0}\n📏 Resolution: {1}\n📂 Save path:\n{2}\n\nClick 'Open Path' to view files", "🌐 全景截图完成!\n\n📐 格式: {0}\n📏 分辨率: {1}\n📂 保存路径:\n{2}\n\n点击「打开路径」查看文件");
        
        // 水印位置枚举
        AddLocalizedString("TopLeft", "Top Left", "左上");
        AddLocalizedString("TopRight", "Top Right", "右上");
        AddLocalizedString("BottomLeft", "Bottom Left", "左下");
        AddLocalizedString("BottomRight", "Bottom Right", "右下");
        AddLocalizedString("Center", "Center", "居中");
        
        // 批量模式
        AddLocalizedString("Add Selected Objects", "🎯 Add Selected", "🎯 添加选中对象");
        AddLocalizedString("Add Selected Objects Tooltip", "Add all currently selected objects to the list", "添加当前选中的所有对象到列表");
        AddLocalizedString("Clear List", "🧹 Clear List", "🧹 清空列表");
        AddLocalizedString("Clear List Tooltip", "Clear all selected objects", "清空所有已选择的对象");
        AddLocalizedString("Confirm Clear", "Confirm Clear", "确认清空");
        AddLocalizedString("Confirm Clear Message", "Are you sure you want to clear {0} objects from the list?", "确定要清空列表中的 {0} 个对象吗？");
        AddLocalizedString("Confirm", "Confirm", "确定");
        
        // 截图完成对话框
        AddLocalizedString("Batch Screenshot Complete", "✅ Batch Screenshot Complete", "✅ 批量截图完成");
        AddLocalizedString("Batch Screenshot Message", "📸 Batch screenshot complete!\n\n✅ Generated {0} screenshots\n📐 Resolution: {1} x {2}\n🔍 Multiplier: {3}x\n📂 Save path:\n{4}\n\n🔧 Current mode:\n{5}\n\nClick 'Open Path' to view files", "📸 批量截图完成!\n\n✅ 共生成 {0} 张截图\n📐 分辨率: {1} x {2}\n🔍 倍率: {3}x\n📂 保存路径:\n{4}\n\n🔧 当前模式:\n{5}\n\n点击「打开路径」查看文件");
        AddLocalizedString("Open Path", "Open Path", "打开路径");
        AddLocalizedString("OK", "OK", "好的");
        
        // 模式信息
        AddLocalizedString("Transparent Background Mode", "🎨 Transparent Background", "🎨 透明背景");
        AddLocalizedString("Focus Object Mode", "🎯 Focus Object", "🎯 对象聚焦");
        AddLocalizedString("Expand Screenshot Mode", "📐 Expand Screenshot", "📐 外扩截图");
        AddLocalizedString("Standard Mode", "Standard Mode", "标准模式");
        AddLocalizedString("Watermark Mode", "🏷️ Watermark", "🏷️ 水印");
        AddLocalizedString("Device Frame Mode", "📱 Device Frame", "📱 合成图");
        
        // 快捷操作
        AddLocalizedString("Quick Actions", "Quick Actions", "快捷操作");
        AddLocalizedString("Open Screenshot Folder", "Open Screenshot Folder", "截图文件夹");
        AddLocalizedString("View Gallery", "View Gallery", "查看图库");
        
        // 高级功能按钮
        AddLocalizedString("Features", "Features", "功能选项");
        AddLocalizedString("Focus", "Focus Object", "对象聚焦");
        AddLocalizedString("Transparent", "Transparent BG", "透明背景");
        AddLocalizedString("Expand", "Expand Area", "外扩截图");
        AddLocalizedString("Watermark", "Watermark", "水印LOGO");
        AddLocalizedString("Frame", "Device Frame", "设备合成");
        
        // 功能按钮提示
        AddLocalizedString("Focus Tooltip", "Isolate and focus on a specific object for screenshot", "隔离并聚焦于特定对象进行截图");
        AddLocalizedString("Focus Mode", "Mode", "聚焦模式");
        AddLocalizedString("Transparent Tooltip", "Enable transparent background for PNG screenshots", "为 PNG 截图启用透明背景");
        AddLocalizedString("Expand Tooltip", "Expand screenshot area beyond camera viewport", "扩展截图区域超出相机视口范围");
        AddLocalizedString("Frame Tooltip", "Embed screenshot into device frame (e.g., phone bezel)", "将截图嵌入设备外壳（如手机边框）");
        AddLocalizedString("Guide Lines", "Guide Lines", "辅助线");
        AddLocalizedString("Guide Lines Tooltip", "Display composition guide lines in Scene View", "在场景视图中显示构图辅助线");
        AddLocalizedString("Guide Line Type", "Guide Line Type", "辅助线类型");
        AddLocalizedString("Line Style", "Line Style", "线条样式");
        AddLocalizedString("Line Thickness", "Line Thickness", "线条粗细");
        AddLocalizedString("Line Color", "Line Color", "线条颜色");
        AddLocalizedString("Opacity", "Opacity", "透明度");
        AddLocalizedString("Grid Settings", "Grid Settings", "网格设置");
        AddLocalizedString("Grid Density", "Grid Density", "网格密度");
        AddLocalizedString("Grid", "Grid", "网格");
        AddLocalizedString("Grid Mode", "Grid Mode", "网格模式");
        AddLocalizedString("Square", "Square", "正方形");
        AddLocalizedString("Rectangle", "Rectangle", "长方形");
        AddLocalizedString("View Settings", "View Settings", "显示设置");
        AddLocalizedString("Enable Guide Lines", "Enable", "启用");
        AddLocalizedString("Guide Lines", "Guide Lines", "辅助线");
        AddLocalizedString("Show in Scene View", "Scene", "Scene");
        AddLocalizedString("Show in Game View", "Game", "Game");
        AddLocalizedString("Include in Screenshot", "Screenshot", "截图");
        AddLocalizedString("Show Center Point", "Center", "中心点");
        AddLocalizedString("Safe Area Settings", "Safe Area Settings", "安全区域设置");
        AddLocalizedString("Margin", "Margin", "边距");
        AddLocalizedString("Center Point", "Center Point", "中心点");
        AddLocalizedString("Center Point Size", "Center Point Size", "中心点大小");
        AddLocalizedString("Display", "Display", "显示");
        AddLocalizedString("Guide Lines shown in Game View", "Guide lines will be shown in Game View during Play mode", "辅助线将在 Play 模式的 Game 视图中显示");
        AddLocalizedString("Screenshot", "Screenshot", "截图");
        AddLocalizedString("Guide Lines will be included", "Guide lines will be included in the final screenshot", "辅助线将包含在最终截图中");
        AddLocalizedString("Guide Lines editor only", "Guide lines are visible only in editor", "辅助线仅在编辑器中可见");

        // 定时截图
        AddLocalizedString("Timed", "⏱️ Timed Screenshot", "⏱️ 定时截图");
        AddLocalizedString("Timed Tooltip", "Automatically capture screenshots at set intervals", "按设定的时间间隔自动捕获截图");
        

        AddLocalizedString("Timed Target", "Target", "截图目标");
        AddLocalizedString("Interval Time", "Interval Time", "间隔时间");
        AddLocalizedString("Hours", "Hours", "时");
        AddLocalizedString("Minutes", "Minutes", "分");
        AddLocalizedString("Seconds", "Seconds", "秒");
        AddLocalizedString("Total Interval", "Total", "总间隔");
        AddLocalizedString("Detect Activity", "Detect Activity", "检测操作");
        AddLocalizedString("Smart Detection", "Smart Detection", "智能检测");
        AddLocalizedString("Idle Threshold (sec)", "Idle Threshold (sec)", "空闲阈值（秒）");
        AddLocalizedString("Next Capture", "Next Capture", "下次截图");
        AddLocalizedString("Active", "Active", "活跃");
        AddLocalizedString("Idle", "Idle", "空闲");
        AddLocalizedString("Capture Count", "Capture Count", "已捕获次数");
        AddLocalizedString("Timed Status", "Status", "运行状态");
        AddLocalizedString("Running", "Running", "运行中");
        AddLocalizedString("Stopped", "Stopped", "已停止");
    }
    
    // 添加本地化字符串
    private void AddLocalizedString(string key, string english, string chinese)
    {
        localizedStrings[key] = new Dictionary<Language, string>();
        localizedStrings[key][Language.English] = english;
        localizedStrings[key][Language.Chinese] = chinese;
    }
    
    // 获取本地化字符串
    private string GetLocalizedString(string key)
    {
        if (localizedStrings.ContainsKey(key) && localizedStrings[key].ContainsKey(currentLanguage))
        {
            return localizedStrings[key][currentLanguage];
        }
        return key; // 默认返回键名
    }
    
    // 切换语言
    private void ToggleLanguage()
    {
        currentLanguage = (currentLanguage == Language.English) ? Language.Chinese : Language.English;
        Debug.Log("Language switched to: " + currentLanguage);
    }
    
    private void DrawHeader()
    {
        EditorGUILayout.BeginVertical();
        
        // 创建带图标和文字的标题行
        GUILayout.BeginHorizontal();
        GUILayout.Space(5);
        
        // 使用Unity内置相机图标
        GUIContent headerContent = new GUIContent();
        headerContent.image = EditorGUIUtility.IconContent("Camera Icon").image;
        headerContent.text = "📷 " + GetLocalizedString("SceneShot Pro");
        
        GUILayout.Label(headerContent, Styles.headerStyle);
        
        // 添加灵活空间
        GUILayout.FlexibleSpace();
        
        // 语言切换按钮
        string langButtonText = currentLanguage == Language.English ? "EN" : "中文";
        GUIContent langContent = new GUIContent(langButtonText, GetLocalizedString("Switch Language"));
        if (GUILayout.Button(langContent, Styles.languageButtonStyle, GUILayout.Width(50)))
        {
            ToggleLanguage();
        }
        
        GUILayout.Space(5);
        GUILayout.EndHorizontal();
        
        // 立即截图按钮行
        GUILayout.BeginHorizontal();
        GUILayout.Space(5);
        
        bool isReady = ValidateInputs();
        GUI.enabled = isReady;

        var originalColor = GUI.backgroundColor;
        GUI.backgroundColor = isReady ? Colors.accentColor : new Color(0.5f, 0.5f, 0.5f, 0.5f);

        if (GUILayout.Button(GetIconContent("Image Icon", "📸", GetLocalizedString("Capture Now")), Styles.bigButtonStyle))
        {
            ExecuteScreenshot();
        }

        GUI.backgroundColor = originalColor;
        GUI.enabled = true;
        
        GUILayout.Space(5);
        GUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }

    private void DrawCameraSettings()
    {
        // 截图相机
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(GetLocalizedString("Screenshot Camera"), GUILayout.Width(EditorGUIUtility.labelWidth - 5));
        cameraToUse = (Camera)EditorGUILayout.ObjectField(cameraToUse, typeof(Camera), true);
        EditorGUILayout.EndHorizontal();

        // 场景相机下拉选择 + 后效开关
        Camera[] sceneCameras = FindObjectsOfType<Camera>();
        if (sceneCameras.Length > 0)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(GetLocalizedString("Scene Cameras"), GUILayout.Width(EditorGUIUtility.labelWidth - 5), GUILayout.Height(24));
            
            // 构建相机名称数组
            string[] cameraNames = new string[sceneCameras.Length];
            int selectedIndex = -1;
            for (int i = 0; i < sceneCameras.Length; i++)
            {
                cameraNames[i] = $"🎥 {sceneCameras[i].name}";
                if (cameraToUse == sceneCameras[i])
                {
                    selectedIndex = i;
                }
            }
            
            // 下拉菜单选择
            int newIndex = EditorGUILayout.Popup(selectedIndex, cameraNames, GUILayout.Height(24));
            if (newIndex != selectedIndex && newIndex >= 0)
            {
                cameraToUse = sceneCameras[newIndex];
                Selection.activeGameObject = cameraToUse.gameObject;
                SceneView.FrameLastActiveSceneView();
            }
            
            // 后效开关文字按钮
            string ppText = postProcessingEnabled ? GetLocalizedString("PP On") : GetLocalizedString("PP Off");
            string ppTooltip = postProcessingEnabled 
                ? (currentLanguage == Language.Chinese ? "后效已开启，点击关闭" : "Post-processing enabled, click to disable")
                : (currentLanguage == Language.Chinese ? "后效已关闭，点击开启" : "Post-processing disabled, click to enable");
            GUI.color = postProcessingEnabled ? new Color(0.4f, 0.6f, 1f) : new Color(0.6f, 0.6f, 0.6f);
            if (GUILayout.Button(new GUIContent(ppText, ppTooltip), Styles.buttonStyle, GUILayout.Width(50), GUILayout.Height(24)))
            {
                postProcessingEnabled = !postProcessingEnabled;
                TogglePostProcessing(postProcessingEnabled);
            }
            GUI.color = Color.white;
            
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            EditorGUILayout.HelpBox(GetLocalizedString("No cameras found in the scene"), MessageType.Warning);
        }
    }

    private void DrawBasicSettings()
    {
        // --- 分辨率 ---
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(GetLocalizedString("Resolution"), GUILayout.Width(EditorGUIUtility.labelWidth - 5));
        
        // 全景截图模式
        if (enablePanorama)
        {
            GUI.enabled = false;
            int panoramaWidth = panoramaResolution;
            int panoramaHeight = panoramaResolution / 2;
            EditorGUILayout.Vector2IntField("", new Vector2Int(panoramaWidth, panoramaHeight), GUILayout.Height(20));
            GUI.enabled = true;
            EditorGUILayout.LabelField("🌐 全景", EditorStyles.miniLabel, GUILayout.Width(60));
        }
        else
        {
            // 如果选择了 Game 视窗尺寸，自动同步分辨率
            if (useGameViewSize)
            {
                Vector2Int gameViewSize = GetGameViewSize();
                if (gameViewSize.x > 0 && gameViewSize.y > 0)
                {
                    imageSize = gameViewSize;
                }
                GUI.enabled = false;
            }
            
            imageSize = EditorGUILayout.Vector2IntField("", imageSize, GUILayout.Height(20));
            GUI.enabled = true;
            
            // 显示倍率后的实际分辨率
            if ((int)resolutionMultiplier > 1)
            {
                int displayWidth = imageSize.x * (int)resolutionMultiplier;
                int displayHeight = imageSize.y * (int)resolutionMultiplier;
                EditorGUILayout.LabelField($"→ {displayWidth} x {displayHeight}", EditorStyles.miniLabel, GUILayout.Width(100));
            }
        }
        
        EditorGUILayout.EndHorizontal();

        // 预设（包含 Game 视窗尺寸选项和倍率按钮）
        DrawResolutionPresets();

        // 图片格式 - 按钮形式
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(GetLocalizedString("Image Format"), GUILayout.Width(EditorGUIUtility.labelWidth - 5));
        
        SceneShotImageFormat[] formats = new SceneShotImageFormat[] { SceneShotImageFormat.PNG, SceneShotImageFormat.JPG, SceneShotImageFormat.TGA, SceneShotImageFormat.EXR };
        string[] formatNames = new string[] { "PNG", "JPG", "TGA", "EXR" };
        
        for (int i = 0; i < formats.Length; i++)
        {
            bool isSelected = imageFormat == formats[i];
            GUI.color = isSelected ? new Color(0.4f, 0.6f, 1f) : Color.white;
            if (GUILayout.Toggle(isSelected, formatNames[i], "Button", GUILayout.Width(50), GUILayout.Height(22)))
            {
                if (!isSelected)
                {
                    imageFormat = formats[i];
                    EditorPrefs.SetInt("Screenshot_ImageFormat", (int)imageFormat);
                }
            }
        }
        GUI.color = Color.white;
        EditorGUILayout.EndHorizontal();
    }

    private void DrawResolutionPresets()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(GetLocalizedString("Presets"), GUILayout.Width(EditorGUIUtility.labelWidth - 5));

        // 全景截图模式下禁用预设
        if (enablePanorama)
        {
            GUI.enabled = false;
            EditorGUILayout.Popup(0, new string[] { "全景模式" });
            GUILayout.Space(30);
            GUILayout.Space(30);
            GUI.enabled = true;
            
            // 倍率按钮也禁用
            EditorGUILayout.EndHorizontal();
            return;
        }

        // --- 预设数据准备 ---
        List<string> presetOptions = new List<string>();
        List<Vector2Int?> presetValues = new List<Vector2Int?>();
        
        // Game 视窗尺寸选项（特殊值 null 表示使用 Game 视窗）
        presetOptions.Add("🎮 Game 视窗尺寸");
        presetValues.Add(null);
        
        presetOptions.AddRange(new string[] { "1080p (1920x1080)", "2K (2560x1440)", "4K (3840x2160)", "方形 (1080x1080)", "竖屏 (720x1280)" });
        presetValues.AddRange(new Vector2Int?[] { new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(3840, 2160), new Vector2Int(1080, 1080), new Vector2Int(720, 1280) });
        foreach (var size in presetSizes)
        {
            presetOptions.Add($"自定义 ({size.x}x{size.y})");
            presetValues.Add(size);
        }
        presetOptions.Add("自定义...");

        // --- 预设下拉菜单 ---
        int currentIndex;
        if (useGameViewSize)
        {
            currentIndex = 0; // Game 视窗尺寸选项
        }
        else
        {
            currentIndex = presetValues.FindIndex(p => p.HasValue && p.Value == imageSize);
            if (currentIndex == -1) currentIndex = presetOptions.Count - 1;
        }
        
        int newIndex = EditorGUILayout.Popup(currentIndex, presetOptions.ToArray());
        if (newIndex != currentIndex)
        {
            if (newIndex == 0)
            {
                // 选择了 Game 视窗尺寸
                useGameViewSize = true;
                EditorPrefs.SetBool("Screenshot_UseGameViewSize", true);
            }
            else if (newIndex < presetValues.Count && presetValues[newIndex].HasValue)
            {
                useGameViewSize = false;
                imageSize = presetValues[newIndex].Value;
                EditorPrefs.SetBool("Screenshot_UseGameViewSize", false);
            }
        }

        // --- 图标按钮 ---
        // 保存预设按钮
        if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("SaveAs@2x").image, GetLocalizedString("Save current size as custom preset")), GUILayout.Width(30), GUILayout.Height(20)))
        {
            if (imageSize.x > 0 && imageSize.y > 0 && !presetSizes.Contains(imageSize))
            {
                presetSizes.Add(imageSize);
                EditorUtility.DisplayDialog(GetLocalizedString("Success"), $"{GetLocalizedString("Preset saved successfully")} {imageSize.x}x{imageSize.y}", "OK");
                GUIUtility.ExitGUI();
            }
            else
            {
                EditorUtility.DisplayDialog(GetLocalizedString("Tip"), GetLocalizedString("Preset already exists or is invalid"), "OK");
                GUIUtility.ExitGUI();
            }
        }

        // 管理预设按钮
        if (presetSizes.Count > 0)
        {
            if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("d_TerrainInspector.TerrainToolSettings On").image, GetLocalizedString("Manage custom presets")), GUILayout.Width(30), GUILayout.Height(20)))
            {
                GenericMenu menu = new GenericMenu();
                for (int i = 0; i < presetSizes.Count; i++)
                {
                    int index = i; // Capture variable
                    menu.AddItem(new GUIContent($"🗑️ Delete {presetSizes[i].x}x{presetSizes[i].y}"), false, () => {
                        if (EditorUtility.DisplayDialog(GetLocalizedString("Confirm Delete"), $"{GetLocalizedString("Are you sure you want to delete preset")} {presetSizes[index].x}x{presetSizes[index].y}?", GetLocalizedString("Delete"), GetLocalizedString("Cancel")))
                        {
                            presetSizes.RemoveAt(index);
                        }
                    });
                }
                menu.ShowAsContext();
            }
        }
        
        // 分辨率倍率循环按钮
        string multiplierLabel = $"x{(int)resolutionMultiplier}";
        if (GUILayout.Button(new GUIContent(multiplierLabel, GetLocalizedString("Resolution Multiplier")), Styles.buttonStyle, GUILayout.Width(40), GUILayout.Height(20)))
        {
            int currentMultiplier = (int)resolutionMultiplier;
            if (currentMultiplier == 1) resolutionMultiplier = ResolutionMultiplier.x2;
            else if (currentMultiplier == 2) resolutionMultiplier = ResolutionMultiplier.x3;
            else resolutionMultiplier = ResolutionMultiplier.x1;
            EditorPrefs.SetInt("Screenshot_ResolutionMultiplier", (int)resolutionMultiplier);
        }
        
        EditorGUILayout.EndHorizontal();
    }

    private void DrawAdvancedFeatures()
    {
        // 对象聚焦
        DrawFeatureRow(
            "SceneViewVisibility", "🎯",
            GetLocalizedString("Focus"),
            GetLocalizedString("Focus Tooltip"),
            ref isolateObject,
            "Screenshot_IsolateObject",
            () =>
            {
                // 聚焦模式选择
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(GetLocalizedString("Focus Mode"), GUILayout.Width(EditorGUIUtility.labelWidth - 5));
                IsolateMode[] modes = new IsolateMode[] { IsolateMode.Include, IsolateMode.Exclude };
                string[] modeNames = new string[] { 
                    currentLanguage == Language.Chinese ? "选择对象" : "Include", 
                    currentLanguage == Language.Chinese ? "排除对象" : "Exclude" 
                };
                for (int i = 0; i < modes.Length; i++)
                {
                    bool isSelected = isolateMode == modes[i];
                    GUI.color = isSelected ? new Color(0.4f, 0.6f, 1f) : Color.white;
                    if (GUILayout.Toggle(isSelected, modeNames[i], "Button", GUILayout.Width(70), GUILayout.Height(20)))
                    {
                        if (!isSelected)
                        {
                            isolateMode = modes[i];
                            EditorPrefs.SetInt("Screenshot_IsolateMode", (int)isolateMode);
                        }
                    }
                }
                GUI.color = Color.white;
                EditorGUILayout.EndHorizontal();
                
                // 批量模式只支持"选择对象"模式
                bool canUseBatchMode = isolateMode == IsolateMode.Include;
                if (!canUseBatchMode && useBatchMode)
                {
                    useBatchMode = false;
                    EditorPrefs.SetBool("Screenshot_UseBatchMode", false);
                }
                
                EditorGUI.BeginChangeCheck();
                using (new EditorGUI.DisabledScope(!canUseBatchMode))
                {
                    useBatchMode = EditorGUILayout.Toggle(GetLocalizedString("Batch Mode"), useBatchMode);
                }
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetBool("Screenshot_UseBatchMode", useBatchMode);
                }
                
                if (!canUseBatchMode)
                {
                    EditorGUILayout.HelpBox(
                        currentLanguage == Language.Chinese ? "批量模式仅支持「选择对象」模式" : "Batch mode only supports Include mode",
                        MessageType.Info);
                }
                
                if (canUseBatchMode) DrawFocusAngles();

                if (useBatchMode && canUseBatchMode)
                {
                    for (int i = 0; i < objectsToIsolate.Count; i++)
                    {
                        EditorGUILayout.BeginHorizontal();
                        EditorGUI.BeginChangeCheck();
                        GameObject newObj = (GameObject)EditorGUILayout.ObjectField(objectsToIsolate[i], typeof(GameObject), true);
                        if (EditorGUI.EndChangeCheck())
                        {
                            objectsToIsolate[i] = newObj;
                            SaveObjectsToIsolate();
                        }
                        if (GUILayout.Button("✕", GUILayout.Width(24)))
                        {
                            objectsToIsolate.RemoveAt(i);
                            SaveObjectsToIsolate();
                            i--;
                        }
                        EditorGUILayout.EndHorizontal();
                    }
                    
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("➕", GUILayout.Width(30)))
                    {
                        objectsToIsolate.Add(null);
                        SaveObjectsToIsolate();
                    }
                    if (GUILayout.Button(GetLocalizedString("Add Selected Objects"), GUILayout.Height(20)))
                    {
                        foreach (GameObject selectedObj in Selection.gameObjects)
                        {
                            if (!objectsToIsolate.Contains(selectedObj))
                            {
                                objectsToIsolate.Add(selectedObj);
                            }
                        }
                        SaveObjectsToIsolate();
                    }
                    EditorGUILayout.EndHorizontal();
                    
                    if (objectsToIsolate.Count == 0 || objectsToIsolate.Contains(null))
                    {
                        EditorGUILayout.HelpBox(GetLocalizedString("Please select an object to isolate for screenshot."), MessageType.Warning);
                    }
                }
                else
                {
                    EditorGUI.BeginChangeCheck();
                    GameObject newObject = (GameObject)EditorGUILayout.ObjectField(GetLocalizedString("Target Object"), objectToIsolate, typeof(GameObject), true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        objectToIsolate = newObject;
                        SaveObjectToIsolate();
                    }
                    if (objectToIsolate == null)
                    {
                        EditorGUILayout.HelpBox(GetLocalizedString("Please select an object to isolate for screenshot."), MessageType.Warning);
                    }
                }
            }
        );
        
        // 透明背景
        DrawFeatureRow(
            "Texture Icon", "🔲",
            GetLocalizedString("Transparent"),
            GetLocalizedString("Transparent Tooltip"),
            ref transparentBackground,
            "Screenshot_TransparentBackground",
            () =>
            {
                if (imageFormat == SceneShotImageFormat.JPG)
                {
                    EditorGUILayout.HelpBox(GetLocalizedString("JPG format does not support transparent background."), MessageType.Warning);
                }
                
                EditorGUI.BeginChangeCheck();
                dualAlphaThreshold = EditorGUILayout.Slider(GetLocalizedString("Alpha Threshold"), dualAlphaThreshold, 0f, 0.05f);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetFloat("Screenshot_AlphaThreshold", dualAlphaThreshold);
                }
                
                EditorGUI.BeginChangeCheck();
                dualAlphaSmooth = EditorGUILayout.Slider(GetLocalizedString("Edge Smooth Strength"), dualAlphaSmooth, 0f, 1f);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetFloat("Screenshot_AlphaSmooth", dualAlphaSmooth);
                }
                
                EditorGUI.BeginChangeCheck();
                autoCorrectBackgroundBleed = EditorGUILayout.Toggle(GetLocalizedString("Auto Correct BG Bleed"), autoCorrectBackgroundBleed);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetBool("Screenshot_AutoCorrectBg", autoCorrectBackgroundBleed);
                }
                
                EditorGUI.BeginChangeCheck();
                antiAliasLevel = EditorGUILayout.IntSlider(GetLocalizedString("Anti-alias Level"), antiAliasLevel, 1, 8);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_AntiAlias", antiAliasLevel);
                }
            }
        );
        
        // 外扩截图
        DrawFeatureRow(
            "RectTransform Icon", "⬛",
            GetLocalizedString("Expand"),
            GetLocalizedString("Expand Tooltip"),
            ref enableExpand,
            "Screenshot_EnableExpand",
            () =>
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(GetLocalizedString("Top Expand"), GUILayout.Width(70));
                EditorGUI.BeginChangeCheck();
                expandTop = EditorGUILayout.IntField(expandTop, GUILayout.Width(50));
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_ExpandTop", expandTop);
                }
                expandTop = Mathf.Max(0, expandTop);
                
                EditorGUILayout.LabelField(GetLocalizedString("Bottom Expand"), GUILayout.Width(70));
                EditorGUI.BeginChangeCheck();
                expandBottom = EditorGUILayout.IntField(expandBottom, GUILayout.Width(50));
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_ExpandBottom", expandBottom);
                }
                expandBottom = Mathf.Max(0, expandBottom);
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(GetLocalizedString("Left Expand"), GUILayout.Width(70));
                EditorGUI.BeginChangeCheck();
                expandLeft = EditorGUILayout.IntField(expandLeft, GUILayout.Width(50));
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_ExpandLeft", expandLeft);
                }
                expandLeft = Mathf.Max(0, expandLeft);
                
                EditorGUILayout.LabelField(GetLocalizedString("Right Expand"), GUILayout.Width(70));
                EditorGUI.BeginChangeCheck();
                expandRight = EditorGUILayout.IntField(expandRight, GUILayout.Width(50));
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_ExpandRight", expandRight);
                }
                expandRight = Mathf.Max(0, expandRight);
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(GetLocalizedString("Clear Expand"), GUILayout.Width(80)))
                {
                    expandTop = expandBottom = expandLeft = expandRight = 0;
                }
                if (GUILayout.Button(GetLocalizedString("Symmetric Expand"), GUILayout.Width(80)))
                {
                    int horizontal = Mathf.Max(expandLeft, expandRight);
                    int vertical = Mathf.Max(expandTop, expandBottom);
                    expandLeft = expandRight = horizontal;
                    expandTop = expandBottom = vertical;
                }
                EditorGUILayout.EndHorizontal();
                
                if (expandTop > 0 || expandBottom > 0 || expandLeft > 0 || expandRight > 0)
                {
                    int totalWidth = imageSize.x + expandLeft + expandRight;
                    int totalHeight = imageSize.y + expandTop + expandBottom;
                    EditorGUILayout.HelpBox($"{GetLocalizedString("Total resolution after expansion")} {totalWidth} x {totalHeight}", MessageType.Info);
                }
            }
        );
        
        // 水印
        DrawFeatureRow(
            "d_ToggleUVOverlay", "🏷️",
            GetLocalizedString("Watermark"),
            GetLocalizedString("Watermark Tooltip"),
            ref enableWatermark,
            "Screenshot_EnableWatermark",
            () =>
            {
                EditorGUI.BeginChangeCheck();
                Texture2D newWatermark = (Texture2D)EditorGUILayout.ObjectField(GetLocalizedString("Watermark Image"), watermarkTexture, typeof(Texture2D), false);
                if (EditorGUI.EndChangeCheck())
                {
                    watermarkTexture = newWatermark;
                    SaveWatermarkTexturePath();
                }
                
                EditorGUI.BeginChangeCheck();
                watermarkPosition = (WatermarkPosition)EditorGUILayout.EnumPopup(GetLocalizedString("Position"), watermarkPosition);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_WatermarkPosition", (int)watermarkPosition);
                }
                
                EditorGUI.BeginChangeCheck();
                watermarkScale = EditorGUILayout.Slider(GetLocalizedString("Scale"), watermarkScale, 0.05f, 0.5f);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetFloat("Screenshot_WatermarkScale", watermarkScale);
                }
                
                EditorGUI.BeginChangeCheck();
                watermarkOpacity = EditorGUILayout.Slider(GetLocalizedString("Opacity"), watermarkOpacity, 0.1f, 1f);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetFloat("Screenshot_WatermarkOpacity", watermarkOpacity);
                }
                
                EditorGUI.BeginChangeCheck();
                watermarkMargin = EditorGUILayout.IntSlider(GetLocalizedString("Margin"), watermarkMargin, 0, 100);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_WatermarkMargin", watermarkMargin);
                }
                
                if (watermarkTexture == null)
                {
                    EditorGUILayout.HelpBox(GetLocalizedString("Watermark Select Warning"), MessageType.Warning);
                }
            }
        );
        
        // 合成图
        DrawFeatureRow(
            "d_SceneViewRGB", "📱",
            GetLocalizedString("Frame"),
            GetLocalizedString("Frame Tooltip"),
            ref enableComposer,
            "Screenshot_EnableComposer",
            () =>
            {
                EditorGUI.BeginChangeCheck();
                Texture2D newFrame = (Texture2D)EditorGUILayout.ObjectField(GetLocalizedString("Device Frame Image"), deviceFrameTexture, typeof(Texture2D), false);
                if (EditorGUI.EndChangeCheck())
                {
                    deviceFrameTexture = newFrame;
                    SaveDeviceFrameTexturePath();
                }
                
                EditorGUILayout.LabelField(GetLocalizedString("Screen Area"), Styles.miniLabelStyle);
                
                EditorGUI.BeginChangeCheck();
                float screenX = EditorGUILayout.Slider(GetLocalizedString("X Position"), deviceScreenArea.x, 0f, 1f);
                float screenY = EditorGUILayout.Slider(GetLocalizedString("Y Position"), deviceScreenArea.y, 0f, 1f);
                float screenWidth = EditorGUILayout.Slider(GetLocalizedString("Width"), deviceScreenArea.width, 0.1f, 1f);
                float screenHeight = EditorGUILayout.Slider(GetLocalizedString("Height"), deviceScreenArea.height, 0.1f, 1f);
                if (EditorGUI.EndChangeCheck())
                {
                    deviceScreenArea = new Rect(screenX, screenY, screenWidth, screenHeight);
                    EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaX", screenX);
                    EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaY", screenY);
                    EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaWidth", screenWidth);
                    EditorPrefs.SetFloat("Screenshot_DeviceScreenAreaHeight", screenHeight);
                }
                
                if (deviceFrameTexture == null)
                {
                    EditorGUILayout.HelpBox(GetLocalizedString("Device Frame Select Warning"), MessageType.Warning);
                }
            }
        );
        
        // 全景截图
        DrawFeatureRow(
            "PreMatSphere@2x", "🌐",
            GetLocalizedString("Panorama"),
            GetLocalizedString("Panorama Tooltip"),
            ref enablePanorama,
            "Screenshot_EnablePanorama",
            () =>
            {
                // 格式选择
                EditorGUI.BeginChangeCheck();
                PanoramaFormat newFormat = (PanoramaFormat)EditorGUILayout.EnumPopup(GetLocalizedString("Panorama Format"), panoramaFormat);
                if (EditorGUI.EndChangeCheck())
                {
                    panoramaFormat = newFormat;
                    EditorPrefs.SetInt("Screenshot_PanoramaFormat", (int)panoramaFormat);
                }
                
                // 分辨率预设
                EditorGUI.BeginChangeCheck();
                PanoramaResolutionPreset newPreset = (PanoramaResolutionPreset)EditorGUILayout.EnumPopup(GetLocalizedString("Panorama Resolution Preset"), panoramaResolutionPreset);
                if (EditorGUI.EndChangeCheck())
                {
                    panoramaResolutionPreset = newPreset;
                    EditorPrefs.SetInt("Screenshot_PanoramaResolutionPreset", (int)panoramaResolutionPreset);
                    
                    // 根据预设更新分辨率
                    switch (panoramaResolutionPreset)
                    {
                        case PanoramaResolutionPreset.Preview_2048:
                            panoramaResolution = 2048;
                            break;
                        case PanoramaResolutionPreset.Standard_4096:
                            panoramaResolution = 4096;
                            break;
                        case PanoramaResolutionPreset.HD_8192:
                            panoramaResolution = 8192;
                            break;
                    }
                    EditorPrefs.SetInt("Screenshot_PanoramaResolution", panoramaResolution);
                }
                
                // 自定义分辨率
                if (panoramaResolutionPreset == PanoramaResolutionPreset.Custom)
                {
                    EditorGUI.BeginChangeCheck();
                    panoramaResolution = EditorGUILayout.IntField(GetLocalizedString("Panorama Resolution Width"), panoramaResolution);
                    if (EditorGUI.EndChangeCheck())
                    {
                        panoramaResolution = Mathf.Clamp(panoramaResolution, 512, 16384);
                        EditorPrefs.SetInt("Screenshot_PanoramaResolution", panoramaResolution);
                    }
                }
                
                // 显示输出信息
                if (panoramaFormat == PanoramaFormat.Equirectangular)
                {
                    int height = panoramaResolution / 2;
                    EditorGUILayout.HelpBox(string.Format(GetLocalizedString("Panorama Output Info"), panoramaResolution, height), MessageType.Info);
                }
                else
                {
                    int faceSize = panoramaResolution / 4;
                    EditorGUILayout.HelpBox(string.Format(GetLocalizedString("Panorama Cubemap Info"), faceSize), MessageType.Info);
                }
            }
        );

        // 定时截图
        DrawFeatureRow(
            "Animation.Play", "⏱️",
            GetLocalizedString("Timed"),
            GetLocalizedString("Timed Tooltip"),
            ref enableTimedScreenshot,
            "Screenshot_EnableTimed",
            () =>
            {
                EditorGUI.BeginChangeCheck();
                timedTarget = (TimedScreenshotTarget)EditorGUILayout.EnumPopup(GetLocalizedString("Timed Target"), timedTarget);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetInt("Screenshot_TimedTarget", (int)timedTarget);
                }

                EditorGUILayout.LabelField(GetLocalizedString("Interval Time"), Styles.miniLabelStyle);

                EditorGUILayout.BeginHorizontal();

                EditorGUI.BeginChangeCheck();
                EditorGUILayout.LabelField(GetLocalizedString("Hours"), GUILayout.Width(30));
                timedHours = EditorGUILayout.IntField(timedHours, GUILayout.Width(40));
                if (EditorGUI.EndChangeCheck())
                {
                    timedHours = Mathf.Max(0, timedHours);
                    EditorPrefs.SetInt("Screenshot_TimedHours", timedHours);
                }

                EditorGUI.BeginChangeCheck();
                EditorGUILayout.LabelField(GetLocalizedString("Minutes"), GUILayout.Width(30));
                timedMinutes = EditorGUILayout.IntField(timedMinutes, GUILayout.Width(40));
                if (EditorGUI.EndChangeCheck())
                {
                    timedMinutes = Mathf.Clamp(timedMinutes, 0, 59);
                    EditorPrefs.SetInt("Screenshot_TimedMinutes", timedMinutes);
                }

                EditorGUI.BeginChangeCheck();
                EditorGUILayout.LabelField(GetLocalizedString("Seconds"), GUILayout.Width(30));
                timedSeconds = EditorGUILayout.IntField(timedSeconds, GUILayout.Width(40));
                if (EditorGUI.EndChangeCheck())
                {
                    timedSeconds = Mathf.Clamp(timedSeconds, 0, 59);
                    EditorPrefs.SetInt("Screenshot_TimedSeconds", timedSeconds);
                }

                EditorGUILayout.EndHorizontal();

                float totalSeconds = timedHours * 3600 + timedMinutes * 60 + timedSeconds;
                if (totalSeconds <= 0)
                {
                    EditorGUILayout.HelpBox("间隔时间必须大于0", MessageType.Warning);
                }
                else
                {
                    string timeStr = "";
                    if (timedHours > 0) timeStr += $"{timedHours}时 ";
                    if (timedMinutes > 0) timeStr += $"{timedMinutes}分 ";
                    if (timedSeconds > 0 || timeStr == "") timeStr += $"{timedSeconds}秒";

                    EditorGUILayout.LabelField($"{GetLocalizedString("Total Interval")}: {timeStr} ({totalSeconds}秒)", EditorStyles.miniLabel);
                }

                EditorGUILayout.Space(4);

                EditorGUI.BeginChangeCheck();
                detectActivity = EditorGUILayout.Toggle(GetLocalizedString("Detect Activity"), detectActivity);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetBool("Screenshot_DetectActivity", detectActivity);
                }

                if (detectActivity)
                {
                    EditorGUI.indentLevel++;

                    EditorGUI.BeginChangeCheck();
                    useSmartDetection = EditorGUILayout.Toggle(GetLocalizedString("Smart Detection"), useSmartDetection);
                    if (EditorGUI.EndChangeCheck())
                    {
                        EditorPrefs.SetBool("Screenshot_UseSmartDetection", useSmartDetection);
                    }

                    EditorGUI.BeginChangeCheck();
                    idleThreshold = EditorGUILayout.FloatField(GetLocalizedString("Idle Threshold (sec)"), idleThreshold);
                    if (EditorGUI.EndChangeCheck())
                    {
                        idleThreshold = Mathf.Clamp(idleThreshold, 1f, 10f);
                        EditorPrefs.SetFloat("Screenshot_IdleThreshold", idleThreshold);
                    }

                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.Space(4);

                EditorGUILayout.LabelField(GetLocalizedString("Timed Status"), EditorStyles.boldLabel);

                if (enableTimedScreenshot)
                {
                    float totalInterval = timedHours * 3600 + timedMinutes * 60 + timedSeconds;
                    if (totalInterval <= 0)
                    {
                        EditorGUILayout.HelpBox("间隔时间必须大于0", MessageType.Warning);
                    }
                    else
                    {
                        double lastCaptureTime = TimedScreenshotManager.GetLastCaptureTime();
                        double timeSinceLastCapture = EditorApplication.timeSinceStartup - lastCaptureTime;
                        double timeUntilNext = totalInterval - timeSinceLastCapture;

                        if (timeUntilNext < 0) timeUntilNext = 0;

                        string FormatTime(double seconds)
                        {
                            if (seconds >= 3600)
                            {
                                int h = (int)(seconds / 3600);
                                int m = (int)((seconds % 3600) / 60);
                                int s = (int)(seconds % 60);
                                return $"{h}时{m}分{s}秒";
                            }
                            else if (seconds >= 60)
                            {
                                int m = (int)(seconds / 60);
                                int s = (int)(seconds % 60);
                                return $"{m}分{s}秒";
                            }
                            else
                            {
                                return $"{(int)seconds}秒";
                            }
                        }

                        float progress = (float)(timeSinceLastCapture / totalInterval);
                        EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(),
                            Mathf.Clamp01(progress),
                            $"{GetLocalizedString("Next Capture")}: {FormatTime(timeUntilNext)} / {FormatTime(totalInterval)}");

                        EditorGUILayout.BeginHorizontal();
                        GUI.color = Colors.successColor;
                        EditorGUILayout.LabelField($"● {GetLocalizedString("Running")}");
                        GUI.color = Color.white;
                        EditorGUILayout.LabelField($"{GetLocalizedString("Capture Count")}: {TimedScreenshotManager.GetCaptureCount()}");
                        EditorGUILayout.EndHorizontal();
                    }
                }
                else
                {
                    GUI.color = Colors.warningColor;
                    EditorGUILayout.LabelField($"● {GetLocalizedString("Stopped")}");
                    GUI.color = Color.white;
                }
            }
        );

        // 辅助线设置
        DrawGuideLineFeatureRow();
    }
    
    /// <summary>
    /// 绘制辅助线功能行
    /// </summary>
    private void DrawGuideLineFeatureRow()
    {
        bool guideLinesEnabled = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
        
        EditorGUILayout.BeginHorizontal();
        
        GUIContent buttonContent = GetIconContent("Grid Icon", "📐", GetLocalizedString("Guide Lines"));
        buttonContent.tooltip = GetLocalizedString("Guide Lines Tooltip");
        
        GUI.color = guideLinesEnabled ? new Color(0.4f, 0.6f, 1f) : Color.white;
        if (GUILayout.Button(buttonContent, Styles.buttonStyle, GUILayout.Height(24)))
        {
            guideLinesEnabled = !guideLinesEnabled;
            EditorPrefs.SetBool("SceneShotKit_GuideLine_Enabled", guideLinesEnabled);
            UpdateAllGuideLineViews();
        }
        GUI.color = Color.white;
        
        EditorGUILayout.EndHorizontal();
        
        if (guideLinesEnabled)
        {
            EditorGUILayout.BeginVertical("HelpBox");
            DrawGuideLineSettingsContent();
            EditorGUILayout.EndVertical();
        }
        
        EditorGUILayout.Space(2);
    }
    
    /// <summary>
    /// 绘制辅助线详细设置内容
    /// </summary>
    private void DrawGuideLineSettingsContent()
    {
        // 视图显示设置（SceneView / GameView / 截图 / 中心点）
        DrawGuideLineViewSettings();
        
        // 辅助线类型选择
        DrawGuideLineTypeSelector();
        
        // 线条样式设置
        DrawGuideLineStyleSettings();
        
        // 根据类型显示特定设置
        SceneShotKit.GuideLineType guideType = (SceneShotKit.GuideLineType)EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", 0);
        if (guideType == SceneShotKit.GuideLineType.Grid)
        {
            DrawGuideLineGridSettings();
        }
        else if (guideType == SceneShotKit.GuideLineType.SafeArea)
        {
            DrawGuideLineSafeAreaSettings();
        }
        
        // 显示状态提示
        DrawGuideLineStatusInfo();
    }
    
    /// <summary>
    /// 绘制辅助线类型选择器
    /// </summary>
    private void DrawGuideLineTypeSelector()
    {
        EditorGUILayout.LabelField(GetLocalizedString("Guide Line Type"), EditorStyles.boldLabel);
        
        string[] typeNames = currentLanguage == Language.Chinese ? 
            new string[] { "无", "三分法", "中心十字", "黄金分割", "对角线", "网格", "安全区域" } :
            new string[] { "None", "Rule of Thirds", "Center Cross", "Golden Ratio", "Diagonal", "Grid", "Safe Area" };
        
        int selectedIndex = EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", 0);
        int newIndex = EditorGUILayout.Popup(selectedIndex, typeNames);
        
        if (newIndex != selectedIndex)
        {
            EditorPrefs.SetInt("SceneShotKit_GuideLine_Type", newIndex);
            SceneView.RepaintAll();
        }
        
        // 显示类型说明
        string description = GetGuideLineTypeDescription((SceneShotKit.GuideLineType)newIndex);
        if (!string.IsNullOrEmpty(description))
        {
            EditorGUILayout.HelpBox(description, MessageType.Info);
        }
        
        EditorGUILayout.Space(5);
    }
    
    /// <summary>
    /// 获取辅助线类型描述
    /// </summary>
    private string GetGuideLineTypeDescription(SceneShotKit.GuideLineType type)
    {
        if (currentLanguage == Language.Chinese)
        {
            switch (type)
            {
                case SceneShotKit.GuideLineType.None: return "不显示任何辅助线。";
                case SceneShotKit.GuideLineType.RuleOfThirds: return "三分法构图，将画面分为九宫格。";
                case SceneShotKit.GuideLineType.CenterCross: return "中心十字线，标记画面正中心。";
                case SceneShotKit.GuideLineType.GoldenRatio: return "黄金分割线，基于 1:1.618 比例。";
                case SceneShotKit.GuideLineType.Diagonal: return "对角线辅助线，帮助创建动态构图。";
                case SceneShotKit.GuideLineType.Grid: return "可自定义密度的网格线。";
                case SceneShotKit.GuideLineType.SafeArea: return "安全区域标记，防止内容被裁剪。";
                default: return "";
            }
        }
        else
        {
            switch (type)
            {
                case SceneShotKit.GuideLineType.None: return "No guide lines displayed.";
                case SceneShotKit.GuideLineType.RuleOfThirds: return "Rule of thirds composition guide.";
                case SceneShotKit.GuideLineType.CenterCross: return "Center cross lines.";
                case SceneShotKit.GuideLineType.GoldenRatio: return "Golden ratio lines (1:1.618).";
                case SceneShotKit.GuideLineType.Diagonal: return "Diagonal composition lines.";
                case SceneShotKit.GuideLineType.Grid: return "Customizable grid lines.";
                case SceneShotKit.GuideLineType.SafeArea: return "Safe area markers.";
                default: return "";
            }
        }
    }
    
    /// <summary>
    /// 绘制线条样式设置
    /// </summary>
    private void DrawGuideLineStyleSettings()
    {
        EditorGUILayout.LabelField(GetLocalizedString("Line Style"), EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        // 线条粗细 - 使用滑条形式，自适应宽度
        EditorGUI.BeginChangeCheck();
        int thickness = EditorPrefs.GetInt("SceneShotKit_GuideLine_LineThickness", 2);
        EditorGUILayout.LabelField(GetLocalizedString("Line Thickness"), GUILayout.Width(60));
        int newThickness = EditorGUILayout.IntSlider(thickness, 1, 10, GUILayout.MinWidth(60), GUILayout.ExpandWidth(true));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetInt("SceneShotKit_GuideLine_LineThickness", newThickness);
            SceneView.RepaintAll();
            UpdateAllGuideLineViews();
        }
        
        GUILayout.Space(10);
        
        // 线条颜色
        EditorGUI.BeginChangeCheck();
        float r = EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorR", 1f);
        float g = EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorG", 1f);
        float b = EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorB", 1f);
        Color color = new Color(r, g, b);
        EditorGUILayout.LabelField(GetLocalizedString("Line Color"), GUILayout.Width(50));
        Color newColor = EditorGUILayout.ColorField(color, GUILayout.Width(50));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetFloat("SceneShotKit_GuideLine_LineColorR", newColor.r);
            EditorPrefs.SetFloat("SceneShotKit_GuideLine_LineColorG", newColor.g);
            EditorPrefs.SetFloat("SceneShotKit_GuideLine_LineColorB", newColor.b);
            SceneView.RepaintAll();
            UpdateAllGuideLineViews();
        }
        
        GUILayout.Space(10);
        
        // 透明度 - 自适应宽度
        EditorGUI.BeginChangeCheck();
        float currentOpacity = EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineOpacity", 0.8f);
        EditorGUILayout.LabelField(GetLocalizedString("Opacity"), GUILayout.Width(40));
        float newOpacity = EditorGUILayout.Slider(currentOpacity, 0f, 1f, GUILayout.MinWidth(60), GUILayout.ExpandWidth(true));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetFloat("SceneShotKit_GuideLine_LineOpacity", newOpacity);
            SceneView.RepaintAll();
            UpdateAllGuideLineViews();
        }
        
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(5);
    }
    
    /// <summary>
    /// 绘制网格设置
    /// </summary>
    private void DrawGuideLineGridSettings()
    {
        EditorGUILayout.LabelField(GetLocalizedString("Grid Settings"), EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        // 网格密度
        EditorGUI.BeginChangeCheck();
        int density = EditorPrefs.GetInt("SceneShotKit_GuideLine_GridDensity", 3);
        EditorGUILayout.LabelField(GetLocalizedString("Grid Density"), GUILayout.Width(60));
        int newDensity = EditorGUILayout.IntSlider(density, 2, 20, GUILayout.MinWidth(60), GUILayout.ExpandWidth(true));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetInt("SceneShotKit_GuideLine_GridDensity", newDensity);
            SceneView.RepaintAll();
            UpdateAllGuideLineViews();
        }
        
        GUILayout.Space(10);
        
        // 网格模式
        EditorGUI.BeginChangeCheck();
        int gridMode = EditorPrefs.GetInt("SceneShotKit_GuideLine_GridMode", 0);
        EditorGUILayout.LabelField(GetLocalizedString("Grid Mode"), GUILayout.Width(50));
        
        string[] modeNames = currentLanguage == Language.Chinese ?
            new string[] { "正方形", "长方形" } :
            new string[] { "Square", "Rectangle" };
        
        int newGridMode = EditorGUILayout.Popup(gridMode, modeNames, GUILayout.Width(80));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetInt("SceneShotKit_GuideLine_GridMode", newGridMode);
            SceneView.RepaintAll();
            UpdateAllGuideLineViews();
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.LabelField($"{newDensity}x{newDensity} {GetLocalizedString("Grid")}", Styles.miniLabelStyle);
        EditorGUILayout.Space(5);
    }
    
    /// <summary>
    /// 绘制安全区域设置
    /// </summary>
    private void DrawGuideLineSafeAreaSettings()
    {
        EditorGUILayout.LabelField(GetLocalizedString("Safe Area Settings"), EditorStyles.boldLabel);
        
        EditorGUI.BeginChangeCheck();
        float margin = EditorPrefs.GetFloat("SceneShotKit_GuideLine_SafeAreaMargin", 0.1f);
        float newMargin = EditorGUILayout.Slider(GetLocalizedString("Margin"), margin, 0f, 0.3f);
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetFloat("SceneShotKit_GuideLine_SafeAreaMargin", newMargin);
            SceneView.RepaintAll();
        }
        
        int marginPercent = Mathf.RoundToInt(newMargin * 100);
        EditorGUILayout.LabelField($"{marginPercent}%", Styles.miniLabelStyle);
        EditorGUILayout.Space(5);
    }
    
    /// <summary>
    /// <summary>
    /// 绘制视图显示设置（SceneView 和 GameView）
    /// </summary>
    private void DrawGuideLineViewSettings()
    {
        EditorGUILayout.LabelField(GetLocalizedString("View Settings"), EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        // 辅助线总开关
        EditorGUI.BeginChangeCheck();
        bool guideLineEnabled = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
        bool newEnabled = EditorGUILayout.ToggleLeft(GetLocalizedString("Enable Guide Lines"), guideLineEnabled, GUILayout.Width(65));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool("SceneShotKit_GuideLine_Enabled", newEnabled);
            SceneView.RepaintAll();
            UpdateGameViewGuideLines();
        }
        
        GUILayout.Space(5);
        
        // Scene 视图显示选项
        EditorGUI.BeginChangeCheck();
        bool showInSceneView = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowInSceneView", true);
        bool newShowInSceneView = EditorGUILayout.ToggleLeft(GetLocalizedString("Show in Scene View"), showInSceneView, GUILayout.Width(65));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool("SceneShotKit_GuideLine_ShowInSceneView", newShowInSceneView);
            SceneView.RepaintAll();
        }
        
        GUILayout.Space(5);
        
        // Game 视图显示选项
        EditorGUI.BeginChangeCheck();
        bool showInGameView = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowInGameView", false);
        bool newShowInGameView = EditorGUILayout.ToggleLeft(GetLocalizedString("Show in Game View"), showInGameView, GUILayout.Width(65));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool("SceneShotKit_GuideLine_ShowInGameView", newShowInGameView);
            UpdateGameViewGuideLines();
        }
        
        GUILayout.Space(5);
        
        // 截图包含选项
        EditorGUI.BeginChangeCheck();
        bool includeInScreenshot = EditorPrefs.GetBool("SceneShotKit_GuideLine_IncludeInScreenshot", false);
        bool newInclude = EditorGUILayout.ToggleLeft(GetLocalizedString("Include in Screenshot"), includeInScreenshot, GUILayout.Width(85));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool("SceneShotKit_GuideLine_IncludeInScreenshot", newInclude);
        }
        
        GUILayout.Space(10);
        
        // 显示中心点（固定大小为 15）
        EditorGUI.BeginChangeCheck();
        bool showCenter = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowCenterPoint", true);
        bool newShowCenter = EditorGUILayout.ToggleLeft(GetLocalizedString("Show Center Point"), showCenter, GUILayout.Width(70));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool("SceneShotKit_GuideLine_ShowCenterPoint", newShowCenter);
            SceneView.RepaintAll();
            UpdateAllGuideLineViews();
        }
        
        // 固定中心点大小为 15
        EditorPrefs.SetInt("SceneShotKit_GuideLine_CenterPointSize", 15);
        
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(5);
    }

    /// <summary>
    /// 绘制辅助线状态提示信息
    /// </summary>
    private void DrawGuideLineStatusInfo()
    {
        bool showInSceneView = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowInSceneView", true);
        bool showInGameView = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowInGameView", false);
        bool includeInScreenshot = EditorPrefs.GetBool("SceneShotKit_GuideLine_IncludeInScreenshot", false);
        
        // 构建状态提示
        System.Collections.Generic.List<string> activeViews = new System.Collections.Generic.List<string>();
        
        if (showInSceneView)
            activeViews.Add("Scene View");
        if (showInGameView)
            activeViews.Add("Game View");
        
        string statusText = "";
        if (activeViews.Count > 0)
        {
            statusText = "显示于: " + string.Join(", ", activeViews);
        }
        else
        {
            statusText = GetLocalizedString("Guide Lines editor only");
        }
        
        if (includeInScreenshot)
        {
            statusText += " | " + GetLocalizedString("Guide Lines will be included");
        }
        
        EditorGUILayout.HelpBox(statusText, MessageType.Info);
    }

    /// <summary>
    /// 更新所有辅助线视图（SceneView 和 GameView）
    /// </summary>
    private void UpdateAllGuideLineViews()
    {
        // 刷新 SceneView
        SceneView.RepaintAll();
        
        // 刷新 GameView
        UpdateGameViewGuideLines();
    }
    
    /// <summary>
    /// 更新 Game 视图辅助线显示
    /// </summary>
    private void UpdateGameViewGuideLines()
    {
        #if UNITY_EDITOR
        bool showInGameView = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowInGameView", false);
        bool guideLinesEnabled = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
        
        // 刷新 Game 视图辅助线显示
        SceneShotKit.GameViewGuideLineOverlay.Refresh();
        #endif
    }
    
    private void DrawFeatureRow(string iconName, string fallbackEmoji, string featureName, string tooltip, ref bool isEnabled, string prefsKey, Action drawSettings)
    {
        EditorGUILayout.BeginHorizontal();
        
        GUIContent buttonContent = GetIconContent(iconName, fallbackEmoji, featureName);
        buttonContent.tooltip = tooltip;
        
        GUI.color = isEnabled ? new Color(0.4f, 0.6f, 1f) : Color.white;
        if (GUILayout.Button(buttonContent, Styles.buttonStyle, GUILayout.Height(24)))
        {
            isEnabled = !isEnabled;
            EditorPrefs.SetBool(prefsKey, isEnabled);
            
            // 如果是定时截图开关，重置计时器
            if (prefsKey == "Screenshot_EnableTimed")
            {
                TimedScreenshotManager.ResetTimer();
            }
        }
        GUI.color = Color.white;
        
        EditorGUILayout.EndHorizontal();
        
        if (isEnabled)
        {
            EditorGUILayout.BeginVertical("HelpBox");
            drawSettings();
            EditorGUILayout.EndVertical();
        }
        
        EditorGUILayout.Space(2);
    }

    private void SaveWatermarkTexturePath()
    {
        if (watermarkTexture != null)
        {
            string path = AssetDatabase.GetAssetPath(watermarkTexture);
            EditorPrefs.SetString("Screenshot_WatermarkTexturePath", path);
        }
        else
        {
            EditorPrefs.SetString("Screenshot_WatermarkTexturePath", "");
        }
    }

    private void SaveDeviceFrameTexturePath()
    {
        if (deviceFrameTexture != null)
        {
            string path = AssetDatabase.GetAssetPath(deviceFrameTexture);
            EditorPrefs.SetString("Screenshot_DeviceFrameTexturePath", path);
        }
        else
        {
            EditorPrefs.SetString("Screenshot_DeviceFrameTexturePath", "");
        }
    }

    private void DrawSaveSettings()
    {
        // --- 保存路径 ---
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(GetLocalizedString("Save Path"), GUILayout.Width(EditorGUIUtility.labelWidth - 5));
        
        // 路径输入框，并获取其矩形区域用于拖拽检测
        Rect pathRect = EditorGUILayout.GetControlRect();
        saveFolderPath = EditorGUI.TextField(pathRect, saveFolderPath);
        HandleDragAndDropForPath(pathRect); // 处理拖拽

        if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("Add-Available@2x").image, GetLocalizedString("Browse Folder")), GUILayout.Width(30)))
        {
            string path = EditorUtility.OpenFolderPanel(GetLocalizedString("Select Save Folder"), saveFolderPath, "");
            if (!string.IsNullOrEmpty(path))
            {
                saveFolderPath = path;
            }
        }
        EditorGUILayout.EndHorizontal();

        // --- 快捷路径按钮 ---
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(GetLocalizedString("Common Paths"), GUILayout.Width(EditorGUIUtility.labelWidth - 5), GUILayout.Height(22));
        
        string desktopPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "UnityScreenshots");
        string picturesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "UnityScreenshots");
        string projectPath = Path.Combine(Application.dataPath, "../Screenshots");
        
        // 桌面按钮
        GUI.color = saveFolderPath == desktopPath ? new Color(0.4f, 0.6f, 1f) : Color.white;
        if (GUILayout.Button(new GUIContent("🖥️ " + GetLocalizedString("Desktop"), GetLocalizedString("Select desktop as save path")), Styles.buttonStyle, GUILayout.Height(22))) saveFolderPath = desktopPath;
        
        // 图片按钮
        GUI.color = saveFolderPath == picturesPath ? new Color(0.4f, 0.6f, 1f) : Color.white;
        if (GUILayout.Button(new GUIContent("🖼️ " + GetLocalizedString("Pictures"), GetLocalizedString("Select Pictures folder as save path")), Styles.buttonStyle, GUILayout.Height(22))) saveFolderPath = picturesPath;
        
        // 项目按钮
        GUI.color = saveFolderPath == projectPath ? new Color(0.4f, 0.6f, 1f) : Color.white;
        if (GUILayout.Button(new GUIContent("📁 " + GetLocalizedString("Project"), GetLocalizedString("Select project folder as save path")), Styles.buttonStyle, GUILayout.Height(22))) saveFolderPath = projectPath;
        
        GUI.color = Color.white;
        EditorGUILayout.EndHorizontal();

        // --- 文件名 ---
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(GetLocalizedString("File Name"), GUILayout.Width(EditorGUIUtility.labelWidth - 5));
        fileName = EditorGUILayout.TextField(fileName);
        EditorGUILayout.EndHorizontal();

        // --- 文件名预览 ---
        string extension = imageFormat.ToString().ToLower();
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string previewName = $"{fileName}_{timestamp}.{extension}";
        EditorGUILayout.HelpBox(GetLocalizedString("File Name Preview") + ": " + previewName, MessageType.None);
    }

    private void HandleDragAndDropForPath(Rect dropArea)
    {
        Event evt = Event.current;
        if (evt.type == EventType.DragUpdated || evt.type == EventType.DragPerform)
        {
            if (!dropArea.Contains(evt.mousePosition))
                return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

            if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                foreach (string path in DragAndDrop.paths)
                {
                    if (Directory.Exists(path))
                    {
                        saveFolderPath = path;
                        break;
                    }
                }
            }
            evt.Use();
        }
    }

    private void DrawValidationSummary()
    {
        if (!ValidateInputs())
        {
            EditorGUILayout.BeginVertical(Styles.cardStyle);
            EditorGUILayout.LabelField("❌ " + GetLocalizedString("Please complete the following settings first:") + ":", Styles.sectionHeaderStyle);
            
            if (cameraToUse == null) EditorGUILayout.LabelField("• " + GetLocalizedString("Specify a screenshot camera"));
            if (string.IsNullOrEmpty(saveFolderPath)) EditorGUILayout.LabelField("• " + GetLocalizedString("Select a save folder"));
            if (string.IsNullOrEmpty(fileName)) EditorGUILayout.LabelField("• " + GetLocalizedString("Enter a file name prefix"));
            
            // 检查对象隔离设置
            if (isolateObject)
            {
                if (useBatchMode)
                {
                    if (objectsToIsolate == null || objectsToIsolate.Count == 0)
                        EditorGUILayout.LabelField("• " + GetLocalizedString("Batch Mode: Select at least one target object"));
                    else if (objectsToIsolate.Contains(null))
                        EditorGUILayout.LabelField("• Batch Mode: Remove empty objects from the list");
                }
                else
                {
                    if (objectToIsolate == null)
                        EditorGUILayout.LabelField("• " + GetLocalizedString("Single Object Mode: Select a target object"));
                }
            }
            
            if (imageSize.x <= 0 || imageSize.y <= 0) EditorGUILayout.LabelField("• " + GetLocalizedString("Resolution must be a positive number"));

            EditorGUILayout.EndVertical();
        }
    }

    private void DrawQuickActions()
    {
        GUIContent quickActionsTitle = GetIconContent("PlayButton Icon", "🚀", GetLocalizedString("Quick Actions"));
        EditorGUILayout.LabelField(quickActionsTitle, Styles.sectionHeaderStyle);
        EditorGUILayout.BeginVertical(Styles.cardStyle);
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("📂 " + GetLocalizedString("Open Screenshot Folder"), Styles.buttonStyle))
        {
            OpenScreenshotFolder();
        }
        
        if (GUILayout.Button("🖼️ " + GetLocalizedString("View Gallery"), Styles.buttonStyle))
        {
            GalleryWindow.ShowWindow();
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(2);
    }

    private bool ValidateInputs()
    {
        return cameraToUse != null &&
               !string.IsNullOrEmpty(saveFolderPath) &&
               !string.IsNullOrEmpty(fileName) &&
               imageSize.x > 0 &&
               imageSize.y > 0 &&
               ValidateObjectIsolation();
    }

    private bool ValidateObjectIsolation()
    {
        if (!isolateObject)
            return true;

        if (useBatchMode)
        {
            // 批量模式：检查对象列表
            return objectsToIsolate != null && 
                   objectsToIsolate.Count > 0 && 
                   !objectsToIsolate.Contains(null);
        }
        else
        {
            // 单对象模式：检查单个对象
            return objectToIsolate != null;
        }
    }

    // 执行全景截图
    private void ExecutePanoramaScreenshot()
    {
        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
        }

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string basePath = Path.Combine(saveFolderPath, $"{fileName}_{timestamp}");

        List<GameObject> isolateObjects = null;
        if (isolateObject)
        {
            if (useBatchMode && objectsToIsolate != null && objectsToIsolate.Count > 0)
            {
                isolateObjects = objectsToIsolate;
            }
            else if (objectToIsolate != null)
            {
                isolateObjects = new List<GameObject> { objectToIsolate };
            }
        }

        Texture2D watermarkTex = enableWatermark ? watermarkTexture : null;

        TransparentOptions transOpt = new TransparentOptions
        {
            enabled = transparentBackground,
            alphaThreshold = dualAlphaThreshold,
            alphaSmoothStrength = dualAlphaSmooth,
            autoCorrectBackgroundBleed = autoCorrectBackgroundBleed,
            antiAliasLevel = antiAliasLevel,
            whiteBackground = Color.white,
            blackBackground = Color.black
        };

        ScreenshotUtility.CapturePanorama(
            cameraToUse,
            panoramaResolution,
            panoramaFormat,
            basePath,
            imageFormat,
            isolateObject,
            isolateObjects,
            isolateMode,
            watermarkTex,
            watermarkPosition,
            watermarkScale,
            watermarkOpacity,
            watermarkMargin,
            transparentBackground,
            transOpt,
            showSuccessDialog: true
        );
    }

    // 显示批量截图完成对话框，包含打开路径选项
    private void ShowBatchScreenshotCompleteDialog(int screenshotCount, string saveFolderPath, int width, int height)
    {
        string modeInfo = "";
        if (transparentBackground) modeInfo += GetLocalizedString("Transparent Background Mode") + "\n";
        if (isolateObject) modeInfo += GetLocalizedString("Focus Object Mode") + "\n";
        if (enableExpand) modeInfo += GetLocalizedString("Expand Screenshot Mode") + "\n";
        if (enableWatermark) modeInfo += GetLocalizedString("Watermark Mode") + "\n";
        if (enableComposer) modeInfo += GetLocalizedString("Device Frame Mode") + "\n";
        if (string.IsNullOrEmpty(modeInfo)) modeInfo = GetLocalizedString("Standard Mode");
        else modeInfo = modeInfo.TrimEnd('\n');
        
        int multiplier = (int)resolutionMultiplier;
        
        string message = string.Format(GetLocalizedString("Batch Screenshot Message"), 
            screenshotCount, width, height, multiplier, saveFolderPath, modeInfo);
        
        bool result = EditorUtility.DisplayDialog(
            GetLocalizedString("Batch Screenshot Complete"), 
            message, 
            GetLocalizedString("Open Path"), 
            GetLocalizedString("OK")
        );
        
        // 如果用户点击"打开路径"
        if (result)
        {
            try
            {
                if (Directory.Exists(saveFolderPath))
                {
                    // 直接打开文件夹（Windows系统）
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
                    {
                        FileName = saveFolderPath,
                        UseShellExecute = true
                    });
                }
                else
                {
                    EditorUtility.DisplayDialog("错误", "保存路径不存在，无法打开。", "确定");
                }
            }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("错误", $"打开路径时出错: {e.Message}", "确定");
            }
        }
    }

    private void DrawFocusAngles()
    {
        bool chinese = currentLanguage == Language.Chinese;
        using (new EditorGUI.DisabledScope(cameraToUse == null))
        {
            float currentX = cameraToUse != null ? cameraToUse.transform.eulerAngles.x : 0f;
            EditorGUILayout.LabelField(chinese ? "当前相机 X 角度" : "Current camera X",
                currentX.ToString("0.###") + "°");
            useFocusAngles = EditorGUILayout.Toggle(chinese ? "多角度截图（X 轴）" : "Multiple X angles", useFocusAngles);
            if (!useFocusAngles) return;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(chinese ? "额外 X 角度（°）" : "Additional X angles (°)",
                GUILayout.Width(EditorGUIUtility.labelWidth - 5));
            for (int i = 0; i < focusAngles.Count; i++)
            {
                focusAngles[i] = EditorGUILayout.FloatField(focusAngles[i], GUILayout.MinWidth(45));
                if (GUILayout.Button("✕", GUILayout.Width(24)))
                {
                    focusAngles.RemoveAt(i);
                    i--;
                }
            }
            if (GUILayout.Button(new GUIContent("+", chinese ? "添加角度" : "Add angle"), GUILayout.Width(28)))
                focusAngles.Add(currentX);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox(chinese ? "自动包含原相机角度，相同角度只截一次；额外角度为绝对 X 角度，Y、Z 保持不变。" :
                "Always include the original camera angle; skip duplicates. Additional angles use absolute X; keep Y and Z.", MessageType.Info);
        }
    }

    private static string SafeScreenshotName(string name)
    {
        string safeName = string.Join("_", name.Split(Path.GetInvalidFileNameChars())).TrimEnd(' ', '.');
        return string.IsNullOrWhiteSpace(safeName) ? "Object" : safeName;
    }

    private void ExecuteScreenshot()
    {
        // 全景截图模式
        if (enablePanorama)
        {
            ExecutePanoramaScreenshot();
            return;
        }

        // 验证逻辑：批量模式下的对象隔离检查
        if (isolateObject)
        {
            if (useBatchMode)
            {
                if (objectsToIsolate == null || objectsToIsolate.Count == 0)
                {
                    EditorUtility.DisplayDialog("错误", "批量模式下必须至少选择一个目标对象！", "确定");
                    GUIUtility.ExitGUI();
                    return;
                }
                if (objectsToIsolate.Contains(null))
                {
                    EditorUtility.DisplayDialog("错误", "批量对象列表中包含空对象，请检查后重试！", "确定");
                    GUIUtility.ExitGUI();
                    return;
                }
            }
            else
            {
                if (objectToIsolate == null)
                {
                    EditorUtility.DisplayDialog("错误", "单对象模式下必须选择一个目标对象！", "确定");
                    GUIUtility.ExitGUI();
                    return;
                }
            }
        }

        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
        }

        string extension = imageFormat.ToString().ToLower();
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        int width, height;

        // 如果用户选择使用GAME视窗尺寸
        if (useGameViewSize)
        {
            Vector2Int gameViewSize = GetGameViewSize();
            if (gameViewSize.x > 0 && gameViewSize.y > 0)
            {
                width = gameViewSize.x * (int)resolutionMultiplier;
                height = gameViewSize.y * (int)resolutionMultiplier;
                Debug.Log($"使用GAME视窗尺寸: {gameViewSize.x} x {gameViewSize.y} (倍率: x{(int)resolutionMultiplier} = {width} x {height})");
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "无法获取GAME视窗尺寸，请确保GAME视窗已打开或取消勾选'使用GAME视窗尺寸截图'选项。", "确定");
                GUIUtility.ExitGUI();
                return;
            }
        }
        else
        {
            width = imageSize.x * (int)resolutionMultiplier;
            height = imageSize.y * (int)resolutionMultiplier;
        }

        // 构建透明参数
        TransparentOptions transOpt = new TransparentOptions
        {
            enabled = transparentBackground,
            alphaThreshold = dualAlphaThreshold,
            alphaSmoothStrength = dualAlphaSmooth,
            autoCorrectBackgroundBleed = autoCorrectBackgroundBleed,
            antiAliasLevel = antiAliasLevel,
            whiteBackground = Color.white,
            blackBackground = Color.black
        };

        int expTop = enableExpand ? expandTop : 0;
        int expBottom = enableExpand ? expandBottom : 0;
        int expLeft = enableExpand ? expandLeft : 0;
        int expRight = enableExpand ? expandRight : 0;

        // ponytail: 复用现有截图 API，仅在主面板组合物体与 X 角度，不另建任务系统。
        if (isolateObject && isolateMode == IsolateMode.Include && (useBatchMode || useFocusAngles))
        {
            if (cameraToUse == null) return;
            var candidates = new List<float> { cameraToUse.transform.eulerAngles.x };
            if (useFocusAngles) candidates.AddRange(focusAngles);
            var angles = new List<float>();
            var angleKeys = new HashSet<int>();
            foreach (float angle in candidates)
            {
                if (float.IsNaN(angle) || float.IsInfinity(angle))
                {
                    EditorUtility.DisplayDialog("角度设置无效", "请使用有效的 X 角度。", "确定");
                    return;
                }
                // 按文件名的三位小数精度去重，同时合并 0/360、-30/330 等同方向角度。
                int key = Mathf.RoundToInt(Mathf.Repeat(angle, 360f) * 1000f) % 360000;
                if (angleKeys.Add(key)) angles.Add(angle);
            }

            string batchFolder = Path.Combine(saveFolderPath, "Batch_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
            string folderCandidate = batchFolder;
            for (int suffix = 2; Directory.Exists(batchFolder); suffix++)
                batchFolder = folderCandidate + "_" + suffix;
            Directory.CreateDirectory(batchFolder);
            var targets = useBatchMode ? objectsToIsolate : new List<GameObject> { objectToIsolate };
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Quaternion originalRotation = cameraToUse.transform.rotation;
            Vector3 originalAngles = cameraToUse.transform.eulerAngles;
            int screenshotCount = 0;
            int completedCount = 0;
            int totalCount = targets.Count * angles.Count;
            bool cancelled = false;
            bool chinese = currentLanguage == Language.Chinese;
            try
            {
                foreach (GameObject obj in targets)
                {
                    if (obj == null) continue;
                    string baseName = SafeScreenshotName(obj.name);
                    string objectName = baseName;
                    for (int suffix = 2; !usedNames.Add(objectName); suffix++)
                        objectName = baseName + "_" + suffix.ToString("D2");
                    foreach (float angle in angles)
                    {
                        string angleName = angle.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                        if (EditorUtility.DisplayCancelableProgressBar(
                            chinese ? "批量截图" : "Batch screenshots",
                            $"{completedCount}/{totalCount}  ·  {obj.name}  ·  X {angleName}°",
                            completedCount / (float)totalCount))
                        {
                            cancelled = true;
                            break;
                        }
                        cameraToUse.transform.rotation = angle == angles[0] ? originalRotation :
                            Quaternion.Euler(angle, originalAngles.y, originalAngles.z);
                        string fullPath = Path.Combine(batchFolder,
                            $"{SafeScreenshotName(fileName)}_{objectName}_X{angleName}.{extension}");
                        if (transparentBackground)
                        {
                            ScreenshotUtility.CaptureScreenshotTransparent(
                                cameraToUse, width, height, fullPath,
                                imageFormat, transOpt, true, new List<GameObject> { obj }, isolateMode,
                                expTop, expBottom, expLeft, expRight, showSuccessDialog: false);
                        }
                        else
                        {
                            ScreenshotUtility.CaptureScreenshot(cameraToUse, width, height, fullPath,
                                imageFormat, true, new List<GameObject> { obj }, isolateMode, false,
                                expTop, expBottom, expLeft, expRight, showSuccessDialog: false);
                        }
                        if (File.Exists(fullPath)) screenshotCount++;
                        completedCount++;
                    }
                    if (cancelled) break;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                cameraToUse.transform.rotation = originalRotation;
            }

            GUI.FocusControl(null);
            if (cancelled)
                EditorUtility.DisplayDialog(chinese ? "已取消批量截图" : "Batch cancelled",
                    (chinese ? $"已保存 {screenshotCount} 张截图，文件保留在：\n" :
                        $"Saved {screenshotCount} screenshots to:\n") + batchFolder,
                    GetLocalizedString("OK"));
            else
                ShowBatchScreenshotCompleteDialog(screenshotCount, batchFolder, width, height);
        }
        else
        {
            // 单对象模式或非隔离模式
            string fullPath = Path.Combine(saveFolderPath, $"{fileName}_{timestamp}.{extension}");

            if (isolateObject && !useBatchMode)
            {
                if (transparentBackground)
                {
                    ScreenshotUtility.CaptureScreenshotTransparent(
                        cameraToUse, width, height, fullPath,
                        imageFormat, transOpt, isolateObject,
                        objectToIsolate != null ? new List<GameObject> { objectToIsolate } : new List<GameObject>(),
                        isolateMode,
                        expTop, expBottom, expLeft, expRight,
                        showSuccessDialog: true
                    );
                }
                else
                {
                    ScreenshotUtility.CaptureScreenshot(cameraToUse, width, height, fullPath,
                        imageFormat, isolateObject, 
                        objectToIsolate != null ? new List<GameObject> { objectToIsolate } : new List<GameObject>(),
                        isolateMode, false,
                        expTop, expBottom, expLeft, expRight, showSuccessDialog: true);
                }
            }
            else
            {
                if (transparentBackground)
                {
                    ScreenshotUtility.CaptureScreenshotTransparent(
                        cameraToUse, width, height, fullPath,
                        imageFormat, transOpt, false, new List<GameObject>(),
                        expTop, expBottom, expLeft, expRight,
                        showSuccessDialog: true
                    );
                }
                else
                {
                    ScreenshotUtility.CaptureScreenshot(cameraToUse, width, height, fullPath,
                        imageFormat, false, (GameObject)null, false,
                        expTop, expBottom, expLeft, expRight, showSuccessDialog: true);
                }
            }

            GUI.FocusControl(null);
        }
    }

    private void OpenScreenshotFolder()
    {
        if (Directory.Exists(saveFolderPath))
        {
            // 直接打开文件夹（Windows系统）
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
            {
                FileName = saveFolderPath,
                UseShellExecute = true
            });
        }
        else
        {
            EditorUtility.DisplayDialog("文件夹不存在", "指定的截图文件夹不存在。", "确定");
        }
    }

    /// <summary>
    /// 获取Game视窗的分辨率
    /// </summary>
    private Vector2Int GetGameViewSize()
    {
        try
        {
            // 获取GameView类型
            System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
            if (gameViewType == null)
            {
                Debug.LogWarning("无法获取GameView类型");
                return Vector2Int.zero;
            }

            // 获取当前活动的GameView实例
            object gameView = GetActiveGameView(gameViewType);
            if (gameView == null)
            {
                Debug.LogWarning("无法获取GameView实例，请确保Game视窗已打开");
                return Vector2Int.zero;
            }

            // 尝试通过targetSize属性获取分辨率
            var targetSizeProperty = gameViewType.GetProperty("targetSize", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (targetSizeProperty != null)
            {
                Vector2 targetSize = (Vector2)targetSizeProperty.GetValue(gameView);
                if (targetSize.x > 0 && targetSize.y > 0)
                {
                    return new Vector2Int((int)targetSize.x, (int)targetSize.y);
                }
            }

            // 备用方案：尝试通过position属性获取
            var positionProperty = gameViewType.GetProperty("position", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (positionProperty != null)
            {
                Rect position = (Rect)positionProperty.GetValue(gameView);
                if (position.width > 0 && position.height > 0)
                {
                    return new Vector2Int((int)position.width, (int)position.height);
                }
            }

            Debug.LogWarning("无法通过任何方法获取Game视窗分辨率");
            return Vector2Int.zero;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"获取Game视窗分辨率时发生错误: {e.Message}");
            return Vector2Int.zero;
        }
    }

    /// <summary>
    /// 获取当前活动的GameView实例
    /// </summary>
    private object GetActiveGameView(System.Type gameViewType)
    {
        try
        {
            // 尝试通过GetMainGameView静态方法获取
            var getMainGameViewMethod = gameViewType.GetMethod("GetMainGameView", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            
            if (getMainGameViewMethod != null)
            {
                object mainGameView = getMainGameViewMethod.Invoke(null, null);
                if (mainGameView != null)
                    return mainGameView;
            }

            // 备用方案：通过Resources查找所有GameView实例
            var gameViews = Resources.FindObjectsOfTypeAll(gameViewType);
            if (gameViews != null && gameViews.Length > 0)
            {
                return gameViews[0];
            }

            return null;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"获取GameView实例时出错: {e.Message}");
            return null;
        }
    }
}


}
