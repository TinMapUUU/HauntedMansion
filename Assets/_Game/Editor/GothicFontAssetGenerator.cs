using UnityEngine;
using UnityEditor;
using TMPro;

namespace HauntedMansion.Editor
{
    public static class GothicFontAssetGenerator
    {
        public static void GenerateGothicFontAsset()
        {
            string fontPath = "Assets/_Game/Art/Fonts/DotGothic16-Regular.ttf";
            Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogError("Could not load Font at " + fontPath);
                return;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                font,
                36,
                4,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true
            );

            if (fontAsset == null)
            {
                Debug.LogError("Failed to create TMP_FontAsset from " + fontPath);
                return;
            }

            fontAsset.name = "PixelGothic_SDF";
            string targetAssetPath = "Assets/_Game/Art/Fonts/PixelGothic_SDF.asset";
            AssetDatabase.CreateAsset(fontAsset, targetAssetPath);

            if (fontAsset.material != null)
            {
                fontAsset.material.name = "PixelGothic_SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, targetAssetPath);
            }

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                    {
                        fontAsset.atlasTextures[i].name = $"PixelGothic_Atlas_{i}";
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], targetAssetPath);
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GothicFontAssetGenerator] Successfully generated PixelGothic_SDF at " + targetAssetPath);
        }
    }
}
