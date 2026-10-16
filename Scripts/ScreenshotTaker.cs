// File: Assets/Scripts/ScreenshotTaker.cs
using UnityEngine;
namespace SceneShotKit
{
#if UNITY_EDITOR
using UnityEditor;
#endif
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using System.IO;
using System.Collections; // For IEnumerator

public class ScreenshotTaker : MonoBehaviour
{
    // 用于通知编辑器图片已保存，以便刷新相册
    public delegate void OnScreenshotTaken(string filePath);
    public static event OnScreenshotTaken OnScreenshotSaved;

#if ENABLE_INPUT_SYSTEM
    private InputAction screenshotAction;
#endif

    void OnEnable()
    {
#if ENABLE_INPUT_SYSTEM
        // 创建F12截图输入动作
        screenshotAction = new InputAction("Screenshot", InputActionType.Button, binding: "<Keyboard>/f12");
        screenshotAction.Enable();
#endif
    }

    void OnDisable()
    {
#if ENABLE_INPUT_SYSTEM
        screenshotAction?.Disable();
#endif
    }

    // 添加Update方法来检测按键输入
    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        // 当按下F12键时截图
        if (screenshotAction.WasPressedThisFrame())
        {
            TakeScreenshot();
        }
#else
        // 使用传统输入系统检测F12键
        if (Input.GetKeyDown(KeyCode.F12))
        {
            TakeScreenshot();
        }
#endif
    }

    /// <summary>
    /// 截取当前屏幕的截图并保存为PNG文件。
    /// </summary>
    public void TakeScreenshot()
    {
        StartCoroutine(CaptureAndSaveScreenshot());
    }

    private IEnumerator CaptureAndSaveScreenshot()
    {
        // 等待帧结束，确保渲染完成
        yield return new WaitForEndOfFrame();

        // 确保截图保存目录存在
        string folderPath = GetScreenshotFolderPath();
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        // 生成唯一的文件名
        string fileName = "Screenshot_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
        string filePath = Path.Combine(folderPath, fileName);

        // 使用Unity的ScreenCapture API截屏并保存
        ScreenCapture.CaptureScreenshot(filePath);

        Debug.Log("截图已保存到: " + filePath);

        // 通知所有监听者截图已完成
        OnScreenshotSaved?.Invoke(filePath);
    }

    /// <summary>
    /// 获取截图保存的路径。优先使用设置面板中配置的路径。
    /// </summary>
    public static string GetScreenshotFolderPath()
    {
#if UNITY_EDITOR
        // 优先读取设置面板中保存的自定义路径
        string customPath = EditorPrefs.GetString("Screenshot_SavePath", "");
        if (!string.IsNullOrEmpty(customPath))
        {
            return customPath;
        }
#endif
        // 回退到默认路径
        return Path.Combine(Application.persistentDataPath, "Screenshots");
    }
}


}