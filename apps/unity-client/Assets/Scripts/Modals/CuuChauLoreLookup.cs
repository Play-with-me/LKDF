using System;
using System.Collections.Generic;
using System.Text;

namespace CuuChau.Modals
{
    /// <summary>
    /// Hồ sơ tĩnh một Hiệp Khách trong bộ Cửu Châu Ẩn Kiếm (25 tướng chuẩn).
    /// Bổ sung độ khó (1..3), nhãn vai trò và mẹo tân thủ ngắn gọn (&lt;= 16 từ).
    /// </summary>
    public readonly struct HeroLoreInfo
    {
        public readonly string HeroId;
        public readonly string LegacyId;
        public readonly string NameVi;
        public readonly string TitleVi;
        public readonly string FactionVi;
        public readonly string FactionCode;
        public readonly string SkillNameVi;
        public readonly string SkillDescVi;
        public readonly int MaxHp;
        public readonly bool IsLordCandidate;
        public readonly bool IsFemale;
        public readonly int Difficulty;
        public readonly string RoleTagVi;
        public readonly string BeginnerTipVi;

        public HeroLoreInfo(
            string heroId,
            string legacyId,
            string nameVi,
            string titleVi,
            string factionVi,
            string factionCode,
            string skillNameVi,
            string skillDescVi,
            int maxHp,
            bool isLordCandidate = false,
            bool isFemale = false,
            int difficulty = 1,
            string roleTagVi = "Đa Dụng",
            string beginnerTipVi = "")
        {
            HeroId = heroId;
            LegacyId = legacyId;
            NameVi = nameVi;
            TitleVi = titleVi;
            FactionVi = factionVi;
            FactionCode = factionCode;
            SkillNameVi = skillNameVi;
            SkillDescVi = skillDescVi;
            MaxHp = maxHp;
            IsLordCandidate = isLordCandidate;
            IsFemale = isFemale;
            Difficulty = difficulty < 1 ? 1 : (difficulty > 3 ? 3 : difficulty);
            RoleTagVi = string.IsNullOrWhiteSpace(roleTagVi) ? "Đa Dụng" : roleTagVi;
            BeginnerTipVi = beginnerTipVi ?? string.Empty;
        }
    }

    /// <summary>
    /// Hồ sơ tĩnh một mặt bài trong bộ bài 112 lá Cửu Châu Ẩn Kiếm (36 mặt bài).
    /// </summary>
    public readonly struct CardLoreInfo
    {
        public readonly string CardKey;
        public readonly string NameVi;
        public readonly string CategoryVi;
        public readonly string EffectVi;
        public readonly int DeckCount;

        public CardLoreInfo(
            string cardKey,
            string nameVi,
            string categoryVi,
            string effectVi,
            int deckCount = 1)
        {
            CardKey = cardKey;
            NameVi = nameVi;
            CategoryVi = categoryVi;
            EffectVi = effectVi;
            DeckCount = deckCount;
        }
    }

    /// <summary>
    /// Kho tra cứu tĩnh 100% đồng bộ ID với @lkdf/server (`cuuChauPack.ts`):
    /// 25 Hiệp Khách (kèm đầy đủ alias ID gốc, độ khó, vai trò, mẹo tân thủ),
    /// 36 Mặt Bài (112 lá), 4 Thân Phận chuẩn và bộ giải nghĩa từ khóa nhanh.
    /// </summary>
    public static class CuuChauLoreLookup
    {
        private static readonly HeroLoreInfo[] Heroes =
        {
            // --- THANH VÂN CÁC (7 hiệp khách · SHU) ---
            new(
                "lam_thanh_vu",
                "liu_bei",
                "Lưu Huyền",
                "Thanh Vân Minh Chủ",
                "Thanh Vân",
                "SHU",
                "Thanh Vân Độ · Vân Lệnh (Minh Chủ)",
                "• Thanh Vân Độ: Trong lượt đánh, giao bài trên tay chia cho đồng đội; mỗi lượt hễ giao đủ từ 2 lá trở lên sẽ tự hồi 1 máu.\n• Vân Lệnh (Minh Chủ): Khi bạn cần đánh ra Đánh Chém, các đồng môn phe Thanh Vân có thể đánh giúp. Nếu còn từ 2 máu trở xuống, mỗi pha rút bài bạn được rút thêm 1 lá.",
                4,
                isLordCandidate: true,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Hồi Phục · Hỗ Trợ",
                beginnerTipVi: "Chia bớt bài thừa cho đồng đội để vừa tiếp ứng vừa tự hồi 1 máu."),
            new(
                "trieu_thien_hanh",
                "guan_yu",
                "Quan Vân",
                "Xích Khí Kiếm Thánh",
                "Thanh Vân",
                "SHU",
                "Xích Khí Trảm",
                "• Xích Khí Trảm: Dùng mọi lá màu Đỏ để đánh như Đánh Chém. Mỗi lượt một lần, khi dùng Đánh Chém màu Đỏ chém trúng làm mất máu địch, bạn rút thêm 1 lá.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Công Kích",
                beginnerTipVi: "Mọi lá màu Đỏ đều đánh được như Đánh Chém và giúp rút thêm bài."),
            new(
                "loi_chan_son",
                "zhang_fei",
                "Trương Mãnh",
                "Cuồng Lôi Hộ Pháp",
                "Thanh Vân",
                "SHU",
                "Cuồng Lôi Bộ",
                "• Cuồng Lôi Bộ: Trong lượt đánh, bạn được xuất Đánh Chém không giới hạn số lần, và luôn rút ngắn 1 khoảng cách khi nhắm tới mục tiêu.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Bùng Nổ",
                beginnerTipVi: "Có thể đánh Đánh Chém liên tiếp không giới hạn mỗi lượt, rất hợp dồn đòn."),
            new(
                "tham_tinh_ha",
                "zhuge_liang",
                "Gia Cát Minh",
                "Tinh Bàn Quân Sư",
                "Thanh Vân",
                "SHU",
                "Tinh Bàn Đạo · Vô Ngã Cảnh",
                "• Tinh Bàn Đạo: Đầu lượt được xem tối đa 5 lá trên cùng chồng bài rút để xếp lại lên đầu hoặc xuống đáy; ngoài ra được giữ thêm 1 lá cuối lượt.\n• Vô Ngã Cảnh: Khi trên tay không còn lá bài nào, đối phương không thể dùng Đánh Chém, Chém Xuyên Giáp, Đấu Tay Đôi hay Đòn Sét Đánh nhắm vào bạn.",
                3,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 3,
                roleTagVi: "Khống Chế",
                beginnerTipVi: "Sắp xếp lá đầu lượt và đánh cạn bài trên tay để tránh bị nhắm đòn."),
            new(
                "bach_ngoc_thanh",
                "zhao_yun",
                "Triệu Long",
                "Du Long Bạch Bào",
                "Thanh Vân",
                "SHU",
                "Du Long Thế",
                "• Du Long Thế: Đánh Đánh Chém thay cho Né Đòn và ngược lại. Khi dùng cách này để tránh đòn ngoài lượt mình mà trên tay còn tối đa 2 lá, bạn rút thêm 1 lá.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Phòng Thủ · Đa Dụng",
                beginnerTipVi: "Đổi linh hoạt giữa Đánh Chém và Né Đòn, công thủ toàn diện cho người mới."),
            new(
                "khuong_vo_ta",
                "ma_chao",
                "Mã Khởi",
                "Truy Phong Kiếm Khách",
                "Thanh Vân",
                "SHU",
                "Truy Phong Ảnh · Phá Phong Quyết",
                "• Truy Phong Ảnh: Khoảng cách từ bạn vươn tới mọi đối thủ luôn rút ngắn đi 1 ghế.\n• Phá Phong Quyết: Khi vừa tung Đánh Chém, bạn có thể lật 1 lá kiểm tra: nếu ra màu Đỏ, đối phương không thể tránh; nếu ra màu Đen, bạn rút bù 1 lá.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Công Kích",
                beginnerTipVi: "Luôn áp sát bớt 1 ghế và dễ ép đối thủ không kịp dùng Né Đòn tránh Đánh Chém."),
            new(
                "to_mong_dao",
                "huang_yue_ying",
                "Hoàng Nguyệt",
                "Thiên Cơ Tài Nữ",
                "Thanh Vân",
                "SHU",
                "Linh Tê Quyết · Thiên Cơ Thuật",
                "• Linh Tê Quyết: Mỗi khi đánh ra một lá Cẩm Nang Thường, bạn rút ngay 1 lá. Khi đang mang trang bị, mỗi pha rút bài được rút thêm 1 lá.\n• Thiên Cơ Thuật: Mọi lá Cẩm Nang bạn dùng đều bỏ qua giới hạn khoảng cách.",
                3,
                isLordCandidate: false,
                isFemale: true,
                difficulty: 2,
                roleTagVi: "Rút Bài · Đa Dụng",
                beginnerTipVi: "Đánh liên tiếp các lá Cẩm Nang không giới hạn tầm để rút bài liên tục."),

            // --- HUYỀN THIẾT MÔN (7 hiệp khách · WEI) ---
            new(
                "han_thiet_phong",
                "cao_cao",
                "Tào Mạnh",
                "Huyền Thiết Bá Chủ",
                "Huyền Thiết",
                "WEI",
                "Thiết Huyết Phản · Huyền Giáp Vệ (Minh Chủ)",
                "• Thiết Huyết Phản: Mỗi khi mất máu từ đòn bài của người khác, bạn thu lấy chính lá bài vừa gây hại đó vào tay và rút thêm 1 lá.\n• Huyền Giáp Vệ (Minh Chủ): Khi bạn cần đánh Né Đòn để tránh đòn, các đồng môn phe Huyền Thiết có thể đánh giúp.",
                4,
                isLordCandidate: true,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Phòng Thủ · Phản Đòn",
                beginnerTipVi: "Nhận đòn để thu lại chính lá bài mạnh của địch và rút thêm bài mới."),
            new(
                "co_huyen_co",
                "si_ma_yi",
                "Tư Mã Huyền",
                "Nghịch Mệnh Quỷ Sư",
                "Huyền Thiết",
                "WEI",
                "Ám Đoạt Ấn · Nghịch Mệnh Phù",
                "• Ám Đoạt Ấn: Mỗi khi bị mất máu, bạn có thể lấy 1 lá bài từ kẻ vừa gây sát thương.\n• Nghịch Mệnh Phù: Trước khi một lá bài kiểm tra của ai đó có hiệu lực, bạn có thể đánh 1 lá trên tay xuống thay thế kết quả rồi rút lại 1 lá.",
                3,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 3,
                roleTagVi: "Khống Chế",
                beginnerTipVi: "Giữ sẵn bài phù hợp trên tay để đổi kết quả kiểm tra cho đồng đội hoặc hại địch."),
            new(
                "nghiem_cuong",
                "xia_hou_dun",
                "Hạ Hầu Cương",
                "Bất Khuất Chiến Tướng",
                "Huyền Thiết",
                "WEI",
                "Bất Khuất Hồn",
                "• Bất Khuất Hồn: Mỗi khi mất máu vì đòn đánh, lật 1 lá kiểm tra: nếu không ra chất Cơ, ép kẻ ra đòn chọn bỏ 2 lá trên tay hoặc tự mất 1 máu; nếu ra chất Cơ, bạn rút 1 lá. Khi đang mất máu, bạn được giữ thêm 1 lá cuối lượt.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Phòng Thủ",
                beginnerTipVi: "Kẻ nào đánh trúng bạn dễ mất bài hoặc mất máu, rất hợp đứng tuyến đầu."),
            new(
                "truong_huy_dieu",
                "zhang_liao",
                "Trương Viễn",
                "Kỳ Tập Đô Thống",
                "Huyền Thiết",
                "WEI",
                "Kỳ Tập Đạo",
                "• Kỳ Tập Đạo: Ở pha rút bài, có thể không rút từ chồng bài mà lấy trực tiếp mỗi người 1 lá trên tay của tối đa 2 đối thủ. Bạn luôn rút ngắn 1 khoảng cách khi tấn công, và cuối lượt nếu còn tối đa 1 lá trên tay thì rút thêm 1 lá.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Khống Chế",
                beginnerTipVi: "Đầu lượt đổi pha rút bài để lấy trực tiếp bài trên tay hai đối thủ."),
            new(
                "thach_pha_thien",
                "xu_chu",
                "Hứa Hổ",
                "Bá Thể Cuồng Đồ",
                "Huyền Thiết",
                "WEI",
                "Bá Thể Phá",
                "• Bá Thể Phá: Ở pha rút bài, có thể chịu rút ít đi 1 lá để đổi lấy sức mạnh trong lượt: mọi đòn Đánh Chém, Chém Xuyên Giáp và Đấu Tay Đôi của bạn đều gây thêm 1 sát thương, đồng thời khoảng cách tới địch giảm 1.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Bùng Nổ",
                beginnerTipVi: "Chấp nhận rút ít đi 1 lá khi trên tay đã sẵn sàng dồn sát thương mạnh."),
            new(
                "ly_tri_vi",
                "guo_jia",
                "Quách Hiếu",
                "Thiên Mệnh Mưu Sĩ",
                "Huyền Thiết",
                "WEI",
                "Thiên Mệnh Thu · Di Sách Quyết",
                "• Thiên Mệnh Thu: Lá bài kiểm tra của bạn sau khi xong việc được thu thẳng về tay; bạn được giữ thêm 1 lá cuối lượt. Cuối lượt nếu đang mất máu và còn tối đa 1 lá trên tay, bạn rút thêm 1 lá.\n• Di Sách Quyết: Mỗi khi mất 1 máu, rút 2 lá bài mới để tự giữ lấy hoặc chia tùy ý cho đồng đội.",
                3,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Hồi Phục · Hỗ Trợ",
                beginnerTipVi: "Mỗi lần mất 1 máu được rút 2 lá để tự dùng hoặc chia cho đồng đội."),
            new(
                "thuy_u_linh",
                "zhen_ji",
                "Chân Linh",
                "Hàn Giang Tiên Tử",
                "Huyền Thiết",
                "WEI",
                "Hàn Giang Ảnh · Thủy Bộ Pháp",
                "• Hàn Giang Ảnh: Đầu lượt được lật liên tiếp các lá bài kiểm tra: hễ ra màu Đen thì thu vào tay, lặp lại cho tới khi gặp lá màu Đỏ mới dừng.\n• Thủy Bộ Pháp: Ngoài lượt mình, mọi lá màu Đen trên tay đều dùng được thay Né Đòn. Khi chưa mặc giáp, đối thủ nhắm vào bạn bị tính khoảng cách xa thêm 1.",
                3,
                isLordCandidate: false,
                isFemale: true,
                difficulty: 2,
                roleTagVi: "Phòng Thủ",
                beginnerTipVi: "Đầu lượt dễ gom nhiều lá màu Đen và dùng mọi lá Đen thay Né Đòn."),

            // --- XÍCH DIỄM ĐƯỜNG (8 hiệp khách · WU) ---
            new(
                "viem_liet_vuong",
                "sun_quan",
                "Tôn Trọng",
                "Xích Diễm Tông Chủ",
                "Xích Diễm",
                "WU",
                "Dung Luyện Quyết · Xích Đan Cứu (Minh Chủ)",
                "• Dung Luyện Quyết: Mỗi lượt một lần, bỏ đi bao nhiêu lá bài tùy chọn để rút lại đúng bấy nhiêu lá mới; nếu trên tay còn tối đa 1 lá, rút thêm 1 lá.\n• Xích Đan Cứu (Minh Chủ): Khi đồng môn phe Xích Diễm dùng Thuốc Hồi Máu cứu bạn lúc về 0 máu, bạn được hồi thêm 1 máu.",
                4,
                isLordCandidate: true,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Rút Bài · Đa Dụng",
                beginnerTipVi: "Mỗi lượt đổi các lá chưa cần thiết để tìm đúng lá chiến thuật mong muốn."),
            new(
                "cam_da_sat",
                "gan_ning",
                "Cam Bá",
                "Hắc Ảnh Du Hiệp",
                "Xích Diễm",
                "WU",
                "Hắc Ảnh Phá",
                "• Hắc Ảnh Phá: Dùng mọi lá màu Đen để đánh như Phá Bỏ Bài. Mỗi lượt một lần, sau khi dùng Cẩm Nang Thường mà trên tay còn tối đa 2 lá, bạn được rút thêm 1 lá.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Khống Chế",
                beginnerTipVi: "Biến các lá màu Đen thành Phá Bỏ Bài để phá trang bị và bài địch."),
            new(
                "luc_tram_an",
                "lu_meng",
                "Lữ Minh",
                "Tĩnh Tâm Kiếm Tôn",
                "Xích Diễm",
                "WU",
                "Tĩnh Tâm Thủ",
                "• Tĩnh Tâm Thủ: Nếu trong lượt đánh bạn không dùng bất kỳ lá Đánh Chém nào, cuối lượt được giữ lại toàn bộ bài trên tay không cần bỏ, đồng thời rút thêm 1 lá.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Phòng Thủ",
                beginnerTipVi: "Không đánh Đánh Chém trong lượt để giữ trọn toàn bộ bài trên tay sang lượt sau."),
            new(
                "hoang_bat_dich",
                "huang_gai",
                "Hoàng Phúc",
                "Phần Tâm Lão Tướng",
                "Xích Diễm",
                "WU",
                "Phần Tâm Quyết",
                "• Phần Tâm Quyết: Trong lượt đánh, tự hy sinh 1 máu để rút ngay 2 lá bài. Lần đầu dùng chiêu này mỗi lượt giúp bạn được đánh thêm 1 Đánh Chém; khi còn từ 2 máu trở xuống, bạn được giữ thêm 1 lá cuối lượt.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Bùng Nổ",
                beginnerTipVi: "Đổi 1 máu lấy 2 lá bài khi cần tìm vũ khí hoặc dồn Đánh Chém kết liễu."),
            new(
                "tieu_viem_lang",
                "zhou_yu",
                "Chu Cẩn",
                "Liệt Diễm Đô Đốc",
                "Xích Diễm",
                "WU",
                "Liệt Diễm Huy · Ly Tâm Ấn",
                "• Liệt Diễm Huy: Ở mỗi pha rút bài, bạn được rút thêm 1 lá, đồng thời được giữ thêm 1 lá cuối lượt.\n• Ly Tâm Ấn: Mỗi lượt một lần, chỉ định 1 đối thủ đoán chất bài rồi rút 1 lá trên tay bạn: nếu họ đoán sai sẽ mất 1 máu và bạn được rút 1 lá.",
                3,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Công Kích",
                beginnerTipVi: "Mỗi lượt rút 3 lá và ép đối thủ đoán chất bài để gây sát thương."),
            new(
                "ha_tuyet_nghi",
                "da_qiao",
                "Kiều Tuyết",
                "Chuyển Hoa Giai Nhân",
                "Xích Diễm",
                "WU",
                "Chỉ Huyệt Pháp · Chuyển Hoa Ảnh",
                "• Chỉ Huyệt Pháp: Trong lượt đánh, dùng mọi lá chất Rô để đánh như Bùa Khóa Lượt.\n• Chuyển Hoa Ảnh: Khi làm mục tiêu của Đánh Chém, có thể bỏ 1 lá bài để chuyển hướng đòn đánh đó sang người khác trong tầm; nếu trên tay còn tối đa 1 lá, bạn rút thêm 1 lá.",
                3,
                isLordCandidate: false,
                isFemale: true,
                difficulty: 3,
                roleTagVi: "Khống Chế",
                beginnerTipVi: "Dùng lá chất Rô thành Bùa Khóa Lượt và đẩy Đánh Chém sang mục tiêu khác."),
            new(
                "mo_dung_tuyet",
                "lu_xun",
                "Lục Ngôn",
                "Băng Tâm Thư Sinh",
                "Xích Diễm",
                "WU",
                "Băng Tâm Cảnh · Bạch Hạc Quy",
                "• Băng Tâm Cảnh: Miễn nhiễm với Lấy Bài Gần và Bùa Khóa Lượt. Mọi lá Cẩm Nang bạn dùng đều bỏ qua khoảng cách, và bạn được giữ thêm 1 lá cuối lượt.\n• Bạch Hạc Quy: Mỗi khi trên tay vừa hết sạch lá cuối cùng, lập tức rút lại 1 lá bài mới.",
                3,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Rút Bài · Đa Dụng",
                beginnerTipVi: "Cứ đánh sạch lá cuối cùng trên tay là được rút ngay lá bài mới."),
            new(
                "bach_cam_y",
                "sun_shang_xiang",
                "Tôn Hương",
                "Xảo Trang Kiếm Cơ",
                "Xích Diễm",
                "WU",
                "Hợp Hoan Khí · Xảo Trang Vũ",
                "• Hợp Hoan Khí: Mỗi lượt một lần, bỏ đi 2 lá trên tay để cùng một hiệp khách nam đang mất máu mỗi người hồi lại 1 máu.\n• Xảo Trang Vũ: Mỗi khi mất đi một món trang bị đang mang, rút ngay 2 lá. Ngoài ra, mỗi lượt một lần khi dùng Cẩm Nang Thường cũng được rút thêm 1 lá.",
                3,
                isLordCandidate: false,
                isFemale: true,
                difficulty: 2,
                roleTagVi: "Hồi Phục · Hỗ Trợ",
                beginnerTipVi: "Thay đổi trang bị trên người để rút thêm 2 lá và hồi máu cùng đồng đội nam."),

            // --- U MINH ĐẠO (3 hiệp khách · QUN) ---
            new(
                "duoc_vo_uu",
                "hua_tuo",
                "Hoa Nguyên",
                "Thanh Tâm Thần Y",
                "U Minh",
                "QUN",
                "Thanh Tâm Đan · Hồi Sinh Thủ",
                "• Thanh Tâm Đan: Mỗi lượt một lần, bỏ 1 lá trên tay giúp một người bất kỳ hồi 1 máu; nếu chữa cho người khác mình, bạn được rút thêm 1 lá.\n• Hồi Sinh Thủ: Ngoài lượt của mình, dùng mọi lá màu Đỏ thay cho Thuốc Hồi Máu.",
                3,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 2,
                roleTagVi: "Hồi Phục · Hỗ Trợ",
                beginnerTipVi: "Giữ các lá màu Đỏ trên tay để dùng như Thuốc Hồi Máu cứu nguy đồng đội."),
            new(
                "tham_mac_ngon",
                "lu_bu",
                "Lữ Phụng",
                "Tuyệt Thế Ma Đao",
                "U Minh",
                "QUN",
                "Tuyệt Thế Ma Đao",
                "• Tuyệt Thế Ma Đao: Đòn Đánh Chém của bạn buộc đối thủ tốn tới 2 Né Đòn mới tránh được; khi mở Đấu Tay Đôi, đối thủ phải đánh 2 Đánh Chém mỗi lượt. Khoảng cách từ bạn tới địch luôn giảm 1.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Bùng Nổ",
                beginnerTipVi: "Mỗi đòn Đánh Chém hoặc Đấu Tay Đôi buộc đối thủ tốn gấp đôi bài đỡ."),
            new(
                "da_vo_ngan",
                "diao_chan",
                "Điêu Nguyệt",
                "Nguyệt Ẩn Tuyệt Sắc",
                "U Minh",
                "QUN",
                "Mê Hồn Ấn · Nguyệt Ẩn Ảnh",
                "• Mê Hồn Ấn: Mỗi lượt một lần, bỏ 1 lá bài để ép hai hiệp khách nam còn sống phải giao đấu với nhau như Đấu Tay Đôi.\n• Nguyệt Ẩn Ảnh: Cuối lượt được rút thêm 1 lá; nếu lúc đó trên tay chỉ còn tối đa 1 lá thì rút tới 2 lá.",
                3,
                isLordCandidate: false,
                isFemale: true,
                difficulty: 2,
                roleTagVi: "Khống Chế",
                beginnerTipVi: "Mỗi lượt ép hai đối thủ nam vào Đấu Tay Đôi và rút thêm bài cuối lượt."),
        };

        private static readonly CardLoreInfo[] Cards =
        {
            // --- CƠ BẢN (4 mặt bài · 55 lá) ---
            new(
                "sat",
                "Đánh Chém",
                "Cơ Bản",
                "Vung kiếm chém 1 đối thủ trong tầm đánh, làm họ mất 1 máu. Mỗi lượt bình thường chỉ được đánh 1 lần.",
                30),
            new(
                "pha_giap_tram",
                "Chém Xuyên Giáp",
                "Cơ Bản · Đặc Biệt",
                "Chém thẳng xuyên qua giáp địch, gây 1 sát thương và cho bạn rút thêm 1 lá nếu đánh trúng. Tính chung giới hạn 1 lượt đánh cùng với Đánh Chém.",
                2),
            new(
                "thiem",
                "Né Đòn",
                "Cơ Bản",
                "Lách mình né tránh một đòn Đánh Chém, Chém Xuyên Giáp hoặc Mưa Tên Bàn đang nhắm vào bạn.",
                15),
            new(
                "dao",
                "Thuốc Hồi Máu",
                "Cơ Bản",
                "Dùng trong lượt mình để tự hồi lại 1 máu. Khi có người vừa về 0 máu sắp bị loại, có thể dùng ngay để cứu họ giữ lại 1 máu.",
                8),

            // --- CẨM NANG (12 mặt bài · 33 lá) ---
            new(
                "vo_trung_sinh_huu",
                "Rút 2 Lá",
                "Cẩm Nang",
                "Bình tâm tính kế giữa trận, lập tức rút thêm 2 lá bài mới từ chồng bài rút.",
                4),
            new(
                "thuan_thu_khien_duong",
                "Lấy Bài Gần",
                "Cẩm Nang",
                "Thừa lúc áp sát, đoạt lấy 1 lá bài bất kỳ (trên tay, trang bị hoặc đang chờ trước mặt) của đối thủ ngồi trong khoảng cách 1.",
                4),
            new(
                "qua_ha_sai_cau",
                "Phá Bỏ Bài",
                "Cẩm Nang",
                "Ra tay phá hủy 1 lá bài bất kỳ (trên tay, trang bị hoặc đang chờ trước mặt) của một đối thủ nào đó, không cần xét khoảng cách.",
                5),
            new(
                "kinh_loi_chan",
                "Đòn Sét Đánh",
                "Cẩm Nang · Đặc Biệt",
                "Giáng đòn phủ đầu vào 1 đối thủ: nếu trên tay họ còn tối đa 1 lá thì mất 1 máu; nếu cầm nhiều hơn thì buộc phải bỏ đi 1 lá trên tay.",
                2),
            new(
                "quyet_dau",
                "Đấu Tay Đôi",
                "Cẩm Nang",
                "Thách 1 đối thủ lên đài đấu tay đôi: hai bên thay phiên đánh ra Đánh Chém (đối phương ra đòn trước). Bên nào không đánh tiếp được sẽ mất 1 máu.",
                3),
            new(
                "ta_dao_sat_nhan",
                "Mượn Kiếm Đánh",
                "Cẩm Nang",
                "Mượn tay kẻ đang cầm vũ khí, ép họ đánh 1 lá Đánh Chém vào mục tiêu trong tầm đánh của họ. Nếu họ không chịu đánh, vũ khí đó thuộc về bạn.",
                2),
            new(
                "nam_man_nhap_xam",
                "Loạn Kiếm Bàn",
                "Cẩm Nang",
                "Tung lệnh muôn kiếm đồng loạt tấn công: mọi người chơi khác lần lượt phải đánh ra 1 Đánh Chém để chống đỡ, nếu không sẽ mất 1 máu.",
                3),
            new(
                "van_tien_te_phat",
                "Mưa Tên Bàn",
                "Cẩm Nang",
                "Lệnh bắn mưa tên khắp chiến trường: mọi người chơi khác lần lượt phải đánh ra 1 Né Đòn để tránh, nếu không sẽ mất 1 máu.",
                1),
            new(
                "dao_vien_ket_nghia",
                "Hồi Máu Cả Bàn",
                "Cẩm Nang",
                "Nâng chén kết nghĩa giữa ba quân: tất cả mọi người còn sống mà chưa đầy máu đều được hồi 1 máu.",
                1),
            new(
                "ngu_coc_phong_dang",
                "Mở Kho Chia Bài",
                "Cẩm Nang",
                "Mở kho báu lật số lá bài bằng số người đang còn sống trên bàn. Tính từ bạn theo vòng, mỗi người lần lượt chọn lấy 1 lá.",
                2),
            new(
                "vo_giai_kha_kich",
                "Chặn Mưu Kế",
                "Cẩm Nang",
                "Nhìn thấu mưu kế để xóa bỏ tác dụng của 1 lá Cẩm Nang (hoặc Cẩm Nang Chờ) sắp phát huy, hay chặn đứng 1 lá Chặn Mưu Kế khác.",
                4),
            new(
                "chan_khi_ho_the",
                "Dưỡng Sức Hồi Máu",
                "Cẩm Nang · Đặc Biệt",
                "Dưỡng sức giữa trận: nếu bạn đang mất máu thì hồi 1 máu và rút 1 lá; nếu máu vẫn đang đầy thì rút ngay 2 lá.",
                2),

            // --- CẨM NANG CHỜ (2 mặt bài · 4 lá) ---
            new(
                "lac_bat_tu_thuc",
                "Bùa Khóa Lượt",
                "Cẩm Nang Chờ",
                "Đặt bùa cản trở trước mặt 1 đối thủ. Tới đầu lượt họ phải lật 1 lá kiểm tra: nếu không ra chất Cơ thì bị khóa chân, mất luôn pha đánh bài lượt đó.",
                3),
            new(
                "thiem_dien",
                "Bùa Sấm Sét",
                "Cẩm Nang Chờ",
                "Đặt bùa sấm sét chờ ở đầu lượt. Tới lượt ai, người đó phải lật 1 lá kiểm tra: nếu trúng từ 2 đến 9 Bích sẽ bị sét đánh mất 3 máu; nếu bình yên, bùa chuyển sang người kế tiếp.",
                1),

            // --- VŨ KHÍ (10 mặt bài · 11 lá) ---
            new(
                "gia_cat_lien_no",
                "Nỏ Liên Thanh",
                "Vũ Khí · Tầm 1",
                "Tầm đánh 1. Nỏ bắn liên thanh cho phép bạn đánh ra bao nhiêu Đánh Chém tùy thích trong một lượt.",
                2),
            new(
                "tu_hung_song_co_kiem",
                "Song Kiếm Băng",
                "Vũ Khí · Tầm 2",
                "Tầm đánh 2. Khi bạn dùng Đánh Chém nhắm vào đối thủ khác giới, họ phải chọn tự bỏ 1 lá trên tay hoặc để bạn rút thêm 1 lá.",
                1),
            new(
                "thanh_cong_kiem",
                "Kiếm Xuyên Giáp",
                "Vũ Khí · Tầm 2",
                "Tầm đánh 2. Đòn Đánh Chém của bạn chém xuyên qua mọi loại giáp mà đối thủ đang mặc.",
                1),
            new(
                "han_bang_kiem",
                "Kiếm Hủy Bài",
                "Vũ Khí · Tầm 2",
                "Tầm đánh 2. Khi Đánh Chém sắp làm đối thủ mất máu, nếu họ còn bài, bạn có thể bỏ qua sát thương để hủy tối đa 2 lá trên tay hoặc trang bị của họ.",
                1),
            new(
                "tu_khi_hoan",
                "Vòng Rút Bù",
                "Vũ Khí · Tầm 2",
                "Tầm đánh 2. Hễ đòn Đánh Chém hay Chém Xuyên Giáp của bạn bị đối thủ tránh được, bạn rút lại 1 lá để giữ thế.",
                1),
            new(
                "thanh_long_yen_nguyet_dao",
                "Đao Đánh Tiếp",
                "Vũ Khí · Tầm 3",
                "Tầm đánh 3. Đao pháp nối liền không dứt: hễ Đánh Chém vừa bị tránh bằng Né Đòn, bạn được chém tiếp ngay 1 Đánh Chém nữa vào chính kẻ đó.",
                1),
            new(
                "truong_bat_xa_mau",
                "Thương Gộp Bài",
                "Vũ Khí · Tầm 3",
                "Tầm đánh 3. Gộp 2 lá bài bất kỳ trên tay để tung ra như 1 lá Đánh Chém bình thường.",
                1),
            new(
                "quan_thach_phu",
                "Rìu Ép Trúng",
                "Vũ Khí · Tầm 3",
                "Tầm đánh 3. Khi Đánh Chém bị đối thủ tránh được, bạn có thể bỏ đi 2 lá bài khác để ép đòn đánh đó vẫn trúng đích.",
                1),
            new(
                "phuong_thien_hoa_kich",
                "Kích Đánh 3 Người",
                "Vũ Khí · Tầm 4",
                "Tầm đánh 4. Khi đánh lá Đánh Chém làm lá cuối cùng trên tay, bạn được chỉ định tối đa 3 đối thủ cùng lúc làm mục tiêu.",
                1),
            new(
                "ky_lan_cung",
                "Cung Bắn Ngựa",
                "Vũ Khí · Tầm 5",
                "Tầm đánh 5. Khi đòn Đánh Chém trúng đích, bạn có thể bắn bỏ 1 Ngựa Thủ +1 hoặc Ngựa Công -1 mà đối phương đang mang.",
                1),

            // --- PHÒNG CỤ / GIÁP (2 mặt bài trong bộ 112 lá · 3 lá) ---
            new(
                "bat_quai_tran",
                "Áo Né Tự Động",
                "Phòng Cụ · Giáp",
                "Mỗi khi cần đánh ra Né Đòn để tránh, bạn được lật 1 lá kiểm tra: hễ ra chất Đỏ (Cơ hoặc Rô) thì xem như đã tránh thành công.",
                2),
            new(
                "hoan_anh_giap",
                "Giáp Giảm Sát Thương",
                "Phòng Cụ · Giáp",
                "Mỗi khi bạn trúng một đòn đánh gây từ 2 sát thương trở lên, giáp hộ thể giảm nhẹ lại để bạn chỉ mất tối đa 1 máu.",
                1),

            // --- NGỰA THỦ +1 (3 mặt bài · 3 lá) ---
            new(
                "tuyet_anh",
                "Ngựa Tuyết Trắng",
                "Ngựa Thủ +1",
                "Chiến mã phóng nhanh như tuyết bay: mọi đối thủ muốn vươn tới đánh bạn đều bị tính khoảng cách xa thêm 1 ghế.",
                1),
            new(
                "dich_lo",
                "Ngựa Lướt Nước",
                "Ngựa Thủ +1",
                "Chiến mã phi nước đại qua sóng: mọi đối thủ muốn nhắm vào bạn đều bị tính khoảng cách xa thêm 1 ghế.",
                1),
            new(
                "trao_hoang_phi_dien",
                "Ngựa Cưỡi Gió",
                "Ngựa Thủ +1",
                "Tuấn mã nhẹ tựa làn gió: mọi đối thủ muốn tấn công bạn đều bị tính khoảng cách xa thêm 1 ghế.",
                1),

            // --- NGỰA CÔNG -1 (3 mặt bài · 3 lá) ---
            new(
                "xich_tho",
                "Ngựa Đuổi Bóng",
                "Ngựa Công -1",
                "Tuấn mã chạy nhanh như đuổi bóng: khoảng cách từ bạn vươn tới mọi đối thủ đều rút ngắn đi 1 ghế.",
                1),
            new(
                "dai_uyen",
                "Ngựa Lửa Đỏ",
                "Ngựa Công -1",
                "Chiến mã lao đi như ngọn lửa: khoảng cách từ bạn vươn tới mọi đối thủ đều rút ngắn đi 1 ghế.",
                1),
            new(
                "tu_tinh",
                "Ngựa Sấm Đen",
                "Ngựa Công -1",
                "Tuấn mã phi nhanh tựa tia chớp: khoảng cách từ bạn vươn tới mọi đối thủ đều rút ngắn đi 1 ghế.",
                1),
        };

        private static readonly CardLoreInfo LegacyShieldFallback = new(
            "nhan_vuong_thuan",
            "Khiên Chắn Đen",
            "Phòng Cụ · Giáp",
            "Khiên sắt nặng nghìn cân: chắn đứng hoàn toàn mọi lá Đánh Chém màu Đen (Bích hoặc Chuồn) nhắm vào bạn.",
            1);

        private static readonly Dictionary<string, HeroLoreInfo> HeroByKey = BuildHeroLookup();
        private static readonly Dictionary<string, CardLoreInfo> CardByKey = BuildCardLookup();

        private static Dictionary<string, HeroLoreInfo> BuildHeroLookup()
        {
            var dict = new Dictionary<string, HeroLoreInfo>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Heroes.Length; i++)
            {
                HeroLoreInfo h = Heroes[i];
                dict[h.HeroId] = h;
                if (!string.IsNullOrEmpty(h.LegacyId))
                {
                    dict[h.LegacyId] = h;
                }
            }

            // Alias pinyin rút gọn không dấu gạch dưới giữa họ-tên từ một số bản payload cũ
            RegisterHeroAlias(dict, "huang_yueying", "to_mong_dao");
            RegisterHeroAlias(dict, "sima_yi", "co_huyen_co");
            RegisterHeroAlias(dict, "xiahou_dun", "nghiem_cuong");
            RegisterHeroAlias(dict, "lv_meng", "luc_tram_an");
            RegisterHeroAlias(dict, "sun_shangxiang", "bach_cam_y");
            RegisterHeroAlias(dict, "lv_bu", "tham_mac_ngon");
            RegisterHeroAlias(dict, "diep_vu_ngung", "da_vo_ngan");

            return dict;
        }

        private static void RegisterHeroAlias(
            Dictionary<string, HeroLoreInfo> dict,
            string alias,
            string canonicalId)
        {
            if (dict.TryGetValue(canonicalId, out HeroLoreInfo info))
            {
                dict[alias] = info;
            }
        }

        private static Dictionary<string, CardLoreInfo> BuildCardLookup()
        {
            var dict = new Dictionary<string, CardLoreInfo>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Cards.Length; i++)
            {
                dict[Cards[i].CardKey] = Cards[i];
            }
            dict[LegacyShieldFallback.CardKey] = LegacyShieldFallback;
            return dict;
        }

        public static HeroLoreInfo GetHeroInfo(string heroId)
        {
            if (!string.IsNullOrWhiteSpace(heroId))
            {
                string trimmed = heroId.Trim();
                if (HeroByKey.TryGetValue(trimmed, out HeroLoreInfo info))
                {
                    return info;
                }
            }

            string fallbackId = string.IsNullOrWhiteSpace(heroId) ? "unknown" : heroId.Trim();
            return new HeroLoreInfo(
                fallbackId,
                fallbackId,
                fallbackId,
                "Hiệp Khách Cửu Châu",
                "Ẩn Thế",
                "QUN",
                "Chưa rõ",
                "Hiệp khách giang hồ chưa có ghi chép chi tiết.",
                4,
                isLordCandidate: false,
                isFemale: false,
                difficulty: 1,
                roleTagVi: "Đa Dụng",
                beginnerTipVi: "Quan sát kỹ năng trên thẻ để phối hợp cùng đồng đội.");
        }

        public static IReadOnlyList<HeroLoreInfo> GetAllHeroes() => Heroes;

        public static CardLoreInfo GetCardInfo(string cardKey)
        {
            if (!string.IsNullOrWhiteSpace(cardKey))
            {
                string trimmed = cardKey.Trim();
                if (CardByKey.TryGetValue(trimmed, out CardLoreInfo info))
                {
                    return info;
                }
            }

            string fallbackKey = string.IsNullOrWhiteSpace(cardKey) ? "unknown" : cardKey.Trim();
            return new CardLoreInfo(
                fallbackKey,
                fallbackKey,
                "Khác",
                "Chưa có mô tả chi tiết cho lá bài này.",
                1);
        }

        public static IReadOnlyList<CardLoreInfo> GetAllCards() => Cards;

        public static string GetDifficultyLabelVi(int difficulty)
        {
            return difficulty switch
            {
                <= 1 => "Cơ Bản",
                2 => "Chiến Thuật",
                _ => "Cao Thủ",
            };
        }

        /// <summary>
        /// Quét văn bản kỹ năng hoặc mặt bài để giải nghĩa ngắn gọn (1–2 dòng) các thuật ngữ cốt lõi cho người mới.
        /// </summary>
        private static readonly (string Term, string CardKey)[] CardLinkMatchers = BuildSortedCardLinkMatchers();

        private static (string Term, string CardKey)[] BuildSortedCardLinkMatchers()
        {
            var list = new List<(string Term, string CardKey)>(Cards.Length + 2);
            for (int i = 0; i < Cards.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(Cards[i].NameVi))
                {
                    list.Add((Cards[i].NameVi, Cards[i].CardKey));
                }
            }
            list.Add((LegacyShieldFallback.NameVi, LegacyShieldFallback.CardKey));
            list.Sort((a, b) => b.Term.Length.CompareTo(a.Term.Length));
            return list.ToArray();
        }

        /// <summary>
        /// Đổi màu nổi bật (#5EEAD4) và gắn thẻ &lt;link="card:cardKey"&gt; cho mọi tên lá bài trong giải thích kỹ năng Tướng
        /// để người chơi đưa chuột vào xem đúng mặt bài + mô tả lá bài đó.
        /// </summary>
        public static string HighlightCardLinksRichText(string text, bool clickableLinkTags = true)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var sb = new StringBuilder(text.Length + 96);
            int i = 0;
            bool insideTag = false;

            while (i < text.Length)
            {
                char c = text[i];
                if (c == '<')
                {
                    insideTag = true;
                    sb.Append(c);
                    i++;
                    continue;
                }
                if (insideTag)
                {
                    sb.Append(c);
                    if (c == '>') insideTag = false;
                    i++;
                    continue;
                }

                bool matchedAny = false;
                for (int m = 0; m < CardLinkMatchers.Length; m++)
                {
                    string term = CardLinkMatchers[m].Term;
                    int len = term.Length;
                    if (i + len > text.Length) continue;
                    if (string.Compare(text, i, term, 0, len, StringComparison.Ordinal) != 0) continue;

                    // Ranh giới từ trái/phải: tránh cắt giữa chữ cái
                    if (i > 0 && char.IsLetterOrDigit(text[i - 1])) continue;
                    if (i + len < text.Length && char.IsLetterOrDigit(text[i + len])) continue;

                    string cardKey = CardLinkMatchers[m].CardKey;
                    if (string.Equals(cardKey, "thiem", StringComparison.Ordinal))
                    {
                        int afterIdx = i + len;
                        while (afterIdx < text.Length && text[afterIdx] == ' ') afterIdx++;
                        if (afterIdx + 1 < text.Length && text[afterIdx] == '-' && text[afterIdx + 1] == '1')
                        {
                            continue;
                        }
                    }

                    string slice = text.Substring(i, len);
                    if (clickableLinkTags)
                    {
                        sb.Append("<link=\"card:").Append(cardKey).Append("\"><color=#5EEAD4><u><b>")
                          .Append(slice).Append("</b></u></color></link>");
                    }
                    else
                    {
                        sb.Append("<color=#5EEAD4><b>").Append(slice).Append("</b></color>");
                    }
                    i += len;
                    matchedAny = true;
                    break;
                }

                if (!matchedAny)
                {
                    sb.Append(c);
                    i++;
                }
            }

            return sb.ToString();
        }

        public static string BuildKeywordGlossaryVi(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            var matched = new List<string>(2);

            void TryAppend(bool condition, string explanation)
            {
                if (condition && matched.Count < 2)
                {
                    matched.Add(explanation);
                }
            }

            bool hasMinhChu = ContainsTerm(text, "Minh Chủ");
            bool hasPhanXet = ContainsTerm(text, "lật 1 lá kiểm tra")
                || ContainsTerm(text, "lá bài kiểm tra")
                || ContainsTerm(text, "phán xét");
            bool hasHapHoi = ContainsTerm(text, "về 0 máu")
                || ContainsTerm(text, "hấp hối");
            bool hasAnChu = ContainsTerm(text, "Cẩm Nang Chờ")
                || ContainsTerm(text, "đang chờ trước mặt")
                || ContainsTerm(text, "Bùa Khóa Lượt")
                || ContainsTerm(text, "Bùa Sấm Sét");
            bool hasBiKip = ContainsTerm(text, "Cẩm Nang");
            bool hasKhoangCach = ContainsTerm(text, "khoảng cách")
                || ContainsTerm(text, "tầm đánh");

            TryAppend(hasMinhChu, "• Giải nghĩa Minh Chủ: Kỹ năng riêng chỉ mở khi bạn giữ vai Chủ Công.");
            TryAppend(hasHapHoi, "• Giải nghĩa Hấp hối: Khi về 0 máu, cần Thuốc Hồi Máu cứu ngay trước khi bị loại.");
            TryAppend(hasPhanXet, "• Giải nghĩa Kiểm tra bài: Lật 1 lá trên đầu chồng bài rút để xét màu hoặc chất.");
            TryAppend(hasAnChu, "• Giải nghĩa Cẩm Nang Chờ: Lá bùa đặt trước mặt đối thủ, tự lật bài kiểm tra vào đầu lượt họ.");
            TryAppend(hasBiKip, "• Giải nghĩa Cẩm Nang: Lá mưu kế dùng ngay hoặc đặt chờ (có thể bị Chặn Mưu Kế phá bỏ).");
            TryAppend(hasKhoangCach, "• Giải nghĩa Khoảng cách: Số ghế ngắn nhất tới mục tiêu (Ngựa Công -1 kéo gần lại, Ngựa Thủ +1 đẩy ra xa).");

            if (matched.Count == 0) return string.Empty;
            if (matched.Count == 1) return matched[0];

            var sb = new StringBuilder(matched[0].Length + matched[1].Length + 2);
            sb.Append(matched[0]).Append('\n').Append(matched[1]);
            return sb.ToString();
        }

        private static bool ContainsTerm(string source, string term)
        {
            return source.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string GetIdentityNameVi(string identity)
        {
            if (string.IsNullOrWhiteSpace(identity)) return "Ẩn";
            return identity.Trim().ToUpperInvariant() switch
            {
                "LORD" => "Chủ Công",
                "LOYALIST" => "Hộ Pháp",
                "REBEL" => "Nghĩa Quân",
                "SPY" => "Ám Ảnh",
                "UNKNOWN" => "Ẩn",
                _ => identity,
            };
        }

        public static string GetIdentityGoalVi(string identity)
        {
            if (string.IsNullOrWhiteSpace(identity)) return "Thân phận đang ẩn.";
            return identity.Trim().ToUpperInvariant() switch
            {
                "LORD" => "Hạ toàn bộ Nghĩa Quân & Ám Ảnh",
                "LOYALIST" => "Bảo vệ Chủ Công · Hạ toàn bộ Nghĩa Quân & Ám Ảnh",
                "REBEL" => "Hạ gục Chủ Công trước khi Ám Ảnh độc chiếm bàn đấu",
                "SPY" => "Trở thành người duy nhất còn sống cuối cùng trên bàn",
                "UNKNOWN" => "Thân phận chưa được tiết lộ",
                _ => string.Empty,
            };
        }

        public static string GetWinningFactionNameVi(string winningFaction)
        {
            if (string.IsNullOrWhiteSpace(winningFaction)) return "Chưa phân thắng bại";
            return winningFaction.Trim().ToUpperInvariant() switch
            {
                "LORD_LOYALIST" => "Phe Chủ Công & Hộ Pháp Thắng Lợi",
                "REBEL" => "Phe Nghĩa Quân Thắng Lợi",
                "SPY" => "Ám Ảnh Độc Chiếm Thắng Lợi",
                _ => winningFaction,
            };
        }

        public static string GetWinningFactionDetailVi(string winningFaction)
        {
            if (string.IsNullOrWhiteSpace(winningFaction)) return string.Empty;
            return winningFaction.Trim().ToUpperInvariant() switch
            {
                "LORD_LOYALIST" => "Chủ Công bình yên vô sự · Toàn bộ Nghĩa Quân và Ám Ảnh đã bị hạ gục.",
                "REBEL" => "Chủ Công đã ngã xuống · Nghĩa Quân lật đổ thành công cục diện Cửu Châu.",
                "SPY" => "Chủ Công ngã xuống và Ám Ảnh là cao thủ duy nhất sống sót cuối cùng trên bàn.",
                _ => string.Empty,
            };
        }
    }
}
