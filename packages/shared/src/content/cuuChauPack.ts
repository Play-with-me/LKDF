import { STANDARD_DECK_TEMPLATES, isRedSuit, type CardTemplate } from '../cards/catalog.js';
import type { HeroSkillHandler } from '../heroes/skillContracts.js';
import type { CardInstance, HeroDefinition, HeroFaction } from '../types/game.js';
import type { IdentityRole } from '../types/identity.js';
import { shuffleArray } from '../utils/shuffle.js';
import type {
  ContentPack,
  FactionDefinition,
  LocalizedText,
  PackManifest,
  RoleDefinition,
} from './types.js';

export type CuuChauLocale = 'vi' | 'en';

export function isCuuChauRuleset(
  stateOrView?: { readonly enabledPacks?: readonly string[] } | null,
): boolean {
  return Boolean(stateOrView?.enabledPacks?.includes('cuu_chau_core'));
}

export interface CuuChauFactionDisplay extends FactionDefinition {
  readonly shortName: LocalizedText;
}

export const CUU_CHAU_FACTIONS: readonly CuuChauFactionDisplay[] = [
  {
    id: 'THANH_VAN',
    emblem: '雲',
    name: { vi: 'Thanh Vân Các', en: 'Azure Cloud Pavilion' },
    shortName: { vi: 'Thanh Vân', en: 'Azure Cloud' },
    palette: {
      primary: '#34D399',
      glow: '#A7F3D0',
      bg: '#0E3427',
      border: '#10B981',
      text: '#6EE7B7',
      badgeClass: 'border-[#10B981]/60 bg-[#10B981]/15 text-[#6EE7B7]',
      borderClass: 'border-[#10B981]/75',
      nameTextClass: 'text-[#86EFAC]',
      dotClass: 'bg-[#10B981]',
    },
  },
  {
    id: 'HUYEN_THIET',
    emblem: '鐵',
    name: { vi: 'Huyền Thiết Môn', en: 'Obsidian Iron Order' },
    shortName: { vi: 'Huyền Thiết', en: 'Obsidian Iron' },
    palette: {
      primary: '#38BDF8',
      glow: '#BAE6FD',
      bg: '#132746',
      border: '#3B82F6',
      text: '#93C5FD',
      badgeClass: 'border-[#3B82F6]/60 bg-[#3B82F6]/15 text-[#93C5FD]',
      borderClass: 'border-[#3B82F6]/75',
      nameTextClass: 'text-[#93C5FD]',
      dotClass: 'bg-[#3B82F6]',
    },
  },
  {
    id: 'XICH_DIEM',
    emblem: '炎',
    name: { vi: 'Xích Diễm Đường', en: 'Crimson Flame Hall' },
    shortName: { vi: 'Xích Diễm', en: 'Crimson Flame' },
    palette: {
      primary: '#EF4444',
      glow: '#FDE68A',
      bg: '#4E1816',
      border: '#C83E37',
      text: '#FCA5A5',
      badgeClass: 'border-[#C83E37]/60 bg-[#C83E37]/15 text-[#FCA5A5]',
      borderClass: 'border-[#C83E37]/75',
      nameTextClass: 'text-[#FCA5A5]',
      dotClass: 'bg-[#C83E37]',
    },
  },
  {
    id: 'U_MINH',
    emblem: '影',
    name: { vi: 'U Minh Đạo', en: 'Shadow Veil Sect' },
    shortName: { vi: 'U Minh', en: 'Shadow Veil' },
    palette: {
      primary: '#A855F7',
      glow: '#E9D5FF',
      bg: '#2A1842',
      border: '#A855F7',
      text: '#E9D5FF',
      badgeClass: 'border-[#A855F7]/60 bg-[#A855F7]/15 text-[#E9D5FF]',
      borderClass: 'border-[#A855F7]/75',
      nameTextClass: 'text-[#E9D5FF]',
      dotClass: 'bg-[#A855F7]',
    },
  },
];

const LEGACY_TO_CUU_CHAU_FACTION: Readonly<Record<string, string>> = {
  SHU: 'THANH_VAN',
  WEI: 'HUYEN_THIET',
  WU: 'XICH_DIEM',
  QUN: 'U_MINH',
};

const CUU_CHAU_FACTION_BY_ID: Readonly<Record<string, CuuChauFactionDisplay>> =
  Object.fromEntries(CUU_CHAU_FACTIONS.map((f) => [f.id, f]));

export function mapLegacyFactionToCuuChau(faction: HeroFaction): string {
  return LEGACY_TO_CUU_CHAU_FACTION[faction] ?? faction;
}

export function getCuuChauFactionDisplay(
  factionId: HeroFaction,
  locale: CuuChauLocale = 'vi',
): {
  readonly id: string;
  readonly emblem: string;
  readonly name: string;
  readonly shortName: string;
  readonly palette: CuuChauFactionDisplay['palette'];
} {
  const mappedId = mapLegacyFactionToCuuChau(factionId);
  const found =
    CUU_CHAU_FACTION_BY_ID[mappedId] ?? CUU_CHAU_FACTIONS[3]!;
  return {
    id: found.id,
    emblem: found.emblem,
    name: found.name[locale],
    shortName: found.shortName[locale],
    palette: found.palette,
  };
}

export const CUU_CHAU_ROLES: readonly RoleDefinition[] = [
  {
    id: 'LORD',
    name: { vi: 'Minh Chủ', en: 'Grand Sovereign' },
    description: {
      vi: 'Sống sót và cùng Hộ Pháp loại hết Nghĩa Quân và Ám Ảnh.',
      en: 'Survive and eliminate all Crimson Insurgents and Lone Phantoms alongside Oathbound Guardians.',
    },
  },
  {
    id: 'LOYALIST',
    name: { vi: 'Hộ Pháp', en: 'Oathbound Guardian' },
    description: {
      vi: 'Bảo vệ Minh Chủ sống sót và tiêu diệt toàn bộ Nghĩa Quân cùng Ám Ảnh.',
      en: 'Protect the Grand Sovereign and eliminate every Insurgent and Phantom.',
    },
  },
  {
    id: 'REBEL',
    name: { vi: 'Nghĩa Quân', en: 'Crimson Insurgent' },
    description: {
      vi: 'Hạ gục Minh Chủ (thắng ngay khi Minh Chủ ngã xuống và Ám Ảnh chưa đạt điều kiện thắng).',
      en: 'Defeat the Grand Sovereign to claim victory unless the Lone Phantom is the sole survivor.',
    },
  },
  {
    id: 'SPY',
    name: { vi: 'Ám Ảnh', en: 'Lone Phantom' },
    description: {
      vi: 'Trở thành người duy nhất còn sống cuối cùng trên bàn đấu.',
      en: 'Become the sole surviving martial artist at the table.',
    },
  },
];

const ROLE_BY_ID: Readonly<Record<string, RoleDefinition>> = Object.fromEntries(
  CUU_CHAU_ROLES.map((r) => [r.id, r]),
);

export function getCuuChauRoleDisplay(
  role: IdentityRole | 'UNKNOWN',
  locale: CuuChauLocale = 'vi',
): { readonly name: string; readonly description: string } {
  if (role === 'UNKNOWN') {
    return {
      name: locale === 'en' ? 'Hidden' : 'Ẩn',
      description: '',
    };
  }
  const found = ROLE_BY_ID[role];
  if (!found) {
    return { name: role, description: '' };
  }
  return {
    name: found.name[locale],
    description: found.description[locale],
  };
}

export interface CuuChauCardDisplay {
  readonly cardKey: string;
  readonly nameVi: string;
  readonly nameEn: string;
  readonly descriptionVi: string;
  readonly descriptionEn: string;
}

export const CUU_CHAU_CARD_DISPLAY_BY_KEY: Readonly<
  Record<string, CuuChauCardDisplay>
> = {
  sat: {
    cardKey: 'sat',
    nameVi: 'Đánh Chém',
    nameEn: 'Blade Strike',
    descriptionVi:
      'Vung kiếm chém 1 đối thủ trong tầm đánh, làm họ mất 1 máu. Mỗi lượt bình thường chỉ được đánh 1 lần.',
    descriptionEn:
      'Deal 1 damage to a target within attack range (once per action phase by default).',
  },
  thiem: {
    cardKey: 'thiem',
    nameVi: 'Né Đòn',
    nameEn: 'Shadow Step',
    descriptionVi:
      'Lách mình né tránh một đòn Đánh Chém, Chém Xuyên Giáp hoặc Mưa Tên Bàn đang nhắm vào bạn.',
    descriptionEn:
      'Negate an incoming Blade Strike or Skyfall Volley.',
  },
  dao: {
    cardKey: 'dao',
    nameVi: 'Thuốc Hồi Máu',
    nameEn: 'Elixir Pill',
    descriptionVi:
      'Dùng trong lượt mình để tự hồi lại 1 máu. Khi có người vừa về 0 máu sắp bị loại, có thể dùng ngay để cứu họ giữ lại 1 máu.',
    descriptionEn:
      'Restore 1 HP on your turn or rescue a dying fighter with +1 HP.',
  },
  vo_trung_sinh_huu: {
    cardKey: 'vo_trung_sinh_huu',
    nameVi: 'Rút 2 Lá',
    nameEn: 'Qi Surge',
    descriptionVi:
      'Bình tâm tính kế giữa trận, lập tức rút thêm 2 lá bài mới từ chồng bài rút.',
    descriptionEn: 'Channel inner Qi to immediately draw 2 cards.',
  },
  thuan_thu_khien_duong: {
    cardKey: 'thuan_thu_khien_duong',
    nameVi: 'Lấy Bài Gần',
    nameEn: 'Sleight of Hand',
    descriptionVi:
      'Thừa lúc áp sát, đoạt lấy 1 lá bài bất kỳ (trên tay, trang bị hoặc đang chờ trước mặt) của đối thủ ngồi trong khoảng cách 1.',
    descriptionEn:
      'Take 1 card from the hand or gear of a target at distance 1.',
  },
  qua_ha_sai_cau: {
    cardKey: 'qua_ha_sai_cau',
    nameVi: 'Phá Bỏ Bài',
    nameEn: 'Break Formation',
    descriptionVi:
      'Ra tay phá hủy 1 lá bài bất kỳ (trên tay, trang bị hoặc đang chờ trước mặt) của một đối thủ nào đó, không cần xét khoảng cách.',
    descriptionEn:
      'Discard 1 card from any opponent’s hand or gear.',
  },
  quyet_dau: {
    cardKey: 'quyet_dau',
    nameVi: 'Đấu Tay Đôi',
    nameEn: 'Trial by Combat',
    descriptionVi:
      'Thách 1 đối thủ lên đài đấu tay đôi: hai bên thay phiên đánh ra Đánh Chém (đối phương ra đòn trước). Bên nào không đánh tiếp được sẽ mất 1 máu.',
    descriptionEn:
      'Both fighters alternate playing Blade Strikes (target starts); the first to stop takes 1 damage.',
  },
  ta_dao_sat_nhan: {
    cardKey: 'ta_dao_sat_nhan',
    nameVi: 'Mượn Kiếm Đánh',
    nameEn: 'Borrowed Edge',
    descriptionVi:
      'Mượn tay kẻ đang cầm vũ khí, ép họ đánh 1 lá Đánh Chém vào mục tiêu trong tầm đánh của họ. Nếu họ không chịu đánh, vũ khí đó thuộc về bạn.',
    descriptionEn:
      'Force an armed fighter to strike a target in their range, or surrender their weapon to you.',
  },
  nam_man_nhap_xam: {
    cardKey: 'nam_man_nhap_xam',
    nameVi: 'Loạn Kiếm Bàn',
    nameEn: 'Thousand Blades',
    descriptionVi:
      'Tung lệnh muôn kiếm đồng loạt tấn công: mọi người chơi khác lần lượt phải đánh ra 1 Đánh Chém để chống đỡ, nếu không sẽ mất 1 máu.',
    descriptionEn:
      'Every other fighter must play 1 Blade Strike or suffer 1 damage.',
  },
  van_tien_te_phat: {
    cardKey: 'van_tien_te_phat',
    nameVi: 'Mưa Tên Bàn',
    nameEn: 'Skyfall Volley',
    descriptionVi:
      'Lệnh bắn mưa tên khắp chiến trường: mọi người chơi khác lần lượt phải đánh ra 1 Né Đòn để tránh, nếu không sẽ mất 1 máu.',
    descriptionEn:
      'Every other fighter must play 1 Shadow Step or suffer 1 damage.',
  },
  dao_vien_ket_nghia: {
    cardKey: 'dao_vien_ket_nghia',
    nameVi: 'Hồi Máu Cả Bàn',
    nameEn: 'Sect Banquet',
    descriptionVi:
      'Nâng chén kết nghĩa giữa ba quân: tất cả mọi người còn sống mà chưa đầy máu đều được hồi 1 máu.',
    descriptionEn: 'All living fighters restore 1 HP (if wounded).',
  },
  ngu_coc_phong_dang: {
    cardKey: 'ngu_coc_phong_dang',
    nameVi: 'Mở Kho Chia Bài',
    nameEn: 'Vault of Relics',
    descriptionVi:
      'Mở kho báu lật số lá bài bằng số người đang còn sống trên bàn. Tính từ bạn theo vòng, mỗi người lần lượt chọn lấy 1 lá.',
    descriptionEn:
      'Reveal cards equal to living fighters; each takes 1 card in turn order.',
  },
  vo_giai_kha_kich: {
    cardKey: 'vo_giai_kha_kich',
    nameVi: 'Chặn Mưu Kế',
    nameEn: 'Qi Negation',
    descriptionVi:
      'Nhìn thấu mưu kế để xóa bỏ tác dụng của 1 lá Cẩm Nang (hoặc Cẩm Nang Chờ) sắp phát huy, hay chặn đứng 1 lá Chặn Mưu Kế khác.',
    descriptionEn:
      'Cancel the effect of an active technique scroll before it resolves.',
  },
  lac_bat_tu_thuc: {
    cardKey: 'lac_bat_tu_thuc',
    nameVi: 'Bùa Khóa Lượt',
    nameEn: 'Acupoint Seal',
    descriptionVi:
      'Đặt bùa cản trở trước mặt 1 đối thủ. Tới đầu lượt họ phải lật 1 lá kiểm tra: nếu không ra chất Cơ thì bị khóa chân, mất luôn pha đánh bài lượt đó.',
    descriptionEn:
      'Delayed seal: on the target’s judgment check, unless Heart is revealed, they skip their action phase.',
  },
  thiem_dien: {
    cardKey: 'thiem_dien',
    nameVi: 'Bùa Sấm Sét',
    nameEn: 'Sky Tribulation',
    descriptionVi:
      'Đặt bùa sấm sét chờ ở đầu lượt. Tới lượt ai, người đó phải lật 1 lá kiểm tra: nếu trúng từ 2 đến 9 Bích sẽ bị sét đánh mất 3 máu; nếu bình yên, bùa chuyển sang người kế tiếp.',
    descriptionEn:
      'Delayed seal: Spade 2–9 deals 3 lightning damage; otherwise passes clockwise.',
  },
  gia_cat_lien_no: {
    cardKey: 'gia_cat_lien_no',
    nameVi: 'Nỏ Liên Thanh',
    nameEn: 'Repeating Crossbow',
    descriptionVi:
      'Tầm đánh 1. Nỏ bắn liên thanh cho phép bạn đánh ra bao nhiêu Đánh Chém tùy thích trong một lượt.',
    descriptionEn:
      'Range 1: You may play unlimited Blade Strikes during your action phase.',
  },
  tu_hung_song_co_kiem: {
    cardKey: 'tu_hung_song_co_kiem',
    nameVi: 'Song Kiếm Băng',
    nameEn: 'Frostheart Twinblades',
    descriptionVi:
      'Tầm đánh 2. Khi bạn dùng Đánh Chém nhắm vào đối thủ khác giới, họ phải chọn tự bỏ 1 lá trên tay hoặc để bạn rút thêm 1 lá.',
    descriptionEn:
      'Range 2: When striking an opposite-gender target, they discard 1 hand card or let you draw 1.',
  },
  thanh_cong_kiem: {
    cardKey: 'thanh_cong_kiem',
    nameVi: 'Kiếm Xuyên Giáp',
    nameEn: 'Azure Wind Blade',
    descriptionVi:
      'Tầm đánh 2. Đòn Đánh Chém của bạn chém xuyên qua mọi loại giáp mà đối thủ đang mặc.',
    descriptionEn:
      'Range 2: Your Blade Strikes ignore the target’s equipped armor.',
  },
  han_bang_kiem: {
    cardKey: 'han_bang_kiem',
    nameVi: 'Kiếm Hủy Bài',
    nameEn: 'Glacial Fang',
    descriptionVi:
      'Tầm đánh 2. Khi Đánh Chém sắp làm đối thủ mất máu, nếu họ còn bài, bạn có thể bỏ qua sát thương để hủy tối đa 2 lá trên tay hoặc trang bị của họ.',
    descriptionEn:
      'Range 2: Prevent strike damage to discard up to 2 cards from the target instead.',
  },
  thanh_long_yen_nguyet_dao: {
    cardKey: 'thanh_long_yen_nguyet_dao',
    nameVi: 'Đao Đánh Tiếp',
    nameEn: 'Obsidian Dragon Sabre',
    descriptionVi:
      'Tầm đánh 3. Đao pháp nối liền không dứt: hễ Đánh Chém vừa bị tránh bằng Né Đòn, bạn được chém tiếp ngay 1 Đánh Chém nữa vào chính kẻ đó.',
    descriptionEn:
      'Range 3: When your Blade Strike is evaded, you may immediately follow up with another Blade Strike.',
  },
  truong_bat_xa_mau: {
    cardKey: 'truong_bat_xa_mau',
    nameVi: 'Thương Gộp Bài',
    nameEn: 'Serpent Pike',
    descriptionVi:
      'Tầm đánh 3. Gộp 2 lá bài bất kỳ trên tay để tung ra như 1 lá Đánh Chém bình thường.',
    descriptionEn:
      'Range 3: Discard any 2 hand cards as a virtual Blade Strike.',
  },
  quan_thach_phu: {
    cardKey: 'quan_thach_phu',
    nameVi: 'Rìu Ép Trúng',
    nameEn: 'Mountain Cleaver',
    descriptionVi:
      'Tầm đánh 3. Khi Đánh Chém bị đối thủ tránh được, bạn có thể bỏ đi 2 lá bài khác để ép đòn đánh đó vẫn trúng đích.',
    descriptionEn:
      'Range 3: Discard 2 other cards when evaded to force the Blade Strike to hit.',
  },
  phuong_thien_hoa_kich: {
    cardKey: 'phuong_thien_hoa_kich',
    nameVi: 'Kích Đánh 3 Người',
    nameEn: 'Nine-Heavens Halberd',
    descriptionVi:
      'Tầm đánh 4. Khi đánh lá Đánh Chém làm lá cuối cùng trên tay, bạn được chỉ định tối đa 3 đối thủ cùng lúc làm mục tiêu.',
    descriptionEn:
      'Range 4: When your last hand card is a Blade Strike, target up to 3 fighters.',
  },
  ky_lan_cung: {
    cardKey: 'ky_lan_cung',
    nameVi: 'Cung Bắn Ngựa',
    nameEn: 'Spiritwing Bow',
    descriptionVi:
      'Tầm đánh 5. Khi đòn Đánh Chém trúng đích, bạn có thể bắn bỏ 1 trang bị Ngựa Thủ +1 hoặc Ngựa Công -1 mà đối phương đang mang.',
    descriptionEn:
      'Range 5: On Blade Strike damage, discard 1 distance mount/footwork gear from the target.',
  },
  bat_quai_tran: {
    cardKey: 'bat_quai_tran',
    nameVi: 'Áo Né Tự Động',
    nameEn: 'Bagua Vestment',
    descriptionVi:
      'Mỗi khi cần đánh ra Né Đòn để tránh, bạn được lật 1 lá kiểm tra: hễ ra chất Đỏ (Cơ hoặc Rô) thì xem như đã tránh thành công.',
    descriptionEn:
      'When asked for Shadow Step, reveal top deck card: Red counts as a valid Shadow Step.',
  },
  nhan_vuong_thuan: {
    cardKey: 'nhan_vuong_thuan',
    nameVi: 'Khiên Chắn Đen',
    nameEn: 'Obsidian Aegis',
    descriptionVi:
      'Khiên sắt nặng nghìn cân: chắn đứng hoàn toàn mọi lá Đánh Chém màu Đen (Bích hoặc Chuồn) nhắm vào bạn.',
    descriptionEn: 'Black Blade Strikes (Spade/Club) have no effect on you.',
  },
  pha_giap_tram: {
    cardKey: 'pha_giap_tram',
    nameVi: 'Chém Xuyên Giáp',
    nameEn: 'Armor-Piercing Strike',
    descriptionVi:
      'Chém thẳng xuyên qua giáp địch, gây 1 sát thương và cho bạn rút thêm 1 lá nếu đánh trúng. Tính chung giới hạn 1 lượt đánh cùng với Đánh Chém.',
    descriptionEn:
      'Special Strike (shares 1/turn limit): Ignores equipped Armor and draws 1 card on hit.',
  },
  chan_khi_ho_the: {
    cardKey: 'chan_khi_ho_the',
    nameVi: 'Dưỡng Sức Hồi Máu',
    nameEn: 'Qi Ward',
    descriptionVi:
      'Dưỡng sức giữa trận: nếu bạn đang mất máu thì hồi 1 máu và rút 1 lá; nếu máu vẫn đang đầy thì rút ngay 2 lá.',
    descriptionEn:
      'If wounded: Restore 1 HP and draw 1 card. If at full HP: Draw 2 cards.',
  },
  kinh_loi_chan: {
    cardKey: 'kinh_loi_chan',
    nameVi: 'Đòn Sét Đánh',
    nameEn: 'Thunderclap Pulse',
    descriptionVi:
      'Giáng đòn phủ đầu vào 1 đối thủ: nếu trên tay họ còn tối đa 1 lá thì mất 1 máu; nếu cầm nhiều hơn thì buộc phải bỏ đi 1 lá trên tay.',
    descriptionEn:
      'Target 1 opponent: Deal 1 damage if they hold ≤ 1 hand card; otherwise discard 1 card from them.',
  },
  hoan_anh_giap: {
    cardKey: 'hoan_anh_giap',
    nameVi: 'Giáp Giảm Sát Thương',
    nameEn: 'Mirage Cloak',
    descriptionVi:
      'Mỗi khi bạn trúng một đòn đánh gây từ 2 sát thương trở lên, giáp hộ thể giảm nhẹ lại để bạn chỉ mất tối đa 1 máu.',
    descriptionEn: 'Armor: Any single hit dealing more than 1 damage to you is reduced to 1.',
  },
  tu_khi_hoan: {
    cardKey: 'tu_khi_hoan',
    nameVi: 'Vòng Rút Bù',
    nameEn: 'Spirit Resonance Ring',
    descriptionVi:
      'Tầm đánh 2. Hễ đòn Đánh Chém hay Chém Xuyên Giáp của bạn bị đối thủ tránh được, bạn rút lại 1 lá để giữ thế.',
    descriptionEn:
      'Range 2: Whenever your Strike is dodged, draw 1 card.',
  },
  tuyet_anh: {
    cardKey: 'tuyet_anh',
    nameVi: 'Ngựa Tuyết Trắng',
    nameEn: 'Snowstep Boots',
    descriptionVi:
      'Chiến mã phóng nhanh như tuyết bay: mọi đối thủ muốn vươn tới đánh bạn đều bị tính khoảng cách xa thêm 1 ghế.',
    descriptionEn: 'Defensive Footwork (+1): Others calculate +1 distance to you.',
  },
  dich_lo: {
    cardKey: 'dich_lo',
    nameVi: 'Ngựa Lướt Nước',
    nameEn: 'Mistwalk Scroll',
    descriptionVi:
      'Chiến mã phi nước đại qua sóng: mọi đối thủ muốn nhắm vào bạn đều bị tính khoảng cách xa thêm 1 ghế.',
    descriptionEn: 'Defensive Footwork (+1): Others calculate +1 distance to you.',
  },
  trao_hoang_phi_dien: {
    cardKey: 'trao_hoang_phi_dien',
    nameVi: 'Ngựa Cưỡi Gió',
    nameEn: 'Windrider Boots',
    descriptionVi:
      'Tuấn mã nhẹ tựa làn gió: mọi đối thủ muốn tấn công bạn đều bị tính khoảng cách xa thêm 1 ghế.',
    descriptionEn: 'Defensive Footwork (+1): Others calculate +1 distance to you.',
  },
  xich_tho: {
    cardKey: 'xich_tho',
    nameVi: 'Ngựa Đuổi Bóng',
    nameEn: 'Shadowchase Boots',
    descriptionVi:
      'Tuấn mã chạy nhanh như đuổi bóng: khoảng cách từ bạn vươn tới mọi đối thủ đều rút ngắn đi 1 ghế.',
    descriptionEn: 'Offensive Footwork (-1): Distance from you to others decreases by 1.',
  },
  dai_uyen: {
    cardKey: 'dai_uyen',
    nameVi: 'Ngựa Lửa Đỏ',
    nameEn: 'Flamewind Steed',
    descriptionVi:
      'Chiến mã lao đi như ngọn lửa: khoảng cách từ bạn vươn tới mọi đối thủ đều rút ngắn đi 1 ghế.',
    descriptionEn: 'Offensive Footwork (-1): Distance from you to others decreases by 1.',
  },
  tu_tinh: {
    cardKey: 'tu_tinh',
    nameVi: 'Ngựa Sấm Đen',
    nameEn: 'Thunderstride Steed',
    descriptionVi:
      'Tuấn mã phi nhanh tựa tia chớp: khoảng cách từ bạn vươn tới mọi đối thủ đều rút ngắn đi 1 ghế.',
    descriptionEn: 'Offensive Footwork (-1): Distance from you to others decreases by 1.',
  },
};

export function getCuuChauCardDisplay(
  cardKey: string,
  locale: CuuChauLocale = 'vi',
  fallbackName?: string,
): { readonly name: string; readonly description: string } {
  const entry = CUU_CHAU_CARD_DISPLAY_BY_KEY[cardKey];
  if (!entry) {
    const label = fallbackName ?? cardKey;
    return { name: label, description: label };
  }
  return {
    name: locale === 'en' ? entry.nameEn : entry.nameVi,
    description: locale === 'en' ? entry.descriptionEn : entry.descriptionVi,
  };
}

export interface CuuChauHeroDefinition extends HeroDefinition {
  readonly legacySlotId: string;
}

export const CUU_CHAU_HEROES: readonly CuuChauHeroDefinition[] = [
  // --- THANH VÂN CÁC (7 hiệp khách) ---
  {
    id: 'lam_thanh_vu',
    legacySlotId: 'liu_bei',
    nameVi: 'Lưu Huyền',
    nameEn: 'Lin Qingyu',
    faction: 'THANH_VAN',
    factionLabelVi: 'Thanh Vân',
    factionLabelEn: 'Azure Cloud',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: true,
    skills: [
      {
        id: 'ren_de',
        nameVi: 'Thanh Vân Độ',
        nameEn: 'Cloud Favor',
        descriptionVi:
          'Trong lượt đánh, giao bài trên tay chia cho đồng đội; mỗi lượt hễ giao đủ từ 2 lá trở lên sẽ tự hồi 1 máu.',
        descriptionEn:
          'Give hand cards to allies during your action phase; giving 2+ cards restores 1 HP.',
      },
      {
        id: 'ji_jiang',
        nameVi: 'Vân Lệnh',
        nameEn: 'Cloud Decree',
        descriptionVi:
          'Kỹ năng Minh Chủ: Khi bạn cần đánh ra Đánh Chém, các đồng môn phe Thanh Vân có thể đánh giúp. Nếu còn từ 2 máu trở xuống, mỗi pha rút bài bạn được rút thêm 1 lá.',
        descriptionEn:
          'Sovereign Skill: Azure Cloud allies may answer Blade Strike calls; draw +1 card when HP ≤ 2.',
        isLordSkill: true,
      },
    ],
  },
  {
    id: 'trieu_thien_hanh',
    legacySlotId: 'guan_yu',
    nameVi: 'Quan Vân',
    nameEn: 'Zhao Tianxing',
    faction: 'THANH_VAN',
    factionLabelVi: 'Thanh Vân',
    factionLabelEn: 'Azure Cloud',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'wu_sheng',
        nameVi: 'Xích Khí Trảm',
        nameEn: 'Crimson Edge',
        descriptionVi:
          'Dùng mọi lá màu Đỏ để đánh như Đánh Chém. Mỗi lượt một lần, khi dùng Đánh Chém màu Đỏ chém trúng làm mất máu địch, bạn rút thêm 1 lá.',
        descriptionEn:
          'Treat any Red card as a Blade Strike; once per turn, draw 1 card when a Red Strike deals damage.',
      },
    ],
  },
  {
    id: 'loi_chan_son',
    legacySlotId: 'zhang_fei',
    nameVi: 'Trương Mãnh',
    nameEn: 'Lei Zhenshan',
    faction: 'THANH_VAN',
    factionLabelVi: 'Thanh Vân',
    factionLabelEn: 'Azure Cloud',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'pao_xiao',
        nameVi: 'Cuồng Lôi Bộ',
        nameEn: 'Thunder Rush',
        descriptionVi:
          'Trong lượt đánh, bạn được xuất Đánh Chém không giới hạn số lần, và luôn rút ngắn 1 khoảng cách khi nhắm tới mục tiêu.',
        descriptionEn:
          'Play unlimited Blade Strikes and gain -1 offensive distance permanently (4 HP).',
      },
    ],
  },
  {
    id: 'tham_tinh_ha',
    legacySlotId: 'zhuge_liang',
    nameVi: 'Gia Cát Minh',
    nameEn: 'Shen Xinghe',
    faction: 'THANH_VAN',
    factionLabelVi: 'Thanh Vân',
    factionLabelEn: 'Azure Cloud',
    baseMaxHp: 3,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'guan_xing',
        nameVi: 'Tinh Bàn Đạo',
        nameEn: 'Astral Chart',
        descriptionVi:
          'Đầu lượt được xem tối đa 5 lá trên cùng chồng bài rút để xếp lại lên đầu hoặc xuống đáy; ngoài ra được giữ thêm 1 lá cuối lượt.',
        descriptionEn:
          'Arrange up to 5 top deck cards at turn start; gain +1 maximum hand limit.',
      },
      {
        id: 'kong_cheng',
        nameVi: 'Vô Ngã Cảnh',
        nameEn: 'Empty Mind',
        descriptionVi:
          'Khi trên tay không còn lá bài nào, đối phương không thể dùng Đánh Chém, Chém Xuyên Giáp, Đấu Tay Đôi hay Đòn Sét Đánh nhắm vào bạn.',
        descriptionEn:
          'While empty-handed, cannot be targeted by Blade Strike, Armor-Piercing Strike, Trial by Combat, or Thunderclap Pulse.',
      },
    ],
  },
  {
    id: 'bach_ngoc_thanh',
    legacySlotId: 'zhao_yun',
    nameVi: 'Triệu Long',
    nameEn: 'Bai Yucheng',
    faction: 'THANH_VAN',
    factionLabelVi: 'Thanh Vân',
    factionLabelEn: 'Azure Cloud',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'long_dan',
        nameVi: 'Du Long Thế',
        nameEn: 'Dragon Stance',
        descriptionVi:
          'Đánh Đánh Chém thay cho Né Đòn và ngược lại. Khi dùng cách này để tránh đòn ngoài lượt mình mà trên tay còn tối đa 2 lá, bạn rút thêm 1 lá.',
        descriptionEn:
          'Swap Blade Strike and Shadow Step; when dodging out-of-turn with ≤ 2 cards left, draw 1 card.',
      },
    ],
  },
  {
    id: 'khuong_vo_ta',
    legacySlotId: 'ma_chao',
    nameVi: 'Mã Khởi',
    nameEn: 'Jiang Wuxie',
    faction: 'THANH_VAN',
    factionLabelVi: 'Thanh Vân',
    factionLabelEn: 'Azure Cloud',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'ma_shu',
        nameVi: 'Truy Phong Ảnh',
        nameEn: 'Gale Stride',
        descriptionVi:
          'Khoảng cách từ bạn vươn tới mọi đối thủ luôn rút ngắn đi 1 ghế.',
        descriptionEn: 'Distance from you to every other fighter is reduced by 1.',
      },
      {
        id: 'tie_qi',
        nameVi: 'Phá Phong Quyết',
        nameEn: 'Gale Breaker',
        descriptionVi:
          'Khi vừa tung Đánh Chém, bạn có thể lật 1 lá kiểm tra: nếu ra màu Đỏ, đối phương không thể tránh; nếu ra màu Đen, bạn rút bù 1 lá.',
        descriptionEn:
          'When Striking, judge top card: Red locks out dodging; Black draws 1 card in compensation.',
      },
    ],
  },
  {
    id: 'to_mong_dao',
    legacySlotId: 'huang_yue_ying',
    nameVi: 'Hoàng Nguyệt',
    nameEn: 'Su Mengyao',
    faction: 'THANH_VAN',
    factionLabelVi: 'Thanh Vân',
    factionLabelEn: 'Azure Cloud',
    baseMaxHp: 3,
    gender: 'FEMALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'ji_zhi',
        nameVi: 'Linh Tê Quyết',
        nameEn: 'Arcane Insight',
        descriptionVi:
          'Mỗi khi đánh ra một lá Cẩm Nang Thường, bạn rút ngay 1 lá. Khi đang mang trang bị, mỗi pha rút bài được rút thêm 1 lá.',
        descriptionEn:
          'Draw 1 card whenever playing a scroll; draw +1 extra card when geared.',
      },
      {
        id: 'qi_cai',
        nameVi: 'Thiên Cơ Thuật',
        nameEn: 'Unbound Craft',
        descriptionVi: 'Mọi lá Cẩm Nang bạn dùng đều bỏ qua giới hạn khoảng cách.',
        descriptionEn: 'Scrolls ignore distance limits.',
      },
    ],
  },

  // --- HUYỀN THIẾT MÔN (7 hiệp khách) ---
  {
    id: 'han_thiet_phong',
    legacySlotId: 'cao_cao',
    nameVi: 'Tào Mạnh',
    nameEn: 'Han Tiefeng',
    faction: 'HUYEN_THIET',
    factionLabelVi: 'Huyền Thiết',
    factionLabelEn: 'Obsidian Iron',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: true,
    skills: [
      {
        id: 'jian_xiong',
        nameVi: 'Thiết Huyết Phản',
        nameEn: 'Iron Recoil',
        descriptionVi:
          'Mỗi khi mất máu từ đòn bài của người khác, bạn thu lấy chính lá bài vừa gây hại đó vào tay và rút thêm 1 lá.',
        descriptionEn:
          'After taking card damage, claim the damaging card and draw 1 extra card.',
      },
      {
        id: 'hu_jia',
        nameVi: 'Huyền Giáp Vệ',
        nameEn: 'Iron Bastion',
        descriptionVi:
          'Kỹ năng Minh Chủ: Khi bạn cần đánh Né Đòn để tránh đòn, các đồng môn phe Huyền Thiết có thể đánh giúp.',
        descriptionEn:
          'Sovereign Skill: Obsidian Iron allies may answer Shadow Step calls for you.',
        isLordSkill: true,
      },
    ],
  },
  {
    id: 'co_huyen_co',
    legacySlotId: 'si_ma_yi',
    nameVi: 'Tư Mã Huyền',
    nameEn: 'Gu Xuanji',
    faction: 'HUYEN_THIET',
    factionLabelVi: 'Huyền Thiết',
    factionLabelEn: 'Obsidian Iron',
    baseMaxHp: 3,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'fan_kui',
        nameVi: 'Ám Đoạt Ấn',
        nameEn: 'Backlash Seal',
        descriptionVi:
          'Mỗi khi bị mất máu, bạn có thể lấy 1 lá bài từ kẻ vừa gây sát thương.',
        descriptionEn: 'After taking damage, claim 1 card from the damage source.',
      },
      {
        id: 'gui_cai',
        nameVi: 'Nghịch Mệnh Phù',
        nameEn: 'Fate Reversal',
        descriptionVi:
          'Trước khi một lá bài kiểm tra của ai đó có hiệu lực, bạn có thể đánh 1 lá trên tay xuống thay thế kết quả rồi rút lại 1 lá.',
        descriptionEn:
          'Replace any pending judgment card with a hand card, then draw 1 card.',
      },
    ],
  },
  {
    id: 'nghiem_cuong',
    legacySlotId: 'xia_hou_dun',
    nameVi: 'Hạ Hầu Cương',
    nameEn: 'Yan Gang',
    faction: 'HUYEN_THIET',
    factionLabelVi: 'Huyền Thiết',
    factionLabelEn: 'Obsidian Iron',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'gang_lie',
        nameVi: 'Bất Khuất Hồn',
        nameEn: 'Unyielding Will',
        descriptionVi:
          'Mỗi khi mất máu vì đòn đánh, lật 1 lá kiểm tra: nếu không ra chất Cơ, ép kẻ ra đòn chọn bỏ 2 lá trên tay hoặc tự mất 1 máu; nếu ra chất Cơ, bạn rút 1 lá. Khi đang mất máu, bạn được giữ thêm 1 lá cuối lượt.',
        descriptionEn:
          'On damage, judge: non-Heart forces 2 discards or 1 damage; Heart draws 1 card. +1 hand limit while wounded.',
      },
    ],
  },
  {
    id: 'truong_huy_dieu',
    legacySlotId: 'zhang_liao',
    nameVi: 'Trương Viễn',
    nameEn: 'Zhang Huiyao',
    faction: 'HUYEN_THIET',
    factionLabelVi: 'Huyền Thiết',
    factionLabelEn: 'Obsidian Iron',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'tu_xi',
        nameVi: 'Kỳ Tập Đạo',
        nameEn: 'Night Raid',
        descriptionVi:
          'Ở pha rút bài, có thể không rút từ chồng bài mà lấy trực tiếp mỗi người 1 lá trên tay của tối đa 2 đối thủ. Bạn luôn rút ngắn 1 khoảng cách khi tấn công, và cuối lượt nếu còn tối đa 1 lá trên tay thì rút thêm 1 lá.',
        descriptionEn:
          'Replace your draw phase to snatch 1 card each from up to 2 fighters; -1 offensive distance, and draw 1 card at turn end if holding ≤ 1 hand card.',
      },
    ],
  },
  {
    id: 'thach_pha_thien',
    legacySlotId: 'xu_chu',
    nameVi: 'Hứa Hổ',
    nameEn: 'Shi Potian',
    faction: 'HUYEN_THIET',
    factionLabelVi: 'Huyền Thiết',
    factionLabelEn: 'Obsidian Iron',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'luo_yi',
        nameVi: 'Bá Thể Phá',
        nameEn: 'Shattering Might',
        descriptionVi:
          'Ở pha rút bài, có thể chịu rút ít đi 1 lá để đổi lấy sức mạnh trong lượt: mọi đòn Đánh Chém, Chém Xuyên Giáp và Đấu Tay Đôi của bạn đều gây thêm 1 sát thương, đồng thời khoảng cách tới địch giảm 1.',
        descriptionEn:
          'Draw 1 fewer card to gain +1 Strike/Trial damage and -1 offensive distance this turn.',
      },
    ],
  },
  {
    id: 'ly_tri_vi',
    legacySlotId: 'guo_jia',
    nameVi: 'Quách Hiếu',
    nameEn: 'Li Zhiwei',
    faction: 'HUYEN_THIET',
    factionLabelVi: 'Huyền Thiết',
    factionLabelEn: 'Obsidian Iron',
    baseMaxHp: 3,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'tian_du',
        nameVi: 'Thiên Mệnh Thu',
        nameEn: 'Omen Harvest',
        descriptionVi:
          'Lá bài kiểm tra của bạn sau khi xong việc được thu thẳng về tay; bạn được giữ thêm 1 lá cuối lượt. Cuối lượt nếu đang mất máu và còn tối đa 1 lá trên tay, bạn rút thêm 1 lá.',
        descriptionEn:
          'Claim your resolved judgment card; +1 max hand limit; draw 1 at turn end if wounded and hand ≤ 1.',
      },
      {
        id: 'yi_ji',
        nameVi: 'Di Sách Quyết',
        nameEn: 'Parting Scroll',
        descriptionVi: 'Mỗi khi mất 1 máu, rút 2 lá bài mới để tự giữ lấy hoặc chia tùy ý cho đồng đội.',
        descriptionEn: 'When losing 1 HP, draw 2 cards and distribute them freely.',
      },
    ],
  },
  {
    id: 'thuy_u_linh',
    legacySlotId: 'zhen_ji',
    nameVi: 'Chân Linh',
    nameEn: 'Shui Youling',
    faction: 'HUYEN_THIET',
    factionLabelVi: 'Huyền Thiết',
    factionLabelEn: 'Obsidian Iron',
    baseMaxHp: 3,
    gender: 'FEMALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'luo_shen',
        nameVi: 'Hàn Giang Ảnh',
        nameEn: 'Misty Reflection',
        descriptionVi:
          'Đầu lượt được lật liên tiếp các lá bài kiểm tra: hễ ra màu Đen thì thu vào tay, lặp lại cho tới khi gặp lá màu Đỏ mới dừng.',
        descriptionEn:
          'At turn start, repeatedly judge and claim Black cards until a Red card appears.',
      },
      {
        id: 'qing_guo',
        nameVi: 'Thủy Bộ Pháp',
        nameEn: 'Waterglide Step',
        descriptionVi:
          'Ngoài lượt mình, mọi lá màu Đen trên tay đều dùng được thay Né Đòn. Khi chưa mặc giáp, đối thủ nhắm vào bạn bị tính khoảng cách xa thêm 1.',
        descriptionEn:
          'Play any Black hand card as Shadow Step; gain +1 defensive distance while wearing no Armor.',
      },
    ],
  },

  // --- XÍCH DIỄM ĐƯỜNG (8 hiệp khách) ---
  {
    id: 'viem_liet_vuong',
    legacySlotId: 'sun_quan',
    nameVi: 'Tôn Trọng',
    nameEn: 'Yan Liewang',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: true,
    skills: [
      {
        id: 'zhi_heng',
        nameVi: 'Dung Luyện Quyết',
        nameEn: 'Forge Balance',
        descriptionVi:
          'Mỗi lượt một lần, bỏ đi bao nhiêu lá bài tùy chọn để rút lại đúng bấy nhiêu lá mới; nếu trên tay còn tối đa 1 lá, rút thêm 1 lá.',
        descriptionEn:
          'Once per turn, discard any number of cards and draw that many; draw +1 if hand ≤ 1.',
      },
      {
        id: 'jiu_yuan',
        nameVi: 'Xích Đan Cứu',
        nameEn: 'Crimson Succor',
        descriptionVi:
          'Kỹ năng Minh Chủ: Khi đồng môn phe Xích Diễm dùng Thuốc Hồi Máu cứu bạn lúc về 0 máu, bạn được hồi thêm 1 máu.',
        descriptionEn:
          'Sovereign Skill: Gain +1 bonus HP when rescued by a Crimson Flame ally.',
        isLordSkill: true,
      },
    ],
  },
  {
    id: 'cam_da_sat',
    legacySlotId: 'gan_ning',
    nameVi: 'Cam Bá',
    nameEn: 'Gan Yesha',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'qi_xi',
        nameVi: 'Hắc Ảnh Phá',
        nameEn: 'Night Raid Break',
        descriptionVi:
          'Dùng mọi lá màu Đen để đánh như Phá Bỏ Bài. Mỗi lượt một lần, sau khi dùng Cẩm Nang Thường mà trên tay còn tối đa 2 lá, bạn được rút thêm 1 lá.',
        descriptionEn:
          'Play any Black card as Break Formation; once per turn, draw 1 card if a scroll leaves ≤ 2 hand cards.',
      },
    ],
  },
  {
    id: 'luc_tram_an',
    legacySlotId: 'lu_meng',
    nameVi: 'Lữ Minh',
    nameEn: 'Lu Chenyin',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'ke_ji',
        nameVi: 'Tĩnh Tâm Thủ',
        nameEn: 'Stillness Guard',
        descriptionVi:
          'Nếu trong lượt đánh bạn không dùng bất kỳ lá Đánh Chém nào, cuối lượt được giữ lại toàn bộ bài trên tay không cần bỏ, đồng thời rút thêm 1 lá.',
        descriptionEn:
          'If you played no Blade Strike this turn, skip discard phase and draw 1 card at turn end.',
      },
    ],
  },
  {
    id: 'hoang_bat_dich',
    legacySlotId: 'huang_gai',
    nameVi: 'Hoàng Phúc',
    nameEn: 'Huang Buyi',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'ku_rou',
        nameVi: 'Phần Tâm Quyết',
        nameEn: 'Scorched Oath',
        descriptionVi:
          'Trong lượt đánh, tự hy sinh 1 máu để rút ngay 2 lá bài. Lần đầu dùng chiêu này mỗi lượt giúp bạn được đánh thêm 1 Đánh Chém; khi còn từ 2 máu trở xuống, bạn được giữ thêm 1 lá cuối lượt.',
        descriptionEn:
          'Lose 1 HP to draw 2 cards; first use each turn grants +1 Strike limit; +1 hand limit when HP ≤ 2.',
      },
    ],
  },
  {
    id: 'tieu_viem_lang',
    legacySlotId: 'zhou_yu',
    nameVi: 'Chu Cẩn',
    nameEn: 'Xiao Yanlang',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 3,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'ying_zi',
        nameVi: 'Liệt Diễm Huy',
        nameEn: 'Blaze Genius',
        descriptionVi:
          'Ở mỗi pha rút bài, bạn được rút thêm 1 lá, đồng thời được giữ thêm 1 lá cuối lượt.',
        descriptionEn: 'Draw 1 extra card during Draw phase; gain +1 maximum hand limit.',
      },
      {
        id: 'fan_jian',
        nameVi: 'Ly Tâm Ấn',
        nameEn: 'Discord Mark',
        descriptionVi:
          'Mỗi lượt một lần, chỉ định 1 đối thủ đoán chất bài rồi rút 1 lá trên tay bạn: nếu họ đoán sai sẽ mất 1 máu và bạn được rút 1 lá.',
        descriptionEn:
          'Once per turn, opponent guesses a suit and takes 1 hand card: wrong guess deals 1 damage and you draw 1.',
      },
    ],
  },
  {
    id: 'ha_tuyet_nghi',
    legacySlotId: 'da_qiao',
    nameVi: 'Kiều Tuyết',
    nameEn: 'Xia Xueyi',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 3,
    gender: 'FEMALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'guo_se',
        nameVi: 'Chỉ Huyệt Pháp',
        nameEn: 'Acupoint Art',
        descriptionVi:
          'Trong lượt đánh, dùng mọi lá chất Rô để đánh như Bùa Khóa Lượt.',
        descriptionEn: 'Play any Diamond card as Acupoint Seal.',
      },
      {
        id: 'liu_li',
        nameVi: 'Chuyển Hoa Ảnh',
        nameEn: 'Petal Shift',
        descriptionVi:
          'Khi làm mục tiêu của Đánh Chém, có thể bỏ 1 lá bài để chuyển hướng đòn đánh đó sang người khác trong tầm; nếu trên tay còn tối đa 1 lá, bạn rút thêm 1 lá.',
        descriptionEn:
          'Discard 1 card to redirect an incoming Strike; if ≤ 1 hand card remains, draw 1 card.',
      },
    ],
  },
  {
    id: 'mo_dung_tuyet',
    legacySlotId: 'lu_xun',
    nameVi: 'Lục Ngôn',
    nameEn: 'Murong Xue',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 3,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'qian_xun',
        nameVi: 'Băng Tâm Cảnh',
        nameEn: 'Serene Ward',
        descriptionVi:
          'Miễn nhiễm với Lấy Bài Gần và Bùa Khóa Lượt. Mọi lá Cẩm Nang bạn dùng đều bỏ qua khoảng cách, và bạn được giữ thêm 1 lá cuối lượt.',
        descriptionEn:
          'Immune to Sleight of Hand & Acupoint Seal; your scrolls ignore distance and gain +1 maximum hand limit.',
      },
      {
        id: 'lian_ying',
        nameVi: 'Bạch Hạc Quy',
        nameEn: 'Crane Return',
        descriptionVi:
          'Mỗi khi trên tay vừa hết sạch lá cuối cùng, lập tức rút lại 1 lá bài mới.',
        descriptionEn: 'Draw 1 card whenever you lose your last hand card.',
      },
    ],
  },
  {
    id: 'bach_cam_y',
    legacySlotId: 'sun_shang_xiang',
    nameVi: 'Tôn Hương',
    nameEn: 'Bai Jinyi',
    faction: 'XICH_DIEM',
    factionLabelVi: 'Xích Diễm',
    factionLabelEn: 'Crimson Flame',
    baseMaxHp: 3,
    gender: 'FEMALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'jie_yin',
        nameVi: 'Hợp Hoan Khí',
        nameEn: 'Vital Accord',
        descriptionVi:
          'Mỗi lượt một lần, bỏ đi 2 lá trên tay để cùng một hiệp khách nam đang mất máu mỗi người hồi lại 1 máu.',
        descriptionEn:
          'Once per turn, discard 2 cards so you and a wounded male fighter each restore 1 HP.',
      },
      {
        id: 'xiao_ji',
        nameVi: 'Xảo Trang Vũ',
        nameEn: 'Blade Dancer',
        descriptionVi:
          'Mỗi khi mất đi một món trang bị đang mang, rút ngay 2 lá. Ngoài ra, mỗi lượt một lần khi dùng Cẩm Nang Thường cũng được rút thêm 1 lá.',
        descriptionEn:
          'Draw 2 cards when losing gear, and draw 1 card whenever playing a scroll.',
      },
    ],
  },

  // --- U MINH ĐẠO (3 hiệp khách) ---
  {
    id: 'duoc_vo_uu',
    legacySlotId: 'hua_tuo',
    nameVi: 'Hoa Nguyên',
    nameEn: 'Yao Wuyou',
    faction: 'U_MINH',
    factionLabelVi: 'U Minh',
    factionLabelEn: 'Shadow Veil',
    baseMaxHp: 3,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'qing_nang',
        nameVi: 'Thanh Tâm Đan',
        nameEn: 'Pure Balm',
        descriptionVi:
          'Mỗi lượt một lần, bỏ 1 lá trên tay giúp một người bất kỳ hồi 1 máu; nếu chữa cho người khác mình, bạn được rút thêm 1 lá.',
        descriptionEn:
          'Once per turn, discard 1 card to heal any fighter 1 HP; healing another fighter also draws you 1 card.',
      },
      {
        id: 'ji_jiu',
        nameVi: 'Hồi Sinh Thủ',
        nameEn: 'Lifeline Touch',
        descriptionVi:
          'Ngoài lượt của mình, dùng mọi lá màu Đỏ thay cho Thuốc Hồi Máu.',
        descriptionEn: 'Outside your turn, treat any Red card as an Elixir Pill.',
      },
    ],
  },
  {
    id: 'tham_mac_ngon',
    legacySlotId: 'lu_bu',
    nameVi: 'Lữ Phụng',
    nameEn: 'Shen Moyan',
    faction: 'U_MINH',
    factionLabelVi: 'U Minh',
    factionLabelEn: 'Shadow Veil',
    baseMaxHp: 4,
    gender: 'MALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'wu_shuang',
        nameVi: 'Tuyệt Thế Ma Đao',
        nameEn: 'Peerless Edge',
        descriptionVi:
          'Đòn Đánh Chém của bạn buộc đối thủ tốn tới 2 Né Đòn mới tránh được; khi mở Đấu Tay Đôi, đối thủ phải đánh 2 Đánh Chém mỗi lượt. Khoảng cách từ bạn tới địch luôn giảm 1.',
        descriptionEn:
          'Your Blade Strikes require 2 Shadow Steps, Trials require 2 Strikes; -1 offensive distance.',
      },
    ],
  },
  {
    id: 'da_vo_ngan',
    legacySlotId: 'diao_chan',
    nameVi: 'Điêu Nguyệt',
    nameEn: 'Ye Wuhen',
    faction: 'U_MINH',
    factionLabelVi: 'U Minh',
    factionLabelEn: 'Shadow Veil',
    baseMaxHp: 3,
    gender: 'FEMALE',
    isLordCandidate: false,
    skills: [
      {
        id: 'li_jian',
        nameVi: 'Mê Hồn Ấn',
        nameEn: 'Discord Charm',
        descriptionVi:
          'Mỗi lượt một lần, bỏ 1 lá bài để ép hai hiệp khách nam còn sống phải giao đấu với nhau như Đấu Tay Đôi.',
        descriptionEn:
          'Once per turn, discard 1 card to force two male fighters into Trial by Combat.',
      },
      {
        id: 'bi_yue',
        nameVi: 'Nguyệt Ẩn Ảnh',
        nameEn: 'Moonlit Veil',
        descriptionVi:
          'Cuối lượt được rút thêm 1 lá; nếu lúc đó trên tay chỉ còn tối đa 1 lá thì rút tới 2 lá.',
        descriptionEn:
          'At turn end, draw 2 cards if holding ≤ 1 hand card, otherwise draw 1 card.',
      },
    ],
  },
];

const HERO_BY_CUU_CHAU_OR_LEGACY_ID: Readonly<
  Record<string, CuuChauHeroDefinition>
> = (() => {
  const map: Record<string, CuuChauHeroDefinition> = {};
  for (const h of CUU_CHAU_HEROES) {
    map[h.id] = h;
    map[h.legacySlotId] = h;
  }
  return map;
})();

export function getCuuChauHeroDisplay(
  heroId: string | null | undefined,
  locale: CuuChauLocale = 'vi',
): {
  readonly id: string;
  readonly name: string;
  readonly factionId: string;
  readonly factionEmblem: string;
  readonly factionLabel: string;
  readonly skills: readonly {
    readonly id: string;
    readonly name: string;
    readonly description: string;
    readonly isLordSkill?: boolean;
  }[];
} | null {
  if (!heroId) return null;
  const hero = HERO_BY_CUU_CHAU_OR_LEGACY_ID[heroId];
  if (!hero) return null;
  const faction = getCuuChauFactionDisplay(hero.faction, locale);
  return {
    id: hero.id,
    name: locale === 'en' ? hero.nameEn ?? hero.nameVi : hero.nameVi,
    factionId: faction.id,
    factionEmblem: faction.emblem,
    factionLabel: faction.shortName,
    skills: hero.skills.map((s) => ({
      id: s.id,
      name: locale === 'en' ? s.nameEn ?? s.nameVi : s.nameVi,
      description:
        locale === 'en' ? s.descriptionEn ?? s.descriptionVi : s.descriptionVi,
      ...(s.isLordSkill ? { isLordSkill: true } : {}),
    })),
  };
}

/** Toàn bộ 25/25 hiệp khách Cửu Châu đều có cơ chế remix bản sắc riêng (chống reskin 1:1). */
export const CUU_CHAU_REMIXED_HERO_IDS: readonly string[] =
  CUU_CHAU_HEROES.map((h) => h.id);

export const CUU_CHAU_HERO_SKILLS: Readonly<
  Record<string, HeroSkillHandler>
> = {
  trieu_thien_hanh: {
    heroId: 'trieu_thien_hanh',
    onStrikeHit: (state, sourceSeat, _targetSeat, strikeCards, rng, rt) => {
      if (state.turnFlags?.crimsonEdgeDrawnThisTurn) {
        return state;
      }
      if (!strikeCards.some((c) => isRedSuit(c.suit))) {
        return state;
      }
      const source = rt.getPlayerBySeat(state, sourceSeat);
      if (!source.alive) return state;
      const dealt = rt.dealCardsToSeat(state, sourceSeat, 1, rng);
      return {
        ...dealt.state,
        turnFlags: {
          satUsedThisTurn: dealt.state.turnFlags?.satUsedThisTurn ?? 0,
          skipPlayPhase: dealt.state.turnFlags?.skipPlayPhase ?? false,
          ...dealt.state.turnFlags,
          crimsonEdgeDrawnThisTurn: true,
        },
        actionLog: [
          ...dealt.state.actionLog,
          `${source.displayName} kích hoạt Xích Khí Trảm, rút thêm ${dealt.dealt.length} lá.`,
        ],
      };
    },
  },
  tham_tinh_ha: {
    heroId: 'tham_tinh_ha',
    maxHandLimitModifier: () => 1,
    canBeTargetedBy: (_state, target, cardKey) => {
      if (
        target.handCards.length === 0 &&
        (cardKey === 'sat' ||
          cardKey === 'pha_giap_tram' ||
          cardKey === 'quyet_dau' ||
          cardKey === 'kinh_loi_chan')
      ) {
        return false;
      }
      return true;
    },
  },
  bach_ngoc_thanh: {
    heroId: 'bach_ngoc_thanh',
    onDodgePlayed: (state, seatIndex, rng, rt) => {
      if (state.currentTurnSeat === seatIndex) {
        return state;
      }
      const player = rt.getPlayerBySeat(state, seatIndex);
      if (!player.alive || player.handCards.length > 2) {
        return state;
      }
      const dealt = rt.dealCardsToSeat(state, seatIndex, 1, rng);
      return {
        ...dealt.state,
        actionLog: [
          ...dealt.state.actionLog,
          `${player.displayName} kích hoạt Du Long Thế, rút ${dealt.dealt.length} lá bài.`,
        ],
      };
    },
  },
  khuong_vo_ta: {
    heroId: 'khuong_vo_ta',
    distanceModifier: () => -1,
  },
  lam_thanh_vu: {
    heroId: 'lam_thanh_vu',
    onPeachRescueBonus: (_state, dyingPlayer, rescuer, rt) => {
      if (dyingPlayer.identity !== 'LORD' || rescuer.seatIndex === dyingPlayer.seatIndex) {
        return 0;
      }
      const faction = rt.getHeroFaction(rescuer.heroId);
      return faction === 'THANH_VAN' || faction === 'SHU' ? 1 : 0;
    },
    extraDrawCount: (_state, player) => (player.hp <= 2 ? 1 : 0),
  },
  loi_chan_son: {
    heroId: 'loi_chan_son',
    unlimitedSat: true,
    distanceModifier: () => -1,
  },
  to_mong_dao: {
    heroId: 'to_mong_dao',
    ignoreScrollDistance: true,
    extraDrawCount: (_state, player) =>
      player.equipments.weapon ||
      player.equipments.armor ||
      player.equipments.plusOneHorse ||
      player.equipments.minusOneHorse
        ? 1
        : 0,
    onNormalScrollPlayed: (state, seatIndex, rng, rt) =>
      rt.dealCardsToSeat(state, seatIndex, 1, rng).state,
  },
  han_thiet_phong: {
    heroId: 'han_thiet_phong',
    onAfterDamageTaken: (state, targetSeat, _sourceSeat, _amount, _cards, rng, rt) =>
      rt.dealCardsToSeat(state, targetSeat, 1, rng).state,
  },
  co_huyen_co: {
    heroId: 'co_huyen_co',
  },
  nghiem_cuong: {
    heroId: 'nghiem_cuong',
    maxHandLimitModifier: (_state, player) => (player.hp < player.maxHp ? 1 : 0),
  },
  thach_pha_thien: {
    heroId: 'thach_pha_thien',
    distanceModifier: (from, _to, state) =>
      state?.currentTurnSeat === from.seatIndex && state?.turnFlags?.luoYiActive ? -1 : 0,
  },
  ly_tri_vi: {
    heroId: 'ly_tri_vi',
    maxHandLimitModifier: () => 1,
    onTurnEnd: (state, seatIndex, rng, rt) => {
      const player = rt.getPlayerBySeat(state, seatIndex);
      if (!player.alive || player.hp >= player.maxHp || player.handCards.length > 1) {
        return state;
      }
      const dealt = rt.dealCardsToSeat(state, seatIndex, 1, rng);
      return {
        ...dealt.state,
        actionLog: [
          ...dealt.state.actionLog,
          `${player.displayName} kích hoạt Thiên Mệnh Thu, rút ${dealt.dealt.length} lá cuối lượt.`,
        ],
      };
    },
  },
  thuy_u_linh: {
    heroId: 'thuy_u_linh',
    defensiveDistanceModifier: (target) => (!target.equipments.armor ? 1 : 0),
  },
  truong_huy_dieu: {
    heroId: 'truong_huy_dieu',
    distanceModifier: () => -1,
    onTurnEnd: (state, seatIndex, rng, rt) => {
      const player = rt.getPlayerBySeat(state, seatIndex);
      if (player.alive && player.handCards.length <= 1) {
        return rt.dealCardsToSeat(state, seatIndex, 1, rng).state;
      }
      return state;
    },
  },
  viem_liet_vuong: {
    heroId: 'viem_liet_vuong',
    onPeachRescueBonus: (_state, dyingPlayer, rescuer, rt) => {
      if (dyingPlayer.identity !== 'LORD' || rescuer.seatIndex === dyingPlayer.seatIndex) {
        return 0;
      }
      const faction = rt.getHeroFaction(rescuer.heroId);
      return faction === 'XICH_DIEM' || faction === 'WU' ? 1 : 0;
    },
  },
  cam_da_sat: {
    heroId: 'cam_da_sat',
    onNormalScrollPlayed: (state, seatIndex, rng, rt) => {
      if (state.turnFlags?.qiXiDrawnThisTurn) {
        return state;
      }
      const player = rt.getPlayerBySeat(state, seatIndex);
      if (!player.alive || player.handCards.length > 2) {
        return state;
      }
      const dealt = rt.dealCardsToSeat(state, seatIndex, 1, rng);
      return {
        ...dealt.state,
        turnFlags: {
          satUsedThisTurn: dealt.state.turnFlags?.satUsedThisTurn ?? 0,
          skipPlayPhase: dealt.state.turnFlags?.skipPlayPhase ?? false,
          ...dealt.state.turnFlags,
          qiXiDrawnThisTurn: true,
        },
        actionLog: [
          ...dealt.state.actionLog,
          `${player.displayName} kích hoạt Hắc Ảnh Phá, rút thêm ${dealt.dealt.length} lá.`,
        ],
      };
    },
  },
  hoang_bat_dich: {
    heroId: 'hoang_bat_dich',
    maxHandLimitModifier: (_state, player) => (player.hp <= 2 ? 1 : 0),
  },
  tieu_viem_lang: {
    heroId: 'tieu_viem_lang',
    maxHandLimitModifier: () => 1,
  },
  ha_tuyet_nghi: {
    heroId: 'ha_tuyet_nghi',
  },
  luc_tram_an: {
    heroId: 'luc_tram_an',
    onTurnEnd: (state, seatIndex, rng, rt) => {
      if (!state.turnFlags?.satPlayedOrUsedThisTurn) {
        return rt.dealCardsToSeat(state, seatIndex, 1, rng).state;
      }
      return state;
    },
  },
  mo_dung_tuyet: {
    heroId: 'mo_dung_tuyet',
    ignoreScrollDistance: true,
    maxHandLimitModifier: () => 1,
    onHandCardsLost: (state, seatIndex, prevHandCount, rng, rt) => {
      const player = rt.getPlayerBySeat(state, seatIndex);
      if (prevHandCount > 0 && player.handCards.length === 0) {
        return rt.dealCardsToSeat(state, seatIndex, 1, rng).state;
      }
      return state;
    },
  },
  bach_cam_y: {
    heroId: 'bach_cam_y',
    onEquipLost: (state, seatIndex, _lostCount, rng, rt) =>
      rt.dealCardsToSeat(state, seatIndex, 2, rng).state,
    onNormalScrollPlayed: (state, seatIndex, rng, rt) => {
      if (state.turnFlags?.bachCamYScrollDrawnThisTurn) {
        return state;
      }
      const dealt = rt.dealCardsToSeat(state, seatIndex, 1, rng);
      return {
        ...dealt.state,
        turnFlags: {
          satUsedThisTurn: dealt.state.turnFlags?.satUsedThisTurn ?? 0,
          skipPlayPhase: dealt.state.turnFlags?.skipPlayPhase ?? false,
          ...dealt.state.turnFlags,
          bachCamYScrollDrawnThisTurn: true,
        },
      };
    },
  },
  tham_mac_ngon: {
    heroId: 'tham_mac_ngon',
    strikeDodgeRequiredCount: () => 2,
    duelSatRequiredCount: () => 2,
    distanceModifier: () => -1,
  },
  duoc_vo_uu: {
    heroId: 'duoc_vo_uu',
  },
  da_vo_ngan: {
    heroId: 'da_vo_ngan',
    onTurnEnd: (state, seatIndex, rng, rt) => {
      const player = rt.getPlayerBySeat(state, seatIndex);
      if (!player.alive) {
        return state;
      }
      const drawCount = player.handCards.length <= 1 ? 2 : 1;
      const dealt = rt.dealCardsToSeat(state, seatIndex, drawCount, rng);
      return {
        ...dealt.state,
        actionLog: [
          ...dealt.state.actionLog,
          `${player.displayName} kích hoạt Nguyệt Ẩn Ảnh, rút ${dealt.dealt.length} lá bài.`,
        ],
      };
    },
  },
};

const EXTRA_FOUR_TEMPLATES: readonly CardTemplate[] = [
  {
    cardKey: 'pha_giap_tram',
    nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['pha_giap_tram']!.nameVi,
    category: 'BASIC',
    suit: 'SPADE',
    rank: 4,
    isEx: true,
    descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['pha_giap_tram']!.descriptionVi,
  },
  {
    cardKey: 'pha_giap_tram',
    nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['pha_giap_tram']!.nameVi,
    category: 'BASIC',
    suit: 'CLUB',
    rank: 1,
    isEx: true,
    descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['pha_giap_tram']!.descriptionVi,
  },
  {
    cardKey: 'chan_khi_ho_the',
    nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['chan_khi_ho_the']!.nameVi,
    category: 'NORMAL_SCROLL',
    suit: 'HEART',
    rank: 5,
    isEx: true,
    descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['chan_khi_ho_the']!.descriptionVi,
  },
  {
    cardKey: 'chan_khi_ho_the',
    nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['chan_khi_ho_the']!.nameVi,
    category: 'NORMAL_SCROLL',
    suit: 'DIAMOND',
    rank: 6,
    isEx: true,
    descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['chan_khi_ho_the']!.descriptionVi,
  },
];

function mapLegacyTemplateToCuuChau(tpl: CardTemplate): CardTemplate {
  let nextTpl: CardTemplate = tpl;
  if (tpl.cardKey === 'nhan_vuong_thuan' && tpl.suit === 'CLUB' && tpl.rank === 2) {
    nextTpl = {
      cardKey: 'hoan_anh_giap',
      nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['hoan_anh_giap']!.nameVi,
      category: 'ARMOR',
      suit: 'CLUB',
      rank: 2,
      isEx: true,
      descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['hoan_anh_giap']!.descriptionVi,
    };
  } else if (tpl.cardKey === 'thiem_dien' && tpl.suit === 'HEART' && tpl.rank === 12) {
    nextTpl = {
      cardKey: 'tu_khi_hoan',
      nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['tu_khi_hoan']!.nameVi,
      category: 'WEAPON',
      suit: 'HEART',
      rank: 12,
      attackRange: 2,
      isEx: true,
      descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['tu_khi_hoan']!.descriptionVi,
    };
  } else if (tpl.cardKey === 'qua_ha_sai_cau' && tpl.suit === 'SPADE' && tpl.rank === 3) {
    nextTpl = {
      cardKey: 'kinh_loi_chan',
      nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['kinh_loi_chan']!.nameVi,
      category: 'NORMAL_SCROLL',
      suit: 'SPADE',
      rank: 3,
      isEx: true,
      descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['kinh_loi_chan']!.descriptionVi,
    };
  } else if (tpl.cardKey === 'thuan_thu_khien_duong' && tpl.suit === 'DIAMOND' && tpl.rank === 3) {
    nextTpl = {
      cardKey: 'kinh_loi_chan',
      nameVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['kinh_loi_chan']!.nameVi,
      category: 'NORMAL_SCROLL',
      suit: 'DIAMOND',
      rank: 3,
      isEx: true,
      descriptionVi: CUU_CHAU_CARD_DISPLAY_BY_KEY['kinh_loi_chan']!.descriptionVi,
    };
  }

  const display = CUU_CHAU_CARD_DISPLAY_BY_KEY[nextTpl.cardKey];
  return {
    ...nextTpl,
    nameVi: display?.nameVi ?? nextTpl.nameVi,
    descriptionVi: display?.descriptionVi ?? nextTpl.descriptionVi,
  };
}

export const CUU_CHAU_DECK_TEMPLATES: readonly CardTemplate[] = [
  ...STANDARD_DECK_TEMPLATES.map(mapLegacyTemplateToCuuChau),
  ...EXTRA_FOUR_TEMPLATES,
];

export function createCuuChau112Deck(
  rng: () => number = Math.random,
): CardInstance[] {
  const instances: CardInstance[] = CUU_CHAU_DECK_TEMPLATES.map(
    (tpl, index) => {
      const display = CUU_CHAU_CARD_DISPLAY_BY_KEY[tpl.cardKey];
      return {
        id: `cc_${String(index + 1).padStart(3, '0')}_${tpl.cardKey}`,
        cardKey: tpl.cardKey,
        nameVi: display?.nameVi ?? tpl.nameVi,
        ...(display ? { nameEn: display.nameEn } : {}),
        category: tpl.category,
        suit: tpl.suit,
        rank: tpl.rank,
        ...(tpl.attackRange !== undefined
          ? { attackRange: tpl.attackRange }
          : {}),
      };
    },
  );
  return shuffleArray(instances, rng);
}

const CUU_CHAU_MANIFEST: PackManifest = {
  id: 'cuu_chau_core',
  version: '1.0.0',
  rulesetVersion: '2.0.0',
  title: {
    vi: 'Cửu Châu Ẩn Kiếm — Bản Cơ Bản',
    en: 'Blades of the Nine Realms — Core Set',
  },
  isDlc: false,
  contentHash: 'cuuchau112',
  heroIds: CUU_CHAU_HEROES.map((h) => h.id),
  cardKeys: [...new Set(CUU_CHAU_DECK_TEMPLATES.map((c) => c.cardKey))],
};

export const CUU_CHAU_CORE_PACK: ContentPack = {
  manifest: CUU_CHAU_MANIFEST,
  factions: CUU_CHAU_FACTIONS,
  roles: CUU_CHAU_ROLES,
  heroes: CUU_CHAU_HEROES,
  lordHeroIds: ['lam_thanh_vu', 'han_thiet_phong', 'viem_liet_vuong'],
  deckTemplates: CUU_CHAU_DECK_TEMPLATES,
  heroSkills: CUU_CHAU_HERO_SKILLS,
  playPhaseSkillIds: [
    'ren_de',
    'ji_jiang',
    'zhi_heng',
    'ku_rou',
    'fan_jian',
    'jie_yin',
    'qing_nang',
    'li_jian',
  ],
};
