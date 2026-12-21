using UnityEditor;
using UnityEngine;

namespace Arena.EditorTools.Setup
{
    /// <summary>All generated prefabs used by the world generation profile.</summary>
    internal sealed class WorldPrefabs
    {
        public GameObject HouseSmall;
        public GameObject HouseLarge;
        public GameObject HouseRuined;
        public GameObject Shed;
        public GameObject Watchtower;
        public GameObject Well;
        public GameObject RuinAltar;
        public GameObject RuinArch;
        public GameObject[] RuinPillars;
        public GameObject RuinWall;

        public GameObject Fence;
        public GameObject StoneWall;
        public GameObject FallenLog;
        public GameObject Barricade;
        public GameObject CrateStack;
        public GameObject Boulder;

        public GameObject[] Trees;
        public GameObject[] Rocks;
        public GameObject DeadTree;
        public GameObject Stump;
        public GameObject Bush;
        public GameObject GrassTuft;
        public GameObject Flowers;
    }

    /// <summary>
    /// Generates the low-poly structures (enterable houses, shed, watchtower, well, ruins),
    /// obstacles (fences, walls, logs, barricades, crates, boulders) and extra nature prefabs.
    /// All structures face +Z (door side) and have their origin on the ground; foundations extend
    /// below ground so they sit nicely on uneven terrain.
    /// </summary>
    internal static class WorldPrefabGenerator
    {
        private const float WallThickness = 0.25f;
        private const float FloorTop = 0.2f;

        private static Material _plaster;
        private static Material _wood;
        private static Material _darkWood;
        private static Material _roofRed;
        private static Material _roofSlate;
        private static Material _stone;
        private static Material _darkStone;
        private static Material _mossStone;
        private static Material _window;
        private static Material _hay;
        private static Mesh _box;
        private static Mesh _gable;

        public static WorldPrefabs Generate(PrototypeAssets prototype)
        {
            LoadSharedAssets();

            var prefabs = new WorldPrefabs
            {
                HouseSmall = BuildHouse("PF_House_Small", 5f, 4.5f, 2.8f, 1.6f, _roofRed, ridgeAlongX: false, porch: false, divider: false),
                HouseLarge = BuildHouse("PF_House_Large", 7.5f, 6f, 3f, 2f, _roofSlate, ridgeAlongX: true, porch: true, divider: true),
                HouseRuined = BuildRuinedHouse(),
                Shed = BuildShed(),
                Watchtower = BuildWatchtower(),
                Well = BuildWell(),
                RuinAltar = BuildRuinAltar(),
                RuinArch = BuildRuinArch(),
                RuinPillars = new[]
                {
                    BuildRuinPillar("PF_Ruin_Pillar_A", 1.4f, 11),
                    BuildRuinPillar("PF_Ruin_Pillar_B", 2.6f, 23),
                    BuildRuinPillar("PF_Ruin_Pillar_C", 3.8f, 37),
                },
                RuinWall = BuildRuinWall(),

                Fence = BuildFence(),
                StoneWall = BuildStoneWall(),
                FallenLog = BuildFallenLog(),
                Barricade = BuildBarricade(),
                CrateStack = BuildCrateStack(),
                Boulder = BuildBoulder(),

                Trees = prototype.TreePrefabs,
                Rocks = prototype.RockPrefabs,
                DeadTree = BuildDeadTree(),
                Stump = BuildStump(),
                Bush = BuildBush(),
                GrassTuft = BuildGrassTuft(),
                Flowers = BuildFlowers(),
            };

            AssetDatabase.SaveAssets();
            return prefabs;
        }

        private static void LoadSharedAssets()
        {
            _plaster = Mat("Plaster", PrototypePalette.Plaster);
            _wood = Mat("Wood", PrototypePalette.Wood);
            _darkWood = Mat("DarkWood", PrototypePalette.DarkWood);
            _roofRed = Mat("Roof_Red", PrototypePalette.RoofRed);
            _roofSlate = Mat("Roof_Slate", PrototypePalette.RoofSlate);
            _stone = Mat("Stone", PrototypePalette.Stone);
            _darkStone = Mat("DarkStone", PrototypePalette.DarkStone);
            _mossStone = Mat("MossStone", PrototypePalette.MossStone);
            _window = Mat("Window", PrototypePalette.Window);
            _hay = Mat("Hay", PrototypePalette.Hay);
            _box = EditorAssetUtility.GetOrCreateBoxMesh();
            _gable = EditorAssetUtility.GetOrCreateGableMesh();
        }

        // ------------------------------------------------------------------ Structures

        private static GameObject BuildHouse(string name, float width, float depth, float height, float roofHeight,
            Material roofMaterial, bool ridgeAlongX, bool porch, bool divider)
        {
            var root = new GameObject(name);
            Transform t = root.transform;

            Foundation(t, width, depth);
            BuildWalls(t, width, depth, height, _plaster, 1.3f, 2.3f, null);

            if (divider)
            {
                // Interior wall with a doorway, splitting the house into two rooms.
                float z = -depth * 0.1f;
                float inner = width - WallThickness * 2f;
                const float gap = 1.2f;
                float piece = (inner - gap) * 0.5f;
                Block(t, "Divider_L", _plaster, new Vector3(-(gap + piece) * 0.5f, FloorTop + height * 0.5f, z), new Vector3(piece, height, 0.15f));
                Block(t, "Divider_R", _plaster, new Vector3((gap + piece) * 0.5f, FloorTop + height * 0.5f, z), new Vector3(piece, height, 0.15f));
            }

            // Decorative windows.
            for (int side = -1; side <= 1; side += 2)
            {
                Block(t, side < 0 ? "Window_L" : "Window_R", _window,
                    new Vector3(side * (width * 0.5f + 0.01f), FloorTop + 1.55f, 0f), new Vector3(0.06f, 0.8f, 0.9f), false);
            }

            Block(t, "Window_Back", _window, new Vector3(0f, FloorTop + 1.55f, -depth * 0.5f - 0.01f), new Vector3(0.9f, 0.8f, 0.06f), false);

            // Gable roof.
            float roofY = FloorTop + height;
            if (ridgeAlongX)
            {
                Gable(t, "Roof", roofMaterial, new Vector3(0f, roofY, 0f), new Vector3(depth + 0.7f, roofHeight, width + 0.7f), 90f);
            }
            else
            {
                Gable(t, "Roof", roofMaterial, new Vector3(0f, roofY, 0f), new Vector3(width + 0.7f, roofHeight, depth + 0.7f), 0f);
            }

            Block(t, "Chimney", _darkStone, new Vector3(width * 0.25f, roofY + roofHeight * 0.55f, -depth * 0.2f), new Vector3(0.5f, roofHeight * 1.1f, 0.5f));

            // Interior props (future loot spots).
            Block(t, "Table", _wood, new Vector3(-width * 0.22f, FloorTop + 0.4f, -depth * 0.25f), new Vector3(1.2f, 0.8f, 0.7f));
            Block(t, "Crate", _darkWood, new Vector3(width * 0.3f, FloorTop + 0.35f, -depth * 0.3f), new Vector3(0.7f, 0.7f, 0.7f));

            if (porch)
            {
                Block(t, "Porch", _wood, new Vector3(0f, 0.1f, depth * 0.5f + 0.9f), new Vector3(3f, 0.2f, 1.6f));
                Block(t, "PorchPost_L", _darkWood, new Vector3(-1.35f, 1.3f, depth * 0.5f + 1.55f), new Vector3(0.15f, 2.4f, 0.15f));
                Block(t, "PorchPost_R", _darkWood, new Vector3(1.35f, 1.3f, depth * 0.5f + 1.55f), new Vector3(0.15f, 2.4f, 0.15f));
                Block(t, "PorchRoof", roofMaterial, new Vector3(0f, 2.55f, depth * 0.5f + 0.9f), new Vector3(3.3f, 0.12f, 1.9f), Quaternion.Euler(12f, 0f, 0f));
            }
            else
            {
                Block(t, "Doorstep", _stone, new Vector3(0f, 0.05f, depth * 0.5f + 0.35f), new Vector3(1.6f, 0.2f, 0.6f));
            }

            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildRuinedHouse()
        {
            var root = new GameObject("PF_House_Ruined");
            Transform t = root.transform;
            const float width = 6f;
            const float depth = 5f;

            Foundation(t, width, depth);
            // Heights per piece: back L/M/R, left front/back, right front/back, front L/R, lintel (0 = missing).
            BuildWalls(t, width, depth, 2.6f, _mossStone, 1.4f, 2.2f, new[] { 2.4f, 1.1f, 0.5f, 2.0f, 0.9f, 2.4f, 1.6f, 1.5f, 2.3f, 0f });

            Block(t, "Rubble_A", _mossStone, new Vector3(1.2f, FloorTop + 0.25f, -0.8f), new Vector3(0.9f, 0.5f, 0.6f), Quaternion.Euler(8f, 30f, 12f));
            Block(t, "Rubble_B", _mossStone, new Vector3(-1.6f, FloorTop + 0.2f, 0.6f), new Vector3(0.7f, 0.4f, 0.5f), Quaternion.Euler(-10f, 65f, 5f));
            Block(t, "Rubble_C", _stone, new Vector3(2.2f, 0.25f, 3.2f), new Vector3(0.8f, 0.5f, 0.6f), Quaternion.Euler(0f, 15f, 18f));
            Block(t, "FallenBeam", _darkWood, new Vector3(0.2f, FloorTop + 0.9f, -0.5f), new Vector3(0.25f, 0.25f, 4.6f), Quaternion.Euler(22f, 35f, 0f));

            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildShed()
        {
            var root = new GameObject("PF_Shed");
            Transform t = root.transform;
            const float width = 4f;
            const float depth = 3.2f;
            const float height = 2.4f;

            Foundation(t, width, depth);
            Block(t, "Wall_Back", _wood, new Vector3(0f, FloorTop + height * 0.5f, -depth * 0.5f + 0.1f), new Vector3(width, height, 0.2f));
            Block(t, "Wall_Left", _wood, new Vector3(-width * 0.5f + 0.1f, FloorTop + height * 0.5f, 0f), new Vector3(0.2f, height, depth));
            Block(t, "Wall_Right", _wood, new Vector3(width * 0.5f - 0.1f, FloorTop + height * 0.5f, 0f), new Vector3(0.2f, height, depth));
            Block(t, "Post_L", _darkWood, new Vector3(-width * 0.5f + 0.1f, FloorTop + height * 0.5f, depth * 0.5f), new Vector3(0.2f, height, 0.2f));
            Block(t, "Post_R", _darkWood, new Vector3(width * 0.5f - 0.1f, FloorTop + height * 0.5f, depth * 0.5f), new Vector3(0.2f, height, 0.2f));
            Block(t, "Roof", _roofSlate, new Vector3(0f, FloorTop + height + 0.15f, 0.1f), new Vector3(width + 0.6f, 0.15f, depth + 0.8f), Quaternion.Euler(-10f, 0f, 0f));
            Block(t, "Hay_A", _hay, new Vector3(-0.9f, FloorTop + 0.35f, -0.7f), new Vector3(1.2f, 0.7f, 0.8f));
            Block(t, "Hay_B", _hay, new Vector3(-0.8f, FloorTop + 1.05f, -0.75f), new Vector3(1.1f, 0.7f, 0.8f), Quaternion.Euler(0f, 8f, 0f));
            Block(t, "Hay_C", _hay, new Vector3(0.9f, FloorTop + 0.35f, -0.8f), new Vector3(1.2f, 0.7f, 0.8f), Quaternion.Euler(0f, -6f, 0f));

            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildWatchtower()
        {
            var root = new GameObject("PF_Watchtower");
            Transform t = root.transform;
            const float platformHeight = 4f;
            const float half = 1.7f;
            const float platformTop = platformHeight + 0.125f;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Block(t, $"Leg_{x}_{z}", _darkWood, new Vector3(x * half, platformHeight * 0.5f - 0.3f, z * half), new Vector3(0.3f, platformHeight + 0.6f, 0.3f));
                    Block(t, $"RoofPost_{x}_{z}", _darkWood, new Vector3(x * half, platformTop + 1.1f, z * half), new Vector3(0.15f, 2.2f, 0.15f));
                }
            }

            Block(t, "Brace_A", _darkWood, new Vector3(0f, 1.8f, -half), new Vector3(0.12f, 0.12f, 4.6f), Quaternion.Euler(0f, 90f, 40f));
            Block(t, "Brace_B", _darkWood, new Vector3(-half, 1.8f, 0f), new Vector3(0.12f, 0.12f, 4.6f), Quaternion.Euler(40f, 0f, 0f));
            Block(t, "Platform", _wood, new Vector3(0f, platformHeight, 0f), new Vector3(half * 2f + 0.4f, 0.25f, half * 2f + 0.4f));

            // Railings on three sides; the front (+Z) is open where the ramp arrives.
            float span = half * 2f + 0.4f;
            Block(t, "Rail_Back", _wood, new Vector3(0f, platformTop + 0.5f, -half - 0.1f), new Vector3(span, 0.6f, 0.1f));
            Block(t, "Rail_Left", _wood, new Vector3(-half - 0.1f, platformTop + 0.5f, 0f), new Vector3(0.1f, 0.6f, span));
            Block(t, "Rail_Right", _wood, new Vector3(half + 0.1f, platformTop + 0.5f, 0f), new Vector3(0.1f, 0.6f, span));

            Gable(t, "Roof", _roofRed, new Vector3(0f, platformTop + 2.2f, 0f), new Vector3(half * 2f + 1f, 1.3f, half * 2f + 1f), 0f);

            // Ramp up to the platform (26 degrees, well below the 45 degree slope limit).
            const float angle = 26f;
            float run = platformTop / Mathf.Tan(angle * Mathf.Deg2Rad);
            float length = platformTop / Mathf.Sin(angle * Mathf.Deg2Rad);
            // Positive X rotation tilts +Z downward, so the ramp descends away from the tower.
            Quaternion rampRotation = Quaternion.Euler(angle, 0f, 0f);
            var topSurfaceCenter = new Vector3(0f, platformTop * 0.5f, half + 0.2f + run * 0.5f);
            Vector3 rampCenter = topSurfaceCenter - rampRotation * Vector3.up * 0.1f;
            Block(t, "Ramp", _wood, rampCenter, new Vector3(1.4f, 0.2f, length + 0.3f), rampRotation);

            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildWell()
        {
            var root = new GameObject("PF_Well");
            Transform t = root.transform;

            Mesh ring = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Well_Ring", 10, 1.05f, 1f, 1.2f), "SM_Well_Ring");
            Mesh water = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Well_Water", 10, 0.85f, 0.85f, 0.05f), "SM_Well_Water");
            MeshObject(t, "Ring", ring, _stone, new Vector3(0f, -0.4f, 0f), Quaternion.identity, Vector3.one, true);
            MeshObject(t, "Water", water, _window, new Vector3(0f, 0.6f, 0f), Quaternion.identity, Vector3.one, false);
            Block(t, "Post_L", _darkWood, new Vector3(-0.85f, 1.4f, 0f), new Vector3(0.15f, 1.6f, 0.15f));
            Block(t, "Post_R", _darkWood, new Vector3(0.85f, 1.4f, 0f), new Vector3(0.15f, 1.6f, 0.15f));
            Block(t, "Crank", _darkWood, new Vector3(0f, 1.9f, 0f), new Vector3(1.8f, 0.1f, 0.1f));
            Gable(t, "Roof", _roofRed, new Vector3(0f, 2.15f, 0f), new Vector3(1.5f, 0.7f, 2.2f), 90f);

            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildRuinAltar()
        {
            var root = new GameObject("PF_Ruin_Altar");
            Transform t = root.transform;
            Block(t, "Base", _darkStone, new Vector3(0f, 0f, 0f), new Vector3(6f, 0.6f, 6f));
            Block(t, "Step", _stone, new Vector3(0f, 0.35f, 0f), new Vector3(4f, 0.4f, 4f));
            Block(t, "Altar", _mossStone, new Vector3(0f, 0.95f, 0f), new Vector3(1.8f, 0.8f, 1.1f));
            Block(t, "Altar_Top", _stone, new Vector3(0f, 1.4f, 0f), new Vector3(2.1f, 0.15f, 1.3f));
            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildRuinArch()
        {
            var root = new GameObject("PF_Ruin_Arch");
            Transform t = root.transform;
            Block(t, "Pillar_L", _mossStone, new Vector3(-1.8f, 1.9f, 0f), new Vector3(0.8f, 4.2f, 0.8f));
            Block(t, "Pillar_R", _mossStone, new Vector3(1.8f, 1.9f, 0f), new Vector3(0.8f, 4.2f, 0.8f));
            Block(t, "Lintel", _stone, new Vector3(0f, 4.2f, 0f), new Vector3(4.6f, 0.7f, 0.9f));
            Block(t, "Fallen", _mossStone, new Vector3(2.4f, 0.3f, 1.6f), new Vector3(0.8f, 0.8f, 1.6f), Quaternion.Euler(0f, 30f, 80f));
            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildRuinPillar(string name, float height, int seed)
        {
            var root = new GameObject(name);
            Transform t = root.transform;
            var random = new System.Random(seed);
            Mesh column = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Ruin_Column", 6, 0.45f, 0.4f, 1f), "SM_Ruin_Column");
            MeshObject(t, "Column", column, _stone, new Vector3(0f, -0.3f, 0f), Quaternion.Euler(0f, 0f, (float)random.NextDouble() * 5f),
                new Vector3(1f, height + 0.3f, 1f), true);
            Block(t, "Base", _darkStone, Vector3.zero, new Vector3(1.2f, 0.4f, 1.2f));
            Block(t, "Chunk", _mossStone, new Vector3(0.9f, 0.2f, 0.5f), new Vector3(0.6f, 0.4f, 0.5f), Quaternion.Euler(0f, (float)random.NextDouble() * 90f, 10f));
            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        private static GameObject BuildRuinWall()
        {
            var root = new GameObject("PF_Ruin_Wall");
            Transform t = root.transform;
            float[] heights = { 2.2f, 1.6f, 2.6f, 1.0f, 0.6f };
            for (int i = 0; i < heights.Length; i++)
            {
                Block(t, $"Segment_{i}", i % 2 == 0 ? _mossStone : _stone, new Vector3(-2f + i, heights[i] * 0.5f - 0.2f, 0f), new Vector3(1f, heights[i] + 0.4f, 0.7f));
            }

            return Save(root, ArenaEditorPaths.StructurePrefabsFolder);
        }

        // ------------------------------------------------------------------ Obstacles

        private static GameObject BuildFence()
        {
            var root = new GameObject("PF_Fence");
            Transform t = root.transform;
            for (int i = 0; i < 3; i++)
            {
                Block(t, $"Post_{i}", _darkWood, new Vector3(-2f + i * 2f, 0.55f, 0f), new Vector3(0.15f, 1.3f, 0.15f));
            }

            Block(t, "Rail_Top", _wood, new Vector3(0f, 0.95f, 0f), new Vector3(4.2f, 0.12f, 0.08f));
            Block(t, "Rail_Bottom", _wood, new Vector3(0f, 0.5f, 0f), new Vector3(4.2f, 0.12f, 0.08f), Quaternion.Euler(0f, 0f, 3f));
            return Save(root, ArenaEditorPaths.ObstaclePrefabsFolder);
        }

        private static GameObject BuildStoneWall()
        {
            var root = new GameObject("PF_StoneWall");
            Transform t = root.transform;
            var random = new System.Random(7);
            for (int i = 0; i < 5; i++)
            {
                float h = 0.8f + (float)random.NextDouble() * 0.3f;
                Block(t, $"Stone_{i}", i % 2 == 0 ? _stone : _mossStone, new Vector3(-2f + i, h * 0.5f - 0.1f, (float)random.NextDouble() * 0.1f),
                    new Vector3(1.05f, h, 0.7f), Quaternion.Euler(0f, (float)random.NextDouble() * 8f - 4f, 0f));
            }

            return Save(root, ArenaEditorPaths.ObstaclePrefabsFolder);
        }

        private static GameObject BuildFallenLog()
        {
            var root = new GameObject("PF_FallenLog");
            Transform t = root.transform;
            Material bark = Mat("Bark", PrototypePalette.Bark);
            Mesh log = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Log", 8, 0.38f, 0.32f, 5f), "SM_Log");
            MeshObject(t, "Log", log, bark, new Vector3(-2.5f, 0.3f, 0f), Quaternion.Euler(0f, 0f, -90f), Vector3.one, true);
            Mesh branch = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Branch", 5, 0.09f, 0.04f, 1f), "SM_Branch");
            MeshObject(t, "Branch", branch, bark, new Vector3(0.6f, 0.55f, 0f), Quaternion.Euler(35f, 0f, -20f), Vector3.one, false);
            return Save(root, ArenaEditorPaths.ObstaclePrefabsFolder);
        }

        private static GameObject BuildBarricade()
        {
            var root = new GameObject("PF_Barricade");
            Transform t = root.transform;
            Block(t, "Beam_A", _darkWood, new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 0.2f, 2.6f), Quaternion.Euler(30f, 90f, 0f));
            Block(t, "Beam_B", _darkWood, new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 0.2f, 2.6f), Quaternion.Euler(-30f, 90f, 0f));
            Block(t, "Plank_A", _wood, new Vector3(0f, 0.45f, 0.15f), new Vector3(2.8f, 0.3f, 0.06f), Quaternion.Euler(0f, 0f, 6f));
            Block(t, "Plank_B", _wood, new Vector3(0f, 0.95f, 0.15f), new Vector3(2.6f, 0.3f, 0.06f), Quaternion.Euler(0f, 0f, -4f));
            return Save(root, ArenaEditorPaths.ObstaclePrefabsFolder);
        }

        private static GameObject BuildCrateStack()
        {
            var root = new GameObject("PF_CrateStack");
            Transform t = root.transform;
            Block(t, "Crate_A", _wood, new Vector3(-0.5f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f));
            Block(t, "Crate_B", _darkWood, new Vector3(0.5f, 0.4f, 0.1f), new Vector3(0.8f, 0.8f, 0.8f), Quaternion.Euler(0f, 12f, 0f));
            Block(t, "Crate_C", _wood, new Vector3(-0.35f, 1.3f, 0.05f), new Vector3(0.8f, 0.8f, 0.8f), Quaternion.Euler(0f, -18f, 0f));
            return Save(root, ArenaEditorPaths.ObstaclePrefabsFolder);
        }

        private static GameObject BuildBoulder()
        {
            var root = new GameObject("PF_Boulder");
            Mesh mesh = SaveMesh(LowPolyMeshBuilder.Rock("SM_Boulder", 99, 1f, new Vector3(2.4f, 1.7f, 2.1f), 0.22f), "SM_Boulder");
            MeshObject(root.transform, "Mesh", mesh, Mat("Rock", PrototypePalette.Rock), new Vector3(0f, 0.6f, 0f), Quaternion.identity, Vector3.one, true);
            return Save(root, ArenaEditorPaths.ObstaclePrefabsFolder);
        }

        // ------------------------------------------------------------------ Nature

        private static GameObject BuildDeadTree()
        {
            var root = new GameObject("PF_Tree_Dead");
            Transform t = root.transform;
            Material deadWood = Mat("DeadWood", PrototypePalette.DeadWood);
            Mesh trunk = SaveMesh(LowPolyMeshBuilder.Frustum("SM_DeadTree_Trunk", 6, 0.3f, 0.1f, 4.5f), "SM_DeadTree_Trunk");
            Mesh branch = SaveMesh(LowPolyMeshBuilder.Frustum("SM_DeadTree_Branch", 5, 0.1f, 0.03f, 1.6f), "SM_DeadTree_Branch");
            MeshObject(t, "Trunk", trunk, deadWood, Vector3.zero, Quaternion.identity, Vector3.one, false);
            MeshObject(t, "Branch_A", branch, deadWood, new Vector3(0f, 2.4f, 0f), Quaternion.Euler(0f, 0f, -50f), Vector3.one, false);
            MeshObject(t, "Branch_B", branch, deadWood, new Vector3(0f, 3.2f, 0f), Quaternion.Euler(45f, 60f, 0f), Vector3.one * 0.8f, false);
            AddCapsule(root, 0.3f, 3f);
            return Save(root, ArenaEditorPaths.NaturePrefabsFolder);
        }

        private static GameObject BuildStump()
        {
            var root = new GameObject("PF_Stump");
            Mesh stump = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Stump", 7, 0.42f, 0.34f, 0.55f), "SM_Stump");
            MeshObject(root.transform, "Stump", stump, Mat("Bark", PrototypePalette.Bark), Vector3.zero, Quaternion.identity, Vector3.one, false);
            Mesh top = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Stump_Top", 7, 0.3f, 0.3f, 0.02f), "SM_Stump_Top");
            MeshObject(root.transform, "Rings", top, _hay, new Vector3(0f, 0.55f, 0f), Quaternion.identity, Vector3.one, false);
            AddCapsule(root, 0.38f, 0.6f);
            return Save(root, ArenaEditorPaths.NaturePrefabsFolder);
        }

        private static GameObject BuildBush()
        {
            var root = new GameObject("PF_Bush");
            Material bush = Mat("Bush", PrototypePalette.Bush);
            Mesh a = SaveMesh(LowPolyMeshBuilder.Rock("SM_Bush_A", 41, 0.7f, new Vector3(1.2f, 0.75f, 1.1f), 0.2f), "SM_Bush_A");
            Mesh b = SaveMesh(LowPolyMeshBuilder.Rock("SM_Bush_B", 42, 0.5f, new Vector3(1f, 0.8f, 1f), 0.2f), "SM_Bush_B");
            MeshObject(root.transform, "Clump_A", a, bush, new Vector3(0f, 0.35f, 0f), Quaternion.identity, Vector3.one, false);
            MeshObject(root.transform, "Clump_B", b, bush, new Vector3(0.55f, 0.3f, 0.2f), Quaternion.identity, Vector3.one, false);
            return Save(root, ArenaEditorPaths.NaturePrefabsFolder);
        }

        private static GameObject BuildGrassTuft()
        {
            var root = new GameObject("PF_GrassTuft");
            Material grass = Mat("GrassLight", PrototypePalette.GrassLight);
            Mesh blade = SaveMesh(LowPolyMeshBuilder.Frustum("SM_GrassBlade", 3, 0.06f, 0f, 0.55f, false), "SM_GrassBlade");
            for (int i = 0; i < 5; i++)
            {
                float degrees = i * 72f;
                float a = degrees * Mathf.Deg2Rad;
                MeshObject(root.transform, $"Blade_{i}", blade, grass, new Vector3(Mathf.Cos(a) * 0.08f, 0f, Mathf.Sin(a) * 0.08f),
                    Quaternion.Euler(Mathf.Sin(a) * 18f, degrees, -Mathf.Cos(a) * 18f), new Vector3(1f, 0.8f + i * 0.1f, 1f), false);
            }

            return Save(root, ArenaEditorPaths.NaturePrefabsFolder);
        }

        private static GameObject BuildFlowers()
        {
            var root = new GameObject("PF_Flowers");
            Material stem = Mat("GrassLight", PrototypePalette.GrassLight);
            Material[] petals =
            {
                Mat("Flower_Red", PrototypePalette.FlowerRed),
                Mat("Flower_Yellow", PrototypePalette.FlowerYellow),
                Mat("Flower_White", PrototypePalette.FlowerWhite),
            };
            Mesh head = SaveMesh(LowPolyMeshBuilder.Rock("SM_FlowerHead", 5, 0.07f, new Vector3(1f, 0.6f, 1f), 0.1f), "SM_FlowerHead");
            var random = new System.Random(3);
            for (int i = 0; i < 6; i++)
            {
                var position = new Vector3((float)random.NextDouble() * 0.8f - 0.4f, 0f, (float)random.NextDouble() * 0.8f - 0.4f);
                float height = 0.25f + (float)random.NextDouble() * 0.2f;
                Block(root.transform, $"Stem_{i}", stem, position + Vector3.up * height * 0.5f, new Vector3(0.02f, height, 0.02f), false);
                MeshObject(root.transform, $"Head_{i}", head, petals[i % petals.Length], position + Vector3.up * height, Quaternion.identity, Vector3.one, false);
            }

            return Save(root, ArenaEditorPaths.NaturePrefabsFolder);
        }

        // ------------------------------------------------------------------ Building blocks

        /// <summary>Stone foundation (extends below ground) plus a wooden floor whose top is at <see cref="FloorTop"/>.</summary>
        private static void Foundation(Transform parent, float width, float depth)
        {
            Block(parent, "Foundation", _darkStone, new Vector3(0f, -0.45f, 0f), new Vector3(width + 0.3f, 1.1f, depth + 0.3f));
            Block(parent, "Floor", _darkWood, new Vector3(0f, FloorTop - 0.05f, 0f), new Vector3(width - WallThickness * 2f, 0.1f, depth - WallThickness * 2f));
        }

        /// <summary>
        /// Four walls with a door opening in the front (+Z) wall.
        /// pieceHeights (optional, for ruins): back L/M/R, left front/back, right front/back, front L/R, lintel. 0 = piece missing.
        /// </summary>
        private static void BuildWalls(Transform parent, float width, float depth, float height, Material material,
            float doorWidth, float doorHeight, float[] pieceHeights)
        {
            float t = WallThickness;
            float bottom = FloorTop - 0.1f;

            float third = width / 3f;
            for (int i = 0; i < 3; i++)
            {
                WallPiece(parent, $"Wall_Back_{i}", material, new Vector3(-width * 0.5f + third * (i + 0.5f), bottom, -depth * 0.5f + t * 0.5f),
                    new Vector3(third, PieceHeight(pieceHeights, i, height), t));
            }

            float halfDepth = (depth - t * 2f) * 0.5f;
            WallPiece(parent, "Wall_Left_Front", material, new Vector3(-width * 0.5f + t * 0.5f, bottom, halfDepth * 0.5f), new Vector3(t, PieceHeight(pieceHeights, 3, height), halfDepth));
            WallPiece(parent, "Wall_Left_Back", material, new Vector3(-width * 0.5f + t * 0.5f, bottom, -halfDepth * 0.5f), new Vector3(t, PieceHeight(pieceHeights, 4, height), halfDepth));
            WallPiece(parent, "Wall_Right_Front", material, new Vector3(width * 0.5f - t * 0.5f, bottom, halfDepth * 0.5f), new Vector3(t, PieceHeight(pieceHeights, 5, height), halfDepth));
            WallPiece(parent, "Wall_Right_Back", material, new Vector3(width * 0.5f - t * 0.5f, bottom, -halfDepth * 0.5f), new Vector3(t, PieceHeight(pieceHeights, 6, height), halfDepth));

            float sideWidth = (width - doorWidth) * 0.5f;
            float frontZ = depth * 0.5f - t * 0.5f;
            WallPiece(parent, "Wall_Front_L", material, new Vector3(-(doorWidth + sideWidth) * 0.5f, bottom, frontZ), new Vector3(sideWidth, PieceHeight(pieceHeights, 7, height), t));
            WallPiece(parent, "Wall_Front_R", material, new Vector3((doorWidth + sideWidth) * 0.5f, bottom, frontZ), new Vector3(sideWidth, PieceHeight(pieceHeights, 8, height), t));

            float lintelHeight = PieceHeight(pieceHeights, 9, height) > 0f ? height - doorHeight : 0f;
            if (lintelHeight > 0.01f)
            {
                Block(parent, "Wall_Lintel", material, new Vector3(0f, bottom + doorHeight + lintelHeight * 0.5f, frontZ), new Vector3(doorWidth, lintelHeight, t));
            }
        }

        private static float PieceHeight(float[] pieceHeights, int index, float fallback)
        {
            return pieceHeights == null ? fallback : pieceHeights[index];
        }

        private static void WallPiece(Transform parent, string name, Material material, Vector3 basePosition, Vector3 size)
        {
            if (size.y <= 0.01f)
            {
                return;
            }

            Block(parent, name, material, basePosition + Vector3.up * size.y * 0.5f, size);
        }

        private static void Block(Transform parent, string name, Material material, Vector3 position, Vector3 scale, bool collider = true)
        {
            Block(parent, name, material, position, scale, Quaternion.identity, collider);
        }

        private static void Block(Transform parent, string name, Material material, Vector3 position, Vector3 scale, Quaternion rotation, bool collider = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = _box;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider)
            {
                go.AddComponent<BoxCollider>();
            }
        }

        private static void Gable(Transform parent, string name, Material material, Vector3 position, Vector3 scale, float yaw)
        {
            MeshObject(parent, name, _gable, material, position, Quaternion.Euler(0f, yaw, 0f), scale, true);
        }

        private static void MeshObject(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale, bool convexCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (convexCollider)
            {
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;
            }
        }

        private static void AddCapsule(GameObject root, float radius, float height)
        {
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = height;
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private static Material Mat(string name, Color color)
        {
            return EditorAssetUtility.GetOrCreateFlatMaterial(name, color);
        }

        private static Mesh SaveMesh(Mesh mesh, string fileName)
        {
            EditorAssetUtility.EnsureFolder($"{ArenaEditorPaths.GeneratedMeshesFolder}/World");
            return EditorAssetUtility.SaveOrReplace(mesh, $"{ArenaEditorPaths.GeneratedMeshesFolder}/World/{fileName}.asset");
        }

        private static GameObject Save(GameObject root, string folder)
        {
            EditorAssetUtility.EnsureFolder(folder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
