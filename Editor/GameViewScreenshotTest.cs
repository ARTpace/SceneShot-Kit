using UnityEditor;
using UnityEngine;
using System.Reflection; // 引入反射命名空间

/// <summary>
/// 测试GameView截图工具栏功能的测试脚本
/// </summary>
namespace SceneShotKit
{
public class GameViewScreenshotTest
{
    // [MenuItem("测试/GameView截图工具栏/初始化工具栏")]
    private static void InitializeToolbar()
    {
        // 强制重新初始化GameViewScreenshotOverlay
        EditorUtility.DisplayDialog("测试", "GameView截图工具栏已初始化，请切换到Game视图查看。", "确定");
    }

    // [MenuItem("测试/GameView截图工具栏/测试截图功能")]
    private static void TestScreenshot()
    {
        // 调用截图功能
        var method = typeof(GameViewScreenshotOverlay).GetMethod("PerformGameViewScreenshot", 
            BindingFlags.NonPublic | BindingFlags.Static);
        if (method != null)
        {
            method.Invoke(null, null);
            EditorUtility.DisplayDialog("测试", "截图功能已执行，请检查截图保存路径。", "确定");
        }
        else
        {
            EditorUtility.DisplayDialog("错误", "无法找到截图方法。", "确定");
        }
    }

    // [MenuItem("测试/GameView截图工具栏/测试创建相机功能")]
    private static void TestCreateCamera()
    {
        // 调用创建相机功能
        var method = typeof(GameViewScreenshotOverlay).GetMethod("CreateCameraFromGameView", 
            BindingFlags.NonPublic | BindingFlags.Static);
        if (method != null)
        {
            method.Invoke(null, null);
            EditorUtility.DisplayDialog("测试", "创建相机功能已执行，请检查场景中是否创建了新相机。", "确定");
        }
        else
        {
            EditorUtility.DisplayDialog("错误", "无法找到创建相机方法。", "确定");
        }
    }

    // [MenuItem("测试/GameView截图工具栏/打开设置面板")]
    private static void TestOpenSettings()
    {
        // 调用打开设置面板功能
        var method = typeof(GameViewScreenshotOverlay).GetMethod("OpenScreenshotPanel", 
            BindingFlags.NonPublic | BindingFlags.Static);
        if (method != null)
        {
            method.Invoke(null, null);
        }
        else
        {
            EditorUtility.DisplayDialog("错误", "无法找到打开设置面板方法。", "确定");
        }
    }

    // [MenuItem("测试/GameView截图工具栏/打开图库")]
    private static void TestOpenGallery()
    {
        // 调用打开图库功能
        var method = typeof(GameViewScreenshotOverlay).GetMethod("OpenGalleryWindow", 
            BindingFlags.NonPublic | BindingFlags.Static);
        if (method != null)
        {
            method.Invoke(null, null);
        }
        else
        {
            EditorUtility.DisplayDialog("错误", "无法找到打开图库方法。", "确定");
        }
    }

    // [MenuItem("测试/GameView截图工具栏/检查GameView状态")]
    private static void CheckGameViewStatus()
    {
        try
        {
            // 通过反射获取GameView类型
            System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
            if (gameViewType == null)
            {
                EditorUtility.DisplayDialog("错误", "无法获取GameView类型。", "确定");
                return;
            }

            // 获取所有打开的GameView窗口
            var gameViews = Resources.FindObjectsOfTypeAll(gameViewType);
            
            string message = $"找到 {gameViews.Length} 个GameView窗口:\n\n";
            
            for (int i = 0; i < gameViews.Length; i++)
            {
                var gameView = gameViews[i];
                var hasFocusProperty = gameViewType.GetProperty("hasFocus");
                bool hasFocus = hasFocusProperty != null && (bool)hasFocusProperty.GetValue(gameView, null);
                
                message += $"GameView {i + 1}: {(hasFocus ? "有焦点" : "无焦点")}\n";
                
                // 尝试获取rootVisualElement
                var rootVisualElementProperty = gameViewType.GetProperty("rootVisualElement");
                if (rootVisualElementProperty != null)
                {
                    var rootVisualElement = rootVisualElementProperty.GetValue(gameView, null);
                    message += $"  rootVisualElement: {(rootVisualElement != null ? "可用" : "不可用")}\n";
                }
                else
                {
                    message += "  rootVisualElement: 属性不存在\n";
                }
            }
            
            if (gameViews.Length == 0)
            {
                message += "没有找到GameView窗口，请确保已打开Game视图。";
            }
            
            EditorUtility.DisplayDialog("GameView状态检查", message, "确定");
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("错误", $"检查GameView状态时出错: {e.Message}", "确定");
        }
    }
}

}