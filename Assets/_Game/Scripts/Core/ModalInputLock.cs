using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Scenario;

namespace HauntedMansion.Core
{
    /// <summary>
    /// Centralized modal input lock coordinator.
    /// Guarantees Dice Tray, Room Event Parchment Letter, Ranged Shoot Prompt, Quest Book [Tab],
    /// and Expanded Minimap [M] never overlap or leak WASD / [E] / [R] / [Space] inputs.
    /// </summary>
    public static class ModalInputLock // Lớp tĩnh quản lý khóa input toàn cục khi có popup hoặc hộp thoại đang mở
    {
        public const string DiceTray = "DiceTray"; // Tên khóa định danh cho khay tung xúc xắc
        public const string RoomEventLetter = "RoomEventLetter"; // Tên khóa định danh cho bức thư sự kiện phòng
        public const string RangedShootPrompt = "RangedShootPrompt"; // Tên khóa định danh cho hộp thoại xác nhận bắn súng tầm xa
        public const string QuestBook = "QuestBook"; // Tên khóa định danh cho sổ tay nhiệm vụ đang mở
        public const string ExpandedMinimap = "ExpandedMinimap"; // Tên khóa định danh cho bản đồ nhỏ phóng to toàn màn hình
        public const string MicroChallenge = "MicroChallenge";

        private static readonly HashSet<string> activeModals = new HashSet<string>(StringComparer.Ordinal); // Tập hợp lưu tên các modal đang mở (không trùng, phân biệt hoa thường)
        private static int lastReleaseFrame = -1; // Lưu số frame cuối vừa đóng modal để tránh lọt phím sang gameplay cùng frame
        private static int lastEscapeConsumedFrame = -1; // Lưu frame đã dùng phím Esc đóng modal, tránh bật nhầm menu Pause ngay lúc đó

        public static bool IsAnyModalOpen => activeModals.Count > 0; // Trả về true nếu hiện có ít nhất một hộp thoại modal đang mở
        public static bool IsInputBlocked => IsAnyModalOpen || (Application.isPlaying && lastReleaseFrame == Time.frameCount); // Chặn input gameplay khi có modal mở hoặc vừa mới đóng ngay trong frame hiện tại
        public static int ActiveModalCount => activeModals.Count; // Trả về tổng số hộp thoại modal hiện đang mở
        public static bool WasEscapeConsumedThisFrame => Application.isPlaying && lastEscapeConsumedFrame == Time.frameCount;

        public static void MarkEscapeConsumedThisFrame()
        {
            if (Application.isPlaying)
                lastEscapeConsumedFrame = Time.frameCount;
        }

        public static event Action<bool> OnLockStateChanged;

        public static bool IsModalOpen(string modalId)
        {
            return !string.IsNullOrEmpty(modalId) && activeModals.Contains(modalId);
        }

        public static bool IsOtherModalOpen(string modalId)
        {
            if (activeModals.Count == 0)
                return false;
            if (activeModals.Count == 1 && !string.IsNullOrEmpty(modalId) && activeModals.Contains(modalId))
                return false;
            return true;
        }

        public static void Acquire(string modalId)
        {
            if (string.IsNullOrEmpty(modalId))
                return;

            bool wasLocked = activeModals.Count > 0;
            if (activeModals.Add(modalId) && !wasLocked)
            {
                SyncPlayerMovementLock();
                OnLockStateChanged?.Invoke(true);
            }
        }

        public static void Release(string modalId)
        {
            if (string.IsNullOrEmpty(modalId))
                return;

            if (activeModals.Remove(modalId))
            {
                if (Application.isPlaying)
                {
                    lastReleaseFrame = Time.frameCount;
                }

                if (activeModals.Count == 0)
                {
                    SyncPlayerMovementLock();
                    OnLockStateChanged?.Invoke(false);
                }
            }
        }

        public static void ReleaseAll()
        {
            lastEscapeConsumedFrame = -1;
            if (activeModals.Count == 0)
            {
                lastReleaseFrame = -1;
                return;
            }

            activeModals.Clear();
            lastReleaseFrame = -1;
            SyncPlayerMovementLock();
            OnLockStateChanged?.Invoke(false);
        }

        public static void SyncPlayerMovementLock()
        {
            PlayerMovement movement = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            if (movement == null)
                return;

            bool shouldLock = activeModals.Count > 0;

            if (!shouldLock)
            {
                if (GameManager.Instance != null &&
                    (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                     GameManager.Instance.CurrentPhase == GamePhase.Victory))
                {
                    shouldLock = true;
                }

                if (TurnManager.Instance != null && TurnManager.Instance.CurrentPhase == TurnPhase.MonsterTurn)
                {
                    shouldLock = true;
                }

                if (WineCellarTrap.IsAnyTrapDropping)
                {
                    shouldLock = true;
                }

                RoomPlacementManager rpm = UnityEngine.Object.FindAnyObjectByType<RoomPlacementManager>();
                if (rpm != null && rpm.IsPlacing)
                {
                    shouldLock = true;
                }
            }

            movement.SetMovementLocked(shouldLock);
        }
    }
}
