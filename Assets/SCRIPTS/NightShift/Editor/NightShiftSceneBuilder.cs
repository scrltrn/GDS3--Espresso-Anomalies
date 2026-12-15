using System.Collections.Generic;
using System.IO;
using NightShift.Audio;
using NightShift.Brewing;
using NightShift.Core;
using NightShift.Patrons;
using NightShift.Player;
using NightShift.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NightShift.Editor
{
    public static class NightShiftSceneBuilder
    {
        private const string DataFolder = "Assets/Data";
        private const string MatFolder = "Assets/Materials/NightShift";
        private const string ScenePath = "Assets/Scenes/NightShiftCafe.unity";

        private static readonly Dictionary<string, Material> SavedMatCache = new Dictionary<string, Material>();
        private static TMP_FontAsset _fontAsset;
        private static Sprite _whiteSprite;

        [MenuItem("Night Shift/Build NightShiftCafe Scene")]
        public static string BuildFullCafeScene()
        {
            EnsureFolders();
            SavedMatCache.Clear();

            _whiteSprite = EnsureWhiteUiSprite();
            _fontAsset = EnsureTmpFontAsset();

            SoundBankSO soundBank = EnsureSoundBankAsset();
            DialoguePoolSO dialoguePool = EnsureDialoguePoolAsset();
            VolumeProfile volumeProfile = EnsureVolumeProfileAsset();
            Material skyboxMat = EnsureSkyboxMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // RenderSettings & Lighting story (warm interior vs cold rainy night outside)
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = CafePalette.Hex("#364B6E");
            RenderSettings.ambientEquatorColor = CafePalette.Hex("#4A3A34");
            RenderSettings.ambientGroundColor = CafePalette.Hex("#261B16");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = CafePalette.SkyHorizonRain;
            RenderSettings.fogDensity = 0.018f;

            // Global URP Post-Processing Volume
            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = volumeProfile;

            // Key Directional Moonlight through front window (angled across play axis, soft shadows)
            var dirLightGo = new GameObject("Directional Moonlight");
            dirLightGo.transform.rotation = Quaternion.Euler(40f, 212f, 0f);
            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = CafePalette.RainMoonLight;
            dirLight.intensity = 0.85f;
            dirLight.shadows = LightShadows.Soft;
            dirLightGo.AddComponent<UniversalAdditionalLightData>();

            // Build 3D Architecture & Props
            Transform envRoot = new GameObject("CafeEnvironment").transform;
            BuildCafeArchitecture(envRoot, out Light neonLight, out MeshRenderer[] neonRenderers, out Transform[] rainStreaks);

            // Build Interactive Counter Stations
            Transform stationsRoot = new GameObject("InteractiveStations").transform;
            var stationNodes = new List<StationFocusNode>();

            EspressoMachineStation espressoStation = BuildEspressoStation(stationsRoot, out StationFocusNode espressoNode);
            stationNodes.Add(espressoNode);

            ServingMatInteractable servingMat = BuildServingSpot(stationsRoot, out StationFocusNode servingNode);
            stationNodes.Add(servingNode);

            IdClipboardInteractable idClipboard = BuildClipboardAndAlarm(stationsRoot, out StationFocusNode idNode);
            stationNodes.Add(idNode);

            MidnightDripStation dripStation = BuildMidnightDripStation(stationsRoot, out StationFocusNode dripNode);
            stationNodes.Add(dripNode);

            BuildDumpSink(stationsRoot, espressoStation, dripStation);
            BuildManagementCorkboard(stationsRoot);

            // Patron Navigation Anchors
            Transform navRoot = new GameObject("NavigationAnchors").transform;
            Transform doorSpawn = MakeEmpty("PatronDoorSpawn", navRoot, new Vector3(-2.15f, 0f, 3.95f));
            Transform counterSpot = MakeEmpty("PatronCounterSpot", navRoot, new Vector3(0f, 0f, 1.32f));
            Transform baristaLook = MakeEmpty("BaristaLookTarget", navRoot, new Vector3(0f, 0f, -1.1f));

            // Title Orbit Backdrop Camera
            Transform orbitPivot = MakeEmpty("TitleCameraPivot", envRoot, new Vector3(0f, 1.45f, 0.45f));
            var titleCamGo = new GameObject("TitleBackdropCamera");
            titleCamGo.transform.SetParent(orbitPivot, false);
            titleCamGo.transform.localPosition = new Vector3(2.45f, 0.72f, 2.55f);
            titleCamGo.transform.LookAt(new Vector3(-0.35f, 1.22f, 0.15f));
            var titleCam = titleCamGo.AddComponent<Camera>();
            titleCam.fieldOfView = 52f;
            titleCam.nearClipPlane = 0.1f;
            var titleCamData = titleCamGo.AddComponent<UniversalAdditionalCameraData>();
            titleCamData.renderPostProcessing = true;

            // Player Hybrid 3D FPS Rig
            HybridFPSController player = BuildPlayerRig(stationNodes);

            // Systems Root (AudioManager + Atmosphere + GameManager)
            var systemsGo = new GameObject("NightShiftSystems");
            var audioMgr = systemsGo.AddComponent<AudioManager>();
            audioMgr.AssignSoundBank(soundBank);

            var atmo = systemsGo.AddComponent<CafeAtmosphereController>();
            atmo.Configure(titleCam, orbitPivot, neonLight, neonRenderers, rainStreaks);

            var gameMgr = systemsGo.AddComponent<NightShiftGameManager>();
            gameMgr.ConfigureReferences(
                player, atmo, espressoStation, dripStation, idClipboard,
                doorSpawn, counterSpot, baristaLook, dialoguePool);

            // EventSystem (InputSystemUIInputModule or StandaloneInputModule compatible)
            BuildEventSystem();

            // Palette-Styled Game Shell & HUD Canvas
            BuildHudCanvas();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            return ScenePath;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
                AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/NightShift"))
                AssetDatabase.CreateFolder("Assets/Materials", "NightShift");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        private static Sprite EnsureWhiteUiSprite()
        {
            const string texPath = DataFolder + "/UiSolidSprite.png";
            if (!File.Exists(texPath))
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var pixels = new Color32[16 * 16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
        }

        private static TMP_FontAsset EnsureTmpFontAsset()
        {
            var stock = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (stock != null) return stock;

            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();

            stock = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (stock != null) return stock;

            return TMP_Settings.defaultFontAsset;
        }

        private static SoundBankSO EnsureSoundBankAsset()
        {
            const string path = DataFolder + "/NightShiftSoundBank.asset";
            var asset = AssetDatabase.LoadAssetAtPath<SoundBankSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SoundBankSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static DialoguePoolSO EnsureDialoguePoolAsset()
        {
            const string path = DataFolder + "/NightShiftDialoguePool.asset";
            var asset = AssetDatabase.LoadAssetAtPath<DialoguePoolSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DialoguePoolSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static VolumeProfile EnsureVolumeProfileAsset()
        {
            const string path = DataFolder + "/NightShiftVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet(out Tonemapping tone))
                tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);

            if (!profile.TryGet(out Vignette vig))
                vig = profile.Add<Vignette>(true);
            vig.color.Override(CafePalette.ShadowMidnight);
            vig.intensity.Override(0.24f);

            if (!profile.TryGet(out ColorAdjustments colAdj))
                colAdj = profile.Add<ColorAdjustments>(true);
            colAdj.saturation.Override(10f);
            colAdj.contrast.Override(6f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material EnsureSkyboxMaterial()
        {
            const string path = MatFolder + "/CafeNightSkybox.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("NightShift/CafeSkybox");
            if (sh == null) sh = Shader.Find("Skybox/Procedural");

            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }

            mat.SetColor("_TopColor", CafePalette.SkyTopNight);
            mat.SetColor("_HorizonColor", CafePalette.SkyHorizonRain);
            mat.SetColor("_BottomColor", CafePalette.SkyGroundBounce);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetSavedMat(string keyName, Color baseColor, float emission = 0f, Color? emissionColor = null)
        {
            if (SavedMatCache.TryGetValue(keyName, out Material cached) && cached != null)
            {
                return cached;
            }

            string path = $"{MatFolder}/Mat_{keyName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = CafePalette.GetToonShader();

            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }

            Color em = emission > 0.001f ? (emissionColor ?? baseColor) * emission : Color.black;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowColor", CafePalette.ShadowMidnight);
            mat.SetColor("_RimColor", new Color(CafePalette.AccentAmber.r, CafePalette.AccentAmber.g, CafePalette.AccentAmber.b, 0.18f));
            mat.SetColor("_EmissionColor", em);
            EditorUtility.SetDirty(mat);

            SavedMatCache[keyName] = mat;
            return mat;
        }

        // ─── 3D Cafe Architecture & Lighting ─────────────────────────────────────

        private static void BuildCafeArchitecture(Transform root, out Light neonLight, out MeshRenderer[] neonRenderers, out Transform[] rainStreaks)
        {
            // Main Floor & Baseboards
            MakeBox("CafeFloor", root, new Vector3(0f, -0.05f, 0.8f), new Vector3(8.0f, 0.1f, 8.2f),
                GetSavedMat("FloorWalnut", CafePalette.FloorWalnut), withCollider: true);

            // Checkered runner tiles from door to counter
            for (int i = 0; i < 6; i++)
            {
                Color tileC = (i % 2 == 0) ? CafePalette.FloorTileDark : CafePalette.CounterMahogany;
                MakeBox($"RunnerTile_{i}", root, new Vector3(-0.35f * (5 - i), 0.005f, 1.45f + i * 0.45f),
                    new Vector3(0.95f, 0.01f, 0.42f), GetSavedMat($"Tile_{i % 2}", tileC), withCollider: false);
            }

            // Ceiling & Timber Beams
            MakeBox("Ceiling", root, new Vector3(0f, 3.35f, 0.8f), new Vector3(8.0f, 0.1f, 8.2f),
                GetSavedMat("CeilingTimber", CafePalette.CeilingTimber), withCollider: false);
            for (int b = -2; b <= 3; b++)
            {
                MakeBox($"CeilingBeam_{b}", root, new Vector3(0f, 3.22f, b * 1.3f), new Vector3(7.8f, 0.16f, 0.18f),
                    GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), withCollider: false);
            }

            // Back Wall (behind barista, Z = -3.2)
            MakeBox("BackWallUpper", root, new Vector3(0f, 2.15f, -3.2f), new Vector3(8.0f, 2.3f, 0.2f),
                GetSavedMat("WallCream", CafePalette.WallCreamPlaster), withCollider: true);
            MakeBox("BackWallWainscot", root, new Vector3(0f, 0.52f, -3.16f), new Vector3(8.0f, 1.04f, 0.22f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: false);
            MakeBox("BackBaseboard", root, new Vector3(0f, 0.06f, -3.05f), new Vector3(8.0f, 0.12f, 0.08f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), withCollider: false);

            // Left & Right Walls with Trim
            MakeBox("LeftWall", root, new Vector3(-3.95f, 1.65f, 0.8f), new Vector3(0.2f, 3.3f, 8.2f),
                GetSavedMat("WallCream", CafePalette.WallCreamPlaster), withCollider: true);
            MakeBox("LeftWainscot", root, new Vector3(-3.84f, 0.52f, 0.8f), new Vector3(0.08f, 1.04f, 8.0f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: false);

            MakeBox("RightWall", root, new Vector3(3.95f, 1.65f, 0.8f), new Vector3(0.2f, 3.3f, 8.2f),
                GetSavedMat("WallCream", CafePalette.WallCreamPlaster), withCollider: true);
            MakeBox("RightWainscot", root, new Vector3(3.84f, 0.52f, 0.8f), new Vector3(0.08f, 1.04f, 8.0f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: false);

            // Front Wall with Doorway (left) and Large Rain Window (center-right, Z = 4.65)
            MakeBox("FrontWallLeftPillar", root, new Vector3(-3.35f, 1.65f, 4.65f), new Vector3(1.2f, 3.3f, 0.22f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: true);
            MakeBox("FrontDoorFrameTop", root, new Vector3(-2.15f, 2.85f, 4.65f), new Vector3(1.25f, 0.95f, 0.24f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), withCollider: false);
            MakeBox("EntranceDoor", root, new Vector3(-2.15f, 1.18f, 4.70f), new Vector3(1.15f, 2.35f, 0.08f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: true);
            // Brass shop bell above door (#6 Door bell visual)
            MakeCyl("DoorShopBell", root, new Vector3(-1.65f, 2.28f, 4.52f), new Vector3(0.11f, 0.08f, 0.11f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));

            MakeBox("FrontCenterColumn", root, new Vector3(-1.15f, 1.65f, 4.65f), new Vector3(0.8f, 3.3f, 0.24f),
                GetSavedMat("WallCream", CafePalette.WallCreamPlaster), withCollider: true);
            MakeBox("FrontWindowSillLow", root, new Vector3(1.35f, 0.45f, 4.65f), new Vector3(4.3f, 0.9f, 0.24f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: true);
            MakeBox("FrontWindowHeader", root, new Vector3(1.35f, 2.95f, 4.65f), new Vector3(4.3f, 0.75f, 0.24f),
                GetSavedMat("WallCream", CafePalette.WallCreamPlaster), withCollider: false);
            MakeBox("FrontWindowMullion", root, new Vector3(1.35f, 1.75f, 4.65f), new Vector3(0.10f, 1.75f, 0.14f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), withCollider: false);
            MakeBox("FrontRightPillar", root, new Vector3(3.7f, 1.65f, 4.65f), new Vector3(0.6f, 3.3f, 0.24f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: true);

            // Exterior Midnight Street & Rain Streaks visible through window
            MakeBox("OutsideStreetGround", root, new Vector3(0.5f, -0.12f, 7.2f), new Vector3(14f, 0.1f, 5.2f),
                GetSavedMat("OutsideStreet", CafePalette.OutsideStreet), withCollider: false);
            MakeBox("OutsideBuildingSilhouette", root, new Vector3(1.5f, 2.4f, 9.5f), new Vector3(12f, 5.2f, 0.5f),
                GetSavedMat("SkyHorizon", CafePalette.SkyHorizonRain), withCollider: false);

            // Flickering Neon Sign outside window ("24H ESPRESSO" stylized bars)
            Transform neonRoot = MakeEmpty("NeonSignRig", root, new Vector3(1.35f, 2.15f, 5.05f));
            MakeBox("NeonBacking", neonRoot, Vector3.zero, new Vector3(1.85f, 0.52f, 0.06f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), withCollider: false);
            Material neonMat = GetSavedMat("NeonCoralGlow", CafePalette.NeonCoral, 2.0f, CafePalette.NeonCoral);
            var n1 = MakeBox("NeonBarTop", neonRoot, new Vector3(0f, 0.18f, -0.05f), new Vector3(1.65f, 0.05f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            var n2 = MakeBox("NeonBarBot", neonRoot, new Vector3(0f, -0.18f, -0.05f), new Vector3(1.65f, 0.05f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            var n3 = MakeBox("NeonCupIcon", neonRoot, new Vector3(-0.45f, 0f, -0.05f), new Vector3(0.28f, 0.18f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            var n4 = MakeBox("NeonTextBar", neonRoot, new Vector3(0.22f, 0f, -0.05f), new Vector3(0.82f, 0.10f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            neonRenderers = new[] { n1, n2, n3, n4 };

            var neonLightGo = new GameObject("NeonSignLight");
            neonLightGo.transform.SetParent(neonRoot, false);
            neonLightGo.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            neonLight = neonLightGo.AddComponent<Light>();
            neonLight.type = LightType.Point;
            neonLight.color = CafePalette.NeonCoral;
            neonLight.range = 5.5f;
            neonLight.intensity = 2.4f;
            neonLightGo.AddComponent<UniversalAdditionalLightData>();

            // Falling Rain Streaks outside window
            Transform rainRoot = MakeEmpty("ExteriorRainStreaks", root, new Vector3(1.35f, 0f, 5.25f));
            Material rainMat = GetSavedMat("RainStreak", CafePalette.RainStreak, 0.5f, CafePalette.RainStreak);
            var streaksList = new List<Transform>();
            for (int r = 0; r < 26; r++)
            {
                float rx = -1.95f + (r % 13) * 0.32f + ((r % 2) * 0.08f);
                float ry = 0.2f + (r * 0.43f) % 3.0f;
                float rz = (r % 3) * 0.22f;
                GameObject drop = MakeBox($"RainDrop_{r}", rainRoot, new Vector3(rx, ry, rz),
                    new Vector3(0.015f, 0.22f, 0.015f), rainMat, withCollider: false);
                streaksList.Add(drop.transform);
            }
            rainStreaks = streaksList.ToArray();

            // Main Mahogany Bar Counter (separates barista at Z < -0.2 from customer at Z > 0.9)
            MakeBox("MainCounterBase", root, new Vector3(0f, 0.49f, 0.22f), new Vector3(5.6f, 0.98f, 0.76f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: true);
            MakeBox("MainCounterTop", root, new Vector3(0f, 1.00f, 0.22f), new Vector3(5.75f, 0.06f, 0.86f),
                GetSavedMat("CounterTopSlate", CafePalette.CounterTopSlate), withCollider: true);
            MakeBox("SideCounterRight", root, new Vector3(2.65f, 0.49f, -1.1f), new Vector3(0.65f, 0.98f, 2.2f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: true);
            MakeBox("SideCounterLeft", root, new Vector3(-2.65f, 0.49f, -1.1f), new Vector3(0.65f, 0.98f, 2.2f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: true);

            // Back Bar Props: Refrigerator (#2 Fridge hum visual), Shelves, Ceramic Mugs & Chalkboard Menu
            MakeBox("CafeFridge", root, new Vector3(-1.95f, 0.95f, -2.68f), new Vector3(1.05f, 1.90f, 0.72f),
                GetSavedMat("MachineSteel", CafePalette.MachineSteel), withCollider: true);
            MakeBox("CafeFridgeHandle", root, new Vector3(-1.55f, 1.05f, -2.29f), new Vector3(0.05f, 0.55f, 0.06f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass), withCollider: false);

            MakeBox("MenuChalkboardFrame", root, new Vector3(0.15f, 2.05f, -3.06f), new Vector3(2.3f, 1.05f, 0.06f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: false);
            MakeBox("MenuChalkboardSlate", root, new Vector3(0.15f, 2.05f, -3.02f), new Vector3(2.12f, 0.88f, 0.04f),
                GetSavedMat("CounterTopSlate", CafePalette.CounterTopSlate), withCollider: false);

            MakeBox("BackBarShelf", root, new Vector3(1.85f, 1.55f, -2.85f), new Vector3(1.4f, 0.06f, 0.36f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: false);
            for (int m = 0; m < 4; m++)
            {
                MakeCyl($"ShelfJar_{m}", root, new Vector3(1.38f + m * 0.30f, 1.70f, -2.85f), new Vector3(0.13f, 0.11f, 0.13f),
                    GetSavedMat(m % 2 == 0 ? "CeramicCream" : "MachineCrimson", m % 2 == 0 ? CafePalette.CeramicCream : CafePalette.MachineCrimson));
            }

            // Cozy Lobby Table & Chairs near rainy window
            MakeCyl("LobbyTableTop", root, new Vector3(2.45f, 0.74f, 2.85f), new Vector3(0.95f, 0.04f, 0.95f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany));
            MakeCyl("LobbyTableLeg", root, new Vector3(2.45f, 0.36f, 2.85f), new Vector3(0.10f, 0.36f, 0.10f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal));
            MakeBox("LobbyChairA", root, new Vector3(1.75f, 0.42f, 2.85f), new Vector3(0.45f, 0.84f, 0.45f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: true);
            MakeBox("LobbyChairB", root, new Vector3(3.15f, 0.42f, 2.85f), new Vector3(0.45f, 0.84f, 0.45f),
                GetSavedMat("WallWainscot", CafePalette.WallWainscotOak), withCollider: true);

            // Warm Pendant Lamps above Counter & Lobby (Interior light story)
            BuildPendantLamp(root, "PendantLeft", new Vector3(-1.35f, 2.45f, 0.20f), 3.8f, 6.5f);
            BuildPendantLamp(root, "PendantCenter", new Vector3(0.05f, 2.45f, 0.55f), 4.6f, 7.2f);
            BuildPendantLamp(root, "PendantRight", new Vector3(1.65f, 2.45f, 0.20f), 3.6f, 6.5f);
            BuildPendantLamp(root, "PendantBackBar", new Vector3(0f, 2.65f, -1.85f), 2.6f, 6.0f);

            // Warm counter face-fill bounce light so the patron's eyes, glasses, scarf & beanie read clearly
            var fillGo = new GameObject("CounterPatronFillLight");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.localPosition = new Vector3(0f, 1.68f, 0.55f);
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = CafePalette.WarmLampLight;
            fillLight.intensity = 2.1f;
            fillLight.range = 3.2f;
            fillGo.AddComponent<UniversalAdditionalLightData>();
        }

        private static void BuildPendantLamp(Transform parent, string lampName, Vector3 bulbPos, float intensity, float range)
        {
            Transform lamp = MakeEmpty(lampName, parent, bulbPos);
            MakeCyl("Cord", lamp, new Vector3(0f, 0.45f, 0f), new Vector3(0.02f, 0.45f, 0.02f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal));
            MakeCyl("Shade", lamp, new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.10f, 0.36f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "WarmBulb";
            bulb.transform.SetParent(lamp, false);
            bulb.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            bulb.transform.localScale = new Vector3(0.13f, 0.13f, 0.13f);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.GetComponent<MeshRenderer>().sharedMaterial = GetSavedMat("WarmBulbGlow", CafePalette.WarmLampLight, 2.2f, CafePalette.WarmLampLight);

            var lGo = new GameObject("WarmPointLight");
            lGo.transform.SetParent(lamp, false);
            lGo.transform.localPosition = new Vector3(0f, -0.14f, 0f);
            var light = lGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = CafePalette.WarmLampLight;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            lGo.AddComponent<UniversalAdditionalLightData>();
        }

        // ─── Interactive Counter Stations ────────────────────────────────────────

        private static EspressoMachineStation BuildEspressoStation(Transform parent, out StationFocusNode focusNode)
        {
            Transform root = MakeEmpty("EspressoStation", parent, new Vector3(-1.35f, 1.03f, 0.18f));
            var station = root.gameObject.AddComponent<EspressoMachineStation>();

            // Main Espresso Machine Housing (facing -Z toward barista!)
            MakeBox("MachineBodyBack", root, new Vector3(0.08f, 0.26f, 0.12f), new Vector3(0.72f, 0.52f, 0.28f),
                GetSavedMat("MachineCrimson", CafePalette.MachineCrimson), withCollider: false);
            MakeBox("MachineTopWarmTray", root, new Vector3(0.08f, 0.54f, 0.08f), new Vector3(0.74f, 0.04f, 0.38f),
                GetSavedMat("MachineSteel", CafePalette.MachineSteel), withCollider: false);
            MakeBox("DripTrayBase", root, new Vector3(0.08f, 0.03f, -0.08f), new Vector3(0.72f, 0.06f, 0.26f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), withCollider: false);

            var statusLed = MakeBox("StatusLED", root, new Vector3(0.08f, 0.45f, -0.03f), new Vector3(0.18f, 0.04f, 0.03f),
                GetSavedMat("AccentAmberGlow", CafePalette.AccentAmber, 1.3f), withCollider: false).GetComponent<MeshRenderer>();

            // 1. Left Module: Grinder & Tamper
            Transform grinderMod = MakeEmpty("GrinderAndTamperModule", root, new Vector3(-0.42f, 0f, -0.02f));
            var grinderCol = grinderMod.gameObject.AddComponent<BoxCollider>();
            grinderCol.center = new Vector3(0f, 0.25f, 0f);
            grinderCol.size = new Vector3(0.28f, 0.52f, 0.36f);
            var grinderPart = grinderMod.gameObject.AddComponent<EspressoMachinePart>();
            grinderPart.Station = station;
            grinderPart.PartType = EspressoPartType.GrinderAndTamper;

            MakeBox("GrinderTower", grinderMod, new Vector3(0f, 0.20f, 0.08f), new Vector3(0.20f, 0.40f, 0.20f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
            MakeCyl("BeanHopper", grinderMod, new Vector3(0f, 0.48f, 0.08f), new Vector3(0.18f, 0.10f, 0.18f),
                GetSavedMat("CremaGold", CafePalette.CremaGold));
            GameObject groundsVis = MakeCyl("PortafilterGrounds", grinderMod, new Vector3(0f, 0.14f, -0.07f), new Vector3(0.11f, 0.02f, 0.11f),
                GetSavedMat("EspressoLiquid", CafePalette.EspressoLiquid));
            Transform tamperVis = MakeCyl("TamperPress", grinderMod, new Vector3(0f, 0.24f, -0.07f), new Vector3(0.09f, 0.05f, 0.09f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass)).transform;

            // 2. Center Module: Brew Group & Cup Tray
            Transform brewMod = MakeEmpty("BrewGroupModule", root, new Vector3(0.04f, 0f, -0.08f));
            var brewCol = brewMod.gameObject.AddComponent<BoxCollider>();
            brewCol.center = new Vector3(0f, 0.24f, 0f);
            brewCol.size = new Vector3(0.34f, 0.48f, 0.36f);
            var brewPart = brewMod.gameObject.AddComponent<EspressoMachinePart>();
            brewPart.Station = station;
            brewPart.PartType = EspressoPartType.BrewGroupAndCup;

            MakeCyl("GroupHead", brewMod, new Vector3(0f, 0.34f, 0.04f), new Vector3(0.16f, 0.05f, 0.16f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            MakeBox("PortafilterHandle", brewMod, new Vector3(0f, 0.31f, -0.10f), new Vector3(0.04f, 0.035f, 0.18f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), false);

            GameObject streamVis = MakeCyl("EspressoPourStream", brewMod, new Vector3(0f, 0.19f, 0.04f), new Vector3(0.024f, 0.12f, 0.024f),
                GetSavedMat("CremaGold", CafePalette.CremaGold));

            GameObject trayCup = MakeCyl("TrayCeramicCup", brewMod, new Vector3(0f, 0.11f, 0.04f), new Vector3(0.11f, 0.06f, 0.11f),
                GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            MeshRenderer trayLiq = MakeCyl("TrayCupLiquid", trayCup.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.84f, 0.18f, 0.84f),
                GetSavedMat("CremaGold", CafePalette.CremaGold)).GetComponent<MeshRenderer>();
            GameObject trayFoam = MakeCyl("TrayCupFoam", trayCup.transform, new Vector3(0f, 1.02f, 0f), new Vector3(0.88f, 0.16f, 0.88f),
                GetSavedMat("SteamedMilk", CafePalette.SteamedMilk));

            // 3. Right Module: Milk Steam Wand
            Transform steamMod = MakeEmpty("SteamWandModule", root, new Vector3(0.34f, 0f, -0.08f));
            var steamCol = steamMod.gameObject.AddComponent<BoxCollider>();
            steamCol.center = new Vector3(0f, 0.24f, 0f);
            steamCol.size = new Vector3(0.26f, 0.48f, 0.36f);
            var steamPart = steamMod.gameObject.AddComponent<EspressoMachinePart>();
            steamPart.Station = station;
            steamPart.PartType = EspressoPartType.MilkSteamWand;

            MakeCyl("SteamPipe", steamMod, new Vector3(0f, 0.25f, 0.03f), new Vector3(0.025f, 0.14f, 0.025f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            MakeCyl("MilkPitcher", steamMod, new Vector3(0f, 0.12f, 0.02f), new Vector3(0.12f, 0.07f, 0.12f),
                GetSavedMat("MachineSteel", CafePalette.MachineSteel));
            GameObject steamCloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            steamCloud.name = "SteamCloud";
            steamCloud.transform.SetParent(steamMod, false);
            steamCloud.transform.localPosition = new Vector3(0f, 0.23f, 0.02f);
            steamCloud.transform.localScale = new Vector3(0.16f, 0.14f, 0.16f);
            Object.DestroyImmediate(steamCloud.GetComponent<Collider>());
            steamCloud.GetComponent<MeshRenderer>().sharedMaterial = GetSavedMat("SteamedMilk", CafePalette.SteamedMilk);

            station.ConfigureVisuals(groundsVis, tamperVis, streamVis, trayCup, trayLiq, trayFoam, steamCloud, statusLed);

            // Station Focus Node [1]
            focusNode = root.gameObject.AddComponent<StationFocusNode>();
            focusNode.StationName = "1: Espresso & Steam Machine";
            Transform camAnchor = MakeEmpty("FocusCamAnchor", root, new Vector3(-0.04f, 0.56f, -0.82f));
            camAnchor.LookAt(root.TransformPoint(new Vector3(-0.04f, 0.24f, 0.02f)));
            focusNode.CameraAnchor = camAnchor;

            return station;
        }

        private static ServingMatInteractable BuildServingSpot(Transform parent, out StationFocusNode focusNode)
        {
            Transform root = MakeEmpty("ServingSpotStation", parent, new Vector3(0f, 1.035f, 0.32f));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.05f, 0f);
            col.size = new Vector3(0.55f, 0.16f, 0.45f);
            var serving = root.gameObject.AddComponent<ServingMatInteractable>();

            MakeBox("CorkServingMat", root, new Vector3(0f, 0.01f, 0f), new Vector3(0.44f, 0.02f, 0.34f),
                GetSavedMat("CorkboardTan", CafePalette.CorkboardTan), false);
            MakeCyl("ServingCoasterRing", root, new Vector3(0f, 0.025f, 0f), new Vector3(0.20f, 0.01f, 0.20f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));

            focusNode = root.gameObject.AddComponent<StationFocusNode>();
            focusNode.StationName = "2: Serving Counter & Patron";
            Transform camAnchor = MakeEmpty("FocusCamAnchor", root, new Vector3(0f, 0.62f, -1.05f));
            camAnchor.LookAt(new Vector3(0f, 1.42f, 1.32f));
            focusNode.CameraAnchor = camAnchor;

            return serving;
        }

        private static IdClipboardInteractable BuildClipboardAndAlarm(Transform parent, out StationFocusNode focusNode)
        {
            Transform root = MakeEmpty("IdClipboardStation", parent, new Vector3(0.75f, 1.035f, 0.18f));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.05f, 0f);
            col.size = new Vector3(0.42f, 0.15f, 0.46f);
            var clipboard = root.gameObject.AddComponent<IdClipboardInteractable>();

            MakeBox("ClipboardBoard", root, new Vector3(0f, 0.015f, 0f), new Vector3(0.30f, 0.025f, 0.38f),
                GetSavedMat("ClipboardWood", CafePalette.ClipboardWood), false);
            MakeBox("ClipboardClip", root, new Vector3(0f, 0.035f, 0.14f), new Vector3(0.12f, 0.02f, 0.05f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass), false);
            GameObject cardPaper = MakeBox("IdCardPaper", root, new Vector3(0f, 0.032f, -0.02f), new Vector3(0.23f, 0.01f, 0.27f),
                GetSavedMat("IdCardPaper", CafePalette.IdCardPaper), false);

            var so = new SerializedObject(clipboard);
            so.FindProperty("cardPaperVisual").objectReferenceValue = cardPaper;
            so.ApplyModifiedPropertiesWithoutUndo();
            cardPaper.SetActive(false);

            // Red Security Alarm Button right beside ID Clipboard
            Transform alarmRoot = MakeEmpty("SecurityAlarmButton", parent, new Vector3(1.18f, 1.035f, 0.10f));
            var alarmCol = alarmRoot.gameObject.AddComponent<BoxCollider>();
            alarmCol.center = new Vector3(0f, 0.06f, 0f);
            alarmCol.size = new Vector3(0.24f, 0.16f, 0.24f);
            alarmRoot.gameObject.AddComponent<SecurityAlarmButtonInteractable>();

            MakeBox("AlarmBase", alarmRoot, new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.04f, 0.18f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
            MakeCyl("AlarmRedMushroom", alarmRoot, new Vector3(0f, 0.065f, 0f), new Vector3(0.13f, 0.035f, 0.13f),
                GetSavedMat("AlertCrimsonGlow", CafePalette.AlertCrimson, 0.8f));

            focusNode = root.gameObject.AddComponent<StationFocusNode>();
            focusNode.StationName = "3: ID Clipboard & Alarm";
            Transform camAnchor = MakeEmpty("FocusCamAnchor", root, new Vector3(0.12f, 0.58f, -0.86f));
            camAnchor.LookAt(new Vector3(0.45f, 1.25f, 0.85f));
            focusNode.CameraAnchor = camAnchor;

            return clipboard;
        }

        private static MidnightDripStation BuildMidnightDripStation(Transform parent, out StationFocusNode focusNode)
        {
            Transform root = MakeEmpty("MidnightDripStation", parent, new Vector3(1.78f, 1.03f, 0.18f));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.26f, 0f);
            col.size = new Vector3(0.44f, 0.54f, 0.42f);
            var drip = root.gameObject.AddComponent<MidnightDripStation>();

            MakeBox("DripBase", root, new Vector3(0f, 0.025f, 0f), new Vector3(0.36f, 0.05f, 0.34f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
            MakeBox("DripBackTower", root, new Vector3(0f, 0.26f, 0.11f), new Vector3(0.26f, 0.48f, 0.12f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
            MakeCyl("FilterCone", root, new Vector3(0f, 0.36f, -0.02f), new Vector3(0.18f, 0.07f, 0.18f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            var led = MakeBox("DripLed", root, new Vector3(0f, 0.45f, 0.04f), new Vector3(0.14f, 0.035f, 0.03f),
                GetSavedMat("AccentAmberGlow", CafePalette.AccentAmber, 1.2f), false).GetComponent<MeshRenderer>();

            GameObject stream = MakeCyl("DripStream", root, new Vector3(0f, 0.22f, -0.02f), new Vector3(0.022f, 0.10f, 0.022f),
                GetSavedMat("MidnightDrip", CafePalette.MidnightDripBrew));
            GameObject mug = MakeCyl("MidnightMug", root, new Vector3(0f, 0.11f, -0.02f), new Vector3(0.115f, 0.065f, 0.115f),
                GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            Transform liqFill = MakeCyl("MidnightFill", root, new Vector3(0f, 0.12f, -0.02f), new Vector3(0.08f, 0.05f, 0.08f),
                GetSavedMat("MidnightDrip", CafePalette.MidnightDripBrew)).transform;

            drip.ConfigureVisuals(stream, mug, liqFill, led);

            focusNode = root.gameObject.AddComponent<StationFocusNode>();
            focusNode.StationName = "4: Black Midnight Drip";
            Transform camAnchor = MakeEmpty("FocusCamAnchor", root, new Vector3(0f, 0.54f, -0.78f));
            camAnchor.LookAt(root.TransformPoint(new Vector3(0f, 0.22f, 0f)));
            focusNode.CameraAnchor = camAnchor;

            return drip;
        }

        private static void BuildDumpSink(Transform parent, EspressoMachineStation espresso, MidnightDripStation drip)
        {
            Transform root = MakeEmpty("BarDumpSink", parent, new Vector3(-2.18f, 1.02f, 0.16f));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.12f, 0f);
            col.size = new Vector3(0.42f, 0.28f, 0.40f);
            var sink = root.gameObject.AddComponent<DumpSinkInteractable>();
            sink.EspressoStation = espresso;
            sink.DripStation = drip;

            MakeBox("SinkBasin", root, new Vector3(0f, 0.03f, 0f), new Vector3(0.36f, 0.06f, 0.34f),
                GetSavedMat("MachineSteel", CafePalette.MachineSteel), false);
            MakeBox("SinkInnerDark", root, new Vector3(0f, 0.062f, 0f), new Vector3(0.28f, 0.01f, 0.26f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
            MakeCyl("FaucetNeck", root, new Vector3(0f, 0.15f, 0.12f), new Vector3(0.025f, 0.10f, 0.025f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));
        }

        private static void BuildManagementCorkboard(Transform parent)
        {
            Transform root = MakeEmpty("ManagementCorkboard", parent, new Vector3(2.62f, 1.44f, -0.85f));
            root.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(0.85f, 0.65f, 0.14f);
            root.gameObject.AddComponent<ManagementBoardInteractable>();

            // Grounded wooden stand posts connecting corkboard cleanly to right counter
            MakeBox("StandPostLeft", root, new Vector3(-0.30f, -0.34f, 0f), new Vector3(0.05f, 0.26f, 0.05f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), false);
            MakeBox("StandPostRight", root, new Vector3(0.30f, -0.34f, 0f), new Vector3(0.05f, 0.26f, 0.05f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), false);

            MakeBox("CorkFrame", root, Vector3.zero, new Vector3(0.80f, 0.60f, 0.04f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), false);
            MakeBox("CorkSurface", root, new Vector3(0f, 0f, -0.022f), new Vector3(0.72f, 0.52f, 0.02f),
                GetSavedMat("CorkboardTan", CafePalette.CorkboardTan), false);
            MakeBox("NoteSheetA", root, new Vector3(-0.16f, 0.05f, -0.036f), new Vector3(0.24f, 0.30f, 0.01f),
                GetSavedMat("NotePaperWarm", CafePalette.NotePaperWarm), false);
            MakeBox("NoteSheetB", root, new Vector3(0.17f, -0.03f, -0.036f), new Vector3(0.24f, 0.28f, 0.01f),
                GetSavedMat("IdCardPaper", CafePalette.IdCardPaper), false);
        }

        // ─── Player Rig ──────────────────────────────────────────────────────────

        private static HybridFPSController BuildPlayerRig(List<StationFocusNode> stationNodes)
        {
            var playerGo = new GameObject("BaristaPlayer");
            playerGo.transform.position = new Vector3(0f, 0.05f, -1.28f);
            playerGo.transform.rotation = Quaternion.identity;

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.72f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.86f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.56f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.08f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            // First-person held cup visual attached to camera bottom-right
            Transform handCupRoot = MakeEmpty("HeldCupAnchor", camGo.transform, new Vector3(0.26f, -0.22f, 0.44f));
            MakeCyl("HeldCeramicCup", handCupRoot, Vector3.zero, new Vector3(0.11f, 0.065f, 0.11f),
                GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            MeshRenderer handLiq = MakeCyl("HeldLiquid", handCupRoot, new Vector3(0f, 0.056f, 0f), new Vector3(0.092f, 0.012f, 0.092f),
                GetSavedMat("CremaGold", CafePalette.CremaGold)).GetComponent<MeshRenderer>();
            GameObject handFoam = MakeCyl("HeldFoam", handCupRoot, new Vector3(0f, 0.068f, 0f), new Vector3(0.096f, 0.012f, 0.096f),
                GetSavedMat("SteamedMilk", CafePalette.SteamedMilk));

            var fps = playerGo.AddComponent<HybridFPSController>();
            fps.ConfigureReferences(cam, stationNodes, handCupRoot, handLiq, handFoam);
            return fps;
        }

        private static void BuildEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            var inputSysType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysType != null)
            {
                esGo.AddComponent(inputSysType);
            }
            else
            {
                esGo.AddComponent<StandaloneInputModule>();
            }
        }

        // ─── Game Shell & HUD Canvas (Palette-Disciplined) ───────────────────────

        private static void BuildHudCanvas()
        {
            var canvasGo = new GameObject("NightShiftCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<NightShiftHUD>();
            RectTransform root = canvasGo.GetComponent<RectTransform>();

            // 1. Gameplay HUD Root
            GameObject gameplayHud = MakeUiPanel("GameplayHUD", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            gameplayHud.GetComponent<Image>().enabled = false;

            // Top Bar
            GameObject topBar = MakeUiPanel("TopStatusBar", gameplayHud.transform,
                new Vector2(0.02f, 0.91f), new Vector2(0.98f, 0.985f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            TMP_Text clockTxt    = MakeTmp("ClockText", topBar.transform, "TIME  18:00 / 06:00", 24, CafePalette.AccentAmber, TextAlignmentOptions.MidlineLeft, new Vector2(0.02f, 0f), new Vector2(0.22f, 1f));
            TMP_Text coinsTxt    = MakeTmp("CoinsText", topBar.transform, "COINS  0 / 250", 24, CafePalette.UiTextCream, TextAlignmentOptions.MidlineLeft, new Vector2(0.23f, 0f), new Vector2(0.43f, 1f));
            TMP_Text repTxt      = MakeTmp("RepText", topBar.transform, "REP  ★★★★★", 24, CafePalette.AccentAmber, TextAlignmentOptions.Midline, new Vector2(0.44f, 0f), new Vector2(0.62f, 1f));
            TMP_Text breachTxt   = MakeTmp("BreachText", topBar.transform, "BREACHES  0 / 3", 22, CafePalette.UiTextMuted, TextAlignmentOptions.Midline, new Vector2(0.63f, 0f), new Vector2(0.79f, 1f));
            TMP_Text heldCupTxt  = MakeTmp("HeldCupText", topBar.transform, "IN HAND: EMPTY", 21, CafePalette.UiTextMuted, TextAlignmentOptions.MidlineRight, new Vector2(0.80f, 0f), new Vector2(0.98f, 1f));

            // Patron Dialogue & Patience Banner
            GameObject patronBanner = MakeUiPanel("PatronOrderBanner", gameplayHud.transform,
                new Vector2(0.20f, 0.78f), new Vector2(0.80f, 0.895f), Vector2.zero, Vector2.zero, CafePalette.UiPanelCard);
            TMP_Text speakerTxt = MakeTmp("SpeakerText", patronBanner.transform, "ELENA VANCE  •  ORDER: ESPRESSO", 21, CafePalette.AccentAmber, TextAlignmentOptions.TopLeft, new Vector2(0.025f, 0.56f), new Vector2(0.975f, 0.92f));
            TMP_Text lineTxt    = MakeTmp("DialogueLine", patronBanner.transform, "\"One Espresso, please.\"", 20, CafePalette.UiTextCream, TextAlignmentOptions.MidlineLeft, new Vector2(0.025f, 0.18f), new Vector2(0.975f, 0.58f));
            GameObject patBg    = MakeUiPanel("PatienceBarBg", patronBanner.transform, new Vector2(0.025f, 0.06f), new Vector2(0.975f, 0.14f), Vector2.zero, Vector2.zero, CafePalette.BaseboardTrim);
            GameObject patFillGo = MakeUiPanel("PatienceBarFill", patBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.ValidMint);
            Image patienceFill  = patFillGo.GetComponent<Image>();
            patienceFill.type = Image.Type.Filled;
            patienceFill.fillMethod = Image.FillMethod.Horizontal;
            patienceFill.fillAmount = 1f;

            // Brewing Timing Gauge (center-lower)
            GameObject gaugeRoot = MakeUiPanel("BrewingGauge", gameplayHud.transform,
                new Vector2(0.32f, 0.22f), new Vector2(0.68f, 0.31f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            TMP_Text gaugeLabel = MakeTmp("GaugeLabel", gaugeRoot.transform, "ESPRESSO SHOT", 20, CafePalette.AccentAmber, TextAlignmentOptions.Center, new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.94f));
            GameObject gaugeTrack = MakeUiPanel("GaugeTrack", gaugeRoot.transform, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.44f), Vector2.zero, Vector2.zero, CafePalette.BaseboardTrim);
            GameObject sweetGo = MakeUiPanel("SweetSpotZone", gaugeTrack.transform, new Vector2(0.62f, 0f), new Vector2(0.88f, 1f), Vector2.zero, Vector2.zero, new Color(CafePalette.ValidMint.r, CafePalette.ValidMint.g, CafePalette.ValidMint.b, 0.38f));
            RectTransform sweetRect = sweetGo.GetComponent<RectTransform>();
            GameObject gFillGo = MakeUiPanel("GaugeFill", gaugeTrack.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.AccentAmber);
            Image gaugeFill = gFillGo.GetComponent<Image>();
            gaugeFill.type = Image.Type.Filled;
            gaugeFill.fillMethod = Image.FillMethod.Horizontal;
            gaugeFill.fillAmount = 0.5f;
            gaugeRoot.SetActive(false);

            // Center Crosshair & Hover Prompt
            MakeUiPanel("CenterReticle", gameplayHud.transform, new Vector2(0.498f, 0.496f), new Vector2(0.502f, 0.504f), Vector2.zero, Vector2.zero, CafePalette.AccentAmber);
            TMP_Text promptTxt = MakeTmp("HoverPrompt", gameplayHud.transform, "", 24, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.22f, 0.42f), new Vector2(0.78f, 0.48f));

            // Feedback Toast Banner
            GameObject toastRoot = MakeUiPanel("FeedbackToast", gameplayHud.transform,
                new Vector2(0.26f, 0.69f), new Vector2(0.74f, 0.76f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            TMP_Text toastTxt = MakeTmp("ToastText", toastRoot.transform, "", 23, CafePalette.ValidMint, TextAlignmentOptions.Center, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));
            toastRoot.SetActive(false);

            // Bottom Controls Strip
            GameObject botBar = MakeUiPanel("ControlsStrip", gameplayHud.transform,
                new Vector2(0.06f, 0.015f), new Vector2(0.94f, 0.062f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            TMP_Text stationModeTxt = MakeTmp("StationModeText", botBar.transform, "", 18, CafePalette.UiTextMuted, TextAlignmentOptions.Center, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f));

            // 2. ID Card Inspection Overlay (left side, cleanly below PatronOrderBanner so 3D patron & dialogue stay unobstructed!)
            GameObject idPanel = MakeUiPanel("IdInspectionOverlay", root,
                new Vector2(0.025f, 0.10f), new Vector2(0.435f, 0.76f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            GameObject cardBody = MakeUiPanel("CardPaperSurface", idPanel.transform,
                new Vector2(0.04f, 0.30f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero, CafePalette.IdCardPaper);
            GameObject cardHdr = MakeUiPanel("CardHeaderBand", cardBody.transform,
                new Vector2(0f, 0.82f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, CafePalette.IdCardHeader);
            MakeTmp("CardHeaderTitle", cardHdr.transform, "CROSSROADS TRANSIT AUTHORITY — CITIZEN ID", 18, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));

            GameObject portraitFrame = MakeUiPanel("PortraitFrame", cardBody.transform,
                new Vector2(0.04f, 0.28f), new Vector2(0.28f, 0.76f), Vector2.zero, Vector2.zero, CafePalette.IdCardHeader);
            Image outfitSwatch = MakeUiPanel("PortraitOutfit", portraitFrame.transform, new Vector2(0.12f, 0.05f), new Vector2(0.88f, 0.40f), Vector2.zero, Vector2.zero, CafePalette.OutfitSage).GetComponent<Image>();
            Image portraitSwatch = MakeUiPanel("PortraitHead", portraitFrame.transform, new Vector2(0.25f, 0.38f), new Vector2(0.75f, 0.80f), Vector2.zero, Vector2.zero, CafePalette.SkinWarmLight).GetComponent<Image>();
            MakeUiPanel("PortraitHairCap", portraitFrame.transform, new Vector2(0.22f, 0.74f), new Vector2(0.78f, 0.90f), Vector2.zero, Vector2.zero, CafePalette.HairEspresso);
            MakeUiPanel("PortraitEyeL", portraitFrame.transform, new Vector2(0.34f, 0.57f), new Vector2(0.43f, 0.64f), Vector2.zero, Vector2.zero, CafePalette.IdCardInk);
            MakeUiPanel("PortraitEyeR", portraitFrame.transform, new Vector2(0.57f, 0.57f), new Vector2(0.66f, 0.64f), Vector2.zero, Vector2.zero, CafePalette.IdCardInk);

            TMP_Text idFieldsTxt = MakeTmp("IdFieldsText", cardBody.transform, "", 19, CafePalette.IdCardInk, TextAlignmentOptions.TopLeft, new Vector2(0.32f, 0.23f), new Vector2(0.96f, 0.78f), withOutline: false);
            TMP_Text idSealTxt   = MakeTmp("IdSealStamp", cardBody.transform, "[ CROSSROADS OFFICIAL ]", 20, CafePalette.MachineCrimson, TextAlignmentOptions.Center, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.21f), withOutline: false);

            MakeTmp("IdRulesQuickRef", idPanel.transform,
                "RULES (12/2026):  ID = CR-[4 Digits]-[Surname Initial]  •  EXP >= 12/2026\nAge = 2026 - DOB  •  Seal = CROSSROADS OFFICIAL  •  Match 3D Patron!",
                16, CafePalette.UiTextMuted, TextAlignmentOptions.Center, new Vector2(0.03f, 0.16f), new Vector2(0.97f, 0.29f));

            Button idServeBtn  = MakeButton("IdServeBtn", idPanel.transform, "SERVE [Space]", CafePalette.ValidMint, new Vector2(0.04f, 0.03f), new Vector2(0.34f, 0.13f));
            Button idRejectBtn = MakeButton("IdRejectBtn", idPanel.transform, "REJECT [R]", CafePalette.AlertCrimson, new Vector2(0.36f, 0.03f), new Vector2(0.66f, 0.13f));
            Button idCloseBtn  = MakeButton("IdCloseBtn", idPanel.transform, "CLOSE [RMB]", CafePalette.CounterMahogany, new Vector2(0.68f, 0.03f), new Vector2(0.96f, 0.13f));
            idPanel.SetActive(false);

            // 3. Management Notes Overlay
            GameObject notesPanel = MakeUiPanel("ManagementNotesOverlay", root,
                new Vector2(0.20f, 0.14f), new Vector2(0.80f, 0.86f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            MakeTmp("NotesTitle", notesPanel.transform, "MANAGEMENT BOARD & BREWING GUIDE", 28, CafePalette.AccentAmber, TextAlignmentOptions.Center, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.97f));
            TMP_Text notesBody = MakeTmp("NotesBody", notesPanel.transform, "", 20, CafePalette.UiTextCream, TextAlignmentOptions.TopLeft, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.85f));
            Button notesCloseBtn = MakeButton("NotesCloseBtn", notesPanel.transform, "BACK TO SHIFT", CafePalette.AccentAmber, new Vector2(0.36f, 0.03f), new Vector2(0.64f, 0.12f));
            notesPanel.SetActive(false);

            // 4. Title Screen (over live 3D cafe camera, per game-shell floor)
            GameObject titleScreen = MakeUiPanel("TitleScreen", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.08f, 0.48f));
            GameObject titleCard = MakeUiPanel("TitleCenterScrim", titleScreen.transform,
                new Vector2(0.16f, 0.20f), new Vector2(0.84f, 0.80f), Vector2.zero, Vector2.zero, CafePalette.UiScrim);
            MakeTmp("GameTitle", titleCard.transform, "NIGHT SHIFT\nESPRESSO & ANOMALIES", 54, CafePalette.AccentAmber, TextAlignmentOptions.Center, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.92f));
            MakeTmp("GameSubtitle", titleCard.transform,
                "A cozy-horror night shift at the dimensional crossroads.\nBrew good coffee for humans. Check IDs & faces. Reject mimics before 06:00.",
                23, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.54f));
            Button startBtn = MakeButton("StartShiftButton", titleCard.transform, "START NIGHT SHIFT (18:00 - 06:00)", CafePalette.AccentAmber, new Vector2(0.26f, 0.16f), new Vector2(0.74f, 0.29f));
            TMP_Text titlePrompt = MakeTmp("PressStartPrompt", titleCard.transform, "PRESS ENTER / SPACE OR CLICK TO BEGIN", 19, CafePalette.UiTextMuted, TextAlignmentOptions.Center, new Vector2(0.15f, 0.04f), new Vector2(0.85f, 0.13f));

            // 5. Pause & Audio Settings Screen
            GameObject pausePanel = MakeUiPanel("PauseScreen", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.UiScrim);
            GameObject pauseCard = MakeUiPanel("PauseCard", pausePanel.transform,
                new Vector2(0.30f, 0.18f), new Vector2(0.70f, 0.82f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            MakeTmp("PauseHeader", pauseCard.transform, "SHIFT PAUSED", 38, CafePalette.AccentAmber, TextAlignmentOptions.Center, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.95f));
            MakeTmp("MusicLabel", pauseCard.transform, "MUSIC & AMBIENCE VOLUME", 20, CafePalette.UiTextCream, TextAlignmentOptions.MidlineLeft, new Vector2(0.10f, 0.69f), new Vector2(0.90f, 0.77f));
            Slider musicSlider = MakeSlider("MusicVolSlider", pauseCard.transform, new Vector2(0.10f, 0.61f), new Vector2(0.90f, 0.68f), 0.70f);
            MakeTmp("SfxLabel", pauseCard.transform, "FOLEY & SFX VOLUME", 20, CafePalette.UiTextCream, TextAlignmentOptions.MidlineLeft, new Vector2(0.10f, 0.49f), new Vector2(0.90f, 0.57f));
            Slider sfxSlider = MakeSlider("SfxVolSlider", pauseCard.transform, new Vector2(0.10f, 0.41f), new Vector2(0.90f, 0.48f), 0.85f);

            Button resumeBtn   = MakeButton("ResumeBtn", pauseCard.transform, "RESUME SHIFT [Esc]", CafePalette.ValidMint, new Vector2(0.15f, 0.26f), new Vector2(0.85f, 0.36f));
            Button pRestartBtn = MakeButton("PauseRestartBtn", pauseCard.transform, "RESTART SHIFT", CafePalette.AccentAmber, new Vector2(0.15f, 0.14f), new Vector2(0.85f, 0.24f));
            Button pTitleBtn   = MakeButton("PauseTitleBtn", pauseCard.transform, "RETURN TO TITLE", CafePalette.CounterMahogany, new Vector2(0.15f, 0.02f), new Vector2(0.85f, 0.12f));
            pausePanel.SetActive(false);

            // 6. Shift End Summary Screen
            GameObject endPanel = MakeUiPanel("ShiftEndScreen", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.UiScrim);
            GameObject endCard = MakeUiPanel("EndSummaryCard", endPanel.transform,
                new Vector2(0.24f, 0.16f), new Vector2(0.76f, 0.84f), Vector2.zero, Vector2.zero, CafePalette.UiPanelDark);
            TMP_Text endTitle  = MakeTmp("EndTitle", endCard.transform, "SHIFT PASSED", 44, CafePalette.ValidMint, TextAlignmentOptions.Center, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.95f));
            TMP_Text endReason = MakeTmp("EndReason", endCard.transform, "", 22, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.08f, 0.67f), new Vector2(0.92f, 0.79f));
            TMP_Text endStats  = MakeTmp("EndStats", endCard.transform, "", 24, CafePalette.AccentAmber, TextAlignmentOptions.Center, new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.65f));
            Button eRestartBtn = MakeButton("EndRestartBtn", endCard.transform, "WORK ANOTHER SHIFT", CafePalette.ValidMint, new Vector2(0.10f, 0.06f), new Vector2(0.48f, 0.18f));
            Button eTitleBtn   = MakeButton("EndTitleBtn", endCard.transform, "TITLE MENU", CafePalette.CounterMahogany, new Vector2(0.52f, 0.06f), new Vector2(0.90f, 0.18f));
            endPanel.SetActive(false);

            // Fullscreen Glitch Flash & State Fade Overlays
            GameObject glitchGo = MakeUiPanel("GlitchFlashOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.85f, 0.15f, 0.2f, 0f));
            Image glitchImg = glitchGo.GetComponent<Image>();
            glitchImg.raycastTarget = false;

            GameObject fadeGo = MakeUiPanel("TransitionFadeOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.12f, 0f));
            Image fadeImg = fadeGo.GetComponent<Image>();
            fadeImg.raycastTarget = false;

            hud.BindAll(
                titleScreen, gameplayHud, idPanel, notesPanel, pausePanel, endPanel,
                titlePrompt, startBtn,
                clockTxt, coinsTxt, repTxt, breachTxt, heldCupTxt,
                patronBanner, speakerTxt, lineTxt, patienceFill,
                promptTxt, stationModeTxt, toastRoot, toastTxt,
                glitchImg, fadeImg,
                gaugeRoot, gaugeLabel, gaugeFill, sweetRect,
                portraitSwatch, outfitSwatch, idFieldsTxt, idSealTxt,
                idServeBtn, idRejectBtn, idCloseBtn,
                notesBody, notesCloseBtn,
                musicSlider, sfxSlider, resumeBtn, pRestartBtn, pTitleBtn,
                endTitle, endReason, endStats, eRestartBtn, eTitleBtn);
        }

        // ─── Primitive & UI Helper Builders ──────────────────────────────────────

        private static Transform MakeEmpty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!withCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeCyl(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            // Strip squashed primitive CapsuleCollider per placeholder-assets floor rule
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeUiPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            return go;
        }

        private static TMP_Text MakeTmp(string name, Transform parent, string content, float fontSize, Color color, TextAlignmentOptions align, Vector2 anchorMin, Vector2 anchorMax, bool withOutline = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_fontAsset != null) tmp.font = _fontAsset;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 2.2f;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            if (withOutline)
            {
                tmp.outlineWidth = 0.16f;
                tmp.outlineColor = CafePalette.UiPanelDark;
            }
            return tmp;
        }

        private static Button MakeButton(string name, Transform parent, string label, Color bgColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject btnGo = MakeUiPanel(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, bgColor);
            var btn = btnGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            btn.colors = cb;

            Color textCol = (bgColor.r + bgColor.g + bgColor.b) > 1.65f ? CafePalette.UiPanelDark : CafePalette.UiTextCream;
            MakeTmp("Label", btnGo.transform, label, 20, textCol, TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), withOutline: false);
            return btn;
        }

        private static Slider MakeSlider(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, float initialVal)
        {
            GameObject root = MakeUiPanel(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, CafePalette.BaseboardTrim);
            GameObject fillArea = MakeUiPanel("FillArea", root.transform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f), Color.clear);
            fillArea.GetComponent<Image>().enabled = false;
            GameObject fill = MakeUiPanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.AccentAmber);
            GameObject handle = MakeUiPanel("Handle", fillArea.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-10f, -4f), new Vector2(10f, 4f), CafePalette.UiTextCream);

            var slider = root.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.value = initialVal;
            return slider;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>();
            list.Add(new EditorBuildSettingsScene(path, true));
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path != path) list.Add(s);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
