using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.UI
{
    public class HUDCanvasView : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private TMP_Text roomNameText;
        [SerializeField] private TMP_Text phaseTurnText;

        [Header("Stats (Might, Sanity, Speed)")]
        [SerializeField] private Image mightIcon;
        [SerializeField] private TMP_Text mightValueText;
        [SerializeField] private Image sanityIcon;
        [SerializeField] private TMP_Text sanityValueText;
        [SerializeField] private Image speedIcon;
        [SerializeField] private TMP_Text speedValueText;

        [Header("Inventory (3 Slots: Gun, Armor, Shoes)")]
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

        public GameObject GameOverPanel => gameOverPanel;
        public GameObject VictoryPanel => victoryPanel;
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

        public void RefreshHeader(string roomName, string phaseAndTurn)
        {
            if (roomNameText != null)
                roomNameText.text = $"ROOM: {roomName}";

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
                mightValueText.text = $"MIGHT  {might}";

            if (sanityValueText != null)
                sanityValueText.text = $"SANITY  {sanity}";

            if (speedValueText != null)
                speedValueText.text = $"SPEED  {effectiveSpeed}  ({currentSteps}/{maxSteps})";
        }

        public void RefreshInventory(InventoryManager inv)
        {
            bool hasGun = inv != null && inv.HasGun;
            int ammo = inv != null ? inv.GunAmmo : 0;
            bool hasArmor = inv != null && inv.HasArmor;
            bool hasShoes = inv != null && inv.HasShoes;

            Color activeColor = Color.white;
            Color emptyColor = new Color(1f, 1f, 1f, 0.28f);

            if (gunSlotIcon != null) gunSlotIcon.color = hasGun ? activeColor : emptyColor;
            if (gunSlotText != null) gunSlotText.text = hasGun ? $"AMMO {ammo}" : "EMPTY";

            if (armorSlotIcon != null) armorSlotIcon.color = hasArmor ? activeColor : emptyColor;
            if (armorSlotText != null) armorSlotText.text = hasArmor ? $"-{inv.ArmorReduction} DMG" : "EMPTY";

            if (shoesSlotIcon != null) shoesSlotIcon.color = hasShoes ? activeColor : emptyColor;
            if (shoesSlotText != null) shoesSlotText.text = hasShoes ? $"+{inv.SpeedBonus} SPD" : "EMPTY";
        }

        public void SetBanner(string message)
        {
            bool hasMsg = !string.IsNullOrEmpty(message);
            if (bannerPanel != null) bannerPanel.SetActive(hasMsg);
            if (bannerText != null && hasMsg) bannerText.text = message;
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
    }
}
