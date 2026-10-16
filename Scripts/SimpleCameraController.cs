using UnityEngine;
namespace SceneShotKit
{
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SimpleCameraController : MonoBehaviour
{
    #region 相机状态
    /// <summary>
    /// 相机状态
    /// </summary>
    class CameraState
    {
        public float yaw;
        public float pitch;
        public float roll;
        public float x;
        public float y;
        public float z;

        public void SetFromTransform(Transform t)
        {
            pitch = t.eulerAngles.x;
            yaw = t.eulerAngles.y;
            roll = t.eulerAngles.z;
            x = t.position.x;
            y = t.position.y;
            z = t.position.z;
        }

        public void Translate(Vector3 translation)
        {
            Vector3 rotatedTranslation = Quaternion.Euler(pitch, yaw, roll) * translation;

            x += rotatedTranslation.x;
            y += rotatedTranslation.y;
            z += rotatedTranslation.z;
        }

        public void LerpTowards(CameraState target, float positionLerpPct, float rotationLerpPct)
        {
            yaw = Mathf.Lerp(yaw, target.yaw, rotationLerpPct);
            pitch = Mathf.Lerp(pitch, target.pitch, rotationLerpPct);
            roll = Mathf.Lerp(roll, target.roll, rotationLerpPct);
            
            x = Mathf.Lerp(x, target.x, positionLerpPct);
            y = Mathf.Lerp(y, target.y, positionLerpPct);
            z = Mathf.Lerp(z, target.z, positionLerpPct);
        }

        public void UpdateTransform(Transform t)
        {
            t.eulerAngles = new Vector3(pitch, yaw, roll);
            t.position = new Vector3(x, y, z);
        }
    }
    #endregion

    CameraState m_TargetCameraState = new CameraState();
    CameraState m_InterpolatingCameraState = new CameraState();

    [Header("Movement Settings 移动设置")]
    [Tooltip("Exponential boost factor on translation, controllable by mouse wheel. 平移的指数增强因子，可通过鼠标滚轮控制。")]
    public float boost = 1.0f;

    [Tooltip("Time it takes to interpolate camera position 99% of the way to the target. 将相机位置插值到目标位置99%所需的时间。"), Range(0.001f, 1f)]
    public float positionLerpTime = 0.2f;

    [Header("Rotation Settings 旋转设定")]
    [Tooltip("Mouse sensitivity multiplier. 鼠标灵敏度倍数。"), Range(0.1f, 5.0f)]
    public float mouseSensitivity = 1.5f;

    [Tooltip("Time it takes to interpolate camera rotation 99% of the way to the target. 插值相机旋转99%到目标所需的时间。"), Range(0.001f, 1f)]
    public float rotationLerpTime = 0.01f;

    [Tooltip("Whether or not to invert our Y axis for mouse input to rotation. 是否将鼠标输入的Y轴反转为旋转。")]
    public bool invertY = false;

    [Header("Speed Settings 速度设置")]
    [Tooltip("Normal movement speed. 正常移动速度。"), Range(1.0f, 20.0f)]
    public float normalSpeed = 5.0f;

    [Tooltip("Sprint speed multiplier. 冲刺速度倍数。"), Range(2.0f, 10.0f)]
    public float sprintMultiplier = 3.0f;

    [Tooltip("Speed transition time. 速度切换时间。"), Range(0.1f, 2.0f)]
    public float speedTransitionTime = 0.5f;

    [Header("FOV Settings 视野设置")]
    [Tooltip("Sensitivity of the field of view adjustment. 视野调整的灵敏度。"), Range(0.1f, 5.0f)]
    public float fovSensitivity = 1.0f;
    [Tooltip("Minimum field of view. 最小视野。"), Range(1f, 179f)]
    public float minFov = 10f;
    [Tooltip("Maximum field of view. 最大视野。"), Range(1f, 179f)]
    public float maxFov = 90f;
    [Tooltip("Time it takes to interpolate FOV to the target value. 插值FOV到目标值所需的时间。"), Range(0.001f, 1f)]
    public float fovLerpTime = 0.1f;

    [Header("UI Settings UI设置")]
    [Tooltip("Whether to show the controls help text. 是否显示操作提示。")]
    public bool showHelpText = true;
    [Tooltip("Time in seconds to display the help text. 提示文本显示时间（秒）。")]
    public float helpTextDisplayTime = 7.0f;

    private float helpTextTimer;
    private GUIStyle helpTextStyle;
    private Camera m_Camera;
    private float m_TargetFov;

    // 新输入系统的输入动作
#if ENABLE_INPUT_SYSTEM
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction sprintAction;
    private InputAction scrollAction;
    private InputAction exitAction;
    private InputAction rightClickAction;
    private InputAction upAction;
    private InputAction downAction;
    private InputAction fovModifierAction;
#endif

    // 平滑加速相关变量
    private float currentSpeedMultiplier = 1.0f;
    private float targetSpeedMultiplier = 1.0f;

    public float CurrentSpeed { get; private set; }

    void OnEnable()
    {
        m_TargetCameraState.SetFromTransform(transform);
        m_InterpolatingCameraState.SetFromTransform(transform);
        
        m_Camera = GetComponent<Camera>();
        if (m_Camera != null)
        {
            m_TargetFov = m_Camera.fieldOfView;
        }

        // 创建输入动作
#if ENABLE_INPUT_SYSTEM
        SetupInputActions();
        EnableInputActions();
        Debug.Log("SimpleCameraController: 新输入系统已启用");
#else
        Debug.Log("SimpleCameraController: 使用传统输入系统");
#endif

        helpTextTimer = helpTextDisplayTime;
    }
    
    void OnDisable()
    {
#if ENABLE_INPUT_SYSTEM
        DisableInputActions();
#endif
    }
    
#if ENABLE_INPUT_SYSTEM
    void SetupInputActions()
    {
        // 移动输入 (WASD)
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
            
        // 垂直移动
        upAction = new InputAction("Up", InputActionType.Button, binding: "<Keyboard>/e");
        downAction = new InputAction("Down", InputActionType.Button, binding: "<Keyboard>/q");
        
        // 鼠标查看
        lookAction = new InputAction("Look", InputActionType.Value, binding: "<Mouse>/delta");
        
        // 冲刺
        sprintAction = new InputAction("Sprint", InputActionType.Button, binding: "<Keyboard>/leftShift");
        
        // 鼠标滚轮
        scrollAction = new InputAction("Scroll", InputActionType.Value, binding: "<Mouse>/scroll/y");
        
        // 退出
        exitAction = new InputAction("Exit", InputActionType.Button, binding: "<Keyboard>/escape");
        
        // 右键点击
        rightClickAction = new InputAction("RightClick", InputActionType.Button, binding: "<Mouse>/rightButton");
        
        // FOV 修改键
        fovModifierAction = new InputAction("FovModifier", InputActionType.Button, binding: "<Keyboard>/leftCtrl");
    }
    
    void EnableInputActions()
    {
        moveAction?.Enable();
        lookAction?.Enable();
        sprintAction?.Enable();
        scrollAction?.Enable();
        exitAction?.Enable();
        rightClickAction?.Enable();
        upAction?.Enable();
        downAction?.Enable();
        fovModifierAction?.Enable();
    }
    
    void DisableInputActions()
    {
        fovModifierAction?.Disable();
        moveAction?.Disable();
        lookAction?.Disable();
        sprintAction?.Disable();
        scrollAction?.Disable();
        exitAction?.Disable();
        rightClickAction?.Disable();
        upAction?.Disable();
        downAction?.Disable();
    }
#endif
    
    Vector3 GetInputTranslationDirection()
    {
        Vector3 direction = Vector3.zero;
        
#if ENABLE_INPUT_SYSTEM
        // 获取WASD输入
        if (moveAction != null)
        {
            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            direction.x = moveInput.x; // A/D
            direction.z = moveInput.y; // W/S
        }
        
        // 获取QE输入（上下移动）
        if (upAction != null && upAction.IsPressed())
            direction.y += 1f;
        if (downAction != null && downAction.IsPressed())
            direction.y -= 1f;
#else
        // 使用传统输入系统
        if (Input.GetKey(KeyCode.W))
            direction.z += 1f;
        if (Input.GetKey(KeyCode.S))
            direction.z -= 1f;
        if (Input.GetKey(KeyCode.A))
            direction.x -= 1f;
        if (Input.GetKey(KeyCode.D))
            direction.x += 1f;
        if (Input.GetKey(KeyCode.E))
            direction.y += 1f;
        if (Input.GetKey(KeyCode.Q))
            direction.y -= 1f;
#endif
        
        return direction;
    }
    
    void Update()
    {
        if (helpTextTimer > 0)
        {
            helpTextTimer -= Time.deltaTime;
        }
        
        Vector3 translation = Vector3.zero;

        // 退出游戏功能
#if ENABLE_INPUT_SYSTEM
        if (exitAction != null && exitAction.WasPressedThisFrame())
#else
        if (Input.GetKeyDown(KeyCode.Escape))
#endif
        {
            Application.Quit();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; 
            #endif
        }

        // 鼠标右键控制
#if ENABLE_INPUT_SYSTEM
        if (rightClickAction != null)
        {
            if (rightClickAction.WasPressedThisFrame())
            {
                Cursor.lockState = CursorLockMode.Locked;
            }

            if (rightClickAction.WasReleasedThisFrame())
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }
#else
        if (Input.GetMouseButtonDown(1))
        {
            Cursor.lockState = CursorLockMode.Locked;
        }

        if (Input.GetMouseButtonUp(1))
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
#endif

        // 旋转控制 - 调整了灵敏度
#if ENABLE_INPUT_SYSTEM
        if (rightClickAction != null && rightClickAction.IsPressed() && lookAction != null)
        {
            Vector2 lookInput = lookAction.ReadValue<Vector2>();
            var mouseMovement = new Vector2(lookInput.x, lookInput.y * (invertY ? 1 : -1));
            
            // 降低基础灵敏度并应用用户设置的灵敏度
            float sensitivity = mouseSensitivity * 0.02f; // 大幅降低基础灵敏度
            
            m_TargetCameraState.yaw += mouseMovement.x * sensitivity;
            m_TargetCameraState.pitch += mouseMovement.y * sensitivity;
            
            // 限制俯仰角度，防止翻转
            m_TargetCameraState.pitch = Mathf.Clamp(m_TargetCameraState.pitch, -90f, 90f);
        }
#else
        if (Input.GetMouseButton(1))
        {
            var mouseMovement = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y") * (invertY ? 1 : -1));
            
            // 降低基础灵敏度并应用用户设置的灵敏度
            float sensitivity = mouseSensitivity * 0.5f; // 调整传统输入系统的灵敏度
            
            m_TargetCameraState.yaw += mouseMovement.x * sensitivity;
            m_TargetCameraState.pitch += mouseMovement.y * sensitivity;
            
            // 限制俯仰角度，防止翻转
            m_TargetCameraState.pitch = Mathf.Clamp(m_TargetCameraState.pitch, -90f, 90f);
        }
#endif
        
        // 平滑加速处理
#if ENABLE_INPUT_SYSTEM
        targetSpeedMultiplier = (sprintAction != null && sprintAction.IsPressed()) ? sprintMultiplier : 1.0f;
#else
        targetSpeedMultiplier = Input.GetKey(KeyCode.LeftShift) ? sprintMultiplier : 1.0f;
#endif
        currentSpeedMultiplier = Mathf.Lerp(currentSpeedMultiplier, targetSpeedMultiplier, Time.deltaTime / speedTransitionTime);
        
        // 移动控制
        translation = GetInputTranslationDirection() * Time.deltaTime * normalSpeed * currentSpeedMultiplier;

        // 鼠标滚轮控制
#if ENABLE_INPUT_SYSTEM
        float scrollInput = scrollAction != null ? scrollAction.ReadValue<float>() : 0f;
        if (scrollInput != 0) // 仅在有滚动输入时处理
        {
            if (fovModifierAction != null && fovModifierAction.IsPressed())
            {
                // 调整目标FOV
                // 使用Sign获取滚动方向，确保每次调整都是一个固定的步长
                float fovAdjustment = -Mathf.Sign(scrollInput) * fovSensitivity;
                m_TargetFov = Mathf.Clamp(m_TargetFov + fovAdjustment, minFov, maxFov);
            }
            else
            {
                // 调整移动速度 (boost)
                boost += scrollInput * 0.001f;
                boost = Mathf.Clamp(boost, 0.1f, 10.0f);
            }
        }
#else
        float scrollInput = Input.GetAxis("Mouse ScrollWheel");
        if (scrollInput != 0) // 仅在有滚动输入时处理
        {
            if (Input.GetKey(KeyCode.LeftControl))
            {
                // 调整目标FOV
                // 使用Sign获取滚动方向，确保每次调整都是一个固定的步长
                float fovAdjustment = -Mathf.Sign(scrollInput) * fovSensitivity;
                m_TargetFov = Mathf.Clamp(m_TargetFov + fovAdjustment, minFov, maxFov);
            }
            else
            {
                // 调整移动速度 (boost)
                boost += scrollInput * 0.1f;
                boost = Mathf.Clamp(boost, 0.1f, 10.0f);
            }
        }
#endif
        
        translation *= Mathf.Pow(2.0f, boost);

        // 计算当前速度
        CurrentSpeed = Time.deltaTime > 0 ? translation.magnitude / Time.deltaTime : 0;

        m_TargetCameraState.Translate(translation);

        // Framerate-independent interpolation 帧率无关插值
        var positionLerpPct = 1f - Mathf.Exp((Mathf.Log(1f - 0.99f) / positionLerpTime) * Time.deltaTime);
        var rotationLerpPct = 1f - Mathf.Exp((Mathf.Log(1f - 0.99f) / rotationLerpTime) * Time.deltaTime);
        m_InterpolatingCameraState.LerpTowards(m_TargetCameraState, positionLerpPct, rotationLerpPct);

        m_InterpolatingCameraState.UpdateTransform(transform);

        // 平滑更新FOV
        if (m_Camera != null && Mathf.Abs(m_Camera.fieldOfView - m_TargetFov) > 0.01f)
        {
            var fovLerpPct = 1f - Mathf.Exp((Mathf.Log(1f - 0.99f) / fovLerpTime) * Time.deltaTime);
            m_Camera.fieldOfView = Mathf.Lerp(m_Camera.fieldOfView, m_TargetFov, fovLerpPct);
        }
    }

    void OnGUI()
    {
        if (showHelpText && helpTextTimer > 0)
        {
            if (helpTextStyle == null)
            {
                helpTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    normal = { textColor = Color.white },
                    alignment = TextAnchor.LowerLeft
                };
            }

            const string helpText = "WASD: 移动 | E/Q: 上/下 | Shift: 加速 | 右键: 环顾 | 滚轮: 调速 | Ctrl+滚轮: 调焦距";
            
            // 在屏幕左下角绘制，留出一些边距
            GUI.Label(new Rect(15, Screen.height - 35, 800, 25), helpText, helpTextStyle);
        }
    }
}


}