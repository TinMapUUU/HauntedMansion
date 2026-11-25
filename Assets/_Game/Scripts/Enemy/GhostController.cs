using UnityEngine;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    /// <summary>
    /// Ghost Controller (Haunt Scenario — Ác Linh)
    /// Might: 2, Speed: 3 (rolls 2 movement dice, min 1 step), Soul Power: 2 (max 5).
    /// On reaching Player's room, triggers a 2-sided Sanity Ambush Dice Duel (with Armor damage reduction).
    /// </summary>
    public class GhostController : MonsterController
    {
        public const int MaxSoulPower = 5;
        public const int DefaultMight = 2;
        public const int DefaultSpeed = 3;
        public const int DefaultSoulPower = 2;

        public int CurrentSoulPower => Stats != null ? Stats.SoulPower : DefaultSoulPower;

        protected override void Awake()
        {
            base.Awake();
            InitializeGhostStats();
        }

        public void InitializeGhostStats()
        {
            if (Stats != null)
            {
                Stats.Configure(MonsterType.Ghost, mightVal: DefaultMight, speedVal: DefaultSpeed, soulVal: DefaultSoulPower, gunImmunity: false);
            }
        }

        public override int GetMovementDiceCount()
        {
            return 2; // floor(3 * 2 / 3) = 2 dice, min 1 step
        }
    }
}
