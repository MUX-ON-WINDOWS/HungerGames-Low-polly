using System;
using UnityEngine;

namespace Arena.Gameplay.World
{
    /// <summary>A group of structures placed together (village, tower, ruins...). One rule can create several sites.</summary>
    [Serializable]
    public sealed class PointOfInterestRule
    {
        public string Name = "Village";

        [Tooltip("Optional prefab placed at the exact center of each site (e.g. a well).")]
        public GameObject[] CenterPrefabs = Array.Empty<GameObject>();

        [Tooltip("Prefabs placed around the site center.")]
        public GameObject[] Prefabs = Array.Empty<GameObject>();

        [Tooltip("How many sites of this kind (inclusive range).")]
        public Vector2Int SiteCount = new(1, 2);

        [Tooltip("How many prefabs per site (inclusive range). Use 1 for single structures.")]
        public Vector2Int StructuresPerSite = new(1, 1);

        [Min(0f)] public float SiteRadius = 12f;
        [Tooltip("Approximate radius each structure occupies.")]
        [Min(0.5f)] public float StructureFootprint = 4f;
        [Min(0f)] public float MinDistanceFromCenter = 30f;
        [Min(0f)] public float MaxDistanceFromCenter = 100f;
        [Tooltip("Minimum distance between two sites (of any kind).")]
        [Min(0f)] public float MinDistanceBetweenSites = 35f;
        [Range(0f, 60f)] public float MaxSlope = 18f;
        [Tooltip("How far structures are sunk into the ground to hide gaps on uneven terrain.")]
        [Min(0f)] public float SinkDepth = 0.25f;
        public bool FaceSiteCenter = true;
    }

    /// <summary>Loose objects scattered over the arena (trees, rocks, bushes, obstacles...).</summary>
    [Serializable]
    public sealed class ScatterRule
    {
        public string Name = "Trees";
        public GameObject[] Prefabs = Array.Empty<GameObject>();
        [Min(0)] public int Count = 50;
        [Min(0f)] public float MinDistanceFromCenter = 16f;
        [Min(0f)] public float MaxDistanceFromCenter = 110f;
        [Tooltip("Radius kept free around each object.")]
        [Min(0f)] public float Spacing = 2f;
        public Vector2 ScaleRange = new(0.8f, 1.2f);
        [Range(0f, 90f)] public float MaxSlope = 35f;
        public bool AlignToSurface;
        [Min(0f)] public float SinkDepth = 0.05f;
        [Tooltip("If false (e.g. grass), other objects may overlap this one.")]
        public bool BlocksOtherObjects = true;
    }

    /// <summary>
    /// Data-driven description of how an arena is populated. Designers tweak this asset;
    /// <see cref="ArenaWorldGenerator"/> turns it into a different layout for every match seed.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldGenerationProfile", menuName = "Arena/World Generation Profile")]
    public sealed class WorldGenerationProfile : ScriptableObject
    {
        [Tooltip("Objects are only placed inside this radius around the arena center.")]
        [Min(10f)] public float PlayableRadius = 115f;

        [Tooltip("Radius around the center (start area) that stays empty.")]
        [Min(0f)] public float StartAreaRadius = 16f;

        public PointOfInterestRule[] PointsOfInterest = Array.Empty<PointOfInterestRule>();
        public ScatterRule[] Scatter = Array.Empty<ScatterRule>();
    }
}
