using UnityEngine;
using UnityEditor;
using System.IO;

namespace SceneShotKit
{
class TGAFormatTest : EditorWindow
{
    private string tgaFilePath = "";
    private Texture2D loadedTexture;
    private string resultMessage = "";
    
    // [MenuItem("Tools/TGA Format Test")]
    public static void ShowWindow()
    {
        GetWindow<TGAFormatTest>("TGA Format Test");
    }
    
    private static GUIStyle titleStyle;
    
    void OnGUI()
    {
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 16, // 增大标题字体
                margin = new RectOffset(0, 0, 10, 10)
            };
        }
        
        GUILayout.Label("TGA 格式测试工具", titleStyle);
        
        tgaFilePath = EditorGUILayout.TextField("TGA 文件路径:", tgaFilePath);
        
        if (GUILayout.Button("选择 TGA 文件"))
        {
            string selectedPath = EditorUtility.OpenFilePanel("选择 TGA 文件", "", "tga");
            if (!string.IsNullOrEmpty(selectedPath))
            {
                tgaFilePath = selectedPath;
            }
        }
        
        if (GUILayout.Button("测试加载"))
        {
            TestLoadTGA();
        }
        
        if (!string.IsNullOrEmpty(resultMessage))
        {
            EditorGUILayout.HelpBox(resultMessage, MessageType.Info);
        }
        
        if (loadedTexture != null)
        {
            GUILayout.Label("预览:");
            GUILayout.Label(loadedTexture);
        }
    }
    
    private void TestLoadTGA()
    {
        if (string.IsNullOrEmpty(tgaFilePath) || !File.Exists(tgaFilePath))
        {
            resultMessage = "文件路径无效或文件不存在";
            loadedTexture = null;
            return;
        }
        
        try
        {
            byte[] fileData = File.ReadAllBytes(tgaFilePath);
            if (fileData == null || fileData.Length == 0)
            {
                resultMessage = "文件数据为空";
                loadedTexture = null;
                return;
            }
            
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(fileData))
            {
                resultMessage = $"加载成功!\n尺寸: {texture.width}x{texture.height}";
                loadedTexture = texture;
            }
            else
            {
                resultMessage = "Texture2D.LoadImage 失败，可能是不支持的 TGA 格式";
                UnityEngine.Object.DestroyImmediate(texture);
                loadedTexture = null;
            }
        }
        catch (System.Exception e)
        {
            resultMessage = $"加载过程中发生异常: {e.Message}";
            loadedTexture = null;
        }
    }
}

}