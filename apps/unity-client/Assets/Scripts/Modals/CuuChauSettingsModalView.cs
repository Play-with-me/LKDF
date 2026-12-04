using System;
using CuuChau.Audio;
using CuuChau.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuChau.Modals
{
    /// <summary>
    /// Hộp thoại Cài Đặt dùng chung cho cả Sảnh Chính và Bàn Đấu:
    /// - 3 thanh kéo âm lượng 0-100%: Âm lượng tổng, Nhạc nền (BGM), Hiệu ứng & Hoạt ảnh (SFX).
    /// - Chuyển nhanh Toàn màn hình không viền <-> Cửa sổ, Giảm chuyển động, Tự bỏ Hóa Giải (trong trận).
    /// - Gộp nút Cẩm Nang & Luật Chơi và nút Thoát Game an toàn (tắt Sidecar trước khi thoát).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CuuChauSettingsModalView : MonoBehaviour
    {
        private static readonly Color BackdropColor = new(0.02f, 0.015f, 0.013f, 0.80f);
        private static readonly Color PanelObsidian = new(0.055f, 0.044f, 0.036f, 0.97f);
        private static readonly Color RowObsidian = new(0.088f, 0.070f, 0.056f, 0.94f);
        private static readonly Color BronzeBorder = new(0.722f, 0.561f, 0.278f, 0.85f);
        private static readonly Color MutedBronzeBorder = new(0.557f, 0.424f, 0.216f, 0.55f);
        private static readonly Color SliderFillGold = new(0.851f, 0.608f, 0.149f, 1f);
        private static readonly Color CinnabarDanger = new(0.620f, 0.169f, 0.145f, 0.98f);

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _initialized;
        private bool _inMatchContext;
        private bool _isSyncing;

        private RectTransform _rootRect;
        private RectTransform _panelRect;
        private Slider _masterSlider;
        private TextMeshProUGUI _masterValueText;
        private Slider _bgmSlider;
        private TextMeshProUGUI _bgmValueText;
        private Slider _sfxSlider;
        private TextMeshProUGUI _sfxValueText;

        private Toggle _fullscreenToggle;
        private Toggle _reducedMotionToggle;
        private Toggle _autoSkipNullToggle;
        private GameObject _autoSkipRowObj;
        private GameObject _leaveMatchBtnObj;

        private CuuChauAudioController _audioController;

        public event Action<float> OnMasterVolumeChanged;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;
        public event Action<bool> OnFullscreenChanged;
        public event Action<bool> OnReducedMotionChanged;
        public event Action<bool> OnAutoSkipNullificationChanged;
        public event Action OnOpenHandbookRequested;
        public event Action OnLeaveMatchRequested;
        public event Action OnQuitGameRequested;
        public event Action OnCloseRequested;

        public bool IsOpen => gameObject.activeSelf;

        public void InitializeView(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont,
            CuuChauAudioController audioController = null)
        {
            _catalog = catalog;
            _serifFont = serifFont;
            _sansFont = sansFont;
            _monoFont = monoFont;
            if (audioController != null) _audioController = audioController;

            if (_initialized) return;
            BuildHierarchy();
            _initialized = true;
            SetVisible(false, false);
        }

        public void SetAudioController(CuuChauAudioController audioController)
        {
            _audioController = audioController;
        }

        public void SetVisible(bool visible, bool inMatchContext = false)
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont, _audioController);
            _inMatchContext = inMatchContext;

            if (visible)
            {
                if (_autoSkipRowObj != null)
                {
                    _autoSkipRowObj.SetActive(_inMatchContext);
                }
                if (_leaveMatchBtnObj != null)
                {
                    _leaveMatchBtnObj.SetActive(_inMatchContext);
                }
                if (_panelRect != null)
                {
                    _panelRect.sizeDelta = new Vector2(_inMatchContext ? 780f : 720f, _inMatchContext ? 604f : 550f);
                }
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                SyncFromPreferences();
                CuuChauPointerFeedback.AttachAllUnder(transform);
            }
            else
            {
                CuuChauPointerFeedback.ResetCursorToDefault();
                gameObject.SetActive(false);
            }
        }

        public void SyncFromPreferences()
        {
            _isSyncing = true;
            try
            {
                float master = _audioController != null
                    ? _audioController.MasterVolume
                    : CuuChauUserPreferences.GetMasterVolume();
                float bgm = _audioController != null
                    ? _audioController.BgmVolume
                    : CuuChauUserPreferences.GetBgmVolume();
                float sfx = _audioController != null
                    ? _audioController.SfxVolume
                    : CuuChauUserPreferences.GetSfxVolume();

                if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(Mathf.Round(master * 100f));
                if (_masterValueText != null) _masterValueText.text = $"{Mathf.RoundToInt(master * 100f)}%";

                if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(Mathf.Round(bgm * 100f));
                if (_bgmValueText != null) _bgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";

                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(Mathf.Round(sfx * 100f));
                if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";

                if (_fullscreenToggle != null) { _fullscreenToggle.SetIsOnWithoutNotify(CuuChauUserPreferences.GetFullscreen()); SyncToggleVisual(_fullscreenToggle); }
                if (_reducedMotionToggle != null) { _reducedMotionToggle.SetIsOnWithoutNotify(CuuChauUserPreferences.GetReducedMotion()); SyncToggleVisual(_reducedMotionToggle); }
                if (_autoSkipNullToggle != null) { _autoSkipNullToggle.SetIsOnWithoutNotify(CuuChauUserPreferences.GetAutoSkipNullification()); SyncToggleVisual(_autoSkipNullToggle); }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private sealed class BackdropClickCatcher : MonoBehaviour, IPointerClickHandler
        {
            public Action OnClicked;
            public void OnPointerClick(PointerEventData eventData) => OnClicked?.Invoke();
        }

        private void BuildHierarchy()
        {
            _rootRect = transform as RectTransform;
            if (_rootRect == null) _rootRect = gameObject.AddComponent<RectTransform>();
            StretchFull(_rootRect, 0f, 0f);

            var bgImg = gameObject.GetComponent<Image>();
            if (bgImg == null) bgImg = gameObject.AddComponent<Image>();
            bgImg.color = BackdropColor;
            bgImg.raycastTarget = true;

            var oldBgBtn = gameObject.GetComponent<Button>();
            if (oldBgBtn != null) DestroyImmediate(oldBgBtn);
            var catcher = gameObject.GetComponent<BackdropClickCatcher>();
            if (catcher == null) catcher = gameObject.AddComponent<BackdropClickCatcher>();
            catcher.OnClicked = HandleCloseClicked;

            // Center Bronze-Bordered Obsidian Card
            var panelOuter = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            panelOuter.transform.SetParent(_rootRect, false);
            _panelRect = panelOuter.GetComponent<RectTransform>();
            _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            _panelRect.pivot = new Vector2(0.5f, 0.5f);
            _panelRect.sizeDelta = new Vector2(720f, 550f);
            panelOuter.GetComponent<Image>().color = BronzeBorder;

            var innerGo = new GameObject("InnerPanel", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(_panelRect, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            StretchFull(innerRt, 2f, 2f);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.color = PanelObsidian;
            innerImg.raycastTarget = true; // Absorbs clicks inside card so backdrop click doesn't close

            // Title Row
            var headerGo = new GameObject("Header", typeof(RectTransform));
            headerGo.transform.SetParent(innerRt, false);
            var headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -14f);
            headerRt.sizeDelta = new Vector2(-44f, 44f);

            var titleTmp = CreateLabel(
                "Title",
                headerRt,
                "CÀI ĐẶT HỆ THỐNG & ÂM THANH",
                23f,
                FontStyles.Bold,
                CuuChauPalette.GoldIvoryText,
                TextAlignmentOptions.MidlineLeft,
                _serifFont);
            StretchFull(titleTmp.rectTransform, 0f, 0f);
            titleTmp.rectTransform.anchorMax = new Vector2(0.78f, 1f);

            var closeTopBtn = CreateStyledButton(
                "CloseTopBtn",
                headerRt,
                "Đóng",
                16f,
                isPrimary: false,
                isDanger: false,
                HandleCloseClicked);
            var closeTopRt = closeTopBtn.GetComponent<RectTransform>();
            closeTopRt.anchorMin = new Vector2(1f, 0.5f);
            closeTopRt.anchorMax = new Vector2(1f, 0.5f);
            closeTopRt.pivot = new Vector2(1f, 0.5f);
            closeTopRt.anchoredPosition = Vector2.zero;
            closeTopRt.sizeDelta = new Vector2(104f, 38f);

            // Body Stack via VerticalLayoutGroup (Zero overlap & overflow-safe!)
            var stackGo = new GameObject("BodyStack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            stackGo.transform.SetParent(innerRt, false);
            var stackRt = stackGo.GetComponent<RectTransform>();
            stackRt.anchorMin = Vector2.zero;
            stackRt.anchorMax = Vector2.one;
            stackRt.offsetMin = new Vector2(24f, 84f);
            stackRt.offsetMax = new Vector2(-24f, -72f);

            var vlg = stackGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Section 1: Audio Volumes (3 Sliders)
            CreateSectionCaption(stackRt, "ÂM LƯỢNG TRÒ CHƠI");
            _masterSlider = CreateVolumeSliderRow(stackRt, "MasterSliderRow", "Âm lượng tổng", out _masterValueText, HandleMasterChanged);
            _bgmSlider = CreateVolumeSliderRow(stackRt, "BgmSliderRow", "Âm lượng nhạc nền", out _bgmValueText, HandleBgmChanged);
            _sfxSlider = CreateVolumeSliderRow(stackRt, "SfxSliderRow", "Hiệu ứng & Hoạt ảnh", out _sfxValueText, HandleSfxChanged);

            // Section 2: Display & UX Options
            CreateSectionCaption(stackRt, "HIỂN THỊ & TIỆN ÍCH");
            _fullscreenToggle = CreateToggleRow(stackRt, "FullscreenToggleRow", "Toàn màn hình không viền (Alt+Enter)", HandleFullscreenChanged);
            _reducedMotionToggle = CreateToggleRow(stackRt, "ReducedMotionToggleRow", "Giảm chuyển động (Tắt động cảnh Sảnh & rung bàn)", HandleReducedMotionChanged);
            _autoSkipNullToggle = CreateToggleRow(stackRt, "AutoSkipNullRow", "Tự bỏ Chặn Mưu Kế trong lượt", HandleAutoSkipChanged);
            _autoSkipRowObj = _autoSkipNullToggle.gameObject;

            // Bottom Action Bar (Pinned cleanly inside panel)
            var footerGo = new GameObject("FooterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            footerGo.transform.SetParent(innerRt, false);
            var footerRt = footerGo.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.anchoredPosition = new Vector2(0f, 20f);
            footerRt.sizeDelta = new Vector2(-48f, 48f);

            var footerHlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = 12f;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = true;
            footerHlg.childForceExpandHeight = true;

            Button leaveBtn = CreateStyledButton("LeaveMatchBtn", footerRt, "Rời Trận", 15.5f, isPrimary: false, isDanger: true, HandleLeaveMatchClicked);
            var leaveLe = leaveBtn.gameObject.AddComponent<LayoutElement>();
            leaveLe.preferredWidth = 148f;
            leaveLe.flexibleWidth = 0.9f;
            _leaveMatchBtnObj = leaveBtn.gameObject;
            _leaveMatchBtnObj.SetActive(false);

            Button hbBtn = CreateStyledButton("HandbookBtn", footerRt, "Cẩm Nang & Luật Chơi", 15.5f, isPrimary: false, isDanger: false, HandleOpenHandbookClicked);
            var hbLe = hbBtn.gameObject.AddComponent<LayoutElement>();
            hbLe.preferredWidth = 236f;
            hbLe.flexibleWidth = 1.35f;

            Button quitBtn = CreateStyledButton("QuitGameBtn", footerRt, "Thoát Game", 15.5f, isPrimary: false, isDanger: true, HandleQuitGameClicked);
            var quitLe = quitBtn.gameObject.AddComponent<LayoutElement>();
            quitLe.preferredWidth = 160f;
            quitLe.flexibleWidth = 0.95f;

            Button doneBtn = CreateStyledButton("DoneBtn", footerRt, "Xong", 15.5f, isPrimary: true, isDanger: false, HandleCloseClicked);
            var doneLe = doneBtn.gameObject.AddComponent<LayoutElement>();
            doneLe.preferredWidth = 148f;
            doneLe.flexibleWidth = 0.9f;
        }

        private void HandleLeaveMatchClicked()
        {
            SetVisible(false, _inMatchContext);
            OnLeaveMatchRequested?.Invoke();
        }

        private void HandleMasterChanged(float rawVal)
        {
            if (_isSyncing) return;
            float norm = Mathf.Clamp01(rawVal / 100f);
            if (_masterValueText != null) _masterValueText.text = $"{Mathf.RoundToInt(rawVal)}%";
            CuuChauUserPreferences.SetMasterVolume(norm);
            _audioController?.SetMasterVolume(norm);
            OnMasterVolumeChanged?.Invoke(norm);
        }

        private void HandleBgmChanged(float rawVal)
        {
            if (_isSyncing) return;
            float norm = Mathf.Clamp01(rawVal / 100f);
            if (_bgmValueText != null) _bgmValueText.text = $"{Mathf.RoundToInt(rawVal)}%";
            CuuChauUserPreferences.SetBgmVolume(norm);
            _audioController?.SetBgmVolume(norm);
            OnBgmVolumeChanged?.Invoke(norm);
        }

        private void HandleSfxChanged(float rawVal)
        {
            if (_isSyncing) return;
            float norm = Mathf.Clamp01(rawVal / 100f);
            if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(rawVal)}%";
            CuuChauUserPreferences.SetSfxVolume(norm);
            _audioController?.SetSfxVolume(norm);
            OnSfxVolumeChanged?.Invoke(norm);
        }

        private void HandleFullscreenChanged(bool enabled)
        {
            if (_isSyncing) return;
            CuuChauUserPreferences.SetFullscreen(enabled);
            SyncToggleVisual(_fullscreenToggle);
            OnFullscreenChanged?.Invoke(enabled);
        }

        private void HandleReducedMotionChanged(bool enabled)
        {
            if (_isSyncing) return;
            CuuChauUserPreferences.SetReducedMotion(enabled);
            CuuChauPointerFeedback.SetGlobalReducedMotion(enabled);
            SyncToggleVisual(_reducedMotionToggle);
            OnReducedMotionChanged?.Invoke(enabled);
        }

        private void HandleAutoSkipChanged(bool enabled)
        {
            if (_isSyncing) return;
            CuuChauUserPreferences.SetAutoSkipNullification(enabled);
            SyncToggleVisual(_autoSkipNullToggle);
            OnAutoSkipNullificationChanged?.Invoke(enabled);
        }

        private static void SyncToggleVisual(Toggle toggle)
        {
            if (toggle == null || toggle.graphic == null) return;
            toggle.graphic.enabled = toggle.isOn;
            toggle.graphic.canvasRenderer.SetAlpha(toggle.isOn ? 1f : 0f);
        }

        private void HandleOpenHandbookClicked()
        {
            SetVisible(false, _inMatchContext);
            OnOpenHandbookRequested?.Invoke();
        }

        private void HandleQuitGameClicked()
        {
            SetVisible(false, _inMatchContext);
            OnQuitGameRequested?.Invoke();
        }

        private void HandleCloseClicked()
        {
            SetVisible(false, _inMatchContext);
            OnCloseRequested?.Invoke();
        }

        private void CreateSectionCaption(Transform parent, string text)
        {
            var go = new GameObject("Caption_" + text, typeof(RectTransform), typeof(LayoutElement), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = 24f;
            le.minHeight = 24f;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) tmp.font = _serifFont;
            tmp.fontSize = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = CuuChauPalette.BronzeGoldText;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.text = text;
            tmp.raycastTarget = false;
        }

        private Slider CreateVolumeSliderRow(
            Transform parent,
            string name,
            string labelText,
            out TextMeshProUGUI valueText,
            Action<float> onChanged)
        {
            var rowGo = new GameObject(name, typeof(RectTransform), typeof(LayoutElement), typeof(Image));
            rowGo.transform.SetParent(parent, false);
            var le = rowGo.GetComponent<LayoutElement>();
            le.preferredHeight = 44f;
            le.minHeight = 44f;
            rowGo.GetComponent<Image>().color = RowObsidian;

            var rowRt = rowGo.GetComponent<RectTransform>();

            var lbl = CreateLabel("Label", rowRt, labelText, 16f, FontStyles.Bold, CuuChauPalette.GoldIvoryText, TextAlignmentOptions.MidlineLeft, _sansFont);
            var lblRt = lbl.rectTransform;
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(0.38f, 1f);
            lblRt.offsetMin = new Vector2(14f, 0f);
            lblRt.offsetMax = new Vector2(-6f, 0f);

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(rowRt, false);
            var sRt = sliderGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.39f, 0.25f);
            sRt.anchorMax = new Vector2(0.86f, 0.75f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(sRt, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.30f);
            bgRt.anchorMax = new Vector2(1f, 0.70f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bgGo.GetComponent<Image>().color = new Color(0.18f, 0.14f, 0.10f, 1f);

            var fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGo.transform.SetParent(sRt, false);
            var faRt = fillAreaGo.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.30f);
            faRt.anchorMax = new Vector2(1f, 0.70f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(faRt, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fillGo.GetComponent<Image>().color = SliderFillGold;

            var handleAreaGo = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaGo.transform.SetParent(sRt, false);
            var haRt = handleAreaGo.GetComponent<RectTransform>();
            haRt.anchorMin = new Vector2(0f, 0.14f);
            haRt.anchorMax = new Vector2(1f, 0.86f);
            haRt.offsetMin = new Vector2(9f, 0f);
            haRt.offsetMax = new Vector2(-9f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(haRt, false);
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(14f, 0f);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.color = CuuChauPalette.GoldIvoryText;

            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.SetValueWithoutNotify(100f);
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            valueText = CreateLabel("PctText", rowRt, "100%", 16f, FontStyles.Bold, CuuChauPalette.GoldIvoryText, TextAlignmentOptions.MidlineRight, _monoFont != null ? _monoFont : _sansFont);
            var valRt = valueText.rectTransform;
            valRt.anchorMin = new Vector2(0.87f, 0f);
            valRt.anchorMax = new Vector2(1f, 1f);
            valRt.offsetMin = new Vector2(4f, 0f);
            valRt.offsetMax = new Vector2(-14f, 0f);

            return slider;
        }

        private Toggle CreateToggleRow(Transform parent, string name, string labelText, Action<bool> onChanged)
        {
            var rowGo = new GameObject(name, typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(Toggle));
            rowGo.transform.SetParent(parent, false);
            var le = rowGo.GetComponent<LayoutElement>();
            le.preferredHeight = 42f;
            le.minHeight = 42f;
            var rowImg = rowGo.GetComponent<Image>();
            rowImg.color = RowObsidian;

            var rowRt = rowGo.GetComponent<RectTransform>();

            var boxGo = new GameObject("Box", typeof(RectTransform), typeof(Image));
            boxGo.transform.SetParent(rowRt, false);
            var boxRt = boxGo.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0f, 0.5f);
            boxRt.anchorMax = new Vector2(0f, 0.5f);
            boxRt.pivot = new Vector2(0f, 0.5f);
            boxRt.anchoredPosition = new Vector2(14f, 0f);
            boxRt.sizeDelta = new Vector2(24f, 24f);
            var boxImg = boxGo.GetComponent<Image>();
            boxImg.color = MutedBronzeBorder;

            var innerBox = new GameObject("BoxInner", typeof(RectTransform), typeof(Image));
            innerBox.transform.SetParent(boxRt, false);
            StretchFull(innerBox.GetComponent<RectTransform>(), 1.5f, 1.5f);
            innerBox.GetComponent<Image>().color = PanelObsidian;

            var checkGo = new GameObject("Check", typeof(RectTransform), typeof(Image));
            checkGo.transform.SetParent(boxRt, false);
            StretchFull(checkGo.GetComponent<RectTransform>(), 5f, 5f);
            var checkImg = checkGo.GetComponent<Image>();
            checkImg.color = SliderFillGold;

            var lbl = CreateLabel("Label", rowRt, labelText, 16f, FontStyles.Normal, CuuChauPalette.GoldIvoryText, TextAlignmentOptions.MidlineLeft, _sansFont);
            var lblRt = lbl.rectTransform;
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(48f, 0f);
            lblRt.offsetMax = new Vector2(-14f, 0f);

            var toggle = rowGo.GetComponent<Toggle>();
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.targetGraphic = rowImg;
            toggle.graphic = checkImg;
            toggle.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return toggle;
        }

        private Button CreateStyledButton(
            string name,
            Transform parent,
            string text,
            float fontSize,
            bool isPrimary,
            bool isDanger,
            Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            if (isPrimary && _catalog != null && _catalog.actionButtonPrimary9Slice != null)
            {
                img.sprite = _catalog.actionButtonPrimary9Slice;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.65f;
                img.color = Color.white;
            }
            else if (isDanger && _catalog != null && _catalog.buttonDanger9Slice != null)
            {
                img.sprite = _catalog.buttonDanger9Slice;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.65f;
                img.color = Color.white;
            }
            else if (!isPrimary && !isDanger && _catalog != null && _catalog.buttonSecondaryEbony9Slice != null)
            {
                img.sprite = _catalog.buttonSecondaryEbony9Slice;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.65f;
                img.color = Color.white;
            }
            else
            {
                img.color = isDanger ? CinnabarDanger : (isPrimary ? CinnabarDanger : RowObsidian);
            }

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var lbl = CreateLabel("Label", go.transform, text, fontSize, FontStyles.Bold, CuuChauPalette.GoldIvoryText, TextAlignmentOptions.Center, _sansFont);
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 13.5f;
            lbl.fontSizeMax = Mathf.Max(15f, fontSize);
            StretchFull(lbl.rectTransform, 10f, 2f);
            return btn;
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
