using Arena.Gameplay.CameraSystem;
using System.Collections.Generic;
using Arena.Gameplay.Characters;
using Arena.Gameplay.Characters.Appearance;
using Arena.Gameplay.InputHandling;
using Arena.Gameplay.ViewModel;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Arena.EditorTools.Setup
{
    /// <summary>All generated prototype assets, handed to the scene builder.</summary>
    internal sealed class PrototypeAssets
    {
        public Material Grass;
        public Material Stone;
        public Material DarkStone;
        public Material Rock;
        public Material TestOrange;
        public Material TestBlue;
        public Material TestYellow;
        public Material SpawnPad;

        public Mesh StartPlatformMesh;
        public Mesh SpawnPadMesh;
        public Mesh RuinPillarMesh;

        public GameObject[] TreePrefabs;
        public GameObject[] RockPrefabs;
        public GameObject PlayerPrefab;
        public GameObject CharacterPreviewPrefab;
        public GameObject CameraPrefab;
    }

    /// <summary>
    /// Generates placeholder materials, meshes and prefabs (player, camera, trees, rocks).
    /// Everything is regenerated in place, so references in scenes stay valid.
    /// </summary>
    internal static class PrototypeAssetGenerator
    {
        public const string ViewModelLayerName = "ViewModel";

        public static PrototypeAssets Generate()
        {
            var assets = new PrototypeAssets
            {
                Grass = EditorAssetUtility.GetOrCreateFlatMaterial("Grass", PrototypePalette.Grass),
                Stone = EditorAssetUtility.GetOrCreateFlatMaterial("Stone", PrototypePalette.Stone),
                DarkStone = EditorAssetUtility.GetOrCreateFlatMaterial("DarkStone", PrototypePalette.DarkStone),
                Rock = EditorAssetUtility.GetOrCreateFlatMaterial("Rock", PrototypePalette.Rock),
                TestOrange = EditorAssetUtility.GetOrCreateFlatMaterial("Test_Orange", PrototypePalette.TestOrange),
                TestBlue = EditorAssetUtility.GetOrCreateFlatMaterial("Test_Blue", PrototypePalette.TestBlue),
                TestYellow = EditorAssetUtility.GetOrCreateFlatMaterial("Test_Yellow", PrototypePalette.TestYellow),
                SpawnPad = EditorAssetUtility.GetOrCreateFlatMaterial("SpawnPad", PrototypePalette.SpawnPad),
            };

            assets.StartPlatformMesh = SaveMesh(LowPolyMeshBuilder.Frustum("SM_StartPlatform", 12, 9f, 8.6f, 0.35f), "SM_StartPlatform");
            assets.SpawnPadMesh = SaveMesh(LowPolyMeshBuilder.Frustum("SM_SpawnPad", 8, 0.7f, 0.6f, 0.25f), "SM_SpawnPad");
            assets.RuinPillarMesh = SaveMesh(LowPolyMeshBuilder.Frustum("SM_RuinPillar", 6, 0.6f, 0.5f, 1f), "SM_RuinPillar");

            assets.TreePrefabs = new[] { CreatePineTree(), CreateBroadleafTree() };
            assets.RockPrefabs = new[]
            {
                CreateRock("PF_Rock_A", 11, new Vector3(1.2f, 0.7f, 1f)),
                CreateRock("PF_Rock_B", 23, new Vector3(1f, 0.9f, 1.1f)),
                CreateRock("PF_Rock_C", 37, new Vector3(1.6f, 0.6f, 1.2f)),
            };

            CharacterMotorSettings motorSettings = GetOrCreateMotorSettings();
            assets.PlayerPrefab = CreatePlayerPrefab(motorSettings);
            assets.CharacterPreviewPrefab = CreateCharacterPreviewPrefab();
            assets.CameraPrefab = CreateCameraPrefab();

            AssetDatabase.SaveAssets();
            return assets;
        }

        private static Mesh SaveMesh(Mesh mesh, string fileName)
        {
            return EditorAssetUtility.SaveOrReplace(mesh, $"{ArenaEditorPaths.GeneratedMeshesFolder}/{fileName}.asset");
        }

        private static CharacterMotorSettings GetOrCreateMotorSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CharacterMotorSettings>(ArenaEditorPaths.DefaultMotorSettings);
            if (settings != null)
            {
                return settings; // Never overwrite designer tuning.
            }

            EditorAssetUtility.EnsureFolder(ArenaEditorPaths.CharacterDataFolder);
            settings = ScriptableObject.CreateInstance<CharacterMotorSettings>();
            AssetDatabase.CreateAsset(settings, ArenaEditorPaths.DefaultMotorSettings);
            return settings;
        }

        private static GameObject CreatePineTree()
        {
            Mesh trunk = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Pine_Trunk", 6, 0.28f, 0.2f, 1.6f), "SM_Pine_Trunk");
            Mesh crownLow = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Pine_CrownLow", 7, 1.6f, 0f, 2.4f), "SM_Pine_CrownLow");
            Mesh crownMid = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Pine_CrownMid", 7, 1.25f, 0f, 2.1f), "SM_Pine_CrownMid");
            Mesh crownTop = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Pine_CrownTop", 7, 0.85f, 0f, 1.7f), "SM_Pine_CrownTop");

            Material bark = EditorAssetUtility.GetOrCreateFlatMaterial("Bark", PrototypePalette.Bark);
            Material leaves = EditorAssetUtility.GetOrCreateFlatMaterial("PineLeaves", PrototypePalette.PineLeaves);

            var root = new GameObject("PF_Tree_Pine");
            AddMeshChild(root.transform, "Trunk", trunk, bark, Vector3.zero);
            AddMeshChild(root.transform, "CrownLow", crownLow, leaves, new Vector3(0f, 1.3f, 0f));
            AddMeshChild(root.transform, "CrownMid", crownMid, leaves, new Vector3(0f, 2.5f, 0f));
            AddMeshChild(root.transform, "CrownTop", crownTop, leaves, new Vector3(0f, 3.6f, 0f));

            var collider = root.AddComponent<CapsuleCollider>();
            collider.radius = 0.3f;
            collider.height = 3f;
            collider.center = new Vector3(0f, 1.5f, 0f);

            return SaveEnvironmentPrefab(root);
        }

        private static GameObject CreateBroadleafTree()
        {
            Mesh trunk = SaveMesh(LowPolyMeshBuilder.Frustum("SM_Broadleaf_Trunk", 6, 0.3f, 0.22f, 2.2f), "SM_Broadleaf_Trunk");
            Mesh crown = SaveMesh(LowPolyMeshBuilder.Rock("SM_Broadleaf_Crown", 5, 1.7f, new Vector3(1f, 0.85f, 1f), 0.18f), "SM_Broadleaf_Crown");

            Material bark = EditorAssetUtility.GetOrCreateFlatMaterial("Bark", PrototypePalette.Bark);
            Material leaves = EditorAssetUtility.GetOrCreateFlatMaterial("BroadLeaves", PrototypePalette.BroadLeaves);

            var root = new GameObject("PF_Tree_Broadleaf");
            AddMeshChild(root.transform, "Trunk", trunk, bark, Vector3.zero);
            AddMeshChild(root.transform, "Crown", crown, leaves, new Vector3(0f, 3.4f, 0f));

            var collider = root.AddComponent<CapsuleCollider>();
            collider.radius = 0.32f;
            collider.height = 2.6f;
            collider.center = new Vector3(0f, 1.3f, 0f);

            return SaveEnvironmentPrefab(root);
        }

        private static GameObject CreateRock(string prefabName, int seed, Vector3 scale)
        {
            Mesh mesh = SaveMesh(LowPolyMeshBuilder.Rock($"SM_{prefabName}", seed, 1f, scale), $"SM_{prefabName}");
            Material material = EditorAssetUtility.GetOrCreateFlatMaterial("Rock", PrototypePalette.Rock);

            var root = new GameObject(prefabName);
            GameObject visual = AddMeshChild(root.transform, "Mesh", mesh, material, Vector3.zero);

            var collider = visual.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;

            return SaveEnvironmentPrefab(root);
        }

        private static GameObject CreatePlayerPrefab(CharacterMotorSettings motorSettings)
        {
            var inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ArenaEditorPaths.InputActions);
            if (inputActions == null)
            {
                Debug.LogError($"[Arena Setup] Input actions not found at {ArenaEditorPaths.InputActions}.");
            }

            int viewModelLayer = EditorAssetUtility.EnsureLayer(ViewModelLayerName);

            var root = new GameObject("PF_Player") { tag = "Player" };

            var controller = root.AddComponent<CharacterController>();
            controller.height = motorSettings.StandingHeight;
            controller.radius = motorSettings.Radius;
            controller.center = new Vector3(0f, motorSettings.StandingHeight * 0.5f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.35f;
            controller.skinWidth = 0.05f;
            controller.minMoveDistance = 0f;

            // Low-poly body: invisible to the first-person camera but still casts a shadow.
            CharacterCustomizationCatalog catalog = CharacterModelBuilder.GetOrCreateCatalog();
            CharacterModel body = CharacterModelBuilder.Build(root.transform, "Visual");
            GameObject visual = body.Root;
            foreach (Renderer bodyRenderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                bodyRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }

            // Camera rig: CameraPivot (pitch, crouch height) > CameraHolder (bob/landing) > Main Camera.
            var cameraPivot = new GameObject("CameraPivot");
            cameraPivot.transform.SetParent(root.transform, false);
            cameraPivot.transform.localPosition = new Vector3(0f, motorSettings.StandingHeight * 0.9f, 0f);

            var cameraHolder = new GameObject("CameraHolder");
            cameraHolder.transform.SetParent(cameraPivot.transform, false);

            Camera mainCamera = CreateFirstPersonCameras(cameraHolder.transform, viewModelLayer, out Transform viewModelRoot);
            CreateArms(viewModelRoot, viewModelLayer, out Transform leftArm, out Transform rightArm);

            var inputReader = root.AddComponent<PlayerInputReader>();
            var stamina = root.AddComponent<Stamina>();
            var motor = root.AddComponent<CharacterMotor>();
            var look = root.AddComponent<FirstPersonLook>();
            var playerController = root.AddComponent<PlayerCharacterController>();
            var bodyAdjuster = root.AddComponent<CharacterBodyAdjuster>();
            var cameraEffects = cameraHolder.AddComponent<FirstPersonCameraEffects>();
            var arms = viewModelRoot.gameObject.AddComponent<FirstPersonArmsAnimator>();

            // Appearance: body + first-person arms share the player's chosen colors.
            var armSkin = new List<Renderer>();
            var armOutfit = new List<Renderer>();
            foreach (Renderer armRenderer in viewModelRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (armRenderer.name == "Sleeve")
                {
                    armOutfit.Add(armRenderer);
                }
                else if (armRenderer.name != "Cuff")
                {
                    armSkin.Add(armRenderer);
                }
            }

            CharacterModelBuilder.AddApplier(root, body, catalog, armSkin, armOutfit);
            root.AddComponent<LocalPlayerAppearance>();

            EditorAssetUtility.SetReference(inputReader, "_actions", inputActions);
            EditorAssetUtility.SetReference(motor, "_settings", motorSettings);
            EditorAssetUtility.SetReference(motor, "_stamina", stamina);
            EditorAssetUtility.SetReference(look, "_input", inputReader);
            EditorAssetUtility.SetReference(look, "_cameraPivot", cameraPivot.transform);
            EditorAssetUtility.SetReference(playerController, "_input", inputReader);
            EditorAssetUtility.SetReference(playerController, "_firstPersonLook", look);
            EditorAssetUtility.SetReference(playerController, "_cameraTarget", cameraPivot.transform);
            EditorAssetUtility.SetReference(playerController, "_cameraTransform", mainCamera.transform);
            EditorAssetUtility.SetReference(bodyAdjuster, "_motor", motor);
            EditorAssetUtility.SetReference(bodyAdjuster, "_bodyVisual", visual.transform);
            EditorAssetUtility.SetReference(bodyAdjuster, "_cameraTarget", cameraPivot.transform);
            EditorAssetUtility.SetReference(cameraEffects, "_motor", motor);
            EditorAssetUtility.SetReference(cameraEffects, "_camera", mainCamera);
            EditorAssetUtility.SetReference(arms, "_motor", motor);
            EditorAssetUtility.SetReference(arms, "_look", look);
            EditorAssetUtility.SetReference(arms, "_input", inputReader);
            EditorAssetUtility.SetReference(arms, "_leftArm", leftArm);
            EditorAssetUtility.SetReference(arms, "_rightArm", rightArm);

            return SavePrefab(root, ArenaEditorPaths.CharacterPrefabsFolder, ArenaEditorPaths.PlayerPrefab);
        }

        /// <summary>Menu preview character: the same body as the player, with idle animation.</summary>
        private static GameObject CreateCharacterPreviewPrefab()
        {
            CharacterCustomizationCatalog catalog = CharacterModelBuilder.GetOrCreateCatalog();
            var root = new GameObject("PF_CharacterPreview");
            CharacterModel model = CharacterModelBuilder.Build(root.transform, "Model");
            CharacterModelBuilder.AddApplier(root, model, catalog);

            var idle = root.AddComponent<ProceduralIdleAnimator>();
            EditorAssetUtility.SetReference(idle, "_torso", model.Torso);
            EditorAssetUtility.SetReference(idle, "_head", model.Head);
            EditorAssetUtility.SetReference(idle, "_leftArm", model.LeftArm);
            EditorAssetUtility.SetReference(idle, "_rightArm", model.RightArm);

            return SavePrefab(root, ArenaEditorPaths.CharacterPrefabsFolder, ArenaEditorPaths.CharacterPreviewPrefab);
        }

        /// <summary>
        /// Creates the world camera plus an overlay camera that only renders the arms, so the arms
        /// never clip into walls and keep a fixed field of view (URP camera stacking).
        /// </summary>
        private static Camera CreateFirstPersonCameras(Transform parent, int viewModelLayer, out Transform viewModelRoot)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(parent, false);

            var worldCamera = cameraObject.AddComponent<Camera>();
            worldCamera.nearClipPlane = 0.05f;
            worldCamera.farClipPlane = 600f;
            worldCamera.fieldOfView = 75f;
            worldCamera.cullingMask &= ~(1 << viewModelLayer);
            cameraObject.AddComponent<AudioListener>();

            UniversalAdditionalCameraData worldCameraData = worldCamera.GetUniversalAdditionalCameraData();
            worldCameraData.renderType = CameraRenderType.Base;
            worldCameraData.renderPostProcessing = true;
            worldCameraData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var overlayObject = new GameObject("ViewModelCamera");
            overlayObject.transform.SetParent(cameraObject.transform, false);
            var overlayCamera = overlayObject.AddComponent<Camera>();
            overlayCamera.nearClipPlane = 0.01f;
            overlayCamera.farClipPlane = 5f;
            overlayCamera.fieldOfView = 60f;
            overlayCamera.cullingMask = 1 << viewModelLayer;

            UniversalAdditionalCameraData overlayData = overlayCamera.GetUniversalAdditionalCameraData();
            overlayData.renderType = CameraRenderType.Overlay;
            overlayData.renderShadows = false;
            worldCameraData.cameraStack.Add(overlayCamera);

            var viewModel = new GameObject("ViewModel") { layer = viewModelLayer };
            viewModel.transform.SetParent(cameraObject.transform, false);
            viewModelRoot = viewModel.transform;

            return worldCamera;
        }

        private static void CreateArms(Transform viewModelRoot, int layer, out Transform leftArm, out Transform rightArm)
        {
            Material sleeve = EditorAssetUtility.GetOrCreateFlatMaterial("FP_Sleeve", PrototypePalette.PlayerBody);
            Material cuff = EditorAssetUtility.GetOrCreateFlatMaterial("FP_Cuff", PrototypePalette.PlayerGear);
            Material skin = EditorAssetUtility.GetOrCreateFlatMaterial("FP_Skin", PrototypePalette.Skin);

            Mesh sleeveMesh = SaveMesh(LowPolyMeshBuilder.Frustum("SM_FP_Sleeve", 7, 0.07f, 0.055f, 0.4f), "SM_FP_Sleeve");
            Mesh cuffMesh = SaveMesh(LowPolyMeshBuilder.Frustum("SM_FP_Cuff", 7, 0.064f, 0.061f, 0.06f), "SM_FP_Cuff");

            rightArm = CreateArm(viewModelRoot, "RightArm", 1f, sleeveMesh, cuffMesh, sleeve, cuff, skin);
            leftArm = CreateArm(viewModelRoot, "LeftArm", -1f, sleeveMesh, cuffMesh, sleeve, cuff, skin);

            foreach (Transform child in viewModelRoot.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = layer;
            }

            foreach (MeshRenderer armRenderer in viewModelRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                armRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Builds one low-poly arm. The pivot is the shoulder; the arm extends along local +Z.</summary>
        private static Transform CreateArm(Transform parent, string name, float side,
            Mesh sleeveMesh, Mesh cuffMesh, Material sleeve, Material cuff, Material skin)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(side * 0.3f, -0.36f, 0.06f);
            pivot.localRotation = Quaternion.Euler(-10f, -side * 12f, 0f);

            // Frustum meshes are built along +Y; rotate 90° around X so they point along +Z.
            Quaternion alongZ = Quaternion.Euler(90f, 0f, 0f);
            GameObject sleeveObject = AddMeshChild(pivot, "Sleeve", sleeveMesh, sleeve, Vector3.zero);
            sleeveObject.transform.localRotation = alongZ;
            GameObject cuffObject = AddMeshChild(pivot, "Cuff", cuffMesh, cuff, new Vector3(0f, 0f, 0.37f));
            cuffObject.transform.localRotation = alongZ;

            var hand = new GameObject("Hand").transform;
            hand.SetParent(pivot, false);
            hand.localPosition = new Vector3(0f, 0f, 0.47f);
            hand.localRotation = Quaternion.Euler(0f, 0f, -side * 20f);

            AddPrimitive(hand, PrimitiveType.Cube, "Palm", skin, Vector3.zero, new Vector3(0.085f, 0.042f, 0.1f));
            GameObject fingers = AddPrimitive(hand, PrimitiveType.Cube, "Fingers", skin,
                new Vector3(0f, -0.014f, 0.062f), new Vector3(0.082f, 0.036f, 0.055f));
            fingers.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            GameObject thumb = AddPrimitive(hand, PrimitiveType.Cube, "Thumb", skin,
                new Vector3(-side * 0.05f, 0.006f, 0.01f), new Vector3(0.026f, 0.026f, 0.065f));
            thumb.transform.localRotation = Quaternion.Euler(0f, -side * 28f, 0f);

            return pivot;
        }

        private static GameObject CreateCameraPrefab()
        {
            var root = new GameObject("PF_ThirdPersonCamera") { tag = "MainCamera" };

            var camera = root.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 600f;
            camera.fieldOfView = 60f;

            root.AddComponent<AudioListener>();

            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            root.AddComponent<ThirdPersonOrbitCamera>();

            return SavePrefab(root, ArenaEditorPaths.CameraPrefabsFolder, ArenaEditorPaths.CameraPrefab);
        }

        private static GameObject AddMeshChild(Transform parent, string name, Mesh mesh, Material material, Vector3 localPosition)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = material;
            return child;
        }

        private static GameObject AddPrimitive(Transform parent, PrimitiveType type, string name, Material material, Vector3 localPosition, Vector3 localScale)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            Object.DestroyImmediate(primitive.GetComponent<Collider>()); // The CharacterController is the only collider.
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = localPosition;
            primitive.transform.localScale = localScale;
            primitive.GetComponent<MeshRenderer>().sharedMaterial = material;
            return primitive;
        }

        private static GameObject SaveEnvironmentPrefab(GameObject root)
        {
            string path = $"{ArenaEditorPaths.EnvironmentPrefabsFolder}/{root.name}.prefab";
            return SavePrefab(root, ArenaEditorPaths.EnvironmentPrefabsFolder, path);
        }

        private static GameObject SavePrefab(GameObject root, string folder, string path)
        {
            EditorAssetUtility.EnsureFolder(folder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
