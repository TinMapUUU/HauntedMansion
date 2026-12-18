using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.UI
{
    public class HUDCanvasView : MonoBehaviour // Lớp quản lý các thành phần UI hiển thị trực tiếp trên HUD trong trận
    {
        [Header("Header")] // Tạo tiêu đề nhóm phần đầu HUD hiển thị thông tin phòng và lượt hiện tại
        [SerializeField] private TMP_Text roomNameText; // Text hiển thị tên căn phòng mà nhân vật người chơi đang đứng bên trong
        [SerializeField] private TMP_Text phaseTurnText; // Text hiển thị giai đoạn chơi hiện tại (Khám phá hay Haunt) và số lượt

        [Header("Stats (Might, Sanity, Speed)")] // Nhóm các ô giao diện hiển thị 3 chỉ số cốt lõi Might, Sanity, Speed
        [SerializeField] private Image mightIcon; // Biểu tượng hình ảnh đại diện cho chỉ số sức mạnh thể chất Might
        [SerializeField] private TMP_Text mightValueText; // Chữ hiển thị điểm số Might hiện tại của người chơi trên thanh HUD
        [SerializeField] private Image sanityIcon; // Biểu tượng hình ảnh đại diện cho chỉ số tinh thần Sanity trên HUD
        [SerializeField] private TMP_Text sanityValueText; // Chữ hiển thị điểm số Sanity còn lại của nhân vật trong quá trình chơi
        [SerializeField] private Image speedIcon; // Biểu tượng hình ảnh đại diện cho chỉ số tốc độ Speed của nhân vật
        [SerializeField] private TMP_Text speedValueText; // Chữ hiển thị giá trị Speed tổng hợp dùng tính số bước đi mỗi lượt

        [Header("Inventory (3 Slots: Gun, Armor, Shoes)")] // Nhóm hiển thị 3 ô túi đồ trang bị gồm Súng, Áo Giáp và Giày
        [SerializeField] private Image gunSlotIcon;
        [SerializeField] private TMP_Text gunSlotText;
        [SerializeField] private Image armorSlotIcon;
        [SerializeField] private TMP_Text armorSlotText;
        [SerializeField] private Image shoesSlotIcon;
        [SerializeField] private TMP_Text shoesSlotText;

        [Header("Banner & End Modals")]
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private TMP_Text bannerText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text gameOverReasonText;
        [SerializeField] private Button respawnSetpointButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private TMP_Text victoryReasonText;
        [SerializeField] private Button playAgainButton;

        [Header("Ghost Soul Power (1 to 5 Glowing Skulls)")]
        [SerializeField] private GameObject ghostSoulPowerPanel;
        [SerializeField] private TMP_Text ghostSoulPowerValueText;
        [SerializeField] private Image[] soulPowerSkullImages;
        [SerializeField] private Sprite soulSkullUnlitSprite;
        [SerializeField] private Sprite soulSkullLitSprite;

        [Header("Room Lore Toast (Bottom-Center Subtle Auto-Fade)")]
        [SerializeField] private GameObject loreToastPanel;
        [SerializeField] private CanvasGroup loreToastCanvasGroup;
        [SerializeField] private TMP_Text loreToastTitleText;
        [SerializeField] private TMP_Text loreToastBodyText;

        public GameObject GameOverPanel => gameOverPanel;
        public GameObject VictoryPanel => victoryPanel;
        public GameObject GhostSoulPowerPanel => ghostSoulPowerPanel;
        public GameObject LoreToastPanel => loreToastPanel;
        public TMP_Text LoreToastTitleText => loreToastTitleText;
        public TMP_Text LoreToastBodyText => loreToastBodyText;
        public TMP_Text GhostSoulPowerValueText => ghostSoulPowerValueText;
        public Image[] SoulPowerSkullImages => soulPowerSkullImages;
        public Image[] SoulPowerPips => soulPowerSkullImages;
        public Sprite SoulSkullUnlitSprite => soulSkullUnlitSprite;
        public Sprite SoulSkullLitSprite => soulSkullLitSprite;
        public TMP_Text MightValueText => mightValueText;
        public TMP_Text SanityValueText => sanityValueText;
        public TMP_Text SpeedValueText => speedValueText;
        public TMP_Text GunSlotText => gunSlotText;
        public TMP_Text ArmorSlotText => armorSlotText;
        public TMP_Text ShoesSlotText => shoesSlotText;
        public Image GunSlotIcon => gunSlotIcon;
        public Image ArmorSlotIcon => armorSlotIcon;
        public Image ShoesSlotIcon => shoesSlotIcon;
        public Button RespawnSetpointButton => respawnSetpointButton;
        public Button RestartButton => restartButton;
        public Button PlayAgainButton => playAgainButton;

        private void Awake()
        {
            EnsureSoulPowerUI();
            EnsureGothicFont();
        }

        public void EnsureGothicFont()
        {
            var replacer = GetComponent<GothicFontReplacer>();
            if (replacer == null)
            {
                replacer = gameObject.AddComponent<GothicFontReplacer>();
            }
            replacer.ApplyGothicFont();
        }

        public void SetGhostSoulPowerVisible(bool visible)
        {
            if (ghostSoulPowerPanel != null)
                ghostSoulPowerPanel.SetActive(visible);
        }

        public void RefreshGhostSoulPower(int soulPower, int maxPower = 5)
        {
            EnsureSoulPowerUI();

            if (ghostSoulPowerPanel != null)
                ghostSoulPowerPanel.SetActive(true);

            int displayPower = Mathf.Clamp(soulPower, 0, maxPower);

            if (ghostSoulPowerValueText != null)
            {
                ghostSoulPowerValueText.text = $"LINH HỒN  {displayPower}/{maxPower}";
            }

            if (soulPowerSkullImages != null && soulPowerSkullImages.Length > 0)
            {
                Color litColor = new Color(0.25f, 0.95f, 1f, 1f); // Glowing spectral cyan
                Color unlitColor = new Color(0.35f, 0.40f, 0.50f, 0.45f); // Dim unlit skull

                for (int i = 0; i < soulPowerSkullImages.Length; i++)
                {
                    if (soulPowerSkullImages[i] != null)
                    {
                        bool isLit = i < displayPower;
                        if (soulSkullLitSprite != null && soulSkullUnlitSprite != null)
                        {
                            soulPowerSkullImages[i].sprite = isLit ? soulSkullLitSprite : soulSkullUnlitSprite;
                        }
                        soulPowerSkullImages[i].color = isLit ? litColor : unlitColor;
                    }
                }
            }
        }

        public void EnsureSoulPowerUI()
        {
#if UNITY_EDITOR
            if (soulSkullUnlitSprite == null)
            {
                soulSkullUnlitSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Icon_SoulSkull_Unlit.png");
            }
            if (soulSkullLitSprite == null)
            {
                soulSkullLitSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Icon_SoulSkull_Lit.png");
            }
#endif
            if (ghostSoulPowerPanel == null)
            {
                Transform found = transform.Find("HUDPanel/GhostSoulPowerPanel");
                if (found != null)
                {
                    ghostSoulPowerPanel = found.gameObject;
                    ghostSoulPowerValueText = found.GetComponentInChildren<TMP_Text>(true);
                    var pips = new System.Collections.Generic.List<Image>();
                    for (int i = 0; i < 5; i++)
                    {
                        Transform pipTr = found.Find($"SkullPip_{i + 1}");
                        if (pipTr != null)
                        {
                            Image img = pipTr.GetComponent<Image>();
                            if (img != null) pips.Add(img);
                        }
                    }
                    soulPowerSkullImages = pips.Count == 5 ? pips.ToArray() : found.GetComponentsInChildren<Image>(true);
                }
            }
        }

        public void RefreshHeader(string roomName, string phaseAndTurn)
        {
            string vnRoom = VietnameseLocalization.GetRoomDisplayName(roomName);
            if (roomNameText != null)
                roomNameText.text = $"PHÒNG: {vnRoom}";

            if (phaseTurnText != null)
                phaseTurnText.text = phaseAndTurn;
        }

        public void RefreshStats(PlayerStats stats, PlayerRoomTracker tracker, InventoryManager inv)
        {
            int might = stats != null ? stats.Might : 3;
            int sanity = stats != null ? stats.Sanity : 3;
            int effectiveSpeed = stats != null ? stats.GetEffectiveSpeed(inv) : 3;
            int currentSteps = tracker != null ? tracker.SpeedPoints : effectiveSpeed;
            int maxSteps = tracker != null ? tracker.GetEffectiveMaxSpeedPoints(inv) : effectiveSpeed;

            if (mightValueText != null)
                mightValueText.text = $"SỨC MẠNH  {might}";

            if (sanityValueText != null)
                sanityValueText.text = $"TINH THẦN  {sanity}";

            if (speedValueText != null)
                speedValueText.text = $"TỐC ĐỘ  {effectiveSpeed}  ({currentSteps}/{maxSteps})";
        }

        public void RefreshInventory(InventoryManager inv)
        {
            bool hasGun = inv != null && inv.HasGun;
            bool hasArmor = inv != null && inv.HasArmor;
            bool hasShoes = inv != null && inv.HasShoes;

            Color activeColor = Color.white;
            Color emptyColor = new Color(1f, 1f, 1f, 0.28f);

            if (gunSlotIcon != null) gunSlotIcon.color = hasGun ? activeColor : emptyColor;
            if (gunSlotText != null)
            {
                if (!hasGun)
                {
                    gunSlotText.text = "TRỐNG";
                }
                else
                {
                    var gunCombat = FindAnyObjectByType<HauntedMansion.Combat.PlayerGunCombat>();
                    bool onCooldown = gunCombat != null && gunCombat.IsRangedOnCooldown;
                    gunSlotText.text = onCooldown ? "ĐẠN: VÔ HẠN (NẠP 1)" : "ĐẠN: VÔ HẠN";
                }
            }

            if (armorSlotIcon != null) armorSlotIcon.color = hasArmor ? activeColor : emptyColor;
            if (armorSlotText != null) armorSlotText.text = hasArmor ? $"-{inv.ArmorReduction} ST" : "TRỐNG";

            if (shoesSlotIcon != null) shoesSlotIcon.color = hasShoes ? activeColor : emptyColor;
            if (shoesSlotText != null) shoesSlotText.text = hasShoes ? $"+{inv.SpeedBonus} TĐ" : "TRỐNG";
        }

        public void SetBanner(string message)
        {
            bool hasMsg = !string.IsNullOrEmpty(message);
            if (bannerPanel != null) bannerPanel.SetActive(hasMsg);
            if (bannerText != null && hasMsg) bannerText.text = message;
        }

        public void SetLoreToast(string title, string body, float alpha = 1f)
        {
            bool visible = (!string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(body)) && alpha > 0.001f;
            if (loreToastPanel != null)
            {
                loreToastPanel.SetActive(visible);
            }
            if (loreToastTitleText != null && visible)
            {
                loreToastTitleText.text = title ?? "";
            }
            if (loreToastBodyText != null && visible)
            {
                loreToastBodyText.text = body ?? "";
            }
            if (loreToastCanvasGroup != null)
            {
                loreToastCanvasGroup.alpha = visible ? Mathf.Clamp01(alpha) : 0f;
            }
        }

        public void HideLoreToast()
        {
            SetLoreToast("", "", 0f);
        }

        public void ShowGameOver(bool visible, string reason = "", bool hasSetpoint = false)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(visible);
            if (gameOverReasonText != null && visible) gameOverReasonText.text = reason;
            if (respawnSetpointButton != null) respawnSetpointButton.gameObject.SetActive(hasSetpoint);
        }

        public void ShowVictory(bool visible, string reason = "")
        {
            if (victoryPanel != null) victoryPanel.SetActive(visible);
            if (victoryReasonText != null && visible) victoryReasonText.text = reason;
        }

        private Button gameOverMainMenuButton;
        public Button GameOverMainMenuButton => gameOverMainMenuButton;

        public Button EnsureGameOverMainMenuButton(TMP_FontAsset font, System.Action onReturnToMainMenu)
        {
            if (gameOverPanel == null)
                return null;

            if (gameOverMainMenuButton == null)
            {
                Transform existing = gameOverPanel.transform.Find("ReturnMainMenuBtn");
                if (existing != null)
                {
                    gameOverMainMenuButton = existing.GetComponent<Button>();
                }
            }

            if (gameOverMainMenuButton == null)
            {
                TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;
                Transform container = restartButton != null && restartButton.transform.parent != null
                    ? restartButton.transform.parent
                    : gameOverPanel.transform;

                RectTransform containerRt = container.GetComponent<RectTransform>();
                if (container != gameOverPanel.transform && containerRt != null && containerRt.sizeDelta.y < 380f)
                {
                    containerRt.sizeDelta = new Vector2(containerRt.sizeDelta.x, 380f);
                }

                GameObject btnObj = new GameObject("ReturnMainMenuBtn");
                btnObj.transform.SetParent(container, false);
                RectTransform rt = btnObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(280f, 44f);
                rt.anchoredPosition = restartButton != null
                    ? new Vector2(0f, restartButton.GetComponent<RectTransform>().anchoredPosition.y - 58f)
                    : new Vector2(0f, -146f);

                Image img = btnObj.AddComponent<Image>();
                img.color = new Color(0.18f, 0.24f, 0.36f, 0.96f);
                gameOverMainMenuButton = btnObj.AddComponent<Button>();

                GameObject lblObj = new GameObject("Label");
                lblObj.transform.SetParent(btnObj.transform, false);
                RectTransform lblRt = lblObj.AddComponent<RectTransform>();
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;
                TextMeshProUGUI tmp = lblObj.AddComponent<TextMeshProUGUI>();
                if (activeFont != null) tmp.font = activeFont;
                tmp.text = "VỀ MÀN HÌNH CHÍNH";
                tmp.fontSize = 22;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
            }

            gameOverMainMenuButton.onClick.RemoveAllListeners();
            if (onReturnToMainMenu != null)
            {
                gameOverMainMenuButton.onClick.AddListener(() => onReturnToMainMenu());
            }
            return gameOverMainMenuButton;
        }
    }
}
