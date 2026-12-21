namespace Arena.EditorTools.Setup
{
    /// <summary>Central list of asset paths used by the editor tooling.</summary>
    internal static class ArenaEditorPaths
    {
        public const string Root = "Assets/_Project";

        public const string InputActions = Root + "/Settings/Input/ArenaInputActions.inputactions";

        public const string RenderingFolder = Root + "/Settings/Rendering";
        public const string UrpAsset = RenderingFolder + "/URP_PC.asset";
        public const string UrpRenderer = RenderingFolder + "/URP_PC_Renderer.asset";
        public const string VolumeProfile = RenderingFolder + "/VP_Prototype.asset";

        public const string MaterialsFolder = Root + "/Art/Materials/Prototype";
        public const string GeneratedMeshesFolder = Root + "/Art/Models/Generated";

        public const string CharacterDataFolder = Root + "/Data/Characters";
        public const string DefaultMotorSettings = CharacterDataFolder + "/CMS_Default.asset";
        public const string CustomizationCatalog = CharacterDataFolder + "/CustomizationCatalog.asset";

        public const string WorldDataFolder = Root + "/Data/World";
        public const string WorldProfile = WorldDataFolder + "/WGP_Arena.asset";

        public const string CharacterPreviewPrefab = Root + "/Prefabs/Characters/PF_CharacterPreview.prefab";
        public const string StructurePrefabsFolder = Root + "/Prefabs/Structures";
        public const string ObstaclePrefabsFolder = Root + "/Prefabs/Obstacles";
        public const string NaturePrefabsFolder = Root + "/Prefabs/Nature";

        public const string UiFolder = Root + "/UI";
        public const string PanelSettings = UiFolder + "/Themes/PS_Arena.asset";
        public const string RuntimeTheme = UiFolder + "/Themes/ArenaRuntimeTheme.tss";
        public const string MainMenuUxml = UiFolder + "/MainMenu/MainMenu.uxml";
        public const string InGameUxml = UiFolder + "/InGame/InGame.uxml";

        public const string CharacterPrefabsFolder = Root + "/Prefabs/Characters";
        public const string PlayerPrefab = CharacterPrefabsFolder + "/PF_Player.prefab";

        public const string CameraPrefabsFolder = Root + "/Prefabs/Cameras";
        public const string CameraPrefab = CameraPrefabsFolder + "/PF_ThirdPersonCamera.prefab";

        public const string EnvironmentPrefabsFolder = Root + "/Prefabs/Environment";

        public const string ScenesFolder = Root + "/Scenes";
        public const string PrototypeScene = ScenesFolder + "/Prototype.unity";
        public const string MainMenuScene = ScenesFolder + "/MainMenu.unity";
        public const string ArenaScene = ScenesFolder + "/Arena.unity";
    }
}
