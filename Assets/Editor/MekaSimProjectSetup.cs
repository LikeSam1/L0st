using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MekaSim.Editor
{
    [InitializeOnLoad]
    internal static class MekaSimProjectSetup
    {
        private const string RendererPath = "Assets/Settings/MekaSimRenderer.asset";
        private const string PipelinePath = "Assets/Settings/MekaSimUniversalRenderPipeline.asset";
        private const string TechnicalScenePath = "Assets/Scenes/TechnicalPreview.unity";

        static MekaSimProjectSetup()
        {
            EditorApplication.delayCall += ConfigureProject;
        }

        private static void ConfigureProject()
        {
            VersionControlSettings.mode = "Visible Meta Files";
            EditorSettings.serializationMode = SerializationMode.ForceText;
            PlayerSettings.companyName = "MekaSim";
            PlayerSettings.productName = "MekaSim";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }

            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                }

                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
                if (pipeline == null)
                {
                    pipeline = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(pipeline, PipelinePath);
                }

                GraphicsSettings.defaultRenderPipeline = pipeline;
            }

            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(scene => scene.path == TechnicalScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(TechnicalScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            if (string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path))
            {
                EditorSceneManager.OpenScene(TechnicalScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
