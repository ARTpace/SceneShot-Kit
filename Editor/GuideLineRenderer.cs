using UnityEngine;
using UnityEditor;

namespace SceneShotKit
{
    /// <summary>
    /// 辅助线渲染器 - 负责在 SceneView 和 GUI 中绘制各种辅助线
    /// </summary>
    public static class GuideLineRenderer
    {
        private static Texture2D _lineTexture;
        private static Texture2D _circleTexture;
        private static Material _lineMaterial;

        /// <summary>
        /// 获取或创建线条纹理
        /// </summary>
        private static Texture2D GetLineTexture()
        {
            if (_lineTexture == null)
            {
                _lineTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _lineTexture.hideFlags = HideFlags.HideAndDontSave;
            }
            return _lineTexture;
        }

        /// <summary>
        /// 在 SceneView 中绘制辅助线
        /// </summary>
        public static void DrawInSceneView(GuideLineSettings settings, Rect viewportRect)
        {
            if (!settings.enabled || settings.guideType == GuideLineType.None)
                return;

            Handles.BeginGUI();
            
            Color lineColor = settings.GetActualLineColor();
            int thickness = settings.lineThickness;

            switch (settings.guideType)
            {
                case GuideLineType.RuleOfThirds:
                    DrawRuleOfThirds(viewportRect, lineColor, thickness);
                    break;
                case GuideLineType.CenterCross:
                    DrawCenterCross(viewportRect, lineColor, thickness);
                    break;
                case GuideLineType.GoldenRatio:
                    DrawGoldenRatio(viewportRect, lineColor, thickness);
                    break;
                case GuideLineType.Diagonal:
                    DrawDiagonal(viewportRect, lineColor, thickness);
                    break;
                case GuideLineType.Grid:
                    DrawGrid(viewportRect, lineColor, thickness, settings.gridDensity, settings.gridMode);
                    break;
                case GuideLineType.SafeArea:
                    DrawSafeArea(viewportRect, lineColor, thickness, settings.safeAreaMargin);
                    break;
            }

            // 绘制中心点
            if (settings.showCenterPoint)
            {
                DrawCenterPoint(viewportRect, lineColor, settings.centerPointSize);
            }

            Handles.EndGUI();
        }

        /// <summary>
        /// 在 Texture 上绘制辅助线（用于截图）
        /// </summary>
        public static void DrawOnTexture(Texture2D texture, GuideLineSettings settings)
        {
            if (!settings.enabled || settings.guideType == GuideLineType.None || !settings.includeInScreenshot)
                return;

            Rect rect = new Rect(0, 0, texture.width, texture.height);
            Color lineColor = settings.GetActualLineColor();
            int thickness = Mathf.Max(1, settings.lineThickness * texture.width / 1920);

            // 使用 Texture2D.SetPixels 绘制线条
            switch (settings.guideType)
            {
                case GuideLineType.RuleOfThirds:
                    DrawRuleOfThirdsOnTexture(texture, rect, lineColor, thickness);
                    break;
                case GuideLineType.CenterCross:
                    DrawCenterCrossOnTexture(texture, rect, lineColor, thickness);
                    break;
                case GuideLineType.GoldenRatio:
                    DrawGoldenRatioOnTexture(texture, rect, lineColor, thickness);
                    break;
                case GuideLineType.Diagonal:
                    DrawDiagonalOnTexture(texture, rect, lineColor, thickness);
                    break;
                case GuideLineType.Grid:
                    DrawGridOnTexture(texture, rect, lineColor, thickness, settings.gridDensity, settings.gridMode);
                    break;
                case GuideLineType.SafeArea:
                    DrawSafeAreaOnTexture(texture, rect, lineColor, thickness, settings.safeAreaMargin);
                    break;
            }

            if (settings.showCenterPoint)
            {
                int pointSize = Mathf.Max(5, settings.centerPointSize * texture.width / 1920);
                DrawCenterPointOnTexture(texture, rect, lineColor, pointSize);
            }

            texture.Apply();
        }

        #region SceneView 绘制方法

        private static void DrawRuleOfThirds(Rect rect, Color color, int thickness)
        {
            float x1 = rect.x + rect.width / 3f;
            float x2 = rect.x + rect.width * 2f / 3f;
            float y1 = rect.y + rect.height / 3f;
            float y2 = rect.y + rect.height * 2f / 3f;

            // 垂直线
            DrawLine(new Vector2(x1, rect.y), new Vector2(x1, rect.yMax), color, thickness);
            DrawLine(new Vector2(x2, rect.y), new Vector2(x2, rect.yMax), color, thickness);

            // 水平线
            DrawLine(new Vector2(rect.x, y1), new Vector2(rect.xMax, y1), color, thickness);
            DrawLine(new Vector2(rect.x, y2), new Vector2(rect.xMax, y2), color, thickness);
        }

        private static void DrawCenterCross(Rect rect, Color color, int thickness)
        {
            float centerX = rect.center.x;
            float centerY = rect.center.y;

            // 水平线
            DrawLine(new Vector2(rect.x, centerY), new Vector2(rect.xMax, centerY), color, thickness);
            // 垂直线
            DrawLine(new Vector2(centerX, rect.y), new Vector2(centerX, rect.yMax), color, thickness);
        }

        private static void DrawGoldenRatio(Rect rect, Color color, int thickness)
        {
            float phi = 1.618f;
            
            // 黄金分割点
            float x1 = rect.x + rect.width / phi;
            float x2 = rect.xMax - rect.width / phi;
            float y1 = rect.y + rect.height / phi;
            float y2 = rect.yMax - rect.height / phi;

            // 绘制黄金分割线
            DrawLine(new Vector2(x1, rect.y), new Vector2(x1, rect.yMax), color, thickness);
            DrawLine(new Vector2(x2, rect.y), new Vector2(x2, rect.yMax), color, thickness);
            DrawLine(new Vector2(rect.x, y1), new Vector2(rect.xMax, y1), color, thickness);
            DrawLine(new Vector2(rect.x, y2), new Vector2(rect.xMax, y2), color, thickness);

            // 绘制黄金螺旋的关键点连线
            DrawLine(new Vector2(x1, y1), new Vector2(x2, y2), color, thickness);
            DrawLine(new Vector2(x1, y2), new Vector2(x2, y1), color, thickness);
        }

        private static void DrawDiagonal(Rect rect, Color color, int thickness)
        {
            // 主对角线
            DrawLine(new Vector2(rect.x, rect.y), new Vector2(rect.xMax, rect.yMax), color, thickness);
            // 副对角线
            DrawLine(new Vector2(rect.x, rect.yMax), new Vector2(rect.xMax, rect.y), color, thickness);
        }

        private static void DrawGrid(Rect rect, Color color, int thickness, int density, GridMode gridMode = GridMode.Square)
        {
            // 限制最大密度，避免性能问题
            const int MAX_DENSITY = 20;
            if (density > MAX_DENSITY) density = MAX_DENSITY;
            
            if (gridMode == GridMode.Square)
            {
                // 使用宽高中较小值来计算步长，确保格子是正方形
                float minDimension = Mathf.Min(rect.width, rect.height);
                float step = minDimension / density;

                // 垂直线 - 铺满整个宽度
                float startX = rect.x;
                float endX = rect.xMax;
                int verticalLines = Mathf.CeilToInt(rect.width / step);
                
                for (int i = 0; i <= verticalLines; i++)
                {
                    float x = startX + step * i;
                    if (x <= endX)
                    {
                        DrawLine(new Vector2(x, rect.y), new Vector2(x, rect.yMax), color, thickness);
                    }
                }

                // 水平线 - 铺满整个高度
                float startY = rect.y;
                float endY = rect.yMax;
                int horizontalLines = Mathf.CeilToInt(rect.height / step);
                
                for (int i = 0; i <= horizontalLines; i++)
                {
                    float y = startY + step * i;
                    if (y <= endY)
                    {
                        DrawLine(new Vector2(rect.x, y), new Vector2(rect.xMax, y), color, thickness);
                    }
                }
            }
            else // Rectangle mode
            {
                // 长方形网格 - 分别计算水平和垂直步长
                float stepX = rect.width / density;
                float stepY = rect.height / density;

                // 垂直线
                for (int i = 0; i <= density; i++)
                {
                    float x = rect.x + stepX * i;
                    DrawLine(new Vector2(x, rect.y), new Vector2(x, rect.yMax), color, thickness);
                }

                // 水平线
                for (int i = 0; i <= density; i++)
                {
                    float y = rect.y + stepY * i;
                    DrawLine(new Vector2(rect.x, y), new Vector2(rect.xMax, y), color, thickness);
                }
            }
        }

        private static void DrawSafeArea(Rect rect, Color color, int thickness, float margin)
        {
            float marginX = rect.width * margin;
            float marginY = rect.height * margin;

            Rect safeRect = new Rect(
                rect.x + marginX,
                rect.y + marginY,
                rect.width - marginX * 2,
                rect.height - marginY * 2
            );

            // 绘制安全区域边框
            DrawRect(safeRect, color, thickness);
        }

        private static void DrawCenterPoint(Rect rect, Color color, int size)
        {
            Vector2 center = rect.center;
            float halfSize = size / 2f;

            // 绘制十字中心点
            DrawLine(new Vector2(center.x - halfSize, center.y), new Vector2(center.x + halfSize, center.y), color, 3);
            DrawLine(new Vector2(center.x, center.y - halfSize), new Vector2(center.x, center.y + halfSize), color, 3);
        }

        private static void DrawLine(Vector2 start, Vector2 end, Color color, int thickness)
        {
            Handles.color = color;
            
            if (thickness <= 1)
            {
                Handles.DrawLine(start, end);
            }
            else
            {
                // 使用 DrawAAPolyLine 绘制抗锯齿粗线，性能更好
                Vector3[] points = new Vector3[2];
                points[0] = new Vector3(start.x, start.y, 0);
                points[1] = new Vector3(end.x, end.y, 0);
                Handles.DrawAAPolyLine(thickness, points);
            }
        }

        private static void DrawRect(Rect rect, Color color, int thickness)
        {
            // 上边框
            DrawLine(new Vector2(rect.x, rect.y), new Vector2(rect.xMax, rect.y), color, thickness);
            // 下边框
            DrawLine(new Vector2(rect.x, rect.yMax), new Vector2(rect.xMax, rect.yMax), color, thickness);
            // 左边框
            DrawLine(new Vector2(rect.x, rect.y), new Vector2(rect.x, rect.yMax), color, thickness);
            // 右边框
            DrawLine(new Vector2(rect.xMax, rect.y), new Vector2(rect.xMax, rect.yMax), color, thickness);
        }

        #endregion

        #region Texture 绘制方法

        private static void DrawRuleOfThirdsOnTexture(Texture2D texture, Rect rect, Color color, int thickness)
        {
            int x1 = (int)(rect.x + rect.width / 3f);
            int x2 = (int)(rect.x + rect.width * 2f / 3f);
            int y1 = (int)(rect.y + rect.height / 3f);
            int y2 = (int)(rect.y + rect.height * 2f / 3f);

            DrawVerticalLineOnTexture(texture, x1, (int)rect.y, (int)rect.yMax, color, thickness);
            DrawVerticalLineOnTexture(texture, x2, (int)rect.y, (int)rect.yMax, color, thickness);
            DrawHorizontalLineOnTexture(texture, y1, (int)rect.x, (int)rect.xMax, color, thickness);
            DrawHorizontalLineOnTexture(texture, y2, (int)rect.x, (int)rect.xMax, color, thickness);
        }

        private static void DrawCenterCrossOnTexture(Texture2D texture, Rect rect, Color color, int thickness)
        {
            int centerX = (int)rect.center.x;
            int centerY = (int)rect.center.y;

            DrawHorizontalLineOnTexture(texture, centerY, (int)rect.x, (int)rect.xMax, color, thickness);
            DrawVerticalLineOnTexture(texture, centerX, (int)rect.y, (int)rect.yMax, color, thickness);
        }

        private static void DrawGoldenRatioOnTexture(Texture2D texture, Rect rect, Color color, int thickness)
        {
            float phi = 1.618f;
            
            int x1 = (int)(rect.x + rect.width / phi);
            int x2 = (int)(rect.xMax - rect.width / phi);
            int y1 = (int)(rect.y + rect.height / phi);
            int y2 = (int)(rect.yMax - rect.height / phi);

            DrawVerticalLineOnTexture(texture, x1, (int)rect.y, (int)rect.yMax, color, thickness);
            DrawVerticalLineOnTexture(texture, x2, (int)rect.y, (int)rect.yMax, color, thickness);
            DrawHorizontalLineOnTexture(texture, y1, (int)rect.x, (int)rect.xMax, color, thickness);
            DrawHorizontalLineOnTexture(texture, y2, (int)rect.x, (int)rect.xMax, color, thickness);
        }

        private static void DrawDiagonalOnTexture(Texture2D texture, Rect rect, Color color, int thickness)
        {
            DrawLineOnTexture(texture, (int)rect.x, (int)rect.y, (int)rect.xMax, (int)rect.yMax, color, thickness);
            DrawLineOnTexture(texture, (int)rect.x, (int)rect.yMax, (int)rect.xMax, (int)rect.y, color, thickness);
        }

        private static void DrawGridOnTexture(Texture2D texture, Rect rect, Color color, int thickness, int density, GridMode gridMode = GridMode.Square)
        {
            if (gridMode == GridMode.Square)
            {
                // 使用宽高中较小值来计算步长，确保格子是正方形
                float minDimension = Mathf.Min(rect.width, rect.height);
                float step = minDimension / density;

                // 垂直线 - 铺满整个宽度
                int verticalLines = Mathf.CeilToInt(rect.width / step);
                for (int i = 0; i <= verticalLines; i++)
                {
                    int x = (int)(rect.x + step * i);
                    if (x <= rect.xMax)
                    {
                        DrawVerticalLineOnTexture(texture, x, (int)rect.y, (int)rect.yMax, color, thickness);
                    }
                }

                // 水平线 - 铺满整个高度
                int horizontalLines = Mathf.CeilToInt(rect.height / step);
                for (int i = 0; i <= horizontalLines; i++)
                {
                    int y = (int)(rect.y + step * i);
                    if (y <= rect.yMax)
                    {
                        DrawHorizontalLineOnTexture(texture, y, (int)rect.x, (int)rect.xMax, color, thickness);
                    }
                }
            }
            else // Rectangle mode
            {
                // 长方形网格 - 分别计算水平和垂直步长
                float stepX = rect.width / density;
                float stepY = rect.height / density;

                // 垂直线
                for (int i = 0; i <= density; i++)
                {
                    int x = (int)(rect.x + stepX * i);
                    DrawVerticalLineOnTexture(texture, x, (int)rect.y, (int)rect.yMax, color, thickness);
                }

                // 水平线
                for (int i = 0; i <= density; i++)
                {
                    int y = (int)(rect.y + stepY * i);
                    DrawHorizontalLineOnTexture(texture, y, (int)rect.x, (int)rect.xMax, color, thickness);
                }
            }
        }

        private static void DrawSafeAreaOnTexture(Texture2D texture, Rect rect, Color color, int thickness, float margin)
        {
            float marginX = rect.width * margin;
            float marginY = rect.height * margin;

            int x = (int)(rect.x + marginX);
            int y = (int)(rect.y + marginY);
            int w = (int)(rect.width - marginX * 2);
            int h = (int)(rect.height - marginY * 2);

            // 绘制矩形边框
            DrawHorizontalLineOnTexture(texture, y, x, x + w, color, thickness);
            DrawHorizontalLineOnTexture(texture, y + h, x, x + w, color, thickness);
            DrawVerticalLineOnTexture(texture, x, y, y + h, color, thickness);
            DrawVerticalLineOnTexture(texture, x + w, y, y + h, color, thickness);
        }

        private static void DrawCenterPointOnTexture(Texture2D texture, Rect rect, Color color, int size)
        {
            int centerX = (int)rect.center.x;
            int centerY = (int)rect.center.y;
            int halfSize = size / 2;

            DrawHorizontalLineOnTexture(texture, centerY, centerX - halfSize, centerX + halfSize, color, 3);
            DrawVerticalLineOnTexture(texture, centerX, centerY - halfSize, centerY + halfSize, color, 3);
        }

        private static void DrawHorizontalLineOnTexture(Texture2D texture, int y, int x1, int x2, Color color, int thickness)
        {
            int halfThickness = thickness / 2;
            for (int x = x1; x <= x2; x++)
            {
                for (int t = -halfThickness; t <= halfThickness; t++)
                {
                    int py = y + t;
                    if (py >= 0 && py < texture.height && x >= 0 && x < texture.width)
                    {
                        texture.SetPixel(x, py, color);
                    }
                }
            }
        }

        private static void DrawVerticalLineOnTexture(Texture2D texture, int x, int y1, int y2, Color color, int thickness)
        {
            int halfThickness = thickness / 2;
            for (int y = y1; y <= y2; y++)
            {
                for (int t = -halfThickness; t <= halfThickness; t++)
                {
                    int px = x + t;
                    if (px >= 0 && px < texture.width && y >= 0 && y < texture.height)
                    {
                        texture.SetPixel(px, y, color);
                    }
                }
            }
        }

        private static void DrawLineOnTexture(Texture2D texture, int x1, int y1, int x2, int y2, Color color, int thickness)
        {
            int dx = Mathf.Abs(x2 - x1);
            int dy = Mathf.Abs(y2 - y1);
            int sx = x1 < x2 ? 1 : -1;
            int sy = y1 < y2 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                // 绘制粗线
                int halfThickness = thickness / 2;
                for (int tx = -halfThickness; tx <= halfThickness; tx++)
                {
                    for (int ty = -halfThickness; ty <= halfThickness; ty++)
                    {
                        int px = x1 + tx;
                        int py = y1 + ty;
                        if (px >= 0 && px < texture.width && py >= 0 && py < texture.height)
                        {
                            texture.SetPixel(px, py, color);
                        }
                    }
                }

                if (x1 == x2 && y1 == y2) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x1 += sx; }
                if (e2 < dx) { err += dx; y1 += sy; }
            }
        }

        #endregion
    }
}
