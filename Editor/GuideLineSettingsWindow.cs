using UnityEditor;
using UnityEngine;

namespace SceneShotKit
{
    /// <summary>
    /// 辅助线设置窗口
    /// </summary>
    public class GuideLineSettingsWindow : EditorWindow
    {
        private GuideLineSettings _settings;
        private const string PREFS_PREFIX = "SceneShotKit_GuideLine";
        private Vector2 _scrollPosition;
        
        // 预览相关
        private Texture2D _previewTexture;
        private const int PREVIEW_SIZE = 200;

        [MenuItem("Tools/SceneShot Kit/Guide Line Settings")]
        public static void ShowWindow()
        {
            var window = GetWindow<GuideLineSettingsWindow>("辅助线设置");
            window.minSize = new Vector2(350, 500);
            window.Show();
        }

        private void OnEnable()
        {
            _settings = new GuideLineSettings();
            _settings.LoadFromEditorPrefs(PREFS_PREFIX);
            
            // 创建预览纹理
            _previewTexture = new Texture2D(PREVIEW_SIZE, PREVIEW_SIZE, TextureFormat.RGBA32, false);
            UpdatePreview();
        }

        private void OnDisable()
        {
            if (_previewTexture != null)
            {
                DestroyImmediate(_previewTexture);
            }
        }

        private void OnGUI()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            
            DrawHeader();
            DrawEnableToggle();
            DrawGuideTypeSelector();
            DrawCommonSettings();
            
            // 根据类型显示特定设置
            switch (_settings.guideType)
            {
                case GuideLineType.Grid:
                    DrawGridSettings();
                    break;
                case GuideLineType.SafeArea:
                    DrawSafeAreaSettings();
                    break;
            }
            
            DrawCenterPointSettings();
            DrawScreenshotSettings();
            DrawPreview();
            DrawActionButtons();
            
            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(10);
            
            var headerStyle = new GUIStyle(EditorStyles.largeLabel)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            
            EditorGUILayout.LabelField("📐 辅助线设置", headerStyle);
            EditorGUILayout.Space(5);
            
            var subHeaderStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                fontSize = 12
            };
            EditorGUILayout.LabelField("配置截图辅助线样式和参数", subHeaderStyle);
            
            EditorGUILayout.Space(15);
            DrawHorizontalLine();
            EditorGUILayout.Space(10);
        }

        /// <summary>
        /// 绘制水平分隔线
        /// </summary>
        private void DrawHorizontalLine(float height = 1f)
        {
            Rect rect = EditorGUILayout.GetControlRect(false, height);
            EditorGUI.DrawRect(rect, new Color(0.3f, 0.3f, 0.3f));
        }

        private void DrawEnableToggle()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("启用辅助线", EditorStyles.boldLabel, GUILayout.Width(100));
            
            bool newEnabled = EditorGUILayout.Toggle(_settings.enabled, GUILayout.Width(30));
            if (newEnabled != _settings.enabled)
            {
                _settings.enabled = newEnabled;
                SaveSettings();
                SceneView.RepaintAll();
            }
            
            // 状态指示器
            var statusStyle = new GUIStyle(EditorStyles.miniLabel);
            if (_settings.enabled)
            {
                statusStyle.normal.textColor = new Color(0.2f, 0.8f, 0.4f);
                EditorGUILayout.LabelField("● 已开启", statusStyle);
            }
            else
            {
                statusStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
                EditorGUILayout.LabelField("○ 已关闭", statusStyle);
            }
            
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(10);
        }

        private void DrawGuideTypeSelector()
        {
            EditorGUILayout.LabelField("辅助线类型", EditorStyles.boldLabel);
            
            string[] typeNames = new string[]
            {
                "无",
                "三分法 (九宫格)",
                "中心十字线",
                "黄金分割",
                "对角线",
                "网格线",
                "安全区域"
            };
            
            int selectedIndex = (int)_settings.guideType;
            int newIndex = EditorGUILayout.Popup(selectedIndex, typeNames);
            
            if (newIndex != selectedIndex)
            {
                _settings.guideType = (GuideLineType)newIndex;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            
            // 显示类型说明
            string description = GetGuideTypeDescription(_settings.guideType);
            if (!string.IsNullOrEmpty(description))
            {
                EditorGUILayout.HelpBox(description, MessageType.Info);
            }
            
            EditorGUILayout.Space(10);
        }

        private string GetGuideTypeDescription(GuideLineType type)
        {
            switch (type)
            {
                case GuideLineType.None:
                    return "不显示任何辅助线。";
                case GuideLineType.RuleOfThirds:
                    return "三分法构图辅助线，将画面分为九宫格，交点为视觉焦点。适用于风景、人像等构图。";
                case GuideLineType.CenterCross:
                    return "中心十字线，标记画面正中心。适用于对称构图。";
                case GuideLineType.GoldenRatio:
                    return "黄金分割线，基于黄金比例 1:1.618 的构图参考线。";
                case GuideLineType.Diagonal:
                    return "对角线辅助线，帮助创建动态构图。";
                case GuideLineType.Grid:
                    return "可自定义密度的网格线，适用于精确对齐。";
                case GuideLineType.SafeArea:
                    return "安全区域标记，标记画面边缘的安全边距，防止重要内容被裁剪。";
                default:
                    return "";
            }
        }

        private void DrawCommonSettings()
        {
            EditorGUILayout.LabelField("线条样式", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 线条粗细
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("线条粗细", GUILayout.Width(100));
            int newThickness = EditorGUILayout.IntSlider(_settings.lineThickness, 1, 10);
            if (newThickness != _settings.lineThickness)
            {
                _settings.lineThickness = newThickness;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
            
            // 线条颜色
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("线条颜色", GUILayout.Width(100));
            Color newColor = EditorGUILayout.ColorField(_settings.lineColor);
            if (newColor != _settings.lineColor)
            {
                _settings.lineColor = newColor;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
            
            // 透明度
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("透明度", GUILayout.Width(100));
            float newOpacity = EditorGUILayout.Slider(_settings.lineOpacity, 0f, 1f);
            if (newOpacity != _settings.lineOpacity)
            {
                _settings.lineOpacity = newOpacity;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(10);
        }

        private void DrawGridSettings()
        {
            EditorGUILayout.LabelField("网格设置", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("网格密度", GUILayout.Width(100));
            int newDensity = EditorGUILayout.IntSlider(_settings.gridDensity, 2, 20);
            if (newDensity != _settings.gridDensity)
            {
                _settings.gridDensity = newDensity;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.LabelField($"将画面分为 {_settings.gridDensity}x{_settings.gridDensity} 格", EditorStyles.miniLabel);
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(10);
        }

        private void DrawSafeAreaSettings()
        {
            EditorGUILayout.LabelField("安全区域设置", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("边距比例", GUILayout.Width(100));
            float newMargin = EditorGUILayout.Slider(_settings.safeAreaMargin, 0f, 0.3f);
            if (newMargin != _settings.safeAreaMargin)
            {
                _settings.safeAreaMargin = newMargin;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
            
            int marginPercent = Mathf.RoundToInt(_settings.safeAreaMargin * 100);
            EditorGUILayout.LabelField($"边距: {marginPercent}%", EditorStyles.miniLabel);
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(10);
        }

        private void DrawCenterPointSettings()
        {
            EditorGUILayout.LabelField("中心点设置", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 显示中心点
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("显示中心点", GUILayout.Width(100));
            bool newShowCenter = EditorGUILayout.Toggle(_settings.showCenterPoint);
            if (newShowCenter != _settings.showCenterPoint)
            {
                _settings.showCenterPoint = newShowCenter;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
            
            if (_settings.showCenterPoint)
            {
                // 中心点大小
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("中心点大小", GUILayout.Width(100));
                int newSize = EditorGUILayout.IntSlider(_settings.centerPointSize, 5, 50);
                if (newSize != _settings.centerPointSize)
                {
                    _settings.centerPointSize = newSize;
                    SaveSettings();
                    UpdatePreview();
                    SceneView.RepaintAll();
                }
                EditorGUILayout.EndHorizontal();
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(10);
        }

        private void DrawScreenshotSettings()
        {
            EditorGUILayout.LabelField("截图设置", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("包含在截图中", GUILayout.Width(100));
            bool newInclude = EditorGUILayout.Toggle(_settings.includeInScreenshot);
            if (newInclude != _settings.includeInScreenshot)
            {
                _settings.includeInScreenshot = newInclude;
                SaveSettings();
            }
            EditorGUILayout.EndHorizontal();
            
            if (_settings.includeInScreenshot)
            {
                EditorGUILayout.HelpBox("辅助线将被绘制在最终截图上", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("辅助线仅在编辑器中显示，不会出现在截图中", MessageType.Info);
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(10);
        }

        private void DrawPreview()
        {
            if (_settings.guideType == GuideLineType.None || !_settings.enabled)
                return;
            
            EditorGUILayout.LabelField("预览", EditorStyles.boldLabel);
            
            // 绘制预览区域
            Rect previewRect = GUILayoutUtility.GetRect(PREVIEW_SIZE, PREVIEW_SIZE, 
                GUILayout.Width(PREVIEW_SIZE), GUILayout.Height(PREVIEW_SIZE));
            
            // 绘制背景
            EditorGUI.DrawRect(previewRect, new Color(0.2f, 0.2f, 0.2f));
            
            // 绘制预览纹理
            if (_previewTexture != null)
            {
                GUI.DrawTexture(previewRect, _previewTexture, ScaleMode.StretchToFill);
            }
            
            // 绘制边框
            Handles.BeginGUI();
            Handles.color = Color.gray;
            Handles.DrawLine(new Vector3(previewRect.x, previewRect.y), 
                new Vector3(previewRect.xMax, previewRect.y));
            Handles.DrawLine(new Vector3(previewRect.xMax, previewRect.y), 
                new Vector3(previewRect.xMax, previewRect.yMax));
            Handles.DrawLine(new Vector3(previewRect.xMax, previewRect.yMax), 
                new Vector3(previewRect.x, previewRect.yMax));
            Handles.DrawLine(new Vector3(previewRect.x, previewRect.yMax), 
                new Vector3(previewRect.x, previewRect.y));
            Handles.EndGUI();
            
            EditorGUILayout.Space(10);
        }

        private void UpdatePreview()
        {
            if (_previewTexture == null)
                return;
            
            // 清空纹理
            Color[] clearColors = new Color[PREVIEW_SIZE * PREVIEW_SIZE];
            for (int i = 0; i < clearColors.Length; i++)
            {
                clearColors[i] = new Color(0.15f, 0.15f, 0.15f);
            }
            _previewTexture.SetPixels(clearColors);
            
            // 绘制辅助线到预览纹理
            if (_settings.enabled && _settings.guideType != GuideLineType.None)
            {
                Rect previewRect = new Rect(10, 10, PREVIEW_SIZE - 20, PREVIEW_SIZE - 20);
                
                // 调整坐标系（Texture2D 的 Y 轴从底部开始）
                previewRect.y = PREVIEW_SIZE - previewRect.y - previewRect.height;
                
                GuideLineRenderer.DrawOnTexture(_previewTexture, _settings);
            }
            
            _previewTexture.Apply();
        }

        private void DrawActionButtons()
        {
            EditorGUILayout.Space(10);
            DrawHorizontalLine();
            EditorGUILayout.Space(10);
            
            EditorGUILayout.BeginHorizontal();
            
            // 重置按钮
            if (GUILayout.Button("重置为默认", GUILayout.Height(30)))
            {
                if (EditorUtility.DisplayDialog("确认重置", 
                    "确定要将所有设置重置为默认值吗？", "确定", "取消"))
                {
                    ResetToDefault();
                }
            }
            
            // 快速切换按钮
            GUI.backgroundColor = _settings.enabled ? new Color(1f, 0.5f, 0.5f) : new Color(0.5f, 1f, 0.5f);
            string toggleText = _settings.enabled ? "关闭辅助线" : "开启辅助线";
            if (GUILayout.Button(toggleText, GUILayout.Height(30), GUILayout.Width(100)))
            {
                _settings.enabled = !_settings.enabled;
                SaveSettings();
                UpdatePreview();
                SceneView.RepaintAll();
            }
            GUI.backgroundColor = Color.white;
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space(10);
        }

        private void SaveSettings()
        {
            _settings.SaveToEditorPrefs(PREFS_PREFIX);
        }

        private void ResetToDefault()
        {
            _settings = new GuideLineSettings();
            SaveSettings();
            UpdatePreview();
            SceneView.RepaintAll();
        }
    }
}
