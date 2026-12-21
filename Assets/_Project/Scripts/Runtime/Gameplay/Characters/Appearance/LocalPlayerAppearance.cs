using Arena.Core.Services;
using UnityEngine;

namespace Arena.Gameplay.Characters.Appearance
{
    /// <summary>Applies the local player's saved appearance to this character (body + first-person arms).</summary>
    [RequireComponent(typeof(CharacterAppearanceApplier))]
    public sealed class LocalPlayerAppearance : MonoBehaviour
    {
        private CharacterAppearanceApplier _applier;
        private IPlayerAppearanceSource _source;

        private void Awake()
        {
            _applier = GetComponent<CharacterAppearanceApplier>();
        }

        private void Start()
        {
            if (!ServiceLocator.TryGet(out _source))
            {
                // No profile service (e.g. a test scene): show a deterministic default look.
                _applier.Apply(new CharacterAppearance());
                return;
            }

            _applier.Apply(_source.LocalAppearance);
            _source.LocalAppearanceChanged += _applier.Apply;
        }

        private void OnDestroy()
        {
            if (_source != null)
            {
                _source.LocalAppearanceChanged -= _applier.Apply;
            }
        }
    }
}
