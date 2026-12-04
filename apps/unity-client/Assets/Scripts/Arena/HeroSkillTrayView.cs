using System;
using System.Collections.Generic;
using CuuChau.Cards;
using CuuChau.Data;
using CuuChau.Modals;
using CuuChau.Net;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuChau.Arena
{
    /// <summary>
    /// Phản hồi xúc giác :active 0.968x trong 115ms (EaseOutStrong, có thể ngắt/đảo chiều mượt, 0 GC),
    /// dùng chung cho Khay Tuyệt Kỹ, Khay Chọn Bài Giữa Bàn và Chỉ Dẫn Tân Thủ.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class TactilePressFeedback : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerExitHandler
    {
        private RectTransform _rect;
        private Selectable _selectable;
        private Func<bool> _canPressPredicate;
        private bool _applyDirectly = true;
        private bool _reducedMotion;

        private bool _isPressed;
        private bool _isAnimating;
        private bool _justSettled;
        private float _currentScale = 1f;
        private float _fromScale = 1f;
        private float _toScale = 1f;
        private float _elapsed;

        public float CurrentScale => _reducedMotion ? 1f : _currentScale;
        public bool HasCompositeScale => !_reducedMotion && (_isPressed || _isAnimating || _justSettled || _currentScale < 0.9995f);

        public static TactilePressFeedback Attach(
            GameObject targetGo,
            bool applyDirectly = true,
            Selectable selectable = null,
            Func<bool> canPressPredicate = null)
        {
            if (targetGo == null) return null;
            var fb = targetGo.GetComponent<TactilePressFeedback>();
            if (fb == null)
            {
                fb = targetGo.AddComponent<TactilePressFeedback>();
            }
            fb._rect = targetGo.GetComponent<RectTransform>();
            fb._selectable = selectable != null ? selectable : targetGo.GetComponent<Selectable>();
            fb._canPressPredicate = canPressPredicate;
            fb._applyDirectly = applyDirectly;
            return fb;
        }

        public bool ConsumeJustSettled()
        {
            if (!_justSettled) return false;
            _justSettled = false;
            return true;
        }

        public void SetReducedMotion(bool reduced)
        {
            _reducedMotion = reduced;
            if (_reducedMotion)
            {
                ResetImmediate();
            }
        }

        public void ResetImmediate()
        {
            _isPressed = false;
            _isAnimating = false;
            _justSettled = false;
            _currentScale = 1f;
            _fromScale = 1f;
            _toScale = 1f;
            _elapsed = 0f;
            if (_applyDirectly && _rect != null)
            {
                _rect.localScale = Vector3.one;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_reducedMotion) return;
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            if (_selectable != null && !_selectable.interactable) return;
            if (_canPressPredicate != null && !_canPressPredicate()) return;

            _isPressed = true;
            RetargetTo(CuuChauMotionTokens.PressActiveScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPressed) return;
            _isPressed = false;
            RetargetTo(1f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isPressed) return;
            _isPressed = false;
            RetargetTo(1f);
        }

        private void OnDisable()
        {
            ResetImmediate();
        }

        private void RetargetTo(float destinationScale)
        {
            if (_reducedMotion || !Application.isPlaying)
            {
                _currentScale = 1f;
                _isAnimating = false;
                if (_applyDirectly && _rect != null)
                {
                    _rect.localScale = Vector3.one;
                }
                return;
            }

            _fromScale = _currentScale;
            _toScale = destinationScale;
            _elapsed = 0f;
            _isAnimating = !Mathf.Approximately(_fromScale, _toScale);
        }

        private void Update()
        {
            if (!_isAnimating) return;

            if (_reducedMotion)
            {
                ResetImmediate();
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _elapsed += dt;
            float u = Mathf.Clamp01(_elapsed / CuuChauMotionTokens.PressDurationSec);
            float eased = CuuChauMotionTokens.EaseOutStrong(u);
            _currentScale = Mathf.Lerp(_fromScale, _toScale, eased);

            if (_applyDirectly)
            {
                if (_rect == null) _rect = transform as RectTransform;
                if (_rect != null)
                {
                    _rect.localScale = new Vector3(_currentScale, _currentScale, 1f);
                }
            }

            if (u >= 1f)
            {
                _currentScale = _toScale;
                _isAnimating = false;
                _justSettled = true;
                if (_applyDirectly && _rect != null)
                {
                    _rect.localScale = new Vector3(_currentScale, _currentScale, 1f);
                }
            }
        }
    }

    /// <summary>
    /// Khay Tuyệt Kỹ Hiệp Khách nổi trực tiếp phía trên ghế bản thân (ViewerSeat - Seat #0).
    /// Phân tách trực quan [Chủ Động] / [Hóa Bài] / [Vũ Khí] (bấm được trong Pha Xuất Chiêu)
    /// với [Bị Động] / [Phản Ứng] / [Minh Chủ], tích hợp nháy sáng khi nổ chiêu và cuộn lụa giải nghĩa.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class HeroSkillTrayView : MonoBehaviour
    {
        private enum SkillChipKind
        {
            Active,
            Conversion,
            WeaponConversion,
            Passive,
            Trigger,
            LordActiveOrPassive,
            LordPassive,
        }

        private enum OncePerTurnFlagKind
        {
            None,
            ZhiHeng,
            QingNang,
            JieYin,
            FanJian,
            LiJian,
        }

        private readonly struct HeroSkillChipDef
        {
            public readonly string OptionId;
            public readonly string SkillNameVi;
            public readonly string ShortNameVi;
            public readonly SkillChipKind Kind;
            public readonly OncePerTurnFlagKind OnceFlag;
            public readonly string EffectSummaryVi;
            public readonly string[] PulseKeywords;

            public HeroSkillChipDef(
                string optionId,
                string skillNameVi,
                string shortNameVi,
                SkillChipKind kind,
                string effectSummaryVi,
                string[] pulseKeywords,
                OncePerTurnFlagKind onceFlag = OncePerTurnFlagKind.None)
            {
                OptionId = optionId;
                SkillNameVi = skillNameVi;
                ShortNameVi = string.IsNullOrEmpty(shortNameVi) ? skillNameVi : shortNameVi;
                Kind = kind;
                OnceFlag = onceFlag;
                EffectSummaryVi = effectSummaryVi ?? string.Empty;
                PulseKeywords = pulseKeywords ?? Array.Empty<string>();
            }

            public bool IsLordSkill =>
                Kind is SkillChipKind.LordActiveOrPassive or SkillChipKind.LordPassive;
        }

        private sealed class ChipHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Action OnEntered;
            public Action OnExited;

            public void OnPointerEnter(PointerEventData eventData) => OnEntered?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnExited?.Invoke();
        }

        private sealed class SkillChipSlot
        {
            public GameObject RootObj;
            public RectTransform Rect;
            public Image BgImage;
            public Button Button;
            public TactilePressFeedback PressFeedback;
            public GameObject ActiveBorderRoot;
            public Image ActiveBorderImage;
            public readonly List<Image> ActiveFallbackEdges = new(4);
            public GameObject PulseBorderRoot;
            public Image PulseBorderImage;
            public readonly List<Image> PulseFallbackEdges = new(4);
            public TextMeshProUGUI LabelText;
            public TextMeshProUGUI HintBadgeText;
            public RectTransform LabelRect;

            public HeroSkillChipDef BoundDef;
            public string BoundHeroNameVi = string.Empty;
            public string BoundTooltipStatusVi = string.Empty;
            public bool Visible;
            public float PulseRemaining;
        }

        private static readonly Vector2 TrayAnchor = new(0.125f, 0.258f);
        private static readonly Vector2 TrayPivot = new(0.5f, 0.5f);
        private static readonly Vector2 TraySize = new(392f, 74f);
        private static readonly Vector2 TooltipAnchorOffset = new(210f, 90f);

        private const int MaxChipSlots = 3;
        private const float PulseDurationSec = 0.36f;
        private const float SingleRowChipHeight = 38f;
        private const float TwoRowChipHeight = 34f;

        private static readonly Color UsableTextColor = new Color32(0xFA, 0xF0, 0xDC, 0xFF);      // #FAF0DC
        private static readonly Color CooldownTextColor = new Color32(0xB8, 0xA8, 0x8A, 0xFF);    // #B8A88A
        private static readonly Color PassiveBodyColor = new Color32(0xE8, 0xDF, 0xCE, 0xFF);     // #E8DFCE
        private static readonly Color LockedLordColor = new Color32(0x8A, 0x7E, 0x6E, 0xFF);      // #8A7E6E
        private static readonly Color HintBadgeColor = new Color32(0x9E, 0x8E, 0x76, 0xE8);       // #9E8E76
        private static readonly Color FallbackEbonyUsableBg = new(0.15f, 0.11f, 0.08f, 0.96f);
        private static readonly Color FallbackPlaqueBg = new(0.09f, 0.07f, 0.06f, 0.93f);
        private static readonly Color ActiveSelectionBorderColor = new Color32(0xF4, 0xD5, 0x8D, 0xFA);
        private static readonly Color PulseGoldColor = new Color32(0xF5, 0xDF, 0x9E, 0xFF);
        private static readonly Color PulseJadeColor = new Color32(0x5E, 0xEA, 0xD4, 0xFF);

        private const string TagActiveHex = "#E8C476";
        private const string TagCooldownHex = "#968770";
        private const string TagPassiveJadeHex = "#5EEAD4";
        private const string TagTriggerBronzeHex = "#DFB664";
        private const string TagLockedLordHex = "#8A7E6E";

        private static readonly Dictionary<string, HeroSkillChipDef[]> HeroSkillsByLegacyId = BuildHeroSkillMap();
        private static readonly HeroSkillChipDef XaAnhMauChipDef = new(
            "truong_bat_xa_mau",
            "Thương Gộp Bài",
            "Gộp Bài",
            SkillChipKind.WeaponConversion,
            "Vũ khí tầm 3: Hợp 2 lá bất kỳ trên tay thành 1 Đánh Chém để công kích mục tiêu trong tầm.",
            new[] { "Thương Gộp Bài", "Xà Ảnh Mâu", "Trượng Bát Xà Mâu", "truong_bat_xa_mau" });

        private readonly List<SkillChipSlot> _slots = new(MaxChipSlots);
        private readonly List<HeroSkillChipDef> _workingDefs = new(MaxChipSlots);

        private RectTransform _rootRect;
        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private SilkScrollTooltipView _cachedTooltip;

        private bool _built;
        private bool _reducedMotion;
        private int _activeChipCount;
        private int _hoveredSlotIndex = -1;
        private bool _showingTrayTooltip;

        public event Action<string> OnSkillChipClicked;

        public RectTransform RectTransform
        {
            get
            {
                if (_rootRect == null)
                {
                    _rootRect = GetComponent<RectTransform>();
                }
                return _rootRect;
            }
        }

        public int ActiveChipCount => _activeChipCount;

        private void Awake()
        {
            _rootRect = GetComponent<RectTransform>();
            ApplyTrayRectLayout();
        }

        public void InitializeTray(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            if (catalog != null) _catalog = catalog;
            if (serifFont != null) _serifFont = serifFont;
            if (sansFont != null) _sansFont = sansFont;
            if (monoFont != null) _monoFont = monoFont;

            EnsureHierarchy();
            RefreshSlotFontsAndSprites();
        }

        public void SetReducedMotion(bool reduced)
        {
            _reducedMotion = reduced;
            for (int i = 0; i < _slots.Count; i++)
            {
                SkillChipSlot slot = _slots[i];
                slot.PressFeedback?.SetReducedMotion(reduced);
                if (_reducedMotion)
                {
                    slot.PulseRemaining = 0f;
                    if (slot.Rect != null) slot.Rect.localScale = Vector3.one;
                    if (slot.PulseBorderRoot != null) slot.PulseBorderRoot.SetActive(false);
                }
            }
        }

        public void BindState(
            PlayerViewStateDto state,
            IReadOnlyList<string> availablePlaySkillIds,
            string activeSkillId)
        {
            if (state == null || state.MySeat == null || string.IsNullOrWhiteSpace(state.MySeat.HeroId))
            {
                _activeChipCount = 0;
                HideTrayTooltipIfShown();
                if (gameObject.activeSelf)
                {
                    gameObject.SetActive(false);
                }
                return;
            }

            EnsureHierarchy();
            ApplyTrayRectLayout();

            PublicPlayerViewDto me = state.MySeat;
            HeroLoreInfo heroLore = CuuChauLoreLookup.GetHeroInfo(me.HeroId);
            string legacyKey = !string.IsNullOrEmpty(heroLore.LegacyId)
                ? heroLore.LegacyId
                : me.HeroId.Trim();

            _workingDefs.Clear();
            if (HeroSkillsByLegacyId.TryGetValue(legacyKey, out HeroSkillChipDef[] mappedDefs) && mappedDefs != null)
            {
                for (int i = 0; i < mappedDefs.Length && _workingDefs.Count < MaxChipSlots; i++)
                {
                    _workingDefs.Add(mappedDefs[i]);
                }
            }
            else if (!string.IsNullOrWhiteSpace(heroLore.SkillNameVi) && heroLore.SkillNameVi != "Chưa rõ")
            {
                _workingDefs.Add(new HeroSkillChipDef(
                    null,
                    heroLore.SkillNameVi,
                    heroLore.SkillNameVi,
                    SkillChipKind.Passive,
                    heroLore.SkillDescVi,
                    new[] { heroLore.SkillNameVi }));
            }

            bool hasXaAnhMau = string.Equals(
                me.Equipments?.Weapon?.CardKey,
                "truong_bat_xa_mau",
                StringComparison.OrdinalIgnoreCase);
            if (hasXaAnhMau && _workingDefs.Count < MaxChipSlots)
            {
                _workingDefs.Add(XaAnhMauChipDef);
            }

            if (_workingDefs.Count == 0)
            {
                _activeChipCount = 0;
                HideTrayTooltipIfShown();
                if (gameObject.activeSelf)
                {
                    gameObject.SetActive(false);
                }
                return;
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            _activeChipCount = _workingDefs.Count;
            LayoutActiveChips(_activeChipCount);

            IReadOnlyList<string> resolvedAvailable = availablePlaySkillIds ?? state.AvailableActions?.ActivatableSkillIds;
            bool isMyPlayWindow = me.Alive
                && state.CurrentTurnSeat == state.ViewerSeatIndex
                && string.Equals(state.TurnPhase, "PLAY", StringComparison.Ordinal)
                && state.ActiveInterrupt == null;
            bool isViewerLord = string.Equals(me.Identity, "LORD", StringComparison.OrdinalIgnoreCase);

            for (int i = 0; i < _slots.Count; i++)
            {
                SkillChipSlot slot = _slots[i];
                if (i >= _activeChipCount)
                {
                    slot.Visible = false;
                    slot.PulseRemaining = 0f;
                    if (slot.RootObj.activeSelf) slot.RootObj.SetActive(false);
                    continue;
                }

                slot.Visible = true;
                if (!slot.RootObj.activeSelf) slot.RootObj.SetActive(true);

                HeroSkillChipDef def = _workingDefs[i];
                slot.BoundDef = def;
                slot.BoundHeroNameVi = !string.IsNullOrEmpty(heroLore.NameVi) ? heroLore.NameVi : me.DisplayName;

                bool compactHalfWidth = _activeChipCount == 3 && i > 0;
                BindSingleChipSlot(
                    slot,
                    def,
                    state,
                    me,
                    resolvedAvailable,
                    activeSkillId,
                    isMyPlayWindow,
                    isViewerLord,
                    compactHalfWidth);
            }

            if (_hoveredSlotIndex >= 0 && _hoveredSlotIndex < _activeChipCount)
            {
                ShowChipTooltip(_slots[_hoveredSlotIndex]);
            }
            else if (_hoveredSlotIndex >= _activeChipCount)
            {
                _hoveredSlotIndex = -1;
                HideTrayTooltipIfShown();
            }
        }

        public void TriggerSkillPulse(string logLineOrSkillHint)
        {
            if (_reducedMotion || string.IsNullOrWhiteSpace(logLineOrSkillHint) || !gameObject.activeInHierarchy)
            {
                return;
            }

            for (int i = 0; i < _activeChipCount && i < _slots.Count; i++)
            {
                SkillChipSlot slot = _slots[i];
                if (!slot.Visible) continue;
                if (DoesHintMatchSkill(slot.BoundDef, logLineOrSkillHint))
                {
                    slot.PulseRemaining = PulseDurationSec;
                    if (slot.PulseBorderRoot != null && !slot.PulseBorderRoot.activeSelf)
                    {
                        slot.PulseBorderRoot.SetActive(true);
                    }
                }
            }
        }

        public static bool TryMatchSeatSkillInLog(PublicPlayerViewDto seatPlayer, string logLine, out string matchedSkillNameVi)
        {
            matchedSkillNameVi = null;
            if (seatPlayer == null || string.IsNullOrEmpty(seatPlayer.HeroId) || string.IsNullOrWhiteSpace(logLine))
            {
                return false;
            }

            HeroLoreInfo heroLore = CuuChauLoreLookup.GetHeroInfo(seatPlayer.HeroId);
            bool mentionsSeatOwner =
                (!string.IsNullOrEmpty(seatPlayer.DisplayName) &&
                 logLine.IndexOf(seatPlayer.DisplayName, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (!string.IsNullOrEmpty(heroLore.NameVi) &&
                 logLine.IndexOf(heroLore.NameVi, StringComparison.OrdinalIgnoreCase) >= 0);
            if (!mentionsSeatOwner)
            {
                return false;
            }

            string legacyKey = !string.IsNullOrEmpty(heroLore.LegacyId)
                ? heroLore.LegacyId
                : seatPlayer.HeroId.Trim();

            if (HeroSkillsByLegacyId.TryGetValue(legacyKey, out HeroSkillChipDef[] defs) && defs != null)
            {
                for (int i = 0; i < defs.Length; i++)
                {
                    if (DoesHintMatchSkill(defs[i], logLine))
                    {
                        matchedSkillNameVi = !string.IsNullOrEmpty(defs[i].ShortNameVi)
                            ? defs[i].ShortNameVi
                            : defs[i].SkillNameVi;
                        return !string.IsNullOrEmpty(matchedSkillNameVi);
                    }
                }
            }

            if (string.Equals(seatPlayer.Equipments?.Weapon?.CardKey, "truong_bat_xa_mau", StringComparison.OrdinalIgnoreCase) &&
                DoesHintMatchSkill(XaAnhMauChipDef, logLine))
            {
                matchedSkillNameVi = XaAnhMauChipDef.ShortNameVi;
                return true;
            }

            return false;
        }

        public void PopulateDemoPreview()
        {
            var demoSeat = new PublicPlayerViewDto
            {
                SeatIndex = 0,
                UserId = "demo_viewer",
                DisplayName = "Lưu Huyền",
                Identity = "LORD",
                IsIdentityRevealed = true,
                HeroId = "lam_thanh_vu",
                Hp = 5,
                MaxHp = 5,
                Alive = true,
                HandCount = 4,
                HandCards = new List<CardInstanceDto>
                {
                    new() { Id = "demo_1", CardKey = "sat", NameVi = "Đánh Chém", Suit = "SPADE", Rank = "7", Category = "BASIC" },
                    new() { Id = "demo_2", CardKey = "thiem", NameVi = "Né Đòn", Suit = "HEART", Rank = "K", Category = "BASIC" },
                },
                Equipments = new PlayerEquipmentsDto(),
            };

            var demoState = new PlayerViewStateDto
            {
                MatchId = "demo_skill_tray",
                ViewerSeatIndex = 0,
                RoundNumber = 1,
                CurrentTurnSeat = 0,
                TurnPhase = "PLAY",
                PeacefulFirstRound = true,
                Players = new List<PublicPlayerViewDto> { demoSeat },
                TurnFlags = new TurnFlagsDto(),
            };

            BindState(demoState, new[] { "ren_de" }, activeSkillId: null);
        }

        private void Update()
        {
            if (!_built || _reducedMotion) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _activeChipCount && i < _slots.Count; i++)
            {
                SkillChipSlot slot = _slots[i];
                if (!slot.Visible) continue;

                bool hasPulse = slot.PulseRemaining > 0f;
                bool hasPress = slot.PressFeedback != null && slot.PressFeedback.HasCompositeScale;
                if (!hasPulse && !hasPress) continue;

                float pulseScale = 1f;
                if (hasPulse)
                {
                    slot.PulseRemaining = Mathf.Max(0f, slot.PulseRemaining - dt);
                    float elapsed = PulseDurationSec - slot.PulseRemaining;

                    // 3-beat Disney skill activation accent:
                    // 0..50ms anticipation (0.965), 50..160ms pop (1.085 via EaseOutStrong), 160..360ms damped settle to 1.0
                    if (elapsed <= 0.050f)
                    {
                        float p = elapsed / 0.050f;
                        pulseScale = Mathf.Lerp(1.0f, 0.965f, CuuChauMotionTokens.EaseInAnticipation(p));
                    }
                    else if (elapsed <= 0.160f)
                    {
                        float p = (elapsed - 0.050f) / 0.110f;
                        pulseScale = Mathf.Lerp(0.965f, 1.085f, CuuChauMotionTokens.EaseOutStrong(p));
                    }
                    else
                    {
                        float settleElapsed = elapsed - 0.160f;
                        float tailFade = 1f - Mathf.SmoothStep(0.72f, 1f, settleElapsed / 0.200f);
                        float osc = CuuChauMotionTokens.EvaluateDampedOscillation(settleElapsed, 28f, 0.56f) * tailFade;
                        pulseScale = 1.0f + 0.085f * osc;
                    }

                    if (slot.PulseBorderRoot != null)
                    {
                        float flashEnv = elapsed <= 0.090f
                            ? CuuChauMotionTokens.EaseOutStrong(elapsed / 0.090f)
                            : 1f - CuuChauMotionTokens.EaseOutStrong((elapsed - 0.090f) / (PulseDurationSec - 0.090f));
                        Color pulseCol = Color.Lerp(PulseJadeColor, PulseGoldColor, 0.62f);
                        pulseCol.a = 0.96f * Mathf.Clamp01(flashEnv);
                        ApplyHollowBorderColor(slot.PulseBorderImage, slot.PulseFallbackEdges, pulseCol);

                        if (slot.PulseRemaining <= 0f)
                        {
                            slot.PulseBorderRoot.SetActive(false);
                            pulseScale = 1f;
                        }
                    }
                }

                float pressScale = 1f;
                if (slot.PressFeedback != null)
                {
                    pressScale = slot.PressFeedback.CurrentScale;
                    slot.PressFeedback.ConsumeJustSettled();
                }

                if (slot.Rect != null)
                {
                    float finalScale = pulseScale * pressScale;
                    slot.Rect.localScale = new Vector3(finalScale, finalScale, 1f);
                }
            }
        }

        private void OnDisable()
        {
            _hoveredSlotIndex = -1;
            HideTrayTooltipIfShown();

            for (int i = 0; i < _slots.Count; i++)
            {
                SkillChipSlot slot = _slots[i];
                slot.PulseRemaining = 0f;
                slot.PressFeedback?.ResetImmediate();
                if (slot.Rect != null) slot.Rect.localScale = Vector3.one;
                if (slot.PulseBorderRoot != null) slot.PulseBorderRoot.SetActive(false);
            }
        }

        private void BindSingleChipSlot(
            SkillChipSlot slot,
            HeroSkillChipDef def,
            PlayerViewStateDto state,
            PublicPlayerViewDto me,
            IReadOnlyList<string> availablePlaySkillIds,
            string activeSkillId,
            bool isMyPlayWindow,
            bool isViewerLord,
            bool compactHalfWidth)
        {
            bool hasOptionId = !string.IsNullOrEmpty(def.OptionId);
            bool usableNow = hasOptionId
                && isMyPlayWindow
                && (!def.IsLordSkill || isViewerLord)
                && ContainsSkillOption(availablePlaySkillIds, def.OptionId);
            bool isSelected = usableNow
                && !string.IsNullOrEmpty(activeSkillId)
                && string.Equals(activeSkillId, def.OptionId, StringComparison.Ordinal);

            if (slot.ActiveBorderRoot != null)
            {
                slot.ActiveBorderRoot.SetActive(isSelected);
                if (isSelected)
                {
                    ApplyHollowBorderColor(slot.ActiveBorderImage, slot.ActiveFallbackEdges, ActiveSelectionBorderColor);
                }
            }

            if (slot.HintBadgeText != null)
            {
                slot.HintBadgeText.gameObject.SetActive(!compactHalfWidth);
            }
            if (slot.LabelRect != null)
            {
                slot.LabelRect.offsetMin = new Vector2(12f, 2f);
                slot.LabelRect.offsetMax = new Vector2(compactHalfWidth ? -10f : -34f, -2f);
            }

            // 1. Kỹ năng Minh Chủ bị khóa khi người xem không giữ vai Chủ Công
            if (def.IsLordSkill && !isViewerLord)
            {
                ApplyPlaqueChipBackground(slot.BgImage);
                slot.Button.interactable = false;
                slot.LabelText.color = LockedLordColor;
                slot.LabelText.text = compactHalfWidth
                    ? $"<color={TagLockedLordHex}>[Khóa]</color> {def.ShortNameVi}"
                    : $"<color={TagLockedLordHex}>[Minh Chủ · Khóa]</color> {def.SkillNameVi}";
                slot.BoundTooltipStatusVi = "Đang khóa: Kỹ năng Minh Chủ chỉ mở khi bạn giữ vai Chủ Công.";
                return;
            }

            // 2. Kỹ năng Chủ Động / Hóa Bài / Vũ Khí / Minh Chủ chủ động đang bấm được ngay lúc này
            if (usableNow)
            {
                ApplyUsableEbonyBackground(slot.BgImage);
                slot.Button.interactable = true;
                slot.LabelText.color = UsableTextColor;

                string tagLabel = ResolvePrimaryTagVi(def.Kind);
                if (isSelected)
                {
                    slot.LabelText.text = compactHalfWidth
                        ? $"<color={TagActiveHex}>[Đang Chọn]</color> · {def.ShortNameVi}"
                        : $"<color={TagActiveHex}>[Đang Chọn]</color> · {def.SkillNameVi} (Bấm hủy)";
                    slot.BoundTooltipStatusVi = "Đang chọn chiêu này: Hãy chọn bài hoặc mục tiêu trên bàn, hoặc bấm lại thẻ này để hủy.";
                }
                else
                {
                    string displaySkill = compactHalfWidth ? def.ShortNameVi : def.SkillNameVi;
                    slot.LabelText.text = $"<color={TagActiveHex}>{tagLabel}</color> {displaySkill}";
                    slot.BoundTooltipStatusVi = "Sẵn sàng phát động ngay trong Pha Xuất Chiêu - bấm vào thẻ để sử dụng.";
                }
                return;
            }

            // 3. Kỹ năng Minh Chủ đang mở ở dạng bị động / hộ thể (ví dụ Vân Lệnh vòng 1, Huyền Giáp Vệ, Xích Đan Cứu)
            if (def.IsLordSkill)
            {
                ApplyPlaqueChipBackground(slot.BgImage);
                slot.Button.interactable = false;
                slot.LabelText.color = PassiveBodyColor;
                string displaySkill = compactHalfWidth ? def.ShortNameVi : def.SkillNameVi;
                slot.LabelText.text = $"<color={TagTriggerBronzeHex}>[Minh Chủ]</color> {displaySkill}";
                slot.BoundTooltipStatusVi = def.Kind == SkillChipKind.LordActiveOrPassive
                    ? ResolveLordStandbyReasonVi(state, me)
                    : "Đang hộ thể (Chủ Công): Tự động kích hoạt khi đồng môn cùng thế lực tương trợ.";
                return;
            }

            // 4. Kỹ năng Bị Động / Phản Ứng tự kích hoạt
            if (def.Kind is SkillChipKind.Passive or SkillChipKind.Trigger)
            {
                ApplyPlaqueChipBackground(slot.BgImage);
                slot.Button.interactable = false;
                slot.LabelText.color = PassiveBodyColor;

                bool isPassive = def.Kind == SkillChipKind.Passive;
                string tagHex = isPassive ? TagPassiveJadeHex : TagTriggerBronzeHex;
                string tagText = isPassive ? "[Bị Động]" : "[Phản Ứng]";
                string namePart = compactHalfWidth ? def.ShortNameVi : $"{def.SkillNameVi} · Tự mở";
                slot.LabelText.text = $"<color={tagHex}>{tagText}</color> {namePart}";
                slot.BoundTooltipStatusVi = isPassive
                    ? "Luôn có hiệu lực tự động trong suốt ván đấu - không cần bấm kích hoạt."
                    : "Tự động hỏi hoặc phát động ngay khi gặp đúng tình huống trên bàn.";
                return;
            }

            // 5. Kỹ năng Chủ Động / Hóa Bài / Vũ Khí đang hồi chiêu (Đã dùng) hoặc ngoài lượt / thiếu điều kiện
            ApplyPlaqueChipBackground(slot.BgImage);
            slot.Button.interactable = false;
            slot.LabelText.color = CooldownTextColor;

            ResolveInactiveReasonVi(def, state, me, out string shortSuffix, out string detailedReason);
            slot.BoundTooltipStatusVi = detailedReason;

            if (compactHalfWidth)
            {
                slot.LabelText.text = $"{def.ShortNameVi} · {shortSuffix}";
            }
            else
            {
                string mutedTag = ResolvePrimaryTagVi(def.Kind);
                slot.LabelText.text = $"<color={TagCooldownHex}>{mutedTag}</color> {def.ShortNameVi} · {shortSuffix}";
            }
        }

        private static string ResolvePrimaryTagVi(SkillChipKind kind)
        {
            return kind switch
            {
                SkillChipKind.Active => "[Chủ Động]",
                SkillChipKind.Conversion => "[Hóa Bài]",
                SkillChipKind.WeaponConversion => "[Vũ Khí]",
                SkillChipKind.LordActiveOrPassive or SkillChipKind.LordPassive => "[Minh Chủ]",
                SkillChipKind.Trigger => "[Phản Ứng]",
                _ => "[Bị Động]",
            };
        }

        private static string ResolveLordStandbyReasonVi(PlayerViewStateDto state, PublicPlayerViewDto me)
        {
            if (!me.Alive)
            {
                return "Hiệp khách của bạn đã ngã xuống.";
            }
            if (state.PeacefulFirstRound && state.RoundNumber == 1)
            {
                return "Đang hộ thể (Chủ Công): Vòng 1 Hòa Bình tạm khóa hiệu lệnh Đánh Chém; hiệu ứng +1 rút khi máu <= 2 vẫn luôn bật.";
            }
            if (state.TurnFlags?.JiJiangDeclinedThisTurn == true)
            {
                return "Đồng môn Thanh Vân đã từ chối hiệu lệnh trong lượt này; tự cộng +1 rút khi máu <= 2 vẫn hiệu lực.";
            }
            return "Đang hộ thể (Chủ Công): Tự mở khi cần xuất Đánh Chém có đồng môn Thanh Vân, và tự +1 rút khi máu <= 2.";
        }

        private static void ResolveInactiveReasonVi(
            HeroSkillChipDef def,
            PlayerViewStateDto state,
            PublicPlayerViewDto me,
            out string shortSuffix,
            out string detailedReason)
        {
            if (!me.Alive)
            {
                shortSuffix = "Đã ngã";
                detailedReason = "Hiệp khách của bạn đã ngã xuống.";
                return;
            }

            if (IsOncePerTurnUsed(def.OnceFlag, state.TurnFlags))
            {
                shortSuffix = "Đã dùng";
                detailedReason = "Đã dùng hết 1/1 lần trong lượt này - sẽ hồi lại vào lượt kế tiếp của bạn.";
                return;
            }

            if (state.ActiveInterrupt != null)
            {
                if (def.Kind == SkillChipKind.Conversion &&
                    (def.OptionId == "conv_wu_sheng" || def.OptionId == "conv_long_dan"))
                {
                    shortSuffix = "Đánh từ tay";
                    detailedReason = "Đang trong nhịp phản ứng: Bạn có thể chọn trực tiếp lá bài hợp lệ trên tay để hóa chiêu đáp trả.";
                }
                else
                {
                    shortSuffix = "Chờ phản ứng";
                    detailedReason = "Bàn đấu đang chờ phản ứng - chỉ phát động chiêu chủ động khi trở về Pha Xuất Chiêu.";
                }
                return;
            }

            if (state.CurrentTurnSeat != state.ViewerSeatIndex)
            {
                shortSuffix = "Lượt mình";
                detailedReason = def.OptionId is "conv_wu_sheng" or "conv_long_dan"
                    ? "Chưa tới lượt bạn: Ngoài lượt, kỹ năng tự cho phép chọn bài trên tay khi cần đáp trả."
                    : "Chưa tới lượt bạn - chiêu thức này chỉ bấm phát động trong Pha Xuất Chiêu của bạn.";
                return;
            }

            if (!string.Equals(state.TurnPhase, "PLAY", StringComparison.Ordinal))
            {
                shortSuffix = "Pha đánh";
                detailedReason = "Chỉ phát động được khi bước vào Pha Xuất Chiêu.";
                return;
            }

            int handCount = state.MyHand != null ? state.MyHand.Count : me.HandCount;
            switch (def.OptionId)
            {
                case "ren_de":
                case "zhi_heng":
                case "fan_jian":
                case "qing_nang":
                    shortSuffix = handCount <= 0 ? "Cần bài tay" : "Chưa đủ ĐK";
                    detailedReason = handCount <= 0
                        ? "Bạn chưa có lá bài nào trên tay để sử dụng kỹ năng này."
                        : "Chưa có mục tiêu hợp lệ trên bàn lúc này (ví dụ chưa có ai mất máu cho Thanh Tâm Đan).";
                    break;

                case "jie_yin":
                    shortSuffix = handCount < 2 ? "Cần 2 lá" : "Cần Nam thương";
                    detailedReason = handCount < 2
                        ? "Cần ít nhất 2 lá bài trên tay để bỏ khi phát động Hợp Hoan Khí."
                        : "Chưa có hiệp khách nam nào khác trên bàn đang mất máu.";
                    break;

                case "li_jian":
                    shortSuffix = handCount <= 0 ? "Cần 1 lá" : "Cần 2 Nam";
                    detailedReason = "Cần ít nhất 1 lá bài/trang bị để bỏ và tối thiểu 2 hiệp khách nam còn sống trên bàn.";
                    break;

                case "truong_bat_xa_mau":
                    if (state.PeacefulFirstRound && state.RoundNumber == 1)
                    {
                        shortSuffix = "Vòng 1 HB";
                        detailedReason = "Vòng 1 Hòa Bình: Không được xuất Đánh Chém ở vòng đầu tiên.";
                    }
                    else if (handCount < 2)
                    {
                        shortSuffix = "Cần 2 lá";
                        detailedReason = "Thương Gộp Bài cần hợp 2 lá trên tay để đánh như 1 Đánh Chém.";
                    }
                    else
                    {
                        shortSuffix = "Hết Chém";
                        detailedReason = "Đã dùng hết lượt Đánh Chém trong lượt này hoặc không có mục tiêu trong tầm đánh 3.";
                    }
                    break;

                case "conv_wu_sheng":
                    shortSuffix = state.PeacefulFirstRound && state.RoundNumber == 1 ? "Vòng 1 HB" : "Cần lá Đỏ";
                    detailedReason = state.PeacefulFirstRound && state.RoundNumber == 1
                        ? "Vòng 1 Hòa Bình: Tạm khóa Đánh Chém ở vòng đầu tiên."
                        : "Cần có lá chất Đỏ trên tay, còn lượt Đánh Chém và có mục tiêu trong tầm.";
                    break;

                case "conv_long_dan":
                    shortSuffix = state.PeacefulFirstRound && state.RoundNumber == 1 ? "Vòng 1 HB" : "Cần Né Đòn";
                    detailedReason = state.PeacefulFirstRound && state.RoundNumber == 1
                        ? "Vòng 1 Hòa Bình: Tạm khóa Đánh Chém ở vòng đầu tiên."
                        : "Trong lượt cần lá Né Đòn để hóa Đánh Chém (ngoài lượt tự dùng Đánh Chém làm Né Đòn).";
                    break;

                case "conv_qi_xi":
                    shortSuffix = "Cần lá Đen";
                    detailedReason = "Cần có lá chất Đen trên tay và ít nhất 1 đối thủ còn bài hoặc trang bị.";
                    break;

                case "conv_guo_se":
                    shortSuffix = "Cần lá Rô";
                    detailedReason = "Cần có lá chất Rô trên tay và mục tiêu hợp lệ chưa miễn nhiễm Bùa Khóa Lượt.";
                    break;

                default:
                    shortSuffix = "Chờ ĐK";
                    detailedReason = "Chưa thỏa điều kiện kích hoạt ở thời điểm hiện tại.";
                    break;
            }
        }

        private static bool IsOncePerTurnUsed(OncePerTurnFlagKind flagKind, TurnFlagsDto flags)
        {
            if (flags == null) return false;
            return flagKind switch
            {
                OncePerTurnFlagKind.ZhiHeng => flags.ZhiHengUsedThisTurn == true,
                OncePerTurnFlagKind.QingNang => flags.QingNangUsedThisTurn == true,
                OncePerTurnFlagKind.JieYin => flags.JieYinUsedThisTurn == true,
                OncePerTurnFlagKind.FanJian => flags.FanJianUsedThisTurn == true,
                OncePerTurnFlagKind.LiJian => flags.LiJianUsedThisTurn == true,
                _ => false,
            };
        }

        private static bool ContainsSkillOption(IReadOnlyList<string> list, string optionId)
        {
            if (list == null || string.IsNullOrEmpty(optionId)) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], optionId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool DoesHintMatchSkill(HeroSkillChipDef def, string hint)
        {
            if (string.IsNullOrWhiteSpace(hint)) return false;

            if (!string.IsNullOrEmpty(def.OptionId) &&
                hint.IndexOf(def.OptionId, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            if (!string.IsNullOrEmpty(def.SkillNameVi) &&
                hint.IndexOf(def.SkillNameVi, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            if (!string.IsNullOrEmpty(def.ShortNameVi) &&
                hint.IndexOf(def.ShortNameVi, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (def.PulseKeywords != null)
            {
                for (int i = 0; i < def.PulseKeywords.Length; i++)
                {
                    string kw = def.PulseKeywords[i];
                    if (!string.IsNullOrEmpty(kw) && hint.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void HandleSlotClicked(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _activeChipCount || slotIndex >= _slots.Count) return;
            SkillChipSlot slot = _slots[slotIndex];
            if (!slot.Visible || string.IsNullOrEmpty(slot.BoundDef.OptionId)) return;
            if (slot.Button != null && !slot.Button.interactable) return;

            OnSkillChipClicked?.Invoke(slot.BoundDef.OptionId);
        }

        private void HandleSlotHoverEnter(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _activeChipCount || slotIndex >= _slots.Count) return;
            _hoveredSlotIndex = slotIndex;
            ShowChipTooltip(_slots[slotIndex]);
        }

        private void HandleSlotHoverExit(int slotIndex)
        {
            if (_hoveredSlotIndex == slotIndex)
            {
                _hoveredSlotIndex = -1;
                HideTrayTooltipIfShown();
            }
        }

        private void ShowChipTooltip(SkillChipSlot slot)
        {
            if (slot == null || !slot.Visible) return;

            SilkScrollTooltipView tooltip = EnsureTooltipRef();
            if (tooltip == null) return;

            RectTransform clampContainer = tooltip.transform.parent as RectTransform;
            if (clampContainer == null) return;

            HeroSkillChipDef def = slot.BoundDef;
            string kindSubLabel = def.Kind switch
            {
                SkillChipKind.Active => "Tuyệt Kỹ Chủ Động · Pha Xuất Chiêu",
                SkillChipKind.Conversion => "Tuyệt Kỹ Hóa Bài Linh Hoạt",
                SkillChipKind.WeaponConversion => "Tuyệt Kỹ Binh Khí Đang Trang Bị",
                SkillChipKind.LordActiveOrPassive or SkillChipKind.LordPassive => "Tuyệt Kỹ Minh Chủ (Chủ Công)",
                SkillChipKind.Trigger => "Tuyệt Kỹ Phản Ứng Tự Mở",
                _ => "Tuyệt Kỹ Bị Động Thường Trực",
            };

            string title = !string.IsNullOrEmpty(slot.BoundHeroNameVi)
                ? $"{def.SkillNameVi} · {slot.BoundHeroNameVi}"
                : def.SkillNameVi;

            string highlightedEffect = CuuChauLoreLookup.HighlightCardLinksRichText(def.EffectSummaryVi, clickableLinkTags: false);
            string glossary = CuuChauLoreLookup.BuildKeywordGlossaryVi(def.EffectSummaryVi);
            string body = string.IsNullOrEmpty(glossary)
                ? $"• Hiệu ứng: {highlightedEffect}\n• Trạng thái: {slot.BoundTooltipStatusVi}"
                : $"• Hiệu ứng: {highlightedEffect}\n• Trạng thái: {slot.BoundTooltipStatusVi}\n{glossary}";

            Vector3 worldAnchor = slot.Rect != null ? slot.Rect.position : transform.position;
            Vector2 localPos = (Vector2)clampContainer.InverseTransformPoint(worldAnchor) + TooltipAnchorOffset;

            tooltip.ShowTooltip(title, kindSubLabel, body, localPos, clampContainer);
            _showingTrayTooltip = true;
        }

        private SilkScrollTooltipView EnsureTooltipRef()
        {
            if (_cachedTooltip == null)
            {
                _cachedTooltip = FindAnyObjectByType<SilkScrollTooltipView>(FindObjectsInactive.Include);
            }
            return _cachedTooltip;
        }

        private void HideTrayTooltipIfShown()
        {
            if (!_showingTrayTooltip) return;
            _showingTrayTooltip = false;
            if (_cachedTooltip != null)
            {
                _cachedTooltip.Hide();
            }
        }

        private void ApplyTrayRectLayout()
        {
            RectTransform rt = RectTransform;
            if (rt == null) return;
            rt.anchorMin = TrayAnchor;
            rt.anchorMax = TrayAnchor;
            rt.pivot = TrayPivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = TraySize;
            rt.localScale = Vector3.one;
        }

        private void LayoutActiveChips(int count)
        {
            if (_slots.Count < MaxChipSlots) return;

            if (count <= 1)
            {
                ConfigureSlotRect(_slots[0].Rect, new Vector2(0f, -18f), new Vector2(TraySize.x, SingleRowChipHeight));
                return;
            }

            if (count == 2)
            {
                ConfigureSlotRect(_slots[0].Rect, new Vector2(0f, 19.5f), new Vector2(TraySize.x, TwoRowChipHeight));
                ConfigureSlotRect(_slots[1].Rect, new Vector2(0f, -19.5f), new Vector2(TraySize.x, TwoRowChipHeight));
                return;
            }

            float halfWidth = (TraySize.x - 6f) * 0.5f; // 193px mỗi ô hàng dưới, khe 6px
            float halfCenterX = (halfWidth + 6f) * 0.5f;
            ConfigureSlotRect(_slots[0].Rect, new Vector2(0f, 19.5f), new Vector2(TraySize.x, TwoRowChipHeight));
            ConfigureSlotRect(_slots[1].Rect, new Vector2(-halfCenterX, -19.5f), new Vector2(halfWidth, TwoRowChipHeight));
            ConfigureSlotRect(_slots[2].Rect, new Vector2(halfCenterX, -19.5f), new Vector2(halfWidth, TwoRowChipHeight));
        }

        private static void ConfigureSlotRect(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private void EnsureHierarchy()
        {
            ApplyTrayRectLayout();
            if (_built && _slots.Count == MaxChipSlots)
            {
                return;
            }

            for (int i = _slots.Count; i < MaxChipSlots; i++)
            {
                int capturedIdx = i;
                string childName = $"HeroSkillChip_{i}";
                Transform existing = RectTransform.Find(childName);
                GameObject go = existing != null
                    ? existing.gameObject
                    : new GameObject(childName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(ChipHoverRelay));
                if (existing == null)
                {
                    go.transform.SetParent(RectTransform, false);
                }

                var rt = go.GetComponent<RectTransform>();
                if (rt == null) rt = go.AddComponent<RectTransform>();

                var bg = go.GetComponent<Image>();
                if (bg == null) bg = go.AddComponent<Image>();
                bg.raycastTarget = true;

                var btn = go.GetComponent<Button>();
                if (btn == null) btn = go.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.transition = Selectable.Transition.ColorTint;
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.06f, 1.04f, 0.98f, 1f);
                cb.pressedColor = new Color(0.90f, 0.86f, 0.78f, 1f);
                cb.selectedColor = Color.white;
                cb.disabledColor = Color.white;
                cb.fadeDuration = 0.08f;
                btn.colors = cb;
                var nav = new Navigation { mode = Navigation.Mode.None };
                btn.navigation = nav;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => HandleSlotClicked(capturedIdx));

                var relay = go.GetComponent<ChipHoverRelay>();
                if (relay == null) relay = go.AddComponent<ChipHoverRelay>();
                relay.OnEntered = () => HandleSlotHoverEnter(capturedIdx);
                relay.OnExited = () => HandleSlotHoverExit(capturedIdx);

                TactilePressFeedback pressFb = TactilePressFeedback.Attach(
                    go,
                    applyDirectly: false,
                    selectable: btn);
                pressFb?.SetReducedMotion(_reducedMotion);

                var slot = new SkillChipSlot
                {
                    RootObj = go,
                    Rect = rt,
                    BgImage = bg,
                    Button = btn,
                    PressFeedback = pressFb,
                };

                CreateHollowOverlay(
                    "ActiveHollowOverlay",
                    rt,
                    -1.5f,
                    ActiveSelectionBorderColor,
                    out slot.ActiveBorderRoot,
                    out slot.ActiveBorderImage,
                    slot.ActiveFallbackEdges);
                slot.ActiveBorderRoot.SetActive(false);

                CreateHollowOverlay(
                    "PulseHollowOverlay",
                    rt,
                    -2f,
                    PulseGoldColor,
                    out slot.PulseBorderRoot,
                    out slot.PulseBorderImage,
                    slot.PulseFallbackEdges);
                slot.PulseBorderRoot.SetActive(false);

                slot.LabelText = CreateChipLabel(
                    "ChipLabel",
                    rt,
                    new Vector2(12f, 2f),
                    new Vector2(-34f, -2f),
                    TextAlignmentOptions.MidlineLeft,
                    out slot.LabelRect);

                slot.HintBadgeText = CreateHintLabel("ChipHintBadge", rt);

                go.SetActive(false);
                _slots.Add(slot);
            }

            _built = true;
            RefreshSlotFontsAndSprites();
        }

        private void RefreshSlotFontsAndSprites()
        {
            TMP_FontAsset labelFont = _sansFont != null ? _sansFont : (_serifFont != null ? _serifFont : TMP_Settings.defaultFontAsset);
            TMP_FontAsset hintFont = _monoFont != null ? _monoFont : labelFont;

            for (int i = 0; i < _slots.Count; i++)
            {
                SkillChipSlot slot = _slots[i];
                if (slot.LabelText != null && labelFont != null)
                {
                    slot.LabelText.font = labelFont;
                }
                if (slot.HintBadgeText != null && hintFont != null)
                {
                    slot.HintBadgeText.font = hintFont;
                }
                ConfigureHollowSprite(slot.ActiveBorderImage, slot.ActiveFallbackEdges, ActiveSelectionBorderColor);
                ConfigureHollowSprite(slot.PulseBorderImage, slot.PulseFallbackEdges, PulseGoldColor);
            }
        }

        private void ApplyUsableEbonyBackground(Image img)
        {
            if (img == null) return;
            if (_catalog != null && _catalog.buttonSecondaryEbony9Slice != null)
            {
                img.sprite = _catalog.buttonSecondaryEbony9Slice;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.85f;
                img.color = Color.white;
            }
            else
            {
                img.sprite = null;
                img.type = Image.Type.Simple;
                img.color = FallbackEbonyUsableBg;
            }
        }

        private void ApplyPlaqueChipBackground(Image img)
        {
            if (img == null) return;
            if (_catalog != null && _catalog.chipPlaque9Slice != null)
            {
                img.sprite = _catalog.chipPlaque9Slice;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.9f;
                img.color = Color.white;
            }
            else
            {
                img.sprite = null;
                img.type = Image.Type.Simple;
                img.color = FallbackPlaqueBg;
            }
        }

        private void CreateHollowOverlay(
            string childName,
            RectTransform parent,
            float outset,
            Color color,
            out GameObject rootObj,
            out Image slicedImg,
            List<Image> fallbackEdges)
        {
            Transform existing = parent.Find(childName);
            rootObj = existing != null
                ? existing.gameObject
                : new GameObject(childName, typeof(RectTransform), typeof(Image));
            if (existing == null)
            {
                rootObj.transform.SetParent(parent, false);
            }

            var rt = rootObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(outset, outset);
            rt.offsetMax = new Vector2(-outset, -outset);

            slicedImg = rootObj.GetComponent<Image>();
            slicedImg.raycastTarget = false;
            slicedImg.fillCenter = false;

            fallbackEdges.Clear();
            fallbackEdges.Add(CreateEdgeBar("TopEdge", rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 2f)));
            fallbackEdges.Add(CreateEdgeBar("BottomEdge", rt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f)));
            fallbackEdges.Add(CreateEdgeBar("LeftEdge", rt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(2f, 0f)));
            fallbackEdges.Add(CreateEdgeBar("RightEdge", rt, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(2f, 0f)));

            ConfigureHollowSprite(slicedImg, fallbackEdges, color);
        }

        private void ConfigureHollowSprite(Image slicedImg, List<Image> fallbackEdges, Color color)
        {
            if (slicedImg == null) return;
            Sprite hollowSprite = _catalog != null ? _catalog.seatHighlightHollow9Slice : null;

            if (hollowSprite != null)
            {
                slicedImg.sprite = hollowSprite;
                slicedImg.type = Image.Type.Sliced;
                slicedImg.fillCenter = false;
                slicedImg.pixelsPerUnitMultiplier = 2.4f;
                slicedImg.color = color;
                for (int i = 0; i < fallbackEdges.Count; i++)
                {
                    if (fallbackEdges[i] != null) fallbackEdges[i].enabled = false;
                }
            }
            else
            {
                slicedImg.sprite = null;
                slicedImg.color = Color.clear;
                for (int i = 0; i < fallbackEdges.Count; i++)
                {
                    if (fallbackEdges[i] != null)
                    {
                        fallbackEdges[i].enabled = true;
                        fallbackEdges[i].color = color;
                    }
                }
            }
        }

        private static void ApplyHollowBorderColor(Image slicedImg, List<Image> fallbackEdges, Color color)
        {
            if (slicedImg != null && slicedImg.sprite != null)
            {
                slicedImg.fillCenter = false;
                slicedImg.color = color;
                return;
            }
            for (int i = 0; i < fallbackEdges.Count; i++)
            {
                if (fallbackEdges[i] != null) fallbackEdges[i].color = color;
            }
        }

        private static Image CreateEdgeBar(
            string childName,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 sizeDelta)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(childName, typeof(RectTransform), typeof(Image));
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;

            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private TextMeshProUGUI CreateChipLabel(
            string childName,
            RectTransform parent,
            Vector2 offsetMin,
            Vector2 offsetMax,
            TextAlignmentOptions alignment,
            out RectTransform labelRect)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(childName, typeof(RectTransform), typeof(TextMeshProUGUI));
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            labelRect = go.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = offsetMin;
            labelRect.offsetMax = offsetMax;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset resolvedFont = _sansFont != null ? _sansFont : _serifFont;
            if (resolvedFont != null) tmp.font = resolvedFont;
            tmp.fontSize = 14.5f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 11.5f;
            tmp.fontSizeMax = 14.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = alignment;
            tmp.richText = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private TextMeshProUGUI CreateHintLabel(string childName, RectTransform parent)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(childName, typeof(RectTransform), typeof(TextMeshProUGUI));
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-8f, 0f);
            rt.sizeDelta = new Vector2(24f, 0f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset resolvedFont = _monoFont != null ? _monoFont : (_sansFont != null ? _sansFont : _serifFont);
            if (resolvedFont != null) tmp.font = resolvedFont;
            tmp.text = "[?]";
            tmp.fontSize = 11.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = HintBadgeColor;
            tmp.alignment = TextAlignmentOptions.MidlineRight;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Dictionary<string, HeroSkillChipDef[]> BuildHeroSkillMap()
        {
            var map = new Dictionary<string, HeroSkillChipDef[]>(StringComparer.OrdinalIgnoreCase)
            {
                // --- THANH VÂN CÁC (7 hiệp khách · SHU) ---
                ["liu_bei"] = new[]
                {
                    new HeroSkillChipDef(
                        "ren_de",
                        "Thanh Vân Độ",
                        "Thanh Vân Độ",
                        SkillChipKind.Active,
                        "Trong lượt đánh, giao bài trên tay chia cho đồng đội; mỗi lượt hễ giao đủ từ 2 lá trở lên sẽ tự hồi 1 máu.",
                        new[] { "Thanh Vân Độ", "Nhân Đức", "ren_de" }),
                    new HeroSkillChipDef(
                        "ji_jiang",
                        "Vân Lệnh",
                        "Vân Lệnh",
                        SkillChipKind.LordActiveOrPassive,
                        "Minh Chủ: Khi bạn cần đánh ra Đánh Chém, các đồng môn phe Thanh Vân có thể đánh giúp. Nếu còn từ 2 máu trở xuống, mỗi pha rút bài bạn được rút thêm 1 lá.",
                        new[] { "Vân Lệnh", "Hiệu Lệnh", "Kích Tướng", "ji_jiang" }),
                },
                ["guan_yu"] = new[]
                {
                    new HeroSkillChipDef(
                        "conv_wu_sheng",
                        "Xích Khí Trảm",
                        "Xích Khí Trảm",
                        SkillChipKind.Conversion,
                        "Dùng mọi lá màu Đỏ để đánh như Đánh Chém. Mỗi lượt một lần, khi dùng Đánh Chém màu Đỏ chém trúng làm mất máu địch, bạn rút thêm 1 lá.",
                        new[] { "Xích Khí Trảm", "Võ Thánh", "wu_sheng" }),
                },
                ["zhang_fei"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Cuồng Lôi Bộ",
                        "Cuồng Lôi Bộ",
                        SkillChipKind.Passive,
                        "Trong lượt đánh, bạn được xuất Đánh Chém không giới hạn số lần, và luôn rút ngắn 1 khoảng cách khi nhắm tới mục tiêu.",
                        new[] { "Cuồng Lôi Bộ", "Phao Hống", "pao_xiao" }),
                },
                ["zhuge_liang"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Tinh Bàn Đạo",
                        "Tinh Bàn Đạo",
                        SkillChipKind.Trigger,
                        "Đầu lượt được xem tối đa 5 lá trên cùng chồng bài rút để xếp lại lên đầu hoặc xuống đáy; ngoài ra được giữ thêm 1 lá cuối lượt.",
                        new[] { "Tinh Bàn Đạo", "Xếp Tinh Bàn", "Quan Tinh", "guan_xing" }),
                    new HeroSkillChipDef(
                        null,
                        "Vô Ngã Cảnh",
                        "Vô Ngã Cảnh",
                        SkillChipKind.Passive,
                        "Khi trên tay không còn lá bài nào, đối phương không thể dùng Đánh Chém, Chém Xuyên Giáp, Đấu Tay Đôi hay Đòn Sét Đánh nhắm vào bạn.",
                        new[] { "Vô Ngã Cảnh", "Không Thành", "kong_cheng" }),
                },
                ["zhao_yun"] = new[]
                {
                    new HeroSkillChipDef(
                        "conv_long_dan",
                        "Du Long Thế",
                        "Du Long Thế",
                        SkillChipKind.Conversion,
                        "Đánh Đánh Chém thay cho Né Đòn và ngược lại. Khi dùng cách này để tránh đòn ngoài lượt mình mà trên tay còn tối đa 2 lá, bạn rút thêm 1 lá.",
                        new[] { "Du Long Thế", "Long Đảm", "long_dan" }),
                },
                ["ma_chao"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Truy Phong Ảnh",
                        "Truy Phong Ảnh",
                        SkillChipKind.Passive,
                        "Khoảng cách từ bạn vươn tới mọi đối thủ luôn rút ngắn đi 1 ghế.",
                        new[] { "Truy Phong Ảnh", "Mã Thuật", "ma_shu" }),
                    new HeroSkillChipDef(
                        null,
                        "Phá Phong Quyết",
                        "Phá Phong",
                        SkillChipKind.Trigger,
                        "Khi vừa tung Đánh Chém, bạn có thể lật 1 lá kiểm tra: nếu ra màu Đỏ, đối phương không thể tránh; nếu ra màu Đen, bạn rút bù 1 lá.",
                        new[] { "Phá Phong Quyết", "Thiết Kỵ", "tie_qi" }),
                },
                ["huang_yue_ying"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Linh Tê Quyết",
                        "Linh Tê Quyết",
                        SkillChipKind.Trigger,
                        "Mỗi khi đánh ra một lá Cẩm Nang Thường, bạn rút ngay 1 lá. Khi đang mang trang bị, mỗi pha rút bài được rút thêm 1 lá.",
                        new[] { "Linh Tê Quyết", "Tập Trí", "ji_zhi" }),
                    new HeroSkillChipDef(
                        null,
                        "Thiên Cơ Thuật",
                        "Thiên Cơ Thuật",
                        SkillChipKind.Passive,
                        "Mọi lá Cẩm Nang bạn dùng đều bỏ qua giới hạn khoảng cách.",
                        new[] { "Thiên Cơ Thuật", "Kỳ Tài", "qi_cai" }),
                },

                // --- HUYỀN THIẾT MÔN (7 hiệp khách · WEI) ---
                ["cao_cao"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Thiết Huyết Phản",
                        "Thiết Huyết",
                        SkillChipKind.Trigger,
                        "Mỗi khi mất máu từ đòn bài của người khác, bạn thu lấy chính lá bài vừa gây hại đó vào tay và rút thêm 1 lá.",
                        new[] { "Thiết Huyết Phản", "Gian Hùng", "jian_xiong" }),
                    new HeroSkillChipDef(
                        null,
                        "Huyền Giáp Vệ",
                        "Huyền Giáp Vệ",
                        SkillChipKind.LordPassive,
                        "Minh Chủ: Khi bạn cần đánh Né Đòn để tránh đòn, các đồng môn phe Huyền Thiết có thể đánh giúp.",
                        new[] { "Huyền Giáp Vệ", "Hộ Giá", "hu_jia" }),
                },
                ["si_ma_yi"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Ám Đoạt Ấn",
                        "Ám Đoạt Ấn",
                        SkillChipKind.Trigger,
                        "Mỗi khi bị mất máu, bạn có thể lấy 1 lá bài từ kẻ vừa gây sát thương.",
                        new[] { "Ám Đoạt Ấn", "Phản Quỷ", "fan_kui" }),
                    new HeroSkillChipDef(
                        null,
                        "Nghịch Mệnh Phù",
                        "Nghịch Mệnh",
                        SkillChipKind.Trigger,
                        "Trước khi một lá bài kiểm tra của ai đó có hiệu lực, bạn có thể đánh 1 lá trên tay xuống thay thế kết quả rồi rút lại 1 lá.",
                        new[] { "Nghịch Mệnh Phù", "Quỷ Tài", "gui_cai" }),
                },
                ["xia_hou_dun"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Bất Khuất Hồn",
                        "Bất Khuất Hồn",
                        SkillChipKind.Trigger,
                        "Mỗi khi mất máu vì đòn đánh, lật 1 lá kiểm tra: nếu không ra chất Cơ, ép kẻ ra đòn chọn bỏ 2 lá trên tay hoặc tự mất 1 máu; nếu ra chất Cơ, bạn rút 1 lá. Khi đang mất máu, bạn được giữ thêm 1 lá cuối lượt.",
                        new[] { "Bất Khuất Hồn", "Cương Liệt", "gang_lie" }),
                },
                ["zhang_liao"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Kỳ Tập Đạo",
                        "Kỳ Tập Đạo",
                        SkillChipKind.Trigger,
                        "Ở pha rút bài, có thể không rút từ chồng bài mà lấy trực tiếp mỗi người 1 lá trên tay của tối đa 2 đối thủ. Bạn luôn rút ngắn 1 khoảng cách khi tấn công, và cuối lượt nếu còn tối đa 1 lá trên tay thì rút thêm 1 lá.",
                        new[] { "Kỳ Tập Đạo", "Đột Tập", "tu_xi" }),
                },
                ["xu_chu"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Bá Thể Phá",
                        "Bá Thể Phá",
                        SkillChipKind.Trigger,
                        "Ở pha rút bài, có thể chịu rút ít đi 1 lá để đổi lấy sức mạnh trong lượt: mọi đòn Đánh Chém, Chém Xuyên Giáp và Đấu Tay Đôi của bạn đều gây thêm 1 sát thương, đồng thời khoảng cách tới địch giảm 1.",
                        new[] { "Bá Thể Phá", "Lỏa Y", "luo_yi" }),
                },
                ["guo_jia"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Thiên Mệnh Thu",
                        "Thiên Mệnh",
                        SkillChipKind.Trigger,
                        "Lá bài kiểm tra của bạn sau khi xong việc được thu thẳng về tay; bạn được giữ thêm 1 lá cuối lượt. Cuối lượt nếu đang mất máu và còn tối đa 1 lá trên tay, bạn rút thêm 1 lá.",
                        new[] { "Thiên Mệnh Thu", "Thiên Đố", "tian_du" }),
                    new HeroSkillChipDef(
                        null,
                        "Di Sách Quyết",
                        "Di Sách Quyết",
                        SkillChipKind.Trigger,
                        "Mỗi khi mất 1 máu, rút 2 lá bài mới để tự giữ lấy hoặc chia tùy ý cho đồng đội.",
                        new[] { "Di Sách Quyết", "Di Kế", "yi_ji" }),
                },
                ["zhen_ji"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Hàn Giang Ảnh",
                        "Hàn Giang Ảnh",
                        SkillChipKind.Trigger,
                        "Đầu lượt được lật liên tiếp các lá bài kiểm tra: hễ ra màu Đen thì thu vào tay, lặp lại cho tới khi gặp lá màu Đỏ mới dừng.",
                        new[] { "Hàn Giang Ảnh", "Lạc Thần", "luo_shen" }),
                    new HeroSkillChipDef(
                        null,
                        "Thủy Bộ Pháp",
                        "Thủy Bộ Pháp",
                        SkillChipKind.Passive,
                        "Ngoài lượt mình, mọi lá màu Đen trên tay đều dùng được thay Né Đòn. Khi chưa mặc giáp, đối thủ nhắm vào bạn bị tính khoảng cách xa thêm 1.",
                        new[] { "Thủy Bộ Pháp", "Khuynh Quốc", "qing_guo" }),
                },

                // --- XÍCH DIỄM ĐƯỜNG (8 hiệp khách · WU) ---
                ["sun_quan"] = new[]
                {
                    new HeroSkillChipDef(
                        "zhi_heng",
                        "Dung Luyện Quyết",
                        "Dung Luyện",
                        SkillChipKind.Active,
                        "Mỗi lượt một lần, bỏ đi bao nhiêu lá bài tùy chọn để rút lại đúng bấy nhiêu lá mới; nếu trên tay còn tối đa 1 lá, rút thêm 1 lá.",
                        new[] { "Dung Luyện Quyết", "Dung Luyện", "Chế Hành", "zhi_heng" },
                        OncePerTurnFlagKind.ZhiHeng),
                    new HeroSkillChipDef(
                        null,
                        "Xích Đan Cứu",
                        "Xích Đan Cứu",
                        SkillChipKind.LordPassive,
                        "Minh Chủ: Khi đồng môn phe Xích Diễm dùng Thuốc Hồi Máu cứu bạn lúc về 0 máu, bạn được hồi thêm 1 máu.",
                        new[] { "Xích Đan Cứu", "Cứu Viện", "jiu_yuan" }),
                },
                ["gan_ning"] = new[]
                {
                    new HeroSkillChipDef(
                        "conv_qi_xi",
                        "Hắc Ảnh Phá",
                        "Hắc Ảnh Phá",
                        SkillChipKind.Conversion,
                        "Dùng mọi lá màu Đen để đánh như Phá Bỏ Bài. Mỗi lượt một lần, sau khi dùng Cẩm Nang Thường mà trên tay còn tối đa 2 lá, bạn được rút thêm 1 lá.",
                        new[] { "Hắc Ảnh Phá", "Kỳ Tập", "qi_xi" }),
                },
                ["lu_meng"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Tĩnh Tâm Thủ",
                        "Tĩnh Tâm Thủ",
                        SkillChipKind.Trigger,
                        "Nếu trong lượt đánh bạn không dùng bất kỳ lá Đánh Chém nào, cuối lượt được giữ lại toàn bộ bài trên tay không cần bỏ, đồng thời rút thêm 1 lá.",
                        new[] { "Tĩnh Tâm Thủ", "Khắc Kỷ", "ke_ji" }),
                },
                ["huang_gai"] = new[]
                {
                    new HeroSkillChipDef(
                        "ku_rou",
                        "Phần Tâm Quyết",
                        "Phần Tâm",
                        SkillChipKind.Active,
                        "Trong lượt đánh, tự hy sinh 1 máu để rút ngay 2 lá bài. Lần đầu dùng chiêu này mỗi lượt giúp bạn được đánh thêm 1 Đánh Chém; khi còn từ 2 máu trở xuống, bạn được giữ thêm 1 lá cuối lượt.",
                        new[] { "Phần Tâm Quyết", "Phần Tâm", "Khổ Nhục", "ku_rou" }),
                },
                ["zhou_yu"] = new[]
                {
                    new HeroSkillChipDef(
                        "fan_jian",
                        "Ly Tâm Ấn",
                        "Ly Tâm Ấn",
                        SkillChipKind.Active,
                        "Mỗi lượt một lần, chỉ định 1 đối thủ đoán chất bài rồi rút 1 lá trên tay bạn: nếu họ đoán sai sẽ mất 1 máu và bạn được rút 1 lá.",
                        new[] { "Ly Tâm Ấn", "Phản Gián", "fan_jian" },
                        OncePerTurnFlagKind.FanJian),
                    new HeroSkillChipDef(
                        null,
                        "Liệt Diễm Huy",
                        "Liệt Diễm Huy",
                        SkillChipKind.Passive,
                        "Ở mỗi pha rút bài, bạn được rút thêm 1 lá, đồng thời được giữ thêm 1 lá cuối lượt.",
                        new[] { "Liệt Diễm Huy", "Anh Tư", "ying_zi" }),
                },
                ["da_qiao"] = new[]
                {
                    new HeroSkillChipDef(
                        "conv_guo_se",
                        "Chỉ Huyệt Pháp",
                        "Chỉ Huyệt",
                        SkillChipKind.Conversion,
                        "Trong lượt đánh, dùng mọi lá chất Rô để đánh như Bùa Khóa Lượt.",
                        new[] { "Chỉ Huyệt Pháp", "Quốc Sắc", "guo_se" }),
                    new HeroSkillChipDef(
                        null,
                        "Chuyển Hoa Ảnh",
                        "Chuyển Hoa",
                        SkillChipKind.Trigger,
                        "Khi làm mục tiêu của Đánh Chém, có thể bỏ 1 lá bài để chuyển hướng đòn đánh đó sang người khác trong tầm; nếu trên tay còn tối đa 1 lá, bạn rút thêm 1 lá.",
                        new[] { "Chuyển Hoa Ảnh", "Lưu Ly", "liu_li" }),
                },
                ["lu_xun"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Băng Tâm Cảnh",
                        "Băng Tâm Cảnh",
                        SkillChipKind.Passive,
                        "Miễn nhiễm với Lấy Bài Gần và Bùa Khóa Lượt. Mọi lá Cẩm Nang bạn dùng đều bỏ qua khoảng cách, và bạn được giữ thêm 1 lá cuối lượt.",
                        new[] { "Băng Tâm Cảnh", "Khiêm Tốn", "qian_xun" }),
                    new HeroSkillChipDef(
                        null,
                        "Bạch Hạc Quy",
                        "Bạch Hạc Quy",
                        SkillChipKind.Trigger,
                        "Mỗi khi trên tay vừa hết sạch lá cuối cùng, lập tức rút lại 1 lá bài mới.",
                        new[] { "Bạch Hạc Quy", "Liên Doanh", "lian_ying" }),
                },
                ["sun_shang_xiang"] = new[]
                {
                    new HeroSkillChipDef(
                        "jie_yin",
                        "Hợp Hoan Khí",
                        "Hợp Hoan",
                        SkillChipKind.Active,
                        "Mỗi lượt một lần, bỏ đi 2 lá trên tay để cùng một hiệp khách nam đang mất máu mỗi người hồi lại 1 máu.",
                        new[] { "Hợp Hoan Khí", "Kết Nhân", "jie_yin" },
                        OncePerTurnFlagKind.JieYin),
                    new HeroSkillChipDef(
                        null,
                        "Xảo Trang Vũ",
                        "Xảo Trang Vũ",
                        SkillChipKind.Trigger,
                        "Mỗi khi mất đi một món trang bị đang mang, rút ngay 2 lá. Ngoài ra, mỗi lượt một lần khi dùng Cẩm Nang Thường cũng được rút thêm 1 lá.",
                        new[] { "Xảo Trang Vũ", "Kiêu Cơ", "xiao_ji" }),
                },

                // --- U MINH ĐẠO (3 hiệp khách · QUN) ---
                ["hua_tuo"] = new[]
                {
                    new HeroSkillChipDef(
                        "qing_nang",
                        "Thanh Tâm Đan",
                        "Thanh Tâm",
                        SkillChipKind.Active,
                        "Mỗi lượt một lần, bỏ 1 lá trên tay giúp một người bất kỳ hồi 1 máu; nếu chữa cho người khác mình, bạn được rút thêm 1 lá.",
                        new[] { "Thanh Tâm Đan", "Thanh Nang", "qing_nang" },
                        OncePerTurnFlagKind.QingNang),
                    new HeroSkillChipDef(
                        null,
                        "Hồi Sinh Thủ",
                        "Hồi Sinh Thủ",
                        SkillChipKind.Trigger,
                        "Ngoài lượt của mình, dùng mọi lá màu Đỏ thay cho Thuốc Hồi Máu.",
                        new[] { "Hồi Sinh Thủ", "Cấp Cứu", "ji_jiu" }),
                },
                ["lu_bu"] = new[]
                {
                    new HeroSkillChipDef(
                        null,
                        "Tuyệt Thế Ma Đao",
                        "Tuyệt Thế Đao",
                        SkillChipKind.Passive,
                        "Đòn Đánh Chém của bạn buộc đối thủ tốn tới 2 Né Đòn mới tránh được; khi mở Đấu Tay Đôi, đối thủ phải đánh 2 Đánh Chém mỗi lượt. Khoảng cách từ bạn tới địch luôn giảm 1.",
                        new[] { "Tuyệt Thế Ma Đao", "Vô Song", "wu_shuang" }),
                },
                ["diao_chan"] = new[]
                {
                    new HeroSkillChipDef(
                        "li_jian",
                        "Mê Hồn Ấn",
                        "Mê Hồn Ấn",
                        SkillChipKind.Active,
                        "Mỗi lượt một lần, bỏ 1 lá bài để ép hai hiệp khách nam còn sống phải giao đấu với nhau như Đấu Tay Đôi.",
                        new[] { "Mê Hồn Ấn", "Ly Gián", "li_jian" },
                        OncePerTurnFlagKind.LiJian),
                    new HeroSkillChipDef(
                        null,
                        "Nguyệt Ẩn Ảnh",
                        "Nguyệt Ẩn Ảnh",
                        SkillChipKind.Trigger,
                        "Cuối lượt được rút thêm 1 lá; nếu lúc đó trên tay chỉ còn tối đa 1 lá thì rút tới 2 lá.",
                        new[] { "Nguyệt Ẩn Ảnh", "Bế Nguyệt", "bi_yue" }),
                },
            };

            // Đăng ký thêm toàn bộ ID Cửu Châu và alias pinyin rút gọn trỏ về cùng mảng định nghĩa
            IReadOnlyList<HeroLoreInfo> allHeroes = CuuChauLoreLookup.GetAllHeroes();
            for (int i = 0; i < allHeroes.Count; i++)
            {
                HeroLoreInfo h = allHeroes[i];
                if (!string.IsNullOrEmpty(h.LegacyId) &&
                    !string.IsNullOrEmpty(h.HeroId) &&
                    map.TryGetValue(h.LegacyId, out HeroSkillChipDef[] defs))
                {
                    map[h.HeroId] = defs;
                }
            }

            CopyAlias(map, "huang_yue_ying", "huang_yueying");
            CopyAlias(map, "si_ma_yi", "sima_yi");
            CopyAlias(map, "xia_hou_dun", "xiahou_dun");
            CopyAlias(map, "lu_meng", "lv_meng");
            CopyAlias(map, "sun_shang_xiang", "sun_shangxiang");
            CopyAlias(map, "lu_bu", "lv_bu");
            CopyAlias(map, "diao_chan", "diep_vu_ngung");

            return map;
        }

        private static void CopyAlias(
            Dictionary<string, HeroSkillChipDef[]> map,
            string sourceKey,
            string aliasKey)
        {
            if (map.TryGetValue(sourceKey, out HeroSkillChipDef[] defs))
            {
                map[aliasKey] = defs;
            }
        }
    }
}
