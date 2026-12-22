// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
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
        private static TMP_FontAsset _courierFontAsset;
        private static TMP_FontAsset _typewriterFontAsset;
        private static Sprite _whiteSprite;

        [MenuItem("Night Shift/Build NightShiftCafe Scene")]
        public static string BuildFullCafeScene()
        {
            EnsureFolders();
            SavedMatCache.Clear();

            _whiteSprite = EnsureWhiteUiSprite();
            _courierFontAsset = EnsureCustomTmpFont("Assets/Fonts/CourierPrime-Bold.ttf", DataFolder + "/NightShiftCourier_SDF.asset", 72, 7);
            _typewriterFontAsset = EnsureCustomTmpFont("Assets/Fonts/SpecialElite-Regular.ttf", DataFolder + "/NightShiftTypewriter_SDF.asset", 72, 7);

            if (_typewriterFontAsset != null && _courierFontAsset != null && _typewriterFontAsset != _courierFontAsset)
            {
                if (_typewriterFontAsset.fallbackFontAssetTable == null)
                    _typewriterFontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!_typewriterFontAsset.fallbackFontAssetTable.Contains(_courierFontAsset))
                {
                    _typewriterFontAsset.fallbackFontAssetTable.Add(_courierFontAsset);
                    EditorUtility.SetDirty(_typewriterFontAsset);
                    AssetDatabase.SaveAssets();
                }
            }

            SoundBankSO soundBank = EnsureSoundBankAsset();
            DialoguePoolSO dialoguePool = EnsureDialoguePoolAsset();
            VolumeProfile volumeProfile = EnsureVolumeProfileAsset();
            Material skyboxMat = EnsureSkyboxMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // RenderSettings & Horror Lighting story (deep midnight shadows, tight warm counter pools)
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = CafePalette.Hex("#131D30");
            RenderSettings.ambientEquatorColor = CafePalette.Hex("#1A1414");
            RenderSettings.ambientGroundColor = CafePalette.Hex("#0D0A09");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = CafePalette.SkyTopNight;
            RenderSettings.fogDensity = 0.034f;

            // Global URP Post-Processing Volume
            var volGo = new GameObject("Global Volume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = volumeProfile;

            // Dim cold moonlight through front window (leaves corners dark & moody)
            var dirLightGo = new GameObject("Directional Moonlight");
            dirLightGo.transform.rotation = Quaternion.Euler(36f, 212f, 0f);
            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = CafePalette.RainMoonLight;
            dirLight.intensity = 0.34f;
            dirLight.shadows = LightShadows.Soft;
            dirLightGo.AddComponent<UniversalAdditionalLightData>();

            // Build 3D Architecture & Props
            Transform envRoot = new GameObject("CafeEnvironment").transform;
            BuildCafeArchitecture(envRoot, out Light neonLight, out MeshRenderer[] neonRenderers, out Transform[] rainStreaks, out Light streetLamp, out Transform[] steamWisps, out Light flickerPendant, out Light stormLightning, out Transform doorHinge, out Transform shopBell);

            // Passing Midnight Traffic outside the rainy front window
            Transform trafficRoot = MakeEmpty("ExteriorTraffic", envRoot, Vector3.zero);
            Transform nearCar = BuildPassingCarRig(trafficRoot, "PassingSedan_Near", 7.25f, facingPositiveX: true, out MeshRenderer[] nearCarBodies);
            Transform farCar = BuildPassingCarRig(trafficRoot, "PassingSedan_Far", 8.95f, facingPositiveX: false, out MeshRenderer[] farCarBodies);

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
            Transform doorSpawn = MakeEmpty("PatronDoorSpawn", navRoot, new Vector3(-2.15f, 0f, 5.25f));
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
            atmo.Configure(titleCam, orbitPivot, neonLight, neonRenderers, rainStreaks, streetLamp, steamWisps, flickerPendant, stormLightning);

            var traffic = systemsGo.AddComponent<PassingTrafficController>();
            traffic.Configure(nearCar, nearCarBodies, farCar, farCarBodies);

            var doorCtrl = systemsGo.AddComponent<CafeDoorController>();
            doorCtrl.Configure(doorHinge, shopBell, new Vector3(-2.15f, 0f, 4.70f));

            var gameMgr = systemsGo.AddComponent<NightShiftGameManager>();
            GameObject patronFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/NightShift/StylizedPatronBody.fbx");
            gameMgr.ConfigureReferences(
                player, atmo, espressoStation, dripStation, idClipboard,
                doorSpawn, counterSpot, baristaLook, dialoguePool, patronFbx);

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
            if (!AssetDatabase.IsValidFolder("Assets/Fonts"))
                AssetDatabase.CreateFolder("Assets", "Fonts");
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

        private static TMP_FontAsset EnsureCustomTmpFont(string ttfPath, string assetPath, int samplingPointSize, int padding)
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                return EnsureStockTmpFallback();
            }

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null &&
                existing.sourceFontFile == sourceFont &&
                existing.atlasTexture != null &&
                existing.material != null &&
                existing.characterTable != null &&
                existing.characterTable.Count >= 90 &&
                Mathf.Approximately(existing.faceInfo.scale, 1f))
            {
                return existing;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize,
                padding,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024,
                1024);

            if (fontAsset == null)
            {
                return EnsureStockTmpFallback();
            }

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            var fi = fontAsset.faceInfo;
            fi.scale = 1f;
            fontAsset.faceInfo = fi;

            const string charSet = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~•·—–“”‘’…°±çğıöşüÇĞİÖŞÜ";
            fontAsset.TryAddCharacters(charSet, out _);

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            fontAsset.name = baseName;
            AssetDatabase.CreateAsset(fontAsset, assetPath);

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = baseName + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = baseName + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        }

        private static TMP_FontAsset EnsureStockTmpFallback()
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
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.55f);

            if (!profile.TryGet(out Vignette vig))
                vig = profile.Add<Vignette>(true);
            vig.color.Override(CafePalette.SkyTopNight);
            vig.intensity.Override(0.44f);
            vig.smoothness.Override(0.38f);

            if (!profile.TryGet(out ColorAdjustments colAdj))
                colAdj = profile.Add<ColorAdjustments>(true);
            colAdj.postExposure.Override(0.10f);
            colAdj.saturation.Override(-4f);
            colAdj.contrast.Override(14f);

            if (!profile.TryGet(out FilmGrain grain))
                grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.36f);
            grain.response.Override(0.75f);

            if (!profile.TryGet(out ChromaticAberration ca))
                ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.08f);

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

        private static Material GetTexturedArtMat(string keyName, string texturePath)
        {
            if (SavedMatCache.TryGetValue(keyName, out Material cached) && cached != null)
            {
                return cached;
            }

            string path = $"{MatFolder}/Mat_{keyName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Simple Lit") ?? CafePalette.GetToonShader();

            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);

            SavedMatCache[keyName] = mat;
            return mat;
        }

        // ─── 3D Cafe Architecture & Lighting ─────────────────────────────────────

        private static void BuildCafeArchitecture(Transform root, out Light neonLight, out MeshRenderer[] neonRenderers, out Transform[] rainStreaks, out Light streetLamp, out Transform[] steamWisps, out Light flickerPendant, out Light stormLightning, out Transform doorHinge, out Transform shopBell)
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
            // Hinged Café Entrance Door (Left jamb pivot at X = -2.725, swings inward toward -Z)
            doorHinge = MakeEmpty("EntranceDoorHinge", root, new Vector3(-2.725f, 0f, 4.70f));
            Material doorWoodMat = GetSavedMat("CounterMahogany", CafePalette.CounterMahogany);
            Material doorBrassMat = GetSavedMat("MachineBrass", CafePalette.MachineBrass);
            Material doorDarkMat = GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim);
            MakeBox("DoorLowerPanel", doorHinge, new Vector3(0.575f, 0.59f, 0f), new Vector3(1.15f, 1.18f, 0.08f), doorWoodMat, withCollider: false);
            MakeBox("DoorTopRail", doorHinge, new Vector3(0.575f, 2.235f, 0f), new Vector3(1.15f, 0.23f, 0.08f), doorWoodMat, withCollider: false);
            MakeBox("DoorLeftStile", doorHinge, new Vector3(0.085f, 1.65f, 0f), new Vector3(0.17f, 0.94f, 0.08f), doorWoodMat, withCollider: false);
            MakeBox("DoorRightStile", doorHinge, new Vector3(1.065f, 1.65f, 0f), new Vector3(0.17f, 0.94f, 0.08f), doorWoodMat, withCollider: false);
            MakeBox("DoorWindowMullionV", doorHinge, new Vector3(0.575f, 1.65f, 0f), new Vector3(0.03f, 0.94f, 0.04f), doorDarkMat, withCollider: false);
            MakeBox("DoorWindowMullionH", doorHinge, new Vector3(0.575f, 1.65f, 0f), new Vector3(0.81f, 0.03f, 0.04f), doorDarkMat, withCollider: false);
            MakeBox("DoorHandleIn", doorHinge, new Vector3(1.00f, 1.05f, -0.06f), new Vector3(0.05f, 0.24f, 0.05f), doorBrassMat, withCollider: false);
            MakeBox("DoorHandleOut", doorHinge, new Vector3(1.00f, 1.05f, 0.06f), new Vector3(0.05f, 0.24f, 0.05f), doorBrassMat, withCollider: false);
            MakeBox("DoorOpenPlacard", doorHinge, new Vector3(0.575f, 1.48f, -0.03f), new Vector3(0.28f, 0.13f, 0.015f),
                GetSavedMat("CounterTopSlate", CafePalette.CounterTopSlate), withCollider: false);
            MakeWorldTmp("DoorOpenText", doorHinge, new Vector3(0.575f, 1.48f, -0.042f), new Vector2(0.26f, 0.12f),
                "OPEN", 0.72f, CafePalette.NeonCoral, TextAlignmentOptions.Center, useTypewriterFont: true);

            // Brass shop bell above door (#6 Door bell visual)
            shopBell = MakeEmpty("DoorShopBellPivot", root, new Vector3(-1.65f, 2.38f, 4.52f));
            MakeCyl("DoorShopBell", shopBell, new Vector3(0f, -0.10f, 0f), new Vector3(0.11f, 0.08f, 0.11f), doorBrassMat);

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

            // Exterior Midnight Street, Sidewalk Curb, Road Markings, Distant Windows & Streetlamp
            MakeBox("OutsideStreetGround", root, new Vector3(1.0f, -0.12f, 7.8f), new Vector3(36f, 0.1f, 6.8f),
                GetSavedMat("OutsideStreet", CafePalette.OutsideStreet), withCollider: false);
            MakeBox("SidewalkCurbStrip", root, new Vector3(1.0f, -0.02f, 5.95f), new Vector3(24f, 0.10f, 0.40f),
                GetSavedMat("SidewalkCurb", CafePalette.Hex("#1E242E")), withCollider: false);
            Material roadDashMat = GetSavedMat("RoadLaneDash", CafePalette.Hex("#8B7132"));
            for (int d = 0; d < 7; d++)
            {
                MakeBox($"RoadCenterDash_{d}", root, new Vector3(-9.0f + d * 3.2f, -0.065f, 8.10f), new Vector3(1.5f, 0.012f, 0.12f),
                    roadDashMat, withCollider: false);
            }
            MakeBox("OutsideBuildingSilhouette", root, new Vector3(1.5f, 2.4f, 10.8f), new Vector3(26f, 5.2f, 0.5f),
                GetSavedMat("SkyHorizon", CafePalette.SkyHorizonRain), withCollider: false);
            // Distant glowing apartment windows across the rainy street
            Material distantWinMat = GetSavedMat("DistantWinGlow", CafePalette.AccentAmber, 0.65f, CafePalette.AccentAmber);
            MakeBox("DistantWinA", root, new Vector3(-0.6f, 2.2f, 10.52f), new Vector3(0.32f, 0.44f, 0.05f), distantWinMat, false);
            MakeBox("DistantWinB", root, new Vector3(2.8f, 2.6f, 10.52f), new Vector3(0.28f, 0.40f, 0.05f), distantWinMat, false);
            MakeBox("DistantWinC", root, new Vector3(3.5f, 1.7f, 10.52f), new Vector3(0.28f, 0.36f, 0.05f),
                GetSavedMat("DistantCyanGlow", CafePalette.NeonCyan, 0.55f, CafePalette.NeonCyan), false);

            // Exterior Streetlamp casting cool cyan-blue night pool
            Transform lampPost = MakeEmpty("ExteriorStreetLamp", root, new Vector3(3.15f, 0f, 6.25f));
            MakeCyl("LampPole", lampPost, new Vector3(0f, 1.45f, 0f), new Vector3(0.08f, 1.45f, 0.08f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal));
            GameObject lampHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lampHead.name = "StreetLampGlobe";
            lampHead.transform.SetParent(lampPost, false);
            lampHead.transform.localPosition = new Vector3(0f, 2.92f, 0f);
            lampHead.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
            Object.DestroyImmediate(lampHead.GetComponent<Collider>());
            lampHead.GetComponent<MeshRenderer>().sharedMaterial = GetSavedMat("StreetLampGlow", CafePalette.NeonCyan, 1.8f, CafePalette.NeonCyan);
            var slGo = new GameObject("StreetLampLight");
            slGo.transform.SetParent(lampPost, false);
            slGo.transform.localPosition = new Vector3(0f, 2.72f, 0f);
            streetLamp = slGo.AddComponent<Light>();
            streetLamp.type = LightType.Point;
            streetLamp.color = CafePalette.RainMoonLight;
            streetLamp.intensity = 2.1f;
            streetLamp.range = 7.5f;
            slGo.AddComponent<UniversalAdditionalLightData>();

            // Flickering Neon Sign outside window ("24H ESPRESSO") facing street (+Z)
            Transform neonRoot = MakeEmpty("NeonSignRig", root, new Vector3(1.35f, 2.15f, 5.05f));
            MakeBox("NeonBacking", neonRoot, Vector3.zero, new Vector3(2.05f, 0.56f, 0.06f),
                GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), withCollider: false);
            Material neonMat = GetSavedMat("NeonCoralGlow", CafePalette.NeonCoral, 2.0f, CafePalette.NeonCoral);
            var n1 = MakeBox("NeonBarTop", neonRoot, new Vector3(0f, 0.21f, 0.04f), new Vector3(1.88f, 0.04f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            var n2 = MakeBox("NeonBarBot", neonRoot, new Vector3(0f, -0.21f, 0.04f), new Vector3(1.88f, 0.04f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            var n3 = MakeBox("NeonBarLeft", neonRoot, new Vector3(-0.92f, 0f, 0.04f), new Vector3(0.04f, 0.44f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            var n4 = MakeBox("NeonBarRight", neonRoot, new Vector3(0.92f, 0f, 0.04f), new Vector3(0.04f, 0.44f, 0.04f), neonMat, false).GetComponent<MeshRenderer>();
            neonRenderers = new[] { n1, n2, n3, n4 };
            MakeWorldTmp("NeonSignText", neonRoot, new Vector3(0f, 0f, 0.045f), new Vector2(1.78f, 0.36f),
                "24H  ESPRESSO", 2.1f, CafePalette.NeonCoral, TextAlignmentOptions.Center, faceBackward: true, useTypewriterFont: true);

            var neonLightGo = new GameObject("NeonSignLight");
            neonLightGo.transform.SetParent(neonRoot, false);
            neonLightGo.transform.localPosition = new Vector3(0f, 0f, 0.35f);
            neonLight = neonLightGo.AddComponent<Light>();
            neonLight.type = LightType.Point;
            neonLight.color = CafePalette.NeonCoral;
            neonLight.range = 7.0f;
            neonLight.intensity = 3.2f;
            neonLightGo.AddComponent<UniversalAdditionalLightData>();

            // Cozy Warm String Bulbs along interior front window header
            Material fairyMat = GetSavedMat("WarmBulbGlow", CafePalette.WarmLampLight, 2.2f, CafePalette.WarmLampLight);
            for (int f = 0; f < 9; f++)
            {
                float fx = -0.6f + f * 0.48f;
                float sag = Mathf.Sin((f / 8f) * Mathf.PI) * 0.14f;
                GameObject fb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fb.name = $"WindowFairyBulb_{f}";
                fb.transform.SetParent(root, false);
                fb.transform.localPosition = new Vector3(fx, 2.52f - sag, 4.46f);
                fb.transform.localScale = new Vector3(0.055f, 0.055f, 0.055f);
                Object.DestroyImmediate(fb.GetComponent<Collider>());
                fb.GetComponent<MeshRenderer>().sharedMaterial = fairyMat;
            }

            // Falling Rain Streaks outside window (42 drops)
            Transform rainRoot = MakeEmpty("ExteriorRainStreaks", root, new Vector3(1.35f, 0f, 5.25f));
            Material rainMat = GetSavedMat("RainStreak", CafePalette.RainStreak, 0.5f, CafePalette.RainStreak);
            var streaksList = new List<Transform>();
            for (int r = 0; r < 42; r++)
            {
                float rx = -2.05f + (r % 14) * 0.31f + ((r % 2) * 0.07f);
                float ry = 0.15f + (r * 0.37f) % 3.1f;
                float rz = (r % 4) * 0.20f;
                GameObject drop = MakeBox($"RainDrop_{r}", rainRoot, new Vector3(rx, ry, rz),
                    new Vector3(0.014f, 0.24f, 0.014f), rainMat, withCollider: false);
                streaksList.Add(drop.transform);
            }
            rainStreaks = streaksList.ToArray();

            // Single Unified Beveled U-Shaped Bar Counter (Blender FBX) + 3 clean U-footprint colliders
            if (InstantiateBlenderModel("BarCounter.fbx", "UnifiedBarCounter", root, Vector3.zero, Quaternion.identity, Vector3.one) == null)
            {
                MakeBox("MainCounterBase", root, new Vector3(0f, 0.49f, 0.22f), new Vector3(5.6f, 0.98f, 0.76f),
                    GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: false);
                MakeBox("MainCounterTop", root, new Vector3(0f, 1.00f, 0.22f), new Vector3(5.75f, 0.06f, 0.86f),
                    GetSavedMat("CounterTopSlate", CafePalette.CounterTopSlate), withCollider: false);
            }
            Transform barColRoot = MakeEmpty("BarCounterColliders", root, Vector3.zero);
            MakeColliderBox("CounterColFront", barColRoot, new Vector3(0f, 0.515f, 0.225f), new Vector3(5.72f, 1.03f, 0.87f));
            MakeColliderBox("CounterColLeftWing", barColRoot, new Vector3(-2.495f, 0.515f, -1.63f), new Vector3(0.73f, 1.03f, 2.84f));
            MakeColliderBox("CounterColRightWing", barColRoot, new Vector3(2.495f, 0.515f, -1.63f), new Vector3(0.73f, 1.03f, 2.84f));

            // Back Bar Props: Refrigerator (#2 Fridge hum visual), Shelves, Ceramic Mugs & Chalkboard Menu
            MakeBox("CafeFridge", root, new Vector3(-1.60f, 0.95f, -2.68f), new Vector3(0.96f, 1.90f, 0.72f),
                GetSavedMat("MachineSteel", CafePalette.MachineSteel), withCollider: true);
            MakeBox("CafeFridgeHandle", root, new Vector3(-1.24f, 1.05f, -2.29f), new Vector3(0.05f, 0.55f, 0.06f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass), withCollider: false);

            MakeBox("MenuChalkboardFrame", root, new Vector3(0.15f, 2.05f, -3.06f), new Vector3(2.3f, 1.05f, 0.06f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: false);
            MakeBox("MenuChalkboardSlate", root, new Vector3(0.15f, 2.05f, -3.02f), new Vector3(2.12f, 0.88f, 0.04f),
                GetSavedMat("CounterTopSlate", CafePalette.CounterTopSlate), withCollider: false);
            MakeWorldTmp("ChalkboardMenuText", root, new Vector3(0.15f, 2.05f, -2.99f), new Vector2(1.96f, 0.78f),
                "CROSSROADS NIGHT MENU\nEspresso ............ 25c\nCappuccino .......... 35c\nBlack Midnight Drip . 20c\nReject Mimic ........ +15c",
                1.15f, CafePalette.UiTextCream, TextAlignmentOptions.Center, faceBackward: true, useTypewriterFont: true);

            // Cozy Counter & Lobby Props: Stacked Ceramic Mugs, Tip Jar, Coffee Bean Bag, Potted Plant & Steam Wisps
            MakeCyl("CupStack_0", root, new Vector3(-1.12f, 1.63f, 0.26f), new Vector3(0.10f, 0.055f, 0.10f), GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            MakeCyl("CupStack_1", root, new Vector3(-1.12f, 1.73f, 0.26f), new Vector3(0.10f, 0.055f, 0.10f), GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            MakeCyl("CupStack_2", root, new Vector3(-0.98f, 1.63f, 0.26f), new Vector3(0.10f, 0.055f, 0.10f), GetSavedMat("MachineCrimson", CafePalette.MachineCrimson));
            MakeCyl("TipJarGlass", root, new Vector3(-0.46f, 1.11f, 0.20f), new Vector3(0.11f, 0.08f, 0.11f), GetSavedMat("MachineSteel", CafePalette.MachineSteel));
            MakeCyl("TipJarCoins", root, new Vector3(-0.46f, 1.06f, 0.20f), new Vector3(0.08f, 0.02f, 0.08f), GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            MakeBox("BeanSackA", root, new Vector3(-2.49f, 1.21f, -0.85f), new Vector3(0.32f, 0.36f, 0.24f), GetSavedMat("CorkboardTan", CafePalette.CorkboardTan), false);

            // Potted Café Plant near window
            Transform plant = MakeEmpty("CafePottedPlant", root, new Vector3(3.25f, 0f, 4.05f));
            MakeCyl("PlantPot", plant, new Vector3(0f, 0.22f, 0f), new Vector3(0.32f, 0.22f, 0.32f), GetSavedMat("OutfitTerracotta", CafePalette.OutfitTerracotta));
            MakeCyl("PlantLeafA", plant, new Vector3(-0.06f, 0.56f, 0.04f), new Vector3(0.12f, 0.26f, 0.12f), GetSavedMat("OutfitSage", CafePalette.OutfitSage));
            MakeCyl("PlantLeafB", plant, new Vector3(0.08f, 0.62f, -0.04f), new Vector3(0.11f, 0.30f, 0.11f), GetSavedMat("ValidMint", CafePalette.ValidMint));
            MakeCyl("PlantLeafC", plant, new Vector3(0f, 0.50f, -0.08f), new Vector3(0.12f, 0.22f, 0.12f), GetSavedMat("OutfitSage", CafePalette.OutfitSage));

            // Ambient Steam Wisps rising gently above machines
            Transform steamAnchorEsp = MakeEmpty("EspressoAmbientSteam", root, new Vector3(-1.31f, 1.62f, 0.14f));
            Transform steamAnchorDrip = MakeEmpty("DripAmbientSteam", root, new Vector3(1.78f, 1.56f, 0.16f));
            GameObject w1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            w1.name = "SteamWisp_1";
            w1.transform.SetParent(steamAnchorEsp, false);
            Object.DestroyImmediate(w1.GetComponent<Collider>());
            w1.GetComponent<MeshRenderer>().sharedMaterial = GetSavedMat("SteamedMilk", CafePalette.SteamedMilk);
            GameObject w2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            w2.name = "SteamWisp_2";
            w2.transform.SetParent(steamAnchorDrip, false);
            Object.DestroyImmediate(w2.GetComponent<Collider>());
            w2.GetComponent<MeshRenderer>().sharedMaterial = GetSavedMat("SteamedMilk", CafePalette.SteamedMilk);
            steamWisps = new[] { w1.transform, w2.transform };

            MakeBox("BackBarShelf", root, new Vector3(1.85f, 1.55f, -2.85f), new Vector3(1.4f, 0.06f, 0.36f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: false);
            for (int m = 0; m < 4; m++)
            {
                MakeCyl($"ShelfJar_{m}", root, new Vector3(1.38f + m * 0.30f, 1.70f, -2.85f), new Vector3(0.13f, 0.11f, 0.13f),
                    GetSavedMat(m % 2 == 0 ? "CeramicCream" : "MachineCrimson", m % 2 == 0 ? CafePalette.CeramicCream : CafePalette.MachineCrimson));
            }

            // Cozy Lobby Bistro Table & Chairs (Blender FBX) near rainy window
            if (InstantiateBlenderModel("CafeBistroSet.fbx", "LobbyBistroSet", root, new Vector3(2.45f, 0f, 2.85f), Quaternion.identity, Vector3.one) == null)
            {
                MakeCyl("LobbyTableTop", root, new Vector3(2.45f, 0.74f, 2.85f), new Vector3(0.95f, 0.04f, 0.95f),
                    GetSavedMat("CounterMahogany", CafePalette.CounterMahogany));
                MakeCyl("LobbyTableLeg", root, new Vector3(2.45f, 0.36f, 2.85f), new Vector3(0.10f, 0.36f, 0.10f),
                    GetSavedMat("MachineDark", CafePalette.MachineDarkMetal));
            }

            // Warm Vintage Table Lamp & Accents on Bistro Tabletop (exact top Y = 0.72)
            Transform lampAnchor = MakeEmpty("BistroTableLamp", root, new Vector3(2.45f, 0.72f, 2.85f));
            if (InstantiateBlenderModel("TableLamp.fbx", "TableLampModel", lampAnchor, Vector3.zero, Quaternion.identity, Vector3.one) == null)
            {
                MakeCyl("LampBaseFallback", lampAnchor, new Vector3(0f, 0.02f, 0f), new Vector3(0.13f, 0.02f, 0.13f), GetSavedMat("MachineBrass", CafePalette.MachineBrass));
                MakeCyl("LampStemFallback", lampAnchor, new Vector3(0f, 0.12f, 0f), new Vector3(0.025f, 0.10f, 0.025f), GetSavedMat("MachineBrass", CafePalette.MachineBrass));
                MakeCyl("LampShadeFallback", lampAnchor, new Vector3(0f, 0.24f, 0f), new Vector3(0.20f, 0.08f, 0.20f), GetSavedMat("TableLampShadeGlow", CafePalette.NotePaperWarm, 0.72f, CafePalette.WarmLampLight));
            }
            var tableLampLightGo = new GameObject("TableLampLight");
            tableLampLightGo.transform.SetParent(lampAnchor, false);
            tableLampLightGo.transform.localPosition = new Vector3(0f, 0.23f, 0f);
            var tableLight = tableLampLightGo.AddComponent<Light>();
            tableLight.type = LightType.Point;
            tableLight.color = CafePalette.WarmLampLight;
            tableLight.intensity = 3.0f;
            tableLight.range = 3.6f;
            tableLight.shadows = LightShadows.None;
            tableLampLightGo.AddComponent<UniversalAdditionalLightData>();

            // Small vintage book + espresso saucer on bistro table beside the lamp
            GameObject tableBook = MakeBox("BistroTableBook", root, new Vector3(2.28f, 0.735f, 2.74f), new Vector3(0.18f, 0.03f, 0.13f),
                GetSavedMat("OutfitTerracotta", CafePalette.OutfitTerracotta), withCollider: false);
            tableBook.transform.localRotation = Quaternion.Euler(0f, 24f, 0f);
            MakeCyl("BistroSaucer", root, new Vector3(2.60f, 0.725f, 2.94f), new Vector3(0.13f, 0.008f, 0.13f),
                GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            MakeCyl("BistroCup", root, new Vector3(2.60f, 0.76f, 2.94f), new Vector3(0.075f, 0.032f, 0.075f),
                GetSavedMat("CeramicCream", CafePalette.CeramicCream));

            // Framed Wall Portraits & Light Cozy Lobby Decor
            BuildFramedPainting(root, "RightWallPortrait", new Vector3(3.82f, 1.78f, 2.85f), Quaternion.Euler(0f, 90f, 0f),
                0.84f, 1.08f, "PortraitFounderArt", "Assets/Textures/NightShift/CafePortrait.png", withPictureLight: true);
            BuildFramedPainting(root, "LeftWallPainting", new Vector3(-3.82f, 1.72f, 2.15f), Quaternion.Euler(0f, -90f, 0f),
                0.72f, 0.56f, "StillLifeMokaArt", "Assets/Textures/NightShift/CafeStillLife.png", withPictureLight: false);

            // Right-Wall Floating Decor Shelf with books, mug & mini succulent
            Transform decorShelf = MakeEmpty("RightWallDecorShelf", root, new Vector3(3.73f, 1.46f, 1.25f));
            MakeBox("DecorShelfPlank", decorShelf, Vector3.zero, new Vector3(0.22f, 0.04f, 0.85f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: false);
            MakeBox("ShelfBookA", decorShelf, new Vector3(0.01f, 0.12f, -0.22f), new Vector3(0.14f, 0.20f, 0.045f),
                GetSavedMat("OutfitTrench", CafePalette.OutfitTrench), withCollider: false);
            MakeBox("ShelfBookB", decorShelf, new Vector3(0.01f, 0.11f, -0.17f), new Vector3(0.14f, 0.18f, 0.042f),
                GetSavedMat("MachineCrimson", CafePalette.MachineCrimson), withCollider: false);
            GameObject bookC = MakeBox("ShelfBookC", decorShelf, new Vector3(0.01f, 0.105f, -0.105f), new Vector3(0.13f, 0.18f, 0.040f),
                GetSavedMat("OutfitSage", CafePalette.OutfitSage), withCollider: false);
            bookC.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            MakeCyl("ShelfMug", decorShelf, new Vector3(0f, 0.075f, 0.10f), new Vector3(0.09f, 0.055f, 0.09f),
                GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            MakeCyl("ShelfMiniPot", decorShelf, new Vector3(0f, 0.06f, 0.28f), new Vector3(0.09f, 0.04f, 0.09f),
                GetSavedMat("OutfitTerracotta", CafePalette.OutfitTerracotta));
            MakeCyl("ShelfSucculent", decorShelf, new Vector3(0f, 0.11f, 0.28f), new Vector3(0.08f, 0.03f, 0.08f),
                GetSavedMat("ValidMint", CafePalette.ValidMint));

            // Vintage Brass Wall Clock on FrontCenterColumn (facing -Z into café)
            Transform wallClock = MakeEmpty("LobbyWallClock", root, new Vector3(-1.15f, 2.16f, 4.51f));
            GameObject clockRim = MakeCyl("ClockBrassRim", wallClock, Vector3.zero, new Vector3(0.42f, 0.03f, 0.42f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            clockRim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject clockFace = MakeCyl("ClockFace", wallClock, new Vector3(0f, 0f, -0.022f), new Vector3(0.35f, 0.01f, 0.35f),
                GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            clockFace.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            for (int h = 0; h < 12; h++)
            {
                float angDeg = h * 30f;
                float rad = angDeg * Mathf.Deg2Rad;
                bool major = (h % 3 == 0);
                Vector3 tickPos = new Vector3(Mathf.Sin(rad) * 0.145f, Mathf.Cos(rad) * 0.145f, -0.032f);
                GameObject tick = MakeBox($"ClockTick_{h}", wallClock, tickPos,
                    new Vector3(major ? 0.012f : 0.007f, major ? 0.028f : 0.016f, 0.006f),
                    GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), withCollider: false);
                tick.transform.localRotation = Quaternion.Euler(0f, 0f, -angDeg);
            }

            Transform hourPivot = MakeEmpty("HourHandPivot", wallClock, new Vector3(0f, 0f, -0.035f));
            MakeBox("ClockHandHour", hourPivot, new Vector3(0f, 0.045f, 0f), new Vector3(0.018f, 0.095f, 0.010f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), withCollider: false);
            hourPivot.localRotation = Quaternion.Euler(0f, 0f, -180f);

            Transform minPivot = MakeEmpty("MinuteHandPivot", wallClock, new Vector3(0f, 0f, -0.039f));
            MakeBox("ClockHandMin", minPivot, new Vector3(0f, 0.062f, 0f), new Vector3(0.013f, 0.130f, 0.010f),
                GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim), withCollider: false);

            Transform secPivot = MakeEmpty("SecondHandPivot", wallClock, new Vector3(0f, 0f, -0.043f));
            MakeBox("ClockHandSec", secPivot, new Vector3(0f, 0.056f, 0f), new Vector3(0.006f, 0.145f, 0.008f),
                GetSavedMat("MachineCrimson", CafePalette.MachineCrimson), withCollider: false);

            GameObject centerPin = MakeCyl("ClockCenterPin", wallClock, new Vector3(0f, 0f, -0.045f), new Vector3(0.026f, 0.008f, 0.026f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            centerPin.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var clockComp = wallClock.gameObject.AddComponent<CafeWallClock>();
            clockComp.Configure(hourPivot, minPivot, secPivot);

            // Focused Spot Pendant Lamps + warm counter bar fill (classic horror chiaroscuro: bright warm counter, dark eerie corners!)
            BuildPendantLamp(root, "PendantLeft", new Vector3(-1.35f, 2.45f, 0.20f), 11.5f, 6.5f);
            flickerPendant = BuildPendantLamp(root, "PendantCenter", new Vector3(0.05f, 2.45f, 0.55f), 12.5f, 6.8f);
            BuildPendantLamp(root, "PendantRight", new Vector3(1.65f, 2.45f, 0.20f), 11.0f, 6.5f);
            BuildPendantLamp(root, "PendantBackBar", new Vector3(0f, 2.65f, -1.85f), 6.5f, 5.5f);

            // Warm counter face & machine pools so vertical fronts read clearly against the dark haunted lobby
            var fillGo = new GameObject("CounterPatronFillLight");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.localPosition = new Vector3(0f, 1.78f, 0.56f);
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = CafePalette.WarmLampLight;
            fillLight.intensity = 3.8f;
            fillLight.range = 4.2f;
            fillGo.AddComponent<UniversalAdditionalLightData>();

            var barFillL = new GameObject("CounterMachineLightL");
            barFillL.transform.SetParent(root, false);
            barFillL.transform.localPosition = new Vector3(-1.35f, 1.72f, -0.45f);
            var bLightL = barFillL.AddComponent<Light>();
            bLightL.type = LightType.Point;
            bLightL.color = CafePalette.WarmLampLight;
            bLightL.intensity = 3.4f;
            bLightL.range = 3.8f;
            barFillL.AddComponent<UniversalAdditionalLightData>();

            var barFillR = new GameObject("CounterMachineLightR");
            barFillR.transform.SetParent(root, false);
            barFillR.transform.localPosition = new Vector3(1.45f, 1.72f, -0.45f);
            var bLightR = barFillR.AddComponent<Light>();
            bLightR.type = LightType.Point;
            bLightR.color = CafePalette.WarmLampLight;
            bLightR.intensity = 3.2f;
            bLightR.range = 3.8f;
            barFillR.AddComponent<UniversalAdditionalLightData>();

            // Exterior distant storm lightning directional flash (normally 0, flashes during storm)
            var stormGo = new GameObject("StormLightningFlash");
            stormGo.transform.SetParent(root, false);
            stormGo.transform.localPosition = new Vector3(1.2f, 2.8f, 6.8f);
            stormLightning = stormGo.AddComponent<Light>();
            stormLightning.type = LightType.Point;
            stormLightning.color = CafePalette.NeonCyan;
            stormLightning.intensity = 0f;
            stormLightning.range = 14f;
            stormGo.AddComponent<UniversalAdditionalLightData>();
        }

        private static Light BuildPendantLamp(Transform parent, string lampName, Vector3 bulbPos, float intensity, float range)
        {
            Transform lamp = MakeEmpty(lampName, parent, bulbPos);
            if (InstantiateBlenderModel("PendantLampShade.fbx", "BlenderPendantShade", lamp, Vector3.zero, Quaternion.identity, Vector3.one) == null)
            {
                MakeCyl("Cord", lamp, new Vector3(0f, 0.45f, 0f), new Vector3(0.02f, 0.45f, 0.02f),
                    GetSavedMat("MachineDark", CafePalette.MachineDarkMetal));
                MakeCyl("Shade", lamp, new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.10f, 0.36f),
                    GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            }
            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "WarmBulb";
            bulb.transform.SetParent(lamp, false);
            bulb.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            bulb.transform.localScale = new Vector3(0.13f, 0.13f, 0.13f);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.GetComponent<MeshRenderer>().sharedMaterial = GetSavedMat("WarmBulbGlow", CafePalette.WarmLampLight, 2.4f, CafePalette.WarmLampLight);

            var lGo = new GameObject("WarmSpotLight");
            lGo.transform.SetParent(lamp, false);
            lGo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var light = lGo.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 96f;
            light.innerSpotAngle = 44f;
            light.color = CafePalette.WarmLampLight;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            lGo.AddComponent<UniversalAdditionalLightData>();
            return light;
        }

        // ─── Interactive Counter Stations ────────────────────────────────────────

        private static EspressoMachineStation BuildEspressoStation(Transform parent, out StationFocusNode focusNode)
        {
            Transform root = MakeEmpty("EspressoStation", parent, new Vector3(-1.35f, 1.03f, 0.18f));
            var station = root.gameObject.AddComponent<EspressoMachineStation>();

            // Detailed Blender FBX Espresso Machine (with gauges, brass rails, portafilter, steam wand & grinder)
            bool hasBlenderEspresso = InstantiateBlenderModel("EspressoMachine.fbx", "BlenderEspressoMachine", root, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), Vector3.one) != null;
            if (!hasBlenderEspresso)
            {
                MakeBox("MachineBodyBack", root, new Vector3(0.08f, 0.26f, 0.12f), new Vector3(0.72f, 0.52f, 0.28f),
                    GetSavedMat("MachineCrimson", CafePalette.MachineCrimson), withCollider: false);
                MakeBox("MachineTopWarmTray", root, new Vector3(0.08f, 0.54f, 0.08f), new Vector3(0.74f, 0.04f, 0.38f),
                    GetSavedMat("MachineSteel", CafePalette.MachineSteel), withCollider: false);
                MakeBox("DripTrayBase", root, new Vector3(0.08f, 0.03f, -0.08f), new Vector3(0.72f, 0.06f, 0.26f),
                    GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), withCollider: false);
            }

            var statusLed = MakeBox("StatusLED", root, new Vector3(0.06f, 0.49f, -0.16f), new Vector3(0.14f, 0.025f, 0.025f),
                GetSavedMat("AccentAmberGlow", CafePalette.AccentAmber, 1.4f), withCollider: false).GetComponent<MeshRenderer>();

            // 1. Left Module: Grinder & Tamper hitbox + animated grounds/tamper
            Transform grinderMod = MakeEmpty("GrinderAndTamperModule", root, new Vector3(-0.45f, 0f, -0.02f));
            var grinderCol = grinderMod.gameObject.AddComponent<BoxCollider>();
            grinderCol.center = new Vector3(0f, 0.26f, 0f);
            grinderCol.size = new Vector3(0.28f, 0.54f, 0.36f);
            var grinderPart = grinderMod.gameObject.AddComponent<EspressoMachinePart>();
            grinderPart.Station = station;
            grinderPart.PartType = EspressoPartType.GrinderAndTamper;

            GameObject groundsVis = MakeCyl("PortafilterGrounds", grinderMod, new Vector3(0f, 0.12f, -0.07f), new Vector3(0.10f, 0.02f, 0.10f),
                GetSavedMat("EspressoLiquid", CafePalette.EspressoLiquid));
            Transform tamperVis = MakeCyl("TamperPress", grinderMod, new Vector3(0f, 0.22f, -0.07f), new Vector3(0.085f, 0.045f, 0.085f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass)).transform;

            // 2. Center Module: Brew Group & Cup Tray hitbox + animated stream/mug
            Transform brewMod = MakeEmpty("BrewGroupModule", root, new Vector3(0.04f, 0f, -0.10f));
            var brewCol = brewMod.gameObject.AddComponent<BoxCollider>();
            brewCol.center = new Vector3(0f, 0.24f, 0f);
            brewCol.size = new Vector3(0.36f, 0.50f, 0.38f);
            var brewPart = brewMod.gameObject.AddComponent<EspressoMachinePart>();
            brewPart.Station = station;
            brewPart.PartType = EspressoPartType.BrewGroupAndCup;

            GameObject streamVis = MakeCyl("EspressoPourStream", brewMod, new Vector3(0f, 0.19f, 0f), new Vector3(0.022f, 0.10f, 0.022f),
                GetSavedMat("CremaGold", CafePalette.CremaGold));

            GameObject trayCup = InstantiateBlenderModel("CeramicMug.fbx", "TrayCeramicCup", brewMod, new Vector3(0f, 0.068f, 0f), Quaternion.identity, Vector3.one)
                ?? MakeCyl("TrayCeramicCup", brewMod, new Vector3(0f, 0.11f, 0f), new Vector3(0.11f, 0.06f, 0.11f), GetSavedMat("CeramicCream", CafePalette.CeramicCream));
            MeshRenderer trayLiq = MakeCyl("TrayCupLiquid", trayCup.transform, new Vector3(0f, 0.095f, 0f), new Vector3(0.082f, 0.014f, 0.082f),
                GetSavedMat("CremaGold", CafePalette.CremaGold)).GetComponent<MeshRenderer>();
            GameObject trayFoam = MakeCyl("TrayCupFoam", trayCup.transform, new Vector3(0f, 0.108f, 0f), new Vector3(0.086f, 0.014f, 0.086f),
                GetSavedMat("SteamedMilk", CafePalette.SteamedMilk));

            // 3. Right Module: Milk Steam Wand hitbox + animated steam cloud
            Transform steamMod = MakeEmpty("SteamWandModule", root, new Vector3(0.34f, 0f, -0.10f));
            var steamCol = steamMod.gameObject.AddComponent<BoxCollider>();
            steamCol.center = new Vector3(0f, 0.24f, 0f);
            steamCol.size = new Vector3(0.28f, 0.48f, 0.36f);
            var steamPart = steamMod.gameObject.AddComponent<EspressoMachinePart>();
            steamPart.Station = station;
            steamPart.PartType = EspressoPartType.MilkSteamWand;

            GameObject steamCloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            steamCloud.name = "SteamCloud";
            steamCloud.transform.SetParent(steamMod, false);
            steamCloud.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            steamCloud.transform.localScale = new Vector3(0.15f, 0.13f, 0.15f);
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
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.15f, 0f);
            col.size = new Vector3(0.62f, 0.34f, 0.50f);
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
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.16f, 0f);
            col.size = new Vector3(0.50f, 0.36f, 0.52f);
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
            alarmCol.isTrigger = true;
            alarmCol.center = new Vector3(0f, 0.16f, 0f);
            alarmCol.size = new Vector3(0.38f, 0.36f, 0.38f);
            alarmRoot.gameObject.AddComponent<SecurityAlarmButtonInteractable>();

            if (InstantiateBlenderModel("SecurityAlarmBox.fbx", "BlenderAlarmBox", alarmRoot, Vector3.zero, Quaternion.identity, Vector3.one) == null)
            {
                MakeBox("AlarmBase", alarmRoot, new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.04f, 0.18f),
                    GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
                MakeCyl("AlarmRedMushroom", alarmRoot, new Vector3(0f, 0.065f, 0f), new Vector3(0.13f, 0.035f, 0.13f),
                    GetSavedMat("AlertCrimsonGlow", CafePalette.AlertCrimson, 0.8f));
            }

            focusNode = root.gameObject.AddComponent<StationFocusNode>();
            focusNode.StationName = "3: ID Clipboard & Alarm";
            Transform camAnchor = MakeEmpty("FocusCamAnchor", root, new Vector3(0.20f, 0.62f, -0.78f));
            camAnchor.LookAt(root.TransformPoint(new Vector3(0.20f, 0.12f, 0.05f)));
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

            if (InstantiateBlenderModel("MidnightDripBrewer.fbx", "BlenderDripBrewer", root, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), Vector3.one) == null)
            {
                MakeBox("DripBase", root, new Vector3(0f, 0.025f, 0f), new Vector3(0.36f, 0.05f, 0.34f),
                    GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
                MakeBox("DripBackTower", root, new Vector3(0f, 0.26f, 0.11f), new Vector3(0.26f, 0.48f, 0.12f),
                    GetSavedMat("MachineDark", CafePalette.MachineDarkMetal), false);
                MakeCyl("FilterCone", root, new Vector3(0f, 0.36f, -0.02f), new Vector3(0.18f, 0.07f, 0.18f),
                    GetSavedMat("MachineBrass", CafePalette.MachineBrass));
            }
            var led = MakeBox("DripLed", root, new Vector3(0f, 0.45f, -0.14f), new Vector3(0.12f, 0.025f, 0.025f),
                GetSavedMat("AccentAmberGlow", CafePalette.AccentAmber, 1.3f), false).GetComponent<MeshRenderer>();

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
            Transform root = MakeEmpty("ManagementCorkboard", parent, new Vector3(2.49f, 1.50f, -0.95f));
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
            cam.nearClipPlane = 0.03f;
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

        /// <summary>
        /// Rebuilds ONLY the HUD canvas in the open scene (keeps every hand-placed object). Use after HUD layout changes.
        /// </summary>
        [MenuItem("Night Shift/Rebuild HUD Canvas Only")]
        public static void RebuildHudCanvasOnly()
        {
            _whiteSprite = EnsureWhiteUiSprite();
            _courierFontAsset = EnsureCustomTmpFont("Assets/Fonts/CourierPrime-Bold.ttf", DataFolder + "/NightShiftCourier_SDF.asset", 72, 7);
            _typewriterFontAsset = EnsureCustomTmpFont("Assets/Fonts/SpecialElite-Regular.ttf", DataFolder + "/NightShiftTypewriter_SDF.asset", 72, 7);

            GameObject old = GameObject.Find("NightShiftCanvas");
            if (old != null) Undo.DestroyObjectImmediate(old);

            BuildHudCanvas();

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[NightShift] HUD canvas rebuilt and scene saved.");
        }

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

            // 1. Gameplay HUD Root (Minimal Horror-Cafe Floating HUD)
            GameObject gameplayHud = MakeUiPanel("GameplayHUD", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            gameplayHud.GetComponent<Image>().enabled = false;

            // Top-Left Status Strip: CLOCK | COINS | REP | BREACH in one aligned row
            GameObject topBar = MakeUiPanel("TopStatusCard", gameplayHud.transform,
                new Vector2(0.02f, 0.925f), new Vector2(0.34f, 0.975f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.05f, 0.65f));
            TMP_Text clockTxt  = MakeTmp("ClockText", topBar.transform, "18:00", 24, CafePalette.AccentAmber, TextAlignmentOptions.MidlineLeft, new Vector2(0.03f, 0f), new Vector2(0.24f, 1f), useTypewriterFont: true);
            MakeUiPanel("TopDivider1", topBar.transform, new Vector2(0.25f, 0.2f), new Vector2(0.253f, 0.8f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.12f));
            TMP_Text coinsTxt  = MakeTmp("CoinsText", topBar.transform, "0 / 250c", 18, CafePalette.UiTextCream, TextAlignmentOptions.Midline, new Vector2(0.26f, 0f), new Vector2(0.52f, 1f), useTypewriterFont: true);
            MakeUiPanel("TopDivider2", topBar.transform, new Vector2(0.53f, 0.2f), new Vector2(0.533f, 0.8f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.12f));
            TMP_Text repTxt    = MakeTmp("RepText", topBar.transform, "REP 5/5", 15, CafePalette.UiTextMuted, TextAlignmentOptions.Midline, new Vector2(0.54f, 0f), new Vector2(0.75f, 1f));
            MakeUiPanel("TopDivider3", topBar.transform, new Vector2(0.76f, 0.2f), new Vector2(0.763f, 0.8f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.12f));
            TMP_Text breachTxt = MakeTmp("BreachText", topBar.transform, "BREACH 0/3", 15, CafePalette.UiTextMuted, TextAlignmentOptions.Midline, new Vector2(0.77f, 0f), new Vector2(0.99f, 1f));

            // Top-Right Held-Cup Chip (hidden when empty)
            GameObject heldCupPill = MakeUiPanel("HeldCupPill", gameplayHud.transform,
                new Vector2(0.78f, 0.93f), new Vector2(0.98f, 0.975f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.05f, 0.65f));
            TMP_Text heldCupTxt = MakeTmp("HeldCupText", heldCupPill.transform, "ESPRESSO", 17, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            heldCupPill.SetActive(false);

            // Top-Center Minimal Toast
            GameObject toastRoot = MakeUiPanel("FeedbackToast", gameplayHud.transform,
                new Vector2(0.33f, 0.93f), new Vector2(0.67f, 0.975f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.05f, 0.72f));
            TMP_Text toastTxt = MakeTmp("ToastText", toastRoot.transform, "", 18, CafePalette.ValidMint, TextAlignmentOptions.Center, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f), useTypewriterFont: true);
            toastRoot.SetActive(false);

            // Bottom-Center Cinematic Subtitle Banner
            GameObject patronBanner = MakeUiPanel("PatronOrderBanner", gameplayHud.transform,
                new Vector2(0.25f, 0.03f), new Vector2(0.75f, 0.125f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.05f, 0.64f));
            TMP_Text speakerTxt = MakeTmp("SpeakerText", patronBanner.transform, "ELENA VANCE  •  ESPRESSO", 18, CafePalette.AccentAmber, TextAlignmentOptions.MidlineLeft, new Vector2(0.03f, 0.56f), new Vector2(0.97f, 0.94f), useTypewriterFont: true);
            TMP_Text lineTxt    = MakeTmp("DialogueLine", patronBanner.transform, "\"One Espresso, please.\"", 18, CafePalette.UiTextCream, TextAlignmentOptions.MidlineLeft, new Vector2(0.03f, 0.10f), new Vector2(0.97f, 0.56f));
            GameObject patBg    = MakeUiPanel("PatienceBarBg", patronBanner.transform, Vector2.zero, new Vector2(1f, 0.06f), Vector2.zero, Vector2.zero, CafePalette.BaseboardTrim);
            GameObject patFillGo = MakeUiPanel("PatienceBarFill", patBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.ValidMint);
            Image patienceFill  = patFillGo.GetComponent<Image>();
            patienceFill.type = Image.Type.Filled;
            patienceFill.fillMethod = Image.FillMethod.Horizontal;
            patienceFill.fillAmount = 1f;

            // Ultra-Slim Brewing Gauge (above crosshair)
            GameObject gaugeRoot = MakeUiPanel("BrewingGauge", gameplayHud.transform,
                new Vector2(0.40f, 0.54f), new Vector2(0.60f, 0.595f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.06f, 0.78f));
            TMP_Text gaugeLabel = MakeTmp("GaugeLabel", gaugeRoot.transform, "SHOT", 16, CafePalette.AccentAmber, TextAlignmentOptions.Center, new Vector2(0.04f, 0.48f), new Vector2(0.96f, 0.96f), useTypewriterFont: true);
            GameObject gaugeTrack = MakeUiPanel("GaugeTrack", gaugeRoot.transform, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.42f), Vector2.zero, Vector2.zero, CafePalette.BaseboardTrim);
            GameObject sweetGo = MakeUiPanel("SweetSpotZone", gaugeTrack.transform, new Vector2(0.62f, 0f), new Vector2(0.88f, 1f), Vector2.zero, Vector2.zero, new Color(CafePalette.ValidMint.r, CafePalette.ValidMint.g, CafePalette.ValidMint.b, 0.38f));
            RectTransform sweetRect = sweetGo.GetComponent<RectTransform>();
            GameObject gFillGo = MakeUiPanel("GaugeFill", gaugeTrack.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.AccentAmber);
            Image gaugeFill = gFillGo.GetComponent<Image>();
            gaugeFill.type = Image.Type.Filled;
            gaugeFill.fillMethod = Image.FillMethod.Horizontal;
            gaugeFill.fillAmount = 0.5f;
            gaugeRoot.SetActive(false);

            // Subtle Dot Reticle & Floating Hover Text (hidden when not hovering)
            GameObject reticleGo = MakeUiPanel("CenterReticle", gameplayHud.transform, new Vector2(0.4985f, 0.497f), new Vector2(0.5015f, 0.503f), Vector2.zero, Vector2.zero, CafePalette.AccentAmber);
            Image reticleImg = reticleGo.GetComponent<Image>();
            GameObject hoverPill = MakeUiPanel("HoverPromptPill", gameplayHud.transform,
                new Vector2(0.36f, 0.435f), new Vector2(0.64f, 0.475f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.05f, 0.55f));
            TMP_Text promptTxt = MakeTmp("HoverPrompt", hoverPill.transform, "", 18, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));
            hoverPill.SetActive(false);

            // Compact Top-Right Tutorial Strip
            GameObject tutPanel = MakeUiPanel("TutorialGuidePanel", gameplayHud.transform,
                new Vector2(0.75f, 0.72f), new Vector2(0.98f, 0.89f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.07f, 0.78f), raycastTarget: true);
            TMP_Text tutTitle = MakeTmp("TutorialTitle", tutPanel.transform, "1/6  CHECK ID", 17, CafePalette.ValidMint, TextAlignmentOptions.MidlineLeft, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.94f), useTypewriterFont: true);
            TMP_Text tutBody  = MakeTmp("TutorialBody", tutPanel.transform, "", 16, CafePalette.UiTextCream, TextAlignmentOptions.TopLeft, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.66f));
            Button tutActionBtn = MakeMinimalButton("TutorialActionBtn", tutPanel.transform, "SKIP", new Color(0.14f, 0.12f, 0.12f, 0.90f), CafePalette.AccentAmber, new Vector2(0.06f, 0.07f), new Vector2(0.94f, 0.27f), TextAlignmentOptions.Center, 15);
            TMP_Text tutActionLbl = tutActionBtn.GetComponentInChildren<TMP_Text>();
            tutPanel.SetActive(false);

            // Focus-Only Tiny Strip (hidden during Free Walk!)
            GameObject botBar = MakeUiPanel("ControlsStrip", gameplayHud.transform,
                new Vector2(0.02f, 0.03f), new Vector2(0.22f, 0.075f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.05f, 0.65f));
            TMP_Text stationModeTxt = MakeTmp("StationModeText", botBar.transform, "", 14, CafePalette.UiTextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0.05f, 0f), new Vector2(0.95f, 1f));
            botBar.SetActive(false);

            // 2. Physical Paper ID Card: photo + five aligned fields + seal + guestbook. Every rule is printed on the card.
            GameObject idPanel = MakeUiPanel("IdInspectionOverlay", root,
                new Vector2(0.03f, 0.14f), new Vector2(0.40f, 0.86f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.05f, 0.88f), raycastTarget: true);
            GameObject cardBody = MakeUiPanel("CardPaperSurface", idPanel.transform,
                new Vector2(0.02f, 0.14f), new Vector2(0.98f, 0.98f), Vector2.zero, Vector2.zero, CafePalette.IdCardPaper);

            GameObject cardHdr = MakeUiPanel("CardHeaderBand", cardBody.transform,
                new Vector2(0f, 0.88f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, CafePalette.IdCardHeader);
            MakeTmp("CardHeaderTitle", cardHdr.transform, "CROSSROADS TRANSIT ID", 19, CafePalette.UiTextCream, TextAlignmentOptions.MidlineLeft, new Vector2(0.05f, 0f), new Vector2(0.70f, 1f), withOutline: false, useTypewriterFont: true);
            MakeTmp("CardHeaderDate", cardHdr.transform, "ISSUED  12/2026", 14, CafePalette.UiTextMuted, TextAlignmentOptions.MidlineRight, new Vector2(0.55f, 0f), new Vector2(0.95f, 1f), withOutline: false, useTypewriterFont: true);

            GameObject ruleStrip = MakeUiPanel("CardRuleStrip", cardBody.transform,
                new Vector2(0f, 0.795f), new Vector2(1f, 0.88f), Vector2.zero, Vector2.zero, CafePalette.Hex("#E3D5BB"));
            MakeTmp("CardRuleText", ruleStrip.transform,
                "VALID:  CR- prefix  \u2022  EXP 12/2026+  \u2022  seal CROSSROADS OFFICIAL  \u2022  photo/LOOK match",
                12, CafePalette.Hex("#5A4636"), TextAlignmentOptions.Midline, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), withOutline: false);

            GameObject portraitFrame = MakeUiPanel("PortraitFrame", cardBody.transform,
                new Vector2(0.05f, 0.30f), new Vector2(0.40f, 0.77f), Vector2.zero, Vector2.zero, CafePalette.IdCardHeader);
            var portraitGo = new GameObject("PortraitPhoto", typeof(RectTransform), typeof(RawImage));
            portraitGo.transform.SetParent(portraitFrame.transform, false);
            RectTransform portraitRect = portraitGo.GetComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0.04f, 0.03f);
            portraitRect.anchorMax = new Vector2(0.96f, 0.97f);
            portraitRect.offsetMin = Vector2.zero;
            portraitRect.offsetMax = Vector2.zero;
            RawImage portraitImg = portraitGo.GetComponent<RawImage>();
            portraitImg.color = Color.white;
            portraitImg.raycastTarget = false;
            MakeTmp("PortraitCaption", portraitFrame.transform, "PHOTO", 11, CafePalette.UiTextMuted, TextAlignmentOptions.Center, new Vector2(0f, -0.12f), new Vector2(1f, -0.01f), withOutline: false, useTypewriterFont: true);

            TMP_Text idLabelsTxt = MakeTmp("IdLabelsText", cardBody.transform, "NAME\nID NO\nBORN\nEXP\nLOOK", 20, CafePalette.Hex("#6E5846"), TextAlignmentOptions.TopLeft, new Vector2(0.44f, 0.31f), new Vector2(0.60f, 0.77f), withOutline: false);
            TMP_Text idValuesTxt = MakeTmp("IdValuesText", cardBody.transform, "", 20, CafePalette.IdCardInk, TextAlignmentOptions.TopLeft, new Vector2(0.61f, 0.31f), new Vector2(0.97f, 0.77f), withOutline: false);
            idLabelsTxt.lineSpacing = 22f;
            idValuesTxt.lineSpacing = 22f;
            idValuesTxt.fontStyle = FontStyles.Bold;

            TMP_Text idSealTxt = MakeTmp("IdSealStamp", cardBody.transform, "[ CROSSROADS OFFICIAL ]", 22, CafePalette.MachineCrimson, TextAlignmentOptions.Center, new Vector2(0.44f, 0.15f), new Vector2(0.97f, 0.29f), withOutline: false, useTypewriterFont: true);
            idSealTxt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -3f);

            MakeUiPanel("CardFooterLine", cardBody.transform, new Vector2(0.05f, 0.135f), new Vector2(0.97f, 0.138f), Vector2.zero, Vector2.zero, CafePalette.Hex("#C9B998"));
            TMP_Text idSeenTxt = MakeTmp("IdSeenText", cardBody.transform, "SEEN TONIGHT:  nobody yet", 13, CafePalette.Hex("#5A4636"), TextAlignmentOptions.MidlineLeft, new Vector2(0.05f, 0.04f), new Vector2(0.97f, 0.13f), withOutline: false);

            Button idServeBtn  = MakeMinimalButton("IdServeBtn", idPanel.transform, "SERVE [Space]", new Color(0.10f, 0.16f, 0.12f, 0.96f), CafePalette.ValidMint, new Vector2(0.02f, 0.02f), new Vector2(0.26f, 0.11f), TextAlignmentOptions.Center, 14);
            Button idAskBtn    = MakeMinimalButton("IdAskBtn", idPanel.transform, "ASK [Q]", new Color(0.14f, 0.12f, 0.08f, 0.96f), CafePalette.AccentAmber, new Vector2(0.27f, 0.02f), new Vector2(0.49f, 0.11f), TextAlignmentOptions.Center, 14);
            Button idRejectBtn = MakeMinimalButton("IdRejectBtn", idPanel.transform, "ALARM [R]", new Color(0.18f, 0.08f, 0.09f, 0.96f), CafePalette.AlertCrimson, new Vector2(0.50f, 0.02f), new Vector2(0.74f, 0.11f), TextAlignmentOptions.Center, 14);
            Button idCloseBtn  = MakeMinimalButton("IdCloseBtn", idPanel.transform, "CLOSE [RMB]", new Color(0.12f, 0.10f, 0.10f, 0.96f), CafePalette.UiTextCream, new Vector2(0.75f, 0.02f), new Vector2(0.98f, 0.11f), TextAlignmentOptions.Center, 14);
            idPanel.SetActive(false);

            // 3. Management Notes Overlay
            GameObject notesPanel = MakeUiPanel("ManagementNotesOverlay", root,
                new Vector2(0.24f, 0.16f), new Vector2(0.76f, 0.84f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.06f, 0.94f), raycastTarget: true);
            MakeTmp("NotesTitle", notesPanel.transform, "SHIFT RULES & RECIPES", 26, CafePalette.AccentAmber, TextAlignmentOptions.Center, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f), useTypewriterFont: true);
            TMP_Text notesBody = MakeTmp("NotesBody", notesPanel.transform, "", 18, CafePalette.UiTextCream, TextAlignmentOptions.TopLeft, new Vector2(0.06f, 0.15f), new Vector2(0.94f, 0.86f));
            Button notesCloseBtn = MakeMinimalButton("NotesCloseBtn", notesPanel.transform, "CLOSE", new Color(0.14f, 0.11f, 0.11f, 0.95f), CafePalette.AccentAmber, new Vector2(0.38f, 0.03f), new Vector2(0.62f, 0.11f), TextAlignmentOptions.Center, 18);
            notesPanel.SetActive(false);

            // 4. Minimalist Horror Main Menu (The Closing Shift / Fears to Fathom left-column style)
            GameObject titleScreen = MakeUiPanel("TitleScreen", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            titleScreen.GetComponent<Image>().enabled = false;
            GameObject titleColumn = MakeUiPanel("TitleLeftVignette", titleScreen.transform,
                new Vector2(0f, 0f), new Vector2(0.38f, 1f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.06f, 0.78f), raycastTarget: true);

            TMP_Text brandTag = MakeTmp("BrandTag", titleColumn.transform, "CROSSROADS  24H", 15, CafePalette.UiTextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0.12f, 0.77f), new Vector2(0.90f, 0.82f), withOutline: false, useTypewriterFont: true);
            brandTag.characterSpacing = 5f;
            TMP_Text gameTitleTmp = MakeTmp("GameTitle", titleColumn.transform, "NIGHT SHIFT", 58, CafePalette.UiTextCream, TextAlignmentOptions.MidlineLeft, new Vector2(0.12f, 0.64f), new Vector2(0.92f, 0.77f), useTypewriterFont: true);
            gameTitleTmp.characterSpacing = 3.5f;
            TMP_Text subBrand = MakeTmp("GameSubBrand", titleColumn.transform, "ESPRESSO  &  ANOMALIES", 19, CafePalette.NeonCoral, TextAlignmentOptions.MidlineLeft, new Vector2(0.12f, 0.58f), new Vector2(0.92f, 0.64f), useTypewriterFont: true);
            subBrand.characterSpacing = 2.8f;
            MakeUiPanel("TitleDivider", titleColumn.transform, new Vector2(0.12f, 0.54f), new Vector2(0.65f, 0.543f), Vector2.zero, Vector2.zero, new Color(CafePalette.AccentAmber.r, CafePalette.AccentAmber.g, CafePalette.AccentAmber.b, 0.45f));

            Button startBtn    = MakeMinimalButton("StartShiftButton", titleColumn.transform, "PLAY SHIFT", new Color(0.13f, 0.10f, 0.10f, 0.88f), CafePalette.AccentAmber, new Vector2(0.12f, 0.37f), new Vector2(0.76f, 0.445f), TextAlignmentOptions.MidlineLeft, 22, useTypewriterFont: true);
            Button tutorialBtn = MakeMinimalButton("StartTutorialButton", titleColumn.transform, "TUTORIAL", new Color(0.11f, 0.12f, 0.12f, 0.88f), CafePalette.ValidMint, new Vector2(0.12f, 0.275f), new Vector2(0.76f, 0.35f), TextAlignmentOptions.MidlineLeft, 22, useTypewriterFont: true);
            Button quitBtn     = MakeMinimalButton("QuitButton", titleColumn.transform, "QUIT", new Color(0.10f, 0.09f, 0.10f, 0.82f), CafePalette.UiTextMuted, new Vector2(0.12f, 0.18f), new Vector2(0.76f, 0.255f), TextAlignmentOptions.MidlineLeft, 22, useTypewriterFont: true);
            TMP_Text titlePrompt = MakeTmp("PressStartPrompt", titleColumn.transform, "18:00 — 06:00", 14, CafePalette.UiTextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.11f), withOutline: false, useTypewriterFont: true);

            // 5. Minimalist Pause & Audio Screen
            GameObject pausePanel = MakeUiPanel("PauseScreen", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.03f, 0.05f, 0.74f), raycastTarget: true);
            GameObject pauseCard = MakeUiPanel("PauseCard", pausePanel.transform,
                new Vector2(0.34f, 0.20f), new Vector2(0.66f, 0.80f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.07f, 0.90f));
            MakeTmp("PauseHeader", pauseCard.transform, "PAUSED", 34, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.94f), useTypewriterFont: true);
            MakeTmp("MusicLabel", pauseCard.transform, "MUSIC", 16, CafePalette.UiTextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0.12f, 0.71f), new Vector2(0.88f, 0.77f));
            Slider musicSlider = MakeSlider("MusicVolSlider", pauseCard.transform, new Vector2(0.12f, 0.64f), new Vector2(0.88f, 0.70f), 0.70f);
            MakeTmp("SfxLabel", pauseCard.transform, "SFX", 16, CafePalette.UiTextMuted, TextAlignmentOptions.MidlineLeft, new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.60f));
            Slider sfxSlider = MakeSlider("SfxVolSlider", pauseCard.transform, new Vector2(0.12f, 0.47f), new Vector2(0.88f, 0.53f), 0.85f);

            Button resumeBtn   = MakeMinimalButton("ResumeBtn", pauseCard.transform, "RESUME", new Color(0.12f, 0.14f, 0.12f, 0.95f), CafePalette.ValidMint, new Vector2(0.14f, 0.32f), new Vector2(0.86f, 0.41f), TextAlignmentOptions.Center, 19);
            Button pRestartBtn = MakeMinimalButton("PauseRestartBtn", pauseCard.transform, "RESTART", new Color(0.13f, 0.11f, 0.10f, 0.95f), CafePalette.AccentAmber, new Vector2(0.14f, 0.21f), new Vector2(0.86f, 0.30f), TextAlignmentOptions.Center, 19);
            Button pTitleBtn   = MakeMinimalButton("PauseTitleBtn", pauseCard.transform, "MAIN MENU", new Color(0.11f, 0.10f, 0.11f, 0.95f), CafePalette.UiTextCream, new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.19f), TextAlignmentOptions.Center, 19);
            MakeTmp("PauseKeyHint", pauseCard.transform, "WASD Move · 1-4 Focus · E Use · Space Serve · Q Ask · R Alarm · Card open: drag or arrows to look", 13, CafePalette.UiTextMuted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.08f), withOutline: false);
            pausePanel.SetActive(false);

            // 6. Minimalist Shift End Summary Screen
            GameObject endPanel = MakeUiPanel("ShiftEndScreen", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.03f, 0.05f, 0.78f), raycastTarget: true);
            GameObject endCard = MakeUiPanel("EndSummaryCard", endPanel.transform,
                new Vector2(0.24f, 0.10f), new Vector2(0.76f, 0.90f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.07f, 0.94f));
            TMP_Text endTitle  = MakeTmp("EndTitle", endCard.transform, "06:00 SURVIVED", 38, CafePalette.ValidMint, TextAlignmentOptions.Center, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.96f), useTypewriterFont: true);
            TMP_Text endReason = MakeTmp("EndReason", endCard.transform, "", 17, CafePalette.UiTextMuted, TextAlignmentOptions.Center, new Vector2(0.08f, 0.75f), new Vector2(0.92f, 0.84f));
            TMP_Text endStats  = MakeTmp("EndStats", endCard.transform, "", 17, CafePalette.UiTextCream, TextAlignmentOptions.Center, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.74f));
            MakeUiPanel("EndDivider", endCard.transform, new Vector2(0.08f, 0.605f), new Vector2(0.92f, 0.608f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.12f));
            MakeTmp("EndMimicLogTitle", endCard.transform, "MIMIC DEBRIEF  —  who they were and how you could tell", 15, CafePalette.AccentAmber, TextAlignmentOptions.MidlineLeft, new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.60f));
            TMP_Text endMimicLog = MakeTmp("EndMimicLog", endCard.transform, "", 14, CafePalette.UiTextCream, TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.54f), withOutline: false);
            endMimicLog.lineSpacing = 6f;
            Button eRestartBtn = MakeMinimalButton("EndRestartBtn", endCard.transform, "RETRY", new Color(0.12f, 0.15f, 0.12f, 0.95f), CafePalette.ValidMint, new Vector2(0.12f, 0.06f), new Vector2(0.48f, 0.16f), TextAlignmentOptions.Center, 19);
            Button eTitleBtn   = MakeMinimalButton("EndTitleBtn", endCard.transform, "MENU", new Color(0.12f, 0.10f, 0.10f, 0.95f), CafePalette.UiTextCream, new Vector2(0.52f, 0.06f), new Vector2(0.88f, 0.16f), TextAlignmentOptions.Center, 19);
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
                portraitImg, idLabelsTxt, idValuesTxt, idSealTxt, idSeenTxt,
                idServeBtn, idAskBtn, idRejectBtn, idCloseBtn,
                notesBody, notesCloseBtn,
                musicSlider, sfxSlider, resumeBtn, pRestartBtn, pTitleBtn,
                endTitle, endReason, endStats, endMimicLog, eRestartBtn, eTitleBtn);

            hud.BindTutorialAndReticle(
                tutorialBtn, tutPanel, tutTitle, tutBody, tutActionBtn, tutActionLbl, reticleImg, quitBtn);
        }

        // ─── Primitive & UI Helper Builders ──────────────────────────────────────

        private static GameObject InstantiateBlenderModel(string fbxFileName, string instanceName, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            string path = "Assets/Models/NightShift/" + fbxFileName;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = instanceName;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot * prefab.transform.localRotation;
            inst.transform.localScale = localScale;

            foreach (var col in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
            foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] src = mr.sharedMaterials;
                Material[] dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string n = src[i] != null ? src[i].name : "";
                    if (n.Contains("Crimson")) dst[i] = GetSavedMat("MachineCrimson", CafePalette.MachineCrimson);
                    else if (n.Contains("Steel")) dst[i] = GetSavedMat("MachineSteel", CafePalette.MachineSteel);
                    else if (n.Contains("Brass")) dst[i] = GetSavedMat("MachineBrass", CafePalette.MachineBrass);
                    else if (n.Contains("Wood")) dst[i] = GetSavedMat("CounterMahogany", CafePalette.CounterMahogany);
                    else if (n.Contains("Slate")) dst[i] = GetSavedMat("CounterTopSlate", CafePalette.CounterTopSlate);
                    else if (n.Contains("Baseboard")) dst[i] = GetSavedMat("BaseboardTrim", CafePalette.BaseboardTrim);
                    else if (n.Contains("CarBody")) dst[i] = GetSavedMat("CarBodyNavy", CafePalette.Hex("#1E2B3E"));
                    else if (n.Contains("CarGlass")) dst[i] = GetSavedMat("CarGlassTint", CafePalette.Hex("#0B111C"));
                    else if (n.Contains("Headlight")) dst[i] = GetSavedMat("CarHeadlightGlow", CafePalette.WarmLampLight, 2.8f, CafePalette.WarmLampLight);
                    else if (n.Contains("Taillight")) dst[i] = GetSavedMat("CarTaillightGlow", CafePalette.AlertCrimson, 2.4f, CafePalette.AlertCrimson);
                    else if (n.Contains("LampShade")) dst[i] = GetSavedMat("TableLampShadeGlow", CafePalette.NotePaperWarm, 0.72f, CafePalette.WarmLampLight);
                    else if (n.Contains("LampBulb")) dst[i] = GetSavedMat("WarmBulbGlow", CafePalette.WarmLampLight, 2.4f, CafePalette.WarmLampLight);
                    else if (n.Contains("Ceramic")) dst[i] = GetSavedMat("CeramicCream", CafePalette.CeramicCream);
                    else if (n.Contains("Beans")) dst[i] = GetSavedMat("EspressoLiquid", CafePalette.EspressoLiquid);
                    else if (n.Contains("GlassDark")) dst[i] = GetSavedMat("MidnightDrip", CafePalette.MidnightDripBrew);
                    else if (n.Contains("AlertRed")) dst[i] = GetSavedMat("AlertCrimsonGlow", CafePalette.AlertCrimson, 0.9f);
                    else dst[i] = GetSavedMat("MachineDark", CafePalette.MachineDarkMetal);
                }
                mr.sharedMaterials = dst;
            }
            return inst;
        }

        private static Transform BuildPassingCarRig(Transform parent, string name, float laneZ, bool facingPositiveX, out MeshRenderer[] bodyRenderers)
        {
            float dir = facingPositiveX ? 1f : -1f;
            Transform carRoot = MakeEmpty(name, parent, new Vector3(facingPositiveX ? -14.5f : 16.5f, -0.07f, laneZ));

            Quaternion modelRot = facingPositiveX ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            GameObject model = InstantiateBlenderModel("RetroSedan.fbx", "SedanModel", carRoot, Vector3.zero, modelRot, Vector3.one);

            var bodyList = new List<MeshRenderer>();
            if (model != null)
            {
                foreach (var mr in model.GetComponentsInChildren<MeshRenderer>())
                {
                    if (mr.gameObject.name.Contains("Body"))
                    {
                        bodyList.Add(mr);
                    }
                }
            }
            else
            {
                var fallbackBody = MakeBox("FallbackSedanBody", carRoot, new Vector3(0f, 0.56f, 0f), new Vector3(3.8f, 0.62f, 1.6f),
                    GetSavedMat("CarBodyNavy", CafePalette.Hex("#1E2B3E")), withCollider: false).GetComponent<MeshRenderer>();
                MakeBox("FallbackSedanCabin", carRoot, new Vector3(-dir * 0.15f, 1.06f, 0f), new Vector3(1.9f, 0.50f, 1.38f),
                    GetSavedMat("CarGlassTint", CafePalette.Hex("#0B111C")), withCollider: false);
                bodyList.Add(fallbackBody);
            }
            bodyRenderers = bodyList.ToArray();

            var headGo = new GameObject("HeadlightBeam");
            headGo.transform.SetParent(carRoot, false);
            headGo.transform.localPosition = new Vector3(dir * 2.04f, 0.66f, 0f);
            headGo.transform.localRotation = Quaternion.LookRotation(new Vector3(dir, -0.18f, -0.12f));
            var headSpot = headGo.AddComponent<Light>();
            headSpot.type = LightType.Spot;
            headSpot.color = CafePalette.WarmLampLight;
            headSpot.intensity = 22f;
            headSpot.range = 14f;
            headSpot.spotAngle = 62f;
            headSpot.innerSpotAngle = 24f;
            headSpot.shadows = LightShadows.None;
            headGo.AddComponent<UniversalAdditionalLightData>();

            var tailGo = new GameObject("TaillightGlow");
            tailGo.transform.SetParent(carRoot, false);
            tailGo.transform.localPosition = new Vector3(-dir * 2.08f, 0.67f, 0f);
            var tailPt = tailGo.AddComponent<Light>();
            tailPt.type = LightType.Point;
            tailPt.color = CafePalette.AlertCrimson;
            tailPt.intensity = 1.8f;
            tailPt.range = 3.5f;
            tailPt.shadows = LightShadows.None;
            tailGo.AddComponent<UniversalAdditionalLightData>();

            return carRoot;
        }

        private static void BuildFramedPainting(Transform parent, string name, Vector3 pos, Quaternion rot, float width, float height, string matKey, string texPath, bool withPictureLight)
        {
            Transform frameRoot = MakeEmpty(name, parent, pos);
            frameRoot.localRotation = rot;

            MakeBox("OuterFrame", frameRoot, Vector3.zero, new Vector3(width, height, 0.03f),
                GetSavedMat("CounterMahogany", CafePalette.CounterMahogany), withCollider: false);
            MakeBox("InnerBrassBorder", frameRoot, new Vector3(0f, 0f, -0.012f), new Vector3(width - 0.10f, height - 0.10f, 0.016f),
                GetSavedMat("MachineBrass", CafePalette.MachineBrass), withCollider: false);

            GameObject canvasQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            canvasQuad.name = "ArtCanvas";
            canvasQuad.transform.SetParent(frameRoot, false);
            canvasQuad.transform.localPosition = new Vector3(0f, 0f, -0.023f);
            canvasQuad.transform.localScale = new Vector3(width - 0.14f, height - 0.14f, 1f);
            Object.DestroyImmediate(canvasQuad.GetComponent<Collider>());
            canvasQuad.GetComponent<MeshRenderer>().sharedMaterial = GetTexturedArtMat(matKey, texPath);

            if (withPictureLight)
            {
                MakeBox("PictureLightStem", frameRoot, new Vector3(0f, height * 0.5f + 0.04f, -0.05f), new Vector3(0.03f, 0.03f, 0.12f),
                    GetSavedMat("MachineBrass", CafePalette.MachineBrass), withCollider: false);
                MakeBox("PictureLightHood", frameRoot, new Vector3(0f, height * 0.5f + 0.04f, -0.12f), new Vector3(0.28f, 0.03f, 0.05f),
                    GetSavedMat("MachineBrass", CafePalette.MachineBrass), withCollider: false);
            }
        }

        private static Transform MakeEmpty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static void MakeColliderBox(string name, Transform parent, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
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

        private static GameObject MakeUiPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color, bool raycastTarget = false)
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
            img.raycastTarget = raycastTarget;
            return go;
        }

        private static TMP_Text MakeTmp(string name, Transform parent, string content, float fontSize, Color color, TextAlignmentOptions align, Vector2 anchorMin, Vector2 anchorMax, bool withOutline = true, bool useTypewriterFont = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset chosenFont = useTypewriterFont ? (_typewriterFontAsset ?? _courierFontAsset) : (_courierFontAsset ?? _typewriterFontAsset);
            if (chosenFont != null) tmp.font = chosenFont;
            tmp.text = content;
            tmp.enableAutoSizing = false;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Normal;
            tmp.characterSpacing = useTypewriterFont ? 1.0f : 0.4f;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            if (withOutline)
            {
                tmp.outlineWidth = 0.08f;
                tmp.outlineColor = CafePalette.UiPanelDark;
            }
            return tmp;
        }

        private static Button MakeMinimalButton(string name, Transform parent, string label, Color bgColor, Color accentColor, Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions align, float fontSize, bool useTypewriterFont = true)
        {
            GameObject btnGo = MakeUiPanel(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, bgColor, raycastTarget: true);
            MakeUiPanel("AccentEdge", btnGo.transform, new Vector2(0f, 0f), new Vector2(0.025f, 1f), Vector2.zero, Vector2.zero, accentColor);
            var btn = btnGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            btn.colors = cb;

            float leftPad = align == TextAlignmentOptions.MidlineLeft ? 0.08f : 0.04f;
            TMP_Text lbl = MakeTmp("Label", btnGo.transform, label, fontSize, accentColor, align, new Vector2(leftPad, 0f), new Vector2(0.96f, 1f), withOutline: false, useTypewriterFont: useTypewriterFont);
            lbl.characterSpacing = 1.2f;
            return btn;
        }

        private static Button MakeButton(string name, Transform parent, string label, Color bgColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject btnGo = MakeUiPanel(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, bgColor, raycastTarget: true);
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
            GameObject root = MakeUiPanel(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, CafePalette.BaseboardTrim, raycastTarget: true);
            GameObject fillArea = MakeUiPanel("FillArea", root.transform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f), Color.clear);
            fillArea.GetComponent<Image>().enabled = false;
            GameObject fill = MakeUiPanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, CafePalette.AccentAmber);
            GameObject handle = MakeUiPanel("Handle", fillArea.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-10f, -4f), new Vector2(10f, 4f), CafePalette.UiTextCream, raycastTarget: true);

            var slider = root.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.value = initialVal;
            return slider;
        }

        private static TMP_Text MakeWorldTmp(string name, Transform parent, Vector3 localPos, Vector2 size, string content, float fontSize, Color color, TextAlignmentOptions align, bool faceBackward = false, bool useTypewriterFont = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (faceBackward) go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            var tmp = go.GetComponent<TextMeshPro>();
            TMP_FontAsset chosenFont = useTypewriterFont ? (_typewriterFontAsset ?? _courierFontAsset) : (_courierFontAsset ?? _typewriterFontAsset);
            if (chosenFont != null) tmp.font = chosenFont;
            tmp.text = content;
            tmp.enableAutoSizing = false;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Normal;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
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
