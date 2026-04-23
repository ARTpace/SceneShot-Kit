using UnityEngine;
using UnityEditor;

namespace SceneShotKit
{
    /// <summary>
    /// SceneView 辅助线全局管理器 - 不依赖任何窗口打开，始终监听 SceneView 绘制事件
    /// </summary>
    [InitializeOnLoad]
    public static class SceneViewGuideLineManager
    {
        private const string PREFS_PREFIX = "SceneShotKit_GuideLine";

        static SceneViewGuideLineManager()
        {
            SceneView.duringSceneGui += OnDuringSceneGui;
        }

        private static void OnDuringSceneGui(SceneView sceneView)
        {
            // 检查辅助线总开关
            bool enabled = EditorPrefs.GetBool(PREFS_PREFIX + "_Enabled", false);
            if (!enabled) return;

            // 检查是否在 SceneView 中显示
            bool showInSceneView = EditorPrefs.GetBool(PREFS_PREFIX + "_ShowInSceneView", true);
            if (!showInSceneView) return;

            // 检查类型是否为 None
            int guideType = EditorPrefs.GetInt(PREFS_PREFIX + "_Type", 0);
            if (guideType == 0) return;

            // 获取场景视图的实际渲染区域（减去顶部工具栏高度）
            Rect viewportRect = new Rect(0, 0, sceneView.position.width, sceneView.position.height);
            float toolbarHeight = 20f;
            viewportRect.y = toolbarHeight;
            viewportRect.height -= toolbarHeight;

            // 加载设置并绘制
            GuideLineSettings settings = new GuideLineSettings();
            settings.LoadFromEditorPrefs(PREFS_PREFIX);
            GuideLineRenderer.DrawInSceneView(settings, viewportRect);
        }
    }
}
