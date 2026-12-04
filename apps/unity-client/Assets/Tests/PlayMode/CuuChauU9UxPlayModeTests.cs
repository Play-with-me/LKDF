using System;
using System.Collections;
using CuuChau.Arena;
using CuuChau.Audio;
using CuuChau.Data;
using CuuChau.Lobby;
using CuuChau.Modals;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CuuChau.Tests.PlayMode
{
    public sealed class CuuChauU9UxPlayModeTests
    {
        private GameObject _rootGo;
        private float _savedMaster;
        private float _savedBgm;
        private float _savedSfx;
        private int _savedFullscreen;
        private int _savedReduced;
        private int _savedAutoSkip;
        private string _savedName;

        [SetUp]
        public void SetUp()
        {
            _savedMaster = PlayerPrefs.GetFloat(CuuChauUserPreferences.MasterVolKey, 1.0f);
            _savedBgm = PlayerPrefs.GetFloat(CuuChauUserPreferences.BgmVolKey, 0.72f);
            _savedSfx = PlayerPrefs.GetFloat(CuuChauUserPreferences.SfxVolKey, 0.85f);
            _savedFullscreen = PlayerPrefs.GetInt(CuuChauUserPreferences.FullscreenKey, 1);
            _savedReduced = PlayerPrefs.GetInt(CuuChauUserPreferences.ReducedMotionKey, 0);
            _savedAutoSkip = PlayerPrefs.GetInt(CuuChauUserPreferences.AutoSkipNullKey, 0);
            _savedName = PlayerPrefs.GetString(CuuChauUserPreferences.DisplayNameKey, CuuChauUserPreferences.DefaultDisplayName);

            _rootGo = new GameObject("U9TestCanvasRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _rootGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            CuuChauPointerFeedback.ResetCursorToDefault();
            CuuChauPointerFeedback.SetGlobalReducedMotion(false);
            Shader.SetGlobalFloat("_GlobalReducedMotion", 0f);

            PlayerPrefs.SetFloat(CuuChauUserPreferences.MasterVolKey, _savedMaster);
            PlayerPrefs.SetFloat(CuuChauUserPreferences.BgmVolKey, _savedBgm);
            PlayerPrefs.SetFloat(CuuChauUserPreferences.SfxVolKey, _savedSfx);
            PlayerPrefs.SetInt(CuuChauUserPreferences.FullscreenKey, _savedFullscreen);
            PlayerPrefs.SetInt(CuuChauUserPreferences.ReducedMotionKey, _savedReduced);
            PlayerPrefs.SetInt(CuuChauUserPreferences.AutoSkipNullKey, _savedAutoSkip);
            PlayerPrefs.SetString(CuuChauUserPreferences.DisplayNameKey, _savedName);
            PlayerPrefs.Save();

            if (_rootGo != null)
            {
                UnityEngine.Object.DestroyImmediate(_rootGo);
            }
        }

        [Test]
        public void U9_UserPreferences_Roundtrips_ThreeVolumes_And_ReducedMotionShaderGlobal()
        {
            CuuChauUserPreferences.SetMasterVolume(0.55f);
            CuuChauUserPreferences.SetBgmVolume(0.40f);
            CuuChauUserPreferences.SetSfxVolume(0.90f);
            CuuChauUserPreferences.SetFullscreen(false);
            CuuChauUserPreferences.SetReducedMotion(true);
            CuuChauUserPreferences.SetAutoSkipNullification(true);
            CuuChauUserPreferences.SetDisplayName("  Trieu   Tu  Long  ");

            Assert.That(CuuChauUserPreferences.GetMasterVolume(), Is.EqualTo(0.55f).Within(0.001f));
            Assert.That(CuuChauUserPreferences.GetBgmVolume(), Is.EqualTo(0.40f).Within(0.001f));
            Assert.That(CuuChauUserPreferences.GetSfxVolume(), Is.EqualTo(0.90f).Within(0.001f));
            Assert.IsFalse(CuuChauUserPreferences.GetFullscreen());
            Assert.IsTrue(CuuChauUserPreferences.GetReducedMotion());
            Assert.That(Shader.GetGlobalFloat("_GlobalReducedMotion"), Is.EqualTo(1f).Within(0.001f));
            Assert.IsTrue(CuuChauUserPreferences.GetAutoSkipNullification());
            Assert.AreEqual("Trieu   Tu  Long", CuuChauUserPreferences.GetDisplayName());
        }

        [Test]
        public void U9_AudioController_MasterVolume_Scales_Bgm_And_Sfx()
        {
            var audioGo = new GameObject("AudioControllerTest");
            audioGo.transform.SetParent(_rootGo.transform, false);
            var audio = audioGo.AddComponent<CuuChauAudioController>();

            audio.SetMasterVolume(0.50f);
            audio.SetBgmVolume(0.80f);
            audio.SetSfxVolume(0.60f);

            AudioSource lobbySrc = audioGo.transform.Find("BGM_Lobby")?.GetComponent<AudioSource>();
            Assert.NotNull(lobbySrc);
            Assert.That(lobbySrc.volume, Is.EqualTo(0.40f).Within(0.005f));

            audio.SetMasterVolume(0f);
            Assert.That(lobbySrc.volume, Is.EqualTo(0f).Within(0.001f));

            audio.SetMasterVolume(1f);
            audio.SetBgmVolume(0.5f);
            Assert.That(lobbySrc.volume, Is.EqualTo(0.50f).Within(0.005f));
        }

        [Test]
        public void U9_LobbyHallView_MinimalTopBar_Drawers_And_ProfileOnlyRename()
        {
            var lobbyGo = new GameObject("LobbyHallTest", typeof(RectTransform), typeof(LobbyHallView));
            lobbyGo.transform.SetParent(_rootGo.transform, false);
            var lobby = lobbyGo.GetComponent<LobbyHallView>();
            lobby.InitializeView(null, null, null, null);

            // Top bar keeps ONLY Hồ Sơ & Cài Đặt and hides ready status pill
            GameObject errBanner = FindDescendant(lobbyGo.transform, "ServerErrorBanner");
            Assert.NotNull(errBanner);
            lobby.SetServerStatus(true, "Máy chủ sẵn sàng", canRetry: false);
            Assert.IsFalse(errBanner.activeSelf, "Ready state must NOT show permanent status badge.");

            lobby.SetServerStatus(false, "Mất kết nối máy chủ", canRetry: true);
            Assert.IsTrue(errBanner.activeSelf, "Error state MUST surface crimson banner with retry.");

            // Profile rename only inside ProfileModalOverlay
            Button profileBtn = FindDescendantComponent<Button>(lobbyGo.transform, "ProfileButton");
            GameObject profileModal = FindDescendant(lobbyGo.transform, "ProfileModalOverlay");
            Assert.NotNull(profileBtn);
            Assert.NotNull(profileModal);
            Assert.IsFalse(profileModal.activeSelf);

            profileBtn.onClick.Invoke();
            Assert.IsTrue(profileModal.activeSelf);

            TMP_InputField nameInput = FindDescendantComponent<TMP_InputField>(lobbyGo.transform, "ProfileNameInput");
            Button saveProfileBtn = FindDescendantComponent<Button>(lobbyGo.transform, "SaveProfileBtn");
            Assert.NotNull(nameInput);
            Assert.NotNull(saveProfileBtn);

            string renamedEvent = null;
            lobby.OnDisplayNameUpdated += n => renamedEvent = n;
            nameInput.text = "Lục Tiểu Phụng";
            saveProfileBtn.onClick.Invoke();

            Assert.AreEqual("Lục Tiểu Phụng", lobby.CurrentDisplayName);
            Assert.AreEqual("Lục Tiểu Phụng", renamedEvent);
            Assert.IsFalse(profileModal.activeSelf);

            // Play With Friends: Mở Phòng reveals 2 network modes (Same LAN/Wi-Fi vs Diff Network VPN)
            Button hostCatBtn = FindDescendantComponent<Button>(lobbyGo.transform, "HostCategoryButton");
            GameObject hostDrawer = FindDescendant(lobbyGo.transform, "HostFriendsDrawer");
            Assert.NotNull(hostCatBtn);
            Assert.NotNull(hostDrawer);
            Assert.IsFalse(hostDrawer.activeSelf);

            hostCatBtn.onClick.Invoke();
            Assert.IsTrue(hostDrawer.activeSelf);

            bool? lastPreferVpn = null;
            lobby.OnHostRoomRequested += (_, preferVpn) => lastPreferVpn = preferVpn;
            FindDescendantComponent<Button>(lobbyGo.transform, "HostSameLanButton").onClick.Invoke();
            Assert.AreEqual(false, lastPreferVpn);

            FindDescendantComponent<Button>(lobbyGo.transform, "HostDifferentNetworkButton").onClick.Invoke();
            Assert.AreEqual(true, lastPreferVpn);
        }

        [Test]
        public void U9_SettingsModal_ThreeSliders_And_ConditionalAutoSkipRow()
        {
            var settingsGo = new GameObject("SettingsModalTest", typeof(RectTransform), typeof(CuuChauSettingsModalView));
            settingsGo.transform.SetParent(_rootGo.transform, false);
            var settings = settingsGo.GetComponent<CuuChauSettingsModalView>();
            settings.InitializeView(null, null, null, null, null);

            GameObject autoSkipRow = FindDescendant(settingsGo.transform, "AutoSkipNullRow");
            Assert.NotNull(autoSkipRow);

            CuuChauUserPreferences.SetMasterVolume(1.0f);
            CuuChauUserPreferences.SetBgmVolume(0.72f);
            CuuChauUserPreferences.SetSfxVolume(0.85f);
            CuuChauUserPreferences.SetFullscreen(true);

            settings.SetVisible(true, inMatchContext: false);
            Assert.IsFalse(autoSkipRow.activeSelf, "AutoSkipNullRow should stay hidden in Lobby context.");
            GameObject leaveMatchBtnObj = FindDescendant(settingsGo.transform, "LeaveMatchBtn");
            Assert.NotNull(leaveMatchBtnObj);
            Assert.IsFalse(leaveMatchBtnObj.activeSelf, "LeaveMatchBtn should stay hidden in Lobby context.");
            Assert.AreEqual("72%", FindDescendant(settingsGo.transform, "BgmSliderRow")?.transform.Find("PctText")?.GetComponent<TextMeshProUGUI>()?.text);
            Toggle fullToggle = FindDescendantComponent<Toggle>(settingsGo.transform, "FullscreenToggleRow");
            Assert.IsNotNull(fullToggle);
            Assert.IsTrue(fullToggle.isOn);
            Assert.IsTrue(fullToggle.graphic.enabled);

            settings.SetVisible(true, inMatchContext: true);
            Assert.IsTrue(autoSkipRow.activeSelf, "AutoSkipNullRow should appear in In-Match context.");
            Assert.IsTrue(leaveMatchBtnObj.activeSelf, "LeaveMatchBtn must appear when in-match.");
            bool settingsLeaveInvoked = false;
            settings.OnLeaveMatchRequested += () => settingsLeaveInvoked = true;
            leaveMatchBtnObj.GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(settingsLeaveInvoked);

            Assert.NotNull(FindDescendant(settingsGo.transform, "MasterSliderRow")?.GetComponentInChildren<Slider>(true));
            Assert.NotNull(FindDescendant(settingsGo.transform, "BgmSliderRow")?.GetComponentInChildren<Slider>(true));
            Assert.NotNull(FindDescendant(settingsGo.transform, "SfxSliderRow")?.GetComponentInChildren<Slider>(true));
            Assert.NotNull(FindDescendantComponent<Button>(settingsGo.transform, "HandbookBtn"));
            Assert.NotNull(FindDescendantComponent<Button>(settingsGo.transform, "QuitGameBtn"));
        }

        [UnityTest]
        public IEnumerator U9_ArenaHud_GroupsUtilities_IntoMenuPopup_And_PointerFeedbackTracksDisabled()
        {
            var hudGo = new GameObject("ArenaHudTest", typeof(RectTransform), typeof(ArenaHudController));
            hudGo.transform.SetParent(_rootGo.transform, false);
            var hud = hudGo.GetComponent<ArenaHudController>();
            hud.InitializeHud(null, null, null, null);

            yield return null;

            Assert.IsNull(FindDescendant(hudGo.transform, "HUD_Seal_Handbook"), "Handbook button should move into Settings/Menu.");
            Assert.IsNull(FindDescendant(hudGo.transform, "HUD_Seal_Referee"), "Standalone Referee button should move into Menu [+].");

            Button topLeaveBtn = FindDescendantComponent<Button>(hudGo.transform, "HUD_Quick_LeaveMatch");
            Assert.NotNull(topLeaveBtn, "HUD must expose direct visible Rời Trận button.");
            bool hudLeaveInvoked = false;
            hud.OnReturnToHallRequested += () => hudLeaveInvoked = true;
            topLeaveBtn.onClick.Invoke();
            Assert.IsTrue(hudLeaveInvoked);

            Button menuBtn = FindDescendantComponent<Button>(hudGo.transform, "HUD_Quick_Menu");
            GameObject popup = FindDescendant(hudGo.transform, "HudMenuPopup");
            Assert.NotNull(menuBtn);
            Assert.NotNull(popup);
            Assert.IsFalse(popup.activeSelf);

            menuBtn.onClick.Invoke();
            Assert.IsTrue(popup.activeSelf);

            Assert.NotNull(FindDescendantComponent<Button>(hudGo.transform, "Menu_RefereeBtn"));
            Assert.NotNull(FindDescendantComponent<Button>(hudGo.transform, "Menu_AutoSkipBtn"));
            Assert.NotNull(FindDescendantComponent<Button>(hudGo.transform, "Menu_SettingsBtn"));
            Assert.NotNull(FindDescendantComponent<Button>(hudGo.transform, "Menu_ReturnHallBtn"));

            // Disabled state dims canvas group via CuuChauPointerFeedback
            var primaryFeedback = menuBtn.GetComponent<CuuChauPointerFeedback>();
            Assert.NotNull(primaryFeedback);
            menuBtn.interactable = false;
            primaryFeedback.RefreshDisabledVisualState(force: true);
            var cg = menuBtn.GetComponent<CanvasGroup>();
            Assert.NotNull(cg);
            Assert.Less(cg.alpha, 0.99f);
        }

        [Test]
        public void U9_HeroDraftModal_Exposes_LeaveMatchButton()
        {
            var draftGo = new GameObject("HeroDraftTest", typeof(RectTransform), typeof(HeroDraftModalView));
            draftGo.transform.SetParent(_rootGo.transform, false);
            var draft = draftGo.GetComponent<HeroDraftModalView>();
            draft.InitializeView(null, null, null, null);

            Button leaveBtn = FindDescendantComponent<Button>(draftGo.transform, "DraftLeaveMatchBtn");
            Assert.NotNull(leaveBtn);

            bool invoked = false;
            draft.OnLeaveMatchRequested += () => invoked = true;
            leaveBtn.onClick.Invoke();
            Assert.IsTrue(invoked);
        }

        [UnityTest]
        public IEnumerator U9_WaitingRoom_BotTargetSelection_LightsActiveSeats_And_KeepsHighlightOnHover()
        {
            var waitingGo = new GameObject("WaitingRoomTest", typeof(RectTransform), typeof(WaitingRoomView));
            waitingGo.transform.SetParent(_rootGo.transform, false);
            var waiting = waitingGo.GetComponent<WaitingRoomView>();
            waiting.InitializeView(null, null, null, null);
            CuuChauPointerFeedback.AttachAllUnder(waitingGo.transform);
            waiting.PopulateDemoPreview();

            Button btn5 = FindDescendantComponent<Button>(waitingGo.transform, "BotTarget_5");
            Button btn4 = FindDescendantComponent<Button>(waitingGo.transform, "BotTarget_4");
            Assert.NotNull(btn5);
            Assert.NotNull(btn4);

            btn5.onClick.Invoke();
            yield return null;

            // Simulate hovering away from btn4 and btn5 via PointerFeedback
            var fb4 = btn4.GetComponent<CuuChauPointerFeedback>();
            var fb5 = btn5.GetComponent<CuuChauPointerFeedback>();
            var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            fb4?.OnPointerEnter(ped);
            fb4?.OnPointerExit(ped);
            fb5?.OnPointerEnter(ped);
            fb5?.OnPointerExit(ped);

            Color b4Color = btn4.GetComponent<Image>().color;
            Color b5Color = btn5.GetComponent<Image>().color;
            Assert.Greater(b5Color.r, b4Color.r, "Selected BotTarget_5 border MUST stay brighter than unselected BotTarget_4.");

            TextMeshProUGUI seat5Name = FindDescendantComponent<TextMeshProUGUI>(FindDescendant(waitingGo.transform, "SeatCard_5").transform, "DisplayName");
            TextMeshProUGUI seat6Name = FindDescendantComponent<TextMeshProUGUI>(FindDescendant(waitingGo.transform, "SeatCard_6").transform, "DisplayName");
            Assert.AreEqual("Ghế mở", seat5Name.text);
            Assert.AreEqual("Ngoài bàn 5 người", seat6Name.text);
        }

        [Test]
        public void U9_PointerFeedback_HoverSfx_DefaultReducedMotionOff_And_CardLinkPreview()
        {
            PlayerPrefs.DeleteKey(CuuChauUserPreferences.ReducedMotionKey);
            PlayerPrefs.Save();
            Assert.IsFalse(CuuChauUserPreferences.GetReducedMotion(), "ReducedMotion must default OFF.");

            var btnGo = new GameObject("HoverSfxTestBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(_rootGo.transform, false);
            CuuChauPointerFeedback fb = CuuChauPointerFeedback.Attach(btnGo);
            string firedSfx = null;
            CuuChauPointerFeedback.SetUiSfxHandler(k => firedSfx = k);
            try
            {
                var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                fb.OnPointerEnter(ped);
                Assert.AreEqual("sfx-hover", firedSfx);
            }
            finally
            {
                CuuChauPointerFeedback.SetUiSfxHandler(null);
            }

            string linked = CuuChauLoreLookup.HighlightCardLinksRichText("Dùng mọi lá màu Đỏ làm Đánh Chém và bỏ qua Ngựa Công -1.", clickableLinkTags: true);
            Assert.IsTrue(linked.Contains("<link=\"card:sat\">"), "Đánh Chém must be linked.");
            Assert.IsFalse(linked.Contains("<link=\"card:thiem\">"), "Ngựa Công -1 footwork term must NOT link as Né Đòn card.");
            string proseLower = CuuChauLoreLookup.HighlightCardLinksRichText("Bỏ bài để rút 2 lá hoặc né đòn đối phương.", clickableLinkTags: true);
            Assert.IsFalse(proseLower.Contains("<link=\"card:vo_trung_sinh_huu\">"), "Lowercase 'rút 2 lá' prose must NOT false-link as Rút 2 Lá.");
            Assert.IsFalse(proseLower.Contains("<link=\"card:thiem\">"), "Lowercase 'né đòn' prose must NOT false-link as Né Đòn.");

            var previewGo = new GameObject("PreviewPopoverTest", typeof(RectTransform), typeof(SkillCardPreviewPopover));
            previewGo.transform.SetParent(_rootGo.transform, false);
            var popover = previewGo.GetComponent<SkillCardPreviewPopover>();
            popover.Initialize(_rootGo.GetComponent<RectTransform>(), null, null, null);
            popover.ShowCardPreview("sat", new Vector2(640f, 360f));
            Assert.IsTrue(popover.IsShowing);
            Assert.AreEqual("sat", popover.CurrentCardKey);
            Assert.IsFalse(CuuChauLoreLookup.GetCardInfo("sat").EffectVi.Contains("mặc định 1 lần mỗi lượt hành động"));
        }

        [UnityTest]
        public IEnumerator U9_ArenaTable_DoesNotMovePortraits_OnMouseParallax()
        {
            var tableGo = new GameObject("ArenaTableTest", typeof(RectTransform), typeof(ArenaTableController));
            tableGo.transform.SetParent(_rootGo.transform, false);
            var table = tableGo.GetComponent<ArenaTableController>();
            table.InitializeArena(null, null, null, null);
            table.PopulateDemoPreview(4, 0);

            SeatPlaqueView seat = table.GetSeatView(0);
            Assert.NotNull(seat);
            RectTransform fgRt = seat.transform.Find("PortraitViewport/Hero_FG_Layer") as RectTransform;
            Assert.NotNull(fgRt);
            Vector2 initialPos = fgRt.anchoredPosition;

            seat.UpdateParallax(new Vector2(1f, 1f));
            yield return null;
            yield return null;

            Assert.That(Vector2.Distance(fgRt.anchoredPosition, initialPos), Is.LessThan(0.01f), "Mouse parallax must stay disabled.");
        }

        private static GameObject FindDescendant(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root.gameObject;
            for (int i = 0; i < root.childCount; i++)
            {
                GameObject hit = FindDescendant(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }

        private static T FindDescendantComponent<T>(Transform root, string targetName) where T : Component
        {
            GameObject go = FindDescendant(root, targetName);
            return go != null ? go.GetComponent<T>() : null;
        }
    }
}
