using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Arena.EditorTools.Setup
{
    /// <summary>Small helpers for creating or updating assets idempotently.</summary>
    internal static class EditorAssetUtility
    {
        private static readonly string[] LitShaderNames =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Simple Lit",
            "Standard",
        };

        /// <summary>Creates every missing folder in an "Assets/..." path.</summary>
        public static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string folderName = System.IO.Path.GetFileName(folderPath);

            if (!string.IsNullOrEmpty(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, folderName);
        }

        /// <summary>
        /// Saves an asset at the path. If one already exists its contents are overwritten in place,
        /// which keeps the GUID (and therefore every reference to it) intact.
        /// </summary>
        public static T SaveOrReplace<T>(T asset, string path) where T : Object
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/'));

            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }

            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }

        /// <summary>Gets or creates a flat-colored lit material (the core of the low-poly look).</summary>
        public static Material GetOrCreateFlatMaterial(string name, Color color, float smoothness = 0.05f)
        {
            string path = $"{ArenaEditorPaths.MaterialsFolder}/M_{name}.mat";
            EnsureFolder(ArenaEditorPaths.MaterialsFolder);

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(FindLitShader());
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }

            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Shared readable unit-cube mesh (used instead of the built-in cube so runtime static batching works).</summary>
        public static Mesh GetOrCreateBoxMesh()
        {
            string path = $"{ArenaEditorPaths.GeneratedMeshesFolder}/SM_Box.asset";
            Mesh box = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            return box != null ? box : SaveOrReplace(LowPolyMeshBuilder.Box("SM_Box"), path);
        }

        /// <summary>Gets or creates the shared gable-roof prism mesh.</summary>
        public static Mesh GetOrCreateGableMesh()
        {
            string path = $"{ArenaEditorPaths.GeneratedMeshesFolder}/SM_Gable.asset";
            Mesh gable = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            return gable != null ? gable : SaveOrReplace(LowPolyMeshBuilder.GablePrism("SM_Gable"), path);
        }

        /// <summary>Assigns a serialized list/array of object references.</summary>
        public static void SetReferenceList<T>(Object target, string propertyName, IList<T> values) where T : Object
        {
            var serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null || !property.isArray)
            {
                Debug.LogError($"[Arena Setup] Array property '{propertyName}' not found on {target.GetType().Name}.", target);
                return;
            }

            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets a serialized bool field.</summary>
        public static void SetBool(Object target, string propertyName, bool value)
        {
            var serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"[Arena Setup] Property '{propertyName}' not found on {target.GetType().Name}.", target);
                return;
            }

            property.boolValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Assigns a serialized (possibly private) object reference field.</summary>
        public static void SetReference(Object target, string propertyName, Object value)
        {
            var serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"[Arena Setup] Property '{propertyName}' not found on {target.GetType().Name}.", target);
                return;
            }

            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Returns the index of a named user layer, creating it in the first free slot (8–31) if needed.</summary>
        public static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
            {
                return existing;
            }

            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets.Length == 0)
            {
                Debug.LogError("[Arena Setup] TagManager not found; cannot create layer " + layerName);
                return 0;
            }

            var tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log($"[Arena Setup] Created layer '{layerName}' at index {i}.");
                    return i;
                }
            }

            Debug.LogError($"[Arena Setup] No free layer slot for '{layerName}'.");
            return 0;
        }

        private static Shader FindLitShader()
        {
            foreach (string shaderName in LitShaderNames)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader != null)
                {
                    return shader;
                }
            }

            Debug.LogError("[Arena Setup] No lit shader found. Is the URP package installed?");
            return Shader.Find("Hidden/InternalErrorShader");
        }
    }
}
