using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    public class MirrorRoomRitual : MonoBehaviour
    {
        [Header("Room & Interaction")]
        [SerializeField] private RoomZone mirrorRoom;
        [SerializeField] private BoxCollider2D interactionZone;
        [SerializeField] private int requiredItemCount = 3;

        [Header("Ritual Settings & Feedback")]
        [SerializeField] private string ritualSuccessMessage = "The sacred ritual banishes the Ghost into the ethereal void! Victory!";
        [SerializeField] private float victoryUiDelay = 0.5f;

        private readonly List<Collider2D> zoneHits = new List<Collider2D>();
        private bool playerInRange = false;
        private bool ritualCompleted = false;

        public bool RitualCompleted => ritualCompleted;
        public int RequiredItemCount => requiredItemCount;
        public BoxCollider2D InteractionZone => interactionZone;
        public RoomZone MirrorRoom => mirrorRoom;

        public event Action OnRitualSuccess;

        private void Awake()
        {
            ResolveMirrorRoom();
            if (interactionZone == null)
            {
                interactionZone = GetComponent<BoxCollider2D>();
            }
        }

        public void Configure(RoomZone room, BoxCollider2D zone, int reqItems = 3)
        {
            mirrorRoom = room;
            interactionZone = zone;
            requiredItemCount = reqItems;
        }

        private void ResolveMirrorRoom()
        {
            if (mirrorRoom == null)
            {
                mirrorRoom = GetComponentInParent<RoomZone>() ?? GetComponentInParent<RoomPiece>()?.GetRoomZone();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerRoomTracker>() != null)
            {
                playerInRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerRoomTracker>() != null)
            {
                playerInRange = false;
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryPerformRitual();
            }
        }

        /// <summary>
        /// Attempts to perform the ritual. Can be called with explicit player tracker for automated unit tests.
        /// </summary>
        public bool TryPerformRitual(PlayerRoomTracker explicitPlayer = null)
        {
            // 4. Chưa thực hiện tế lễ thành công trước đó (prevent multiple activations)
            if (ritualCompleted)
                return false;

            ResolveMirrorRoom();

            PlayerRoomTracker player = explicitPlayer;
            if (player == null)
            {
                player = FindPlayerInZone();
            }

            // 2. Player phải ở trong phạm vi tương tác tế lễ
            if (player == null || !IsPlayerInZone(player))
            {
                return false;
            }

            // 1. Player phải có đủ 3 món đồ trong Inventory
            InventoryManager inv = InventoryManager.Instance;
            int count = inv != null ? inv.ItemCount : 0;
            if (count < requiredItemCount)
            {
                Debug.Log($"[MirrorRoomRitual] Ritual cannot proceed. Requires {requiredItemCount} items, but player only has {count}.");
                return false;
            }

            // Hợp lệ: Kích hoạt tế lễ
            ritualCompleted = true;
            Debug.LogWarning("[MirrorRoomRitual] *** RITUAL COMPLETED SUCCESSFULLY! BANISHING GHOST! ***");

            // Gọi API tiêu diệt Ghost, không phải Maniac
            MonsterStats ghost = FindGhost();
            if (ghost != null)
            {
                Debug.Log($"[MirrorRoomRitual] Banishment spell cast upon {ghost.Type}! Dealing lethal damage via Death API...");
                ghost.TakeDamage(Mathf.Max(999, ghost.Health));
            }
            else
            {
                Debug.LogWarning("[MirrorRoomRitual] No active Ghost found in scene. Proceeding safely without null error.");
            }

            // Kích hoạt Victory qua cơ chế sẵn có nếu có API
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerVictory(ritualSuccessMessage, victoryUiDelay);
            }

            OnRitualSuccess?.Invoke();
            return true;
        }

        public bool IsPlayerInZone(PlayerRoomTracker player)
        {
            if (player == null)
                return false;

            if (interactionZone == null)
                return playerInRange;

            // Direct point overlap
            Vector2 playerPos = player.transform.position;
            if (interactionZone.OverlapPoint(playerPos))
                return true;

            // Box overlap taking rotation and transform into account
            Transform zoneTransform = interactionZone.transform;
            Vector3 scale = zoneTransform.lossyScale;
            Vector2 size = Vector2.Scale(interactionZone.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
            zoneHits.Clear();
            Physics2D.OverlapBox(zoneTransform.TransformPoint(interactionZone.offset), size, zoneTransform.eulerAngles.z, filter, zoneHits);

            foreach (var hit in zoneHits)
            {
                if (hit != null && (hit.gameObject == player.gameObject || hit.transform.IsChildOf(player.transform) || player.transform.IsChildOf(hit.transform)))
                {
                    return true;
                }
            }

            return playerInRange;
        }

        private PlayerRoomTracker FindPlayerInZone()
        {
            if (interactionZone != null)
            {
                Transform zoneTransform = interactionZone.transform;
                Vector3 scale = zoneTransform.lossyScale;
                Vector2 size = Vector2.Scale(interactionZone.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
                ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
                zoneHits.Clear();
                Physics2D.OverlapBox(zoneTransform.TransformPoint(interactionZone.offset), size, zoneTransform.eulerAngles.z, filter, zoneHits);

                foreach (var hit in zoneHits)
                {
                    PlayerRoomTracker p = hit.GetComponentInParent<PlayerRoomTracker>();
                    if (p != null && p.isActiveAndEnabled)
                        return p;
                }
            }

            PlayerRoomTracker anyPlayer = FindAnyObjectByType<PlayerRoomTracker>();
            if (anyPlayer != null && IsPlayerInZone(anyPlayer))
                return anyPlayer;

            return null;
        }

        private MonsterStats FindGhost()
        {
            if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
            {
                if (HauntSpawnManager.Instance.SpawnedBoss.Type == MonsterType.Ghost)
                    return HauntSpawnManager.Instance.SpawnedBoss;
            }

            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            foreach (var m in monsters)
            {
                if (m != null && m.Type == MonsterType.Ghost && m.Health > 0)
                {
                    return m;
                }
            }

            return null;
        }
    }
}
