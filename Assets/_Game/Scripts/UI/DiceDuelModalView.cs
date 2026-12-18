using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Combat;

namespace HauntedMansion.UI
{
    // Điều khiển hộp thoại UI hiển thị kết quả tung xúc xắc khi người chơi và quái giao tranh.
    public class DiceDuelModalView : MonoBehaviour
    {
        [Header("Modal Root")]
        [SerializeField] private GameObject modalCard;

        [Header("Dice Face Sprites (0, 1, 2)")]
        [SerializeField] private Sprite diceFace0;
        [SerializeField] private Sprite diceFace1;
        [SerializeField] private Sprite diceFace2;

        [Header("Duel Labels")]
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text playerTotalText;
        [SerializeField] private TMP_Text monsterTotalText;
        [SerializeField] private TMP_Text outcomeText;

        [Header("Dice Slot Images")]
        [SerializeField] private Image[] playerDiceSlots;
        [SerializeField] private Image[] monsterDiceSlots;

        public bool IsShowing => modalCard != null && modalCard.activeSelf;
        public Sprite DiceFace0 => diceFace0;
        public Sprite DiceFace1 => diceFace1;
        public Sprite DiceFace2 => diceFace2;
        public Image[] PlayerDiceSlots => playerDiceSlots;
        public Image[] MonsterDiceSlots => monsterDiceSlots;
        public TMP_Text HeaderText => headerText;
        public TMP_Text OutcomeText => outcomeText;

        // Ẩn thẻ modal mặc định khi khởi tạo và đảm bảo áp dụng đúng font Gothic.
        private void Awake()
        {
            // Tắt khung modal lúc đầu để chỉ hiện khi có trận giao tranh.
            if (modalCard != null)
            {
                modalCard.SetActive(false);
            }
            EnsureGothicFont();
        }

        // Tìm hoặc thêm GothicFontReplacer rồi áp dụng font thống nhất cho toàn bộ nhãn văn bản.
        public void EnsureGothicFont()
        {
            var replacer = GetComponent<GothicFontReplacer>();
            if (replacer == null)
            {
                replacer = gameObject.AddComponent<GothicFontReplacer>();
            }
            replacer.ApplyGothicFont();
        }

        // Mở modal và đổ toàn bộ thông tin kết quả giao tranh (tiêu đề, tổng điểm, sát thương, từng mặt xúc xắc).
        public void ShowDuel(DuelResult result)
        {
            // Hiển thị thẻ modal kết quả giao tranh.
            if (modalCard != null)
            {
                modalCard.SetActive(true);
            }

            // Đổi tiêu đề và màu chữ theo kết quả: Thắng (xanh lá), Hòa (vàng), Thua (đỏ).
            if (headerText != null)
            {
                if (result.isPlayerWinner)
                {
                    headerText.text = "THẮNG GIAO TRANH";
                    headerText.color = new Color(0.35f, 0.95f, 0.45f);
                }
                else if (result.isTie)
                {
                    headerText.text = "HÒA XÚC XẮC";
                    headerText.color = new Color(1f, 0.85f, 0.3f);
                }
                else
                {
                    headerText.text = "THUA GIAO TRANH";
                    headerText.color = new Color(0.95f, 0.3f, 0.3f);
                }
            }

            // Cập nhật tổng điểm tung xúc xắc của người chơi và quái.
            if (playerTotalText != null)
                playerTotalText.text = $"BẠN: {result.playerRoll}";

            if (monsterTotalText != null)
                monsterTotalText.text = $"QUÁI: {result.monsterRoll}";

            // Hiển thị chênh lệch điểm, sát thương và ghi chú choáng nếu quái bị đánh choáng.
            if (outcomeText != null)
            {
                string extra = result.monsterStunned ? " | QUÁI BỊ CHOÁNG!" : "";
                outcomeText.text = $"Chênh lệch: {result.delta} | Sát thương: {result.damage}{extra}";
            }

            // Hiển thị từng sprite mặt xúc xắc của cả hai bên lên các ô Image tương ứng.
            ApplyDiceSlots(playerDiceSlots, result.playerRolls);
            ApplyDiceSlots(monsterDiceSlots, result.monsterRolls);
        }

        // Ẩn hộp thoại kết quả giao tranh xúc xắc.
        public void Hide()
        {
            if (modalCard != null)
            {
                modalCard.SetActive(false);
            }
        }

        // Trả về sprite mặt xúc xắc tương ứng với giá trị điểm 0, 1 hoặc 2 (mặc định mặt 0).
        public Sprite GetSpriteForFace(int face)
        {
            switch (face)
            {
                case 0: return diceFace0;
                case 1: return diceFace1;
                case 2: return diceFace2;
                default: return diceFace0;
            }
        }

        // Cập nhật danh sách ô ảnh xúc xắc theo mảng kết quả tung: ô có dữ liệu thì bật và gán sprite, ô thừa thì ẩn.
        private void ApplyDiceSlots(Image[] slots, int[] rolls)
        {
            // Bỏ qua nếu chưa gán mảng ô Image trong Inspector.
            if (slots == null)
                return;

            // Xác định số viên xúc xắc thực tế đã tung để bật đúng bấy nhiêu ô.
            int count = rolls != null ? rolls.Length : 0;
            for (int i = 0; i < slots.Length; i++)
            {
                Image slot = slots[i];
                if (slot == null)
                    continue;

                // Nếu còn dữ liệu viên xúc xắc tại chỉ số i thì bật ô và gán mặt tương ứng.
                if (i < count)
                {
                    slot.gameObject.SetActive(true);
                    slot.sprite = GetSpriteForFace(rolls[i]);
                    slot.color = Color.white;
                }
                else
                {
                    // Ẩn các ô xúc xắc dư không dùng tới trong lượt tung này.
                    slot.gameObject.SetActive(false);
                }
            }
        }
    }
}
