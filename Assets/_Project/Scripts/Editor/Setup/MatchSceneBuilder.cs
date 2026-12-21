using System.Collections.Generic;
using Arena.Gameplay.Characters.Appearance;
using Arena.Gameplay.Debugging;
using Arena.Gameplay.Match;
using Arena.Gameplay.World;
using Arena.UI.InGame;
using Arena.UI.MainMenu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Arena.EditorTools.Setup
{
    /// <summary>
    /// Builds the Phase 2 scenes:
    /// - MainMenu: character preview on a turntable + UI Toolkit menu (customization, friends, matchmaking).
    /// - Arena: terrain, start area with 24 spawn points, world generator (layout randomized per match seed),
    ///   match bootstrap and in-game UI.
    /// </summary>
    internal static class MatchSceneBuilder
    {
        private const float ArenaSize = 240f;
        private const int ArenaTerrainCells = 120;
        private const float BoundaryRadius = 104f;

        /// <summary>Distance of the spawn pads from the central loot cache: everybody has to run ~20 m to reach it.</summary>
        public const float SpawnRingRadius = 24f;

        /// <summary>The terrain stays flat up to this radius (start area + open field around the spawn ring).</summary>
        public const float FlatRadius = 42f;

        public static void BuildAll(PrototypeAssets assets)
        {
            // Only make sure the asset exists here. EditorSceneManager.NewScene unloads unused assets, which
            // invalidates in-memory references to ScriptableObjects, so every scene reloads them from disk.
            GetOrCreatePanelSettings();
            BuildMainMenu(assets);
            BuildArena(assets);
        }

        // ------------------------------------------------------------------ Main menu

        private static void BuildMainMenu(PrototypeAssets assets)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PanelSettings panelSettings = LoadRequired<PanelSettings>(ArenaEditorPaths.PanelSettings);

            Transform lighting = PrototypeSceneBuilder.CreateGroup("Lighting");
            Transform environment = PrototypeSceneBuilder.CreateGroup("Environment");
            Transform ui = PrototypeSceneBuilder.CreateGroup("UI");

            PrototypeSceneBuilder.CreateLighting(lighting);
            RenderSettings.fogDensity = 0.03f;

            // Camera looking at the character from the front (character faces +Z).
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, 5.2f), Quaternion.LookRotation(new Vector3(0f, -0.25f, -5.2f)));
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // Ground, pedestal and a few background props.
            Mesh ground = EditorAssetUtility.SaveOrReplace(
                LowPolyMeshBuilder.Frustum("SM_MenuGround", 24, 40f, 40f, 0.1f), $"{ArenaEditorPaths.GeneratedMeshesFolder}/SM_MenuGround.asset");
            PrototypeSceneBuilder.CreateMeshObject("Ground", environment, ground, assets.Grass, new Vector3(0f, -0.1f, 0f));
            Mesh pedestal = EditorAssetUtility.SaveOrReplace(
                LowPolyMeshBuilder.Frustum("SM_MenuPedestal", 10, 1.1f, 1f, 0.25f), $"{ArenaEditorPaths.GeneratedMeshesFolder}/SM_MenuPedestal.asset");
            PrototypeSceneBuilder.CreateMeshObject("Pedestal", environment, pedestal, assets.Stone, Vector3.zero);

            var random = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                float angle = Mathf.Lerp(-80f, 80f, i / 15f) * Mathf.Deg2Rad;
                float distance = 9f + (float)random.NextDouble() * 10f;
                var position = new Vector3(Mathf.Sin(angle) * distance, 0f, -Mathf.Cos(angle) * distance);
                GameObject[] pool = i % 4 == 0 ? assets.RockPrefabs : assets.TreePrefabs;
                var prop = (GameObject)PrefabUtility.InstantiatePrefab(pool[random.Next(pool.Length)], scene);
                prop.transform.SetParent(environment, false);
                prop.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                prop.transform.localScale = Vector3.one * (0.9f + (float)random.NextDouble() * 0.4f);
            }

            // Preview character on a turntable.
            var turntable = new GameObject("PreviewTurntable").transform;
            turntable.position = new Vector3(0f, 0.25f, 0f);
            var preview = (GameObject)PrefabUtility.InstantiatePrefab(assets.CharacterPreviewPrefab, scene);
            preview.transform.SetParent(turntable, false);

            // UI.
            var documentObject = new GameObject("MainMenuUI");
            documentObject.transform.SetParent(ui, false);
            UIDocument document = AddDocument(documentObject, panelSettings, ArenaEditorPaths.MainMenuUxml);
            var controller = documentObject.AddComponent<MainMenuController>();
            EditorAssetUtility.SetReference(controller, "_document", document);
            EditorAssetUtility.SetReference(controller, "_preview", preview.GetComponent<CharacterAppearanceApplier>());
            EditorAssetUtility.SetReference(controller, "_previewTurntable", turntable);
            CreateEventSystem(ui);

            Save(scene, ArenaEditorPaths.MainMenuScene);
        }

        // ------------------------------------------------------------------ Arena

        private static void BuildArena(PrototypeAssets assets)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PanelSettings panelSettings = LoadRequired<PanelSettings>(ArenaEditorPaths.PanelSettings);
            WorldGenerationProfile profile = LoadRequired<WorldGenerationProfile>(ArenaEditorPaths.WorldProfile);

            Transform lighting = PrototypeSceneBuilder.CreateGroup("Lighting");
            Transform environment = PrototypeSceneBuilder.CreateGroup("Environment");
            Transform gameplay = PrototypeSceneBuilder.CreateGroup("Gameplay");
            Transform ui = PrototypeSceneBuilder.CreateGroup("UI");

            PrototypeSceneBuilder.CreateLighting(lighting);
            MeshCollider ground = PrototypeSceneBuilder.CreateTerrain(environment, assets.Grass, ArenaSize, ArenaTerrainCells, "SM_ArenaTerrain", FlatRadius);
            PrototypeSceneBuilder.CreateStartArea(environment, assets, SpawnRingRadius, false, out List<Transform> spawnPoints);
            CreateCentralLoot(environment);
            CreateBoundary(environment);

            // Container for everything the generator creates at match start (empty in the saved scene).
            var generatedWorld = new GameObject("GeneratedWorld").transform;
            generatedWorld.SetParent(environment, false);

            var generatorObject = new GameObject("WorldGenerator");
            generatorObject.transform.SetParent(gameplay, false);
            var generator = generatorObject.AddComponent<ArenaWorldGenerator>();
            EditorAssetUtility.SetReference(generator, "_profile", profile);
            EditorAssetUtility.SetReference(generator, "_ground", ground);
            EditorAssetUtility.SetReference(generator, "_container", generatedWorld);

            var bootstrapObject = new GameObject("MatchBootstrap");
            bootstrapObject.transform.SetParent(gameplay, false);
            var bootstrap = bootstrapObject.AddComponent<MatchBootstrap>();
            EditorAssetUtility.SetReference(bootstrap, "_worldGenerator", generator);
            EditorAssetUtility.SetReference(bootstrap, "_playerPrefab", assets.PlayerPrefab);
            EditorAssetUtility.SetReferenceList(bootstrap, "_spawnPoints", spawnPoints);

            var overlayObject = new GameObject("PrototypeDebugOverlay");
            overlayObject.transform.SetParent(gameplay, false);
            var overlay = overlayObject.AddComponent<PrototypeDebugOverlay>();
            EditorAssetUtility.SetBool(overlay, "_visible", false);

            var documentObject = new GameObject("InGameUI");
            documentObject.transform.SetParent(ui, false);
            UIDocument document = AddDocument(documentObject, panelSettings, ArenaEditorPaths.InGameUxml);
            var controller = documentObject.AddComponent<InGameUIController>();
            EditorAssetUtility.SetReference(controller, "_document", document);
            EditorAssetUtility.SetReference(controller, "_match", bootstrap);
            CreateEventSystem(ui);

            Save(scene, ArenaEditorPaths.ArenaScene);
        }

        /// <summary>
        /// Central supply cache on the start platform: a ring of crates, barrels, sacks and weapon racks with
        /// <see cref="LootSpawnPoint"/> markers. The best loot (Rare) sits in the middle, so reaching it is risky.
        /// </summary>
        private static void CreateCentralLoot(Transform parent)
        {
            Transform group = PrototypeSceneBuilder.CreateGroup("CentralLoot", parent);
            Mesh box = EditorAssetUtility.GetOrCreateBoxMesh();
            Material wood = EditorAssetUtility.GetOrCreateFlatMaterial("Wood", PrototypePalette.Wood);
            Material darkWood = EditorAssetUtility.GetOrCreateFlatMaterial("DarkWood", PrototypePalette.DarkWood);
            Material hay = EditorAssetUtility.GetOrCreateFlatMaterial("Hay", PrototypePalette.Hay);
            Material accent = EditorAssetUtility.GetOrCreateFlatMaterial("Loot_Accent", new Color(0.95f, 0.62f, 0.22f));
            Material metal = EditorAssetUtility.GetOrCreateFlatMaterial("Loot_Metal", new Color(0.62f, 0.64f, 0.68f), 0.35f);
            Mesh barrel = EditorAssetUtility.SaveOrReplace(LowPolyMeshBuilder.Frustum("SM_Barrel", 8, 0.32f, 0.3f, 0.9f),
                $"{ArenaEditorPaths.GeneratedMeshesFolder}/World/SM_Barrel.asset");
            Mesh sack = EditorAssetUtility.SaveOrReplace(LowPolyMeshBuilder.Rock("SM_Sack", 17, 0.35f, new Vector3(1f, 0.8f, 1f), 0.12f),
                $"{ArenaEditorPaths.GeneratedMeshesFolder}/World/SM_Sack.asset");
            const float platformTop = 0.3f;

            // Centerpiece: big chest on a low dais with the rare loot points around it.
            Part(group, "Dais", box, darkWood, new Vector3(0f, platformTop + 0.1f, 0f), new Vector3(3.2f, 0.2f, 3.2f), 0f, true);
            Part(group, "Chest", box, accent, new Vector3(0f, platformTop + 0.6f, 0f), new Vector3(1.6f, 0.8f, 1f), 0f, true);
            Part(group, "Chest_Lid", box, wood, new Vector3(0f, platformTop + 1.05f, 0f), new Vector3(1.7f, 0.12f, 1.1f), 0f, true);
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
                LootPoint(group, $"Loot_Rare_{i}", new Vector3(Mathf.Sin(angle) * 2.1f, platformTop + 0.2f, Mathf.Cos(angle) * 2.1f), LootTier.Rare, 1f);
            }

            // Inner ring: alternating crate stacks, barrels, sacks and weapon racks, with gaps to run through.
            const int stations = 8;
            for (int i = 0; i < stations; i++)
            {
                float angleDegrees = i * (360f / stations) + 22.5f;
                float angle = angleDegrees * Mathf.Deg2Rad;
                var center = new Vector3(Mathf.Sin(angle) * 5.2f, platformTop, Mathf.Cos(angle) * 5.2f);
                Transform station = PrototypeSceneBuilder.CreateGroup($"Station_{i}", group);
                station.SetPositionAndRotation(center, Quaternion.Euler(0f, angleDegrees, 0f));

                switch (i % 4)
                {
                    case 0:
                        Part(station, "Crate_A", box, wood, new Vector3(-0.4f, 0.4f, 0f), Vector3.one * 0.8f, 8f, true);
                        Part(station, "Crate_B", box, darkWood, new Vector3(0.45f, 0.35f, 0.1f), Vector3.one * 0.7f, -12f, true);
                        Part(station, "Crate_C", box, wood, new Vector3(-0.3f, 1.1f, 0.05f), Vector3.one * 0.6f, 25f, true);
                        break;
                    case 1:
                        Part(station, "Barrel_A", barrel, darkWood, new Vector3(-0.35f, 0f, 0f), Vector3.one, 0f, true);
                        Part(station, "Barrel_B", barrel, darkWood, new Vector3(0.4f, 0f, 0.15f), Vector3.one, 40f, true);
                        Part(station, "Barrel_Band", box, metal, new Vector3(-0.35f, 0.62f, 0f), new Vector3(0.66f, 0.06f, 0.66f), 0f, false);
                        break;
                    case 2:
                        // Weapon rack (equipment pickups will appear here in the combat phase).
                        Part(station, "Rack_PostL", box, darkWood, new Vector3(-0.8f, 0.6f, 0f), new Vector3(0.12f, 1.2f, 0.12f), 0f, true);
                        Part(station, "Rack_PostR", box, darkWood, new Vector3(0.8f, 0.6f, 0f), new Vector3(0.12f, 1.2f, 0.12f), 0f, true);
                        Part(station, "Rack_Bar", box, wood, new Vector3(0f, 1.05f, 0f), new Vector3(1.8f, 0.1f, 0.1f), 0f, true);
                        Part(station, "Rack_Base", box, wood, new Vector3(0f, 0.08f, 0f), new Vector3(1.8f, 0.16f, 0.5f), 0f, true);
                        for (int s = 0; s < 3; s++)
                        {
                            Part(station, $"Pole_{s}", box, metal, new Vector3(-0.5f + s * 0.5f, 0.6f, 0.05f), new Vector3(0.05f, 1.1f, 0.05f), 0f, false);
                        }

                        break;
                    default:
                        Part(station, "Sack_A", sack, hay, new Vector3(-0.3f, 0.25f, 0f), Vector3.one, 0f, false);
                        Part(station, "Sack_B", sack, hay, new Vector3(0.35f, 0.22f, 0.2f), Vector3.one * 0.85f, 60f, false);
                        Part(station, "Crate", box, wood, new Vector3(0.1f, 0.3f, -0.45f), Vector3.one * 0.6f, 15f, true);
                        break;
                }

                // Loot in front of each station (facing outward, toward the spawn ring).
                LootPoint(station, "Loot_Good", new Vector3(0f, 0f, 1.1f), LootTier.Good, 1f);
            }

            // Outer scattered loot at the platform edge: quick, low-value grabs for players who avoid the center.
            for (int i = 0; i < 12; i++)
            {
                float angle = (i * 30f + 7.5f) * Mathf.Deg2Rad;
                LootPoint(group, $"Loot_Common_{i}", new Vector3(Mathf.Sin(angle) * 7.8f, platformTop, Mathf.Cos(angle) * 7.8f), LootTier.Common, 0.6f);
            }
        }

        private static void Part(Transform parent, string name, Mesh mesh, Material material, Vector3 localPosition, Vector3 localScale, float yaw, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider)
            {
                var meshCollider = go.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = mesh;
                meshCollider.convex = true;
            }

            PrototypeSceneBuilder.MarkStatic(go);
        }

        private static void LootPoint(Transform parent, string name, Vector3 localPosition, LootTier tier, float chance)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<LootSpawnPoint>().Configure(tier, chance);
        }

        /// <summary>Invisible ring of walls so players cannot leave the playable area.</summary>
        private static void CreateBoundary(Transform parent)
        {
            Transform group = PrototypeSceneBuilder.CreateGroup("ArenaBoundary", parent);
            const int segments = 40;
            float segmentLength = 2f * Mathf.PI * BoundaryRadius / segments + 1f;
            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                var position = new Vector3(Mathf.Sin(angle) * BoundaryRadius, 15f, Mathf.Cos(angle) * BoundaryRadius);
                var wall = new GameObject($"Wall_{i:00}");
                wall.transform.SetParent(group, false);
                wall.transform.SetPositionAndRotation(position, Quaternion.LookRotation(PrototypeSceneBuilder.Flatten(-position)));
                wall.AddComponent<BoxCollider>().size = new Vector3(segmentLength, 60f, 1f);
            }
        }

        // ------------------------------------------------------------------ Shared

        private static PanelSettings GetOrCreatePanelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(ArenaEditorPaths.PanelSettings);
            if (settings == null)
            {
                EditorAssetUtility.EnsureFolder(System.IO.Path.GetDirectoryName(ArenaEditorPaths.PanelSettings)?.Replace('\\', '/'));
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, ArenaEditorPaths.PanelSettings);
            }

            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ArenaEditorPaths.RuntimeTheme);
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static UIDocument AddDocument(GameObject host, PanelSettings panelSettings, string uxmlPath)
        {
            var document = host.AddComponent<UIDocument>();
            EditorAssetUtility.SetReference(document, "m_PanelSettings", panelSettings);
            EditorAssetUtility.SetReference(document, "sourceAsset", LoadRequired<VisualTreeAsset>(uxmlPath));

            if (document.panelSettings == null || document.visualTreeAsset == null)
            {
                Debug.LogError($"[Arena Setup] UI document on '{host.name}' is not fully configured (panel settings or UXML missing).", host);
            }

            return document;
        }

        private static T LoadRequired<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                Debug.LogError($"[Arena Setup] Required asset missing: {path}");
            }

            return asset;
        }

        private static void CreateEventSystem(Transform parent)
        {
            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(parent, false);
            eventSystemObject.AddComponent<EventSystem>();
            var module = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private static void Save(Scene scene, string path)
        {
            EditorAssetUtility.EnsureFolder(ArenaEditorPaths.ScenesFolder);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[Arena Setup] Scene saved to {path}.");
        }
    }
}
