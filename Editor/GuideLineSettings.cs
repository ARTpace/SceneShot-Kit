using UnityEngine;
using UnityEditor;
using System;

namespace SceneShotKit
{
    /// <summary>
    /// 辅助线类型枚举
    /// </summary>
    public enum GuideLineType
    {
        None,           // 无辅助线
        RuleOfThirds,   // 三分法（九宫格）
        CenterCross,    // 中心十字线
        GoldenRatio,    // 黄金分割
        Diagonal,       // 对角线
        Grid,           // 网格线
        SafeArea        // 安全区域
    }

    /// <summary>
    /// 网格模式枚举
    /// </summary>
    public enum GridMode
    {
        Square,     // 正方形网格
        Rectangle   // 长方形网格（填满整个视口）
    }

    /// <summary>
    /// 辅助线设置数据类
    /// </summary>
    [Serializable]
    public class GuideLineSettings
    {
        [Tooltip("是否启用辅助线")]
        public bool enabled = false;

        [Tooltip("辅助线类型")]
        public GuideLineType guideType = GuideLineType.RuleOfThirds;

        [Tooltip("网格密度（仅网格类型有效）")]
        [Range(2, 20)]
        public int gridDensity = 3;

        [Tooltip("网格模式（仅网格类型有效）")]
        public GridMode gridMode = GridMode.Square;

        [Tooltip("线条粗细")]
        [Range(1, 10)]
        public int lineThickness = 2;

        [Tooltip("线条颜色")]
        public Color lineColor = new Color(1f, 1f, 1f, 0.8f);

        [Tooltip("线条透明度")]
        [Range(0f, 1f)]
        public float lineOpacity = 0.8f;

        [Tooltip("是否显示中心点")]
        public bool showCenterPoint = true;

        [Tooltip("中心点大小")]
        [Range(5, 50)]
        public int centerPointSize = 20;

        [Tooltip("安全区域边距（百分比）")]
        [Range(0f, 0.3f)]
        public float safeAreaMargin = 0.1f;

        [Tooltip("是否在截图中包含辅助线")]
        public bool includeInScreenshot = false;

        [Tooltip("是否在编辑视窗中显示辅助线")]
        public bool showInSceneView = true;

        [Tooltip("是否在 Game 视窗中显示辅助线")]
        public bool showInGameView = false;

        /// <summary>
        /// 获取实际线条颜色（应用透明度）
        /// </summary>
        public Color GetActualLineColor()
        {
            Color color = lineColor;
            color.a = lineOpacity;
            return color;
        }

        /// <summary>
        /// 从 EditorPrefs 加载设置
        /// </summary>
        public void LoadFromEditorPrefs(string prefix)
        {
            enabled = EditorPrefs.GetBool(prefix + "_Enabled", false);
            guideType = (GuideLineType)EditorPrefs.GetInt(prefix + "_Type", (int)GuideLineType.RuleOfThirds);
            gridDensity = EditorPrefs.GetInt(prefix + "_GridDensity", 3);
            gridMode = (GridMode)EditorPrefs.GetInt(prefix + "_GridMode", 0);
            lineThickness = EditorPrefs.GetInt(prefix + "_LineThickness", 2);
            
            float r = EditorPrefs.GetFloat(prefix + "_LineColorR", 1f);
            float g = EditorPrefs.GetFloat(prefix + "_LineColorG", 1f);
            float b = EditorPrefs.GetFloat(prefix + "_LineColorB", 1f);
            lineColor = new Color(r, g, b);
            
            lineOpacity = EditorPrefs.GetFloat(prefix + "_LineOpacity", 0.8f);
            showCenterPoint = EditorPrefs.GetBool(prefix + "_ShowCenterPoint", true);
            centerPointSize = EditorPrefs.GetInt(prefix + "_CenterPointSize", 20);
            safeAreaMargin = EditorPrefs.GetFloat(prefix + "_SafeAreaMargin", 0.1f);
            includeInScreenshot = EditorPrefs.GetBool(prefix + "_IncludeInScreenshot", false);
            showInSceneView = EditorPrefs.GetBool(prefix + "_ShowInSceneView", true);
            showInGameView = EditorPrefs.GetBool(prefix + "_ShowInGameView", false);
        }

        /// <summary>
        /// 保存设置到 EditorPrefs
        /// </summary>
        public void SaveToEditorPrefs(string prefix)
        {
            EditorPrefs.SetBool(prefix + "_Enabled", enabled);
            EditorPrefs.SetInt(prefix + "_Type", (int)guideType);
            EditorPrefs.SetInt(prefix + "_GridDensity", gridDensity);
            EditorPrefs.SetInt(prefix + "_GridMode", (int)gridMode);
            EditorPrefs.SetInt(prefix + "_LineThickness", lineThickness);
            EditorPrefs.SetFloat(prefix + "_LineColorR", lineColor.r);
            EditorPrefs.SetFloat(prefix + "_LineColorG", lineColor.g);
            EditorPrefs.SetFloat(prefix + "_LineColorB", lineColor.b);
            EditorPrefs.SetFloat(prefix + "_LineOpacity", lineOpacity);
            EditorPrefs.SetBool(prefix + "_ShowCenterPoint", showCenterPoint);
            EditorPrefs.SetInt(prefix + "_CenterPointSize", centerPointSize);
            EditorPrefs.SetFloat(prefix + "_SafeAreaMargin", safeAreaMargin);
            EditorPrefs.SetBool(prefix + "_IncludeInScreenshot", includeInScreenshot);
            EditorPrefs.SetBool(prefix + "_ShowInSceneView", showInSceneView);
            EditorPrefs.SetBool(prefix + "_ShowInGameView", showInGameView);
        }
    }
}
