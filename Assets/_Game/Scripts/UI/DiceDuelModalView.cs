using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Combat;

namespace HauntedMansion.UI
{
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

        private void Awake()
        {
            if (modalCard != null)
            {
                modalCard.SetActive(false);
            }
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

        public void ShowDuel(DuelResult result)
        {
            if (modalCard != null)
            {
                modalCard.SetActive(true);
            }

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

            if (playerTotalText != null)
                playerTotalText.text = $"BẠN: {result.playerRoll}";

            if (monsterTotalText != null)
                monsterTotalText.text = $"QUÁI: {result.monsterRoll}";

            if (outcomeText != null)
            {
                string extra = result.monsterStunned ? " | QUÁI BỊ CHOÁNG!" : "";
                outcomeText.text = $"Chênh lệch: {result.delta} | Sát thương: {result.damage}{extra}";
            }

            ApplyDiceSlots(playerDiceSlots, result.playerRolls);
            ApplyDiceSlots(monsterDiceSlots, result.monsterRolls);
        }

        public void Hide()
        {
            if (modalCard != null)
            {
                modalCard.SetActive(false);
            }
        }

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

        private void ApplyDiceSlots(Image[] slots, int[] rolls)
        {
            if (slots == null)
                return;

            int count = rolls != null ? rolls.Length : 0;
            for (int i = 0; i < slots.Length; i++)
            {
                Image slot = slots[i];
                if (slot == null)
                    continue;

                if (i < count)
                {
                    slot.gameObject.SetActive(true);
                    slot.sprite = GetSpriteForFace(rolls[i]);
                    slot.color = Color.white;
                }
                else
                {
                    slot.gameObject.SetActive(false);
                }
            }
        }
    }
}
