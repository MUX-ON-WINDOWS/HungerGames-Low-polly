using UnityEngine;

namespace Arena.Gameplay.Characters.Appearance
{
    /// <summary>
    /// All customization options available to players. Index-aligned with the option objects in
    /// the character model (e.g. HeadwearNames[2] ↔ the third headwear object on the model).
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterCustomizationCatalog", menuName = "Arena/Character Customization Catalog")]
    public sealed class CharacterCustomizationCatalog : ScriptableObject
    {
        public Color[] SkinTones =
        {
            new(0.98f, 0.82f, 0.70f), new(0.90f, 0.70f, 0.55f), new(0.78f, 0.57f, 0.42f),
            new(0.62f, 0.43f, 0.30f), new(0.45f, 0.30f, 0.21f), new(0.32f, 0.21f, 0.15f),
        };

        public Color[] OutfitColors =
        {
            new(0.90f, 0.42f, 0.22f), new(0.25f, 0.45f, 0.70f), new(0.30f, 0.52f, 0.32f), new(0.70f, 0.22f, 0.25f),
            new(0.85f, 0.72f, 0.30f), new(0.45f, 0.32f, 0.60f), new(0.28f, 0.30f, 0.34f), new(0.88f, 0.86f, 0.80f),
        };

        public Color[] PantsColors =
        {
            new(0.25f, 0.27f, 0.32f), new(0.38f, 0.30f, 0.22f), new(0.30f, 0.36f, 0.26f),
            new(0.20f, 0.28f, 0.45f), new(0.55f, 0.50f, 0.42f), new(0.15f, 0.15f, 0.17f),
        };

        public Color[] HeadwearColors =
        {
            new(0.15f, 0.12f, 0.10f), new(0.40f, 0.26f, 0.15f), new(0.80f, 0.62f, 0.32f),
            new(0.62f, 0.28f, 0.16f), new(0.75f, 0.75f, 0.72f), new(0.25f, 0.40f, 0.28f),
            new(0.70f, 0.20f, 0.22f), new(0.22f, 0.30f, 0.50f),
        };

        public string[] HeadwearNames = { "None", "Short Hair", "Hood", "Cap", "Bandana" };

        public string[] BackpackNames = { "None", "Satchel", "Large Pack" };
    }
}
