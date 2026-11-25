using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using TMPro;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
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

        // 2. Dice System Expected Value (5/6 = 0.833)
        private void Test_DiceSystem_ExpectedValue()
        {
            int total = 0;
            int count = 10000;
            for (int i = 0; i < count; i++)
            {
                total += DiceSystem.RollSingleDie();
            }
            float avg = (float)total / count;
            float expected = 5.0f / 6.0f; // 0.8333...
            bool closeEnough = Mathf.Abs(avg - expected) < 0.05f;
            Assert(closeEnough, "DiceSystem_ExpectedValue_ConvergesTo_0.833", $"Average was {avg:F3}, expected {expected:F3}");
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

        // 7. Inventory Ammo & Armor
        private void Test_Inventory_AmmoAndArmor()
        {
            GameObject go = new GameObject("Test_Inventory2");
            InventoryManager inv = go.AddComponent<InventoryManager>();
            inv.ResetInventory();

            ItemData gun = new ItemData { itemId = "gun", itemName = "Revolver", itemType = ItemType.Gun, ammo = 2 };
            inv.AddItem(gun);
            Assert(inv.HasGun && inv.GunAmmo == 2, "Inventory_GunAmmo_Tracking");

            bool consumed = inv.ConsumeGunAmmo(1);
            Assert(consumed && inv.GunAmmo == 1, "Inventory_ConsumeAmmo_Success");

            bool consumed2 = inv.ConsumeGunAmmo(1);
            bool consumedFail = inv.ConsumeGunAmmo(1);
            Assert(consumed2 && !consumedFail && inv.GunAmmo == 0, "Inventory_OutOfAmmo_Handled");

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

            // Total deck size must be 9 rooms (1 foyer + 9 deck = 10 total mansion rooms)
            Assert(rpm.RemainingRooms.Count == 9, "Deck_TotalRooms_Is_9");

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
            Assert(normalCount == 3, "Deck_NormalRooms_Count_Is_3");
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

            // 2. Enemy Prefabs (Maniac, Ghost, Minion)
            CheckEnemyPrefab("Assets/_Game/Prefabs/Enemies/Maniac.prefab", MonsterType.Maniac, expectedMight: 4, expectedSpeed: 2, expectedImmune: true, expectedSpritePrefix: "Char_Maniac", isMinion: false);
            CheckEnemyPrefab("Assets/_Game/Prefabs/Enemies/Ghost.prefab", MonsterType.Ghost, expectedMight: 2, expectedSpeed: 3, expectedImmune: false, expectedSpritePrefix: "Char_Ghost", isMinion: false);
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
                           hud.GunSlotText.text.Contains("AMMO 4") &&
                           hud.ShoesSlotText.text.Contains("+1 SPD"),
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
                                if (rName == "Ritual Chamber" && affinity == (int)ScenarioType.None) ritualIsNeutral = true;
                            }
                        }
                        Assert(wineIsManiac && ritualIsNeutral,
                            "Week2_GameScene_RoomDeckScenarioAffinitiesBalanced",
                            $"wineIsManiac={wineIsManiac}, ritualIsNeutral={ritualIsNeutral}");

                        // Verify that all 9 rooms in Game.unity roomDeck are assigned non-null bespoke prefabs (no Room_T/Corner/Straight placeholders)
                        bool allDeckPrefabsAssigned = true;
                        bool hasWeek2Armory = false;
                        bool hasWeek2Laboratory = false;
                        bool hasWeek2Crypt = false;
                        bool hasWeek2Attic = false;
                        bool hasWeek2Conservatory = false;
                        bool hasWeek2MirrorRoom = false;

                        if (deckProp != null && deckProp.arraySize == 9)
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
                            }
                        }
                        else
                        {
                            allDeckPrefabsAssigned = false;
                        }

                        Assert(allDeckPrefabsAssigned && hasWeek2Armory && hasWeek2Laboratory && hasWeek2Crypt &&
                               hasWeek2Attic && hasWeek2Conservatory && hasWeek2MirrorRoom,
                            "Week2_GameScene_RoomDeck_AllMemberC_6RoomsWiredWithoutGenericPlaceholders",
                            $"allAssigned={allDeckPrefabsAssigned}, armory={hasWeek2Armory}, lab={hasWeek2Laboratory}, crypt={hasWeek2Crypt}, attic={hasWeek2Attic}, cons={hasWeek2Conservatory}, mirror={hasWeek2MirrorRoom}");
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
            // 1. EditorBuildSettings must include Game.unity enabled at index 0
            var scenes = UnityEditor.EditorBuildSettings.scenes;
            Assert(scenes != null && scenes.Length > 0 && scenes[0].enabled && scenes[0].path == "Assets/_Game/Scenes/Game.unity",
                "BuildSettings_GameScene_EnabledAtIndex0",
                $"count={scenes?.Length}, first={(scenes != null && scenes.Length > 0 ? scenes[0].path : "none")}");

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

            // 4. URP 2D Lighting
            // 4.1 Global Light: 0.15 intensity, dark night blue-violet
            GameObject lightingManagerHost = new GameObject("Test_LightingHost");
            MansionLightingManager lm = lightingManagerHost.AddComponent<MansionLightingManager>();
            lm.SetupGlobalLight();
            Assert(lm.SceneGlobalLight != null, "Week3_URP2D_GlobalLight_Exists");
            if (lm.SceneGlobalLight != null)
            {
                Assert(Mathf.Abs(lm.SceneGlobalLight.intensity - 0.15f) < 0.02f,
                    "Week3_URP2D_GlobalLight_Intensity_0_15",
                    $"Global light intensity is {lm.SceneGlobalLight.intensity}");
                Assert(lm.SceneGlobalLight.color.b > lm.SceneGlobalLight.color.r,
                    "Week3_URP2D_GlobalLight_Color_BlueViolet",
                    $"Global light color is {lm.SceneGlobalLight.color}");
            }

            // 4.2 Player Lantern Point Light 2D: 5m radius, warm yellow
            GameObject playerHost = new GameObject("Player");
            lm.SetupPlayerLantern();
            Assert(lm.PlayerLanternLight != null, "Week3_URP2D_PlayerLantern_Light_Exists");
            if (lm.PlayerLanternLight != null)
            {
                Assert(Mathf.Abs(lm.PlayerLanternLight.pointLightOuterRadius - 5.0f) < 0.1f,
                    "Week3_URP2D_PlayerLantern_OuterRadius_5m",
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
            // 1. GhostController stats configuration: Might 2, Speed 3, Soul Power 2 (max 5)
            GameObject ghostObj = new GameObject("Test_Ghost_Day11");
            GhostController ghostCtrl = ghostObj.AddComponent<GhostController>();
            ghostCtrl.InitializeGhostStats();
            MonsterStats ghostStats = ghostCtrl.Stats;

            Assert(ghostCtrl != null && ghostStats != null, "GhostController_ComponentAttached");
            Assert(ghostStats.Type == MonsterType.Ghost, "GhostController_MonsterTypeIsGhost");
            Assert(ghostStats.Might == 2, "GhostController_MightIs2", $"might={ghostStats.Might}");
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

            // 3. Ghost attacking player sanity
            GameObject playerObj = new GameObject("Test_Player_Day11");
            PlayerStats playerStats = playerObj.AddComponent<PlayerStats>();
            playerStats.ResetStats();
            int initialSanity = playerStats.Sanity;
            GameObject roomObj = new GameObject("Test_Room_Day11");
            RoomZone room = roomObj.AddComponent<RoomZone>();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(room);
            ghostStats.SetCurrentRoom(room);
            ghostCtrl.ExecuteTurn(tracker, playerStats);
            Assert(playerStats.Sanity == initialSanity - 1, "GhostController_AttacksPlayerSanityDirectly");

            // 4. Ghost Prefab check in AssetDatabase
            GameObject ghostPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Ghost.prefab");
            Assert(ghostPrefab != null, "GhostPrefab_Exists");
            if (ghostPrefab != null)
            {
                MonsterStats prefabStats = ghostPrefab.GetComponent<MonsterStats>();
                GhostController prefabGhostCtrl = ghostPrefab.GetComponent<GhostController>();
                Assert(prefabStats != null && prefabStats.Might == 2 && prefabStats.Speed == 3 && (prefabStats.SoulPower == 2 || prefabStats.InitialSoulPower == 2),
                    "GhostPrefab_StatsConfigured_Might2_Speed3_Soul2");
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
            // 1. Verify 10 RoomDataSO ScriptableObjects
            string[] requiredRooms = new string[]
            {
                "RoomData_Foyer", "RoomData_Study", "RoomData_Armory", "RoomData_Attic",
                "RoomData_Crypt", "RoomData_Laboratory", "RoomData_MirrorRoom",
                "RoomData_Library", "RoomData_Conservatory", "RoomData_WineCellar"
            };

            int validSOCount = 0;
            foreach (var rName in requiredRooms)
            {
                string path = $"Assets/_Game/Data/Rooms/{rName}.asset";
                RoomDataSO so = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>(path);
                if (so != null && !string.IsNullOrEmpty(so.roomName))
                {
                    validSOCount++;
                }
            }
            Assert(validSOCount == 10, "Week3_MemberC_10RoomDataSO_CreatedAndConfigured", $"Found {validSOCount}/10 SO assets");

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

            // A. Player with 0 items cannot perform ritual
            Assert(!ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_0Items_CannotPerform");

            // B. Player with 2 items cannot perform ritual
            inv.AddItem(new ItemData { itemId = "item_1", itemName = "Item 1" });
            inv.AddItem(new ItemData { itemId = "item_2", itemName = "Item 2" });
            Assert(!ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_2Items_CannotPerform");

            // C. Player with 3 items in Mirror Room can perform ritual
            inv.AddItem(new ItemData { itemId = "item_3", itemName = "Item 3" });
            Assert(ritual.CanPerformRitual(tracker, inv), "MirrorRoomRitual_3Items_CanPerform");

            // D. Performing ritual triggers victory
            GameManager prevGm = GameManager.Instance;
            GameManager activeGm = prevGm;
            GameObject tempGmObj = null;
            if (activeGm == null)
            {
                tempGmObj = new GameObject("Test_GM_Ritual");
                activeGm = tempGmObj.AddComponent<GameManager>();
                GameManager.SetInstance(activeGm);
            }
            activeGm.ResetForNewRun();

            bool ritualTriggered = ritual.TryPerformRitual(tracker, inv);
            Assert(ritualTriggered && ritual.IsRitualCompleted, "MirrorRoomRitual_TryPerformRitual_Succeeds");
            Assert(activeGm.CurrentPhase == GamePhase.Victory, "MirrorRoomRitual_TriggersHauntVictory");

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

            // Add gun with 0 ammo
            inv.AddItem(new ItemData { itemId = "empty_gun", itemName = "Empty Gun", itemType = ItemType.Gun, ammo = 0, bonusDice = 2 });
            Assert(inv.HasGun && inv.GunAmmo == 0, "EdgeCase_GunPresentWithZeroAmmo");

            // Setup Ghost in room A
            GameObject ghostObj = new GameObject("Test_Ghost_Edge");
            MonsterStats ghostStats = ghostObj.AddComponent<MonsterStats>();
            ghostStats.Configure(MonsterType.Ghost, mightVal: 2, speedVal: 3, soulVal: 2, gunImmunity: false);
            ghostStats.SetCurrentRoom(zoneA);

            // A. Player duels Ghost with 0-ammo gun -> duel is allowed
            bool duelGhostAllowed = gunCombat.TryAttackMonsterInRoom();
            Assert(duelGhostAllowed, "EdgeCase_PlayerWithZeroAmmoGun_CanDuelGhostWithSanity");

            // B. Sanity duel with 0-ammo gun dealt 0 physical damage to Ghost and pushed Ghost back 2 rooms
            DuelResult zeroAmmoDuel = combatSystem.ExecuteDuelWithRolls(playerStats, ghostStats, tracker, null, playerRoll: 4, monsterRoll: 1, inventory: inv, graph: testGraph);
            Assert(zeroAmmoDuel.isPlayerWinner && zeroAmmoDuel.damage == 0 && ghostStats.Health == 6,
                "EdgeCase_ZeroAmmoGun_GhostTakesZeroDamage");
            Assert(zeroAmmoDuel.pushedBackToRoom == zoneC,
                "EdgeCase_ZeroAmmoGun_GhostPushedBack2Rooms");

            // C. Player with 0-ammo gun tries to attack Maniac -> rejected! (Out of ammo)
            ghostStats.SetCurrentRoom(zoneC); // Move ghost away
            GameObject maniacObj = new GameObject("Test_Maniac_Edge");
            MonsterStats maniacStats = maniacObj.AddComponent<MonsterStats>();
            maniacStats.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true);
            maniacStats.SetCurrentRoom(zoneA);

            bool attackManiacAllowed = gunCombat.TryAttackMonsterInRoom();
            Assert(!attackManiacAllowed, "EdgeCase_ZeroAmmoGun_CannotAttackManiac");

            // D. Player with 1 ammo attacks Ghost -> ammo consumed, salt bullets deal direct damage
            inv.AddGunAmmo(1);
            Assert(inv.GunAmmo == 1, "EdgeCase_Added1Ammo");
            ghostStats.SetCurrentRoom(zoneA);
            DestroyImmediate(maniacObj);

            bool attackGhostWithAmmo = gunCombat.TryAttackMonsterInRoom();
            Assert(attackGhostWithAmmo && inv.GunAmmo == 0, "EdgeCase_AttackGhostWithAmmo_Consumes1Ammo");

            // 2. Real-time Item Pickup in Mirror Room Ritual
            GameObject mirrorRoomObj = new GameObject("Test_Mirror_Edge");
            RoomZone mirrorZone = mirrorRoomObj.AddComponent<RoomZone>();
            mirrorZone.roomName = "Mirror Room";
            mirrorZone.roomType = RoomType.Event;

            MirrorRoomRitual ritual = mirrorRoomObj.AddComponent<MirrorRoomRitual>();
            ritual.Configure(mirrorZone, requiredItems: 3);
            tracker.SetCurrentRoom(mirrorZone);

            inv.ResetInventory();
            inv.AddItem(new ItemData { itemId = "i1", itemName = "Item 1" });
            inv.AddItem(new ItemData { itemId = "i2", itemName = "Item 2" });
            Assert(!ritual.CanPerformRitual(tracker, inv), "EdgeCase_Ritual_2Items_CannotPerform");

            // Pick up 3rd item in room
            inv.AddItem(new ItemData { itemId = "i3", itemName = "Item 3" });
            Assert(ritual.CanPerformRitual(tracker, inv), "EdgeCase_Ritual_3rdItemPickedUpInRoom_DynamicallyCanPerform");

            GameManager prevGm = GameManager.Instance;
            GameManager activeGm = prevGm;
            GameObject tempGm = null;
            if (activeGm == null)
            {
                tempGm = new GameObject("Test_GM_Edge");
                activeGm = tempGm.AddComponent<GameManager>();
                GameManager.SetInstance(activeGm);
            }
            activeGm.ResetForNewRun();

            bool ritualCompleted = ritual.TryPerformRitual(tracker, inv);
            Assert(ritualCompleted && activeGm.CurrentPhase == GamePhase.Victory, "EdgeCase_Ritual_TriggersVictory");
            Assert(!ritual.CanPerformRitual(tracker, inv), "EdgeCase_Ritual_CannotDoublePerformAfterCompletion");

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
            string[] rooms = new string[] { "Armory", "Attic", "Conservatory", "Crypt", "Laboratory", "MirrorRoom", "Library", "WineCellar", "Kitchen" };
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

            // 4. Verify all 10 bespoke rooms have distinct WallThemeSOs, no broken BanquetTable, DoubleWineBarrels only in WineCellar, and all 13 hero props wired
            string[] bespokeRooms = new[]
            {
                "Room_Foyer", "Room_Armory", "Room_Attic", "Room_Conservatory", "Room_Crypt",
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

            Assert(uniqueThemes.Count == 10, "GraphicsUpgrade_All10BespokeRooms_HaveDistinctWallThemes", $"Unique themes={uniqueThemes.Count}");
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
#endif
    }
}
