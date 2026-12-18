using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.TextCore.LowLevel;

namespace HauntedMansion.Editor
{
    // Công cụ Editor tạo và cập nhật tài nguyên font SDF tiếng Việt (PixelGothic_SDF) từ file font VT323.
    public static class GothicFontAssetGenerator
    {
        // Đường dẫn file font gốc VT323 và đường dẫn file TMP_FontAsset đích trong dự án.
        public const string Vt323FontPath = "Assets/_Game/Art/Fonts/VT323-Regular.ttf";
        public const string TargetFontAssetPath = "Assets/_Game/Art/Fonts/PixelGothic_SDF.asset";

        // Tập đầy đủ ký tự ASCII, dấu tiếng Việt và ký hiệu gameplay được nạp sẵn vào atlas SDF
        // để giao diện tiếng Việt hiển thị sắc nét, không bị thiếu ký tự (không hiện ô vuông lỗi font).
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

        // Hàm thực thi qua menu Tools để dựng lại font PixelGothic_SDF và giữ nguyên GUID/tham chiếu cũ nếu đã tồn tại.
        [MenuItem("Tools/Haunted Mansion/Rebuild Vietnamese Pixel Font (VT323)")]
        public static void GenerateGothicFontAsset()
        {
            // Nạp file Font gốc VT323 từ AssetDatabase theo đường dẫn đã khai báo.
            Font font = AssetDatabase.LoadAssetAtPath<Font>(Vt323FontPath);
            // Nếu không tìm thấy font gốc thì ghi log lỗi và dừng hàm sớm.
            if (font == null)
            {
                Debug.LogError("[GothicFontAssetGenerator] Could not load VT323 Font at " + Vt323FontPath);
                return;
            }

            // Tạo tạm một TMP_FontAsset dạng SDF động từ VT323 với atlas lớn 2048x2048 để dấu tiếng Việt rõ nét.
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

            // Kiểm tra việc khởi tạo TMP_FontAsset tạm có thành công không; thất bại thì báo lỗi và thoát.
            if (generated == null)
            {
                Debug.LogError("[GothicFontAssetGenerator] Failed to create TMP_FontAsset from " + Vt323FontPath);
                return;
            }

            // Nạp trước toàn bộ bảng glyph cho ký tự ASCII, tiếng Việt và ký hiệu gameplay vào font tạm.
            bool allAdded = generated.TryAddCharacters(VietnameseAndSymbolCharacterSet, out string missingChars, false);
            // Cảnh báo nếu có một vài ký hiệu phụ không tồn tại trong bộ glyph của VT323.
            if (!allAdded && !string.IsNullOrEmpty(missingChars))
            {
                Debug.LogWarning($"[GothicFontAssetGenerator] Some optional symbols were not present in VT323: '{missingChars}'");
            }

            // Khai báo chuỗi chỉ gồm các chữ cái và dấu tiếng Việt cốt lõi để kiểm tra độ phủ glyph.
            const string coreVietnamese =
                "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
                "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
                "ỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";
            int missingViCount = 0;
            // Duyệt qua từng ký tự tiếng Việt và tăng bộ đếm nếu font chưa có glyph tương ứng.
            foreach (char c in coreVietnamese)
            {
                if (!generated.HasCharacter(c, false, false))
                    missingViCount++;
            }

            // Kiểm tra xem file asset font đích PixelGothic_SDF đã tồn tại sẵn trong dự án hay chưa.
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TargetFontAssetPath);
            // Trường hợp chưa có asset đích: tạo mới hoàn toàn asset cùng các sub-asset material và atlas texture.
            if (existing == null)
            {
                // Đặt tên asset và tạo file chính trên ổ đĩa.
                generated.name = "PixelGothic_SDF";
                AssetDatabase.CreateAsset(generated, TargetFontAssetPath);
                // Nếu font có material đi kèm thì đổi tên và gắn vào làm sub-asset.
                if (generated.material != null)
                {
                    generated.material.name = "PixelGothic_SDF Material";
                    AssetDatabase.AddObjectToAsset(generated.material, TargetFontAssetPath);
                }
                // Duyệt toàn bộ atlas texture đã sinh ra và gắn làm sub-asset để lưu vĩnh viễn.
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
                // Lưu và làm mới AssetDatabase rồi log kết quả tạo mới và kết thúc hàm.
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[GothicFontAssetGenerator] Created new PixelGothic_SDF from VT323 (missing Vietnamese: {missingViCount}).");
                return;
            }

            // Trường hợp asset đã tồn tại: cập nhật trực tiếp tại chỗ để giữ nguyên GUID và tham chiếu Material trong prefab/scene.
            Object[] allSubAssets = AssetDatabase.LoadAllAssetsAtPath(TargetFontAssetPath);
            Material existingMaterial = null;
            List<Texture2D> oldAtlases = new List<Texture2D>();
            // Phân loại các sub-asset hiện có: giữ lại material đầu tiên và gom danh sách atlas texture cũ để xóa sau.
            foreach (Object sub in allSubAssets)
            {
                // Bỏ qua đối tượng null hoặc chính asset TMP_FontAsset cha.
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

            // Sao chép toàn bộ dữ liệu serialized của TMP_FontAsset (thông số font, bảng glyph, bảng ký tự, font nguồn...).
            EditorUtility.CopySerialized(generated, existing);
            existing.name = "PixelGothic_SDF";

            // Gỡ bỏ và hủy các texture atlas cũ khỏi file asset trước khi gắn atlas mới.
            foreach (Texture2D oldTex in oldAtlases)
            {
                if (oldTex != null)
                {
                    AssetDatabase.RemoveObjectFromAsset(oldTex);
                    Object.DestroyImmediate(oldTex, true);
                }
            }

            // Gắn các atlas texture mới sinh ra làm sub-asset bền vững bên trong file PixelGothic_SDF.asset.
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

            // Cập nhật material cũ tại chỗ để không làm gãy tham chiếu material ở các prefab/UI hiện có.
            if (existingMaterial != null)
            {
                // Sao chép shader và toàn bộ thuộc tính từ material tạm sang material cũ.
                if (generated.material != null)
                {
                    existingMaterial.shader = generated.material.shader;
                    existingMaterial.CopyPropertiesFromMaterial(generated.material);
                }
                existingMaterial.name = "PixelGothic_SDF Material";
                // Trỏ texture chính (_MainTex) của material sang atlas đầu tiên vừa bake.
                if (newAtlases != null && newAtlases.Length > 0 && newAtlases[0] != null)
                {
                    existingMaterial.SetTexture(ShaderUtilities.ID_MainTex, newAtlases[0]);
                }
                existing.material = existingMaterial;
                EditorUtility.SetDirty(existingMaterial);
                // Hủy material tạm sau khi đã sao chép xong để tránh rò rỉ đối tượng rác.
                if (generated.material != null && generated.material != existingMaterial)
                {
                    Object.DestroyImmediate(generated.material);
                }
            }
            // Nếu chưa từng có material con thì dùng thẳng material tạm làm sub-asset mới.
            else if (generated.material != null)
            {
                generated.material.name = "PixelGothic_SDF Material";
                AssetDatabase.AddObjectToAsset(generated.material, TargetFontAssetPath);
                existing.material = generated.material;
            }

            // Ngắt tham chiếu tới atlas và material trước khi hủy đối tượng font tạm, tránh OnDestroy xóa nhầm tài nguyên đã gắn.
            generated.atlasTextures = null;
            generated.material = null;
            Object.DestroyImmediate(generated);

            // Chuyển tạm sang Dynamic để nạp toàn bộ ký tự trực tiếp lên asset đã lưu, rồi khóa lại Static để cố định dữ liệu.
            existing.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            existing.ReadFontAssetDefinition();
            existing.TryAddCharacters(VietnameseAndSymbolCharacterSet, out _, false);
            // Ghi pixel atlas từ RAM xuống texture asset và đánh dấu dirty để Unity lưu lại.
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
            // Khóa chế độ atlas sang Static và đọc lại định nghĩa font để hoàn tất cố định bảng ký tự.
            existing.atlasPopulationMode = AtlasPopulationMode.Static;
            existing.ReadFontAssetDefinition();

            // Kiểm tra lại độ phủ ký tự tiếng Việt trên chính asset đã lưu.
            missingViCount = 0;
            foreach (char c in coreVietnamese)
            {
                if (!existing.HasCharacter(c, false, false))
                    missingViCount++;
            }

            // Đảm bảo font mặc định trong TMP Settings luôn trỏ tới PixelGothic_SDF.
            TMP_Settings tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            if (tmpSettings != null)
            {
                // Dùng SerializedObject để ghi đè thuộc tính private m_defaultFontAsset mà không cần bước Undo.
                SerializedObject soTmp = new SerializedObject(tmpSettings);
                SerializedProperty defProp = soTmp.FindProperty("m_defaultFontAsset");
                if (defProp != null)
                {
                    defProp.objectReferenceValue = existing;
                    soTmp.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(tmpSettings);
                }
            }

            // Đánh dấu asset font cần lưu, ghi toàn bộ thay đổi xuống đĩa và làm mới AssetDatabase.
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Lấy GUID hiện tại để xác nhận không bị thay đổi và in log tổng kết số ký tự.
            string guid = AssetDatabase.AssetPathToGUID(TargetFontAssetPath);
            Debug.Log($"[GothicFontAssetGenerator] Rebuilt PixelGothic_SDF in-place from VT323! GUID={guid}, MissingVietnamese={missingViCount}, CharCount={existing.characterTable.Count}");
        }
    }
}
