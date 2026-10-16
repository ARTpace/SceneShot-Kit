using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;

/// <summary>
/// 定时截图管理器 - 独立于面板运行，即使关闭设置窗口也能继续执行定时截图
/// </summary>
namespace SceneShotKit
{
[InitializeOnLoad]
public class TimedScreenshotManager
{
    private static double lastTimedCaptureTime = 0;
    private static int timedCaptureCount = 0;
    private static double timedStartTime = 0;
    private static bool isInitialized = false;

    // 操作检测相关
    private static double lastActivityTime = 0;
    private static Vector3 lastSceneCameraPosition = Vector3.zero;
    private static Quaternion lastSceneCameraRotation = Quaternion.identity;
    private static int lastSelectionHash = 0;

    static TimedScreenshotManager()
    {
        Initialize();
    }

    private static void Initialize()
    {
        if (isInitialized) return;
        
        EditorApplication.update += OnEditorUpdate;
        
        // 注册编辑器事件回调，用于检测用户活动
        Undo.undoRedoPerformed += OnUserActivity;
        EditorApplication.hierarchyChanged += OnUserActivity;
        Selection.selectionChanged += OnUserActivity;
        SceneView.duringSceneGui += OnSceneViewActivity;
        
        lastTimedCaptureTime = EditorApplication.timeSinceStartup;
        timedStartTime = EditorApplication.timeSinceStartup;
        timedCaptureCount = EditorPrefs.GetInt("Screenshot_TimedCaptureCount", 0);
        lastActivityTime = EditorApplication.timeSinceStartup;

        // 初始化场景相机状态
        if (SceneView.lastActiveSceneView != null)
        {
            lastSceneCameraPosition = SceneView.lastActiveSceneView.camera.transform.position;
            lastSceneCameraRotation = SceneView.lastActiveSceneView.camera.transform.rotation;
        }
        
        isInitialized = true;
    }

    private static void OnEditorUpdate()
    {
        if (!IsTimedScreenshotEnabled()) return;

        // 检测用户活动
        DetectUserActivity();
        
        UpdateTimedScreenshot();
    }

    /// <summary>
    /// 检测用户活动 - 在 EditorApplication.update 中轮询检测
    /// </summary>
    private static void DetectUserActivity()
    {
        bool hasActivity = false;

        // 1. 检测 SceneView 相机变化（平移、旋转、缩放）
        if (SceneView.lastActiveSceneView != null)
        {
            Camera cam = SceneView.lastActiveSceneView.camera;
            if (cam != null)
            {
                if (Vector3.Distance(cam.transform.position, lastSceneCameraPosition) > 0.01f ||
                    Quaternion.Angle(cam.transform.rotation, lastSceneCameraRotation) > 0.1f)
                {
                    hasActivity = true;
                    lastSceneCameraPosition = cam.transform.position;
                    lastSceneCameraRotation = cam.transform.rotation;
                }
            }
        }

        // 2. 检测选择变化
        int currentSelectionHash = GetSelectionHash();
        if (currentSelectionHash != lastSelectionHash)
        {
            hasActivity = true;
            lastSelectionHash = currentSelectionHash;
        }

        // 如果有活动，更新最后活动时间
        if (hasActivity)
        {
            lastActivityTime = EditorApplication.timeSinceStartup;
        }
    }

    /// <summary>
    /// 获取当前选择的哈希值
    /// </summary>
    private static int GetSelectionHash()
    {
        int hash = 17;
        foreach (var obj in Selection.gameObjects)
        {
            if (obj != null)
            {
                hash = hash * 31 + obj.GetInstanceID();
            }
        }
        return hash;
    }

    /// <summary>
    /// 用户活动事件回调 - 由 Undo/Selection/Hierarchy 事件触发
    /// </summary>
    private static void OnUserActivity()
    {
        lastActivityTime = EditorApplication.timeSinceStartup;
    }

    /// <summary>
    /// SceneView GUI 事件回调 - 检测鼠标移动、点击、滚轮、键盘等
    /// </summary>
    private static void OnSceneViewActivity(SceneView sceneView)
    {
        Event e = Event.current;
        if (e == null) return;

        // 检测所有类型的用户输入事件
        switch (e.type)
        {
            case EventType.MouseMove:
            case EventType.MouseDown:
            case EventType.MouseUp:
            case EventType.MouseDrag:
            case EventType.KeyDown:
            case EventType.KeyUp:
            case EventType.ScrollWheel:
                lastActivityTime = EditorApplication.timeSinceStartup;
                break;
        }
    }

    /// <summary>
    /// 检查是否处于空闲状态
    /// </summary>
    private static bool IsIdle()
    {
        bool detectActivity = EditorPrefs.GetBool("Screenshot_DetectActivity", true);
        
        // 如果未启用活动检测，直接返回 true
        if (!detectActivity) return true;

        float idleThreshold = EditorPrefs.GetFloat("Screenshot_IdleThreshold", 3f);
        double currentTime = EditorApplication.timeSinceStartup;
        double idleTime = currentTime - lastActivityTime;

        return idleTime >= idleThreshold;
    }

    private static bool IsTimedScreenshotEnabled()
    {
        return EditorPrefs.GetBool("Screenshot_EnableTimed", false);
    }

    private static float GetTotalIntervalSeconds()
    {
        int hours = EditorPrefs.GetInt("Screenshot_TimedHours", 0);
        int minutes = EditorPrefs.GetInt("Screenshot_TimedMinutes", 0);
        int seconds = EditorPrefs.GetInt("Screenshot_TimedSeconds", 30);
        return hours * 3600 + minutes * 60 + seconds;
    }

    private static void UpdateTimedScreenshot()
    {
        float timedInterval = GetTotalIntervalSeconds();
        if (timedInterval <= 0)
        {
            return;
        }

        double currentTime = EditorApplication.timeSinceStartup;
        double timeSinceLastCapture = currentTime - lastTimedCaptureTime;

        if (timeSinceLastCapture >= timedInterval)
        {
            // 用户正在操作时，才执行截图；空闲时不截图
            if (!IsIdle())
            {
                ExecuteTimedScreenshot();
                lastTimedCaptureTime = currentTime;
            }
        }
    }

    private static void ExecuteTimedScreenshot()
    {
        string saveFolderPath = EditorPrefs.GetString("Screenshot_SavePath", "Assets/Screenshots");
        string fileName = EditorPrefs.GetString("Screenshot_FileName", "Screenshot");
        int imageFormatIndex = EditorPrefs.GetInt("Screenshot_ImageFormat", 0);
        SceneShotImageFormat imageFormat = (SceneShotImageFormat)imageFormatIndex;
        int timedTargetIndex = EditorPrefs.GetInt("Screenshot_TimedTarget", 0);
        TimedScreenshotTarget timedTarget = (TimedScreenshotTarget)timedTargetIndex;
        bool transparentBackground = EditorPrefs.GetBool("Screenshot_TransparentBackground", false);
        bool useGameViewSize = EditorPrefs.GetBool("Screenshot_UseGameViewSize", true);
        int imageSizeX = EditorPrefs.GetInt("Screenshot_ImageSizeX", 1920);
        int imageSizeY = EditorPrefs.GetInt("Screenshot_ImageSizeY", 1080);
        int resolutionMultiplierIndex = EditorPrefs.GetInt("Screenshot_ResolutionMultiplier", 1);
        ResolutionMultiplier resolutionMultiplier = (ResolutionMultiplier)resolutionMultiplierIndex;

        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
        }

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string extension = imageFormat.ToString().ToLower();
        string fullPath = Path.Combine(saveFolderPath, $"{fileName}_Timed_{timestamp}.{extension}");

        Camera targetCamera = null;

        if (timedTarget == TimedScreenshotTarget.Game)
        {
            targetCamera = Camera.main;

            if (targetCamera == null)
            {
                var sceneView = SceneView.lastActiveSceneView;
                if (sceneView != null)
                {
                    targetCamera = sceneView.camera;
                }
            }
        }
        else
        {
            // 尝试使用 SceneView 相机
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView != null)
            {
                targetCamera = sceneView.camera;
            }
        }

        if (targetCamera == null)
        {
            Debug.LogWarning("[定时截图] 未找到可用相机，请打开 Scene 窗口或添加相机到场景");
            return;
        }

        int width, height;
        if (useGameViewSize)
        {
            Vector2Int gameViewSize = GetGameViewSize();
            width = gameViewSize.x > 0 ? gameViewSize.x * (int)resolutionMultiplier : 1920 * (int)resolutionMultiplier;
            height = gameViewSize.y > 0 ? gameViewSize.y * (int)resolutionMultiplier : 1080 * (int)resolutionMultiplier;
        }
        else
        {
            width = imageSizeX * (int)resolutionMultiplier;
            height = imageSizeY * (int)resolutionMultiplier;
        }

        try
        {
            if (transparentBackground)
            {
                float dualAlphaThreshold = EditorPrefs.GetFloat("Screenshot_AlphaThreshold", 0.5f);
                float dualAlphaSmooth = EditorPrefs.GetFloat("Screenshot_AlphaSmooth", 0.1f);
                bool autoCorrectBackgroundBleed = EditorPrefs.GetBool("Screenshot_AutoCorrectBg", true);
                int antiAliasLevel = EditorPrefs.GetInt("Screenshot_AntiAlias", 1);

                TransparentOptions transOpt = new TransparentOptions
                {
                    enabled = true,
                    alphaThreshold = dualAlphaThreshold,
                    alphaSmoothStrength = dualAlphaSmooth,
                    autoCorrectBackgroundBleed = autoCorrectBackgroundBleed,
                    antiAliasLevel = antiAliasLevel,
                    whiteBackground = Color.white,
                    blackBackground = Color.black
                };

                ScreenshotUtility.CaptureScreenshotTransparent(
                    targetCamera, width, height, fullPath,
                    imageFormat, transOpt, false, new List<GameObject>(),
                    0, 0, 0, 0,
                    showSuccessDialog: false
                );
            }
            else
            {
                ScreenshotUtility.CaptureScreenshot(targetCamera, width, height, fullPath,
                    imageFormat, false, (GameObject)null, false,
                    0, 0, 0, 0, showSuccessDialog: false);
            }

            timedCaptureCount++;
            EditorPrefs.SetInt("Screenshot_TimedCaptureCount", timedCaptureCount);
            Debug.Log($"[定时截图] 已捕获: {Path.GetFileName(fullPath)} (第{timedCaptureCount}张)");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[定时截图] 截图失败: {e.Message}");
        }
    }

    private static Vector2Int GetGameViewSize()
    {
        System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
        if (gameViewType == null) return new Vector2Int(1920, 1080);

        EditorWindow gameView = EditorWindow.GetWindow(gameViewType, false, null, false);
        if (gameView == null) return new Vector2Int(1920, 1080);

        MethodInfo getSizeMethod = gameViewType.GetMethod("GetMainGameViewTargetSize", BindingFlags.NonPublic | BindingFlags.Static);
        if (getSizeMethod == null) return new Vector2Int(1920, 1080);

        object result = getSizeMethod.Invoke(null, null);
        if (result == null) return new Vector2Int(1920, 1080);

        return (Vector2Int)result;
    }

    public static int GetCaptureCount()
    {
        return timedCaptureCount;
    }

    public static double GetLastCaptureTime()
    {
        return lastTimedCaptureTime;
    }

    public static double GetStartTime()
    {
        return timedStartTime;
    }

    public static void ResetCaptureCount()
    {
        timedCaptureCount = 0;
        EditorPrefs.SetInt("Screenshot_TimedCaptureCount", 0);
    }

    /// <summary>
    /// 重置计时器，重新开始计时
    /// </summary>
    public static void ResetTimer()
    {
        lastTimedCaptureTime = EditorApplication.timeSinceStartup;
        timedStartTime = EditorApplication.timeSinceStartup;
    }

    /// <summary>
    /// 开始定时截图
    /// </summary>
    public static void StartTimedCapture()
    {
        EditorPrefs.SetBool("Screenshot_EnableTimed", true);
        lastTimedCaptureTime = EditorApplication.timeSinceStartup;
        Debug.Log("[定时截图] 已启用");
    }

    /// <summary>
    /// 停止定时截图
    /// </summary>
    public static void StopTimedCapture()
    {
        EditorPrefs.SetBool("Screenshot_EnableTimed", false);
        Debug.Log("[定时截图] 已停止");
    }

    private enum TimedScreenshotTarget
    {
        Game,
        Scene
    }
}


}