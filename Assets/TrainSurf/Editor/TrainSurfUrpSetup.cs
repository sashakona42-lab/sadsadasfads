using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class TrainSurfUrpSetup
{
    private const string SettingsFolder = "Assets/TrainSurf/Settings";
    private const string RendererPath = SettingsFolder + "/TrainSurfURP_Renderer.asset";
    private const string PipelinePath = SettingsFolder + "/TrainSurfURP_Asset.asset";

    public static bool EnsureUrp()
    {
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
        {
            return true;
        }

        if (!AssetDatabase.IsValidFolder("Assets/TrainSurf"))
        {
            Debug.LogError("Train Surf: папка Assets/TrainSurf не найдена, URP Asset не создан.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder(SettingsFolder))
        {
            AssetDatabase.CreateFolder("Assets/TrainSurf", "Settings");
        }

        UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (rendererData == null)
        {
            rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
            AssetDatabase.CreateAsset(rendererData, RendererPath);
            ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);
            EditorUtility.SetDirty(rendererData);
        }

        UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            EditorUtility.SetDirty(pipeline);
        }

        AssetDatabase.SaveAssets();
        GraphicsSettings.renderPipelineAsset = pipeline;

        int originalQuality = QualitySettings.GetQualityLevel();
        int qualityCount = QualitySettings.names.Length;
        for (int i = 0; i < qualityCount; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipeline;
        }

        QualitySettings.SetQualityLevel(originalQuality, false);
        AssetDatabase.SaveAssets();

        Debug.Log("Train Surf: создан и назначен URP Asset " + PipelinePath + " (renderer: " + RendererPath + ").");
        return true;
    }
}
