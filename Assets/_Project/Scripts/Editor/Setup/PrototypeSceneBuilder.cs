using System.Collections.Generic;
using System.Linq;
using Arena.Gameplay.Characters;
using Arena.Gameplay.Debugging;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Arena.EditorTools.Setup
{
    /// <summary>
    /// Builds the Phase 1 prototype scene: a small low-poly arena with a central start area
    /// (24 spawn pads), a movement test course, scattered nature, lighting, fog and post-processing.
    /// Layout is deterministic (fixed random seed) so rebuilding always gives the same result.
    /// </summary>
    internal static class PrototypeSceneBuilder
    {
        private const int Seed = 1337;
        private const float ArenaSize = 180f;
        private const int TerrainCells = 90;
        private const float FlatRadius = 32f;
        private const int ParticipantCount = 24;
        private const float SpawnRingRadius = 6.5f;

        // Area reserved for the movement test course (no trees/rocks), in world XZ.
        private static readonly Rect TestCourseArea = new(14f, -14f, 20f, 30f);

        public static void Build(PrototypeAssets assets)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Transform lighting = CreateGroup("Lighting");
            Transform environment = CreateGroup("Environment");
            Transform gameplay = CreateGroup("Gameplay");

            CreateLighting(lighting);
            CreateTerrain(environment, assets.Grass, ArenaSize, TerrainCells, "SM_PrototypeTerrain", FlatRadius);
            Vector3 playerSpawn = CreateStartArea(environment, assets, SpawnRingRadius, true, out _);
            CreateTestCourse(environment, assets);
            CreateRuins(environment, assets);
            ScatterNature(environment, assets);
            CreatePlayerAndCamera(gameplay, assets, playerSpawn);

            EditorAssetUtility.EnsureFolder(ArenaEditorPaths.ScenesFolder);
            EditorSceneManager.SaveScene(scene, ArenaEditorPaths.PrototypeScene);
            Debug.Log($"[Arena Setup] Prototype scene saved to {ArenaEditorPaths.PrototypeScene}.");
        }

        /// <summary>Terrain height: flat in the middle, rolling hills further out, rising at the edge.</summary>
        public static float SampleTerrainHeight(float x, float z)
        {
            return SampleTerrainHeight(x, z, ArenaSize, FlatRadius);
        }

        /// <summary>Same terrain shape for any arena size (used by the prototype and the match arena).</summary>
        public static float SampleTerrainHeight(float x, float z, float arenaSize, float flatRadius)
        {
            float distance = Mathf.Sqrt(x * x + z * z);
            float hillFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(flatRadius, flatRadius + 25f, distance));
            float hills = Mathf.PerlinNoise(x * 0.025f + 100f, z * 0.025f + 100f) * 7f
                + Mathf.PerlinNoise(x * 0.08f + 50f, z * 0.08f + 50f) * 1.5f;
            float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(arenaSize * 0.38f, arenaSize * 0.5f, distance)) * 14f;
            return hills * hillFactor + rim;
        }

        internal static void CreateLighting(Transform parent)
        {
            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(parent, false);
            sunObject.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.58f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.22f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0085f;
            RenderSettings.fogColor = new Color(0.70f, 0.78f, 0.84f);

            var volumeObject = new GameObject("GlobalVolume");
            volumeObject.transform.SetParent(parent, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = UrpProjectConfigurator.GetOrCreatePrototypeVolumeProfile();
        }

        internal static MeshCollider CreateTerrain(Transform parent, Material material, float size, int cells, string meshName, float flatRadius)
        {
            Mesh mesh = LowPolyMeshBuilder.Terrain(meshName, size, cells, (x, z) => SampleTerrainHeight(x, z, size, flatRadius));
            mesh = EditorAssetUtility.SaveOrReplace(mesh, $"{ArenaEditorPaths.GeneratedMeshesFolder}/{meshName}.asset");

            var terrain = new GameObject("Terrain");
            terrain.transform.SetParent(parent, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = material;
            var collider = terrain.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            MarkStatic(terrain);
            return collider;
        }

        /// <param name="ringRadius">Distance of the 24 spawn pads from the center. Pads outside the central platform stand on the ground.</param>
        /// <param name="placeholderCache">Adds the small Phase 1 supply-cache blocks in the center (prototype scene).</param>
        internal static Vector3 CreateStartArea(Transform parent, PrototypeAssets assets, float ringRadius, bool placeholderCache, out List<Transform> spawnPoints)
        {
            const float platformRadius = 9f;
            const float platformTop = 0.3f;
            spawnPoints = new List<Transform>();
            Transform group = CreateGroup("StartArea", parent);

            GameObject platform = CreateMeshObject("CentralPlatform", group, assets.StartPlatformMesh, assets.Stone, new Vector3(0f, -0.05f, 0f));
            platform.AddComponent<MeshCollider>().sharedMesh = assets.StartPlatformMesh;
            MarkStatic(platform);

            // 24 spawn pads in a ring — one per participant (see GAME_DESIGN.md).
            Vector3 firstPad = Vector3.zero;
            for (int i = 0; i < ParticipantCount; i++)
            {
                float angle = (float)i / ParticipantCount * Mathf.PI * 2f;
                float padBase = ringRadius < platformRadius - 0.8f ? platformTop : 0f;
                var position = new Vector3(Mathf.Sin(angle) * ringRadius, padBase, Mathf.Cos(angle) * ringRadius);
                GameObject pad = CreateMeshObject($"SpawnPad_{i + 1:00}", group, assets.SpawnPadMesh, assets.SpawnPad, position);
                pad.transform.rotation = Quaternion.LookRotation(Flatten(-position));
                pad.AddComponent<MeshCollider>().sharedMesh = assets.SpawnPadMesh;
                MarkStatic(pad);

                var spawnPoint = new GameObject("SpawnPoint").transform;
                spawnPoint.SetParent(pad.transform, false);
                spawnPoint.localPosition = new Vector3(0f, 0.32f, 0f);
                spawnPoints.Add(spawnPoint);

                if (i == ParticipantCount / 4)
                {
                    firstPad = position + Vector3.up * 0.3f;
                }
            }

            if (!placeholderCache)
            {
                return firstPad;
            }

            // Central supply cache placeholder (the match arena uses MatchSceneBuilder's central loot cache instead).
            CreateBlock("SupplyCache", group, assets.TestYellow, new Vector3(0f, 0.9f, 0f), new Vector3(2f, 1.2f, 1.4f), Quaternion.Euler(0f, 20f, 0f));
            CreateBlock("SupplyCrate_A", group, assets.DarkStone, new Vector3(1.8f, 0.7f, 1.2f), new Vector3(0.8f, 0.8f, 0.8f), Quaternion.Euler(0f, 35f, 0f));
            CreateBlock("SupplyCrate_B", group, assets.DarkStone, new Vector3(-1.6f, 0.7f, -1.4f), new Vector3(0.8f, 0.8f, 0.8f), Quaternion.Euler(0f, -15f, 0f));

            return firstPad;
        }

        private static void CreateTestCourse(Transform parent, PrototypeAssets assets)
        {
            Transform group = CreateGroup("MovementTestCourse", parent);
            float x = TestCourseArea.xMin + 2f;

            // Ramps of increasing steepness. The CharacterController slope limit is 45°,
            // so the last ramp (55°) should NOT be walkable.
            float[] angles = { 15f, 30f, 45f, 55f };
            for (int i = 0; i < angles.Length; i++)
            {
                CreateRamp($"Ramp_{angles[i]:0}deg", group, i % 2 == 0 ? assets.TestOrange : assets.TestBlue,
                    new Vector3(x + i * 4f, 0f, -12f), angles[i], 7f, 3f);
            }

            // Staircase (0.25 m steps, below the 0.35 m step offset) up to a platform.
            const float stepHeight = 0.25f;
            const float stepDepth = 0.5f;
            const int stepCount = 8;
            for (int i = 0; i < stepCount; i++)
            {
                float height = stepHeight * (i + 1);
                CreateBlock($"Step_{i + 1:00}", group, assets.Stone,
                    new Vector3(x + 1.5f, height * 0.5f, -2f + i * stepDepth),
                    new Vector3(3f, height, stepDepth), Quaternion.identity);
            }

            float topHeight = stepHeight * stepCount;
            CreateBlock("StairsPlatform", group, assets.Stone,
                new Vector3(x + 1.5f, topHeight * 0.5f, -2f + stepCount * stepDepth + 1.75f),
                new Vector3(3f, topHeight, 4f), Quaternion.identity);

            // Jump boxes: 0.5 m and 1.0 m are reachable from the ground; 1.5 m and 2.0 m need chaining.
            float[] boxHeights = { 0.5f, 1f, 1.5f, 2f };
            for (int i = 0; i < boxHeights.Length; i++)
            {
                float height = boxHeights[i];
                CreateBlock($"JumpBox_{height:0.0}m", group, assets.TestYellow,
                    new Vector3(x + 7f + i * 2.6f, height * 0.5f, 0f),
                    new Vector3(2f, height, 2f), Quaternion.identity);
            }

            // Crouch tunnel: 1.4 m clearance. Standing height is 1.8 m, crouched 1.1 m.
            const float clearance = 1.4f;
            Vector3 tunnelCenter = new Vector3(x + 9f, 0f, 9f);
            CreateBlock("Tunnel_WallLeft", group, assets.DarkStone, tunnelCenter + new Vector3(-1.4f, 1f, 0f), new Vector3(0.6f, 2f, 6f), Quaternion.identity);
            CreateBlock("Tunnel_WallRight", group, assets.DarkStone, tunnelCenter + new Vector3(1.4f, 1f, 0f), new Vector3(0.6f, 2f, 6f), Quaternion.identity);
            CreateBlock("Tunnel_Roof", group, assets.DarkStone, tunnelCenter + new Vector3(0f, clearance + 0.3f, 0f), new Vector3(3.4f, 0.6f, 6f), Quaternion.identity);

            // Camera collision test: a long wall and a row of pillars.
            CreateBlock("CameraTest_Wall", group, assets.Stone, new Vector3(x + 15f, 2f, 8f), new Vector3(0.6f, 4f, 12f), Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                CreateBlock($"CameraTest_Pillar_{i + 1}", group, assets.TestBlue,
                    new Vector3(x + 2f + i * 2.2f, 2f, 14f), new Vector3(0.8f, 4f, 0.8f), Quaternion.identity);
            }
        }

        private static void CreateRuins(Transform parent, PrototypeAssets assets)
        {
            // A tiny "ancient ruins" point of interest to preview the art direction.
            Transform group = CreateGroup("POI_Ruins", parent);
            var center = new Vector3(-24f, 0f, 18f);
            var random = new System.Random(Seed + 1);

            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                Vector3 position = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 5f;
                position.y = SampleTerrainHeight(position.x, position.z) - 0.1f;

                // Some pillars are broken (shorter) for a weathered look.
                float height = i % 3 == 0 ? 1.2f + (float)random.NextDouble() : 3.5f + (float)random.NextDouble();
                GameObject pillar = CreateMeshObject($"Pillar_{i + 1}", group, assets.RuinPillarMesh, assets.Stone, position);
                pillar.transform.localScale = new Vector3(1f, height, 1f);
                pillar.transform.rotation = Quaternion.Euler((float)random.NextDouble() * 4f, (float)random.NextDouble() * 60f, 0f);
                var collider = pillar.AddComponent<CapsuleCollider>();
                collider.radius = 0.55f;
                collider.height = 1f;
                collider.center = new Vector3(0f, 0.5f, 0f);
                MarkStatic(pillar);
            }

            CreateBlock("Ruins_Floor", group, assets.DarkStone, center + new Vector3(0f, 0.05f, 0f), new Vector3(7f, 0.3f, 7f), Quaternion.Euler(0f, 12f, 0f));
        }

        private static void ScatterNature(Transform parent, PrototypeAssets assets)
        {
            Transform trees = CreateGroup("Trees", parent);
            Transform rocks = CreateGroup("Rocks", parent);
            var random = new System.Random(Seed);
            var occupied = new List<Vector2>();

            PlaceRandom(random, occupied, trees, assets.TreePrefabs, 140, 14f, ArenaSize * 0.47f, 2.6f, 0.8f, 1.4f);
            PlaceRandom(random, occupied, rocks, assets.RockPrefabs, 60, 12f, ArenaSize * 0.47f, 2f, 0.5f, 1.8f);
        }

        private static void PlaceRandom(System.Random random, List<Vector2> occupied, Transform parent, GameObject[] prefabs,
            int count, float minRadius, float maxRadius, float minSpacing, float minScale, float maxScale)
        {
            int placed = 0;
            int attempts = 0;

            while (placed < count && attempts < count * 20)
            {
                attempts++;
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                // sqrt for an even distribution over the ring's area.
                float radius = Mathf.Sqrt(Mathf.Lerp(minRadius * minRadius, maxRadius * maxRadius, (float)random.NextDouble()));
                var point = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);

                if (TestCourseArea.Contains(point) || IsNearRuins(point) || occupied.Any(o => (o - point).sqrMagnitude < minSpacing * minSpacing))
                {
                    continue;
                }

                occupied.Add(point);
                GameObject prefab = prefabs[random.Next(prefabs.Length)];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
                instance.transform.SetParent(parent, false);
                instance.transform.position = new Vector3(point.x, SampleTerrainHeight(point.x, point.y) - 0.05f, point.y);
                instance.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                float scale = Mathf.Lerp(minScale, maxScale, (float)random.NextDouble());
                instance.transform.localScale = Vector3.one * scale;
                MarkStatic(instance);
                placed++;
            }
        }

        private static bool IsNearRuins(Vector2 point)
        {
            return (point - new Vector2(-24f, 18f)).sqrMagnitude < 9f * 9f;
        }

        private static void CreatePlayerAndCamera(Transform parent, PrototypeAssets assets, Vector3 spawnPosition)
        {
            // The first-person player prefab contains its own camera rig (Main Camera + arms overlay camera).
            var player = (GameObject)PrefabUtility.InstantiatePrefab(assets.PlayerPrefab, parent.gameObject.scene);
            player.name = "Player";
            player.transform.SetParent(parent, false);
            // Face the center of the arena from the spawn pad.
            player.transform.SetPositionAndRotation(spawnPosition, Quaternion.LookRotation(Flatten(-spawnPosition)));

            var overlayObject = new GameObject("PrototypeDebugOverlay");
            overlayObject.transform.SetParent(parent, false);
            var overlay = overlayObject.AddComponent<PrototypeDebugOverlay>();
            EditorAssetUtility.SetReference(overlay, "_motor", player.GetComponent<CharacterMotor>());
            EditorAssetUtility.SetReference(overlay, "_stamina", player.GetComponent<Stamina>());
        }

        private static void CreateRamp(string name, Transform parent, Material material, Vector3 basePosition, float angle, float length, float width)
        {
            const float thickness = 0.4f;
            Quaternion rotation = Quaternion.Euler(-angle, 0f, 0f);

            // Place the ramp so its lower front edge rests on the ground at basePosition.
            Vector3 alongSlope = rotation * Vector3.forward;
            Vector3 slopeUp = rotation * Vector3.up;
            Vector3 center = basePosition + alongSlope * (length * 0.5f) - slopeUp * (thickness * 0.5f) + Vector3.up * 0.02f;

            CreateBlock(name, parent, material, center, new Vector3(width, thickness, length), rotation);
        }

        internal static GameObject CreateBlock(string name, Transform parent, Material material, Vector3 position, Vector3 scale, Quaternion rotation)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.SetPositionAndRotation(position, rotation);
            block.transform.localScale = scale;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            MarkStatic(block);
            return block;
        }

        internal static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        internal static Transform CreateGroup(string name, Transform parent = null)
        {
            var group = new GameObject(name);
            if (parent != null)
            {
                group.transform.SetParent(parent, false);
            }

            return group.transform;
        }

        /// <summary>Projects a vector onto the horizontal plane and normalizes it (falls back to forward).</summary>
        internal static Vector3 Flatten(Vector3 vector)
        {
            vector.y = 0f;
            return vector.sqrMagnitude > 0.0001f ? vector.normalized : Vector3.forward;
        }

        internal static void MarkStatic(GameObject go)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        /// <summary>Replaces the build scene list; the first scene is loaded when the game starts.</summary>
        internal static void SetBuildScenes(params string[] scenePaths)
        {
            EditorBuildSettings.scenes = scenePaths.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
        }
    }
}
