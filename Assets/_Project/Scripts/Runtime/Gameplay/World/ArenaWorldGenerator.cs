using System.Collections.Generic;
using UnityEngine;

namespace Arena.Gameplay.World
{
    /// <summary>
    /// Populates the arena with structures, nature and obstacles from a <see cref="WorldGenerationProfile"/>.
    /// Fully deterministic for a given seed: the same seed always produces the same layout
    /// (important for multiplayer later: clients only need the seed).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaWorldGenerator : MonoBehaviour
    {
        private const int SiteAttempts = 60;
        private const int StructureAttempts = 20;
        private const int ScatterAttempts = 10;

        [SerializeField] private WorldGenerationProfile _profile;

        [Tooltip("The terrain collider objects are placed on. Only this collider is used for ground sampling.")]
        [SerializeField] private Collider _ground;

        [Tooltip("Parent for all generated objects. Cleared before each generation.")]
        [SerializeField] private Transform _container;

        [Tooltip("Combine generated static meshes into batches for better rendering performance.")]
        [SerializeField] private bool _combineStaticMeshes = true;

        private readonly struct Footprint
        {
            public readonly Vector2 Position;
            public readonly float Radius;

            public Footprint(Vector2 position, float radius)
            {
                Position = position;
                Radius = radius;
            }
        }

        private readonly List<Footprint> _occupied = new();
        private readonly List<Vector2> _siteCenters = new();
        private System.Random _random;

        public int LastSeed { get; private set; }
        public int SpawnedObjectCount { get; private set; }

        /// <summary>Clears previously generated content and generates a new layout for the given seed.</summary>
        public void Generate(int seed)
        {
            if (_profile == null || _ground == null)
            {
                Debug.LogError($"[{nameof(ArenaWorldGenerator)}] Profile or ground collider missing.", this);
                return;
            }

            if (_container == null)
            {
                _container = new GameObject("GeneratedWorld").transform;
            }

            Clear();
            LastSeed = seed;
            SpawnedObjectCount = 0;
            _random = new System.Random(seed);
            _occupied.Clear();
            _siteCenters.Clear();
            _occupied.Add(new Footprint(Vector2.zero, _profile.StartAreaRadius));

            foreach (PointOfInterestRule rule in _profile.PointsOfInterest)
            {
                GenerateSites(rule);
            }

            foreach (ScatterRule rule in _profile.Scatter)
            {
                GenerateScatter(rule);
            }

            if (_combineStaticMeshes && Application.isPlaying)
            {
                StaticBatchingUtility.Combine(_container.gameObject);
            }

            Debug.Log($"[{nameof(ArenaWorldGenerator)}] Generated {SpawnedObjectCount} objects with seed {seed}.");
        }

        public void Clear()
        {
            if (_container == null)
            {
                return;
            }

            for (int i = _container.childCount - 1; i >= 0; i--)
            {
                GameObject child = _container.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private void GenerateSites(PointOfInterestRule rule)
        {
            if (rule.Prefabs.Length == 0 && rule.CenterPrefabs.Length == 0)
            {
                return;
            }

            int siteCount = RangeInclusive(rule.SiteCount);
            for (int site = 0; site < siteCount; site++)
            {
                for (int attempt = 0; attempt < SiteAttempts; attempt++)
                {
                    Vector2 center = RandomPointInRing(rule.MinDistanceFromCenter, Mathf.Min(rule.MaxDistanceFromCenter, _profile.PlayableRadius - rule.SiteRadius));
                    if (!IsFarFromSites(center, rule.MinDistanceBetweenSites) || !IsFree(center, rule.SiteRadius * 0.5f))
                    {
                        continue;
                    }

                    if (!TrySampleGround(center, rule.MaxSlope, out Vector3 centerPoint, out _))
                    {
                        continue;
                    }

                    _siteCenters.Add(center);
                    BuildSite(rule, center, centerPoint);
                    break;
                }
            }
        }

        private void BuildSite(PointOfInterestRule rule, Vector2 center, Vector3 centerPoint)
        {
            if (rule.CenterPrefabs.Length > 0)
            {
                GameObject centerPrefab = Pick(rule.CenterPrefabs);
                Spawn(centerPrefab, centerPoint + Vector3.down * rule.SinkDepth, Quaternion.Euler(0f, NextFloat(0f, 360f), 0f), 1f);
                _occupied.Add(new Footprint(center, rule.StructureFootprint * 0.6f));
            }

            if (rule.Prefabs.Length == 0)
            {
                return;
            }

            int structures = RangeInclusive(rule.StructuresPerSite);
            bool single = structures == 1 && rule.CenterPrefabs.Length == 0;

            for (int i = 0; i < structures; i++)
            {
                for (int attempt = 0; attempt < StructureAttempts; attempt++)
                {
                    Vector2 position = center;
                    if (!single)
                    {
                        float angle = NextFloat(0f, Mathf.PI * 2f);
                        float distance = NextFloat(rule.SiteRadius * 0.45f, rule.SiteRadius);
                        position += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                    }

                    if (!IsFree(position, rule.StructureFootprint) || !TrySampleGround(position, rule.MaxSlope, out Vector3 point, out _))
                    {
                        continue;
                    }

                    float yaw;
                    Vector2 toCenter = center - position;
                    if (rule.FaceSiteCenter && toCenter.sqrMagnitude > 0.01f)
                    {
                        // Doors (local +Z) face the site center, with a little variation.
                        yaw = Mathf.Atan2(toCenter.x, toCenter.y) * Mathf.Rad2Deg + NextFloat(-12f, 12f);
                    }
                    else
                    {
                        yaw = NextFloat(0f, 360f);
                    }

                    Spawn(Pick(rule.Prefabs), point + Vector3.down * rule.SinkDepth, Quaternion.Euler(0f, yaw, 0f), 1f);
                    _occupied.Add(new Footprint(position, rule.StructureFootprint));
                    break;
                }
            }
        }

        private void GenerateScatter(ScatterRule rule)
        {
            if (rule.Prefabs.Length == 0)
            {
                return;
            }

            float maxDistance = Mathf.Min(rule.MaxDistanceFromCenter, _profile.PlayableRadius);
            for (int i = 0; i < rule.Count; i++)
            {
                for (int attempt = 0; attempt < ScatterAttempts; attempt++)
                {
                    Vector2 position = RandomPointInRing(rule.MinDistanceFromCenter, maxDistance);
                    if (!IsFree(position, rule.Spacing))
                    {
                        continue;
                    }

                    if (!TrySampleGround(position, rule.MaxSlope, out Vector3 point, out Vector3 normal))
                    {
                        continue;
                    }

                    Quaternion rotation = Quaternion.Euler(0f, NextFloat(0f, 360f), 0f);
                    if (rule.AlignToSurface)
                    {
                        rotation = Quaternion.FromToRotation(Vector3.up, normal) * rotation;
                    }

                    float scale = NextFloat(rule.ScaleRange.x, rule.ScaleRange.y);
                    Spawn(Pick(rule.Prefabs), point + Vector3.down * rule.SinkDepth, rotation, scale);

                    if (rule.BlocksOtherObjects)
                    {
                        _occupied.Add(new Footprint(position, rule.Spacing * scale));
                    }

                    break;
                }
            }
        }

        private void Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float scale)
        {
            if (prefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(prefab, position, rotation, _container);
            if (!Mathf.Approximately(scale, 1f))
            {
                instance.transform.localScale = prefab.transform.localScale * scale;
            }

            SpawnedObjectCount++;
        }

        private bool TrySampleGround(Vector2 position, float maxSlope, out Vector3 point, out Vector3 normal)
        {
            var ray = new Ray(new Vector3(position.x, 1000f, position.y), Vector3.down);
            if (_ground.Raycast(ray, out RaycastHit hit, 2000f) && Vector3.Angle(hit.normal, Vector3.up) <= maxSlope)
            {
                point = hit.point;
                normal = hit.normal;
                return true;
            }

            point = default;
            normal = Vector3.up;
            return false;
        }

        private bool IsFree(Vector2 position, float radius)
        {
            foreach (Footprint footprint in _occupied)
            {
                float minDistance = footprint.Radius + radius;
                if ((footprint.Position - position).sqrMagnitude < minDistance * minDistance)
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsFarFromSites(Vector2 position, float minDistance)
        {
            foreach (Vector2 site in _siteCenters)
            {
                if ((site - position).sqrMagnitude < minDistance * minDistance)
                {
                    return false;
                }
            }

            return true;
        }

        private Vector2 RandomPointInRing(float minRadius, float maxRadius)
        {
            maxRadius = Mathf.Max(minRadius, maxRadius);
            float angle = NextFloat(0f, Mathf.PI * 2f);
            // Square-root distribution gives an even density over the ring's area.
            float radius = Mathf.Sqrt(NextFloat(minRadius * minRadius, maxRadius * maxRadius));
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private GameObject Pick(GameObject[] prefabs)
        {
            return prefabs[_random.Next(prefabs.Length)];
        }

        private int RangeInclusive(Vector2Int range)
        {
            return _random.Next(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y) + 1);
        }

        private float NextFloat(float min, float max)
        {
            return min + (float)_random.NextDouble() * (max - min);
        }
    }
}
