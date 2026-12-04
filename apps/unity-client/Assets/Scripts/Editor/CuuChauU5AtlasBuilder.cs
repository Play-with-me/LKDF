#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using CuuChau.Arena;
using CuuChau.Cards;
using CuuChau.Data;
using CuuChau.Lobby;
using CuuChau.Match;
using CuuChau.Modals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace CuuChau.Editor
{
    /// <summary>
    /// Chặng U5: Nhập đủ 64 tác phẩm nghệ thuật (25 tướng x 3 lớp, 36 lá bài, 3 phông nền),
    /// kiểm tra không có sprite null, đóng gói 3 SpriteAtlasV2 (Heroes, Cards, UI),
    /// lưu U4_FullGame_App.unity sạch và kết xuất 3 ảnh chụp kiểm chứng 1080p (bao gồm bàn 8 ghế).
    /// </summary>
    public static class CuuChauU5AtlasBuilder
    {
        private const string CatalogAssetPath = "Assets/Data/VisualCatalog.asset";
        private const string AppScenePath = "Assets/Scenes/U4_FullGame_App.unity";
        private const string AtlasesDir = "Assets/Art/Atlases";
        private const string FlowMaskPath = "Assets/Art/ShaderMasks/lobby_flow_mask.png";
        private const string ExtraMaskPath = "Assets/Art/ShaderMasks/lobby_extra_mask.png";
        private const string LivingLobbyMatPath = "Assets/Materials/LobbyLivingPainting.mat";
        private const string LivingLobbyShaderName = "CuuChau/LobbyLivingPainting";

        private static readonly string[] NineSlice64Targets =
        {
            "Assets/Art/UI/seat_frame_9slice.png",
            "Assets/Art/UI/silk_scroll_tooltip_9slice.png",
        };

        private static readonly string[] NineSlice48Targets =
        {
            "Assets/Art/UI/seat_highlight_hollow_9slice.png",
        };

        private static readonly string[] NineSlice24Targets =
        {
            "Assets/Art/UI/card_frame_9slice.png",
            "Assets/Art/UI/action_button_primary_9slice.png",
            "Assets/Art/UI/button_secondary_ebony_9slice.png",
            "Assets/Art/UI/button_danger_9slice.png",
        };

        private static readonly string[] NineSlice14Targets =
        {
            "Assets/Art/UI/chip_plaque_9slice.png",
        };

        [MenuItem("CuuChau/Build U5 64-Art & SpriteAtlas Pack")]
        public static void ImportPackAndVerify()
        {
            EnsureDirectories();
            CopyU5ProductionArt();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAllSpritesAndNineSlice();

            // Dựng sạch Scene khởi động U4_FullGame_App.unity trước (vì Assembler này gọi BuildOrUpdateVisualCatalog cơ bản)
            CuuChauU4AppAssembler.BuildAndCapture();

            // Sau đó ghi đè VisualCatalog.asset với đầy đủ 25 tướng + 36 lá bài + 3 phông nền và khóa AssetDatabase
            VisualCatalogSO catalog = PopulateAndValidateFullCatalog();
            AssetDatabase.SaveAssets();

            // Bật SpriteAtlasV2, tạo 3 atlas và đóng gói cho Windows x64
            BuildAndPackSpriteAtlases();
            AssetDatabase.SaveAssets();

            // Kết xuất 3 ảnh kiểm chứng 1080p với đầy đủ 64 art + sửa huy hiệu Minh Chủ
            CaptureU5Showcases(catalog);

            // Mở lại Scene khởi động sạch trên đĩa
            EditorSceneManager.OpenScene(AppScenePath, OpenSceneMode.Single);
            Debug.Log("[CuuChauU5AtlasBuilder] Hoàn tất nhập 64 art, kiểm tra 0 sprite null, đóng gói 3 SpriteAtlasV2 và chụp 3 ảnh U5 1080p!");
        }

        [MenuItem("CuuChau/Rebuild Scene & Capture U8 Showcases Fast")]
        public static void RebuildSceneAndCaptureShowcases()
        {
            EnsureDirectories();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureLinearMaskTexture(FlowMaskPath);
            ConfigureLinearMaskTexture(ExtraMaskPath);
            CuuChauU4AppAssembler.BuildAndCapture();
            VisualCatalogSO catalog = PopulateAndValidateFullCatalog();
            AssetDatabase.SaveAssets();
            CaptureU5Showcases(catalog);
            EditorSceneManager.OpenScene(AppScenePath, OpenSceneMode.Single);
            Debug.Log("[CuuChauU5AtlasBuilder] Hoàn tất dựng lại U4_FullGame_App.unity và chụp bộ ảnh U8/U9 đa phân giải!");
        }

        private static void EnsureDirectories()
        {
            string[] dirs =
            {
                "Assets/Art/UI",
                "Assets/Art/ShaderMasks",
                "Assets/Art/Heroes",
                "Assets/Art/Cards",
                "Assets/Materials",
                AtlasesDir,
                "Assets/Data",
                "Assets/Scenes",
                "Screenshots",
            };

            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
        }

        private static void CopyU5ProductionArt()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string u5Root = Path.Combine(repoRoot, "art-studio", "u5-production");
            string u8Root = Path.Combine(repoRoot, "art-studio", "u8-craft");

            if (Directory.Exists(u5Root))
            {
                // Chỉ bổ sung các file còn thiếu để không ghi đè bản tinh chỉnh U8 trong Assets/Art/
                CopyMissingPngs(Path.Combine(u5Root, "heroes"), "Assets/Art/Heroes");
                CopyMissingPngs(Path.Combine(u5Root, "cards"), "Assets/Art/Cards");

                string backdropsDir = Path.Combine(u5Root, "backdrops");
                CopyFileIfMissing(Path.Combine(backdropsDir, "lobby_hall_backdrop.png"), "Assets/Art/UI/lobby_hall_backdrop.png");
                CopyFileIfMissing(Path.Combine(backdropsDir, "table_board_25d.png"), "Assets/Art/UI/table_board_25d.png");
                CopyFileIfMissing(Path.Combine(backdropsDir, "card_back_cuu_chau.png"), "Assets/Art/Cards/card_back_cuu_chau.png");
            }

            if (Directory.Exists(u8Root))
            {
                CopyAllPngs(Path.Combine(u8Root, "renders"), "Assets/Art/UI");
                CopyAllPngs(Path.Combine(u8Root, "cards"), "Assets/Art/Cards");
                CopyAllPngs(Path.Combine(u8Root, "heroes"), "Assets/Art/Heroes");

                string u8Wave2Root = Path.Combine(u8Root, "wave2_art");
                if (Directory.Exists(u8Wave2Root))
                {
                    CopyAllPngs(Path.Combine(u8Wave2Root, "cards"), "Assets/Art/Cards");
                    CopyAllPngs(Path.Combine(u8Wave2Root, "heroes"), "Assets/Art/Heroes");
                    CopyFileIfExists(Path.Combine(u8Wave2Root, "lobby_hall_backdrop.png"), "Assets/Art/UI/lobby_hall_backdrop.png");
                }
            }
        }

        private static void CopyMissingPngs(string srcDir, string destDir)
        {
            if (!Directory.Exists(srcDir)) return;
            foreach (string src in Directory.GetFiles(srcDir, "*.png"))
            {
                string dest = Path.Combine(destDir, Path.GetFileName(src));
                if (!File.Exists(dest))
                {
                    File.Copy(src, dest, overwrite: false);
                }
            }
        }

        private static void CopyFileIfMissing(string srcPath, string destPath)
        {
            if (File.Exists(srcPath) && !File.Exists(destPath))
            {
                File.Copy(srcPath, destPath, overwrite: false);
            }
        }

        private static void CopyAllPngs(string srcDir, string destDir)
        {
            if (!Directory.Exists(srcDir)) return;
            foreach (string src in Directory.GetFiles(srcDir, "*.png"))
            {
                string fileName = Path.GetFileName(src);
                File.Copy(src, Path.Combine(destDir, fileName), overwrite: true);
            }
        }

        private static void CopyFileIfExists(string srcPath, string destPath)
        {
            if (File.Exists(srcPath))
            {
                File.Copy(srcPath, destPath, overwrite: true);
            }
        }

        private static void ConfigureAllSpritesAndNineSlice()
        {
            ConfigureFolderSprites("Assets/Art/UI", 2048);
            ConfigureFolderSprites("Assets/Art/Heroes", 1024);
            ConfigureFolderSprites("Assets/Art/Cards", 1024);

            foreach (string path in NineSlice64Targets) ApplyNineSliceBorder(path, 64f);
            foreach (string path in NineSlice48Targets) ApplyNineSliceBorder(path, 48f);
            foreach (string path in NineSlice24Targets) ApplyNineSliceBorder(path, 24f);
            foreach (string path in NineSlice14Targets) ApplyNineSliceBorder(path, 14f);
            ConfigureLinearMaskTexture(FlowMaskPath);
            ConfigureLinearMaskTexture(ExtraMaskPath);
        }

        private static void ConfigureLinearMaskTexture(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void ConfigureFolderSprites(string folder, int maxTextureSize)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = maxTextureSize;
                importer.SaveAndReimport();
            }
        }

        private static void ApplyNineSliceBorder(string assetPath, float borderPx)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            var border = new Vector4(borderPx, borderPx, borderPx, borderPx);
            var texSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(texSettings);
            texSettings.spriteMeshType = SpriteMeshType.FullRect;
            texSettings.spriteBorder = border;
            importer.SetTextureSettings(texSettings);
            importer.spriteBorder = border;
            importer.GetSourceTextureWidthAndHeight(out int texW, out int texH);

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider != null)
            {
                dataProvider.InitSpriteEditorDataProvider();
                SpriteRect[] rects = dataProvider.GetSpriteRects();
                if (rects != null && rects.Length > 0)
                {
                    if (texW > 0 && texH > 0)
                    {
                        rects[0].rect = new Rect(0f, 0f, texW, texH);
                    }
                    rects[0].alignment = SpriteAlignment.Center;
                    rects[0].pivot = new Vector2(0.5f, 0.5f);
                    rects[0].border = border;
                    dataProvider.SetSpriteRects(rects);
                    dataProvider.Apply();
                }
            }

            importer.SaveAndReimport();
        }

        private static VisualCatalogSO PopulateAndValidateFullCatalog()
        {
            VisualCatalogSO catalog = CuuChauU1SliceBuilder.BuildOrUpdateVisualCatalog();
            if (catalog == null)
            {
                throw new InvalidOperationException($"Không nạp được {CatalogAssetPath}.");
            }

            var missingAssets = new List<string>();

            catalog.lobbyHallBackdrop = LoadRequiredSprite("Assets/Art/UI/lobby_hall_backdrop.png", missingAssets);
            catalog.lobbyFlowMask = LoadRequiredTexture2D(FlowMaskPath, missingAssets);
            catalog.lobbyExtraMask = LoadRequiredTexture2D(ExtraMaskPath, missingAssets);
            catalog.lobbyLivingMaterial = EnsureLivingLobbyMaterial(catalog.lobbyFlowMask, catalog.lobbyExtraMask);
            catalog.tableBoard25D = LoadRequiredSprite("Assets/Art/UI/table_board_25d.png", missingAssets);
            catalog.cardBackCuuChau = LoadRequiredSprite("Assets/Art/Cards/card_back_cuu_chau.png", missingAssets);

            IReadOnlyList<HeroLoreInfo> heroes = CuuChauLoreLookup.GetAllHeroes();
            catalog.heroPortraits = new List<HeroPortraitEntry>(heroes.Count);
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroLoreInfo hero = heroes[i];
                Sprite bg = LoadRequiredSprite($"Assets/Art/Heroes/hero_{hero.HeroId}_bg.png", missingAssets);
                Sprite fg = LoadRequiredSprite($"Assets/Art/Heroes/hero_{hero.HeroId}_fg.png", missingAssets);
                Sprite full = LoadRequiredSprite($"Assets/Art/Heroes/hero_{hero.HeroId}_full.png", missingAssets);

                catalog.heroPortraits.Add(new HeroPortraitEntry
                {
                    heroId = hero.HeroId,
                    legacyId = hero.LegacyId,
                    displayNameVi = hero.NameVi,
                    backgroundLayer = bg,
                    foregroundLayer = fg,
                    fullComposite = full,
                });
            }

            IReadOnlyList<CardLoreInfo> cards = CuuChauLoreLookup.GetAllCards();
            catalog.cardArts = new List<CardArtEntry>(cards.Count);
            for (int i = 0; i < cards.Count; i++)
            {
                CardLoreInfo card = cards[i];
                Sprite art = LoadRequiredSprite($"Assets/Art/Cards/card_{card.CardKey}.png", missingAssets);
                catalog.cardArts.Add(new CardArtEntry
                {
                    cardKey = card.CardKey,
                    displayNameVi = card.NameVi,
                    artSprite = art,
                });
            }

            if (catalog.heroPortraits.Count != 25 || catalog.cardArts.Count != 36 || missingAssets.Count > 0)
            {
                string summary = string.Join("\n - ", missingAssets);
                throw new InvalidOperationException(
                    $"VisualCatalog U5 chưa đủ tài nguyên (heroes={catalog.heroPortraits.Count}/25, cards={catalog.cardArts.Count}/36, missing={missingAssets.Count}):\n - {summary}");
            }

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static Sprite LoadRequiredSprite(string assetPath, List<string> missingAssets)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                missingAssets.Add(assetPath);
            }
            return sprite;
        }

        private static Texture2D LoadRequiredTexture2D(string assetPath, List<string> missingAssets)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null)
            {
                missingAssets.Add(assetPath);
            }
            return tex;
        }

        private static Material EnsureLivingLobbyMaterial(Texture2D flowMask, Texture2D extraMask)
        {
            Shader shader = Shader.Find(LivingLobbyShaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[CuuChauU5AtlasBuilder] Chưa tìm thấy shader {LivingLobbyShaderName}.");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(LivingLobbyMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, LivingLobbyMatPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (flowMask != null) mat.SetTexture("_FlowMaskTex", flowMask);
            if (extraMask != null) mat.SetTexture("_ExtraMaskTex", extraMask);
            mat.SetVector("_BackdropUvRect", new Vector4(0f, 0f, 1f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildAndPackSpriteAtlases()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;

            CreateOrUpdateAtlas($"{AtlasesDir}/CuuChau_Heroes_Atlas.spriteatlasv2", "Assets/Art/Heroes");
            CreateOrUpdateAtlas($"{AtlasesDir}/CuuChau_Cards_Atlas.spriteatlasv2", "Assets/Art/Cards");
            CreateOrUpdateAtlas($"{AtlasesDir}/CuuChau_UI_Atlas.spriteatlasv2", "Assets/Art/UI");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            try
            {
                SpriteAtlasUtility.PackAllAtlases(BuildTarget.StandaloneWindows64, false);
            }
            finally
            {
                SpriteAtlasUtility.CleanupAtlasPacking();
            }
        }

        private static void CreateOrUpdateAtlas(string atlasAssetPath, string folderAssetPath)
        {
            UnityEngine.Object folderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folderAssetPath);
            if (folderAsset == null)
            {
                throw new InvalidOperationException($"Không tìm thấy thư mục SpriteAtlas packable: {folderAssetPath}");
            }

            var atlas = new SpriteAtlasAsset();
            atlas.SetIsVariant(false);
            atlas.Add(new[] { folderAsset });

            SpriteAtlasAsset.Save(atlas, atlasAssetPath);
            AssetDatabase.ImportAsset(atlasAssetPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(atlasAssetPath) as SpriteAtlasImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Không tìm thấy SpriteAtlasImporter cho {atlasAssetPath}");
            }

            importer.includeInBuild = true;

            SpriteAtlasPackingSettings packing = importer.packingSettings;
            packing.padding = 4;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            importer.packingSettings = packing;

            SpriteAtlasTextureSettings texSettings = importer.textureSettings;
            texSettings.generateMipMaps = false;
            texSettings.filterMode = FilterMode.Bilinear;
            texSettings.sRGB = true;
            importer.textureSettings = texSettings;

            TextureImporterPlatformSettings platformSettings = importer.GetPlatformSettings("DefaultTexturePlatform");
            platformSettings.maxTextureSize = 4096;
            importer.SetPlatformSettings(platformSettings);

            importer.SaveAndReimport();
        }

        private static void CaptureU5Showcases(VisualCatalogSO catalog)
        {
            EditorSceneManager.OpenScene(AppScenePath, OpenSceneMode.Single);

            var director = UnityEngine.Object.FindAnyObjectByType<CuuChauMatchDirector>();
            var table = UnityEngine.Object.FindAnyObjectByType<ArenaTableController>();
            var hud = UnityEngine.Object.FindAnyObjectByType<ArenaHudController>();
            var skillTray = UnityEngine.Object.FindAnyObjectByType<HeroSkillTrayView>(FindObjectsInactive.Include);
            var selectionStage = UnityEngine.Object.FindAnyObjectByType<TacticalSelectionStageView>(FindObjectsInactive.Include);
            var coachOverlay = UnityEngine.Object.FindAnyObjectByType<BeginnerCoachOverlayView>(FindObjectsInactive.Include);
            var vfxOverlay = UnityEngine.Object.FindAnyObjectByType<CuuChau.VFX.VfxBurstOverlay>(FindObjectsInactive.Include);
            var fan = UnityEngine.Object.FindAnyObjectByType<ArcFanHandLayout>();
            var lobby = UnityEngine.Object.FindAnyObjectByType<LobbyHallView>();
            var waiting = UnityEngine.Object.FindAnyObjectByType<WaitingRoomView>();
            var draft = UnityEngine.Object.FindAnyObjectByType<HeroDraftModalView>();
            var referee = UnityEngine.Object.FindAnyObjectByType<RefereeModalView>();
            var handbook = UnityEngine.Object.FindAnyObjectByType<HandbookModalView>();
            var summary = UnityEngine.Object.FindAnyObjectByType<MatchSummaryModalView>();
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();

            if (director == null || table == null || hud == null || fan == null || lobby == null || draft == null)
            {
                throw new InvalidOperationException("Thiếu thành phần UI cốt lõi trong U4_FullGame_App.unity để chụp ảnh U5.");
            }

            director.BuildViewsFromSerializedAssets();
            if (skillTray == null) skillTray = UnityEngine.Object.FindAnyObjectByType<HeroSkillTrayView>(FindObjectsInactive.Include);
            if (selectionStage == null) selectionStage = UnityEngine.Object.FindAnyObjectByType<TacticalSelectionStageView>(FindObjectsInactive.Include);
            if (coachOverlay == null) coachOverlay = UnityEngine.Object.FindAnyObjectByType<BeginnerCoachOverlayView>(FindObjectsInactive.Include);
            if (vfxOverlay == null) vfxOverlay = UnityEngine.Object.FindAnyObjectByType<CuuChau.VFX.VfxBurstOverlay>(FindObjectsInactive.Include);

            if (waiting != null) waiting.SetVisible(false);
            if (referee != null) referee.SetVisible(false);
            if (handbook != null) handbook.SetVisible(false);
            if (summary != null) summary.SetVisible(false);
            if (skillTray != null) skillTray.gameObject.SetActive(false);
            if (selectionStage != null) selectionStage.Hide();
            if (coachOverlay != null) coachOverlay.EndSession();
            if (vfxOverlay != null) vfxOverlay.HideGlobalScrollBanner();
            hud.SetCenterPilesVisible(true);

            // 1. Sảnh Đại Điện U5/U8 với lobby_hall_backdrop.png (ẩn hẳn HUD/bàn nền để không rò chữ mờ qua nền 0.96 alpha)
            SetShowcaseCanvasGroup(table.gameObject, 0f, false);
            SetShowcaseCanvasGroup(hud.gameObject, 0f, false);
            SetShowcaseCanvasGroup(fan.gameObject, 0f, false);
            lobby.SetVisible(true);
            lobby.SetServerStatus(true, "Máy chủ 112 lá sẵn sàng · 25 Hiệp khách · 3 SpriteAtlasV2", canRetry: false);
            lobby.PopulateDemoPreview();
            draft.SetVisible(false);
            RebuildCanvas(canvas);
            CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u5_lobby_1080p.png", 1920, 1080);
            CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u9_lobby_960x600.png", 960, 600);

            var settingsModal = UnityEngine.Object.FindAnyObjectByType<CuuChauSettingsModalView>(FindObjectsInactive.Include);
            if (settingsModal != null)
            {
                settingsModal.SetVisible(true, inMatchContext: false);
                RebuildCanvas(canvas);
                CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u9_lobby_settings_1080p.png", 1920, 1080);
                settingsModal.SetVisible(false, inMatchContext: false);
            }

            // 2. Chọn Tướng 3-chọn-1 trên nền bàn đấu làm mờ đúng chuẩn SetArenaDimmedForOverlay(true)
            lobby.SetVisible(false);
            SetShowcaseCanvasGroup(table.gameObject, 0.20f, false);
            SetShowcaseCanvasGroup(hud.gameObject, 0.20f, false);
            SetShowcaseCanvasGroup(fan.gameObject, 0f, false);
            table.PopulateDemoPreview(totalSeats: 6, targetedSeatIndex: 3);
            hud.PopulateDemoPreview();
            draft.SetVisible(true);
            draft.SetReducedMotion(true);
            draft.PopulateDemoPreview();
            RebuildCanvas(canvas);
            CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u5_hero_draft_1080p.png", 1920, 1080);

            // 3. Bàn đấu 8 người hình móng ngựa + Khay Tuyệt Kỹ nổi trên ghế ở cả 3 độ phân giải (1080p, 720p, 960x600)
            draft.SetVisible(false);
            SetShowcaseCanvasGroup(table.gameObject, 1f, true);
            SetShowcaseCanvasGroup(hud.gameObject, 1f, true);
            SetShowcaseCanvasGroup(fan.gameObject, 1f, true);
            table.PopulateDemoPreview(totalSeats: 8, targetedSeatIndex: 3);
            hud.PopulateDemoPreview();
            hud.SetCenterPilesVisible(true);
            if (selectionStage != null) selectionStage.Hide();
            if (skillTray != null)
            {
                SetShowcaseCanvasGroup(skillTray.gameObject, 1f, true);
                skillTray.PopulateDemoPreview();
            }
            fan.PopulateDemoHand(hoveredIndex: -1);
            RebuildCanvas(canvas);
            CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u5_arena_8p_showcase_1080p.png", 1920, 1080);
            CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u8_arena_8p_720p.png", 1280, 720);
            CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u8_arena_8p_960x600.png", 960, 600);

            // 4. Khay Chọn Bài Giữa Bàn (TacticalSelectionStageView) mở trên bàn 8P — giữ nguyên quạt bài tay ở cả 1080p & 960x600!
            if (selectionStage != null)
            {
                hud.SetCenterPilesVisible(false);
                SetShowcaseCanvasGroup(selectionStage.gameObject, 1f, true);
                selectionStage.SetReducedMotion(true);
                selectionStage.PopulateDemoPreview();
                RebuildCanvas(canvas);
                CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u8_selection_stage_1080p.png", 1920, 1080);
                CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u8_selection_stage_960x600.png", 960, 600);
                selectionStage.Hide();
                hud.SetCenterPilesVisible(true);
            }

            // 5. Wave 3: Ván Tập 90 Giây (Coachmark Mốc 3/6 góc dưới-phải) + Biểu Ngữ Đại Chiêu Cẩm Nang Toàn Bàn ở cả 1080p & 960x600!
            if (coachOverlay != null && vfxOverlay != null)
            {
                hud.SetCenterPilesVisible(true);
                table.PopulateDemoPreview(totalSeats: 4, targetedSeatIndex: 2);
                coachOverlay.PopulateDemoPreview(milestoneNumber: 3);
                vfxOverlay.PreviewGlobalScrollBannerImmediate(
                    "CẨM NANG TOÀN BÀN",
                    "MƯA TÊN BÀN",
                    "Mọi người chơi khác phải đánh Né Đòn để tránh, nếu không sẽ mất 1 máu",
                    catalog.FindCardArt("van_tien_te_phat"),
                    isJadeSupportTheme: false,
                    frame9SliceSprite: catalog.chipPlaque9Slice);
                RebuildCanvas(canvas);
                CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u8_wave3_coach_and_scroll_1080p.png", 1920, 1080);
                CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u8_wave3_coach_and_scroll_960x600.png", 960, 600);
                coachOverlay.EndSession();
                vfxOverlay.HideGlobalScrollBanner();
                table.PopulateDemoPreview(totalSeats: 8, targetedSeatIndex: 3);
            }

            // 6. Sổ Tay 3 Tab có thanh tìm kiếm tiếng Việt không dấu + bộ lọc nhanh (1080p)
            if (handbook != null)
            {
                if (skillTray != null) SetShowcaseCanvasGroup(skillTray.gameObject, 0.12f, false);
                SetShowcaseCanvasGroup(table.gameObject, 0.12f, false);
                SetShowcaseCanvasGroup(hud.gameObject, 0.12f, false);
                SetShowcaseCanvasGroup(fan.gameObject, 0f, false);
                handbook.SetVisible(true);
                handbook.SelectTab(1);
                handbook.SetSearchQuery(string.Empty);
                RebuildCanvas(canvas);
                CuuChauU1SliceBuilder.CaptureCameraToPng("Screenshots/u8_handbook_1080p.png", 1920, 1080);
                handbook.SelectTab(0);
                handbook.SetVisible(false);
            }

            Debug.Log($"[CuuChauU5AtlasBuilder] Đã chụp đủ bộ ảnh U5/U8 đa phân giải (catalog heroes={catalog.heroPortraits.Count}, cards={catalog.cardArts.Count}).");
        }

        private static void SetShowcaseCanvasGroup(GameObject target, float alpha, bool interactable)
        {
            if (target == null) return;
            var cg = target.GetComponent<CanvasGroup>();
            if (cg == null) cg = target.AddComponent<CanvasGroup>();
            cg.alpha = alpha;
            cg.interactable = interactable;
            cg.blocksRaycasts = interactable;
        }

        private static void RebuildCanvas(Canvas canvas)
        {
            Canvas.ForceUpdateCanvases();
            if (canvas != null)
            {
                var rt = canvas.GetComponent<RectTransform>();
                if (rt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            }
        }
    }
}
#endif
