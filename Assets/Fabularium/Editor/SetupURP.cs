using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// O 3D Game Kit usa URP, mas o projeto veio sem o asset de pipeline.
// Cria um URP Asset e o liga no Graphics e em todos os níveis de Quality.
[InitializeOnLoad]
public static class SetupURP
{
    const string Folder = "Assets/Fabularium/Settings";
    const string AssetPath = Folder + "/Fabularium_URP.asset";

    static SetupURP()
    {
        EditorApplication.delayCall += () =>
        {
            if (GraphicsSettings.defaultRenderPipeline == null) Run();
        };
    }

    [MenuItem("Fabularium/Configurar URP")]
    public static void Run()
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
        if (asset == null)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Fabularium", "Settings");
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, Folder + "/Fabularium_Renderer.asset");
            asset = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
        }

        GraphicsSettings.defaultRenderPipeline = asset;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
        }
        QualitySettings.SetQualityLevel(current, false);
        AssetDatabase.SaveAssets();
        Debug.Log("[Fabularium] URP configurado: " + AssetPath);
    }
}
