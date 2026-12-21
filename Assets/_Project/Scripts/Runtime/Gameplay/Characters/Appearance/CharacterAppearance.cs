using System;
using UnityEngine;

namespace Arena.Gameplay.Characters.Appearance
{
    /// <summary>
    /// Compact, serializable description of how a participant looks.
    /// Stores indices into a <see cref="CharacterCustomizationCatalog"/> so it is tiny to save and
    /// (later) to send over the network.
    /// </summary>
    [Serializable]
    public sealed class CharacterAppearance
    {
        public int SkinTone;
        public int OutfitColor;
        public int PantsColor;
        public int Headwear;
        public int HeadwearColor;
        public int Backpack;

        public CharacterAppearance Clone()
        {
            return (CharacterAppearance)MemberwiseClone();
        }

        /// <summary>Keeps every index inside the catalog's bounds (e.g. after loading old save data).</summary>
        public void Clamp(CharacterCustomizationCatalog catalog)
        {
            SkinTone = ClampIndex(SkinTone, catalog.SkinTones.Length);
            OutfitColor = ClampIndex(OutfitColor, catalog.OutfitColors.Length);
            PantsColor = ClampIndex(PantsColor, catalog.PantsColors.Length);
            Headwear = ClampIndex(Headwear, catalog.HeadwearNames.Length);
            HeadwearColor = ClampIndex(HeadwearColor, catalog.HeadwearColors.Length);
            Backpack = ClampIndex(Backpack, catalog.BackpackNames.Length);
        }

        /// <summary>Creates a random appearance (used for AI participants and the "Randomize" button).</summary>
        public static CharacterAppearance CreateRandom(CharacterCustomizationCatalog catalog, System.Random random)
        {
            return new CharacterAppearance
            {
                SkinTone = random.Next(catalog.SkinTones.Length),
                OutfitColor = random.Next(catalog.OutfitColors.Length),
                PantsColor = random.Next(catalog.PantsColors.Length),
                Headwear = random.Next(catalog.HeadwearNames.Length),
                HeadwearColor = random.Next(catalog.HeadwearColors.Length),
                Backpack = random.Next(catalog.BackpackNames.Length),
            };
        }

        private static int ClampIndex(int value, int length)
        {
            return length <= 0 ? 0 : Mathf.Clamp(value, 0, length - 1);
        }
    }
}
