namespace HauntedMansion.Audio
{
    // Enum liệt kê toàn bộ mã hiệu âm thanh xuyên suốt 5 lớp âm thanh (soundscape) của Haunted Mansion
    public enum SoundId
    {
        None = 0, // Không phát âm thanh nào

        // Layer 1 — Nhạc nền (BGM) và âm thanh môi trường
        Bgm_Title = 1, // Nhạc nền màn hình chính
        Bgm_Exploration = 2, // Nhạc nền lúc khám phá dinh thự
        Bgm_Haunt_Maniac = 3, // Nhạc nền kịch tính khi Boss Maniac xuất hiện
        Bgm_Haunt_Ghost = 4, // Nhạc nền ma quái khi Boss Ghost xuất hiện
        Amb_MansionWind = 5, // Tiếng gió rít nền bên trong dinh thự
        Sfx_Heartbeat_Low = 6, // Tiếng nhịp tim đập chậm khi chỉ số còn thấp
        Sfx_Heartbeat_Fast = 7, // Tiếng nhịp tim đập dồn dập khi nguy hiểm cận kề

        // Layer 2 — Thế giới, cửa, phòng và bước chân
        Sfx_Footstep_Wood = 100, // Tiếng bước chân trên sàn gỗ
        Sfx_Footstep_Stone = 101, // Tiếng bước chân trên sàn đá
        Sfx_Door_CreakOpen = 102, // Tiếng cửa kẽo kẹt mở ra
        Sfx_Door_SlamEntry = 103, // Tiếng sầm cửa khi mới bước vào dinh thự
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
        Sfx_Minion_Sacrifice = 207, // Mã âm thanh khi tay sai bị hiến tế để tăng sức mạnh cho Ghost
        Sfx_Trap_LeverLocked = 208, // Mã âm thanh báo cần gạt bẫy đang bị khóa chưa kéo được
        Sfx_Trap_LeverPull = 209, // Mã âm thanh khi kéo cần gạt kích hoạt bẫy hầm rượu
        Sfx_Chandelier_Fall = 210, // Mã âm thanh đèn chùm bắt đầu rơi từ trần xuống
        Sfx_Chandelier_Crash = 211, // Mã âm thanh đèn chùm vỡ tan khi chạm sàn
        Sfx_Mirror_Fail = 212, // Mã âm thanh khi thực hiện nghi lễ trừ tà trước gương thất bại
        Sfx_Mirror_RitualBanish = 213, // Mã âm thanh khi nghi lễ gương thành công và xua đuổi Ghost

        // Layer 4 — Chiến đấu và xúc xắc
        Sfx_Dice_ShakeLoop = 300, // Tiếng lắc xúc xắc lặp lại trong hộp
        Sfx_Dice_Throw = 301, // Tiếng ném xúc xắc ra khay
        Sfx_Dice_Bounce = 302, // Tiếng xúc xắc nảy va vào thành khay
        Sfx_Dice_Win = 303, // Âm thanh báo người chơi thắng lượt đổ xúc xắc
        Sfx_Dice_Lose = 304, // Âm thanh báo người chơi thua lượt đổ xúc xắc
        Sfx_Gun_LockOn = 305, // Tiếng khóa mục tiêu khi ngắm bắn tầm xa
        Sfx_Gun_ShotSalt = 306, // Tiếng nổ súng bắn đạn muối bạc
        Sfx_Hit_SaltGhost = 307, // Tiếng đạn muối trúng Ghost hoặc tay sai
        Sfx_Hit_RicochetImmune = 308, // Tiếng đạn nảy bật ra khi mục tiêu miễn nhiễm đạn
        Sfx_Hit_SanityWave = 309, // Tiếng sóng tinh thần Sanity đánh trúng đối thủ
        Sfx_Boss_SlashPlayer = 310, // Tiếng Boss Maniac vung dao chém trúng người chơi
        Sfx_Boss_SpectralHitPlayer = 311, // Tiếng đòn đánh ma quái của Ghost/tay sai trúng người chơi
        Sfx_Player_ArmorBlock = 312, // Tiếng áo giáp chặn bớt sát thương cho người chơi
        Sfx_Item_DropClatter = 313, // Tiếng vật phẩm rơi lạch cạch xuống đất
        Sfx_Knockback_Stun = 314, // Tiếng bị đẩy lùi kèm hiệu ứng choáng
        Sfx_SoulPower_Gain = 315, // Tiếng Ghost hút thêm năng lượng linh hồn

        // Layer 5 — Sự kiện, cạm bẫy, vật phẩm và giao diện UI
        Sfx_Event_LetterOpen = 400, // Tiếng mở phong thư sự kiện
        Sfx_Event_BuffGood = 401, // Âm thanh khi nhận hiệu ứng có lợi từ sự kiện
        Sfx_Event_CurseBad = 402, // Âm thanh khi dính lời nguyền hoặc bất lợi từ sự kiện
        Sfx_Hazard_SpikeTrap = 403, // Tiếng bẫy gai bật lên đâm trúng nhân vật
        Sfx_Hazard_ToxicFlower = 404, // Tiếng hoa độc phun khí/độc tố
        Sfx_Hazard_RottenFloor = 405, // Tiếng sàn gỗ mục vỡ sập
        Sfx_Item_ChestOpen = 406, // Tiếng mở rương vật phẩm
        Sfx_Item_Pickup = 407, // Tiếng nhặt vật phẩm vào túi đồ
        Sfx_Clue_Found = 408, // Âm thanh báo tìm thấy manh mối mới
        Sfx_Book_Open = 409, // Tiếng mở sổ tay nhiệm vụ
        Sfx_Book_PageTurn = 410, // Tiếng lật trang trong sổ tay nhiệm vụ
        Sfx_Ui_Click = 411, // Tiếng nhấn nút giao diện
        Sfx_Ui_Hover = 412, // Tiếng di chuột qua nút giao diện
        Sfx_Victory_Sting = 413, // Nhạc hiệu chiến thắng kết thúc màn chơi
        Sfx_Dossier_Unseal = 414, // Tiếng mở niêm phong hồ sơ phá án
        Sfx_GameOver_Sting = 415, // Nhạc hiệu thất bại khi thua cuộc
        Sfx_Setpoint_Rewind = 416 // Âm thanh tua ngược về điểm lưu an toàn
    }
}
