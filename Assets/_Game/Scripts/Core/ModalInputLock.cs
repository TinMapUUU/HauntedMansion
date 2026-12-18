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
    public static class ModalInputLock
    {
        public const string DiceTray = "DiceTray";
        public const string RoomEventLetter = "RoomEventLetter";
        public const string RangedShootPrompt = "RangedShootPrompt";
        public const string QuestBook = "QuestBook";
        public const string ExpandedMinimap = "ExpandedMinimap";
        public const string MicroChallenge = "MicroChallenge";

        private static readonly HashSet<string> activeModals = new HashSet<string>(StringComparer.Ordinal);
        private static int lastReleaseFrame = -1;
        private static int lastEscapeConsumedFrame = -1;

        public static bool IsAnyModalOpen => activeModals.Count > 0;
        public static bool IsInputBlocked => IsAnyModalOpen || (Application.isPlaying && lastReleaseFrame == Time.frameCount);
        public static int ActiveModalCount => activeModals.Count;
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
