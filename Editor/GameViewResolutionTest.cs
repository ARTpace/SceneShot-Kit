using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;

/// <summary>
/// 测试GameView截图分辨率功能
/// 确保截图分辨率与GameView设置的分辨率一致
/// </summary>
namespace SceneShotKit
{
public class GameViewResolutionTest
{
    // [MenuItem("测试/GameView截图分辨率测试")]
    private static void TestGameViewResolution()
    {
        // 创建测试窗口
        var window = EditorWindow.GetWindow<TestResolutionWindow>();
        window.titleContent = new GUIContent("GameView分辨率测试");
        window.Show();
    }
}

/// <summary>
/// 测试分辨率窗口
/// </summary>
public class TestResolutionWindow : EditorWindow
{
    private Vector2 scrollPosition;
    private string testResults = "";
    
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
        
        GUILayout.Label("GameView截图分辨率测试", titleStyle);
        GUILayout.Space(10);
        
        if (GUILayout.Button("运行分辨率测试"))
        {
            RunResolutionTest();
        }
        
        GUILayout.Space(10);
        
        // 显示测试结果
        if (!string.IsNullOrEmpty(testResults))
        {
            GUILayout.Label("测试结果:", titleStyle);
            scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Height(300));
            GUILayout.TextArea(testResults, GUILayout.ExpandHeight(true));
            GUILayout.EndScrollView();
        }
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("清除结果"))
        {
            testResults = "";
        }
        
        GUILayout.Space(20);
        GUILayout.Label("使用说明:", titleStyle);
        GUILayout.Label("1. 点击'运行分辨率测试'按钮测试GameView分辨率获取功能");
        GUILayout.Label("2. 检查日志输出以确认使用了哪种方法获取分辨率");
        GUILayout.Label("3. 截图功能将使用检测到的分辨率");
        GUILayout.Label("4. 如果所有方法都失败，将使用屏幕尺寸作为后备方案");
    }
    
    /// <summary>
    /// 运行分辨率测试
    /// </summary>
    private void RunResolutionTest()
    {
        testResults = "";
        
        try
        {
            // 获取屏幕尺寸作为参考
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);
            testResults += $"屏幕尺寸: {screenSize.x} x {screenSize.y}\n\n";
            
            // 通过反射获取GameView截图工具的GetGameViewSize方法
            Type overlayType = Type.GetType("GameViewScreenshotOverlay,Assembly-CSharp-Editor");
            if (overlayType == null)
            {
                testResults += "错误: 无法找到GameViewScreenshotOverlay类\n";
                return;
            }
            
            MethodInfo getGameViewSizeMethod = overlayType.GetMethod("GetGameViewSize", 
                BindingFlags.NonPublic | BindingFlags.Static);
            
            if (getGameViewSizeMethod == null)
            {
                testResults += "错误: 无法找到GetGameViewSize方法\n";
                return;
            }
            
            // 调用方法获取GameView尺寸
            Vector2 gameViewSize = (Vector2)getGameViewSizeMethod.Invoke(null, null);
            testResults += $"通过GetGameViewSize方法获取的GameView尺寸: {gameViewSize.x} x {gameViewSize.y}\n\n";
            
            // 测试各种获取GameView尺寸的方法
            testResults += "详细测试结果:\n";
            TestGameViewSizeMethods(testResults);
            
            // 验证截图功能
            testResults += "\n截图功能验证:\n";
            TestScreenshotFunctionality();
            
            // 比较结果
            testResults += "\n结果比较:\n";
            if (gameViewSize.x == screenSize.x && gameViewSize.y == screenSize.y)
            {
                testResults += "⚠️ 警告: GameView尺寸与屏幕尺寸相同，可能未正确获取GameView设置分辨率\n";
            }
            else
            {
                testResults += "✅ 成功: GameView尺寸与屏幕尺寸不同，可能正确获取了GameView设置分辨率\n";
            }
            
            testResults += $"尺寸差异: 宽度 {Mathf.Abs(gameViewSize.x - screenSize.x)} 像素, 高度 {Mathf.Abs(gameViewSize.y - screenSize.y)} 像素\n";
            
        }
        catch (Exception e)
        {
            testResults += $"测试过程中发生错误: {e.Message}\n";
            testResults += $"堆栈跟踪: {e.StackTrace}\n";
        }
    }
    
    /// <summary>
    /// 测试各种获取GameView尺寸的方法
    /// </summary>
    private void TestGameViewSizeMethods(string results)
    {
        try
        {
            Type gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
            if (gameViewType == null)
            {
                testResults += "❌ 无法获取GameView类型\n";
                return;
            }
            
            // 获取GameView实例
            object gameView = GetActiveGameView();
            if (gameView == null)
            {
                testResults += "❌ 无法获取GameView实例\n";
                return;
            }
            
            // 测试size属性
            var sizeProperty = gameViewType.GetProperty("size");
            if (sizeProperty != null)
            {
                var size = sizeProperty.GetValue(gameView);
                if (size != null)
                {
                    var widthProperty = size.GetType().GetProperty("width");
                    var heightProperty = size.GetType().GetProperty("height");
                    
                    if (widthProperty != null && heightProperty != null)
                    {
                        int width = (int)widthProperty.GetValue(size);
                        int height = (int)heightProperty.GetValue(size);
                        testResults += $"✅ size属性: {width} x {height}\n";
                    }
                    else
                    {
                        testResults += "❌ size属性存在但无法获取width/height\n";
                    }
                }
                else
                {
                    testResults += "❌ size属性存在但值为null\n";
                }
            }
            else
            {
                testResults += "❌ size属性不存在\n";
            }
            
            // 测试targetSize属性
            var targetSizeProperty = gameViewType.GetProperty("targetSize");
            if (targetSizeProperty != null)
            {
                var targetSize = targetSizeProperty.GetValue(gameView);
                if (targetSize != null)
                {
                    var widthProperty = targetSize.GetType().GetProperty("width");
                    var heightProperty = targetSize.GetType().GetProperty("height");
                    
                    if (widthProperty != null && heightProperty != null)
                    {
                        int width = (int)widthProperty.GetValue(targetSize);
                        int height = (int)heightProperty.GetValue(targetSize);
                        testResults += $"✅ targetSize属性: {width} x {height}\n";
                    }
                    else
                    {
                        testResults += "❌ targetSize属性存在但无法获取width/height\n";
                    }
                }
                else
                {
                    testResults += "❌ targetSize属性存在但值为null\n";
                }
            }
            else
            {
                testResults += "❌ targetSize属性不存在\n";
            }
            
            // 测试position属性
            var positionProperty = gameViewType.GetProperty("position");
            if (positionProperty != null)
            {
                var position = positionProperty.GetValue(gameView);
                if (position != null)
                {
                    var widthProperty = position.GetType().GetProperty("width");
                    var heightProperty = position.GetType().GetProperty("height");
                    
                    if (widthProperty != null && heightProperty != null)
                    {
                        int width = (int)widthProperty.GetValue(position);
                        int height = (int)heightProperty.GetValue(position);
                        testResults += $"✅ position属性: {width} x {height}\n";
                    }
                    else
                    {
                        testResults += "❌ position属性存在但无法获取width/height\n";
                    }
                }
                else
                {
                    testResults += "❌ position属性存在但值为null\n";
                }
            }
            else
            {
                testResults += "❌ position属性不存在\n";
            }
            
            // 测试GetRenderSize方法
            var getRenderSizeMethod = gameViewType.GetMethod("GetRenderSize", BindingFlags.NonPublic | BindingFlags.Instance);
            if (getRenderSizeMethod != null)
            {
                var renderSize = getRenderSizeMethod.Invoke(gameView, null);
                if (renderSize is Vector2 sizeVector)
                {
                    testResults += $"✅ GetRenderSize方法: {sizeVector.x} x {sizeVector.y}\n";
                }
                else
                {
                    testResults += "❌ GetRenderSize方法存在但返回值不是Vector2\n";
                }
            }
            else
            {
                testResults += "❌ GetRenderSize方法不存在\n";
            }
            
        }
        catch (Exception e)
        {
            testResults += $"测试GameView尺寸方法时发生错误: {e.Message}\n";
        }
    }
    
    /// <summary>
    /// 测试截图功能
    /// </summary>
    private void TestScreenshotFunctionality()
    {
        try
        {
            Type overlayType = Type.GetType("GameViewScreenshotOverlay,Assembly-CSharp-Editor");
            if (overlayType == null)
            {
                testResults += "❌ 无法找到GameViewScreenshotOverlay类\n";
                return;
            }
            
            // 检查PerformGameViewScreenshot方法
            MethodInfo screenshotMethod = overlayType.GetMethod("PerformGameViewScreenshot", 
                BindingFlags.NonPublic | BindingFlags.Static);
            
            if (screenshotMethod != null)
            {
                testResults += "✅ PerformGameViewScreenshot方法存在\n";
                
                // 检查方法参数
                ParameterInfo[] parameters = screenshotMethod.GetParameters();
                if (parameters.Length == 0)
                {
                    testResults += "✅ PerformGameViewScreenshot方法无参数（符合预期）\n";
                }
                else
                {
                    testResults += $"⚠️ PerformGameViewScreenshot方法有 {parameters.Length} 个参数\n";
                }
            }
            else
            {
                testResults += "❌ PerformGameViewScreenshot方法不存在\n";
            }
            
            // 检查GetGameViewSize方法
            MethodInfo getSizeMethod = overlayType.GetMethod("GetGameViewSize", 
                BindingFlags.NonPublic | BindingFlags.Static);
            
            if (getSizeMethod != null)
            {
                testResults += "✅ GetGameViewSize方法存在\n";
                
                // 测试调用
                Vector2 size = (Vector2)getSizeMethod.Invoke(null, null);
                testResults += $"✅ GetGameViewSize方法调用成功，返回: {size.x} x {size.y}\n";
            }
            else
            {
                testResults += "❌ GetGameViewSize方法不存在\n";
            }
            
        }
        catch (Exception e)
        {
            testResults += $"测试截图功能时发生错误: {e.Message}\n";
        }
    }
    
    /// <summary>
    /// 获取当前活动的GameView
    /// </summary>
    private static object GetActiveGameView()
    {
        try
        {
            Type gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
            if (gameViewType == null)
                return null;
            
            // 通过反射获取GameView的静态方法
            MethodInfo getMainGameViewMethod = gameViewType.GetMethod("GetMainGameView", 
                BindingFlags.Public | BindingFlags.Static);
            
            if (getMainGameViewMethod != null)
            {
                return getMainGameViewMethod.Invoke(null, null);
            }
            
            // 备用方法：通过窗口集合查找
            var gameViews = Resources.FindObjectsOfTypeAll(gameViewType);
            if (gameViews != null && gameViews.Length > 0)
            {
                return gameViews[0];
            }
            
            return null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"获取GameView实例时出错: {e.Message}");
            return null;
        }
    }
}

}