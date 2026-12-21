using Arena.Gameplay.World;
using UnityEditor;
using UnityEngine;

namespace Arena.EditorTools.Setup
{
    /// <summary>
    /// Creates (or refreshes) the world generation profile that describes how a match arena is populated.
    /// The prefab references and default numbers are rewritten on every setup run; tweak the values in the
    /// asset afterwards, or change the defaults here to make them permanent.
    /// </summary>
    internal static class WorldProfileBuilder
    {
        public static WorldGenerationProfile Build(WorldPrefabs prefabs)
        {
            EditorAssetUtility.EnsureFolder(ArenaEditorPaths.WorldDataFolder);
            var profile = AssetDatabase.LoadAssetAtPath<WorldGenerationProfile>(ArenaEditorPaths.WorldProfile);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<WorldGenerationProfile>();
                AssetDatabase.CreateAsset(profile, ArenaEditorPaths.WorldProfile);
            }

            profile.PlayableRadius = 100f;
            profile.StartAreaRadius = MatchSceneBuilder.SpawnRingRadius + 8f; // spawn ring + open running field

            profile.PointsOfInterest = new[]
            {
                new PointOfInterestRule
                {
                    Name = "Village",
                    CenterPrefabs = new[] { prefabs.Well },
                    Prefabs = new[] { prefabs.HouseSmall, prefabs.HouseSmall, prefabs.HouseLarge, prefabs.Shed, prefabs.HouseRuined },
                    SiteCount = new Vector2Int(1, 2),
                    StructuresPerSite = new Vector2Int(3, 5),
                    SiteRadius = 15f,
                    StructureFootprint = 4.8f,
                    MinDistanceFromCenter = 46f,
                    MaxDistanceFromCenter = 85f,
                    MinDistanceBetweenSites = 40f,
                    MaxSlope = 14f,
                    SinkDepth = 0.3f,
                    FaceSiteCenter = true,
                },
                new PointOfInterestRule
                {
                    Name = "Ruins",
                    CenterPrefabs = new[] { prefabs.RuinAltar },
                    Prefabs = new[] { prefabs.RuinArch, prefabs.RuinPillars[0], prefabs.RuinPillars[1], prefabs.RuinPillars[2], prefabs.RuinWall },
                    SiteCount = new Vector2Int(1, 2),
                    StructuresPerSite = new Vector2Int(4, 7),
                    SiteRadius = 12f,
                    StructureFootprint = 2.6f,
                    MinDistanceFromCenter = 42f,
                    MaxDistanceFromCenter = 90f,
                    MinDistanceBetweenSites = 30f,
                    MaxSlope = 22f,
                    SinkDepth = 0.2f,
                    FaceSiteCenter = true,
                },
                new PointOfInterestRule
                {
                    Name = "Watchtowers",
                    Prefabs = new[] { prefabs.Watchtower },
                    SiteCount = new Vector2Int(2, 3),
                    StructuresPerSite = new Vector2Int(1, 1),
                    SiteRadius = 7f,
                    StructureFootprint = 7f,
                    MinDistanceFromCenter = 42f,
                    MaxDistanceFromCenter = 92f,
                    MinDistanceBetweenSites = 28f,
                    MaxSlope = 12f,
                    SinkDepth = 0.2f,
                    FaceSiteCenter = false,
                },
                new PointOfInterestRule
                {
                    Name = "Homesteads",
                    Prefabs = new[] { prefabs.HouseSmall, prefabs.Shed, prefabs.HouseRuined },
                    SiteCount = new Vector2Int(2, 4),
                    StructuresPerSite = new Vector2Int(1, 1),
                    SiteRadius = 5f,
                    StructureFootprint = 4.8f,
                    MinDistanceFromCenter = 42f,
                    MaxDistanceFromCenter = 95f,
                    MinDistanceBetweenSites = 24f,
                    MaxSlope = 14f,
                    SinkDepth = 0.3f,
                    FaceSiteCenter = false,
                },
            };

            profile.Scatter = new[]
            {
                Scatter("Obstacles", new[] { prefabs.Fence, prefabs.StoneWall, prefabs.FallenLog, prefabs.Barricade, prefabs.CrateStack },
                    45, 34f, 3.2f, new Vector2(0.9f, 1.1f), 22f, false, 0.05f, true),
                Scatter("Boulders", new[] { prefabs.Boulder }, 14, 34f, 4f, new Vector2(0.8f, 1.35f), 35f, false, 0.3f, true),
                Scatter("Trees", prefabs.Trees, 230, 34f, 2.6f, new Vector2(0.8f, 1.35f), 35f, false, 0.1f, true),
                Scatter("Dead Trees", new[] { prefabs.DeadTree }, 22, 34f, 2.5f, new Vector2(0.85f, 1.25f), 35f, false, 0.1f, true),
                Scatter("Rocks", prefabs.Rocks, 70, 34f, 1.6f, new Vector2(0.7f, 1.6f), 45f, true, 0.15f, true),
                Scatter("Stumps", new[] { prefabs.Stump }, 30, 34f, 1.2f, new Vector2(0.8f, 1.2f), 30f, false, 0.05f, true),
                Scatter("Bushes", new[] { prefabs.Bush }, 120, 34f, 0.8f, new Vector2(0.7f, 1.3f), 35f, false, 0.1f, false),
                Scatter("Grass", new[] { prefabs.GrassTuft }, 380, 34f, 0f, new Vector2(0.8f, 1.4f), 40f, true, 0.02f, false),
                Scatter("Flowers", new[] { prefabs.Flowers }, 110, 34f, 0f, new Vector2(0.8f, 1.2f), 30f, true, 0.02f, false),
            };

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static ScatterRule Scatter(string name, GameObject[] prefabs, int count, float minDistance, float spacing,
            Vector2 scaleRange, float maxSlope, bool alignToSurface, float sinkDepth, bool blocksOthers)
        {
            return new ScatterRule
            {
                Name = name,
                Prefabs = prefabs,
                Count = count,
                MinDistanceFromCenter = minDistance,
                MaxDistanceFromCenter = 100f,
                Spacing = spacing,
                ScaleRange = scaleRange,
                MaxSlope = maxSlope,
                AlignToSurface = alignToSurface,
                SinkDepth = sinkDepth,
                BlocksOtherObjects = blocksOthers,
            };
        }
    }
}
