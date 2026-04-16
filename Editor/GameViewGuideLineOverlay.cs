using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using System.Reflection;

namespace SceneShotKit
{
    /// <summary>
    /// Game 视图辅助线覆盖层 - 使用 UIElements 在 Game 视图中显示辅助线
    /// </summary>
    [InitializeOnLoad]
    public static class GameViewGuideLineOverlay
    {
        private static bool isInitialized = false;
        private static VisualElement guideLineContainer;
        private static object currentGameView;
        private static bool isVisible = false;
        
        // 缓存设置，用于检测变化
        private static int cachedGuideType = -1;
        private static int cachedGridDensity = -1;
        private static int cachedLineThickness = -1;
        private static float cachedLineOpacity = -1f;
        private static bool cachedShowCenterPoint = false;
        private static int cachedCenterPointSize = -1;
        private static float cachedSafeAreaMargin = -1f;
        private static int cachedGridMode = -1;
        private static Color cachedLineColor = Color.clear;
        private static Vector2 cachedGameViewSize = Vector2.zero;

        static GameViewGuideLineOverlay()
        {
            EditorApplication.delayCall += Initialize;
        }

        private static void Initialize()
        {
            if (isInitialized) return;

            EditorApplication.update += OnEditorUpdate;
            isInitialized = true;
        }

        private static void OnEditorUpdate()
        {
            var gameView = GetActiveGameView();
            if (gameView != null && gameView != currentGameView)
            {
                currentGameView = gameView;
                AddOverlayToGameView(gameView);
            }

            // 检查是否需要更新显示
            UpdateOverlayVisibility();
        }

        /// <summary>
        /// 获取当前活动的 GameView
        /// </summary>
        private static object GetActiveGameView()
        {
            var gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            if (gameViewType == null) return null;

            var getMainGameViewMethod = gameViewType.GetMethod("GetMainGameView", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (getMainGameViewMethod != null)
            {
                return getMainGameViewMethod.Invoke(null, null);
            }

            // 备选方案
            var gameViews = Resources.FindObjectsOfTypeAll(gameViewType);
            if (gameViews != null && gameViews.Length > 0)
            {
                return gameViews[0];
            }

            return null;
        }

        /// <summary>
        /// 向 GameView 添加覆盖层
        /// </summary>
        private static void AddOverlayToGameView(object gameView)
        {
            try
            {
                var rootVisualElement = GetRootVisualElement(gameView);
                if (rootVisualElement == null) return;

                // 移除已存在的覆盖层
                RemoveExistingOverlay(rootVisualElement);

                // 创建新的覆盖层
                guideLineContainer = CreateGuideLineContainer();
                rootVisualElement.Add(guideLineContainer);

                // 立即更新显示
                UpdateOverlayVisibility();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SceneShot-Kit] 添加 GameView 辅助线覆盖层时出错: {e.Message}");
            }
        }

        /// <summary>
        /// 获取 GameView 的 rootVisualElement
        /// </summary>
        private static VisualElement GetRootVisualElement(object gameView)
        {
            try
            {
                var propertyInfo = gameView.GetType().GetProperty("rootVisualElement");
                if (propertyInfo != null)
                {
                    return propertyInfo.GetValue(gameView) as VisualElement;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SceneShot-Kit] 获取 GameView rootVisualElement 时出错: {e.Message}");
            }
            return null;
        }

        /// <summary>
        /// 移除已存在的覆盖层
        /// </summary>
        private static void RemoveExistingOverlay(VisualElement root)
        {
            var existing = root.Q("GameViewGuideLineContainer");
            if (existing != null)
            {
                root.Remove(existing);
            }
        }

        /// <summary>
        /// 创建辅助线容器
        /// </summary>
        private static VisualElement CreateGuideLineContainer()
        {
            var container = new VisualElement();
            container.name = "GameViewGuideLineContainer";
            container.style.position = Position.Absolute;
            container.style.left = 0;
            container.style.top = 0;
            container.style.right = 0;
            container.style.bottom = 0;
            container.pickingMode = PickingMode.Ignore; // 不拦截鼠标事件

            return container;
        }

        /// <summary>
        /// 更新覆盖层可见性
        /// </summary>
        public static void UpdateOverlayVisibility()
        {
            if (guideLineContainer == null) return;

            bool shouldShow = ShouldShowGuideLines();

            if (shouldShow != isVisible)
            {
                isVisible = shouldShow;

                if (isVisible)
                {
                    DrawGuideLines();
                    UpdateCachedSettings();
                }
                else
                {
                    guideLineContainer.Clear();
                    ClearCachedSettings();
                }
            }
            else if (isVisible && HaveSettingsChanged())
            {
                // 只在设置变化时才重绘
                DrawGuideLines();
                UpdateCachedSettings();
            }
        }
        
        /// <summary>
        /// 检查设置是否发生变化
        /// </summary>
        private static bool HaveSettingsChanged()
        {
            Vector2 currentSize = GetGameViewSize();
            
            return cachedGuideType != EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", 0) ||
                   cachedGridDensity != EditorPrefs.GetInt("SceneShotKit_GuideLine_GridDensity", 3) ||
                   cachedLineThickness != EditorPrefs.GetInt("SceneShotKit_GuideLine_LineThickness", 2) ||
                   cachedLineOpacity != EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineOpacity", 0.8f) ||
                   cachedShowCenterPoint != EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowCenterPoint", true) ||
                   cachedCenterPointSize != EditorPrefs.GetInt("SceneShotKit_GuideLine_CenterPointSize", 20) ||
                   cachedSafeAreaMargin != EditorPrefs.GetFloat("SceneShotKit_GuideLine_SafeAreaMargin", 0.1f) ||
                   cachedGridMode != EditorPrefs.GetInt("SceneShotKit_GuideLine_GridMode", 0) ||
                   cachedLineColor.r != EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorR", 1f) ||
                   cachedLineColor.g != EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorG", 1f) ||
                   cachedLineColor.b != EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorB", 1f) ||
                   Vector2.Distance(cachedGameViewSize, currentSize) > 1f;
        }
        
        /// <summary>
        /// 更新缓存的设置
        /// </summary>
        private static void UpdateCachedSettings()
        {
            cachedGuideType = EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", 0);
            cachedGridDensity = EditorPrefs.GetInt("SceneShotKit_GuideLine_GridDensity", 3);
            cachedLineThickness = EditorPrefs.GetInt("SceneShotKit_GuideLine_LineThickness", 2);
            cachedLineOpacity = EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineOpacity", 0.8f);
            cachedShowCenterPoint = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowCenterPoint", true);
            cachedCenterPointSize = EditorPrefs.GetInt("SceneShotKit_GuideLine_CenterPointSize", 20);
            cachedSafeAreaMargin = EditorPrefs.GetFloat("SceneShotKit_GuideLine_SafeAreaMargin", 0.1f);
            cachedGridMode = EditorPrefs.GetInt("SceneShotKit_GuideLine_GridMode", 0);
            cachedLineColor = new Color(
                EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorR", 1f),
                EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorG", 1f),
                EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorB", 1f)
            );
            cachedGameViewSize = GetGameViewSize();
        }
        
        /// <summary>
        /// 清除缓存的设置
        /// </summary>
        private static void ClearCachedSettings()
        {
            cachedGuideType = -1;
            cachedGridDensity = -1;
            cachedLineThickness = -1;
            cachedLineOpacity = -1f;
            cachedShowCenterPoint = false;
            cachedCenterPointSize = -1;
            cachedSafeAreaMargin = -1f;
            cachedGridMode = -1;
            cachedLineColor = Color.clear;
            cachedGameViewSize = Vector2.zero;
        }

        /// <summary>
        /// 检查是否应该显示辅助线
        /// </summary>
        private static bool ShouldShowGuideLines()
        {
            bool showInGameView = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowInGameView", false);
            bool enabled = EditorPrefs.GetBool("SceneShotKit_GuideLine_Enabled", false);
            int guideType = EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", 0);

            return showInGameView && enabled && guideType != 0;
        }

        /// <summary>
        /// 绘制辅助线
        /// </summary>
        private static void DrawGuideLines()
        {
            if (guideLineContainer == null) return;

            guideLineContainer.Clear();

            // 获取设置
            bool showInGameView = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowInGameView", false);
            
            // 如果不在 GameView 中显示，直接返回
            if (!showInGameView) return;

            int guideType = EditorPrefs.GetInt("SceneShotKit_GuideLine_Type", 0);
            int gridDensity = EditorPrefs.GetInt("SceneShotKit_GuideLine_GridDensity", 3);
            int lineThickness = EditorPrefs.GetInt("SceneShotKit_GuideLine_LineThickness", 2);
            float lineOpacity = EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineOpacity", 0.8f);
            bool showCenterPoint = EditorPrefs.GetBool("SceneShotKit_GuideLine_ShowCenterPoint", true);
            int centerPointSize = EditorPrefs.GetInt("SceneShotKit_GuideLine_CenterPointSize", 20);
            float safeAreaMargin = EditorPrefs.GetFloat("SceneShotKit_GuideLine_SafeAreaMargin", 0.1f);
            int gridMode = EditorPrefs.GetInt("SceneShotKit_GuideLine_GridMode", 0);

            Color lineColor = new Color(
                EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorR", 1f),
                EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorG", 1f),
                EditorPrefs.GetFloat("SceneShotKit_GuideLine_LineColorB", 1f),
                lineOpacity
            );

            // 根据类型绘制不同的辅助线
            switch ((GuideLineType)guideType)
            {
                case GuideLineType.RuleOfThirds:
                    DrawRuleOfThirds(lineColor, lineThickness);
                    break;
                case GuideLineType.CenterCross:
                    DrawCenterCross(lineColor, lineThickness);
                    break;
                case GuideLineType.GoldenRatio:
                    DrawGoldenRatio(lineColor, lineThickness);
                    break;
                case GuideLineType.Diagonal:
                    DrawDiagonal(lineColor, lineThickness);
                    break;
                case GuideLineType.Grid:
                    DrawGrid(lineColor, lineThickness, gridDensity, gridMode);
                    break;
                case GuideLineType.SafeArea:
                    DrawSafeArea(lineColor, lineThickness, safeAreaMargin);
                    break;
            }

            // 绘制中心点
            if (showCenterPoint)
            {
                DrawCenterPoint(lineColor, centerPointSize);
            }
        }

        /// <summary>
        /// 创建线条元素
        /// </summary>
        private static VisualElement CreateLine(float x1, float y1, float x2, float y2, Color color, int thickness)
        {
            var line = new VisualElement();
            line.style.position = Position.Absolute;
            line.style.backgroundColor = color;

            // 计算线条位置和尺寸
            float dx = x2 - x1;
            float dy = y2 - y1;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

            line.style.left = x1;
            line.style.top = y1;
            line.style.width = length;
            line.style.height = thickness;

            // 使用 transform 旋转线条
            line.transform.rotation = Quaternion.Euler(0, 0, angle);

            return line;
        }

        /// <summary>
        /// 创建垂直线
        /// </summary>
        private static void DrawVerticalLine(float xPercent, Color color, int thickness)
        {
            var line = new VisualElement();
            line.style.position = Position.Absolute;
            line.style.left = new Length(xPercent * 100, LengthUnit.Percent);
            line.style.top = 0;
            line.style.width = thickness;
            line.style.height = new Length(100, LengthUnit.Percent);
            line.style.backgroundColor = color;
            guideLineContainer.Add(line);
        }

        /// <summary>
        /// 创建水平线
        /// </summary>
        private static void DrawHorizontalLine(float yPercent, Color color, int thickness)
        {
            var line = new VisualElement();
            line.style.position = Position.Absolute;
            line.style.left = 0;
            line.style.top = new Length(yPercent * 100, LengthUnit.Percent);
            line.style.width = new Length(100, LengthUnit.Percent);
            line.style.height = thickness;
            line.style.backgroundColor = color;
            guideLineContainer.Add(line);
        }

        private static void DrawRuleOfThirds(Color color, int thickness)
        {
            DrawVerticalLine(1f / 3f, color, thickness);
            DrawVerticalLine(2f / 3f, color, thickness);
            DrawHorizontalLine(1f / 3f, color, thickness);
            DrawHorizontalLine(2f / 3f, color, thickness);
        }

        private static void DrawCenterCross(Color color, int thickness)
        {
            DrawVerticalLine(0.5f, color, thickness);
            DrawHorizontalLine(0.5f, color, thickness);
        }

        private static void DrawGoldenRatio(Color color, int thickness)
        {
            float phi = 1.618f;
            DrawVerticalLine(1f / phi, color, thickness);
            DrawVerticalLine(1f - 1f / phi, color, thickness);
            DrawHorizontalLine(1f / phi, color, thickness);
            DrawHorizontalLine(1f - 1f / phi, color, thickness);
        }

        private static void DrawDiagonal(Color color, int thickness)
        {
            // 对角线使用绝对定位的旋转元素
            var line1 = CreateDiagonalLine(0, 0, 1, 1, color, thickness);
            var line2 = CreateDiagonalLine(0, 1, 1, 0, color, thickness);
            guideLineContainer.Add(line1);
            guideLineContainer.Add(line2);
        }

        private static VisualElement CreateDiagonalLine(float x1, float y1, float x2, float y2, Color color, int thickness)
        {
            var line = new VisualElement();
            line.style.position = Position.Absolute;
            line.style.backgroundColor = color;

            // 计算线条长度和角度
            float dx = (x2 - x1) * 100; // 百分比转实际值
            float dy = (y2 - y1) * 100;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

            // 使用百分比定位
            line.style.left = new Length(x1 * 100, LengthUnit.Percent);
            line.style.top = new Length(y1 * 100, LengthUnit.Percent);
            line.style.width = new Length(length, LengthUnit.Percent);
            line.style.height = thickness;

            // 旋转
            line.transform.rotation = Quaternion.Euler(0, 0, angle);

            return line;
        }

        private static void DrawGrid(Color color, int thickness, int density, int gridMode)
        {
            // 限制最大密度，避免性能问题
            const int MAX_DENSITY = 20;
            if (density > MAX_DENSITY) density = MAX_DENSITY;
            
            if (gridMode == 0) // Square mode
            {
                // 获取 GameView 的实际像素尺寸
                Vector2 gameViewSize = GetGameViewSize();
                float width = gameViewSize.x;
                float height = gameViewSize.y;
                
                if (width <= 0 || height <= 0) return;
                
                // 使用较小的维度来计算正方形格子的像素大小
                float minDimension = Mathf.Min(width, height);
                float stepPixels = minDimension / density;
                
                // 垂直线 - 使用像素定位
                int verticalLines = Mathf.CeilToInt(width / stepPixels);
                for (int i = 0; i <= verticalLines; i++)
                {
                    float xPos = i * stepPixels;
                    if (xPos <= width)
                    {
                        DrawVerticalLinePixels(xPos, color, thickness);
                    }
                }
                
                // 水平线 - 使用像素定位
                int horizontalLines = Mathf.CeilToInt(height / stepPixels);
                for (int i = 0; i <= horizontalLines; i++)
                {
                    float yPos = i * stepPixels;
                    if (yPos <= height)
                    {
                        DrawHorizontalLinePixels(yPos, color, thickness);
                    }
                }
            }
            else // Rectangle mode
            {
                // 长方形网格 - 简单等分
                for (int i = 0; i <= density; i++)
                {
                    float pos = (float)i / density;
                    DrawVerticalLine(pos, color, thickness);
                    DrawHorizontalLine(pos, color, thickness);
                }
            }
        }
        
        /// <summary>
        /// 创建垂直线（使用像素定位）
        /// </summary>
        private static void DrawVerticalLinePixels(float xPos, Color color, int thickness)
        {
            var line = new VisualElement();
            line.style.position = Position.Absolute;
            line.style.left = xPos;
            line.style.top = 0;
            line.style.width = thickness;
            line.style.height = new Length(100, LengthUnit.Percent);
            line.style.backgroundColor = color;
            guideLineContainer.Add(line);
        }
        
        /// <summary>
        /// 创建水平线（使用像素定位）
        /// </summary>
        private static void DrawHorizontalLinePixels(float yPos, Color color, int thickness)
        {
            var line = new VisualElement();
            line.style.position = Position.Absolute;
            line.style.left = 0;
            line.style.top = yPos;
            line.style.width = new Length(100, LengthUnit.Percent);
            line.style.height = thickness;
            line.style.backgroundColor = color;
            guideLineContainer.Add(line);
        }
        
        /// <summary>
        /// 获取 GameView 的实际像素尺寸
        /// </summary>
        private static Vector2 GetGameViewSize()
        {
            var gameView = GetActiveGameView();
            if (gameView == null) return new Vector2(1920, 1080);
            
            try
            {
                // 尝试获取 GameView 的尺寸
                var positionProperty = gameView.GetType().GetProperty("position", BindingFlags.Instance | BindingFlags.Public);
                if (positionProperty != null)
                {
                    Rect position = (Rect)positionProperty.GetValue(gameView);
                    // 减去工具栏高度（约 20px）
                    float height = position.height - 20f;
                    if (height > 0)
                    {
                        return new Vector2(position.width, height);
                    }
                }
            }
            catch (System.Exception)
            {
                // 忽略异常
            }
            
            return new Vector2(1920, 1080);
        }
        
        /// <summary>
        /// 获取 GameView 的宽高比
        /// </summary>
        private static float GetGameViewAspectRatio()
        {
            var gameView = GetActiveGameView();
            if (gameView == null) return 16f / 9f;
            
            try
            {
                // 尝试获取 GameView 的尺寸
                var positionProperty = gameView.GetType().GetProperty("position", BindingFlags.Instance | BindingFlags.Public);
                if (positionProperty != null)
                {
                    Rect position = (Rect)positionProperty.GetValue(gameView);
                    // 减去工具栏高度（约 20px）
                    float height = position.height - 20f;
                    if (height > 0)
                    {
                        return position.width / height;
                    }
                }
            }
            catch { }
            
            // 备选：使用屏幕尺寸
            return (float)Screen.width / Screen.height;
        }

        private static void DrawSafeArea(Color color, int thickness, float margin)
        {
            var rect = new VisualElement();
            rect.style.position = Position.Absolute;
            rect.style.left = new Length(margin * 100, LengthUnit.Percent);
            rect.style.top = new Length(margin * 100, LengthUnit.Percent);
            rect.style.right = new Length(margin * 100, LengthUnit.Percent);
            rect.style.bottom = new Length(margin * 100, LengthUnit.Percent);
            rect.style.borderLeftWidth = thickness;
            rect.style.borderRightWidth = thickness;
            rect.style.borderTopWidth = thickness;
            rect.style.borderBottomWidth = thickness;
            rect.style.borderLeftColor = color;
            rect.style.borderRightColor = color;
            rect.style.borderTopColor = color;
            rect.style.borderBottomColor = color;
            guideLineContainer.Add(rect);
        }

        private static void DrawCenterPoint(Color color, int size)
        {
            var point = new VisualElement();
            point.style.position = Position.Absolute;
            point.style.left = new Length(50, LengthUnit.Percent);
            point.style.top = new Length(50, LengthUnit.Percent);
            point.style.width = size;
            point.style.height = size;
            point.style.backgroundColor = color;
            point.style.borderTopLeftRadius = size / 2;
            point.style.borderTopRightRadius = size / 2;
            point.style.borderBottomLeftRadius = size / 2;
            point.style.borderBottomRightRadius = size / 2;

            // 居中
            point.style.marginLeft = -size / 2;
            point.style.marginTop = -size / 2;

            guideLineContainer.Add(point);
        }

        /// <summary>
        /// 强制刷新辅助线显示
        /// </summary>
        public static void Refresh()
        {
            UpdateOverlayVisibility();
        }
    }
}
