using System;
using CuuChau.Data;
using CuuChau.Modals;
using CuuChau.Net;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CuuChau.Arena
{
    /// <summary>
    /// Lớp phủ Chỉ Dẫn Tân Thủ 6 Mốc phi phong tỏa (Non-blocking Contextual Coachmark Overlay):
    /// - Root RectTransform KHÔNG gắn Image nền để 100% lá bài, ghế tướng, khay tuyệt kỹ và modal bên dưới luôn bấm xuyên qua tự do.
    /// - Mốc 1 (Hero Draft): Neo đỉnh màn hình (0, -10 · 760x92), 0px đè lên HeroDraftModalView.
    /// - Mốc 2..6 (Arena Combat): Neo góc dưới-phải (-22, 168 · 416x162), nằm gọn trên cụm Nút Hành Động Chính
    ///   và dưới Ghế #7 bàn 8 người (168 + 162 = 330 &lt; 352), không chạm tay bài hay Khay Giữa Bàn.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BeginnerCoachOverlayView : MonoBehaviour
    {
        public const string DismissedPrefsKey = "CuuChau.Tutorial.DismissedV1";

        public static bool IsDismissedInPrefs => PlayerPrefs.GetInt(DismissedPrefsKey, 0) == 1;

        private const int TotalMilestoneCount = 6;
        private const int AllMilestonesMask = (1 << TotalMilestoneCount) - 1;
        private const float TransitionDurationSec = 0.165f;
        private const float EntryMinPlaqueScale = 0.955f;

        // Huyền Mộc Đồng Cổ & Công Bút Điểm Kim — WCAG AA/AAA
        private static readonly Color PlaqueEbonyFill = new Color32(0x14, 0x10, 0x0D, 0xF5);      // #14100D @ 0.96f
        private static readonly Color PlaqueBronzeBorder = new Color32(0xC8, 0x9B, 0x4B, 0xE8);   // #C89B4B
        private static readonly Color BadgeJadeColor = new Color32(0x5E, 0xEA, 0xD4, 0xFF);       // #5EEAD4
        private static readonly Color BadgeGoldColor = new Color32(0xDF, 0xC0, 0x84, 0xFF);       // #DFC084
        private static readonly Color TitleIvoryColor = new Color32(0xFA, 0xF3, 0xE3, 0xFF);      // #FAF3E3
        private static readonly Color BodyParchmentColor = new Color32(0xEA, 0xE0, 0xCE, 0xFF);   // #EAE0CE
        private static readonly Color SecondaryBtnFallback = new Color32(0x22, 0x1A, 0x14, 0xF5);
        private static readonly Color PrimaryBtnFallback = new Color32(0xB8, 0x32, 0x28, 0xFA);
        private static readonly Color SecondaryLabelColor = new Color32(0xE2, 0xD5, 0xBE, 0xFF);
        private static readonly Color PrimaryLabelColor = new Color32(0xFF, 0xF6, 0xE5, 0xFF);

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;

        private RectTransform _rootRect;
        private GameObject _plaqueObj;
        private RectTransform _plaqueRect;
        private CanvasGroup _plaqueGroup;
        private Image _plaqueOuterBorderImg;
        private Image _plaqueInnerFillImg;
        private Image _plaqueFrame9SliceImg;

        private TextMeshProUGUI _badgeText;
        private TextMeshProUGUI _stepDotsText;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;

        private RectTransform _footerRect;
        private Button _dismissBtn;
        private Image _dismissBtnBg;
        private TextMeshProUGUI _dismissBtnLabel;
        private TactilePressFeedback _dismissBtnPress;
        private Button _acknowledgeBtn;
        private Image _acknowledgeBtnBg;
        private TextMeshProUGUI _acknowledgeBtnLabel;
        private TactilePressFeedback _acknowledgeBtnPress;

        private bool _initialized;
        private bool _reducedMotion;
        private bool _sessionActive;
        private bool _isExplicitTutorialMatch;
        private int _completedMask;
        private int _acknowledgedMilestone;
        private int _activeMilestone;
        private bool _currentLayoutHeroSelect;

        private bool _targetPlaqueVisible;
        private bool _transitionActive;
        private float _transitionElapsed;
        private float _currentAlpha;
        private float _currentScale = EntryMinPlaqueScale;
        private float _fromAlpha;
        private float _toAlpha;
        private float _fromScale = EntryMinPlaqueScale;
        private float _toScale = EntryMinPlaqueScale;

        private PlayerViewStateDto _lastEvaluatedState;
        private bool _lastIsHeroSelectPhase;
        private bool _lastIsSelectionStageOpen;

        public event Action OnTutorialDismissed;

        public bool IsSessionActive => _sessionActive;
        public bool IsExplicitTutorialMatch => _isExplicitTutorialMatch;

        public void InitializeView(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            if (catalog != null) _catalog = catalog;
            if (serifFont != null) _serifFont = serifFont;
            if (sansFont != null) _sansFont = sansFont;
            if (monoFont != null) _monoFont = monoFont;

            if (_initialized)
            {
                RefreshSpritesAndFonts();
                return;
            }

            BuildHierarchy();
            _initialized = true;
            RefreshSpritesAndFonts();
            SetPlaqueVisible(false, immediate: true);
        }

        public void SetReducedMotion(bool reduced)
        {
            _reducedMotion = reduced;
            _dismissBtnPress?.SetReducedMotion(reduced);
            _acknowledgeBtnPress?.SetReducedMotion(reduced);

            if (_reducedMotion && _plaqueGroup != null && _plaqueRect != null)
            {
                _transitionActive = false;
                _currentAlpha = _targetPlaqueVisible ? 1f : 0f;
                _currentScale = _targetPlaqueVisible ? 1f : EntryMinPlaqueScale;
                _plaqueGroup.alpha = _currentAlpha;
                _plaqueRect.localScale = Vector3.one;
                if (!_targetPlaqueVisible && _plaqueObj != null && _plaqueObj.activeSelf)
                {
                    _plaqueObj.SetActive(false);
                }
            }
        }

        public void StartGuidedTutorialSession(bool explicitTutorialMatch = true)
        {
            EnsureInitialized();

            _completedMask = 0;
            _acknowledgedMilestone = 0;
            _activeMilestone = 0;
            _sessionActive = true;
            _isExplicitTutorialMatch = explicitTutorialMatch;
            _lastEvaluatedState = null;

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            SetPlaqueVisible(false, immediate: true);
        }

        public void StartAutoFirstMatchSessionIfEligible()
        {
            EnsureInitialized();

            if (!IsDismissedInPrefs)
            {
                StartGuidedTutorialSession(explicitTutorialMatch: false);
            }
            else
            {
                EndSession();
            }
        }

        public void EndSession()
        {
            _sessionActive = false;
            _activeMilestone = 0;
            _lastEvaluatedState = null;
            if (_initialized)
            {
                SetPlaqueVisible(false, immediate: true);
            }
        }

        public void EvaluateMatchState(
            PlayerViewStateDto pv,
            bool isHeroSelectPhase,
            bool isSelectionStageOpen)
        {
            EnsureInitialized();

            if (!_sessionActive)
            {
                SetPlaqueVisible(false, immediate: false);
                return;
            }

            _lastEvaluatedState = pv;
            _lastIsHeroSelectPhase = isHeroSelectPhase;
            _lastIsSelectionStageOpen = isSelectionStageOpen;

            if (pv != null &&
                (!string.IsNullOrEmpty(pv.WinningFaction) ||
                 string.Equals(pv.TurnPhase, "GAME_OVER", StringComparison.OrdinalIgnoreCase)))
            {
                _activeMilestone = 0;
                SetPlaqueVisible(false, immediate: false);
                return;
            }

            bool effectiveHeroSelect = isHeroSelectPhase ||
                (pv != null &&
                 string.Equals(pv.TurnPhase, "HERO_SELECT", StringComparison.OrdinalIgnoreCase) &&
                 (pv.HeroDraft == null || !string.Equals(pv.HeroDraft.Stage, "COMPLETED", StringComparison.OrdinalIgnoreCase)));

            int nextMilestone = ResolveApplicableMilestone(pv, effectiveHeroSelect, isSelectionStageOpen);
            if (nextMilestone <= 0)
            {
                _activeMilestone = 0;
                SetPlaqueVisible(false, immediate: false);
                return;
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            PresentMilestone(nextMilestone, pv, effectiveHeroSelect, immediate: false);
        }

        public void PreviewMilestoneImmediate(int milestoneNumber = 3)
        {
            PopulateDemoPreview(milestoneNumber);
        }

        public void PopulateDemoPreview(int milestoneNumber = 3)
        {
            EnsureInitialized();

            int clamped = Mathf.Clamp(milestoneNumber, 1, TotalMilestoneCount);
            _sessionActive = true;
            _isExplicitTutorialMatch = true;
            _completedMask = 0;
            _acknowledgedMilestone = Mathf.Max(0, clamped - 1);

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            var demoState = new PlayerViewStateDto
            {
                MatchId = "demo_coach_preview",
                ViewerSeatIndex = 0,
                RoundNumber = clamped >= 6 ? 2 : 1,
                CurrentTurnSeat = 0,
                TurnPhase = clamped == 1 ? "HERO_SELECT" : (clamped == 5 ? "DISCARD" : "PLAY"),
                Players = new System.Collections.Generic.List<PublicPlayerViewDto>
                {
                    new()
                    {
                        SeatIndex = 0,
                        DisplayName = "Lưu Huyền",
                        Identity = "REBEL",
                        HeroId = "lam_thanh_vu",
                        Hp = 4,
                        MaxHp = 4,
                        Alive = true,
                        HandCount = 4,
                    },
                },
            };

            PresentMilestone(clamped, demoState, heroSelectMode: clamped == 1, immediate: true);
        }

        private void Update()
        {
            if (!_initialized || !_transitionActive || _reducedMotion || _plaqueObj == null || !_plaqueObj.activeSelf)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _transitionElapsed += dt;
            float u = Mathf.Clamp01(_transitionElapsed / TransitionDurationSec);
            float eased = CuuChauMotionTokens.EaseOutStrong(u);

            _currentAlpha = Mathf.Lerp(_fromAlpha, _toAlpha, eased);
            _currentScale = Mathf.Lerp(_fromScale, _toScale, eased);

            if (_plaqueGroup != null)
            {
                _plaqueGroup.alpha = _currentAlpha;
            }

            if (_plaqueRect != null)
            {
                _plaqueRect.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }

            if (u >= 1f)
            {
                _transitionActive = false;
                _currentAlpha = _toAlpha;
                _currentScale = _toScale;

                if (_plaqueGroup != null) _plaqueGroup.alpha = _currentAlpha;
                if (_plaqueRect != null)
                {
                    _plaqueRect.localScale = _targetPlaqueVisible
                        ? Vector3.one
                        : new Vector3(EntryMinPlaqueScale, EntryMinPlaqueScale, 1f);
                }

                if (!_targetPlaqueVisible && _plaqueObj.activeSelf)
                {
                    _plaqueRect.localScale = Vector3.one;
                    _plaqueObj.SetActive(false);
                }
            }
        }

        private int ResolveApplicableMilestone(
            PlayerViewStateDto pv,
            bool effectiveHeroSelect,
            bool isSelectionStageOpen)
        {
            if (effectiveHeroSelect)
            {
                return IsMilestoneCompleted(1) ? 0 : 1;
            }

            // Khi đã bước vào bàn đấu thực chiến, mốc 1 (Chọn Tướng) tự khép lại để không bao giờ kẹt bitmask.
            _completedMask |= 1 << 0;

            if (pv == null)
            {
                return IsMilestoneCompleted(2) ? 0 : 2;
            }

            bool isViewerInterrupt = !isSelectionStageOpen && IsViewerReactiveInterrupt(pv);
            if (isViewerInterrupt && !IsMilestoneCompleted(4))
            {
                return 4;
            }

            if (isSelectionStageOpen && !IsMilestoneCompleted(6))
            {
                return 6;
            }

            bool isMyTurn = pv.CurrentTurnSeat == pv.ViewerSeatIndex && pv.ActiveInterrupt == null;
            bool isMyDiscard = isMyTurn && string.Equals(pv.TurnPhase, "DISCARD", StringComparison.OrdinalIgnoreCase);
            if (isMyDiscard && !IsMilestoneCompleted(5))
            {
                return 5;
            }

            bool isMyPlay = isMyTurn && string.Equals(pv.TurnPhase, "PLAY", StringComparison.OrdinalIgnoreCase);
            PublicPlayerViewDto me = pv.MySeat;
            int handCount = me != null
                ? Mathf.Max(me.HandCount, me.HandCards != null ? me.HandCards.Count : 0)
                : 0;
            int myHp = me != null ? Mathf.Max(0, me.Hp) : 0;
            int satUsed = pv.TurnFlags != null ? pv.TurnFlags.SatUsedThisTurn : 0;

            if (isMyPlay && satUsed > 0)
            {
                // Người chơi đã tự xuất Kiếm Trảm thành công -> tự ghi nhận qua Mốc 3 để nhường chỗ cho Mốc 5 khi dư bài.
                _completedMask |= 1 << 2;
                if (handCount > myHp && !IsMilestoneCompleted(5))
                {
                    return 5;
                }
            }

            if (isMyPlay && !IsMilestoneCompleted(3))
            {
                return 3;
            }

            if (!IsMilestoneCompleted(2))
            {
                return 2;
            }

            if (pv.RoundNumber >= 2 && !IsMilestoneCompleted(6))
            {
                return 6;
            }

            return 0;
        }

        private bool IsMilestoneCompleted(int milestoneNumber)
        {
            if (milestoneNumber < 1 || milestoneNumber > TotalMilestoneCount) return true;
            return (_completedMask & (1 << (milestoneNumber - 1))) != 0;
        }

        private void PresentMilestone(
            int milestoneNumber,
            PlayerViewStateDto pv,
            bool heroSelectMode,
            bool immediate)
        {
            bool milestoneChanged = _activeMilestone != 0 && _activeMilestone != milestoneNumber;
            _activeMilestone = milestoneNumber;
            ApplyPlaqueGeometry(heroSelectMode);

            if (_badgeText != null)
            {
                string prefix = _isExplicitTutorialMatch ? "VÁN TẬP 90s" : "CHỈ DẪN TÂN THỦ";
                _badgeText.text = $"{prefix} · MỐC {milestoneNumber}/{TotalMilestoneCount}";
                _badgeText.color = _isExplicitTutorialMatch ? BadgeJadeColor : BadgeGoldColor;
            }

            if (_stepDotsText != null)
            {
                _stepDotsText.text = BuildSafeStepDots(milestoneNumber);
            }

            GetMilestoneCopy(milestoneNumber, pv, out string titleVi, out string bodyVi);
            if (_titleText != null)
            {
                _titleText.text = titleVi;
            }
            if (_bodyText != null)
            {
                _bodyText.text = bodyVi;
            }

            if (_acknowledgeBtnLabel != null)
            {
                bool isFinalStep = milestoneNumber >= TotalMilestoneCount ||
                                   ((_completedMask | (1 << (milestoneNumber - 1))) & AllMilestonesMask) == AllMilestonesMask;
                _acknowledgeBtnLabel.text = isFinalStep
                    ? "Hoàn tất"
                    : $"Đã hiểu ({milestoneNumber}/{TotalMilestoneCount})";
            }

            SetPlaqueVisible(true, immediate, milestoneChanged);
        }

        private static string BuildSafeStepDots(int currentMilestone)
        {
            // Chỉ dùng '•' (U+2022) và '·' (U+00B7) an toàn 100% với 5 font .ttf đóng gói (0 Tofu).
            var sb = new System.Text.StringBuilder(96);
            for (int i = 1; i <= TotalMilestoneCount; i++)
            {
                if (i > 1) sb.Append(' ');
                if (i == currentMilestone)
                {
                    sb.Append("<color=#5EEAD4>•</color>");
                }
                else if (i < currentMilestone)
                {
                    sb.Append("<color=#DFC084>•</color>");
                }
                else
                {
                    sb.Append("<color=#7C6A52>·</color>");
                }
            }
            return sb.ToString();
        }

        private static void GetMilestoneCopy(
            int milestoneNumber,
            PlayerViewStateDto pv,
            out string titleVi,
            out string bodyVi)
        {
            switch (milestoneNumber)
            {
                case 1:
                {
                    titleVi = "Thân Phận & Chọn Hiệp Khách";
                    string effectiveRole = ResolveViewerIdentity(pv);
                    string roleName = CuuChauLoreLookup.GetIdentityNameVi(effectiveRole);
                    string roleGoal = CuuChauLoreLookup.GetIdentityGoalVi(effectiveRole);
                    bool hasConcreteGoal = !string.IsNullOrWhiteSpace(roleGoal) &&
                                           !string.Equals(effectiveRole, "UNKNOWN", StringComparison.OrdinalIgnoreCase);

                    bodyVi = hasConcreteGoal
                        ? $"Mục tiêu của bạn ({roleName}): {roleGoal}. Ưu tiên chọn Hiệp khách gắn nhãn '• Cơ Bản' để dễ làm quen!"
                        : "Mục tiêu của bạn: Hoàn thành sứ mệnh Thân Phận được giao. Ưu tiên chọn Hiệp khách gắn nhãn '• Cơ Bản' để dễ làm quen!";
                    break;
                }

                case 2:
                    titleVi = "Khai Trận & Khay Tuyệt Kỹ";
                    bodyVi = "Góc dưới-trái là ghế của bạn và Khay Tuyệt Kỹ nổi bên trên: chiêu [Chủ Động] bấm dùng trong lượt, chiêu [Bị Động] tự kích hoạt.";
                    break;

                case 3:
                    titleVi = "Xuất Chiêu & Tầm Đánh";
                    bodyVi = "Tới lượt bạn! Chọn 1 lá sáng trên tay (như Đánh Chém) rồi bấm vào ghế đối thủ sáng viền vàng trong tầm (Tầm >= Kc).";
                    break;

                case 4:
                    titleVi = "Phản Ứng Đỡ Đòn";
                    bodyVi = "Đối thủ vừa ra chiêu! Chọn lá sáng trên tay (Né Đòn / Đánh Chém / Chặn Mưu Kế) để đáp trả, hoặc bấm nút phụ để bỏ qua.";
                    break;

                case 5:
                    titleVi = "Giữ Bài Theo Máu";
                    bodyVi = "Cuối lượt, bạn giữ tối đa số lá bài bằng số máu hiện tại (ví dụ còn 3 máu giữ 3 lá). Khi hết nước đi, bấm Kết Thúc Lượt góc dưới-phải.";
                    break;

                default:
                    titleVi = "Khay Giữa Bàn & Sổ Tay";
                    bodyVi = "Mẹo thực chiến: Rê chuột lên lá bài hoặc ghế tướng để xem giải nghĩa ngay; mở [Sổ Tay] góc trên-phải để tìm nhanh 36 mặt bài!";
                    break;
            }
        }

        private static string ResolveViewerIdentity(PlayerViewStateDto pv)
        {
            if (pv == null) return "UNKNOWN";
            PublicPlayerViewDto me = pv.MySeat;
            if (me != null)
            {
                if (!string.IsNullOrWhiteSpace(me.Identity) &&
                    !string.Equals(me.Identity, "UNKNOWN", StringComparison.OrdinalIgnoreCase))
                {
                    return me.Identity.Trim().ToUpperInvariant();
                }

                if (pv.HeroDraft != null &&
                    pv.HeroDraft.LordSeatIndex >= 0 &&
                    me.SeatIndex == pv.HeroDraft.LordSeatIndex)
                {
                    return "LORD";
                }
            }
            return "UNKNOWN";
        }

        private static bool IsViewerReactiveInterrupt(PlayerViewStateDto pv)
        {
            PublicInterruptViewDto intr = pv != null ? pv.ActiveInterrupt : null;
            if (intr == null) return false;

            // Các interrupt chọn bài chủ động trên khay giữa bàn thuộc phạm vi Mốc 6 (TacticalSelectionStage).
            string kind = intr.Kind ?? string.Empty;
            if (kind is "WAIT_HARVEST_PICK" or "PICK_TARGET_CARD" or "WAIT_GUAN_XING" or "WAIT_YI_JI" or "WAIT_TU_XI")
            {
                return false;
            }

            if (pv.AvailableActions != null)
            {
                if (pv.AvailableActions.IsViewerActor) return true;
                if (pv.AvailableActions.ActorSeats != null &&
                    pv.AvailableActions.ActorSeats.Contains(pv.ViewerSeatIndex))
                {
                    return true;
                }
            }

            return ResolveInterruptActorSeat(intr, pv.ViewerSeatIndex) == pv.ViewerSeatIndex;
        }

        private static int ResolveInterruptActorSeat(PublicInterruptViewDto intr, int viewerSeatIndex)
        {
            if (intr == null) return -1;

            return intr.Kind switch
            {
                "WAIT_NULLIFICATION" =>
                    intr.CanRespondNullification == true ? viewerSeatIndex : -1,
                "WAIT_PEACH_RESCUE" or "WAIT_JI_JIANG" or "WAIT_HU_JIA" =>
                    intr.ResponderSeat ?? TryGetExtraInt(intr, "responderSeat") ?? intr.TargetSeat,
                "WAIT_COLLATERAL_SAT" =>
                    intr.AttackerSeat ?? TryGetExtraInt(intr, "attackerSeat") ?? intr.TargetSeat,
                "ASK_QUAN_THACH_PHU" or "ASK_THANH_LONG" or "ASK_HAN_BANG_KIEM" or "ASK_KY_LAN_CUNG" or "ASK_TIE_QI" =>
                    intr.SourceSeat ?? TryGetExtraInt(intr, "sourceSeat") ?? intr.TargetSeat,
                _ => intr.TargetSeat,
            };
        }

        private static int? TryGetExtraInt(PublicInterruptViewDto intr, string key)
        {
            if (intr?.ExtraFields == null) return null;
            if (!intr.ExtraFields.TryGetValue(key, out JToken token) || token == null || token.Type == JTokenType.Null)
            {
                return null;
            }
            return token.Type == JTokenType.Integer ? token.Value<int>() : null;
        }

        private void HandleDismissClicked()
        {
            PlayerPrefs.SetInt(DismissedPrefsKey, 1);
            PlayerPrefs.Save();
            EndSession();
            OnTutorialDismissed?.Invoke();
        }

        private void HandleAcknowledgeClicked()
        {
            if (!_sessionActive) return;

            int milestone = _activeMilestone;
            if (milestone >= 1 && milestone <= TotalMilestoneCount)
            {
                _completedMask |= 1 << (milestone - 1);
                _acknowledgedMilestone = Mathf.Max(_acknowledgedMilestone, milestone);
            }

            bool completedAll = milestone >= TotalMilestoneCount ||
                                (_completedMask & AllMilestonesMask) == AllMilestonesMask;
            if (completedAll)
            {
                PlayerPrefs.SetInt(DismissedPrefsKey, 1);
                PlayerPrefs.Save();
                EndSession();
                return;
            }

            if (_lastEvaluatedState != null)
            {
                EvaluateMatchState(_lastEvaluatedState, _lastIsHeroSelectPhase, _lastIsSelectionStageOpen);
            }
            else
            {
                _activeMilestone = 0;
                SetPlaqueVisible(false, immediate: false);
            }
        }

        private void SetPlaqueVisible(bool visible, bool immediate, bool milestoneChanged = false)
        {
            if (_plaqueObj == null || _plaqueGroup == null || _plaqueRect == null)
            {
                _targetPlaqueVisible = visible;
                return;
            }

            _plaqueGroup.blocksRaycasts = visible;
            _plaqueGroup.interactable = visible;

            if (immediate || _reducedMotion || !Application.isPlaying)
            {
                _targetPlaqueVisible = visible;
                _transitionActive = false;
                _currentAlpha = visible ? 1f : 0f;
                _currentScale = visible ? 1f : EntryMinPlaqueScale;

                if (visible && !_plaqueObj.activeSelf)
                {
                    _plaqueObj.SetActive(true);
                }

                _plaqueGroup.alpha = _currentAlpha;
                _plaqueRect.localScale = Vector3.one;

                if (!visible && _plaqueObj.activeSelf)
                {
                    _plaqueObj.SetActive(false);
                }
                return;
            }

            bool wasObjActive = _plaqueObj.activeSelf;
            if (visible && !wasObjActive)
            {
                _currentAlpha = 0f;
                _currentScale = EntryMinPlaqueScale;
                _plaqueObj.SetActive(true);
            }

            if (visible == _targetPlaqueVisible && wasObjActive)
            {
                if (milestoneChanged && visible)
                {
                    _fromAlpha = _currentAlpha;
                    _fromScale = Mathf.Min(_currentScale, 0.980f);
                    _toAlpha = 1f;
                    _toScale = 1f;
                    _transitionElapsed = 0f;
                    _transitionActive = true;
                    _plaqueRect.localScale = new Vector3(_fromScale, _fromScale, 1f);
                }
                return;
            }

            // Interruptible retargeting from current alpha/localScale (AUDIT.md §4 — never resets to 0 if partially visible!)
            _targetPlaqueVisible = visible;
            _fromAlpha = _currentAlpha;
            _fromScale = _currentScale;
            _toAlpha = visible ? 1f : 0f;
            _toScale = visible ? 1f : EntryMinPlaqueScale;
            _transitionElapsed = 0f;
            _transitionActive = !Mathf.Approximately(_fromAlpha, _toAlpha) || !Mathf.Approximately(_fromScale, _toScale);

            _plaqueGroup.alpha = _currentAlpha;
            _plaqueRect.localScale = new Vector3(_currentScale, _currentScale, 1f);

            if (!_transitionActive && !visible && _plaqueObj.activeSelf)
            {
                _plaqueRect.localScale = Vector3.one;
                _plaqueObj.SetActive(false);
            }
        }

        private void EnsureInitialized()
        {
            if (!_initialized)
            {
                InitializeView(_catalog, _serifFont, _sansFont, _monoFont);
            }
        }

        private void BuildHierarchy()
        {
            _rootRect = transform as RectTransform;
            if (_rootRect == null) _rootRect = gameObject.AddComponent<RectTransform>();

            // BẮT BUỘC: Root trải toàn màn hình nhưng TUYỆT ĐỐI không gắn Image để không chặn raycast bàn đấu!
            Image strayRootImg = GetComponent<Image>();
            if (strayRootImg != null)
            {
                strayRootImg.raycastTarget = false;
                strayRootImg.enabled = false;
            }

            _rootRect.anchorMin = Vector2.zero;
            _rootRect.anchorMax = Vector2.one;
            _rootRect.pivot = new Vector2(0.5f, 0.5f);
            _rootRect.offsetMin = Vector2.zero;
            _rootRect.offsetMax = Vector2.zero;

            // Sculpted CoachPlaque duy nhất nhận tương tác nút bấm bên trong khung của nó
            _plaqueObj = new GameObject("CoachPlaque", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            _plaqueObj.transform.SetParent(_rootRect, false);
            _plaqueRect = _plaqueObj.GetComponent<RectTransform>();
            _plaqueGroup = _plaqueObj.GetComponent<CanvasGroup>();

            _plaqueOuterBorderImg = _plaqueObj.GetComponent<Image>();
            _plaqueOuterBorderImg.color = PlaqueBronzeBorder;
            _plaqueOuterBorderImg.raycastTarget = true;

            var fillGo = new GameObject("PlaqueEbonyFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(_plaqueRect, false);
            StretchFull(fillGo.GetComponent<RectTransform>(), 1.5f, 1.5f);
            _plaqueInnerFillImg = fillGo.GetComponent<Image>();
            _plaqueInnerFillImg.color = PlaqueEbonyFill;
            _plaqueInnerFillImg.raycastTarget = false;

            var frameGo = new GameObject("Plaque9SliceFrame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(_plaqueRect, false);
            StretchFull(frameGo.GetComponent<RectTransform>(), 0f, 0f);
            _plaqueFrame9SliceImg = frameGo.GetComponent<Image>();
            _plaqueFrame9SliceImg.raycastTarget = false;

            // Header Badge + Step Dots + Milestone Title
            _badgeText = CreateTmp(
                "CoachBadge",
                _plaqueRect,
                _sansFont != null ? _sansFont : _serifFont,
                13f,
                BadgeJadeColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                wrap: false);
            _badgeText.enableAutoSizing = true;
            _badgeText.fontSizeMin = 11.5f;
            _badgeText.fontSizeMax = 13f;

            _stepDotsText = CreateTmp(
                "StepDots",
                _plaqueRect,
                _sansFont != null ? _sansFont : _serifFont,
                13.5f,
                BadgeGoldColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight,
                wrap: false);

            _titleText = CreateTmp(
                "MilestoneTitle",
                _plaqueRect,
                _serifFont != null ? _serifFont : _sansFont,
                16f,
                TitleIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                wrap: false);
            _titleText.enableAutoSizing = true;
            _titleText.fontSizeMin = 13.5f;
            _titleText.fontSizeMax = 16f;

            // Body Copy (2-3 concise lines, readable in 3 seconds)
            _bodyText = CreateTmp(
                "MilestoneBody",
                _plaqueRect,
                _sansFont != null ? _sansFont : _serifFont,
                14f,
                BodyParchmentColor,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            _bodyText.enableAutoSizing = true;
            _bodyText.fontSizeMin = 12f;
            _bodyText.fontSizeMax = 14f;
            _bodyText.lineSpacing = 2.5f;

            // Footer Action Row (right-aligned, 28px tall)
            var footerGo = new GameObject("CoachFooterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            footerGo.transform.SetParent(_plaqueRect, false);
            _footerRect = footerGo.GetComponent<RectTransform>();
            var hlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            _dismissBtn = CreateCompactButton(
                "DismissTutorialBtn",
                _footerRect,
                new Vector2(108f, 28f),
                "Tắt chỉ dẫn",
                SecondaryLabelColor,
                SecondaryBtnFallback,
                HandleDismissClicked,
                out _dismissBtnBg,
                out _dismissBtnLabel);
            _dismissBtnPress = TactilePressFeedback.Attach(_dismissBtn.gameObject, applyDirectly: true, selectable: _dismissBtn);
            _dismissBtnPress?.SetReducedMotion(_reducedMotion);

            _acknowledgeBtn = CreateCompactButton(
                "AcknowledgeMilestoneBtn",
                _footerRect,
                new Vector2(118f, 28f),
                "Đã hiểu (1/6)",
                PrimaryLabelColor,
                PrimaryBtnFallback,
                HandleAcknowledgeClicked,
                out _acknowledgeBtnBg,
                out _acknowledgeBtnLabel);
            _acknowledgeBtnPress = TactilePressFeedback.Attach(_acknowledgeBtn.gameObject, applyDirectly: true, selectable: _acknowledgeBtn);
            _acknowledgeBtnPress?.SetReducedMotion(_reducedMotion);

            _currentLayoutHeroSelect = false;
            ApplyPlaqueGeometry(heroSelectMode: false, force: true);
        }

        private void ApplyPlaqueGeometry(bool heroSelectMode, bool force = false)
        {
            if (_plaqueRect == null) return;
            if (!force && _currentLayoutHeroSelect == heroSelectMode) return;
            _currentLayoutHeroSelect = heroSelectMode;

            if (heroSelectMode)
            {
                // Position Mode A — Hero Draft (Milestone 1): Top margin (0f, -10f), 760x92px (0px overlap với HeroDraftModalView!)
                _plaqueRect.anchorMin = new Vector2(0.5f, 1f);
                _plaqueRect.anchorMax = new Vector2(0.5f, 1f);
                _plaqueRect.pivot = new Vector2(0.5f, 1f);
                _plaqueRect.anchoredPosition = new Vector2(0f, -10f);
                _plaqueRect.sizeDelta = new Vector2(760f, 92f);

                _badgeText.rectTransform.anchorMin = new Vector2(0f, 1f);
                _badgeText.rectTransform.anchorMax = new Vector2(0f, 1f);
                _badgeText.rectTransform.pivot = new Vector2(0f, 1f);
                _badgeText.rectTransform.anchoredPosition = new Vector2(16f, -8f);
                _badgeText.rectTransform.sizeDelta = new Vector2(216f, 20f);

                _titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
                _titleText.rectTransform.anchorMax = new Vector2(0f, 1f);
                _titleText.rectTransform.pivot = new Vector2(0f, 1f);
                _titleText.rectTransform.anchoredPosition = new Vector2(238f, -7f);
                _titleText.rectTransform.sizeDelta = new Vector2(266f, 22f);

                _stepDotsText.rectTransform.anchorMin = new Vector2(1f, 1f);
                _stepDotsText.rectTransform.anchorMax = new Vector2(1f, 1f);
                _stepDotsText.rectTransform.pivot = new Vector2(1f, 1f);
                _stepDotsText.rectTransform.anchoredPosition = new Vector2(-14f, -9f);
                _stepDotsText.rectTransform.sizeDelta = new Vector2(124f, 18f);

                _bodyText.rectTransform.anchorMin = Vector2.zero;
                _bodyText.rectTransform.anchorMax = Vector2.one;
                _bodyText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _bodyText.rectTransform.offsetMin = new Vector2(16f, 8f);
                _bodyText.rectTransform.offsetMax = new Vector2(-256f, -31f);

                _footerRect.anchorMin = new Vector2(1f, 0f);
                _footerRect.anchorMax = new Vector2(1f, 0f);
                _footerRect.pivot = new Vector2(1f, 0f);
                _footerRect.anchoredPosition = new Vector2(-14f, 12f);
                _footerRect.sizeDelta = new Vector2(234f, 28f);
            }
            else
            {
                // Position Mode B — Arena Combat (Milestones 2..6): Bottom-Right (-22f, 168f), 416x162px
                // Nằm ngay trên BottomRightActionDock (y <= 148) và dưới Ghế #7 bàn 8 người (168 + 162 = 330 < 352)!
                _plaqueRect.anchorMin = new Vector2(1f, 0f);
                _plaqueRect.anchorMax = new Vector2(1f, 0f);
                _plaqueRect.pivot = new Vector2(1f, 0f);
                _plaqueRect.anchoredPosition = new Vector2(-22f, 168f);
                _plaqueRect.sizeDelta = new Vector2(416f, 162f);

                _badgeText.rectTransform.anchorMin = new Vector2(0f, 1f);
                _badgeText.rectTransform.anchorMax = new Vector2(0f, 1f);
                _badgeText.rectTransform.pivot = new Vector2(0f, 1f);
                _badgeText.rectTransform.anchoredPosition = new Vector2(14f, -8f);
                _badgeText.rectTransform.sizeDelta = new Vector2(268f, 18f);

                _stepDotsText.rectTransform.anchorMin = new Vector2(1f, 1f);
                _stepDotsText.rectTransform.anchorMax = new Vector2(1f, 1f);
                _stepDotsText.rectTransform.pivot = new Vector2(1f, 1f);
                _stepDotsText.rectTransform.anchoredPosition = new Vector2(-14f, -8f);
                _stepDotsText.rectTransform.sizeDelta = new Vector2(112f, 18f);

                _titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
                _titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
                _titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
                _titleText.rectTransform.anchoredPosition = new Vector2(0f, -27f);
                _titleText.rectTransform.sizeDelta = new Vector2(-28f, 22f);

                _bodyText.rectTransform.anchorMin = Vector2.zero;
                _bodyText.rectTransform.anchorMax = Vector2.one;
                _bodyText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _bodyText.rectTransform.offsetMin = new Vector2(14f, 42f);
                _bodyText.rectTransform.offsetMax = new Vector2(-14f, -50f);

                _footerRect.anchorMin = new Vector2(1f, 0f);
                _footerRect.anchorMax = new Vector2(1f, 0f);
                _footerRect.pivot = new Vector2(1f, 0f);
                _footerRect.anchoredPosition = new Vector2(-14f, 8f);
                _footerRect.sizeDelta = new Vector2(234f, 28f);
            }
        }

        private void RefreshSpritesAndFonts()
        {
            TMP_FontAsset uiSans = _sansFont != null ? _sansFont : _serifFont;
            TMP_FontAsset uiSerif = _serifFont != null ? _serifFont : _sansFont;

            if (_badgeText != null && uiSans != null) _badgeText.font = uiSans;
            if (_stepDotsText != null && uiSans != null) _stepDotsText.font = uiSans;
            if (_titleText != null && uiSerif != null) _titleText.font = uiSerif;
            if (_bodyText != null && uiSans != null) _bodyText.font = uiSans;
            if (_dismissBtnLabel != null && uiSans != null) _dismissBtnLabel.font = uiSans;
            if (_acknowledgeBtnLabel != null && uiSans != null) _acknowledgeBtnLabel.font = uiSans;

            if (_plaqueFrame9SliceImg != null)
            {
                Sprite plaqueSprite = _catalog != null
                    ? (_catalog.seatFrame9Slice != null ? _catalog.seatFrame9Slice : _catalog.chipPlaque9Slice)
                    : null;
                if (plaqueSprite != null)
                {
                    _plaqueFrame9SliceImg.sprite = plaqueSprite;
                    _plaqueFrame9SliceImg.type = Image.Type.Sliced;
                    _plaqueFrame9SliceImg.pixelsPerUnitMultiplier = 1.65f;
                    _plaqueFrame9SliceImg.color = new Color(1f, 1f, 1f, 0.78f);
                    _plaqueFrame9SliceImg.enabled = true;
                }
                else
                {
                    _plaqueFrame9SliceImg.enabled = false;
                }
            }

            if (_dismissBtnBg != null)
            {
                Sprite secSprite = _catalog != null ? _catalog.buttonSecondaryEbony9Slice : null;
                if (secSprite != null)
                {
                    _dismissBtnBg.sprite = secSprite;
                    _dismissBtnBg.type = Image.Type.Sliced;
                    _dismissBtnBg.pixelsPerUnitMultiplier = 2.4f;
                    _dismissBtnBg.color = Color.white;
                }
                else
                {
                    _dismissBtnBg.sprite = null;
                    _dismissBtnBg.type = Image.Type.Simple;
                    _dismissBtnBg.color = SecondaryBtnFallback;
                }
            }

            if (_acknowledgeBtnBg != null)
            {
                Sprite priSprite = _catalog != null ? _catalog.actionButtonPrimary9Slice : null;
                if (priSprite != null)
                {
                    _acknowledgeBtnBg.sprite = priSprite;
                    _acknowledgeBtnBg.type = Image.Type.Sliced;
                    _acknowledgeBtnBg.pixelsPerUnitMultiplier = 2.4f;
                    _acknowledgeBtnBg.color = Color.white;
                }
                else
                {
                    _acknowledgeBtnBg.sprite = null;
                    _acknowledgeBtnBg.type = Image.Type.Simple;
                    _acknowledgeBtnBg.color = PrimaryBtnFallback;
                }
            }
        }

        private Button CreateCompactButton(
            string name,
            Transform parent,
            Vector2 size,
            string label,
            Color labelColor,
            Color fallbackBgColor,
            Action onClick,
            out Image bgImg,
            out TextMeshProUGUI labelTmp)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            bgImg = go.GetComponent<Image>();
            bgImg.color = fallbackBgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bgImg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            labelTmp = CreateTmp(
                "Label",
                rt,
                _sansFont != null ? _sansFont : _serifFont,
                12.8f,
                labelColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                wrap: false);
            labelTmp.enableAutoSizing = true;
            labelTmp.fontSizeMin = 10.8f;
            labelTmp.fontSizeMax = 12.8f;
            StretchFull(labelTmp.rectTransform, 8f, 2f);
            labelTmp.text = label;

            return btn;
        }

        private static TextMeshProUGUI CreateTmp(
            string name,
            Transform parent,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            FontStyles style,
            TextAlignmentOptions alignment,
            bool wrap)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.richText = true;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchFull(RectTransform rt, float insetX, float insetY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(insetX, insetY);
            rt.offsetMax = new Vector2(-insetX, -insetY);
        }
    }
}
