using UnityEngine;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    /// <summary>
    /// Ghost Controller (Week 3 Haunt Scenario 1)
    /// Might: 2, Speed: 3, Sanity/Soul Power: 2 (max 5).
    /// Ghost attacks player Sanity directly, moves up to Speed (3) rooms per turn via BFS.
    /// Soul Power increases when Minions sacrifice (up to 5 pips).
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

        protected override void OnReachedPlayerRoom(PlayerStats playerStats)
        {
            if (playerStats == null)
                return;

            Debug.LogWarning("[GhostController] Ghost ambushed Player! Attacking Sanity directly (-1 Sanity).");
            playerStats.TakeDamage(StatType.Sanity, 1);
        }
    }
}
