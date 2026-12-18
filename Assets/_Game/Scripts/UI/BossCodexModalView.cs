using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Events;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Pre-Game Screen "HỒ SƠ BOSS (CODEX)" Modal:
    /// - Lists Maniac and Ghost dossiers.
    /// - Locked entries display mysterious dark silhouettes + "[HỒ SƠ BỊ NIÊM PHONG]" until defeated in a Victory run.
    /// - Unlocked entries show full-color Boss Portrait, win count, Win Condition, Stats & Weakness, and Hidden Skills.
    /// - Supports 2-click Reset Codex confirmation.
    /// </summary>
    public class BossCodexModalView : MonoBehaviour // Lớp quản lý cửa sổ Hồ Sơ Boss hiển thị thông tin các Boss đã mở khóa.
    {
        private GameObject overlayRoot; // GameObject gốc bao bọc toàn bộ bảng popup Hồ Sơ Boss để bật tắt.
        private TMP_Text progressBadgeText; // Văn bản hiển thị huy hiệu tiến độ số lượng Boss người chơi đã mở khóa.
        private Button tabManiacBtn; // Nút bấm chuyển sang tab xem thông tin của Boss Maniac.
        private Image tabManiacBg; // Ảnh nền nút tab Maniac dùng để đổi màu làm nổi bật khi đang chọn.
        private Button tabGhostBtn; // Nút bấm chuyển sang tab xem thông tin của Boss Ghost.
        private Image tabGhostBg; // Ảnh nền nút tab Ghost dùng để đổi màu trạng thái đang chọn.

        private Image portraitImage; // Khung ảnh chân dung minh họa của Boss đang được chọn xem.
        private TMP_Text bossNameText; // Ô chữ hiển thị tên chính thức của Boss trên bảng hồ sơ.
        private TMP_Text bossStatusBadgeText; // Nhãn trạng thái cho biết Boss này đã được mở khóa hay vẫn đang khóa.
        private GameObject lockedBannerObj; // Khối giao diện thông báo khóa hiện ra khi người chơi chưa hạ Boss này.
        private GameObject unlockedCardsObj; // Nhóm các thẻ thông tin chi tiết chỉ hiện khi Boss đã được mở khóa.
        private TMP_Text winCondCardText; // Ô chữ mô tả điều kiện cần thực hiện để đánh bại Boss đó.
        private TMP_Text statsWeaknessCardText;
        private TMP_Text hiddenSkillsCardText;

        private Button resetBtn;
        private TMP_Text resetBtnText;
        private bool pendingResetConfirm = false;
        private ScenarioType selectedBoss = ScenarioType.Maniac;
        private Action onClosed;

        public bool IsShowing => overlayRoot != null && overlayRoot.activeSelf;

        public void Initialize(Transform parent, TMP_FontAsset font, Action closedCallback = null)
        {
            onClosed = closedCallback;
            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            overlayRoot = new GameObject("BossCodex_Overlay");
            overlayRoot.transform.SetParent(parent, false);
            RectTransform ovRt = overlayRoot.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlayRoot.AddComponent<Image>().color = new Color(0.02f, 0.01f, 0.04f, 0.88f);

            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(overlayRoot.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(1040f, 680f);
            frame.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            GameObject card = new GameObject("Card");
            card.transform.SetParent(frame.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(5f, 5f);
            cRt.offsetMax = new Vector2(-5f, -5f);
            card.AddComponent<Image>().color = new Color(0.07f, 0.06f, 0.11f, 0.98f);

            CreateText(card.transform, "Title", activeFont, 32, new Color(0.96f, 0.84f, 0.45f),
                new Vector2(-120f, 294f), new Vector2(720f, 44f), TextAlignmentOptions.Left).text =
                "HỒ SƠ BOSS — LƯU TRỮ ĐIỀU TRA BLACKFORD";

            progressBadgeText = CreateText(card.transform, "ProgressBadge", activeFont, 24, new Color(0.56f, 0.96f, 0.68f),
                new Vector2(360f, 294f), new Vector2(240f, 40f), TextAlignmentOptions.Right);

            // Tabs
            tabManiacBtn = CreateButton(card.transform, "Tab_Maniac", activeFont, "KẺ SÁT NHÂN (MANIAC)",
                new Color(0.48f, 0.14f, 0.18f, 1f), Color.white,
                new Vector2(-240f, 232f), new Vector2(440f, 48f), out tabManiacBg, out _);
            tabManiacBtn.onClick.AddListener(() => SelectBoss(ScenarioType.Maniac));

            tabGhostBtn = CreateButton(card.transform, "Tab_Ghost", activeFont, "ÁC LINH (THE GHOST)",
                new Color(0.24f, 0.16f, 0.36f, 1f), Color.white,
                new Vector2(240f, 232f), new Vector2(440f, 48f), out tabGhostBg, out _);
            tabGhostBtn.onClick.AddListener(() => SelectBoss(ScenarioType.Ghost));

            // Left column: Portrait + Name + Status
            GameObject leftCol = new GameObject("LeftPortraitCol");
            leftCol.transform.SetParent(card.transform, false);
            RectTransform lcRt = leftCol.AddComponent<RectTransform>();
            lcRt.anchorMin = new Vector2(0.5f, 0.5f);
            lcRt.anchorMax = new Vector2(0.5f, 0.5f);
            lcRt.anchoredPosition = new Vector2(-345f, -20f);
            lcRt.sizeDelta = new Vector2(290f, 418f);
            leftCol.AddComponent<Image>().color = new Color(0.11f, 0.09f, 0.16f, 0.96f);

            GameObject pFrame = new GameObject("PortraitFrame");
            pFrame.transform.SetParent(leftCol.transform, false);
            RectTransform pfRt = pFrame.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0.5f, 0.5f);
            pfRt.anchorMax = new Vector2(0.5f, 0.5f);
            pfRt.anchoredPosition = new Vector2(0f, 82f);
            pfRt.sizeDelta = new Vector2(210f, 210f);
            pFrame.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.05f, 1f);

            GameObject pImg = new GameObject("Portrait");
            pImg.transform.SetParent(pFrame.transform, false);
            RectTransform piRt = pImg.AddComponent<RectTransform>();
            piRt.anchorMin = Vector2.zero;
            piRt.anchorMax = Vector2.one;
            piRt.offsetMin = new Vector2(12f, 12f);
            piRt.offsetMax = new Vector2(-12f, -12f);
            portraitImage = pImg.AddComponent<Image>();
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;

            bossNameText = CreateText(leftCol.transform, "BossName", activeFont, 26, new Color(0.98f, 0.86f, 0.50f),
                new Vector2(0f, -66f), new Vector2(268f, 54f), TextAlignmentOptions.Center);
            bossNameText.textWrappingMode = TextWrappingModes.Normal;
            bossNameText.enableAutoSizing = true;
            bossNameText.fontSizeMin = 19;
            bossNameText.fontSizeMax = 26;

            bossStatusBadgeText = CreateText(leftCol.transform, "StatusBadge", activeFont, 21, new Color(0.84f, 0.86f, 0.94f),
                new Vector2(0f, -142f), new Vector2(260f, 68f), TextAlignmentOptions.Center);
            bossStatusBadgeText.textWrappingMode = TextWrappingModes.Normal;

            // Right column: Locked Banner OR Unlocked 3 Cards
            GameObject rightCol = new GameObject("RightInfoCol");
            rightCol.transform.SetParent(card.transform, false);
            RectTransform rcRt = rightCol.AddComponent<RectTransform>();
            rcRt.anchorMin = new Vector2(0.5f, 0.5f);
            rcRt.anchorMax = new Vector2(0.5f, 0.5f);
            rcRt.anchoredPosition = new Vector2(158f, -20f);
            rcRt.sizeDelta = new Vector2(664f, 418f);

            // Locked View
            lockedBannerObj = new GameObject("LockedPanel");
            lockedBannerObj.transform.SetParent(rightCol.transform, false);
            RectTransform lbRt = lockedBannerObj.AddComponent<RectTransform>();
            lbRt.anchorMin = Vector2.zero;
            lbRt.anchorMax = Vector2.one;
            lbRt.offsetMin = Vector2.zero;
            lbRt.offsetMax = Vector2.zero;
            lockedBannerObj.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.09f, 0.96f);

            CreateText(lockedBannerObj.transform, "LockStamp", activeFont, 34, new Color(0.95f, 0.28f, 0.34f),
                new Vector2(0f, 68f), new Vector2(600f, 48f), TextAlignmentOptions.Center).text = "[ HỒ SƠ BỊ NIÊM PHONG ]";

            TMP_Text lockBody = CreateText(lockedBannerObj.transform, "LockDesc", activeFont, 24, new Color(0.80f, 0.84f, 0.92f),
                new Vector2(0f, -24f), new Vector2(580f, 130f), TextAlignmentOptions.Center);
            lockBody.textWrappingMode = TextWrappingModes.Normal;
            lockBody.text =
                "Chưa có dữ liệu điều tra về thực thể này.\n\n" +
                "Hãy bước vào Dinh Thự Blackford và đánh bại Boss này để giải mã Điều Kiện Thắng, Điểm Yếu và Kỹ Năng Ẩn!";

            // Unlocked Cards View
            unlockedCardsObj = new GameObject("UnlockedCards");
            unlockedCardsObj.transform.SetParent(rightCol.transform, false);
            RectTransform ucRt = unlockedCardsObj.AddComponent<RectTransform>();
            ucRt.anchorMin = Vector2.zero;
            ucRt.anchorMax = Vector2.one;
            ucRt.offsetMin = Vector2.zero;
            ucRt.offsetMax = Vector2.zero;

            winCondCardText = CreateCard(unlockedCardsObj.transform, activeFont, "WinCond",
                new Vector2(0f, 136f), new Vector2(660f, 140f),
                new Color(0.95f, 0.28f, 0.32f, 1f), "1. ĐIỀU KIỆN THẮNG CỦA BOSS", new Color(1.0f, 0.92f, 0.65f));

            statsWeaknessCardText = CreateCard(unlockedCardsObj.transform, activeFont, "StatsWeak",
                new Vector2(0f, -2f), new Vector2(660f, 124f),
                new Color(0.32f, 0.84f, 0.96f, 1f), "2. CHỈ SỐ & ĐIỂM YẾU", new Color(0.86f, 0.94f, 1.0f));

            hiddenSkillsCardText = CreateCard(unlockedCardsObj.transform, activeFont, "HiddenSkills",
                new Vector2(0f, -138f), new Vector2(660f, 132f),
                new Color(0.74f, 0.48f, 0.96f, 1f), "3. KỸ NĂNG ẨN", new Color(0.94f, 0.86f, 1.0f));

            // Bottom buttons
            resetBtn = CreateButton(card.transform, "ResetCodexBtn", activeFont, "ĐẶT LẠI TIẾN ĐỘ",
                new Color(0.24f, 0.14f, 0.16f, 1f), new Color(0.95f, 0.72f, 0.72f),
                new Vector2(-335f, -278f), new Vector2(280f, 44f), out _, out resetBtnText);
            resetBtn.onClick.AddListener(HandleResetClick);

            Button closeBtn = CreateButton(card.transform, "CloseBtn", activeFont, "ĐÓNG HỒ SƠ",
                new Color(0.56f, 0.14f, 0.18f, 1f), Color.white,
                new Vector2(345f, -278f), new Vector2(260f, 48f), out _, out _);
            closeBtn.onClick.AddListener(Hide);

            overlayRoot.SetActive(false);
        }

        public void Show(ScenarioType initialBoss = ScenarioType.Maniac)
        {
            if (overlayRoot == null)
                return;
            pendingResetConfirm = false;
            selectedBoss = initialBoss == ScenarioType.Ghost ? ScenarioType.Ghost : ScenarioType.Maniac;
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            RefreshView();
        }

        public void Hide()
        {
            pendingResetConfirm = false;
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            onClosed?.Invoke();
        }

        public void HideSilent()
        {
            pendingResetConfirm = false;
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
        }

        private void SelectBoss(ScenarioType scenario)
        {
            selectedBoss = scenario;
            pendingResetConfirm = false;
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            RefreshView();
        }

        private void HandleResetClick()
        {
            if (!pendingResetConfirm)
            {
                pendingResetConfirm = true;
                if (resetBtnText != null) resetBtnText.text = "BẤM LẠI ĐỂ XÓA HỒ SƠ!";
                if (Application.isPlaying) AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                return;
            }

            pendingResetConfirm = false;
            BossCodexProgress.ResetCodex();
            if (Application.isPlaying) AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            RefreshView();
        }

        public void RefreshView()
        {
            if (progressBadgeText != null)
            {
                progressBadgeText.text = $"ĐÃ GIẢI MÃ: {BossCodexProgress.UnlockedCount}/2";
            }

            if (resetBtnText != null && !pendingResetConfirm)
            {
                resetBtnText.text = "ĐẶT LẠI TIẾN ĐỘ";
            }

            if (tabManiacBg != null)
            {
                tabManiacBg.color = selectedBoss == ScenarioType.Maniac
                    ? new Color(0.68f, 0.14f, 0.18f, 1f)
                    : new Color(0.24f, 0.16f, 0.18f, 1f);
            }
            if (tabGhostBg != null)
            {
                tabGhostBg.color = selectedBoss == ScenarioType.Ghost
                    ? new Color(0.42f, 0.18f, 0.72f, 1f)
                    : new Color(0.18f, 0.14f, 0.28f, 1f);
            }

            bool unlocked = BossCodexProgress.IsUnlocked(selectedBoss);
            int wins = BossCodexProgress.GetWinCount(selectedBoss);
            BossDossierProfile profile = BossCodexProgress.GetProfile(selectedBoss);

            Sprite portrait = BossCodexProgress.LoadPortraitSprite(selectedBoss);
            if (portraitImage != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.color = unlocked ? Color.white : new Color(0.03f, 0.03f, 0.05f, 0.96f);
            }

            if (bossNameText != null)
            {
                bossNameText.text = unlocked
                    ? profile.BossNameVn
                    : (selectedBoss == ScenarioType.Ghost ? "THỰC THỂ BÍ ẨN #02" : "THỰC THỂ BÍ ẨN #01");
            }

            if (bossStatusBadgeText != null)
            {
                bossStatusBadgeText.color = unlocked ? new Color(0.55f, 1.0f, 0.68f) : new Color(0.95f, 0.45f, 0.48f);
                bossStatusBadgeText.text = unlocked
                    ? $"✓ ĐÃ GIẢI MÃ\nSố lần đánh bại: {wins}"
                    : "✖ CHƯA KHÁM PHÁ\nThắng trận để mở khóa";
            }

            if (lockedBannerObj != null) lockedBannerObj.SetActive(!unlocked);
            if (unlockedCardsObj != null) unlockedCardsObj.SetActive(unlocked);

            if (unlocked)
            {
                if (winCondCardText != null) winCondCardText.text = profile.WinConditionVn;
                if (statsWeaknessCardText != null) statsWeaknessCardText.text = profile.StatsAndWeaknessVn;
                if (hiddenSkillsCardText != null) hiddenSkillsCardText.text = profile.HiddenSkillsVn;
            }
        }

        private static TMP_Text CreateCard(
            Transform parent, TMP_FontAsset font, string name,
            Vector2 pos, Vector2 size, Color borderCol, string title, Color bodyCol)
        {
            GameObject outer = new GameObject(name);
            outer.transform.SetParent(parent, false);
            RectTransform oRt = outer.AddComponent<RectTransform>();
            oRt.anchorMin = new Vector2(0.5f, 0.5f);
            oRt.anchorMax = new Vector2(0.5f, 0.5f);
            oRt.anchoredPosition = pos;
            oRt.sizeDelta = size;
            outer.AddComponent<Image>().color = borderCol;

            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(outer.transform, false);
            RectTransform iRt = inner.AddComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero;
            iRt.anchorMax = Vector2.one;
            iRt.offsetMin = new Vector2(3f, 3f);
            iRt.offsetMax = new Vector2(-3f, -3f);
            inner.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.09f, 0.98f);

            CreateText(inner.transform, "Header", font, 21, borderCol,
                new Vector2(0f, size.y * 0.5f - 19f), new Vector2(size.x - 24f, 26f), TextAlignmentOptions.Left).text = title;

            TMP_Text body = CreateText(inner.transform, "Body", font, 20, bodyCol,
                new Vector2(0f, -12f), new Vector2(size.x - 24f, size.y - 38f), TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 15;
            body.fontSizeMax = 20;
            return body;
        }

        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 pos, Vector2 sizeDelta, TextAlignmentOptions align)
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
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Color bgCol, Color txtCol, Vector2 pos, Vector2 size,
            out Image bgImg, out TMP_Text lblTxt)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            bgImg = go.AddComponent<Image>();
            bgImg.color = bgCol;
            Button btn = go.AddComponent<Button>();
            lblTxt = CreateText(go.transform, "Label", font, 22, txtCol, Vector2.zero, new Vector2(size.x - 14f, size.y - 6f), TextAlignmentOptions.Center);
            lblTxt.text = label;
            return btn;
        }
    }
}
