using System;
using System.Reflection;
using CuuChau.Audio;
using CuuChau.Data;
using TMPro;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace CuuChau.Lobby
{
    /// <summary>
    /// Sảnh Đại Điện 100% uGUI + TMPro cho Cửu Châu Ẩn Kiếm (Đợt U9):
    /// - Thanh Đỉnh Tối Giản: Chỉ giữ tiêu đề `CỬU CHÂU ẨN KIẾM` + 2 nút `[Hồ Sơ: <Tên>]` và `[Cài Đặt]`.
    ///   (Ẩn hoàn toàn dòng trạng thái xanh; chỉ hiện thanh đỏ + `Thử lại` khi có sự cố kết nối máy chủ).
    /// - Đổi biệt danh chỉ thực hiện bên trong hộp thoại `Hồ Sơ` để giao diện sảnh luôn gọn gàng.
    /// - Gom nút theo chủ đề (Progressive Disclosure):
    ///   1) Trái: CTA Chu Sa `VÀO TRẬN ĐẤU MÁY (4 NGƯỜI)` + nút mở rộng `Tùy chọn số người & Hướng dẫn 90s`.
    ///   2) Phải: Đúng 2 mục gọn `Mở Phòng` (xổ 2 nút: `Tạo phòng chung mạng LAN / Wi-Fi` & `Tạo phòng khác mạng (VPN)`)
    ///      và `Tìm Phòng Bằng Mã` (xổ ô nhập mã 6 ký tự + `Vào Phòng`).
    /// - Nền tranh sống shader `CuuChau/LobbyLivingPainting` + con trỏ `CuuChauPointerFeedback`.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyHallView : MonoBehaviour
    {
        private const string DefaultDisplayName = CuuChauUserPreferences.DefaultDisplayName;
        private const string DefaultLocalBaseUrl = "http://127.0.0.1:3001";

        private static readonly Color OpaqueObsidianBase = new(0.031f, 0.026f, 0.022f, 1.00f);
        private static readonly Color CenterDimmerColor = new(0.032f, 0.025f, 0.020f, 0.06f);
        private static readonly Color EdgeVignetteColor = new(0.024f, 0.020f, 0.017f, 0.76f);
        private static readonly Color PanelObsidian = new(0.055f, 0.045f, 0.038f, 0.92f);
        private static readonly Color SecondaryPanelObsidian = new(0.048f, 0.040f, 0.034f, 0.90f);
        private static readonly Color SubSurfaceObsidian = new(0.086f, 0.070f, 0.058f, 0.95f);
        private static readonly Color EbonyButtonFill = new(0.125f, 0.098f, 0.078f, 0.96f);
        private static readonly Color ActiveChipBronzeFill = new(0.280f, 0.205f, 0.110f, 0.98f);
        private static readonly Color MutedBronzeBorder = new(0.557f, 0.424f, 0.216f, 0.55f);
        private static readonly Color FocalBronzeBorder = new(0.722f, 0.561f, 0.278f, 0.80f);
        private static readonly Color GoldIvoryColor = new(0.961f, 0.890f, 0.671f, 1f);
        private static readonly Color BodyIvoryColor = new(0.925f, 0.885f, 0.805f, 1f);
        private static readonly Color MutedGoldColor = new(0.820f, 0.725f, 0.506f, 1f);
        private static readonly Color WarmWhiteColor = new(1.000f, 0.961f, 0.878f, 1f);
        private static readonly Color CinnabarFallback = new(0.620f, 0.169f, 0.145f, 0.98f);
        private static readonly Color ReadyJadeColor = new(0.361f, 0.878f, 0.710f, 1f);
        private static readonly Color WaitingAmberColor = new(0.910f, 0.650f, 0.220f, 1f);
        private static readonly Color ErrorCrimsonColor = new(0.940f, 0.380f, 0.340f, 1f);

        private static readonly int ShaderFlowMaskId = Shader.PropertyToID("_FlowMaskTex");
        private static readonly int ShaderExtraMaskId = Shader.PropertyToID("_ExtraMaskTex");
        private static readonly int ShaderUvRectId = Shader.PropertyToID("_BackdropUvRect");

        private static readonly int[] SoloSeatOptions = { 4, 5, 6, 7, 8 };

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private RectTransform _rootRect;
        private Image _backdropArtImage;
        private Material _runtimeBackdropMat;
        private bool _initialized;

        // Top Bar: Brand Title + Conditional Error Banner + [Hồ Sơ] + [Cài Đặt]
        private GameObject _serverStatusBannerObj;
        private Image _serverStatusPillBorder;
        private TextMeshProUGUI _serverStatusText;
        private Button _retrySidecarBtn;
        private Button _profileBtn;
        private TextMeshProUGUI _profileBtnLabel;
        private Button _settingsBtn;

        // Current Display Name (edited ONLY inside ProfileModal!)
        private string _currentDisplayName = DefaultDisplayName;

        // Profile Modal
        private GameObject _profileModalObj;
        private TMP_InputField _profileNameInput;
        private TextMeshProUGUI _profileHintText;
        private Button _saveProfileBtn;
        private Button _closeProfileBtn;

        // Left Plaque: Solo Practice (Primary CTA + Expandable Seat/Tutorial Drawer)
        private Button _playSoloBtn;
        private TextMeshProUGUI _playSoloLabel;
        private Button _soloOptionsToggleBtn;
        private TextMeshProUGUI _soloOptionsToggleLabel;
        private GameObject _soloOptionsDrawerObj;
        private readonly Button[] _soloSeatButtons = new Button[SoloSeatOptions.Length];
        private readonly Image[] _soloSeatButtonBgs = new Image[SoloSeatOptions.Length];
        private readonly Image[] _soloSeatButtonBorders = new Image[SoloSeatOptions.Length];
        private readonly TextMeshProUGUI[] _soloSeatButtonLabels = new TextMeshProUGUI[SoloSeatOptions.Length];
        private TextMeshProUGUI _soloSummaryText;
        private Button _playTutorialBtn;
        private Image _playTutorialBtnBg;
        private TextMeshProUGUI _playTutorialLabel;
        private int _selectedSoloSeats = 4;
        private bool _soloOptionsOpen;

        // Right Plaque: Play With Friends (Exactly 2 Grouped Actions: Mở Phòng vs Tìm Phòng Bằng Mã)
        private Button _hostToggleBtn;
        private TextMeshProUGUI _hostToggleLabel;
        private GameObject _hostDrawerObj;
        private Button _hostSameLanBtn;
        private Image _hostSameLanBtnBg;
        private Button _hostDiffNetBtn;
        private Image _hostDiffNetBtnBg;

        private Button _joinToggleBtn;
        private TextMeshProUGUI _joinToggleLabel;
        private GameObject _joinDrawerObj;
        private TMP_InputField _inviteInput;
        private TextMeshProUGUI _joinErrorText;
        private Button _joinRoomBtn;
        private Image _joinRoomBtnBg;

        private bool _hostDrawerOpen;
        private bool _joinDrawerOpen;

        // Busy Overlay
        private GameObject _busyOverlayObj;
        private TextMeshProUGUI _busyLabelText;
        private bool _isBusy;

        public event Action<int, string> OnPlaySoloRequested;
        public event Action<string> OnPlayTutorialRequested;
        public event Action<string> OnHostLanRequested;
        public event Action<string, bool> OnHostRoomRequested;
        public event Action<string, string, string> OnJoinRoomRequested;
        public event Action OnOpenHandbookRequested;
        public event Action OnOpenSettingsRequested;
        public event Action OnRetrySidecarRequested;
        public event Action<string> OnDisplayNameUpdated;

        public string CurrentDisplayName => _currentDisplayName;

        public void InitializeView(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            _catalog = catalog;
            _serifFont = serifFont;
            _sansFont = sansFont;
            _monoFont = monoFont;

            if (_initialized)
            {
                RefreshCatalogSprites();
                return;
            }

            _rootRect = transform as RectTransform;
            if (_rootRect == null) _rootRect = gameObject.AddComponent<RectTransform>();
            StretchFull(_rootRect, 0f, 0f);

            BuildBackdrop();
            RectTransform safeFrame = BuildSafeFrame();
            BuildTopBar(safeFrame);
            BuildTwoTierCommandRow(safeFrame);
            BuildSoloOptionsDrawer(safeFrame);
            BuildHostFriendsDrawer(safeFrame);
            BuildJoinByCodeDrawer(safeFrame);
            BuildProfileModal(safeFrame);
            BuildBusyOverlay(safeFrame);
            CuuChauPointerFeedback.AttachAllUnder(_rootRect);
            _initialized = true;

            LoadDisplayNameFromPrefs();
            SelectSoloSeats(4);
            CollapseAllDrawers();
            SetServerStatus(true, string.Empty, canRetry: false);
            SetBusy(false);
        }

        private void OnDestroy()
        {
            if (_runtimeBackdropMat != null)
            {
                DestroyImmediate(_runtimeBackdropMat);
                _runtimeBackdropMat = null;
            }
        }

        public void SetVisible(bool visible)
        {
            if (visible && !_initialized)
            {
                InitializeView(_catalog, _serifFont, _sansFont, _monoFont);
            }
            if (!visible)
            {
                CollapseAllDrawers();
                if (_profileModalObj != null) _profileModalObj.SetActive(false);
                CuuChauPointerFeedback.ResetCursorToDefault();
            }
            else
            {
                LoadDisplayNameFromPrefs();
            }
            gameObject.SetActive(visible);
        }

        public void SetServerStatus(bool ready, string statusText, bool canRetry = false)
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);

            string trimmed = string.IsNullOrWhiteSpace(statusText) ? string.Empty : statusText.Trim();
            bool isTransientBoot = !canRetry && string.Equals(trimmed, "Đang chuẩn bị bàn đấu...", StringComparison.OrdinalIgnoreCase);
            bool showBanner = !ready && !isTransientBoot && (canRetry || !string.IsNullOrEmpty(trimmed));
            if (_serverStatusBannerObj != null)
            {
                _serverStatusBannerObj.SetActive(showBanner);
            }

            if (!showBanner)
            {
                return;
            }

            if (_serverStatusPillBorder != null)
            {
                _serverStatusPillBorder.color = canRetry
                    ? new Color(ErrorCrimsonColor.r, ErrorCrimsonColor.g, ErrorCrimsonColor.b, 0.72f)
                    : MutedBronzeBorder;
            }

            if (_serverStatusText != null)
            {
                string msg = string.IsNullOrWhiteSpace(statusText)
                    ? "Chưa thể khởi tạo bàn đấu. Vui lòng thử lại."
                    : statusText.Trim();
                _serverStatusText.text = $"• {msg}";
                _serverStatusText.color = canRetry ? ErrorCrimsonColor : WaitingAmberColor;
            }

            if (_retrySidecarBtn != null)
            {
                _retrySidecarBtn.gameObject.SetActive(canRetry);
            }
        }

        public void SetBusy(bool busy, string busyLabel = null)
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);

            _isBusy = busy;
            if (_busyOverlayObj != null)
            {
                _busyOverlayObj.SetActive(busy);
            }
            if (_busyLabelText != null)
            {
                _busyLabelText.text = string.IsNullOrWhiteSpace(busyLabel)
                    ? "Đang mở chiến trường..."
                    : busyLabel;
            }

            bool enabled = !busy;
            SetSelectableInteractable(_profileBtn, enabled);
            SetSelectableInteractable(_settingsBtn, enabled);
            SetSelectableInteractable(_retrySidecarBtn, enabled);
            SetSelectableInteractable(_playSoloBtn, enabled);
            SetSelectableInteractable(_soloOptionsToggleBtn, enabled);
            SetSelectableInteractable(_playTutorialBtn, enabled);
            SetSelectableInteractable(_hostToggleBtn, enabled);
            SetSelectableInteractable(_hostSameLanBtn, enabled);
            SetSelectableInteractable(_hostDiffNetBtn, enabled);
            SetSelectableInteractable(_joinToggleBtn, enabled);
            SetSelectableInteractable(_joinRoomBtn, enabled);
            if (_inviteInput != null) _inviteInput.interactable = enabled;
            if (_profileNameInput != null) _profileNameInput.interactable = enabled;
            for (int i = 0; i < _soloSeatButtons.Length; i++)
            {
                SetSelectableInteractable(_soloSeatButtons[i], enabled);
            }
        }

        public void PopulateDemoPreview()
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);

            SetDisplayNameInternal("Lưu Huyền", saveToPrefs: false);
            if (_inviteInput != null) _inviteInput.SetTextWithoutNotify(string.Empty);
            ClearJoinError();
            CollapseAllDrawers();
            if (_profileModalObj != null) _profileModalObj.SetActive(false);

            SelectSoloSeats(4);
            SetServerStatus(true, string.Empty, canRetry: false);
            SetBusy(false);
        }

        public static bool ParseInviteInput(
            string raw,
            string defaultBaseUrl,
            out string resolvedBaseUrl,
            out string roomCode)
        {
            resolvedBaseUrl = string.Empty;
            roomCode = string.Empty;

            if (string.IsNullOrWhiteSpace(raw)) return false;

            string trimmed = raw.Trim();
            string fallbackBase = NormalizeBaseUrl(string.IsNullOrWhiteSpace(defaultBaseUrl) ? DefaultLocalBaseUrl : defaultBaseUrl);
            if (string.IsNullOrEmpty(fallbackBase)) fallbackBase = DefaultLocalBaseUrl;

            int hashIdx = trimmed.IndexOf('#');
            if (hashIdx >= 0)
            {
                string rawHostPart = trimmed.Substring(0, hashIdx).Trim();
                string rawCodePart = trimmed.Substring(hashIdx + 1).Trim();
                if (!TryNormalizeRoomCode(rawCodePart, out roomCode)) return false;

                if (string.IsNullOrEmpty(rawHostPart))
                {
                    resolvedBaseUrl = fallbackBase;
                    return true;
                }

                string normalizedUrl = NormalizeBaseUrl(rawHostPart);
                if (string.IsNullOrEmpty(normalizedUrl)) return false;

                resolvedBaseUrl = normalizedUrl;
                return true;
            }

            if (TryNormalizeRoomCode(trimmed, out roomCode))
            {
                resolvedBaseUrl = fallbackBase;
                return true;
            }

            return false;
        }

        public static string GetIdentityDistributionSummary(int playerCount)
        {
            return playerCount switch
            {
                4 => "1 Chủ Công · 2 Nghĩa Quân · 1 Ám Ảnh",
                5 => "1 Chủ Công · 1 Hộ Pháp · 2 Nghĩa Quân · 1 Ám Ảnh",
                6 => "1 Chủ Công · 1 Hộ Pháp · 3 Nghĩa Quân · 1 Ám Ảnh",
                7 => "1 Chủ Công · 2 Hộ Pháp · 3 Nghĩa Quân · 1 Ám Ảnh",
                8 => "1 Chủ Công · 2 Hộ Pháp · 3 Nghĩa Quân · 2 Ám Ảnh",
                _ => "1 Chủ Công · 2 Nghĩa Quân · 1 Ám Ảnh",
            };
        }

        private static bool TryNormalizeRoomCode(string rawCode, out string normalizedCode)
        {
            normalizedCode = string.Empty;
            if (string.IsNullOrWhiteSpace(rawCode)) return false;

            string candidate = rawCode.Trim().ToUpperInvariant();
            if (candidate.Length < 4 || candidate.Length > 12) return false;

            for (int i = 0; i < candidate.Length; i++)
            {
                char c = candidate[i];
                bool isAlphaNum = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
                if (!isAlphaNum) return false;
            }

            normalizedCode = candidate;
            return true;
        }

        private static string NormalizeBaseUrl(string rawUrl)
        {
            if (string.IsNullOrWhiteSpace(rawUrl)) return string.Empty;
            string cleaned = rawUrl.Trim().TrimEnd('/');
            if (!cleaned.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !cleaned.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = "http://" + cleaned;
            }

            if (!Uri.TryCreate(cleaned, UriKind.Absolute, out Uri uri)) return string.Empty;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return string.Empty;
            if (string.IsNullOrWhiteSpace(uri.Host)) return string.Empty;

            return uri.IsDefaultPort
                ? $"{uri.Scheme}://{uri.Host}"
                : $"{uri.Scheme}://{uri.Authority}";
        }

        private void BuildBackdrop()
        {
            var bgGo = new GameObject("LobbyBackdrop", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(_rootRect, false);
            StretchFull(bgGo.GetComponent<RectTransform>(), 0f, 0f);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.color = OpaqueObsidianBase;
            bgImg.raycastTarget = true;

            var texGo = new GameObject("LobbyBackdropArt", typeof(RectTransform), typeof(Image));
            texGo.transform.SetParent(_rootRect, false);
            StretchFull(texGo.GetComponent<RectTransform>(), 0f, 0f);
            _backdropArtImage = texGo.GetComponent<Image>();
            _backdropArtImage.preserveAspect = false;
            _backdropArtImage.color = Color.white;
            _backdropArtImage.raycastTarget = false;
            ApplyBackdropSprite();

            var centerDimGo = new GameObject("CenterBreathDimmer", typeof(RectTransform), typeof(Image));
            centerDimGo.transform.SetParent(_rootRect, false);
            StretchFull(centerDimGo.GetComponent<RectTransform>(), 0f, 0f);
            var centerDimImg = centerDimGo.GetComponent<Image>();
            centerDimImg.color = CenterDimmerColor;
            centerDimImg.raycastTarget = false;

            CreateVignetteBand("TopVignetteBand", new Vector2(0f, 0.82f), new Vector2(1f, 1f), new Color(0.024f, 0.020f, 0.017f, 0.62f), opaqueAtTop: true);
            CreateVignetteBand("BottomVignetteBand", new Vector2(0f, 0f), new Vector2(1f, 0.48f), EdgeVignetteColor, opaqueAtTop: false);
        }

        private void CreateVignetteBand(string name, Vector2 anchorMin, Vector2 anchorMax, Color color, bool opaqueAtTop)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_rootRect, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = CreateVerticalFadeSprite(color, opaqueAtTop);
            img.color = Color.white;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;
        }

        private static Sprite CreateVerticalFadeSprite(Color baseColor, bool opaqueAtTop)
        {
            const int height = 64;
            var tex = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color[height];
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1); // 0 = bottom, 1 = top
                float weight = opaqueAtTop ? t : (1f - t);
                float smooth = weight * weight * (3f - 2f * weight);
                pixels[y] = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * smooth);
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, 1f, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void ApplyBackdropSprite()
        {
            if (_backdropArtImage == null || _catalog == null) return;
            Sprite sprite = _catalog.lobbyHallBackdrop != null ? _catalog.lobbyHallBackdrop : _catalog.tableBoard25D;
            _backdropArtImage.sprite = sprite;
            _backdropArtImage.enabled = sprite != null;

            if (sprite != null &&
                _catalog.lobbyLivingMaterial != null &&
                _catalog.lobbyFlowMask != null &&
                _catalog.lobbyExtraMask != null &&
                sprite == _catalog.lobbyHallBackdrop)
            {
                if (_runtimeBackdropMat == null)
                {
                    _runtimeBackdropMat = new Material(_catalog.lobbyLivingMaterial)
                    {
                        hideFlags = HideFlags.DontSave,
                    };
                }
                _runtimeBackdropMat.SetTexture(ShaderFlowMaskId, _catalog.lobbyFlowMask);
                _runtimeBackdropMat.SetTexture(ShaderExtraMaskId, _catalog.lobbyExtraMask);
                Vector4 outer = DataUtility.GetOuterUV(sprite);
                Vector4 uvRect = new(outer.x, outer.y, Mathf.Max(0.001f, outer.z - outer.x), Mathf.Max(0.001f, outer.w - outer.y));
                _runtimeBackdropMat.SetVector(ShaderUvRectId, uvRect);
                _backdropArtImage.material = _runtimeBackdropMat;
            }
            else
            {
                _backdropArtImage.material = null;
            }
        }

        private RectTransform BuildSafeFrame()
        {
            var frameGo = new GameObject("LobbySafeFrame", typeof(RectTransform));
            frameGo.transform.SetParent(_rootRect, false);
            var rt = frameGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.036f, 0.042f);
            rt.anchorMax = new Vector2(0.964f, 0.962f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private void BuildTopBar(RectTransform safeFrame)
        {
            var topBar = CreateBorderedPanel("TopHeaderPlaque", safeFrame, PanelObsidian, MutedBronzeBorder, 1f);
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 0.885f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.offsetMin = Vector2.zero;
            topRt.offsetMax = Vector2.zero;

            Transform inner = topBar.transform.GetChild(0);

            // Left: Clean Game Title (NO permanent status badge clutter!)
            var titleTmp = CreateLabel(
                "MainTitle",
                inner,
                "CỬU CHÂU ẨN KIẾM",
                33f,
                FontStyles.Bold,
                GoldIvoryColor,
                TextAlignmentOptions.MidlineLeft,
                _serifFont);
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 24f;
            titleTmp.fontSizeMax = 33f;
            var titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0.02f, 0.08f);
            titleRt.anchorMax = new Vector2(0.56f, 0.92f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;

            // Right: Only [Hồ Sơ: <Name>] and [Cài Đặt]
            var rightGroup = new GameObject("HeaderRightActions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rightGroup.transform.SetParent(inner, false);
            var rightRt = rightGroup.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(0.58f, 0.14f);
            rightRt.anchorMax = new Vector2(0.985f, 0.86f);
            rightRt.offsetMin = Vector2.zero;
            rightRt.offsetMax = Vector2.zero;

            var hlg = rightGroup.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            hlg.childAlignment = TextAnchor.MiddleRight;

            _profileBtn = CreateSecondaryButton(
                "ProfileButton",
                rightRt,
                $"Hồ Sơ: {DefaultDisplayName}",
                17f,
                out _,
                out _profileBtnLabel,
                OpenProfileModal);
            var profLe = _profileBtn.gameObject.AddComponent<LayoutElement>();
            profLe.preferredWidth = 246f;
            profLe.minWidth = 190f;
            _profileBtnLabel.enableAutoSizing = true;
            _profileBtnLabel.fontSizeMin = 14f;
            _profileBtnLabel.fontSizeMax = 17f;

            _settingsBtn = CreateSecondaryButton(
                "SettingsButton",
                rightRt,
                "Cài Đặt",
                17f,
                out _,
                out _,
                () =>
                {
                    if (_isBusy) return;
                    if (OnOpenSettingsRequested != null) OnOpenSettingsRequested.Invoke();
                    else OnOpenHandbookRequested?.Invoke();
                });
            var setLe = _settingsBtn.gameObject.AddComponent<LayoutElement>();
            setLe.preferredWidth = 142f;
            setLe.minWidth = 120f;

            // Conditional Error-Only Banner below TopHeader (Hidden when server is healthy!)
            _serverStatusBannerObj = CreateBorderedPanel("ServerErrorBanner", safeFrame, SubSurfaceObsidian, ErrorCrimsonColor, 1f);
            _serverStatusPillBorder = _serverStatusBannerObj.GetComponent<Image>();
            var errBannerRt = _serverStatusBannerObj.GetComponent<RectTransform>();
            errBannerRt.anchorMin = new Vector2(0f, 0.815f);
            errBannerRt.anchorMax = new Vector2(0.62f, 0.875f);
            errBannerRt.offsetMin = Vector2.zero;
            errBannerRt.offsetMax = Vector2.zero;

            Transform errInner = _serverStatusBannerObj.transform.GetChild(0);
            _serverStatusText = CreateLabel(
                "ServerStatusText",
                errInner,
                string.Empty,
                15.5f,
                FontStyles.Bold,
                ErrorCrimsonColor,
                TextAlignmentOptions.MidlineLeft,
                _sansFont);
            var statusTextRt = _serverStatusText.rectTransform;
            statusTextRt.anchorMin = Vector2.zero;
            statusTextRt.anchorMax = Vector2.one;
            statusTextRt.offsetMin = new Vector2(14f, 2f);
            statusTextRt.offsetMax = new Vector2(-112f, -2f);

            _retrySidecarBtn = CreateSecondaryButton(
                "RetrySidecarButton",
                errInner,
                "Thử lại",
                15f,
                out _,
                out _,
                () =>
                {
                    if (!_isBusy) OnRetrySidecarRequested?.Invoke();
                });
            var retryRt = _retrySidecarBtn.GetComponent<RectTransform>();
            retryRt.anchorMin = new Vector2(1f, 0.08f);
            retryRt.anchorMax = new Vector2(1f, 0.92f);
            retryRt.pivot = new Vector2(1f, 0.5f);
            retryRt.anchoredPosition = new Vector2(-6f, 0f);
            retryRt.sizeDelta = new Vector2(96f, 0f);
            _serverStatusBannerObj.SetActive(false);
        }

        private void BuildTwoTierCommandRow(RectTransform safeFrame)
        {
            var stageGo = new GameObject("FocusedCommandStage", typeof(RectTransform));
            stageGo.transform.SetParent(safeFrame, false);
            var stageRt = stageGo.GetComponent<RectTransform>();
            stageRt.anchorMin = new Vector2(0f, 0f);
            stageRt.anchorMax = new Vector2(1f, 0.365f);
            stageRt.offsetMin = Vector2.zero;
            stageRt.offsetMax = Vector2.zero;

            BuildPrimarySoloPlaque(stageRt);
            BuildSecondaryFriendsPlaque(stageRt);
        }

        private void BuildPrimarySoloPlaque(RectTransform stageRt)
        {
            var outerGo = CreateBorderedPanel("Plaque_PrimarySolo", stageRt, PanelObsidian, FocalBronzeBorder, 1.5f);
            var outerRt = outerGo.GetComponent<RectTransform>();
            outerRt.anchorMin = new Vector2(0f, 0f);
            outerRt.anchorMax = new Vector2(0.515f, 1f);
            outerRt.offsetMin = Vector2.zero;
            outerRt.offsetMax = Vector2.zero;

            RectTransform inner = outerGo.transform.GetChild(0) as RectTransform;
            AttachNineSliceFrameOverlay(inner, 0.65f);

            var titleTmp = CreateLabel(
                "SoloPlaqueTitle",
                inner,
                "LUYỆN TẬP CÙNG MÁY",
                23f,
                FontStyles.Bold,
                GoldIvoryColor,
                TextAlignmentOptions.MidlineLeft,
                _serifFont);
            var titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.72f);
            titleRt.anchorMax = new Vector2(1f, 0.93f);
            titleRt.offsetMin = new Vector2(26f, 0f);
            titleRt.offsetMax = new Vector2(-26f, 0f);

            var subTmp = CreateLabel(
                "SoloPlaqueSubtitle",
                inner,
                "Đấu ngay cùng Máy thông minh — gọn nhẹ 1 chạm",
                15.5f,
                FontStyles.Normal,
                BodyIvoryColor,
                TextAlignmentOptions.MidlineLeft,
                _sansFont);
            var subRt = subTmp.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.59f);
            subRt.anchorMax = new Vector2(1f, 0.72f);
            subRt.offsetMin = new Vector2(26f, 0f);
            subRt.offsetMax = new Vector2(-26f, 0f);

            _playSoloBtn = CreatePrimaryCinnabarButton(
                "PlaySoloButton",
                inner,
                "VÀO TRẬN ĐẤU MÁY (4 NGƯỜI)",
                HandlePlaySoloClicked,
                out _playSoloLabel);
            _playSoloLabel.enableAutoSizing = true;
            _playSoloLabel.fontSizeMin = 16.5f;
            _playSoloLabel.fontSizeMax = 21f;
            var btnRt = _playSoloBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0f, 0.30f);
            btnRt.anchorMax = new Vector2(1f, 0.54f);
            btnRt.offsetMin = new Vector2(24f, 0f);
            btnRt.offsetMax = new Vector2(-24f, 0f);

            _soloOptionsToggleBtn = CreateSecondaryButton(
                "SoloOptionsToggleButton",
                inner,
                "Tùy chọn số người & Hướng dẫn 90s [+]",
                16f,
                out _,
                out _soloOptionsToggleLabel,
                ToggleSoloOptionsDrawer);
            _soloOptionsToggleLabel.color = MutedGoldColor;
            var optRt = _soloOptionsToggleBtn.GetComponent<RectTransform>();
            optRt.anchorMin = new Vector2(0f, 0.08f);
            optRt.anchorMax = new Vector2(1f, 0.25f);
            optRt.offsetMin = new Vector2(24f, 0f);
            optRt.offsetMax = new Vector2(-24f, 0f);
        }

        private void BuildSecondaryFriendsPlaque(RectTransform stageRt)
        {
            var outerGo = CreateBorderedPanel("Plaque_SecondaryFriends", stageRt, SecondaryPanelObsidian, MutedBronzeBorder, 1f);
            var outerRt = outerGo.GetComponent<RectTransform>();
            outerRt.anchorMin = new Vector2(0.545f, 0f);
            outerRt.anchorMax = new Vector2(1f, 1f);
            outerRt.offsetMin = Vector2.zero;
            outerRt.offsetMax = Vector2.zero;

            RectTransform inner = outerGo.transform.GetChild(0) as RectTransform;
            AttachNineSliceFrameOverlay(inner, 0.42f);

            var titleTmp = CreateLabel(
                "FriendsPlaqueTitle",
                inner,
                "CHƠI CÙNG BẠN BÈ",
                23f,
                FontStyles.Bold,
                GoldIvoryColor,
                TextAlignmentOptions.MidlineLeft,
                _serifFont);
            var titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.72f);
            titleRt.anchorMax = new Vector2(1f, 0.93f);
            titleRt.offsetMin = new Vector2(24f, 0f);
            titleRt.offsetMax = new Vector2(-24f, 0f);

            var subTmp = CreateLabel(
                "FriendsPlaqueSubtitle",
                inner,
                "Chọn Mở phòng mới hoặc Tìm phòng bằng mã từ bạn bè",
                15.5f,
                FontStyles.Normal,
                BodyIvoryColor,
                TextAlignmentOptions.MidlineLeft,
                _sansFont);
            var subRt = subTmp.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.59f);
            subRt.anchorMax = new Vector2(1f, 0.72f);
            subRt.offsetMin = new Vector2(24f, 0f);
            subRt.offsetMax = new Vector2(-24f, 0f);

            _hostToggleBtn = CreateSecondaryButton(
                "HostCategoryButton",
                inner,
                "Mở Phòng (4-8 Người) [+]",
                17.5f,
                out _,
                out _hostToggleLabel,
                ToggleHostDrawer);
            var hostRt = _hostToggleBtn.GetComponent<RectTransform>();
            hostRt.anchorMin = new Vector2(0f, 0.32f);
            hostRt.anchorMax = new Vector2(1f, 0.53f);
            hostRt.offsetMin = new Vector2(24f, 0f);
            hostRt.offsetMax = new Vector2(-24f, 0f);

            _joinToggleBtn = CreateSecondaryButton(
                "JoinByCodeCategoryButton",
                inner,
                "Tìm Phòng Bằng Mã [+]",
                17f,
                out _,
                out _joinToggleLabel,
                ToggleJoinDrawer);
            var joinRt = _joinToggleBtn.GetComponent<RectTransform>();
            joinRt.anchorMin = new Vector2(0f, 0.08f);
            joinRt.anchorMax = new Vector2(1f, 0.27f);
            joinRt.offsetMin = new Vector2(24f, 0f);
            joinRt.offsetMax = new Vector2(-24f, 0f);
        }

        private void BuildSoloOptionsDrawer(RectTransform safeFrame)
        {
            _soloOptionsDrawerObj = CreateBorderedPanel(
                "SoloOptionsDrawer",
                safeFrame,
                new Color(0.052f, 0.042f, 0.035f, 0.97f),
                FocalBronzeBorder,
                1.5f);
            var rt = _soloOptionsDrawerObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.385f);
            rt.anchorMax = new Vector2(0.515f, 0.745f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Transform inner = _soloOptionsDrawerObj.transform.GetChild(0);

            var header = CreateLabel("DrawerTitle", inner, "CHỌN SỐ NGƯỜI & HƯỚNG DẪN TÂN THỦ", 16.5f, FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.MidlineLeft, _serifFont);
            var hRt = header.rectTransform;
            hRt.anchorMin = new Vector2(0f, 0.78f);
            hRt.anchorMax = new Vector2(0.80f, 0.96f);
            hRt.offsetMin = new Vector2(20f, 0f);
            hRt.offsetMax = Vector2.zero;

            var closeBtn = CreateSecondaryButton("CloseSoloDrawerBtn", inner, "Đóng", 15f, out _, out _, () => SetSoloDrawerOpen(false));
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.81f, 0.79f);
            cRt.anchorMax = new Vector2(0.97f, 0.95f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            var seatRowGo = new GameObject("SoloSeatSelectorRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            seatRowGo.transform.SetParent(inner, false);
            var seatRowRt = seatRowGo.GetComponent<RectTransform>();
            seatRowRt.anchorMin = new Vector2(0f, 0.51f);
            seatRowRt.anchorMax = new Vector2(1f, 0.73f);
            seatRowRt.offsetMin = new Vector2(20f, 0f);
            seatRowRt.offsetMax = new Vector2(-20f, 0f);

            var seatHlg = seatRowGo.GetComponent<HorizontalLayoutGroup>();
            seatHlg.spacing = 8f;
            seatHlg.childControlWidth = true;
            seatHlg.childControlHeight = true;
            seatHlg.childForceExpandWidth = true;
            seatHlg.childForceExpandHeight = true;

            for (int i = 0; i < SoloSeatOptions.Length; i++)
            {
                int seats = SoloSeatOptions[i];
                _soloSeatButtons[i] = CreateSelectableChipButton(
                    $"SeatOption_{seats}",
                    seatRowRt,
                    $"{seats} Người",
                    15.5f,
                    out _soloSeatButtonBgs[i],
                    out _soloSeatButtonBorders[i],
                    out _soloSeatButtonLabels[i],
                    () => SelectSoloSeats(seats));
            }

            var summaryBox = CreateBorderedPanel("IdentityBreakdownBox", inner, SubSurfaceObsidian, MutedBronzeBorder, 1f);
            var summaryBoxRt = summaryBox.GetComponent<RectTransform>();
            summaryBoxRt.anchorMin = new Vector2(0f, 0.30f);
            summaryBoxRt.anchorMax = new Vector2(1f, 0.46f);
            summaryBoxRt.offsetMin = new Vector2(20f, 0f);
            summaryBoxRt.offsetMax = new Vector2(-20f, 0f);

            _soloSummaryText = CreateLabel("SoloSummaryText", summaryBox.transform.GetChild(0), string.Empty, 15.5f, FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.Center, _sansFont);
            StretchFull(_soloSummaryText.rectTransform, 10f, 2f);

            _playTutorialBtn = CreateSecondaryButton(
                "TutorialQuickButton",
                inner,
                "Ván Hướng Dẫn 90 Giây · Chỉ Dẫn 6 Mốc Tân Thủ",
                15.5f,
                out _playTutorialBtnBg,
                out _playTutorialLabel,
                HandlePlayTutorialClicked);
            _playTutorialLabel.color = ReadyJadeColor;
            var tutRt = _playTutorialBtn.GetComponent<RectTransform>();
            tutRt.anchorMin = new Vector2(0f, 0.06f);
            tutRt.anchorMax = new Vector2(1f, 0.25f);
            tutRt.offsetMin = new Vector2(20f, 0f);
            tutRt.offsetMax = new Vector2(-20f, 0f);

            _soloOptionsDrawerObj.SetActive(false);
        }

        private void BuildHostFriendsDrawer(RectTransform safeFrame)
        {
            _hostDrawerObj = CreateBorderedPanel(
                "HostFriendsDrawer",
                safeFrame,
                new Color(0.052f, 0.042f, 0.035f, 0.97f),
                FocalBronzeBorder,
                1.5f);
            var rt = _hostDrawerObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.545f, 0.385f);
            rt.anchorMax = new Vector2(1f, 0.745f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Transform inner = _hostDrawerObj.transform.GetChild(0);

            var header = CreateLabel("HostDrawerTitle", inner, "CHỌN CÁCH MỞ PHÒNG CHƠI CÙNG BẠN", 16.5f, FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.MidlineLeft, _serifFont);
            var hRt = header.rectTransform;
            hRt.anchorMin = new Vector2(0f, 0.78f);
            hRt.anchorMax = new Vector2(0.80f, 0.96f);
            hRt.offsetMin = new Vector2(20f, 0f);
            hRt.offsetMax = Vector2.zero;

            var closeBtn = CreateSecondaryButton("CloseHostDrawerBtn", inner, "Đóng", 15f, out _, out _, () => SetHostDrawerOpen(false));
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.81f, 0.79f);
            cRt.anchorMax = new Vector2(0.97f, 0.95f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            _hostSameLanBtn = CreateSecondaryButton(
                "HostSameLanButton",
                inner,
                "Tạo phòng chung mạng LAN / Wi-Fi",
                16.5f,
                out _hostSameLanBtnBg,
                out _,
                () => HandleHostRoomClicked(preferVpn: false));
            var lanRt = _hostSameLanBtn.GetComponent<RectTransform>();
            lanRt.anchorMin = new Vector2(0f, 0.50f);
            lanRt.anchorMax = new Vector2(1f, 0.72f);
            lanRt.offsetMin = new Vector2(20f, 0f);
            lanRt.offsetMax = new Vector2(-20f, 0f);

            _hostDiffNetBtn = CreateSecondaryButton(
                "HostDifferentNetworkButton",
                inner,
                "Tạo phòng khác mạng (VPN)",
                16.5f,
                out _hostDiffNetBtnBg,
                out _,
                () => HandleHostRoomClicked(preferVpn: true));
            var vpnRt = _hostDiffNetBtn.GetComponent<RectTransform>();
            vpnRt.anchorMin = new Vector2(0f, 0.24f);
            vpnRt.anchorMax = new Vector2(1f, 0.46f);
            vpnRt.offsetMin = new Vector2(20f, 0f);
            vpnRt.offsetMax = new Vector2(-20f, 0f);

            var tip = CreateLabel(
                "HostModeTip",
                inner,
                "Khác mạng: cả nhóm vào chung Radmin VPN hoặc Tailscale (0 đồng) trước khi mở phòng.",
                14.5f,
                FontStyles.Normal,
                MutedGoldColor,
                TextAlignmentOptions.MidlineLeft,
                _sansFont);
            tip.textWrappingMode = TextWrappingModes.Normal;
            var tipRt = tip.rectTransform;
            tipRt.anchorMin = new Vector2(0f, 0.04f);
            tipRt.anchorMax = new Vector2(1f, 0.21f);
            tipRt.offsetMin = new Vector2(20f, 0f);
            tipRt.offsetMax = new Vector2(-20f, 0f);

            _hostDrawerObj.SetActive(false);
        }

        private void BuildJoinByCodeDrawer(RectTransform safeFrame)
        {
            _joinDrawerObj = CreateBorderedPanel(
                "JoinByCodeDrawer",
                safeFrame,
                new Color(0.052f, 0.042f, 0.035f, 0.97f),
                FocalBronzeBorder,
                1.5f);
            var rt = _joinDrawerObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.545f, 0.385f);
            rt.anchorMax = new Vector2(1f, 0.705f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Transform inner = _joinDrawerObj.transform.GetChild(0);

            var header = CreateLabel("JoinDrawerTitle", inner, "TÌM PHÒNG BẰNG MÃ MỜI", 16.5f, FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.MidlineLeft, _serifFont);
            var hRt = header.rectTransform;
            hRt.anchorMin = new Vector2(0f, 0.74f);
            hRt.anchorMax = new Vector2(0.80f, 0.96f);
            hRt.offsetMin = new Vector2(20f, 0f);
            hRt.offsetMax = Vector2.zero;

            var closeBtn = CreateSecondaryButton("CloseJoinDrawerBtn", inner, "Đóng", 15f, out _, out _, () => SetJoinDrawerOpen(false));
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.81f, 0.75f);
            cRt.anchorMax = new Vector2(0.97f, 0.94f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            _inviteInput = CreateInputField(
                "SmartInviteInput",
                inner,
                "Nhập mã phòng 6 ký tự (VD: K9M2P4) hoặc dán lời mời...",
                _sansFont,
                16f,
                96);
            var inviteRt = _inviteInput.GetComponent<RectTransform>();
            inviteRt.anchorMin = new Vector2(0f, 0.44f);
            inviteRt.anchorMax = new Vector2(1f, 0.68f);
            inviteRt.offsetMin = new Vector2(20f, 0f);
            inviteRt.offsetMax = new Vector2(-20f, 0f);
            _inviteInput.onValueChanged.AddListener(_ => ClearJoinError());

            _joinErrorText = CreateLabel("JoinErrorText", inner, string.Empty, 14.5f, FontStyles.Normal, ErrorCrimsonColor, TextAlignmentOptions.MidlineLeft, _sansFont);
            var errRt = _joinErrorText.rectTransform;
            errRt.anchorMin = new Vector2(0f, 0.27f);
            errRt.anchorMax = new Vector2(1f, 0.41f);
            errRt.offsetMin = new Vector2(20f, 0f);
            errRt.offsetMax = new Vector2(-20f, 0f);

            _joinRoomBtn = CreatePrimaryCinnabarButton("JoinRoomButton", inner, "Vào Phòng Ngay", HandleJoinRoomClicked, out _);
            var jBtnRt = _joinRoomBtn.GetComponent<RectTransform>();
            jBtnRt.anchorMin = new Vector2(0f, 0.06f);
            jBtnRt.anchorMax = new Vector2(1f, 0.25f);
            jBtnRt.offsetMin = new Vector2(20f, 0f);
            jBtnRt.offsetMax = new Vector2(-20f, 0f);

            _joinDrawerObj.SetActive(false);
        }

        private void BuildProfileModal(RectTransform safeFrame)
        {
            _profileModalObj = new GameObject("ProfileModalOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
            _profileModalObj.transform.SetParent(safeFrame.parent, false);
            StretchFull(_profileModalObj.GetComponent<RectTransform>(), 0f, 0f);
            _profileModalObj.GetComponent<Image>().color = new Color(0.02f, 0.015f, 0.013f, 0.78f);
            var bgBtn = _profileModalObj.GetComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(CloseProfileModal);

            var cardGo = CreateBorderedPanel("ProfileModalCard", _profileModalObj.transform, PanelObsidian, FocalBronzeBorder, 1.5f);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(540f, 290f);

            Transform inner = cardGo.transform.GetChild(0);
            inner.GetComponent<Image>().raycastTarget = true;

            var titleTmp = CreateLabel("ProfileTitle", inner, "HỒ SƠ HIỆP KHÁCH", 22f, FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.MidlineLeft, _serifFont);
            var titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.78f);
            titleRt.anchorMax = new Vector2(1f, 0.95f);
            titleRt.offsetMin = new Vector2(24f, 0f);
            titleRt.offsetMax = new Vector2(-24f, 0f);

            var subTmp = CreateLabel("ProfileSub", inner, "Biệt danh hiển thị trên bàn đấu (chỉ đổi tại đây):", 15.5f, FontStyles.Normal, BodyIvoryColor, TextAlignmentOptions.MidlineLeft, _sansFont);
            var subRt = subTmp.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.63f);
            subRt.anchorMax = new Vector2(1f, 0.76f);
            subRt.offsetMin = new Vector2(24f, 0f);
            subRt.offsetMax = new Vector2(-24f, 0f);

            _profileNameInput = CreateInputField("ProfileNameInput", inner, "Nhập tên Hiệp Khách (2-20 ký tự)...", _sansFont, 17f, 20);
            var inputRt = _profileNameInput.GetComponent<RectTransform>();
            inputRt.anchorMin = new Vector2(0f, 0.39f);
            inputRt.anchorMax = new Vector2(1f, 0.58f);
            inputRt.offsetMin = new Vector2(24f, 0f);
            inputRt.offsetMax = new Vector2(-24f, 0f);
            _profileNameInput.onValueChanged.AddListener(_ => ClearProfileHint());

            _profileHintText = CreateLabel("ProfileHint", inner, "Tên tự lưu trên máy cho các ván sau.", 14.5f, FontStyles.Normal, MutedGoldColor, TextAlignmentOptions.MidlineLeft, _sansFont);
            var hintRt = _profileHintText.rectTransform;
            hintRt.anchorMin = new Vector2(0f, 0.25f);
            hintRt.anchorMax = new Vector2(1f, 0.37f);
            hintRt.offsetMin = new Vector2(24f, 0f);
            hintRt.offsetMax = new Vector2(-24f, 0f);

            _saveProfileBtn = CreatePrimaryCinnabarButton("SaveProfileBtn", inner, "Lưu Biệt Danh", HandleSaveProfileClicked, out _);
            var saveRt = _saveProfileBtn.GetComponent<RectTransform>();
            saveRt.anchorMin = new Vector2(0.05f, 0.06f);
            saveRt.anchorMax = new Vector2(0.58f, 0.22f);
            saveRt.offsetMin = Vector2.zero;
            saveRt.offsetMax = Vector2.zero;

            _closeProfileBtn = CreateSecondaryButton("CloseProfileBtn", inner, "Đóng", 16f, out _, out _, CloseProfileModal);
            var closeRt = _closeProfileBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0.62f, 0.06f);
            closeRt.anchorMax = new Vector2(0.95f, 0.22f);
            closeRt.offsetMin = Vector2.zero;
            closeRt.offsetMax = Vector2.zero;

            _profileModalObj.SetActive(false);
        }

        private void BuildBusyOverlay(RectTransform safeFrame)
        {
            _busyOverlayObj = new GameObject("BusyOverlay", typeof(RectTransform), typeof(Image));
            _busyOverlayObj.transform.SetParent(safeFrame, false);
            StretchFull(_busyOverlayObj.GetComponent<RectTransform>(), 0f, 0f);
            var overlayImg = _busyOverlayObj.GetComponent<Image>();
            overlayImg.color = new Color(0.025f, 0.020f, 0.018f, 0.78f);
            overlayImg.raycastTarget = true;

            var cardGo = CreateBorderedPanel("BusyCard", _busyOverlayObj.GetComponent<RectTransform>(), PanelObsidian, FocalBronzeBorder, 1.5f);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(540f, 128f);

            _busyLabelText = CreateLabel("BusyLabel", cardGo.transform.GetChild(0), "Đang mở chiến trường...", 19f, FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.Center, _serifFont);
            StretchFull(_busyLabelText.rectTransform, 24f, 16f);
            _busyOverlayObj.SetActive(false);
        }

        private void ToggleSoloOptionsDrawer()
        {
            if (_isBusy) return;
            SetSoloDrawerOpen(!_soloOptionsOpen);
        }

        private void SetSoloDrawerOpen(bool open)
        {
            _soloOptionsOpen = open;
            if (_soloOptionsDrawerObj != null)
            {
                _soloOptionsDrawerObj.SetActive(open);
                if (open) _soloOptionsDrawerObj.transform.SetAsLastSibling();
            }
            if (_soloOptionsToggleLabel != null)
            {
                _soloOptionsToggleLabel.text = open
                    ? "Tùy chọn số người & Hướng dẫn 90s [-]"
                    : "Tùy chọn số người & Hướng dẫn 90s [+]";
            }
        }

        private void ToggleHostDrawer()
        {
            if (_isBusy) return;
            SetHostDrawerOpen(!_hostDrawerOpen);
        }

        private void SetHostDrawerOpen(bool open)
        {
            _hostDrawerOpen = open;
            if (open && _joinDrawerOpen) SetJoinDrawerOpen(false);
            if (_hostDrawerObj != null)
            {
                _hostDrawerObj.SetActive(open);
                if (open) _hostDrawerObj.transform.SetAsLastSibling();
            }
            if (_hostToggleLabel != null)
            {
                _hostToggleLabel.text = open ? "Mở Phòng (4-8 Người) [-]" : "Mở Phòng (4-8 Người) [+]";
            }
        }

        private void ToggleJoinDrawer()
        {
            if (_isBusy) return;
            SetJoinDrawerOpen(!_joinDrawerOpen);
        }

        private void SetJoinDrawerOpen(bool open)
        {
            _joinDrawerOpen = open;
            if (open && _hostDrawerOpen) SetHostDrawerOpen(false);
            if (_joinDrawerObj != null)
            {
                _joinDrawerObj.SetActive(open);
                if (open) _joinDrawerObj.transform.SetAsLastSibling();
            }
            if (_joinToggleLabel != null)
            {
                _joinToggleLabel.text = open ? "Tìm Phòng Bằng Mã [-]" : "Tìm Phòng Bằng Mã [+]";
            }
        }

        private void CollapseAllDrawers()
        {
            SetSoloDrawerOpen(false);
            SetHostDrawerOpen(false);
            SetJoinDrawerOpen(false);
        }

        private void OpenProfileModal()
        {
            if (_isBusy || _profileModalObj == null) return;
            CollapseAllDrawers();
            if (_profileNameInput != null)
            {
                _profileNameInput.SetTextWithoutNotify(_currentDisplayName);
            }
            ClearProfileHint();
            _profileModalObj.SetActive(true);
            _profileModalObj.transform.SetAsLastSibling();
        }

        private void CloseProfileModal()
        {
            if (_profileModalObj != null) _profileModalObj.SetActive(false);
            CuuChauPointerFeedback.ResetCursorToDefault();
        }

        private void HandleSaveProfileClicked()
        {
            string raw = _profileNameInput != null ? _profileNameInput.text : string.Empty;
            string trimmed = string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
            if (trimmed.Length < 2 || trimmed.Length > 20)
            {
                if (_profileHintText != null)
                {
                    _profileHintText.text = "Tên Hiệp Khách cần dài từ 2 đến 20 ký tự.";
                    _profileHintText.color = ErrorCrimsonColor;
                }
                return;
            }

            SetDisplayNameInternal(trimmed, saveToPrefs: true);
            CloseProfileModal();
        }

        private void ClearProfileHint()
        {
            if (_profileHintText != null)
            {
                _profileHintText.text = "Tên tự lưu trên máy cho các ván sau.";
                _profileHintText.color = MutedGoldColor;
            }
        }

        private void SelectSoloSeats(int seats)
        {
            _selectedSoloSeats = seats;
            for (int i = 0; i < SoloSeatOptions.Length; i++)
            {
                bool active = SoloSeatOptions[i] == seats;
                if (_soloSeatButtonBgs[i] != null) _soloSeatButtonBgs[i].color = active ? ActiveChipBronzeFill : SubSurfaceObsidian;
                if (_soloSeatButtonBorders[i] != null) _soloSeatButtonBorders[i].color = active ? GoldIvoryColor : MutedBronzeBorder;
                if (_soloSeatButtonLabels[i] != null) _soloSeatButtonLabels[i].color = active ? WarmWhiteColor : MutedGoldColor;
                if (_soloSeatButtons[i] != null)
                {
                    var fb = _soloSeatButtons[i].GetComponent<CuuChauPointerFeedback>();
                    if (fb != null)
                    {
                        fb.SetManageGraphicTint(false);
                        fb.RefreshBaseGraphicColor();
                    }
                }
            }

            if (_soloSummaryText != null)
            {
                _soloSummaryText.text = $"Bàn {seats} người: {GetIdentityDistributionSummary(seats)}";
            }

            if (_playSoloLabel != null)
            {
                _playSoloLabel.text = $"VÀO TRẬN ĐẤU MÁY ({seats} NGƯỜI)";
            }
        }

        private void HandlePlaySoloClicked()
        {
            if (_isBusy) return;
            CollapseAllDrawers();
            OnPlaySoloRequested?.Invoke(_selectedSoloSeats, _currentDisplayName);
        }

        private void HandlePlayTutorialClicked()
        {
            if (_isBusy) return;
            CollapseAllDrawers();
            OnPlayTutorialRequested?.Invoke(_currentDisplayName);
        }

        private void HandleHostRoomClicked(bool preferVpn)
        {
            if (_isBusy) return;
            CollapseAllDrawers();
            if (OnHostRoomRequested != null)
            {
                OnHostRoomRequested.Invoke(_currentDisplayName, preferVpn);
            }
            else
            {
                OnHostLanRequested?.Invoke(_currentDisplayName);
            }
        }

        private void HandleJoinRoomClicked()
        {
            if (_isBusy) return;
            string rawInvite = _inviteInput != null ? _inviteInput.text : string.Empty;
            if (!ParseInviteInput(rawInvite, DefaultLocalBaseUrl, out string resolvedUrl, out string roomCode))
            {
                if (_joinErrorText != null)
                {
                    _joinErrorText.text = "Mã phòng chưa đúng. Nhập 6 ký tự (VD: K9M2P4) hoặc dán lời mời từ Chủ phòng.";
                    _joinErrorText.color = ErrorCrimsonColor;
                }
                return;
            }

            ClearJoinError();
            CollapseAllDrawers();
            OnJoinRoomRequested?.Invoke(resolvedUrl, roomCode, _currentDisplayName);
        }

        private void LoadDisplayNameFromPrefs()
        {
            SetDisplayNameInternal(CuuChauUserPreferences.GetDisplayName(), saveToPrefs: false);
        }

        private void SetDisplayNameInternal(string name, bool saveToPrefs)
        {
            string normalized = CuuChauUserPreferences.NormalizeDisplayName(name);
            _currentDisplayName = normalized;
            if (saveToPrefs)
            {
                CuuChauUserPreferences.SetDisplayName(normalized);
                OnDisplayNameUpdated?.Invoke(normalized);
            }
            if (_profileBtnLabel != null)
            {
                _profileBtnLabel.text = $"Hồ Sơ: {normalized}";
            }
        }

        private void ClearJoinError()
        {
            if (_joinErrorText != null)
            {
                _joinErrorText.text = string.Empty;
            }
        }

        private void RefreshCatalogSprites()
        {
            if (_catalog == null) return;
            ApplyBackdropSprite();
            ApplyPrimaryButtonSprite(_playSoloBtn);
            ApplyOptionalSecondarySprite(_playTutorialBtnBg, "buttonSecondaryEbony9Slice");
            ApplyOptionalSecondarySprite(_hostSameLanBtnBg, "buttonSecondaryEbony9Slice");
            ApplyOptionalSecondarySprite(_hostDiffNetBtnBg, "buttonSecondaryEbony9Slice");
        }

        private void ApplyPrimaryButtonSprite(Button btn)
        {
            if (btn == null || _catalog == null) return;
            var img = btn.GetComponent<Image>();
            if (img == null) return;
            img.sprite = _catalog.actionButtonPrimary9Slice;
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = img.sprite != null ? Color.white : CinnabarFallback;
        }

        private void ApplyOptionalSecondarySprite(Image innerImg, string catalogFieldName)
        {
            if (innerImg == null || _catalog == null) return;
            Sprite s = TryGetCatalogSprite(_catalog, catalogFieldName);
            if (s != null)
            {
                innerImg.sprite = s;
                innerImg.type = Image.Type.Sliced;
                innerImg.color = Color.white;
            }
        }

        private static Sprite TryGetCatalogSprite(VisualCatalogSO catalog, string fieldName)
        {
            if (catalog == null || string.IsNullOrEmpty(fieldName)) return null;
            FieldInfo fi = typeof(VisualCatalogSO).GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
            return fi != null ? fi.GetValue(catalog) as Sprite : null;
        }

        private static void SetSelectableInteractable(Selectable sel, bool interactable)
        {
            if (sel == null) return;
            sel.interactable = interactable;
            var fb = sel.GetComponent<CuuChauPointerFeedback>();
            if (fb != null) fb.RefreshDisabledVisualState(force: true);
        }

        private void AttachNineSliceFrameOverlay(RectTransform innerRt, float alpha)
        {
            if (_catalog == null || _catalog.seatFrame9Slice == null) return;
            var frameGo = new GameObject("Seat9SliceOverlay", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(innerRt, false);
            StretchFull(frameGo.GetComponent<RectTransform>(), 0f, 0f);
            var frameImg = frameGo.GetComponent<Image>();
            frameImg.sprite = _catalog.seatFrame9Slice;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(1f, 1f, 1f, alpha);
            frameImg.raycastTarget = false;
        }

        private Button CreatePrimaryCinnabarButton(
            string name,
            Transform parent,
            string label,
            Action onClick,
            out TextMeshProUGUI labelOut)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.sprite = _catalog != null ? _catalog.actionButtonPrimary9Slice : null;
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = img.sprite != null ? Color.white : CinnabarFallback;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            labelOut = CreateLabel("Label", go.transform, label, 21f, FontStyles.Bold, WarmWhiteColor, TextAlignmentOptions.Center, _serifFont);
            StretchFull(labelOut.rectTransform, 16f, 4f);
            return btn;
        }

        private Button CreateSecondaryButton(
            string name,
            Transform parent,
            string label,
            float fontSize,
            out Image innerImg,
            out TextMeshProUGUI labelOut,
            Action onClick)
        {
            var borderGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            borderGo.transform.SetParent(parent, false);
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.color = MutedBronzeBorder;

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(borderGo.transform, false);
            StretchFull(innerGo.GetComponent<RectTransform>(), 1f, 1f);
            innerImg = innerGo.GetComponent<Image>();
            Sprite secSprite = TryGetCatalogSprite(_catalog, "buttonSecondaryEbony9Slice");
            if (secSprite != null)
            {
                borderImg.color = Color.clear;
                StretchFull(innerGo.GetComponent<RectTransform>(), 0f, 0f);
                innerImg.sprite = secSprite;
                innerImg.type = Image.Type.Sliced;
                innerImg.pixelsPerUnitMultiplier = 1.65f;
                innerImg.color = Color.white;
            }
            else
            {
                innerImg.color = EbonyButtonFill;
            }
            innerImg.raycastTarget = false;

            var btn = borderGo.GetComponent<Button>();
            btn.targetGraphic = secSprite != null ? innerImg : borderImg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            labelOut = CreateLabel("Label", innerGo.transform, label, Mathf.Max(15f, fontSize), FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.Center, _sansFont);
            StretchFull(labelOut.rectTransform, 10f, 2f);
            return btn;
        }

        private Button CreateSelectableChipButton(
            string name,
            Transform parent,
            string label,
            float fontSize,
            out Image innerBg,
            out Image borderImg,
            out TextMeshProUGUI labelTmp,
            Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            borderImg = go.GetComponent<Image>();
            borderImg.color = MutedBronzeBorder;

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(go.transform, false);
            StretchFull(innerGo.GetComponent<RectTransform>(), 1f, 1f);
            innerBg = innerGo.GetComponent<Image>();
            Sprite chipSprite = TryGetCatalogSprite(_catalog, "chipPlaque9Slice");
            if (chipSprite != null)
            {
                innerBg.sprite = chipSprite;
                innerBg.type = Image.Type.Sliced;
            }
            innerBg.color = SubSurfaceObsidian;
            innerBg.raycastTarget = false;

            var btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = borderImg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            labelTmp = CreateLabel("Label", innerGo.transform, label, Mathf.Max(15.5f, fontSize), FontStyles.Bold, MutedGoldColor, TextAlignmentOptions.Center, _sansFont);
            StretchFull(labelTmp.rectTransform, 6f, 2f);
            return btn;
        }

        private TMP_InputField CreateInputField(
            string name,
            Transform parent,
            string placeholderText,
            TMP_FontAsset font,
            float fontSize,
            int characterLimit)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            var borderImg = go.GetComponent<Image>();
            borderImg.color = MutedBronzeBorder;

            var innerGo = new GameObject("InputBg", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(go.transform, false);
            StretchFull(innerGo.GetComponent<RectTransform>(), 1f, 1f);
            var bgImg = innerGo.GetComponent<Image>();
            bgImg.color = new Color(0.035f, 0.030f, 0.025f, 0.98f);
            bgImg.raycastTarget = false;

            var textAreaGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textAreaGo.transform.SetParent(innerGo.transform, false);
            var textAreaRt = textAreaGo.GetComponent<RectTransform>();
            StretchFull(textAreaRt, 12f, 4f);

            var placeholderTmp = CreateLabel("Placeholder", textAreaRt, placeholderText, Mathf.Max(15f, fontSize), FontStyles.Italic, new Color(0.68f, 0.61f, 0.48f, 0.72f), TextAlignmentOptions.MidlineLeft, font);
            StretchFull(placeholderTmp.rectTransform, 0f, 0f);

            var textTmp = CreateLabel("Text", textAreaRt, string.Empty, Mathf.Max(15.5f, fontSize), FontStyles.Bold, GoldIvoryColor, TextAlignmentOptions.MidlineLeft, font);
            StretchFull(textTmp.rectTransform, 0f, 0f);

            var input = go.GetComponent<TMP_InputField>();
            input.targetGraphic = borderImg;
            input.textViewport = textAreaRt;
            input.textComponent = textTmp;
            input.placeholder = placeholderTmp;
            if (font != null) input.fontAsset = font;
            input.pointSize = Mathf.Max(15.5f, fontSize);
            input.characterLimit = characterLimit;
            input.caretColor = GoldIvoryColor;
            input.customCaretColor = true;
            input.caretWidth = 2;
            input.selectionColor = new Color(0.722f, 0.561f, 0.278f, 0.35f);
            input.lineType = TMP_InputField.LineType.SingleLine;
            return input;
        }

        private static GameObject CreateBorderedPanel(
            string name,
            Transform parent,
            Color innerColor,
            Color borderColor,
            float borderThickness)
        {
            var outerGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            outerGo.transform.SetParent(parent, false);
            outerGo.GetComponent<Image>().color = borderColor;

            var innerGo = new GameObject("InnerPanel", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(outerGo.transform, false);
            StretchFull(innerGo.GetComponent<RectTransform>(), borderThickness, borderThickness);
            innerGo.GetComponent<Image>().color = innerColor;
            return outerGo;
        }

        private static TextMeshProUGUI CreateLabel(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = Mathf.Max(15f, fontSize);
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.text = text ?? string.Empty;
            tmp.raycastTarget = false;
            return tmp;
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
