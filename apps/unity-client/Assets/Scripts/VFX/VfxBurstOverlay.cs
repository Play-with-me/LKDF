using System.Collections.Generic;
using System.Text;
using CuuChau.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CuuChau.VFX
{
    /// <summary>
    /// Lớp phủ VFX nhẹ chạy trực tiếp trên uGUI Canvas dùng Object Pool (0 cấp phát mỗi khung hình):
    /// nổi chữ sát thương/hồi máu, vòng sóng xung kích đồng thau/tia mực, đường bay lá bài cháy mực,
    /// 4 vi hiệu ứng kiếm hiệp (Trảm Nguyệt, Khinh Công Vân Ảnh, Ngọc Linh Khí, Kinh Lôi Chấn),
    /// và biểu ngữ Đại Chiêu Bí Kíp Toàn Bàn (GlobalScrollBanner).
    /// </summary>
    public sealed class VfxBurstOverlay : MonoBehaviour
    {
        private enum WuxiaMicroKind
        {
            SlashArc,
            DodgeMist,
            JadeHealAura,
            ThunderStrike,
        }

        private static readonly Vector2 MiniCardFlightSize = new Vector2(126f, 178f);
        private static readonly Vector2 MiniCardArtSize = new Vector2(118f, 170f);
        private static readonly Color MiniCardPlateColor = new Color(0.14f, 0.10f, 0.07f, 0.96f);
        private static readonly int DissolveAmountShaderId = Shader.PropertyToID("_DissolveAmount");

        // Tọa độ & kích thước chuẩn GlobalScrollBanner (an toàn 0px chồng ghế & 0px che dải 5 Pha ở 1080p, 720p & 960x600)
        private static readonly Vector2 GlobalBannerRestPos = new Vector2(0f, 212f);
        private static readonly Vector2 GlobalBannerSize = new Vector2(548f, 84f);
        private static readonly Vector2 GlobalBannerMedallionPos = new Vector2(-214f, 0f);
        private static readonly Vector2 GlobalBannerMedallionSize = new Vector2(84f, 66f);
        private static readonly Vector2 GlobalBannerMedallionInnerSize = new Vector2(81f, 63f);
        private static readonly Vector2 GlobalBannerCardArtSize = new Vector2(80f, 62f);
        private static readonly Vector2 GlobalBannerTextRestPos = new Vector2(46f, 0f);
        private const float GlobalBannerAuraRestX = -118f;
        private const float GlobalBannerAuraSecondaryRestX = -32f;

        // Bảng màu Huyền Mộc Đồng Cổ & Công Bút Điểm Kim cho GlobalScrollBanner (WCAG AAA, 0 neon)
        private static readonly Color BannerOuterBronzeColor = new Color32(0xC8, 0x9B, 0x4B, 0xF8);    // #C89B4B
        private static readonly Color BannerEbonyBackdropColor = new Color32(0x16, 0x11, 0x0D, 0xF2);  // #16110D @ 0.95
        private static readonly Color BannerMedallionDarkBg = new Color32(0x10, 0x0C, 0x09, 0xFA);     // #100C09
        private static readonly Color BannerTitleIvoryColor = new Color32(0xFA, 0xF3, 0xE3, 0xFF);     // #FAF3E3
        private static readonly Color BannerSubtitleGoldColor = new Color32(0xDE, 0xC7, 0x9C, 0xFF);   // #DEC79C
        private static readonly Color BannerAccentGoldColor = new Color32(0xDF, 0xC0, 0x84, 0xFF);     // #DFC084
        private static readonly Color BannerJadeEyebrowColor = new Color32(0x78, 0xE4, 0xC4, 0xFF);    // Sáng ngọc > 11:1
        private static readonly Color BannerCinnabarAuraColor = new Color32(0xE8, 0x5D, 0x4A, 0x4A);   // #E85D4A dịu
        private static readonly Color BannerJadeAuraColor = new Color32(0x2F, 0xA3, 0x7C, 0x4E);       // #2FA37C dịu
        private static readonly Color BannerGoldMistWashColor = new Color32(0xDF, 0xC0, 0x84, 0x26);   // #DFC084 sương kim
        private static readonly Color BannerCinnabarTrimColor = new Color32(0xE8, 0x5D, 0x4A, 0xC8);   // #E85D4A viền nhấn
        private static readonly Color BannerJadeTrimColor = new Color32(0x2F, 0xA3, 0x7C, 0xCC);       // #2FA37C viền nhấn

        // Bảng màu vi hiệu ứng kiếm hiệp chuẩn 60-30-10 Cửu Châu (WCAG 2.3.1 an toàn, 0 neon)
        private static readonly Color SlashOuterCinnabar = new Color32(0xE8, 0x5D, 0x4A, 0xF2); // #E85D4A
        private static readonly Color SlashInnerGold = new Color32(0xF5, 0xDF, 0xB0, 0xFF);     // #F5DFB0
        private static readonly Color DodgeOuterCeladon = new Color32(0x7D, 0xD3, 0xFC, 0xE0);  // #7DD3FC
        private static readonly Color DodgeInnerSilver = new Color32(0xCB, 0xD5, 0xE1, 0xF0);   // #CBD5E1
        private static readonly Color JadeOuterGlow = new Color32(0x5E, 0xEA, 0xD4, 0xDC);      // #5EEAD4
        private static readonly Color JadeInnerIvory = new Color32(0xD6, 0xFA, 0xF0, 0xEC);
        private static readonly Color ThunderOuterIndigo = new Color32(0x93, 0xC5, 0xFD, 0xF0); // #93C5FD
        private static readonly Color ThunderInnerGold = new Color32(0xF5, 0xEB, 0xD6, 0xFF);   // #F5EBD6

        private const float CardFlightApexLiftPx = 48f;
        private const float CardDissolveDurationSec = 0.28f;

        [Header("Cấu Hình Pool & Kiểu Chữ")]
        [SerializeField, Range(4, 32)] private int numberPoolSize = 12;
        [SerializeField, Range(4, 24)] private int ringPoolSize = 10;
        [SerializeField, Range(4, 16)] private int cardFlightPoolSize = 8;
        [SerializeField, Range(4, 24)] private int microVfxPoolSize = 12;
        [SerializeField] private Sprite customRingSprite;
        [SerializeField] private bool reducedMotion;

        [Header("Thông Số Chuyển Động")]
        [SerializeField, Range(0.3f, 2f)] private float numberDuration = 0.85f;
        [SerializeField, Range(20f, 120f)] private float numberRiseDistance = 54f;
        [SerializeField, Range(0.2f, 1.2f)] private float ringDuration = 0.42f;
        [SerializeField, Range(48f, 260f)] private float ringMaxSize = 156f;

        private sealed class FloatingNumberSlot
        {
            public RectTransform Rect;
            public TextMeshProUGUI Label;
            public bool Active;
            public float Elapsed;
            public float Duration;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public Color BaseColor;
        }

        private sealed class ImpactRingSlot
        {
            public RectTransform Rect;
            public Image RingImage;
            public bool Active;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        private sealed class CardFlightSlot
        {
            public RectTransform Rect;
            public CanvasGroup CanvasGroup;
            public Image OuterBorderImage;
            public Image PlateImage;
            public RectTransform ArtBorderRect;
            public Image ArtBorderImage;
            public RectTransform ArtBackdropRect;
            public Image ArtBackdropImage;
            public RectTransform ArtRect;
            public Image ArtImage;
            public GameObject HeaderRoot;
            public Image RankPillImage;
            public RectTransform RankLabelRect;
            public TextMeshProUGUI RankLabel;
            public Image SuitIconImage;
            public TextMeshProUGUI TitleLabel;
            public Material BurnMaterialTemplate;
            public Material BurnMaterialInstance;
            public bool Active;
            public bool Dissolving;
            public bool DissolveOnArrive;
            public float Elapsed;
            public float FlightDuration;
            public float DissolveDuration;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public Vector2 LaunchDir;
            public Vector2 ApexPos;
            public float StartRot;
        }

        private sealed class WuxiaMicroSlot
        {
            public RectTransform RootRect;
            public RectTransform InnerRect;
            public Image OuterImage;
            public Image InnerImage;
            public WuxiaMicroKind Kind;
            public bool Active;
            public float Elapsed;
            public float Duration;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public Vector2 StartSize;
            public Vector2 EndSize;
            public Vector2 InnerScaleRatio;
            public float StartAngleDeg;
            public float EndAngleDeg;
            public Color OuterBaseColor;
            public Color InnerBaseColor;
        }

        private sealed class GlobalScrollBannerSlot
        {
            public RectTransform RootRect;
            public CanvasGroup CanvasGroup;
            public Image FallbackBorderImage;
            public Image SolidEbonyPlateImage;
            public Image SlicedFrameImage;
            public Image TopAccentTrimImage;
            public Image BottomAccentTrimImage;
            public Image LeftColumnAccentRuleImage;
            public RectTransform AuraPrimaryRect;
            public Image AuraPrimaryImage;
            public RectTransform AuraSecondaryRect;
            public Image AuraSecondaryImage;
            public RectTransform ArtFrameRect;
            public Image MedallionBorderImage;
            public Image MedallionBackdropImage;
            public RectTransform CardArtRect;
            public Image CardArtImage;
            public Image FallbackEmblemImage;
            public RectTransform TextGroupRect;
            public CanvasGroup TextCanvasGroup;
            public TextMeshProUGUI EyebrowLabel;
            public TextMeshProUGUI TitleLabel;
            public TextMeshProUGUI SubtitleLabel;
            public bool Active;
            public float Elapsed;
            public float Duration;
        }

        private readonly List<FloatingNumberSlot> _numberPool = new();
        private readonly List<ImpactRingSlot> _ringPool = new();
        private readonly List<CardFlightSlot> _cardFlightPool = new();
        private readonly List<WuxiaMicroSlot> _microVfxPool = new();
        private GlobalScrollBannerSlot _globalBannerSlot;

        private RectTransform _bannerRect;
        private CanvasGroup _bannerCanvasGroup;
        private RectTransform _bannerArtFrameRect;
        private RectTransform _bannerTextGroupRect;
        private CanvasGroup _bannerTextCanvasGroup;

        private RectTransform _overlayRoot;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _monoFont;
        private Material _autoBurnMaterialTemplate;

        private Sprite _proceduralRingSprite;
        private Texture2D _proceduralRingTexture;
        private Sprite _slashArcSprite;
        private Texture2D _slashArcTexture;
        private Sprite _dodgeMistSprite;
        private Texture2D _dodgeMistTexture;
        private Sprite _jadeAuraSprite;
        private Texture2D _jadeAuraTexture;
        private Sprite _thunderBoltSprite;
        private Texture2D _thunderBoltTexture;

        private bool _initialized;

        public bool ReducedMotion => reducedMotion;
        public bool IsGlobalScrollBannerActive => _globalBannerSlot != null && _globalBannerSlot.Active;

        public void SetReducedMotion(bool enabled)
        {
            reducedMotion = enabled;
            if (reducedMotion)
            {
                for (int i = 0; i < _microVfxPool.Count; i++)
                {
                    _microVfxPool[i].Active = false;
                    if (_microVfxPool[i].RootRect != null)
                    {
                        _microVfxPool[i].RootRect.gameObject.SetActive(false);
                    }
                }

                if (_globalBannerSlot != null && _globalBannerSlot.Active)
                {
                    if (_bannerRect != null)
                    {
                        _bannerRect.localScale = Vector3.one;
                        _bannerRect.anchoredPosition = GlobalBannerRestPos;
                    }
                    if (_bannerArtFrameRect != null)
                    {
                        _bannerArtFrameRect.localScale = Vector3.one;
                    }
                    if (_bannerTextGroupRect != null)
                    {
                        _bannerTextGroupRect.anchoredPosition = GlobalBannerTextRestPos;
                    }
                    if (_bannerTextCanvasGroup != null)
                    {
                        _bannerTextCanvasGroup.alpha = 1f;
                    }
                    if (_globalBannerSlot.AuraPrimaryRect != null)
                    {
                        _globalBannerSlot.AuraPrimaryRect.anchoredPosition = new Vector2(GlobalBannerAuraRestX, 0f);
                    }
                    if (_globalBannerSlot.AuraSecondaryRect != null)
                    {
                        _globalBannerSlot.AuraSecondaryRect.anchoredPosition = new Vector2(GlobalBannerAuraSecondaryRestX, 0f);
                    }
                }
            }
        }

        public void InitializeOverlay(TMP_FontAsset serifFont, TMP_FontAsset monoFont)
        {
            _serifFont = serifFont != null ? serifFont : TMP_Settings.defaultFontAsset;
            _monoFont = monoFont != null ? monoFont : _serifFont;

            if (_overlayRoot == null)
            {
                _overlayRoot = GetComponent<RectTransform>();
                if (_overlayRoot == null)
                {
                    _overlayRoot = gameObject.AddComponent<RectTransform>();
                }
            }

            EnsureRingSprite();
            EnsureMicroVfxSprites();

            if (_initialized)
            {
                if (_cardFlightPool.Count == 0) BuildCardFlightPool();
                if (_microVfxPool.Count == 0) BuildMicroVfxPool();
                if (_globalBannerSlot == null || _globalBannerSlot.RootRect == null) BuildGlobalScrollBannerSlot();
                ApplyFontToPooledLabels();
                return;
            }

            BuildPools();
            _initialized = true;
        }

        public void SpawnFloatingNumber(Vector2 localPos, string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (!_initialized) InitializeOverlay(_serifFont, _monoFont);

            FloatingNumberSlot slot = AcquireNumberSlot();
            if (slot == null) return;

            slot.Active = true;
            slot.Elapsed = 0f;
            slot.Duration = reducedMotion ? Mathf.Min(0.65f, numberDuration) : numberDuration;
            slot.BaseColor = color;

            float horizontalDrift = reducedMotion ? 0f : Random.Range(-18f, 18f);
            float rise = reducedMotion ? 14f : numberRiseDistance;
            slot.StartPos = localPos;
            slot.EndPos = localPos + new Vector2(horizontalDrift, rise);

            slot.Label.font = ContainsOnlyAsciiSymbols(text) && _monoFont != null ? _monoFont : _serifFont;
            slot.Label.text = text;
            slot.Label.color = new Color(color.r, color.g, color.b, 0f);

            slot.Rect.anchoredPosition = localPos;
            slot.Rect.localScale = Vector3.one;
            slot.Rect.SetAsLastSibling();
            slot.Rect.gameObject.SetActive(true);
        }

        public void SpawnImpactRing(Vector2 localPos, Color color)
        {
            if (!_initialized) InitializeOverlay(_serifFont, _monoFont);

            ImpactRingSlot slot = AcquireRingSlot();
            if (slot == null) return;

            slot.Active = true;
            slot.Elapsed = 0f;
            slot.Duration = reducedMotion ? 0.28f : ringDuration;
            slot.BaseColor = color;

            slot.Rect.anchoredPosition = localPos;
            float startSize = reducedMotion ? ringMaxSize * 0.55f : 28f;
            slot.Rect.sizeDelta = new Vector2(startSize, startSize);
            slot.Rect.localScale = Vector3.one;
            slot.Rect.localRotation = Quaternion.identity;
            slot.RingImage.color = new Color(color.r, color.g, color.b, reducedMotion ? 0.35f : 0.9f);
            slot.Rect.gameObject.SetActive(true);
        }

        public void SpawnImpact(Vector2 localPos, Color color)
        {
            SpawnImpactRing(localPos, color);
        }

        public void SpawnImpact(Vector2 localPos, string text, Color textColor, Color ringColor)
        {
            SpawnFloatingNumber(localPos, text, textColor);
            SpawnImpactRing(localPos, ringColor);
        }

        /// <summary>
        /// Quỹ đạo 5 pha chuẩn Disney (Anticipation -> Hermite Arc -> Apex Showcase Hold -> Commit Strike -> Contact Squash)
        /// kèm mặt thẻ bài đầy đủ [Số+Chất] + tranh Công Bút + Tên bài tiếng Việt để mọi người trên bàn đều đọc rõ.
        /// </summary>
        public void SpawnCardFlight(
            Vector2 startLocalPos,
            Vector2 endLocalPos,
            Sprite cardArt,
            string titleVi,
            string rankAndSuitText,
            Sprite suitSprite,
            bool isRedSuit,
            float durationSec = 0.44f)
        {
            SpawnCardFlightCore(
                startLocalPos,
                endLocalPos,
                cardArt,
                titleVi,
                rankAndSuitText,
                suitSprite,
                isRedSuit,
                durationSec,
                burnMaterialTemplate: null,
                dissolveOnArrive: true);
        }

        public void SpawnCardFlight(
            Vector2 startLocalPos,
            Vector2 endLocalPos,
            Sprite cardArt,
            string titleVi,
            string rankAndSuitText,
            Sprite suitSprite,
            bool isRedSuit,
            float durationSec,
            Material burnMaterialTemplate,
            bool dissolveOnArrive = true)
        {
            SpawnCardFlightCore(
                startLocalPos,
                endLocalPos,
                cardArt,
                titleVi,
                rankAndSuitText,
                suitSprite,
                isRedSuit,
                durationSec,
                burnMaterialTemplate,
                dissolveOnArrive);
        }

        public void SpawnCardFlight(
            Sprite cardSprite,
            Vector2 startAnchoredPos,
            Vector2 endAnchoredPos,
            Material burnMaterialTemplate = null,
            bool dissolveOnArrive = false,
            float duration = 0.22f)
        {
            SpawnCardFlightCore(
                startAnchoredPos,
                endAnchoredPos,
                cardSprite,
                titleVi: null,
                rankAndSuitText: null,
                suitSprite: null,
                isRedSuit: false,
                durationSec: duration,
                burnMaterialTemplate: burnMaterialTemplate,
                dissolveOnArrive: dissolveOnArrive);
        }

        private void SpawnCardFlightCore(
            Vector2 startLocalPos,
            Vector2 endLocalPos,
            Sprite cardArt,
            string titleVi,
            string rankAndSuitText,
            Sprite suitSprite,
            bool isRedSuit,
            float durationSec,
            Material burnMaterialTemplate,
            bool dissolveOnArrive)
        {
            if (!_initialized) InitializeOverlay(_serifFont, _monoFont);
            if (_cardFlightPool.Count == 0) BuildCardFlightPool();

            CardFlightSlot slot = AcquireCardFlightSlot();
            if (slot == null) return;

            DetachFlightSlotMaterials(slot);

            float flightDur = reducedMotion
                ? Mathf.Max(0.18f, durationSec * 0.60f)
                : Mathf.Max(0.32f, durationSec);

            slot.Active = true;
            slot.Dissolving = false;
            slot.DissolveOnArrive = dissolveOnArrive;
            slot.Elapsed = 0f;
            slot.FlightDuration = flightDur;
            slot.DissolveDuration = reducedMotion ? 0.16f : 0.22f;

            Material resolvedTemplate = burnMaterialTemplate != null
                ? burnMaterialTemplate
                : (dissolveOnArrive ? EnsureAutoBurnMaterialTemplate() : null);

            if (slot.BurnMaterialTemplate != resolvedTemplate)
            {
                DestroySlotBurnInstance(slot);
                slot.BurnMaterialTemplate = resolvedTemplate;
            }

            Vector2 delta = endLocalPos - startLocalPos;
            slot.StartPos = startLocalPos;
            slot.EndPos = endLocalPos;
            slot.LaunchDir = delta.sqrMagnitude > 4f ? delta.normalized : Vector2.up;
            slot.ApexPos = Vector2.Lerp(
                Vector2.Lerp(startLocalPos, endLocalPos, 0.52f),
                new Vector2(0f, 34f),
                0.38f) + Vector2.up * 36f;
            slot.StartRot = Mathf.Clamp(-slot.LaunchDir.x * 11f, -12f, 12f);

            bool hasRichHeader = !string.IsNullOrWhiteSpace(titleVi)
                || !string.IsNullOrWhiteSpace(rankAndSuitText)
                || suitSprite != null;

            if (slot.HeaderRoot != null)
            {
                slot.HeaderRoot.SetActive(hasRichHeader);
            }

            if (slot.PlateImage != null)
            {
                slot.PlateImage.color = hasRichHeader ? CuuChauPalette.XuanParchment : MiniCardPlateColor;
            }

            if (slot.ArtBorderRect != null && slot.ArtBackdropRect != null && slot.ArtRect != null)
            {
                if (hasRichHeader)
                {
                    slot.ArtBorderRect.anchoredPosition = new Vector2(0f, -15f);
                    slot.ArtBorderRect.sizeDelta = new Vector2(114f, 132f);
                    slot.ArtBackdropRect.anchoredPosition = new Vector2(0f, -15f);
                    slot.ArtBackdropRect.sizeDelta = new Vector2(112f, 130f);
                    slot.ArtRect.anchoredPosition = new Vector2(0f, -15f);
                    slot.ArtRect.sizeDelta = new Vector2(112f, 130f);
                }
                else
                {
                    slot.ArtBorderRect.anchoredPosition = Vector2.zero;
                    slot.ArtBorderRect.sizeDelta = MiniCardArtSize + new Vector2(2f, 2f);
                    slot.ArtBackdropRect.anchoredPosition = Vector2.zero;
                    slot.ArtBackdropRect.sizeDelta = MiniCardArtSize;
                    slot.ArtRect.anchoredPosition = Vector2.zero;
                    slot.ArtRect.sizeDelta = MiniCardArtSize;
                }
            }

            if (slot.ArtImage != null)
            {
                slot.ArtImage.sprite = cardArt;
                slot.ArtImage.color = Color.white;
                slot.ArtImage.preserveAspect = !hasRichHeader;
                slot.ArtImage.enabled = cardArt != null;
            }

            if (hasRichHeader)
            {
                Color suitTint = isRedSuit ? CuuChauPalette.SuitRedBright : CuuChauPalette.SuitBlackOnDark;
                if (slot.RankLabel != null)
                {
                    if (slot.RankLabel.font == null && _monoFont != null) slot.RankLabel.font = _monoFont;
                    slot.RankLabel.text = SanitizeSafeBannerText(rankAndSuitText, "?");
                    slot.RankLabel.color = suitTint;
                }
                if (slot.RankLabelRect != null)
                {
                    slot.RankLabelRect.anchorMin = suitSprite != null ? new Vector2(0f, 0.44f) : Vector2.zero;
                    slot.RankLabelRect.anchorMax = Vector2.one;
                    slot.RankLabelRect.offsetMin = Vector2.zero;
                    slot.RankLabelRect.offsetMax = Vector2.zero;
                }
                if (slot.SuitIconImage != null)
                {
                    slot.SuitIconImage.sprite = suitSprite;
                    slot.SuitIconImage.color = suitTint;
                    slot.SuitIconImage.enabled = suitSprite != null;
                }
                if (slot.TitleLabel != null)
                {
                    if (slot.TitleLabel.font == null && _serifFont != null) slot.TitleLabel.font = _serifFont;
                    slot.TitleLabel.text = SanitizeSafeBannerText(titleVi, "Chiêu Thức");
                    slot.TitleLabel.color = CuuChauPalette.ObsidianInk;
                }
            }

            if (slot.CanvasGroup != null)
            {
                slot.CanvasGroup.alpha = 1f;
            }

            slot.Rect.sizeDelta = MiniCardFlightSize;
            slot.Rect.anchoredPosition = startLocalPos;
            slot.Rect.localRotation = reducedMotion ? Quaternion.identity : Quaternion.Euler(0f, 0f, slot.StartRot);
            slot.Rect.localScale = reducedMotion ? Vector3.one : new Vector3(0.94f, 0.94f, 1f);
            slot.Rect.SetAsLastSibling();
            slot.Rect.gameObject.SetActive(true);
        }

        /// <summary>
        /// Vệt kiếm cung trăng chéo Chu Sa - Hoàng Kim (#E85D4A + #F5DFB0, 0.20s) cho Kiếm Trảm / HitSlash.
        /// </summary>
        public void SpawnSlashArc(Vector2 anchoredPos)
        {
            if (reducedMotion) return;
            EnsureInitializedForMicroVfx();

            WuxiaMicroSlot slot = AcquireMicroSlot();
            if (slot == null) return;

            ActivateMicroSlot(
                slot,
                WuxiaMicroKind.SlashArc,
                _slashArcSprite,
                duration: 0.20f,
                startPos: anchoredPos + new Vector2(-10f, 10f),
                endPos: anchoredPos + new Vector2(8f, -8f),
                startSize: new Vector2(132f, 132f),
                endSize: new Vector2(174f, 174f),
                innerRatio: new Vector2(0.76f, 0.72f),
                startAngleDeg: -42f,
                endAngleDeg: -26f,
                outerColor: SlashOuterCinnabar,
                innerColor: SlashInnerGold);
        }

        /// <summary>
        /// Gợn sóng khinh công lụa Thanh Ngọc - Bạc Sương (#7DD3FC / #CBD5E1, 0.22s) khi né bằng Thân Pháp.
        /// </summary>
        public void SpawnDodgeMist(Vector2 anchoredPos)
        {
            if (reducedMotion) return;
            EnsureInitializedForMicroVfx();

            WuxiaMicroSlot slot = AcquireMicroSlot();
            if (slot == null) return;

            ActivateMicroSlot(
                slot,
                WuxiaMicroKind.DodgeMist,
                _dodgeMistSprite,
                duration: 0.22f,
                startPos: anchoredPos + new Vector2(-8f, -2f),
                endPos: anchoredPos + new Vector2(16f, 6f),
                startSize: new Vector2(114f, 114f),
                endSize: new Vector2(158f, 158f),
                innerRatio: new Vector2(0.80f, 0.80f),
                startAngleDeg: 8f,
                endAngleDeg: -10f,
                outerColor: DodgeOuterCeladon,
                innerColor: DodgeInnerSilver);
        }

        /// <summary>
        /// Hào quang linh khí ngọc bích thăng hoa (#5EEAD4, 0.24s) khi hồi Sinh Lực (+1).
        /// </summary>
        public void SpawnJadeHealAura(Vector2 anchoredPos)
        {
            if (reducedMotion) return;
            EnsureInitializedForMicroVfx();

            WuxiaMicroSlot slot = AcquireMicroSlot();
            if (slot == null) return;

            ActivateMicroSlot(
                slot,
                WuxiaMicroKind.JadeHealAura,
                _jadeAuraSprite,
                duration: 0.24f,
                startPos: anchoredPos + new Vector2(0f, -8f),
                endPos: anchoredPos + new Vector2(0f, 22f),
                startSize: new Vector2(102f, 102f),
                endSize: new Vector2(146f, 146f),
                innerRatio: new Vector2(0.68f, 0.72f),
                startAngleDeg: 0f,
                endAngleDeg: 0f,
                outerColor: JadeOuterGlow,
                innerColor: JadeInnerIvory);
        }

        /// <summary>
        /// Tia lôi đình thẳng đứng Bạch Kim - Lam Chàm (#F5EBD6 + #93C5FD, 0.19s) cho Thiên Lôi Kiếp / Kinh Lôi Chấn.
        /// </summary>
        public void SpawnThunderStrike(Vector2 anchoredPos)
        {
            if (reducedMotion) return;
            EnsureInitializedForMicroVfx();

            WuxiaMicroSlot slot = AcquireMicroSlot();
            if (slot == null) return;

            ActivateMicroSlot(
                slot,
                WuxiaMicroKind.ThunderStrike,
                _thunderBoltSprite,
                duration: 0.19f,
                startPos: anchoredPos + new Vector2(0f, 32f),
                endPos: anchoredPos + new Vector2(0f, 12f),
                startSize: new Vector2(118f, 192f),
                endSize: new Vector2(138f, 206f),
                innerRatio: new Vector2(0.64f, 0.96f),
                startAngleDeg: -3f,
                endAngleDeg: 0f,
                outerColor: ThunderOuterIndigo,
                innerColor: ThunderInnerGold);
        }

        /// <summary>
        /// Phát biểu ngữ Đại Chiêu Bí Kíp Toàn Bàn (Vạn Tiễn / Nam Man / Đào Viên / Thiên Bảo / Quyết Đấu / Hóa Giải)
        /// tại hành lang an toàn trung tâm trên (0, +178) kích thước (548x96), không chặn thao tác chuột.
        /// </summary>
        public void SpawnGlobalScrollBanner(
            string eyebrowVi,
            string scrollTitleVi,
            string effectSummaryVi,
            Sprite cardArtSprite,
            bool isJadeSupportTheme = false,
            Sprite frame9SliceSprite = null,
            float duration = 1.35f)
        {
            EnsureInitializedForGlobalBanner();
            if (_globalBannerSlot == null || _globalBannerSlot.RootRect == null) return;

            BindGlobalScrollBannerContent(
                _globalBannerSlot,
                eyebrowVi,
                scrollTitleVi,
                effectSummaryVi,
                cardArtSprite,
                isJadeSupportTheme,
                frame9SliceSprite);

            float safeDuration = Mathf.Max(0.05f, duration);
            _globalBannerSlot.Active = true;
            _globalBannerSlot.Elapsed = 0f;
            _globalBannerSlot.Duration = reducedMotion
                ? Mathf.Min(0.95f, safeDuration)
                : safeDuration;

            if (_bannerRect != null)
            {
                _bannerRect.anchoredPosition = reducedMotion
                    ? GlobalBannerRestPos
                    : new Vector2(GlobalBannerRestPos.x, 222f);
                _bannerRect.localRotation = Quaternion.identity;
                _bannerRect.localScale = reducedMotion
                    ? Vector3.one
                    : new Vector3(0.88f, 0.95f, 1f);
            }

            if (_bannerCanvasGroup != null)
            {
                _bannerCanvasGroup.alpha = 0f;
            }

            if (_bannerArtFrameRect != null)
            {
                _bannerArtFrameRect.localScale = reducedMotion ? Vector3.one : Vector3.one * 1.13f;
            }

            if (_bannerTextGroupRect != null)
            {
                _bannerTextGroupRect.anchoredPosition = reducedMotion
                    ? GlobalBannerTextRestPos
                    : GlobalBannerTextRestPos + new Vector2(6f, 0f);
            }

            if (_bannerTextCanvasGroup != null)
            {
                _bannerTextCanvasGroup.alpha = reducedMotion ? 1f : 0f;
            }

            if (_globalBannerSlot.AuraPrimaryRect != null)
            {
                float startAuraX = reducedMotion ? GlobalBannerAuraRestX : GlobalBannerAuraRestX - 18f;
                _globalBannerSlot.AuraPrimaryRect.anchoredPosition = new Vector2(startAuraX, 0f);
            }

            if (_globalBannerSlot.AuraSecondaryRect != null)
            {
                float startSecX = reducedMotion ? GlobalBannerAuraSecondaryRestX : GlobalBannerAuraSecondaryRestX + 10.8f;
                _globalBannerSlot.AuraSecondaryRect.anchoredPosition = new Vector2(startSecX, 0f);
            }

            _globalBannerSlot.RootRect.SetAsLastSibling();
            _globalBannerSlot.RootRect.gameObject.SetActive(true);
        }

        /// <summary>
        /// Đưa biểu ngữ Đại Chiêu Bí Kíp Toàn Bàn về ngay trạng thái giữ tĩnh giữa chặng (alpha = 1, scale = 1)
        /// để phục vụ chụp ảnh kiểm chứng GPU trực tiếp trong Editor không cần chờ Update().
        /// </summary>
        public void PreviewGlobalScrollBannerImmediate(
            string eyebrowVi,
            string scrollTitleVi,
            string effectSummaryVi,
            Sprite cardArtSprite,
            bool isJadeSupportTheme = false,
            Sprite frame9SliceSprite = null)
        {
            EnsureInitializedForGlobalBanner();
            if (_globalBannerSlot == null || _globalBannerSlot.RootRect == null) return;

            BindGlobalScrollBannerContent(
                _globalBannerSlot,
                eyebrowVi,
                scrollTitleVi,
                effectSummaryVi,
                cardArtSprite,
                isJadeSupportTheme,
                frame9SliceSprite);

            _globalBannerSlot.Active = true;
            _globalBannerSlot.Elapsed = 0.35f;
            _globalBannerSlot.Duration = 2.0f;

            if (_bannerCanvasGroup != null)
            {
                _bannerCanvasGroup.alpha = 1f;
            }

            if (_bannerRect != null)
            {
                _bannerRect.anchoredPosition = GlobalBannerRestPos;
                _bannerRect.localRotation = Quaternion.identity;
                _bannerRect.localScale = Vector3.one;
            }

            if (_bannerArtFrameRect != null)
            {
                _bannerArtFrameRect.localScale = Vector3.one;
            }

            if (_bannerTextGroupRect != null)
            {
                _bannerTextGroupRect.anchoredPosition = GlobalBannerTextRestPos;
            }

            if (_bannerTextCanvasGroup != null)
            {
                _bannerTextCanvasGroup.alpha = 1f;
            }

            if (_globalBannerSlot.AuraPrimaryRect != null)
            {
                _globalBannerSlot.AuraPrimaryRect.anchoredPosition = new Vector2(GlobalBannerAuraRestX, 0f);
            }

            if (_globalBannerSlot.AuraSecondaryRect != null)
            {
                _globalBannerSlot.AuraSecondaryRect.anchoredPosition = new Vector2(GlobalBannerAuraSecondaryRestX, 0f);
            }

            _globalBannerSlot.RootRect.SetAsLastSibling();
            _globalBannerSlot.RootRect.gameObject.SetActive(true);
        }

        /// <summary>
        /// Ẩn ngay biểu ngữ Đại Chiêu Bí Kíp Toàn Bàn.
        /// </summary>
        public void HideGlobalScrollBanner()
        {
            if (_globalBannerSlot == null) return;

            _globalBannerSlot.Active = false;
            _globalBannerSlot.Elapsed = 0f;

            if (_bannerCanvasGroup != null)
            {
                _bannerCanvasGroup.alpha = 0f;
            }

            if (_globalBannerSlot.RootRect != null)
            {
                _globalBannerSlot.RootRect.gameObject.SetActive(false);
            }
        }

        public void ClearAllActiveBursts()
        {
            ClearActiveEffects();
        }

        public void ClearActiveEffects()
        {
            for (int i = 0; i < _numberPool.Count; i++)
            {
                _numberPool[i].Active = false;
                if (_numberPool[i].Rect != null) _numberPool[i].Rect.gameObject.SetActive(false);
            }

            for (int i = 0; i < _ringPool.Count; i++)
            {
                _ringPool[i].Active = false;
                if (_ringPool[i].Rect != null) _ringPool[i].Rect.gameObject.SetActive(false);
            }

            for (int i = 0; i < _cardFlightPool.Count; i++)
            {
                CardFlightSlot slot = _cardFlightPool[i];
                slot.Active = false;
                slot.Dissolving = false;
                DetachFlightSlotMaterials(slot);
                if (slot.CanvasGroup != null) slot.CanvasGroup.alpha = 1f;
                if (slot.Rect != null) slot.Rect.gameObject.SetActive(false);
            }

            for (int i = 0; i < _microVfxPool.Count; i++)
            {
                _microVfxPool[i].Active = false;
                if (_microVfxPool[i].RootRect != null) _microVfxPool[i].RootRect.gameObject.SetActive(false);
            }

            HideGlobalScrollBanner();
        }

        private void Update()
        {
            if (!_initialized) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            UpdateFloatingNumbers(dt);
            UpdateImpactRings(dt);
            UpdateCardFlights(dt);
            UpdateMicroVfx(dt);
            UpdateGlobalScrollBanner(dt);
        }

        private void UpdateFloatingNumbers(float dt)
        {
            for (int i = 0; i < _numberPool.Count; i++)
            {
                FloatingNumberSlot slot = _numberPool[i];
                if (!slot.Active) continue;

                slot.Elapsed += dt;
                float u = Mathf.Clamp01(slot.Elapsed / Mathf.Max(0.01f, slot.Duration));

                float easeOut = 1f - (1f - u) * (1f - u) * (1f - u);
                slot.Rect.anchoredPosition = Vector2.LerpUnclamped(slot.StartPos, slot.EndPos, easeOut);

                if (reducedMotion)
                {
                    slot.Rect.localScale = Vector3.one;
                }
                else
                {
                    float pop = u < 0.2f
                        ? EaseOutBack(u / 0.2f)
                        : Mathf.Lerp(1.06f, 0.96f, (u - 0.2f) / 0.8f);
                    float clampedScale = Mathf.Clamp(pop, 0.82f, 1.24f);
                    slot.Rect.localScale = new Vector3(clampedScale, clampedScale, 1f);
                }

                float alpha;
                if (u < 0.14f)
                {
                    alpha = u / 0.14f;
                }
                else if (u > 0.65f)
                {
                    alpha = 1f - (u - 0.65f) / 0.35f;
                }
                else
                {
                    alpha = 1f;
                }

                Color c = slot.BaseColor;
                c.a = Mathf.Clamp01(alpha) * slot.BaseColor.a;
                slot.Label.color = c;

                if (u >= 1f)
                {
                    slot.Active = false;
                    slot.Rect.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateImpactRings(float dt)
        {
            for (int i = 0; i < _ringPool.Count; i++)
            {
                ImpactRingSlot slot = _ringPool[i];
                if (!slot.Active) continue;

                slot.Elapsed += dt;
                float u = Mathf.Clamp01(slot.Elapsed / Mathf.Max(0.01f, slot.Duration));
                float easeOut = 1f - (1f - u) * (1f - u);

                if (reducedMotion)
                {
                    float size = ringMaxSize * 0.62f;
                    slot.Rect.sizeDelta = new Vector2(size, size);
                    Color c = slot.BaseColor;
                    c.a = (1f - u) * 0.32f * slot.BaseColor.a;
                    slot.RingImage.color = c;
                }
                else
                {
                    float size = Mathf.Lerp(28f, ringMaxSize, easeOut);
                    slot.Rect.sizeDelta = new Vector2(size, size);
                    slot.Rect.localRotation = Quaternion.Euler(0f, 0f, u * 26f);

                    Color c = slot.BaseColor;
                    c.a = (1f - easeOut) * 0.92f * slot.BaseColor.a;
                    slot.RingImage.color = c;
                }

                if (u >= 1f)
                {
                    slot.Active = false;
                    slot.Rect.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateCardFlights(float dt)
        {
            for (int i = 0; i < _cardFlightPool.Count; i++)
            {
                CardFlightSlot slot = _cardFlightPool[i];
                if (!slot.Active) continue;

                slot.Elapsed += dt;
                float flightDur = Mathf.Max(0.01f, slot.FlightDuration);

                if (slot.Elapsed <= flightDur)
                {
                    float u = Mathf.Clamp01(slot.Elapsed / flightDur);

                    if (reducedMotion)
                    {
                        float tRm = CuuChauMotionTokens.EaseOutStrong(u);
                        slot.Rect.anchoredPosition = Vector2.LerpUnclamped(slot.StartPos, slot.EndPos, tRm);
                        slot.Rect.localScale = Vector3.one;
                        slot.Rect.localRotation = Quaternion.identity;
                        if (slot.CanvasGroup != null) slot.CanvasGroup.alpha = 1f;
                    }
                    else
                    {
                        Vector2 pullbackPos = slot.StartPos - 11f * slot.LaunchDir;
                        Vector2 m0 = (slot.ApexPos - pullbackPos) * 1.35f + Vector2.up * 28f;
                        Vector2 m1 = (slot.EndPos - slot.StartPos) * 0.22f;
                        float apexEntryRot = Mathf.Clamp(-m1.x * 0.025f, -13f, 13f);
                        Vector2 apexHoldEnd = slot.ApexPos + (slot.EndPos - slot.ApexPos) * 0.10f;

                        Vector2 pos;
                        float rot;
                        Vector3 scale;

                        if (u <= 0.10f)
                        {
                            // Phase 1: Anticipation (pullback + cocked wrist tilt)
                            float p = u / 0.10f;
                            float anti = CuuChauMotionTokens.EaseInAnticipation(p);
                            pos = slot.StartPos - 11f * slot.LaunchDir * anti;
                            rot = Mathf.Lerp(slot.StartRot, slot.StartRot * 1.25f, anti);
                            float s = Mathf.Lerp(0.94f, 1.01f, anti);
                            scale = new Vector3(s, s, 1f);
                        }
                        else if (u <= 0.38f)
                        {
                            // Phase 2: Hermite Arc Launch into central table showcase corridor
                            float p = (u - 0.10f) / 0.28f;
                            pos = CuuChauMotionTokens.HermitePosition(pullbackPos, m0, slot.ApexPos, m1, p);
                            Vector2 tangent = CuuChauMotionTokens.HermiteTangent(pullbackPos, m0, slot.ApexPos, m1, p);
                            float bankRot = Mathf.Clamp(-tangent.x * 0.025f, -13f, 13f);
                            rot = Mathf.Lerp(
                                slot.StartRot * 1.25f,
                                bankRot,
                                CuuChauMotionTokens.EaseOutStrong(Mathf.Clamp01(p * 3f)));
                            scale = CuuChauMotionTokens.VolumePreservingScale(
                                Mathf.Lerp(1.01f, 1.08f, p),
                                1.045f * (1f - p) + 1f * p,
                                0.05f);
                        }
                        else if (u <= 0.52f)
                        {
                            // Phase 3: Crisp Apex Glance (no awkward long pause blocking center)
                            float p = (u - 0.38f) / 0.14f;
                            pos = Vector2.Lerp(slot.ApexPos, apexHoldEnd, p);
                            rot = Mathf.Lerp(apexEntryRot, 0f, CuuChauMotionTokens.EaseOutStrong(p));
                            scale = new Vector3(1.08f, 1.08f, 1f);
                        }
                        else if (u <= 0.88f)
                        {
                            // Phase 4: Accelerated Commit Strike toward target seat / discard pile
                            float p = (u - 0.52f) / 0.36f;
                            float moveT = CuuChauMotionTokens.EaseInOutMove(p);
                            pos = Vector2.LerpUnclamped(apexHoldEnd, slot.EndPos, moveT);
                            rot = Mathf.Clamp(-(slot.EndPos.x - slot.ApexPos.x) * 0.022f, -10f, 10f)
                                * Mathf.Sin(p * Mathf.PI);
                            float s = Mathf.Lerp(1.08f, 0.96f, moveT);
                            scale = new Vector3(s, s, 1f);
                        }
                        else
                        {
                            // Phase 5: Contact Squash pinned at EndPos
                            float p = (u - 0.88f) / 0.12f;
                            pos = slot.EndPos;
                            rot = 0f;
                            scale = CuuChauMotionTokens.VolumePreservingScale(
                                0.96f,
                                Mathf.Lerp(0.91f, 1f, CuuChauMotionTokens.EaseOutStrong(p)),
                                0.08f);
                        }

                        slot.Rect.anchoredPosition = pos;
                        slot.Rect.localRotation = Quaternion.Euler(0f, 0f, rot);
                        slot.Rect.localScale = scale;
                        if (slot.CanvasGroup != null) slot.CanvasGroup.alpha = 1f;
                    }
                }
                else
                {
                    slot.Rect.anchoredPosition = slot.EndPos;
                    slot.Rect.localRotation = Quaternion.identity;
                    slot.Rect.localScale = reducedMotion ? Vector3.one : new Vector3(0.96f, 0.96f, 1f);

                    if (!slot.DissolveOnArrive)
                    {
                        DetachFlightSlotMaterials(slot);
                        if (slot.CanvasGroup != null) slot.CanvasGroup.alpha = 1f;
                        slot.Dissolving = false;
                        slot.Active = false;
                        slot.Rect.gameObject.SetActive(false);
                        continue;
                    }

                    if (!slot.Dissolving)
                    {
                        BeginCardFlightDissolve(slot);
                    }

                    float dissolveSpan = Mathf.Max(0.01f, slot.DissolveDuration);
                    float dissolveT = Mathf.Clamp01((slot.Elapsed - flightDur) / dissolveSpan);
                    if (slot.BurnMaterialInstance != null && slot.BurnMaterialInstance.HasProperty(DissolveAmountShaderId))
                    {
                        slot.BurnMaterialInstance.SetFloat(DissolveAmountShaderId, dissolveT);
                    }

                    if (slot.CanvasGroup != null)
                    {
                        slot.CanvasGroup.alpha = reducedMotion
                            ? 1f - CuuChauMotionTokens.EaseOutStrong(dissolveT)
                            : 1f - dissolveT * dissolveT;
                    }

                    if (dissolveT >= 1f)
                    {
                        DetachFlightSlotMaterials(slot);
                        if (slot.CanvasGroup != null) slot.CanvasGroup.alpha = 1f;
                        slot.Dissolving = false;
                        slot.Active = false;
                        slot.Rect.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void UpdateMicroVfx(float dt)
        {
            for (int i = 0; i < _microVfxPool.Count; i++)
            {
                WuxiaMicroSlot slot = _microVfxPool[i];
                if (!slot.Active) continue;

                if (reducedMotion)
                {
                    slot.Active = false;
                    slot.RootRect.gameObject.SetActive(false);
                    continue;
                }

                slot.Elapsed += dt;
                float u = Mathf.Clamp01(slot.Elapsed / Mathf.Max(0.01f, slot.Duration));
                float easeOut = 1f - (1f - u) * (1f - u) * (1f - u);

                Vector2 curSize = Vector2.LerpUnclamped(slot.StartSize, slot.EndSize, easeOut);
                slot.RootRect.anchoredPosition = Vector2.LerpUnclamped(slot.StartPos, slot.EndPos, easeOut);
                slot.RootRect.sizeDelta = curSize;
                slot.RootRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(slot.StartAngleDeg, slot.EndAngleDeg, easeOut));

                slot.InnerRect.sizeDelta = new Vector2(
                    curSize.x * slot.InnerScaleRatio.x,
                    curSize.y * slot.InnerScaleRatio.y);

                float alphaEnvelope = slot.Kind == WuxiaMicroKind.ThunderStrike
                    ? (u < 0.16f ? u / 0.16f : 1f - (u - 0.16f) / 0.84f)
                    : Mathf.Sin(u * Mathf.PI);

                float clampedAlpha = Mathf.Clamp01(alphaEnvelope);
                Color outerCol = slot.OuterBaseColor;
                outerCol.a *= clampedAlpha;
                slot.OuterImage.color = outerCol;

                Color innerCol = slot.InnerBaseColor;
                innerCol.a *= Mathf.Clamp01(clampedAlpha * 1.12f);
                slot.InnerImage.color = innerCol;

                if (u >= 1f)
                {
                    slot.Active = false;
                    slot.RootRect.gameObject.SetActive(false);
                }
            }
        }

        private void EnsureInitializedForMicroVfx()
        {
            if (!_initialized)
            {
                InitializeOverlay(_serifFont, _monoFont);
            }
            else
            {
                EnsureMicroVfxSprites();
                if (_microVfxPool.Count == 0)
                {
                    BuildMicroVfxPool();
                }
            }
        }

        private void EnsureInitializedForGlobalBanner()
        {
            if (!_initialized)
            {
                InitializeOverlay(_serifFont, _monoFont);
            }
            else
            {
                EnsureMicroVfxSprites();
                EnsureGlobalBannerBuilt();
            }
        }

        private void EnsureGlobalBannerBuilt()
        {
            if (_globalBannerSlot == null || _globalBannerSlot.RootRect == null)
            {
                BuildGlobalScrollBannerSlot();
            }
        }

        private void UpdateGlobalScrollBanner(float dt)
        {
            if (_globalBannerSlot == null || !_globalBannerSlot.Active || _bannerRect == null)
            {
                return;
            }

            _globalBannerSlot.Elapsed += dt;
            float elapsed = _globalBannerSlot.Elapsed;
            float duration = Mathf.Max(0.05f, _globalBannerSlot.Duration);

            if (elapsed >= duration)
            {
                HideGlobalScrollBanner();
                return;
            }

            if (reducedMotion)
            {
                float rmIntroSec = Mathf.Min(0.10f, duration * 0.35f);
                float rmOutroSec = Mathf.Min(0.18f, duration * 0.45f);
                float rmOutroStart = Mathf.Max(rmIntroSec, duration - rmOutroSec);

                _bannerRect.localScale = Vector3.one;
                _bannerRect.anchoredPosition = GlobalBannerRestPos;

                if (_bannerArtFrameRect != null)
                {
                    _bannerArtFrameRect.localScale = Vector3.one;
                }
                if (_bannerTextGroupRect != null)
                {
                    _bannerTextGroupRect.anchoredPosition = GlobalBannerTextRestPos;
                }
                if (_bannerTextCanvasGroup != null)
                {
                    _bannerTextCanvasGroup.alpha = 1f;
                }

                if (_globalBannerSlot.AuraPrimaryRect != null)
                {
                    _globalBannerSlot.AuraPrimaryRect.anchoredPosition = new Vector2(GlobalBannerAuraRestX, 0f);
                }
                if (_globalBannerSlot.AuraSecondaryRect != null)
                {
                    _globalBannerSlot.AuraSecondaryRect.anchoredPosition = new Vector2(GlobalBannerAuraSecondaryRestX, 0f);
                }

                float rmAlpha;
                if (elapsed < rmIntroSec)
                {
                    rmAlpha = CuuChauMotionTokens.EaseOutStrong(elapsed / Mathf.Max(0.001f, rmIntroSec));
                }
                else if (elapsed >= rmOutroStart)
                {
                    float outSpan = Mathf.Max(0.001f, duration - rmOutroStart);
                    rmAlpha = 1f - CuuChauMotionTokens.EaseOutStrong((elapsed - rmOutroStart) / outSpan);
                }
                else
                {
                    rmAlpha = 1f;
                }

                if (_bannerCanvasGroup != null)
                {
                    _bannerCanvasGroup.alpha = rmAlpha;
                }
                return;
            }

            // Primary unfurl (0..0.195s) + silk outro
            float p0 = Mathf.Clamp01(elapsed / 0.195f);
            float outroSec = Mathf.Min(0.24f, duration * 0.45f);
            float outroStart = Mathf.Max(0.22f, duration - outroSec);

            if (elapsed < outroStart)
            {
                float sx = Mathf.LerpUnclamped(0.88f, 1f, CuuChauMotionTokens.EaseDrawer(p0));
                float sy = Mathf.LerpUnclamped(0.95f, 1f, CuuChauMotionTokens.EaseOutStrong(p0));
                float posY = Mathf.LerpUnclamped(222f, GlobalBannerRestPos.y, CuuChauMotionTokens.EaseOutStrong(p0));

                _bannerRect.localScale = new Vector3(sx, sy, 1f);
                _bannerRect.anchoredPosition = new Vector2(GlobalBannerRestPos.x, posY);

                if (_bannerCanvasGroup != null)
                {
                    _bannerCanvasGroup.alpha = CuuChauMotionTokens.EaseOutStrong(Mathf.Clamp01(elapsed / 0.11f));
                }
            }
            else
            {
                float outSpan = Mathf.Max(0.001f, duration - outroStart);
                float kOut = Mathf.Clamp01((elapsed - outroStart) / outSpan);
                float easeOut = CuuChauMotionTokens.EaseOutStrong(kOut);

                _bannerRect.localScale = Vector3.one;
                _bannerRect.anchoredPosition = GlobalBannerRestPos + new Vector2(0f, 8f * easeOut);

                if (_bannerCanvasGroup != null)
                {
                    _bannerCanvasGroup.alpha = 1f - easeOut;
                }
            }

            // Secondary A (+0.032s delay, 0.150s duration): CardArtMedallion subtle stamp settle
            if (_bannerArtFrameRect != null)
            {
                float pA = Mathf.Clamp01((elapsed - 0.032f) / 0.150f);
                float artScale = Mathf.LerpUnclamped(1.13f, 1f, CuuChauMotionTokens.EaseOutBackSubtle(pA, 1.08f));
                _bannerArtFrameRect.localScale = new Vector3(artScale, artScale, 1f);
            }

            // Secondary B (+0.055s delay, 0.155s duration): RightTextColumn fade + 6px -> 0px horizontal settle
            float pB = Mathf.Clamp01((elapsed - 0.055f) / 0.155f);
            float easeB = CuuChauMotionTokens.EaseOutStrong(pB);
            if (_bannerTextCanvasGroup != null)
            {
                _bannerTextCanvasGroup.alpha = easeB;
            }
            if (_bannerTextGroupRect != null)
            {
                _bannerTextGroupRect.anchoredPosition = GlobalBannerTextRestPos + new Vector2(Mathf.Lerp(6f, 0f, easeB), 0f);
            }

            float lifeU = Mathf.Clamp01(elapsed / duration);
            float driftX = Mathf.Lerp(-18f, 18f, lifeU);
            if (_globalBannerSlot.AuraPrimaryRect != null)
            {
                _globalBannerSlot.AuraPrimaryRect.anchoredPosition = new Vector2(GlobalBannerAuraRestX + driftX, 0f);
            }
            if (_globalBannerSlot.AuraSecondaryRect != null)
            {
                _globalBannerSlot.AuraSecondaryRect.anchoredPosition = new Vector2(GlobalBannerAuraSecondaryRestX - driftX * 0.6f, 0f);
            }
        }

        private void BindGlobalScrollBannerContent(
            GlobalScrollBannerSlot slot,
            string eyebrowVi,
            string scrollTitleVi,
            string effectSummaryVi,
            Sprite cardArtSprite,
            bool isJadeSupportTheme,
            Sprite frame9SliceSprite)
        {
            if (slot == null) return;

            bool hasSlicedFrame = frame9SliceSprite != null;
            if (slot.SlicedFrameImage != null)
            {
                slot.SlicedFrameImage.sprite = frame9SliceSprite;
                slot.SlicedFrameImage.type = Image.Type.Sliced;
                slot.SlicedFrameImage.fillCenter = true;
                slot.SlicedFrameImage.pixelsPerUnitMultiplier = 1.85f;
                slot.SlicedFrameImage.color = Color.white;
                slot.SlicedFrameImage.enabled = hasSlicedFrame;
            }

            if (slot.FallbackBorderImage != null)
            {
                slot.FallbackBorderImage.color = BannerOuterBronzeColor;
                slot.FallbackBorderImage.enabled = !hasSlicedFrame;
            }

            if (slot.SolidEbonyPlateImage != null)
            {
                float inset = hasSlicedFrame ? 6f : 2f;
                RectTransform plateRt = slot.SolidEbonyPlateImage.rectTransform;
                plateRt.offsetMin = new Vector2(inset, inset);
                plateRt.offsetMax = new Vector2(-inset, -inset);
                slot.SolidEbonyPlateImage.color = BannerEbonyBackdropColor;
                slot.SolidEbonyPlateImage.enabled = true;
            }

            Color accentTrimColor = isJadeSupportTheme ? BannerJadeTrimColor : BannerCinnabarTrimColor;
            Color appliedTrimColor = accentTrimColor;
            if (hasSlicedFrame)
            {
                appliedTrimColor.a *= 0.65f;
            }
            if (slot.TopAccentTrimImage != null)
            {
                RectTransform topRt = slot.TopAccentTrimImage.rectTransform;
                float xInset = hasSlicedFrame ? 14f : 4f;
                float yTop = hasSlicedFrame ? -7.5f : -4f;
                topRt.offsetMin = new Vector2(xInset, yTop - 2f);
                topRt.offsetMax = new Vector2(-xInset, yTop);
                slot.TopAccentTrimImage.color = appliedTrimColor;
                slot.TopAccentTrimImage.enabled = true;
            }
            if (slot.BottomAccentTrimImage != null)
            {
                RectTransform botRt = slot.BottomAccentTrimImage.rectTransform;
                float xInset = hasSlicedFrame ? 14f : 4f;
                float yBot = hasSlicedFrame ? 7.5f : 4f;
                botRt.offsetMin = new Vector2(xInset, yBot);
                botRt.offsetMax = new Vector2(-xInset, yBot + 2f);
                slot.BottomAccentTrimImage.color = appliedTrimColor;
                slot.BottomAccentTrimImage.enabled = true;
            }
            if (slot.LeftColumnAccentRuleImage != null)
            {
                Color ruleCol = accentTrimColor;
                ruleCol.a = 0.62f;
                slot.LeftColumnAccentRuleImage.color = ruleCol;
            }

            Sprite primaryAuraSprite = isJadeSupportTheme
                ? (_jadeAuraSprite != null ? _jadeAuraSprite : _dodgeMistSprite)
                : (_dodgeMistSprite != null ? _dodgeMistSprite : _jadeAuraSprite);
            Sprite secondaryAuraSprite = isJadeSupportTheme
                ? (_dodgeMistSprite != null ? _dodgeMistSprite : _jadeAuraSprite)
                : (_jadeAuraSprite != null ? _jadeAuraSprite : _dodgeMistSprite);

            if (slot.AuraPrimaryImage != null)
            {
                slot.AuraPrimaryImage.sprite = primaryAuraSprite;
                slot.AuraPrimaryImage.color = isJadeSupportTheme ? BannerJadeAuraColor : BannerCinnabarAuraColor;
                slot.AuraPrimaryImage.enabled = primaryAuraSprite != null;
            }

            if (slot.AuraSecondaryImage != null)
            {
                slot.AuraSecondaryImage.sprite = secondaryAuraSprite;
                slot.AuraSecondaryImage.color = BannerGoldMistWashColor;
                slot.AuraSecondaryImage.enabled = secondaryAuraSprite != null;
            }

            if (slot.CardArtImage != null && slot.CardArtRect != null)
            {
                slot.CardArtImage.sprite = cardArtSprite;
                slot.CardArtImage.color = Color.white;
                slot.CardArtImage.enabled = cardArtSprite != null;

                if (cardArtSprite != null)
                {
                    Rect sr = cardArtSprite.rect;
                    float srcW = Mathf.Max(1f, sr.width);
                    float srcH = Mathf.Max(1f, sr.height);
                    float srcAspect = srcW / srcH;
                    float dstAspect = GlobalBannerCardArtSize.x / GlobalBannerCardArtSize.y;

                    if (srcAspect < dstAspect)
                    {
                        float fitH = GlobalBannerCardArtSize.x / srcAspect;
                        slot.CardArtRect.sizeDelta = new Vector2(GlobalBannerCardArtSize.x, fitH);
                        slot.CardArtRect.anchoredPosition = new Vector2(0f, -Mathf.Min(6f, (fitH - GlobalBannerCardArtSize.y) * 0.14f));
                    }
                    else
                    {
                        float fitW = GlobalBannerCardArtSize.y * srcAspect;
                        slot.CardArtRect.sizeDelta = new Vector2(fitW, GlobalBannerCardArtSize.y);
                        slot.CardArtRect.anchoredPosition = Vector2.zero;
                    }
                }
                else
                {
                    slot.CardArtRect.sizeDelta = GlobalBannerCardArtSize;
                    slot.CardArtRect.anchoredPosition = Vector2.zero;
                }
            }

            if (slot.FallbackEmblemImage != null)
            {
                Sprite fallbackSprite = isJadeSupportTheme ? _jadeAuraSprite : _slashArcSprite;
                slot.FallbackEmblemImage.sprite = fallbackSprite;
                slot.FallbackEmblemImage.color = new Color(BannerAccentGoldColor.r, BannerAccentGoldColor.g, BannerAccentGoldColor.b, 0.72f);
                slot.FallbackEmblemImage.enabled = cardArtSprite == null && fallbackSprite != null;
            }

            string defaultEyebrow = isJadeSupportTheme
                ? "CẨM NANG CHIẾN THUẬT • TOÀN BÀN"
                : "ĐẠI CHIÊU CẨM NANG • TOÀN BÀN";

            if (slot.EyebrowLabel != null)
            {
                if (slot.EyebrowLabel.font == null && _serifFont != null)
                {
                    slot.EyebrowLabel.font = _serifFont;
                }
                slot.EyebrowLabel.color = isJadeSupportTheme ? BannerJadeEyebrowColor : BannerAccentGoldColor;
                slot.EyebrowLabel.text = SanitizeSafeBannerText(eyebrowVi, defaultEyebrow);
            }

            if (slot.TitleLabel != null)
            {
                if (slot.TitleLabel.font == null && _serifFont != null)
                {
                    slot.TitleLabel.font = _serifFont;
                }
                slot.TitleLabel.color = BannerTitleIvoryColor;
                slot.TitleLabel.text = SanitizeSafeBannerText(scrollTitleVi, "CẨM NANG CỬU CHÂU");
            }

            if (slot.SubtitleLabel != null)
            {
                if (slot.SubtitleLabel.font == null && _serifFont != null)
                {
                    slot.SubtitleLabel.font = _serifFont;
                }
                slot.SubtitleLabel.color = BannerSubtitleGoldColor;
                slot.SubtitleLabel.text = SanitizeSafeBannerText(effectSummaryVi, "Hiệu lực lan tỏa trên toàn bàn đấu");
            }
        }

        private static void ActivateMicroSlot(
            WuxiaMicroSlot slot,
            WuxiaMicroKind kind,
            Sprite sprite,
            float duration,
            Vector2 startPos,
            Vector2 endPos,
            Vector2 startSize,
            Vector2 endSize,
            Vector2 innerRatio,
            float startAngleDeg,
            float endAngleDeg,
            Color outerColor,
            Color innerColor)
        {
            slot.Kind = kind;
            slot.Active = true;
            slot.Elapsed = 0f;
            slot.Duration = duration;
            slot.StartPos = startPos;
            slot.EndPos = endPos;
            slot.StartSize = startSize;
            slot.EndSize = endSize;
            slot.InnerScaleRatio = innerRatio;
            slot.StartAngleDeg = startAngleDeg;
            slot.EndAngleDeg = endAngleDeg;
            slot.OuterBaseColor = outerColor;
            slot.InnerBaseColor = innerColor;

            slot.OuterImage.sprite = sprite;
            slot.InnerImage.sprite = sprite;
            slot.OuterImage.color = new Color(outerColor.r, outerColor.g, outerColor.b, 0f);
            slot.InnerImage.color = new Color(innerColor.r, innerColor.g, innerColor.b, 0f);

            slot.RootRect.anchoredPosition = startPos;
            slot.RootRect.sizeDelta = startSize;
            slot.RootRect.localRotation = Quaternion.Euler(0f, 0f, startAngleDeg);
            slot.RootRect.localScale = Vector3.one;
            slot.InnerRect.sizeDelta = new Vector2(startSize.x * innerRatio.x, startSize.y * innerRatio.y);

            slot.RootRect.SetAsLastSibling();
            slot.RootRect.gameObject.SetActive(true);
        }

        private Material EnsureAutoBurnMaterialTemplate()
        {
            if (_autoBurnMaterialTemplate != null) return _autoBurnMaterialTemplate;

            Shader burnShader = Shader.Find("CuuChau/CardBurnInkDissolve");
            if (burnShader == null) return null;

            _autoBurnMaterialTemplate = new Material(burnShader)
            {
                name = "CuuChau_AutoCardBurnTemplate",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
            };
            if (_autoBurnMaterialTemplate.HasProperty(DissolveAmountShaderId))
            {
                _autoBurnMaterialTemplate.SetFloat(DissolveAmountShaderId, 0f);
            }
            if (_autoBurnMaterialTemplate.HasProperty("_BurnEdgeWidth"))
            {
                _autoBurnMaterialTemplate.SetFloat("_BurnEdgeWidth", 0.08f);
            }
            if (_autoBurnMaterialTemplate.HasProperty("_NoiseScale"))
            {
                _autoBurnMaterialTemplate.SetFloat("_NoiseScale", 14f);
            }
            if (_autoBurnMaterialTemplate.HasProperty("_SheenStrength"))
            {
                _autoBurnMaterialTemplate.SetFloat("_SheenStrength", 0.22f);
            }
            return _autoBurnMaterialTemplate;
        }

        private static void BeginCardFlightDissolve(CardFlightSlot slot)
        {
            slot.Dissolving = true;

            if (slot.BurnMaterialInstance == null && slot.BurnMaterialTemplate != null)
            {
                slot.BurnMaterialInstance = new Material(slot.BurnMaterialTemplate)
                {
                    hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
                };
            }

            if (slot.BurnMaterialInstance != null)
            {
                if (slot.BurnMaterialInstance.HasProperty(DissolveAmountShaderId))
                {
                    slot.BurnMaterialInstance.SetFloat(DissolveAmountShaderId, 0f);
                }
                if (slot.OuterBorderImage != null) slot.OuterBorderImage.material = slot.BurnMaterialInstance;
                if (slot.PlateImage != null) slot.PlateImage.material = slot.BurnMaterialInstance;
                if (slot.ArtBorderImage != null) slot.ArtBorderImage.material = slot.BurnMaterialInstance;
                if (slot.ArtBackdropImage != null) slot.ArtBackdropImage.material = slot.BurnMaterialInstance;
                if (slot.ArtImage != null) slot.ArtImage.material = slot.BurnMaterialInstance;
                if (slot.RankPillImage != null) slot.RankPillImage.material = slot.BurnMaterialInstance;
                if (slot.SuitIconImage != null) slot.SuitIconImage.material = slot.BurnMaterialInstance;
            }
        }

        private static void DetachFlightSlotMaterials(CardFlightSlot slot)
        {
            if (slot.OuterBorderImage != null) slot.OuterBorderImage.material = null;
            if (slot.PlateImage != null) slot.PlateImage.material = null;
            if (slot.ArtBorderImage != null) slot.ArtBorderImage.material = null;
            if (slot.ArtBackdropImage != null) slot.ArtBackdropImage.material = null;
            if (slot.ArtImage != null) slot.ArtImage.material = null;
            if (slot.RankPillImage != null) slot.RankPillImage.material = null;
            if (slot.SuitIconImage != null) slot.SuitIconImage.material = null;
        }

        private static void DestroySlotBurnInstance(CardFlightSlot slot)
        {
            if (slot.BurnMaterialInstance == null) return;
            DetachFlightSlotMaterials(slot);
            DestroyUnityObjectSafe(slot.BurnMaterialInstance);
            slot.BurnMaterialInstance = null;
        }

        private void BuildPools()
        {
            for (int i = 0; i < numberPoolSize; i++)
            {
                var go = new GameObject($"VfxFloatingText_{i}", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(_overlayRoot, false);
                rect.sizeDelta = new Vector2(280f, 52f);

                var label = go.GetComponent<TextMeshProUGUI>();
                label.font = _serifFont;
                label.fontSize = 27f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.raycastTarget = false;

                var shadow = go.GetComponent<Shadow>();
                shadow.effectColor = new Color(0.03f, 0.025f, 0.02f, 0.92f);
                shadow.effectDistance = new Vector2(1.5f, -1.5f);

                go.SetActive(false);
                _numberPool.Add(new FloatingNumberSlot
                {
                    Rect = rect,
                    Label = label,
                    Active = false
                });
            }

            Sprite ringSprite = customRingSprite != null ? customRingSprite : _proceduralRingSprite;
            for (int i = 0; i < ringPoolSize; i++)
            {
                var go = new GameObject($"VfxImpactRing_{i}", typeof(RectTransform), typeof(Image));
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(_overlayRoot, false);
                rect.sizeDelta = new Vector2(64f, 64f);

                var img = go.GetComponent<Image>();
                img.sprite = ringSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;

                go.SetActive(false);
                _ringPool.Add(new ImpactRingSlot
                {
                    Rect = rect,
                    RingImage = img,
                    Active = false
                });
            }

            BuildCardFlightPool();
            BuildMicroVfxPool();
            BuildGlobalScrollBannerSlot();
        }

        private void BuildCardFlightPool()
        {
            TMP_FontAsset resolvedSerif = _serifFont != null ? _serifFont : TMP_Settings.defaultFontAsset;
            TMP_FontAsset resolvedMono = _monoFont != null ? _monoFont : resolvedSerif;

            for (int i = 0; i < cardFlightPoolSize; i++)
            {
                var go = new GameObject($"VfxCardFlight_{i}", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(_overlayRoot, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = MiniCardFlightSize;

                var cg = go.GetComponent<CanvasGroup>();
                cg.alpha = 1f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
                cg.ignoreParentGroups = false;

                var outerBorderImg = go.GetComponent<Image>();
                outerBorderImg.color = CuuChauPalette.AntiqueBronze;
                outerBorderImg.raycastTarget = false;

                Image plateImg = CreateNonRaycastImage(
                    "FlightCardPlate",
                    rect,
                    Vector2.zero,
                    Vector2.one,
                    new Vector2(2f, 2f),
                    new Vector2(-2f, -2f),
                    CuuChauPalette.XuanParchment);

                var artBorderGo = new GameObject("FlightArtBorder", typeof(RectTransform), typeof(Image));
                var artBorderRect = artBorderGo.GetComponent<RectTransform>();
                artBorderRect.SetParent(rect, false);
                artBorderRect.anchorMin = new Vector2(0.5f, 0.5f);
                artBorderRect.anchorMax = new Vector2(0.5f, 0.5f);
                artBorderRect.pivot = new Vector2(0.5f, 0.5f);
                artBorderRect.anchoredPosition = new Vector2(0f, -15f);
                artBorderRect.sizeDelta = new Vector2(114f, 132f);
                var artBorderImg = artBorderGo.GetComponent<Image>();
                artBorderImg.color = CuuChauPalette.AntiqueBronzeMuted;
                artBorderImg.raycastTarget = false;

                var artBackdropGo = new GameObject("FlightArtBackdrop", typeof(RectTransform), typeof(Image));
                var artBackdropRect = artBackdropGo.GetComponent<RectTransform>();
                artBackdropRect.SetParent(rect, false);
                artBackdropRect.anchorMin = new Vector2(0.5f, 0.5f);
                artBackdropRect.anchorMax = new Vector2(0.5f, 0.5f);
                artBackdropRect.pivot = new Vector2(0.5f, 0.5f);
                artBackdropRect.anchoredPosition = new Vector2(0f, -15f);
                artBackdropRect.sizeDelta = new Vector2(112f, 130f);
                var artBackdropImg = artBackdropGo.GetComponent<Image>();
                artBackdropImg.color = BannerMedallionDarkBg;
                artBackdropImg.raycastTarget = false;

                var artGo = new GameObject("FlightCardArt", typeof(RectTransform), typeof(Image));
                var artRect = artGo.GetComponent<RectTransform>();
                artRect.SetParent(rect, false);
                artRect.anchorMin = new Vector2(0.5f, 0.5f);
                artRect.anchorMax = new Vector2(0.5f, 0.5f);
                artRect.pivot = new Vector2(0.5f, 0.5f);
                artRect.anchoredPosition = new Vector2(0f, -15f);
                artRect.sizeDelta = new Vector2(112f, 130f);

                var artImg = artGo.GetComponent<Image>();
                artImg.preserveAspect = false;
                artImg.raycastTarget = false;

                var headerGo = new GameObject("FlightHeaderStrip", typeof(RectTransform));
                var headerRect = headerGo.GetComponent<RectTransform>();
                headerRect.SetParent(rect, false);
                headerRect.anchorMin = Vector2.zero;
                headerRect.anchorMax = Vector2.one;
                headerRect.offsetMin = Vector2.zero;
                headerRect.offsetMax = Vector2.zero;

                var pillGo = new GameObject("FlightRankSuitPill", typeof(RectTransform), typeof(Image));
                var pillRect = pillGo.GetComponent<RectTransform>();
                pillRect.SetParent(headerRect, false);
                pillRect.anchorMin = new Vector2(0.5f, 0.5f);
                pillRect.anchorMax = new Vector2(0.5f, 0.5f);
                pillRect.pivot = new Vector2(0.5f, 0.5f);
                pillRect.anchoredPosition = new Vector2(-42f, 67f);
                pillRect.sizeDelta = new Vector2(28f, 32f);
                var pillImg = pillGo.GetComponent<Image>();
                pillImg.color = CuuChauPalette.ObsidianRankPill;
                pillImg.raycastTarget = false;

                var rankGo = new GameObject("FlightRankLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                var rankRect = rankGo.GetComponent<RectTransform>();
                rankRect.SetParent(pillRect, false);
                rankRect.anchorMin = new Vector2(0f, 0.44f);
                rankRect.anchorMax = Vector2.one;
                rankRect.offsetMin = Vector2.zero;
                rankRect.offsetMax = Vector2.zero;
                var rankTmp = rankGo.GetComponent<TextMeshProUGUI>();
                if (resolvedMono != null) rankTmp.font = resolvedMono;
                rankTmp.fontSize = 13.5f;
                rankTmp.enableAutoSizing = true;
                rankTmp.fontSizeMin = 9.5f;
                rankTmp.fontSizeMax = 13.5f;
                rankTmp.fontStyle = FontStyles.Bold;
                rankTmp.alignment = TextAlignmentOptions.Center;
                rankTmp.textWrappingMode = TextWrappingModes.NoWrap;
                rankTmp.overflowMode = TextOverflowModes.Truncate;
                rankTmp.raycastTarget = false;

                var suitGo = new GameObject("FlightSuitIcon", typeof(RectTransform), typeof(Image));
                var suitRect = suitGo.GetComponent<RectTransform>();
                suitRect.SetParent(pillRect, false);
                suitRect.anchorMin = new Vector2(0.5f, 0.23f);
                suitRect.anchorMax = new Vector2(0.5f, 0.23f);
                suitRect.pivot = new Vector2(0.5f, 0.5f);
                suitRect.anchoredPosition = Vector2.zero;
                suitRect.sizeDelta = new Vector2(12f, 12f);
                var suitImg = suitGo.GetComponent<Image>();
                suitImg.preserveAspect = true;
                suitImg.raycastTarget = false;

                var titleGo = new GameObject("FlightCardTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                var titleRect = titleGo.GetComponent<RectTransform>();
                titleRect.SetParent(headerRect, false);
                titleRect.anchorMin = new Vector2(0.5f, 0.5f);
                titleRect.anchorMax = new Vector2(0.5f, 0.5f);
                titleRect.pivot = new Vector2(0.5f, 0.5f);
                titleRect.anchoredPosition = new Vector2(15f, 67f);
                titleRect.sizeDelta = new Vector2(80f, 32f);
                var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
                if (resolvedSerif != null) titleTmp.font = resolvedSerif;
                titleTmp.fontSize = 13f;
                titleTmp.enableAutoSizing = true;
                titleTmp.fontSizeMin = 9f;
                titleTmp.fontSizeMax = 13f;
                titleTmp.lineSpacing = -8f;
                titleTmp.fontStyle = FontStyles.Normal;
                titleTmp.color = CuuChauPalette.ObsidianInk;
                titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
                titleTmp.textWrappingMode = TextWrappingModes.Normal;
                titleTmp.overflowMode = TextOverflowModes.Truncate;
                titleTmp.raycastTarget = false;

                go.SetActive(false);
                _cardFlightPool.Add(new CardFlightSlot
                {
                    Rect = rect,
                    CanvasGroup = cg,
                    OuterBorderImage = outerBorderImg,
                    PlateImage = plateImg,
                    ArtBorderRect = artBorderRect,
                    ArtBorderImage = artBorderImg,
                    ArtBackdropRect = artBackdropRect,
                    ArtBackdropImage = artBackdropImg,
                    ArtRect = artRect,
                    ArtImage = artImg,
                    HeaderRoot = headerGo,
                    RankPillImage = pillImg,
                    RankLabelRect = rankRect,
                    RankLabel = rankTmp,
                    SuitIconImage = suitImg,
                    TitleLabel = titleTmp,
                    Active = false,
                    Dissolving = false
                });
            }
        }

        private void BuildMicroVfxPool()
        {
            for (int i = 0; i < microVfxPoolSize; i++)
            {
                var go = new GameObject($"VfxWuxiaMicro_{i}", typeof(RectTransform), typeof(Image));
                var rootRect = go.GetComponent<RectTransform>();
                rootRect.SetParent(_overlayRoot, false);
                rootRect.anchorMin = new Vector2(0.5f, 0.5f);
                rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.sizeDelta = new Vector2(128f, 128f);

                var outerImg = go.GetComponent<Image>();
                outerImg.preserveAspect = true;
                outerImg.raycastTarget = false;

                var innerGo = new GameObject("MicroInnerCore", typeof(RectTransform), typeof(Image));
                var innerRect = innerGo.GetComponent<RectTransform>();
                innerRect.SetParent(rootRect, false);
                innerRect.anchorMin = new Vector2(0.5f, 0.5f);
                innerRect.anchorMax = new Vector2(0.5f, 0.5f);
                innerRect.pivot = new Vector2(0.5f, 0.5f);
                innerRect.sizeDelta = new Vector2(96f, 96f);

                var innerImg = innerGo.GetComponent<Image>();
                innerImg.preserveAspect = true;
                innerImg.raycastTarget = false;

                go.SetActive(false);
                _microVfxPool.Add(new WuxiaMicroSlot
                {
                    RootRect = rootRect,
                    InnerRect = innerRect,
                    OuterImage = outerImg,
                    InnerImage = innerImg,
                    Active = false
                });
            }
        }

        private void BuildGlobalScrollBannerSlot()
        {
            if (_overlayRoot == null) return;

            Transform stale = _overlayRoot.Find("GlobalScrollBanner");
            if (stale != null)
            {
                DestroyUnityObjectSafe(stale.gameObject);
            }

            var rootGo = new GameObject(
                "GlobalScrollBanner",
                typeof(RectTransform),
                typeof(CanvasGroup),
                typeof(RectMask2D));
            var rootRect = rootGo.GetComponent<RectTransform>();
            rootRect.SetParent(_overlayRoot, false);
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = GlobalBannerRestPos;
            rootRect.sizeDelta = GlobalBannerSize;

            var cg = rootGo.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
            cg.ignoreParentGroups = false;

            // 1. Viền đồng cổ dự phòng (#C89B4B) & Tấm nền sơn mài gỗ mun (#16110D @ 0.95)
            Image fallbackBorderImg = CreateNonRaycastImage(
                "FallbackBronzeBorder",
                rootRect,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                BannerOuterBronzeColor);

            Image solidPlateImg = CreateNonRaycastImage(
                "SolidEbonyPlate",
                rootRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(2f, 2f),
                new Vector2(-2f, -2f),
                BannerEbonyBackdropColor);

            // 2. Khung 9-slice tuỳ chọn (pixelsPerUnitMultiplier = 1.85f)
            Image slicedFrameImg = CreateNonRaycastImage(
                "SlicedOuterFrame",
                rootRect,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                Color.white);
            slicedFrameImg.type = Image.Type.Sliced;
            slicedFrameImg.pixelsPerUnitMultiplier = 1.85f;
            slicedFrameImg.enabled = false;

            // 3. Dải chỉ nhấn 2px trên/dưới mang sắc khí Chu Sa hoặc Ngọc Bích
            Image topTrimImg = CreateNonRaycastImage(
                "TopAccentTrim",
                rootRect,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(6f, -4f),
                new Vector2(-6f, -2f),
                BannerCinnabarTrimColor);

            Image bottomTrimImg = CreateNonRaycastImage(
                "BottomAccentTrim",
                rootRect,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(6f, 2f),
                new Vector2(-6f, 4f),
                BannerCinnabarTrimColor);

            // 4. Lớp linh khí nội bộ trôi êm bên trong khung (được RectMask2D khóa chặt 0px tràn ngoài)
            var auraPrimaryGo = new GameObject("InnerAuraWashPrimary", typeof(RectTransform), typeof(Image));
            var auraPrimaryRect = auraPrimaryGo.GetComponent<RectTransform>();
            auraPrimaryRect.SetParent(rootRect, false);
            auraPrimaryRect.anchorMin = new Vector2(0.5f, 0.5f);
            auraPrimaryRect.anchorMax = new Vector2(0.5f, 0.5f);
            auraPrimaryRect.pivot = new Vector2(0.5f, 0.5f);
            auraPrimaryRect.anchoredPosition = new Vector2(GlobalBannerAuraRestX, 0f);
            auraPrimaryRect.sizeDelta = new Vector2(356f, 84f);
            var auraPrimaryImg = auraPrimaryGo.GetComponent<Image>();
            auraPrimaryImg.preserveAspect = false;
            auraPrimaryImg.raycastTarget = false;
            auraPrimaryImg.color = BannerCinnabarAuraColor;

            var auraSecGo = new GameObject("InnerAuraWashSecondary", typeof(RectTransform), typeof(Image));
            var auraSecRect = auraSecGo.GetComponent<RectTransform>();
            auraSecRect.SetParent(rootRect, false);
            auraSecRect.anchorMin = new Vector2(0.5f, 0.5f);
            auraSecRect.anchorMax = new Vector2(0.5f, 0.5f);
            auraSecRect.pivot = new Vector2(0.5f, 0.5f);
            auraSecRect.anchoredPosition = new Vector2(GlobalBannerAuraSecondaryRestX, 0f);
            auraSecRect.sizeDelta = new Vector2(280f, 76f);
            var auraSecImg = auraSecGo.GetComponent<Image>();
            auraSecImg.preserveAspect = false;
            auraSecImg.raycastTarget = false;
            auraSecImg.color = BannerGoldMistWashColor;

            // 5. Ô tranh Công Bút bên trái (-214, 0), (88x72) viền đồng cổ 1.5px + cửa sổ 84x68
            var medRootGo = new GameObject("CardArtMedallion", typeof(RectTransform), typeof(Image));
            var medRootRect = medRootGo.GetComponent<RectTransform>();
            medRootRect.SetParent(rootRect, false);
            medRootRect.anchorMin = new Vector2(0.5f, 0.5f);
            medRootRect.anchorMax = new Vector2(0.5f, 0.5f);
            medRootRect.pivot = new Vector2(0.5f, 0.5f);
            medRootRect.anchoredPosition = GlobalBannerMedallionPos;
            medRootRect.sizeDelta = GlobalBannerMedallionSize;
            var medBorderImg = medRootGo.GetComponent<Image>();
            medBorderImg.color = BannerOuterBronzeColor;
            medBorderImg.raycastTarget = false;

            var medBackGo = new GameObject("MedallionBackdrop", typeof(RectTransform), typeof(Image));
            var medBackRect = medBackGo.GetComponent<RectTransform>();
            medBackRect.SetParent(medRootRect, false);
            medBackRect.anchorMin = new Vector2(0.5f, 0.5f);
            medBackRect.anchorMax = new Vector2(0.5f, 0.5f);
            medBackRect.pivot = new Vector2(0.5f, 0.5f);
            medBackRect.anchoredPosition = Vector2.zero;
            medBackRect.sizeDelta = GlobalBannerMedallionInnerSize;
            var medBackImg = medBackGo.GetComponent<Image>();
            medBackImg.color = BannerMedallionDarkBg;
            medBackImg.raycastTarget = false;

            var artMaskGo = new GameObject("CardArtViewport", typeof(RectTransform), typeof(RectMask2D));
            var artMaskRect = artMaskGo.GetComponent<RectTransform>();
            artMaskRect.SetParent(medRootRect, false);
            artMaskRect.anchorMin = new Vector2(0.5f, 0.5f);
            artMaskRect.anchorMax = new Vector2(0.5f, 0.5f);
            artMaskRect.pivot = new Vector2(0.5f, 0.5f);
            artMaskRect.anchoredPosition = Vector2.zero;
            artMaskRect.sizeDelta = GlobalBannerCardArtSize;

            var cardArtGo = new GameObject("CardArtImage", typeof(RectTransform), typeof(Image));
            var cardArtRect = cardArtGo.GetComponent<RectTransform>();
            cardArtRect.SetParent(artMaskRect, false);
            cardArtRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardArtRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardArtRect.pivot = new Vector2(0.5f, 0.5f);
            cardArtRect.anchoredPosition = Vector2.zero;
            cardArtRect.sizeDelta = GlobalBannerCardArtSize;
            var cardArtImg = cardArtGo.GetComponent<Image>();
            cardArtImg.preserveAspect = false;
            cardArtImg.raycastTarget = false;

            var fallbackEmblemGo = new GameObject("FallbackEmblem", typeof(RectTransform), typeof(Image));
            var fallbackEmblemRect = fallbackEmblemGo.GetComponent<RectTransform>();
            fallbackEmblemRect.SetParent(artMaskRect, false);
            fallbackEmblemRect.anchorMin = new Vector2(0.5f, 0.5f);
            fallbackEmblemRect.anchorMax = new Vector2(0.5f, 0.5f);
            fallbackEmblemRect.pivot = new Vector2(0.5f, 0.5f);
            fallbackEmblemRect.anchoredPosition = Vector2.zero;
            fallbackEmblemRect.sizeDelta = new Vector2(52f, 52f);
            var fallbackEmblemImg = fallbackEmblemGo.GetComponent<Image>();
            fallbackEmblemImg.preserveAspect = true;
            fallbackEmblemImg.raycastTarget = false;
            fallbackEmblemImg.enabled = false;

            // Vạch ngăn đồng mảnh giữa ô tranh và cột chữ
            Image leftRuleImg = CreateNonRaycastImage(
                "MedallionDividerRule",
                rootRect,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(106f, 14f),
                new Vector2(107.5f, -14f),
                BannerCinnabarTrimColor);

            // 6. Cột chữ bên phải (offsetMin = (108, 8), offsetMax = (-16, -8) -> anchoredPosition = (46, 0))
            var textColGo = new GameObject("RightTextColumn", typeof(RectTransform), typeof(CanvasGroup));
            var textColRect = textColGo.GetComponent<RectTransform>();
            textColRect.SetParent(rootRect, false);
            textColRect.anchorMin = Vector2.zero;
            textColRect.anchorMax = Vector2.one;
            textColRect.pivot = new Vector2(0.5f, 0.5f);
            textColRect.offsetMin = new Vector2(108f, 8f);
            textColRect.offsetMax = new Vector2(-16f, -8f);

            var textColCg = textColGo.GetComponent<CanvasGroup>();
            textColCg.alpha = 1f;
            textColCg.interactable = false;
            textColCg.blocksRaycasts = false;
            textColCg.ignoreParentGroups = false;

            TMP_FontAsset primaryFont = _serifFont != null ? _serifFont : TMP_Settings.defaultFontAsset;

            TextMeshProUGUI eyebrowTmp = CreateNonRaycastLabel(
                "EyebrowTag",
                textColRect,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(6f, -19f),
                new Vector2(0f, 0f),
                primaryFont,
                fontSize: 12.5f,
                fontSizeMin: 10.5f,
                enableAutoSize: true,
                style: FontStyles.Bold,
                color: BannerAccentGoldColor,
                wrap: false);
            eyebrowTmp.characterSpacing = 2.2f;

            TextMeshProUGUI titleTmp = CreateNonRaycastLabel(
                "ScrollTitle",
                textColRect,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(6f, -47f),
                new Vector2(0f, -19f),
                primaryFont,
                fontSize: 20.5f,
                fontSizeMin: 16f,
                enableAutoSize: true,
                style: FontStyles.Bold,
                color: BannerTitleIvoryColor,
                wrap: false);
            var titleShadow = titleTmp.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.03f, 0.02f, 0.015f, 0.88f);
            titleShadow.effectDistance = new Vector2(1.2f, -1.2f);

            TextMeshProUGUI subtitleTmp = CreateNonRaycastLabel(
                "BeginnerRuleSubtitle",
                textColRect,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(6f, -1f),
                new Vector2(0f, -47f),
                primaryFont,
                fontSize: 13.5f,
                fontSizeMin: 11.5f,
                enableAutoSize: true,
                style: FontStyles.Normal,
                color: BannerSubtitleGoldColor,
                wrap: true);
            subtitleTmp.lineSpacing = -4f;

            rootGo.SetActive(false);

            _bannerRect = rootRect;
            _bannerCanvasGroup = cg;
            _bannerArtFrameRect = medRootRect;
            _bannerTextGroupRect = textColRect;
            _bannerTextCanvasGroup = textColCg;

            _globalBannerSlot = new GlobalScrollBannerSlot
            {
                RootRect = rootRect,
                CanvasGroup = cg,
                FallbackBorderImage = fallbackBorderImg,
                SolidEbonyPlateImage = solidPlateImg,
                SlicedFrameImage = slicedFrameImg,
                TopAccentTrimImage = topTrimImg,
                BottomAccentTrimImage = bottomTrimImg,
                LeftColumnAccentRuleImage = leftRuleImg,
                AuraPrimaryRect = auraPrimaryRect,
                AuraPrimaryImage = auraPrimaryImg,
                AuraSecondaryRect = auraSecRect,
                AuraSecondaryImage = auraSecImg,
                ArtFrameRect = medRootRect,
                MedallionBorderImage = medBorderImg,
                MedallionBackdropImage = medBackImg,
                CardArtRect = cardArtRect,
                CardArtImage = cardArtImg,
                FallbackEmblemImage = fallbackEmblemImg,
                TextGroupRect = textColRect,
                TextCanvasGroup = textColCg,
                EyebrowLabel = eyebrowTmp,
                TitleLabel = titleTmp,
                SubtitleLabel = subtitleTmp,
                Active = false,
                Elapsed = 0f,
                Duration = 1.35f,
            };
        }

        private static Image CreateNonRaycastImage(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI CreateNonRaycastLabel(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            TMP_FontAsset font,
            float fontSize,
            float fontSizeMin,
            bool enableAutoSize,
            FontStyles style,
            Color color,
            bool wrap)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = enableAutoSize;
            tmp.fontSizeMin = fontSizeMin;
            tmp.fontSizeMax = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static string SanitizeSafeBannerText(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return fallback;
            }

            bool needsClean = false;
            for (int i = 0; i < raw.Length; i++)
            {
                if (IsUnsafeBannerChar(raw[i]))
                {
                    needsClean = true;
                    break;
                }
            }

            if (!needsClean)
            {
                return raw;
            }

            var sb = new StringBuilder(raw.Length + 4);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsSurrogate(c))
                {
                    continue;
                }

                switch (c)
                {
                    case '\u2026': // Horizontal ellipsis
                        sb.Append("...");
                        break;
                    case '\u2192': // Right arrow
                    case '\u2190': // Left arrow
                    case '\u2013': // En dash
                    case '\u2014': // Em dash
                        sb.Append('-');
                        break;
                    case '\u2605': // Solid star
                    case '\u2606': // Hollow star
                        sb.Append('•');
                        break;
                    case '\u24D8': // Circled info
                    case '\u2660': // Spade
                    case '\u2663': // Club
                    case '\u2665': // Heart
                    case '\u2666': // Diamond
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }

            string cleaned = sb.ToString().Trim();
            return cleaned.Length > 0 ? cleaned : fallback;
        }

        private static bool IsUnsafeBannerChar(char c)
        {
            if (char.IsSurrogate(c)) return true;
            return c == '\u2026'
                || c == '\u2192'
                || c == '\u2190'
                || c == '\u2013'
                || c == '\u2014'
                || c == '\u2605'
                || c == '\u2606'
                || c == '\u24D8'
                || (c >= '\u2660' && c <= '\u2667');
        }

        private void ApplyFontToPooledLabels()
        {
            for (int i = 0; i < _numberPool.Count; i++)
            {
                if (_numberPool[i].Label != null && _serifFont != null)
                {
                    _numberPool[i].Label.font = _serifFont;
                }
            }

            for (int i = 0; i < _cardFlightPool.Count; i++)
            {
                CardFlightSlot flight = _cardFlightPool[i];
                if (flight.RankLabel != null && _monoFont != null) flight.RankLabel.font = _monoFont;
                if (flight.TitleLabel != null && _serifFont != null) flight.TitleLabel.font = _serifFont;
            }

            if (_globalBannerSlot != null && _serifFont != null)
            {
                if (_globalBannerSlot.EyebrowLabel != null) _globalBannerSlot.EyebrowLabel.font = _serifFont;
                if (_globalBannerSlot.TitleLabel != null) _globalBannerSlot.TitleLabel.font = _serifFont;
                if (_globalBannerSlot.SubtitleLabel != null) _globalBannerSlot.SubtitleLabel.font = _serifFont;
            }
        }

        private FloatingNumberSlot AcquireNumberSlot()
        {
            FloatingNumberSlot oldest = null;
            float maxElapsed = -1f;
            for (int i = 0; i < _numberPool.Count; i++)
            {
                if (!_numberPool[i].Active) return _numberPool[i];
                if (_numberPool[i].Elapsed > maxElapsed)
                {
                    maxElapsed = _numberPool[i].Elapsed;
                    oldest = _numberPool[i];
                }
            }
            return oldest;
        }

        private ImpactRingSlot AcquireRingSlot()
        {
            ImpactRingSlot oldest = null;
            float maxElapsed = -1f;
            for (int i = 0; i < _ringPool.Count; i++)
            {
                if (!_ringPool[i].Active) return _ringPool[i];
                if (_ringPool[i].Elapsed > maxElapsed)
                {
                    maxElapsed = _ringPool[i].Elapsed;
                    oldest = _ringPool[i];
                }
            }
            return oldest;
        }

        private CardFlightSlot AcquireCardFlightSlot()
        {
            CardFlightSlot oldest = null;
            float maxAge = -1f;
            for (int i = 0; i < _cardFlightPool.Count; i++)
            {
                CardFlightSlot slot = _cardFlightPool[i];
                if (!slot.Active) return slot;
                if (slot.Elapsed > maxAge)
                {
                    maxAge = slot.Elapsed;
                    oldest = slot;
                }
            }
            return oldest;
        }

        private WuxiaMicroSlot AcquireMicroSlot()
        {
            WuxiaMicroSlot oldest = null;
            float maxElapsed = -1f;
            for (int i = 0; i < _microVfxPool.Count; i++)
            {
                WuxiaMicroSlot slot = _microVfxPool[i];
                if (!slot.Active) return slot;
                if (slot.Elapsed > maxElapsed)
                {
                    maxElapsed = slot.Elapsed;
                    oldest = slot;
                }
            }
            return oldest;
        }

        private void EnsureRingSprite()
        {
            if (customRingSprite != null || _proceduralRingSprite != null) return;

            const int size = 64;
            _proceduralRingTexture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CuuChau_ProceduralImpactRing",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Crisp brass shockwave rim around r = 0.72 plus faint inner ink ring at r = 0.48.
                    float outerRing = Mathf.Exp(-Mathf.Pow((dist - 0.74f) / 0.10f, 2f));
                    float innerEcho = 0.35f * Mathf.Exp(-Mathf.Pow((dist - 0.48f) / 0.06f, 2f));
                    float edgeClamp = 1f - Mathf.SmoothStep(0.88f, 0.98f, dist);
                    float alpha = Mathf.Clamp01((outerRing + innerEcho) * edgeClamp);

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            _proceduralRingTexture.SetPixels32(pixels);
            _proceduralRingTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            _proceduralRingSprite = Sprite.Create(
                _proceduralRingTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f
            );
            _proceduralRingSprite.name = "CuuChau_ProceduralImpactRingSprite";
            _proceduralRingSprite.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        }

        private void EnsureMicroVfxSprites()
        {
            if (_slashArcSprite == null)
            {
                CreateProceduralMicroSprite(
                    "CuuChau_SlashCrescent",
                    80,
                    SampleSlashCrescentAlpha,
                    out _slashArcTexture,
                    out _slashArcSprite);
            }

            if (_dodgeMistSprite == null)
            {
                CreateProceduralMicroSprite(
                    "CuuChau_DodgeWindMist",
                    80,
                    SampleDodgeMistAlpha,
                    out _dodgeMistTexture,
                    out _dodgeMistSprite);
            }

            if (_jadeAuraSprite == null)
            {
                CreateProceduralMicroSprite(
                    "CuuChau_JadeHealAura",
                    80,
                    SampleJadeAuraAlpha,
                    out _jadeAuraTexture,
                    out _jadeAuraSprite);
            }

            if (_thunderBoltSprite == null)
            {
                CreateProceduralMicroSprite(
                    "CuuChau_ThunderJag",
                    80,
                    SampleThunderJagAlpha,
                    out _thunderBoltTexture,
                    out _thunderBoltSprite);
            }
        }

        private static void CreateProceduralMicroSprite(
            string baseName,
            int size,
            System.Func<float, float, float> alphaSampler,
            out Texture2D outTexture,
            out Sprite outSprite)
        {
            outTexture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = baseName + "_Tex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float alpha = Mathf.Clamp01(alphaSampler(nx, ny));
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            outTexture.SetPixels32(pixels);
            outTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            outSprite = Sprite.Create(
                outTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            outSprite.name = baseName + "_Sprite";
            outSprite.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        }

        private static float SampleSlashCrescentAlpha(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float theta = Mathf.Atan2(y, x);
            const float arcSpan = 1.18f;
            if (Mathf.Abs(theta) >= arcSpan) return 0f;

            float tipTaper = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(theta / arcSpan)), 0.72f);
            float rTarget = 0.64f;
            float delta = r - rTarget;
            float sigma = delta >= 0f ? Mathf.Max(0.022f, 0.042f * tipTaper) : Mathf.Max(0.032f, 0.115f * tipTaper);
            float blade = Mathf.Exp(-(delta * delta) / (sigma * sigma)) * tipTaper;
            float rimClip = 1f - Mathf.SmoothStep(0.86f, 0.98f, r);
            return blade * rimClip;
        }

        private static float SampleDodgeMistAlpha(float x, float y)
        {
            float r1 = Mathf.Sqrt((x - 0.06f) * (x - 0.06f) + y * y);
            float theta1 = Mathf.Atan2(y, x - 0.06f);
            float w1 = 0f;
            if (Mathf.Abs(theta1) < 1.35f)
            {
                float taper1 = Mathf.Clamp01(1f - Mathf.Abs(theta1 / 1.35f));
                w1 = Mathf.Exp(-Mathf.Pow((r1 - 0.64f) / 0.075f, 2f)) * taper1;
            }

            float r2 = Mathf.Sqrt((x + 0.10f) * (x + 0.10f) + (y - 0.05f) * (y - 0.05f));
            float theta2 = Mathf.Atan2(y - 0.05f, -(x + 0.10f));
            float w2 = 0f;
            if (Mathf.Abs(theta2) < 1.15f)
            {
                float taper2 = Mathf.Clamp01(1f - Mathf.Abs(theta2 / 1.15f));
                w2 = 0.72f * Mathf.Exp(-Mathf.Pow((r2 - 0.42f) / 0.068f, 2f)) * taper2;
            }

            float r = Mathf.Sqrt(x * x + y * y);
            return (w1 + w2) * (1f - Mathf.SmoothStep(0.86f, 0.98f, r));
        }

        private static float SampleJadeAuraAlpha(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float softRing = 0.68f * Mathf.Exp(-Mathf.Pow((r - 0.56f) / 0.12f, 2f));

            // Ngọn linh khí búp sen hướng lên (+Y)
            float lotusWidth = Mathf.Lerp(0.32f, 0.05f, Mathf.Clamp01((y + 0.45f) / 1.20f));
            float lotusMask = (y >= -0.45f && y <= 0.78f)
                ? Mathf.Exp(-Mathf.Pow(x / Mathf.Max(0.04f, lotusWidth), 2f)) * (1f - Mathf.Abs(y - 0.14f) / 0.72f)
                : 0f;

            float rimClip = 1f - Mathf.SmoothStep(0.84f, 0.98f, r);
            return Mathf.Clamp01(softRing + Mathf.Max(0f, lotusMask) * 0.78f) * rimClip;
        }

        private static float SampleThunderJagAlpha(float x, float y)
        {
            var p = new Vector2(x, y);
            float d = DistanceToSegment(p, new Vector2(0.06f, 0.90f), new Vector2(-0.18f, 0.40f));
            d = Mathf.Min(d, DistanceToSegment(p, new Vector2(-0.18f, 0.40f), new Vector2(0.16f, 0.08f)));
            d = Mathf.Min(d, DistanceToSegment(p, new Vector2(0.16f, 0.08f), new Vector2(-0.14f, -0.36f)));
            d = Mathf.Min(d, DistanceToSegment(p, new Vector2(-0.14f, -0.36f), new Vector2(0.02f, -0.88f)));

            float branchDist = DistanceToSegment(p, new Vector2(0.16f, 0.08f), new Vector2(0.38f, -0.26f));

            float mainCore = Mathf.Exp(-(d * d) / (0.045f * 0.045f));
            float mainGlow = 0.46f * Mathf.Exp(-(d * d) / (0.125f * 0.125f));
            float branch = 0.65f * Mathf.Exp(-(branchDist * branchDist) / (0.036f * 0.036f));

            float edgeFade = (1f - Mathf.SmoothStep(0.86f, 0.98f, Mathf.Abs(x)))
                           * (1f - Mathf.SmoothStep(0.88f, 0.98f, Mathf.Abs(y)));
            return Mathf.Clamp01(mainCore + mainGlow + branch) * edgeFade;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.00001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }

        private static bool ContainsOnlyAsciiSymbols(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] > 127) return false;
            }
            return true;
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float m = k - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }

        private static void DestroyUnityObjectSafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _cardFlightPool.Count; i++)
            {
                DestroySlotBurnInstance(_cardFlightPool[i]);
            }

            DestroyUnityObjectSafe(_autoBurnMaterialTemplate);
            _autoBurnMaterialTemplate = null;

            DestroyUnityObjectSafe(_proceduralRingSprite);
            _proceduralRingSprite = null;
            DestroyUnityObjectSafe(_proceduralRingTexture);
            _proceduralRingTexture = null;

            DestroyUnityObjectSafe(_slashArcSprite);
            _slashArcSprite = null;
            DestroyUnityObjectSafe(_slashArcTexture);
            _slashArcTexture = null;

            DestroyUnityObjectSafe(_dodgeMistSprite);
            _dodgeMistSprite = null;
            DestroyUnityObjectSafe(_dodgeMistTexture);
            _dodgeMistTexture = null;

            DestroyUnityObjectSafe(_jadeAuraSprite);
            _jadeAuraSprite = null;
            DestroyUnityObjectSafe(_jadeAuraTexture);
            _jadeAuraTexture = null;

            DestroyUnityObjectSafe(_thunderBoltSprite);
            _thunderBoltSprite = null;
            DestroyUnityObjectSafe(_thunderBoltTexture);
            _thunderBoltTexture = null;

            _globalBannerSlot = null;
        }
    }
}
