namespace HauntedMansion.Audio
{
    /// <summary>
    /// All audio cues across the 5 soundscape layers of Haunted Mansion.
    /// </summary>
    public enum SoundId
    {
        None = 0,

        // Layer 1 — BGM & Ambience
        Bgm_Title = 1,
        Bgm_Exploration = 2,
        Bgm_Haunt_Maniac = 3,
        Bgm_Haunt_Ghost = 4,
        Amb_MansionWind = 5,
        Sfx_Heartbeat_Low = 6,
        Sfx_Heartbeat_Fast = 7,

        // Layer 2 — World, Doors, Rooms & Footsteps
        Sfx_Footstep_Wood = 100,
        Sfx_Footstep_Stone = 101,
        Sfx_Door_CreakOpen = 102,
        Sfx_Door_SlamEntry = 103,
        Sfx_Room_Rotate = 104,
        Sfx_Room_PlaceThud = 105,
        Sfx_Room_Connect = 106,
        Sfx_Room_Invalid = 107,
        Sfx_Wall_Seal = 108,
        Sfx_Mansion_Lockdown = 109,
        Sfx_Room_Discover = 110,

        // Layer 3 — Boss & Scenario
        Sfx_Haunt_Trigger = 200,
        Sfx_Boss_ManiacStep = 201,
        Sfx_Boss_ManiacRoar = 202,
        Sfx_Boss_GhostWhisper = 203,
        Sfx_Boss_GhostSnuff = 204,
        Sfx_Boss_Ambush = 205,
        Sfx_Minion_Spawn = 206,
        Sfx_Minion_Sacrifice = 207,
        Sfx_Trap_LeverLocked = 208,
        Sfx_Trap_LeverPull = 209,
        Sfx_Chandelier_Fall = 210,
        Sfx_Chandelier_Crash = 211,
        Sfx_Mirror_Fail = 212,
        Sfx_Mirror_RitualBanish = 213,

        // Layer 4 — Combat & Dice
        Sfx_Dice_ShakeLoop = 300,
        Sfx_Dice_Throw = 301,
        Sfx_Dice_Bounce = 302,
        Sfx_Dice_Win = 303,
        Sfx_Dice_Lose = 304,
        Sfx_Gun_LockOn = 305,
        Sfx_Gun_ShotSalt = 306,
        Sfx_Hit_SaltGhost = 307,
        Sfx_Hit_RicochetImmune = 308,
        Sfx_Hit_SanityWave = 309,
        Sfx_Boss_SlashPlayer = 310,
        Sfx_Boss_SpectralHitPlayer = 311,
        Sfx_Player_ArmorBlock = 312,
        Sfx_Item_DropClatter = 313,
        Sfx_Knockback_Stun = 314,
        Sfx_SoulPower_Gain = 315,

        // Layer 5 — Events, Hazards, Items & UI
        Sfx_Event_LetterOpen = 400,
        Sfx_Event_BuffGood = 401,
        Sfx_Event_CurseBad = 402,
        Sfx_Hazard_SpikeTrap = 403,
        Sfx_Hazard_ToxicFlower = 404,
        Sfx_Hazard_RottenFloor = 405,
        Sfx_Item_ChestOpen = 406,
        Sfx_Item_Pickup = 407,
        Sfx_Clue_Found = 408,
        Sfx_Book_Open = 409,
        Sfx_Book_PageTurn = 410,
        Sfx_Ui_Click = 411,
        Sfx_Ui_Hover = 412,
        Sfx_Victory_Sting = 413,
        Sfx_Dossier_Unseal = 414,
        Sfx_GameOver_Sting = 415,
        Sfx_Setpoint_Rewind = 416
    }
}
