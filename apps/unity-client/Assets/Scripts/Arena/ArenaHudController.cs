using System;
using System.Collections.Generic;
using CuuChau.Audio;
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
    /// Điều phối HUD bàn đấu Cửu Châu Ẩn Kiếm (K1-05..09):
    /// - TopHeader góc trên-trái: "CỬU CHÂU ẨN KIẾM · Vòng X · Còn: A/B (Ẩn: C)" (bỏ trùng Rút: X).
    /// - Cụm góc trên-phải thu gọn (&lt;= 260px): [Sổ Tay] (96x40) + 3 Ấn Đồng Đúc 48x48 (Trọng Tài, Nhật Ký, Cài Đặt) không chạm Ghế #5/#6 ở 960x600.
    /// - Khối Trung Tâm: Thanh dây cháy FuseTimerBar + dải 5 pha neo ngay trên Chồng Rút &amp; Ô Bỏ Bài (136x188px, Top-Left Số/Chất + tiêu đề mực đậm + Tooltip).
    /// - Cụm Hành Động Góc Dưới-Phải (&lt; 260px cao): Chip "Tự Bỏ Hóa Giải", nút phụ 9-slice gỗ mun và nút chính tự chuyển sang buttonSecondaryEbony9Slice khi chờ ngoài lượt.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaHudController : MonoBehaviour
    {
        private sealed class HudHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Action OnEntered;
            public Action OnExited;

            public void OnPointerEnter(PointerEventData eventData) => OnEntered?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnExited?.Invoke();
        }

        private const int MaxLogRingBufferSize = 80;

        private static readonly Color ObsidianPanelColor = new(0.065f, 0.052f, 0.044f, 0.94f);
        private static readonly Color HeaderBackdropColor = new(0.055f, 0.044f, 0.036f, 0.88f);
        private static readonly Color BronzeBorderColor = new(0.72f, 0.56f, 0.28f, 0.84f);
        private static readonly Color EndTurnCardsRemainSpriteTint = new(0.84f, 0.72f, 0.54f, 0.98f);
        private static readonly Color EndTurnCardsRemainFallbackColor = new(0.28f, 0.20f, 0.13f, 0.96f);
        private static readonly Color OffTurnFallbackColor = new(0.14f, 0.11f, 0.09f, 0.96f);

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private RectTransform _rootRect;
        private bool _initialized;

        // Top Header + Compressed Top-Right Cluster ([Ký] + [Menu])
        private TextMeshProUGUI _topHeaderText;
        private Button _quickHandbookBtn;
        private Button _quickRefereeBtn;
        private Button _battleLogSealBtn;
        private Button _settingsSealBtn;
        private Button _leaveMatchBtn;
        private Button _menuBtn;
        private TextMeshProUGUI _menuBtnLabel;
        private GameObject _menuPopupObj;
        private TextMeshProUGUI _menuAutoSkipLabel;

        // Center Fuse Timer + Draw & Discard Piles (136x188)
        private FuseTimerBar _fuseTimerBar;
        private CanvasGroup _centerCardsGroup;
        private bool _centerPilesVisible = true;
        private RectTransform _drawPileRect;
        private Image _drawPileBackImage;
        private TextMeshProUGUI _drawPileCountText;
        private RectTransform _discardCardRect;
        private Image _discardFrameImage;
        private Image _discardArtBorderImage;
        private Image _discardArtBackdropImage;
        private Image _discardArtImage;
        private Image _discardPipBgImage;
        private Image _discardSuitImage;
        private TextMeshProUGUI _discardRankText;
        private TextMeshProUGUI _discardTitleText;
        private TextMeshProUGUI _discardEmptyText;
        private TextMeshProUGUI _discardCountText;
        private CardInstanceDto _boundDiscardTop;

        // Compact Bottom-Right Action Dock (< 260px tall)
        private Button _primaryActionBtn;
        private Image _primaryActionImage;
        private CanvasGroup _primaryActionGroup;
        private TextMeshProUGUI _primaryActionLabel;
        private Action _primaryActionCallback;

        private Button _secondarySkipBtn;
        private Image _secondarySkipBg;
        private TextMeshProUGUI _secondarySkipLabel;
        private Action _secondarySkipCallback;

        private Button _quickAutoSkipNullBtn;
        private Image _quickAutoSkipNullBg;
        private TextMeshProUGUI _quickAutoSkipNullLabel;

        // Right-Sliding Battle Log Drawer (Ring Buffer 80 items)
        private RectTransform _logDrawerRect;
        private CanvasGroup _logDrawerGroup;
        private ScrollRect _logScrollRect;
        private RectTransform _logContentRect;
        private readonly List<TextMeshProUGUI> _logLineViews = new();
        private readonly List<string> _logEntries = new();
        private string _lastMatchId = string.Empty;
        private int _processedActionLogCount;
        private int _logRingCursor;
        private bool _logScrollPending;
        private bool _logDrawerOpen;
        private float _logDrawerSlide01;

        // Settings Modal
        private GameObject _settingsModalObj;
        private Toggle _bgmMuteToggle;
        private Toggle _sfxMuteToggle;
        private Toggle _autoSkipNullToggle;
        private Toggle _reducedMotionToggle;
        private bool _isMuted;
        private bool _isBgmMuted;
        private bool _isSfxMuted;
        private bool _isAutoSkipNullification;
        private bool _isReducedMotion;

        private PlayerViewStateDto _lastState;
        private ArcFanHandLayout _cachedHandLayout;
        private SilkScrollTooltipView _cachedTooltip;
        private bool _showingHudTooltip;

        public FuseTimerBar FuseTimer => _fuseTimerBar;
        public RectTransform DrawPileAnchor => _drawPileRect;
        public RectTransform DiscardPileAnchor => _discardCardRect;
        public bool IsMuted => _isMuted;
        public bool IsBgmMuted => _isBgmMuted;
        public bool IsSfxMuted => _isSfxMuted;
        public bool IsAutoSkipNullification => _isAutoSkipNullification;
        public bool IsReducedMotion => _isReducedMotion;

        public event Action<bool> OnMuteChanged;
        public event Action<bool> OnMuteToggled;
        public event Action<bool> OnBgmMuteToggled;
        public event Action<bool> OnSfxMuteToggled;
        public event Action<bool> OnAutoSkipNullificationToggled;
        public event Action<bool> OnReducedMotionChanged;
        public event Action OnOpenRefereeRequested;
        public event Action OnRefereeRequested;
        public event Action OnOpenHandbookRequested;
        public event Action OnHandbookRequested;
        public event Action OnOpenSettingsRequested;
        public event Action OnReturnToHallRequested;

        public void InitializeHud(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            if (catalog != null) _catalog = catalog;
            if (serifFont != null) _serifFont = serifFont;
            if (sansFont != null) _sansFont = sansFont;
            if (monoFont != null) _monoFont = monoFont;

            if (_initialized) return;

            _rootRect = transform as RectTransform;
            if (_rootRect == null) _rootRect = gameObject.AddComponent<RectTransform>();
            _rootRect.anchorMin = Vector2.zero;
            _rootRect.anchorMax = Vector2.one;
            _rootRect.offsetMin = Vector2.zero;
            _rootRect.offsetMax = Vector2.zero;

            BuildTopHeaderAndSeals();
            BuildCenterDrawAndDiscard();
            BuildBottomRightActionBar();
            BuildBattleLogDrawer();
            BuildSettingsModal();
            BuildMenuPopup();

            CuuChauPointerFeedback.AttachAllUnder(_rootRect);
            if (_primaryActionBtn != null)
            {
                var pFb = _primaryActionBtn.GetComponent<CuuChauPointerFeedback>();
                if (pFb != null) pFb.SetManageGraphicTint(false);
            }
            if (_quickAutoSkipNullBtn != null)
            {
                var aFb = _quickAutoSkipNullBtn.GetComponent<CuuChauPointerFeedback>();
                if (aFb != null) aFb.SetManageGraphicTint(false);
            }

            _initialized = true;
        }

        private void OnDisable()
        {
            HideHudTooltip();
            if (_menuPopupObj != null) _menuPopupObj.SetActive(false);
            CuuChauPointerFeedback.ResetCursorToDefault();
        }

        public void SetCenterPilesVisible(bool visible)
        {
            _centerPilesVisible = visible;
            if (!visible)
            {
                HideHudTooltip();
            }

            if (_centerCardsGroup != null)
            {
                _centerCardsGroup.alpha = visible ? 1f : 0f;
                _centerCardsGroup.blocksRaycasts = visible;
                _centerCardsGroup.interactable = visible;
            }
        }

        public void UpdateFromState(PlayerViewStateDto state)
        {
            if (!_initialized) InitializeHud(_catalog, _serifFont, _sansFont, _monoFont);
            if (state == null) return;

            _lastState = state;

            int incomingLogCount = state.ActionLog != null ? state.ActionLog.Count : 0;
            bool matchReset = (!string.IsNullOrEmpty(state.MatchId) &&
                               !string.Equals(_lastMatchId, state.MatchId, StringComparison.Ordinal)) ||
                              incomingLogCount < _processedActionLogCount;

            if (matchReset)
            {
                ClearBattleLog();
                _lastMatchId = state.MatchId ?? string.Empty;
            }
            else if (string.IsNullOrEmpty(_lastMatchId) && !string.IsNullOrEmpty(state.MatchId))
            {
                _lastMatchId = state.MatchId;
            }

            int roundNum = Mathf.Max(1, state.RoundNumber);
            int totalPlayers = state.Players != null ? state.Players.Count : 0;
            int aliveCount = 0;
            int unrevealedAliveCount = 0;
            if (state.Players != null)
            {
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
            }

            if (_topHeaderText != null)
            {
                _topHeaderText.text = $"CỬU CHÂU ẨN KIẾM · Vòng {roundNum} · Còn: {aliveCount}/{totalPlayers} (Ẩn: {unrevealedAliveCount})";
            }

            if (_fuseTimerBar != null)
            {
                _fuseTimerBar.SetActiveTurnPhase(state.TurnPhase);
            }

            int drawCount = Mathf.Max(0, state.DrawPileCount);
            if (_drawPileCountText != null)
            {
                _drawPileCountText.text = $"Rút: {drawCount}";
            }

            if (_discardCountText != null)
            {
                _discardCountText.text = $"Bỏ: {Mathf.Max(0, state.DiscardPileCount)}";
            }

            BindDiscardTop(state.DiscardPileTop);

            if (state.ActionLog != null && incomingLogCount > _processedActionLogCount)
            {
                int startIdx = Mathf.Max(_processedActionLogCount, incomingLogCount - MaxLogRingBufferSize);
                for (int i = startIdx; i < incomingLogCount; i++)
                {
                    AppendLogLine(state.ActionLog[i]);
                }
                _processedActionLogCount = incomingLogCount;
            }
        }

        public void ClearBattleLog()
        {
            _logEntries.Clear();
            _processedActionLogCount = 0;
            _logRingCursor = 0;
            _logScrollPending = false;

            for (int i = 0; i < _logLineViews.Count; i++)
            {
                if (_logLineViews[i] != null)
                {
                    _logLineViews[i].text = string.Empty;
                    _logLineViews[i].gameObject.SetActive(false);
                }
            }
        }

        public void SetPrimaryAction(string label, bool interactable, Action onClick)
        {
            if (!_initialized) InitializeHud(_catalog, _serifFont, _sansFont, _monoFont);

            _primaryActionCallback = onClick;
            string effectiveLabel = string.IsNullOrEmpty(label) ? "Kết Thúc Lượt" : label;
            if (_primaryActionLabel != null)
            {
                _primaryActionLabel.text = effectiveLabel;
            }
            if (_primaryActionBtn != null)
            {
                _primaryActionBtn.interactable = interactable;
                var fb = _primaryActionBtn.GetComponent<CuuChauPointerFeedback>();
                if (fb != null) fb.RefreshDisabledVisualState(force: true);
            }
            if (_primaryActionGroup != null)
            {
                _primaryActionGroup.alpha = 1f;
            }

            ApplyPrimaryActionTone(effectiveLabel, interactable);
        }

        private void ApplyPrimaryActionTone(string effectiveLabel, bool interactable)
        {
            if (_primaryActionImage == null) return;

            Sprite primarySprite = _catalog != null ? _catalog.actionButtonPrimary9Slice : null;
            Sprite secondaryEbonySprite = _catalog != null ? _catalog.buttonSecondaryEbony9Slice : null;

            if (!interactable)
            {
                if (secondaryEbonySprite != null)
                {
                    _primaryActionImage.sprite = secondaryEbonySprite;
                    _primaryActionImage.type = Image.Type.Sliced;
                    _primaryActionImage.color = Color.white;
                }
                else if (primarySprite != null)
                {
                    _primaryActionImage.sprite = primarySprite;
                    _primaryActionImage.type = Image.Type.Sliced;
                    _primaryActionImage.color = new Color(0.24f, 0.20f, 0.18f, 0.96f);
                }
                else
                {
                    _primaryActionImage.sprite = null;
                    _primaryActionImage.color = OffTurnFallbackColor;
                }

                if (_primaryActionLabel != null)
                {
                    _primaryActionLabel.color = CuuChauPalette.MutedIvoryText;
                }
                return;
            }

            bool isEndTurn = effectiveLabel != null &&
                             effectiveLabel.StartsWith("Kết Thúc Lượt", StringComparison.OrdinalIgnoreCase);

            if (isEndTurn && HasPlayableHandCards())
            {
                if (secondaryEbonySprite != null)
                {
                    _primaryActionImage.sprite = secondaryEbonySprite;
                    _primaryActionImage.type = Image.Type.Sliced;
                    _primaryActionImage.color = new Color(1f, 0.92f, 0.78f, 1f);
                }
                else if (primarySprite != null)
                {
                    _primaryActionImage.sprite = primarySprite;
                    _primaryActionImage.type = Image.Type.Sliced;
                    _primaryActionImage.color = EndTurnCardsRemainSpriteTint;
                }
                else
                {
                    _primaryActionImage.sprite = null;
                    _primaryActionImage.color = EndTurnCardsRemainFallbackColor;
                }

                if (_primaryActionLabel != null)
                {
                    _primaryActionLabel.color = CuuChauPalette.GoldIvoryText;
                }
                return;
            }

            if (primarySprite != null)
            {
                _primaryActionImage.sprite = primarySprite;
                _primaryActionImage.type = Image.Type.Sliced;
                _primaryActionImage.color = Color.white;
            }
            else
            {
                _primaryActionImage.sprite = null;
                _primaryActionImage.color = CuuChauPalette.CinnabarPrimary;
            }

            if (_primaryActionLabel != null)
            {
                _primaryActionLabel.color = CuuChauPalette.GoldIvoryText;
            }
        }

        private bool HasPlayableHandCards()
        {
            if (_cachedHandLayout == null)
            {
                _cachedHandLayout = FindAnyObjectByType<ArcFanHandLayout>(FindObjectsInactive.Include);
            }

            if (_cachedHandLayout != null && _cachedHandLayout.gameObject.activeInHierarchy && _cachedHandLayout.CardCount > 0)
            {
                for (int i = 0; i < _cachedHandLayout.CardCount; i++)
                {
                    CardView25D view = _cachedHandLayout.GetCardView(i);
                    if (view != null && view.gameObject.activeSelf && view.IsPlayable)
                    {
                        return true;
                    }
                }
                return false;
            }

            return _lastState?.AvailableActions?.PlayableCardIds != null &&
                   _lastState.AvailableActions.PlayableCardIds.Count > 0;
        }

        public void ShowSecondarySkip(bool visible, string label = "Bỏ qua", Action onClick = null)
        {
            if (!_initialized) InitializeHud(_catalog, _serifFont, _sansFont, _monoFont);
            _secondarySkipCallback = onClick;

            if (_secondarySkipBtn != null)
            {
                _secondarySkipBtn.gameObject.SetActive(visible);
            }
            if (_secondarySkipLabel != null && !string.IsNullOrEmpty(label))
            {
                _secondarySkipLabel.text = label;
            }
        }

        public void AppendLogLine(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (!_initialized) InitializeHud(_catalog, _serifFont, _sansFont, _monoFont);

            if (_logEntries.Count >= MaxLogRingBufferSize)
            {
                _logEntries.RemoveAt(0);
            }
            _logEntries.Add(text);

            PushLogLineToRingBuffer(text);
            _logScrollPending = true;
        }

        public void PopulateDemoPreview()
        {
            if (!_initialized) InitializeHud(_catalog, _serifFont, _sansFont, _monoFont);

            int demoTotal = 6;
            SeatPlaqueView[] activePlaques = FindObjectsByType<SeatPlaqueView>(FindObjectsSortMode.None);
            if (activePlaques != null && activePlaques.Length >= 4)
            {
                int count = 0;
                for (int i = 0; i < activePlaques.Length; i++)
                {
                    if (activePlaques[i] != null && activePlaques[i].gameObject.activeSelf) count++;
                }
                if (count >= 4) demoTotal = count;
            }

            if (_topHeaderText != null)
            {
                _topHeaderText.text = $"CỬU CHÂU ẨN KIẾM · Vòng 3 · Còn: {demoTotal}/{demoTotal} (Ẩn: {Mathf.Max(0, demoTotal - 1)})";
            }
            if (_drawPileCountText != null)
            {
                _drawPileCountText.text = "Rút: 54";
            }
            if (_discardCountText != null)
            {
                _discardCountText.text = "Bỏ: 14";
            }

            BindDiscardTop(new CardInstanceDto
            {
                Id = "demo_discard_sat",
                CardKey = "sat",
                NameVi = "Đánh Chém",
                Suit = "SPADE",
                Rank = "7",
            });

            if (_fuseTimerBar != null)
            {
                _fuseTimerBar.SetActiveTurnPhase("PLAY");
                _fuseTimerBar.SetProgress(0.72f, "Pha Ra Bài · Lưu Huyền");
            }

            SetPrimaryAction("Đánh Chém · Quan Vân", true, null);
            ShowSecondarySkip(false);

            if (_logEntries.Count == 0)
            {
                AppendLogLine("[Vòng 3] Lưu Huyền rút 2 lá từ chồng bài.");
                AppendLogLine("[Vòng 3] Lưu Huyền trang bị Đao Đánh Tiếp (Tầm 3).");
                AppendLogLine("[Vòng 3] Hoàng Nguyệt chịu Bùa Khóa Lượt (6 Cơ).");
                AppendLogLine("[Vòng 3] Quan Vân trang bị Kiếm Xuyên Giáp (Tầm 2).");
                AppendLogLine("[Vòng 3] Lượt hiện tại: Lưu Huyền đang nhắm Quan Vân.");
            }
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            _isBgmMuted = muted;
            _isSfxMuted = muted;
            if (_bgmMuteToggle != null) _bgmMuteToggle.SetIsOnWithoutNotify(muted);
            if (_sfxMuteToggle != null) _sfxMuteToggle.SetIsOnWithoutNotify(muted);

            ApplyAudioChannelMuteToController(applyMasterSetMuted: true);
            OnBgmMuteToggled?.Invoke(_isBgmMuted);
            OnSfxMuteToggled?.Invoke(_isSfxMuted);
            OnMuteChanged?.Invoke(muted);
            OnMuteToggled?.Invoke(muted);
        }

        public void SetBgmMuted(bool bgmMuted)
        {
            _isBgmMuted = bgmMuted;
            if (_bgmMuteToggle != null && _bgmMuteToggle.isOn != bgmMuted)
            {
                _bgmMuteToggle.SetIsOnWithoutNotify(bgmMuted);
            }

            bool allMuted = _isBgmMuted && _isSfxMuted;
            bool masterChanged = _isMuted != allMuted;
            _isMuted = allMuted;

            ApplyAudioChannelMuteToController(applyMasterSetMuted: false);
            OnBgmMuteToggled?.Invoke(bgmMuted);
            if (masterChanged)
            {
                OnMuteChanged?.Invoke(_isMuted);
                OnMuteToggled?.Invoke(_isMuted);
            }
        }

        public void SetSfxMuted(bool sfxMuted)
        {
            _isSfxMuted = sfxMuted;
            if (_sfxMuteToggle != null && _sfxMuteToggle.isOn != sfxMuted)
            {
                _sfxMuteToggle.SetIsOnWithoutNotify(sfxMuted);
            }

            bool allMuted = _isBgmMuted && _isSfxMuted;
            bool masterChanged = _isMuted != allMuted;
            _isMuted = allMuted;

            ApplyAudioChannelMuteToController(applyMasterSetMuted: false);
            OnSfxMuteToggled?.Invoke(sfxMuted);
            if (masterChanged)
            {
                OnMuteChanged?.Invoke(_isMuted);
                OnMuteToggled?.Invoke(_isMuted);
            }
        }

        public void SetAutoSkipNullification(bool autoSkip)
        {
            _isAutoSkipNullification = autoSkip;
            if (_autoSkipNullToggle != null && _autoSkipNullToggle.isOn != autoSkip)
            {
                _autoSkipNullToggle.SetIsOnWithoutNotify(autoSkip);
            }
            RefreshAutoSkipNullVisuals();
            if (_menuAutoSkipLabel != null)
            {
                _menuAutoSkipLabel.text = _isAutoSkipNullification
                    ? "Tự Bỏ Chặn Mưu: Đang Bật"
                    : "Tự Bỏ Chặn Mưu: Đang Tắt";
            }
            OnAutoSkipNullificationToggled?.Invoke(autoSkip);
        }

        private void ApplyAudioChannelMuteToController(bool applyMasterSetMuted)
        {
            var audioCtrl = FindAnyObjectByType<CuuChauAudioController>();
            if (audioCtrl == null) return;

            if (applyMasterSetMuted)
            {
                audioCtrl.SetMuted(_isMuted);
            }
            else if (!_isMuted)
            {
                audioCtrl.SetMuted(false);
            }

            AudioSource[] sources = audioCtrl.GetComponentsInChildren<AudioSource>(includeInactive: true);
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource src = sources[i];
                if (src == null) continue;
                string srcName = src.gameObject.name;
                if (srcName.StartsWith("BGM_", StringComparison.OrdinalIgnoreCase))
                {
                    src.mute = _isBgmMuted;
                }
                else if (srcName.StartsWith("SFX_", StringComparison.OrdinalIgnoreCase))
                {
                    src.mute = _isSfxMuted;
                }
            }
        }

        private void RefreshAutoSkipNullVisuals()
        {
            if (_quickAutoSkipNullBg != null)
            {
                Sprite chipSprite = _catalog != null
                    ? (_catalog.chipPlaque9Slice != null ? _catalog.chipPlaque9Slice : _catalog.buttonSecondaryEbony9Slice)
                    : null;
                if (chipSprite != null)
                {
                    _quickAutoSkipNullBg.sprite = chipSprite;
                    _quickAutoSkipNullBg.type = Image.Type.Sliced;
                    _quickAutoSkipNullBg.pixelsPerUnitMultiplier = 1.85f;
                    _quickAutoSkipNullBg.color = _isAutoSkipNullification
                        ? new Color(1.00f, 0.84f, 0.66f, 1f)
                        : Color.white;
                }
                else
                {
                    _quickAutoSkipNullBg.color = _isAutoSkipNullification
                        ? new Color(0.42f, 0.22f, 0.12f, 0.96f)
                        : ObsidianPanelColor;
                }
            }
            if (_quickAutoSkipNullLabel != null)
            {
                _quickAutoSkipNullLabel.text = _isAutoSkipNullification
                    ? "Tự Bỏ Chặn Mưu: BẬT"
                    : "Tự Bỏ Chặn Mưu: TẮT";
                _quickAutoSkipNullLabel.color = _isAutoSkipNullification
                    ? CuuChauPalette.GoldIvoryText
                    : CuuChauPalette.MutedIvoryText;
            }
        }

        public void SetReducedMotion(bool reducedMotion)
        {
            _isReducedMotion = reducedMotion;
            if (_reducedMotionToggle != null && _reducedMotionToggle.isOn != reducedMotion)
            {
                _reducedMotionToggle.SetIsOnWithoutNotify(reducedMotion);
            }
            if (_fuseTimerBar != null)
            {
                _fuseTimerBar.SetReducedMotion(reducedMotion);
            }
            OnReducedMotionChanged?.Invoke(reducedMotion);
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = Time.unscaledDeltaTime;

            if (_fuseTimerBar != null)
            {
                _fuseTimerBar.TickTimer(dt);
            }

            UpdateDrawerSlide(dt);

            if (_logScrollPending && _logDrawerOpen && _logScrollRect != null)
            {
                _logScrollRect.verticalNormalizedPosition = 0f;
                _logScrollPending = false;
            }
        }

        private void UpdateDrawerSlide(float dt)
        {
            if (_logDrawerRect == null) return;
            float target = _logDrawerOpen ? 1f : 0f;
            if (_isReducedMotion)
            {
                _logDrawerSlide01 = target;
            }
            else
            {
                _logDrawerSlide01 = Mathf.MoveTowards(_logDrawerSlide01, target, dt * 6.5f);
            }

            float width = _logDrawerRect.rect.width > 1f ? _logDrawerRect.rect.width : 420f;
            float posX = Mathf.Lerp(width + 24f, -24f, Mathf.SmoothStep(0f, 1f, _logDrawerSlide01));
            _logDrawerRect.anchoredPosition = new Vector2(posX, -88f);

            if (_logDrawerGroup != null)
            {
                _logDrawerGroup.alpha = _logDrawerSlide01;
                _logDrawerGroup.blocksRaycasts = _logDrawerSlide01 > 0.05f;
                _logDrawerGroup.interactable = _logDrawerSlide01 > 0.5f;
            }
        }

        private void BuildTopHeaderAndSeals()
        {
            // Top-Left Header Plaque: "CỬU CHÂU ẨN KIẾM · Vòng X · Còn: A/B (Ẩn: C)"
            var headerGo = new GameObject("TopHeaderPlaque", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(_rootRect, false);
            var headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(0f, 1f);
            headerRt.pivot = new Vector2(0f, 1f);
            headerRt.anchoredPosition = new Vector2(44f, -24f);
            headerRt.sizeDelta = new Vector2(564f, 42f);
            var headerBg = headerGo.GetComponent<Image>();
            headerBg.color = HeaderBackdropColor;
            headerBg.raycastTarget = false;

            var headerTextGo = new GameObject("TopHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerTextGo.transform.SetParent(headerRt, false);
            StretchFull(headerTextGo.GetComponent<RectTransform>(), 12f, 4f);
            _topHeaderText = headerTextGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) _topHeaderText.font = _serifFont;
            _topHeaderText.fontSize = 19f;
            _topHeaderText.enableAutoSizing = true;
            _topHeaderText.fontSizeMin = 16f;
            _topHeaderText.fontSizeMax = 19.5f;
            _topHeaderText.fontStyle = FontStyles.Bold;
            _topHeaderText.color = CuuChauPalette.GoldIvoryText;
            _topHeaderText.alignment = TextAlignmentOptions.MidlineLeft;
            _topHeaderText.textWrappingMode = TextWrappingModes.NoWrap;
            _topHeaderText.overflowMode = TextOverflowModes.Truncate;
            _topHeaderText.text = "CỬU CHÂU ẨN KIẾM · Vòng 1 · Còn: 0/0 (Ẩn: 0)";
            _topHeaderText.raycastTarget = false;

            // Compact Top-Right Utility Cluster: [Rời Trận] (96px) + [Ký] (48px) + [Menu [+]] (104px) <= 264px, safe above Seat #6 at 960x600!
            _leaveMatchBtn = CreateQuickTopPillButton(
                "HUD_Quick_LeaveMatch",
                "Rời Trận",
                new Vector2(-204f, -28f),
                new Vector2(96f, 40f),
                () =>
                {
                    CloseMenuPopup();
                    OnReturnToHallRequested?.Invoke();
                },
                "Rời Khỏi Trận Đấu",
                "Thoát trận hiện tại để quay về Sảnh Chính (trận Máy sẽ hủy bàn; trận nhiều người Máy sẽ đánh hộ ghế bạn).",
                isDanger: true);

            _battleLogSealBtn = CreateSealButton(
                "HUD_Seal_BattleLog",
                _catalog != null ? _catalog.sealBattleLog : null,
                "Ký",
                new Vector2(-148f, -24f),
                ToggleBattleLogDrawer,
                "Nhật Ký Trận Đấu",
                "Mở/Đóng ngăn kéo lịch sử các nước đánh và kết quả phán xét gần nhất.");

            _menuBtn = CreateQuickTopPillButton(
                "HUD_Quick_Menu",
                "Menu [+]",
                new Vector2(-36f, -28f),
                new Vector2(104f, 40f),
                ToggleMenuPopup,
                "Bảng Điều Khiển Nhanh",
                "Mở Trọng Tài, Tự bỏ Chặn Mưu Kế, Cài Đặt âm lượng, Cẩm Nang & Luật Chơi hoặc Rời Trận về Sảnh.",
                isDanger: false);
            _menuBtnLabel = _menuBtn.GetComponentInChildren<TextMeshProUGUI>();
        }

        private Button CreateQuickTopPillButton(
            string name,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Action onClick,
            string tooltipTitle,
            string tooltipBody,
            bool isDanger = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_rootRect, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var bg = go.GetComponent<Image>();
            Sprite btnSprite = _catalog != null
                ? (isDanger ? _catalog.buttonDanger9Slice : _catalog.buttonSecondaryEbony9Slice)
                : null;
            if (btnSprite != null)
            {
                bg.sprite = btnSprite;
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = 1.85f;
                bg.color = Color.white;
            }
            else
            {
                bg.color = BronzeBorderColor;
                var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
                innerGo.transform.SetParent(rt, false);
                StretchFull(innerGo.GetComponent<RectTransform>(), 1.5f, 1.5f);
                var innerBg = innerGo.GetComponent<Image>();
                innerBg.color = isDanger ? new Color(0.56f, 0.14f, 0.12f, 0.96f) : ObsidianPanelColor;
                innerBg.raycastTarget = false;
            }

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(rt, false);
            StretchFull(textGo.GetComponent<RectTransform>(), 8f, 2f);
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) tmp.font = _sansFont;
            tmp.fontSize = 15.5f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12.5f;
            tmp.fontSizeMax = 16f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = CuuChauPalette.GoldIvoryText;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.text = label;
            tmp.raycastTarget = false;

            AttachHudTooltip(go, rt, tooltipTitle, "Phím tắt & Tra cứu", tooltipBody);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        private Button CreateSealButton(
            string name,
            Sprite sprite,
            string fallbackGlyph,
            Vector2 anchoredPos,
            Action onClick,
            string tooltipTitle,
            string tooltipBody)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_rootRect, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(48f, 48f);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = sprite != null ? Color.white : new Color(0.22f, 0.16f, 0.11f, 0.96f);

            if (sprite == null)
            {
                var glyphGo = new GameObject("FallbackSealGlyph", typeof(RectTransform), typeof(TextMeshProUGUI));
                glyphGo.transform.SetParent(rt, false);
                StretchFull(glyphGo.GetComponent<RectTransform>(), 2f, 2f);
                var tmp = glyphGo.GetComponent<TextMeshProUGUI>();
                if (_serifFont != null) tmp.font = _serifFont;
                tmp.fontSize = 16f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = CuuChauPalette.BronzeGoldText;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.text = fallbackGlyph;
                tmp.raycastTarget = false;
            }

            AttachHudTooltip(go, rt, tooltipTitle, "Điều khiển bàn đấu", tooltipBody);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        private void BuildCenterDrawAndDiscard()
        {
            var centerRoot = new GameObject("CenterPilesRoot", typeof(RectTransform));
            centerRoot.transform.SetParent(_rootRect, false);
            var centerRt = centerRoot.GetComponent<RectTransform>();
            centerRt.anchorMin = new Vector2(0.5f, 0.512f);
            centerRt.anchorMax = new Vector2(0.5f, 0.512f);
            centerRt.pivot = new Vector2(0.5f, 0.5f);
            centerRt.anchoredPosition = Vector2.zero;
            centerRt.sizeDelta = new Vector2(392f, 306f);

            // 1. FuseTimerBar anchored cleanly ABOVE Draw/Discard piles in the center!
            var fuseGo = new GameObject("FuseTimerBar", typeof(RectTransform), typeof(FuseTimerBar));
            fuseGo.transform.SetParent(centerRt, false);
            var fuseRt = fuseGo.GetComponent<RectTransform>();
            fuseRt.anchorMin = new Vector2(0.5f, 0.5f);
            fuseRt.anchorMax = new Vector2(0.5f, 0.5f);
            fuseRt.pivot = new Vector2(0.5f, 0.5f);
            fuseRt.anchoredPosition = new Vector2(0f, 120f);
            fuseRt.sizeDelta = new Vector2(384f, 64f);
            _fuseTimerBar = fuseGo.GetComponent<FuseTimerBar>();
            _fuseTimerBar.BuildHierarchyIfNeeded(_sansFont, _monoFont);

            // Wrap ONLY Draw & Discard visuals inside _centerCardsGroup so FuseTimerBar stays visible above!
            var cardsGroupGo = new GameObject("CenterCardsGroup", typeof(RectTransform), typeof(CanvasGroup));
            cardsGroupGo.transform.SetParent(centerRt, false);
            var cardsGroupRt = cardsGroupGo.GetComponent<RectTransform>();
            StretchFull(cardsGroupRt, 0f, 0f);
            _centerCardsGroup = cardsGroupGo.GetComponent<CanvasGroup>();
            _centerCardsGroup.alpha = _centerPilesVisible ? 1f : 0f;
            _centerCardsGroup.blocksRaycasts = _centerPilesVisible;
            _centerCardsGroup.interactable = _centerPilesVisible;

            // 2. Draw Pile (Left, 136x188px)
            var drawGo = new GameObject("Center_DrawPile", typeof(RectTransform), typeof(Image));
            drawGo.transform.SetParent(cardsGroupRt, false);
            _drawPileRect = drawGo.GetComponent<RectTransform>();
            _drawPileRect.anchorMin = new Vector2(0.5f, 0.5f);
            _drawPileRect.anchorMax = new Vector2(0.5f, 0.5f);
            _drawPileRect.anchoredPosition = new Vector2(-92f, -14f);
            _drawPileRect.sizeDelta = new Vector2(136f, 188f);
            _drawPileBackImage = drawGo.GetComponent<Image>();
            _drawPileBackImage.sprite = _catalog != null ? _catalog.cardBackCuuChau : null;
            _drawPileBackImage.preserveAspect = true;
            _drawPileBackImage.color = _drawPileBackImage.sprite != null ? Color.white : new Color(0.14f, 0.16f, 0.24f, 0.95f);
            _drawPileBackImage.raycastTarget = false;

            var drawBadgeGo = new GameObject("DrawPileCountBadge", typeof(RectTransform), typeof(Image));
            drawBadgeGo.transform.SetParent(cardsGroupRt, false);
            var drawBadgeRt = drawBadgeGo.GetComponent<RectTransform>();
            drawBadgeRt.anchorMin = new Vector2(0.5f, 0.5f);
            drawBadgeRt.anchorMax = new Vector2(0.5f, 0.5f);
            drawBadgeRt.anchoredPosition = new Vector2(-92f, -124f);
            drawBadgeRt.sizeDelta = new Vector2(132f, 28f);
            ApplyChipPlaqueStyle(drawBadgeGo.GetComponent<Image>(), ObsidianPanelColor);

            var drawCountGo = new GameObject("DrawPileCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            drawCountGo.transform.SetParent(drawBadgeRt, false);
            StretchFull(drawCountGo.GetComponent<RectTransform>(), 6f, 0f);
            _drawPileCountText = drawCountGo.GetComponent<TextMeshProUGUI>();
            if (_monoFont != null) _drawPileCountText.font = _monoFont;
            else if (_sansFont != null) _drawPileCountText.font = _sansFont;
            _drawPileCountText.fontSize = 16f;
            _drawPileCountText.fontStyle = FontStyles.Bold;
            _drawPileCountText.color = CuuChauPalette.GoldIvoryText;
            _drawPileCountText.alignment = TextAlignmentOptions.Center;
            _drawPileCountText.text = "Rút: 0";
            _drawPileCountText.raycastTarget = false;

            // 3. Discard Card Slot (Right, 136x188px — Top-Left Rank/Suit + Dark Ink Title on Xuan Parchment + Tooltip!)
            var discardGo = new GameObject("DiscardCardSlot", typeof(RectTransform), typeof(Image));
            discardGo.transform.SetParent(cardsGroupRt, false);
            _discardCardRect = discardGo.GetComponent<RectTransform>();
            _discardCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            _discardCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            _discardCardRect.anchoredPosition = new Vector2(92f, -14f);
            _discardCardRect.sizeDelta = new Vector2(136f, 188f);
            _discardFrameImage = discardGo.GetComponent<Image>();
            _discardFrameImage.sprite = _catalog != null ? _catalog.cardFrame9Slice : null;
            _discardFrameImage.type = _discardFrameImage.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            _discardFrameImage.pixelsPerUnitMultiplier = 1.85f;
            _discardFrameImage.color = _discardFrameImage.sprite != null ? Color.white : CuuChauPalette.XuanParchment;
            _discardFrameImage.raycastTarget = true;

            var discardHover = discardGo.AddComponent<HudHoverRelay>();
            discardHover.OnEntered = ShowDiscardCardTooltip;
            discardHover.OnExited = HideHudTooltip;

            // 1px bronze inner frame + dark art backdrop + illustration window (centered at y = -15f)
            var artBorderGo = new GameObject("DiscardArtBorder", typeof(RectTransform), typeof(Image));
            artBorderGo.transform.SetParent(_discardCardRect, false);
            var artBorderRt = artBorderGo.GetComponent<RectTransform>();
            artBorderRt.anchorMin = new Vector2(0.5f, 0.5f);
            artBorderRt.anchorMax = new Vector2(0.5f, 0.5f);
            artBorderRt.anchoredPosition = new Vector2(0f, -15f);
            artBorderRt.sizeDelta = new Vector2(106f, 104f);
            _discardArtBorderImage = artBorderGo.GetComponent<Image>();
            _discardArtBorderImage.color = CuuChauPalette.AntiqueBronzeMuted;
            _discardArtBorderImage.raycastTarget = false;

            var artBackdropGo = new GameObject("DiscardArtBackdrop", typeof(RectTransform), typeof(Image));
            artBackdropGo.transform.SetParent(_discardCardRect, false);
            var artBackdropRt = artBackdropGo.GetComponent<RectTransform>();
            artBackdropRt.anchorMin = new Vector2(0.5f, 0.5f);
            artBackdropRt.anchorMax = new Vector2(0.5f, 0.5f);
            artBackdropRt.anchoredPosition = new Vector2(0f, -15f);
            artBackdropRt.sizeDelta = new Vector2(104f, 102f);
            _discardArtBackdropImage = artBackdropGo.GetComponent<Image>();
            _discardArtBackdropImage.color = new Color(0.06f, 0.05f, 0.045f, 1f);
            _discardArtBackdropImage.raycastTarget = false;

            var artGo = new GameObject("DiscardCardArt", typeof(RectTransform), typeof(Image));
            artGo.transform.SetParent(_discardCardRect, false);
            var artRt = artGo.GetComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0.5f, 0.5f);
            artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, -15f);
            artRt.sizeDelta = new Vector2(104f, 102f);
            _discardArtImage = artGo.GetComponent<Image>();
            _discardArtImage.preserveAspect = false;
            _discardArtImage.raycastTarget = false;

            // Top-left dark obsidian Rank+Suit pill (-40f, 65f), (24f, 34f)
            var pipBgGo = new GameObject("DiscardPipBg", typeof(RectTransform), typeof(Image));
            pipBgGo.transform.SetParent(_discardCardRect, false);
            var pipBgRt = pipBgGo.GetComponent<RectTransform>();
            pipBgRt.anchorMin = new Vector2(0.5f, 0.5f);
            pipBgRt.anchorMax = new Vector2(0.5f, 0.5f);
            pipBgRt.anchoredPosition = new Vector2(-40f, 65f);
            pipBgRt.sizeDelta = new Vector2(24f, 34f);
            _discardPipBgImage = pipBgGo.GetComponent<Image>();
            _discardPipBgImage.color = CuuChauPalette.ObsidianRankPill;
            _discardPipBgImage.raycastTarget = false;

            var rankGo = new GameObject("DiscardRank", typeof(RectTransform), typeof(TextMeshProUGUI));
            rankGo.transform.SetParent(pipBgRt, false);
            var rankRt = rankGo.GetComponent<RectTransform>();
            rankRt.anchorMin = new Vector2(0f, 0.44f);
            rankRt.anchorMax = new Vector2(1f, 1f);
            rankRt.offsetMin = Vector2.zero;
            rankRt.offsetMax = Vector2.zero;
            _discardRankText = rankGo.GetComponent<TextMeshProUGUI>();
            if (_monoFont != null) _discardRankText.font = _monoFont;
            _discardRankText.fontSize = 15.5f;
            _discardRankText.enableAutoSizing = true;
            _discardRankText.fontSizeMin = 12f;
            _discardRankText.fontSizeMax = 15.5f;
            _discardRankText.fontStyle = FontStyles.Bold;
            _discardRankText.color = CuuChauPalette.SuitBlackOnDark;
            _discardRankText.alignment = TextAlignmentOptions.Center;
            _discardRankText.raycastTarget = false;

            var suitGo = new GameObject("DiscardSuit", typeof(RectTransform), typeof(Image));
            suitGo.transform.SetParent(pipBgRt, false);
            var suitRt = suitGo.GetComponent<RectTransform>();
            suitRt.anchorMin = new Vector2(0.5f, 0.24f);
            suitRt.anchorMax = new Vector2(0.5f, 0.24f);
            suitRt.sizeDelta = new Vector2(13f, 13f);
            _discardSuitImage = suitGo.GetComponent<Image>();
            _discardSuitImage.preserveAspect = true;
            _discardSuitImage.raycastTarget = false;

            // Top Header Title in dark obsidian ink (#1A120B) on bright Xuan parchment — full legible name!
            var titleGo = new GameObject("DiscardTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(_discardCardRect, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(13f, 65f);
            titleRt.sizeDelta = new Vector2(78f, 34f);
            _discardTitleText = titleGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) _discardTitleText.font = _serifFont;
            _discardTitleText.fontSize = 14.5f;
            _discardTitleText.enableAutoSizing = true;
            _discardTitleText.fontSizeMin = 11f;
            _discardTitleText.fontSizeMax = 14.5f;
            _discardTitleText.lineSpacing = -6f;
            _discardTitleText.fontStyle = FontStyles.Normal;
            _discardTitleText.color = CuuChauPalette.ObsidianInk;
            _discardTitleText.alignment = TextAlignmentOptions.MidlineLeft;
            _discardTitleText.textWrappingMode = TextWrappingModes.Normal;
            _discardTitleText.overflowMode = TextOverflowModes.Truncate;
            _discardTitleText.raycastTarget = false;

            var emptyGo = new GameObject("DiscardEmptyLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            emptyGo.transform.SetParent(_discardCardRect, false);
            StretchFull(emptyGo.GetComponent<RectTransform>(), 10f, 10f);
            _discardEmptyText = emptyGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) _discardEmptyText.font = _sansFont;
            _discardEmptyText.fontSize = 16f;
            _discardEmptyText.fontStyle = FontStyles.Bold;
            _discardEmptyText.color = new Color(0.84f, 0.78f, 0.66f, 0.90f);
            _discardEmptyText.alignment = TextAlignmentOptions.Center;
            _discardEmptyText.text = "Chồng Bỏ\nTrống";
            _discardEmptyText.raycastTarget = false;

            var discardBadgeGo = new GameObject("DiscardCountBadge", typeof(RectTransform), typeof(Image));
            discardBadgeGo.transform.SetParent(cardsGroupRt, false);
            var discardBadgeRt = discardBadgeGo.GetComponent<RectTransform>();
            discardBadgeRt.anchorMin = new Vector2(0.5f, 0.5f);
            discardBadgeRt.anchorMax = new Vector2(0.5f, 0.5f);
            discardBadgeRt.anchoredPosition = new Vector2(92f, -124f);
            discardBadgeRt.sizeDelta = new Vector2(132f, 28f);
            ApplyChipPlaqueStyle(discardBadgeGo.GetComponent<Image>(), ObsidianPanelColor);

            var discardCountGo = new GameObject("DiscardPileCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            discardCountGo.transform.SetParent(discardBadgeRt, false);
            StretchFull(discardCountGo.GetComponent<RectTransform>(), 6f, 0f);
            _discardCountText = discardCountGo.GetComponent<TextMeshProUGUI>();
            if (_monoFont != null) _discardCountText.font = _monoFont;
            else if (_sansFont != null) _discardCountText.font = _sansFont;
            _discardCountText.fontSize = 16f;
            _discardCountText.fontStyle = FontStyles.Bold;
            _discardCountText.color = CuuChauPalette.GoldIvoryText;
            _discardCountText.alignment = TextAlignmentOptions.Center;
            _discardCountText.text = "Bỏ: 0";
            _discardCountText.raycastTarget = false;
        }

        private void BindDiscardTop(CardInstanceDto top)
        {
            _boundDiscardTop = (top != null && !string.IsNullOrEmpty(top.CardKey)) ? top : null;
            bool hasTop = _boundDiscardTop != null;

            if (_discardEmptyText != null) _discardEmptyText.enabled = !hasTop;
            if (_discardArtBorderImage != null) _discardArtBorderImage.enabled = hasTop;
            if (_discardArtBackdropImage != null) _discardArtBackdropImage.enabled = hasTop;
            if (_discardArtImage != null) _discardArtImage.enabled = hasTop;
            if (_discardPipBgImage != null) _discardPipBgImage.enabled = hasTop;
            if (_discardSuitImage != null) _discardSuitImage.enabled = hasTop;
            if (_discardRankText != null) _discardRankText.enabled = hasTop;
            if (_discardTitleText != null) _discardTitleText.enabled = hasTop;

            if (!hasTop)
            {
                if (_discardFrameImage != null)
                {
                    _discardFrameImage.color = new Color(0.24f, 0.20f, 0.16f, 0.62f);
                }
                return;
            }

            if (_discardFrameImage != null) _discardFrameImage.color = Color.white;

            if (_discardArtImage != null && _catalog != null)
            {
                Sprite art = _catalog.FindCardArt(top.CardKey);
                _discardArtImage.sprite = art;
                _discardArtImage.enabled = art != null;
            }

            Color suitAndRankColor = CuuChauPalette.GetSuitOnDarkColor(top.Suit);

            if (_discardSuitImage != null && _catalog != null)
            {
                Sprite suit = _catalog.GetSuitSprite(top.Suit);
                _discardSuitImage.sprite = suit;
                _discardSuitImage.color = suitAndRankColor;
                _discardSuitImage.enabled = suit != null;
            }

            if (_discardRankText != null)
            {
                _discardRankText.text = string.IsNullOrEmpty(top.Rank)
                    ? string.Empty
                    : EquipmentSlotGrid.FormatCardRank(top.Rank);
                _discardRankText.color = suitAndRankColor;
            }

            if (_discardTitleText != null)
            {
                CardLoreInfo lore = CuuChauLoreLookup.GetCardInfo(top.CardKey);
                string title = !string.IsNullOrEmpty(lore.NameVi) && !string.Equals(lore.NameVi, top.CardKey, StringComparison.OrdinalIgnoreCase)
                    ? lore.NameVi
                    : (!string.IsNullOrEmpty(top.NameVi) ? top.NameVi : EquipmentSlotGrid.ResolveDisplayName(top.CardKey, top.CardKey));
                _discardTitleText.text = title;
                _discardTitleText.color = CuuChauPalette.ObsidianInk;
            }
        }

        private void ShowDiscardCardTooltip()
        {
            if (_boundDiscardTop == null || string.IsNullOrEmpty(_boundDiscardTop.CardKey)) return;

            CardLoreInfo lore = CuuChauLoreLookup.GetCardInfo(_boundDiscardTop.CardKey);
            string title = !string.IsNullOrEmpty(lore.NameVi) ? lore.NameVi : _boundDiscardTop.NameVi;
            string rankStr = EquipmentSlotGrid.FormatCardRank(_boundDiscardTop.Rank);
            string suitVi = FormatSuitVi(_boundDiscardTop.Suit);
            string subtitle = $"Lá Vừa Đánh · {lore.CategoryVi} · {rankStr} {suitVi}";
            string body = lore.EffectVi;

            ShowHudTooltipNear(_discardCardRect, title, subtitle, body, new Vector2(260f, 20f));
        }

        private void AttachHudTooltip(GameObject target, RectTransform anchorRect, string title, string subtitle, string body)
        {
            var relay = target.AddComponent<HudHoverRelay>();
            relay.OnEntered = () => ShowHudTooltipNear(anchorRect, title, subtitle, body, new Vector2(-220f, -120f));
            relay.OnExited = HideHudTooltip;
        }

        private void ShowHudTooltipNear(RectTransform anchorRect, string title, string subtitle, string body, Vector2 offset)
        {
            if (_cachedTooltip == null)
            {
                _cachedTooltip = FindAnyObjectByType<SilkScrollTooltipView>(FindObjectsInactive.Include);
            }
            if (_cachedTooltip == null || anchorRect == null) return;

            RectTransform clampContainer = _cachedTooltip.transform.parent as RectTransform;
            if (clampContainer == null) return;

            Vector3 local3 = clampContainer.InverseTransformPoint(anchorRect.position);
            _cachedTooltip.ShowTooltip(title, subtitle, body, new Vector2(local3.x + offset.x, local3.y + offset.y), clampContainer);
            _showingHudTooltip = true;
        }

        private void HideHudTooltip()
        {
            if (!_showingHudTooltip) return;
            _showingHudTooltip = false;
            if (_cachedTooltip != null)
            {
                _cachedTooltip.Hide();
            }
        }

        private static string FormatSuitVi(string suit)
        {
            if (string.IsNullOrWhiteSpace(suit)) return string.Empty;
            return suit.Trim().ToUpperInvariant() switch
            {
                "SPADE" => "Chất Bích",
                "CLUB" => "Chất Chuồn",
                "HEART" => "Chất Cơ",
                "DIAMOND" => "Chất Rô",
                _ => suit,
            };
        }

        private void BuildBottomRightActionBar()
        {
            // Compact dock: 372x132px (< 260px tall — NEVER collides with Seat #7 in 8P!)
            var dockGo = new GameObject("BottomRightActionDock", typeof(RectTransform));
            dockGo.transform.SetParent(_rootRect, false);
            var dockRt = dockGo.GetComponent<RectTransform>();
            dockRt.anchorMin = new Vector2(1f, 0f);
            dockRt.anchorMax = new Vector2(1f, 0f);
            dockRt.pivot = new Vector2(1f, 0f);
            dockRt.anchoredPosition = new Vector2(-34f, 24f);
            dockRt.sizeDelta = new Vector2(372f, 132f);

            // 1. Quick Auto-Skip Nullification Chip ("Tự Bỏ Hóa Giải: TẮT/BẬT")
            var autoSkipGo = new GameObject("QuickAutoSkipNullChip", typeof(RectTransform), typeof(Image), typeof(Button));
            autoSkipGo.transform.SetParent(dockRt, false);
            var autoSkipRt = autoSkipGo.GetComponent<RectTransform>();
            autoSkipRt.anchorMin = new Vector2(0f, 1f);
            autoSkipRt.anchorMax = new Vector2(0f, 1f);
            autoSkipRt.pivot = new Vector2(0f, 1f);
            autoSkipRt.anchoredPosition = Vector2.zero;
            autoSkipRt.sizeDelta = new Vector2(190f, 40f);
            _quickAutoSkipNullBg = autoSkipGo.GetComponent<Image>();
            _quickAutoSkipNullBg.color = ObsidianPanelColor;
            _quickAutoSkipNullBtn = autoSkipGo.GetComponent<Button>();
            _quickAutoSkipNullBtn.targetGraphic = _quickAutoSkipNullBg;
            _quickAutoSkipNullBtn.onClick.AddListener(() => SetAutoSkipNullification(!_isAutoSkipNullification));

            var autoSkipTextGo = new GameObject("AutoSkipLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            autoSkipTextGo.transform.SetParent(autoSkipRt, false);
            StretchFull(autoSkipTextGo.GetComponent<RectTransform>(), 8f, 2f);
            _quickAutoSkipNullLabel = autoSkipTextGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) _quickAutoSkipNullLabel.font = _sansFont;
            _quickAutoSkipNullLabel.fontSize = 16f;
            _quickAutoSkipNullLabel.enableAutoSizing = true;
            _quickAutoSkipNullLabel.fontSizeMin = 13.5f;
            _quickAutoSkipNullLabel.fontSizeMax = 16f;
            _quickAutoSkipNullLabel.fontStyle = FontStyles.Bold;
            _quickAutoSkipNullLabel.alignment = TextAlignmentOptions.Center;
            _quickAutoSkipNullLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _quickAutoSkipNullLabel.overflowMode = TextOverflowModes.Truncate;
            _quickAutoSkipNullLabel.raycastTarget = false;
            RefreshAutoSkipNullVisuals();

            // 2. Secondary Skip / Skill Button (styled with buttonSecondaryEbony9Slice)
            var skipGo = new GameObject("SecondarySkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(dockRt, false);
            var skipRt = skipGo.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 1f);
            skipRt.anchorMax = new Vector2(1f, 1f);
            skipRt.pivot = new Vector2(1f, 1f);
            skipRt.anchoredPosition = Vector2.zero;
            skipRt.sizeDelta = new Vector2(174f, 40f);
            _secondarySkipBg = skipGo.GetComponent<Image>();
            ApplySecondaryButtonStyle(_secondarySkipBg);
            _secondarySkipBtn = skipGo.GetComponent<Button>();
            _secondarySkipBtn.targetGraphic = _secondarySkipBg;
            _secondarySkipBtn.onClick.AddListener(() => _secondarySkipCallback?.Invoke());

            var skipTextGo = new GameObject("SkipLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            skipTextGo.transform.SetParent(skipRt, false);
            StretchFull(skipTextGo.GetComponent<RectTransform>(), 8f, 2f);
            _secondarySkipLabel = skipTextGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) _secondarySkipLabel.font = _sansFont;
            _secondarySkipLabel.fontSize = 16f;
            _secondarySkipLabel.enableAutoSizing = true;
            _secondarySkipLabel.fontSizeMin = 13.5f;
            _secondarySkipLabel.fontSizeMax = 16f;
            _secondarySkipLabel.fontStyle = FontStyles.Bold;
            _secondarySkipLabel.color = CuuChauPalette.GoldIvoryText;
            _secondarySkipLabel.alignment = TextAlignmentOptions.Center;
            _secondarySkipLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _secondarySkipLabel.overflowMode = TextOverflowModes.Truncate;
            _secondarySkipLabel.text = "Bỏ qua";
            _secondarySkipLabel.raycastTarget = false;
            skipGo.SetActive(false);

            // 3. Primary Action Plaque (82px tall)
            var primaryGo = new GameObject("Primary_Action_Plaque", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            primaryGo.transform.SetParent(dockRt, false);
            var primaryRt = primaryGo.GetComponent<RectTransform>();
            primaryRt.anchorMin = new Vector2(0f, 0f);
            primaryRt.anchorMax = new Vector2(1f, 0f);
            primaryRt.pivot = new Vector2(0.5f, 0f);
            primaryRt.anchoredPosition = Vector2.zero;
            primaryRt.sizeDelta = new Vector2(0f, 82f);

            _primaryActionImage = primaryGo.GetComponent<Image>();
            _primaryActionImage.sprite = _catalog != null ? _catalog.actionButtonPrimary9Slice : null;
            _primaryActionImage.type = _primaryActionImage.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            _primaryActionImage.color = _primaryActionImage.sprite != null ? Color.white : CuuChauPalette.CinnabarPrimary;

            _primaryActionGroup = primaryGo.GetComponent<CanvasGroup>();
            _primaryActionBtn = primaryGo.GetComponent<Button>();
            _primaryActionBtn.targetGraphic = _primaryActionImage;
            _primaryActionBtn.onClick.AddListener(() => _primaryActionCallback?.Invoke());

            var ctaTextGo = new GameObject("CTA_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            ctaTextGo.transform.SetParent(primaryRt, false);
            StretchFull(ctaTextGo.GetComponent<RectTransform>(), 18f, 6f);
            _primaryActionLabel = ctaTextGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) _primaryActionLabel.font = _serifFont;
            _primaryActionLabel.fontSize = 19.5f;
            _primaryActionLabel.enableAutoSizing = true;
            _primaryActionLabel.fontSizeMin = 16f;
            _primaryActionLabel.fontSizeMax = 19.5f;
            _primaryActionLabel.fontStyle = FontStyles.Bold;
            _primaryActionLabel.color = CuuChauPalette.GoldIvoryText;
            _primaryActionLabel.alignment = TextAlignmentOptions.Center;
            _primaryActionLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _primaryActionLabel.overflowMode = TextOverflowModes.Truncate;
            _primaryActionLabel.text = "Kết Thúc Lượt";
            _primaryActionLabel.raycastTarget = false;
        }

        private void ApplyChipPlaqueStyle(Image img, Color fallbackColor)
        {
            if (img == null) return;
            Sprite chipSprite = _catalog != null ? _catalog.chipPlaque9Slice : null;
            if (chipSprite != null)
            {
                img.sprite = chipSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.85f;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        private void ApplySecondaryButtonStyle(Image img)
        {
            if (img == null) return;
            Sprite ebonySprite = _catalog != null
                ? (_catalog.buttonSecondaryEbony9Slice != null ? _catalog.buttonSecondaryEbony9Slice : _catalog.chipPlaque9Slice)
                : null;
            if (ebonySprite != null)
            {
                img.sprite = ebonySprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.85f;
                img.color = Color.white;
            }
            else
            {
                img.color = ObsidianPanelColor;
            }
        }

        private void BuildBattleLogDrawer()
        {
            var drawerGo = new GameObject("BattleLogDrawer", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            drawerGo.transform.SetParent(_rootRect, false);
            _logDrawerRect = drawerGo.GetComponent<RectTransform>();
            _logDrawerRect.anchorMin = new Vector2(1f, 1f);
            _logDrawerRect.anchorMax = new Vector2(1f, 1f);
            _logDrawerRect.pivot = new Vector2(1f, 1f);
            _logDrawerRect.anchoredPosition = new Vector2(450f, -88f);
            _logDrawerRect.sizeDelta = new Vector2(420f, 520f);

            var borderImg = drawerGo.GetComponent<Image>();
            borderImg.color = BronzeBorderColor;
            _logDrawerGroup = drawerGo.GetComponent<CanvasGroup>();
            _logDrawerGroup.alpha = 0f;
            _logDrawerGroup.blocksRaycasts = false;
            _logDrawerGroup.interactable = false;

            var innerGo = new GameObject("DrawerInner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(_logDrawerRect, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            StretchFull(innerRt, 2f, 2f);
            innerGo.GetComponent<Image>().color = ObsidianPanelColor;

            var titleGo = new GameObject("DrawerTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(innerRt, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(0.68f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.anchoredPosition = new Vector2(16f, -14f);
            titleRt.sizeDelta = new Vector2(0f, 36f);
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) titleTmp.font = _serifFont;
            titleTmp.fontSize = 19f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = CuuChauPalette.GoldIvoryText;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.text = "Nhật Ký Trận Đấu";

            var closeBtn = CreateTextButton("CloseDrawerBtn", innerRt, "Đóng Nhật Ký", 16f, () =>
            {
                _logDrawerOpen = false;
            });
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-12f, -12f);
            closeRt.sizeDelta = new Vector2(142f, 36f);

            var scrollGo = new GameObject("LogScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(innerRt, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(12f, 14f);
            scrollRt.offsetMax = new Vector2(-12f, -58f);
            scrollGo.GetComponent<Image>().color = new Color(0.03f, 0.025f, 0.02f, 0.76f);

            var contentGo = new GameObject("LogContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);
            _logContentRect = contentGo.GetComponent<RectTransform>();
            _logContentRect.anchorMin = new Vector2(0f, 1f);
            _logContentRect.anchorMax = new Vector2(1f, 1f);
            _logContentRect.pivot = new Vector2(0.5f, 1f);
            _logContentRect.anchoredPosition = Vector2.zero;
            _logContentRect.sizeDelta = new Vector2(0f, 0f);

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _logScrollRect = scrollGo.GetComponent<ScrollRect>();
            _logScrollRect.viewport = scrollRt;
            _logScrollRect.content = _logContentRect;
            _logScrollRect.horizontal = false;
            _logScrollRect.vertical = true;
            _logScrollRect.scrollSensitivity = 28f;
        }

        private void PushLogLineToRingBuffer(string text)
        {
            if (_logContentRect == null) return;

            for (int i = 0; i < _logLineViews.Count; i++)
            {
                TextMeshProUGUI pooled = _logLineViews[i];
                if (pooled != null && !pooled.gameObject.activeSelf)
                {
                    pooled.text = text;
                    pooled.gameObject.SetActive(true);
                    pooled.transform.SetAsLastSibling();
                    return;
                }
            }

            if (_logLineViews.Count < MaxLogRingBufferSize)
            {
                var lineGo = new GameObject($"LogLine_{_logLineViews.Count}", typeof(RectTransform), typeof(TextMeshProUGUI));
                lineGo.transform.SetParent(_logContentRect, false);

                var tmp = lineGo.GetComponent<TextMeshProUGUI>();
                if (_sansFont != null) tmp.font = _sansFont;
                tmp.fontSize = 16f;
                tmp.color = CuuChauPalette.GoldIvoryText;
                tmp.alignment = TextAlignmentOptions.TopLeft;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.text = text;
                tmp.raycastTarget = false;

                _logLineViews.Add(tmp);
                return;
            }

            int idx = _logRingCursor % _logLineViews.Count;
            _logRingCursor = (_logRingCursor + 1) % _logLineViews.Count;
            TextMeshProUGUI recycled = _logLineViews[idx];
            if (recycled != null)
            {
                recycled.text = text;
                recycled.gameObject.SetActive(true);
                recycled.transform.SetAsLastSibling();
            }
        }

        private void BuildSettingsModal()
        {
            _settingsModalObj = new GameObject("SettingsModal", typeof(RectTransform), typeof(Image));
            _settingsModalObj.transform.SetParent(_rootRect, false);
            var backdropRt = _settingsModalObj.GetComponent<RectTransform>();
            StretchFull(backdropRt, 0f, 0f);
            var backdropImg = _settingsModalObj.GetComponent<Image>();
            backdropImg.color = new Color(0.02f, 0.015f, 0.015f, 0.72f);

            var panelGo = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(backdropRt, false);
            var panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(516f, 476f);
            panelGo.GetComponent<Image>().color = BronzeBorderColor;

            var innerGo = new GameObject("SettingsInner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(panelRt, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            StretchFull(innerRt, 2f, 2f);
            innerGo.GetComponent<Image>().color = ObsidianPanelColor;

            var titleGo = new GameObject("SettingsTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(innerRt, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -18f);
            titleRt.sizeDelta = new Vector2(-36f, 36f);
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) titleTmp.font = _serifFont;
            titleTmp.fontSize = 21f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = CuuChauPalette.GoldIvoryText;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.text = "Cài Đặt Âm Thanh & Tiện Ích";

            _bgmMuteToggle = CreateOptionToggle(
                "BgmMuteToggle",
                innerRt,
                "Tắt nhạc nền (BGM)",
                new Vector2(0f, 128f),
                SetBgmMuted);

            _sfxMuteToggle = CreateOptionToggle(
                "SfxMuteToggle",
                innerRt,
                "Tắt hiệu ứng âm thanh (SFX)",
                new Vector2(0f, 78f),
                SetSfxMuted);

            _autoSkipNullToggle = CreateOptionToggle(
                "AutoSkipNullToggle",
                innerRt,
                "Tự bỏ Chặn Mưu Kế",
                new Vector2(0f, 28f),
                SetAutoSkipNullification);

            _reducedMotionToggle = CreateOptionToggle(
                "ReducedMotionToggle",
                innerRt,
                "Giảm chuyển động (Tắt rung bàn & xoay vòng ngắm)",
                new Vector2(0f, -22f),
                SetReducedMotion);

            var refBtn = CreateTextButton("OpenRefereeBtn", innerRt, "Bảng Trọng Tài (F2)", 16f, () =>
            {
                _settingsModalObj.SetActive(false);
                RequestOpenReferee();
            });
            var refRt = refBtn.GetComponent<RectTransform>();
            refRt.anchorMin = new Vector2(0.5f, 0.5f);
            refRt.anchorMax = new Vector2(0.5f, 0.5f);
            refRt.anchoredPosition = new Vector2(-114f, -92f);
            refRt.sizeDelta = new Vector2(216f, 44f);

            var bookBtn = CreateTextButton("OpenHandbookBtn", innerRt, "Sổ Tay Cửu Châu (Tab)", 16f, () =>
            {
                _settingsModalObj.SetActive(false);
                RequestOpenHandbook();
            });
            var bookRt = bookBtn.GetComponent<RectTransform>();
            bookRt.anchorMin = new Vector2(0.5f, 0.5f);
            bookRt.anchorMax = new Vector2(0.5f, 0.5f);
            bookRt.anchoredPosition = new Vector2(114f, -92f);
            bookRt.sizeDelta = new Vector2(216f, 44f);

            var closeBtn = CreateTextButton("CloseSettingsBtn", innerRt, "Đóng Cài Đặt", 16f, () =>
            {
                _settingsModalObj.SetActive(false);
            });
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0.5f, 0f);
            closeRt.anchorMax = new Vector2(0.5f, 0f);
            closeRt.pivot = new Vector2(0.5f, 0f);
            closeRt.anchoredPosition = new Vector2(0f, 18f);
            closeRt.sizeDelta = new Vector2(196f, 44f);

            _settingsModalObj.SetActive(false);
        }

        private Toggle CreateOptionToggle(string name, Transform parent, string labelText, Vector2 pos, Action<bool> onChanged)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(448f, 44f);

            var boxGo = new GameObject("CheckBoxBg", typeof(RectTransform), typeof(Image));
            boxGo.transform.SetParent(rt, false);
            var boxRt = boxGo.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0f, 0.5f);
            boxRt.anchorMax = new Vector2(0f, 0.5f);
            boxRt.pivot = new Vector2(0f, 0.5f);
            boxRt.anchoredPosition = Vector2.zero;
            boxRt.sizeDelta = new Vector2(28f, 28f);
            var boxImg = boxGo.GetComponent<Image>();
            boxImg.color = new Color(0.16f, 0.14f, 0.11f, 1f);

            var checkGo = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            checkGo.transform.SetParent(boxRt, false);
            StretchFull(checkGo.GetComponent<RectTransform>(), 5f, 5f);
            var checkImg = checkGo.GetComponent<Image>();
            checkImg.color = new Color(0.88f, 0.70f, 0.32f, 1f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(rt, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(40f, 0f);
            labelRt.offsetMax = Vector2.zero;
            var tmp = labelGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) tmp.font = _sansFont;
            tmp.fontSize = 16f;
            tmp.color = CuuChauPalette.GoldIvoryText;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.text = labelText;

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = boxImg;
            toggle.graphic = checkImg;
            toggle.isOn = false;
            toggle.onValueChanged.AddListener(val => onChanged?.Invoke(val));
            return toggle;
        }

        private Button CreateTextButton(string name, Transform parent, string label, float fontSize, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            ApplySecondaryButtonStyle(bg);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            StretchFull(textGo.GetComponent<RectTransform>(), 8f, 2f);
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) tmp.font = _sansFont;
            tmp.fontSize = Mathf.Max(16f, fontSize);
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = CuuChauPalette.GoldIvoryText;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = label;
            tmp.raycastTarget = false;

            return btn;
        }

        private void RequestOpenReferee()
        {
            OnOpenRefereeRequested?.Invoke();
            OnRefereeRequested?.Invoke();
        }

        private void RequestOpenHandbook()
        {
            OnOpenHandbookRequested?.Invoke();
            OnHandbookRequested?.Invoke();
        }

        private void ToggleBattleLogDrawer()
        {
            _logDrawerOpen = !_logDrawerOpen;
            if (_logDrawerOpen)
            {
                _logScrollPending = true;
            }
        }

        private void ToggleSettingsModal()
        {
            if (_menuPopupObj != null) _menuPopupObj.SetActive(false);
            UpdateMenuButtonLabel(false);

            if (OnOpenSettingsRequested != null)
            {
                OnOpenSettingsRequested.Invoke();
                return;
            }
            if (_settingsModalObj != null)
            {
                _settingsModalObj.SetActive(!_settingsModalObj.activeSelf);
            }
        }

        private void BuildMenuPopup()
        {
            var popupOuter = new GameObject("HudMenuPopup", typeof(RectTransform), typeof(Image));
            popupOuter.transform.SetParent(_rootRect, false);
            var popRt = popupOuter.GetComponent<RectTransform>();
            popRt.anchorMin = new Vector2(1f, 1f);
            popRt.anchorMax = new Vector2(1f, 1f);
            popRt.pivot = new Vector2(1f, 1f);
            popRt.anchoredPosition = new Vector2(-36f, -74f);
            popRt.sizeDelta = new Vector2(268f, 212f);
            popupOuter.GetComponent<Image>().color = BronzeBorderColor;

            var innerGo = new GameObject("MenuInner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(popRt, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            StretchFull(innerRt, 1.5f, 1.5f);
            innerGo.GetComponent<Image>().color = ObsidianPanelColor;

            var vlgGo = new GameObject("MenuStack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            vlgGo.transform.SetParent(innerRt, false);
            var vlgRt = vlgGo.GetComponent<RectTransform>();
            StretchFull(vlgRt, 10f, 10f);
            var vlg = vlgGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            CreateTextButton("Menu_RefereeBtn", vlgRt, "Trọng Tài (F2)", 15.5f, () =>
            {
                CloseMenuPopup();
                RequestOpenReferee();
            });

            Button autoSkipBtn = CreateTextButton("Menu_AutoSkipBtn", vlgRt, "Tự Bỏ Chặn Mưu: Đang Tắt", 15f, () =>
            {
                SetAutoSkipNullification(!_isAutoSkipNullification);
            });
            _menuAutoSkipLabel = autoSkipBtn.GetComponentInChildren<TextMeshProUGUI>();

            CreateTextButton("Menu_SettingsBtn", vlgRt, "Cài Đặt & Cẩm Nang", 15.5f, () =>
            {
                CloseMenuPopup();
                ToggleSettingsModal();
            });

            CreateTextButton("Menu_ReturnHallBtn", vlgRt, "Thoát Về Sảnh", 15.5f, () =>
            {
                CloseMenuPopup();
                OnReturnToHallRequested?.Invoke();
            });

            _menuPopupObj = popupOuter;
            _menuPopupObj.SetActive(false);
        }

        private void ToggleMenuPopup()
        {
            if (_menuPopupObj == null) return;
            bool next = !_menuPopupObj.activeSelf;
            _menuPopupObj.SetActive(next);
            if (next) _menuPopupObj.transform.SetAsLastSibling();
            UpdateMenuButtonLabel(next);
        }

        private void CloseMenuPopup()
        {
            if (_menuPopupObj != null) _menuPopupObj.SetActive(false);
            UpdateMenuButtonLabel(false);
        }

        private void UpdateMenuButtonLabel(bool open)
        {
            if (_menuBtnLabel != null)
            {
                _menuBtnLabel.text = open ? "Menu [-]" : "Menu [+]";
            }
        }

        private static void StretchFull(RectTransform rt, float insetX, float insetY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(insetX, insetY);
            rt.offsetMax = new Vector2(-insetX, -insetY);
        }
    }
}
