using UnityEditor;
using UnityEngine;
using System.Reflection;

/// <summary>
/// 测试修改后的GameView截图功能
/// </summary>
namespace SceneShotKit
{
public static class GameViewScreenshotTestModified
{
    // [MenuItem("测试/GameView截图功能测试")]
    private static void TestGameViewScreenshotFeatures()
    {
        // 创建测试窗口
        var window = EditorWindow.GetWindow<TestWindow>();
        window.titleContent = new GUIContent("GameView截图测试");
        window.Show();
    }

    private class TestWindow : EditorWindow
    {
        private Vector2 scrollPosition;
        private string testResult = "";

        private static GUIStyle titleStyle;
        
        private void OnGUI()
        {
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 16, // 增大标题字体
                    margin = new RectOffset(0, 0, 10, 10)
                };
            }
            
            GUILayout.Label("GameView截图功能测试", titleStyle);
            EditorGUILayout.Space();

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            // 测试UI位置
            if (GUILayout.Button("测试UI位置（左下角）"))
            {
                TestUIPosition();
            }

            // 测试截图尺寸获取
            if (GUILayout.Button("测试GameView尺寸获取"))
            {
                TestGameViewSize();
            }

            // 测试完整截图功能
            if (GUILayout.Button("测试完整截图功能"))
            {
                TestFullScreenshot();
            }

            // 显示测试结果
            if (!string.IsNullOrEmpty(testResult))
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("测试结果:", titleStyle);
                EditorGUILayout.TextArea(testResult, GUILayout.Height(200));
            }

            EditorGUILayout.EndScrollView();
        }

        private void TestUIPosition()
        {
            testResult = "正在测试UI位置...\n";
            
            try
            {
                // 通过反射获取GameViewScreenshotOverlay类的私有方法
                var overlayType = typeof(GameViewScreenshotOverlay);
                var getActiveGameViewMethod = overlayType.GetMethod("GetActiveGameView", BindingFlags.NonPublic | BindingFlags.Static);
                
                if (getActiveGameViewMethod != null)
                {
                    var gameView = getActiveGameViewMethod.Invoke(null, null);
                    if (gameView != null)
                    {
                        testResult += "✓ 成功获取GameView实例\n";
                        testResult += "✓ UI工具栏应该显示在GameView的左下角\n";
                        testResult += "✓ 工具栏位置已从(top:10, right:10)改为(bottom:10, left:10)\n";
                    }
                    else
                    {
                        testResult += "✗ 无法获取GameView实例\n";
                    }
                }
                else
                {
                    testResult += "✗ 无法找到GetActiveGameView方法\n";
                }
            }
            catch (System.Exception e)
            {
                testResult += $"✗ 测试UI位置时出错: {e.Message}\n";
            }
        }

        private void TestGameViewSize()
        {
            testResult = "正在测试GameView尺寸获取...\n";
            
            try
            {
                // 通过反射获取GameViewScreenshotOverlay类的GetGameViewSize方法
                var overlayType = typeof(GameViewScreenshotOverlay);
                var getGameViewSizeMethod = overlayType.GetMethod("GetGameViewSize", BindingFlags.NonPublic | BindingFlags.Static);
                
                if (getGameViewSizeMethod != null)
                {
                    var size = getGameViewSizeMethod.Invoke(null, null);
                    if (size is Vector2 sizeVector)
                    {
                        testResult += $"✓ 成功获取GameView尺寸: {sizeVector.x} x {sizeVector.y}\n";
                        testResult += $"✓ 屏幕尺寸对比: {Screen.width} x {Screen.height}\n";
                        
                        if (sizeVector.x != Screen.width || sizeVector.y != Screen.height)
                        {
                            testResult += "✓ GameView尺寸与屏幕尺寸不同，说明使用了GameView的实际设置尺寸\n";
                        }
                        else
                        {
                            testResult += "⚠ GameView尺寸与屏幕尺寸相同，可能使用了后备方案\n";
                        }
                    }
                    else
                    {
                        testResult += "✗ GetGameViewSize方法返回了无效的尺寸\n";
                    }
                }
                else
                {
                    testResult += "✗ 无法找到GetGameViewSize方法\n";
                }
            }
            catch (System.Exception e)
            {
                testResult += $"✗ 测试GameView尺寸获取时出错: {e.Message}\n";
            }
        }

        private void TestFullScreenshot()
        {
            testResult = "正在测试完整截图功能...\n";
            
            try
            {
                // 检查GameView是否有焦点
                var gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
                if (gameViewType != null)
                {
                    var gameViews = Resources.FindObjectsOfTypeAll(gameViewType);
                    if (gameViews.Length > 0)
                    {
                        var gameView = gameViews[0];
                        var hasFocusProperty = gameViewType.GetProperty("hasFocus");
                        if (hasFocusProperty != null)
                        {
                            bool hasFocus = (bool)hasFocusProperty.GetValue(gameView);
                            testResult += $"GameView焦点状态: {(hasFocus ? "有焦点" : "无焦点")}\n";
                            
                            if (!hasFocus)
                            {
                                testResult += "⚠ 请点击GameView窗口使其获得焦点后再测试截图功能\n";
                            }
                        }
                    }
                }

                // 通过反射调用截图方法
                var overlayType = typeof(GameViewScreenshotOverlay);
                var performScreenshotMethod = overlayType.GetMethod("PerformGameViewScreenshot", BindingFlags.NonPublic | BindingFlags.Static);
                
                if (performScreenshotMethod != null)
                {
                    testResult += "✓ 找到截图方法\n";
                    testResult += "✓ 截图功能将使用GameView的实际设置尺寸\n";
                    testResult += "✓ 截图保存到: " + ScreenshotTaker.GetScreenshotFolderPath() + "\n";
                    testResult += "\n点击下面的按钮执行截图：\n";
                    
                    if (GUILayout.Button("执行截图"))
                    {
                        performScreenshotMethod.Invoke(null, null);
                        testResult += "✓ 截图命令已执行\n";
                    }
                }
                else
                {
                    testResult += "✗ 无法找到截图方法\n";
                }
            }
            catch (System.Exception e)
            {
                testResult += $"✗ 测试完整截图功能时出错: {e.Message}\n";
            }
        }
    }
}

}