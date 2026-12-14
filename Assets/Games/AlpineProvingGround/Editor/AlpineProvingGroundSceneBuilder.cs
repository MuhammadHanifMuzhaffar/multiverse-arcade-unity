using System;
using Multiverse.Hub;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Multiverse.Games.AlpineProvingGround.EditorTools
{
    /// <summary>
    /// Membangun seluruh 17 material PBR bertekstur, 7 prefab berbasis 11 model .obj low-poly,
    /// scene AlpineProvingGround_Main.unity dengan font SIL OFL (Barlow + JetBrains Mono),
    /// HUD Telemetry patuh SCN-010 (1920x1080/1366x768), dan AlpineAudioController lengkap.
    /// </summary>
    public static class AlpineProvingGroundSceneBuilder
    {
        public const string GameFolder = "Assets/Games/AlpineProvingGround";
        public const string ModelsFolder = GameFolder + "/Models";
        public const string MaterialsFolder = GameFolder + "/Materials";
        public const string PrefabsFolder = GameFolder + "/Prefabs";
        public const string ScenesFolder = GameFolder + "/Scenes";
        public const string ScenePath = ScenesFolder + "/AlpineProvingGround_Main.unity";

        private sealed class MaterialBank
        {
            public Material BridgeAsphalt;
            public Material ConcreteDeck;
            public Material LaneStripe;
            public Material GalvanizedSteel;
            public Material AlpineRock;
            public Material AeroSledCarbon;
            public Material AeroSledBody;
            public Material AeroSledAccent;
            public Material AeroSledCanopy;
            public Material BallastCrate;
            public Material BlastGateChevron;
            public Material RailSweeperAmber;
            public Material TelemetryBeacon;
            public Material AeroDeflector;
            public Material GroundDecalCross;
            public Material GroundDecalShadow;
            public Material SpeedStreak;
            public Material NosAfterburner;
        }

        private sealed class ModelBank
        {
            public Mesh AeroSledBody;
            public Mesh AeroSledCanopy;
            public Mesh AeroSledWings;
            public Mesh AeroSledHardware;
            public Mesh BallastCrate;
            public Mesh HydraulicBlastGate;
            public Mesh HydraulicStanchion;
            public Mesh RailSweeper;
            public Mesh TelemetryBeacon;
            public Mesh AeroDeflectorShell;
            public Mesh AlpineMassif;
            public Mesh NosAfterburnerPlume;
        }

        private sealed class FontBank
        {
            public Font BarlowBold;
            public Font BarlowSemiBold;
            public Font JetBrainsMonoBold;
        }

        private sealed class AudioBank
        {
            public AudioMixer Mixer;
            public AudioMixerGroup MusicGroup;
            public AudioMixerGroup SfxGroup;
            public AudioClip Bgm;
            public AudioClip TurbineLoop;
            public AudioClip LaneSwitch;
            public AudioClip BallastThud;
            public AudioClip TelemetryPing;
            public AudioClip NearMiss;
            public AudioClip OverdriveDash;
            public AudioClip ShieldPickup;
            public AudioClip ShieldAbsorb;
            public AudioClip FatalCrash;
            public AudioClip UiClick;
        }

        private sealed class PrefabBank
        {
            public GameObject TrackSegment;
            public GameObject BallastCrate;
            public GameObject GroundDecal;
            public GameObject HydraulicBlastGate;
            public GameObject MotorizedRailSweeper;
            public GameObject TelemetryBeacon;
            public GameObject AeroDeflectorPickup;
        }

        [MenuItem("Tools/Multiverse/AlpineProvingGround/Build Stage 3 Scene", false, 42)]
        public static void BuildStage3Scene()
        {
            BuildStage4Scene();
        }

        [MenuItem("Tools/Multiverse/AlpineProvingGround/Build Stage 4 Scene", false, 44)]
        public static void BuildStage4Scene()
        {
            EnsureFolder(ModelsFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(ScenesFolder);

            CleanupLegacyStage3Meshes();

            AlpineTextureImportConfigurator.ConfigureAllTextures();
            AlpineStage4ImportConfigurator.ConfigureAllStage4Assets();

            MaterialBank mats = BuildAllMaterials();
            ModelBank models = LoadAllModels();
            FontBank fonts = LoadAllFonts();
            AudioBank audio = LoadAllAudio();
            PrefabBank prefabs = BuildAllPrefabs(mats, models);

            BuildMainScene(mats, models, fonts, audio, prefabs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[AlpineProvingGround] Tahap 4: 18 material PBR/Unlit, 12 model .obj, 3 font OFL, 11 audio, 7 prefab, dan scene AlpineProvingGround_Main.unity berhasil dibangun.");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                BuildStage4Scene();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        private static void CleanupLegacyStage3Meshes()
        {
            string[] legacyMeshes =
            {
                ModelsFolder + "/Mesh_AlpinePeak.asset",
                ModelsFolder + "/Mesh_AeroWedge.asset"
            };

            for (int i = 0; i < legacyMeshes.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<Mesh>(legacyMeshes[i]) != null)
                {
                    AssetDatabase.DeleteAsset(legacyMeshes[i]);
                }
            }
        }

        // ------------------------------------------------------------------ Loaders Tahap 4

        private static ModelBank LoadAllModels()
        {
            return new ModelBank
            {
                AeroSledBody = LoadRequiredMesh("SM_AeroSled_Body.obj"),
                AeroSledCanopy = LoadRequiredMesh("SM_AeroSled_Canopy.obj"),
                AeroSledWings = LoadRequiredMesh("SM_AeroSled_Wings.obj"),
                AeroSledHardware = LoadRequiredMesh("SM_AeroSled_Hardware.obj"),
                BallastCrate = LoadRequiredMesh("SM_BallastCrate.obj"),
                HydraulicBlastGate = LoadRequiredMesh("SM_HydraulicBlastGate.obj"),
                HydraulicStanchion = LoadRequiredMesh("SM_HydraulicStanchion.obj"),
                RailSweeper = LoadRequiredMesh("SM_RailSweeper.obj"),
                TelemetryBeacon = LoadRequiredMesh("SM_TelemetryBeacon.obj"),
                AeroDeflectorShell = LoadRequiredMesh("SM_AeroDeflectorShell.obj"),
                AlpineMassif = LoadRequiredMesh("SM_AlpineMassif.obj"),
                NosAfterburnerPlume = LoadRequiredMesh("SM_NosAfterburnerPlume.obj")
            };
        }

        private static FontBank LoadAllFonts()
        {
            return new FontBank
            {
                BarlowBold = LoadRequiredFont("Barlow-Bold.ttf"),
                BarlowSemiBold = LoadRequiredFont("Barlow-SemiBold.ttf"),
                JetBrainsMonoBold = LoadRequiredFont("JetBrainsMono-Bold.ttf")
            };
        }

        private static AudioBank LoadAllAudio()
        {
            AudioBank bank = new AudioBank
            {
                Bgm = LoadRequiredAudio("BGM_AlpineProvingGround.ogg"),
                TurbineLoop = LoadRequiredAudio("SFX_TurbineLoop.wav"),
                LaneSwitch = LoadRequiredAudio("SFX_LaneSwitch.wav"),
                BallastThud = LoadRequiredAudio("SFX_BallastThud.wav"),
                TelemetryPing = LoadRequiredAudio("SFX_TelemetryPing.wav"),
                NearMiss = LoadRequiredAudio("SFX_AeroSkimNearMiss.wav"),
                OverdriveDash = LoadRequiredAudio("SFX_OverdriveDash.wav"),
                ShieldPickup = LoadRequiredAudio("SFX_ShieldPickup.wav"),
                ShieldAbsorb = LoadRequiredAudio("SFX_ShieldAbsorb.wav"),
                FatalCrash = LoadRequiredAudio("SFX_FatalCrash.wav"),
                UiClick = LoadRequiredAudio("SFX_UiClick.wav")
            };

            string[] mixerGuids = AssetDatabase.FindAssets("t:AudioMixer", new[] { AlpineStage4ImportConfigurator.AudioFolder });
            if (mixerGuids != null && mixerGuids.Length > 0)
            {
                string mixerPath = AssetDatabase.GUIDToAssetPath(mixerGuids[0]);
                bank.Mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(mixerPath);
                if (bank.Mixer != null)
                {
                    AudioMixerGroup[] musicGroups = bank.Mixer.FindMatchingGroups("Music");
                    if (musicGroups != null && musicGroups.Length > 0) bank.MusicGroup = musicGroups[0];

                    AudioMixerGroup[] sfxGroups = bank.Mixer.FindMatchingGroups("SFX");
                    if (sfxGroups != null && sfxGroups.Length > 0) bank.SfxGroup = sfxGroups[0];
                }
            }

            return bank;
        }

        private static Mesh LoadRequiredMesh(string fileName)
        {
            string path = ModelsFolder + "/" + fileName;
            Mesh mesh = AlpineStage4ImportConfigurator.LoadFirstMesh(path);
            if (mesh == null)
            {
                throw new InvalidOperationException($"Mesh wajib hilang atau belum ter-import: '{path}'.");
            }

            return mesh;
        }

        private static Font LoadRequiredFont(string fileName)
        {
            string path = AlpineStage4ImportConfigurator.FontsFolder + "/" + fileName;
            Font font = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font == null)
            {
                throw new InvalidOperationException($"Font SIL OFL wajib hilang atau belum ter-import: '{path}'.");
            }

            return font;
        }

        private static AudioClip LoadRequiredAudio(string fileName)
        {
            string path = AlpineStage4ImportConfigurator.AudioFolder + "/" + fileName;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                throw new InvalidOperationException($"Klip audio wajib hilang atau belum ter-import: '{path}'.");
            }

            return clip;
        }

        // ------------------------------------------------------------------ 17 Material PBR

        private static MaterialBank BuildAllMaterials()
        {
            Texture2D asphaltAlb = LoadRequiredTex("T_BridgeAsphalt_Albedo.jpg");
            Texture2D asphaltNrm = LoadRequiredTex("T_BridgeAsphalt_Normal.png");
            Texture2D concreteAlb = LoadRequiredTex("T_ConcreteDeck_Albedo.jpg");
            Texture2D concreteNrm = LoadRequiredTex("T_ConcreteDeck_Normal.png");
            Texture2D stripeAlb = LoadRequiredTex("T_LaneStripe_Albedo.png");
            Texture2D steelAlb = LoadRequiredTex("T_GalvanizedSteel_Albedo.jpg");
            Texture2D steelNrm = LoadRequiredTex("T_GalvanizedSteel_Normal.png");
            Texture2D rockAlb = LoadRequiredTex("T_AlpineRock_Albedo.jpg");
            Texture2D rockNrm = LoadRequiredTex("T_AlpineRock_Normal.png");
            Texture2D carbonAlb = LoadRequiredTex("T_CarbonWeave_Albedo.jpg");
            Texture2D carbonNrm = LoadRequiredTex("T_CarbonWeave_Normal.png");
            Texture2D sledBodyAlb = LoadRequiredTex("T_AeroSledBody_Albedo.png");
            Texture2D sledBodyNrm = LoadRequiredTex("T_AeroSledBody_Normal.png");
            Texture2D blueAnodAlb = LoadRequiredTex("T_AeroBlueAnodized_Albedo.png");
            Texture2D crateAlb = LoadRequiredTex("T_BallastCrate_Albedo.png");
            Texture2D crateNrm = LoadRequiredTex("T_BallastCrate_Normal.png");
            Texture2D gateAlb = LoadRequiredTex("T_BlastGateChevron_Albedo.png");
            Texture2D gateNrm = LoadRequiredTex("T_BlastGateChevron_Normal.png");
            Texture2D sweeperAlb = LoadRequiredTex("T_RailSweeperAmber_Albedo.png");
            Texture2D beaconAlb = LoadRequiredTex("T_TelemetryBeacon_Albedo.png");
            Texture2D deflectorAlb = LoadRequiredTex("T_AeroDeflector_Albedo.png");
            Texture2D decalCrossAlb = LoadRequiredTex("T_GroundDecalCross_Albedo.png");
            Texture2D decalShadowAlb = LoadRequiredTex("T_GroundDecalShadow_Albedo.png");
            Texture2D nosAfterburnerAlb = LoadRequiredTex("T_NosAfterburner_Albedo.png");

            return new MaterialBank
            {
                BridgeAsphalt = CreatePbrMaterial("M_BridgeAsphalt", asphaltAlb, asphaltNrm, 0.05f, 0.30f, Color.white, new Vector2(2f, 4f)),
                ConcreteDeck = CreatePbrMaterial("M_ConcreteDeck", concreteAlb, concreteNrm, 0.00f, 0.25f, Color.white, new Vector2(1f, 3f)),
                LaneStripe = CreatePbrCutoutMaterial("M_LaneStripe", stripeAlb, 0.00f, 0.25f, Color.white, new Vector2(1f, 4f)),
                GalvanizedSteel = CreatePbrMaterial("M_GalvanizedSteel", steelAlb, steelNrm, 0.78f, 0.48f, Color.white, new Vector2(1f, 2f)),
                AlpineRock = CreatePbrMaterial("M_AlpineRock", rockAlb, rockNrm, 0.00f, 0.16f, Color.white, new Vector2(4f, 3f)),
                AeroSledCarbon = CreatePbrMaterial("M_AeroSledCarbon", carbonAlb, carbonNrm, 0.35f, 0.62f, Color.white, Vector2.one),
                AeroSledBody = CreatePbrMaterial("M_AeroSledBody", sledBodyAlb, sledBodyNrm, 0.32f, 0.68f, Color.white, Vector2.one),
                AeroSledAccent = CreatePbrMaterial("M_AeroSledAccent", blueAnodAlb, steelNrm, 0.72f, 0.72f, Color.white, Vector2.one),
                AeroSledCanopy = CreatePbrMaterial("M_AeroSledCanopy", carbonAlb, carbonNrm, 0.85f, 0.90f, Hex("#121820"), Vector2.one),
                BallastCrate = CreatePbrMaterial("M_BallastCrate", crateAlb, crateNrm, 0.42f, 0.42f, Color.white, Vector2.one),
                BlastGateChevron = CreatePbrMaterial("M_BlastGateChevron", gateAlb, gateNrm, 0.48f, 0.45f, Color.white, Vector2.one),
                RailSweeperAmber = CreatePbrMaterial("M_RailSweeperAmber", sweeperAlb, steelNrm, 0.52f, 0.52f, Color.white, Vector2.one),
                TelemetryBeacon = CreatePbrMaterial("M_TelemetryBeacon", beaconAlb, steelNrm, 0.78f, 0.72f, Color.white, Vector2.one),
                AeroDeflector = CreatePbrTransparentMaterial("M_AeroDeflector", deflectorAlb, 0.15f, 0.80f, new Color(0.220f, 0.639f, 0.820f, 0.62f)),
                GroundDecalCross = CreateUnlitTransparentMaterial("M_GroundDecalCross", decalCrossAlb, Color.white, 3010),
                GroundDecalShadow = CreateUnlitTransparentMaterial("M_GroundDecalShadow", decalShadowAlb, Color.white, 3005),
                SpeedStreak = CreateSpriteMaterial("M_SpeedStreak", stripeAlb, new Color(0.867f, 0.902f, 0.941f, 0.45f)),
                NosAfterburner = CreateUnlitTransparentMaterial("M_NosAfterburner", nosAfterburnerAlb, Color.white, 3020)
            };
        }

        private static Texture2D LoadRequiredTex(string fileName)
        {
            string path = AlpineTextureImportConfigurator.TexturesFolder + "/" + fileName;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                throw new InvalidOperationException($"Tekstur wajib hilang atau belum ter-import: '{path}'.");
            }

            return tex;
        }

        private static Material CreatePbrMaterial(
            string matName,
            Texture2D albedo,
            Texture2D normalMap,
            float metallic,
            float smoothness,
            Color tint,
            Vector2 tiling)
        {
            Material mat = LoadOrCreateMaterial(matName, "Standard");
            mat.SetFloat("_Mode", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = -1;

            ApplyStandardCommon(mat, albedo, normalMap, metallic, smoothness, tint, tiling);
            return mat;
        }

        private static Material CreatePbrCutoutMaterial(
            string matName,
            Texture2D albedo,
            float metallic,
            float smoothness,
            Color tint,
            Vector2 tiling)
        {
            Material mat = LoadOrCreateMaterial(matName, "Standard");
            mat.SetFloat("_Mode", 1f);
            mat.SetFloat("_Cutoff", 0.35f);
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;

            ApplyStandardCommon(mat, albedo, null, metallic, smoothness, tint, tiling);
            return mat;
        }

        private static Material CreatePbrTransparentMaterial(
            string matName,
            Texture2D albedo,
            float metallic,
            float smoothness,
            Color tint)
        {
            Material mat = LoadOrCreateMaterial(matName, "Standard");
            mat.SetFloat("_Mode", 2f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;

            ApplyStandardCommon(mat, albedo, null, metallic, smoothness, tint, Vector2.one);
            return mat;
        }

        private static void ApplyStandardCommon(
            Material mat,
            Texture2D albedo,
            Texture2D normalMap,
            float metallic,
            float smoothness,
            Color tint,
            Vector2 tiling)
        {
            mat.SetTexture("_MainTex", albedo);
            mat.mainTextureScale = tiling;
            mat.SetColor("_Color", tint);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);

            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", 1.0f);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        private static Material CreateUnlitTransparentMaterial(string matName, Texture2D albedo, Color tint, int renderQueue = 3000)
        {
            Material mat = LoadOrCreateMaterial(matName, "Unlit/Transparent");
            mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", tint);
            }
            mat.renderQueue = renderQueue;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateSpriteMaterial(string matName, Texture2D tex, Color tint)
        {
            Material mat = LoadOrCreateMaterial(matName, "Sprites/Default");
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_Color", tint);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateMaterial(string matName, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Shader wajib '{shaderName}' tidak ditemukan.");
            }

            string path = MaterialsFolder + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            return mat;
        }

        // ------------------------------------------------------------------ 7 Prefab (11 Model .obj)

        private static PrefabBank BuildAllPrefabs(MaterialBank mats, ModelBank models)
        {
            return new PrefabBank
            {
                TrackSegment = BuildTrackSegmentPrefab(mats),
                BallastCrate = BuildBallastCratePrefab(mats, models),
                GroundDecal = BuildGroundDecalPrefab(mats),
                HydraulicBlastGate = BuildHydraulicBlastGatePrefab(mats, models),
                MotorizedRailSweeper = BuildRailSweeperPrefab(mats, models),
                TelemetryBeacon = BuildTelemetryBeaconPrefab(mats, models),
                AeroDeflectorPickup = BuildAeroDeflectorPickupPrefab(mats, models)
            };
        }

        private static GameObject BuildTrackSegmentPrefab(MaterialBank mats)
        {
            GameObject root = new GameObject("P_TrackSegment");
            try
            {
                CreatePart(PrimitiveType.Cube, "AsphaltDeck", new Vector3(0f, -0.2f, 0f), new Vector3(10.2f, 0.4f, 20f), mats.BridgeAsphalt, root.transform, true);

                CreatePart(PrimitiveType.Cube, "Curb_L", new Vector3(-5.5f, -0.08f, 0f), new Vector3(0.8f, 0.56f, 20f), mats.ConcreteDeck, root.transform, true);
                CreatePart(PrimitiveType.Cube, "Curb_R", new Vector3(5.5f, -0.08f, 0f), new Vector3(0.8f, 0.56f, 20f), mats.ConcreteDeck, root.transform, true);

                float[] lineXs = { -4.5f, -1.5f, 1.5f, 4.5f };
                for (int i = 0; i < lineXs.Length; i++)
                {
                    CreatePart(PrimitiveType.Cube, "LaneStripe_" + i, new Vector3(lineXs[i], 0.01f, 0f), new Vector3(0.12f, 0.02f, 20f), mats.LaneStripe, root.transform, false);
                }

                CreatePart(PrimitiveType.Cube, "Guardrail_L", new Vector3(-5.35f, 0.58f, 0f), new Vector3(0.14f, 0.26f, 20f), mats.GalvanizedSteel, root.transform, true);
                CreatePart(PrimitiveType.Cube, "Guardrail_R", new Vector3(5.35f, 0.58f, 0f), new Vector3(0.14f, 0.26f, 20f), mats.GalvanizedSteel, root.transform, true);

                float[] postZs = { -7.5f, -2.5f, 2.5f, 7.5f };
                for (int i = 0; i < postZs.Length; i++)
                {
                    CreatePart(PrimitiveType.Cube, "Post_L_" + i, new Vector3(-5.35f, 0.36f, postZs[i]), new Vector3(0.14f, 0.72f, 0.14f), mats.GalvanizedSteel, root.transform, true);
                    CreatePart(PrimitiveType.Cube, "Post_R_" + i, new Vector3(5.35f, 0.36f, postZs[i]), new Vector3(0.14f, 0.72f, 0.14f), mats.GalvanizedSteel, root.transform, true);
                }

                CreatePart(PrimitiveType.Cube, "Bollard_L", new Vector3(-5.1f, 0.42f, 0f), new Vector3(0.16f, 0.46f, 0.16f), mats.ConcreteDeck, root.transform, true);
                CreatePart(PrimitiveType.Cube, "Bollard_R", new Vector3(5.1f, 0.42f, 0f), new Vector3(0.16f, 0.46f, 0.16f), mats.ConcreteDeck, root.transform, true);

                CreatePart(PrimitiveType.Cube, "UnderGirder", new Vector3(0f, -0.95f, 0f), new Vector3(11.6f, 1.1f, 1.2f), mats.ConcreteDeck, root.transform, true);
                CreatePart(PrimitiveType.Cube, "SupportPier_L", new Vector3(-3.8f, -7.8f, 0f), new Vector3(1.4f, 14f, 1.4f), mats.ConcreteDeck, root.transform, true);
                CreatePart(PrimitiveType.Cube, "SupportPier_R", new Vector3(3.8f, -7.8f, 0f), new Vector3(1.4f, 14f, 1.4f), mats.ConcreteDeck, root.transform, true);

                return SavePrefabAsset(root, "P_TrackSegment");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildBallastCratePrefab(MaterialBank mats, ModelBank models)
        {
            GameObject root = new GameObject("P_BallastCrate");
            try
            {
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(2.1f, 1.5f, 1.8f);
                AddKinematicBody(root);
                root.AddComponent<BallastCrateObstacle>();

                CreateMeshPart("CrateMesh", models.BallastCrate, Vector3.zero, Vector3.one, Quaternion.identity, mats.BallastCrate, root.transform, true);
                CreatePart(PrimitiveType.Cube, "TopReinforcement", new Vector3(0f, 0.76f, 0f), new Vector3(0.50f, 0.14f, 0.28f), mats.GalvanizedSteel, root.transform, true);

                return SavePrefabAsset(root, "P_BallastCrate");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildGroundDecalPrefab(MaterialBank mats)
        {
            GameObject root = new GameObject("P_GroundDecal");
            try
            {
                GroundDecalTelegraph telegraph = root.AddComponent<GroundDecalTelegraph>();

                GameObject shadowScaler = new GameObject("ShadowScaler");
                shadowScaler.transform.SetParent(root.transform, false);
                GameObject shadowQuad = CreatePart(PrimitiveType.Quad, "ShadowQuad", Vector3.zero, new Vector3(2.4f, 2.4f, 1f), mats.GroundDecalShadow, shadowScaler.transform, false);
                shadowQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                GameObject crossScaler = new GameObject("CrossScaler");
                crossScaler.transform.SetParent(root.transform, false);
                GameObject crossQuad = CreatePart(PrimitiveType.Quad, "CrossQuad", new Vector3(0f, 0.012f, 0f), new Vector3(2.6f, 2.6f, 1f), mats.GroundDecalCross, crossScaler.transform, false);
                crossQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                telegraph.SetVisualTransforms(shadowScaler.transform, crossScaler.transform);
                return SavePrefabAsset(root, "P_GroundDecal");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildHydraulicBlastGatePrefab(MaterialBank mats, ModelBank models)
        {
            GameObject root = new GameObject("P_HydraulicBlastGate");
            try
            {
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(2.7f, 1.8f, 0.7f);
                AddKinematicBody(root);
                HydraulicBlastGateObstacle gate = root.AddComponent<HydraulicBlastGateObstacle>();

                GameObject beam = new GameObject("GateBeam");
                beam.transform.SetParent(root.transform, false);
                beam.transform.localScale = new Vector3(2.7f, 1f, 1f);
                CreateMeshPart("ChevronBeam", models.HydraulicBlastGate, Vector3.zero, Vector3.one, Quaternion.identity, mats.BlastGateChevron, beam.transform, true);

                GameObject leftPost = CreateMeshPart("LeftPost", models.HydraulicStanchion, new Vector3(-1.35f, 0f, 0f), Vector3.one, Quaternion.identity, mats.GalvanizedSteel, root.transform, true);
                GameObject rightPost = CreateMeshPart("RightPost", models.HydraulicStanchion, new Vector3(1.35f, 0f, 0f), Vector3.one, Quaternion.identity, mats.GalvanizedSteel, root.transform, true);

                gate.SetVisualReferences(beam.transform, col, leftPost.transform, rightPost.transform);
                return SavePrefabAsset(root, "P_HydraulicBlastGate");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildRailSweeperPrefab(MaterialBank mats, ModelBank models)
        {
            GameObject root = new GameObject("P_MotorizedRailSweeper");
            try
            {
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(2.1f, 1.3f, 2.2f);
                AddKinematicBody(root);
                root.AddComponent<MotorizedRailSweeperObstacle>();

                CreateMeshPart("SweeperCarriage", models.RailSweeper, Vector3.zero, Vector3.one, Quaternion.identity, mats.RailSweeperAmber, root.transform, true);
                CreatePart(PrimitiveType.Cube, "FrontBumper", new Vector3(0f, -0.35f, -1.10f), new Vector3(2.04f, 0.20f, 0.16f), mats.GalvanizedSteel, root.transform, true);

                return SavePrefabAsset(root, "P_MotorizedRailSweeper");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildTelemetryBeaconPrefab(MaterialBank mats, ModelBank models)
        {
            GameObject root = new GameObject("P_TelemetryBeacon");
            try
            {
                CapsuleCollider col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.radius = 0.55f;
                col.height = 1.4f;
                AddKinematicBody(root);
                root.AddComponent<TelemetryBeaconPickup>();

                CreateMeshPart("BeaconMesh", models.TelemetryBeacon, Vector3.zero, Vector3.one, Quaternion.identity, mats.TelemetryBeacon, root.transform, false);

                return SavePrefabAsset(root, "P_TelemetryBeacon");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildAeroDeflectorPickupPrefab(MaterialBank mats, ModelBank models)
        {
            GameObject root = new GameObject("P_AeroDeflectorPickup");
            try
            {
                CapsuleCollider col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.radius = 0.65f;
                col.height = 1.5f;
                AddKinematicBody(root);
                root.AddComponent<AeroDeflectorPickup>();

                CreateMeshPart("CoreModule", models.TelemetryBeacon, Vector3.zero, new Vector3(0.62f, 0.62f, 0.62f), Quaternion.identity, mats.AeroSledAccent, root.transform, false);
                CreateMeshPart("DeflectorDome", models.AeroDeflectorShell, Vector3.zero, new Vector3(1.18f, 1.18f, 1.18f), Quaternion.identity, mats.AeroDeflector, root.transform, false);

                return SavePrefabAsset(root, "P_AeroDeflectorPickup");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject SavePrefabAsset(GameObject root, string prefabName)
        {
            string path = PrefabsFolder + "/" + prefabName + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (saved == null)
            {
                throw new InvalidOperationException($"Gagal menyimpan prefab '{path}'.");
            }

            return saved;
        }

        // ------------------------------------------------------------------ Scene Utama

        private static void BuildMainScene(
            MaterialBank mats,
            ModelBank models,
            FontBank fonts,
            AudioBank audio,
            PrefabBank prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Pencahayaan & kabut daylight Alpine realistis
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("#D2C5B4");
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 128f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#9CB3C4");
            RenderSettings.ambientEquatorColor = Hex("#D2C5B4");
            RenderSettings.ambientGroundColor = Hex("#4B4F54");
            RenderSettings.reflectionIntensity = 0.25f;

            Lightmapping.realtimeGI = false;
            Lightmapping.bakedGI = false;

            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Hex("#FFF4E2");
            dirLight.intensity = 1.15f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            BuildAlpineEnvironment(mats, models);

            // Aero-Sled Pemain (4 bagian .obj + visual Shield & Dash)
            GameObject sledGo = BuildAeroSled(mats, models, out GameObject shieldShellVisual, out GameObject dashSlipstreamVisual);
            AeroSledController sled = sledGo.GetComponent<AeroSledController>();

            // Main Camera + AudioListener + SpeedStreaks
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 4.4f, -8.2f);
            camGo.transform.rotation = Quaternion.Euler(16.5f, 0f, 0f);
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Hex("#5C768D");
            mainCam.fieldOfView = 60f;
            mainCam.nearClipPlane = 0.3f;
            mainCam.farClipPlane = 260f;
            camGo.AddComponent<AudioListener>();
            AlpineCameraRig cameraRig = camGo.AddComponent<AlpineCameraRig>();
            ParticleSystem speedStreaks = CreateSpeedStreaks(camGo.transform, mats.SpeedStreak);

            // Systems
            GameObject systems = new GameObject("Systems");
            AlpineProvingGroundManager manager = systems.AddComponent<AlpineProvingGroundManager>();
            PoolManager poolManager = systems.AddComponent<PoolManager>();
            ProvingGroundSpawner spawner = systems.AddComponent<ProvingGroundSpawner>();
            TrackPoolScroller trackScroller = systems.AddComponent<TrackPoolScroller>();
            ReturnToHub returnToHub = systems.AddComponent<ReturnToHub>();
            PauseMenu pauseMenu = systems.AddComponent<PauseMenu>();
            StartCountdown startCountdown = systems.AddComponent<StartCountdown>();

            poolManager.SetPrewarmEntries(new[]
            {
                new PoolPrewarmEntry { Key = PoolKey.BallastCrate, Prefab = prefabs.BallastCrate, Count = 16 },
                new PoolPrewarmEntry { Key = PoolKey.HydraulicBlastGate, Prefab = prefabs.HydraulicBlastGate, Count = 12 },
                new PoolPrewarmEntry { Key = PoolKey.MotorizedRailSweeper, Prefab = prefabs.MotorizedRailSweeper, Count = 8 },
                new PoolPrewarmEntry { Key = PoolKey.GroundDecal, Prefab = prefabs.GroundDecal, Count = 16 },
                new PoolPrewarmEntry { Key = PoolKey.TelemetryBeacon, Prefab = prefabs.TelemetryBeacon, Count = 28 },
                new PoolPrewarmEntry { Key = PoolKey.AeroDeflectorPickup, Prefab = prefabs.AeroDeflectorPickup, Count = 6 },
                new PoolPrewarmEntry { Key = PoolKey.TrackSegment, Prefab = prefabs.TrackSegment, Count = 9 }
            });

            trackScroller.Configure(manager, poolManager, count: 9, length: 20f, initialZ: -20f);
            cameraRig.Configure(manager, sled, mainCam, dirLight, speedStreaks, shieldShellVisual, dashSlipstreamVisual);
            manager.BindGameplayComponents(sled, spawner, poolManager);

            // Audio Rig
            AlpineAudioController audioController = BuildAudioRig(systems.transform, manager, sled, audio);
            manager.BindAudioController(audioController);

            // UI Canvas + EventSystem (Font SIL OFL + SCN-010 + PlayUiClick)
            BuildHudAndMenus(
                systems,
                manager,
                sled,
                cameraRig,
                trackScroller,
                poolManager,
                audioController,
                fonts,
                returnToHub,
                pauseMenu,
                startCountdown);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Gagal menyimpan scene '{ScenePath}'.");
            }
        }

        private static AlpineAudioController BuildAudioRig(
            Transform systemsTransform,
            AlpineProvingGroundManager manager,
            AeroSledController sled,
            AudioBank audio)
        {
            GameObject audioRigGo = new GameObject("AudioRig");
            audioRigGo.transform.SetParent(systemsTransform, false);
            AlpineAudioController audioCtrl = audioRigGo.AddComponent<AlpineAudioController>();

            AudioSource bgmSrc = Create2DAudioSource(audioRigGo.transform, "BGM_Source");
            AudioSource turbineSrc = Create2DAudioSource(audioRigGo.transform, "Turbine_Source");

            const int sfxChannels = 6;
            AudioSource[] sfxPool = new AudioSource[sfxChannels];
            for (int i = 0; i < sfxChannels; i++)
            {
                sfxPool[i] = Create2DAudioSource(audioRigGo.transform, "SFX_Channel_" + i);
            }

            audioCtrl.Configure(
                manager,
                sled,
                audio.Mixer,
                audio.MusicGroup,
                audio.SfxGroup,
                bgmSrc,
                turbineSrc,
                sfxPool,
                audio.Bgm,
                audio.TurbineLoop,
                audio.LaneSwitch,
                audio.BallastThud,
                audio.TelemetryPing,
                audio.NearMiss,
                audio.OverdriveDash,
                audio.ShieldPickup,
                audio.ShieldAbsorb,
                audio.FatalCrash,
                audio.UiClick);

            return audioCtrl;
        }

        private static AudioSource Create2DAudioSource(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            return src;
        }

        private static void BuildAlpineEnvironment(MaterialBank mats, ModelBank models)
        {
            GameObject env = new GameObject("Environment_AlpineRidges");

            Vector3[] positions =
            {
                new Vector3(-56f, -15f, 34f),
                new Vector3(-76f, -15f, 80f),
                new Vector3(-58f, -15f, 122f),
                new Vector3(56f, -15f, 40f),
                new Vector3(78f, -15f, 86f),
                new Vector3(58f, -15f, 124f),
                new Vector3(-34f, -15f, 146f),
                new Vector3(36f, -15f, 148f),
                new Vector3(0f, -15f, 158f)
            };

            Vector3[] scales =
            {
                new Vector3(68f, 30f, 64f),
                new Vector3(88f, 38f, 82f),
                new Vector3(84f, 34f, 72f),
                new Vector3(70f, 32f, 68f),
                new Vector3(92f, 40f, 84f),
                new Vector3(82f, 33f, 70f),
                new Vector3(98f, 35f, 68f),
                new Vector3(102f, 33f, 70f),
                new Vector3(114f, 37f, 68f)
            };

            float[] yaws = { 18f, 52f, -24f, -30f, -64f, 28f, 12f, -16f, 6f };

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject ridge = CreateMeshPart(
                    "AlpinePeak_" + i,
                    models.AlpineMassif,
                    positions[i],
                    scales[i],
                    Quaternion.Euler(0f, yaws[i], 0f),
                    mats.AlpineRock,
                    env.transform,
                    false);
                ridge.isStatic = true;
            }

            GameObject valley = CreatePart(
                PrimitiveType.Cube,
                "ValleyFloor",
                new Vector3(0f, -16f, 65f),
                new Vector3(220f, 3f, 210f),
                mats.AlpineRock,
                env.transform,
                false);
            valley.isStatic = true;
        }

        private static GameObject BuildAeroSled(
            MaterialBank mats,
            ModelBank models,
            out GameObject shieldShellVisual,
            out GameObject dashSlipstreamVisual)
        {
            GameObject sled = new GameObject("AeroSled");
            sled.transform.position = new Vector3(0f, 0.55f, 0f);

            BoxCollider box = sled.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.35f, 0.72f, 2.2f);
            AddKinematicBody(sled);
            sled.AddComponent<AeroSledController>();

            CreateMeshPart("Sled_Body", models.AeroSledBody, Vector3.zero, Vector3.one, Quaternion.identity, mats.AeroSledBody, sled.transform, true);
            CreateMeshPart("Sled_Canopy", models.AeroSledCanopy, Vector3.zero, Vector3.one, Quaternion.identity, mats.AeroSledCanopy, sled.transform, true);
            CreateMeshPart("Sled_Wings", models.AeroSledWings, Vector3.zero, Vector3.one, Quaternion.identity, mats.AeroSledAccent, sled.transform, true);
            CreateMeshPart("Sled_Hardware", models.AeroSledHardware, Vector3.zero, Vector3.one, Quaternion.identity, mats.AeroSledCarbon, sled.transform, true);

            // Visual Shield (Aero-Deflector Shell) — nonaktif awal
            shieldShellVisual = CreateMeshPart(
                "AeroDeflectorShell",
                models.AeroDeflectorShell,
                Vector3.zero,
                new Vector3(2.35f, 1.35f, 2.95f),
                Quaternion.identity,
                mats.AeroDeflector,
                sled.transform,
                false);
            shieldShellVisual.SetActive(false);

            // Visual Dash Slipstream (Afterburner Plumes + Wing Trails + SlipFins) — nonaktif awal
            dashSlipstreamVisual = new GameObject("DashSlipstream");
            dashSlipstreamVisual.transform.SetParent(sled.transform, false);
            CreateMeshPart("NosPlume_L", models.NosAfterburnerPlume, new Vector3(-0.28f, 0.02f, -1.20f), Vector3.one, Quaternion.identity, mats.NosAfterburner, dashSlipstreamVisual.transform, false);
            CreateMeshPart("NosPlume_R", models.NosAfterburnerPlume, new Vector3(0.28f, 0.02f, -1.20f), Vector3.one, Quaternion.identity, mats.NosAfterburner, dashSlipstreamVisual.transform, false);
            CreatePart(PrimitiveType.Cube, "SlipFin_L", new Vector3(-1.15f, 0.05f, -1.10f), new Vector3(0.08f, 0.08f, 1.75f), mats.NosAfterburner, dashSlipstreamVisual.transform, false);
            CreatePart(PrimitiveType.Cube, "SlipFin_R", new Vector3(1.15f, 0.05f, -1.10f), new Vector3(0.08f, 0.08f, 1.75f), mats.NosAfterburner, dashSlipstreamVisual.transform, false);
            CreateWingTrail("WingTrail_L", new Vector3(-1.16f, 0.06f, -0.96f), mats.NosAfterburner, dashSlipstreamVisual.transform);
            CreateWingTrail("WingTrail_R", new Vector3(1.16f, 0.06f, -0.96f), mats.NosAfterburner, dashSlipstreamVisual.transform);
            dashSlipstreamVisual.SetActive(false);

            return sled;
        }

        private static ParticleSystem CreateSpeedStreaks(Transform parent, Material streakMat)
        {
            GameObject psGo = new GameObject("SpeedStreaks");
            psGo.transform.SetParent(parent, false);
            psGo.transform.localPosition = new Vector3(0f, -0.4f, 16f);

            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.maxParticles = 36;
            main.startLifetime = 0.65f;
            main.startSpeed = 0f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.867f, 0.902f, 0.941f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 6f, 2f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.z = -38f;

            ParticleSystemRenderer renderer = psGo.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6.5f;
            renderer.sharedMaterial = streakMat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return ps;
        }

        // ------------------------------------------------------------------ HUD & Menu (SIL OFL + SCN-010)

        private static void BuildHudAndMenus(
            GameObject systems,
            AlpineProvingGroundManager manager,
            AeroSledController sled,
            AlpineCameraRig cameraRig,
            TrackPoolScroller trackScroller,
            PoolManager poolManager,
            AlpineAudioController audioController,
            FontBank fonts,
            ReturnToHub returnToHub,
            PauseMenu pauseMenu,
            StartCountdown startCountdown)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Color panelBg = new Color(0.071f, 0.086f, 0.106f, 0.78f); // #12161B alpha 0.78
            Color borderColor = Hex("#8FA3B8");
            Color textPrimary = Hex("#ECEFF4");
            Color textMuted = Hex("#B8C4D0");
            Color accentBlue = Hex("#38A3D1");
            Color accentTeal = Hex("#2A9D8F");
            Color accentAmber = Hex("#F2A900");
            Color dangerOrange = Hex("#E85D04");

            Color btnNormal = Hex("#1E2630");
            Color btnHover = Hex("#2D3A49");
            Color btnPressed = Hex("#1D6FA5");
            Color btnSelected = Hex("#38A3D1");

            // 1. SafeAreaRoot (5% tepi aman di 1920x1080 & 1366x768)
            RectTransform safeRoot = CreateSafeAreaContainer(canvasGo.transform, "SafeAreaRoot");

            // Panel Telemetri Kanan Atas (angka memakai JetBrainsMono-Bold)
            RectTransform telemetryPanel = CreateBorderedPanel(
                safeRoot, "TelemetryPanel", new Vector2(1f, 1f), Vector2.zero, new Vector2(420f, 210f), panelBg, borderColor);
            Text distanceText = CreateText(telemetryPanel, "DistanceText", "0 m", fonts.JetBrainsMonoBold, new Vector2(1f, 1f), new Vector2(-18f, -16f), new Vector2(380f, 52f), 40, textPrimary, TextAnchor.MiddleRight);
            Text scoreText = CreateText(telemetryPanel, "ScoreText", "SKOR: 0", fonts.JetBrainsMonoBold, new Vector2(1f, 1f), new Vector2(-18f, -70f), new Vector2(380f, 40f), 30, textMuted, TextAnchor.MiddleRight);
            Text speedText = CreateText(telemetryPanel, "SpeedText", "15 m/s", fonts.JetBrainsMonoBold, new Vector2(0f, 0f), new Vector2(18f, 20f), new Vector2(210f, 40f), 30, accentBlue, TextAnchor.MiddleLeft);
            Text streakText = CreateText(telemetryPanel, "StreakText", "x1", fonts.JetBrainsMonoBold, new Vector2(1f, 0f), new Vector2(-18f, 18f), new Vector2(140f, 44f), 34, accentAmber, TextAnchor.MiddleRight);

            // Panel Sistem Kiri Bawah (label memakai Barlow-SemiBold)
            RectTransform systemsPanel = CreateBorderedPanel(
                safeRoot, "SystemsPanel", new Vector2(0f, 0f), Vector2.zero, new Vector2(450f, 152f), panelBg, borderColor);
            Text overdriveStatusText = CreateText(systemsPanel, "OverdriveStatusText", "OVERDRIVE READY [SPACE]", fonts.BarlowSemiBold, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(414f, 38f), 28, textPrimary, TextAnchor.MiddleLeft);

            RectTransform barBg = CreateRect(systemsPanel, "OverdriveBarBg", new Vector2(0f, 1f), new Vector2(18f, -60f), new Vector2(414f, 20f));
            Image barBgImg = barBg.gameObject.AddComponent<Image>();
            barBgImg.color = new Color(0.14f, 0.18f, 0.23f, 1f);
            barBgImg.raycastTarget = false;

            RectTransform barFillRt = CreateStretchRect(barBg, "OverdriveFill");
            barFillRt.offsetMin = new Vector2(2f, 2f);
            barFillRt.offsetMax = new Vector2(-2f, -2f);
            Image overdriveFillImage = barFillRt.gameObject.AddComponent<Image>();
            overdriveFillImage.type = Image.Type.Simple;
            overdriveFillImage.color = accentBlue;
            overdriveFillImage.raycastTarget = false;

            Text shieldStatusText = CreateText(systemsPanel, "ShieldStatusText", "DEFLECTOR OFFLINE", fonts.BarlowSemiBold, new Vector2(0f, 0f), new Vector2(18f, 16f), new Vector2(414f, 40f), 28, accentTeal, TextAnchor.MiddleLeft);

            // Banner Clear Surge & Callout (Barlow-Bold)
            RectTransform surgeBannerRt = CreateBorderedPanel(
                safeRoot, "ClearSurgeBanner", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(520f, 64f), new Color(0.071f, 0.086f, 0.106f, 0.88f), accentTeal);
            Text clearSurgeText = CreateText(surgeBannerRt, "ClearSurgeText", "CLEAR SURGE // SEKTOR 1", fonts.BarlowBold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(490f, 48f), 30, accentTeal, TextAnchor.MiddleCenter);
            surgeBannerRt.gameObject.SetActive(false);

            RectTransform calloutBannerRt = CreateBorderedPanel(
                safeRoot, "CalloutBanner", new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(520f, 54f), new Color(0.071f, 0.086f, 0.106f, 0.84f), accentAmber);
            Text calloutText = CreateText(calloutBannerRt, "CalloutText", "", fonts.BarlowBold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(490f, 44f), 28, accentAmber, TextAnchor.MiddleCenter);
            calloutBannerRt.gameObject.SetActive(false);

            // Petunjuk kontrol tengah bawah (Barlow-SemiBold)
            RectTransform hintPanelRt = CreateBorderedPanel(
                safeRoot, "ControlsHint", new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(700f, 48f), new Color(0.071f, 0.086f, 0.106f, 0.78f), borderColor);
            CreateText(hintPanelRt, "Label", "A/D: Lajur  |  Space: Overdrive  |  Esc: Jeda", fonts.BarlowSemiBold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 40f), 28, textPrimary, TextAnchor.MiddleCenter);

            // 2. Panel Pause (Judul: Barlow-Bold, Tombol: Barlow-SemiBold)
            Image pauseOverlay = CreateFullPanel(canvasGo.transform, "PausePanel", new Color(0.04f, 0.05f, 0.07f, 0.72f));
            RectTransform pauseBox = CreateBorderedPanel(pauseOverlay.rectTransform, "Box", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 410f), panelBg, borderColor);
            CreateText(pauseBox, "Title", "Jeda", fonts.BarlowBold, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(480f, 56f), 42, textPrimary, TextAnchor.MiddleCenter);

            Button resumeBtn = CreateButtonSCN010(pauseBox, "ResumeButton", "Lanjutkan", fonts.BarlowSemiBold, new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(360f, 62f), 30, btnNormal, btnHover, btnPressed, btnSelected, textPrimary);
            Button pauseRestartBtn = CreateButtonSCN010(pauseBox, "RestartButton", "Ulang (R)", fonts.BarlowSemiBold, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(360f, 62f), 30, btnNormal, btnHover, btnPressed, btnSelected, textPrimary);
            Button pauseHubBtn = CreateButtonSCN010(pauseBox, "ToHubButton", "Kembali ke Hub", fonts.BarlowSemiBold, new Vector2(0.5f, 1f), new Vector2(0f, -282f), new Vector2(360f, 62f), 30, btnNormal, btnHover, btnPressed, btnSelected, textPrimary);

            UnityEventTools.AddPersistentListener(resumeBtn.onClick, audioController.PlayUiClick);
            UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseMenu.Resume);
            UnityEventTools.AddPersistentListener(pauseRestartBtn.onClick, audioController.PlayUiClick);
            UnityEventTools.AddPersistentListener(pauseRestartBtn.onClick, pauseMenu.RestartScene);
            UnityEventTools.AddPersistentListener(pauseHubBtn.onClick, audioController.PlayUiClick);
            UnityEventTools.AddPersistentListener(pauseHubBtn.onClick, returnToHub.ReturnToMainMenu);
            pauseOverlay.gameObject.SetActive(false);

            // 3. Panel Game Over (Judul: Barlow-Bold, Skor: JetBrainsMono-Bold, Tombol: Barlow-SemiBold)
            Image overOverlay = CreateFullPanel(canvasGo.transform, "GameOverPanel", new Color(0.04f, 0.05f, 0.07f, 0.78f));
            RectTransform overBox = CreateBorderedPanel(overOverlay.rectTransform, "Box", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 440f), panelBg, dangerOrange);
            CreateText(overBox, "Title", "Sesi Uji Selesai", fonts.BarlowBold, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(600f, 58f), 44, textPrimary, TextAnchor.MiddleCenter);
            Text finalScoreText = CreateText(overBox, "FinalScore", "Jarak: 0 m | Skor: 0", fonts.JetBrainsMonoBold, new Vector2(0.5f, 1f), new Vector2(0f, -134f), new Vector2(620f, 140f), 32, accentBlue, TextAnchor.MiddleCenter, wrap: true);

            Button playAgainBtn = CreateButtonSCN010(overBox, "PlayAgainButton", "Main Lagi (R)", fonts.BarlowSemiBold, new Vector2(0.5f, 0f), new Vector2(-155f, 44f), new Vector2(270f, 64f), 30, btnNormal, btnHover, btnPressed, btnSelected, textPrimary);
            Button overHubBtn = CreateButtonSCN010(overBox, "HubButton", "Hub", fonts.BarlowSemiBold, new Vector2(0.5f, 0f), new Vector2(155f, 44f), new Vector2(270f, 64f), 30, btnNormal, btnHover, btnPressed, btnSelected, textPrimary);

            UnityEventTools.AddPersistentListener(playAgainBtn.onClick, audioController.PlayUiClick);
            UnityEventTools.AddPersistentListener(playAgainBtn.onClick, manager.RestartGame);
            UnityEventTools.AddPersistentListener(overHubBtn.onClick, audioController.PlayUiClick);
            UnityEventTools.AddPersistentListener(overHubBtn.onClick, returnToHub.ReturnToMainMenu);
            overOverlay.gameObject.SetActive(false);

            // 4. TopSafeOverlay
            RectTransform topSafe = CreateSafeAreaContainer(canvasGo.transform, "TopSafeOverlay");
            Button hubBtn = CreateButtonSCN010(topSafe, "HubButton", "< Hub", fonts.BarlowSemiBold, new Vector2(0f, 1f), Vector2.zero, new Vector2(180f, 60f), 28, btnNormal, btnHover, btnPressed, btnSelected, textPrimary);
            UnityEventTools.AddPersistentListener(hubBtn.onClick, audioController.PlayUiClick);
            UnityEventTools.AddPersistentListener(hubBtn.onClick, returnToHub.ReturnToMainMenu);

            Text countdownText = CreateText(topSafe, "Countdown", "3", fonts.JetBrainsMonoBold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 200f), 140, textPrimary, TextAnchor.MiddleCenter);

            // Wire komponen Hub & HUD & Manager
            SetRef(startCountdown, "label", countdownText);
            SetRef(pauseMenu, "pausePanel", pauseOverlay.gameObject);
            SetRef(pauseMenu, "blockWhenActive", overOverlay.gameObject);

            AlpineHudController hud = systems.AddComponent<AlpineHudController>();
            hud.Configure(
                manager,
                sled,
                distanceText,
                scoreText,
                speedText,
                streakText,
                overdriveStatusText,
                overdriveFillImage,
                shieldStatusText,
                surgeBannerRt.gameObject,
                clearSurgeText,
                calloutText,
                calloutBannerRt.gameObject);

            manager.ConfigureUiReferences(null, finalScoreText, overOverlay.gameObject);
            manager.BindScenePresentation(trackScroller, cameraRig, hud, poolManager);
        }

        // ------------------------------------------------------------------ Helpers

        private static GameObject CreatePart(
            PrimitiveType type,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Transform parent,
            bool shadowCast)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = shadowCast ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = shadowCast;
            }

            return go;
        }

        private static GameObject CreateMeshPart(
            string name,
            Mesh mesh,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material mat,
            Transform parent,
            bool shadowCast)
        {
            GameObject go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadowCast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = shadowCast;

            return go;
        }

        private static TrailRenderer CreateWingTrail(string name, Vector3 localPos, Material mat, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = mat;
            trail.emitting = false;
            trail.time = 0.28f;
            trail.startWidth = 0.16f;
            trail.endWidth = 0.02f;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return trail;
        }

        private static void AddKinematicBody(GameObject go)
        {
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        private static RectTransform CreateSafeAreaContainer(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.05f, 0.05f);
            rt.anchorMax = new Vector2(0.95f, 0.95f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform CreateStretchRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform CreateBorderedPanel(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            Color fillColor,
            Color borderColor)
        {
            RectTransform outer = CreateRect(parent, name, anchor, anchoredPos, size);
            Image bgImg = outer.gameObject.AddComponent<Image>();
            bgImg.color = fillColor;
            bgImg.raycastTarget = false;

            CreateEdgeStrip(outer, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), Vector2.zero, borderColor);
            CreateEdgeStrip(outer, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), borderColor);
            CreateEdgeStrip(outer, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(2f, 0f), borderColor);
            CreateEdgeStrip(outer, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-2f, 0f), Vector2.zero, borderColor);

            return outer;
        }

        private static void CreateEdgeStrip(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static Image CreateFullPanel(Transform parent, string name, Color color)
        {
            RectTransform rt = CreateStretchRect(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string content,
            Font font,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            int fontSize,
            Color color,
            TextAnchor alignment,
            bool wrap = false)
        {
            RectTransform rt = CreateRect(parent, name, anchor, anchoredPos, size);
            Text txt = rt.gameObject.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = Mathf.Max(28, fontSize);
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButtonSCN010(
            Transform parent,
            string name,
            string label,
            Font font,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            int fontSize,
            Color normal,
            Color highlighted,
            Color pressed,
            Color selected,
            Color textColor)
        {
            RectTransform rt = CreateRect(parent, name, anchor, anchoredPos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            // Patuh SCN-010: Image pada Button wajib putih penuh (#FFFFFFFF), warna status hanya di ColorBlock.
            img.color = Color.white;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.pressedColor = pressed;
            cb.selectedColor = selected;
            cb.disabledColor = normal;
            cb.fadeDuration = 0.1f;
            btn.colors = cb;

            Text txt = CreateText(
                rt,
                "Label",
                label,
                font,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                size,
                Mathf.Max(28, fontSize),
                textColor,
                TextAnchor.MiddleCenter);
            txt.raycastTarget = false;

            return btn;
        }

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            throw new InvalidOperationException($"Kode hex tidak valid: '{hex}'.");
        }

        private static void SetRef(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                throw new InvalidOperationException($"Field SerializedProperty '{target.GetType().Name}.{fieldName}' tidak ditemukan.");
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
