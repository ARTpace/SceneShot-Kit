using UnityEngine;

namespace SceneShotKit
{
public class GameViewFreeCameraController : MonoBehaviour
{
    private SimpleCameraController cameraController;
    private Camera mainCamera;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isFreeCamActive = false;

    // 用于管理可能冲突的组件
    private MonoBehaviour[] disabledComponents;

    // UI状态变量
    private bool isPanelExpanded = false;
    private GUIStyle labelStyle, boxStyle, buttonStyle;
    private float deltaTime = 0.0f;

    // 静态实例，方便从编辑器脚本访问
    public static GameViewFreeCameraController Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            mainCamera = Camera.main;
            DontDestroyOnLoad(gameObject); // 确保在播放模式下切换场景时控制器不会被销毁
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public bool IsFreeCamActive()
    {
        return isFreeCamActive;
    }

    public void ToggleFreeCam()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogWarning("主相机未找到，无法切换自由相机模式。");
                return;
            }
        }

        isFreeCamActive = !isFreeCamActive;

        if (isFreeCamActive)
        {
            EnableFreeCam();
        }
        else
        {
            DisableFreeCam();
        }
    }

    public void EnableFreeCam()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("无法找到主相机，请确保场景中有一个 tagged 为 MainCamera 的相机。");
            return;
        }

        Debug.Log($"找到主相机: {mainCamera.name}");
        isFreeCamActive = true;
        originalPosition = mainCamera.transform.position;
        originalRotation = mainCamera.transform.rotation;

        // 禁用可能冲突的组件
        DisableConflictingComponents();

        cameraController = mainCamera.GetComponent<SimpleCameraController>();
        if (cameraController == null)
        {
            cameraController = mainCamera.gameObject.AddComponent<SimpleCameraController>();
            Debug.Log("已添加 SimpleCameraController 组件");
        }
        cameraController.enabled = true;
        Debug.Log("自由相机模式已激活。使用 WASD 移动，E/Q 上下，右键拖动旋转视角。");
    }

    public void DisableFreeCam()
    {
        if (mainCamera == null) return;

        isFreeCamActive = false;
        
        if (cameraController != null)
        {
            cameraController.enabled = false;
        }
        
        // 恢复相机位置
        mainCamera.transform.position = originalPosition;
        mainCamera.transform.rotation = originalRotation;
        
        // 重新启用之前禁用的组件
        RestoreConflictingComponents();
        
        Debug.Log("自由相机模式已停用。");
    }

    private void DisableConflictingComponents()
    {
        if (mainCamera == null) return;

        // 查找可能冲突的组件类型
        var conflictingComponentTypes = new System.Type[]
        {
            // Cinemachine相关组件
            System.Type.GetType("Cinemachine.CinemachineBrain, Cinemachine"),
            System.Type.GetType("Cinemachine.CinemachineVirtualCamera, Cinemachine"),
            System.Type.GetType("Cinemachine.CinemachineFreeLook, Cinemachine"),
            
            // 其他可能的相机控制脚本
            System.Type.GetType("UnityStandardAssets.Characters.FirstPerson.FirstPersonController"),
            System.Type.GetType("UnityStandardAssets.Characters.FirstPerson.MouseLook"),
        };

        var componentsToDisable = new System.Collections.Generic.List<MonoBehaviour>();
        
        foreach (var componentType in conflictingComponentTypes)
        {
            if (componentType != null)
            {
                var components = mainCamera.GetComponents(componentType);
                foreach (var component in components)
                {
                    var monoBehaviour = component as MonoBehaviour;
                    if (monoBehaviour != null && monoBehaviour.enabled)
                    {
                        componentsToDisable.Add(monoBehaviour);
                        monoBehaviour.enabled = false;
                        Debug.Log($"临时禁用组件: {componentType.Name}");
                    }
                }
            }
        }

        disabledComponents = componentsToDisable.ToArray();
    }

    private void RestoreConflictingComponents()
    {
        if (disabledComponents != null)
        {
            foreach (var component in disabledComponents)
            {
                if (component != null)
                {
                    component.enabled = true;
                    Debug.Log($"重新启用组件: {component.GetType().Name}");
                }
            }
            disabledComponents = null;
        }
    }

    void OnGUI()
    {
        if (!isFreeCamActive || mainCamera == null)
        {
            return;
        }

        // 初始化样式，避免每帧都创建
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30, // 再次增大字号
                normal = { textColor = Color.white }
            };
            boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = Texture2D.whiteTexture }
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20 // 增大按钮字号
            };
        }

        // 平滑计算FPS
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
        float fps = 1.0f / deltaTime;

        // --- UI绘制 ---
        int padding = 10;
        Rect panelRect;
        string toggleButtonText = isPanelExpanded ? "[-] 参数" : "[+] 参数";

        if (isPanelExpanded)
        {
            // --- 展开视图 ---
            panelRect = new Rect(padding, padding, 400, 400); // 增大面板尺寸
            GUI.backgroundColor = new Color(0, 0, 0, 0.3f);
            GUI.Box(panelRect, GUIContent.none, boxStyle);

            // 在展开面板内绘制收起按钮
            if (GUI.Button(new Rect(panelRect.x + padding, panelRect.y + padding, 160, 30), toggleButtonText, buttonStyle))
            {
                isPanelExpanded = !isPanelExpanded;
            }

            // 获取并格式化参数
            float speed = cameraController != null ? cameraController.CurrentSpeed : 0f;
            float fov = mainCamera.fieldOfView;
            Vector3 position = mainCamera.transform.position;

            string statsText = $"速度: {speed:F2} m/s\n" +
                               $"FOV: {fov:F1}\n" +
                               $"帧率: {fps:F0} FPS\n" +
                               $"位置: {position.x:F1}, {position.y:F1}, {position.z:F1}\n";

#if UNITY_EDITOR
            long batches = UnityEditor.UnityStats.batches;
            long verts = UnityEditor.UnityStats.vertices;
            statsText += $"批次: {batches}\n" +
                         $"顶点数: {verts}";
#endif

            // 在按钮下方显示参数文本
            GUI.Label(new Rect(panelRect.x + padding, panelRect.y + 50, panelRect.width - padding * 2, panelRect.height - 60), statsText, labelStyle);
        }
        else
        {
            // --- 折叠视图 ---
            panelRect = new Rect(padding, padding, 130, 45); // 增大折叠按钮尺寸
            GUI.backgroundColor = new Color(0, 0, 0, 0.6f);
            GUI.Box(panelRect, GUIContent.none, boxStyle);
            
            // 绘制展开按钮
            if (GUI.Button(new Rect(panelRect.x + 5, panelRect.y + 5, panelRect.width - 10, panelRect.height - 10), toggleButtonText, buttonStyle))
            {
                isPanelExpanded = !isPanelExpanded;
            }
        }
    }
}


}