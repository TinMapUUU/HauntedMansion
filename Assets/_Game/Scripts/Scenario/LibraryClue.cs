using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Dice;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    public class LibraryClue : MonoBehaviour
    {
        [SerializeField] private RoomZone libraryRoom;
        [SerializeField] private int requiredSanityRoll = 2;

        private bool clueClaimed = false;

        public void Configure(RoomZone room)
        {
            libraryRoom = room;
        }

        private void Awake()
        {
            ResolveLibraryRoom();
        }

        private void ResolveLibraryRoom()
        {
            if (libraryRoom == null)
            {
                libraryRoom = GetComponentInParent<RoomZone>()
                    ?? GetComponent<RoomZone>()
                    ?? GetComponentInParent<RoomPiece>()?.GetRoomZone();
            }
        }

        private void Update()
        {
            if (clueClaimed)
                return;

            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                return;

            TryInvestigateLibrary();
        }

        public bool TryInvestigateLibrary(PlayerRoomTracker player = null, int forcedRoll = -1)
        {
            if (clueClaimed)
                return false;

            ResolveLibraryRoom();

            if (player == null)
            {
                player = FindAnyObjectByType<PlayerRoomTracker>();
            }

            if (player == null || player.CurrentRoom == null)
                return false;

            bool inLibrary = player.CurrentRoom == libraryRoom ||
                             (!string.IsNullOrEmpty(player.CurrentRoom.roomName) && player.CurrentRoom.roomName.ToLowerInvariant().Contains("library"));

            if (!inLibrary)
                return false;

            PlayerStats stats = player.GetComponent<PlayerStats>();
            if (stats == null || stats.IsDead)
                return false;

            // Roll Sanity dice or use forced roll
            int sanityDice = Mathf.Max(1, stats.Sanity);
            int roll = forcedRoll >= 0 ? forcedRoll : DiceSystem.RollTotal(sanityDice, "Library Sanity Investigation Roll");

            Debug.Log($"[LibraryClue] Sanity Investigation Roll: {roll} (Required: {requiredSanityRoll})");

            if (roll >= requiredSanityRoll)
            {
                clueClaimed = true;
                stats.Heal(StatType.Sanity, 1);

                string clueText = "CLUE REVEALED: 'The dusty tome reveals: The Spectre feeds on lost minions, but flee when an investigator carries items! The iron chandelier in the Wine Cellar holds enough weight to crush even an immortal Maniac!'";
                Debug.LogWarning($"[LibraryClue] SUCCESS! Granted +1 Sanity (New Sanity: {stats.Sanity}). {clueText}");

                if (ScenarioManager.Instance != null)
                {
                    ScenarioManager.Instance.RevealClue(clueText);
                }

                return true;
            }
            else
            {
                Debug.Log("[LibraryClue] The occult symbols swim before your eyes. You fail to decipher the tome (Roll was < 2). Try again later!");
                return false;
            }
        }
    }
}
