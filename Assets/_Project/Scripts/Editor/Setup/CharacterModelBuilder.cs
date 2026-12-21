using System.Collections.Generic;
using Arena.Gameplay.Characters.Appearance;
using UnityEditor;
using UnityEngine;

namespace Arena.EditorTools.Setup
{
    /// <summary>Handles to the parts of a generated character model.</summary>
    internal sealed class CharacterModel
    {
        public GameObject Root;
        public Transform Torso;
        public Transform Head;
        public Transform LeftArm;
        public Transform RightArm;
        public readonly List<Renderer> Skin = new();
        public readonly List<Renderer> Outfit = new();
        public readonly List<Renderer> Pants = new();
        public readonly List<Renderer> Headwear = new();
        public GameObject[] HeadwearOptions;
        public GameObject[] BackpackOptions;
    }

    /// <summary>
    /// Builds the stylized low-poly participant body (≈1.8 m, feet at the origin, facing +Z)
    /// with all customization options as child objects. Used by the player prefab, the menu preview
    /// and (later) AI participants, so everybody shares one consistent look.
    /// </summary>
    internal static class CharacterModelBuilder
    {
        public static CharacterCustomizationCatalog GetOrCreateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCustomizationCatalog>(ArenaEditorPaths.CustomizationCatalog);
            if (catalog != null)
            {
                return catalog;
            }

            EditorAssetUtility.EnsureFolder(ArenaEditorPaths.CharacterDataFolder);
            catalog = ScriptableObject.CreateInstance<CharacterCustomizationCatalog>();
            AssetDatabase.CreateAsset(catalog, ArenaEditorPaths.CustomizationCatalog);
            return catalog;
        }

        public static CharacterModel Build(Transform parent, string name)
        {
            // Tinted parts share one white material; colors come from MaterialPropertyBlocks.
            Material tint = EditorAssetUtility.GetOrCreateFlatMaterial("Character_Tint", Color.white, 0.1f);
            Material dark = EditorAssetUtility.GetOrCreateFlatMaterial("Character_Dark", PrototypePalette.PlayerDark);
            Material gear = EditorAssetUtility.GetOrCreateFlatMaterial("Character_Gear", PrototypePalette.PlayerGear);
            Material bedroll = EditorAssetUtility.GetOrCreateFlatMaterial("Character_Bedroll", PrototypePalette.PineLeaves);

            Mesh leg = LoadMesh("SM_Char_Leg", () => LowPolyMeshBuilder.Frustum("SM_Char_Leg", 6, 0.095f, 0.075f, 0.82f));
            Mesh hips = LoadMesh("SM_Char_Hips", () => LowPolyMeshBuilder.Frustum("SM_Char_Hips", 7, 0.19f, 0.2f, 0.14f));
            Mesh torso = LoadMesh("SM_Char_Torso", () => LowPolyMeshBuilder.Frustum("SM_Char_Torso", 7, 0.2f, 0.25f, 0.56f));
            Mesh neck = LoadMesh("SM_Char_Neck", () => LowPolyMeshBuilder.Frustum("SM_Char_Neck", 6, 0.07f, 0.065f, 0.12f));
            Mesh head = LoadMesh("SM_Char_Head", () => LowPolyMeshBuilder.Rock("SM_Char_Head", 3, 0.15f, new Vector3(1f, 1.1f, 1f), 0.06f));
            Mesh arm = LoadMesh("SM_Char_Arm", () => LowPolyMeshBuilder.Frustum("SM_Char_Arm", 6, 0.075f, 0.058f, 0.6f));
            Mesh hair = LoadMesh("SM_Char_Hair", () => LowPolyMeshBuilder.Rock("SM_Char_Hair", 8, 0.16f, new Vector3(1.06f, 0.72f, 1.1f), 0.08f));
            Mesh hood = LoadMesh("SM_Char_Hood", () => LowPolyMeshBuilder.Rock("SM_Char_Hood", 12, 0.19f, new Vector3(1.12f, 1.08f, 1.05f), 0.05f));
            Mesh capDome = LoadMesh("SM_Char_CapDome", () => LowPolyMeshBuilder.Rock("SM_Char_CapDome", 4, 0.16f, new Vector3(1.05f, 0.55f, 1.05f), 0.03f));
            Mesh band = LoadMesh("SM_Char_Bandana", () => LowPolyMeshBuilder.Frustum("SM_Char_Bandana", 8, 0.16f, 0.157f, 0.055f, capBottom: false));
            Mesh roll = LoadMesh("SM_Char_Bedroll", () => LowPolyMeshBuilder.Frustum("SM_Char_Bedroll", 7, 0.08f, 0.08f, 0.42f));

            var model = new CharacterModel { Root = new GameObject(name) };
            Transform root = model.Root.transform;
            root.SetParent(parent, false);

            // Legs (pivot at the hip, mesh pointing down) and shoes.
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var legPivot = Child(root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(side * 0.11f, 0.86f, 0f));
                model.Pants.Add(MeshPart(legPivot, "Leg", leg, tint, Vector3.zero, Quaternion.Euler(180f, 0f, 0f)));
                BoxPart(root, side < 0 ? "LeftShoe" : "RightShoe", dark, new Vector3(side * 0.11f, 0.05f, 0.04f), new Vector3(0.13f, 0.1f, 0.25f));
            }

            model.Pants.Add(MeshPart(root, "Hips", hips, tint, new Vector3(0f, 0.8f, 0f), Quaternion.identity, new Vector3(1f, 1f, 0.7f)));

            model.Torso = Child(root, "Torso", new Vector3(0f, 0.9f, 0f));
            model.Outfit.Add(MeshPart(model.Torso, "Chest", torso, tint, Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, 0.68f)));
            model.Skin.Add(MeshPart(model.Torso, "Neck", neck, tint, new Vector3(0f, 0.54f, 0f), Quaternion.identity));

            model.Head = Child(model.Torso, "Head", new Vector3(0f, 0.63f, 0f));
            model.Skin.Add(MeshPart(model.Head, "Face", head, tint, new Vector3(0f, 0.13f, 0f), Quaternion.identity));
            BoxPart(model.Head, "LeftEye", dark, new Vector3(-0.055f, 0.15f, 0.137f), new Vector3(0.03f, 0.036f, 0.02f));
            BoxPart(model.Head, "RightEye", dark, new Vector3(0.055f, 0.15f, 0.137f), new Vector3(0.03f, 0.036f, 0.02f));

            // Arms: pivot at the shoulder, slightly angled outward.
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Transform armPivot = Child(model.Torso, side < 0 ? "LeftArm" : "RightArm", new Vector3(side * 0.31f, 0.48f, 0f));
                armPivot.localRotation = Quaternion.Euler(0f, 0f, side * 8f);
                model.Outfit.Add(MeshPart(armPivot, "Sleeve", arm, tint, Vector3.zero, Quaternion.Euler(180f, 0f, 0f)));
                model.Skin.Add(BoxPart(armPivot, "Hand", tint, new Vector3(0f, -0.66f, 0f), new Vector3(0.085f, 0.11f, 0.065f)));
                if (side < 0)
                {
                    model.LeftArm = armPivot;
                }
                else
                {
                    model.RightArm = armPivot;
                }
            }

            // Headwear options, index-aligned with CharacterCustomizationCatalog.HeadwearNames.
            GameObject shortHair = MeshPart(model.Head, "Headwear_ShortHair", hair, tint, new Vector3(0f, 0.19f, -0.015f), Quaternion.identity).gameObject;
            model.Headwear.Add(shortHair.GetComponent<Renderer>());

            GameObject hoodObject = MeshPart(model.Head, "Headwear_Hood", hood, tint, new Vector3(0f, 0.14f, -0.075f), Quaternion.identity).gameObject;
            model.Headwear.Add(hoodObject.GetComponent<Renderer>());

            Transform cap = Child(model.Head, "Headwear_Cap", Vector3.zero);
            model.Headwear.Add(MeshPart(cap, "Dome", capDome, tint, new Vector3(0f, 0.2f, 0f), Quaternion.identity));
            model.Headwear.Add(BoxPart(cap, "Brim", tint, new Vector3(0f, 0.2f, 0.15f), new Vector3(0.22f, 0.02f, 0.15f)));

            Transform bandana = Child(model.Head, "Headwear_Bandana", Vector3.zero);
            model.Headwear.Add(MeshPart(bandana, "Band", band, tint, new Vector3(0f, 0.165f, 0f), Quaternion.identity));
            model.Headwear.Add(BoxPart(bandana, "Knot", tint, new Vector3(0f, 0.19f, -0.165f), new Vector3(0.06f, 0.05f, 0.05f)));

            model.HeadwearOptions = new[] { null, shortHair, hoodObject, cap.gameObject, bandana.gameObject };

            // Backpack options, index-aligned with CharacterCustomizationCatalog.BackpackNames.
            Transform satchel = Child(root, "Backpack_Satchel", Vector3.zero);
            BoxPart(satchel, "Bag", gear, new Vector3(0f, 1.08f, -0.2f), new Vector3(0.28f, 0.3f, 0.12f));

            Transform largePack = Child(root, "Backpack_Large", Vector3.zero);
            BoxPart(largePack, "Bag", gear, new Vector3(0f, 1.14f, -0.25f), new Vector3(0.38f, 0.5f, 0.22f));
            MeshPart(largePack, "Bedroll", roll, bedroll, new Vector3(-0.21f, 1.44f, -0.25f), Quaternion.Euler(0f, 0f, -90f));

            model.BackpackOptions = new[] { null, satchel.gameObject, largePack.gameObject };
            return model;
        }

        /// <summary>Adds and configures an appearance applier for the model (plus optional extra renderers, e.g. first-person arms).</summary>
        public static CharacterAppearanceApplier AddApplier(GameObject host, CharacterModel model, CharacterCustomizationCatalog catalog,
            IEnumerable<Renderer> extraSkin = null, IEnumerable<Renderer> extraOutfit = null)
        {
            var applier = host.GetComponent<CharacterAppearanceApplier>();
            if (applier == null)
            {
                applier = host.AddComponent<CharacterAppearanceApplier>();
            }

            var skin = new List<Renderer>(model.Skin);
            var outfit = new List<Renderer>(model.Outfit);
            if (extraSkin != null)
            {
                skin.AddRange(extraSkin);
            }

            if (extraOutfit != null)
            {
                outfit.AddRange(extraOutfit);
            }

            var serialized = new SerializedObject(applier);
            serialized.FindProperty("_catalog").objectReferenceValue = catalog;
            SetArray(serialized.FindProperty("_skinRenderers"), skin);
            SetArray(serialized.FindProperty("_outfitRenderers"), outfit);
            SetArray(serialized.FindProperty("_pantsRenderers"), model.Pants);
            SetArray(serialized.FindProperty("_headwearRenderers"), model.Headwear);
            SetArray(serialized.FindProperty("_headwearOptions"), model.HeadwearOptions);
            SetArray(serialized.FindProperty("_backpackOptions"), model.BackpackOptions);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Show the default look in edit mode too.
            applier.Apply(new CharacterAppearance());
            return applier;
        }

        private static void SetArray<T>(SerializedProperty property, IList<T> values) where T : Object
        {
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static Mesh LoadMesh(string fileName, System.Func<Mesh> create)
        {
            return EditorAssetUtility.SaveOrReplace(create(), $"{ArenaEditorPaths.GeneratedMeshesFolder}/Character/{fileName}.asset");
        }

        private static Transform Child(Transform parent, string name, Vector3 localPosition)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        private static Renderer MeshPart(Transform parent, string name, Mesh mesh, Material material, Vector3 localPosition, Quaternion localRotation, Vector3? localScale = null)
        {
            Transform part = Child(parent, name, localPosition);
            part.localRotation = localRotation;
            part.localScale = localScale ?? Vector3.one;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Renderer BoxPart(Transform parent, string name, Material material, Vector3 localPosition, Vector3 localScale)
        {
            Mesh box = EditorAssetUtility.GetOrCreateBoxMesh();
            return MeshPart(parent, name, box, material, localPosition, Quaternion.identity, localScale);
        }
    }
}
