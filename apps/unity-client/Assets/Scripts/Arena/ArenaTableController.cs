using System;
using System.Collections.Generic;
using CuuChau.Data;
using CuuChau.Net;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CuuChau.Arena
{
    /// <summary>
    /// Điều phối bố cục bàn đấu hình móng ngựa Responsive cho 4 đến 8 người chơi
    /// (tương thích 1920x1080, 1280x720 và 960x600: không đụng thanh đầu trang, cụm 3 ấn đồng góc trên-phải,
    /// thanh dây cháy trung tâm lẫn cụm nút hành động góc dưới-phải).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaTableController : MonoBehaviour
    {
        private static readonly Vector2 ViewerSeatAnchor = new(0.125f, 0.126f);
        private static readonly Vector2 ViewerSeatSize = new(392f, 202f);
        private static readonly Vector2 OpponentSeatSize = new(368f, 188f);

        private readonly List<SeatPlaqueView> _seatViews = new();
        private readonly Dictionary<int, SeatPlaqueView> _seatByIndex = new();

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private RectTransform _rootRect;
        private bool _initialized;
        private bool _reducedMotion;

        private int _viewerSeatIndex;
        private int _currentTurnSeat = -1;
        private int _targetedSeat = -1;

        public event Action<int> OnSeatClicked;
        public event Action<CardInstanceDto, string, RectTransform> OnEquipmentHovered;
        public event Action OnEquipmentHoverExited;

        public int ViewerSeatIndex => _viewerSeatIndex;

        public void InitializeArena(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            _catalog = catalog;
            _serifFont = serifFont;
            _sansFont = sansFont;
            _monoFont = monoFont;

            _rootRect = transform as RectTransform;
            if (_rootRect == null) _rootRect = gameObject.AddComponent<RectTransform>();
            _rootRect.anchorMin = Vector2.zero;
            _rootRect.anchorMax = Vector2.one;
            _rootRect.offsetMin = Vector2.zero;
            _rootRect.offsetMax = Vector2.zero;

            _initialized = true;
        }

        public void UpdateFromState(PlayerViewStateDto state)
        {
            if (!_initialized) InitializeArena(_catalog, _serifFont, _sansFont, _monoFont);
            if (state == null || state.Players == null || state.Players.Count == 0) return;

            int totalPlayers = state.Players.Count;
            _viewerSeatIndex = Mathf.Clamp(state.ViewerSeatIndex, 0, totalPlayers - 1);
            _currentTurnSeat = state.CurrentTurnSeat;

            int aliveCount = 0;
            int unrevealedAliveCount = 0;
            for (int i = 0; i < totalPlayers; i++)
            {
                PublicPlayerViewDto p = state.Players[i];
                if (p == null || !p.Alive) continue;
                aliveCount++;
                if (!p.IsIdentityRevealed && !string.Equals(p.Identity, "LORD", StringComparison.OrdinalIgnoreCase))
                {
                    unrevealedAliveCount++;
                }
            }

            EnsureSeatPool(totalPlayers);
            _seatByIndex.Clear();

            for (int i = 0; i < _seatViews.Count; i++)
            {
                SeatPlaqueView view = _seatViews[i];
                if (i >= totalPlayers)
                {
                    view.gameObject.SetActive(false);
                    continue;
                }

                PublicPlayerViewDto player = state.Players[i];
                view.gameObject.SetActive(true);
                view.SetTableContext(totalPlayers, aliveCount, unrevealedAliveCount);

                int relIndex = (player.SeatIndex - _viewerSeatIndex + totalPlayers) % totalPlayers;
                PositionSeatView(view, relIndex, totalPlayers);

                bool isCurrentTurn = player.SeatIndex == _currentTurnSeat;
                bool isTargeted = player.SeatIndex == _targetedSeat;
                view.BindPlayer(player, _catalog, isCurrentTurn, isTargeted);
                view.SetReducedMotion(_reducedMotion);

                _seatByIndex[player.SeatIndex] = view;
            }
        }

        public void PopulateDemoPreview(int totalSeats = 6, int targetedSeatIndex = 3)
        {
            if (!_initialized) InitializeArena(_catalog, _serifFont, _sansFont, _monoFont);

            int clampedTotal = Mathf.Clamp(totalSeats, 4, 8);
            _viewerSeatIndex = 0;
            _currentTurnSeat = 0;
            _targetedSeat = Mathf.Clamp(targetedSeatIndex, 0, clampedTotal - 1);

            EnsureSeatPool(clampedTotal);
            _seatByIndex.Clear();

            var demoRoster = BuildDemoRoster();
            int aliveCount = clampedTotal;
            int unrevealedAlive = Mathf.Max(0, clampedTotal - 1);

            for (int i = 0; i < _seatViews.Count; i++)
            {
                SeatPlaqueView view = _seatViews[i];
                if (i >= clampedTotal)
                {
                    view.gameObject.SetActive(false);
                    continue;
                }

                view.gameObject.SetActive(true);
                view.SetTableContext(clampedTotal, aliveCount, unrevealedAlive);
                PositionSeatView(view, i, clampedTotal);

                DemoSeatSpec spec = demoRoster[i % demoRoster.Length];
                view.PopulateSample(
                    i,
                    spec.HeroId,
                    spec.HeroNameVi,
                    spec.Faction,
                    spec.IdentityLabel,
                    spec.Hp,
                    spec.MaxHp,
                    spec.HandCount,
                    _catalog,
                    isCurrentTurn: i == _currentTurnSeat,
                    isTargeted: i == _targetedSeat,
                    equipments: spec.Equipments,
                    delayedScrolls: spec.DelayedScrolls);
                view.SetReducedMotion(_reducedMotion);

                _seatByIndex[i] = view;
            }
        }

        public SeatPlaqueView GetSeatView(int seatIndex)
        {
            return _seatByIndex.TryGetValue(seatIndex, out SeatPlaqueView view) ? view : null;
        }

        public void SetTargetedSeat(int seatIndex)
        {
            _targetedSeat = seatIndex;
            foreach (KeyValuePair<int, SeatPlaqueView> kvp in _seatByIndex)
            {
                kvp.Value.SetTargeted(kvp.Key == seatIndex);
            }
        }

        public void SetValidTargetSeats(IReadOnlyCollection<int> validSeatIndices)
        {
            var set = validSeatIndices != null ? new HashSet<int>(validSeatIndices) : null;
            foreach (KeyValuePair<int, SeatPlaqueView> kvp in _seatByIndex)
            {
                kvp.Value.SetValidTargetHighlight(set != null && set.Contains(kvp.Key));
            }
        }

        public void SetReducedMotion(bool reducedMotion)
        {
            _reducedMotion = reducedMotion;
            for (int i = 0; i < _seatViews.Count; i++)
            {
                _seatViews[i].SetReducedMotion(reducedMotion);
            }
        }

        /// <summary>
        /// Trả về neo chuẩn hóa (0..1 trong khung bàn đấu) theo vị trí tương đối so với Viewer (relIndex = 0 là Tôi ở Góc Dưới-Trái).
        /// Đảm bảo khoảng thở sạch trên chồng bài trung tâm, dưới thanh đầu trang và trên ActionDock ở cả 960x600.
        /// </summary>
        public Vector2 GetHorseshoeAnchor(int relIndex, int totalPlayers)
        {
            if (relIndex <= 0) return ViewerSeatAnchor;

            int opponentCount = Mathf.Clamp(totalPlayers - 1, 3, 7);
            int oppIdx = Mathf.Clamp(relIndex - 1, 0, opponentCount - 1);

            switch (opponentCount)
            {
                case 3: // 4P
                    return oppIdx switch
                    {
                        0 => new Vector2(0.140f, 0.525f),
                        1 => new Vector2(0.500f, 0.848f),
                        _ => new Vector2(0.860f, 0.525f),
                    };
                case 4: // 5P
                    return oppIdx switch
                    {
                        0 => new Vector2(0.132f, 0.490f),
                        1 => new Vector2(0.345f, 0.832f),
                        2 => new Vector2(0.655f, 0.832f),
                        _ => new Vector2(0.868f, 0.490f),
                    };
                case 5: // 6P
                    return oppIdx switch
                    {
                        0 => new Vector2(0.122f, 0.520f),
                        1 => new Vector2(0.285f, 0.828f),
                        2 => new Vector2(0.500f, 0.852f),
                        3 => new Vector2(0.715f, 0.828f),
                        _ => new Vector2(0.878f, 0.520f),
                    };
                case 6: // 7P
                    return oppIdx switch
                    {
                        0 => new Vector2(0.115f, 0.430f),
                        1 => new Vector2(0.178f, 0.715f),
                        2 => new Vector2(0.388f, 0.848f),
                        3 => new Vector2(0.612f, 0.848f),
                        4 => new Vector2(0.822f, 0.715f),
                        _ => new Vector2(0.885f, 0.430f),
                    };
                default: // 7 opponents (8P table — zero seat/HUD/dock collisions at 960x600..1080p)
                    return oppIdx switch
                    {
                        0 => new Vector2(0.112f, 0.395f),
                        1 => new Vector2(0.128f, 0.655f),
                        2 => new Vector2(0.305f, 0.835f),
                        3 => new Vector2(0.500f, 0.852f),
                        4 => new Vector2(0.695f, 0.835f),
                        5 => new Vector2(0.872f, 0.655f),
                        _ => new Vector2(0.888f, 0.395f),
                    };
            }
        }

        private void Update()
        {
            if (!_initialized) return;

            for (int i = 0; i < _seatViews.Count; i++)
            {
                if (_seatViews[i].gameObject.activeInHierarchy)
                {
                    _seatViews[i].UpdateParallax(Vector2.zero);
                }
            }
        }

        private void PositionSeatView(SeatPlaqueView view, int relIndex, int totalPlayers)
        {
            var rt = view.GetComponent<RectTransform>();
            Vector2 anchor = GetHorseshoeAnchor(relIndex, totalPlayers);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;

            bool isViewer = relIndex == 0;
            rt.sizeDelta = isViewer ? ViewerSeatSize : OpponentSeatSize;

            float scale = 1f;
            if (!isViewer && totalPlayers >= 8) scale = 0.90f;
            else if (!isViewer && totalPlayers == 7) scale = 0.93f;
            rt.localScale = new Vector3(scale, scale, 1f);

            view.SetViewerLayoutScale(isViewer);
            if (view.EquipmentGrid != null)
            {
                view.EquipmentGrid.SetIsViewerSeat(isViewer);
            }
        }

        private void EnsureSeatPool(int count)
        {
            while (_seatViews.Count < count)
            {
                int idx = _seatViews.Count;
                var go = new GameObject($"SeatPlaque_{idx}", typeof(RectTransform), typeof(SeatPlaqueView));
                go.transform.SetParent(_rootRect, false);
                var plaque = go.GetComponent<SeatPlaqueView>();
                plaque.BuildHierarchyIfNeeded(_catalog, _serifFont, _sansFont, _monoFont);
                plaque.OnSeatClicked += seat => OnSeatClicked?.Invoke(seat);
                if (plaque.EquipmentGrid != null)
                {
                    plaque.EquipmentGrid.OnSlotHovered += (card, summary, rect) => OnEquipmentHovered?.Invoke(card, summary, rect);
                    plaque.EquipmentGrid.OnSlotHoverExited += () => OnEquipmentHoverExited?.Invoke();
                }
                _seatViews.Add(plaque);
            }
        }

        private struct DemoSeatSpec
        {
            public string HeroId;
            public string HeroNameVi;
            public string Faction;
            public string IdentityLabel;
            public int Hp;
            public int MaxHp;
            public int HandCount;
            public PlayerEquipmentsDto Equipments;
            public List<CardInstanceDto> DelayedScrolls;
        }

        private static DemoSeatSpec[] BuildDemoRoster()
        {
            return new[]
            {
                new DemoSeatSpec
                {
                    HeroId = "lam_thanh_vu",
                    HeroNameVi = "Lưu Huyền",
                    Faction = "THANH_VAN",
                    IdentityLabel = "Chủ Công",
                    Hp = 5,
                    MaxHp = 5,
                    HandCount = 5,
                    Equipments = new PlayerEquipmentsDto
                    {
                        Weapon = MakeCard("thanh_long_yen_nguyet_dao", "Đao Đánh Tiếp", "SPADE", "5"),
                        Armor = MakeCard("bat_quai_tran", "Áo Né Tự Động", "CLUB", "2"),
                    },
                },
                new DemoSeatSpec
                {
                    HeroId = "han_thiet_phong",
                    HeroNameVi = "Tào Mạnh",
                    Faction = "HUYEN_THIET",
                    IdentityLabel = "Ẩn",
                    Hp = 3,
                    MaxHp = 4,
                    HandCount = 4,
                    Equipments = new PlayerEquipmentsDto
                    {
                        MinusOneHorse = MakeCard("xich_tho", "Ngựa Đuổi Bóng", "HEART", "5"),
                    },
                },
                new DemoSeatSpec
                {
                    HeroId = "to_mong_dao",
                    HeroNameVi = "Hoàng Nguyệt",
                    Faction = "THANH_VAN",
                    IdentityLabel = "Ẩn",
                    Hp = 2,
                    MaxHp = 3,
                    HandCount = 6,
                    DelayedScrolls = new List<CardInstanceDto>
                    {
                        MakeCard("lac_bat_tu_thuc", "Bùa Khóa Lượt", "HEART", "6"),
                    },
                },
                new DemoSeatSpec
                {
                    HeroId = "trieu_thien_hanh",
                    HeroNameVi = "Quan Vân",
                    Faction = "THANH_VAN",
                    IdentityLabel = "Ẩn",
                    Hp = 3,
                    MaxHp = 4,
                    HandCount = 3,
                    Equipments = new PlayerEquipmentsDto
                    {
                        Weapon = MakeCard("thanh_cong_kiem", "Kiếm Xuyên Giáp", "SPADE", "6"),
                        Armor = MakeCard("hoan_anh_giap", "Giáp Giảm Sát Thương", "CLUB", "2"),
                    },
                },
                new DemoSeatSpec
                {
                    HeroId = "loi_chan_son",
                    HeroNameVi = "Trương Mãnh",
                    Faction = "THANH_VAN",
                    IdentityLabel = "Ẩn",
                    Hp = 2,
                    MaxHp = 4,
                    HandCount = 2,
                    DelayedScrolls = new List<CardInstanceDto>
                    {
                        MakeCard("thiem_dien", "Bùa Sấm Sét", "SPADE", "A"),
                    },
                },
                new DemoSeatSpec
                {
                    HeroId = "co_huyen_co",
                    HeroNameVi = "Tư Mã Huyền",
                    Faction = "HUYEN_THIET",
                    IdentityLabel = "Ẩn",
                    Hp = 3,
                    MaxHp = 3,
                    HandCount = 4,
                    Equipments = new PlayerEquipmentsDto
                    {
                        Weapon = MakeCard("ky_lan_cung", "Cung Bắn Ngựa", "HEART", "5"),
                    },
                },
                new DemoSeatSpec
                {
                    HeroId = "diep_vu_ngung",
                    HeroNameVi = "Điêu Nguyệt",
                    Faction = "XICH_DIEM",
                    IdentityLabel = "Ẩn",
                    Hp = 2,
                    MaxHp = 3,
                    HandCount = 5,
                },
                new DemoSeatSpec
                {
                    HeroId = "tham_mac_ngon",
                    HeroNameVi = "Lữ Phụng",
                    Faction = "U_MINH",
                    IdentityLabel = "Ẩn",
                    Hp = 4,
                    MaxHp = 4,
                    HandCount = 3,
                },
            };
        }

        private static CardInstanceDto MakeCard(string key, string nameVi, string suit, string rank)
        {
            return new CardInstanceDto
            {
                Id = $"demo_{key}_{rank}",
                CardKey = key,
                NameVi = nameVi,
                Suit = suit,
                Rank = rank,
            };
        }
    }
}
