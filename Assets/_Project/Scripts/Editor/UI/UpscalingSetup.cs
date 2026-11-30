using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ShadowTan.EditorTools
{
    // Динамическое разрешение и DLSS во всех HDRP-ассетах уровней качества.
    // Камерам DLSS разрешает SettingsService по выбору игрока; без RTX работает обычный масштаб рендера.
    public static class UpscalingSetup
    {
        private const float MinPercentage = 50f; // = FlowConfig.minRenderScale × 100

        [MenuItem("ShadowTan/Setup/Graphics/Enable Dynamic Resolution And DLSS")]
        public static void Apply()
        {
            int count = 0;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                var asset = QualitySettings.GetRenderPipelineAssetAt(i) as HDRenderPipelineAsset;
                if (asset == null) continue;
                var serialized = new SerializedObject(asset);
                var drs = serialized.FindProperty("m_RenderPipelineSettings.dynamicResolutionSettings");
                if (drs == null) throw new InvalidOperationException("dynamicResolutionSettings not found in " + asset.name);
                drs.FindPropertyRelative("enabled").boolValue = true;
                drs.FindPropertyRelative("useMipBias").boolValue = true;
                drs.FindPropertyRelative("minPercentage").floatValue = MinPercentage;
                drs.FindPropertyRelative("maxPercentage").floatValue = 100f;
                drs.FindPropertyRelative("forceResolution").boolValue = false;
                drs.FindPropertyRelative("DLSSUseOptimalSettings").boolValue = true;
                drs.FindPropertyRelative("upsampleFilter").intValue = (int)DynamicResUpscaleFilter.EdgeAdaptiveScalingUpres;
                var names = drs.FindPropertyRelative("advancedUpscalerNames");
                names.ClearArray();
                names.InsertArrayElementAtIndex(0);
                names.GetArrayElementAtIndex(0).stringValue = "DLSS";
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(asset);
                count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Upscaling] Dynamic resolution + DLSS enabled in {count} HDRP assets.");
        }
    }
}
