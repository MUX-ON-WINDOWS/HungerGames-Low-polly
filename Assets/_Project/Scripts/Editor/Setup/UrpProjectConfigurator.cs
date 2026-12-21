using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Arena.EditorTools.Setup
{
    /// <summary>
    /// Creates the project's URP pipeline asset, renderer and post-processing profile,
    /// and makes URP the active render pipeline. Safe to run repeatedly.
    /// </summary>
    internal static class UrpProjectConfigurator
    {
        private const string DefaultPostProcessDataPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        public static UniversalRenderPipelineAsset Configure()
        {
            EditorAssetUtility.EnsureFolder(ArenaEditorPaths.RenderingFolder);

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ArenaEditorPaths.UrpRenderer);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                PostProcessData postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(DefaultPostProcessDataPath);
                if (postProcessData != null)
                {
                    rendererData.postProcessData = postProcessData;
                }
                else
                {
                    Debug.LogWarning("[Arena Setup] Default URP PostProcessData not found; post-processing may be unavailable.");
                }

                AssetDatabase.CreateAsset(rendererData, ArenaEditorPaths.UrpRenderer);
            }

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ArenaEditorPaths.UrpAsset);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.shadowDistance = 90f;
                pipeline.msaaSampleCount = 4;
                pipeline.supportsHDR = true;
                AssetDatabase.CreateAsset(pipeline, ArenaEditorPaths.UrpAsset);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;

            // Quality levels that override the pipeline with another asset would bypass ours.
            int originalLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                RenderPipelineAsset levelAsset = QualitySettings.GetRenderPipelineAssetAt(i);
                if (levelAsset != null && levelAsset != pipeline)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
            }

            QualitySettings.SetQualityLevel(originalLevel, false);

            PlayerSettings.colorSpace = ColorSpace.Linear;

            AssetDatabase.SaveAssets();
            Debug.Log("[Arena Setup] URP configured as the active render pipeline.");
            return pipeline;
        }

        /// <summary>Creates (or returns) a gentle, stylized post-processing profile.</summary>
        public static VolumeProfile GetOrCreatePrototypeVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ArenaEditorPaths.VolumeProfile);
            if (profile != null)
            {
                return profile;
            }

            EditorAssetUtility.EnsureFolder(ArenaEditorPaths.RenderingFolder);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ArenaEditorPaths.VolumeProfile);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.1f);

            ColorAdjustments colorAdjustments = profile.Add<ColorAdjustments>(true);
            colorAdjustments.postExposure.Override(0.2f);
            colorAdjustments.contrast.Override(8f);
            colorAdjustments.saturation.Override(12f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);

            foreach (VolumeComponent component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
