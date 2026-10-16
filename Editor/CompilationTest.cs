using UnityEditor;
using UnityEngine;

/// <summary>
/// 验证GameView截图工具栏编译状态的测试脚本
/// </summary>
namespace SceneShotKit
{
public class CompilationTest
{
    // [MenuItem("测试/编译状态检查")]
    private static void CheckCompilationStatus()
    {
        try
        {
            // 检查GameViewScreenshotOverlay类是否存在
            var overlayType = typeof(GameViewScreenshotOverlay);
            
            // 检查关键方法是否存在
            var screenshotMethod = overlayType.GetMethod("PerformGameViewScreenshot", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var createCameraMethod = overlayType.GetMethod("CreateCameraFromGameView", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var openPanelMethod = overlayType.GetMethod("OpenScreenshotPanel", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var openGalleryMethod = overlayType.GetMethod("OpenGalleryWindow", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            
            string message = "编译状态检查结果：\n\n";
            message += $"✓ GameViewScreenshotOverlay类: {(overlayType != null ? "正常" : "缺失")}\n";
            message += $"✓ PerformGameViewScreenshot方法: {(screenshotMethod != null ? "正常" : "缺失")}\n";
            message += $"✓ CreateCameraFromGameView方法: {(createCameraMethod != null ? "正常" : "缺失")}\n";
            message += $"✓ OpenScreenshotPanel方法: {(openPanelMethod != null ? "正常" : "缺失")}\n";
            message += $"✓ OpenGalleryWindow方法: {(openGalleryMethod != null ? "正常" : "缺失")}\n";
            
            // 检查反射相关
            System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
            message += $"\n反射检查：\n";
            message += $"✓ GameView类型访问: {(gameViewType != null ? "正常" : "失败")}\n";
            
            if (gameViewType != null)
            {
                var hasFocusProperty = gameViewType.GetProperty("hasFocus");
                var rootVisualElementProperty = gameViewType.GetProperty("rootVisualElement");
                message += $"✓ hasFocus属性: {(hasFocusProperty != null ? "正常" : "缺失")}\n";
                message += $"✓ rootVisualElement属性: {(rootVisualElementProperty != null ? "正常" : "缺失")}\n";
            }
            
            EditorUtility.DisplayDialog("编译状态检查", message, "确定");
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("编译错误", $"编译检查时出错: {e.Message}", "确定");
        }
    }
    
    // [MenuItem("测试/使用说明")]
    private static void ShowInstructions()
    {
        string message = @"GameView截图工具栏使用说明：

1. 基本使用：
   - 切换到Game视图（游戏视图）
   - 工具栏会自动出现在右上角
   - 包含四个按钮：📷截图、⚙️设置、🖼️图库、📹创建相机

2. 功能说明：
   - 📷 截图：截取当前Game视图图像
   - ⚙️ 设置：打开高级截图设置面板
   - 🖼️ 图库：打开截图画廊管理器
   - 📹 创建相机：基于当前视角创建新相机

3. 测试功能：
   - 通过菜单'测试/GameView截图工具栏/'可手动测试各项功能
   - '检查GameView状态'可查看GameView的详细信息

4. 故障排除：
   - 如果工具栏不显示，请确保已切换到Game视图
   - 检查场景中是否有启用的相机
   - 使用'编译状态检查'验证代码是否正常

5. 技术特点：
   - 使用反射访问Unity内部GameView
   - 动态添加UIElements工具栏
   - 与现有截图系统完全集成
   - 支持撤销操作和错误处理

注意事项：
- 需要Unity 2021.3或更高版本
- 确保场景中有至少一个启用的相机
- 截图保存路径可通过设置面板配置";
        
        EditorUtility.DisplayDialog("使用说明", message, "确定");
    }
}

}