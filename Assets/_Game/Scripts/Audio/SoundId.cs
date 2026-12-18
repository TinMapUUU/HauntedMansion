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
        Sfx_Room_Rotate = 104, // Mã âm thanh hiệu ứng xoay hướng phòng trước khi đặt lên bản đồ
        Sfx_Room_PlaceThud = 105, // Mã âm thanh tiếng đặt phòng chắc nịch xuống lưới 14x14
        Sfx_Room_Connect = 106, // Mã âm thanh báo hiệu các cửa phòng đã khớp nối thành công
        Sfx_Room_Invalid = 107, // Mã âm thanh cảnh báo khi vị trí đặt phòng bị lỗi hoặc chồng lấn
        Sfx_Wall_Seal = 108, // Mã âm thanh khi cánh cửa cụt được xây bịt lại thành bức tường
        Sfx_Mansion_Lockdown = 109, // Mã âm thanh phong tỏa dinh thự khi đủ 11 phòng và khóa mọi cửa
        Sfx_Room_Discover = 110, // Mã âm thanh vang lên lúc người chơi lần đầu bước vào phòng mới

        // Nhóm âm thanh Layer 3 dành cho Boss và các sự kiện kịch bản
        Sfx_Haunt_Trigger = 200, // Mã âm thanh kịch tính báo hiệu khoảnh khắc giai đoạn Haunt bắt đầu
        Sfx_Boss_ManiacStep = 201, // Mã âm thanh tiếng bước chân nặng nề của Boss Maniac khi truy đuổi
        Sfx_Boss_ManiacRoar = 202, // Mã âm thanh tiếng gầm đe dọa khi Maniac tấn công hoặc dùng kỹ năng
        Sfx_Boss_GhostWhisper = 203, // Mã âm thanh tiếng thì thầm ma quái phát ra quanh thực thể Ghost
        Sfx_Boss_GhostSnuff = 204, // Mã âm thanh tiếng thổi tắt đèn khi Ghost làm mờ tầm nhìn
        Sfx_Boss_Ambush = 205, // Mã âm thanh phục kích bất ngờ khi Boss áp sát vào cùng phòng
        Sfx_Minion_Spawn = 206, // Mã âm thanh báo hiệu các Tay Sai của Boss xuất hiện trên bản đồ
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
