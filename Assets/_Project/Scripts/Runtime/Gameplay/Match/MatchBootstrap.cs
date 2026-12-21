using System.Collections.Generic;
using Arena.Core.Events;
using Arena.Gameplay.World;
using UnityEngine;

namespace Arena.Gameplay.Match
{
    /// <summary>
    /// Starts a match in the arena scene: generates the randomized world from the match seed,
    /// spawns the local player on a random spawn pad and keeps the match clock.
    /// Full match rules (countdown, zone, eliminations, victory) arrive in the match management phase.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class MatchBootstrap : MonoBehaviour
    {
        [SerializeField] private ArenaWorldGenerator _worldGenerator;
        [SerializeField] private GameObject _playerPrefab;

        [Tooltip("Spawn pads around the central start area (24 for a full match).")]
        [SerializeField] private List<Transform> _spawnPoints = new();

        private float _matchStartTime;

        public MatchSettings Settings { get; private set; }
        public GameObject LocalPlayer { get; private set; }
        public float ElapsedTime => Time.time - _matchStartTime;

        private void Start()
        {
            Settings = MatchSession.GetOrCreate();

            if (_worldGenerator != null)
            {
                _worldGenerator.Generate(Settings.Seed);
            }

            SpawnLocalPlayer();
            _matchStartTime = Time.time;
            EventBus<MatchStartedEvent>.Raise(new MatchStartedEvent(Settings));
        }

        private void SpawnLocalPlayer()
        {
            if (_playerPrefab == null)
            {
                Debug.LogError($"[{nameof(MatchBootstrap)}] No player prefab assigned.", this);
                return;
            }

            Vector3 position = Vector3.up;
            Quaternion rotation = Quaternion.identity;

            if (_spawnPoints.Count > 0)
            {
                // Spawn pad choice is part of the match seed, like the world layout.
                var random = new System.Random(Settings.Seed ^ 0x5EED);
                Transform spawn = _spawnPoints[random.Next(_spawnPoints.Count)];
                position = spawn.position;

                Vector3 toCenter = -spawn.position;
                toCenter.y = 0f;
                rotation = toCenter.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toCenter.normalized) : spawn.rotation;
            }

            LocalPlayer = Instantiate(_playerPrefab, position, rotation);
            LocalPlayer.name = "Player";
        }
    }
}
