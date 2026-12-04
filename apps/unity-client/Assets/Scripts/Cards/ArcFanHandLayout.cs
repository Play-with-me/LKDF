using System;
using System.Collections.Generic;
using CuuChau.Data;
using CuuChau.Net;
using TMPro;
using UnityEngine;

namespace CuuChau.Cards
{
    /// <summary>
    /// Bố trí 1–12+ lá bài trên tay thành cung quạt vật lý mềm mại ở đáy bàn,
    /// tự co cung ngang linh hoạt cho cả 1920x1080, 1280x720 và 960x600 để không bao giờ
    /// chạm ViewerSeat hay BottomRightActionDock, kèm cơ chế Rẽ Quạt Né Lá rộng (48–64px) lộ 100% mặt bài khi soi.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class ArcFanHandLayout : MonoBehaviour
    {
        [Header("Thông Số Cung Quạt Bàn Đấu")]
        [SerializeField] private float fanRadius = 1160f;
        [SerializeField] private float baseCardY = -16f;
        [SerializeField] private float baseCardScale = 0.88f;
        [SerializeField] private float minCardScaleAtMaxHand = 0.74f;
        [SerializeField] private float maxSingleStepDeg = 6.6f;
        [SerializeField] private float maxTotalArcDeg = 44f;
        [SerializeField] private float maxHorizontalSpan = 1000f;

        [Header("Rẽ Quạt Né Lá (Neighbor Parting)")]
        [SerializeField] private float hoverScale = 1.24f;
        [SerializeField] private float hoverLiftY = 40f;
        [SerializeField] private float neighborMinPartPx = 38f;
        [SerializeField] private float neighborMaxPartPx = 52f;

        private struct PrevCardPose
        {
            public string InstanceId;
            public int SlotIndex;
            public Vector2 AnchoredPos;
            public float RotationZ;
            public float UniformScale;
        }

        private const float MaxDealStaggerDelaySec = 0.36f;
        private static readonly Vector2 DefaultDrawLocalFallback = new Vector2(0f, 260f);

        private readonly List<CardView25D> _activeCards = new();
        private readonly List<CardView25D> _cardPool = new();
        private readonly HashSet<string> _knownCardIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _scratchCurrentIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<int> _scratchNewCardIndices = new List<int>(16);
        private readonly List<PrevCardPose> _scratchPrevPoses = new List<PrevCardPose>(16);

        private RectTransform _rectTransform;
        private Vector2 _lastObservedSize;
        private float _lastObservedStageWidth;
        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private Material _sharedBurnMaterial;
        private int _hoveredIndex = -1;
        private bool _reducedMotion;
        private bool _hasCustomDrawOrigin;
        private Vector3 _drawOriginWorldPos;

        public int CardCount => _activeCards.Count;
        public int HoveredIndex => _hoveredIndex;
        public bool ReducedMotion => _reducedMotion;
        public IReadOnlyList<CardView25D> CardViews => _activeCards;

        public CardView25D SelectedCardView
        {
            get
            {
                for (int i = 0; i < _activeCards.Count; i++)
                {
                    CardView25D card = _activeCards[i];
                    if (card != null && card.IsSelected)
                    {
                        return card;
                    }
                }
                return null;
            }
        }

        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                {
                    _rectTransform = GetComponent<RectTransform>();
                }
                return _rectTransform;
            }
        }

        public event Action<CardView25D> OnCardHovered;
        public event Action<CardView25D> OnCardClicked;
        public event Action<CardView25D, Vector2> OnCardDragMoved;
        public event Action<CardView25D, Vector2, bool> OnCardReleased;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_activeCards.Count == 0) return;

            Vector2 size = RectTransform.rect.size;
            float stageWidth = ResolveStageWidth();
            if ((size - _lastObservedSize).sqrMagnitude > 1f || Mathf.Abs(stageWidth - _lastObservedStageWidth) > 1f)
            {
                _lastObservedSize = size;
                _lastObservedStageWidth = stageWidth;
                ApplyRestPosesToActiveCards(_hoveredIndex);
            }
        }

        public void InitializeFan(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            _catalog = catalog;
            _serifFont = serifFont;
            _sansFont = sansFont;
            _monoFont = monoFont;
        }

        public void SetDrawOriginWorldPos(Vector3 worldPos)
        {
            _hasCustomDrawOrigin = true;
            _drawOriginWorldPos = worldPos;
        }

        public void SetReducedMotion(bool reduced)
        {
            _reducedMotion = reduced;
            for (int i = 0; i < _activeCards.Count; i++)
            {
                if (_activeCards[i] != null)
                {
                    _activeCards[i].ReducedMotion = reduced;
                }
            }
            for (int i = 0; i < _cardPool.Count; i++)
            {
                if (_cardPool[i] != null)
                {
                    _cardPool[i].ReducedMotion = reduced;
                }
            }
        }

        public void ResetDealtCardTracking()
        {
            _knownCardIds.Clear();
        }

        public void RefreshPlayableStates(Func<string, bool> playableByInstanceId)
        {
            if (playableByInstanceId == null)
            {
                return;
            }

            for (int i = 0; i < _activeCards.Count; i++)
            {
                CardView25D card = _activeCards[i];
                if (card != null)
                {
                    card.SetPlayable(playableByInstanceId(card.InstanceId));
                }
            }
        }

        public void ClearSelection()
        {
            for (int i = 0; i < _activeCards.Count; i++)
            {
                CardView25D card = _activeCards[i];
                if (card != null)
                {
                    card.SetSelected(false);
                }
            }
        }

        public void SelectCardByIndex(int index)
        {
            for (int i = 0; i < _activeCards.Count; i++)
            {
                CardView25D card = _activeCards[i];
                if (card != null)
                {
                    card.SetSelected(i == index);
                }
            }
        }

        public void SetSharedBurnMaterial(Material burnMaterial)
        {
            _sharedBurnMaterial = burnMaterial;
            for (int i = 0; i < _activeCards.Count; i++)
            {
                _activeCards[i].SetBurnMaterial(_sharedBurnMaterial);
            }
        }

        public void SetCards(List<CardInstanceDto> cards, Func<CardInstanceDto, bool> playablePredicate)
        {
            int targetCount = cards != null ? cards.Count : 0;
            if (targetCount == 0)
            {
                EnsureActiveCardCount(0);
                _hoveredIndex = -1;
                _knownCardIds.Clear();
                _scratchCurrentIds.Clear();
                _scratchNewCardIndices.Clear();
                _scratchPrevPoses.Clear();
                return;
            }

            bool animateLive = Application.isPlaying && !_reducedMotion;
            _scratchPrevPoses.Clear();
            if (animateLive)
            {
                for (int i = 0; i < _activeCards.Count; i++)
                {
                    CardView25D prevCard = _activeCards[i];
                    if (prevCard == null || string.IsNullOrEmpty(prevCard.InstanceId))
                    {
                        continue;
                    }

                    RectTransform prevRt = prevCard.RectTransform;
                    float rawEulerZ = prevRt.localEulerAngles.z;
                    float signedEulerZ = Mathf.Repeat(rawEulerZ + 180f, 360f) - 180f;
                    _scratchPrevPoses.Add(new PrevCardPose
                    {
                        InstanceId = prevCard.InstanceId,
                        SlotIndex = i,
                        AnchoredPos = prevRt.anchoredPosition,
                        RotationZ = signedEulerZ,
                        UniformScale = prevRt.localScale.x > 0.001f ? prevRt.localScale.x : 1f
                    });
                }
            }

            EnsureActiveCardCount(targetCount);
            _hoveredIndex = -1;

            for (int i = 0; i < targetCount; i++)
            {
                CardInstanceDto dto = cards[i];
                if (dto == null) continue;

                bool playable = playablePredicate != null && playablePredicate(dto);
                Sprite art = _catalog != null ? _catalog.FindCardArt(dto.CardKey) : null;
                Sprite suit = _catalog != null ? _catalog.GetSuitSprite(dto.Suit) : null;

                CardView25D view = _activeCards[i];
                view.ReducedMotion = _reducedMotion;
                view.BuildHierarchyIfNeeded(_catalog, _serifFont, _sansFont, _monoFont);
                if (_sharedBurnMaterial != null)
                {
                    view.SetBurnMaterial(_sharedBurnMaterial);
                }

                view.BindCard(
                    dto.Id,
                    dto.CardKey,
                    dto.NameVi,
                    dto.Rank,
                    dto.Suit,
                    art,
                    suit,
                    playable,
                    faceUp: true);
                view.SetSelected(false);
            }

            _lastObservedSize = RectTransform.rect.size;
            _lastObservedStageWidth = ResolveStageWidth();

            if (!animateLive)
            {
                _knownCardIds.Clear();
                for (int i = 0; i < targetCount; i++)
                {
                    CardInstanceDto dto = cards[i];
                    if (dto != null && !string.IsNullOrEmpty(dto.Id))
                    {
                        _knownCardIds.Add(dto.Id);
                    }
                }
                ForceLayoutImmediate(_hoveredIndex);
                return;
            }

            bool wasEmptyTracking = _knownCardIds.Count == 0;
            _scratchNewCardIndices.Clear();
            _scratchCurrentIds.Clear();

            for (int i = 0; i < targetCount; i++)
            {
                CardInstanceDto dto = cards[i];
                string id = dto != null ? dto.Id : null;
                if (!string.IsNullOrEmpty(id))
                {
                    if (!_knownCardIds.Contains(id))
                    {
                        _scratchNewCardIndices.Add(i);
                    }
                    _scratchCurrentIds.Add(id);
                }
                else if (wasEmptyTracking)
                {
                    _scratchNewCardIndices.Add(i);
                }
            }

            _knownCardIds.Clear();
            foreach (string id in _scratchCurrentIds)
            {
                _knownCardIds.Add(id);
            }

            ApplyLayoutPoses(snapImmediate: false);

            if (_scratchPrevPoses.Count > 0)
            {
                for (int i = 0; i < targetCount; i++)
                {
                    if (ContainsInt(_scratchNewCardIndices, i))
                    {
                        continue;
                    }

                    CardView25D view = _activeCards[i];
                    if (view == null || string.IsNullOrEmpty(view.InstanceId))
                    {
                        continue;
                    }

                    for (int p = 0; p < _scratchPrevPoses.Count; p++)
                    {
                        PrevCardPose prev = _scratchPrevPoses[p];
                        if (string.Equals(prev.InstanceId, view.InstanceId, StringComparison.Ordinal))
                        {
                            if (prev.SlotIndex != i)
                            {
                                view.ApplyVisualPoseForSlotShift(prev.AnchoredPos, prev.RotationZ, prev.UniformScale);
                            }
                            break;
                        }
                    }
                }
            }

            if (_scratchNewCardIndices.Count > 0)
            {
                Vector2 drawLocalInHand = _hasCustomDrawOrigin
                    ? (Vector2)RectTransform.InverseTransformPoint(_drawOriginWorldPos)
                    : DefaultDrawLocalFallback;

                for (int dealOrder = 0; dealOrder < _scratchNewCardIndices.Count; dealOrder++)
                {
                    int cardIndex = _scratchNewCardIndices[dealOrder];
                    if (cardIndex < 0 || cardIndex >= _activeCards.Count)
                    {
                        continue;
                    }

                    CardView25D view = _activeCards[cardIndex];
                    if (view == null)
                    {
                        continue;
                    }

                    Vector2 startOffset = drawLocalInHand - view.RestAnchoredPosition;
                    float startRotDeg = -13f + dealOrder * 2.5f;
                    float delaySec = Mathf.Min(MaxDealStaggerDelaySec, dealOrder * CuuChauMotionTokens.StaggerCardDealStepSec);
                    view.PlayDealEntrance(startOffset, startRotDeg, delaySec);
                }
            }
        }

        private void ApplyLayoutPoses(bool snapImmediate)
        {
            if (snapImmediate)
            {
                ForceLayoutImmediate(_hoveredIndex);
            }
            else
            {
                ApplyRestPosesToActiveCards(_hoveredIndex);
            }
        }

        private static bool ContainsInt(List<int> list, int value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    return true;
                }
            }
            return false;
        }

        public void PopulateDemoHand(int hoveredIndex = 2)
        {
            var demoCards = new List<CardInstanceDto>
            {
                new() { Id = "demo_1", CardKey = "dao", NameVi = "Thuốc Hồi Máu", Rank = "3", Suit = "HEART", Category = "BASIC" },
                new() { Id = "demo_2", CardKey = "vo_giai_kha_kich", NameVi = "Chặn Mưu Kế", Rank = "10", Suit = "SPADE", Category = "SCROLL" },
                new() { Id = "demo_3", CardKey = "sat", NameVi = "Đánh Chém", Rank = "7", Suit = "SPADE", Category = "BASIC" },
                new() { Id = "demo_4", CardKey = "thiem", NameVi = "Né Đòn", Rank = "2", Suit = "DIAMOND", Category = "BASIC" },
                new() { Id = "demo_5", CardKey = "bat_quai_tran", NameVi = "Áo Né Tự Động", Rank = "2", Suit = "CLUB", Category = "ARMOR" },
            };

            SetCards(demoCards, dto => dto.CardKey == "dao" || dto.CardKey == "sat" || dto.CardKey == "bat_quai_tran");
            ForceLayoutImmediate(hoveredIndex);
        }

        public void ForceLayoutImmediate(int hoveredIndex = -1)
        {
            int count = _activeCards.Count;
            if (count == 0)
            {
                _hoveredIndex = -1;
                return;
            }

            _hoveredIndex = (hoveredIndex >= 0 && hoveredIndex < count) ? hoveredIndex : -1;
            ComputeFanMetrics(count, out float stepDeg, out float restScale);

            for (int i = 0; i < count; i++)
            {
                CardView25D card = _activeCards[i];
                ComputeCardPose(i, count, stepDeg, restScale, -1, out Vector2 restPos, out float restRot, out float baseScale);
                restPos.x += ComputeNeighborPartingOffset(i, _hoveredIndex);

                bool isHovered = i == _hoveredIndex;
                Vector2 visualPos = isHovered ? restPos + new Vector2(0f, hoverLiftY) : restPos;
                float visualRot = isHovered ? 0f : restRot;
                float visualScale = isHovered ? hoverScale : baseScale;

                card.SetHoverStateImmediate(isHovered);
                card.ForceTransformImmediate(visualPos, visualRot, visualScale, isHovered ? count - 1 : i);
                card.SetRestPose(restPos, restRot, baseScale, i);
            }

            if (_hoveredIndex >= 0 && _hoveredIndex < count)
            {
                _activeCards[_hoveredIndex].transform.SetAsLastSibling();
            }
        }

        public CardView25D GetCardView(int index)
        {
            if (index < 0 || index >= _activeCards.Count)
            {
                return null;
            }
            return _activeCards[index];
        }

        private void EnsureActiveCardCount(int count)
        {
            while (_activeCards.Count > count)
            {
                int lastIdx = _activeCards.Count - 1;
                CardView25D card = _activeCards[lastIdx];
                _activeCards.RemoveAt(lastIdx);
                UnsubscribeCardEvents(card);
                card.gameObject.SetActive(false);
                _cardPool.Add(card);
            }

            while (_activeCards.Count < count)
            {
                CardView25D card;
                if (_cardPool.Count > 0)
                {
                    int poolLast = _cardPool.Count - 1;
                    card = _cardPool[poolLast];
                    _cardPool.RemoveAt(poolLast);
                    card.gameObject.SetActive(true);
                }
                else
                {
                    var go = new GameObject($"HandCard_{_activeCards.Count}", typeof(RectTransform), typeof(CardView25D));
                    go.transform.SetParent(transform, false);
                    card = go.GetComponent<CardView25D>();
                }

                card.name = $"HandCard_{_activeCards.Count}";
                card.ReducedMotion = _reducedMotion;
                card.BuildHierarchyIfNeeded(_catalog, _serifFont, _sansFont, _monoFont);
                SubscribeCardEvents(card);
                _activeCards.Add(card);
            }
        }

        private void SubscribeCardEvents(CardView25D card)
        {
            UnsubscribeCardEvents(card);
            card.OnHoverChanged += HandleCardHoverChanged;
            card.OnClicked += HandleCardClicked;
            card.OnDragMoved += HandleCardDragMoved;
            card.OnReleased += HandleCardReleased;
        }

        private void UnsubscribeCardEvents(CardView25D card)
        {
            if (card == null) return;
            card.OnHoverChanged -= HandleCardHoverChanged;
            card.OnClicked -= HandleCardClicked;
            card.OnDragMoved -= HandleCardDragMoved;
            card.OnReleased -= HandleCardReleased;
        }

        private void HandleCardHoverChanged(CardView25D card, bool hovered)
        {
            int idx = _activeCards.IndexOf(card);
            if (idx < 0) return;

            if (hovered)
            {
                _hoveredIndex = idx;
                ApplyRestPosesToActiveCards(_hoveredIndex);
                card.transform.SetAsLastSibling();
                OnCardHovered?.Invoke(card);
            }
            else if (_hoveredIndex == idx)
            {
                _hoveredIndex = -1;
                ApplyRestPosesToActiveCards(-1);
                OnCardHovered?.Invoke(null);
            }
        }

        private void HandleCardClicked(CardView25D card)
        {
            OnCardClicked?.Invoke(card);
        }

        private void HandleCardDragMoved(CardView25D card, Vector2 screenPos)
        {
            OnCardDragMoved?.Invoke(card, screenPos);
        }

        private void HandleCardReleased(CardView25D card, Vector2 screenPos, bool abovePlayThreshold)
        {
            OnCardReleased?.Invoke(card, screenPos, abovePlayThreshold);
        }

        private void ApplyRestPosesToActiveCards(int hoveredIdx)
        {
            int count = _activeCards.Count;
            if (count == 0) return;

            ComputeFanMetrics(count, out float stepDeg, out float restScale);

            for (int i = 0; i < count; i++)
            {
                CardView25D card = _activeCards[i];
                ComputeCardPose(i, count, stepDeg, restScale, -1, out Vector2 basePos, out float baseRot, out float baseScale);
                float partX = ComputeNeighborPartingOffset(i, hoveredIdx);
                card.SetRestPose(basePos + new Vector2(partX, 0f), baseRot, baseScale, i);

                if (i != hoveredIdx && !card.IsDragging)
                {
                    card.transform.SetSiblingIndex(i);
                }
            }

            if (hoveredIdx >= 0 && hoveredIdx < count)
            {
                _activeCards[hoveredIdx].transform.SetAsLastSibling();
            }
        }

        private void ComputeFanMetrics(int count, out float stepDeg, out float restScale)
        {
            if (count <= 1)
            {
                stepDeg = 0f;
                restScale = baseCardScale;
                return;
            }

            float rectWidth = RectTransform.rect.width;
            float safeSpan = rectWidth > 320f
                ? Mathf.Min(maxHorizontalSpan, rectWidth - 96f)
                : maxHorizontalSpan;

            float stageWidth = ResolveStageWidth();
            if (stageWidth > 640f)
            {
                // Bảo toàn hành lang an toàn giữa ViewerSeat (trái) và ActionDock (phải) ở cả 1920x1080 lẫn 960x600 (1821.5w)
                safeSpan = Mathf.Min(safeSpan, stageWidth - 888f);
            }
            safeSpan = Mathf.Max(320f, safeSpan);

            if (count <= 12)
            {
                float tHand = Mathf.InverseLerp(5f, 12f, count);
                restScale = Mathf.Lerp(baseCardScale, minCardScaleAtMaxHand, tHand);
            }
            else
            {
                restScale = Mathf.Max(0.56f, minCardScaleAtMaxHand - (count - 12) * 0.022f);
            }

            float effectiveRadius = GetEffectiveFanRadius(count);
            float cardScaledWidth = CardView25D.DefaultCardSize.x * restScale;
            float centerToCenterSpan = Mathf.Max(220f, safeSpan - cardScaledWidth);
            float maxHalfRadFromSpan = Mathf.Asin(Mathf.Clamp((centerToCenterSpan * 0.5f) / Mathf.Max(200f, effectiveRadius), 0.05f, 0.92f));
            float maxTotalArcFromSpanDeg = maxHalfRadFromSpan * Mathf.Rad2Deg * 2f;

            float allowedTotalArc = Mathf.Min(maxTotalArcDeg, maxTotalArcFromSpanDeg);
            float targetStep = count <= 7
                ? Mathf.Max(7.1f, maxSingleStepDeg)
                : (count > 12 ? Mathf.Max(1.05f, maxSingleStepDeg * (12f / count)) : maxSingleStepDeg);

            float desiredTotalArc = (count - 1) * targetStep;
            float actualTotalArc = Mathf.Min(desiredTotalArc, allowedTotalArc);

            stepDeg = actualTotalArc / (count - 1);
        }

        private float ResolveStageWidth()
        {
            if (transform.parent is RectTransform parentRt && parentRt.rect.width > 320f)
            {
                return parentRt.rect.width;
            }
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas != null && rootCanvas.transform is RectTransform canvasRt && canvasRt.rect.width > 320f)
            {
                return canvasRt.rect.width;
            }
            return 0f;
        }

        private float ResolveHorizontalCenterOffset()
        {
            // Bù lệch tâm +20px khi ArcFanHandRoot trong scene đặt tại anchoredPosition.x = -18f
            // để quạt bài nằm chính giữa hành lang giữa ViewerSeat và BottomRightActionDock.
            float parentOffsetX = RectTransform.anchoredPosition.x;
            if (parentOffsetX < -6f && parentOffsetX > -36f)
            {
                return 20f;
            }
            return 0f;
        }

        private float GetEffectiveFanRadius(int count)
        {
            if (count <= 12) return fanRadius;
            float extra = Mathf.Min(12, count - 12) * 0.035f;
            return fanRadius * (1f + extra);
        }

        private void ComputeCardPose(
            int index,
            int count,
            float stepDeg,
            float restScale,
            int hoveredIdx,
            out Vector2 anchoredPos,
            out float rotationZDeg,
            out float scale)
        {
            float effectiveRadius = GetEffectiveFanRadius(count);
            float centeredIndex = index - (count - 1) * 0.5f;
            float angleFromUpDeg = centeredIndex * stepDeg;
            float angleRad = angleFromUpDeg * Mathf.Deg2Rad;

            float x = ResolveHorizontalCenterOffset() + effectiveRadius * Mathf.Sin(angleRad);
            float yDrop = effectiveRadius * (1f - Mathf.Cos(angleRad));
            float y = baseCardY - yDrop;

            x += ComputeNeighborPartingOffset(index, hoveredIdx);

            if (index == hoveredIdx)
            {
                anchoredPos = new Vector2(x, y + hoverLiftY);
                rotationZDeg = 0f;
                scale = hoverScale;
            }
            else
            {
                anchoredPos = new Vector2(x, y);
                rotationZDeg = -angleFromUpDeg;
                scale = restScale;
            }
        }

        private float ComputeNeighborPartingOffset(int index, int hoveredIdx)
        {
            if (hoveredIdx < 0 || index == hoveredIdx)
            {
                return 0f;
            }

            int distance = Mathf.Abs(index - hoveredIdx);
            float magnitude = Mathf.Max(neighborMinPartPx, neighborMaxPartPx - (distance - 1) * 6f);
            return index < hoveredIdx ? -magnitude : magnitude;
        }
    }
}
