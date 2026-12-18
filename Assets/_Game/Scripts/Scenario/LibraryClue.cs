using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    public class LibraryClue : MonoBehaviour
    {
        public enum ClueState
        {
            Available,
            Rolling,
            Failed,
            Collected
        }

        [SerializeField] private RoomZone libraryRoom; // Tham chiếu tới vùng phòng Thư Viện nơi đặt cổ thư manh mối.
        [SerializeField] private int requiredSanityRoll = 3; // Ngưỡng điểm Sanity tối thiểu (3) cần tung đạt để giải mã cổ thư.
        [SerializeField] private BoxCollider2D interactionZone; // Vùng trigger bao quanh bàn sách để nhận biết người chơi lại gần.
        [SerializeField] private SpriteRenderer clueVisual; // Hình ảnh hiển thị cuốn cổ thư và ánh sáng gợi ý trong phòng.

        public const string ClueText = "MANH MỐI MẬT MÃ: Cuốn cổ thư hé lộ bí thuật đối phó các thực thể trong dinh thự — nghi lễ phong ấn tại Phòng Gương cần đủ 3 vật phẩm kết hợp với mật mã này; còn chiếc đèn chùm sắt ở Hầm Rượu là khắc tinh duy nhất của Kẻ Sát Nhân."; // Hằng số nội dung manh mối tiết lộ cách đánh bại Ghost và Maniac.
        private readonly List<Collider2D> zoneHits = new List<Collider2D>(); // Danh sách tái sử dụng để dò collider đang chồng vào vùng tương tác.

        public ClueState State { get; private set; } // Trạng thái hiện tại của manh mối (chưa đọc, đang chờ hay đã thu thập).
        public bool IsCollected => State == ClueState.Collected; // Thuộc tính nhanh kiểm tra người chơi đã giải mã xong manh mối chưa.
        public int LastCollectedFrame { get; private set; } = -1; // Lưu số frame vừa nhặt manh mối để tránh phím E kích hoạt trùng vật khác.
        public int RequiredSanityRoll => requiredSanityRoll; // Cho phép các script khác đọc ngưỡng điểm Sanity cần thiết.

        public void Configure(RoomZone room) // Hàm gắn liên kết phòng Thư Viện khi phòng được sinh động vào map.
        {
            libraryRoom = room; // Gán tham chiếu phòng Thư Viện vừa được khởi tạo cho đối tượng.
        }

        /// <summary>
        /// Marks the Library clue as collected when resolved through the Library Betrayal Room Event.
        /// </summary>
        public void MarkCollectedFromRoomEvent()
        {
            if (IsCollected)
                return;

            State = ClueState.Collected;
            LastCollectedFrame = Time.frameCount;
            if (clueVisual != null)
                clueVisual.enabled = false;
            ScenarioManager.Instance?.RevealClue(ClueText);
        }

        private void Awake()
        {
            ResolveLibraryRoom();
        }

        private void ResolveLibraryRoom()
        {
            if (libraryRoom == null)
                libraryRoom = GetComponentInParent<RoomZone>() ?? GetComponentInParent<RoomPiece>()?.GetRoomZone();
        }

        private void Update()
        {
            if (ModalInputLock.IsInputBlocked)
                return;

            // Yield to Betrayal-style Library Room Event when that event hasn't been completed yet
            if (HauntedMansion.Events.RoomEventManager.Instance != null &&
                !HauntedMansion.Events.RoomEventManager.Instance.IsEventCompleted("Library"))
                return;

            TryInteract(Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
        }

        private bool TryInteract(bool interactPressed, int forcedRoll = -1)
        {
            return interactPressed && interactionZone != null && TryInvestigateLibrary(forcedRoll: forcedRoll);
        }

        /// <summary>
        /// True when this LibraryClue is currently eligible for direct [E] interaction
        /// (uncollected, not yielding to an uncompleted Library Room Event, and player is inside interactionZone).
        /// </summary>
        public bool IsActiveForDirectInteract(PlayerRoomTracker player = null)
        {
            if (State == ClueState.Rolling || IsCollected || !isActiveAndEnabled || interactionZone == null)
                return false;

            if (HauntedMansion.Events.RoomEventManager.Instance != null &&
                !HauntedMansion.Events.RoomEventManager.Instance.IsEventCompleted("Library"))
                return false;

            ResolveLibraryRoom();
            PlayerRoomTracker inZone = FindPlayerInZone(player);
            if (inZone == null || !inZone.TryGetComponent(out PlayerStats stats) || !stats.isActiveAndEnabled || stats.IsDead)
                return false;

            return true;
        }

        public bool TryInvestigateLibrary(PlayerRoomTracker player = null, int forcedRoll = -1)
        {
            if (State == ClueState.Rolling || IsCollected || !isActiveAndEnabled)
                return false;

            ResolveLibraryRoom();
            if (interactionZone != null)
                player = FindPlayerInZone(player);

            if (player == null || libraryRoom == null || player.CurrentRoom != libraryRoom ||
                !player.isActiveAndEnabled || !player.TryGetComponent(out PlayerStats stats) ||
                !stats.isActiveAndEnabled || stats.IsDead)
                return false;

            State = ClueState.Rolling;
            try
            {
                int diceCount = Mathf.Max(1, stats.Sanity);
                int roll = forcedRoll >= 0 ? forcedRoll : DiceSystem.RollTotal(diceCount, "Library Sanity Investigation Roll");
                Debug.Log($"[LibraryClue] Sanity check: {roll} (difficulty {requiredSanityRoll}).", this);

                if (roll < requiredSanityRoll)
                {
                    Debug.Log("[LibraryClue] Sanity check failed. You may try again.", this);
                    return false;
                }

                // Dice notifications are synchronous and may change the actor or room.
                if (!isActiveAndEnabled || player == null || !player.isActiveAndEnabled ||
                    stats == null || !stats.isActiveAndEnabled || stats.IsDead ||
                    player.CurrentRoom != libraryRoom ||
                    (interactionZone != null && FindPlayerInZone(player) == null))
                    return false;

                State = ClueState.Collected;
                LastCollectedFrame = Time.frameCount;
                if (clueVisual != null)
                    clueVisual.enabled = false;
                stats.Heal(StatType.Sanity, 1);
                Debug.Log($"[LibraryClue] Clue discovered. Sanity: {stats.Sanity}.", this);
                ScenarioManager.Instance?.RevealClue(ClueText);
                return true;
            }
            finally
            {
                if (State == ClueState.Rolling)
                    State = ClueState.Failed;
            }
        }

        private PlayerRoomTracker FindPlayerInZone(PlayerRoomTracker requiredPlayer)
        {
            if (!interactionZone.isActiveAndEnabled || libraryRoom == null)
                return null;

            Physics2D.SyncTransforms();
            Transform zoneTransform = interactionZone.transform;
            Vector3 scale = zoneTransform.lossyScale;
            Vector2 size = Vector2.Scale(interactionZone.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
            zoneHits.Clear();
            Physics2D.OverlapBox(zoneTransform.TransformPoint(interactionZone.offset), size,
                zoneTransform.eulerAngles.z, filter, zoneHits);

            foreach (Collider2D hit in zoneHits)
            {
                PlayerRoomTracker candidate = hit.GetComponentInParent<PlayerRoomTracker>();
                if (candidate != null && candidate.isActiveAndEnabled && candidate.CurrentRoom == libraryRoom &&
                    (requiredPlayer == null || requiredPlayer == candidate))
                    return candidate;
            }

            return null;
        }
    }
}
