using UnityEngine;

namespace Arena.Gameplay.Characters.Appearance
{
    /// <summary>
    /// Applies a <see cref="CharacterAppearance"/> to a character model by tinting renderer groups
    /// (via MaterialPropertyBlocks, so materials stay shared) and toggling optional parts.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAppearanceApplier : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private CharacterCustomizationCatalog _catalog;

        [Header("Tinted Renderer Groups")]
        [SerializeField] private Renderer[] _skinRenderers;
        [SerializeField] private Renderer[] _outfitRenderers;
        [SerializeField] private Renderer[] _pantsRenderers;
        [SerializeField] private Renderer[] _headwearRenderers;

        [Header("Optional Parts (index-aligned with the catalog, null = nothing)")]
        [SerializeField] private GameObject[] _headwearOptions;
        [SerializeField] private GameObject[] _backpackOptions;

        private MaterialPropertyBlock _propertyBlock;

        public CharacterCustomizationCatalog Catalog => _catalog;
        public CharacterAppearance Current { get; private set; }

        public void Apply(CharacterAppearance appearance)
        {
            if (_catalog == null || appearance == null)
            {
                return;
            }

            appearance = appearance.Clone();
            appearance.Clamp(_catalog);
            Current = appearance;

            _propertyBlock ??= new MaterialPropertyBlock();

            Tint(_skinRenderers, _catalog.SkinTones[appearance.SkinTone]);
            Tint(_outfitRenderers, _catalog.OutfitColors[appearance.OutfitColor]);
            Tint(_pantsRenderers, _catalog.PantsColors[appearance.PantsColor]);
            Tint(_headwearRenderers, _catalog.HeadwearColors[appearance.HeadwearColor]);

            SetActiveOption(_headwearOptions, appearance.Headwear);
            SetActiveOption(_backpackOptions, appearance.Backpack);
        }

        private void Tint(Renderer[] renderers, Color color)
        {
            if (renderers == null)
            {
                return;
            }

            foreach (Renderer target in renderers)
            {
                if (target == null)
                {
                    continue;
                }

                target.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                target.SetPropertyBlock(_propertyBlock);
            }
        }

        private static void SetActiveOption(GameObject[] options, int index)
        {
            if (options == null)
            {
                return;
            }

            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] != null)
                {
                    options[i].SetActive(i == index);
                }
            }
        }
    }
}
