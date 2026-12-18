using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using TMPro;
using HauntedMansion.Audio;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Map;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Tests
{
    public class HauntedMansionUnitTests : MonoBehaviour
    {
        [Header("Test Configuration")]
        [SerializeField] private bool runTestsOnStart = true;

        private int passedTests = 0;
        private int failedTests = 0;

        private void Start()
        {
            if (runTestsOnStart)
            {
                RunAllTests();
            }
        }

        [ContextMenu("Run All Unit Tests")]
        public void RunAllTests()
        {
            passedTests = 0;
            failedTests = 0;
            Debug.Log("==========================================================");
            Debug.Log(">>> RUNNING HAUNTED MANSION COMPREHENSIVE TEST SUITE <<<");
            Debug.Log("==========================================================");

            Test_DiceSystem_Faces();
            Test_DiceSystem_ExpectedValue();
            Test_DiceSystem_SpeedDiceMinFloor();
            Test_PlayerStats_DamageAndDeath();
            Test_PlayerStats_SnapshotRestore();
            Test_PlayerMovement_DirectionalSprites();
            Test_Inventory_ItemCount_Rule();
            Test_Inventory_AmmoAndArmor();
            Test_Shoes_SpeedBonus_Integration();
            Test_MonsterStats_HealthSoulPowerAndStun();
            Test_Combat_PlayerWins_DamageAndPushback();
            Test_Combat_MonsterWins_ArmorReduction();
            Test_Maniac_TrapDefeat();
            Test_WineCellarTrap_VisualCrushAndReset();
            Test_WineCellarTrap_EdgeCases_RequirementsAndWrongRoom();
            Test_WineCellarTrap_RotatedRoomAndVictoryDelay();
            Test_CameraFollow_TriggerShake();
            Test_LibraryClue_SanityInvestigation();
            Test_ScenarioManager_HauntTrigger();
            if (!Application.isPlaying)
                Test_EventRoom_RequiresTrackedEntry();
            Test_MansionGraph_BFS_FurthestRoom_And_DeadEndPush();
            Test_StartingSanh_SafeFoyerFlag();
            Test_RoomPlacementManager_WeightedDeck();
#if UNITY_EDITOR
            Test_DeadEndDoors_DeliveredWallSprite();
            Test_Week1_Prefabs_Rooms_Items_And_Scene();
            Test_Week1_Integration_BuildSettings_Items_And_DeckLeak();
            Test_Week2_UI_EnemyPrefabs_And_Carpets();
            Test_Week2_MemberC_6Rooms_Props_Kiting_And_UprightRotation();
            Test_RoomPiece_MemberD_DoorRotates_PropsStayStationary();
            Test_RoomPiece_CounterRotateProps_EdgeCases();
            Test_Week3_MemberD_GhostMinion_Lighting_SoulPower_And_GothicFont();
            Test_Week3_Day11_GhostController_And_SoulPowerHUD();
            Test_Week3_MemberC_RoomDataSO_And_MirrorRoomRitual();
            Test_Week3_EdgeCases_ZeroAmmoGun_And_RealTimeRitual_And_PropCycles();
            Test_Week3_AllRooms_PropsStationary_DoorClearanceAllOrientations();
            Test_StrategyA_WallReskinning_And_RoomGraphicsUpgrade();
            Test_VisualOverhaul_Lighting_PreviewCamera_Backdrop_Packs_And_Storytelling();
            Test_VietnameseOverhaul_AllNewFeatures();
            Test_Wave2_Overhaul_Difficulty_Dice34_VisualFixes_And_SecretBossDossier();
            Test_PlaytestFixes_LeverRitualInteractPriority_VisualCues_And_RaisedThresholds();
            TestWave3_PreGameVictoryAudioAndVFX();
            Test_ZeroDice_ItemAndAmbushChallenges();
#endif

            Debug.Log("==========================================================");
            if (failedTests == 0)
            {
                Debug.Log($"<color=green>ALL TESTS PASSED! Total: {passedTests}/{passedTests + failedTests}</color>");
            }
            else
            {
                Debug.LogError($"<color=red>TESTS COMPLETED WITH FAILURES! Passed: {passedTests}, Failed: {failedTests}</color>");
            }
            Debug.Log("==========================================================");
        }

        private void Assert(bool condition, string testName, string failureMessage = "")
        {
            if (condition)
            {
                passedTests++;
                Debug.Log($"[PASS] {testName}");
            }
            else
            {
                failedTests++;
                Debug.LogError($"[FAIL] {testName} - {failureMessage}");
            }
        }

        // 1. Dice System Faces
        private void Test_DiceSystem_Faces()
        {
            bool allValid = true;
            for (int i = 0; i < 500; i++)
            {
                int die = DiceSystem.RollSingleDie();
                if (die != 0 && die != 1 && die != 2)
                {
                    allValid = false;
                    break;
                }
            }
            Assert(allValid, "DiceSystem_AllFacesInSet_0_1_2", "Encountered invalid die face.");
        }

        // 2. Dice System Expected Value (4/6 = 0.667 for [0, 0, 0, 1, 1, 2])
        private void Test_DiceSystem_ExpectedValue()
        {
            int total = 0;
            int count = 10000;
            for (int i = 0; i < count; i++)
            {
                total += DiceSystem.RollSingleDie();
            }
            float avg = (float)total / count;
            float expected = 4.0f / 6.0f; // 0.6667...
            bool closeEnough = Mathf.Abs(avg - expected) < 0.05f;
            Assert(closeEnough, "DiceSystem_ExpectedValue_ConvergesTo_0.667", $"Average was {avg:F3}, expected {expected:F3}");
        }

        // 3. Speed Dice Min Floor = 1
        private void Test_DiceSystem_SpeedDiceMinFloor()
        {
            bool neverZero = true;
            for (int i = 0; i < 500; i++)
            {
                int speedResult = DiceSystem.RollSpeedDice(1);
                if (speedResult < 1)
                {
                    neverZero = false;
                    break;
                }
            }
            Assert(neverZero, "DiceSystem_SpeedDice_MinimumFloorOf1", "Speed dice roll returned < 1");
        }

        // 4. Player Stats Damage & Death
        private void Test_PlayerStats_DamageAndDeath()
        {
            GameObject go = new GameObject("Test_PlayerStats");
            PlayerStats stats = go.AddComponent<PlayerStats>();
            stats.ResetStats();

            Assert(stats.Might == 3 && stats.Sanity == 3 && stats.Speed == 3, "PlayerStats_InitialStats_3_3_3");

            stats.TakeDamage(StatType.Might, 2);
            Assert(stats.Might == 1, "PlayerStats_MightDamage_CorrectRemaining");

            bool died = false;
            stats.OnPlayerDied += (cause) => died = true;

            stats.TakeDamage(StatType.Might, 1);
            Assert(stats.Might == 0 && stats.IsDead && died, "PlayerStats_DeathOnZeroStat", "Player did not die on 0 Might.");

            DestroyImmediate(go);
        }

        // 5. Player Stats Snapshot Restore
        private void Test_PlayerStats_SnapshotRestore()
        {
            GameObject go = new GameObject("Test_PlayerSnapshot");
            go.transform.position = new Vector3(5f, 5f, 0f);
            PlayerStats stats = go.AddComponent<PlayerStats>();
            stats.ResetStats();

            PlayerStatsSnapshot snapshot = stats.CreateSnapshot();
            stats.TakeDamage(StatType.Sanity, 2);
            go.transform.position = Vector3.zero;

            stats.RestoreSnapshot(snapshot);
            Assert(stats.Sanity == 3 && go.transform.position == new Vector3(5f, 5f, 0f), "PlayerStats_RestoreSnapshot_RestoresStateAndPosition");

            DestroyImmediate(go);
        }

        // 5b. Player Movement Directional Sprites (Front / Side / Back + FlipX + Lock + Idle Retention)
        private void Test_PlayerMovement_DirectionalSprites()
        {
            Texture2D tex = new Texture2D(16, 16);
            Sprite front = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0f), 16f);
            Sprite side = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0f), 16f);
            Sprite back = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0f), 16f);

            GameObject go = new GameObject("Test_PlayerMovement_Visuals");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            PlayerMovement pm = go.AddComponent<PlayerMovement>();
            pm.SetDirectionalSprites(front, side, back);

            Assert(sr.sprite == front && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Down,
                "PlayerMovement_InitialVisual_FrontFacing");

            pm.SetMoveInput(Vector2.up);
            Assert(sr.sprite == back && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Up,
                "PlayerMovement_MoveUp_UsesBackSprite");

            pm.SetMoveInput(Vector2.left);
            Assert(sr.sprite == side && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Left,
                "PlayerMovement_MoveLeft_UsesSideSpriteUnflipped");

            pm.SetMoveInput(Vector2.right);
            Assert(sr.sprite == side && sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Right,
                "PlayerMovement_MoveRight_UsesSideSpriteFlippedX");

            pm.SetMoveInput(Vector2.down);
            Assert(sr.sprite == front && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Down,
                "PlayerMovement_MoveDown_UsesFrontSprite");

            // Diagonals
            pm.SetMoveInput(new Vector2(-1f, 1f));
            Assert(sr.sprite == back && sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Up,
                "PlayerMovement_MoveUpLeft_UsesBackSpriteFlippedX");

            pm.SetMoveInput(new Vector2(1f, 1f));
            Assert(sr.sprite == back && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Up,
                "PlayerMovement_MoveUpRight_UsesBackSpriteUnflipped");

            pm.SetMoveInput(new Vector2(1f, -1f));
            Assert(sr.sprite == front && sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Down,
                "PlayerMovement_MoveDownRight_UsesFrontSpriteFlippedX");

            pm.SetMoveInput(new Vector2(-1f, -1f));
            Assert(sr.sprite == front && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Down,
                "PlayerMovement_MoveDownLeft_UsesFrontSpriteUnflipped");

            // Idle preserves last facing direction
            pm.SetMoveInput(Vector2.right);
            pm.SetMoveInput(Vector2.zero);
            Assert(sr.sprite == side && sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Right,
                "PlayerMovement_Idle_PreservesLastDirection");

            // Movement lock preserves facing and ignores new directional input
            pm.SetMovementLocked(true);
            pm.SetMoveInput(Vector2.up);
            Assert(pm.IsMovementLocked && sr.sprite == side && sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Right,
                "PlayerMovement_Locked_IgnoresDirectionalInput");

            pm.SetMovementLocked(false);
            pm.SetMoveInput(Vector2.up);
            Assert(!pm.IsMovementLocked && sr.sprite == back && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Up,
                "PlayerMovement_Unlocked_ResumesDirectionalInput");

            // NaN / Infinity inputs are ignored safely without corrupting facing direction
            pm.SetMoveInput(new Vector2(float.NaN, 0f));
            Assert(sr.sprite == back && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Up,
                "PlayerMovement_NaNInput_IgnoredSafely");
            pm.SetMoveInput(new Vector2(float.PositiveInfinity, -1f));
            Assert(sr.sprite == back && !sr.flipX && pm.CurrentFacing == PlayerMovement.FacingDirection.Up,
                "PlayerMovement_InfinityInput_IgnoredSafely");

            // Replacing directional sprites immediately refreshes an already-populated SpriteRenderer
            pm.SetDirectionalSprites(front, null, null);
            Assert(sr.sprite == front,
                "PlayerMovement_SetDirectionalSprites_RefreshesActiveSpriteImmediately",
                $"got={sr.sprite?.name}");

            // Fallback safety when optional side/back sprites are null
            pm.SetMoveInput(Vector2.left);
            bool leftFallbackOk = sr.sprite == front;
            pm.SetMoveInput(Vector2.up);
            bool upFallbackOk = sr.sprite == front;
            Assert(leftFallbackOk && upFallbackOk,
                "PlayerMovement_MissingSideOrBack_FallsBackToFront");

            // SetMovementLocked(true) before Awake() and OnDisable() both zero Rigidbody2D velocity
            GameObject lockGo = new GameObject("Test_PlayerMovement_LockAndDisable");
            Rigidbody2D lockRb = lockGo.AddComponent<Rigidbody2D>();
            lockRb.gravityScale = 0f;
            lockRb.linearVelocity = new Vector2(3f, -2f);
            PlayerMovement lockPm = lockGo.AddComponent<PlayerMovement>();
            lockPm.SetMovementLocked(true);
            Assert(lockRb.linearVelocity == Vector2.zero,
                "PlayerMovement_LockBeforeAwake_ZerosVelocity",
                $"vel={lockRb.linearVelocity}");

            lockPm.SetMovementLocked(false);
            lockPm.SetDirectionalSprites(front, side, back);
            lockPm.SetMoveInput(Vector2.right);
            MethodInfo fixedUpdateMethod = typeof(PlayerMovement).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo updateMethod = typeof(PlayerMovement).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo onDisableMethod = typeof(PlayerMovement).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
            fixedUpdateMethod?.Invoke(lockPm, null);
            bool movedRightVel = lockRb.linearVelocity.x > 0.1f && Mathf.Approximately(lockRb.linearVelocity.y, 0f);
            onDisableMethod?.Invoke(lockPm, null);
            Assert(movedRightVel && lockRb.linearVelocity == Vector2.zero,
                "PlayerMovement_OnDisable_ZerosVelocity",
                $"movedRight={movedRightVel}, afterDisable={lockRb.linearVelocity}");
            DestroyImmediate(lockGo);

            // Live InputSystem Keyboard.current polling via Update() + FixedUpdate() physics velocity
            Keyboard prevKeyboard = Keyboard.current;
            Keyboard testKeyboard = InputSystem.AddDevice<Keyboard>("TestKeyboard_PlayerMovement");
            testKeyboard.MakeCurrent();
            try
            {
                GameObject kbdGo = new GameObject("Test_PlayerMovement_Keyboard");
                Rigidbody2D kbdRb = kbdGo.AddComponent<Rigidbody2D>();
                kbdRb.gravityScale = 0f;
                SpriteRenderer kbdSr = kbdGo.AddComponent<SpriteRenderer>();
                PlayerMovement kbdPm = kbdGo.AddComponent<PlayerMovement>();
                kbdPm.SetDirectionalSprites(front, side, back);

                // W -> Up / backSprite / +Y velocity
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                InputSystem.Update();
                updateMethod?.Invoke(kbdPm, null);
                fixedUpdateMethod?.Invoke(kbdPm, null);
                Assert(kbdSr.sprite == back && !kbdSr.flipX && kbdRb.linearVelocity.y > 0.1f && Mathf.Approximately(kbdRb.linearVelocity.x, 0f),
                    "PlayerMovement_Keyboard_W_MovesUpWithBackSprite",
                    $"sprite={kbdSr.sprite?.name}, flipX={kbdSr.flipX}, vel={kbdRb.linearVelocity}");

                // D -> Right / sideSprite flipped / +X velocity
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.D));
                InputSystem.Update();
                updateMethod?.Invoke(kbdPm, null);
                fixedUpdateMethod?.Invoke(kbdPm, null);
                Assert(kbdSr.sprite == side && kbdSr.flipX && kbdRb.linearVelocity.x > 0.1f && Mathf.Approximately(kbdRb.linearVelocity.y, 0f),
                    "PlayerMovement_Keyboard_D_MovesRightWithFlippedSideSprite",
                    $"sprite={kbdSr.sprite?.name}, flipX={kbdSr.flipX}, vel={kbdRb.linearVelocity}");

                // LeftArrow -> Left / sideSprite unflipped / -X velocity
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.LeftArrow));
                InputSystem.Update();
                updateMethod?.Invoke(kbdPm, null);
                fixedUpdateMethod?.Invoke(kbdPm, null);
                Assert(kbdSr.sprite == side && !kbdSr.flipX && kbdRb.linearVelocity.x < -0.1f && Mathf.Approximately(kbdRb.linearVelocity.y, 0f),
                    "PlayerMovement_Keyboard_LeftArrow_MovesLeftWithSideSprite",
                    $"sprite={kbdSr.sprite?.name}, flipX={kbdSr.flipX}, vel={kbdRb.linearVelocity}");

                // S + D -> Diagonal Down-Right / frontSprite flipped / normalized speed
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.S, Key.D));
                InputSystem.Update();
                updateMethod?.Invoke(kbdPm, null);
                fixedUpdateMethod?.Invoke(kbdPm, null);
                Assert(kbdSr.sprite == front && kbdSr.flipX && kbdRb.linearVelocity.x > 0.1f && kbdRb.linearVelocity.y < -0.1f,
                    "PlayerMovement_Keyboard_SD_MovesDiagonalDownRight",
                    $"sprite={kbdSr.sprite?.name}, flipX={kbdSr.flipX}, vel={kbdRb.linearVelocity}");

                // Release all keys -> velocity zeroed, facing preserved
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                InputSystem.Update();
                updateMethod?.Invoke(kbdPm, null);
                fixedUpdateMethod?.Invoke(kbdPm, null);
                Assert(kbdRb.linearVelocity == Vector2.zero && kbdSr.sprite == front && kbdSr.flipX,
                    "PlayerMovement_Keyboard_Release_StopsAndPreservesFacing",
                    $"vel={kbdRb.linearVelocity}, sprite={kbdSr.sprite?.name}, flipX={kbdSr.flipX}");

                // Locked while pressing W -> velocity stays zero and sprite unchanged
                kbdPm.SetMovementLocked(true);
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                InputSystem.Update();
                updateMethod?.Invoke(kbdPm, null);
                fixedUpdateMethod?.Invoke(kbdPm, null);
                Assert(kbdRb.linearVelocity == Vector2.zero && kbdSr.sprite == front && kbdSr.flipX,
                    "PlayerMovement_Keyboard_Locked_BlocksMoveAndSpriteChange",
                    $"vel={kbdRb.linearVelocity}, sprite={kbdSr.sprite?.name}");

                // Out of speed points inside a RoomZone clamps outbound velocity
                kbdPm.SetMovementLocked(false);
                GameObject roomObj = new GameObject("Test_SpeedClampRoom");
                RoomZone clampZone = roomObj.AddComponent<RoomZone>();
                clampZone.ZoneCollider.size = new Vector2(12f, 12f);
                PlayerRoomTracker tracker = kbdGo.AddComponent<PlayerRoomTracker>();
                tracker.SetCurrentRoom(clampZone);
                tracker.SetSpeedPoints(0);
                kbdGo.transform.position = new Vector3(5.99f, 0f, 0f);
                kbdRb.position = new Vector2(5.99f, 0f);
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.D));
                InputSystem.Update();
                updateMethod?.Invoke(kbdPm, null);
                fixedUpdateMethod?.Invoke(kbdPm, null);
                Assert(Mathf.Approximately(kbdRb.linearVelocity.x, 0f) && kbdSr.sprite == side && kbdSr.flipX,
                    "PlayerMovement_ZeroSpeedPoints_ClampsOutboundVelocityWhileFacing",
                    $"vel={kbdRb.linearVelocity}, sprite={kbdSr.sprite?.name}");

                DestroyImmediate(roomObj);
                DestroyImmediate(kbdGo);
            }
            finally
            {
                InputSystem.RemoveDevice(testKeyboard);
                if (prevKeyboard != null && prevKeyboard.added)
                    prevKeyboard.MakeCurrent();
            }

#if UNITY_EDITOR
            // Verify EnsureSpriteReferences() resolves all 3 slices even if SpriteRenderer starts on a non-front sheet pose
            GameObject autoGo = new GameObject("Test_PlayerMovement_AutoSheet");
            SpriteRenderer autoSr = autoGo.AddComponent<SpriteRenderer>();
            UnityEngine.Object[] sheetAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/Player_Detective_Sheet.png");
            Sprite sheetWalk = null;
            foreach (var obj in sheetAssets)
            {
                if (obj is Sprite s && s.name == "Detective_Walk")
                {
                    sheetWalk = s;
                    break;
                }
            }
            autoSr.sprite = sheetWalk;
            PlayerMovement autoPm = autoGo.AddComponent<PlayerMovement>();
            MethodInfo awakeMethod = typeof(PlayerMovement).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awakeMethod?.Invoke(autoPm, null);
            Assert(autoPm.FrontSprite != null && autoPm.FrontSprite.name == "Detective_Front" &&
                   autoPm.SideSprite != null && autoPm.SideSprite.name == "Detective_Walk" &&
                   autoPm.BackSprite != null && autoPm.BackSprite.name.StartsWith("Detective_Back"),
                "PlayerMovement_EnsureSpriteReferences_ResolvesAll3SheetSlices",
                $"front={autoPm.FrontSprite?.name}, side={autoPm.SideSprite?.name}, back={autoPm.BackSprite?.name}");
            DestroyImmediate(autoGo);
#endif

            DestroyImmediate(go);
            DestroyImmediate(front);
            DestroyImmediate(side);
            DestroyImmediate(back);
            DestroyImmediate(tex);
        }

        // 6. Inventory ItemCount Rule for Minions AI
        private void Test_Inventory_ItemCount_Rule()
        {
            GameObject go = new GameObject("Test_Inventory");
            InventoryManager inv = go.AddComponent<InventoryManager>();
            inv.ResetInventory();

            Assert(inv.ItemCount == 0, "Inventory_InitialItemCount_Zero");

            ItemData gun = new ItemData { itemId = "gun", itemName = "Revolver", itemType = ItemType.Gun, ammo = 3 };
            inv.AddItem(gun);

            Assert(inv.ItemCount == 1, "Inventory_ItemCount_1_MinionsShouldChase");

            ItemData armor = new ItemData { itemId = "armor", itemName = "Heavy Vest", itemType = ItemType.Armor, damageReduction = 1 };
            inv.AddItem(armor);

            Assert(inv.ItemCount == 2, "Inventory_ItemCount_2_MinionsShouldFleeToGhost");

            DestroyImmediate(go);
        }

        // 7. Inventory Infinite Ammo & Armor
        private void Test_Inventory_AmmoAndArmor()
        {
            GameObject go = new GameObject("Test_Inventory2");
            InventoryManager inv = go.AddComponent<InventoryManager>();
            inv.ResetInventory();

            Assert(!inv.HasGun && !inv.ConsumeGunAmmo(1), "Inventory_NoGun_CannotFire");

            ItemData gun = new ItemData { itemId = "gun", itemName = "Revolver", itemType = ItemType.Gun, ammo = 2 };
            inv.AddItem(gun);
            Assert(inv.HasGun && inv.HasInfiniteAmmo && inv.GunAmmo == 2, "Inventory_GunInfiniteAmmo_Tracking");

            bool consumed1 = inv.ConsumeGunAmmo(1);
            bool consumed2 = inv.ConsumeGunAmmo(1);
            bool consumed3 = inv.ConsumeGunAmmo(1);
            Assert(consumed1 && consumed2 && consumed3 && inv.GunAmmo == 2, "Inventory_InfiniteAmmo_NeverDepletesToZero");

            DestroyImmediate(go);
        }

        // 8. Monster Stats Health, Soul Power, Stun
        private void Test_MonsterStats_HealthSoulPowerAndStun()
        {
            GameObject go = new GameObject("Test_Monster");
            MonsterStats monster = go.AddComponent<MonsterStats>();
            monster.Configure(MonsterType.Ghost, mightVal: 3, speedVal: 2, soulVal: 0, gunImmunity: false);

            monster.AddSoulPower(2);
            Assert(monster.SoulPower == 2, "MonsterStats_SoulPower_Tracking");

            monster.Stun(1);
            Assert(monster.IsStunned && monster.StunTurnsRemaining == 1, "MonsterStats_Stun_Applied");

            monster.TickStun();
            Assert(!monster.IsStunned && monster.StunTurnsRemaining == 0, "MonsterStats_TickStun_Recovers");

            DestroyImmediate(go);
        }

        // 9. Real Combat Test: Player Wins -> BaseDamage (2) + Delta, Pushback & Dead-End Stun
        private void Test_Combat_PlayerWins_DamageAndPushback()
        {
            GameObject combatObj = new GameObject("Test_DiceCombatSystem");
            DiceCombatSystem combatSystem = combatObj.AddComponent<DiceCombatSystem>();

            GameObject playerObj = new GameObject("Test_Player");
            PlayerStats playerStats = playerObj.AddComponent<PlayerStats>();
            playerStats.ResetStats();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();

            GameObject graphObj = new GameObject("Test_Graph");
            MansionGraph graph = graphObj.AddComponent<MansionGraph>();

            GameObject roomA = new GameObject("RoomA");
            roomA.transform.position = new Vector3(0, 0, 0);
            RoomZone zoneA = roomA.AddComponent<RoomZone>();
            zoneA.roomName = "DuelRoom";

            GameObject roomB = new GameObject("RoomB");
            roomB.transform.position = new Vector3(10, 0, 0);
            RoomZone zoneB = roomB.AddComponent<RoomZone>();
            zoneB.roomName = "Retreat1";

            GameObject roomC = new GameObject("RoomC");
            roomC.transform.position = new Vector3(20, 0, 0);
            RoomZone zoneC = roomC.AddComponent<RoomZone>();
            zoneC.roomName = "Retreat2_DeadEnd";

            graph.RegisterRoom(zoneA);
            graph.RegisterRoom(zoneB);
            graph.RegisterRoom(zoneC);
            graph.AddConnection(zoneA, zoneB);
            graph.AddConnection(zoneB, zoneC);

            tracker.SetCurrentRoom(zoneA);

            GameObject monsterObj = new GameObject("Test_Minion_Combat");
            MonsterStats monster = monsterObj.AddComponent<MonsterStats>();
            monster.Configure(MonsterType.Minion, mightVal: 3, speedVal: 2, soulVal: 0, gunImmunity: false, healthVal: 6);
            monster.SetCurrentRoom(zoneA);

            // Execute duel with Player Roll = 4, Monster Roll = 1 (Delta = 3, Damage = 2 + 3 = 5)
            DuelResult result = combatSystem.ExecuteDuelWithRolls(playerStats, monster, tracker, null, playerRoll: 4, monsterRoll: 1, null, graph);

            Assert(result.isPlayerWinner, "Combat_PlayerWins_IsPlayerWinner");
            Assert(result.damage == 5, "Combat_PlayerWins_Damage_Is_5");
            Assert(monster.Health == 1, "Combat_PlayerWins_MonsterHealth_ReducedTo_1");
            Assert(result.pushedBackToRoom == zoneC, "Combat_PlayerWins_PushedBack2Rooms_To_ZoneC");
            Assert(result.monsterStunned && monster.IsStunned, "Combat_PlayerWins_MonsterStunned_In_DeadEnd");

            DestroyImmediate(playerObj);
            DestroyImmediate(monsterObj);
            DestroyImmediate(roomA);
            DestroyImmediate(roomB);
            DestroyImmediate(roomC);
            DestroyImmediate(graphObj);
            DestroyImmediate(combatObj);
        }

        // 10. Real Combat Test: Monster Wins -> Delta Damage Reduced By Armor
        private void Test_Combat_MonsterWins_ArmorReduction()
        {
            GameObject combatObj = new GameObject("Test_DiceCombatSystem2");
            DiceCombatSystem combatSystem = combatObj.AddComponent<DiceCombatSystem>();

            GameObject invObj = new GameObject("Test_Inventory_Armor");
            InventoryManager inv = invObj.AddComponent<InventoryManager>();
            inv.ResetInventory();

            ItemData armor = new ItemData
            {
                itemId = "heavy_vest",
                itemName = "Heavy Vest",
                itemType = ItemType.Armor,
                damageReduction = 1
            };
            inv.AddItem(armor);

            GameObject playerObj = new GameObject("Test_Player_Armor");
            PlayerStats playerStats = playerObj.AddComponent<PlayerStats>();
            playerStats.ResetStats(); // Might = 3

            GameObject monsterObj = new GameObject("Test_Monster_Attack");
            MonsterStats monster = monsterObj.AddComponent<MonsterStats>();
            monster.Configure(MonsterType.Minion, mightVal: 3, speedVal: 2, soulVal: 0, gunImmunity: false);

            // Monster Roll = 4, Player Roll = 1 -> Delta = 3, Armor reduces by 1 -> Final Damage = 2
            DuelResult result = combatSystem.ExecuteDuelWithRolls(playerStats, monster, null, null, playerRoll: 1, monsterRoll: 4, inventory: inv);

            Assert(!result.isPlayerWinner && !result.isTie, "Combat_MonsterWins_Flag");
            Assert(result.damage == 2, "Combat_MonsterWins_Damage_ReducedByArmor_From_3_To_2");
            Assert(playerStats.Might == 1, "Combat_MonsterWins_PlayerMight_ReducedTo_1");

            DestroyImmediate(playerObj);
            DestroyImmediate(monsterObj);
            DestroyImmediate(invObj);
            DestroyImmediate(combatObj);
        }

        // 7b. Shoes / SpeedBonus Integration into InventoryManager, PlayerStats, PlayerRoomTracker & TurnManager
        private void Test_Shoes_SpeedBonus_Integration()
        {
            GameObject invObj = new GameObject("Test_Inv_Shoes");
            InventoryManager inv = invObj.AddComponent<InventoryManager>();
            inv.ResetInventory();

            GameObject playerObj = new GameObject("Test_Player_Shoes");
            PlayerStats stats = playerObj.AddComponent<PlayerStats>();
            stats.ResetStats();
            stats.BindInventoryEvents(inv);
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.BindInventory(inv);
            tracker.StartNewTurn();

            Assert(inv.SpeedBonus == 0 && !inv.HasShoes, "Shoes_InitialSpeedBonus_Zero");
            Assert(stats.GetEffectiveSpeed(inv) == 3, "Shoes_InitialEffectiveSpeed_3");
            Assert(tracker.GetEffectiveMaxSpeedPoints(inv) == 3 && tracker.SpeedPoints == 3, "Shoes_InitialTrackerSpeed_3");

            ItemData shoes = new ItemData
            {
                itemId = "leather_shoes",
                itemName = "Leather Shoes",
                itemType = ItemType.Shoes,
                speedBonus = 1
            };
            inv.AddItem(shoes);

            Assert(inv.HasShoes && inv.SpeedBonus == 1, "Shoes_PickedUp_SpeedBonusIs1");
            Assert(stats.GetEffectiveSpeed(inv) == 4, "Shoes_EffectiveSpeed_IncreasedTo4");
            Assert(tracker.GetEffectiveMaxSpeedPoints(inv) == 4 && tracker.SpeedPoints == 4,
                "Shoes_TrackerSpeed_IncreasedImmediatelyTo4",
                $"max={tracker.GetEffectiveMaxSpeedPoints(inv)}, current={tracker.SpeedPoints}");

            // Picking up Gun with bonusDice = 2 upgrades GunBonusDice even if starter revolver had 1
            inv.AddItem(new ItemData { itemId = "starter", itemName = "Old Revolver", itemType = ItemType.Gun, ammo = 2, bonusDice = 1 });
            inv.AddItem(new ItemData { itemId = "pistol", itemName = "Pistol", itemType = ItemType.Gun, ammo = 4, bonusDice = 2 });
            Assert(inv.GunBonusDice == 2, "Inventory_GunBonusDice_UsesBestOwnedGun_2");

            // Removing shoes reverts speed bonus back to 3
            inv.RemoveItem(shoes);
            Assert(!inv.HasShoes && inv.SpeedBonus == 0, "Shoes_Removed_SpeedBonusZero");
            Assert(stats.GetEffectiveSpeed(inv) == 3 && tracker.SpeedPoints == 3,
                "Shoes_Removed_SpeedRevertedTo3",
                $"effective={stats.GetEffectiveSpeed(inv)}, points={tracker.SpeedPoints}");

            DestroyImmediate(playerObj);
            DestroyImmediate(invObj);
        }

        // 11. Maniac Gun Immunity & Wine Cellar Trap Instant Kill
        private void Test_Maniac_TrapDefeat()
        {
            GameObject monsterObj = new GameObject("Test_Maniac");
            MonsterStats maniac = monsterObj.AddComponent<MonsterStats>();
            maniac.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true, healthVal: 10);

            // Normal gun damage should be rejected
            maniac.TakeDamage(4);
            Assert(maniac.Health == 10, "Maniac_ImmuneToStandardDamage_HPUnchanged");

            GameObject roomObj = new GameObject("WineCellarRoom");
            RoomZone room = roomObj.AddComponent<RoomZone>();
            room.roomName = "Wine Cellar";

            GameObject playerObj = new GameObject("Test_Player_Trap");
            PlayerStats pStats = playerObj.AddComponent<PlayerStats>();
            pStats.ResetStats(); // Might 3 >= 2
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(room);

            maniac.SetCurrentRoom(room);

            GameObject trapObj = new GameObject("Trap");
            WineCellarTrap trap = trapObj.AddComponent<WineCellarTrap>();
            trap.Configure(room);

            bool trapSuccess = trap.CheckAndTriggerTrap(tracker, maniac);
            Assert(trapSuccess, "WineCellarTrap_Triggered_Successfully");
            Assert(maniac.Health == 0, "WineCellarTrap_Maniac_Crushed_HPZero");

            DestroyImmediate(monsterObj);
            DestroyImmediate(playerObj);
            DestroyImmediate(roomObj);
            DestroyImmediate(trapObj);
        }

        // 11b. Wine Cellar Trap Single-Sprite Visual Sequence, Crush Transform, Light/Particles & Reset
        private void Test_WineCellarTrap_VisualCrushAndReset()
        {
            GameObject roomObj = new GameObject("WineCellarRoom_Visual");
            RoomZone room = roomObj.AddComponent<RoomZone>();
            room.roomName = "Wine Cellar";

            GameObject playerObj = new GameObject("Test_Player_TrapVisual");
            PlayerStats pStats = playerObj.AddComponent<PlayerStats>();
            pStats.ResetStats();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(room);

            GameObject monsterObj = new GameObject("Test_Maniac_TrapVisual");
            MonsterStats maniac = monsterObj.AddComponent<MonsterStats>();
            maniac.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true, healthVal: 10);
            maniac.SetCurrentRoom(room);
            monsterObj.transform.position = new Vector3(2.5f, -1.5f, 0f);

            GameObject trapObj = new GameObject("Trap_Visual");
            trapObj.transform.SetParent(roomObj.transform, false);

            GameObject chandelierObj = new GameObject("Chandelier");
            chandelierObj.transform.SetParent(trapObj.transform, false);
            chandelierObj.transform.localPosition = new Vector3(0f, 3.5f, 0f);

            Texture2D tex = new Texture2D(16, 16);
            Sprite testSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            SpriteRenderer sr = chandelierObj.AddComponent<SpriteRenderer>();
            sr.sprite = testSprite;
            sr.color = Color.white;

            GameObject lightObj = new GameObject("CandleLight");
            lightObj.transform.SetParent(chandelierObj.transform, false);
            Light2D candleLight = lightObj.AddComponent<Light2D>();
            candleLight.lightType = Light2D.LightType.Point;
            candleLight.color = Color.white;

            GameObject dustObj = new GameObject("DustParticles");
            dustObj.transform.SetParent(trapObj.transform, false);
            ParticleSystem dustPs = dustObj.AddComponent<ParticleSystem>();

            WineCellarTrap trap = trapObj.AddComponent<WineCellarTrap>();
            trap.Configure(room);
            trap.ConfigureVisuals(chandelierObj.transform, sr, candleLight, dustPs);

            Assert(!trap.IsTriggered && candleLight.enabled && sr.color == Color.white,
                "WineCellarTrap_InitialState_ArmedWithCandleLightOn");

            bool triggered = trap.CheckAndTriggerTrapImmediate(tracker, maniac);
            Assert(triggered && trap.IsTriggered && maniac.Health == 0,
                "WineCellarTrap_ImmediateImpact_KillsManiac");

            bool secondTriggerRejected = trap.CheckAndTriggerTrap(tracker, maniac);
            Assert(!secondTriggerRejected, "WineCellarTrap_DoubleTrigger_Rejected");

            bool landedOnManiac = Mathf.Approximately(chandelierObj.transform.position.x, 2.5f) &&
                                  Mathf.Approximately(chandelierObj.transform.position.y, -1.5f);
            Assert(landedOnManiac, "WineCellarTrap_Impact_LandedAtManiacPosition");

            float zDelta = Mathf.Abs(Mathf.DeltaAngle(45f, chandelierObj.transform.localEulerAngles.z));
            Assert(zDelta < 0.01f, "WineCellarTrap_Impact_Rotated45Degrees");
            Assert(Mathf.Approximately(chandelierObj.transform.localScale.y, 0.6f) &&
                   Mathf.Approximately(chandelierObj.transform.localScale.x, 1f),
                "WineCellarTrap_Impact_SquashedScaleYTo60Percent");
            Assert(sr.color == Color.gray, "WineCellarTrap_Impact_ColorGrayToExtinguishCandles");
            Assert(!candleLight.enabled, "WineCellarTrap_Impact_CandleLightDisabled");
            Assert(dustPs.isPlaying, "WineCellarTrap_Impact_DustParticlesTriggered");

            // Reset trap (e.g. for Restart/Respawn at Setpoint)
            trap.ResetTrap();
            Assert(!trap.IsTriggered && !trap.IsDropping, "WineCellarTrap_Reset_ClearsTriggeredState");
            Assert(chandelierObj.transform.localPosition == new Vector3(0f, 3.5f, 0f),
                "WineCellarTrap_Reset_RestoresHangingPosition");
            float resetZDelta = Mathf.Abs(Mathf.DeltaAngle(0f, chandelierObj.transform.localEulerAngles.z));
            Assert(resetZDelta < 0.01f && chandelierObj.transform.localScale == Vector3.one,
                "WineCellarTrap_Reset_RestoresRotationAndScale");
            Assert(sr.color == Color.white && candleLight.enabled && !dustPs.isPlaying,
                "WineCellarTrap_Reset_RestoresColorCandleLightAndStopsParticles");

            // Can trigger again after reset
            GameObject monster2Obj = new GameObject("Test_Maniac_Respawned");
            MonsterStats maniac2 = monster2Obj.AddComponent<MonsterStats>();
            maniac2.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true, healthVal: 10);
            maniac2.SetCurrentRoom(room);
            Assert(trap.CheckAndTriggerTrapImmediate(tracker, maniac2) && maniac2.Health == 0,
                "WineCellarTrap_AfterReset_CanTriggerAgain");

            DestroyImmediate(monsterObj);
            DestroyImmediate(monster2Obj);
            DestroyImmediate(playerObj);
            DestroyImmediate(roomObj);
            DestroyImmediate(testSprite);
            DestroyImmediate(tex);
        }

        // 11c. Wine Cellar Trap Edge Cases (Wrong room, Low Might without Gun, Gun fallback, Dead Maniac)
        private void Test_WineCellarTrap_EdgeCases_RequirementsAndWrongRoom()
        {
            GameObject wineRoomObj = new GameObject("WineCellar_Edge");
            RoomZone wineRoom = wineRoomObj.AddComponent<RoomZone>();
            wineRoom.roomName = "Wine Cellar";

            GameObject kitchenRoomObj = new GameObject("Kitchen_Edge");
            RoomZone kitchenRoom = kitchenRoomObj.AddComponent<RoomZone>();
            kitchenRoom.roomName = "Kitchen";

            GameObject playerObj = new GameObject("Test_Player_TrapEdge");
            PlayerStats pStats = playerObj.AddComponent<PlayerStats>();
            pStats.ResetStats();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();

            GameObject monsterObj = new GameObject("Test_Maniac_TrapEdge");
            MonsterStats maniac = monsterObj.AddComponent<MonsterStats>();
            maniac.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true, healthVal: 10);
            maniac.SetCurrentRoom(wineRoom);

            GameObject trapObj = new GameObject("Trap_Edge");
            WineCellarTrap trap = trapObj.AddComponent<WineCellarTrap>();
            trap.Configure(wineRoom);

            // 1. Player in wrong room
            tracker.SetCurrentRoom(kitchenRoom);
            Assert(!trap.CheckAndTriggerTrap(tracker, maniac) && !trap.IsTriggered,
                "WineCellarTrap_WrongRoom_Fails");

            // 2. Player in Wine Cellar, Might < 2, No Gun
            tracker.SetCurrentRoom(wineRoom);
            pStats.TakeDamage(StatType.Might, 2); // Might = 1

            InventoryManager existingInv = InventoryManager.Instance;
            InventorySnapshot savedSnapshot = default;
            bool hadExistingInv = existingInv != null;
            if (hadExistingInv)
            {
                savedSnapshot = existingInv.CreateSnapshot();
                existingInv.ResetInventory();
            }

            Assert(!trap.CheckAndTriggerTrap(tracker, maniac) && !trap.IsTriggered,
                "WineCellarTrap_LowMightAndNoGun_Fails");

            // 3. Player with Might < 2 BUT HasGun = true
            GameObject invObj = null;
            InventoryManager activeInv = existingInv;
            if (!hadExistingInv)
            {
                invObj = new GameObject("Test_Trap_Inv");
                activeInv = invObj.AddComponent<InventoryManager>();
                activeInv.ResetInventory();
            }

            activeInv.AddItem(new ItemData { itemId = "trap_gun", itemName = "Revolver", itemType = ItemType.Gun, ammo = 1 });
            Assert(trap.CheckAndTriggerTrapImmediate(tracker, maniac) && maniac.Health == 0,
                "WineCellarTrap_LowMightWithGun_Succeeds");

            // 4. Dead Maniac cannot re-trigger after reset
            trap.ResetTrap();
            Assert(!trap.CheckAndTriggerTrap(tracker, maniac) && !trap.IsTriggered,
                "WineCellarTrap_DeadManiac_Fails");

            if (hadExistingInv)
            {
                existingInv.RestoreSnapshot(savedSnapshot);
            }
            if (invObj != null)
            {
                DestroyImmediate(invObj);
            }
            DestroyImmediate(monsterObj);
            DestroyImmediate(playerObj);
            DestroyImmediate(wineRoomObj);
            DestroyImmediate(kitchenRoomObj);
            DestroyImmediate(trapObj);
        }

        // 11d. Rotated Room Orientation, Auto-Created Chandelier Visual & Victory UI Delay
        private void Test_WineCellarTrap_RotatedRoomAndVictoryDelay()
        {
            GameObject roomPieceObj = new GameObject("RotatedWineCellarPiece");
            RoomPiece piece = roomPieceObj.AddComponent<RoomPiece>();

            GameObject zoneObj = new GameObject("RoomZone");
            zoneObj.transform.SetParent(roomPieceObj.transform, false);
            BoxCollider2D zoneCol = zoneObj.AddComponent<BoxCollider2D>();
            zoneCol.isTrigger = true;
            zoneCol.offset = new Vector2(-0.5f, 1.5f);
            zoneCol.size = new Vector2(5f, 5f);
            RoomZone wineZone = zoneObj.AddComponent<RoomZone>();
            wineZone.roomName = "Wine Cellar";

            // Rotate room 180 degrees (2 clockwise steps) like RoomPlacementManager
            piece.Rotate90Clockwise();
            piece.Rotate90Clockwise();
            Physics2D.SyncTransforms();

            Texture2D tex = new Texture2D(32, 32);
            Sprite chandelierSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);

            WineCellarTrap trap = zoneObj.AddComponent<WineCellarTrap>();
            trap.Configure(wineZone, chandelierSprite);

            Vector2 center = wineZone.GetCenterPosition();
            bool createdOverhead = trap.HasVisualChandelier &&
                                   trap.ChandelierTransform != null &&
                                   trap.ChandelierTransform.position.y > center.y + 0.5f &&
                                   trap.ChandelierTransform.position.y <= center.y + 2.5f;
            float uprightDelta = trap.ChandelierTransform != null
                ? Mathf.Abs(Mathf.DeltaAngle(0f, trap.ChandelierTransform.eulerAngles.z))
                : 999f;
            Assert(createdOverhead && uprightDelta < 0.01f,
                "WineCellarTrap_RotatedRoom_HangsUprightAboveCenter",
                $"created={trap.HasVisualChandelier}, posY={trap.ChandelierTransform?.position.y}, centerY={center.y}, uprightDelta={uprightDelta}");

            // Manually rotated parent without RoomPiece.Rotate90Clockwise(), and disabled BoxCollider2D before SyncTransforms
            GameObject manualParent = new GameObject("ManualRotatedWineCellar");
            manualParent.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            BoxCollider2D manualCol = manualParent.AddComponent<BoxCollider2D>();
            manualCol.offset = new Vector2(-0.5f, 1.5f);
            manualCol.size = new Vector2(5f, 5f);
            manualCol.enabled = false;
            RoomZone manualZone = manualParent.AddComponent<RoomZone>();
            manualZone.roomName = "Wine Cellar";
            Vector2 manualCenter = manualZone.GetCenterPosition();
            Vector2 expectedManualCenter = manualParent.transform.TransformPoint(manualCol.offset);
            Assert(Vector2.Distance(manualCenter, expectedManualCenter) < 0.01f,
                "RoomZone_GetCenterPosition_AccurateWhileColliderDisabledAndRotated",
                $"got={manualCenter}, expected={expectedManualCenter}");

            GameObject childTrapObj = new GameObject("ChildTrap");
            childTrapObj.transform.SetParent(manualParent.transform, false);
            GameObject childVisualObj = new GameObject("Chandelier");
            childVisualObj.transform.SetParent(childTrapObj.transform, false);
            childVisualObj.transform.localPosition = new Vector3(0f, 2f, 0f);
            SpriteRenderer childSr = childVisualObj.AddComponent<SpriteRenderer>();
            childSr.sprite = chandelierSprite;
            WineCellarTrap manualTrap = childTrapObj.AddComponent<WineCellarTrap>();
            manualTrap.Configure(manualZone, chandelierSprite);
            float manualUprightDelta = Mathf.Abs(Mathf.DeltaAngle(0f, childVisualObj.transform.eulerAngles.z));
            Assert(manualUprightDelta < 0.01f && Vector2.Distance(childTrapObj.transform.position, expectedManualCenter) < 0.01f,
                "WineCellarTrap_ManuallyRotatedParent_HangsUprightAtCenter",
                $"uprightDelta={manualUprightDelta}, pos={childTrapObj.transform.position}, expected={expectedManualCenter}");

            // Dead player with Gun cannot trigger trap
            GameObject deadPlayerObj = new GameObject("DeadPlayerWithGun");
            PlayerStats deadStats = deadPlayerObj.AddComponent<PlayerStats>();
            deadStats.ResetStats();
            PlayerRoomTracker deadTracker = deadPlayerObj.AddComponent<PlayerRoomTracker>();
            deadTracker.SetCurrentRoom(manualZone);
            deadStats.TakeDamage(StatType.Sanity, 10);
            GameObject gunInvObj = new GameObject("DeadPlayerGunInv");
            InventoryManager gunInv = gunInvObj.AddComponent<InventoryManager>();
            gunInv.ResetInventory();
            gunInv.AddItem(new ItemData { itemId = "dead_gun", itemName = "Revolver", itemType = ItemType.Gun, ammo = 2 });
            GameObject mObj = new GameObject("LiveManiac");
            MonsterStats liveManiac = mObj.AddComponent<MonsterStats>();
            liveManiac.Configure(MonsterType.Maniac, 4, 2, 0, true, 10);
            liveManiac.SetCurrentRoom(manualZone);
            Assert(!manualTrap.CheckAndTriggerTrapImmediate(deadTracker, liveManiac) && !manualTrap.IsTriggered,
                "WineCellarTrap_DeadPlayerWithGun_Rejected");

            DestroyImmediate(mObj);
            DestroyImmediate(gunInvObj);
            DestroyImmediate(deadPlayerObj);
            DestroyImmediate(manualParent);

            GameManager existingGm = GameManager.Instance;
            GameObject gmObj = null;
            GameManager gm = existingGm;
            GamePhase previousPhase = existingGm != null ? existingGm.CurrentPhase : GamePhase.Exploration;
            if (gm == null)
            {
                gmObj = new GameObject("Test_GameManager_VictoryDelay");
                gm = gmObj.AddComponent<GameManager>();
            }

            gm.SetGamePhase(GamePhase.Haunt);
            gm.TriggerVictory("Chandelier crushed Maniac!", 0.7f);
            Assert(gm.CurrentPhase == GamePhase.Victory && Mathf.Approximately(gm.VictoryUiDelaySeconds, 0.7f),
                "GameManager_TriggerVictory_SetsPhaseImmediatelyAndPreservesUiDelay");

            gm.SetGamePhase(GamePhase.Haunt);
            Assert(Mathf.Approximately(gm.VictoryUiDelaySeconds, 0f),
                "GameManager_SetGamePhase_ClearsVictoryUiDelay");

            gm.ResetForNewRun();
            Assert(gm.CurrentPhase == GamePhase.Exploration && Mathf.Approximately(gm.VictoryUiDelaySeconds, 0f) && !gm.HasSetpoint,
                "GameManager_ResetForNewRun_RestoresExplorationAndClearsDelay");

            if (existingGm != null)
            {
                existingGm.SetGamePhase(previousPhase);
            }
            if (gmObj != null)
            {
                DestroyImmediate(gmObj);
            }
            DestroyImmediate(roomPieceObj);
            DestroyImmediate(chandelierSprite);
            DestroyImmediate(tex);
        }

        // 11e. CameraFollow Shake Activation and Input Validation
        private void Test_CameraFollow_TriggerShake()
        {
            GameObject camObj = new GameObject("Test_CameraFollow");
            CameraFollow cam = camObj.AddComponent<CameraFollow>();

            Assert(!cam.IsShaking, "CameraFollow_InitialState_NotShaking");

            cam.TriggerShake(0f, 0.5f);
            cam.TriggerShake(0.25f, 0f);
            Assert(!cam.IsShaking, "CameraFollow_NonPositiveParams_Ignored");

            cam.TriggerShake(0.25f, 0.28f);
            Assert(cam.IsShaking, "CameraFollow_TriggerShake_ActivatesShaking");

            DestroyImmediate(camObj);
        }

        // 12. Library Clue Sanity Investigation
        private void Test_LibraryClue_SanityInvestigation()
        {
            GameObject libRoomObj = new GameObject("LibraryRoom");
            RoomZone libZone = libRoomObj.AddComponent<RoomZone>();
            libZone.roomName = "Library";

            GameObject playerObj = new GameObject("Test_Player_Lib");
            PlayerStats pStats = playerObj.AddComponent<PlayerStats>();
            pStats.ResetStats(); // Sanity = 3
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(libZone);

            GameObject libClueObj = new GameObject("LibraryClue");
            LibraryClue libClue = libClueObj.AddComponent<LibraryClue>();
            libClue.Configure(libZone);

            // Test low roll < 2 fails
            bool failedAttempt = libClue.TryInvestigateLibrary(tracker, forcedRoll: 1);
            Assert(!failedAttempt, "LibraryClue_RollUnder2_Fails");
            Assert(pStats.Sanity == 3, "LibraryClue_FailedRoll_NoSanityGranted");

            // Test high roll >= 2 succeeds and grants +1 Sanity
            bool successAttempt = libClue.TryInvestigateLibrary(tracker, forcedRoll: 3);
            Assert(successAttempt, "LibraryClue_Roll2OrHigher_Succeeds");
            Assert(pStats.Sanity == 4, "LibraryClue_Granted_Plus1_Sanity");

            DestroyImmediate(playerObj);
            DestroyImmediate(libRoomObj);
            DestroyImmediate(libClueObj);
        }

        // 13. ScenarioManager Haunt Trigger on 2 Event Rooms
        private void Test_ScenarioManager_HauntTrigger()
        {
            GameObject scenObj = new GameObject("Test_ScenarioManager");
            ScenarioManager scenario = scenObj.AddComponent<ScenarioManager>();
            scenario.ResetScenarios();

            GameObject room1Obj = new GameObject("EventRoom1");
            RoomZone room1 = room1Obj.AddComponent<RoomZone>();
            room1.roomName = "Crypt";

            GameObject room2Obj = new GameObject("EventRoom2");
            RoomZone room2 = room2Obj.AddComponent<RoomZone>();
            room2.roomName = "Ritual Chamber";

            scenario.RegisterEventRoomDiscovery(room1, ScenarioType.Ghost);
            Assert(!scenario.HauntTriggered, "ScenarioManager_1EventRoom_HauntNotTriggered");

            scenario.RegisterEventRoomDiscovery(room2, ScenarioType.Ghost);
            Assert(scenario.HauntTriggered && scenario.ActiveScenario == ScenarioType.Ghost, "ScenarioManager_2EventRooms_HauntTriggered");

            // Also verify Maniac scenario is reachable via Wine Cellar (Maniac) + wild Event room (None)
            scenario.ResetScenarios();
            GameObject wineObj = new GameObject("EventRoom_Wine");
            RoomZone wineRoom = wineObj.AddComponent<RoomZone>();
            wineRoom.roomName = "Wine Cellar";
            GameObject ritualObj = new GameObject("EventRoom_Ritual");
            RoomZone ritualRoom = ritualObj.AddComponent<RoomZone>();
            ritualRoom.roomName = "Ritual Chamber";

            scenario.RegisterEventRoomDiscovery(wineRoom, ScenarioType.Maniac);
            Assert(!scenario.HauntTriggered, "ScenarioManager_Maniac_1EventRoom_NotYetTriggered");
            scenario.RegisterEventRoomDiscovery(ritualRoom, ScenarioType.None);
            Assert(scenario.HauntTriggered && scenario.ActiveScenario == ScenarioType.Maniac,
                "ScenarioManager_Maniac_TriggeredWithWildEventRoom",
                $"triggered={scenario.HauntTriggered}, active={scenario.ActiveScenario}");

            DestroyImmediate(wineObj);
            DestroyImmediate(ritualObj);
            DestroyImmediate(room1Obj);
            DestroyImmediate(room2Obj);
            DestroyImmediate(scenObj);
        }

        private void Test_EventRoom_RequiresTrackedEntry()
        {
            GameObject fixture = new GameObject("Test_EventRoom_RequiresTrackedEntry");
            try
            {
                GameObject player = new GameObject("Player");
                player.transform.SetParent(fixture.transform);
                PlayerRoomTracker tracker = player.AddComponent<PlayerRoomTracker>();
                BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();

                GameObject previousObject = new GameObject("Previous Room");
                previousObject.transform.SetParent(fixture.transform);
                RoomZone previous = previousObject.AddComponent<RoomZone>();
                previous.roomName = "Wine Cellar";

                GameObject eventObject = new GameObject("Event Room");
                eventObject.transform.SetParent(fixture.transform);
                eventObject.transform.position = new Vector3(10, 0, 0);
                RoomZone eventRoom = eventObject.AddComponent<RoomZone>();
                eventRoom.roomName = "Ritual Chamber";
                eventRoom.roomType = RoomType.Event;
                eventRoom.ZoneCollider.size = new Vector2(4, 4);
                eventRoom.ZoneCollider.isTrigger = true;
                EventTrigger roomEvent = eventObject.AddComponent<EventTrigger>();
                roomEvent.Configure(ScenarioType.None, eventRoom);

                FieldInfo triggered = typeof(EventTrigger).GetField("triggered", BindingFlags.Instance | BindingFlags.NonPublic);
                bool EventWasTriggered() => (bool)triggered.GetValue(roomEvent);
                tracker.SetCurrentRoom(previous);
                tracker.SetSpeedPoints(3);
                bool trackedBeforeEvent = false;
                tracker.OnRoomChanged += (oldRoom, newRoom) =>
                {
                    trackedBeforeEvent = oldRoom == previous && newRoom == eventRoom &&
                        tracker.SpeedPoints == 2 && !EventWasTriggered();
                };

                // Emulate the physics callbacks in Edit Mode. The player's edge overlaps
                // the trigger at x=8, but the player's center is still outside the room.
                player.transform.position = new Vector3(7.8f, 0, 0);
                MethodInfo rawEnter = typeof(EventTrigger).GetMethod("OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo roomStay = typeof(PlayerRoomTracker).GetMethod("OnTriggerStay2D", BindingFlags.Instance | BindingFlags.NonPublic);
                object[] roomContact = { eventRoom.ZoneCollider };
                rawEnter?.Invoke(roomEvent, new object[] { playerCollider });
                roomStay.Invoke(tracker, roomContact);
                Assert(!EventWasTriggered() && tracker.CurrentRoom == previous && tracker.SpeedPoints == 3,
                    "EventRoom_OverlapWithoutTrackedEntry_DoesNotDiscover");

                player.transform.position = new Vector3(8.2f, 0, 0);
                roomStay.Invoke(tracker, roomContact);
                Assert(tracker.CurrentRoom == eventRoom && trackedBeforeEvent && EventWasTriggered(),
                    "EventRoom_CenterEntry_CommitsRoomAndSpeedBeforeDiscovery");

                roomStay.Invoke(tracker, roomContact);
                Assert(tracker.SpeedPoints == 2, "EventRoom_StayingInside_DoesNotChargeSpeedAgain");
            }
            finally
            {
                DestroyImmediate(fixture);
            }
        }


        // 14. MansionGraph BFS, Furthest Room, Dead-End Push
        private void Test_MansionGraph_BFS_FurthestRoom_And_DeadEndPush()
        {
            GameObject graphObj = new GameObject("Test_Graph");
            MansionGraph graph = graphObj.AddComponent<MansionGraph>();

            GameObject roomAObj = new GameObject("RoomA");
            RoomZone roomA = roomAObj.AddComponent<RoomZone>();
            roomA.roomName = "Foyer";
            roomAObj.transform.position = new Vector3(0, 0, 0);

            GameObject roomBObj = new GameObject("RoomB");
            RoomZone roomB = roomBObj.AddComponent<RoomZone>();
            roomB.roomName = "Hallway";
            roomBObj.transform.position = new Vector3(14, 0, 0);

            GameObject roomCObj = new GameObject("RoomC");
            RoomZone roomC = roomCObj.AddComponent<RoomZone>();
            roomC.roomName = "Kitchen";
            roomCObj.transform.position = new Vector3(28, 0, 0);

            GameObject roomDObj = new GameObject("RoomD");
            RoomZone roomD = roomDObj.AddComponent<RoomZone>();
            roomD.roomName = "Pantry_DeadEnd";
            roomDObj.transform.position = new Vector3(42, 0, 0);

            graph.RegisterRoom(roomA);
            graph.RegisterRoom(roomB);
            graph.RegisterRoom(roomC);
            graph.RegisterRoom(roomD);

            graph.AddConnection(roomA, roomB);
            graph.AddConnection(roomB, roomC);
            graph.AddConnection(roomC, roomD);

            // BFS Shortest Path
            List<RoomZone> path = graph.FindShortestPath(roomA, roomD);
            Assert(path.Count == 4 && path[0] == roomA && path[3] == roomD, "MansionGraph_FindShortestPath_BFS");

            // Furthest Room
            RoomZone furthest = graph.GetFurthestRoom(roomA);
            Assert(furthest == roomD, "MansionGraph_GetFurthestRoom_ReturnsFurthestLeaf");

            // Push Monster Back 2 rooms from B avoiding player in A
            // Path: B -> C -> D
            RoomZone retreat = graph.PushMonsterBack(roomB, roomA, 2, out bool isDeadEnd);
            Assert(retreat == roomD && isDeadEnd, "MansionGraph_PushMonsterBack_DeadEndStunFlag");

            DestroyImmediate(roomAObj);
            DestroyImmediate(roomBObj);
            DestroyImmediate(roomCObj);
            DestroyImmediate(roomDObj);
            DestroyImmediate(graphObj);
        }

        // 15. Starting Sảnh Safe Foyer Flag
        private void Test_StartingSanh_SafeFoyerFlag()
        {
            GameObject foyerObj = new GameObject("FoyerZone");
            RoomZone foyer = foyerObj.AddComponent<RoomZone>();
            foyer.roomName = "Foyer";

            GameObject entranceObj = new GameObject("EntranceHallZone");
            RoomZone entrance = entranceObj.AddComponent<RoomZone>();
            entrance.roomName = "Entrance Hall";

            GameObject normalObj = new GameObject("NormalRoom");
            RoomZone normal = normalObj.AddComponent<RoomZone>();
            normal.roomName = "Attic";

            Assert(foyer.IsSafeFoyerZone, "StartingSanh_Foyer_IsSafeFoyerZone");
            Assert(entrance.IsSafeFoyerZone, "StartingSanh_EntranceHall_IsSafeFoyerZone");
            Assert(!normal.IsSafeFoyerZone, "StartingSanh_Attic_IsNotSafeFoyerZone");

            DestroyImmediate(foyerObj);
            DestroyImmediate(entranceObj);
            DestroyImmediate(normalObj);
        }

#if UNITY_EDITOR
        private void Test_DeadEndDoors_DeliveredWallSprite()
        {
            Sprite wallSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Game/Art/Tiles/Wall_DeadEnd_Flat.png");
            Assert(wallSprite != null, "DeadEndWall_DeliveredSprite_Imports");
            if (wallSprite == null)
                return;

            GameObject managerObject = new GameObject("Test_DeadEndWallManager");
            RoomPlacementManager manager = managerObject.AddComponent<RoomPlacementManager>();
            UnityEditor.SerializedObject managerSettings = new UnityEditor.SerializedObject(manager);
            managerSettings.FindProperty("deadEndWallSprite").objectReferenceValue = wallSprite;
            managerSettings.ApplyModifiedPropertiesWithoutUndo();

            try
            {
                foreach (DoorDirection direction in Enum.GetValues(typeof(DoorDirection)))
                {
                    for (int variant = 0; variant < 2; variant++)
                    {
                        string caseName = $"DeadEndWall_{direction}_{(variant == 0 ? "RuntimeHandler" : "ExistingHandler")}";
                        GameObject doorObject = new GameObject(caseName);
                        try
                        {
                            doorObject.transform.position = new Vector3(200f, 200f, 0f);
                            doorObject.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                            doorObject.transform.localScale = new Vector3(1.5f, 0.75f, 1f);
                            BoxCollider2D trigger = doorObject.AddComponent<BoxCollider2D>();
                            trigger.isTrigger = true;
                            ExplorationDoor door = doorObject.AddComponent<ExplorationDoor>();
                            door.Configure(direction, manager);

                            if (variant == 1)
                            {
                                doorObject.AddComponent<DeadEndDoorHandler>();
                                GameObject existingVisual = new GameObject("BrickWallVisual");
                                existingVisual.transform.SetParent(doorObject.transform, false);
                                existingVisual.AddComponent<SpriteRenderer>();
                                existingVisual.SetActive(false);
                            }

                            BoxCollider2D blocker = doorObject.transform.Find("Blocker").GetComponent<BoxCollider2D>();
                            blocker.offset = new Vector2(0.1f, -0.05f);
                            door.SealAsDeadEnd();
                            Physics2D.SyncTransforms();

                            DeadEndDoorHandler handler = doorObject.GetComponent<DeadEndDoorHandler>();
                            SpriteRenderer wall = blocker.GetComponentInChildren<SpriteRenderer>();
                            Assert(handler != null && handler.IsSealed, caseName + "_Sealed");
                            Assert(!door.enabled && !trigger.enabled, caseName + "_ExplorationDisabled");
                            Assert(blocker.enabled && !blocker.isTrigger, caseName + "_SolidBlocker");
                            Assert(wall != null && wall.sprite == wallSprite && wall.color == Color.white,
                                caseName + "_DeliveredSprite");
                            Assert(wall != null && wall.sortingLayerName == "Walls",
                                caseName + "_SortingLayerWalls", $"layer={wall?.sortingLayerName}");
                            // Visual must stay centered on the blocker AND fill the full trigger opening (not the thin 0.2m physics blocker).
                            // Here doorObject has localScale=(1.5, 0.75) rotated 90deg and trigger.size=(1, 1) -> expected world size=(0.75, 1.5).
                            Vector2 expectedWorldSize = new Vector2(0.75f, 1.5f);
                            Assert(wall != null
                                && Vector2.Distance(wall.bounds.center, blocker.bounds.center) < 0.001f
                                && Vector2.Distance(wall.bounds.size, expectedWorldSize) < 0.001f,
                                caseName + "_VisualFillsOpening",
                                $"centerDelta={(wall != null ? Vector2.Distance(wall.bounds.center, blocker.bounds.center) : -1f):F4}, size={wall?.bounds.size}, expected={expectedWorldSize}");

                            door.SealAsDeadEnd();
                            Assert(doorObject.GetComponentsInChildren<SpriteRenderer>(true).Length == 1
                                && blocker.enabled, caseName + "_RepeatedSealIsStable");
                        }
                        finally
                        {
                            DestroyImmediate(doorObject);
                        }
                    }
                }

                // Verify standard 1:1 scale room doors (2x1 N/S and 1x2 E/W) are NOT squashed to 0.2m blocker thickness
                foreach (DoorDirection stdDir in Enum.GetValues(typeof(DoorDirection)))
                {
                    bool horizontalOpening = stdDir == DoorDirection.North || stdDir == DoorDirection.South;
                    Vector2 expectedOpening = horizontalOpening ? new Vector2(2f, 1f) : new Vector2(1f, 2f);
                    GameObject stdDoorObj = new GameObject($"DeadEndWall_Standard_{stdDir}");
                    try
                    {
                        stdDoorObj.transform.position = new Vector3(220f, 220f, 0f);
                        BoxCollider2D stdTrigger = stdDoorObj.AddComponent<BoxCollider2D>();
                        stdTrigger.isTrigger = true;
                        stdTrigger.size = expectedOpening;
                        ExplorationDoor stdDoor = stdDoorObj.AddComponent<ExplorationDoor>();
                        stdDoor.Configure(stdDir, manager);

                        stdDoor.SealAsDeadEnd();
                        Physics2D.SyncTransforms();

                        BoxCollider2D stdBlocker = stdDoorObj.transform.Find("Blocker").GetComponent<BoxCollider2D>();
                        SpriteRenderer stdWall = stdBlocker.GetComponentInChildren<SpriteRenderer>();
                        Assert(stdWall != null
                            && Vector2.Distance(stdWall.bounds.size, expectedOpening) < 0.001f
                            && stdWall.bounds.size.x >= 0.99f
                            && stdWall.bounds.size.y >= 0.99f,
                            $"DeadEndWall_Standard_{stdDir}_NotSquashedToThinBlocker",
                            $"wallSize={stdWall?.bounds.size}, blockerSize={stdBlocker.bounds.size}, expected={expectedOpening}");
                    }
                    finally
                    {
                        DestroyImmediate(stdDoorObj);
                    }
                }

                GameObject oldRoom = new GameObject("Test_DeadEnd_OldRoom");
                GameObject newRoom = new GameObject("Test_DeadEnd_NewRoom");
                try
                {
                    oldRoom.transform.position = new Vector3(100f, 100f, 0f);
                    newRoom.transform.position = new Vector3(103f, 100f, 0f);
                    oldRoom.AddComponent<RoomPiece>();
                    RoomPiece newPiece = newRoom.AddComponent<RoomPiece>();
                    oldRoom.AddComponent<RoomZone>();
                    newRoom.AddComponent<RoomZone>();
                    oldRoom.GetComponent<BoxCollider2D>().size = new Vector2(3f, 3f);
                    newRoom.GetComponent<BoxCollider2D>().size = new Vector2(3f, 3f);

                    GameObject oldDoorObject = new GameObject("OldDoorFacingNewWall");
                    oldDoorObject.transform.SetParent(oldRoom.transform, false);
                    oldDoorObject.transform.localPosition = new Vector3(1.5f, -0.75f, 0f);
                    ExplorationDoor oldDoor = oldDoorObject.AddComponent<ExplorationDoor>();
                    oldDoor.Configure(DoorDirection.East, manager);

                    GameObject newDoorObject = new GameObject("NewDoorFacingOldWall");
                    newDoorObject.transform.SetParent(newRoom.transform, false);
                    newDoorObject.transform.localPosition = new Vector3(-1.5f, 0.75f, 0f);
                    ExplorationDoor newDoor = newDoorObject.AddComponent<ExplorationDoor>();
                    newDoor.Configure(DoorDirection.West, manager);

                    manager.ResolveDeadEndDoorsBidirectional(newPiece);
                    Assert(oldDoor.GetComponent<DeadEndDoorHandler>()?.IsSealed == true,
                        "DeadEndWall_OldDoorFacingNewWall_Sealed");
                    Assert(newDoor.GetComponent<DeadEndDoorHandler>()?.IsSealed == true,
                        "DeadEndWall_NewDoorFacingOldWall_Sealed");
                }
                finally
                {
                    DestroyImmediate(oldRoom);
                    DestroyImmediate(newRoom);
                }
            }
            finally
            {
                DestroyImmediate(managerObject);
            }
        }
#endif

        // 16. RoomPlacementManager 9-Room Deck & Early Batch Guarantees
        private void Test_RoomPlacementManager_WeightedDeck()
        {
            GameObject rpmObj = new GameObject("Test_RPM");
            RoomPlacementManager rpm = rpmObj.AddComponent<RoomPlacementManager>();
            rpm.ForceInitializeDeck();

            // Total deck size must be 10 rooms (1 foyer + 10 deck = 11 total mansion rooms)
            Assert(rpm.RemainingRooms.Count == 10, "Deck_TotalRooms_Is_10", $"got={rpm.RemainingRooms.Count}");
            Assert(rpm.MaxTotalRooms == 11, "Deck_MaxTotalRooms_Is_11", $"got={rpm.MaxTotalRooms}");

            // Count room types
            int itemCount = 0;
            int eventCount = 0;
            int normalCount = 0;
            bool hasGun = false;

            foreach (var r in rpm.RemainingRooms)
            {
                if (r.roomType == RoomType.Item) itemCount++;
                else if (r.roomType == RoomType.Event) eventCount++;
                else normalCount++;

                if (r.isGunRoom) hasGun = true;
            }

            Assert(itemCount == 3, "Deck_ItemRooms_Count_Is_3");
            Assert(eventCount == 3, "Deck_EventRooms_Count_Is_3");
            Assert(normalCount == 4, "Deck_NormalRooms_Count_Is_4", $"got={normalCount}");
            Assert(hasGun, "Deck_Contains_GunRoom");

            // Early batch (slots 0..4) must contain at least 1 Gun/Item room and 2 Event rooms
            bool earlyHasGun = false;
            int earlyEventCount = 0;
            for (int i = 0; i < 5 && i < rpm.RemainingRooms.Count; i++)
            {
                var card = rpm.RemainingRooms[i];
                if (card.isGunRoom || card.roomType == RoomType.Item) earlyHasGun = true;
                if (card.roomType == RoomType.Event) earlyEventCount++;
            }

            Assert(earlyHasGun, "Deck_EarlyBatch_Guarantees_GunOrItem");
            Assert(earlyEventCount >= 2, "Deck_EarlyBatch_Guarantees_2_EventRooms");

            // Test Mansion Lockdown Trigger
            Assert(!rpm.IsLockdown, "Lockdown_InitialState_False");
            rpm.TriggerMansionLockdown();
            Assert(rpm.IsLockdown, "Lockdown_Triggered_True");

            DestroyImmediate(rpmObj);
        }

#if UNITY_EDITOR
        private void Test_Week1_Prefabs_Rooms_Items_And_Scene()
        {
            // 1. Player sprite world height & 3-pose sheet check (Front, Side/Walk, Back at PPU=64 ~= 1.48-1.52m, bottom-center pivot)
            UnityEngine.Object[] playerAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/Player_Detective_Sheet.png");
            Sprite detectiveFront = null;
            Sprite detectiveWalk = null;
            Sprite detectiveBack = null;
            foreach (var obj in playerAssets)
            {
                if (!(obj is Sprite s)) continue;
                if (s.name == "Detective_Front") detectiveFront = s;
                else if (s.name == "Detective_Walk") detectiveWalk = s;
                else if (s.name == "Detective_Back." || s.name.StartsWith("Detective_Back")) detectiveBack = s;
            }
            Assert(detectiveFront != null && detectiveFront.bounds.size.y <= 1.6f && detectiveFront.bounds.size.y >= 1.0f,
                "Week1_PlayerSprite_WorldHeightScaled",
                $"height={detectiveFront?.bounds.size.y}");
            Assert(detectiveFront != null && detectiveWalk != null && detectiveBack != null &&
                   Mathf.Approximately(detectiveFront.pivot.y, 0f) &&
                   Mathf.Approximately(detectiveWalk.pivot.y, 0f) &&
                   Mathf.Approximately(detectiveBack.pivot.y, 0f) &&
                   detectiveWalk.bounds.size.y <= 1.6f && detectiveWalk.bounds.size.y >= 1.0f &&
                   detectiveBack.bounds.size.y <= 1.6f && detectiveBack.bounds.size.y >= 1.0f,
                "Week1_PlayerSpriteSheet_All3DirectionalSlicesValid",
                $"front={detectiveFront != null}, walk={detectiveWalk != null}, back={detectiveBack != null}");

            // 2. Item Prefabs check (clean sprites, normal collider size <= 1.2m, zero local offset, Pistol bonusDice == 2)
            CheckItemPrefab("Assets/_Game/Prefabs/Items/Pistol.prefab", ItemType.Gun, expectedBonusDice: 2, expectedSpeedBonus: 0, "Item_Gun");
            CheckItemPrefab("Assets/_Game/Prefabs/Items/Armor.prefab", ItemType.Armor, expectedBonusDice: 0, expectedSpeedBonus: 0, "Item_Armor");
            CheckItemPrefab("Assets/_Game/Prefabs/Items/LeatherShoes.prefab", ItemType.Shoes, expectedBonusDice: 0, expectedSpeedBonus: 1, "Item_Boot");

            // 3. Room Prefabs check (14x14 bounds, 12x12 RoomZone active, 7.0m doors, 1m perimeter Wall_DeadEnd_Flat, zero prop-wall overlap)
            TileBase wallTile = UnityEditor.AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Game/Art/Tiles/Wall_DeadEnd_Flat.asset");
            Assert(wallTile != null, "Week1_WallDeadEndTileAsset_Exists");

            string[] roomPaths = new[]
            {
                "Assets/_Game/Prefabs/Rooms/Room_Foyer.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_Kitchen.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_Library.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_Corner.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_Straight.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_T.prefab"
            };

            foreach (string path in roomPaths)
            {
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert(prefab != null, $"RoomPrefab_Loaded_{System.IO.Path.GetFileNameWithoutExtension(path)}");
                if (prefab == null) continue;

                string label = prefab.name;
                RoomPiece piece = prefab.GetComponent<RoomPiece>();
                RoomZone zone = piece != null ? piece.GetRoomZone() : null;
                Assert(piece != null && piece.PlacementBounds != null && piece.PlacementBounds.size == new Vector2(14f, 14f),
                    $"{label}_PlacementBounds_14x14");
                Assert(zone != null && zone.gameObject.activeSelf && zone.ZoneCollider != null && zone.ZoneCollider.size == new Vector2(12f, 12f),
                    $"{label}_ActiveRoomZone_12x12");

                if (label == "Room_Foyer")
                {
                    Assert(zone != null && zone.IsSafeFoyerZone, "Room_Foyer_SafeFoyerFlag");
                }

                DoorMarker[] markers = prefab.GetComponentsInChildren<DoorMarker>(true);
                int openDoors = 0;
                foreach (var m in markers)
                {
                    if (!m.HasDoor) continue;
                    openDoors++;
                    float dist = Vector2.Distance(Vector2.zero, m.transform.localPosition);
                    Assert(Mathf.Abs(dist - 7.0f) < 0.05f, $"{label}_Door_{m.Direction}_At7m", $"dist={dist}");
                }
                Assert(openDoors >= 2, $"{label}_HasAtLeast2Doors");

                Tilemap wallMap = null;
                Tilemap floorMap = null;
                Tilemap propsMap = null;
                foreach (var tm in prefab.GetComponentsInChildren<Tilemap>(true))
                {
                    if (tm.name == "Tilemap_Walls") wallMap = tm;
                    else if (tm.name == "Tilemap_Floor") floorMap = tm;
                    else if (tm.name == "Tilemap_Props") propsMap = tm;
                }

                // Template rooms (Corner/Straight/T) must still use Wall_DeadEnd_Flat exclusively.
                // Themed rooms (Foyer, Kitchen, Library, WineCellar, etc.) may use any perimeter tile (Strategy A theming).
                bool isTemplateRoom = label == "Room_Corner" || label == "Room_Straight" || label == "Room_T";
                bool walls1mAndCorrectAsset = wallMap != null;
                if (wallMap != null)
                {
                    for (int y = -7; y <= 6; y++)
                    {
                        for (int x = -7; x <= 6; x++)
                        {
                            TileBase tile = wallMap.GetTile(new Vector3Int(x, y, 0));
                            bool isPerimeter = (x == -7 || x == 6 || y == -7 || y == 6);
                            if (tile != null)
                            {
                                // Any tile must be on the perimeter (never interior)
                                if (!isPerimeter)
                                {
                                    walls1mAndCorrectAsset = false;
                                }
                                // Template rooms must use exactly Wall_DeadEnd_Flat
                                else if (isTemplateRoom && wallTile != null && tile != wallTile)
                                {
                                    walls1mAndCorrectAsset = false;
                                }
                            }
                        }
                    }
                }
                Assert(walls1mAndCorrectAsset, $"{label}_Walls_1mPerimeter_{(isTemplateRoom ? "WallDeadEndFlat" : "AnyThemedTile")}");

                bool floorFull12x12 = floorMap != null;
                if (floorMap != null)
                {
                    for (int y = -6; y <= 5; y++)
                    {
                        for (int x = -6; x <= 5; x++)
                        {
                            if (floorMap.GetTile(new Vector3Int(x, y, 0)) == null)
                            {
                                floorFull12x12 = false;
                            }
                        }
                    }
                }
                Assert(floorFull12x12, $"{label}_Floor_Full12x12Interior");

                bool propsNoWallOverlap = true;
                if (propsMap != null)
                {
                    BoundsInt pb = propsMap.cellBounds;
                    for (int y = pb.yMin; y < pb.yMax; y++)
                    {
                        for (int x = pb.xMin; x < pb.xMax; x++)
                        {
                            if (propsMap.GetTile(new Vector3Int(x, y, 0)) != null)
                            {
                                // 2x2 prop tiles (PPU=32, 64x64) must stay within [-5..4] x [-5..4] to avoid overlapping perimeter walls
                                if (x < -5 || x > 4 || y < -5 || y > 4)
                                {
                                    propsNoWallOverlap = false;
                                }
                            }
                        }
                    }
                }
                Assert(propsNoWallOverlap, $"{label}_Props_NoWallOverlap");
            }

            // 4. Game.unity Scene check (in EditMode / batchmode)
            if (!Application.isPlaying)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
                try
                {
                    PlayerRoomTracker sceneTracker = null;
                    PlayerMovement sceneMovement = null;
                    SpriteRenderer scenePlayerSr = null;
                    RoomPlacementManager sceneRpm = null;
                    RoomPiece foyerPiece = null;
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        if (sceneTracker == null) sceneTracker = root.GetComponentInChildren<PlayerRoomTracker>(true);
                        if (sceneMovement == null) sceneMovement = root.GetComponentInChildren<PlayerMovement>(true);
                        if (scenePlayerSr == null && root.GetComponentInChildren<PlayerRoomTracker>(true) != null)
                            scenePlayerSr = root.GetComponentInChildren<SpriteRenderer>(true);
                        if (sceneRpm == null) sceneRpm = root.GetComponentInChildren<RoomPlacementManager>(true);
                        if (root.name == "Room_Foyer") foyerPiece = root.GetComponent<RoomPiece>();
                    }

                    Assert(sceneTracker != null && sceneTracker.MaxSpeedPoints == 3 && sceneTracker.SpeedPoints == 3,
                        "GameScene_PlayerSpeed_Is3");
                    Assert(scenePlayerSr != null && scenePlayerSr.sortingLayerName == "Entities" &&
                           scenePlayerSr.sprite == detectiveFront,
                        "GameScene_Player_SpriteAndEntitiesLayer",
                        $"layer={scenePlayerSr?.sortingLayerName}, sprite={scenePlayerSr?.sprite?.name}");
                    Assert(sceneMovement != null &&
                           sceneMovement.FrontSprite == detectiveFront &&
                           sceneMovement.SideSprite == detectiveWalk &&
                           sceneMovement.BackSprite == detectiveBack,
                        "GameScene_PlayerMovement_DirectionalSpritesWired",
                        $"front={sceneMovement?.FrontSprite?.name}, side={sceneMovement?.SideSprite?.name}, back={sceneMovement?.BackSprite?.name}");

                    if (sceneMovement != null)
                    {
                        GameObject playerClone = Instantiate(sceneMovement.gameObject);
                        Keyboard prevKbd = Keyboard.current;
                        Keyboard sceneTestKbd = InputSystem.AddDevice<Keyboard>("TestKeyboard_GameScenePlayer");
                        sceneTestKbd.MakeCurrent();
                        try
                        {
                            PlayerMovement clonePm = playerClone.GetComponent<PlayerMovement>();
                            SpriteRenderer cloneSr = playerClone.GetComponent<SpriteRenderer>();
                            Rigidbody2D cloneRb = playerClone.GetComponent<Rigidbody2D>();
                            MethodInfo pmUpdate = typeof(PlayerMovement).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo pmFixed = typeof(PlayerMovement).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);

                            InputSystem.QueueStateEvent(sceneTestKbd, new KeyboardState(Key.W));
                            InputSystem.Update();
                            pmUpdate?.Invoke(clonePm, null);
                            pmFixed?.Invoke(clonePm, null);
                            bool upOk = cloneSr.sprite == detectiveBack && !cloneSr.flipX && cloneRb.linearVelocity.y > 0.1f;

                            InputSystem.QueueStateEvent(sceneTestKbd, new KeyboardState(Key.D));
                            InputSystem.Update();
                            pmUpdate?.Invoke(clonePm, null);
                            pmFixed?.Invoke(clonePm, null);
                            bool rightOk = cloneSr.sprite == detectiveWalk && cloneSr.flipX && cloneRb.linearVelocity.x > 0.1f;

                            InputSystem.QueueStateEvent(sceneTestKbd, new KeyboardState(Key.A));
                            InputSystem.Update();
                            pmUpdate?.Invoke(clonePm, null);
                            pmFixed?.Invoke(clonePm, null);
                            bool leftOk = cloneSr.sprite == detectiveWalk && !cloneSr.flipX && cloneRb.linearVelocity.x < -0.1f;

                            InputSystem.QueueStateEvent(sceneTestKbd, new KeyboardState(Key.S));
                            InputSystem.Update();
                            pmUpdate?.Invoke(clonePm, null);
                            pmFixed?.Invoke(clonePm, null);
                            bool downOk = cloneSr.sprite == detectiveFront && !cloneSr.flipX && cloneRb.linearVelocity.y < -0.1f;

                            Assert(upOk && rightOk && leftOk && downOk,
                                "GameScene_PlayerClone_RuntimeKeyboardSwitchesAll3DetectiveSprites",
                                $"up={upOk}, right={rightOk}, left={leftOk}, down={downOk}");
                        }
                        finally
                        {
                            InputSystem.RemoveDevice(sceneTestKbd);
                            if (prevKbd != null && prevKbd.added)
                                prevKbd.MakeCurrent();
                            DestroyImmediate(playerClone);
                        }
                    }

                    Assert(foyerPiece != null && foyerPiece.GetRoomZone() != null && foyerPiece.GetRoomZone().IsSafeFoyerZone,
                        "GameScene_RoomFoyer_ActiveSafeRoomZone");
                    Assert(sceneRpm != null && sceneRpm.RemainingRooms != null, "GameScene_RoomPlacementManager_Present");
                }
                finally
                {
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private void CheckItemPrefab(string path, ItemType expectedType, int expectedBonusDice, int expectedSpeedBonus, string expectedSpritePrefix)
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            Assert(prefab != null, $"ItemPrefab_{name}_Exists");
            if (prefab == null) return;

            ItemPickup pickup = prefab.GetComponent<ItemPickup>();
            SpriteRenderer sr = prefab.GetComponent<SpriteRenderer>();
            BoxCollider2D col = prefab.GetComponent<BoxCollider2D>();

            Assert(prefab.transform.localPosition == Vector3.zero && prefab.transform.localScale == Vector3.one,
                $"ItemPrefab_{name}_CleanTransform");
            Assert(sr != null && sr.sprite != null && sr.sprite.name.StartsWith(expectedSpritePrefix),
                $"ItemPrefab_{name}_PixelArtSprite", $"sprite={sr?.sprite?.name}");
            Assert(col != null && col.isTrigger && col.size.x <= 1.2f && col.size.y <= 1.2f,
                $"ItemPrefab_{name}_NormalTriggerCollider", $"size={col?.size}");
            Assert(pickup != null && pickup.Item != null && pickup.Item.itemType == expectedType,
                $"ItemPrefab_{name}_ItemType");
            if (expectedBonusDice > 0)
                Assert(pickup.Item.bonusDice == expectedBonusDice, $"ItemPrefab_{name}_BonusDice_{expectedBonusDice}", $"got={pickup.Item.bonusDice}");
            if (expectedSpeedBonus > 0)
                Assert(pickup.Item.speedBonus == expectedSpeedBonus, $"ItemPrefab_{name}_SpeedBonus_{expectedSpeedBonus}", $"got={pickup.Item.speedBonus}");
        }

        // 18. Week 2 Assets, Enemy Prefabs, HUD Canvas, Dice Duel Modal, Carpet Tiles & Game Scene Wiring
        private void Test_Week2_UI_EnemyPrefabs_And_Carpets()
        {
            // 1. Carpet Tile Assets & Palette
            TileBase libCarpetTile = UnityEditor.AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Game/Art/Tiles/Tile_Carpet_Library.asset");
            TileBase wineCarpetTile = UnityEditor.AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Game/Art/Tiles/Tile_Carpet_Floor_Wine.asset");
            Assert(libCarpetTile != null, "Week2_TileCarpetLibrary_AssetExists");
            Assert(wineCarpetTile != null, "Week2_TileCarpetWine_AssetExists");

            GameObject palettePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Tiles/Palettes/Mansion_Palette.prefab");
            Assert(palettePrefab != null, "Week2_MansionPalette_Exists");
            if (palettePrefab != null)
            {
                Tilemap palMap = palettePrefab.GetComponentInChildren<Tilemap>(true);
                bool hasLibTile = false;
                bool hasWineTile = false;
                if (palMap != null)
                {
                    BoundsInt pb = palMap.cellBounds;
                    for (int y = pb.yMin; y < pb.yMax; y++)
                    {
                        for (int x = pb.xMin; x < pb.xMax; x++)
                        {
                            TileBase t = palMap.GetTile(new Vector3Int(x, y, 0));
                            if (t == libCarpetTile) hasLibTile = true;
                            if (t == wineCarpetTile) hasWineTile = true;
                        }
                    }
                }
                Assert(hasLibTile && hasWineTile, "Week2_MansionPalette_ContainsCarpetTiles");
            }

            // Room_Library and Room_WineCellar use their carpet tiles
            GameObject roomLib = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Library.prefab");
            GameObject roomWine = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
            Assert(RoomHasFloorTile(roomLib, libCarpetTile), "Week2_RoomLibrary_UsesLibraryCarpetTile");
            Assert(RoomHasFloorTile(roomWine, wineCarpetTile), "Week2_RoomWineCellar_UsesWineCarpetTile");

            // 2. Enemy Prefabs (Maniac Might 5, Ghost Might 4, Minion Might 1)
            CheckEnemyPrefab("Assets/_Game/Prefabs/Enemies/Maniac.prefab", MonsterType.Maniac, expectedMight: 5, expectedSpeed: 2, expectedImmune: true, expectedSpritePrefix: "Char_Maniac", isMinion: false);
            CheckEnemyPrefab("Assets/_Game/Prefabs/Enemies/Ghost.prefab", MonsterType.Ghost, expectedMight: 4, expectedSpeed: 3, expectedImmune: false, expectedSpritePrefix: "Char_Ghost", isMinion: false);
            CheckEnemyPrefab("Assets/_Game/Prefabs/Enemies/Minion.prefab", MonsterType.Minion, expectedMight: 1, expectedSpeed: 1, expectedImmune: false, expectedSpritePrefix: "Char_Minion", isMinion: true);

            // Runtime spawn test via HauntSpawnManager using fallback/serialized Enemy prefabs
            MansionGraph prevGraph = MansionGraph.Instance;
            bool createdGraph = prevGraph == null;
            GameObject graphObj = createdGraph ? new GameObject("Test_W2_Graph") : null;
            MansionGraph activeGraph = createdGraph ? graphObj.AddComponent<MansionGraph>() : prevGraph;
            if (createdGraph) MansionGraph.SetInstance(activeGraph);

            bool createdSpawnMgr = HauntSpawnManager.Instance == null;
            GameObject spawnObj = createdSpawnMgr ? new GameObject("Test_W2_HauntSpawn") : null;
            HauntSpawnManager spawnMgr = createdSpawnMgr ? spawnObj.AddComponent<HauntSpawnManager>() : HauntSpawnManager.Instance;

            GameObject foyerRoomObj = new GameObject("Test_W2_Foyer");
            RoomZone foyerRoom = foyerRoomObj.AddComponent<RoomZone>();
            foyerRoom.roomName = "Foyer";
            GameObject farRoomObj = new GameObject("Test_W2_Far");
            RoomZone farRoom = farRoomObj.AddComponent<RoomZone>();
            farRoom.roomName = "Cellar";
            activeGraph.RegisterRoom(foyerRoom);
            activeGraph.RegisterRoom(farRoom);
            activeGraph.AddConnection(foyerRoom, farRoom);

            spawnMgr.SpawnHaunt(ScenarioType.Maniac, foyerRoom);
            SpriteRenderer spawnedManiacSr = spawnMgr.SpawnedBoss != null ? spawnMgr.SpawnedBoss.GetComponentInChildren<SpriteRenderer>(true) : null;
            Assert(spawnMgr.SpawnedBoss != null &&
                   spawnMgr.SpawnedBoss.Type == MonsterType.Maniac &&
                   spawnedManiacSr != null &&
                   spawnedManiacSr.sprite != null &&
                   spawnedManiacSr.sprite.name.StartsWith("Char_Maniac"),
                "Week2_HauntSpawnManager_SpawnsManiacWithCharManiacSprite");
            if (spawnMgr.SpawnedBoss != null) DestroyImmediate(spawnMgr.SpawnedBoss.gameObject);
            spawnMgr.ResetForNewRun();

            spawnMgr.SpawnHaunt(ScenarioType.Ghost, foyerRoom);
            SpriteRenderer spawnedGhostSr = spawnMgr.SpawnedBoss != null ? spawnMgr.SpawnedBoss.GetComponentInChildren<SpriteRenderer>(true) : null;
            bool minionsOk = spawnMgr.SpawnedMinions.Count == 2;
            foreach (var min in spawnMgr.SpawnedMinions)
            {
                SpriteRenderer msr = min != null ? min.GetComponentInChildren<SpriteRenderer>(true) : null;
                if (msr == null || msr.sprite == null || !msr.sprite.name.StartsWith("Char_Minion"))
                {
                    minionsOk = false;
                }
            }
            Assert(spawnMgr.SpawnedBoss != null &&
                   spawnedGhostSr != null &&
                   spawnedGhostSr.sprite != null &&
                   spawnedGhostSr.sprite.name.StartsWith("Char_Ghost") &&
                   minionsOk,
                "Week2_HauntSpawnManager_SpawnsGhostAndMinionsWithSprites");
            if (spawnMgr.SpawnedBoss != null) DestroyImmediate(spawnMgr.SpawnedBoss.gameObject);
            foreach (var min in spawnMgr.SpawnedMinions)
            {
                if (min != null) DestroyImmediate(min.gameObject);
            }
            spawnMgr.ResetForNewRun();
            DestroyImmediate(foyerRoomObj);
            DestroyImmediate(farRoomObj);
            if (!createdGraph && activeGraph != null)
            {
                activeGraph.ResetAndRegisterExistingRooms();
            }
            if (spawnObj != null) DestroyImmediate(spawnObj);
            if (graphObj != null)
            {
                DestroyImmediate(graphObj);
                MansionGraph.SetInstance(prevGraph);
            }

            // 3. HUD Canvas Prefab & Live Update Check
            GameObject hudPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/HUD_Canvas.prefab");
            Assert(hudPrefab != null, "Week2_HUDCanvasPrefab_Exists");
            if (hudPrefab != null)
            {
                GameObject hudInst = Instantiate(hudPrefab);
                HUDCanvasView hud = hudInst.GetComponent<HUDCanvasView>();
                Canvas hudCanvas = hudInst.GetComponent<Canvas>();
                CanvasScaler hudScaler = hudInst.GetComponent<CanvasScaler>();

                Assert(hud != null && hudCanvas != null && hudScaler != null, "Week2_HUDCanvasPrefab_HasRequiredComponents");
                if (hud != null)
                {
                    Assert(hud.MightValueText != null && hud.SanityValueText != null && hud.SpeedValueText != null,
                        "Week2_HUDCanvas_StatTextsWired");
                    Assert(hud.GunSlotText != null && hud.ArmorSlotText != null && hud.ShoesSlotText != null &&
                           hud.GunSlotIcon != null && hud.GunSlotIcon.sprite != null && hud.GunSlotIcon.sprite.name.StartsWith("Item_Gun") &&
                           hud.ArmorSlotIcon != null && hud.ArmorSlotIcon.sprite != null && hud.ArmorSlotIcon.sprite.name.StartsWith("Item_Armor") &&
                           hud.ShoesSlotIcon != null && hud.ShoesSlotIcon.sprite != null && hud.ShoesSlotIcon.sprite.name.StartsWith("Item_Boot"),
                        "Week2_HUDCanvas_InventorySlotsAndIconsWired");
                    Assert(hud.GameOverPanel != null && !hud.GameOverPanel.activeSelf &&
                           hud.VictoryPanel != null && !hud.VictoryPanel.activeSelf,
                        "Week2_HUDCanvas_EndModalsInitiallyHidden");
                    Assert(hud.RespawnSetpointButton != null && hud.RestartButton != null && hud.PlayAgainButton != null,
                        "Week2_HUDCanvas_ButtonsWired");

                    var so = new UnityEditor.SerializedObject(hud);
                    Image mightImg = so.FindProperty("mightIcon")?.objectReferenceValue as Image;
                    Image sanityImg = so.FindProperty("sanityIcon")?.objectReferenceValue as Image;
                    Image speedImg = so.FindProperty("speedIcon")?.objectReferenceValue as Image;
                    Assert(mightImg != null && mightImg.sprite != null && mightImg.sprite.name.StartsWith("Icon_Might") &&
                           sanityImg != null && sanityImg.sprite != null && sanityImg.sprite.name.StartsWith("Icon_Sanity") &&
                           speedImg != null && speedImg.sprite != null && speedImg.sprite.name.StartsWith("Icon_Speed"),
                        "Week2_HUDCanvas_StatIconsWired");

                    // HUD layout non-overlap verification (4:3 BannerPanel vs HUDPanel & PhaseTurnText vs MightRow)
                    var bannerGo = so.FindProperty("bannerPanel")?.objectReferenceValue as GameObject;
                    var bannerRt = bannerGo != null ? bannerGo.GetComponent<RectTransform>() : null;
                    var hudPanelGo = hud.transform.Find("HUDPanel");
                    var hudPanelRt = hudPanelGo != null ? hudPanelGo.GetComponent<RectTransform>() : null;
                    var phaseTmp = so.FindProperty("phaseTurnText")?.objectReferenceValue as TMPro.TMP_Text;
                    var mightRowRt = hud.MightValueText != null && hud.MightValueText.transform.parent != null
                        ? hud.MightValueText.transform.parent.GetComponent<RectTransform>()
                        : null;
                    float bannerLeftAt4x3 = bannerRt != null ? (1662.77f * 0.5f) - (bannerRt.sizeDelta.x * 0.5f) : -1f;
                    float hudPanelRight = hudPanelRt != null ? hudPanelRt.anchoredPosition.x + hudPanelRt.sizeDelta.x : 9999f;
                    Assert(bannerRt != null && hudPanelRt != null && bannerRt.sizeDelta.x <= 640f && bannerLeftAt4x3 > hudPanelRight,
                        "Week2_HUDCanvas_BannerNoOverlapWithHUDPanelAt4x3",
                        $"bannerW={bannerRt?.sizeDelta.x}, bannerLeft4x3={bannerLeftAt4x3:F1}, hudRight={hudPanelRight:F1}");

                    float phaseBottom = phaseTmp != null
                        ? phaseTmp.rectTransform.anchoredPosition.y - phaseTmp.rectTransform.sizeDelta.y
                        : -9999f;
                    float mightTop = mightRowRt != null ? mightRowRt.anchoredPosition.y : 0f;
                    Assert(phaseTmp != null && mightRowRt != null && phaseTmp.enableAutoSizing && phaseBottom >= mightTop,
                        "Week2_HUDCanvas_PhaseTurnTextAutoSizedAndAboveMightRow",
                        $"autoSize={phaseTmp?.enableAutoSizing}, phaseBottom={phaseBottom:F1}, mightTop={mightTop:F1}");

                    // Live refresh verification
                    GameObject testPlayerObj = new GameObject("Test_HUD_Player");
                    PlayerStats pStats = testPlayerObj.AddComponent<PlayerStats>();
                    pStats.ResetStats();
                    PlayerRoomTracker pTracker = testPlayerObj.AddComponent<PlayerRoomTracker>();
                    GameObject testInvObj = new GameObject("Test_HUD_Inv");
                    InventoryManager inv = testInvObj.AddComponent<InventoryManager>();
                    inv.ResetInventory();
                    inv.AddItem(new ItemData { itemId = "gun", itemName = "Pistol", itemType = ItemType.Gun, ammo = 4, bonusDice = 2 });
                    inv.AddItem(new ItemData { itemId = "boots", itemName = "Boots", itemType = ItemType.Shoes, speedBonus = 1 });
                    pTracker.SyncSpeedBonusFromInventory(inv);

                    hud.RefreshHeader("Library", "Exploration | Test");
                    hud.RefreshStats(pStats, pTracker, inv);
                    hud.RefreshInventory(inv);

                    Assert(hud.SpeedValueText.text.Contains("4") &&
                           hud.GunSlotText.text.Contains("ĐẠN: VÔ HẠN") &&
                           hud.ShoesSlotText.text.Contains("+1 TĐ"),
                        "Week2_HUDCanvas_LiveRefreshReflectsStatsAndItems",
                        $"speed={hud.SpeedValueText.text}, gun={hud.GunSlotText.text}, shoes={hud.ShoesSlotText.text}");

                    DestroyImmediate(testPlayerObj);
                    DestroyImmediate(testInvObj);
                }
                DestroyImmediate(hudInst);
            }

            // 4. Dice Duel Modal Prefab & Face Sprite Wiring
            GameObject duelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/DiceDuel_Modal.prefab");
            Assert(duelPrefab != null, "Week2_DiceDuelModalPrefab_Exists");
            if (duelPrefab != null)
            {
                GameObject modalInst = Instantiate(duelPrefab);
                DiceDuelModalView modal = modalInst.GetComponent<DiceDuelModalView>();
                Assert(modal != null, "Week2_DiceDuelModalPrefab_HasView");
                if (modal != null)
                {
                    Assert(modal.DiceFace0 != null && modal.DiceFace0.name.StartsWith("Dice_Face_0") &&
                           modal.DiceFace1 != null && modal.DiceFace1.name.StartsWith("Dice_Face_1") &&
                           modal.DiceFace2 != null && modal.DiceFace2.name.StartsWith("Dice_Face_2"),
                        "Week2_DiceDuelModal_FaceSpritesWired");
                    Assert(!modal.IsShowing, "Week2_DiceDuelModal_StartsHidden");
                    Assert(modal.PlayerDiceSlots != null && modal.PlayerDiceSlots.Length >= 6 &&
                           modal.MonsterDiceSlots != null && modal.MonsterDiceSlots.Length >= 6,
                        "Week2_DiceDuelModal_Has6PlusDiceSlotsPerSide");

                    DuelResult mockDuel = new DuelResult
                    {
                        isPlayerWinner = true,
                        playerRoll = 3,
                        monsterRoll = 1,
                        playerRolls = new[] { 0, 1, 2 },
                        monsterRolls = new[] { 1 },
                        delta = 2,
                        damage = 2,
                        message = "Victory!"
                    };
                    modal.ShowDuel(mockDuel);

                    Assert(modal.IsShowing &&
                           modal.PlayerDiceSlots[0].gameObject.activeSelf && modal.PlayerDiceSlots[0].sprite == modal.DiceFace0 &&
                           modal.PlayerDiceSlots[1].gameObject.activeSelf && modal.PlayerDiceSlots[1].sprite == modal.DiceFace1 &&
                           modal.PlayerDiceSlots[2].gameObject.activeSelf && modal.PlayerDiceSlots[2].sprite == modal.DiceFace2 &&
                           !modal.PlayerDiceSlots[3].gameObject.activeSelf &&
                           modal.MonsterDiceSlots[0].gameObject.activeSelf && modal.MonsterDiceSlots[0].sprite == modal.DiceFace1,
                        "Week2_DiceDuelModal_ShowDuelDisplaysExactFaceSpritesAndHidesUnused");

                    modal.Hide();
                    Assert(!modal.IsShowing, "Week2_DiceDuelModal_HideClosesModal");

                    // End-to-end DiceCombatSystem -> UIManager -> DiceDuelModalView check
                    GameManager prevGm = GameManager.Instance;
                    GameObject gmObj = prevGm == null ? new GameObject("Test_W2_GM") : null;
                    GameManager gm = prevGm == null ? gmObj.AddComponent<GameManager>() : prevGm;
                    GamePhase prevPhase = gm.CurrentPhase;
                    if (gmObj != null) gmObj.SendMessage("Awake", SendMessageOptions.DontRequireReceiver);

                    DiceCombatSystem prevCombat = DiceCombatSystem.Instance;
                    bool createdCombat = prevCombat == null;
                    bool createdUi = UIManager.Instance == null;
                    GameObject combatObj = createdCombat ? new GameObject("Test_W2_Combat") : null;
                    DiceCombatSystem combat = createdCombat ? combatObj.AddComponent<DiceCombatSystem>() : prevCombat;
                    if (createdCombat) DiceCombatSystem.SetInstance(combat);
                    GameObject uiObj = createdUi ? new GameObject("Test_W2_UI") : null;
                    UIManager uiMgr = createdUi ? uiObj.AddComponent<UIManager>() : UIManager.Instance;

                    var uiSo = new UnityEditor.SerializedObject(uiMgr);
                    var prevModalProp = uiSo.FindProperty("diceDuelModalView").objectReferenceValue;
                    uiSo.FindProperty("diceDuelModalView").objectReferenceValue = modal;
                    uiSo.ApplyModifiedPropertiesWithoutUndo();
                    uiMgr.ResetForNewRun();

                    GameObject pObj = new GameObject("Test_Duel_P");
                    PlayerStats ps = pObj.AddComponent<PlayerStats>();
                    ps.ResetStats();
                    PlayerRoomTracker pt = pObj.AddComponent<PlayerRoomTracker>();
                    GameObject mObj = new GameObject("Test_Duel_M");
                    MonsterStats ms = mObj.AddComponent<MonsterStats>();
                    ms.Configure(MonsterType.Ghost, 3, 2, 0, false);

                    DuelResult liveResult = combat.ExecuteDuel(ps, ms, pt, null);
                    bool rollsInBounds = liveResult.playerRolls != null && liveResult.playerRolls.Length >= 3 &&
                                         liveResult.monsterRolls != null && liveResult.monsterRolls.Length >= 3;
                    if (rollsInBounds)
                    {
                        foreach (int f in liveResult.playerRolls) if (f < 0 || f > 2) rollsInBounds = false;
                        foreach (int f in liveResult.monsterRolls) if (f < 0 || f > 2) rollsInBounds = false;
                    }
                    Assert(rollsInBounds && modal.IsShowing, "Week2_DiceCombat_TriggersDiceDuelModalWithRolls");

                    gm.SetGamePhase(GamePhase.GameOver);
                    gm.SetGamePhase(GamePhase.Haunt);
                    Assert(!modal.IsShowing, "Week2_UIManager_HidesDiceDuelModalOnRespawnToHaunt");

                    uiSo.FindProperty("diceDuelModalView").objectReferenceValue = prevModalProp;
                    uiSo.ApplyModifiedPropertiesWithoutUndo();
                    DestroyImmediate(pObj);
                    DestroyImmediate(mObj);
                    if (uiObj != null) DestroyImmediate(uiObj);
                    if (combatObj != null)
                    {
                        DestroyImmediate(combatObj);
                        DiceCombatSystem.SetInstance(prevCombat);
                    }
                    if (gmObj != null) DestroyImmediate(gmObj);
                    else gm.SetGamePhase(prevPhase);
                }
                DestroyImmediate(modalInst);
            }

            // 5. Game.unity Scene Week 2 Wiring Check (EditMode / batchmode)
            if (!Application.isPlaying)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
                try
                {
                    HUDCanvasView sceneHud = null;
                    DiceDuelModalView sceneModal = null;
                    RoomPlacementManager sceneRpm = null;
                    HauntSpawnManager sceneHsm = null;
                    UIManager sceneUiMgr = null;
                    SpriteRenderer scenePlayerSr = null;

                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        if (sceneHud == null) sceneHud = root.GetComponentInChildren<HUDCanvasView>(true);
                        if (sceneModal == null) sceneModal = root.GetComponentInChildren<DiceDuelModalView>(true);
                        if (sceneRpm == null) sceneRpm = root.GetComponentInChildren<RoomPlacementManager>(true);
                        if (sceneHsm == null) sceneHsm = root.GetComponentInChildren<HauntSpawnManager>(true);
                        if (sceneUiMgr == null) sceneUiMgr = root.GetComponentInChildren<UIManager>(true);
                        if (scenePlayerSr == null && root.GetComponentInChildren<PlayerRoomTracker>(true) != null)
                            scenePlayerSr = root.GetComponentInChildren<SpriteRenderer>(true);
                    }

                    Assert(sceneHud != null && sceneModal != null, "Week2_GameScene_HasHUDCanvasAndDiceDuelModal");
                    Assert(scenePlayerSr != null && scenePlayerSr.sprite != null && scenePlayerSr.sprite.name.StartsWith("Detective_Front"),
                        "Week2_GameScene_PlayerHasDetectiveSprite");

                    if (sceneRpm != null)
                    {
                        var rpmSo = new UnityEditor.SerializedObject(sceneRpm);
                        var trapPrefab = rpmSo.FindProperty("wineCellarTrapPrefab")?.objectReferenceValue as WineCellarTrap;
                        var chanSprite = rpmSo.FindProperty("wineCellarChandelierSprite")?.objectReferenceValue as Sprite;
                        var wallSprite = rpmSo.FindProperty("deadEndWallSprite")?.objectReferenceValue as Sprite;
                        Assert(trapPrefab != null && trapPrefab.gameObject.name == "Trap_Chandelier" &&
                               chanSprite != null && wallSprite != null,
                            "Week2_GameScene_RoomPlacementManager_TrapAndSpritesWired");

                        if (trapPrefab != null)
                        {
                            var trapSr = trapPrefab.GetComponentInChildren<SpriteRenderer>(true);
                            var trapPsr = trapPrefab.GetComponentInChildren<ParticleSystemRenderer>(true);
                            var trapLight = trapPrefab.GetComponentInChildren<Light2D>(true);
                            var lightSo = trapLight != null ? new UnityEditor.SerializedObject(trapLight) : null;
                            var applyLayersProp = lightSo?.FindProperty("m_ApplyToSortingLayers");

                            Assert(trapSr != null && trapSr.sortingLayerName == "Foreground" &&
                                   trapPsr != null && trapPsr.sortingLayerName == "Foreground",
                                "Week2_TrapChandelierPrefab_RendersOnForegroundLayer",
                                $"srLayer={trapSr?.sortingLayerName}, psrLayer={trapPsr?.sortingLayerName}");
                            Assert(applyLayersProp != null && applyLayersProp.arraySize == SortingLayer.layers.Length,
                                "Week2_TrapChandelierPrefab_CandleLightTargetsAllSortingLayers",
                                $"lightLayers={applyLayersProp?.arraySize}, projectLayers={SortingLayer.layers.Length}");
                        }

                        // Verify WineCellarTrap runtime fallback visuals also render on Foreground
                        GameObject rtRoomObj = new GameObject("Test_W2_RuntimeTrapRoom");
                        RoomZone rtZone = rtRoomObj.AddComponent<RoomZone>();
                        GameObject rtTrapObj = new GameObject("Test_W2_RuntimeTrap");
                        WineCellarTrap rtTrap = rtTrapObj.AddComponent<WineCellarTrap>();
                        rtTrap.Configure(rtZone, chanSprite);
                        var glowMethod = typeof(WineCellarTrap).GetMethod("CreateDefaultCandleGlow",
                            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        var dustMethod = typeof(WineCellarTrap).GetMethod("CreateDefaultDustParticles",
                            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        SpriteRenderer rtGlow = rtTrap.CandleGlowRenderer != null
                            ? rtTrap.CandleGlowRenderer
                            : glowMethod?.Invoke(rtTrap, null) as SpriteRenderer;
                        ParticleSystem rtDustPs = rtTrap.DustParticles != null
                            ? rtTrap.DustParticles
                            : dustMethod?.Invoke(rtTrap, null) as ParticleSystem;
                        var rtDustPsr = rtDustPs != null ? rtDustPs.GetComponent<ParticleSystemRenderer>() : null;
                        Assert(rtTrap.ChandelierRenderer != null && rtTrap.ChandelierRenderer.sortingLayerName == "Foreground" &&
                               rtGlow != null && rtGlow.sortingLayerName == "Foreground" &&
                               rtDustPsr != null && rtDustPsr.sortingLayerName == "Foreground",
                            "Week2_WineCellarTrap_RuntimeFallbackVisualsOnForegroundLayer",
                            $"chan={rtTrap.ChandelierRenderer?.sortingLayerName}, glow={rtGlow?.sortingLayerName}, dust={rtDustPsr?.sortingLayerName}");
                        DestroyImmediate(rtTrapObj);
                        DestroyImmediate(rtRoomObj);

                        // Verify Game.unity roomDeck keeps Ritual Chamber neutral (None) and Wine Cellar as Maniac
                        var deckProp = rpmSo.FindProperty("roomDeck");
                        bool wineIsManiac = false;
                        bool ritualIsNeutral = false;
                        if (deckProp != null)
                        {
                            for (int i = 0; i < deckProp.arraySize; i++)
                            {
                                var el = deckProp.GetArrayElementAtIndex(i);
                                string rName = el.FindPropertyRelative("roomName")?.stringValue;
                                int affinity = el.FindPropertyRelative("scenarioAffinity") != null
                                    ? el.FindPropertyRelative("scenarioAffinity").intValue
                                    : -1;
                                if (rName == "Wine Cellar" && affinity == (int)ScenarioType.Maniac) wineIsManiac = true;
                                if ((rName == "Ritual Chamber" || rName == "Mirror Room") && affinity == (int)ScenarioType.None) ritualIsNeutral = true;
                            }
                        }
                        Assert(wineIsManiac && ritualIsNeutral,
                            "Week2_GameScene_RoomDeckScenarioAffinitiesBalanced",
                            $"wineIsManiac={wineIsManiac}, ritualIsNeutral={ritualIsNeutral}");

                        // Verify that all 10 deck rooms in Game.unity roomDeck are assigned non-null bespoke prefabs (no Room_T/Corner/Straight placeholders)
                        bool allDeckPrefabsAssigned = true;
                        bool hasWeek2Armory = false;
                        bool hasWeek2Laboratory = false;
                        bool hasWeek2Crypt = false;
                        bool hasWeek2Attic = false;
                        bool hasWeek2Conservatory = false;
                        bool hasWeek2MirrorRoom = false;
                        bool hasStudyRoom = false;

                        if (deckProp != null && deckProp.arraySize == 10)
                        {
                            for (int i = 0; i < deckProp.arraySize; i++)
                            {
                                var el = deckProp.GetArrayElementAtIndex(i);
                                var prefabObj = el.FindPropertyRelative("prefab")?.objectReferenceValue as RoomPiece;
                                if (prefabObj == null) { allDeckPrefabsAssigned = false; break; }
                                string pName = prefabObj.gameObject.name;
                                if (pName == "Room_T" || pName == "Room_Corner" || pName == "Room_Straight")
                                {
                                    allDeckPrefabsAssigned = false;
                                }
                                if (pName == "Room_Armory") hasWeek2Armory = true;
                                if (pName == "Room_Laboratory") hasWeek2Laboratory = true;
                                if (pName == "Room_Crypt") hasWeek2Crypt = true;
                                if (pName == "Room_Attic") hasWeek2Attic = true;
                                if (pName == "Room_Conservatory") hasWeek2Conservatory = true;
                                if (pName == "Room_MirrorRoom") hasWeek2MirrorRoom = true;
                                if (pName == "Room_Study") hasStudyRoom = true;
                            }
                        }
                        else
                        {
                            allDeckPrefabsAssigned = false;
                        }

                        Assert(allDeckPrefabsAssigned && hasWeek2Armory && hasWeek2Laboratory && hasWeek2Crypt &&
                               hasWeek2Attic && hasWeek2Conservatory && hasWeek2MirrorRoom && hasStudyRoom,
                            "Week2_GameScene_RoomDeck_AllMemberC_6RoomsWiredWithoutGenericPlaceholders",
                            $"allAssigned={allDeckPrefabsAssigned}, armory={hasWeek2Armory}, lab={hasWeek2Laboratory}, crypt={hasWeek2Crypt}, attic={hasWeek2Attic}, cons={hasWeek2Conservatory}, mirror={hasWeek2MirrorRoom}, study={hasStudyRoom}");
                    }
                    else
                    {
                        Assert(false, "Week2_GameScene_RoomPlacementManager_Present");
                    }

                    Assert(sceneHsm != null && sceneUiMgr != null, "Week2_GameScene_SystemManagersPresent");
                    if (sceneHsm != null)
                    {
                        var hsmSo = new UnityEditor.SerializedObject(sceneHsm);
                        Assert(hsmSo.FindProperty("ghostPrefab")?.objectReferenceValue != null &&
                               hsmSo.FindProperty("minionPrefab")?.objectReferenceValue != null &&
                               hsmSo.FindProperty("maniacPrefab")?.objectReferenceValue != null,
                            "Week2_GameScene_HauntSpawnManager_All3EnemyPrefabsWired");
                    }
                    if (sceneUiMgr != null)
                    {
                        var uimSo = new UnityEditor.SerializedObject(sceneUiMgr);
                        Assert(uimSo.FindProperty("hudView")?.objectReferenceValue != null &&
                               uimSo.FindProperty("diceDuelModalView")?.objectReferenceValue != null &&
                               uimSo.FindProperty("hudPrefab")?.objectReferenceValue != null &&
                               uimSo.FindProperty("diceDuelModalPrefab")?.objectReferenceValue != null,
                            "Week2_GameScene_UIManager_HUDAndDuelModalWired");
                    }
                }
                finally
                {
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private bool RoomHasFloorTile(GameObject roomPrefab, TileBase targetTile)
        {
            if (roomPrefab == null || targetTile == null) return false;
            foreach (var tm in roomPrefab.GetComponentsInChildren<Tilemap>(true))
            {
                if (tm.name != "Tilemap_Floor") continue;
                BoundsInt b = tm.cellBounds;
                for (int y = b.yMin; y < b.yMax; y++)
                {
                    for (int x = b.xMin; x < b.xMax; x++)
                    {
                        if (tm.GetTile(new Vector3Int(x, y, 0)) == targetTile)
                            return true;
                    }
                }
            }
            return false;
        }

        private void CheckEnemyPrefab(string path, MonsterType expectedType, int expectedMight, int expectedSpeed, bool expectedImmune, string expectedSpritePrefix, bool isMinion)
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            string label = System.IO.Path.GetFileNameWithoutExtension(path);
            Assert(prefab != null, $"EnemyPrefab_{label}_Exists");
            if (prefab == null) return;

            MonsterStats stats = prefab.GetComponent<MonsterStats>();
            SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>(true);
            Collider2D col = prefab.GetComponent<Collider2D>();

            Assert(stats != null && stats.Type == expectedType && stats.Might == expectedMight &&
                   stats.Speed == expectedSpeed && stats.ImmuneToGun == expectedImmune,
                $"EnemyPrefab_{label}_MonsterStatsConfigured");
            Assert(isMinion ? prefab.GetComponent<MinionController>() != null : prefab.GetComponent<MonsterController>() != null,
                $"EnemyPrefab_{label}_ControllerAttached");
            Assert(sr != null && sr.sprite != null && sr.sprite.name.StartsWith(expectedSpritePrefix) &&
                   sr.sortingLayerName == "Entities",
                $"EnemyPrefab_{label}_SpriteAndSortingLayer",
                $"sprite={sr?.sprite?.name}, layer={sr?.sortingLayerName}");
            Assert(col != null && col.isTrigger, $"EnemyPrefab_{label}_TriggerCollider");
        }

        private void Test_Week1_Integration_BuildSettings_Items_And_DeckLeak()
        {
            // 1. EditorBuildSettings must include MainMenu.unity at index 0 and Game.unity enabled at index 1
            var scenes = UnityEditor.EditorBuildSettings.scenes;
            Assert(scenes != null && scenes.Length >= 2 &&
                   scenes[0].enabled && scenes[0].path == "Assets/_Game/Scenes/MainMenu.unity" &&
                   scenes[1].enabled && scenes[1].path == "Assets/_Game/Scenes/Game.unity",
                "BuildSettings_GameScene_EnabledAtIndex0",
                $"count={scenes?.Length}, first={(scenes != null && scenes.Length > 0 ? scenes[0].path : "none")}, second={(scenes != null && scenes.Length > 1 ? scenes[1].path : "none")}");

            // 2. Cleanups on Room_WineCellar, Room_Library, and Prop_Bookshelf.asset
            GameObject winePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
            Assert(winePrefab != null && winePrefab.GetComponentInChildren<WindZone>(true) == null,
                "RoomWineCellar_NoStrayWindZone");

            GameObject libPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Library.prefab");
            LibraryClue libClue = libPrefab != null ? libPrefab.GetComponentInChildren<LibraryClue>(true) : null;
            var libSo = libClue != null ? new UnityEditor.SerializedObject(libClue) : null;
            Assert(libSo != null && libSo.FindProperty("libraryRoom")?.objectReferenceValue != null,
                "RoomLibrary_LibraryClue_WiredToRoomZone");

            TileBase bookshelfTile = UnityEditor.AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Game/Art/Tiles/Prop_Bookshelf.asset");
            Assert(bookshelfTile != null, "ArtTiles_PropBookshelfAsset_InTilesFolder");

            // 3. RoomPlacementManager Item spawning (Props sorting layer, Pistol +2, Armor, Shoes +1) & Deck Leak Fix
            GameObject rpmObj = new GameObject("Test_W1_RPM_Integration");
            RoomPlacementManager rpm = rpmObj.AddComponent<RoomPlacementManager>();
            rpm.ForceInitializeDeck();

            GameObject itemRoomObj = new GameObject("Test_ItemRoom");
            RoomPiece itemPiece = itemRoomObj.AddComponent<RoomPiece>();
            GameObject itemZoneObj = new GameObject("RoomZone");
            itemZoneObj.transform.SetParent(itemRoomObj.transform, false);
            itemZoneObj.AddComponent<RoomZone>();

            var armoryDef = new RoomDefinition { roomName = "Armory", roomType = RoomType.Item, isGunRoom = true };
            rpm.SetupRoomInteractions(itemPiece, armoryDef);
            var gunPickup = itemPiece.GetComponentInChildren<ItemPickup>(true);
            var gunSr = gunPickup != null ? gunPickup.GetComponent<SpriteRenderer>() : null;
            Assert(gunPickup != null && gunPickup.Item.itemType == ItemType.Gun && gunPickup.Item.bonusDice == 2 &&
                   gunSr != null && gunSr.sortingLayerName == "Props",
                "RPM_Armory_SpawnsVisiblePistolOnPropsLayer");
            if (gunPickup != null) DestroyImmediate(gunPickup.gameObject);

            var vaultDef = new RoomDefinition { roomName = "Vault", roomType = RoomType.Item };
            rpm.SetupRoomInteractions(itemPiece, vaultDef);
            var armorPickup = itemPiece.GetComponentInChildren<ItemPickup>(true);
            var armorSr = armorPickup != null ? armorPickup.GetComponent<SpriteRenderer>() : null;
            Assert(armorPickup != null && armorPickup.Item.itemType == ItemType.Armor &&
                   armorSr != null && armorSr.sortingLayerName == "Props",
                "RPM_Vault_SpawnsVisibleArmorOnPropsLayer");
            if (armorPickup != null) DestroyImmediate(armorPickup.gameObject);

            var labDef = new RoomDefinition { roomName = "Laboratory", roomType = RoomType.Item };
            rpm.SetupRoomInteractions(itemPiece, labDef);
            var shoesPickup = itemPiece.GetComponentInChildren<ItemPickup>(true);
            var shoesSr = shoesPickup != null ? shoesPickup.GetComponent<SpriteRenderer>() : null;
            Assert(shoesPickup != null && shoesPickup.Item.itemType == ItemType.Shoes && shoesPickup.Item.speedBonus == 1 &&
                   shoesSr != null && shoesSr.sortingLayerName == "Props",
                "RPM_Laboratory_SpawnsVisibleShoesOnPropsLayer");
            if (shoesPickup != null) DestroyImmediate(shoesPickup.gameObject);
            DestroyImmediate(itemRoomObj);

            // 4. Deck reservation return when cancelled door is sealed as dead-end
            int initialDeckCount = rpm.RemainingRooms.Count;
            GameObject oldRoom = new GameObject("Test_Leak_OldRoom");
            GameObject newRoom = new GameObject("Test_Leak_NewRoom");
            oldRoom.transform.position = new Vector3(300f, 300f, 0f);
            newRoom.transform.position = new Vector3(303f, 300f, 0f);
            oldRoom.AddComponent<RoomPiece>();
            RoomPiece newPiece = newRoom.AddComponent<RoomPiece>();
            oldRoom.AddComponent<RoomZone>();
            newRoom.AddComponent<RoomZone>();
            oldRoom.GetComponent<BoxCollider2D>().size = new Vector2(3f, 3f);
            newRoom.GetComponent<BoxCollider2D>().size = new Vector2(3f, 3f);

            GameObject oldDoorObj = new GameObject("CancelledDoor");
            oldDoorObj.transform.SetParent(oldRoom.transform, false);
            oldDoorObj.transform.localPosition = new Vector3(1.5f, 0f, 0f);
            ExplorationDoor oldDoor = oldDoorObj.AddComponent<ExplorationDoor>();
            oldDoor.Configure(DoorDirection.East, rpm);

            RoomDefinition reserved = rpm.GetRoomForDoor(oldDoor);
            Assert(reserved != null && rpm.RemainingRooms.Count == initialDeckCount - 1,
                "RPM_ReservedDoor_PopsFromDeck");
            rpm.ResolveDeadEndDoorsBidirectional(newPiece);
            Assert(rpm.RemainingRooms.Count == initialDeckCount,
                "RPM_DeadEndSeal_ReturnsReservedCardToDeck",
                $"remaining={rpm.RemainingRooms.Count}, expected={initialDeckCount}");

            DestroyImmediate(oldRoom);
            DestroyImmediate(newRoom);
            DestroyImmediate(rpmObj);
        }

        private void Test_Week2_MemberC_6Rooms_Props_Kiting_And_UprightRotation()
        {
            // 1. Standalone UprightPropVisual test
            GameObject testUpright = new GameObject("Test_Upright");
            testUpright.transform.rotation = Quaternion.Euler(0, 0, 90f);
            UprightPropVisual visualComp = testUpright.AddComponent<UprightPropVisual>();
            visualComp.AlignUpright();
            Assert(Mathf.Abs(testUpright.transform.eulerAngles.z) < 0.001f,
                "Week2_UprightPropVisual_AlignUpright_ResetsZEuler");
            DestroyImmediate(testUpright);

            string[] roomNames = new[] { "Armory", "Attic", "Conservatory", "Crypt", "Laboratory", "MirrorRoom" };
            foreach (string rName in roomNames)
            {
                string path = $"Assets/_Game/Prefabs/Rooms/Room_{rName}.prefab";
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert(prefab != null, $"Week2_Room_{rName}_PrefabExists");
                if (prefab == null) continue;

                RoomPiece piece = prefab.GetComponent<RoomPiece>();
                RoomZone zone = prefab.GetComponentInChildren<RoomZone>(true);
                DoorMarker[] doors = prefab.GetComponentsInChildren<DoorMarker>(true);
                BoxCollider2D bounds = piece != null ? piece.PlacementBounds : null;

                Assert(piece != null && zone != null, $"Week2_Room_{rName}_HasRoomPieceAndRoomZone");
                Assert(bounds != null && Mathf.Approximately(bounds.size.x, 14f) && Mathf.Approximately(bounds.size.y, 14f),
                    $"Week2_Room_{rName}_Has14x14PlacementBounds");
                Assert(doors != null && doors.Length >= 2, $"Week2_Room_{rName}_HasAtLeast2Doors");

                // Instantiate in scene to test physics clearance and rotation in active scene space
                GameObject instance = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                Physics2D.SyncTransforms();

                Transform instProps = instance.transform.Find("Props");
                Assert(instProps != null && instProps.childCount >= 3, $"Week2_Room_{rName}_HasPropsContainerWithAtLeast3Props");

                Collider2D[] instColliders = instProps != null ? instProps.GetComponentsInChildren<Collider2D>(true) : new Collider2D[0];
                Assert(instColliders.Length >= 3, $"Week2_Room_{rName}_PropsHaveColliders");
                foreach (Collider2D col in instColliders)
                {
                    Assert(col.gameObject.layer == 8, $"Week2_Room_{rName}_Prop_{col.gameObject.name}_OnLayer8Props");
                }

                // Check UprightPropVisual attached on visual children
                UprightPropVisual[] instUprights = instProps != null ? instProps.GetComponentsInChildren<UprightPropVisual>(true) : new UprightPropVisual[0];
                Assert(instUprights.Length >= 3, $"Week2_Room_{rName}_AllPropsHaveUprightPropVisual");

                // Check Kiting door clearance >= 2.5m for every door
                DoorMarker[] instDoors = instance.GetComponentsInChildren<DoorMarker>(true);
                if (instDoors != null)
                {
                    foreach (DoorMarker door in instDoors)
                    {
                        if (!door.HasDoor) continue;
                        Vector2 doorPos = door.transform.position;
                        foreach (Collider2D col in instColliders)
                        {
                            Vector2 closest = col.ClosestPoint(doorPos);
                            float dist = Vector2.Distance(doorPos, closest);
                            Assert(dist >= 2.45f, $"Week2_Room_{rName}_DoorClearance_{door.name}_GTE_2_5m",
                                $"Distance from {door.name} to {col.name} was {dist:F2}m (expected >= 2.5m)");
                        }
                    }
                }

                // Record original prop positions before rotation
                Vector3[] originalPropPositions = new Vector3[instProps.childCount];
                for (int p = 0; p < instProps.childCount; p++)
                {
                    originalPropPositions[p] = instProps.GetChild(p).position;
                }

                RoomPiece instPiece = instance.GetComponent<RoomPiece>();
                Vector3 roomCenter = instPiece.GetVisualCenter();

                // Check room rotation keeps prop visuals upright in world space AND props stay stationary at original positions
                instPiece.Rotate90Clockwise();
                bool allUpright90 = true;
                bool allPositionsPreserved90 = true;
                for (int p = 0; p < instProps.childCount; p++)
                {
                    if (Vector3.Distance(instProps.GetChild(p).position, originalPropPositions[p]) > 0.05f)
                        allPositionsPreserved90 = false;
                }
                foreach (var u in instUprights)
                {
                    if (Mathf.Abs(u.transform.eulerAngles.z) > 0.05f)
                        allUpright90 = false;
                }
                Assert(allUpright90, $"Week2_Room_{rName}_Rotate90_PropVisualsStayUpright");
                Assert(allPositionsPreserved90, $"Week2_Room_{rName}_Rotate90_PropsPositionsPreserved");

                instPiece.Rotate90Clockwise(); // 180 total
                bool allUpright180 = true;
                bool allPositionsPreserved180 = true;
                for (int p = 0; p < instProps.childCount; p++)
                {
                    if (Vector3.Distance(instProps.GetChild(p).position, originalPropPositions[p]) > 0.05f)
                        allPositionsPreserved180 = false;
                }
                foreach (var u in instUprights)
                {
                    if (Mathf.Abs(u.transform.eulerAngles.z) > 0.05f)
                        allUpright180 = false;
                }
                Assert(allUpright180, $"Week2_Room_{rName}_Rotate180_PropVisualsStayUpright");
                Assert(allPositionsPreserved180, $"Week2_Room_{rName}_Rotate180_PropsPositionsPreserved");

                instPiece.Rotate90Clockwise(); // 270 total
                bool allUpright270 = true;
                bool allPositionsPreserved270 = true;
                for (int p = 0; p < instProps.childCount; p++)
                {
                    if (Vector3.Distance(instProps.GetChild(p).position, originalPropPositions[p]) > 0.05f)
                        allPositionsPreserved270 = false;
                }
                foreach (var u in instUprights)
                {
                    if (Mathf.Abs(u.transform.eulerAngles.z) > 0.05f)
                        allUpright270 = false;
                }
                Assert(allUpright270, $"Week2_Room_{rName}_Rotate270_PropVisualsStayUpright");
                Assert(allPositionsPreserved270, $"Week2_Room_{rName}_Rotate270_PropsPositionsPreserved");

                instPiece.Rotate90Clockwise(); // 360 total (full cycle back to 0)
                bool allUpright360 = true;
                bool allPositionsPreserved360 = true;
                for (int p = 0; p < instProps.childCount; p++)
                {
                    if (Vector3.Distance(instProps.GetChild(p).position, originalPropPositions[p]) > 0.05f)
                        allPositionsPreserved360 = false;
                }
                foreach (var u in instUprights)
                {
                    if (Mathf.Abs(u.transform.eulerAngles.z) > 0.05f)
                        allUpright360 = false;
                }
                Assert(allUpright360, $"Week2_Room_{rName}_Rotate360_PropVisualsStayUpright");
                Assert(allPositionsPreserved360, $"Week2_Room_{rName}_Rotate360_PropsPositionsPreserved");

                // Cleaned Tilemap_Props check
                Tilemap[] tms = instance.GetComponentsInChildren<Tilemap>(true);
                foreach (var tm in tms)
                {
                    if (tm != null && tm.name.Equals("Tilemap_Props", StringComparison.OrdinalIgnoreCase))
                    {
                        Assert(tm.GetUsedTilesCount() == 0, $"Week2_Room_{rName}_TilemapProps_CleanedOfDuplicateTiles");
                    }
                }

                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private void Test_RoomPiece_MemberD_DoorRotates_PropsStayStationary()
        {
            // Rigid Tile Principle: When room rotates, doors and props rotate naturally together around center
            // while UprightPropVisual keeps billboarding sprites upright (Euler Z = 0) and SetPreview fades props.

            GameObject roomObj = new GameObject("Test_RoomPiece_MemberD");
            roomObj.transform.position = new Vector3(50f, 50f, 0f);
            RoomPiece piece = roomObj.AddComponent<RoomPiece>();

            // PlacementBounds 14x14
            BoxCollider2D bounds = roomObj.AddComponent<BoxCollider2D>();
            bounds.size = new Vector2(14f, 14f);
            bounds.offset = Vector2.zero;
            FieldInfo boundsField = typeof(RoomPiece).GetField("placementBounds", BindingFlags.NonPublic | BindingFlags.Instance);
            if (boundsField != null) boundsField.SetValue(piece, bounds);

            // West Door: initially at West (-7, 0) relative to room center
            GameObject doorMarkersObj = new GameObject("DoorMarkers");
            doorMarkersObj.transform.SetParent(roomObj.transform, false);
            GameObject westDoorObj = new GameObject("Door_West");
            westDoorObj.transform.SetParent(doorMarkersObj.transform, false);
            westDoorObj.transform.localPosition = new Vector3(-7f, 0f, 0f);
            DoorMarker westDoor = westDoorObj.AddComponent<DoorMarker>();
            westDoor.Direction = DoorDirection.West;
            westDoor.HasDoor = true;

            // Props container with Table at West (-3.5, 0) relative to room center
            GameObject propsObj = new GameObject("Props");
            propsObj.transform.SetParent(roomObj.transform, false);
            GameObject tableObj = new GameObject("BanquetTable");
            tableObj.transform.SetParent(propsObj.transform, false);
            tableObj.transform.localPosition = new Vector3(-3.5f, 0f, 0f);
            tableObj.layer = 8;
            GameObject tableVisual = new GameObject("TableVisual");
            tableVisual.transform.SetParent(tableObj.transform, false);
            SpriteRenderer tableSr = tableVisual.AddComponent<SpriteRenderer>();
            tableVisual.AddComponent<UprightPropVisual>();

            Vector3 initialRoomCenter = piece.GetVisualCenter();
            Vector3 initialTableWorldPos = initialRoomCenter + new Vector3(-3.5f, 0f, 0f);

            // Initial checks: Door is at West, Table is at West
            Assert(piece.GetDoorFacing(DoorDirection.West) == westDoor, "MemberD_Initial_DoorFacingWest");
            Assert(Vector3.Distance(tableObj.transform.position, initialTableWorldPos) < 0.01f, "MemberD_Initial_TableAtWest");

            // Rotate 90° clockwise (R key)
            piece.Rotate90Clockwise();

            // After rotation: West door has rotated to North!
            DoorMarker northDoor = piece.GetDoorFacing(DoorDirection.North);
            Assert(northDoor == westDoor, "MemberD_Rotate90_WestDoorRotatedToNorth");

            // Props stay stationary in world space!
            Assert(Vector3.Distance(tableObj.transform.position, initialTableWorldPos) < 0.05f,
                "MemberD_Rotate90_TableStaysAtWest",
                $"Table position was {tableObj.transform.position}, expected {initialTableWorldPos}");

            // And Table visual stays upright (billboarding)
            Assert(Mathf.Abs(tableVisual.transform.eulerAngles.z) < 0.01f, "MemberD_Rotate90_TableVisualUpright");

            // Preview transparency test: GameObject props fade identically to Tilemaps
            piece.SetPreview(true);
            Assert(Mathf.Approximately(tableSr.color.a, 0.45f), "MemberD_PreviewTrue_PropSpriteFadesTo45Percent");
            piece.SetPreview(false);
            Assert(Mathf.Approximately(tableSr.color.a, 1f), "MemberD_PreviewFalse_PropSpriteRestoresAlpha");

            // Full 360 test: Rotate 3 more times to complete 360 circle
            piece.Rotate90Clockwise(); // 180°: door at East, table still at West
            Assert(piece.GetDoorFacing(DoorDirection.East) == westDoor &&
                   Vector3.Distance(tableObj.transform.position, initialTableWorldPos) < 0.05f,
                "MemberD_Rotate180_DoorAtEast_TableStaysAtWest");

            piece.Rotate90Clockwise(); // 270°: door at South, table still at West
            Assert(piece.GetDoorFacing(DoorDirection.South) == westDoor &&
                   Vector3.Distance(tableObj.transform.position, initialTableWorldPos) < 0.05f,
                "MemberD_Rotate270_DoorAtSouth_TableStaysAtWest");

            piece.Rotate90Clockwise(); // 360° / 0°: door back at West, table still at West
            Assert(piece.GetDoorFacing(DoorDirection.West) == westDoor &&
                   Vector3.Distance(tableObj.transform.position, initialTableWorldPos) < 0.05f,
                "MemberD_Rotate360_DoorAtWest_TableBackAtWest");

            DestroyImmediate(roomObj);
        }

        private void Test_RoomPiece_CounterRotateProps_EdgeCases()
        {
            GameObject roomObj = new GameObject("Test_RoomPiece_EdgeCases");
            roomObj.transform.position = new Vector3(100f, 100f, 0f);
            RoomPiece piece = roomObj.AddComponent<RoomPiece>();

            BoxCollider2D bounds = roomObj.AddComponent<BoxCollider2D>();
            bounds.size = new Vector2(14f, 14f);
            bounds.offset = Vector2.zero;
            FieldInfo boundsField = typeof(RoomPiece).GetField("placementBounds", BindingFlags.NonPublic | BindingFlags.Instance);
            if (boundsField != null) boundsField.SetValue(piece, bounds);

            // Standalone West Door directly under room root (no DoorMarkers parent)
            GameObject rootDoorObj = new GameObject("Door_West_Standalone");
            rootDoorObj.transform.SetParent(roomObj.transform, false);
            rootDoorObj.transform.localPosition = new Vector3(-7f, 0f, 0f);
            DoorMarker rootDoor = rootDoorObj.AddComponent<DoorMarker>();
            rootDoor.Direction = DoorDirection.West;
            rootDoor.HasDoor = true;

            // Lowercase "props" container with Table
            GameObject propsObj = new GameObject("props");
            propsObj.transform.SetParent(roomObj.transform, false);
            GameObject tableObj = new GameObject("Table_In_props");
            tableObj.transform.SetParent(propsObj.transform, false);
            tableObj.transform.localPosition = new Vector3(-3.5f, 0f, 0f);
            SpriteRenderer tableSr = tableObj.AddComponent<SpriteRenderer>();

            // Standalone prop directly under room root on layer 8 without UprightPropVisual
            GameObject standaloneProp = new GameObject("StandaloneBarrel");
            standaloneProp.transform.SetParent(roomObj.transform, false);
            standaloneProp.transform.localPosition = new Vector3(2f, 2f, 0f);
            standaloneProp.layer = 8; // Layer 8 = Props
            standaloneProp.AddComponent<BoxCollider2D>();
            SpriteRenderer barrelSr = standaloneProp.AddComponent<SpriteRenderer>();

            Vector3 initialCenter = piece.GetVisualCenter();
            Vector3 expectedTablePos = initialCenter + new Vector3(-3.5f, 0f, 0f);
            Vector3 expectedBarrelPos = initialCenter + new Vector3(2f, 2f, 0f);
            Vector3 expectedDoorPosBefore = initialCenter + new Vector3(-7f, 0f, 0f);
            Vector3 expectedDoorPosAfter90 = initialCenter + new Vector3(0f, 7f, 0f);

            Assert(Vector3.Distance(rootDoorObj.transform.position, expectedDoorPosBefore) < 0.01f, "EdgeCase_Initial_DoorAtWest");
            Assert(Vector3.Distance(tableObj.transform.position, expectedTablePos) < 0.01f, "EdgeCase_Initial_TableAtWest");
            Assert(Vector3.Distance(standaloneProp.transform.position, expectedBarrelPos) < 0.01f, "EdgeCase_Initial_BarrelAtPos");

            // Rotate 90° clockwise
            piece.Rotate90Clockwise();

            // 1. Root door MUST rotate to North (0, 7) relative to center
            Assert(Vector3.Distance(rootDoorObj.transform.position, expectedDoorPosAfter90) < 0.05f,
                "EdgeCase_Rotate90_StandaloneDoorRotatesToNorth");
            Assert(piece.GetDoorFacing(DoorDirection.North) == rootDoor, "EdgeCase_Rotate90_FacingNorth");

            // 2. Table in lowercase "props" stays stationary at (-3.5, 0)
            Assert(Vector3.Distance(tableObj.transform.position, expectedTablePos) < 0.05f,
                "EdgeCase_Rotate90_LowercasePropsContainerStationary",
                $"Table was at {tableObj.transform.position}, expected {expectedTablePos}");

            // 3. Standalone prop on layer 8 stays stationary at (2, 2)
            Assert(Vector3.Distance(standaloneProp.transform.position, expectedBarrelPos) < 0.05f,
                "EdgeCase_Rotate90_StandaloneLayer8PropStationary",
                $"Barrel was at {standaloneProp.transform.position}, expected {expectedBarrelPos}");

            // 4. SetPreview fades both props and standalone props
            piece.SetPreview(true);
            Assert(Mathf.Approximately(tableSr.color.a, 0.45f) && Mathf.Approximately(barrelSr.color.a, 0.45f),
                "EdgeCase_SetPreviewTrue_FadesAllPropSpriteRenderers");
            piece.SetPreview(false);
            Assert(Mathf.Approximately(tableSr.color.a, 1f) && Mathf.Approximately(barrelSr.color.a, 1f),
                "EdgeCase_SetPreviewFalse_RestoresPropSpriteRenderers");

            DestroyImmediate(roomObj);
        }

        private void Test_Week3_MemberD_GhostMinion_Lighting_SoulPower_And_GothicFont()
        {
#if UNITY_EDITOR
            // 1. Ghost & Minion Sprites
            var ghostTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Characters/Char_Ghost.png");
            Assert(ghostTex != null && ghostTex.width == 32 && ghostTex.height == 48,
                "Week3_Ghost_Sprite_Exists_32x48",
                $"Ghost texture is {ghostTex?.width}x{ghostTex?.height}");

            var minionTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Characters/Char_Minion.png");
            Assert(minionTex != null && minionTex.width == 24 && minionTex.height == 24,
                "Week3_Minion_Sprite_Exists_24x24",
                $"Minion texture is {minionTex?.width}x{minionTex?.height}");

            var ghostPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Ghost.prefab");
            Assert(ghostPrefab != null && ghostPrefab.GetComponent<SpriteRenderer>() != null &&
                   ghostPrefab.GetComponent<SpriteRenderer>().sprite != null &&
                   ghostPrefab.GetComponent<SpriteRenderer>().sprite.name.Contains("Ghost"),
                "Week3_GhostPrefab_Uses_GhostSprite");

            var minionPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Minion.prefab");
            Assert(minionPrefab != null && minionPrefab.GetComponent<SpriteRenderer>() != null &&
                   minionPrefab.GetComponent<SpriteRenderer>().sprite != null &&
                   minionPrefab.GetComponent<SpriteRenderer>().sprite.name.Contains("Minion"),
                "Week3_MinionPrefab_Uses_MinionSprite");

            // 2. Soul Power Skulls (Unlit and Lit)
            var skullUnlit = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Icon_SoulSkull_Unlit.png");
            var skullLit = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Icon_SoulSkull_Lit.png");
            Assert(skullUnlit != null && skullLit != null, "Week3_SoulPower_Skulls_Art_Delivered");

            // 3. HUD Soul Power skulls integration & edge cases
            var hudPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/HUD_Canvas.prefab");
            Assert(hudPrefab != null, "Week3_HUD_Canvas_Prefab_Loaded");
            if (hudPrefab != null)
            {
                GameObject hudInst = Instantiate(hudPrefab);
                HUDCanvasView view = hudInst.GetComponent<HUDCanvasView>();
                Assert(view != null, "Week3_HUDCanvasView_Component_Exists");
                if (view != null)
                {
                    view.EnsureSoulPowerUI();

                    // Edge Case A: Soul Power 2 (Standard Haunt start: 2 skulls lit, 3 unlit)
                    view.RefreshGhostSoulPower(2, 5);
                    Assert(view.GhostSoulPowerPanel != null && view.GhostSoulPowerPanel.activeSelf, "Week3_SoulPower_Panel_Active_WhenRefreshed");
                    Image[] pips = view.SoulPowerSkullImages;
                    Assert(pips != null && pips.Length == 5, "Week3_SoulPower_Has_5_Skull_Pips");
                    if (pips != null && pips.Length >= 5)
                    {
                        Assert(pips[0].color.a > 0.8f && pips[1].color.a > 0.8f, "Week3_SoulPower_First_2_Skulls_Lit");
                        Assert(pips[2].color.a < 0.6f && pips[3].color.a < 0.6f && pips[4].color.a < 0.6f, "Week3_SoulPower_Remaining_3_Skulls_Unlit");
                    }

                    // Edge Case B: Boundary at 0 (All unlit)
                    view.RefreshGhostSoulPower(0, 5);
                    if (pips != null && pips.Length >= 5)
                    {
                        Assert(pips[0].color.a < 0.6f && pips[4].color.a < 0.6f, "Week3_SoulPower_Boundary_Zero_AllUnlit");
                    }

                    // Edge Case B2: Robustness against negative soul power input
                    view.RefreshGhostSoulPower(-2, 5);
                    if (pips != null && pips.Length >= 5)
                    {
                        Assert(pips[0].color.a < 0.6f, "Week3_SoulPower_Negative_TreatedAsZero_PipsUnlit");
                        Assert(view.GhostSoulPowerValueText != null && view.GhostSoulPowerValueText.text.Contains("0/5"), "Week3_SoulPower_Negative_ClampedToZero");
                    }

                    // Edge Case C: Boundary at 5 (Max lethal threshold: all lit)
                    view.RefreshGhostSoulPower(5, 5);
                    if (pips != null && pips.Length >= 5)
                    {
                        Assert(pips[0].color.a > 0.8f && pips[4].color.a > 0.8f, "Week3_SoulPower_Boundary_Max5_AllLit");
                    }

                    // Edge Case C2: Overflow soul power input
                    view.RefreshGhostSoulPower(10, 5);
                    if (pips != null && pips.Length >= 5)
                    {
                        Assert(pips[4].color.a > 0.8f, "Week3_SoulPower_Overflow_ClampedToMax5");
                        Assert(view.GhostSoulPowerValueText != null && view.GhostSoulPowerValueText.text.Contains("5/5"), "Week3_SoulPower_Overflow_TextClampedTo5");
                    }

                    // Edge Case D: Hidden during exploration
                    view.SetGhostSoulPowerVisible(false);
                    Assert(!view.GhostSoulPowerPanel.activeSelf, "Week3_SoulPower_Panel_Hidden_WhenDisabled");

                    // Edge Case E: Ghost Boss active with 0 Soul Power displays 0/5
                    GameObject ghostBossObj = new GameObject("TestGhostBoss");
                    MonsterStats ghostStats = ghostBossObj.AddComponent<MonsterStats>();
                    ghostStats.Configure(MonsterType.Ghost, 3, 2, 0, true, 6);

                    GameObject uiMgrObj = new GameObject("TestUIManager");
                    UIManager uiMgr = uiMgrObj.AddComponent<UIManager>();
                    typeof(UIManager).GetField("hudView", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(uiMgr, view);

                    uiMgr.UpdateStatsUI();
                    Assert(view.GhostSoulPowerPanel.activeSelf, "Week3_SoulPower_Visible_WhenGhostSpawned_EvenAtZero");
                    Assert(view.GhostSoulPowerValueText != null && view.GhostSoulPowerValueText.text.Contains("0/5"), "Week3_SoulPower_Text_Shows_0_Of_5");

                    // Event reactivity: Minion delivers soul power -> Ghost fires OnSoulPowerChanged -> HUD updates automatically
                    ghostStats.AddSoulPower(1);
                    Assert(view.GhostSoulPowerValueText != null && view.GhostSoulPowerValueText.text.Contains("1/5"), "Week3_SoulPower_Event_Updates_HUD_To_1");
                    Assert(pips != null && pips[0].color.a > 0.8f && pips[1].color.a < 0.6f, "Week3_SoulPower_FirstPip_Lit_After_AddSoulPower");

                    DestroyImmediate(uiMgrObj);
                    DestroyImmediate(ghostBossObj);
                }
                DestroyImmediate(hudInst);
            }

            // 4. URP 2D Lighting (Gothic Balanced: Global 0.30, Player Lantern 8.0m)
            // 4.1 Global Light: 0.30 intensity, dark night blue-violet
            GameObject lightingManagerHost = new GameObject("Test_LightingHost");
            MansionLightingManager lm = lightingManagerHost.AddComponent<MansionLightingManager>();
            lm.SetupGlobalLight();
            Assert(lm.SceneGlobalLight != null, "Week3_URP2D_GlobalLight_Exists");
            if (lm.SceneGlobalLight != null)
            {
                Assert(Mathf.Abs(lm.SceneGlobalLight.intensity - 0.30f) < 0.02f,
                    "Week3_URP2D_GlobalLight_Intensity_0_30",
                    $"Global light intensity is {lm.SceneGlobalLight.intensity}");
                Assert(lm.SceneGlobalLight.color.b > lm.SceneGlobalLight.color.r,
                    "Week3_URP2D_GlobalLight_Color_BlueViolet",
                    $"Global light color is {lm.SceneGlobalLight.color}");
            }

            // 4.2 Player Lantern Point Light 2D: 8.0m radius, warm amber-yellow
            GameObject playerHost = new GameObject("Player");
            lm.SetupPlayerLantern();
            Assert(lm.PlayerLanternLight != null, "Week3_URP2D_PlayerLantern_Light_Exists");
            if (lm.PlayerLanternLight != null)
            {
                Assert(Mathf.Abs(lm.PlayerLanternLight.pointLightOuterRadius - 8.0f) < 0.1f,
                    "Week3_URP2D_PlayerLantern_OuterRadius_8m",
                    $"Player lantern radius is {lm.PlayerLanternLight.pointLightOuterRadius}");
                Assert(lm.PlayerLanternLight.color.r > 0.8f && lm.PlayerLanternLight.color.g > 0.6f,
                    "Week3_URP2D_PlayerLantern_WarmYellow",
                    $"Player lantern color is {lm.PlayerLanternLight.color}");
            }
            DestroyImmediate(playerHost);
            DestroyImmediate(lightingManagerHost);
            Assert(MansionLightingManager.Instance == null, "Week3_MansionLightingManager_Instance_Cleared_OnDestroy");

            // 4.3 Library Moonlight
            var libPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Library.prefab");
            Assert(libPrefab != null, "Week3_Library_Prefab_Loaded");
            if (libPrefab != null)
            {
                Light2D moonLight = libPrefab.GetComponentInChildren<Light2D>(true);
                Assert(moonLight != null && moonLight.pointLightOuterRadius >= 5.0f && moonLight.color.b > moonLight.color.r,
                    "Week3_Library_Moonlight_Configured",
                    $"Library light radius={moonLight?.pointLightOuterRadius}, color={moonLight?.color}");
            }

            // 4.4 Crypt Flickering Torches & Idempotency
            var cryptPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab");
            Assert(cryptPrefab != null, "Week3_Crypt_Prefab_Loaded");
            if (cryptPrefab != null)
            {
                TorchFlicker2D flicker = cryptPrefab.GetComponentInChildren<TorchFlicker2D>(true);
                Light2D torchLight = cryptPrefab.GetComponentInChildren<Light2D>(true);
                Assert(flicker != null && torchLight != null && torchLight.color.r > torchLight.color.b,
                    "Week3_Crypt_Flickering_Torch_Configured",
                    $"Crypt flicker component={flicker != null}, torch color={torchLight?.color}");

                // Idempotency check: ApplyRoomLighting must NEVER duplicate torches
                GameObject cryptInst = Instantiate(cryptPrefab);
                GameObject lmTestObj = new GameObject("LM_IdempotencyTest");
                MansionLightingManager lmTest = lmTestObj.AddComponent<MansionLightingManager>();

                lmTest.ApplyRoomLighting(cryptInst);
                lmTest.ApplyRoomLighting(cryptInst);
                TorchFlicker2D[] torches = cryptInst.GetComponentsInChildren<TorchFlicker2D>(true);
                Assert(torches != null && torches.Length == 2,
                    "Week3_Crypt_Lighting_Idempotency_NoDuplicateTorches",
                    $"Expected exactly 2 torches, found {torches?.Length}");

                // Ensure other non-Crypt/non-Library rooms (e.g. Armory) are not polluted with lights
                GameObject armoryObj = new GameObject("Room_Armory");
                lmTest.ApplyRoomLighting(armoryObj);
                Assert(armoryObj.GetComponentsInChildren<Light2D>(true).Length == 0,
                    "Week3_OtherRooms_NotPolluted_WithSpecificLights");
                DestroyImmediate(armoryObj);

                DestroyImmediate(lmTestObj);
                DestroyImmediate(cryptInst);
            }

            // 4.5 GraphicsSettings & QualitySettings UniversalRenderPipelineAsset configured
            Assert(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null,
                "Week3_GraphicsSettings_DefaultRenderPipeline_URP_Configured");

            // 5. Pixel Gothic Font
            var gothicFontAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/Fonts/PixelGothic_SDF.asset");
            Assert(gothicFontAsset != null, "Week3_PixelGothic_SDF_Asset_Exists");

            var tmpSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            Assert(tmpSettings != null && TMP_Settings.defaultFontAsset == gothicFontAsset,
                "Week3_TMP_Settings_DefaultFont_Is_PixelGothic");

            // Verify all texts in HUD_Canvas and DiceDuel_Modal use PixelGothic_SDF
            int hudWrongFont = 0;
            if (hudPrefab != null)
            {
                foreach (var text in hudPrefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.font != gothicFontAsset) hudWrongFont++;
                }
            }
            Assert(hudWrongFont == 0, "Week3_HUD_All_Texts_Use_PixelGothic", $"HUD has {hudWrongFont} texts not using Pixel Gothic");

            var modalPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/DiceDuel_Modal.prefab");
            int modalWrongFont = 0;
            if (modalPrefab != null)
            {
                foreach (var text in modalPrefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.font != gothicFontAsset) modalWrongFont++;
                }
            }
            Assert(modalWrongFont == 0, "Week3_DiceDuelModal_All_Texts_Use_PixelGothic", $"Modal has {modalWrongFont} texts not using Pixel Gothic");

            // Verify GothicFontReplacer enforces font dynamically on runtime HUD & Modal instances
            if (hudPrefab != null)
            {
                GameObject testHud = Instantiate(hudPrefab);
                Assert(testHud.GetComponent<GothicFontReplacer>() != null, "Week3_HUD_Has_GothicFontReplacer");
                DestroyImmediate(testHud);
            }

            if (modalPrefab != null)
            {
                GameObject testModal = Instantiate(modalPrefab);
                Assert(testModal.GetComponent<GothicFontReplacer>() != null, "Week3_Modal_Has_GothicFontReplacer");
                DestroyImmediate(testModal);
            }
#endif
        }

        private void Test_Week3_Day11_GhostController_And_SoulPowerHUD()
        {
            // 1. GhostController stats configuration: Might 4, Speed 3, Soul Power 2 (max 5)
            GameObject ghostObj = new GameObject("Test_Ghost_Day11");
            GhostController ghostCtrl = ghostObj.AddComponent<GhostController>();
            ghostCtrl.InitializeGhostStats();
            MonsterStats ghostStats = ghostCtrl.Stats;

            Assert(ghostCtrl != null && ghostStats != null, "GhostController_ComponentAttached");
            Assert(ghostStats.Type == MonsterType.Ghost, "GhostController_MonsterTypeIsGhost");
            Assert(ghostStats.Might == 4, "GhostController_MightIs4", $"might={ghostStats.Might}");
            Assert(ghostStats.Speed == 3, "GhostController_SpeedIs3", $"speed={ghostStats.Speed}");
            Assert(ghostStats.SoulPower == 2, "GhostController_InitialSoulPowerIs2", $"soul={ghostStats.SoulPower}");
            Assert(GhostController.MaxSoulPower == 5, "GhostController_MaxSoulPowerIs5");

            // 2. Soul Power accumulation & clamping (1 to 5)
            int powerEventValue = 0;
            ghostStats.OnSoulPowerChanged += (val) => powerEventValue = val;
            ghostStats.AddSoulPower(2); // 2 + 2 = 4
            Assert(ghostStats.SoulPower == 4 && powerEventValue == 4, "GhostController_AddSoulPower_IncreasesValue");
            ghostStats.AddSoulPower(3); // 4 + 3 = 7, clamp to 5
            Assert(ghostStats.SoulPower == 5 && powerEventValue == 5, "GhostController_SoulPower_ClampedAt5");

            // 3. Ghost attacking player sanity via Boss Ambush Dice Duel (Sanity vs Might):
            // Boss damage formula: max(1, 1 + delta - armor) = max(1, 1 + 1 - 0) = 2, plus +1 Soul Power drain!
            ghostStats.SetSoulPower(2);
            GameObject playerObj = new GameObject("Test_Player_Day11");
            PlayerStats playerStats = playerObj.AddComponent<PlayerStats>();
            playerStats.ResetStats();
            int initialSanity = playerStats.Sanity;
            GameObject roomObj = new GameObject("Test_Room_Day11");
            RoomZone room = roomObj.AddComponent<RoomZone>();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(room);
            ghostStats.SetCurrentRoom(room);
            ghostCtrl.ExecuteTurn(tracker, playerStats, forcedMoveSteps: 0, forcedAmbushPlayerRoll: 1, forcedAmbushMonsterRoll: 2);
            Assert(playerStats.Sanity == initialSanity - 2 && ghostStats.SoulPower == 3 &&
                   ghostCtrl.LastAmbushResult.HasValue && ghostCtrl.LastAmbushResult.Value.isAmbush,
                "GhostController_AttacksPlayerSanityViaAmbushDiceDuel",
                $"sanity={playerStats.Sanity}, soul={ghostStats.SoulPower}");

            // 4. Ghost Prefab check in AssetDatabase
            GameObject ghostPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Ghost.prefab");
            Assert(ghostPrefab != null, "GhostPrefab_Exists");
            if (ghostPrefab != null)
            {
                MonsterStats prefabStats = ghostPrefab.GetComponent<MonsterStats>();
                GhostController prefabGhostCtrl = ghostPrefab.GetComponent<GhostController>();
                Assert(prefabStats != null && prefabStats.Might == 4 && prefabStats.Speed == 3 && (prefabStats.SoulPower == 2 || prefabStats.InitialSoulPower == 2),
                    "GhostPrefab_StatsConfigured_Might4_Speed3_Soul2");
                Assert(prefabGhostCtrl != null, "GhostPrefab_HasGhostController");
            }

            // 5. Minion Prefab check in AssetDatabase
            GameObject minionPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Minion.prefab");
            Assert(minionPrefab != null, "MinionPrefab_Exists");

            // 6. GhostScenario Scene check
            var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>("Assets/_Game/Scenes/GhostScenario.unity");
            Assert(sceneAsset != null, "GhostScenario_SceneExists");

            // Setup temporary inventory for Minion AI test
            InventoryManager existingInv = InventoryManager.Instance;
            bool hadExistingInv = existingInv != null;
            InventorySnapshot? savedSnapshot = hadExistingInv ? existingInv.CreateSnapshot() : (InventorySnapshot?)null;
            GameObject invObj = null;
            InventoryManager activeInv = existingInv;
            if (!hadExistingInv)
            {
                invObj = new GameObject("Test_Minion_Inv");
                activeInv = invObj.AddComponent<InventoryManager>();
                activeInv.ResetInventory();
                InventoryManager.SetInstance(activeInv);
            }

            // 7. Member B: Minion AI Chase (<=1 item), Random Stat Damage, Real-time switch (>1 item), and Sacrifice (+1 Soul Power)
            GameObject minionObj = new GameObject("Test_Minion_MemberB");
            MonsterStats minionStats = minionObj.AddComponent<MonsterStats>();
            minionStats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
            MinionController minionCtrl = minionObj.AddComponent<MinionController>();
            minionCtrl.SetGhostReference(ghostStats);
            ghostStats.SetSoulPower(2);

            // A. Player has 0 items => Minion is in ChasingPlayer state
            minionCtrl.EvaluateAIState();
            Assert(minionCtrl.CurrentAIState == MinionAIState.ChasingPlayer, "MinionAI_0Items_ChasesPlayer");

            // B. Player has 1 item => Minion STILL in ChasingPlayer state
            activeInv.AddItem(new ItemData { itemId = "test_item_1", itemName = "Item 1", itemType = ItemType.Shoes });
            minionCtrl.EvaluateAIState();
            Assert(minionCtrl.CurrentAIState == MinionAIState.ChasingPlayer, "MinionAI_1Item_ChasesPlayer");

            // C. Minion contacts player while chasing => inflicts random stat damage (-1)
            playerStats.ResetStats();
            int sumBefore = playerStats.Might + playerStats.Sanity + playerStats.Speed;
            minionCtrl.Stats.SetCurrentRoom(room);
            minionCtrl.ExecuteTurn(tracker, playerStats, forcedStatDamage: null, forcedDieRoll: 1);
            int sumAfter = playerStats.Might + playerStats.Sanity + playerStats.Speed;
            Assert(sumAfter == sumBefore - 1, "MinionAI_ContactPlayer_InflictsRandomStatDamage", $"sumBefore={sumBefore}, sumAfter={sumAfter}");

            // D. Player picks up 2nd item => Minion AI IMMEDIATELY switches to ReturningToGhost
            MinionAIState switchedState = MinionAIState.ChasingPlayer;
            minionCtrl.OnAIStateChanged += (st) => switchedState = st;
            activeInv.AddItem(new ItemData { itemId = "test_item_2", itemName = "Item 2", itemType = ItemType.Armor });
            Assert(minionCtrl.CurrentAIState == MinionAIState.ReturningToGhost && switchedState == MinionAIState.ReturningToGhost,
                "MinionAI_2ndItemPickup_ImmediatelySwitchesToReturningToGhost");

            // E. Minion contacts Ghost => Ghost +1 Soul Power and Minion is sacrificed
            int ghostSoulBefore = ghostStats.SoulPower;
            bool sacrificeEventFired = false;
            minionCtrl.OnSacrificedToGhost += () => sacrificeEventFired = true;
            minionCtrl.Stats.SetCurrentRoom(room);
            minionCtrl.ExecuteTurn(tracker, playerStats, forcedStatDamage: null, forcedDieRoll: 1);
            Assert(ghostStats.SoulPower == ghostSoulBefore + 1 && sacrificeEventFired,
                "MinionAI_ContactGhost_SacrificesAndIncreasesGhostSoulPower",
                $"ghostSoulBefore={ghostSoulBefore}, ghostSoulAfter={ghostStats.SoulPower}");

            // Clean up inventory
            if (hadExistingInv && savedSnapshot.HasValue)
            {
                existingInv.RestoreSnapshot(savedSnapshot.Value);
            }
            if (invObj != null)
            {
                InventoryManager.SetInstance(existingInv);
                DestroyImmediate(invObj);
            }
            if (minionObj != null)
            {
                DestroyImmediate(minionObj);
            }

            // 8. Member A: If Ghost Soul Power reaches 5 => Game Over
            GameManager prevGm = GameManager.Instance;
            GameManager activeGm = prevGm;
            if (activeGm == null)
            {
                activeGm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
                if (activeGm != null) GameManager.SetInstance(activeGm);
            }
            GameObject tempGmObj = null;
            if (activeGm == null)
            {
                tempGmObj = new GameObject("Test_Temp_GM_MemberA");
                activeGm = tempGmObj.AddComponent<GameManager>();
                GameManager.SetInstance(activeGm);
            }
            activeGm.ResetForNewRun();
            ghostStats.SetSoulPower(4);
            ghostStats.AddSoulPower(1);
            Assert(activeGm.CurrentPhase == GamePhase.GameOver, "Ghost_5SoulPower_TriggersGameOverImmediate");

            if (tempGmObj != null)
            {
                DestroyImmediate(tempGmObj);
                GameManager.SetInstance(prevGm);
            }

            // 9. Member B: Ghost Combat Rules in DiceCombatSystem
            GameObject combatObj = new GameObject("Test_Ghost_Combat");
            DiceCombatSystem combatSystem = combatObj.AddComponent<DiceCombatSystem>();

            GameObject graphObj = new GameObject("Test_Mansion_Graph");
            MansionGraph testGraph = graphObj.AddComponent<MansionGraph>();

            // Setup a 4-room linear path: RoomA <-> RoomB <-> RoomC <-> RoomD
            GameObject roomAObj = new GameObject("RoomA");
            GameObject roomBObj = new GameObject("RoomB");
            GameObject roomCObj = new GameObject("RoomC");
            GameObject roomDObj = new GameObject("RoomD");
            RoomZone zA = roomAObj.AddComponent<RoomZone>(); zA.roomName = "RoomA";
            RoomZone zB = roomBObj.AddComponent<RoomZone>(); zB.roomName = "RoomB";
            RoomZone zC = roomCObj.AddComponent<RoomZone>(); zC.roomName = "RoomC";
            RoomZone zD = roomDObj.AddComponent<RoomZone>(); zD.roomName = "RoomD";
            testGraph.RegisterRoom(zA);
            testGraph.RegisterRoom(zB);
            testGraph.RegisterRoom(zC);
            testGraph.RegisterRoom(zD);
            testGraph.ConnectRooms(zA, zB);
            testGraph.ConnectRooms(zB, zC);
            testGraph.ConnectRooms(zC, zD);

            tracker.SetCurrentRoom(zA);
            ghostStats.SetCurrentRoom(zB);

            // A. Player wins Sanity duel without gun -> Ghost takes 0 damage, pushed back 2 rooms
            GameObject emptyInvObj = new GameObject("Test_Empty_Inv");
            InventoryManager emptyInv = emptyInvObj.AddComponent<InventoryManager>();
            emptyInv.ResetInventory();
            DuelResult duelNoGun = combatSystem.ExecuteDuelWithRolls(playerStats, ghostStats, tracker, null, playerRoll: 3, monsterRoll: 1, inventory: emptyInv, graph: testGraph);
            Assert(duelNoGun.isPlayerWinner && duelNoGun.pushedBackToRoom == zD,
                "GhostCombat_PlayerWins_NoGun_PushesGhostBack2Rooms");
            Assert(duelNoGun.damage == 0 && ghostStats.Health == 6,
                "GhostCombat_PlayerWins_NoGun_GhostTakesZeroDamage");

            // B. Player wins Sanity duel WITH gun (Salt Bullets) -> Ghost takes direct damage + pushed back
            ghostStats.SetCurrentRoom(zB);
            GameObject gunInvObj = new GameObject("Test_Gun_Inv");
            InventoryManager gunInv = gunInvObj.AddComponent<InventoryManager>();
            gunInv.ResetInventory();
            gunInv.AddItem(new ItemData { itemId = "salt_gun", itemName = "Salt Gun", itemType = ItemType.Gun, ammo = 2 });
            DuelResult duelWithGun = combatSystem.ExecuteDuelWithRolls(playerStats, ghostStats, tracker, null, playerRoll: 4, monsterRoll: 1, inventory: gunInv, graph: testGraph);
            Assert(duelWithGun.isPlayerWinner && duelWithGun.damage == 5 && ghostStats.Health == 1,
                "GhostCombat_PlayerWins_WithGun_SaltBulletsDealDirectDamage",
                $"damage={duelWithGun.damage}, ghostHealth={ghostStats.Health}");
            Assert(duelWithGun.pushedBackToRoom == zD,
                "GhostCombat_PlayerWins_WithGun_AlsoPushesBack2Rooms");

            // C. Player rolls dice using Sanity (not Might) against Ghost
            playerStats.ResetStats();
            playerStats.TakeDamage(StatType.Might, 2); // Might = 1, Sanity = 3
            DuelResult sanityDuel = combatSystem.ExecuteDuel(playerStats, ghostStats, tracker, null, emptyInv);
            Assert(sanityDuel.playerRolls.Length == 3,
                "GhostCombat_ExecuteDuel_UsesPlayerSanityRoll",
                $"expectedDice=3, gotDice={sanityDuel.playerRolls.Length}");

            // D. Player loses duel against Ghost -> damage applied to SANITY (not Might)
            playerStats.ResetStats();
            int sanityBeforeLoss = playerStats.Sanity;
            int mightBeforeLoss = playerStats.Might;
            DuelResult ghostWinsDuel = combatSystem.ExecuteDuelWithRolls(playerStats, ghostStats, tracker, null, playerRoll: 1, monsterRoll: 3, inventory: emptyInv, graph: testGraph);
            Assert(!ghostWinsDuel.isPlayerWinner && playerStats.Sanity == sanityBeforeLoss - ghostWinsDuel.damage && playerStats.Might == mightBeforeLoss,
                "GhostCombat_PlayerLosesDuel_DamageAppliedToSanityInsteadOfMight",
                $"sanityBefore={sanityBeforeLoss}, sanityAfter={playerStats.Sanity}, mightBefore={mightBeforeLoss}, mightAfter={playerStats.Might}, damage={ghostWinsDuel.damage}");

            DestroyImmediate(combatObj);
            DestroyImmediate(graphObj);
            DestroyImmediate(emptyInvObj);
            DestroyImmediate(gunInvObj);
            DestroyImmediate(roomAObj);
            DestroyImmediate(roomBObj);
            DestroyImmediate(roomCObj);
            DestroyImmediate(roomDObj);

            DestroyImmediate(ghostObj);
            DestroyImmediate(playerObj);
            DestroyImmediate(roomObj);

            // 10. Member B: Minion Hard Cap (Max 2 Minions simultaneously) in HauntSpawnManager
            GameObject testHsmObj = new GameObject("Test_MemberB_HauntSpawnManager");
            HauntSpawnManager testHsm = testHsmObj.AddComponent<HauntSpawnManager>();
            HauntSpawnManager prevHsmInstance = HauntSpawnManager.Instance;
            HauntSpawnManager.SetInstance(testHsm);

            GameObject spawnRoomObj = new GameObject("Test_Spawn_Room");
            RoomZone spawnRoom = spawnRoomObj.AddComponent<RoomZone>();
            spawnRoom.roomName = "SpawnTestRoom";

            // A. Hard cap constant check
            Assert(HauntSpawnManager.MaxActiveMinions == 2, "MinionHardCap_ConstantIs2");

            // B. Initially active count is 0
            Assert(testHsm.ActiveMinionCount == 0 && testHsm.CanSpawnMinion, "MinionHardCap_InitialCountIs0");

            // C. Spawn 1st minion -> succeeds, count = 1
            MinionController m1 = testHsm.SpawnMinion(spawnRoom);
            Assert(m1 != null && testHsm.ActiveMinionCount == 1 && testHsm.CanSpawnMinion,
                "MinionHardCap_Spawn1stMinion_Succeeds");

            // D. Spawn 2nd minion -> succeeds, count = 2, canSpawn becomes false
            MinionController m2 = testHsm.SpawnMinion(spawnRoom);
            Assert(m2 != null && testHsm.ActiveMinionCount == 2 && !testHsm.CanSpawnMinion,
                "MinionHardCap_Spawn2ndMinion_ReachesLimit");

            // E. Attempt 3rd spawn -> rejected (returns null), count remains 2
            MinionController m3 = testHsm.SpawnMinion(spawnRoom);
            Assert(m3 == null && testHsm.ActiveMinionCount == 2,
                "MinionHardCap_Spawn3rdMinion_RejectedByHardCap");

            // F. Destroy 1 minion -> active count decrements to 1, can spawn again
            DestroyImmediate(m1.gameObject);
            Assert(testHsm.ActiveMinionCount == 1 && testHsm.CanSpawnMinion,
                "MinionHardCap_DestroyMinion_DecrementsActiveCount");

            // G. Spawn replaces the destroyed minion -> succeeds, count returns to 2
            MinionController mReplacement = testHsm.SpawnMinion(spawnRoom);
            Assert(mReplacement != null && testHsm.ActiveMinionCount == 2 && !testHsm.CanSpawnMinion,
                "MinionHardCap_SpawnReplacement_Succeeds");

            // Cleanup
            if (m2 != null) DestroyImmediate(m2.gameObject);
            if (mReplacement != null) DestroyImmediate(mReplacement.gameObject);
            DestroyImmediate(spawnRoomObj);
            DestroyImmediate(testHsmObj);
            HauntSpawnManager.SetInstance(prevHsmInstance);
        }

        private void Test_Week3_MemberC_RoomDataSO_And_MirrorRoomRitual()
        {
            // 1. Verify all 11 RoomDataSO ScriptableObjects (Foyer + 10 deck rooms including Kitchen & Study)
            string[] requiredRooms = new string[]
            {
                "RoomData_Foyer", "RoomData_Study", "RoomData_Armory", "RoomData_Attic",
                "RoomData_Crypt", "RoomData_Laboratory", "RoomData_MirrorRoom",
                "RoomData_Library", "RoomData_Conservatory", "RoomData_WineCellar", "RoomData_Kitchen"
            };

            int validSOCount = 0;
            foreach (var rName in requiredRooms)
            {
                string path = $"Assets/_Game/Data/Rooms/{rName}.asset";
                RoomDataSO so = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>(path);
                if (so != null && !string.IsNullOrEmpty(so.roomName) && !string.IsNullOrEmpty(so.description) && so.roomPrefab != null)
                {
                    validSOCount++;
                }
            }
            Assert(validSOCount == 11, "Week3_MemberC_11RoomDataSO_CreatedAndConfigured", $"Found {validSOCount}/11 SO assets");

            RoomDataSO foyerSO = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>("Assets/_Game/Data/Rooms/RoomData_Foyer.asset");
            Assert(foyerSO != null && foyerSO.isSafeRoom && foyerSO.roomType == RoomType.Foyer, "Week3_MemberC_Foyer_IsSafeRoom");

            RoomDataSO armorySO = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>("Assets/_Game/Data/Rooms/RoomData_Armory.asset");
            Assert(armorySO != null && armorySO.isGunRoom && armorySO.roomType == RoomType.Item, "Week3_MemberC_Armory_IsGunRoom");

            RoomDataSO wineSO = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>("Assets/_Game/Data/Rooms/RoomData_WineCellar.asset");
            Assert(wineSO != null && wineSO.isWineCellar && wineSO.scenarioAffinity == ScenarioType.Maniac, "Week3_MemberC_WineCellar_ManiacAffinity");

            RoomDataSO mirrorSO = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>("Assets/_Game/Data/Rooms/RoomData_MirrorRoom.asset");
            Assert(mirrorSO != null && mirrorSO.isMirrorRoom && mirrorSO.scenarioAffinity == ScenarioType.Ghost, "Week3_MemberC_MirrorRoom_GhostAffinity");

            // 2. Verify MirrorRoom prefab has MirrorRoomRitual component attached
            GameObject mirrorPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab");
            Assert(mirrorPrefab != null, "Week3_MemberC_MirrorRoomPrefab_Exists");
            if (mirrorPrefab != null)
            {
                MirrorRoomRitual prefabRitual = mirrorPrefab.GetComponentInChildren<MirrorRoomRitual>(true);
                Assert(prefabRitual != null, "Week3_MemberC_MirrorRoomPrefab_HasMirrorRoomRitualAttached");
            }

            // 3. Verify MirrorRoomRitual logic
            GameObject mirrorRoomObj = new GameObject("Test_MirrorRoom_Ritual");
            RoomZone mirrorZone = mirrorRoomObj.AddComponent<RoomZone>();
            mirrorZone.roomName = "Mirror Room";
            mirrorZone.roomType = RoomType.Event;

            MirrorRoomRitual ritual = mirrorRoomObj.AddComponent<MirrorRoomRitual>();
            ritual.Configure(mirrorZone, requiredItems: 3);

            GameObject playerObj = new GameObject("Test_Player_Ritual");
            PlayerStats pStats = playerObj.AddComponent<PlayerStats>();
            pStats.ResetStats();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(mirrorZone);

            GameObject invObj = new GameObject("Test_Ritual_Inv");
            InventoryManager inv = invObj.AddComponent<InventoryManager>();
            inv.ResetInventory();

            // Setup Ghost Haunt state (Core Fix: MirrorRoomRitual ONLY activates during Ghost Haunt!)
            GameManager prevGm = GameManager.Instance;
            GameManager activeGm = prevGm;
            GameObject tempGmObj = null;
            if (activeGm == null)
            {
                tempGmObj = new GameObject("Test_GM_Ritual");
                activeGm = tempGmObj.AddComponent<GameManager>();
                GameManager.SetInstance(activeGm);
            }
            ScenarioManager prevScen = ScenarioManager.Instance;
            GameObject tempScenObj = null;
            ScenarioManager activeScen = prevScen;
            if (activeScen == null)
            {
                tempScenObj = new GameObject("Test_Scen_Ritual");
                activeScen = tempScenObj.AddComponent<ScenarioManager>();
                ScenarioManager.SetInstance(activeScen);
            }

            // A. Even with 3 items, Exploration phase MUST reject MirrorRoomRitual
            activeGm.ResetForNewRun();
            activeScen.ResetScenarios();
            inv.AddItem(new ItemData { itemId = "item_1", itemName = "Item 1" });
            inv.AddItem(new ItemData { itemId = "item_2", itemName = "Item 2" });
            inv.AddItem(new ItemData { itemId = "item_3", itemName = "Item 3" });
            Assert(!ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_ExplorationPhase_Rejected");

            // Enter Ghost Haunt
            activeScen.TriggerHaunt(ScenarioType.Ghost, mirrorZone);
            activeGm.SetGamePhase(GamePhase.Haunt);

            QuestJournalManager prevQjmRitual = QuestJournalManager.Instance;
            GameObject tempQjmRitualObj = new GameObject("Test_QJM_Ritual");
            QuestJournalManager ritualQjm = tempQjmRitualObj.AddComponent<QuestJournalManager>();
            QuestJournalManager.SetInstance(ritualQjm);
            ritualQjm.ResetForNewRun();

            // B. Player with 0 or 2 items in Ghost Haunt cannot perform ritual
            inv.ResetInventory();
            Assert(!ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_0Items_CannotPerform");

            inv.AddItem(new ItemData { itemId = "item_1", itemName = "Item 1" });
            inv.AddItem(new ItemData { itemId = "item_2", itemName = "Item 2" });
            Assert(!ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_2Items_CannotPerform");

            // C. Player with 3 items WITHOUT LibraryClue still cannot perform ritual (multi-step requirement!)
            inv.AddItem(new ItemData { itemId = "item_3", itemName = "Item 3" });
            Assert(!ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_3ItemsWithoutLibraryClue_Rejected");

            // C2. Player with LibraryClue AND 3 items in Mirror Room during Ghost Haunt CAN perform ritual
            ritualQjm.RecordLibraryClue(LibraryClue.ClueText);
            Assert(ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_LibraryClueAnd3Items_CanPerform");

            // D. Performing ritual triggers victory
            bool ritualTriggered = ritual.TryPerformRitual(tracker, inv);
            Assert(ritualTriggered && ritual.IsRitualCompleted, "MirrorRoomRitual_TryPerformRitual_Succeeds");
            Assert(activeGm.CurrentPhase == GamePhase.Victory, "MirrorRoomRitual_TriggersHauntVictory");

            DestroyImmediate(tempQjmRitualObj);
            QuestJournalManager.SetInstance(prevQjmRitual);

            // 4. Verify PlayerGunCombat: Player can press E to duel Ghost even without a gun
            GameObject combatHost = new GameObject("Test_CombatHost_GunCombat");
            DiceCombatSystem combatSys = combatHost.AddComponent<DiceCombatSystem>();

            GameObject gunCombatObj = new GameObject("Test_PlayerGunCombat_NoGun");
            PlayerStats combatPlayerStats = gunCombatObj.AddComponent<PlayerStats>();
            combatPlayerStats.ResetStats();
            PlayerRoomTracker combatTracker = gunCombatObj.AddComponent<PlayerRoomTracker>();
            PlayerGunCombat gunCombat = gunCombatObj.AddComponent<PlayerGunCombat>();
            combatTracker.SetCurrentRoom(mirrorZone);

            // Empty inventory (no gun)
            InventoryManager prevInvInstance = InventoryManager.Instance;
            InventoryManager.SetInstance(inv);
            inv.ResetInventory(); // No gun

            // Ghost in room
            GameObject ghostCombatObj = new GameObject("Test_Ghost_Combat_Target");
            MonsterStats ghostStats = ghostCombatObj.AddComponent<MonsterStats>();
            ghostStats.Configure(MonsterType.Ghost, mightVal: 2, speedVal: 3, soulVal: 2, gunImmunity: false);
            ghostStats.SetCurrentRoom(mirrorZone);

            // Duel Ghost without gun -> succeeds!
            activeGm.ResetForNewRun();
            bool attackedGhost = gunCombat.TryAttackMonsterInRoom();
            Assert(attackedGhost, "PlayerGunCombat_DuelGhostWithoutGun_Succeeds");

            // Maniac in room without gun -> fails (cannot attack without gun)
            DestroyImmediate(ghostCombatObj);
            GameObject maniacObj = new GameObject("Test_Maniac_Target");
            MonsterStats maniacStats = maniacObj.AddComponent<MonsterStats>();
            maniacStats.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true);
            maniacStats.SetCurrentRoom(mirrorZone);

            bool attackedManiacWithoutGun = gunCombat.TryAttackMonsterInRoom();
            Assert(!attackedManiacWithoutGun, "PlayerGunCombat_AttackManiacWithoutGun_Fails");

            // Cleanup
            DestroyImmediate(maniacObj);
            DestroyImmediate(gunCombatObj);
            DestroyImmediate(combatHost);
            if (tempScenObj != null)
            {
                DestroyImmediate(tempScenObj);
                ScenarioManager.SetInstance(prevScen);
            }
            if (tempGmObj != null)
            {
                DestroyImmediate(tempGmObj);
                GameManager.SetInstance(prevGm);
            }
            InventoryManager.SetInstance(prevInvInstance);
            DestroyImmediate(invObj);
            DestroyImmediate(playerObj);
            DestroyImmediate(mirrorRoomObj);
        }

        private void Test_Week3_EdgeCases_ZeroAmmoGun_And_RealTimeRitual_And_PropCycles()
        {
            // 1. Edge Case: Player has a Gun in inventory, but GunAmmo == 0
            GameObject hostObj = new GameObject("Test_Host_EdgeCases");
            DiceCombatSystem combatSystem = hostObj.AddComponent<DiceCombatSystem>();
            MansionGraph testGraph = hostObj.AddComponent<MansionGraph>();

            GameObject roomAObj = new GameObject("Room_Edge_A");
            RoomZone zoneA = roomAObj.AddComponent<RoomZone>();
            zoneA.roomName = "Room A";

            GameObject roomBObj = new GameObject("Room_Edge_B");
            RoomZone zoneB = roomBObj.AddComponent<RoomZone>();
            zoneB.roomName = "Room B";

            GameObject roomCObj = new GameObject("Room_Edge_C");
            RoomZone zoneC = roomCObj.AddComponent<RoomZone>();
            zoneC.roomName = "Room C";

            testGraph.RegisterRoom(zoneA);
            testGraph.RegisterRoom(zoneB);
            testGraph.RegisterRoom(zoneC);
            testGraph.ConnectRooms(zoneA, zoneB);
            testGraph.ConnectRooms(zoneB, zoneC);

            GameObject playerObj = new GameObject("Test_Player_Edge");
            PlayerStats playerStats = playerObj.AddComponent<PlayerStats>();
            playerStats.ResetStats();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(zoneA);
            PlayerGunCombat gunCombat = playerObj.AddComponent<PlayerGunCombat>();

            GameObject invObj = new GameObject("Test_Inv_Edge");
            InventoryManager inv = invObj.AddComponent<InventoryManager>();
            InventoryManager prevInv = InventoryManager.Instance;
            InventoryManager.SetInstance(inv);
            inv.ResetInventory();

            // Add gun (Infinite Ammo rule: even with ammo=0 field, owning a gun grants unlimited salt bullets!)
            inv.AddItem(new ItemData { itemId = "inf_gun", itemName = "Old Revolver", itemType = ItemType.Gun, ammo = 0, bonusDice = 2 });
            Assert(inv.HasGun && inv.HasInfiniteAmmo, "EdgeCase_GunGrantsInfiniteAmmo");

            // Setup Ghost in room A
            GameObject ghostObj = new GameObject("Test_Ghost_Edge");
            MonsterStats ghostStats = ghostObj.AddComponent<MonsterStats>();
            ghostStats.Configure(MonsterType.Ghost, mightVal: 2, speedVal: 3, soulVal: 2, gunImmunity: false);
            ghostStats.SetCurrentRoom(zoneA);

            // A. Player duels Ghost with Infinite-Ammo gun -> duel is allowed
            bool duelGhostAllowed = gunCombat.TryAttackMonsterInRoom();
            Assert(duelGhostAllowed, "EdgeCase_PlayerWithInfiniteAmmoGun_CanDuelGhostWithSanity");

            // B. Reset Ghost state for deterministic check: Sanity duel with Infinite-Ammo gun deals direct salt-bullet damage AND pushes Ghost back 2 rooms
            ghostStats.Configure(MonsterType.Ghost, mightVal: 2, speedVal: 3, soulVal: 2, gunImmunity: false, healthVal: 6);
            ghostStats.SetCurrentRoom(zoneA);
            DuelResult infAmmoDuel = combatSystem.ExecuteDuelWithRolls(playerStats, ghostStats, tracker, null, playerRoll: 4, monsterRoll: 1, inventory: inv, graph: testGraph);
            Assert(infAmmoDuel.isPlayerWinner && infAmmoDuel.damage == 5 && ghostStats.Health == 1,
                "EdgeCase_InfiniteAmmoGun_SaltBulletsDealDirectDamage",
                $"win={infAmmoDuel.isPlayerWinner}, dmg={infAmmoDuel.damage}, hp={ghostStats.Health}");
            Assert(infAmmoDuel.pushedBackToRoom == zoneC,
                "EdgeCase_InfiniteAmmoGun_GhostPushedBack2Rooms",
                $"pushedTo={infAmmoDuel.pushedBackToRoom?.roomName}");

            // C. Player with Infinite-Ammo gun shoots Maniac -> duel allowed (0 damage pushback duel!)
            ghostStats.SetCurrentRoom(zoneC); // Move ghost away
            GameObject maniacObj = new GameObject("Test_Maniac_Edge");
            MonsterStats maniacStats = maniacObj.AddComponent<MonsterStats>();
            maniacStats.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true);
            maniacStats.SetCurrentRoom(zoneA);

            bool attackManiacAllowed = gunCombat.TryAttackMonsterInRoom();
            Assert(attackManiacAllowed && maniacStats.Health == 10, "EdgeCase_InfiniteAmmoGun_ShootsManiacForZeroDamagePushback");

            // D. Firing gun never depletes ammo to 0
            playerStats.ResetStats();
            inv.AddGunAmmo(4);
            Assert(inv.GunAmmo == 4, "EdgeCase_Added4Ammo");
            ghostStats.Configure(MonsterType.Ghost, mightVal: 2, speedVal: 3, soulVal: 2, gunImmunity: false, healthVal: 6);
            ghostStats.SetCurrentRoom(zoneA);
            DestroyImmediate(maniacObj);

            bool attackGhostWithAmmo = gunCombat.TryAttackMonsterInRoom();
            Assert(attackGhostWithAmmo && inv.GunAmmo == 4, "EdgeCase_InfiniteAmmo_FiringDoesNotDecrementAmmo",
                $"attacked={attackGhostWithAmmo}, ammo={inv.GunAmmo}");
            playerStats.ResetStats();

            // 2. Real-time Item Pickup in Mirror Room Ritual (only during Ghost Haunt!)
            GameObject mirrorRoomObj = new GameObject("Test_Mirror_Edge");
            RoomZone mirrorZone = mirrorRoomObj.AddComponent<RoomZone>();
            mirrorZone.roomName = "Mirror Room";
            mirrorZone.roomType = RoomType.Event;

            MirrorRoomRitual ritual = mirrorRoomObj.AddComponent<MirrorRoomRitual>();
            ritual.Configure(mirrorZone, requiredItems: 3);
            tracker.SetCurrentRoom(mirrorZone);

            GameManager prevGm = GameManager.Instance;
            GameManager activeGm = prevGm;
            GameObject tempGm = null;
            if (activeGm == null)
            {
                tempGm = new GameObject("Test_GM_Edge");
                activeGm = tempGm.AddComponent<GameManager>();
                GameManager.SetInstance(activeGm);
            }
            ScenarioManager prevScenEdge = ScenarioManager.Instance;
            GameObject tempScenObj = prevScenEdge == null ? new GameObject("Test_Scen_Edge") : null;
            ScenarioManager tempScen = prevScenEdge != null ? prevScenEdge : tempScenObj.AddComponent<ScenarioManager>();
            if (tempScenObj != null) ScenarioManager.SetInstance(tempScen);
            activeGm.ResetForNewRun();
            tempScen.ResetScenarios();
            tempScen.TriggerHaunt(ScenarioType.Ghost, mirrorZone);
            activeGm.SetGamePhase(GamePhase.Haunt);

            QuestJournalManager prevQjmEdge = QuestJournalManager.Instance;
            GameObject tempQjmEdgeObj = new GameObject("Test_QJM_Edge");
            QuestJournalManager edgeQjm = tempQjmEdgeObj.AddComponent<QuestJournalManager>();
            QuestJournalManager.SetInstance(edgeQjm);
            edgeQjm.ResetForNewRun();
            edgeQjm.RecordLibraryClue(LibraryClue.ClueText);

            inv.ResetInventory();
            inv.AddItem(new ItemData { itemId = "i1", itemName = "Item 1" });
            inv.AddItem(new ItemData { itemId = "i2", itemName = "Item 2" });
            Assert(!ritual.CanPerformRitual(tracker, inv), "EdgeCase_Ritual_2Items_CannotPerform");

            // Pick up 3rd item in room during Ghost Haunt (with LibraryClue already collected)
            inv.AddItem(new ItemData { itemId = "i3", itemName = "Item 3" });
            Assert(ritual.CanPerformRitual(tracker, inv), "EdgeCase_Ritual_3rdItemPickedUpInRoom_DynamicallyCanPerform");

            bool ritualCompleted = ritual.TryPerformRitual(tracker, inv);
            Assert(ritualCompleted && activeGm.CurrentPhase == GamePhase.Victory, "EdgeCase_Ritual_TriggersVictory");
            Assert(!ritual.CanPerformRitual(tracker, inv), "EdgeCase_Ritual_CannotDoublePerformAfterCompletion");
            DestroyImmediate(tempQjmEdgeObj);
            QuestJournalManager.SetInstance(prevQjmEdge);
            if (tempScenObj != null)
            {
                DestroyImmediate(tempScenObj);
                ScenarioManager.SetInstance(prevScenEdge);
            }

            // 3. MinionController EditMode / PlayMode sacrifice cleanup
            GameObject minionObj = new GameObject("Test_Minion_Sacrifice");
            MinionController minionCtrl = minionObj.AddComponent<MinionController>();
            minionCtrl.Stats.SetCurrentRoom(zoneA);
            ghostStats.SetCurrentRoom(zoneA);
            minionCtrl.SetGhostReference(ghostStats);
            int ghostSoulBefore = ghostStats.SoulPower;

            // Give player 2 items to trigger ReturningToGhost
            inv.ResetInventory();
            inv.AddItem(new ItemData { itemId = "i1", itemName = "I1" });
            inv.AddItem(new ItemData { itemId = "i2", itemName = "I2" });
            minionCtrl.EvaluateAIState();
            Assert(minionCtrl.CurrentAIState == MinionAIState.ReturningToGhost, "EdgeCase_MinionAI_2Items_ReturnsToGhost");

            // Execute turn in same room as ghost -> sacrifice increases ghost soul power and destroys minion cleanly
            minionCtrl.ExecuteTurn(tracker, playerStats, forcedDieRoll: 1);
            Assert(ghostStats.SoulPower == ghostSoulBefore + 1, "EdgeCase_MinionSacrifice_IncreasesGhostSoulPower");
            Assert(minionObj == null, "EdgeCase_MinionSacrifice_MinionCleanlyDestroyedInEditMode");

            // 4. Repeated 360-degree rotation preview preserving alpha & colliders
            GameObject previewRoomObj = new GameObject("Test_PreviewRoom_360");
            RoomPiece previewPiece = previewRoomObj.AddComponent<RoomPiece>();
            BoxCollider2D pBounds = previewRoomObj.AddComponent<BoxCollider2D>();
            pBounds.size = new Vector2(14f, 14f);
            FieldInfo bField = typeof(RoomPiece).GetField("placementBounds", BindingFlags.NonPublic | BindingFlags.Instance);
            if (bField != null) bField.SetValue(previewPiece, pBounds);

            GameObject pProps = new GameObject("Props");
            pProps.transform.SetParent(previewRoomObj.transform, false);
            GameObject pProp = new GameObject("PropWithSrAndCol");
            pProp.transform.SetParent(pProps.transform, false);
            BoxCollider2D propCol = pProp.AddComponent<BoxCollider2D>();
            SpriteRenderer propSr = pProp.AddComponent<SpriteRenderer>();

            previewPiece.SetPreview(true);
            Assert(!propCol.enabled && Mathf.Approximately(propSr.color.a, 0.45f), "EdgeCase_PreviewTrue_Alpha45AndColliderDisabled");

            // Rotate 8 times (2 full 360 rotations)
            for (int r = 0; r < 8; r++)
            {
                previewPiece.Rotate90Clockwise();
                Assert(!propCol.enabled, $"EdgeCase_PreviewRotate_{r}_ColliderRemainsDisabled");
                Assert(Mathf.Approximately(propSr.color.a, 0.45f), $"EdgeCase_PreviewRotate_{r}_AlphaRemains45");
            }

            previewPiece.SetPreview(false);
            Assert(propCol.enabled && Mathf.Approximately(propSr.color.a, 1f), "EdgeCase_PreviewFalse_RestoresColliderAndAlpha1");

            // Cleanup
            DestroyImmediate(previewRoomObj);
            DestroyImmediate(mirrorRoomObj);
            DestroyImmediate(ghostObj);
            DestroyImmediate(playerObj);
            DestroyImmediate(invObj);
            DestroyImmediate(roomAObj);
            DestroyImmediate(roomBObj);
            DestroyImmediate(roomCObj);
            DestroyImmediate(hostObj);
            if (tempGm != null)
            {
                DestroyImmediate(tempGm);
                GameManager.SetInstance(prevGm);
            }
            InventoryManager.SetInstance(prevInv);
        }

        private void Test_Week3_AllRooms_PropsStationary_DoorClearanceAllOrientations()
        {
            string[] rooms = new string[] { "Armory", "Attic", "Conservatory", "Crypt", "Laboratory", "MirrorRoom", "Library", "WineCellar", "Kitchen", "Study" };
            foreach (string rName in rooms)
            {
                string path = $"Assets/_Game/Prefabs/Rooms/Room_{rName}.prefab";
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert(prefab != null, $"Week3_Room_{rName}_PrefabLoaded");
                if (prefab == null) continue;

                GameObject instance = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                Physics2D.SyncTransforms();

                Transform propsContainer = instance.transform.Find("Props");
                Assert(propsContainer != null && propsContainer.childCount >= 3, $"Week3_Room_{rName}_HasStationaryPropsContainer");

                Collider2D[] propColliders = propsContainer != null ? propsContainer.GetComponentsInChildren<Collider2D>(true) : new Collider2D[0];
                Assert(propColliders.Length >= 3, $"Week3_Room_{rName}_PropsHaveValidColliders");

                RoomPiece piece = instance.GetComponent<RoomPiece>();
                Assert(piece != null, $"Week3_Room_{rName}_HasRoomPiece");

                // Record initial positions
                Vector3[] initialPositions = new Vector3[propsContainer.childCount];
                for (int i = 0; i < propsContainer.childCount; i++)
                {
                    initialPositions[i] = propsContainer.GetChild(i).position;
                }

                // Verify door clearance >= 2.45m in all 4 orientations
                for (int step = 0; step < 4; step++)
                {
                    DoorMarker[] doors = instance.GetComponentsInChildren<DoorMarker>(true);
                    foreach (DoorMarker door in doors)
                    {
                        if (!door.HasDoor) continue;
                        Vector2 dPos = door.transform.position;
                        foreach (Collider2D col in propColliders)
                        {
                            Vector2 closest = col.ClosestPoint(dPos);
                            float dist = Vector2.Distance(dPos, closest);
                            Assert(dist >= 2.45f, $"Week3_Room_{rName}_Step{step}_Door_{door.name}_Clearance_GTE_2_5m",
                                $"Distance was {dist:F2}m from {door.name} to {col.name}");
                        }
                    }

                    // Rotate
                    piece.Rotate90Clockwise();

                    // Verify props remained stationary
                    bool preserved = true;
                    for (int i = 0; i < propsContainer.childCount; i++)
                    {
                        if (Vector3.Distance(propsContainer.GetChild(i).position, initialPositions[i]) > 0.05f)
                            preserved = false;
                    }
                    Assert(preserved, $"Week3_Room_{rName}_Step{step}_PropsRemainedStationary");
                }

                // Verify Tilemap_Props is 100% empty
                UnityEngine.Tilemaps.Tilemap[] tms = instance.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true);
                foreach (var tm in tms)
                {
                    if (tm != null && tm.name.Equals("Tilemap_Props", StringComparison.OrdinalIgnoreCase))
                    {
                        Assert(tm.GetUsedTilesCount() == 0, $"Week3_Room_{rName}_TilemapProps_ZeroTiles");
                    }
                }

                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private void Test_StrategyA_WallReskinning_And_RoomGraphicsUpgrade()
        {
            // 1. All 11 WallThemeSO assets exist and have all 8 directional tiles wired
            string[] expectedWallThemes = new[]
            {
                "WallTheme_Armory", "WallTheme_Conservatory", "WallTheme_Crypt", "WallTheme_Foyer",
                "WallTheme_Kitchen", "WallTheme_Laboratory", "WallTheme_Library", "WallTheme_MirrorRoom",
                "WallTheme_Study", "WallTheme_Vault", "WallTheme_WineCellar"
            };
            int completeThemes = 0;
            foreach (string themeName in expectedWallThemes)
            {
                WallThemeSO theme = UnityEditor.AssetDatabase.LoadAssetAtPath<WallThemeSO>($"Assets/_Game/Data/WallThemes/{themeName}.asset");
                if (theme != null && theme.IsComplete)
                    completeThemes++;
            }
            Assert(completeThemes == 11, "StrategyA_All11WallThemeSO_Complete", $"Found {completeThemes}/11 complete themes");

            // 2. All 13 approved hero prop prefabs exist with SpriteRenderer, UprightPropVisual, and Layer 8 (Props)
            string[] heroPropNames = new[]
            {
                "Prop_Grandfather_Clock",
                "Prop_Stone_Fireplace",
                "Prop_Gun_Cabinet_1920s",
                "Prop_Vault_SafeDoor",
                "Prop_Brick_Planter",
                "Decal_Shattered_Glass",
                "Prop_Detective_Corkboard",
                "Prop_Stone_Sarcophagus",
                "Prop_Kitchen_Counter",
                "Prop_Alchemy_Table",
                "Prop_Bubbling_Alembic",
                "Prop_Haunted_Mirror",
                "Prop_WroughtIron_Chandelier"
            };
            int validHeroPrefabs = 0;
            foreach (string heroName in heroPropNames)
            {
                GameObject hp = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Props/{heroName}.prefab");
                SpriteRenderer sr = hp != null ? hp.GetComponentInChildren<SpriteRenderer>(true) : null;
                UprightPropVisual up = hp != null ? hp.GetComponentInChildren<UprightPropVisual>(true) : null;
                if (hp != null && hp.layer == 8 && sr != null && sr.sprite != null && up != null)
                    validHeroPrefabs++;
            }
            Assert(validHeroPrefabs == 13, "GraphicsUpgrade_All13HeroPropPrefabs_Valid", $"Valid {validHeroPrefabs}/13");

            // 3. Strategy A runtime rotation verification (4 cardinal edges + 4 corners + counter-rotation matrix + door openings stay null)
            WallThemeSO foyerTheme = UnityEditor.AssetDatabase.LoadAssetAtPath<WallThemeSO>("Assets/_Game/Data/WallThemes/WallTheme_Foyer.asset");
            Assert(foyerTheme != null && foyerTheme.IsComplete, "StrategyA_FoyerTheme_LoadedForRuntimeTest");
            if (foyerTheme != null && foyerTheme.IsComplete)
            {
                GameObject roomObj = new GameObject("Test_StrategyA_RuntimeRoom");
                try
                {
                    RoomPiece piece = roomObj.AddComponent<RoomPiece>();
                    BoxCollider2D bounds = roomObj.AddComponent<BoxCollider2D>();
                    bounds.size = new Vector2(14f, 14f);
                    typeof(RoomPiece).GetField("placementBounds", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(piece, bounds);

                    GameObject gridObj = new GameObject("Grid");
                    gridObj.transform.SetParent(roomObj.transform, false);
                    gridObj.AddComponent<Grid>();

                    GameObject wallMapObj = new GameObject("Tilemap_Walls");
                    wallMapObj.transform.SetParent(gridObj.transform, false);
                    Tilemap wallMap = wallMapObj.AddComponent<Tilemap>();
                    wallMapObj.AddComponent<TilemapRenderer>();

                    // Paint full 14x14 perimeter EXCEPT 2-tile door openings at North (-1,6),(0,6) and West (-7,-1),(-7,0)
                    for (int y = -7; y <= 6; y++)
                    {
                        for (int x = -7; x <= 6; x++)
                        {
                            bool isPerimeter = (x == -7 || x == 6 || y == -7 || y == 6);
                            if (!isPerimeter) continue;
                            bool isNorthDoor = y == 6 && (x == -1 || x == 0);
                            bool isWestDoor = x == -7 && (y == -1 || y == 0);
                            if (isNorthDoor || isWestDoor) continue;
                            wallMap.SetTile(new Vector3Int(x, y, 0), foyerTheme.northWall);
                        }
                    }

                    WorldOrientedWallReskin reskin = roomObj.AddComponent<WorldOrientedWallReskin>();
                    reskin.Configure(foyerTheme, wallMap);
                    reskin.ApplyForRotationSteps(0);

                    Vector3Int posN = new Vector3Int(2, 6, 0);
                    Vector3Int posE = new Vector3Int(6, 2, 0);
                    Vector3Int posS = new Vector3Int(2, -7, 0);
                    Vector3Int posW = new Vector3Int(-7, 2, 0);
                    Vector3Int posNW = new Vector3Int(-7, 6, 0);
                    Vector3Int posNE = new Vector3Int(6, 6, 0);
                    Vector3Int posSE = new Vector3Int(6, -7, 0);
                    Vector3Int posSW = new Vector3Int(-7, -7, 0);
                    Vector3Int doorGapN = new Vector3Int(0, 6, 0);
                    Vector3Int doorGapW = new Vector3Int(-7, 0, 0);

                    // Step 0 (0 deg): local == world, tile matrix Z == 0 deg
                    Assert(wallMap.GetTile(posN) == foyerTheme.northWall &&
                           wallMap.GetTile(posE) == foyerTheme.eastWall &&
                           wallMap.GetTile(posS) == foyerTheme.southWall &&
                           wallMap.GetTile(posW) == foyerTheme.westWall &&
                           wallMap.GetTile(posNW) == foyerTheme.northWestCorner &&
                           wallMap.GetTile(posNE) == foyerTheme.northEastCorner &&
                           wallMap.GetTile(posSE) == foyerTheme.southEastCorner &&
                           wallMap.GetTile(posSW) == foyerTheme.southWestCorner &&
                           wallMap.GetTile(doorGapN) == null &&
                           wallMap.GetTile(doorGapW) == null,
                        "StrategyA_Step0_All8SlotsAndDoorGapsCorrect");

                    // Preview mode should stay 0.45f alpha across rotations
                    piece.SetPreview(true);

                    // Step 1 (90 deg CW): local W->world N, N->E, E->S, S->W; SW->NW, NW->NE, NE->SE, SE->SW; matrix Z == +90 deg
                    piece.Rotate90Clockwise();
                    float matZ1 = wallMap.GetTransformMatrix(posW).rotation.eulerAngles.z;
                    Assert(wallMap.GetTile(posW) == foyerTheme.northWall &&
                           wallMap.GetTile(posN) == foyerTheme.eastWall &&
                           wallMap.GetTile(posE) == foyerTheme.southWall &&
                           wallMap.GetTile(posS) == foyerTheme.westWall &&
                           wallMap.GetTile(posSW) == foyerTheme.northWestCorner &&
                           wallMap.GetTile(posNW) == foyerTheme.northEastCorner &&
                           wallMap.GetTile(posNE) == foyerTheme.southEastCorner &&
                           wallMap.GetTile(posSE) == foyerTheme.southWestCorner &&
                           wallMap.GetTile(doorGapN) == null &&
                           wallMap.GetTile(doorGapW) == null &&
                           Mathf.Abs(Mathf.DeltaAngle(90f, matZ1)) < 0.1f &&
                           Mathf.Approximately(wallMap.color.a, 0.45f),
                        "StrategyA_Step1_90CW_ReskinsWorldOrientedAndCounterRotatesMatrix",
                        $"matZ1={matZ1:F1}, alpha={wallMap.color.a:F2}");

                    // Step 2 (180 deg): local S->world N, N->S, W->E, E->W; SE->NW, SW->NE, NW->SE, NE->SW; matrix Z == +180 deg
                    piece.Rotate90Clockwise();
                    float matZ2 = wallMap.GetTransformMatrix(posS).rotation.eulerAngles.z;
                    Assert(wallMap.GetTile(posS) == foyerTheme.northWall &&
                           wallMap.GetTile(posW) == foyerTheme.eastWall &&
                           wallMap.GetTile(posN) == foyerTheme.southWall &&
                           wallMap.GetTile(posE) == foyerTheme.westWall &&
                           wallMap.GetTile(posSE) == foyerTheme.northWestCorner &&
                           wallMap.GetTile(posSW) == foyerTheme.northEastCorner &&
                           wallMap.GetTile(posNW) == foyerTheme.southEastCorner &&
                           wallMap.GetTile(posNE) == foyerTheme.southWestCorner &&
                           Mathf.Abs(Mathf.DeltaAngle(180f, matZ2)) < 0.1f,
                        "StrategyA_Step2_180_ReskinsWorldOrientedAndCounterRotatesMatrix",
                        $"matZ2={matZ2:F1}");

                    // Step 3 (270 deg CW): local E->world N, S->E, W->S, N->W; NE->NW, SE->NE, SW->SE, NW->SW; matrix Z == +270 deg
                    piece.Rotate90Clockwise();
                    float matZ3 = wallMap.GetTransformMatrix(posE).rotation.eulerAngles.z;
                    Assert(wallMap.GetTile(posE) == foyerTheme.northWall &&
                           wallMap.GetTile(posS) == foyerTheme.eastWall &&
                           wallMap.GetTile(posW) == foyerTheme.southWall &&
                           wallMap.GetTile(posN) == foyerTheme.westWall &&
                           wallMap.GetTile(posNE) == foyerTheme.northWestCorner &&
                           wallMap.GetTile(posSE) == foyerTheme.northEastCorner &&
                           wallMap.GetTile(posSW) == foyerTheme.southEastCorner &&
                           wallMap.GetTile(posNW) == foyerTheme.southWestCorner &&
                           Mathf.Abs(Mathf.DeltaAngle(270f, matZ3)) < 0.1f,
                        "StrategyA_Step3_270CW_ReskinsWorldOrientedAndCounterRotatesMatrix",
                        $"matZ3={matZ3:F1}");

                    // Step 4 (360 deg full cycle back to 0)
                    piece.Rotate90Clockwise();
                    float matZ0 = wallMap.GetTransformMatrix(posN).rotation.eulerAngles.z;
                    Assert(wallMap.GetTile(posN) == foyerTheme.northWall &&
                           wallMap.GetTile(posNW) == foyerTheme.northWestCorner &&
                           Mathf.Abs(Mathf.DeltaAngle(0f, matZ0)) < 0.1f,
                        "StrategyA_Step4_360Cycle_RestoresInitialTilesAndIdentityMatrix",
                        $"matZ0={matZ0:F1}");

                    // Edge cases: negative & overflow rotation steps
                    reskin.ApplyForRotationSteps(-1);
                    Assert(wallMap.GetTile(posE) == foyerTheme.northWall && reskin.LastAppliedRotationSteps == 3,
                        "StrategyA_EdgeCase_NegativeRotationStepNormalizedTo3");
                    reskin.ApplyForRotationSteps(5);
                    Assert(wallMap.GetTile(posW) == foyerTheme.northWall && reskin.LastAppliedRotationSteps == 1,
                        "StrategyA_EdgeCase_OverflowRotationStepNormalizedTo1");

                    // Edge case: null theme does not throw
                    reskin.Configure(null, wallMap);
                    reskin.ApplyForRotationSteps(2);
                    Assert(true, "StrategyA_EdgeCase_NullThemeSafeNoOp");
                }
                finally
                {
                    DestroyImmediate(roomObj);
                }
            }

            // 4. Verify all 11 bespoke rooms have distinct WallThemeSOs, no broken BanquetTable, DoubleWineBarrels only in WineCellar, and all 13 hero props wired
            string[] bespokeRooms = new[]
            {
                "Room_Foyer", "Room_Study", "Room_Armory", "Room_Attic", "Room_Conservatory", "Room_Crypt",
                "Room_Kitchen", "Room_Laboratory", "Room_Library", "Room_MirrorRoom", "Room_WineCellar"
            };
            HashSet<WallThemeSO> uniqueThemes = new HashSet<WallThemeSO>();
            HashSet<string> placedHeroProps = new HashSet<string>();
            bool anyBanquetTable = false;
            bool doubleWineBarrelsOutsideCellar = false;
            bool doubleWineBarrelsInCellar = false;

            foreach (string roomName in bespokeRooms)
            {
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Rooms/{roomName}.prefab");
                Assert(prefab != null, $"GraphicsUpgrade_{roomName}_Loaded");
                if (prefab == null) continue;

                WorldOrientedWallReskin reskin = prefab.GetComponent<WorldOrientedWallReskin>();
                Assert(reskin != null && reskin.WallTheme != null && reskin.WallTheme.IsComplete,
                    $"GraphicsUpgrade_{roomName}_HasCompleteWallThemeReskin");
                if (reskin != null && reskin.WallTheme != null)
                    uniqueThemes.Add(reskin.WallTheme);

                Transform props = prefab.transform.Find("Props");
                Assert(props != null && props.childCount >= 3, $"GraphicsUpgrade_{roomName}_HasPropsContainer");
                if (props != null)
                {
                    for (int i = 0; i < props.childCount; i++)
                    {
                        string childName = props.GetChild(i).name;
                        if (childName.IndexOf("BanquetTable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            childName.IndexOf("DiningTable", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            anyBanquetTable = true;
                        }
                        if (childName.IndexOf("DoubleWineBarrels", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (roomName == "Room_WineCellar") doubleWineBarrelsInCellar = true;
                            else doubleWineBarrelsOutsideCellar = true;
                        }
                        foreach (string hero in heroPropNames)
                        {
                            if (childName.StartsWith(hero, StringComparison.OrdinalIgnoreCase))
                                placedHeroProps.Add(hero);
                        }
                    }
                }
            }

            Assert(uniqueThemes.Count == 11, "GraphicsUpgrade_All11BespokeRooms_HaveDistinctWallThemes", $"Unique themes={uniqueThemes.Count}");
            Assert(!anyBanquetTable, "GraphicsUpgrade_ZeroBanquetOrDiningTablesAcrossAllRooms");
            Assert(doubleWineBarrelsInCellar && !doubleWineBarrelsOutsideCellar,
                "GraphicsUpgrade_DoubleWineBarrels_OnlyInWineCellar",
                $"inCellar={doubleWineBarrelsInCellar}, outside={doubleWineBarrelsOutsideCellar}");
            Assert(placedHeroProps.Count == 13, "GraphicsUpgrade_All13HeroProps_PlacedAcrossMansionRooms",
                $"Placed {placedHeroProps.Count}/13 hero props");

            // Verify Room_Foyer props also meet >= 2.45m door clearance and stationary upright rotation
            GameObject foyerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Foyer.prefab");
            if (foyerPrefab != null)
            {
                GameObject foyerInst = UnityEngine.Object.Instantiate(foyerPrefab, Vector3.zero, Quaternion.identity);
                try
                {
                    Physics2D.SyncTransforms();
                    Transform foyerProps = foyerInst.transform.Find("Props");
                    Collider2D[] foyerCols = foyerProps != null ? foyerProps.GetComponentsInChildren<Collider2D>(true) : new Collider2D[0];
                    RoomPiece foyerPiece = foyerInst.GetComponent<RoomPiece>();
                    bool foyerClearanceOk = foyerCols.Length >= 3;
                    for (int step = 0; step < 4; step++)
                    {
                        foreach (DoorMarker door in foyerInst.GetComponentsInChildren<DoorMarker>(true))
                        {
                            if (!door.HasDoor) continue;
                            Vector2 dPos = door.transform.position;
                            foreach (Collider2D col in foyerCols)
                            {
                                if (Vector2.Distance(dPos, col.ClosestPoint(dPos)) < 2.45f)
                                    foyerClearanceOk = false;
                            }
                        }
                        foyerPiece.Rotate90Clockwise();
                    }
                    Assert(foyerClearanceOk, "GraphicsUpgrade_RoomFoyer_DoorClearanceGTE2_45mAllOrientations");
                }
                finally
                {
                    DestroyImmediate(foyerInst);
                }
            }

            // 5. Verify template rooms remain untouched (no WorldOrientedWallReskin)
            foreach (string tpl in new[] { "Room_Corner", "Room_Straight", "Room_T" })
            {
                GameObject tplPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Rooms/{tpl}.prefab");
                Assert(tplPrefab != null && tplPrefab.GetComponent<WorldOrientedWallReskin>() == null,
                    $"GraphicsUpgrade_Template_{tpl}_Untouched");
            }

            // 6. Verify ZERO legacy Floor_Wood_Dark tiles remain in ANY cell (including doorway thresholds) of all 10 bespoke rooms
            TileBase legacyFloorWood = UnityEditor.AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Game/Art/Tiles/Floor_Wood_Dark.asset");
            foreach (string roomName in bespokeRooms)
            {
                GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Rooms/{roomName}.prefab");
                if (prefab == null) continue;
                bool hasLegacyFloor = legacyFloorWood != null && RoomHasFloorTile(prefab, legacyFloorWood);
                Assert(!hasLegacyFloor, $"GraphicsUpgrade_{roomName}_ZeroLegacyFloorWoodInInteriorOrDoorways");
            }

            // 7. Verify Room_Foyer overhead chandelier clears player spawn at (0, 0)
            if (foyerPrefab != null)
            {
                Transform chandelier = foyerPrefab.transform.Find("Props/Prop_WroughtIron_Chandelier");
                Assert(chandelier != null && chandelier.localPosition.y >= 2.0f,
                    "GraphicsUpgrade_RoomFoyer_ChandelierClearsPlayerSpawn",
                    $"pos={chandelier?.localPosition}");
            }

            // 8. Verify pre-rotated room Awake() syncs RoomPiece.RotationSteps & WorldOrientedWallReskin automatically
            GameObject armoryPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Armory.prefab");
            if (armoryPrefab != null)
            {
                GameObject preRotInst = UnityEngine.Object.Instantiate(armoryPrefab, new Vector3(400f, 400f, 0f), Quaternion.Euler(0f, 0f, -90f));
                try
                {
                    RoomPiece preRotPiece = preRotInst.GetComponent<RoomPiece>();
                    WorldOrientedWallReskin preRotReskin = preRotInst.GetComponent<WorldOrientedWallReskin>();
                    // In EditMode batchmode tests, Unity does not auto-invoke Awake() on Instantiate; invoke Awake() directly on
                    // WorldOrientedWallReskin BEFORE RoomPiece.Awake() to verify both Awake execution-order independence and pre-rotated sync.
                    if (!Application.isPlaying && preRotReskin != null)
                    {
                        typeof(WorldOrientedWallReskin).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(preRotReskin, null);
                    }
                    Tilemap preRotWallMap = preRotReskin != null ? preRotReskin.WallTilemap : null;
                    WallThemeSO armoryTheme = preRotReskin != null ? preRotReskin.WallTheme : null;

                    // Local North cell (2,6) is now at world East; local West cell (-7,2) is now at world North
                    float matZ = preRotWallMap != null ? preRotWallMap.GetTransformMatrix(new Vector3Int(2, 6, 0)).rotation.eulerAngles.z : -1f;
                    Assert(preRotPiece != null && preRotPiece.RotationSteps == 1 &&
                           preRotPiece.GetDoorFacing(DoorDirection.East) != null &&
                           preRotPiece.GetDoorFacing(DoorDirection.West) != null &&
                           preRotReskin != null && preRotReskin.LastAppliedRotationSteps == 1 &&
                           preRotWallMap != null && armoryTheme != null &&
                           preRotWallMap.GetTile(new Vector3Int(2, 6, 0)) == armoryTheme.eastWall &&
                           preRotWallMap.GetTile(new Vector3Int(-7, 2, 0)) == armoryTheme.northWall &&
                           Mathf.Abs(Mathf.DeltaAngle(90f, matZ)) < 0.1f,
                        "StrategyA_PreRotatedRoom_AwakeSyncsRotationStepsAndReskinsWalls",
                        $"steps={preRotPiece?.RotationSteps}, reskinSteps={preRotReskin?.LastAppliedRotationSteps}, matZ={matZ:F1}");
                }
                finally
                {
                    DestroyImmediate(preRotInst);
                }

                // 9. Verify real Physics2D TilemapCollider2D wall collisions & passable rotated doorways after preview->rotate->confirm
                GameObject physRoom = UnityEngine.Object.Instantiate(armoryPrefab, new Vector3(500f, 500f, 0f), Quaternion.identity);
                try
                {
                    RoomPiece physPiece = physRoom.GetComponent<RoomPiece>();
                    physPiece.SetPreview(true);
                    physPiece.Rotate90Clockwise(); // Armory N/S doors become E/W doors; N/S perimeter cells become solid walls
                    physPiece.SetPreview(false);
                    Physics2D.SyncTransforms();

                    TilemapCollider2D wallCol = physRoom.transform.Find("Grid/Tilemap_Walls")?.GetComponent<TilemapCollider2D>();
                    // World North perimeter center (500, 506.5) should hit wall collider; world East doorway center (506.5, 500) should NOT hit wall collider
                    bool northWallBlocked = false;
                    foreach (Collider2D h in Physics2D.OverlapPointAll(new Vector2(500f, 506.5f)))
                    {
                        if (h == wallCol) northWallBlocked = true;
                    }
                    bool eastDoorwayOpen = true;
                    foreach (Collider2D h in Physics2D.OverlapPointAll(new Vector2(506.5f, 500f)))
                    {
                        if (h == wallCol) eastDoorwayOpen = false;
                    }
                    Assert(wallCol != null && wallCol.enabled && northWallBlocked && eastDoorwayOpen,
                        "StrategyA_RotatedRoom_Physics2D_TilemapColliderMatchesRotatedWallsAndDoorways",
                        $"northWallBlocked={northWallBlocked}, eastDoorwayOpen={eastDoorwayOpen}");

                    // 10. Verify DeadEndDoorHandler on rotated real room inherits URP 2D lit wall material and fills 1x2m vertical opening
                    Sprite deliveredWallSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Tiles/Wall_DeadEnd_Flat.png");
                    DoorMarker eastDoorMarker = physPiece.GetDoorFacing(DoorDirection.East);
                    ExplorationDoor eastExpDoor = eastDoorMarker != null ? eastDoorMarker.GetComponent<ExplorationDoor>() : null;
                    if (eastExpDoor == null && eastDoorMarker != null)
                        eastExpDoor = eastDoorMarker.gameObject.AddComponent<ExplorationDoor>();
                    eastExpDoor.Configure(DoorDirection.East, null);
                    DeadEndDoorHandler deadEnd = eastExpDoor.gameObject.AddComponent<DeadEndDoorHandler>();
                    deadEnd.ConvertToSolidWall(deliveredWallSprite);
                    Physics2D.SyncTransforms();

                    SpriteRenderer brickSr = eastExpDoor.transform.Find("Blocker/BrickWallVisual")?.GetComponent<SpriteRenderer>();
                    TilemapRenderer wallRenderer = physRoom.transform.Find("Grid/Tilemap_Walls")?.GetComponent<TilemapRenderer>();
                    Assert(brickSr != null && wallRenderer != null &&
                           brickSr.sharedMaterial == wallRenderer.sharedMaterial &&
                           Vector2.Distance(brickSr.bounds.size, new Vector2(1f, 2f)) < 0.01f,
                        "DeadEndWall_RotatedRealRoom_InheritsLitWallMaterialAndFills1x2Opening",
                        $"mat={brickSr?.sharedMaterial?.name}, wallMat={wallRenderer?.sharedMaterial?.name}, size={brickSr?.bounds.size}");
                }
                finally
                {
                    DestroyImmediate(physRoom);
                }
            }
        }

        private void Test_VisualOverhaul_Lighting_PreviewCamera_Backdrop_Packs_And_Storytelling()
        {
            // 1. All 11 RoomDataSO assets point to 11 distinct room prefabs with non-empty lore descriptions
            string[] all11RoomData = new[]
            {
                "RoomData_Foyer", "RoomData_Study", "RoomData_Library", "RoomData_Kitchen",
                "RoomData_Conservatory", "RoomData_Attic", "RoomData_Armory",
                "RoomData_WineCellar", "RoomData_Laboratory", "RoomData_Crypt", "RoomData_MirrorRoom"
            };
            HashSet<GameObject> uniqueRoomPrefabs = new HashSet<GameObject>();
            foreach (string soName in all11RoomData)
            {
                RoomDataSO data = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>($"Assets/_Game/Data/Rooms/{soName}.asset");
                Assert(data != null && data.roomPrefab != null && !string.IsNullOrWhiteSpace(data.description),
                    $"Overhaul_{soName}_HasPrefabAndLore");
                if (data != null && data.roomPrefab != null)
                    uniqueRoomPrefabs.Add(data.roomPrefab);
            }
            Assert(uniqueRoomPrefabs.Count == 11, "Overhaul_All11RoomDataSO_PointTo11DistinctPrefabs", $"unique={uniqueRoomPrefabs.Count}");

            // 2. Room_Study & Room_Conservatory & Room_Attic clean identities
            GameObject studyPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Study.prefab");
            GameObject consPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab");
            GameObject atticPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Attic.prefab");
            Assert(studyPrefab != null && studyPrefab.transform.Find("Props/Prop_Detective_Corkboard") != null &&
                   studyPrefab.transform.Find("Props/Prop_Vault_SafeDoor") != null,
                "Overhaul_RoomStudy_HasCorkboardAndSafeDoor");
            Assert(consPrefab != null && consPrefab.transform.Find("Props/Prop_Conservatory_Fountain") != null &&
                   consPrefab.transform.Find("Props/Prop_Detective_Corkboard") == null &&
                   consPrefab.transform.Find("Props/Prop_Study_Desk") == null &&
                   consPrefab.GetComponentInChildren<ToxicFlowerHazard>(true) != null,
                "Overhaul_RoomConservatory_PureGreenhouseWithFountainAndToxicFlowers");
            Assert(atticPrefab != null && atticPrefab.transform.Find("Props/Prop_Attic_WoodBeams") != null &&
                   atticPrefab.transform.Find("Props/Prop_Vault_SafeDoor") == null,
                "Overhaul_RoomAttic_TrueDustyAtticNoVaultSafeDoor");

            // 3. Baked Light2Ds on fire/light/magic prop prefabs
            string[] litProps = new[]
            {
                "Prop_Stone_Fireplace", "Prop_WroughtIron_Chandelier", "Prop_CastIronStove",
                "Prop_Bubbling_Alembic", "Prop_Cyan_Crystal", "Prop_Green_Flame_Shrine",
                "Prop_Gothic_Portal", "Prop_Haunted_Mirror", "Prop_Pentagram_Circle",
                "Prop_Anim_WallTorch", "Prop_Anim_Brazier_Large", "Prop_Anim_Candles",
                "Prop_Conservatory_Fountain", "Prop_Lich_Statue", "Prop_Purple_Crystal",
                "Prop_Anim_VoidCrystal", "Prop_Gothic_ArchedWindow"
            };
            int validLitProps = 0;
            foreach (string lp in litProps)
            {
                GameObject p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Props/{lp}.prefab");
                Light2D l = p != null ? p.GetComponentInChildren<Light2D>(true) : null;
                if (l != null && l.intensity > 0f && l.pointLightOuterRadius > 1.5f)
                    validLitProps++;
            }
            Assert(validLitProps == litProps.Length, "Overhaul_AllFireLightMagicProps_HaveBakedLight2D",
                $"lit={validLitProps}/{litProps.Length}");

            // 4. CandleLight m_ApplyToSortingLayers fixed on Room_WineCellar & Trap_Chandelier (all 6 sorting layers)
            int expectedLayerCount = SortingLayer.layers.Length;
            foreach (string path in new[] { "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab", "Assets/_Game/Prefabs/Trap_Chandelier.prefab" })
            {
                GameObject pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Light2D candle = null;
                if (pf != null)
                {
                    foreach (Light2D l in pf.GetComponentsInChildren<Light2D>(true))
                    {
                        if (l.gameObject.name == "CandleLight") { candle = l; break; }
                    }
                }
                int layerArrLen = 0;
                if (candle != null)
                {
                    UnityEditor.SerializedObject so = new UnityEditor.SerializedObject(candle);
                    UnityEditor.SerializedProperty prop = so.FindProperty("m_ApplyToSortingLayers");
                    layerArrLen = prop != null && prop.isArray ? prop.arraySize : 0;
                }
                Assert(candle != null && layerArrLen == expectedLayerCount,
                    $"Overhaul_CandleLight_AllSortingLayersFixed_{System.IO.Path.GetFileNameWithoutExtension(path)}",
                    $"layers={layerArrLen}, expected={expectedLayerCount}");
            }

            // 5. DefaultVolumeProfile has active Bloom & Vignette
            VolumeProfile vol = UnityEditor.AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
            bool bloomOk = vol != null && vol.TryGet<Bloom>(out Bloom b) && b.active && b.intensity.value > 0.1f;
            bool vigOk = vol != null && vol.TryGet<Vignette>(out Vignette v) && v.active && v.intensity.value > 0.1f;
            Assert(bloomOk && vigOk, "Overhaul_DefaultVolumeProfile_BloomAndVignetteActive");

            // 6. Preview Camera focus & ortho zoom + RoomPiece preview illumination & validity tint
            GameObject camObj = new GameObject("Test_PreviewCamera");
            Camera testCam = camObj.AddComponent<Camera>();
            testCam.orthographic = true;
            testCam.orthographicSize = 8f;
            CameraFollow camFollow = camObj.AddComponent<CameraFollow>();
            GameObject playerTarget = new GameObject("Test_PreviewPlayer");
            playerTarget.transform.position = new Vector3(0f, 0f, 0f);
            camFollow.SetTarget(playerTarget.transform);
            camFollow.SetPreviewFocus(new Vector3(0f, 14f, 0f), 10.0f, 0.75f);
            Vector3 desired = camFollow.ComputeDesiredPosition();
            Assert(camFollow.IsPreviewFocusActive && Mathf.Abs(desired.y - 10.5f) < 0.01f &&
                   Mathf.Approximately(camFollow.CurrentTargetOrthoSize, 10.0f),
                "Overhaul_PreviewCamera_Blends75Room25PlayerAndZoomsOutTo10",
                $"desired={desired}, targetOrtho={camFollow.CurrentTargetOrthoSize}");
            camFollow.ClearPreviewFocus();
            Assert(!camFollow.IsPreviewFocusActive && Mathf.Approximately(camFollow.CurrentTargetOrthoSize, 8.0f),
                "Overhaul_PreviewCamera_ClearsBackToPlayerAndOrtho8");
            DestroyImmediate(playerTarget);
            DestroyImmediate(camObj);

            GameObject prevRoomObj = new GameObject("Test_PreviewTintRoom");
            RoomPiece prevPiece = prevRoomObj.AddComponent<RoomPiece>();
            GameObject prevGrid = new GameObject("Grid");
            prevGrid.transform.SetParent(prevRoomObj.transform, false);
            prevGrid.AddComponent<Grid>();
            GameObject prevWallsObj = new GameObject("Tilemap_Walls");
            prevWallsObj.transform.SetParent(prevGrid.transform, false);
            Tilemap prevWalls = prevWallsObj.AddComponent<Tilemap>();
            prevPiece.SetPreview(true);
            prevPiece.SetPreviewValidityTint(true);
            bool previewLightAllLayers = prevPiece.PreviewHighlightLight != null &&
                                         prevPiece.PreviewHighlightLight.targetSortingLayers != null &&
                                         prevPiece.PreviewHighlightLight.targetSortingLayers.Length == SortingLayer.layers.Length;
            bool validTintOk = prevPiece.PreviewHighlightLight != null &&
                               prevWalls.color.g >= prevWalls.color.r &&
                               Mathf.Approximately(prevWalls.color.a, 0.45f);
            prevPiece.SetPreviewValidityTint(false);
            bool invalidTintOk = prevWalls.color.r > prevWalls.color.g + 0.3f &&
                                 Mathf.Approximately(prevWalls.color.a, 0.45f);
            prevPiece.SetPreview(false);
            bool cleanupOk = prevPiece.PreviewHighlightLight == null && Mathf.Approximately(prevWalls.color.a, 1f);
            Assert(validTintOk && invalidTintOk && cleanupOk && previewLightAllLayers,
                "Overhaul_RoomPiece_PreviewLightAllSortingLayersAndValidityTintLifecycle",
                $"valid={validTintOk}, invalid={invalidTintOk}, clean={cleanupOk}, allLayers={previewLightAllLayers}");
            DestroyImmediate(prevRoomObj);

            // 7. GothicBackdropController initializes 3 unlit layers below Floor, anchors to starting room, and keeps even-tile sizes across zoom
            GameObject bgHost = new GameObject("Test_GothicBackdrop");
            GameObject bgCamObj = new GameObject("Test_BackdropCam");
            Camera bgCam = bgCamObj.AddComponent<Camera>();
            bgCam.orthographic = true;
            bgCam.aspect = 16f / 9f;
            bgCam.tag = "MainCamera";
            GothicBackdropController backdrop = bgHost.AddComponent<GothicBackdropController>();
            backdrop.InitializeBackdrop();
            backdrop.AnchorGridToRoomCenter(new Vector2(-9.5f, -2.5f));
            bool anchorOk = Mathf.Abs(backdrop.RoomGridOriginOffset.x - 11.5f) < 0.01f &&
                            Mathf.Abs(backdrop.RoomGridOriginOffset.y - 4.5f) < 0.01f;
            bool evenSizesAcrossZoom = true;
            foreach (float ortho in new[] { 8.0f, 8.6f, 9.2f, 10.0f })
            {
                bgCam.orthographicSize = ortho;
                backdrop.SyncToCamera(0f);
                int gtx = Mathf.RoundToInt(backdrop.GridRenderer.size.x / 14f);
                int gty = Mathf.RoundToInt(backdrop.GridRenderer.size.y / 14f);
                int mtx = Mathf.RoundToInt(backdrop.MistRenderer.size.x / 10f);
                int mty = Mathf.RoundToInt(backdrop.MistRenderer.size.y / 10f);
                if ((gtx & 1) != 0 || (gty & 1) != 0 || (mtx & 1) != 0 || (mty & 1) != 0)
                    evenSizesAcrossZoom = false;
            }
            SpriteRenderer[] bgRenderers = bgHost.GetComponentsInChildren<SpriteRenderer>(true);
            Assert(backdrop.IsInitialized && bgRenderers.Length == 3 &&
                   bgRenderers[0].sortingLayerName == "Default" && bgRenderers[0].sortingOrder < 0 &&
                   anchorOk && evenSizesAcrossZoom,
                "Overhaul_GothicBackdrop_3UnlitLayers_RoomAnchor_EvenZoomSizes",
                $"count={bgRenderers.Length}, anchor={anchorOk}, evenZoom={evenSizesAcrossZoom}");
            DestroyImmediate(bgCamObj);
            DestroyImmediate(bgHost);

            // 8. Special room assets: Spectral Scholar, Moonlit Window, WineCellar 5-frame Lever, MirrorPortalFinale, FloorSpikeTrap
            GameObject libPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Library.prefab");
            Transform clueVis = libPf != null ? libPf.transform.Find("LibraryBookcase_Trigger/ClueVisual") : null;
            SpriteFrameAnimator scholarAnim = clueVis != null ? clueVis.GetComponent<SpriteFrameAnimator>() : null;
            Transform moonWindowVis = libPf != null ? libPf.transform.Find("Light_Moonlight_Window/WindowVisual") : null;
            Assert(scholarAnim != null && scholarAnim.Frames != null && scholarAnim.Frames.Length == 11 &&
                   moonWindowVis != null && moonWindowVis.GetComponent<SpriteRenderer>()?.sprite != null,
                "Overhaul_Library_SpectralScholar11FramesAndVisibleMoonlitWindow");

            GameObject cellarPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
            WineCellarTrap cellarTrap = cellarPf != null ? cellarPf.GetComponentInChildren<WineCellarTrap>(true) : null;
            int leverFrameCount = 0;
            if (cellarTrap != null)
            {
                UnityEditor.SerializedObject soTrap = new UnityEditor.SerializedObject(cellarTrap);
                UnityEditor.SerializedProperty lfProp = soTrap.FindProperty("leverFrames");
                leverFrameCount = lfProp != null && lfProp.isArray ? lfProp.arraySize : 0;
            }
            Assert(leverFrameCount == 5, "Overhaul_WineCellar_5FrameWallLeverWired", $"frames={leverFrameCount}");

            // 8b. WineCellar rotated 0/90/180/270 keeps Lever co-located with LeverInteractionZone AND upright, plus 5-frame pull/reset
            if (cellarPf != null)
            {
                GameObject cellarInst = Instantiate(cellarPf, new Vector3(300f, 300f, 0f), Quaternion.identity);
                try
                {
                    RoomPiece cellarPiece = cellarInst.GetComponent<RoomPiece>();
                    WineCellarTrap instTrap = cellarInst.GetComponentInChildren<WineCellarTrap>(true);
                    UnityEditor.SerializedObject soInstTrap = new UnityEditor.SerializedObject(instTrap);
                    Transform levTr = soInstTrap.FindProperty("leverHandle").objectReferenceValue as Transform;
                    BoxCollider2D levZone = soInstTrap.FindProperty("leverInteractionZone").objectReferenceValue as BoxCollider2D;
                    SpriteRenderer levSr = soInstTrap.FindProperty("leverRenderer").objectReferenceValue as SpriteRenderer;
                    Sprite firstFrame = soInstTrap.FindProperty("leverFrames").GetArrayElementAtIndex(0).objectReferenceValue as Sprite;
                    Sprite lastFrame = soInstTrap.FindProperty("leverFrames").GetArrayElementAtIndex(4).objectReferenceValue as Sprite;

                    bool leverSyncedAllRotations = levTr != null && levZone != null;
                    for (int r = 0; r < 4 && leverSyncedAllRotations; r++)
                    {
                        float d = Vector3.Distance(levTr.position, levZone.transform.position);
                        float ang = Mathf.Abs(Mathf.DeltaAngle(0f, levTr.eulerAngles.z));
                        if (d > 0.05f || ang > 0.5f)
                            leverSyncedAllRotations = false;
                        cellarPiece.Rotate90Clockwise();
                    }
                    Assert(leverSyncedAllRotations, "Overhaul_WineCellar_RotatedRoom_LeverCoLocatedWithTriggerAndUpright");

                    // Pull & reset 5-frame lever visual
                    GameObject testPlayer = new GameObject("Test_CellarPlayer");
                    testPlayer.transform.position = levZone.transform.position;
                    testPlayer.AddComponent<BoxCollider2D>();
                    PlayerStats ps = testPlayer.AddComponent<PlayerStats>();
                    ps.ResetStats();
                    PlayerRoomTracker pt = testPlayer.AddComponent<PlayerRoomTracker>();
                    pt.SetCurrentRoom(cellarPiece.GetRoomZone());

                    BoxCollider2D trapZone = soInstTrap.FindProperty("maniacTrapZone").objectReferenceValue as BoxCollider2D;
                    GameObject testManiac = new GameObject("Test_CellarManiac");
                    testManiac.transform.position = trapZone.transform.position;
                    testManiac.AddComponent<BoxCollider2D>();
                    MonsterStats ms = testManiac.AddComponent<MonsterStats>();
                    ms.Configure(MonsterType.Maniac, 3, 2, 0, true, 1);
                    ms.SetCurrentRoom(cellarPiece.GetRoomZone());
                    Physics2D.SyncTransforms();

                    bool pulled = instTrap.CheckAndTriggerTrapImmediate(pt, ms);
                    bool pulledFrameOk = pulled && levSr != null && levSr.sprite == lastFrame;
                    instTrap.ResetTrap();
                    bool resetFrameOk = !instTrap.IsTriggered && levSr != null && levSr.sprite == firstFrame;
                    Assert(pulledFrameOk && resetFrameOk, "Overhaul_WineCellar_5FrameLeverPullAndResetVisuals",
                        $"pulled={pulled}, pulledSprite={levSr?.sprite?.name}, resetOk={resetFrameOk}");

                    DestroyImmediate(testManiac);
                    DestroyImmediate(testPlayer);
                }
                finally
                {
                    DestroyImmediate(cellarInst);
                }
            }

            GameObject mirrorPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab");
            MirrorRoomRitual mirrorRitual = mirrorPf != null ? mirrorPf.GetComponentInChildren<MirrorRoomRitual>(true) : null;
            ParticleSystemRenderer portalPsr = mirrorPf != null ? mirrorPf.transform.Find("MirrorPortalFinale/PortalSwirlParticles")?.GetComponent<ParticleSystemRenderer>() : null;
            SpriteRenderer portalVortexSr = mirrorPf != null ? mirrorPf.transform.Find("MirrorPortalFinale/PortalPurpleVortex")?.GetComponent<SpriteRenderer>() : null;
            Assert(mirrorPf != null && mirrorPf.transform.Find("Props/Prop_Lich_Statue") != null &&
                   mirrorPf.transform.Find("MirrorPortalFinale/PortalArchDoor") != null &&
                   mirrorRitual != null && mirrorRitual.HasPortalFinaleVisual &&
                   portalPsr != null && portalPsr.sharedMaterial != null && portalPsr.sharedMaterial.mainTexture != null &&
                   portalVortexSr != null && portalVortexSr.sharedMaterial != null &&
                   portalVortexSr.sharedMaterial.shader.name.IndexOf("Unlit", StringComparison.OrdinalIgnoreCase) >= 0,
                "Overhaul_MirrorRoom_LichStatue_PortalFinale_PersistentUnlitAndParticleMaterials",
                $"psMat={portalPsr?.sharedMaterial?.name}, vortexShader={portalVortexSr?.sharedMaterial?.shader?.name}");

            // 8c. All 11 rooms across all rotations: NO wall-mounted window/door/alcove/portal overlaps any open DoorMarker!
            string[] all11RoomPrefabs = new[]
            {
                "Room_Foyer", "Room_Study", "Room_Library", "Room_Kitchen", "Room_Conservatory",
                "Room_Attic", "Room_Armory", "Room_WineCellar", "Room_Laboratory", "Room_Crypt", "Room_MirrorRoom"
            };
            string[] wallAccentNames = new[]
            {
                "Prop_Gothic_ArchedWindow", "Prop_Interior_ArchedDoor", "Prop_Dungeon_IronDoor",
                "Prop_Dungeon_Alcove", "WindowVisual", "PortalArchDoor"
            };
            foreach (string rpName in all11RoomPrefabs)
            {
                GameObject rpPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Rooms/{rpName}.prefab");
                if (rpPf == null) continue;
                GameObject rpInst = Instantiate(rpPf, new Vector3(600f, 600f, 0f), Quaternion.identity);
                try
                {
                    RoomPiece rpPiece = rpInst.GetComponent<RoomPiece>();
                    int maxRot = rpName == "Room_Foyer" ? 1 : 4;
                    bool accentsClearDoors = true;
                    string clashDetail = "";
                    for (int r = 0; r < maxRot; r++)
                    {
                        DoorMarker[] dms = rpInst.GetComponentsInChildren<DoorMarker>(true);
                        foreach (Transform t in rpInst.GetComponentsInChildren<Transform>(true))
                        {
                            bool isAccent = false;
                            foreach (string an in wallAccentNames)
                            {
                                if (t.name.Equals(an, StringComparison.OrdinalIgnoreCase)) { isAccent = true; break; }
                            }
                            if (!isAccent) continue;

                            foreach (DoorMarker dm in dms)
                            {
                                if (dm == null || !dm.HasDoor) continue;
                                float dist = Vector2.Distance(t.position, dm.transform.position);
                                if (dist < 2.15f)
                                {
                                    accentsClearDoors = false;
                                    clashDetail = $"{t.name} at {t.position} is {dist:F2}m from {dm.name} at rot={r * 90}";
                                }
                            }
                        }
                        if (r + 1 < maxRot) rpPiece.Rotate90Clockwise();
                    }
                    Assert(accentsClearDoors, $"Overhaul_{rpName}_WallAccentsClearOpenDoorwaysAllOrientations", clashDetail);
                }
                finally
                {
                    DestroyImmediate(rpInst);
                }
            }

            GameObject spikePf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Props/Prop_Floor_SpikeTrap.prefab");
            FloorSpikeTrapVisual spikeVis = spikePf != null ? spikePf.GetComponent<FloorSpikeTrapVisual>() : null;
            Assert(spikeVis != null && spikeVis.StageCount == 5 && spikeVis.CurrentStage == 0,
                "Overhaul_FloorSpikeTrap_5StagesReadyAtStage0");

            // 9. ItemPickup 5-frame Treasure Chest: opens & stays behind, rejects double pickup
            GameObject pistolPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Items/Pistol.prefab");
            if (pistolPf != null)
            {
                GameObject chestInst = Instantiate(pistolPf);
                ItemPickup chestPickup = chestInst.GetComponent<ItemPickup>();
                InventoryManager prevInv = InventoryManager.Instance;
                GameObject tempInvObj = new GameObject("Test_ChestInv");
                InventoryManager tempInv = tempInvObj.AddComponent<InventoryManager>();
                tempInv.ResetInventory();
                InventoryManager.SetInstance(tempInv);
                try
                {
                    Assert(chestPickup != null && chestPickup.ChestRenderer != null &&
                           chestPickup.ChestFrames != null && chestPickup.ChestFrames.Length == 5,
                        "Overhaul_ItemPickup_Has5FrameChestVisual");
                    chestPickup.Pickup();
                    int countAfterFirst = tempInv.ItemCount;
                    chestPickup.Pickup(); // double pickup must be ignored
                    Assert(chestInst != null && chestPickup.IsCollected &&
                           countAfterFirst == 1 && tempInv.ItemCount == 1 &&
                           !chestInst.GetComponent<Collider2D>().enabled &&
                           chestPickup.ChestRenderer.sprite == chestPickup.ChestFrames[4],
                        "Overhaul_ItemPickup_ChestOpensStaysBehindAndBlocksDoublePickup");
                }
                finally
                {
                    InventoryManager.SetInstance(prevInv);
                    DestroyImmediate(tempInvObj);
                    if (chestInst != null) DestroyImmediate(chestInst);
                }
            }

            // 10. ToxicFlowerHazard: -1 Speed once per turn, rejects duplicate same-turn, clamps at 0
            GameObject hazardObj = new GameObject("Test_ToxicFlower");
            hazardObj.AddComponent<BoxCollider2D>();
            ToxicFlowerHazard hazard = hazardObj.AddComponent<ToxicFlowerHazard>();
            GameObject hazardPlayer = new GameObject("Test_HazardPlayer");
            PlayerRoomTracker hazardTracker = hazardPlayer.AddComponent<PlayerRoomTracker>();
            hazardTracker.SetSpeedPoints(2);
            bool applied1 = hazard.TryApplyHazard(hazardTracker, turnOverride: 1);
            bool dupSameTurn = hazard.TryApplyHazard(hazardTracker, turnOverride: 1);
            bool appliedTurn2 = hazard.TryApplyHazard(hazardTracker, turnOverride: 2);
            bool clampedTurn3 = hazard.TryApplyHazard(hazardTracker, turnOverride: 3);
            Assert(applied1 && !dupSameTurn && appliedTurn2 && clampedTurn3 && hazardTracker.SpeedPoints == 0,
                "Overhaul_ToxicFlowerHazard_DeductsOncePerTurnAndClampsAtZero",
                $"a1={applied1}, dup={dupSameTurn}, a2={appliedTurn2}, spd={hazardTracker.SpeedPoints}");
            DestroyImmediate(hazardPlayer);
            DestroyImmediate(hazardObj);

            // 11. InspectableLoreProp [E] priority yielding + Room Lore Toast first-visit-only lifecycle
            GameObject loreHost = new GameObject("Test_LoreToastHost");
            UIManager testUi = loreHost.AddComponent<UIManager>();
            bool firstVisit = testUi.TryShowFirstVisitRoomLore("Study");
            bool secondVisit = testUi.TryShowFirstVisitRoomLore("Study");
            string capturedTitle = testUi.LastLoreToastTitle;
            string capturedBody = testUi.LastLoreToastBody;
            testUi.ResetForNewRun();
            bool afterReset = testUi.TryShowFirstVisitRoomLore("Study");
            Assert(firstVisit && !secondVisit && afterReset &&
                   capturedTitle == "PHÒNG LÀM VIỆC" && !string.IsNullOrEmpty(capturedBody),
                "Overhaul_RoomLoreToast_ShowsOncePerVisitAndResetsOnNewRun",
                $"title={capturedTitle}");
            DestroyImmediate(loreHost);

            // 11b. InspectableLoreProp yields to MirrorRoomRitual during Ghost Haunt when player carries 3 items, succeeds with < 3 items
            if (mirrorPf != null)
            {
                GameObject mInst = Instantiate(mirrorPf, new Vector3(700f, 700f, 0f), Quaternion.identity);
                InventoryManager prevInv = InventoryManager.Instance;
                GameManager prevGmLore = GameManager.Instance;
                GameObject tempGmLoreObj = prevGmLore == null ? new GameObject("Test_LoreYieldGM") : null;
                GameManager activeGmLore = prevGmLore != null ? prevGmLore : tempGmLoreObj.AddComponent<GameManager>();
                if (tempGmLoreObj != null) GameManager.SetInstance(activeGmLore);
                ScenarioManager prevScenLore = ScenarioManager.Instance;
                GameObject tempScenLoreObj = prevScenLore == null ? new GameObject("Test_LoreYieldScen") : null;
                ScenarioManager activeScenLore = prevScenLore != null ? prevScenLore : tempScenLoreObj.AddComponent<ScenarioManager>();
                if (tempScenLoreObj != null) ScenarioManager.SetInstance(activeScenLore);

                GameObject invObj = new GameObject("Test_LoreYieldInv");
                InventoryManager inv = invObj.AddComponent<InventoryManager>();
                inv.ResetInventory();
                InventoryManager.SetInstance(inv);
                GameObject pObj = new GameObject("Test_LoreYieldPlayer");
                PlayerRoomTracker pTracker = pObj.AddComponent<PlayerRoomTracker>();
                try
                {
                    RoomZone mZone = mInst.GetComponent<RoomPiece>().GetRoomZone();
                    pTracker.SetCurrentRoom(mZone);
                    activeGmLore.ResetForNewRun();
                    activeScenLore.ResetScenarios();
                    activeScenLore.TriggerHaunt(ScenarioType.Ghost, mZone);
                    activeGmLore.SetGamePhase(GamePhase.Haunt);

                    InspectableLoreProp lichLore = mInst.GetComponentInChildren<InspectableLoreProp>(true);
                    pObj.transform.position = lichLore.transform.position + new Vector3(0.4f, 0f, 0f);

                    QuestJournalManager prevQjmLore = QuestJournalManager.Instance;
                    GameObject tempQjmLoreObj = new GameObject("Test_QJM_LoreYield");
                    QuestJournalManager loreQjm = tempQjmLoreObj.AddComponent<QuestJournalManager>();
                    QuestJournalManager.SetInstance(loreQjm);
                    loreQjm.ResetForNewRun();
                    loreQjm.RecordLibraryClue(LibraryClue.ClueText);
                    try
                    {
                        // With 0 items (< 3), lore inspect succeeds
                        bool inspectedWithoutRelics = lichLore.TryInspect(pTracker);

                        // With LibraryClue + 3 items during Ghost Haunt (ready to banish Ghost), lore inspect MUST yield to MirrorRoomRitual!
                        inv.AddItem(new ItemData { itemId = "r1", itemName = "Pistol", itemType = ItemType.Gun });
                        inv.AddItem(new ItemData { itemId = "r2", itemName = "Armor", itemType = ItemType.Armor });
                        inv.AddItem(new ItemData { itemId = "r3", itemName = "Shoes", itemType = ItemType.Shoes });
                        bool yieldedWith3Relics = !lichLore.TryInspect(pTracker);

                        Assert(inspectedWithoutRelics && yieldedWith3Relics,
                            "Overhaul_InspectableLoreProp_YieldsToMirrorRoomRitualAt3Items",
                            $"under3={inspectedWithoutRelics}, yieldedAt3={yieldedWith3Relics}");
                    }
                    finally
                    {
                        DestroyImmediate(tempQjmLoreObj);
                        QuestJournalManager.SetInstance(prevQjmLore);
                    }
                }
                finally
                {
                    InventoryManager.SetInstance(prevInv);
                    if (tempScenLoreObj != null)
                    {
                        DestroyImmediate(tempScenLoreObj);
                        ScenarioManager.SetInstance(prevScenLore);
                    }
                    if (tempGmLoreObj != null)
                    {
                        DestroyImmediate(tempGmLoreObj);
                        GameManager.SetInstance(prevGmLore);
                    }
                    DestroyImmediate(pObj);
                    DestroyImmediate(invObj);
                    DestroyImmediate(mInst);
                }
            }

            // 12. Game.unity & GhostScenario.unity scene hygiene (Obsidian BG, PostProcessing, Backdrop, 10-card deck, 11-room Lore Catalog)
            foreach (string scenePath in new[] { "Assets/_Game/Scenes/Game.unity", "Assets/_Game/Scenes/GhostScenario.unity" })
            {
                var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                try
                {
                    Camera scCam = null;
                    GothicBackdropController scBackdrop = null;
                    RoomPlacementManager scRpm = null;
                    UIManager scUi = null;
                    foreach (GameObject rootObj in sc.GetRootGameObjects())
                    {
                        if (scCam == null) scCam = rootObj.GetComponentInChildren<Camera>(true);
                        if (scBackdrop == null) scBackdrop = rootObj.GetComponentInChildren<GothicBackdropController>(true);
                        if (scRpm == null) scRpm = rootObj.GetComponentInChildren<RoomPlacementManager>(true);
                        if (scUi == null) scUi = rootObj.GetComponentInChildren<UIManager>(true);
                    }
                    UniversalAdditionalCameraData camData = scCam != null ? scCam.GetComponent<UniversalAdditionalCameraData>() : null;
                    string scName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
                    Assert(scCam != null && scCam.backgroundColor.b < 0.12f && scCam.backgroundColor.r < 0.08f,
                        $"Overhaul_{scName}_CameraBackgroundIsObsidian",
                        $"bg={scCam?.backgroundColor}");
                    Assert(camData != null && camData.renderPostProcessing,
                        $"Overhaul_{scName}_CameraPostProcessingEnabled");
                    Assert(scBackdrop != null, $"Overhaul_{scName}_HasGothicBackdropController");

                    if (scUi != null)
                    {
                        UnityEditor.SerializedObject soScUi = new UnityEditor.SerializedObject(scUi);
                        int loreCount = soScUi.FindProperty("roomLoreCatalog").arraySize;
                        Assert(loreCount == 11, $"Overhaul_{scName}_UIManagerHas11RoomLoreCatalog", $"count={loreCount}");
                    }

                    if (scName == "Game" && scRpm != null)
                    {
                        UnityEditor.SerializedObject soRpm = new UnityEditor.SerializedObject(scRpm);
                        int maxR = soRpm.FindProperty("maxTotalRooms").intValue;
                        int deckSize = soRpm.FindProperty("roomDeck").arraySize;
                        Assert(maxR == 11 && deckSize == 10, "Overhaul_GameScene_10CardDeckAnd11MaxRooms",
                            $"maxTotalRooms={maxR}, deckSize={deckSize}");
                    }
                }
                finally
                {
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc, true);
                }
            }
        }

        private void Test_VietnameseOverhaul_AllNewFeatures()
        {
            // =================================================================
            // 1. VT323 VIETNAMESE PIXEL FONT (GUID PRESERVED & 0 MISSING GLYPHS)
            // =================================================================
            const string fontPath = "Assets/_Game/Art/Fonts/PixelGothic_SDF.asset";
            string fontGuid = UnityEditor.AssetDatabase.AssetPathToGUID(fontPath);
            TMP_FontAsset pixelFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            Assert(fontGuid == "e8ca5fee5e0cb314483dd44e2297a00c",
                "VnOverhaul_PixelFont_PreservesGuid", $"guid={fontGuid}");
            Assert(pixelFont != null &&
                   !string.IsNullOrEmpty(pixelFont.faceInfo.familyName) &&
                   pixelFont.faceInfo.familyName.IndexOf("VT323", StringComparison.OrdinalIgnoreCase) >= 0,
                "VnOverhaul_PixelFont_UsesVT323", $"family={pixelFont?.faceInfo.familyName}");

            const string allVietnameseChars =
                "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
                "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
                "ỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ∞";
            int missingGlyphs = 0;
            if (pixelFont != null)
            {
                foreach (char ch in allVietnameseChars)
                {
                    if (!pixelFont.HasCharacter(ch, false, false))
                        missingGlyphs++;
                }
            }
            Assert(pixelFont != null && missingGlyphs == 0,
                "VnOverhaul_PixelFont_ZeroMissingVietnameseGlyphsAndInfinity",
                $"missing={missingGlyphs}");

            // =================================================================
            // 2. 7 BETRAYAL ROOM EVENTS (1-TIME/RUN, HARDCORE DEATH, CRYPT SPIKES, WINE CELLAR [E])
            // =================================================================
            Assert(RoomEventCatalog.AllEvents.Count == 7,
                "VnOverhaul_RoomEvents_Exactly7Rooms", $"count={RoomEventCatalog.AllEvents.Count}");
            Assert(!RoomEventCatalog.IsEventRoom("Foyer") &&
                   !RoomEventCatalog.IsEventRoom("Armory") &&
                   !RoomEventCatalog.IsEventRoom("Attic") &&
                   !RoomEventCatalog.IsEventRoom("Laboratory"),
                "VnOverhaul_RoomEvents_ExcludesFoyerAnd3ItemRooms");

            string[] eventRoomPrefabs = { "Library", "Study", "Kitchen", "Conservatory", "WineCellar", "Crypt", "MirrorRoom" };
            int prefabsWithInteractable = 0;
            foreach (string erp in eventRoomPrefabs)
            {
                GameObject pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Rooms/Room_{erp}.prefab");
                if (pf != null && pf.GetComponentInChildren<RoomEventInteractable>(true) != null)
                    prefabsWithInteractable++;
            }
            Assert(prefabsWithInteractable == 7,
                "VnOverhaul_All7EventRoomPrefabs_HaveRoomEventInteractable",
                $"found={prefabsWithInteractable}/7");

            GameObject evtHost = new GameObject("Test_VnOverhaul_RoomEvents");
            RoomEventManager prevRem = RoomEventManager.Instance;
            QuestJournalManager prevQjm = QuestJournalManager.Instance;
            GameManager prevGm = GameManager.Instance;
            try
            {
                RoomEventManager rem = evtHost.AddComponent<RoomEventManager>();
                RoomEventManager.SetInstance(rem);
                QuestJournalManager qjm = evtHost.AddComponent<QuestJournalManager>();
                QuestJournalManager.SetInstance(qjm);
                GameManager gm = evtHost.AddComponent<GameManager>();
                GameManager.SetInstance(gm);

                GameObject pObj = new GameObject("Test_HardcorePlayer");
                pObj.transform.SetParent(evtHost.transform, false);
                PlayerStats pStats = pObj.AddComponent<PlayerStats>();
                pStats.ResetStats();
                gm.ResetForNewRun(); // Phase = Exploration, binds OnPlayerDied

                // High roll (>= 4) in Study -> +1 Sanity, recorded in QuestJournalManager, cannot trigger twice
                RoomEventOutcomeResult studyRes = rem.ResolveRoomEventImmediate("Study", null, pStats, forcedTotal: 4);
                Assert(studyRes.tier == RoomEventTier.High && pStats.Sanity == 4 &&
                       rem.IsEventCompleted("Study") && qjm.StoryEntries.Count == 1,
                    "VnOverhaul_RoomEvent_StudyHighRollGrantsSanityAndLogsJournal");

                RoomEventOutcomeResult studyDup = rem.ResolveRoomEventImmediate("Study", null, pStats, forcedTotal: 0);
                Assert(string.IsNullOrEmpty(studyDup.roomKey) && pStats.Sanity == 4,
                    "VnOverhaul_RoomEvent_CannotTriggerTwiceInSameRun");

                // Mid roll (== 3) in Kitchen -> 0 stat change
                int mightBeforeMid = pStats.Might;
                RoomEventOutcomeResult kitchenRes = rem.ResolveRoomEventImmediate("Kitchen", null, pStats, forcedTotal: 3);
                Assert(kitchenRes.tier == RoomEventTier.Mid && pStats.Might == mightBeforeMid,
                    "VnOverhaul_RoomEvent_MidRollIsNeutral");

                // Crypt low roll (<= 2) -> Triggers 5-frame FloorSpikeTrapVisual AND -1 Might
                GameObject cryptPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab");
                GameObject cryptInst = Instantiate(cryptPf, new Vector3(800f, 800f, 0f), Quaternion.identity);
                cryptInst.transform.SetParent(evtHost.transform, false);
                FloorSpikeTrapVisual cryptSpike = cryptInst.GetComponentInChildren<FloorSpikeTrapVisual>(true);
                int mightBeforeCrypt = pStats.Might;
                RoomEventOutcomeResult cryptFail = rem.ResolveRoomEventImmediate("Crypt", cryptInst.GetComponent<RoomPiece>(), pStats, forcedTotal: 2);
                Assert(cryptFail.tier == RoomEventTier.Low && cryptFail.triggeredCryptSpikes &&
                       cryptSpike != null && cryptSpike.CurrentStage == 4 && pStats.Might == mightBeforeCrypt - 1,
                    "VnOverhaul_RoomEvent_CryptFailTriggers5StageSpikesAndMinus1Might",
                    $"stage={cryptSpike?.CurrentStage}, might={pStats.Might}");

                // Wine Cellar low roll -> -1 Speed; Hardcore Exploration Game Over when stat hits 0!
                pStats.TakeDamage(StatType.Speed, pStats.Speed - 1); // Speed == 1 during Exploration
                Assert(gm.CurrentPhase == GamePhase.Exploration && !gm.HasSetpoint && pStats.Speed == 1,
                    "VnOverhaul_HardcorePrecondition_ExplorationSpeed1NoSetpoint");
                rem.ResolveRoomEventImmediate("Wine Cellar", null, pStats, forcedTotal: 0);
                Assert(pStats.Speed == 0 && pStats.IsDead && gm.CurrentPhase == GamePhase.GameOver,
                    "VnOverhaul_RoomEvent_HardcoreZeroStatInExplorationTriggersGameOver",
                    $"spd={pStats.Speed}, dead={pStats.IsDead}, phase={gm.CurrentPhase}");

                // Wine Cellar [E] yield check: when Maniac is NOT in trap, CanTriggerTrapNow == false so event prop is NOT blocked!
                GameObject cellarPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
                GameObject cellarInst = Instantiate(cellarPf, new Vector3(900f, 900f, 0f), Quaternion.identity);
                cellarInst.transform.SetParent(evtHost.transform, false);
                WineCellarTrap cellarTrap = cellarInst.GetComponentInChildren<WineCellarTrap>(true);
                PlayerRoomTracker pTrack = pObj.AddComponent<PlayerRoomTracker>();
                pTrack.SetCurrentRoom(cellarInst.GetComponent<RoomPiece>().GetRoomZone());
                Assert(cellarTrap != null && !cellarTrap.CanTriggerTrapNow(pTrack),
                    "VnOverhaul_WineCellarTrap_CanTriggerTrapNowFalseWithoutManiac");
            }
            finally
            {
                DestroyImmediate(evtHost);
                RoomEventManager.SetInstance(prevRem);
                QuestJournalManager.SetInstance(prevQjm);
                GameManager.SetInstance(prevGm);
            }

            // =================================================================
            // 3. STRAIGHT-LINE RANGED SHOOTING (1-2 ROOMS), MANIAC PUSHBACK,
            //    BOSS MOVEMENT DICE (MANIAC 2 / GHOST 2 / MINION 1), AMBUSH DUEL
            // =================================================================
            GameObject combatHost = new GameObject("Test_VnOverhaul_RangedAndDice");
            MansionGraph prevGraph = MansionGraph.Instance;
            InventoryManager prevInv = InventoryManager.Instance;
            DiceCombatSystem prevCombat = DiceCombatSystem.Instance;
            GameManager prevGm2 = GameManager.Instance;
            try
            {
                MansionGraph g = combatHost.AddComponent<MansionGraph>();
                MansionGraph.SetInstance(g);
                InventoryManager inv = combatHost.AddComponent<InventoryManager>();
                InventoryManager.SetInstance(inv);
                inv.ResetInventory();
                inv.AddItem(new ItemData { itemId = "revolver", itemName = "Old Revolver", itemType = ItemType.Gun, ammo = 4, bonusDice = 1 });
                inv.AddItem(new ItemData { itemId = "armor", itemName = "Armor", itemType = ItemType.Armor, damageReduction = 1 });

                DiceCombatSystem dcs = combatHost.AddComponent<DiceCombatSystem>();
                DiceCombatSystem.SetInstance(dcs);
                GameManager gm = combatHost.AddComponent<GameManager>();
                GameManager.SetInstance(gm);
                gm.SetGamePhase(GamePhase.Haunt);

                RoomZone MakeRoom(string n, Vector2 pos)
                {
                    GameObject ro = new GameObject(n);
                    ro.transform.SetParent(combatHost.transform, false);
                    ro.transform.position = pos;
                    RoomZone rz = ro.AddComponent<RoomZone>();
                    rz.roomName = n;
                    g.RegisterRoom(rz);
                    return rz;
                }

                // Line: R0 (0,0) <-> R1 (14,0) <-> R2 (28,0) <-> R3 (42,0); Wall-blocked RWall (0,14) NOT connected; Diagonal RDiag (14,14) connected to R1
                RoomZone r0 = MakeRoom("Foyer", new Vector2(0, 0));
                RoomZone r1 = MakeRoom("Library", new Vector2(14, 0));
                RoomZone r2 = MakeRoom("Study", new Vector2(28, 0));
                RoomZone r3 = MakeRoom("Kitchen", new Vector2(42, 0));
                RoomZone rWall = MakeRoom("Crypt", new Vector2(0, 14));
                RoomZone rDiag = MakeRoom("Attic", new Vector2(14, 14));

                g.AddConnection(r0, r1);
                g.AddConnection(r1, r2);
                g.AddConnection(r2, r3);
                g.AddConnection(r1, rDiag);

                Assert(g.TryGetStraightLineOfSight(r0, r1, 2, out int d1, out _) && d1 == 1,
                    "VnOverhaul_RangedLOS_1RoomStraightConnected_True");
                Assert(g.TryGetStraightLineOfSight(r0, r2, 2, out int d2, out _) && d2 == 2,
                    "VnOverhaul_RangedLOS_2RoomsStraightConnected_True");
                Assert(!g.TryGetStraightLineOfSight(r0, r3, 2, out _, out _),
                    "VnOverhaul_RangedLOS_3RoomsAway_False");
                Assert(!g.TryGetStraightLineOfSight(r0, rWall, 2, out _, out _),
                    "VnOverhaul_RangedLOS_WallBlockedUnconnected_False");
                Assert(!g.TryGetStraightLineOfSight(r0, rDiag, 2, out _, out _),
                    "VnOverhaul_RangedLOS_DiagonalLShape_False");
                Assert(!g.TryGetStraightLineOfSight(r0, r0, 2, out _, out _),
                    "VnOverhaul_RangedLOS_SameRoom_False");

                // PlayerGunCombat ranged shooting & Maniac 0-damage pushback + 2-dice movement + Ambush duel
                GameObject pObj = new GameObject("Test_RangedPlayer");
                pObj.transform.SetParent(combatHost.transform, false);
                PlayerStats pStats = pObj.AddComponent<PlayerStats>();
                pStats.ResetStats();
                PlayerRoomTracker pTracker = pObj.AddComponent<PlayerRoomTracker>();
                pTracker.SetCurrentRoom(r0);
                PlayerGunCombat gunCombat = pObj.AddComponent<PlayerGunCombat>();

                GameObject maniacObj = new GameObject("Test_RangedManiac");
                maniacObj.transform.SetParent(combatHost.transform, false);
                MonsterStats maniac = maniacObj.AddComponent<MonsterStats>();
                maniac.Configure(MonsterType.Maniac, 4, 2, 0, true, 10);
                MonsterController maniacCtrl = maniacObj.AddComponent<MonsterController>();
                maniac.SetCurrentRoom(r2); // 2 rooms straight east!

                Assert(gunCombat.CanRangedShootBoss(out MonsterStats seenBoss, out int seenDist, g, inv) &&
                       seenBoss == maniac && seenDist == 2,
                    "VnOverhaul_PlayerGunCombat_DetectsBossAt2RoomsStraightLine");

                DuelResult maniacShot = dcs.ExecuteDuelWithRolls(pStats, maniac, pTracker, null, 5, 2, inv, g, usingGun: true, isRanged: true);
                Assert(maniacShot.isPlayerWinner && maniacShot.isRanged && maniacShot.damage == 0 && maniac.Health == 10 &&
                       maniacShot.pushedBackToRoom == r3,
                    "VnOverhaul_RangedShootManiac_ZeroDamageAndPushedBack",
                    $"dmg={maniacShot.damage}, hp={maniac.Health}, room={maniacShot.pushedBackToRoom?.roomName}");

                // Boss movement dice counts: Maniac = 3 dice, Ghost = 3 dice (balanced for [0,0,0,1,1,2])
                GameObject ghostObj = new GameObject("Test_DiceGhost");
                ghostObj.transform.SetParent(combatHost.transform, false);
                GhostController ghostCtrl = ghostObj.AddComponent<GhostController>();
                ghostCtrl.InitializeGhostStats();
                Assert(maniacCtrl.GetMovementDiceCount() == 3 && ghostCtrl.GetMovementDiceCount() == 3,
                    "VnOverhaul_BossMovementDice_Maniac3AndGhost3",
                    $"maniac={maniacCtrl.GetMovementDiceCount()}, ghost={ghostCtrl.GetMovementDiceCount()}");

                int mSteps = maniacCtrl.RollMovementSteps(out int[] mRolls);
                int gSteps = ghostCtrl.RollMovementSteps(out int[] gRolls);
                Assert(mRolls.Length == 3 && mSteps >= 1 && gRolls.Length == 3 && gSteps >= 1,
                    "VnOverhaul_BossMovementRoll_Rolls3DiceMinFloor1");

                // Boss Ambush Dice Duel with Armor reduction (-1):
                // New Boss formula: max(1, 1 + delta - armor) -> delta=2, armor=1 -> damage=2 -> Might=1
                if (maniac.IsStunned) maniac.TickStun();
                pStats.ResetStats(); // Might = 3
                maniac.SetCurrentRoom(r0);
                maniacCtrl.ExecuteTurn(pTracker, pStats, forcedMoveSteps: 0, forcedAmbushPlayerRoll: 1, forcedAmbushMonsterRoll: 3);
                Assert(maniacCtrl.LastAmbushResult.HasValue && maniacCtrl.LastAmbushResult.Value.isAmbush &&
                       maniacCtrl.LastAmbushResult.Value.damage == 2 && pStats.Might == 1,
                    "VnOverhaul_BossAmbushDiceDuel_AppliesBossFormulaWithArmor",
                    $"dmg={maniacCtrl.LastAmbushResult?.damage}, might={pStats.Might}");
                ItemPickup.ClearAllDroppedItems();
            }
            finally
            {
                DestroyImmediate(combatHost);
                MansionGraph.SetInstance(prevGraph);
                InventoryManager.SetInstance(prevInv);
                DiceCombatSystem.SetInstance(prevCombat);
                GameManager.SetInstance(prevGm2);
            }

            // =================================================================
            // 4. UI VIEWS: BOSS ARROW & BFS DISTANCE, 2.5D DICE TRAY, QUEST BOOK,
            //    BOSS-SPECIFIC VICTORY ARTWORK (HIDDEN ON LOSS), DISCOVERY DIALOGUE,
            //    11-COLOR MINIMAP & GHOSTSCENARIO 11-ROOM SYNC
            // =================================================================
            GameObject uiTestHost = new GameObject("Test_VnOverhaul_UIViews");
            MansionGraph prevGraphUi = MansionGraph.Instance;
            QuestJournalManager prevQjmUi = QuestJournalManager.Instance;
            GameManager prevGmUi = GameManager.Instance;
            try
            {
                Canvas testCanvas = uiTestHost.AddComponent<Canvas>();
                testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                MansionGraph g = uiTestHost.AddComponent<MansionGraph>();
                MansionGraph.SetInstance(g);
                QuestJournalManager qjm = uiTestHost.AddComponent<QuestJournalManager>();
                QuestJournalManager.SetInstance(qjm);
                GameManager gm = uiTestHost.AddComponent<GameManager>();
                GameManager.SetInstance(gm);
                gm.SetGamePhase(GamePhase.Haunt);

                // A. Blood-red arrow visibility logic & BFS room distance
                GameObject camObj = new GameObject("Test_ArrowCam");
                camObj.transform.SetParent(uiTestHost.transform, false);
                camObj.transform.position = new Vector3(0, 0, -10);
                Camera cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 8f;

                Assert(BossProximityIndicatorView.ShouldShowBossArrow(Vector3.zero, new Vector3(12f, 0f, 0f), cam, 8f),
                    "VnOverhaul_BossArrow_VisibleOutsideLanternRadius");
                Assert(!BossProximityIndicatorView.ShouldShowBossArrow(Vector3.zero, new Vector3(4f, 0f, 0f), cam, 8f),
                    "VnOverhaul_BossArrow_HiddenInsideLanternAndViewport");
                Assert(BossProximityIndicatorView.FormatRoomDistanceMessage(MonsterType.Maniac, 2).Contains("Kẻ Sát Nhân") &&
                       BossProximityIndicatorView.FormatRoomDistanceMessage(MonsterType.Maniac, 2).Contains("2 phòng") &&
                       BossProximityIndicatorView.FormatRoomDistanceMessage(MonsterType.Ghost, 0).Contains("ngay trong phòng này"),
                    "VnOverhaul_BossDistanceMessage_VietnameseFormatting");

                // B. 3/4 Isometric Dice Tray Overlay synchronous EditMode test
                DiceTrayOverlayView tray = uiTestHost.AddComponent<DiceTrayOverlayView>();
                tray.Initialize(uiTestHost.transform, null, null, null, pixelFont);
                bool trayCallbackFired = false;
                tray.ShowSingleRoll("THỬ THÁCH", "Tung 3 viên", new[] { 0, 1, 2 }, 3, "Thành công!", 0f, () => trayCallbackFired = true);
                Assert(trayCallbackFired && tray.LastLegendText.Contains("0 ×3") && tray.ActivePlayerDiceCount == 3,
                    "VnOverhaul_DiceTray25D_SyncResolveAndLegend");
                tray.Hide();

                // C. Quest Book 2-Page Spread & Dynamic 4 Sections + Pagination
                QuestBookModalView book = uiTestHost.AddComponent<QuestBookModalView>();
                book.Initialize(uiTestHost.transform, pixelFont);
                gm.SetGamePhase(GamePhase.Exploration);
                book.Show(QuestBookTab.MainQuest, animateFlip: false);
                Assert(book.IsShowing && ModalInputLock.IsModalOpen(ModalInputLock.QuestBook) &&
                       book.LeftPageText.Contains("CẦN LÀM GÌ") && book.LeftPageText.Contains("Ở ĐÂU") &&
                       book.RightPageText.Contains("CẦN KIẾM GÌ") && book.RightPageText.Contains("LÀM NHƯ THẾ NÀO"),
                    "VnOverhaul_QuestBook_DisplaysAll4MainQuestSectionsAndLocksInput");

                // Add 3 story entries -> requires 2 spreads -> test TurnToNextSpread & TurnToPreviousSpread
                qjm.RecordRoomEventStory(new RoomEventOutcomeResult { roomKey = "Study", roomDisplayNameVn = "Phòng Làm Việc", eventTitleVn = "T1", storyTextVn = "S1", outcomeTextVn = "O1", rolls = new[] { 1, 2 }, totalRoll = 3 });
                qjm.RecordRoomEventStory(new RoomEventOutcomeResult { roomKey = "Kitchen", roomDisplayNameVn = "Nhà Bếp", eventTitleVn = "T2", storyTextVn = "S2", outcomeTextVn = "O2", rolls = new[] { 1, 1 }, totalRoll = 2 });
                qjm.RecordRoomEventStory(new RoomEventOutcomeResult { roomKey = "Crypt", roomDisplayNameVn = "Hầm Mộ", eventTitleVn = "T3", storyTextVn = "S3", outcomeTextVn = "O3", rolls = new[] { 0, 1 }, totalRoll = 1 });
                book.SwitchTab(QuestBookTab.StoryArchive, animate: false);
                Assert(book.GetTotalStorySpreads() >= 2 && book.CurrentStorySpreadIndex == 0,
                    "VnOverhaul_QuestBook_StoryArchivePaginatesMultipleSpreads");
                book.TurnToNextSpread();
                bool turnedNext = book.CurrentStorySpreadIndex == 1;
                book.TurnToPreviousSpread();
                bool turnedPrev = book.CurrentStorySpreadIndex == 0;
                book.Hide();
                Assert(turnedNext && turnedPrev && !ModalInputLock.IsModalOpen(ModalInputLock.QuestBook),
                    "VnOverhaul_QuestBook_PageTurnNavigationAndUnlock");

                // D. Boss-Specific Victory Artwork (Distinct Maniac vs Ghost, Strictly Hidden on Game Over!)
                VictoryBossModalView vbm = uiTestHost.AddComponent<VictoryBossModalView>();
                vbm.Initialize(uiTestHost.transform, pixelFont, null);
                vbm.ShowForScenario(ScenarioType.Maniac, "Thắng Kẻ Sát Nhân!");
                bool maniacVicOk = vbm.IsManiacVictoryVisible && !vbm.IsGhostVictoryVisible && vbm.ManiacArtworkSprite != null;
                vbm.ShowForScenario(ScenarioType.Ghost, "Thắng Ác Linh!");
                bool ghostVicOk = vbm.IsGhostVictoryVisible && !vbm.IsManiacVictoryVisible &&
                                  vbm.GhostArtworkSprite != null && vbm.GhostArtworkSprite != vbm.ManiacArtworkSprite;
                vbm.HideAll();
                Assert(maniacVicOk && ghostVicOk && !vbm.IsAnyBossVictoryVisible,
                    "VnOverhaul_BossVictoryArtwork_DistinctPerBossAndCleanHide");

                // Verify GameOver via UIManager NEVER activates Boss Victory Artwork
                UIManager testUiMgr = uiTestHost.AddComponent<UIManager>();
                testUiMgr.EnsureOverlayViewsOnCanvas(uiTestHost.transform);
                testUiMgr.ResetForNewRun();
                gm.TriggerGameOver(StatType.Might, "Thua rồi!");
                Assert(testUiMgr.VictoryBossModalView != null && !testUiMgr.VictoryBossModalView.IsAnyBossVictoryVisible,
                    "VnOverhaul_GameOver_StrictlyHidesBossVictoryArtwork");

                // E. Pixel RPG Room Discovery Dialogue Box (Normal room & 11/11 final room)
                RoomDiscoveryDialogueView dlg = uiTestHost.AddComponent<RoomDiscoveryDialogueView>();
                dlg.Initialize(uiTestHost.transform, pixelFont);
                dlg.ShowRoomDiscovered("Library", "Mô tả", 3, 11);
                bool normalDiscOk = dlg.IsShowing && dlg.LastMainMessage == "Đã tìm thấy phòng Thư Viện!";
                dlg.ShowRoomDiscovered("Mirror Room", "Mô tả cuối", 11, 11);
                bool finalDiscOk = dlg.IsShowing && dlg.LastMainMessage == "Bạn đã khám phá hết dinh thự!";
                Assert(normalDiscOk && finalDiscOk,
                    "VnOverhaul_RoomDiscoveryDialogue_NormalAndFinal11of11Messages",
                    $"normal={normalDiscOk}, final={finalDiscOk}");

                // F. Interactive 11-Color Minimap (11 Distinct Hex Colors + Expand + Click Room Name)
                HashSet<string> uniqueColors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string rKey in VietnameseLocalization.AllCanonicalRoomKeys)
                {
                    uniqueColors.Add(VietnameseLocalization.GetRoomMinimapColorHex(rKey));
                }
                Assert(uniqueColors.Count == 11,
                    "VnOverhaul_Minimap_All11RoomsHave11DistinctColors", $"unique={uniqueColors.Count}");

                GameObject fObj = new GameObject("Map_Foyer");
                fObj.transform.SetParent(uiTestHost.transform, false);
                RoomZone fZone = fObj.AddComponent<RoomZone>();
                fZone.roomName = "Foyer";
                fZone.roomType = RoomType.Foyer;
                GameObject cObj = new GameObject("Map_Crypt");
                cObj.transform.SetParent(uiTestHost.transform, false);
                cObj.transform.position = new Vector3(14f, 0f, 0f);
                RoomZone cZone = cObj.AddComponent<RoomZone>();
                cZone.roomName = "Crypt";
                cZone.roomType = RoomType.Event;
                g.AddConnection(fZone, cZone);

                MinimapUIView map = uiTestHost.AddComponent<MinimapUIView>();
                map.Initialize(uiTestHost.transform, pixelFont);
                map.RefreshMinimap(g);
                map.OpenExpanded();
                map.SelectRoomOnExpandedMap(cZone);
                bool mapOk = map.RenderedCompactRoomCount == 2 && map.IsExpanded &&
                             ModalInputLock.IsModalOpen(ModalInputLock.ExpandedMinimap) &&
                             map.SelectedRoomInfoText.Contains("Hầm Mộ");
                map.CloseExpanded();
                Assert(mapOk && !map.IsExpanded && !ModalInputLock.IsModalOpen(ModalInputLock.ExpandedMinimap),
                    "VnOverhaul_Minimap_RendersRoomsExpandsAndShowsVietnameseRoomName",
                    $"info={map.SelectedRoomInfoText}");
            }
            finally
            {
                ModalInputLock.ReleaseAll();
                DestroyImmediate(uiTestHost);
                MansionGraph.SetInstance(prevGraphUi);
                QuestJournalManager.SetInstance(prevQjmUi);
                GameManager.SetInstance(prevGmUi);
            }

            // G. GhostScenario.unity synced to 11 rooms (10-card deck) matching Game.unity
            var ghostScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/GhostScenario.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                RoomPlacementManager ghostRpm = null;
                foreach (GameObject rootObj in ghostScene.GetRootGameObjects())
                {
                    if (ghostRpm == null) ghostRpm = rootObj.GetComponentInChildren<RoomPlacementManager>(true);
                }
                if (ghostRpm != null)
                {
                    UnityEditor.SerializedObject soGhostRpm = new UnityEditor.SerializedObject(ghostRpm);
                    int maxR = soGhostRpm.FindProperty("maxTotalRooms").intValue;
                    int deckSize = soGhostRpm.FindProperty("roomDeck").arraySize;
                    Assert(maxR == 11 && deckSize == 10,
                        "VnOverhaul_GhostScenario_SyncedTo11RoomsAnd10CardDeck",
                        $"maxTotalRooms={maxR}, deckSize={deckSize}");
                }
                else
                {
                    Assert(false, "VnOverhaul_GhostScenario_HasRoomPlacementManager");
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(ghostScene, true);
            }

            // =================================================================
            // 5. HARDENED REGRESSION CHECKS (LOCALIZED PREFABS, 4:3 NON-OVERLAP,
            //    BOTTOM-TOAST EXCLUSION, SIBLING [E] YIELD, GAMEOVER DICE GUARD)
            // =================================================================
            // H. Zero leftover English UI strings in HUD_Canvas, DiceDuel_Modal, Trap_Chandelier, Room_WineCellar, ItemPickup prefabs
            {
                GameObject hudPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/HUD_Canvas.prefab");
                bool hudClean = hudPf != null;
                string badHudText = "";
                if (hudPf != null)
                {
                    foreach (TMP_Text t in hudPf.GetComponentsInChildren<TMP_Text>(true))
                    {
                        string s = (t.text ?? "").Trim();
                        string u = s.ToUpperInvariant();
                        if (u == "INVENTORY" || u == "YOU PERISHED" || u == "RESTART RUN" ||
                            u.Contains("DARKNESS CLAIMED YOU") || u.Contains("SURVIVED THE HAUNTED MANSION") ||
                            u.Contains("WASD: MOVE"))
                        {
                            hudClean = false;
                            badHudText = s;
                            break;
                        }
                    }
                }
                Assert(hudClean, "VnOverhaul_HUDCanvasPrefab_ZeroLeftoverEnglishStrings", $"found='{badHudText}'");

                GameObject modalPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/DiceDuel_Modal.prefab");
                bool modalClean = modalPf != null;
                if (modalPf != null)
                {
                    foreach (TMP_Text t in modalPf.GetComponentsInChildren<TMP_Text>(true))
                    {
                        string u = (t.text ?? "").ToUpperInvariant();
                        if (u.Contains("DELTA:") || u.Contains("DAMAGE:"))
                        {
                            modalClean = false;
                            break;
                        }
                    }
                }
                Assert(modalClean, "VnOverhaul_DiceDuelModalPrefab_ZeroLeftoverEnglishStrings");

                GameObject trapPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Trap_Chandelier.prefab");
                GameObject cellarPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
                bool trapsLocalized = true;
                foreach (GameObject tp in new[] { trapPf, cellarPf })
                {
                    if (tp == null) { trapsLocalized = false; continue; }
                    foreach (var trap in tp.GetComponentsInChildren<WineCellarTrap>(true))
                    {
                        var soT = new UnityEditor.SerializedObject(trap);
                        string msg = soT.FindProperty("trapSuccessMessage")?.stringValue ?? "";
                        if (!msg.Contains("đèn chùm") || msg.Contains("Maniac"))
                            trapsLocalized = false;
                    }
                }
                Assert(trapsLocalized, "VnOverhaul_ChandelierTrapPrefabs_LocalizedToVietnamese");
            }

            // I. BossDistanceBadge vs BannerPanel & Minimap_CompactPanel 4:3 non-overlap + Bottom-center mutual exclusion
            {
                GameObject hudPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/HUD_Canvas.prefab");
                if (hudPf != null)
                {
                    GameObject hudInst = Instantiate(hudPf);
                    GameObject uiMgrObj = new GameObject("Test_LayoutUiMgr");
                    try
                    {
                        HUDCanvasView hudComp = hudInst.GetComponent<HUDCanvasView>();
                        UIManager uiMgr = uiMgrObj.AddComponent<UIManager>();
                        uiMgr.EnsureOverlayViewsOnCanvas(hudInst.transform);

                        var soHud = new UnityEditor.SerializedObject(hudComp);
                        GameObject bannerGo = soHud.FindProperty("bannerPanel")?.objectReferenceValue as GameObject;
                        RectTransform bannerRt = bannerGo != null ? bannerGo.GetComponent<RectTransform>() : null;
                        RectTransform badgeRt = uiMgr.BossProximityView?.DistanceBadgeRect;
                        RectTransform miniRt = uiMgr.MinimapView?.CompactRectTransform;

                        float bannerBottomY = bannerRt != null ? bannerRt.anchoredPosition.y - bannerRt.sizeDelta.y : -999f;
                        float badgeTopY = badgeRt != null ? badgeRt.anchoredPosition.y : 0f;
                        Assert(bannerRt != null && badgeRt != null && badgeTopY < bannerBottomY,
                            "VnOverhaul_BossDistanceBadge_StrictlyBelowBannerPanelNoOverlap",
                            $"badgeTop={badgeTopY}, bannerBottom={bannerBottomY}");

                        // At 4:3 (1662.77px), Minimap left edge must be strictly right of BannerPanel right edge
                        float bannerRightAt4x3 = bannerRt != null ? (1662.77f * 0.5f) + (bannerRt.sizeDelta.x * 0.5f) : 9999f;
                        float minimapLeftAt4x3 = miniRt != null ? 1662.77f + miniRt.anchoredPosition.x - miniRt.sizeDelta.x : -1f;
                        Assert(miniRt != null && minimapLeftAt4x3 > bannerRightAt4x3,
                            "VnOverhaul_MinimapCompactPanel_NoOverlapWithBannerPanelAt4x3",
                            $"minimapLeft={minimapLeftAt4x3:F1}, bannerRight={bannerRightAt4x3:F1}");

                        // Mutual exclusion between RoomDiscoveryDialogueView and LoreToastPanel at bottom-center
                        uiMgr.RoomDiscoveryDialogueView.ShowRoomDiscovered("Kitchen", "Bếp cổ", 2, 11);
                        bool discWasShowing = uiMgr.RoomDiscoveryDialogueView.IsShowing;
                        uiMgr.ShowLoreToast("NHẶT ĐƯỢC: SÚNG LỤC", "Đạn vô hạn", 3.5f);
                        bool discHiddenByToast = !uiMgr.RoomDiscoveryDialogueView.IsShowing;
                        Assert(discWasShowing && discHiddenByToast,
                            "VnOverhaul_BottomCenterPopups_DiscoveryDialogueHidesWhenLoreToastShows");
                    }
                    finally
                    {
                        ModalInputLock.ReleaseAll();
                        DestroyImmediate(uiMgrObj);
                        DestroyImmediate(hudInst);
                    }
                }
            }

            // J. InspectableLoreProp yields to active sibling RoomEventInteractable in the same room
            {
                GameObject studyPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Study.prefab");
                if (studyPf != null)
                {
                    RoomEventManager prevRem2 = RoomEventManager.Instance;
                    GameObject host = new GameObject("Test_SiblingYieldHost");
                    try
                    {
                        RoomEventManager rem2 = host.AddComponent<RoomEventManager>();
                        RoomEventManager.SetInstance(rem2);
                        GameObject studyInst = Instantiate(studyPf, new Vector3(1100f, 1100f, 0f), Quaternion.identity);
                        studyInst.transform.SetParent(host.transform, false);

                        GameObject pObj = new GameObject("Test_YieldPlayer");
                        pObj.transform.SetParent(host.transform, false);
                        PlayerRoomTracker pt = pObj.AddComponent<PlayerRoomTracker>();
                        pt.SetCurrentRoom(studyInst.GetComponent<RoomPiece>().GetRoomZone());

                        InspectableLoreProp loreProp = studyInst.GetComponentInChildren<InspectableLoreProp>(true);
                        RoomEventInteractable evtProp = studyInst.GetComponentInChildren<RoomEventInteractable>(true);
                        pObj.transform.position = evtProp.transform.position;

                        bool yieldedWhileEventActive = loreProp != null && evtProp != null && !loreProp.TryInspect(pt);
                        rem2.ResolveRoomEventImmediate("Study", studyInst.GetComponent<RoomPiece>(), null, forcedTotal: 2);
                        bool allowedAfterEventDone = loreProp != null && loreProp.TryInspect(pt);
                        Assert(yieldedWhileEventActive && allowedAfterEventDone,
                            "VnOverhaul_InspectableLoreProp_YieldsToActiveRoomEventThenWorksAfterCompletion",
                            $"yielded={yieldedWhileEventActive}, afterDone={allowedAfterEventDone}");
                    }
                    finally
                    {
                        DestroyImmediate(host);
                        RoomEventManager.SetInstance(prevRem2);
                    }
                }
            }
        }

        // =========================================================================
        // WAVE 2 COMPREHENSIVE VERIFICATION SUITE (ALL 7 WORKSTREAMS)
        // =========================================================================
        private void Test_Wave2_Overhaul_Difficulty_Dice34_VisualFixes_And_SecretBossDossier()
        {
            Debug.Log("--- Running Wave 2 Difficulty, 3/4 Dice, Visual Fixes & Secret Boss Dossier Tests ---");

            // 1. WallDeadEnd Theming, Upright World Rotation, Tiled DrawMode & 0.5m Inward Inset on Rotated Room
            {
                GameObject cryptPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab");
                if (cryptPf != null)
                {
                    GameObject roomInst = Instantiate(cryptPf, new Vector3(1400f, 1400f, 0f), Quaternion.identity);
                    try
                    {
                        RoomPiece piece = roomInst.GetComponent<RoomPiece>();
                        WorldOrientedWallReskin reskin = roomInst.GetComponent<WorldOrientedWallReskin>();
                        Assert(piece != null && reskin != null && reskin.WallTheme != null, "Wave2_WallDeadEnd_CryptHasWallTheme");

                        // Rotate room 90 deg clockwise, setup exploration doors, and seal one door as dead end
                        piece.Rotate90Clockwise();
                        piece.SetupExplorationDoors(null, DoorDirection.North);
                        ExplorationDoor[] doors = piece.GetExplorationDoors();
                        ExplorationDoor targetDoor = null;
                        foreach (var d in doors)
                        {
                            if (d != null && !d.IsExplored) { targetDoor = d; break; }
                        }

                        if (targetDoor != null)
                        {
                            DoorDirection worldDir = targetDoor.Direction;
                            BoxCollider2D blocker = targetDoor.transform.Find("Blocker").GetComponent<BoxCollider2D>();
                            Vector3 blockerWorldCenter = blocker.transform.TransformPoint(blocker.offset);

                            targetDoor.SealAsDeadEnd();
                            Physics2D.SyncTransforms();

                            Transform vis = blocker.transform.Find("BrickWallVisual");
                            SpriteRenderer sr = vis != null ? vis.GetComponent<SpriteRenderer>() : null;
                            WallSlot expectedSlot = worldDir == DoorDirection.North ? WallSlot.North :
                                                    worldDir == DoorDirection.East ? WallSlot.East :
                                                    worldDir == DoorDirection.South ? WallSlot.South : WallSlot.West;
                            Sprite expectedSprite = (reskin.WallTheme.GetTileForSlot(expectedSlot) as Tile)?.sprite;
                            Vector2 expectedSize = (worldDir == DoorDirection.North || worldDir == DoorDirection.South)
                                ? new Vector2(2f, 1f) : new Vector2(1f, 2f);
                            Vector3 dirVec = worldDir == DoorDirection.North ? Vector3.up :
                                             worldDir == DoorDirection.East ? Vector3.right :
                                             worldDir == DoorDirection.South ? Vector3.down : Vector3.left;
                            Vector3 expectedPos = blockerWorldCenter - dirVec * 0.5f;

                            bool spriteMatch = sr != null && sr.sprite == expectedSprite;
                            bool drawModeOk = sr != null && sr.drawMode == SpriteDrawMode.Tiled && Vector2.Distance(sr.size, expectedSize) < 0.01f;
                            bool uprightOk = vis != null && Quaternion.Angle(vis.rotation, Quaternion.identity) < 0.1f && vis.localScale == Vector3.one;
                            bool insetOk = vis != null && Vector2.Distance(vis.position, expectedPos) < 0.05f;

                            Assert(spriteMatch && drawModeOk && uprightOk && insetOk,
                                "Wave2_WallDeadEnd_RotatedRoomUsesThemedTiledUprightInsetWall",
                                $"sprite={spriteMatch}, drawMode={sr?.drawMode} size={sr?.size}, rot={vis?.rotation.eulerAngles.z}, posDelta={(vis != null ? Vector2.Distance(vis.position, expectedPos) : -1f):F3}");
                        }
                    }
                    finally
                    {
                        DestroyImmediate(roomInst);
                    }
                }
            }

            // 2. Closed Item Chests hide root item overlay sprite on instantiate & still collect cleanly
            {
                string[] itemPaths =
                {
                    "Assets/_Game/Prefabs/Items/Pistol.prefab",
                    "Assets/_Game/Prefabs/Items/Armor.prefab",
                    "Assets/_Game/Prefabs/Items/LeatherShoes.prefab"
                };
                bool allChestsClean = true;
                foreach (string p in itemPaths)
                {
                    GameObject pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (pf == null) { allChestsClean = false; continue; }
                    GameObject inst = Instantiate(pf, new Vector3(1500f, 1500f, 0f), Quaternion.identity);
                    try
                    {
                        ItemPickup pickup = inst.GetComponent<ItemPickup>();
                        SpriteRenderer rootSr = inst.GetComponent<SpriteRenderer>();
                        pickup.SyncClosedChestRootVisual();
                        bool closedHidesRoot = pickup.ChestRenderer != null && rootSr != null && !rootSr.enabled && pickup.ChestRenderer.enabled;
                        if (!closedHidesRoot) allChestsClean = false;
                    }
                    finally
                    {
                        DestroyImmediate(inst);
                    }
                }
                Assert(allChestsClean, "Wave2_ItemChests_HideRootOverlayWhileClosed");
            }

            // 3. [0,0,0,1,1,2] Dice Faces, 3/4 Iso Sprites & Hold-to-Shake Manual Throw State
            {
                int c0 = 0, c1 = 0, c2 = 0;
                foreach (int f in DiceSystem.SpecialFaces)
                {
                    if (f == 0) c0++;
                    else if (f == 1) c1++;
                    else if (f == 2) c2++;
                }
                Assert(c0 == 3 && c1 == 2 && c2 == 1, "Wave2_DiceSystem_ExactDistribution_0x3_1x2_2x1",
                    $"0x{c0}, 1x{c1}, 2x{c2}");

                bool isoSpritesOk = PixelArtUIGenerator.GetIsoDieFaceSprite(0) != null &&
                                    PixelArtUIGenerator.GetIsoDieFaceSprite(1) != null &&
                                    PixelArtUIGenerator.GetIsoDieFaceSprite(2) != null &&
                                    PixelArtUIGenerator.GetIsoDieTumbleFrames().Length == 8 &&
                                    PixelArtUIGenerator.GetDustRingSprite() != null;
                Assert(isoSpritesOk, "Wave2_Dice34Iso_FacesTumbleFramesAndDustRingExist");

                GameObject trayHost = new GameObject("Test_Wave2_DiceTrayManual");
                try
                {
                    Canvas c = trayHost.AddComponent<Canvas>();
                    c.renderMode = RenderMode.ScreenSpaceOverlay;
                    DiceTrayOverlayView tray = trayHost.AddComponent<DiceTrayOverlayView>();
                    tray.Initialize(trayHost.transform, null, null, null, null);

                    bool cbFired = false;
                    tray.ShowSingleRoll("LẮC THỬ", "Giữ Space", new[] { 0, 1, 2 }, 3, "Xong!", 0f, () => cbFired = true,
                        interactivePlayerThrow: true, forceWaitInEditModeForTest: true);
                    bool waitingBeforeRelease = tray.IsWaitingForPlayerThrow && !cbFired && tray.HasIsometric34DiceVisuals;
                    tray.ReleasePlayerThrow(0.8f);
                    // Same-frame Button.onClick fired by mouse-up release MUST NOT skip the 3/4 dice toss animation!
                    tray.HandleBackdropClick();
                    bool noSameFrameMouseSkip = !tray.IsFastSkipRequested;
                    bool resolvedAfterRelease = !tray.IsWaitingForPlayerThrow && cbFired;
                    tray.Hide();
                    Assert(waitingBeforeRelease && resolvedAfterRelease && noSameFrameMouseSkip,
                        "Wave2_DiceTray_ManualHoldToShakeWaitAndReleaseFlow",
                        $"waiting={waitingBeforeRelease}, resolved={resolvedAfterRelease}, noSkip={noSameFrameMouseSkip}");
                }
                finally
                {
                    ModalInputLock.ReleaseAll();
                    DestroyImmediate(trayHost);
                }
            }

            // 4. Boss Difficulty: Min 1 Damage vs Armor, Maniac Might 5, WineCellar Stun-in-Place,
            //    Ghost 5/5 Reachability, Minion Starting-Revolver Ignore, Ranged 1-Turn Cooldown,
            //    Ranged Miss Surge, Player-Turn Boss Contact Ambush, & Item Drop + Minimap Marker
            {
                GameObject host = new GameObject("Test_Wave2_BossAndDrop");
                MansionGraph prevG = MansionGraph.Instance;
                InventoryManager prevI = InventoryManager.Instance;
                DiceCombatSystem prevC = DiceCombatSystem.Instance;
                GameManager prevGM = GameManager.Instance;
                TurnManager prevTM = TurnManager.Instance;
                HauntSpawnManager prevHSM = HauntSpawnManager.Instance;
                ScenarioManager prevSM = ScenarioManager.Instance;
                MansionLightingManager prevLM = MansionLightingManager.Instance;
                try
                {
                    MansionGraph.SetInstance(null);
                    InventoryManager.SetInstance(null);
                    DiceCombatSystem.SetInstance(null);
                    GameManager.SetInstance(null);
                    TurnManager.SetInstance(null);
                    HauntSpawnManager.SetInstance(null);
                    ScenarioManager.SetInstance(null);
                    MansionLightingManager.SetInstance(null);

                    MansionGraph g = host.AddComponent<MansionGraph>(); MansionGraph.SetInstance(g);
                    InventoryManager inv = host.AddComponent<InventoryManager>(); InventoryManager.SetInstance(inv);
                    DiceCombatSystem dcs = host.AddComponent<DiceCombatSystem>(); DiceCombatSystem.SetInstance(dcs);
                    GameManager gm = host.AddComponent<GameManager>(); GameManager.SetInstance(gm);
                    TurnManager tm = host.AddComponent<TurnManager>(); TurnManager.SetInstance(tm);
                    HauntSpawnManager hsm = host.AddComponent<HauntSpawnManager>(); HauntSpawnManager.SetInstance(hsm);
                    ScenarioManager sm = host.AddComponent<ScenarioManager>(); ScenarioManager.SetInstance(sm);
                    MansionLightingManager lm = host.AddComponent<MansionLightingManager>(); MansionLightingManager.SetInstance(lm);

                    inv.ResetInventory();
                    inv.AddItem(new ItemData { itemId = "starting_revolver", itemName = "Old Revolver", itemType = ItemType.Gun, ammo = 4, bonusDice = 1 });
                    inv.AddItem(new ItemData { itemId = "armor_1", itemName = "Armor", itemType = ItemType.Armor, damageReduction = 1 });

                    RoomZone MakeRm(string name, Vector2 pos, RoomType rt = RoomType.Normal)
                    {
                        GameObject go = new GameObject(name);
                        go.transform.SetParent(host.transform, false);
                        go.transform.position = pos;
                        RoomZone z = go.AddComponent<RoomZone>();
                        z.roomName = name;
                        z.roomType = rt;
                        g.RegisterRoom(z);
                        return z;
                    }

                    RoomZone rFoyer = MakeRm("Foyer", new Vector2(0, 0), RoomType.Foyer);
                    RoomZone rArmory = MakeRm("Armory", new Vector2(14, 0), RoomType.Item);
                    RoomZone rCellar = MakeRm("Wine Cellar", new Vector2(28, 0), RoomType.Event);
                    RoomZone rCrypt = MakeRm("Crypt", new Vector2(42, 0), RoomType.Event);
                    g.AddConnection(rFoyer, rArmory);
                    g.AddConnection(rArmory, rCellar);
                    g.AddConnection(rCellar, rCrypt);

                    GameObject pObj = new GameObject("Wave2_Player");
                    pObj.transform.SetParent(host.transform, false);
                    PlayerStats pStats = pObj.AddComponent<PlayerStats>();
                    pStats.ResetStats();
                    PlayerRoomTracker pTrack = pObj.AddComponent<PlayerRoomTracker>();
                    PlayerGunCombat gunCombat = pObj.AddComponent<PlayerGunCombat>();
                    pTrack.SetCurrentRoom(rFoyer);
                    gm.BindPlayerEvents();

                    // A. Minion ignores starting_revolver: 1 chest item (Armor) -> STILL ChasingPlayer; 2nd chest item -> ReturningToGhost!
                    GameObject minObj = new GameObject("Wave2_Minion");
                    minObj.transform.SetParent(host.transform, false);
                    minObj.AddComponent<MonsterStats>();
                    MinionController minCtrl = minObj.AddComponent<MinionController>();
                    minCtrl.EvaluateAIState();
                    bool stillChasesAt1ChestItem = minCtrl.CurrentAIState == MinionAIState.ChasingPlayer && inv.ItemCount == 2 && inv.NonStartingItemCount == 1;
                    inv.AddItem(new ItemData { itemId = "shoes_1", itemName = "Leather Shoes", itemType = ItemType.Shoes, speedBonus = 1 });
                    minCtrl.EvaluateAIState();
                    bool returnsAt2ChestItems = minCtrl.CurrentAIState == MinionAIState.ReturningToGhost && inv.NonStartingItemCount == 2;
                    Assert(stillChasesAt1ChestItem && returnsAt2ChestItems,
                        "Wave2_MinionAI_IgnoresStartingRevolverSwitchesAt2ChestItems",
                        $"chase1={stillChasesAt1ChestItem}, ret2={returnsAt2ChestItems}");
                    DestroyImmediate(minObj);

                    // B. Boss minimum 1 damage even when delta == 1 and Player wears Armor!
                    GameObject maniacObj = new GameObject("Wave2_Maniac");
                    maniacObj.transform.SetParent(host.transform, false);
                    MonsterStats maniac = maniacObj.AddComponent<MonsterStats>();
                    maniac.Configure(MonsterType.Maniac, 5, 2, 0, true, 10);
                    maniac.SetCurrentRoom(rCellar);
                    pStats.ResetStats(); // Might = 3
                    DuelResult narrowBossWin = dcs.ExecuteDuelWithRolls(pStats, maniac, pTrack, null, 1, 2, inv, g, isAmbush: true);
                    Assert(narrowBossWin.damage == 1 && pStats.Might == 2,
                        "Wave2_BossDamage_Min1EvenWithArmorOnDelta1",
                        $"dmg={narrowBossWin.damage}, might={pStats.Might}");

                    // C. Heavy Boss hit (delta >= 2) strips 1 non-starting item -> drops to another room -> Minimap shows golden dot!
                    int nonStartBefore = inv.NonStartingItemCount;
                    pStats.ResetStats(); // Might = 3
                    DuelResult heavyHit = dcs.ExecuteDuelWithRolls(pStats, maniac, pTrack, null, 0, 2, inv, g, isAmbush: true);
                    bool itemStripped = inv.NonStartingItemCount == nonStartBefore - 1 &&
                                        !string.IsNullOrEmpty(heavyHit.droppedItemName) &&
                                        heavyHit.droppedToRoom != null &&
                                        ItemPickup.ActiveDroppedItems.Count >= 1;

                    Canvas mapCanvas = host.AddComponent<Canvas>();
                    MinimapUIView minimap = host.AddComponent<MinimapUIView>();
                    minimap.Initialize(host.transform, null);
                    minimap.RefreshMinimap(g, forceRebuild: true);
                    bool minimapShowsGoldMarker = minimap.RenderedDroppedItemMarkerCount >= 1;
                    // Reclaim dropped item -> restores count and clears marker
                    ItemPickup.ActiveDroppedItems[0].Pickup();
                    minimap.RefreshMinimap(g, forceRebuild: true);
                    bool reclaimedOk = inv.NonStartingItemCount == nonStartBefore && minimap.RenderedDroppedItemMarkerCount == 0;
                    Assert(itemStripped && minimapShowsGoldMarker && reclaimedOk,
                        "Wave2_ItemDropToRoom_MinimapGoldMarkerAndReclaim",
                        $"strip={itemStripped}, mapDot={minimapShowsGoldMarker}, reclaim={reclaimedOk}");

                    // D. Ranged 1-Turn Cooldown + Ranged Miss Boss Surge 1 Room Closer
                    pStats.ResetStats();
                    pStats.Heal(StatType.Might, 15); // Keep test player alive through random duel roll
                    gm.SetGamePhase(GamePhase.Haunt);
                    tm.StartHauntTurns();
                    pTrack.SetCurrentRoom(rFoyer);
                    maniac.SetCurrentRoom(rCellar); // 2 rooms east along straight line
                    bool canShootBefore = gunCombat.CanRangedShootBoss(out _, out _, g, inv);
                    gunCombat.TryRangedShootBoss(g, inv);
                    ItemPickup.ClearAllDroppedItems();
                    bool blockedSameTurn = !gunCombat.CanRangedShootBoss(out _, out _, g, inv) && gunCombat.IsRangedOnCooldown;
                    gunCombat.TickRangedCooldownOnNewTurn(); // Turn T+1 = 1 reload turn
                    bool stillCoolingReloadTurn = !gunCombat.CanRangedShootBoss(out _, out _, g, inv) && gunCombat.IsRangedOnCooldown;
                    gunCombat.TickRangedCooldownOnNewTurn(); // Turn T+2 = ready!
                    maniac.SetCurrentRoom(rCellar);
                    bool readyAfterCooldown = gunCombat.CanRangedShootBoss(out _, out _, g, inv) && !gunCombat.IsRangedOnCooldown;
                    Assert(canShootBefore && blockedSameTurn && stillCoolingReloadTurn && readyAfterCooldown,
                        "Wave2_RangedShoot_1TurnReloadCooldownCycle",
                        $"before={canShootBefore}, same={blockedSameTurn}, reload={stillCoolingReloadTurn}, ready={readyAfterCooldown}");

                    pStats.ResetStats();
                    gm.SetGamePhase(GamePhase.Haunt);
                    maniac.SetCurrentRoom(rCellar);
                    DuelResult rangedMiss = dcs.ExecuteDuelWithRolls(pStats, maniac, pTrack, null, 1, 2, inv, g, usingGun: true, isRanged: true);
                    Assert(rangedMiss.surgedToRoom == rArmory && maniac.CurrentRoom == rArmory,
                        "Wave2_RangedMiss_BossSurges1RoomCloser",
                        $"surged={rangedMiss.surgedToRoom?.roomName}, maniacRoom={maniac.CurrentRoom?.roomName}");

                    // E. Player walking into Boss's room during Haunt Player Turn triggers immediate Boss Ambush Duel!
                    //    AND respects ModalInputLock so it never stacks on top of an open modal!
                    pStats.ResetStats();
                    gm.SetGamePhase(GamePhase.Haunt);
                    if (maniac.IsStunned) maniac.TickStun();
                    maniac.SetCurrentRoom(rArmory);
                    pTrack.SetCurrentRoom(rFoyer);
                    ModalInputLock.Acquire(ModalInputLock.RoomEventLetter);
                    bool blockedByModal = !pTrack.TryTriggerPlayerContactBossAmbush(rArmory, forcedPlayerRoll: 1, forcedMonsterRoll: 2, graphOverride: g);
                    ModalInputLock.Release(ModalInputLock.RoomEventLetter);
                    bool contactTriggered = pTrack.TryTriggerPlayerContactBossAmbush(rArmory, forcedPlayerRoll: 1, forcedMonsterRoll: 2, graphOverride: g);
                    Assert(blockedByModal && contactTriggered && pStats.Might == 2,
                        "Wave2_PlayerTurnBossContact_TriggersImmediateAmbushDuel",
                        $"blockedByModal={blockedByModal}, triggered={contactTriggered}, might={pStats.Might}");

                    // F. Maniac Ambush defense win inside Wine Cellar stuns Maniac IN PLACE (doesn't push out of trap!)
                    WineCellarTrap cellarTrap = rCellar.gameObject.AddComponent<WineCellarTrap>();
                    cellarTrap.Configure(rCellar);
                    pTrack.SetCurrentRoom(rCellar);
                    maniac.SetCurrentRoom(rCellar);
                    DuelResult cellarRepel = dcs.ExecuteDuelWithRolls(pStats, maniac, pTrack, null, 5, 2, inv, g, isAmbush: true);
                    Assert(cellarRepel.isPlayerWinner && maniac.IsStunned && maniac.CurrentRoom == rCellar,
                        "Wave2_ManiacWineCellarAmbushDefense_StunsInPlace",
                        $"stunned={maniac.IsStunned}, room={maniac.CurrentRoom?.roomName}");
                    DestroyImmediate(maniacObj);

                    // G. Maniac Multi-Step Haunt Objective (Trap Locking Pin required before lever pull!)
                    gm.ResetForNewRun();
                    sm.ResetScenarios();
                    sm.TriggerHaunt(ScenarioType.Maniac, rFoyer);
                    MonsterStats spawnedManiac = hsm.SpawnedBoss;
                    Assert(spawnedManiac != null && spawnedManiac.Might == 5,
                        "Wave2_ManiacSpawn_Might5AndPinSpawned", $"might={spawnedManiac?.Might}");
                    pTrack.SetCurrentRoom(rCellar);
                    spawnedManiac.SetCurrentRoom(rCellar);
                    pStats.ResetStats();
                    bool blockedWithoutPin = !cellarTrap.CheckAndTriggerTrapImmediate(pTrack, spawnedManiac);
                    TrapLockingPinPickup pinPickup = FindAnyObjectByType<TrapLockingPinPickup>();
                    bool pinSpawnedInArmory = pinPickup != null && sm.ManiacTrapPinRoom == rArmory;
                    pinPickup?.CollectPin();
                    bool triggeredWithPin = sm.HasManiacTrapPin && cellarTrap.CheckAndTriggerTrapImmediate(pTrack, spawnedManiac);
                    Assert(blockedWithoutPin && pinSpawnedInArmory && triggeredWithPin,
                        "Wave2_ManiacMultiStep_TrapPinRequiredBeforeWineCellarLever",
                        $"blocked={blockedWithoutPin}, pinArmory={pinSpawnedInArmory}, triggered={triggeredWithPin}");

                    // H. Boss Active Powers: Maniac Roar (-1 next step) & Ghost Respawn + Dim + Reach 5/5 Soul Power -> GameOver!
                    gm.ResetForNewRun();
                    sm.ResetScenarios();
                    sm.TriggerHaunt(ScenarioType.Maniac, rFoyer);
                    hsm.SpawnedBoss.SetCurrentRoom(rArmory); // 1 room away (<= 2)
                    pTrack.SetCurrentRoom(rFoyer);
                    pStats.ResetStats();
                    bool roarFired = tm.ExecuteBossActivePower(hsm.SpawnedBoss, pTrack, pStats, g, forcedSanityRollTotal: 1);
                    Assert(roarFired && tm.PendingNextTurnStepPenalty == 1,
                        "Wave2_BossActivePower_ManiacRoarAppliesNextTurnStepPenalty",
                        $"roar={roarFired}, pen={tm.PendingNextTurnStepPenalty}");

                    gm.ResetForNewRun();
                    sm.ResetScenarios();
                    sm.TriggerHaunt(ScenarioType.Ghost, rFoyer);
                    MonsterStats spawnedGhost = hsm.SpawnedBoss;
                    spawnedGhost.SetCurrentRoom(rArmory);
                    pTrack.SetCurrentRoom(rFoyer);
                    // Kill 1 minion so ActiveMinionCount == 1 (< 2)
                    if (hsm.SpawnedMinions.Count > 0 && hsm.SpawnedMinions[0] != null)
                        DestroyImmediate(hsm.SpawnedMinions[0].gameObject);
                    int minBefore = hsm.ActiveMinionCount;
                    bool ghostPowerFired = tm.ExecuteBossActivePower(spawnedGhost, pTrack, pStats, g);
                    bool ghostRespawnedMinion = hsm.ActiveMinionCount == minBefore + 1;
                    bool ghostDimmedLantern = lm.IsLanternDimmed;
                    // Verify Ghost's 1-turn lantern dim SURVIVES StartPlayerTurn (lasts the FULL player turn!)
                    tm.StartPlayerTurn();
                    bool dimSurvivesPlayerTurnStart = lm.IsLanternDimmed && lm.LanternDimTurnsRemaining == 1;
                    lm.TickLanternDimTurn(); // Simulates EndPlayerTurn tick -> expires cleanly after full turn
                    bool dimExpiresAfterFullTurn = !lm.IsLanternDimmed;
                    // Drain Soul Power via Ambush wins up to 5/5 -> Game Over!
                    pStats.ResetStats();
                    pStats.Heal(StatType.Sanity, 10); // Keep player alive so 5/5 Soul Power triggers GameOver
                    spawnedGhost.SetSoulPower(4);
                    spawnedGhost.SetCurrentRoom(rFoyer);
                    dcs.ExecuteDuelWithRolls(pStats, spawnedGhost, pTrack, null, 0, 2, inv, g, isAmbush: true);
                    Assert(ghostPowerFired && ghostRespawnedMinion && ghostDimmedLantern &&
                           dimSurvivesPlayerTurnStart && dimExpiresAfterFullTurn &&
                           spawnedGhost.SoulPower == 5 && gm.CurrentPhase == GamePhase.GameOver,
                        "Wave2_GhostActivePower_RespawnsMinionDimsLanternAndReaches5of5GameOver",
                        $"fired={ghostPowerFired}, respawn={ghostRespawnedMinion}, dim={ghostDimmedLantern}, survivesStart={dimSurvivesPlayerTurnStart}, expAfter={dimExpiresAfterFullTurn}, soul={spawnedGhost.SoulPower}, phase={gm.CurrentPhase}");

                    // I. Guaranteed Haunt: 1 Maniac Event + 1 Ghost Event triggers Haunt; 11/11 final room guarantees Haunt!
                    gm.ResetForNewRun();
                    sm.ResetScenarios();
                    sm.RegisterEventRoomDiscovery(rCellar, ScenarioType.Maniac);
                    bool notYetAt1 = !sm.HauntTriggered;
                    sm.RegisterEventRoomDiscovery(rCrypt, ScenarioType.Ghost);
                    bool triggeredAt2Mixed = sm.HauntTriggered;
                    sm.ResetScenarios();
                    gm.ResetForNewRun();
                    sm.EnsureHauntTriggeredOnFinalRoom(rCrypt);
                    bool forcedAtFinalRoom = sm.HauntTriggered;
                    Assert(notYetAt1 && triggeredAt2Mixed && forcedAtFinalRoom,
                        "Wave2_GuaranteedHaunt_2ndEventRoomOrFinalRoomAlwaysTriggersHaunt",
                        $"not1={notYetAt1}, at2={triggeredAt2Mixed}, final={forcedAtFinalRoom}");
                }
                finally
                {
                    ItemPickup.ClearAllDroppedItems();
                    DestroyImmediate(host);
                    MansionGraph.SetInstance(prevG);
                    InventoryManager.SetInstance(prevI);
                    DiceCombatSystem.SetInstance(prevC);
                    GameManager.SetInstance(prevGM);
                    TurnManager.SetInstance(prevTM);
                    HauntSpawnManager.SetInstance(prevHSM);
                    ScenarioManager.SetInstance(prevSM);
                    MansionLightingManager.SetInstance(prevLM);
                }
            }

            // 5. Conservatory Bait Trap (Golden Lure + Speed Dodge Roll -> Permanent Stat Loss on Fail)
            {
                GameObject baitHost = new GameObject("Test_Wave2_ConservatoryBait");
                try
                {
                    GameObject flowerObj = new GameObject("ToxicFlower_Bait");
                    flowerObj.transform.SetParent(baitHost.transform, false);
                    flowerObj.AddComponent<BoxCollider2D>();
                    ToxicFlowerHazard hazard = flowerObj.AddComponent<ToxicFlowerHazard>();
                    hazard.EnsureGoldenLureVisual();
                    bool hasLureBefore = hazard.HasActiveGoldenLure;

                    GameObject pObj = new GameObject("Bait_Player");
                    pObj.transform.SetParent(baitHost.transform, false);
                    PlayerStats ps = pObj.AddComponent<PlayerStats>();
                    ps.ResetStats(); // Speed = 3, Might = 3
                    PlayerRoomTracker pt = pObj.AddComponent<PlayerRoomTracker>();
                    pt.SetSpeedPoints(3);

                    // Roll >= 3: dodge succeeds -> consumes lure, -1 turn step, NO permanent stat loss
                    hazard.TryApplyHazard(pt, turnOverride: 1, forcedDodgeRollTotal: 3, forcedPermanentPenaltyStat: StatType.Speed);
                    bool lureConsumed = !hazard.HasActiveGoldenLure && hazard.IsLureConsumed;
                    bool dodgeDeductedStepOnly = pt.SpeedPoints == 2 && ps.Speed == 3;

                    // Roll <= 2 on Turn 2: permanent -1 Speed real stat loss AND Exploration tracker max speed reflects it!
                    hazard.TryApplyHazard(pt, turnOverride: 2, forcedDodgeRollTotal: 2, forcedPermanentPenaltyStat: StatType.Speed);
                    bool failPermanentLoss = ps.Speed == 2 && pt.GetEffectiveMaxSpeedPoints(null) == 2;

                    Assert(hasLureBefore && lureConsumed && dodgeDeductedStepOnly && failPermanentLoss,
                        "Wave2_ConservatoryBaitTrap_LureConsumedAndPermanentStatLossOnFail",
                        $"lureBefore={hasLureBefore}, consumed={lureConsumed}, dodge={dodgeDeductedStepOnly}, permLoss={failPermanentLoss}");
                }
                finally
                {
                    DestroyImmediate(baitHost);
                }
            }

            // 6. 4 Random Mansion Ambush Cards (ShadowHand, SwallowingDarkness, CryptScream, RottenFloorboards)
            {
                GameObject rndHost = new GameObject("Test_Wave2_RandomMansionEvents");
                MansionGraph prevG = MansionGraph.Instance;
                InventoryManager prevI = InventoryManager.Instance;
                RandomMansionEventManager prevRnd = RandomMansionEventManager.Instance;
                MansionLightingManager prevLM2 = MansionLightingManager.Instance;
                try
                {
                    MansionGraph.SetInstance(null);
                    InventoryManager.SetInstance(null);
                    RandomMansionEventManager.SetInstance(null);
                    MansionLightingManager.SetInstance(null);

                    MansionGraph g = rndHost.AddComponent<MansionGraph>(); MansionGraph.SetInstance(g);
                    InventoryManager inv = rndHost.AddComponent<InventoryManager>(); InventoryManager.SetInstance(inv);
                    RandomMansionEventManager rme = rndHost.AddComponent<RandomMansionEventManager>(); RandomMansionEventManager.SetInstance(rme);
                    MansionLightingManager lm = rndHost.AddComponent<MansionLightingManager>(); MansionLightingManager.SetInstance(lm);

                    GameObject r1Obj = new GameObject("Study"); r1Obj.transform.SetParent(rndHost.transform, false);
                    RoomZone r1 = r1Obj.AddComponent<RoomZone>(); r1.roomName = "Study"; g.RegisterRoom(r1);
                    GameObject r2Obj = new GameObject("Kitchen"); r2Obj.transform.SetParent(rndHost.transform, false);
                    RoomZone r2 = r2Obj.AddComponent<RoomZone>(); r2.roomName = "Kitchen"; g.RegisterRoom(r2);

                    GameObject pObj = new GameObject("Rnd_Player"); pObj.transform.SetParent(rndHost.transform, false);
                    PlayerStats ps = pObj.AddComponent<PlayerStats>(); ps.ResetStats();
                    ps.Heal(StatType.Might, 5); ps.Heal(StatType.Sanity, 5);

                    inv.ResetInventory();
                    inv.AddItem(new ItemData { itemId = "starting_revolver", itemName = "Old Revolver", itemType = ItemType.Gun, bonusDice = 1 });
                    inv.AddItem(new ItemData { itemId = "armor_drop", itemName = "Armor", itemType = ItemType.Armor, damageReduction = 1 });

                    // Card 1: ShadowHand fail -> drops Armor to another room!
                    var c1 = rme.ResolveCardImmediate(RandomMansionCardId.ShadowHand, r1, ps, inv, forcedRollTotal: 1, graphOverride: g);
                    // Card 2: SwallowingDarkness fail -> dims lantern + -1 Sanity
                    int sanBefore2 = ps.Sanity;
                    var c2 = rme.ResolveCardImmediate(RandomMansionCardId.SwallowingDarkness, r1, ps, inv, forcedRollTotal: 1, graphOverride: g);
                    // Card 3: CryptScream fail -> -1 Sanity
                    int sanBefore3 = ps.Sanity;
                    var c3 = rme.ResolveCardImmediate(RandomMansionCardId.CryptScream, r1, ps, inv, forcedRollTotal: 0, graphOverride: g);
                    // Card 4: RottenFloorboards fail -> -1 Might
                    int mightBefore4 = ps.Might;
                    var c4 = rme.ResolveCardImmediate(RandomMansionCardId.RottenFloorboards, r1, ps, inv, forcedRollTotal: 1, graphOverride: g);

                    Assert(c1.droppedItem && inv.NonStartingItemCount == 0 &&
                           c2.dimmedLantern && lm.IsLanternDimmed && ps.Sanity == sanBefore2 - 2 && // -1 from c2, -1 from c3
                           c3.damageAmount == 1 && ps.Sanity == sanBefore3 - 1 &&
                           c4.damagedStat == StatType.Might && ps.Might == mightBefore4 - 1 &&
                           rme.DrawnCardsCount == 4,
                        "Wave2_RandomMansionEvents_All4UniqueCardsExecuteCorrectly",
                        $"c1Drop={c1.droppedItem}, c2Dim={c2.dimmedLantern}, san={ps.Sanity}, might={ps.Might}, count={rme.DrawnCardsCount}");
                }
                finally
                {
                    ItemPickup.ClearAllDroppedItems();
                    DestroyImmediate(rndHost);
                    MansionGraph.SetInstance(prevG);
                    InventoryManager.SetInstance(prevI);
                    RandomMansionEventManager.SetInstance(prevRnd);
                    MansionLightingManager.SetInstance(prevLM2);
                }
            }

            // 7. Secret Boss Win-Condition Dossier: STRICTLY HIDDEN in Quest Book & Game Over, UNLOCKED ONLY on Victory!
            {
                GameObject secHost = new GameObject("Test_Wave2_SecretBossDossier");
                GameManager prevGM = GameManager.Instance;
                ScenarioManager prevSM = ScenarioManager.Instance;
                QuestJournalManager prevQJM = QuestJournalManager.Instance;
                try
                {
                    Canvas c = secHost.AddComponent<Canvas>();
                    c.renderMode = RenderMode.ScreenSpaceOverlay;
                    GameManager.SetInstance(null);
                    ScenarioManager.SetInstance(null);
                    QuestJournalManager.SetInstance(null);
                    GameManager gm = secHost.AddComponent<GameManager>(); GameManager.SetInstance(gm);
                    ScenarioManager sm = secHost.AddComponent<ScenarioManager>(); ScenarioManager.SetInstance(sm);
                    QuestJournalManager qjm = secHost.AddComponent<QuestJournalManager>(); QuestJournalManager.SetInstance(qjm);

                    // Check Quest Book during Exploration, Maniac Haunt, and Ghost Haunt: MUST NOT spoil Boss win condition!
                    bool secretKeptInPlay = true;
                    foreach (ScenarioType st in new[] { ScenarioType.None, ScenarioType.Maniac, ScenarioType.Ghost })
                    {
                        sm.ResetScenarios();
                        gm.ResetForNewRun();
                        if (st != ScenarioType.None)
                        {
                            gm.SetGamePhase(GamePhase.Haunt);
                            sm.TriggerHaunt(st, null);
                        }
                        MainQuestContent qc = qjm.BuildMainQuestContent();
                        string allQuestText = $"{qc.headerTitleVn}\n{qc.whatToDoVn}\n{qc.whereToGoVn}\n{qc.whatToFindVn}\n{qc.howToDoItVn}";
                        if (allQuestText.Contains("ĐIỀU KIỆN THẮNG CỦA BOSS") || allQuestText.Contains("5/5 Sức Mạnh Linh Hồn"))
                        {
                            secretKeptInPlay = false;
                        }
                    }

                    // Check VictoryBossModalView: hidden on Game Over, revealed with distinct Maniac & Ghost dossiers ONLY on Victory!
                    VictoryBossModalView vbm = secHost.AddComponent<VictoryBossModalView>();
                    vbm.Initialize(secHost.transform, null, null);
                    bool hiddenInitially = !vbm.IsAnyBossVictoryVisible && string.IsNullOrEmpty(vbm.ActiveDisplayedDossierText);

                    vbm.ShowForScenario(ScenarioType.Maniac, "Hạ gục Kẻ Sát Nhân!");
                    bool maniacDossierRevealed = vbm.IsManiacVictoryVisible &&
                                                 vbm.ActiveDisplayedDossierText.Contains("ĐIỀU KIỆN THẮNG CỦA BOSS") &&
                                                 vbm.ActiveDisplayedDossierText.Contains("Sức Mạnh 5") &&
                                                 vbm.ActiveDisplayedDossierText.Contains("Sát Khí Gầm Rú");

                    vbm.ShowForScenario(ScenarioType.Ghost, "Phong ấn Ác Linh!");
                    bool ghostDossierRevealed = vbm.IsGhostVictoryVisible &&
                                                vbm.ActiveDisplayedDossierText.Contains("ĐIỀU KIỆN THẮNG CỦA BOSS") &&
                                                vbm.ActiveDisplayedDossierText.Contains("5/5 Sức Mạnh Linh Hồn") &&
                                                vbm.ActiveDisplayedDossierText.Contains("Tắt Lửa");

                    vbm.HideAll();
                    bool hiddenOnLoss = !vbm.IsAnyBossVictoryVisible && string.IsNullOrEmpty(vbm.ActiveDisplayedDossierText);

                    // Verify LibraryClue.ClueText also keeps Boss win conditions strictly secret!
                    bool clueNoSpoiler = !LibraryClue.ClueText.Contains("5 Sức Mạnh Linh Hồn") &&
                                         !LibraryClue.ClueText.Contains("ĐIỀU KIỆN THẮNG CỦA BOSS");

                    // Verify HUD_Canvas LoreToastPanel is parented to HUD_Canvas root (bottom-center, NOT clipped inside top-left HUDPanel!)
                    GameObject hudPrefabAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/HUD_Canvas.prefab");
                    bool loreToastAtCanvasRoot = false;
                    if (hudPrefabAsset != null)
                    {
                        HUDCanvasView hudComp = hudPrefabAsset.GetComponent<HUDCanvasView>();
                        if (hudComp != null && hudComp.LoreToastPanel != null)
                        {
                            RectTransform ltRt = hudComp.LoreToastPanel.GetComponent<RectTransform>();
                            loreToastAtCanvasRoot = hudComp.LoreToastPanel.transform.parent == hudPrefabAsset.transform &&
                                                    ltRt != null && Mathf.Approximately(ltRt.anchorMin.x, 0.5f) &&
                                                    Mathf.Approximately(ltRt.anchorMin.y, 0f);
                        }
                    }

                    Assert(secretKeptInPlay && clueNoSpoiler && loreToastAtCanvasRoot && hiddenInitially && maniacDossierRevealed && ghostDossierRevealed && hiddenOnLoss,
                        "Wave2_SecretBossWinCondition_HiddenInPlayAndLoss_UnlockedOnlyOnVictory",
                        $"playSecret={secretKeptInPlay}, clueSecret={clueNoSpoiler}, toastRoot={loreToastAtCanvasRoot}, init={hiddenInitially}, maniac={maniacDossierRevealed}, ghost={ghostDossierRevealed}, loss={hiddenOnLoss}");
                }
                finally
                {
                    DestroyImmediate(secHost);
                    GameManager.SetInstance(prevGM);
                    ScenarioManager.SetInstance(prevSM);
                    QuestJournalManager.SetInstance(prevQJM);
                }
            }
        }

        // =========================================================================
        // PLAYTEST REGRESSION SUITE:
        // 1. Wine Cellar Lever [E] Priority vs Maniac Combat + Visual Cue States & Rotation
        // 2. Mirror Room Ritual / Trap Pin / Library Clue [E] Priority vs Ghost/Minion/Maniac Combat + Visual Cue
        // 3. Raised Dice Roll Thresholds across Room Events, Ambush Cards, Toxic Flower, Maniac Roar, LibraryClue
        // =========================================================================
        private void Test_PlaytestFixes_LeverRitualInteractPriority_VisualCues_And_RaisedThresholds()
        {
            Debug.Log("--- Running Playtest Fixes: [E] Combat-Yield Priority, Lever/Ritual Cues & Raised Dice Thresholds ---");

            // 1. Wine Cellar Lever [E] Conflict with Maniac Combat + Visual Cue States & Upright Rotation
            {
                GameObject cellarPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
                if (cellarPf != null)
                {
                    GameObject host = new GameObject("Test_Playtest_WineCellarLeverPriority");
                    MansionGraph prevG = MansionGraph.Instance;
                    InventoryManager prevI = InventoryManager.Instance;
                    DiceCombatSystem prevC = DiceCombatSystem.Instance;
                    GameManager prevGM = GameManager.Instance;
                    ScenarioManager prevSM = ScenarioManager.Instance;
                    HauntSpawnManager prevHSM = HauntSpawnManager.Instance;
                    TurnManager prevTM = TurnManager.Instance;
                    try
                    {
                        MansionGraph.SetInstance(null);
                        InventoryManager.SetInstance(null);
                        DiceCombatSystem.SetInstance(null);
                        GameManager.SetInstance(null);
                        ScenarioManager.SetInstance(null);
                        HauntSpawnManager.SetInstance(null);
                        TurnManager.SetInstance(null);

                        MansionGraph g = host.AddComponent<MansionGraph>(); MansionGraph.SetInstance(g);
                        InventoryManager inv = host.AddComponent<InventoryManager>(); InventoryManager.SetInstance(inv);
                        DiceCombatSystem dcs = host.AddComponent<DiceCombatSystem>(); DiceCombatSystem.SetInstance(dcs);
                        GameManager gm = host.AddComponent<GameManager>(); GameManager.SetInstance(gm);
                        ScenarioManager sm = host.AddComponent<ScenarioManager>(); ScenarioManager.SetInstance(sm);
                        HauntSpawnManager hsm = host.AddComponent<HauntSpawnManager>(); HauntSpawnManager.SetInstance(hsm);
                        TurnManager tm = host.AddComponent<TurnManager>(); TurnManager.SetInstance(tm);

                        inv.ResetInventory();
                        inv.AddItem(new ItemData { itemId = "starting_revolver", itemName = "Old Revolver", itemType = ItemType.Gun, ammo = 4, bonusDice = 1 });

                        GameObject armoryObj = new GameObject("Armory");
                        armoryObj.transform.SetParent(host.transform, false);
                        armoryObj.transform.position = new Vector3(1786f, 1800f, 0f);
                        RoomZone armoryZone = armoryObj.AddComponent<RoomZone>();
                        armoryZone.roomName = "Armory";
                        armoryZone.roomType = RoomType.Item;
                        g.RegisterRoom(armoryZone);

                        GameObject cellarInst = Instantiate(cellarPf, new Vector3(1800f, 1800f, 0f), Quaternion.identity);
                        cellarInst.transform.SetParent(host.transform, false);
                        RoomPiece cellarPiece = cellarInst.GetComponent<RoomPiece>();
                        RoomZone cellarZone = cellarPiece.GetRoomZone();
                        g.RegisterRoom(cellarZone);
                        g.AddConnection(armoryZone, cellarZone);

                        WineCellarTrap trap = cellarInst.GetComponentInChildren<WineCellarTrap>(true);
                        UnityEditor.SerializedObject soTrap = new UnityEditor.SerializedObject(trap);
                        Transform levTr = soTrap.FindProperty("leverHandle").objectReferenceValue as Transform;
                        BoxCollider2D trapZone = soTrap.FindProperty("maniacTrapZone").objectReferenceValue as BoxCollider2D;

                        GameObject pObj = new GameObject("LeverTest_Player");
                        pObj.transform.SetParent(host.transform, false);
                        pObj.AddComponent<BoxCollider2D>();
                        PlayerStats pStats = pObj.AddComponent<PlayerStats>();
                        pStats.ResetStats();
                        PlayerRoomTracker pTrack = pObj.AddComponent<PlayerRoomTracker>();
                        PlayerGunCombat gunCombat = pObj.AddComponent<PlayerGunCombat>();

                        gm.ResetForNewRun();
                        sm.ResetScenarios();
                        sm.TriggerHaunt(ScenarioType.Maniac, cellarZone);
                        MonsterStats maniac = hsm.SpawnedBoss;
                        maniac.SetCurrentRoom(cellarZone);
                        maniac.transform.position = trapZone.transform.position;
                        pTrack.SetCurrentRoom(cellarZone);

                        // A. Player stands right next to lever (even slightly outside 2x2 box: +1.35m offset) WITHOUT Trap Pin:
                        //    PlayerGunCombat MUST yield (return false), lever gives missing-pin feedback, cue = LockedNeedsPin!
                        pObj.transform.position = levTr.position + new Vector3(0f, -1.35f, 0f);
                        Physics2D.SyncTransforms();
                        trap.RefreshLeverCueVisual(pTrack, maniac);

                        int duelsFiredAtLever = 0;
                        dcs.OnDuelCompleted += _ => duelsFiredAtLever++;

                        bool gunBlockedNoPin = !gunCombat.TryAttackMonsterInRoom() && duelsFiredAtLever == 0;
                        bool trapRejectedNoPin = !trap.CheckAndTriggerTrapImmediate(pTrack, maniac);
                        bool pinFeedbackShown = trap.LastInteractionFeedback.Contains("Chốt Khóa Mồi Bẫy");
                        bool cueLocked = trap.CurrentLeverCueState == LeverCueState.LockedNeedsPin &&
                                         trap.LeverCueObject != null && trap.LeverCueObject.activeSelf &&
                                         trap.LeverCueRenderer != null && trap.LeverCueLight != null && trap.LeverCueLight.enabled;

                        Assert(gunBlockedNoPin && trapRejectedNoPin && pinFeedbackShown && cueLocked,
                            "PlaytestFix_WineCellarLever_YieldsGunCombatWithoutPinAndShowsLockedCue",
                            $"gunBlocked={gunBlockedNoPin}, rejNoPin={trapRejectedNoPin}, fb='{trap.LastInteractionFeedback}', cue={trap.CurrentLeverCueState}");

                        // B. Collect Trap Pin, move Maniac away from drop zone -> cue = ArmedWaitingForManiac, gun STILL yields at lever!
                        TrapLockingPinPickup pinPickup = FindAnyObjectByType<TrapLockingPinPickup>();
                        // Verify pin also yields combat while player is standing right on the pin with Maniac in Armory!
                        maniac.SetCurrentRoom(armoryZone);
                        pTrack.SetCurrentRoom(armoryZone);
                        pObj.transform.position = pinPickup.transform.position;
                        Physics2D.SyncTransforms();
                        bool gunYieldsAtPin = !gunCombat.TryAttackMonsterInRoom() && duelsFiredAtLever == 0;
                        pinPickup.CollectPin();

                        pTrack.SetCurrentRoom(cellarZone);
                        maniac.SetCurrentRoom(cellarZone);
                        maniac.transform.position = cellarZone.GetCenterPosition() + new Vector2(-4.5f, 4.5f); // outside drop zone
                        pObj.transform.position = levTr.position + new Vector3(0f, -1.2f, 0f);
                        Physics2D.SyncTransforms();
                        trap.RefreshLeverCueVisual(pTrack, maniac);
                        bool cueArmedWaiting = trap.CurrentLeverCueState == LeverCueState.ArmedWaitingForManiac;
                        bool gunBlockedWaiting = !gunCombat.TryAttackMonsterInRoom() && duelsFiredAtLever == 0;
                        bool trapWaitsFeedback = !trap.CheckAndTriggerTrapImmediate(pTrack) &&
                                                 trap.LastInteractionFeedback.Contains("nhử Kẻ Sát Nhân");

                        Assert(gunYieldsAtPin && cueArmedWaiting && gunBlockedWaiting && trapWaitsFeedback,
                            "PlaytestFix_WineCellarLever_AndTrapPin_YieldGunCombatAndShowArmedCue",
                            $"pinYield={gunYieldsAtPin}, armed={cueArmedWaiting}, gunBlk={gunBlockedWaiting}, fb='{trap.LastInteractionFeedback}'");

                        // C. Player walks FAR from lever (opposite corner of Wine Cellar) -> gun combat works normally!
                        pObj.transform.position = cellarZone.GetCenterPosition() + new Vector2(-4.2f, -4.2f);
                        Physics2D.SyncTransforms();
                        bool gunWorksFarFromLever = gunCombat.TryAttackMonsterInRoom() && duelsFiredAtLever == 1;
                        Assert(gunWorksFarFromLever, "PlaytestFix_WineCellar_GunCombatStillWorksFarFromLever",
                            $"duels={duelsFiredAtLever}");

                        // D. Maniac steps under chandelier, Player returns to lever -> cue = ReadyToPullNow, gun yields, lever crushes Maniac!
                        //    Restore player HP & Haunt phase in case Step C's random duel dealt lethal damage.
                        pStats.ResetStats();
                        gm.SetGamePhase(GamePhase.Haunt);
                        maniac.SetCurrentRoom(cellarZone);
                        maniac.transform.position = trapZone.transform.position;
                        pTrack.SetCurrentRoom(cellarZone);
                        pObj.transform.position = levTr.position;
                        Physics2D.SyncTransforms();
                        trap.RefreshLeverCueVisual(pTrack, maniac);
                        bool cueReadyNow = trap.CurrentLeverCueState == LeverCueState.ReadyToPullNow &&
                                           trap.LeverCueObject.activeSelf && trap.LeverCueLight.enabled;
                        bool gunYieldsWhenReady = !gunCombat.TryAttackMonsterInRoom() && duelsFiredAtLever == 1;
                        bool crushed = trap.CheckAndTriggerTrapImmediate(pTrack, maniac);
                        bool cueOffAfterTrigger = trap.CurrentLeverCueState == LeverCueState.Triggered &&
                                                  !trap.LeverCueObject.activeSelf && !trap.LeverCueLight.enabled;

                        Assert(cueReadyNow && gunYieldsWhenReady && crushed && maniac.Health == 0 && cueOffAfterTrigger,
                            "PlaytestFix_WineCellarLever_ReadyCue_YieldsGun_CrushesManiac_DisablesCue",
                            $"ready={cueReadyNow}, gunYield={gunYieldsWhenReady}, crushed={crushed}, hp={maniac.Health}, off={cueOffAfterTrigger}");

                        // E. Reset & check lever cue badge stays upright across all 4 room rotations, uses Unlit shader + Glow Halo + All 6 Light2D layers
                        trap.ResetTrap();
                        bool cueUprightAllRot = true;
                        for (int r = 0; r < 4; r++)
                        {
                            UprightPropVisual up = trap.LeverCueObject != null ? trap.LeverCueObject.GetComponent<UprightPropVisual>() : null;
                            up?.AlignUpright();
                            if (trap.LeverCueObject == null || Mathf.Abs(Mathf.DeltaAngle(0f, trap.LeverCueObject.transform.eulerAngles.z)) > 0.5f)
                                cueUprightAllRot = false;
                            cellarPiece.Rotate90Clockwise();
                        }
                        Assert(cueUprightAllRot, "PlaytestFix_WineCellarLever_CueBadgeStaysUprightAcrossRotations");

                        bool badgeUnlit = trap.LeverCueRenderer != null && trap.LeverCueRenderer.sharedMaterial != null &&
                                          (trap.LeverCueRenderer.sharedMaterial.shader.name.Contains("Unlit") ||
                                           trap.LeverCueRenderer.sharedMaterial.shader.name.Contains("Sprites/Default"));
                        bool haloUnlit = trap.LeverCueGlowRenderer != null && trap.LeverCueGlowRenderer.sharedMaterial != null &&
                                         (trap.LeverCueGlowRenderer.sharedMaterial.shader.name.Contains("Unlit") ||
                                          trap.LeverCueGlowRenderer.sharedMaterial.shader.name.Contains("Sprites/Default"));
                        int cueLightLayers = 0;
                        if (trap.LeverCueLight != null)
                        {
                            UnityEditor.SerializedObject soCueLight = new UnityEditor.SerializedObject(trap.LeverCueLight);
                            UnityEditor.SerializedProperty pLayers = soCueLight.FindProperty("m_ApplyToSortingLayers");
                            cueLightLayers = pLayers != null && pLayers.isArray ? pLayers.arraySize : 0;
                        }
                        Assert(badgeUnlit && haloUnlit && cueLightLayers == SortingLayer.layers.Length,
                            "PlaytestFix_WineCellarLever_UnlitCueBadgeAndHalo_AndAllSortingLayersLight2D",
                            $"badgeUnlit={badgeUnlit}, haloUnlit={haloUnlit}, layers={cueLightLayers}/{SortingLayer.layers.Length}");

                        // F. TrapLockingPinPickup world-up bobbing in a 90-degree rotated room + all-layers Light2D
                        GameObject rotRoomParent = new GameObject("RotatedArmoryParent");
                        rotRoomParent.transform.SetParent(host.transform, false);
                        rotRoomParent.transform.position = new Vector3(1760f, 1800f, 0f);
                        rotRoomParent.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
                        GameObject rotZoneObj = new GameObject("ArmoryZone");
                        rotZoneObj.transform.SetParent(rotRoomParent.transform, false);
                        RoomZone rotZone = rotZoneObj.AddComponent<RoomZone>();
                        rotZone.roomName = "Armory";
                        TrapLockingPinPickup rotPin = TrapLockingPinPickup.SpawnInRoom(rotZone);
                        Vector3 pinWorldBefore = rotPin.transform.position;
                        rotPin.ApplyBobPulse(1f);
                        Vector3 pinWorldDelta = rotPin.transform.position - pinWorldBefore;
                        int pinLightLayers = 0;
                        if (rotPin.GlowLight != null)
                        {
                            UnityEditor.SerializedObject soPinLight = new UnityEditor.SerializedObject(rotPin.GlowLight);
                            UnityEditor.SerializedProperty pPinLayers = soPinLight.FindProperty("m_ApplyToSortingLayers");
                            pinLightLayers = pPinLayers != null && pPinLayers.isArray ? pPinLayers.arraySize : 0;
                        }
                        Assert(Mathf.Abs(pinWorldDelta.x) < 0.01f && pinWorldDelta.y > 0.14f && pinLightLayers == SortingLayer.layers.Length,
                            "PlaytestFix_TrapLockingPin_WorldUpBobInRotatedRoomAndAllLayersLight2D",
                            $"delta={pinWorldDelta}, layers={pinLightLayers}/{SortingLayer.layers.Length}");

                        // G. Ghost Haunt inside Wine Cellar: lever MUST NOT block fighting Ghost/Minion AND lever cue stays Hidden!
                        gm.ResetForNewRun();
                        sm.ResetScenarios();
                        trap.ResetTrap();
                        sm.TriggerHaunt(ScenarioType.Ghost, cellarZone);
                        MonsterStats ghostInCellar = hsm.SpawnedBoss;
                        ghostInCellar.SetCurrentRoom(cellarZone);
                        pStats.ResetStats();
                        pTrack.SetCurrentRoom(cellarZone);
                        pObj.transform.position = levTr.position;
                        Physics2D.SyncTransforms();
                        trap.RefreshLeverCueVisual(pTrack);
                        int duelsBeforeGhostCellar = duelsFiredAtLever;
                        bool ghostCombatAllowedAtLever = gunCombat.TryAttackMonsterInRoom() && duelsFiredAtLever == duelsBeforeGhostCellar + 1;
                        bool leverCueHiddenInGhostHaunt = trap.CurrentLeverCueState == LeverCueState.Hidden &&
                                                          (trap.LeverCueObject == null || !trap.LeverCueObject.activeSelf);
                        Assert(ghostCombatAllowedAtLever && leverCueHiddenInGhostHaunt,
                            "PlaytestFix_GhostHauntInWineCellar_LeverDoesNotBlockCombatAndCueStaysHidden",
                            $"combatOk={ghostCombatAllowedAtLever}, cue={trap.CurrentLeverCueState}");
                    }
                    finally
                    {
                        DestroyImmediate(host);
                        MansionGraph.SetInstance(prevG);
                        InventoryManager.SetInstance(prevI);
                        DiceCombatSystem.SetInstance(prevC);
                        GameManager.SetInstance(prevGM);
                        ScenarioManager.SetInstance(prevSM);
                        HauntSpawnManager.SetInstance(prevHSM);
                        TurnManager.SetInstance(prevTM);
                    }
                }
            }

            // 2. Mirror Room Ritual & LibraryClue [E] Conflict with Ghost/Minion Combat + Visual Cue
            {
                GameObject mirrorPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab");
                GameObject libraryPf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_Library.prefab");
                if (mirrorPf != null && libraryPf != null)
                {
                    GameObject host = new GameObject("Test_Playtest_GhostScenarioPriority");
                    MansionGraph prevG = MansionGraph.Instance;
                    InventoryManager prevI = InventoryManager.Instance;
                    DiceCombatSystem prevC = DiceCombatSystem.Instance;
                    GameManager prevGM = GameManager.Instance;
                    ScenarioManager prevSM = ScenarioManager.Instance;
                    HauntSpawnManager prevHSM = HauntSpawnManager.Instance;
                    QuestJournalManager prevQJM = QuestJournalManager.Instance;
                    RoomEventManager prevREM = RoomEventManager.Instance;
                    try
                    {
                        MansionGraph.SetInstance(null);
                        InventoryManager.SetInstance(null);
                        DiceCombatSystem.SetInstance(null);
                        GameManager.SetInstance(null);
                        ScenarioManager.SetInstance(null);
                        HauntSpawnManager.SetInstance(null);
                        QuestJournalManager.SetInstance(null);
                        RoomEventManager.SetInstance(null);

                        MansionGraph g = host.AddComponent<MansionGraph>(); MansionGraph.SetInstance(g);
                        InventoryManager inv = host.AddComponent<InventoryManager>(); InventoryManager.SetInstance(inv);
                        DiceCombatSystem dcs = host.AddComponent<DiceCombatSystem>(); DiceCombatSystem.SetInstance(dcs);
                        GameManager gm = host.AddComponent<GameManager>(); GameManager.SetInstance(gm);
                        ScenarioManager sm = host.AddComponent<ScenarioManager>(); ScenarioManager.SetInstance(sm);
                        HauntSpawnManager hsm = host.AddComponent<HauntSpawnManager>(); HauntSpawnManager.SetInstance(hsm);
                        QuestJournalManager qjm = host.AddComponent<QuestJournalManager>(); QuestJournalManager.SetInstance(qjm);

                        GameObject mirrorInst = Instantiate(mirrorPf, new Vector3(1900f, 1800f, 0f), Quaternion.identity);
                        mirrorInst.transform.SetParent(host.transform, false);
                        RoomZone mirrorZone = mirrorInst.GetComponent<RoomPiece>().GetRoomZone();
                        MirrorRoomRitual ritual = mirrorInst.GetComponentInChildren<MirrorRoomRitual>(true);
                        g.RegisterRoom(mirrorZone);

                        GameObject libInst = Instantiate(libraryPf, new Vector3(1914f, 1800f, 0f), Quaternion.identity);
                        libInst.transform.SetParent(host.transform, false);
                        RoomZone libZone = libInst.GetComponent<RoomPiece>().GetRoomZone();
                        LibraryClue libClue = libInst.GetComponentInChildren<LibraryClue>(true);
                        g.RegisterRoom(libZone);
                        g.AddConnection(mirrorZone, libZone);

                        GameObject pObj = new GameObject("GhostTest_Player");
                        pObj.transform.SetParent(host.transform, false);
                        pObj.AddComponent<BoxCollider2D>();
                        PlayerStats pStats = pObj.AddComponent<PlayerStats>();
                        pStats.ResetStats();
                        PlayerRoomTracker pTrack = pObj.AddComponent<PlayerRoomTracker>();
                        PlayerGunCombat gunCombat = pObj.AddComponent<PlayerGunCombat>();

                        gm.ResetForNewRun();
                        qjm.ResetForNewRun();
                        sm.ResetScenarios();
                        sm.TriggerHaunt(ScenarioType.Ghost, mirrorZone);
                        MonsterStats ghost = hsm.SpawnedBoss;
                        ghost.SetCurrentRoom(mirrorZone);
                        pTrack.SetCurrentRoom(mirrorZone);

                        int duelsFired = 0;
                        dcs.OnDuelCompleted += _ => duelsFired++;

                        // A. Without Clue/3 items: standing directly at the Mirror Portal yields combat; standing far allows combat!
                        inv.ResetInventory();
                        inv.AddItem(new ItemData { itemId = "starting_revolver", itemName = "Old Revolver", itemType = ItemType.Gun, bonusDice = 1 });
                        Transform portalAnchor = mirrorInst.transform.Find("MirrorPortalFinale/PortalArchDoor");
                        pObj.transform.position = portalAnchor.position + new Vector3(0f, -1.0f, 0f);
                        Physics2D.SyncTransforms();
                        ritual.RefreshRitualCueVisual(pTrack, inv);
                        bool ritualCueVisibleInHaunt = ritual.RitualCueObject != null && ritual.RitualCueObject.activeSelf;
                        bool combatYieldsAtPortal = !gunCombat.TryAttackMonsterInRoom() && duelsFired == 0;

                        pObj.transform.position = mirrorZone.GetCenterPosition() + new Vector2(3.5f, -4.0f); // far from portal
                        Physics2D.SyncTransforms();
                        bool combatWorksFarFromPortal = gunCombat.TryAttackMonsterInRoom() && duelsFired == 1;

                        // B. With LibraryClue + 3 items AND Ghost still in Mirror Room: combat ALWAYS yields anywhere in Mirror Room & ritual wins!
                        ghost.Configure(MonsterType.Ghost, 4, 3, 2, false, 6);
                        ghost.SetCurrentRoom(mirrorZone);
                        pStats.ResetStats();
                        gm.SetGamePhase(GamePhase.Haunt);
                        qjm.RecordLibraryClue(LibraryClue.ClueText);
                        inv.AddItem(new ItemData { itemId = "i2", itemName = "Armor", itemType = ItemType.Armor });
                        inv.AddItem(new ItemData { itemId = "i3", itemName = "Shoes", itemType = ItemType.Shoes });
                        bool combatYieldsWhenRitualReady = !gunCombat.TryAttackMonsterInRoom() && duelsFired == 1;
                        bool ritualSucceeded = ritual.TryPerformRitual(pTrack, inv);
                        bool ritualCueHiddenAfterWin = ritual.RitualCueObject == null || !ritual.RitualCueObject.activeSelf;

                        Assert(ritualCueVisibleInHaunt && combatYieldsAtPortal && combatWorksFarFromPortal &&
                               combatYieldsWhenRitualReady && ritualSucceeded && gm.CurrentPhase == GamePhase.Victory && ritualCueHiddenAfterWin,
                            "PlaytestFix_MirrorRoomRitual_YieldsCombatWithGhostInRoom_AndVisualCue",
                            $"cueVis={ritualCueVisibleInHaunt}, atPortal={combatYieldsAtPortal}, far={combatWorksFarFromPortal}, readyYield={combatYieldsWhenRitualReady}, won={ritualSucceeded}, cueOff={ritualCueHiddenAfterWin}");

                        // C. LibraryClue direct interaction in Room_Library yields combat when Ghost is in Library + requires roll >= 3!
                        gm.ResetForNewRun();
                        gm.SetGamePhase(GamePhase.Haunt);
                        ghost.Configure(MonsterType.Ghost, 4, 3, 2, false, 6);
                        ghost.SetCurrentRoom(libZone);
                        pTrack.SetCurrentRoom(libZone);
                        pObj.transform.position = libClue.transform.position;
                        Physics2D.SyncTransforms();
                        int duelsBeforeClue = duelsFired;
                        bool combatYieldsAtLibraryClue = !gunCombat.TryAttackMonsterInRoom() && duelsFired == duelsBeforeClue;
                        bool clueThresholdIs3 = libClue.RequiredSanityRoll == 3;
                        bool roll2FailsClue = !libClue.TryInvestigateLibrary(pTrack, forcedRoll: 2) && !libClue.IsCollected;
                        bool roll3PassesClue = libClue.TryInvestigateLibrary(pTrack, forcedRoll: 3) && libClue.IsCollected;

                        Assert(combatYieldsAtLibraryClue && clueThresholdIs3 && roll2FailsClue && roll3PassesClue,
                            "PlaytestFix_LibraryClue_YieldsCombatAndRequiresRoll3",
                            $"yield={combatYieldsAtLibraryClue}, req={libClue.RequiredSanityRoll}, f2={roll2FailsClue}, p3={roll3PassesClue}");

                        // D. Mirror Room Event prop (Prop_Haunted_Mirror) is NOT blocked by MirrorRoomRitual portal radius during Ghost Haunt
                        //    when missing requirements, AND Ritual cue uses Unlit material + Glow Halo!
                        gm.ResetForNewRun();
                        qjm.ResetForNewRun();
                        sm.ResetScenarios();
                        ritual.ResetRitual();
                        inv.ResetInventory();
                        inv.AddItem(new ItemData { itemId = "starting_revolver", itemName = "Old Revolver", itemType = ItemType.Gun, bonusDice = 1 });
                        sm.TriggerHaunt(ScenarioType.Ghost, mirrorZone);
                        RoomEventManager remGhost = host.AddComponent<RoomEventManager>();
                        RoomEventManager.SetInstance(remGhost);
                        remGhost.ResetForNewRun();
                        RoomEventInteractable mirrorEvt = mirrorInst.GetComponentInChildren<RoomEventInteractable>(true);
                        pTrack.SetCurrentRoom(mirrorZone);
                        pObj.transform.position = mirrorEvt.transform.position;
                        Physics2D.SyncTransforms();
                        ritual.RefreshRitualCueVisual(pTrack, inv);
                        bool propNotInterceptedByPortal = !ritual.IsPlayerAtRitualPortal(pTrack) && !ritual.ShouldClaimInteractKey(pTrack, inv);
                        bool ritualCueUnlit = ritual.RitualCueRenderer != null && ritual.RitualCueRenderer.sharedMaterial != null &&
                                              (ritual.RitualCueRenderer.sharedMaterial.shader.name.Contains("Unlit") ||
                                               ritual.RitualCueRenderer.sharedMaterial.shader.name.Contains("Sprites/Default")) &&
                                              ritual.RitualCueGlowRenderer != null && ritual.RitualCueGlowRenderer.gameObject.activeSelf;
                        Assert(propNotInterceptedByPortal && ritualCueUnlit,
                            "PlaytestFix_MirrorRoomEventProp_NotInterceptedByPortalRadius_AndRitualCueUnlit",
                            $"notIntercepted={propNotInterceptedByPortal}, cueUnlit={ritualCueUnlit}");

                        // E. Ghost Haunt in Room_Library with RoomEventManager ACTIVE & Ghost camping Library:
                        //    standing right at ClueVisual yields PlayerGunCombat and lets RoomEventInteractable grant the Library Clue!
                        DestroyImmediate(libInst);
                        GameObject freshLibInst = Instantiate(libraryPf, new Vector3(1914f, 1800f, 0f), Quaternion.identity);
                        freshLibInst.transform.SetParent(host.transform, false);
                        RoomZone freshLibZone = freshLibInst.GetComponent<RoomPiece>().GetRoomZone();
                        g.RegisterRoom(freshLibZone);
                        MonsterStats ghostInLib = hsm.SpawnedBoss;
                        ghostInLib.Configure(MonsterType.Ghost, 4, 3, 2, false, 6);
                        ghostInLib.SetCurrentRoom(freshLibZone);
                        RoomEventInteractable libEvt = freshLibInst.GetComponentInChildren<RoomEventInteractable>(true);
                        pStats.ResetStats();
                        pTrack.SetCurrentRoom(freshLibZone);
                        pObj.transform.position = libEvt.transform.position;
                        Physics2D.SyncTransforms();
                        int duelsBeforeLibEvt = duelsFired;
                        bool combatYieldsForGhostHauntLibEvent = !gunCombat.TryAttackMonsterInRoom() && duelsFired == duelsBeforeLibEvt;
                        bool libEvtTriggeredWithGhostPresent = libEvt.TryTriggerInteraction(pTrack) && MirrorRoomRitual.HasCollectedLibraryClue();
                        Assert(combatYieldsForGhostHauntLibEvent && libEvtTriggeredWithGhostPresent,
                            "PlaytestFix_GhostHauntLibraryClueEvent_YieldsCombatAndGrantsClueWithGhostPresent",
                            $"yield={combatYieldsForGhostHauntLibEvent}, triggered={libEvtTriggeredWithGhostPresent}, hasClue={MirrorRoomRitual.HasCollectedLibraryClue()}");
                    }
                    finally
                    {
                        DestroyImmediate(host);
                        MansionGraph.SetInstance(prevG);
                        InventoryManager.SetInstance(prevI);
                        DiceCombatSystem.SetInstance(prevC);
                        GameManager.SetInstance(prevGM);
                        ScenarioManager.SetInstance(prevSM);
                        HauntSpawnManager.SetInstance(prevHSM);
                        QuestJournalManager.SetInstance(prevQJM);
                        RoomEventManager.SetInstance(prevREM);
                    }
                }
            }

            // 3. Raised Dice Roll Thresholds: Room Events (<=2 Low, ==3 Mid, >=4 High),
            //    4 Random Ambush Cards (>=3), Toxic Flower (>=3), Maniac Roar (>=3), & UI Letter Text
            {
                bool tiersOk = RoomEventCatalog.ClassifyRollTotal(0) == RoomEventTier.Low &&
                               RoomEventCatalog.ClassifyRollTotal(1) == RoomEventTier.Low &&
                               RoomEventCatalog.ClassifyRollTotal(2) == RoomEventTier.Low &&
                               RoomEventCatalog.ClassifyRollTotal(3) == RoomEventTier.Mid &&
                               RoomEventCatalog.ClassifyRollTotal(4) == RoomEventTier.High &&
                               RoomEventCatalog.ClassifyRollTotal(5) == RoomEventTier.High;
                Assert(tiersOk, "PlaytestFix_RoomEventThresholds_LowLE2_Mid3_HighGE4");

                bool allAmbushCardsThreshold3 = true;
                foreach (var card in RandomMansionEventManager.AllCards)
                {
                    if (card.passThreshold != 3) allAmbushCardsThreshold3 = false;
                }
                Assert(allAmbushCardsThreshold3, "PlaytestFix_RandomAmbushCards_AllPassThreshold3");

                GameObject host = new GameObject("Test_Playtest_Thresholds");
                RandomMansionEventManager prevRme = RandomMansionEventManager.Instance;
                MansionLightingManager prevLm = MansionLightingManager.Instance;
                TurnManager prevTm = TurnManager.Instance;
                try
                {
                    RandomMansionEventManager.SetInstance(null);
                    MansionLightingManager.SetInstance(null);
                    TurnManager.SetInstance(null);

                    RandomMansionEventManager rme = host.AddComponent<RandomMansionEventManager>(); RandomMansionEventManager.SetInstance(rme);
                    MansionLightingManager lm = host.AddComponent<MansionLightingManager>(); MansionLightingManager.SetInstance(lm);
                    TurnManager tm = host.AddComponent<TurnManager>(); TurnManager.SetInstance(tm);

                    GameObject rmObj = new GameObject("Study"); rmObj.transform.SetParent(host.transform, false);
                    RoomZone rmZone = rmObj.AddComponent<RoomZone>(); rmZone.roomName = "Study";

                    GameObject pObj = new GameObject("Thresh_Player"); pObj.transform.SetParent(host.transform, false);
                    PlayerStats ps = pObj.AddComponent<PlayerStats>(); ps.ResetStats(); ps.Heal(StatType.Sanity, 5);
                    PlayerRoomTracker pt = pObj.AddComponent<PlayerRoomTracker>(); pt.SetCurrentRoom(rmZone);

                    // Ambush Card: Roll 2 FAILS, Roll 3 PASSES
                    var failCard = rme.ResolveCardImmediate(RandomMansionCardId.CryptScream, rmZone, ps, null, forcedRollTotal: 2);
                    var passCard = rme.ResolveCardImmediate(RandomMansionCardId.RottenFloorboards, rmZone, ps, null, forcedRollTotal: 3);
                    Assert(!failCard.passed && passCard.passed,
                        "PlaytestFix_AmbushCards_Roll2Fails_Roll3Passes",
                        $"r2Pass={failCard.passed}, r3Pass={passCard.passed}");

                    // Maniac Roar: Roll 2 PANICS (+1 penalty), Roll 3 RESISTS (0 penalty)
                    GameObject bossObj = new GameObject("Roar_Maniac"); bossObj.transform.SetParent(host.transform, false);
                    MonsterStats maniac = bossObj.AddComponent<MonsterStats>();
                    maniac.Configure(MonsterType.Maniac, 5, 2, 0, true, 10);
                    maniac.SetCurrentRoom(rmZone);

                    tm.ResetForNewRun();
                    tm.ExecuteBossActivePower(maniac, pt, ps, null, forcedSanityRollTotal: 2);
                    bool roar2Panicked = tm.PendingNextTurnStepPenalty == 1;
                    tm.ResetForNewRun();
                    tm.ExecuteBossActivePower(maniac, pt, ps, null, forcedSanityRollTotal: 3);
                    bool roar3Resisted = tm.PendingNextTurnStepPenalty == 0;
                    Assert(roar2Panicked && roar3Resisted,
                        "PlaytestFix_ManiacRoar_Roll2Panics_Roll3Resists",
                        $"r2={roar2Panicked}, r3={roar3Resisted}");

                    // UI RoomEventLetterView reflects updated thresholds (>= 4, = 3, <= 2) and Ambush (>= 3, <= 2)
                    Canvas cv = host.AddComponent<Canvas>();
                    cv.renderMode = RenderMode.ScreenSpaceOverlay;
                    RoomEventLetterView letter = host.AddComponent<RoomEventLetterView>();
                    letter.Initialize(host.transform, null);
                    RoomEventCatalog.TryGetEvent("Study", out RoomEventDefinition studyDef);
                    letter.Show(studyDef, 3, null);
                    bool roomLetterUiUpdated = letter.DisplayedChallengeInfo.Contains(">= 4") &&
                                               letter.DisplayedChallengeInfo.Contains("= 3") &&
                                               letter.DisplayedChallengeInfo.Contains("<= 2");
                    letter.Hide();
                    letter.ShowAmbushCard(RandomMansionEventManager.GetDefinition(RandomMansionCardId.CryptScream), 3, null);
                    bool ambushLetterUiUpdated = letter.DisplayedChallengeInfo.Contains("Không xúc xắc") &&
                                                 letter.DisplayedChallengeInfo.Contains("3 phím");
                    letter.Hide();

                    Assert(roomLetterUiUpdated && ambushLetterUiUpdated,
                        "PlaytestFix_RoomEventLetterView_DisplaysRaisedThresholdsAccurately",
                        $"roomUi={roomLetterUiUpdated}, ambushUi={ambushLetterUiUpdated}");
                }
                finally
                {
                    ModalInputLock.ReleaseAll();
                    DestroyImmediate(host);
                    RandomMansionEventManager.SetInstance(prevRme);
                    MansionLightingManager.SetInstance(prevLm);
                    TurnManager.SetInstance(prevTm);
                }
            }
        }

        private void TestWave3_PreGameVictoryAudioAndVFX()
        {
            // Backup PlayerPrefs so tests never pollute real user progression or settings
            int prevManiacUnlock = PlayerPrefs.GetInt(BossCodexProgress.PrefManiacUnlocked, 0);
            int prevManiacWins = PlayerPrefs.GetInt(BossCodexProgress.PrefManiacWins, 0);
            int prevGhostUnlock = PlayerPrefs.GetInt(BossCodexProgress.PrefGhostUnlocked, 0);
            int prevGhostWins = PlayerPrefs.GetInt(BossCodexProgress.PrefGhostWins, 0);
            int prevSeenIntro = PlayerPrefs.GetInt(BossCodexProgress.PrefSeenIntroQuestBook, 0);
            float prevMaster = PlayerPrefs.GetFloat(AudioManager.PrefMasterVolume, 0.85f);
            float prevBgm = PlayerPrefs.GetFloat(AudioManager.PrefBgmVolume, 0.65f);
            float prevSfx = PlayerPrefs.GetFloat(AudioManager.PrefSfxVolume, 0.90f);
            int prevMuted = PlayerPrefs.GetInt(AudioManager.PrefMuted, 0);

            GameObject host = new GameObject("Test_Wave3_PreGameVictoryAudioVFX");
            AudioManager prevAudio = AudioManager.Instance;
            DiceCombatSystem prevCombat = DiceCombatSystem.Instance;
            MansionGraph prevGraph = MansionGraph.Instance;

            try
            {
                // 1. SoundLibrarySO coverage across EVERY SoundId (except None)
                SoundLibrarySO lib = Resources.Load<SoundLibrarySO>(SoundLibrarySO.DefaultResourcesPath);
                bool allSoundIdsBound = lib != null;
                int checkedSoundIds = 0;
                if (lib != null)
                {
                    lib.RebuildLookup();
                    foreach (SoundId sid in Enum.GetValues(typeof(SoundId)))
                    {
                        if (sid == SoundId.None) continue;
                        checkedSoundIds++;
                        if (!lib.TryGetEntry(sid, out SoundEntry entry) || entry.clip == null || entry.clip.length <= 0f)
                        {
                            allSoundIdsBound = false;
                            break;
                        }
                    }
                }
                Assert(allSoundIdsBound && checkedSoundIds >= 60,
                    "Wave3_SoundLibrarySO_AllSoundIdsBoundWithValidClips",
                    $"lib={lib != null}, count={checkedSoundIds}, allBound={allSoundIdsBound}");

                // 2. AudioManager persistence, root placement & per-SoundId cooldown throttling
                AudioManager.SetInstance(null);
                GameObject managersDummy = new GameObject("[System_Managers]_TestCheck");
                managersDummy.transform.SetParent(host.transform, false);
                AudioManager am = AudioManager.EnsureInstance();
                am.ResetCooldownsForTest();
                am.SetMasterVolume(0.42f);
                am.SetBgmVolume(0.33f);
                am.SetSfxVolume(0.77f);
                am.SetMuted(true);
                am.LoadSettings();
                bool prefsPersisted = Mathf.Approximately(am.MasterVolume, 0.42f) &&
                                      Mathf.Approximately(am.BgmVolume, 0.33f) &&
                                      Mathf.Approximately(am.SfxVolume, 0.77f) &&
                                      am.IsMuted;
                am.SetMuted(false);
                bool rootNotUnderManagers = am.transform.parent == null;
                bool firstWallSealPlayed = am.PlaySfx(SoundId.Sfx_Wall_Seal);
                bool secondWallSealThrottled = !am.PlaySfx(SoundId.Sfx_Wall_Seal);
                Assert(prefsPersisted && rootNotUnderManagers && firstWallSealPlayed && secondWallSealThrottled,
                    "Wave3_AudioManager_PersistenceRootPlacementAndCooldown",
                    $"prefs={prefsPersisted}, root={rootNotUnderManagers}, first={firstWallSealPlayed}, throttled={secondWallSealThrottled}");
                if (am != null && am.gameObject != null) DestroyImmediate(am.gameObject);

                // 3. BossCodexProgress persistence & reset + intro QuestBook flag
                BossCodexProgress.ResetCodex();
                bool codexEmpty = BossCodexProgress.UnlockedCount == 0 &&
                                  !BossCodexProgress.IsUnlocked(ScenarioType.Maniac) &&
                                  !BossCodexProgress.IsUnlocked(ScenarioType.Ghost);
                BossCodexProgress.UnlockBoss(ScenarioType.Maniac);
                bool maniacOnly = BossCodexProgress.UnlockedCount == 1 &&
                                  BossCodexProgress.IsUnlocked(ScenarioType.Maniac) &&
                                  BossCodexProgress.GetWinCount(ScenarioType.Maniac) == 1 &&
                                  !BossCodexProgress.IsUnlocked(ScenarioType.Ghost);
                BossCodexProgress.UnlockBoss(ScenarioType.Ghost);
                bool bothUnlocked = BossCodexProgress.UnlockedCount == 2 &&
                                    BossCodexProgress.IsUnlocked(ScenarioType.Ghost) &&
                                    BossCodexProgress.GetWinCount(ScenarioType.Ghost) == 1;
                BossCodexProgress.ResetCodex();
                bool codexResetOk = BossCodexProgress.UnlockedCount == 0;

                BossCodexProgress.ResetIntroQuestBookSeen();
                bool introNotSeen = !BossCodexProgress.HasSeenIntroQuestBook;
                BossCodexProgress.MarkIntroQuestBookSeen();
                bool introSeen = BossCodexProgress.HasSeenIntroQuestBook;

                Assert(codexEmpty && maniacOnly && bothUnlocked && codexResetOk && introNotSeen && introSeen,
                    "Wave3_BossCodexProgress_UnlockWinCountResetAndIntroFlag",
                    $"empty={codexEmpty}, m={maniacOnly}, both={bothUnlocked}, reset={codexResetOk}, intro={introNotSeen}/{introSeen}");

                // 4. Standalone Boss Portraits via Resources.Load
                Sprite maniacPortrait = BossCodexProgress.LoadPortraitSprite(ScenarioType.Maniac);
                Sprite ghostPortrait = BossCodexProgress.LoadPortraitSprite(ScenarioType.Ghost);
                Assert(maniacPortrait != null && ghostPortrait != null && maniacPortrait != ghostPortrait,
                    "Wave3_BossCodex_StandalonePortraitsLoadedFromResources",
                    $"maniac={maniacPortrait != null}, ghost={ghostPortrait != null}");

                // 5. VictoryBossModalView 2-Step Flow (Celebration -> BossDossier -> Back -> HideAll)
                Canvas cv = host.AddComponent<Canvas>();
                cv.renderMode = RenderMode.ScreenSpaceOverlay;
                VictoryBossModalView vbm = host.AddComponent<VictoryBossModalView>();
                vbm.Initialize(host.transform, null, null, null);
                vbm.ShowForScenario(ScenarioType.Maniac, "Hạ Kẻ Sát Nhân!");
                bool mStep1 = vbm.CurrentStep == VictoryStep.Celebration &&
                              vbm.IsCelebrationStepVisible &&
                              !vbm.IsBossDossierStepVisible &&
                              vbm.ActiveDisplayedDossierText.Contains("ĐIỀU KIỆN THẮNG CỦA BOSS");
                vbm.ShowBossDossierStep();
                bool mStep2 = vbm.CurrentStep == VictoryStep.BossDossier &&
                              vbm.IsBossDossierStepVisible &&
                              !vbm.IsCelebrationStepVisible &&
                              vbm.ActiveDisplayedDossierText.Contains("Sát Khí Gầm Rú");
                vbm.ReturnToCelebrationStep();
                bool mBack1 = vbm.CurrentStep == VictoryStep.Celebration && vbm.IsCelebrationStepVisible;

                vbm.ShowForScenario(ScenarioType.Ghost, "Phong ấn Ác Linh!");
                vbm.ShowBossDossierStep();
                bool gStep2 = vbm.IsGhostVictoryVisible &&
                              vbm.IsBossDossierStepVisible &&
                              vbm.ActiveDisplayedDossierText.Contains("5/5 Sức Mạnh Linh Hồn") &&
                              vbm.ActiveDisplayedDossierText.Contains("Tắt Lửa");
                vbm.HideAll();
                bool allHidden = vbm.CurrentStep == VictoryStep.None && !vbm.IsAnyBossVictoryVisible;
                Assert(mStep1 && mStep2 && mBack1 && gStep2 && allHidden,
                    "Wave3_VictoryBossModal_TwoStepCelebrationAndDossierReveal",
                    $"m1={mStep1}, m2={mStep2}, mBack={mBack1}, g2={gStep2}, hide={allHidden}");

                // 6. DuelResult Spatial & Combat Snapshot
                DiceCombatSystem.SetInstance(null);
                DiceCombatSystem dcs = host.AddComponent<DiceCombatSystem>();
                DiceCombatSystem.SetInstance(dcs);
                MansionGraph graph = host.AddComponent<MansionGraph>();
                MansionGraph.SetInstance(graph);

                GameObject rA = new GameObject("SnapRoomA"); rA.transform.SetParent(host.transform, false);
                rA.transform.position = new Vector3(0f, 0f, 0f);
                RoomZone zA = rA.AddComponent<RoomZone>(); zA.roomName = "Foyer";
                GameObject rB = new GameObject("SnapRoomB"); rB.transform.SetParent(host.transform, false);
                rB.transform.position = new Vector3(14f, 0f, 0f);
                RoomZone zB = rB.AddComponent<RoomZone>(); zB.roomName = "Library";
                GameObject rC = new GameObject("SnapRoomC"); rC.transform.SetParent(host.transform, false);
                rC.transform.position = new Vector3(28f, 0f, 0f);
                RoomZone zC = rC.AddComponent<RoomZone>(); zC.roomName = "Study";
                graph.RegisterRoom(zA); graph.RegisterRoom(zB); graph.RegisterRoom(zC);
                graph.AddConnection(zA, zB); graph.AddConnection(zB, zC);

                GameObject pObj = new GameObject("SnapPlayer"); pObj.transform.SetParent(host.transform, false);
                PlayerStats ps = pObj.AddComponent<PlayerStats>(); ps.ResetStats();
                PlayerRoomTracker pt = pObj.AddComponent<PlayerRoomTracker>(); pt.SetCurrentRoom(zA);
                pObj.transform.position = new Vector3(1f, 2f, 0f);

                GameObject mObj = new GameObject("SnapManiac"); mObj.transform.SetParent(host.transform, false);
                MonsterStats maniacStats = mObj.AddComponent<MonsterStats>();
                maniacStats.Configure(MonsterType.Maniac, 5, 2, 0, true, 10);
                maniacStats.SetCurrentRoom(zB);

                DuelResult gunWinManiac = dcs.ExecuteDuelWithRolls(ps, maniacStats, pt, null,
                    playerRoll: 5, monsterRoll: 2, inventory: null, graph: graph, usingGun: true, isRanged: true);
                bool snapGunOk = Vector2.Distance(gunWinManiac.playerWorldPos, new Vector2(1f, 2f)) < 0.05f &&
                                 Vector2.Distance(gunWinManiac.monsterWorldPosBeforeMove, zB.GetCenterPosition()) < 0.05f &&
                                 gunWinManiac.usedGun &&
                                 gunWinManiac.gunWasImmune &&
                                 !gunWinManiac.monsterDefeated;

                maniacStats.Configure(MonsterType.Ghost, 4, 2, 0, false, 3);
                maniacStats.SetCurrentRoom(zB);
                DuelResult lethalGhost = dcs.ExecuteDuelWithRolls(ps, maniacStats, pt, null,
                    playerRoll: 5, monsterRoll: 2, inventory: null, graph: graph, usingGun: true, isRanged: true);
                bool snapLethalOk = lethalGhost.usedGun && !lethalGhost.gunWasImmune && lethalGhost.monsterDefeated;

                Assert(snapGunOk && snapLethalOk,
                    "Wave3_DuelResult_SpatialAndOutcomeSnapshot",
                    $"gunSnap={snapGunOk}, lethalSnap={snapLethalOk}");

                // 7. GameBootstrap.IsGameplayScene guard
                GameObject mmObj = new GameObject("MockMainMenu"); mmObj.transform.SetParent(host.transform, false);
                mmObj.AddComponent<MainMenuController>();
                bool nonGameplayWhenMenuPresent = !GameBootstrap.IsGameplayScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                DestroyImmediate(mmObj);
                bool gameplayWhenNoMenu = GameBootstrap.IsGameplayScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                Assert(nonGameplayWhenMenuPresent && gameplayWhenNoMenu,
                    "Wave3_GameBootstrap_IsGameplaySceneGuard",
                    $"withMenuFalse={nonGameplayWhenMenuPresent}, withoutMenuTrue={gameplayWhenNoMenu}");

                // 8. ToxicFlowerHazard restores initial flower color on ResetHazardCooldown (not stuck red!)
                GameObject tfObj = new GameObject("TestToxicFlower"); tfObj.transform.SetParent(host.transform, false);
                BoxCollider2D tfCol = tfObj.AddComponent<BoxCollider2D>(); tfCol.isTrigger = true;
                SpriteRenderer tfSr = tfObj.AddComponent<SpriteRenderer>();
                Color origFlowerCol = new Color(0.92f, 0.88f, 0.96f, 1f);
                tfSr.color = origFlowerCol;
                ToxicFlowerHazard tf = tfObj.AddComponent<ToxicFlowerHazard>();
                tf.TryApplyHazard(pt, turnOverride: 1, forcedDodgeRollTotal: 4);
                bool tintedOnTrigger = tf.IsLureConsumed;
                tf.ResetHazardCooldown();
                bool restoredColor = Vector4.Distance(tf.CurrentFlowerColor, origFlowerCol) < 0.02f && !tf.IsLureConsumed;
                Assert(tintedOnTrigger && restoredColor,
                    "Wave3_ToxicFlowerHazard_RestoresOriginalColorOnReset",
                    $"triggered={tintedOnTrigger}, restored={restoredColor}, col={tf.CurrentFlowerColor}");

                // 9. MainMenu.unity, BuildSettings & Editor playModeStartScene verification
                var buildScenes = UnityEditor.EditorBuildSettings.scenes;
                bool buildOrderOk = buildScenes != null && buildScenes.Length >= 2 &&
                                    buildScenes[0].enabled && buildScenes[0].path == "Assets/_Game/Scenes/MainMenu.unity" &&
                                    buildScenes[1].enabled && buildScenes[1].path == "Assets/_Game/Scenes/Game.unity";
                string menuYaml = System.IO.File.Exists("Assets/_Game/Scenes/MainMenu.unity")
                    ? System.IO.File.ReadAllText("Assets/_Game/Scenes/MainMenu.unity")
                    : "";
                bool menuSceneHasControllerAndInput = !string.IsNullOrEmpty(menuYaml) &&
                                                      menuYaml.Contains("MainMenuController") &&
                                                      menuYaml.Contains("InputSystemUIInputModule");
                bool playModeStartOk = !UnityEditor.EditorPrefs.GetBool("HauntedMansion.AlwaysPlayFromMainMenu", true) ||
                                       (UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene != null &&
                                        UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene) == "Assets/_Game/Scenes/MainMenu.unity");
                Assert(buildOrderOk && menuSceneHasControllerAndInput && playModeStartOk,
                    "Wave3_MainMenuScene_BuildSettingsAndInputModule",
                    $"buildOk={buildOrderOk}, menuAssets={menuSceneHasControllerAndInput}, playModeStartOk={playModeStartOk}");
            }
            finally
            {
                ModalInputLock.ReleaseAll();
                DestroyImmediate(host);
                AudioManager.SetInstance(prevAudio);
                DiceCombatSystem.SetInstance(prevCombat);
                MansionGraph.SetInstance(prevGraph);

                // Restore PlayerPrefs exactly
                PlayerPrefs.SetInt(BossCodexProgress.PrefManiacUnlocked, prevManiacUnlock);
                PlayerPrefs.SetInt(BossCodexProgress.PrefManiacWins, prevManiacWins);
                PlayerPrefs.SetInt(BossCodexProgress.PrefGhostUnlocked, prevGhostUnlock);
                PlayerPrefs.SetInt(BossCodexProgress.PrefGhostWins, prevGhostWins);
                PlayerPrefs.SetInt(BossCodexProgress.PrefSeenIntroQuestBook, prevSeenIntro);
                PlayerPrefs.SetFloat(AudioManager.PrefMasterVolume, prevMaster);
                PlayerPrefs.SetFloat(AudioManager.PrefBgmVolume, prevBgm);
                PlayerPrefs.SetFloat(AudioManager.PrefSfxVolume, prevSfx);
                PlayerPrefs.SetInt(AudioManager.PrefMuted, prevMuted);
                PlayerPrefs.Save();
            }
        }

        private void Test_ZeroDice_ItemAndAmbushChallenges()
        {
            // 1. Armory piercing shot evaluation (50% room cap + aligned double-hit + single-hit miss)
            PiercingShotResult doubleHit = ArmoryShootingModalView.EvaluatePiercingShot(
                shooterYPos: 20f,
                chargedLength: 310f,
                maxHalfRoomLen: ArmoryShootingModalView.MaxHalfRoomLength,
                muzzleXPos: ArmoryShootingModalView.MuzzleX,
                l1X: ArmoryShootingModalView.Lane1X,
                m1Y: 12f,
                l2X: ArmoryShootingModalView.Lane2X,
                m2Y: 30f,
                hitRad: ArmoryShootingModalView.HitRadius);

            PiercingShotResult halfCapMiss = ArmoryShootingModalView.EvaluatePiercingShot(
                shooterYPos: 0f,
                chargedLength: 999f,
                maxHalfRoomLen: 350f,
                muzzleXPos: -300f,
                l1X: -150f,
                m1Y: 0f,
                l2X: 120f,
                m2Y: 0f,
                hitRad: 28f);

            PiercingShotResult undercharged = ArmoryShootingModalView.EvaluatePiercingShot(
                shooterYPos: 0f,
                chargedLength: 160f,
                maxHalfRoomLen: ArmoryShootingModalView.MaxHalfRoomLength,
                muzzleXPos: ArmoryShootingModalView.MuzzleX,
                l1X: ArmoryShootingModalView.Lane1X,
                m1Y: 0f,
                l2X: ArmoryShootingModalView.Lane2X,
                m2Y: 0f,
                hitRad: ArmoryShootingModalView.HitRadius);

            Assert(doubleHit.HitBoth &&
                   halfCapMiss.clampedLength == 350f && !halfCapMiss.reachedMonster2 &&
                   undercharged.hitMonster1 && !undercharged.hitMonster2 && !undercharged.HitBoth,
                "ZeroDice_ArmoryPiercingShot_HalfRoomCapAndDoubleHit",
                $"double={doubleHit.HitBoth}, capLen={halfCapMiss.clampedLength}, reach2BeyondHalf={halfCapMiss.reachedMonster2}, under={undercharged.hitMonster1}/{undercharged.hitMonster2}");

            // 2. Translucent lime-green aim arrow asset/runtime sprite check
            Sprite arrowSprite = PixelArtUIGenerator.GetLimeAimArrowSprite();
            Color midPx = arrowSprite != null ? arrowSprite.texture.GetPixel(24, 10) : Color.clear;
            bool arrowOk = arrowSprite != null &&
                           arrowSprite.texture != null &&
                           arrowSprite.texture.width == 64 &&
                           arrowSprite.texture.height == 20 &&
                           midPx.a > 0.45f && midPx.a < 0.90f &&
                           midPx.g > midPx.r && midPx.g > midPx.b;
            Assert(arrowOk,
                "ZeroDice_LimeAimArrowSprite_TranslucentAndCrisp",
                $"sprite={arrowSprite != null}, px={midPx}");

            // 3. Attic 4-node Lights-Out toggle reversibility
            bool[] lights = { true, true, true, true };
            MicroChallengeModalView.ToggleLightsOut(lights, 1);
            bool turnedOff = !MicroChallengeModalView.AreAllLit(lights) && !lights[0] && !lights[1] && !lights[2] && lights[3];
            MicroChallengeModalView.ToggleLightsOut(lights, 1);
            bool restoredAll = MicroChallengeModalView.AreAllLit(lights);
            Assert(turnedOff && restoredAll,
                "ZeroDice_AtticLightsOut_ToggleSymmetry",
                $"turnedOff={turnedOff}, restored={restoredAll}");

            // 4. RandomMansionEventManager resolves 0-dice challenge outcomes
            GameObject host = new GameObject("ZeroDiceAmbushTestHost");
            RandomMansionEventManager prevMgr = RandomMansionEventManager.Instance;
            try
            {
                PlayerStats ps = host.AddComponent<PlayerStats>();
                ps.ResetStats();
                RoomZone rz = host.AddComponent<RoomZone>();
                rz.roomName = "Laboratory";
                RandomMansionEventManager mgr = host.AddComponent<RandomMansionEventManager>();
                RandomMansionEventManager.SetInstance(mgr);

                RandomMansionCardResult passRes = mgr.ResolveCardFromChallengeOutcome(RandomMansionCardId.ShadowHand, true, rz, ps, null);
                RandomMansionCardResult failRes = mgr.ResolveCardFromChallengeOutcome(RandomMansionCardId.CryptScream, false, rz, ps, null);

                bool ambushZeroDiceOk =
                    passRes.passed && passRes.rolls.Length == 0 && passRes.damageAmount == 0 &&
                    !failRes.passed && failRes.rolls.Length == 0 && failRes.damageAmount == 1 &&
                    ps.Sanity == 2;
                Assert(ambushZeroDiceOk,
                    "ZeroDice_AmbushChallengeResolution_ZeroDiceAndCorrectEffects",
                    $"pass={passRes.passed}/{passRes.rolls.Length}, fail={failRes.passed}/{failRes.rolls.Length}, sanity={ps.Sanity}");
            }
            finally
            {
                RandomMansionEventManager.SetInstance(prevMgr);
                DestroyImmediate(host);
            }
        }
#endif
    }
}
