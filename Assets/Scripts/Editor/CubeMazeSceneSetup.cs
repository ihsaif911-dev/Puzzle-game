using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CubeMazeEscape.EditorTools
{
    /// <summary>
    /// Editor automation utility to construct all URP materials, lighting, post-processing bloom,
    /// UI hierarchy, and the main playable scene (Assets/Scenes/CubeMazeEscape.unity).
    /// </summary>
    public static class CubeMazeSceneSetup
    {
        public const string MainScenePath = "Assets/Scenes/CubeMazeEscape.unity";
        private const string VolumeProfilePath = "Assets/Settings/CubeMazeVolumeProfile.asset";

        [MenuItem("Tools/Cube Maze Escape/Rebuild Scene and Assets")]
        public static void RebuildFromMenu()
        {
            string summary = BuildCompleteProject();
            Debug.Log($"[CubeMazeEscape] {summary}");
        }

        public static string BuildCompleteProject()
        {
            EnsureFolders();
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material floorLight = CreateOrUpdateMaterial(urpLit, "Assets/Materials/FloorLight.mat", new Color(0.54f, 0.81f, 0.32f), 0.20f, null);
            Material floorDark = CreateOrUpdateMaterial(urpLit, "Assets/Materials/FloorDark.mat", new Color(0.48f, 0.74f, 0.26f), 0.20f, null);
            Material wallBase = CreateOrUpdateMaterial(urpLit, "Assets/Materials/WallBase.mat", new Color(0.55f, 0.59f, 0.64f), 0.28f, null);
            Material wallCap = CreateOrUpdateMaterial(urpLit, "Assets/Materials/WallCap.mat", new Color(0.69f, 0.73f, 0.78f), 0.32f, null);
            Material islandGrass = CreateOrUpdateMaterial(urpLit, "Assets/Materials/IslandGrass.mat", new Color(0.44f, 0.73f, 0.24f), 0.18f, null);
            Material rockUpper = CreateOrUpdateMaterial(urpLit, "Assets/Materials/IslandRockUpper.mat", new Color(0.55f, 0.38f, 0.28f), 0.12f, null);
            Material rockLower = CreateOrUpdateMaterial(urpLit, "Assets/Materials/IslandRockLower.mat", new Color(0.42f, 0.29f, 0.21f), 0.10f, null);
            Material startPad = CreateOrUpdateMaterial(urpLit, "Assets/Materials/StartPad.mat", new Color(0.85f, 0.95f, 0.47f), 0.35f, null);
            Material exitFrame = CreateOrUpdateMaterial(urpLit, "Assets/Materials/ExitPortalFrame.mat", new Color(0.12f, 0.74f, 0.95f), 0.60f, new Color(0.10f, 0.85f, 1.0f) * 1.4f);
            Material exitCore = CreateOrUpdateMaterial(urpLit, "Assets/Materials/ExitPortalCore.mat", new Color(0.70f, 0.98f, 1.0f), 0.80f, new Color(0.35f, 0.95f, 1.0f) * 2.4f);
            Material playerMain = CreateOrUpdateMaterial(urpLit, "Assets/Materials/PlayerCube.mat", new Color(1.0f, 0.58f, 0.11f), 0.45f, new Color(1.0f, 0.42f, 0.0f) * 0.18f);
            Material playerTop = CreateOrUpdateMaterial(urpLit, "Assets/Materials/PlayerCubeTop.mat", new Color(1.0f, 0.74f, 0.32f), 0.50f, null);
            Material treeFoliage = CreateOrUpdateMaterial(urpLit, "Assets/Materials/TreeFoliage.mat", new Color(0.35f, 0.66f, 0.20f), 0.15f, null);
            Material treeTrunk = CreateOrUpdateMaterial(urpLit, "Assets/Materials/TreeTrunk.mat", new Color(0.44f, 0.29f, 0.20f), 0.12f, null);
            Material cloudWhite = CreateOrUpdateMaterial(urpLit, "Assets/Materials/CloudWhite.mat", new Color(0.96f, 0.98f, 1.0f), 0.05f, new Color(0.82f, 0.91f, 1.0f) * 0.22f);

            VolumeProfile bloomProfile = CreateOrUpdateVolumeProfile();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Configure clean sunlit sky-island ambient lighting.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.74f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.70f, 0.82f, 0.90f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.44f, 0.36f);
            RenderSettings.fog = false;

            // 1. Directional Sun Light with soft shadows
            GameObject sunObj = new GameObject("Directional Light");
            sunObj.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            Light sunLight = sunObj.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1.0f, 0.98f, 0.93f);
            sunLight.intensity = 1.55f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.58f;
            if (sunObj.GetComponent<UniversalAdditionalLightData>() == null)
            {
                sunObj.AddComponent<UniversalAdditionalLightData>();
            }

            // 2. Global Volume for subtle glowing exit portal Bloom
            GameObject volumeObj = new GameObject("Global Volume");
            Volume volume = volumeObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = bloomProfile;

            // 3. Fixed Top-Down Orthographic Camera (86.5 degrees)
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            CameraController cameraController = camObj.AddComponent<CameraController>();

            // 4. Maze Environment Builder (pre-populated with Level 1 preview)
            GameObject mazeObj = new GameObject("MazeEnvironment");
            MazeBuilder mazeBuilder = mazeObj.AddComponent<MazeBuilder>();
            mazeBuilder.SetMaterials(
                floorLight, floorDark, wallBase, wallCap,
                islandGrass, rockUpper, rockLower,
                startPad, exitFrame, exitCore,
                playerMain, playerTop,
                treeFoliage, treeTrunk, cloudWhite);

            MazeLevel level1 = MazeLevelData.GetLevel(0);
            mazeBuilder.BuildMaze(level1);
            cameraController.FrameMaze(level1, mazeBuilder.TileSize);

            // 5. Player Cube Character
            GameObject playerObj = new GameObject("PlayerCube");
            PlayerMovement playerMovement = playerObj.AddComponent<PlayerMovement>();
            playerMovement.InitializeForLevel(level1, mazeBuilder.TileSize, playerMain, playerTop);

            // 6. UI Canvas & EventSystem (Input System UI Module)
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = new GameObject("UICanvas");
            UIManager uiManager = canvasObj.AddComponent<UIManager>();
            uiManager.BuildUIHierarchy();

            // 7. Central GameManager wired to all scene systems
            GameObject gmObj = new GameObject("GameManager");
            GameManager gameManager = gmObj.AddComponent<GameManager>();
            gameManager.ConfigureReferences(mazeBuilder, playerMovement, cameraController, uiManager, openMainMenuOnStart: true);

            // Save Scene & Project Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            PlayerSettings.productName = "Cube Maze Escape";
            PlayerSettings.companyName = "CubeMazeEscape";
            PlayerSettings.bundleVersion = "1.0.0";

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Saved scene '{MainScenePath}', configured BuildSettings & PlayerSettings ('{PlayerSettings.productName}'), and built Level 1 preview.";
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            profile.components.RemoveAll(c => c == null);

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(overrides: true);
                bloom.name = "Bloom";
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }

            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.95f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.55f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static Material CreateOrUpdateMaterial(Shader shader, string path, Color baseColor, float smoothness, Color? emission)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = mat == null;
            if (isNew)
            {
                mat = new Material(shader);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }

            if (isNew)
            {
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }
    }
}
