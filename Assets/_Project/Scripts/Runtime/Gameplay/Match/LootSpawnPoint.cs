using UnityEngine;

namespace Arena.Gameplay.Match
{
    /// <summary>Value tier of a loot location. The central supply cache holds the best loot.</summary>
    public enum LootTier
    {
        Common,
        Good,
        Rare,
    }

    /// <summary>
    /// Marks a location where loot (equipment, supplies) can appear at match start.
    /// Placed by the scene setup around the central supply cache. The loot/equipment systems
    /// (combat phase and later) read these markers; on their own they only draw a gizmo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LootSpawnPoint : MonoBehaviour
    {
        [SerializeField] private LootTier _tier = LootTier.Good;

        [Tooltip("Chance (0-1) that this point receives loot in a match. Rolled with the match seed.")]
        [SerializeField, Range(0f, 1f)] private float _spawnChance = 1f;

        public LootTier Tier => _tier;
        public float SpawnChance => _spawnChance;

        /// <summary>Editor setup helper.</summary>
        public void Configure(LootTier tier, float spawnChance)
        {
            _tier = tier;
            _spawnChance = Mathf.Clamp01(spawnChance);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = _tier == LootTier.Rare ? new Color(1f, 0.75f, 0.2f) : _tier == LootTier.Good ? new Color(0.4f, 0.8f, 1f) : Color.white;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.25f, new Vector3(0.5f, 0.5f, 0.5f));
        }
    }
}
