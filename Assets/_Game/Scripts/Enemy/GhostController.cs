using UnityEngine;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    /// <summary>
    /// Ghost Controller (Haunt Scenario — Ác Linh)
    /// Might/Attack: 4, Speed: 3 (rolls 3 movement dice, min 1 step), Soul Power: 2 (max 5).
    /// On reaching Player's room, triggers a 2-sided Sanity Ambush Dice Duel (drains +1 Soul Power on Boss win).
    /// </summary>
    public class GhostController : MonsterController
    {
        public const int MaxSoulPower = 5;
        public const int DefaultMight = 4;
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
            return 3; // 3 dice, min 1 step (balanced for [0,0,0,1,1,2] faces)
        }
    }
}
