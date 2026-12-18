using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Events;
using HauntedMansion.Player;

namespace HauntedMansion.UI
{
    public enum VictoryStep
    {
        None = 0,
        Celebration = 1,
        BossDossier = 2
    }

    /// <summary>
    /// Boss-Specific 2-Step Victory Flow:
    /// - Step 1 (Celebration): Stamp ribbon, Victory Header, Boss Pixel-Art Illustration, Reason, Epilogue,
    ///   Run Stats Summary, and prominent "GIẢI MÃ HỒ SƠ MẬT CỦA BOSS ->" button.
    /// - Step 2 (Boss Dossier Reveal): Spacious 2-column dossier showing Boss Portrait, Codex-unlocked badge,
    ///   and 3 structured cards (Điều Kiện Thắng của Boss, Chỉ Số & Điểm Yếu, Kỹ Năng Ẩn),
    ///   plus "Xem Lại Chiến Thắng", "Chơi Lại Từ Đầu", and "Về Màn Hình Chính".
    /// - STRICT SECRET RULE: Strictly hidden during gameplay and on Game Over (Loss); unlocked ONLY on Victory!
    /// </summary>
    public class VictoryBossModalView : MonoBehaviour
    {
        public const string SecretDossierHeader = "HỒ SƠ BÍ MẬT ĐÃ GIẢI MÃ — ĐIỀU KIỆN THẮNG CỦA BOSS";

        public const string ManiacSecretWinConditionText =
            "• Điều kiện thắng của Kẻ Sát Nhân: Kéo bất kỳ chỉ số nào của Thám Tử về 0 (Sức Mạnh 5, di chuyển 3 xúc xắc, miễn nhiễm đạn).\n" +
            "• Kỹ năng ẩn: Đòn thắng chênh >= 2 đánh rơi 1 trang bị sang phòng khác; mỗi 2 lượt kích hoạt 'Sát Khí Gầm Rú' gây hoảng loạn (-1 bước đi).";

        public const string GhostSecretWinConditionText =
            "• Điều kiện thắng của Ác Linh: Gom đủ 5/5 Sức Mạnh Linh Hồn hoặc kéo Tinh Thần bạn về 0 (Sức Mạnh Tinh Thần 4, di chuyển 3 xúc xắc).\n" +
            "• Kỹ năng ẩn: Tái sinh Tay Sai mỗi 2 lượt (hiến tế khi bạn cầm >= 2 đồ rương), hút +1 Linh Hồn khi tập kích thắng và 'Tắt Lửa' thu hẹp đèn pin.";

        private class BossVictoryModalRefs
        {
            public ScenarioType scenario;
            public GameObject overlayRoot;
            public GameObject celebrationRoot;
            public GameObject dossierRoot;
            public RectTransform dossierFrameRect;
            public Image artImage;
            public Image portraitImage;
            public TMP_Text reasonText;
            public TMP_Text summaryText;
            public TMP_Text winConditionCardText;
            public TMP_Text statsWeaknessCardText;
            public TMP_Text hiddenSkillsCardText;
            public string combinedDossierText;
            public Button openDossierBtn;
            public Button backToCelebrationBtn;
            public Button playAgainBtn;
            public Button returnMenuBtn;
        }

        private BossVictoryModalRefs maniacRefs;
        private BossVictoryModalRefs ghostRefs;
        private BossVictoryModalRefs activeRefs;
        private VictoryStep currentStep = VictoryStep.None;
        private Coroutine unsealAnimCoroutine;

        public GameObject ManiacVictoryPanel => maniacRefs != null ? maniacRefs.overlayRoot : null;
        public GameObject GhostVictoryPanel => ghostRefs != null ? ghostRefs.overlayRoot : null; // Trả về GameObject panel chiến thắng Boss Ghost hoặc null nếu chưa khởi tạo.
        public VictoryStep CurrentStep => currentStep; // Cho biết bước hiện tại của màn hình thắng là chúc mừng hay hồ sơ Boss.
        public bool IsManiacVictoryVisible => maniacRefs != null && maniacRefs.overlayRoot != null && maniacRefs.overlayRoot.activeSelf; // Kiểm tra xem giao diện chiến thắng kịch bản Maniac có đang bật không.
        public bool IsGhostVictoryVisible => ghostRefs != null && ghostRefs.overlayRoot != null && ghostRefs.overlayRoot.activeSelf; // Kiểm tra xem giao diện chiến thắng kịch bản Ghost có đang bật không.
        public bool IsAnyBossVictoryVisible => IsManiacVictoryVisible || IsGhostVictoryVisible; // Kiểm tra xem có bất kỳ màn hình chiến thắng Boss nào đang hiển thị không.
        public bool IsCelebrationStepVisible => IsAnyBossVictoryVisible && currentStep == VictoryStep.Celebration; // Kiểm tra người chơi có đang xem bước chúc mừng chiến thắng hay không.
        public bool IsBossDossierStepVisible => IsAnyBossVictoryVisible && currentStep == VictoryStep.BossDossier; // Kiểm tra người chơi có đang xem trang chi tiết hồ sơ Boss hay không.
        public Sprite ManiacArtworkSprite => maniacRefs != null && maniacRefs.artImage != null ? maniacRefs.artImage.sprite : null; // Lấy ảnh minh họa Boss Maniac đang hiển thị trên giao diện chiến thắng.
        public Sprite GhostArtworkSprite => ghostRefs != null && ghostRefs.artImage != null ? ghostRefs.artImage.sprite : null; // Lấy ảnh minh họa Boss Ghost đang hiển thị trên giao diện chiến thắng.
        public string ManiacDisplayedDossierText => maniacRefs != null ? (maniacRefs.combinedDossierText ?? "") : ""; // Lấy toàn bộ văn bản hồ sơ Boss Maniac đã ghép để hiển thị hoặc kiểm thử.
        public string GhostDisplayedDossierText => ghostRefs != null ? (ghostRefs.combinedDossierText ?? "") : ""; // Lấy toàn bộ văn bản hồ sơ Boss Ghost đã ghép để hiển thị hoặc kiểm thử.
        public string ActiveDisplayedDossierText => // Trả về nội dung hồ sơ Boss tương ứng với màn chiến thắng đang mở.
            IsGhostVictoryVisible ? GhostDisplayedDossierText : // Nếu đang mở màn thắng Ghost thì lấy văn bản hồ sơ của Ghost.
            (IsManiacVictoryVisible ? ManiacDisplayedDossierText : ""); // Ngược lại nếu đang mở màn thắng Maniac thì lấy hồ sơ Maniac, hoặc rỗng.

        public void Initialize(Transform canvasParent, TMP_FontAsset font, Action onPlayAgain, Action onReturnToMainMenu = null) // Hàm khởi tạo sẵn hai panel chiến thắng riêng cho kịch bản Maniac và Ghost
        {
            if (maniacRefs != null && ghostRefs != null) // Kiểm tra nếu cả hai panel chiến thắng đã được dựng từ trước
                return; // Thoát sớm để tránh tạo trùng lặp UI trên Canvas

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset; // Dùng font truyền vào, nếu bị null thì lấy font mặc định của TextMeshPro

            maniacRefs = BuildBossVictoryModal( // Gọi hàm dựng panel chiến thắng cho Boss Maniac với các tham số màu sắc sau
                canvasParent, // Transform của Canvas cha chứa bảng thông báo chiến thắng
                "VictoryPanel_ManiacBoss", // Tên GameObject của panel chiến thắng Maniac trong cây Hierarchy
                ScenarioType.Maniac, // Truyền loại kịch bản Maniac để hiển thị đúng nội dung hồ sơ vụ án
                activeFont, // Font chữ dùng cho toàn bộ tiêu đề và văn bản trên panel
                frameColor: new Color(0.78f, 0.56f, 0.24f, 1f), // Màu viền khung vàng đồng cổ điển cho hồ sơ phá án Maniac
                bgColor: new Color(0.20f, 0.05f, 0.08f, 0.97f), // Màu nền đỏ sẫm gần như đục tạo không khí vụ án đẫm máu
                accentBgColor: new Color(0.68f, 0.14f, 0.18f, 1f), // Màu nhấn đỏ tươi cho dải tiêu đề và phần trang trí nổi bật
                cardBgColor: new Color(0.12f, 0.03f, 0.05f, 0.96f),
                headerTitle: "CHIẾN THẮNG — KẺ SÁT NHÂN BỊ HẠ GỤC",
                stampLabel: "HỒ SƠ MẬT: VỤ ÁN KHÉP LẠI",
                artworkSprite: PixelArtUIGenerator.GetManiacVictoryArtworkSprite(),
                epilogueText: "Chiếc đèn chùm sắt ngàn cân đổ sập giữa Hầm Rượu đã chấm dứt cơn ác mộng đẫm máu của gia tộc Blackford.",
                onPlayAgain,
                onReturnToMainMenu);

            ghostRefs = BuildBossVictoryModal(
                canvasParent,
                "VictoryPanel_GhostBoss",
                ScenarioType.Ghost,
                activeFont,
                frameColor: new Color(0.32f, 0.84f, 0.96f, 1f),
                bgColor: new Color(0.10f, 0.06f, 0.21f, 0.97f),
                accentBgColor: new Color(0.42f, 0.18f, 0.72f, 1f),
                cardBgColor: new Color(0.06f, 0.03f, 0.13f, 0.96f),
                headerTitle: "CHIẾN THẮNG — ÁC LINH BỊ PHONG ẤN",
                stampLabel: "BÍ TÍCH HOÀN TẤT: TRỪ TÀ THÀNH CÔNG",
                artworkSprite: PixelArtUIGenerator.GetGhostVictoryArtworkSprite(),
                epilogueText: "Ánh sáng tím từ Cổng Hư Không và làn khói đạn muối đã xé tan lời nguyền trăm năm, trả lại sự tĩnh lặng cho dinh thự.",
                onPlayAgain,
                onReturnToMainMenu);

            HideAll();
        }

        public void ShowForScenario(ScenarioType scenario, string victoryReason)
        {
            HideAll();

            string statsSummary = BuildRunStatsSummary();
            ScenarioType resolvedScenario = scenario == ScenarioType.Ghost ? ScenarioType.Ghost : ScenarioType.Maniac;
            activeRefs = resolvedScenario == ScenarioType.Ghost ? ghostRefs : maniacRefs;

            if (Application.isPlaying)
            {
                BossCodexProgress.UnlockBoss(resolvedScenario);
            }

            if (activeRefs == null || activeRefs.overlayRoot == null)
                return;

            string defaultReason = resolvedScenario == ScenarioType.Ghost
                ? "Bạn đã phong ấn Ác Linh và giải thoát dinh thự!"
                : "Bạn đã tiêu diệt Kẻ Sát Nhân và sống sót thoát khỏi dinh thự!";
            activeRefs.reasonText.text = !string.IsNullOrEmpty(victoryReason) ? victoryReason : defaultReason;
            activeRefs.summaryText.text = statsSummary;

            RefreshDossierCards(activeRefs);
            activeRefs.overlayRoot.SetActive(true);
            activeRefs.overlayRoot.transform.SetAsLastSibling();
            SetStepInternal(VictoryStep.Celebration, animateUnseal: false);
        }

        public void ShowBossDossierStep()
        {
            if (activeRefs == null || activeRefs.overlayRoot == null || !activeRefs.overlayRoot.activeSelf)
                return;

            if (Application.isPlaying)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dossier_Unseal);
            }
            SetStepInternal(VictoryStep.BossDossier, animateUnseal: true);
        }

        public void ReturnToCelebrationStep()
        {
            if (activeRefs == null || activeRefs.overlayRoot == null || !activeRefs.overlayRoot.activeSelf)
                return;

            if (Application.isPlaying)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            }
            SetStepInternal(VictoryStep.Celebration, animateUnseal: false);
        }

        public void HideAll()
        {
            if (unsealAnimCoroutine != null)
            {
                StopCoroutine(unsealAnimCoroutine);
                unsealAnimCoroutine = null;
            }
            currentStep = VictoryStep.None;
            activeRefs = null;
            if (maniacRefs != null && maniacRefs.overlayRoot != null) maniacRefs.overlayRoot.SetActive(false);
            if (ghostRefs != null && ghostRefs.overlayRoot != null) ghostRefs.overlayRoot.SetActive(false);
        }

        private void SetStepInternal(VictoryStep step, bool animateUnseal)
        {
            currentStep = step;
            if (activeRefs == null)
                return;

            if (activeRefs.celebrationRoot != null)
                activeRefs.celebrationRoot.SetActive(step == VictoryStep.Celebration);
            if (activeRefs.dossierRoot != null)
                activeRefs.dossierRoot.SetActive(step == VictoryStep.BossDossier);

            if (step == VictoryStep.BossDossier && animateUnseal && Application.isPlaying &&
                gameObject.activeInHierarchy && activeRefs.dossierFrameRect != null)
            {
                if (unsealAnimCoroutine != null)
                    StopCoroutine(unsealAnimCoroutine);
                unsealAnimCoroutine = StartCoroutine(PlayUnsealPunchRoutine(activeRefs.dossierFrameRect));
            }
            else if (activeRefs.dossierFrameRect != null)
            {
                activeRefs.dossierFrameRect.localScale = Vector3.one;
            }
        }

        private IEnumerator PlayUnsealPunchRoutine(RectTransform target)
        {
            const float dur = 0.28f;
            float t = 0f;
            while (t < dur && target != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float scale = u < 0.55f
                    ? Mathf.Lerp(0.88f, 1.03f, u / 0.55f)
                    : Mathf.Lerp(1.03f, 1.0f, (u - 0.55f) / 0.45f);
                target.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            if (target != null)
                target.localScale = Vector3.one;
            unsealAnimCoroutine = null;
        }

        private static void RefreshDossierCards(BossVictoryModalRefs refs)
        {
            BossDossierProfile profile = BossCodexProgress.GetProfile(refs.scenario);
            if (refs.winConditionCardText != null) refs.winConditionCardText.text = profile.WinConditionVn;
            if (refs.statsWeaknessCardText != null) refs.statsWeaknessCardText.text = profile.StatsAndWeaknessVn;
            if (refs.hiddenSkillsCardText != null) refs.hiddenSkillsCardText.text = profile.HiddenSkillsVn;
            refs.combinedDossierText = profile.CombinedDossierText;

            if (refs.portraitImage != null && refs.portraitImage.sprite == null)
            {
                Sprite portrait = BossCodexProgress.LoadPortraitSprite(refs.scenario);
                if (portrait != null)
                {
                    refs.portraitImage.sprite = portrait;
                    refs.portraitImage.color = Color.white;
                }
            }
        }

        private static string BuildRunStatsSummary()
        {
            PlayerStats ps = FindAnyObjectByType<PlayerStats>();
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            int turns = TurnManager.Instance != null ? TurnManager.Instance.TurnNumber : 0;
            int rooms = rpm != null ? rpm.PlacedRoomsCount : (MansionGraph.Instance != null ? MansionGraph.Instance.AllRooms.Count : 1);
            int eventsDone = RoomEventManager.Instance != null ? RoomEventManager.Instance.CompletedEventsCount : 0;
            string statsLine = ps != null
                ? $"Sức Mạnh: {ps.Might}  |  Tinh Thần: {ps.Sanity}  |  Tốc Độ: {ps.Speed}"
                : "";

            return $"Số lượt Ám Ảnh: {turns}  |  Phòng đã khám phá: {rooms}/11  |  Sự kiện hoàn thành: {eventsDone}/7\n{statsLine}";
        }

        private BossVictoryModalRefs BuildBossVictoryModal(
            Transform parent,
            string name,
            ScenarioType scenario,
            TMP_FontAsset font,
            Color frameColor,
            Color bgColor,
            Color accentBgColor,
            Color cardBgColor,
            string headerTitle,
            string stampLabel,
            Sprite artworkSprite,
            string epilogueText,
            Action onPlayAgain,
            Action onReturnToMainMenu)
        {
            GameObject overlay = new GameObject(name);
            overlay.transform.SetParent(parent, false);
            RectTransform ovRt = overlay.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlay.AddComponent<Image>().color = new Color(0.02f, 0.01f, 0.04f, 0.88f);

            BossVictoryModalRefs refs = new BossVictoryModalRefs
            {
                scenario = scenario,
                overlayRoot = overlay
            };

            // ==================== STEP 1: CELEBRATION ====================
            GameObject celebRoot = new GameObject("Step1_Celebration");
            celebRoot.transform.SetParent(overlay.transform, false);
            RectTransform cRt = celebRoot.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(900f, 650f);
            celebRoot.AddComponent<Image>().color = frameColor;
            refs.celebrationRoot = celebRoot;

            GameObject celebCard = CreateInsetPanel(celebRoot.transform, "Card", bgColor, 6f);

            GameObject stamp = new GameObject("BossStamp");
            stamp.transform.SetParent(celebCard.transform, false);
            RectTransform stRt = stamp.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.5f, 1f);
            stRt.anchorMax = new Vector2(0.5f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -16f);
            stRt.sizeDelta = new Vector2(540f, 38f);
            stamp.AddComponent<Image>().color = accentBgColor;
            CreateText(stamp.transform, "StampText", font, 23, Color.white, Vector2.zero, new Vector2(520f, 34f)).text = stampLabel;

            CreateText(celebCard.transform, "HeaderText", font, 36, frameColor,
                new Vector2(0f, 232f), new Vector2(840f, 48f)).text = headerTitle;

            GameObject artObj = new GameObject("BossVictoryArtwork");
            artObj.transform.SetParent(celebCard.transform, false);
            RectTransform artRt = artObj.AddComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0.5f, 0.5f);
            artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, 92f);
            artRt.sizeDelta = new Vector2(400f, 212f);
            refs.artImage = artObj.AddComponent<Image>();
            refs.artImage.sprite = artworkSprite;
            refs.artImage.preserveAspect = true;
            refs.artImage.raycastTarget = false;

            refs.reasonText = CreateText(celebCard.transform, "ReasonText", font, 26, new Color(1f, 0.95f, 0.80f),
                new Vector2(0f, -48f), new Vector2(820f, 52f));
            refs.reasonText.textWrappingMode = TextWrappingModes.Normal;
            refs.reasonText.enableAutoSizing = true;
            refs.reasonText.fontSizeMin = 20;
            refs.reasonText.fontSizeMax = 26;

            TMP_Text epilogue = CreateText(celebCard.transform, "EpilogueText", font, 22, new Color(0.86f, 0.88f, 0.94f),
                new Vector2(0f, -108f), new Vector2(820f, 54f));
            epilogue.textWrappingMode = TextWrappingModes.Normal;
            epilogue.enableAutoSizing = true;
            epilogue.fontSizeMin = 18;
            epilogue.fontSizeMax = 22;
            epilogue.text = epilogueText;

            refs.summaryText = CreateText(celebCard.transform, "SummaryText", font, 22, new Color(0.78f, 0.86f, 0.94f),
                new Vector2(0f, -172f), new Vector2(820f, 54f));
            refs.summaryText.textWrappingMode = TextWrappingModes.Normal;

            refs.openDossierBtn = CreateActionButton(celebCard.transform, "OpenBossDossierBtn", font,
                "GIẢI MÃ HỒ SƠ MẬT CỦA BOSS  →", accentBgColor, Color.white,
                new Vector2(0f, -246f), new Vector2(430f, 58f), 26);
            refs.openDossierBtn.onClick.AddListener(ShowBossDossierStep);

            // ==================== STEP 2: BOSS WIN-CONDITION DOSSIER ====================
            GameObject dossierRoot = new GameObject("Step2_BossDossier");
            dossierRoot.transform.SetParent(overlay.transform, false);
            RectTransform dRt = dossierRoot.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(1020f, 660f);
            dossierRoot.AddComponent<Image>().color = frameColor;
            refs.dossierRoot = dossierRoot;
            refs.dossierFrameRect = dRt;

            GameObject dCard = CreateInsetPanel(dossierRoot.transform, "Card", bgColor, 6f);

            GameObject dBanner = new GameObject("DossierHeaderBanner");
            dBanner.transform.SetParent(dCard.transform, false);
            RectTransform dbRt = dBanner.AddComponent<RectTransform>();
            dbRt.anchorMin = new Vector2(0.5f, 1f);
            dbRt.anchorMax = new Vector2(0.5f, 1f);
            dbRt.pivot = new Vector2(0.5f, 1f);
            dbRt.anchoredPosition = new Vector2(0f, -14f);
            dbRt.sizeDelta = new Vector2(960f, 48f);
            dBanner.AddComponent<Image>().color = accentBgColor;
            TMP_Text hdrTxt = CreateText(dBanner.transform, "Header", font, 27, Color.white, Vector2.zero, new Vector2(940f, 42f));
            hdrTxt.enableAutoSizing = true;
            hdrTxt.fontSizeMin = 20;
            hdrTxt.fontSizeMax = 27;
            hdrTxt.text = SecretDossierHeader;

            BossDossierProfile profile = BossCodexProgress.GetProfile(scenario);

            // Left column: Framed Boss Portrait + Name + Saved Codex Badge
            GameObject leftCol = new GameObject("BossPortraitColumn");
            leftCol.transform.SetParent(dCard.transform, false);
            RectTransform lcRt = leftCol.AddComponent<RectTransform>();
            lcRt.anchorMin = new Vector2(0.5f, 0.5f);
            lcRt.anchorMax = new Vector2(0.5f, 0.5f);
            lcRt.anchoredPosition = new Vector2(-335f, 6f);
            lcRt.sizeDelta = new Vector2(290f, 444f);
            leftCol.AddComponent<Image>().color = cardBgColor;

            GameObject pFrame = new GameObject("PortraitFrame");
            pFrame.transform.SetParent(leftCol.transform, false);
            RectTransform pfRt = pFrame.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0.5f, 0.5f);
            pfRt.anchorMax = new Vector2(0.5f, 0.5f);
            pfRt.anchoredPosition = new Vector2(0f, 88f);
            pfRt.sizeDelta = new Vector2(210f, 210f);
            pFrame.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.06f, 1f);

            GameObject pImgObj = new GameObject("BossPortrait");
            pImgObj.transform.SetParent(pFrame.transform, false);
            RectTransform piRt = pImgObj.AddComponent<RectTransform>();
            piRt.anchorMin = Vector2.zero;
            piRt.anchorMax = Vector2.one;
            piRt.offsetMin = new Vector2(12f, 12f);
            piRt.offsetMax = new Vector2(-12f, -12f);
            refs.portraitImage = pImgObj.AddComponent<Image>();
            refs.portraitImage.preserveAspect = true;
            refs.portraitImage.raycastTarget = false;
            Sprite loadedPortrait = BossCodexProgress.LoadPortraitSprite(scenario);
            if (loadedPortrait != null)
            {
                refs.portraitImage.sprite = loadedPortrait;
            }
            else if (artworkSprite != null)
            {
                refs.portraitImage.sprite = artworkSprite;
            }

            TMP_Text bossName = CreateText(leftCol.transform, "BossName", font, 26, frameColor,
                new Vector2(0f, -54f), new Vector2(268f, 48f));
            bossName.textWrappingMode = TextWrappingModes.Normal;
            bossName.enableAutoSizing = true;
            bossName.fontSizeMin = 19;
            bossName.fontSizeMax = 26;
            bossName.text = profile.BossNameVn;

            TMP_Text bossSub = CreateText(leftCol.transform, "BossSubtitle", font, 20, new Color(0.84f, 0.86f, 0.94f),
                new Vector2(0f, -104f), new Vector2(264f, 40f));
            bossSub.textWrappingMode = TextWrappingModes.Normal;
            bossSub.text = profile.BossTitleVn;

            GameObject codexBadge = new GameObject("CodexSavedBadge");
            codexBadge.transform.SetParent(leftCol.transform, false);
            RectTransform cbRt = codexBadge.AddComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.5f, 0.5f);
            cbRt.anchorMax = new Vector2(0.5f, 0.5f);
            cbRt.anchoredPosition = new Vector2(0f, -172f);
            cbRt.sizeDelta = new Vector2(260f, 54f);
            codexBadge.AddComponent<Image>().color = new Color(0.12f, 0.34f, 0.22f, 0.95f);
            TMP_Text cbText = CreateText(codexBadge.transform, "BadgeTxt", font, 19, new Color(0.62f, 1.0f, 0.74f),
                Vector2.zero, new Vector2(246f, 48f));
            cbText.textWrappingMode = TextWrappingModes.Normal;
            cbText.text = "✓ ĐÃ LƯU VÀO HỒ SƠ BOSS\n(MỤC MENU CHÍNH)";

            // Right column: 3 Spacious Dossier Cards
            refs.winConditionCardText = CreateDossierCard(
                dCard.transform, font, "Card_WinCondition",
                new Vector2(158f, 148f), new Vector2(660f, 152f),
                new Color(0.95f, 0.28f, 0.32f, 1f), cardBgColor,
                "1. ĐIỀU KIỆN THẮNG CỦA BOSS", new Color(1.0f, 0.92f, 0.65f),
                profile.WinConditionVn);

            refs.statsWeaknessCardText = CreateDossierCard(
                dCard.transform, font, "Card_StatsWeakness",
                new Vector2(158f, 0f), new Vector2(660f, 128f),
                frameColor, cardBgColor,
                "2. CHỈ SỐ & ĐIỂM YẾU CHÍ MẠNG", new Color(0.86f, 0.94f, 1.0f),
                profile.StatsAndWeaknessVn);

            refs.hiddenSkillsCardText = CreateDossierCard(
                dCard.transform, font, "Card_HiddenSkills",
                new Vector2(158f, -142f), new Vector2(660f, 136f),
                new Color(0.74f, 0.48f, 0.96f, 1f), cardBgColor,
                "3. KỸ NĂNG ẨN ĐÃ GIẢI MÃ", new Color(0.94f, 0.86f, 1.0f),
                profile.HiddenSkillsVn);

            refs.combinedDossierText = profile.CombinedDossierText;

            // Bottom Action Row
            refs.backToCelebrationBtn = CreateActionButton(dCard.transform, "BackToCelebrationBtn", font,
                "← XEM LẠI CHIẾN THẮNG", new Color(0.24f, 0.22f, 0.30f, 1f), Color.white,
                new Vector2(-315f, -264f), new Vector2(270f, 52f), 22);
            refs.backToCelebrationBtn.onClick.AddListener(ReturnToCelebrationStep);

            refs.playAgainBtn = CreateActionButton(dCard.transform, "PlayAgainBtn", font,
                "CHƠI LẠI TỪ ĐẦU", accentBgColor, Color.white,
                new Vector2(0f, -264f), new Vector2(290f, 54f), 25);
            if (onPlayAgain != null)
                refs.playAgainBtn.onClick.AddListener(() => onPlayAgain());

            refs.returnMenuBtn = CreateActionButton(dCard.transform, "ReturnMainMenuBtn", font,
                "VỀ MÀN HÌNH CHÍNH", new Color(0.18f, 0.26f, 0.38f, 1f), Color.white,
                new Vector2(315f, -264f), new Vector2(270f, 52f), 22);
            if (onReturnToMainMenu != null)
                refs.returnMenuBtn.onClick.AddListener(() => onReturnToMainMenu());

            overlay.SetActive(false);
            return refs;
        }

        private static GameObject CreateInsetPanel(Transform parent, string name, Color bgColor, float inset)
        {
            GameObject card = new GameObject(name);
            card.transform.SetParent(parent, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = Vector2.zero;
            cardRt.anchorMax = Vector2.one;
            cardRt.offsetMin = new Vector2(inset, inset);
            cardRt.offsetMax = new Vector2(-inset, -inset);
            card.AddComponent<Image>().color = bgColor;
            return card;
        }

        private static TMP_Text CreateDossierCard(
            Transform parent,
            TMP_FontAsset font,
            string name,
            Vector2 pos,
            Vector2 size,
            Color borderColor,
            Color innerColor,
            string title,
            Color bodyColor,
            string bodyText)
        {
            GameObject outer = new GameObject(name);
            outer.transform.SetParent(parent, false);
            RectTransform oRt = outer.AddComponent<RectTransform>();
            oRt.anchorMin = new Vector2(0.5f, 0.5f);
            oRt.anchorMax = new Vector2(0.5f, 0.5f);
            oRt.anchoredPosition = pos;
            oRt.sizeDelta = size;
            outer.AddComponent<Image>().color = borderColor;

            GameObject inner = CreateInsetPanel(outer.transform, "Inner", innerColor, 3f);

            TMP_Text titleTmp = CreateText(inner.transform, "Title", font, 22, borderColor,
                new Vector2(0f, size.y * 0.5f - 20f), new Vector2(size.x - 28f, 28f));
            titleTmp.alignment = TextAlignmentOptions.Left;
            titleTmp.text = title;

            TMP_Text bodyTmp = CreateText(inner.transform, "Body", font, 21, bodyColor,
                new Vector2(0f, -12f), new Vector2(size.x - 28f, size.y - 42f));
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            bodyTmp.textWrappingMode = TextWrappingModes.Normal;
            bodyTmp.enableAutoSizing = true;
            bodyTmp.fontSizeMin = 16;
            bodyTmp.fontSizeMax = 21;
            bodyTmp.text = bodyText;
            return bodyTmp;
        }

        private static Button CreateActionButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Color bgColor, Color textColor, Vector2 pos, Vector2 size, float fontSize)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            RectTransform btnRt = btnObj.AddComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnRt.anchoredPosition = pos;
            btnRt.sizeDelta = size;
            btnObj.AddComponent<Image>().color = bgColor;
            Button btn = btnObj.AddComponent<Button>();
            CreateText(btnObj.transform, "Label", font, fontSize, textColor, Vector2.zero, new Vector2(size.x - 16f, size.y - 8f)).text = label;
            return btn;
        }

        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
