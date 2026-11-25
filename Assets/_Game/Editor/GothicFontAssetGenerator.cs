using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.TextCore.LowLevel;

namespace HauntedMansion.Editor
{
    public static class GothicFontAssetGenerator
    {
        public const string Vt323FontPath = "Assets/_Game/Art/Fonts/VT323-Regular.ttf";
        public const string TargetFontAssetPath = "Assets/_Game/Art/Fonts/PixelGothic_SDF.asset";

        /// <summary>
        /// Complete ASCII + Vietnamese diacritics + gameplay symbols pre-populated into the SDF atlas
        /// so Vietnamese UI renders with zero missing glyphs (0 tofu boxes).
        /// </summary>
        public const string VietnameseAndSymbolCharacterSet =
            " !\"#$%&'()*+,-./0123456789:;<=>?@" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
            "abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý" +
            "ĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặ" +
            "ẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
            "ỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợ" +
            "ỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ" +
            "–—…•·×≥≤∞";

        [MenuItem("Tools/Haunted Mansion/Rebuild Vietnamese Pixel Font (VT323)")]
        public static void GenerateGothicFontAsset()
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(Vt323FontPath);
            if (font == null)
            {
                Debug.LogError("[GothicFontAssetGenerator] Could not load VT323 Font at " + Vt323FontPath);
                return;
            }

            // Build fresh dynamic SDF font asset from VT323 with large 2048x2048 atlas for crisp Vietnamese diacritics
            TMP_FontAsset generated = TMP_FontAsset.CreateFontAsset(
                font,
                48,
                5,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true
            );

            if (generated == null)
            {
                Debug.LogError("[GothicFontAssetGenerator] Failed to create TMP_FontAsset from " + Vt323FontPath);
                return;
            }

            // Pre-populate full ASCII + Vietnamese + symbol glyph table
            bool allAdded = generated.TryAddCharacters(VietnameseAndSymbolCharacterSet, out string missingChars, false);
            if (!allAdded && !string.IsNullOrEmpty(missingChars))
            {
                Debug.LogWarning($"[GothicFontAssetGenerator] Some optional symbols were not present in VT323: '{missingChars}'");
            }

            // Check core Vietnamese glyphs specifically
            const string coreVietnamese =
                "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
                "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
                "ỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";
            int missingViCount = 0;
            foreach (char c in coreVietnamese)
            {
                if (!generated.HasCharacter(c, false, false))
                    missingViCount++;
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TargetFontAssetPath);
            if (existing == null)
            {
                generated.name = "PixelGothic_SDF";
                AssetDatabase.CreateAsset(generated, TargetFontAssetPath);
                if (generated.material != null)
                {
                    generated.material.name = "PixelGothic_SDF Material";
                    AssetDatabase.AddObjectToAsset(generated.material, TargetFontAssetPath);
                }
                if (generated.atlasTextures != null)
                {
                    for (int i = 0; i < generated.atlasTextures.Length; i++)
                    {
                        if (generated.atlasTextures[i] != null)
                        {
                            generated.atlasTextures[i].name = $"PixelGothic_Atlas_{i}";
                            AssetDatabase.AddObjectToAsset(generated.atlasTextures[i], TargetFontAssetPath);
                        }
                    }
                }
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[GothicFontAssetGenerator] Created new PixelGothic_SDF from VT323 (missing Vietnamese: {missingViCount}).");
                return;
            }

            // Preserve existing asset GUID and sub-asset Material reference by updating in-place!
            Object[] allSubAssets = AssetDatabase.LoadAllAssetsAtPath(TargetFontAssetPath);
            Material existingMaterial = null;
            List<Texture2D> oldAtlases = new List<Texture2D>();
            foreach (Object sub in allSubAssets)
            {
                if (sub == null || sub == existing) continue;
                if (sub is Material mat && existingMaterial == null)
                {
                    existingMaterial = mat;
                }
                else if (sub is Texture2D tex)
                {
                    oldAtlases.Add(tex);
                }
            }

            // Copy all serialized TMP_FontAsset data (face info, glyph table, character table, source font file, etc.)
            EditorUtility.CopySerialized(generated, existing);
            existing.name = "PixelGothic_SDF";

            // Remove old atlas textures from the asset file
            foreach (Texture2D oldTex in oldAtlases)
            {
                if (oldTex != null)
                {
                    AssetDatabase.RemoveObjectFromAsset(oldTex);
                    Object.DestroyImmediate(oldTex, true);
                }
            }

            // Attach newly baked atlas textures as persistent sub-assets
            Texture2D[] newAtlases = generated.atlasTextures;
            if (newAtlases != null)
            {
                for (int i = 0; i < newAtlases.Length; i++)
                {
                    if (newAtlases[i] != null)
                    {
                        newAtlases[i].name = $"PixelGothic_Atlas_{i}";
                        AssetDatabase.AddObjectToAsset(newAtlases[i], TargetFontAssetPath);
                    }
                }
            }
            existing.atlasTextures = newAtlases;

            // Update existing material in-place (preserving prefab material references)
            if (existingMaterial != null)
            {
                if (generated.material != null)
                {
                    existingMaterial.shader = generated.material.shader;
                    existingMaterial.CopyPropertiesFromMaterial(generated.material);
                }
                existingMaterial.name = "PixelGothic_SDF Material";
                if (newAtlases != null && newAtlases.Length > 0 && newAtlases[0] != null)
                {
                    existingMaterial.SetTexture(ShaderUtilities.ID_MainTex, newAtlases[0]);
                }
                existing.material = existingMaterial;
                EditorUtility.SetDirty(existingMaterial);
                if (generated.material != null && generated.material != existingMaterial)
                {
                    Object.DestroyImmediate(generated.material);
                }
            }
            else if (generated.material != null)
            {
                generated.material.name = "PixelGothic_SDF Material";
                AssetDatabase.AddObjectToAsset(generated.material, TargetFontAssetPath);
                existing.material = generated.material;
            }

            // Detach sub-asset refs from temporary wrapper before destroying it so TMP_FontAsset.OnDestroy doesn't touch persisted atlases
            generated.atlasTextures = null;
            generated.material = null;
            Object.DestroyImmediate(generated);

            // Populate all 238 ASCII + Vietnamese + symbol glyphs directly onto the persisted asset and lock Static so they serialize permanently
            existing.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            existing.ReadFontAssetDefinition();
            existing.TryAddCharacters(VietnameseAndSymbolCharacterSet, out _, false);
            if (existing.atlasTextures != null)
            {
                foreach (Texture2D atlas in existing.atlasTextures)
                {
                    if (atlas != null)
                    {
                        atlas.Apply(false, false);
                        EditorUtility.SetDirty(atlas);
                    }
                }
            }
            existing.atlasPopulationMode = AtlasPopulationMode.Static;
            existing.ReadFontAssetDefinition();

            // Re-verify persisted Vietnamese glyph coverage
            missingViCount = 0;
            foreach (char c in coreVietnamese)
            {
                if (!existing.HasCharacter(c, false, false))
                    missingViCount++;
            }

            // Ensure TMP_Settings default font asset points to PixelGothic_SDF
            TMP_Settings tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            if (tmpSettings != null)
            {
                SerializedObject soTmp = new SerializedObject(tmpSettings);
                SerializedProperty defProp = soTmp.FindProperty("m_defaultFontAsset");
                if (defProp != null)
                {
                    defProp.objectReferenceValue = existing;
                    soTmp.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(tmpSettings);
                }
            }

            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string guid = AssetDatabase.AssetPathToGUID(TargetFontAssetPath);
            Debug.Log($"[GothicFontAssetGenerator] Rebuilt PixelGothic_SDF in-place from VT323! GUID={guid}, MissingVietnamese={missingViCount}, CharCount={existing.characterTable.Count}");
        }
    }
}
