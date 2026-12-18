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
        [SerializeField] private Image gunSlotIcon; // Biểu tượng ô Súng
        [SerializeField] private TMP_Text gunSlotText; // Chữ trạng thái đạn/nạp đạn của Súng
        [SerializeField] private Image armorSlotIcon; // Biểu tượng ô Áo Giáp
        [SerializeField] private TMP_Text armorSlotText; // Chữ hiển thị mức giảm sát thương của Áo Giáp
        [SerializeField] private Image shoesSlotIcon; // Biểu tượng ô Giày
        [SerializeField] private TMP_Text shoesSlotText; // Chữ hiển thị mức cộng tốc độ của Giày

        [Header("Banner & End Modals")] // Nhóm thanh banner thông báo và các hộp thoại kết thúc trận (Thua/Thắng)
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private TMP_Text bannerText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text gameOverReasonText;
        [SerializeField] private Button respawnSetpointButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private TMP_Text victoryReasonText;
        [SerializeField] private Button playAgainButton;

        [Header("Ghost Soul Power (1 to 5 Glowing Skulls)")] // Nhóm hiển thị năng lượng linh hồn của Hồn Ma (1 đến 5 đầu lâu sáng)
        [SerializeField] private GameObject ghostSoulPowerPanel;
        [SerializeField] private TMP_Text ghostSoulPowerValueText;
        [SerializeField] private Image[] soulPowerSkullImages;
        [SerializeField] private Sprite soulSkullUnlitSprite;
        [SerializeField] private Sprite soulSkullLitSprite;

        [Header("Room Lore Toast (Bottom-Center Subtle Auto-Fade)")] // Nhóm thông báo ngắn ở đáy màn hình tự mờ dần
        [SerializeField] private GameObject loreToastPanel;
        [SerializeField] private CanvasGroup loreToastCanvasGroup;
        [SerializeField] private TMP_Text loreToastTitleText;
        [SerializeField] private TMP_Text loreToastBodyText;

        // Các thuộc tính chỉ đọc cho phép UIManager và bài kiểm thử truy cập các phần tử giao diện.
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

        // Khởi tạo tham chiếu UI năng lượng linh hồn và áp dụng font pixel Gothic tiếng Việt.
        private void Awake()
        {
            EnsureSoulPowerUI();
            EnsureGothicFont();
        }

        // Đảm bảo toàn bộ chữ trên Canvas HUD dùng bộ font tiếng Việt GothicFontReplacer.
        public void EnsureGothicFont()
        {
            var replacer = GetComponent<GothicFontReplacer>();
            if (replacer == null)
            {
                replacer = gameObject.AddComponent<GothicFontReplacer>();
            }
            replacer.ApplyGothicFont();
        }

        // Ẩn hoặc hiện bảng chỉ số năng lượng linh hồn của Hồn Ma.
        public void SetGhostSoulPowerVisible(bool visible)
        {
            if (ghostSoulPowerPanel != null)
                ghostSoulPowerPanel.SetActive(visible);
        }

        // Cập nhật số lượng đầu lâu phát sáng và nhãn văn bản biểu thị sức mạnh linh hồn hiện tại của Ma.
        public void RefreshGhostSoulPower(int soulPower, int maxPower = 5)
        {
            EnsureSoulPowerUI();

            if (ghostSoulPowerPanel != null)
                ghostSoulPowerPanel.SetActive(true);

            // Giới hạn giá trị hiển thị nằm trong đoạn [0, maxPower].
            int displayPower = Mathf.Clamp(soulPower, 0, maxPower);

            if (ghostSoulPowerValueText != null)
            {
                ghostSoulPowerValueText.text = $"LINH HỒN  {displayPower}/{maxPower}";
            }

            // Đổi sprite và màu sắc cho từng biểu tượng đầu lâu: sáng xanh ma quái nếu i < displayPower, mờ xám nếu chưa đầy.
            if (soulPowerSkullImages != null && soulPowerSkullImages.Length > 0)
            {
                Color litColor = new Color(0.25f, 0.95f, 1f, 1f); // Xanh lam ngọc phát sáng
                Color unlitColor = new Color(0.35f, 0.40f, 0.50f, 0.45f); // Đầu lâu tắt mờ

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

        // Tự động nạp sprite đầu lâu trong Editor và tìm lại các node con của GhostSoulPowerPanel nếu chưa gán sẵn.
        public void EnsureSoulPowerUI()
        {
#if UNITY_EDITOR
            // Trong Unity Editor, tự nạp hai sprite đầu lâu sáng/tắt từ thư mục Art/UI nếu còn trống.
            if (soulSkullUnlitSprite == null)
            {
                soulSkullUnlitSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Icon_SoulSkull_Unlit.png");
            }
            if (soulSkullLitSprite == null)
            {
                soulSkullLitSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Icon_SoulSkull_Lit.png");
            }
#endif
            // Nếu chưa gán panel thì tự dò theo đường dẫn con trong cây Hierarchy của HUD.
            if (ghostSoulPowerPanel == null)
            {
                Transform found = transform.Find("HUDPanel/GhostSoulPowerPanel");
                if (found != null)
                {
                    ghostSoulPowerPanel = found.gameObject;
                    ghostSoulPowerValueText = found.GetComponentInChildren<TMP_Text>(true);
                    // Gom lần lượt 5 biểu tượng SkullPip_1..5; nếu thiếu thì lấy toàn bộ Image con làm dự phòng.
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

        // Cập nhật tên phòng (đã dịch sang tiếng Việt) và dòng giai đoạn/lượt trên đầu thanh HUD.
        public void RefreshHeader(string roomName, string phaseAndTurn)
        {
            string vnRoom = VietnameseLocalization.GetRoomDisplayName(roomName);
            if (roomNameText != null)
                roomNameText.text = $"PHÒNG: {vnRoom}";

            if (phaseTurnText != null)
                phaseTurnText.text = phaseAndTurn;
        }

        // Làm mới 3 chỉ số Sức Mạnh, Tinh Thần và Tốc Độ (kèm số bước đi còn lại / tối đa).
        public void RefreshStats(PlayerStats stats, PlayerRoomTracker tracker, InventoryManager inv)
        {
            // Dùng giá trị mặc định 3 nếu component chỉ số chưa được gán.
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

        // Cập nhật màu biểu tượng và dòng mô tả trạng thái cho 3 ô trang bị: Súng, Áo Giáp và Giày.
        public void RefreshInventory(InventoryManager inv)
        {
            bool hasGun = inv != null && inv.HasGun;
            bool hasArmor = inv != null && inv.HasArmor;
            bool hasShoes = inv != null && inv.HasShoes;

            // Ô có trang bị hiển thị sáng rõ; ô trống làm mờ xuống độ đục 28%.
            Color activeColor = Color.white;
            Color emptyColor = new Color(1f, 1f, 1f, 0.28f);

            // Cập nhật ô Súng: hiển thị thêm nhãn (NẠP 1) nếu phát bắn xa đang hồi chiêu nạp đạn.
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

            // Cập nhật ô Áo Giáp và mức giảm sát thương.
            if (armorSlotIcon != null) armorSlotIcon.color = hasArmor ? activeColor : emptyColor;
            if (armorSlotText != null) armorSlotText.text = hasArmor ? $"-{inv.ArmorReduction} ST" : "TRỐNG";

            // Cập nhật ô Giày và mức cộng tốc độ.
            if (shoesSlotIcon != null) shoesSlotIcon.color = hasShoes ? activeColor : emptyColor;
            if (shoesSlotText != null) shoesSlotText.text = hasShoes ? $"+{inv.SpeedBonus} TĐ" : "TRỐNG";
        }

        // Hiện thanh banner nếu có nội dung thông báo, ngược lại thì ẩn đi.
        public void SetBanner(string message)
        {
            bool hasMsg = !string.IsNullOrEmpty(message);
            if (bannerPanel != null) bannerPanel.SetActive(hasMsg);
            if (bannerText != null && hasMsg) bannerText.text = message;
        }

        // Cập nhật tiêu đề, nội dung và độ mờ alpha cho khung thông báo LoreToast phía dưới màn hình.
        public void SetLoreToast(string title, string body, float alpha = 1f)
        {
            // Chỉ bật panel khi có chữ và alpha lớn hơn ngưỡng nhìn thấy được.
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

        // Ẩn khung thông báo LoreToast bằng cách xóa chữ và đặt alpha về 0.
        public void HideLoreToast()
        {
            SetLoreToast("", "", 0f);
        }

        // Hiện hoặc ẩn màn hình Thua Cuộc kèm lý do và tùy chọn nút hồi sinh tại điểm đặt (setpoint).
        public void ShowGameOver(bool visible, string reason = "", bool hasSetpoint = false)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(visible);
            if (gameOverReasonText != null && visible) gameOverReasonText.text = reason;
            if (respawnSetpointButton != null) respawnSetpointButton.gameObject.SetActive(hasSetpoint);
        }

        // Hiện hoặc ẩn màn hình Chiến Thắng kèm thông điệp lý do.
        public void ShowVictory(bool visible, string reason = "")
        {
            if (victoryPanel != null) victoryPanel.SetActive(visible);
            if (victoryReasonText != null && visible) victoryReasonText.text = reason;
        }

        // Biến lưu và thuộc tính truy cập nút "Về màn hình chính" được tạo động trong bảng Game Over.
        private Button gameOverMainMenuButton;
        public Button GameOverMainMenuButton => gameOverMainMenuButton;

        // Đảm bảo nút "VỀ MÀN HÌNH CHÍNH" tồn tại trong panel Game Over và gắn lại sự kiện click mới nhất.
        public Button EnsureGameOverMainMenuButton(TMP_FontAsset font, System.Action onReturnToMainMenu)
        {
            if (gameOverPanel == null)
                return null;

            // Thử tìm lại nút nếu đã từng tạo trước đó trong Hierarchy.
            if (gameOverMainMenuButton == null)
            {
                Transform existing = gameOverPanel.transform.Find("ReturnMainMenuBtn");
                if (existing != null)
                {
                    gameOverMainMenuButton = existing.GetComponent<Button>();
                }
            }

            // Nếu chưa tồn tại thì khởi tạo động GameObject nút bấm, nền và nhãn chữ ngay dưới nút Chơi Lại.
            if (gameOverMainMenuButton == null)
            {
                TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;
                Transform container = restartButton != null && restartButton.transform.parent != null
                    ? restartButton.transform.parent
                    : gameOverPanel.transform;

                // Nới nhẹ chiều cao hộp chứa nếu đang quá thấp để đủ chỗ cho nút mới.
                RectTransform containerRt = container.GetComponent<RectTransform>();
                if (container != gameOverPanel.transform && containerRt != null && containerRt.sizeDelta.y < 380f)
                {
                    containerRt.sizeDelta = new Vector2(containerRt.sizeDelta.x, 380f);
                }

                // Tạo nút với kích thước 280x44 nằm ngay bên dưới restartButton 58px.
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

                // Tạo đối tượng con hiển thị nhãn chữ căn giữa và tắt raycastTarget để không chặn click vào nút.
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

            // Xóa listener cũ tránh gọi trùng rồi đăng ký lại callback quay về màn hình chính.
            gameOverMainMenuButton.onClick.RemoveAllListeners();
            if (onReturnToMainMenu != null)
            {
                gameOverMainMenuButton.onClick.AddListener(() => onReturnToMainMenu());
            }
            return gameOverMainMenuButton;
        }
    }
}
