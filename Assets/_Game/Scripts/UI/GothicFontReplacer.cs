using UnityEngine;
using TMPro;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Enforces the Gothic Pixel font across all TMP_Text components in this hierarchy.
    /// Replaces default Arial/LiberationSans with Pixel Gothic.
    /// </summary>
    public class GothicFontReplacer : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset gothicFontAsset;

        private void Awake()
        {
            ApplyGothicFont();
        }

        public void ApplyGothicFont()
        {
            if (gothicFontAsset == null)
            {
                // Try to load default from TMP_Settings or Resources
                gothicFontAsset = TMP_Settings.defaultFontAsset;
            }

            if (gothicFontAsset == null) return;

            TMP_Text[] allTexts = GetComponentsInChildren<TMP_Text>(true);
            foreach (var t in allTexts)
            {
                if (t != null)
                {
                    t.font = gothicFontAsset;
                }
            }
        }
    }
}
