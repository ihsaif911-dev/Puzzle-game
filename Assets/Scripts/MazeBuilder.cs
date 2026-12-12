using System.Collections.Generic;
using UnityEngine;

namespace CubeMazeEscape
{
    /// <summary>
    /// Builds the 3D low-poly floating sky-island maze environment from a MazeLevel grid definition.
    /// </summary>
    public class MazeBuilder : MonoBehaviour
    {
        [Header("Grid Dimensions")]
        [SerializeField] private float tileSize = 1f;
        [SerializeField] private float wallHeight = 1.02f;

        [Header("Materials (Auto-created if unassigned)")]
        [SerializeField] private Material floorLightMaterial;
        [SerializeField] private Material floorDarkMaterial;
        [SerializeField] private Material wallBaseMaterial;
        [SerializeField] private Material wallCapMaterial;
        [SerializeField] private Material islandGrassMaterial;
        [SerializeField] private Material islandRockUpperMaterial;
        [SerializeField] private Material islandRockLowerMaterial;
        [SerializeField] private Material startPadMaterial;
        [SerializeField] private Material exitFrameMaterial;
        [SerializeField] private Material exitCoreMaterial;
        [SerializeField] private Material playerCubeMaterial;
        [SerializeField] private Material playerTopMaterial;
        [SerializeField] private Material treeFoliageMaterial;
        [SerializeField] private Material treeTrunkMaterial;
        [SerializeField] private Material cloudMaterial;

        private Transform _generatedRoot;
        private readonly List<Material> _runtimeFallbackMaterials = new List<Material>();

        public float TileSize => tileSize;
        public MazeLevel CurrentBuiltLevel { get; private set; }
        public Transform ExitMarkerTransform { get; private set; }

        public Material PlayerCubeMaterial
        {
            get
            {
                EnsureMaterials();
                return playerCubeMaterial;
            }
        }

        public Material PlayerTopMaterial
        {
            get
            {
                EnsureMaterials();
                return playerTopMaterial;
            }
        }

        /// <summary>
        /// Assigns shared persistent Material assets (used by Editor scene builder).
        /// </summary>
        public void SetMaterials(
            Material floorLight,
            Material floorDark,
            Material wallBase,
            Material wallCap,
            Material islandGrass,
            Material rockUpper,
            Material rockLower,
            Material startPad,
            Material exitFrame,
            Material exitCore,
            Material playerMain,
            Material playerTop,
            Material treeFoliage,
            Material treeTrunk,
            Material cloud)
        {
            floorLightMaterial = floorLight;
            floorDarkMaterial = floorDark;
            wallBaseMaterial = wallBase;
            wallCapMaterial = wallCap;
            islandGrassMaterial = islandGrass;
            islandRockUpperMaterial = rockUpper;
            islandRockLowerMaterial = rockLower;
            startPadMaterial = startPad;
            exitFrameMaterial = exitFrame;
            exitCoreMaterial = exitCore;
            playerCubeMaterial = playerMain;
            playerTopMaterial = playerTop;
            treeFoliageMaterial = treeFoliage;
            treeTrunkMaterial = treeTrunk;
            cloudMaterial = cloud;
        }

        /// <summary>
        /// Clears any previously generated geometry and constructs the 3D maze for the given level.
        /// </summary>
        public void BuildMaze(MazeLevel level)
        {
            if (level == null)
            {
                return;
            }

            EnsureMaterials();
            ClearMaze();

            CurrentBuiltLevel = level;
            GameObject rootObj = new GameObject($"Maze_Level_{level.LevelNumber}");
            rootObj.transform.SetParent(transform, false);
            _generatedRoot = rootObj.transform;

            BuildFloatingIslandBase(level, _generatedRoot);
            BuildMazeGrid(level, _generatedRoot);
            BuildAmbientBackdrop(level, _generatedRoot);
        }

        /// <summary>
        /// Destroys generated maze child objects safely in both Play Mode and Edit Mode.
        /// </summary>
        public void ClearMaze()
        {
            ExitMarkerTransform = null;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
            _generatedRoot = null;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _runtimeFallbackMaterials.Count; i++)
            {
                if (_runtimeFallbackMaterials[i] != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(_runtimeFallbackMaterials[i]);
                    }
                    else
                    {
                        DestroyImmediate(_runtimeFallbackMaterials[i]);
                    }
                }
            }
            _runtimeFallbackMaterials.Clear();
        }

        private void BuildFloatingIslandBase(MazeLevel level, Transform parent)
        {
            Transform islandRoot = new GameObject("FloatingIslandBase").transform;
            islandRoot.SetParent(parent, false);

            float mazeW = level.ColCount * tileSize;
            float mazeD = level.RowCount * tileSize;

            // Crossed grass slabs create a clean chamfered low-poly floating island rim around the maze.
            CreateBox("IslandGrass_Wide", islandRoot,
                new Vector3(0f, -0.26f, 0f),
                new Vector3(mazeW + 1.9f, 0.44f, mazeD + 1.25f),
                islandGrassMaterial, keepCollider: false);

            CreateBox("IslandGrass_Deep", islandRoot,
                new Vector3(0f, -0.26f, 0f),
                new Vector3(mazeW + 1.25f, 0.44f, mazeD + 1.9f),
                islandGrassMaterial, keepCollider: false);

            // Solid single floor collider underneath the entire maze plane.
            CreateBox("MazeFloorCollider", islandRoot,
                new Vector3(0f, -0.25f, 0f),
                new Vector3(mazeW, 0.5f, mazeD),
                islandGrassMaterial, keepCollider: true).GetComponent<MeshRenderer>().enabled = false;

            // Upper rocky cliff tier stepped slightly forward (-Z) so the floating island cliff is visible at 85° top-down.
            CreateBox("IslandRock_UpperA", islandRoot,
                new Vector3(0f, -0.84f, -0.32f),
                new Vector3(mazeW + 1.65f, 0.85f, mazeD + 1.45f),
                islandRockUpperMaterial, keepCollider: false);

            CreateBox("IslandRock_UpperB", islandRoot,
                new Vector3(0f, -0.84f, -0.32f),
                new Vector3(mazeW + 1.15f, 0.85f, mazeD + 1.95f),
                islandRockUpperMaterial, keepCollider: false);

            // Lower tapered rocky underside visible along the front cliff edge.
            CreateBox("IslandRock_LowerMain", islandRoot,
                new Vector3(0f, -1.62f, -0.62f),
                new Vector3(mazeW * 0.90f, 0.90f, mazeD * 0.95f),
                islandRockLowerMaterial, keepCollider: false);

            CreateBox("IslandRock_LowerTip", islandRoot,
                new Vector3(0.15f, -2.28f, -0.86f),
                new Vector3(mazeW * 0.62f, 0.65f, mazeD * 0.72f),
                islandRockLowerMaterial, keepCollider: false);

            // Subtle corner trees/rocks strictly on the outer grass rim outside the perimeter wall.
            float rimX = mazeW * 0.5f + 0.58f;
            float rimZ = mazeD * 0.5f + 0.58f;
            CreateLowPolyPineTree("RimTree_NW", islandRoot, new Vector3(-rimX + 0.15f, -0.04f, rimZ - 0.15f), 0.52f);
            CreateLowPolyRoundTree("RimTree_SE", islandRoot, new Vector3(rimX - 0.15f, -0.04f, -rimZ + 0.15f), 0.48f);
            CreateBox("RimStone_SW", islandRoot, new Vector3(-rimX + 0.2f, 0.05f, -rimZ + 0.25f), new Vector3(0.32f, 0.2f, 0.28f), wallBaseMaterial, false);
            CreateBox("RimStone_NE", islandRoot, new Vector3(rimX - 0.2f, 0.05f, rimZ - 0.25f), new Vector3(0.28f, 0.18f, 0.32f), wallBaseMaterial, false);
        }

        private void BuildMazeGrid(MazeLevel level, Transform parent)
        {
            Transform tilesRoot = new GameObject("FloorTiles").transform;
            tilesRoot.SetParent(parent, false);

            Transform wallsRoot = new GameObject("MazeWalls").transform;
            wallsRoot.SetParent(parent, false);

            Transform markersRoot = new GameObject("SpecialTiles").transform;
            markersRoot.SetParent(parent, false);

            for (int r = 0; r < level.RowCount; r++)
            {
                for (int c = 0; c < level.ColCount; c++)
                {
                    Vector2Int coord = new Vector2Int(c, r);
                    Vector3 cellWorld = level.GridToWorld(coord, tileSize, 0f);
                    bool isEven = ((c + r) & 1) == 0;
                    Material tileMat = isEven ? floorLightMaterial : floorDarkMaterial;

                    // Crisp slightly inset floor tile for clear grid readability.
                    CreateBox($"Tile_{c}_{r}", tilesRoot,
                        cellWorld + new Vector3(0f, -0.04f, 0f),
                        new Vector3(tileSize * 0.97f, 0.08f, tileSize * 0.97f),
                        tileMat, keepCollider: false);

                    TileType tileType = level.GetTile(coord);
                    if (tileType == TileType.Wall)
                    {
                        BuildWallBlock(c, r, cellWorld, wallsRoot);
                    }
                    else if (tileType == TileType.Start)
                    {
                        BuildStartMarker(cellWorld, markersRoot);
                    }
                    else if (tileType == TileType.Exit)
                    {
                        BuildExitPortal(cellWorld, markersRoot);
                    }
                }
            }
        }

        private void BuildWallBlock(int col, int row, Vector3 cellWorld, Transform wallsRoot)
        {
            float bodyHeight = wallHeight * 0.88f;
            float capHeight = wallHeight * 0.14f;

            GameObject wallBody = CreateBox($"Wall_{col}_{row}", wallsRoot,
                cellWorld + new Vector3(0f, bodyHeight * 0.5f, 0f),
                new Vector3(tileSize, bodyHeight, tileSize),
                wallBaseMaterial, keepCollider: true);

            // Slightly beveled lighter top stone cap gives crisp low-poly 3D wall definition.
            CreateBox("Cap", wallBody.transform,
                new Vector3(0f, bodyHeight * 0.5f + capHeight * 0.45f, 0f),
                new Vector3(0.90f, capHeight / bodyHeight, 0.90f),
                wallCapMaterial, keepCollider: false);
        }

        private void BuildStartMarker(Vector3 cellWorld, Transform parent)
        {
            GameObject startPad = CreateBox("StartTilePad", parent,
                cellWorld + new Vector3(0f, 0.015f, 0f),
                new Vector3(tileSize * 0.78f, 0.03f, tileSize * 0.78f),
                startPadMaterial, keepCollider: false);
            startPad.name = "StartMarker";
        }

        private void BuildExitPortal(Vector3 cellWorld, Transform parent)
        {
            GameObject exitRoot = new GameObject("ExitPortal");
            exitRoot.transform.SetParent(parent, false);
            exitRoot.transform.position = cellWorld;
            ExitMarkerTransform = exitRoot.transform;

            // Trigger collider on ExitPortal for physical arrival verification alongside grid coordinates.
            BoxCollider trigger = exitRoot.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.45f, 0f);
            trigger.size = new Vector3(tileSize * 0.55f, 0.9f, tileSize * 0.55f);

            // Glowing outer portal border.
            CreateBox("PortalFrame", exitRoot.transform,
                new Vector3(0f, 0.025f, 0f),
                new Vector3(tileSize * 0.84f, 0.05f, tileSize * 0.84f),
                exitFrameMaterial, keepCollider: false);

            // Bright emissive portal core pad.
            CreateBox("PortalCore", exitRoot.transform,
                new Vector3(0f, 0.045f, 0f),
                new Vector3(tileSize * 0.60f, 0.06f, tileSize * 0.60f),
                exitCoreMaterial, keepCollider: false);

            // Floating rotating glowing crystal beacon above the exit tile.
            GameObject beacon = CreateBox("ExitBeacon", exitRoot.transform,
                new Vector3(0f, 0.52f, 0f),
                new Vector3(tileSize * 0.27f, tileSize * 0.27f, tileSize * 0.27f),
                exitCoreMaterial, keepCollider: false);
            beacon.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            beacon.AddComponent<ExitBeaconAnimator>();

            // Soft cyan point light casting a subtle glow on neighboring stone blocks.
            GameObject lightObj = new GameObject("ExitGlowLight");
            lightObj.transform.SetParent(exitRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(0.25f, 0.92f, 1f, 1f);
            pointLight.range = 3.2f;
            pointLight.intensity = 1.9f;
            pointLight.shadows = LightShadows.None;
        }

        private void BuildAmbientBackdrop(MazeLevel level, Transform parent)
        {
            Transform backdropRoot = new GameObject("SkyBackdrop").transform;
            backdropRoot.SetParent(parent, false);

            float halfW = (level.ColCount * tileSize) * 0.5f;
            float halfD = (level.RowCount * tileSize) * 0.5f;

            // Decorative mini floating islands well outside the left/right edges of the square maze.
            CreateMiniFloatingIsland("MiniIsland_LeftTop", backdropRoot,
                new Vector3(-(halfW + 3.4f), -1.6f, halfD * 0.48f), 1.45f, pineTree: true, phase: 0.3f);
            CreateMiniFloatingIsland("MiniIsland_LeftBottom", backdropRoot,
                new Vector3(-(halfW + 3.9f), -2.4f, -halfD * 0.45f), 1.15f, pineTree: false, phase: 1.7f);
            CreateMiniFloatingIsland("MiniIsland_RightTop", backdropRoot,
                new Vector3(halfW + 3.5f, -1.7f, halfD * 0.52f), 1.4f, pineTree: false, phase: 2.5f);
            CreateMiniFloatingIsland("MiniIsland_RightBottom", backdropRoot,
                new Vector3(halfW + 3.2f, -2.2f, -halfD * 0.50f), 1.25f, pineTree: true, phase: 3.9f);

            // Soft low-poly clouds far below in the sky margin.
            CreateCloudCluster("Cloud_NW", backdropRoot, new Vector3(-(halfW + 5.1f), -4.2f, halfD * 0.85f), 1.1f, 0.8f);
            CreateCloudCluster("Cloud_SW", backdropRoot, new Vector3(-(halfW + 4.8f), -4.6f, -halfD * 0.88f), 0.95f, 2.1f);
            CreateCloudCluster("Cloud_NE", backdropRoot, new Vector3(halfW + 5.0f, -4.4f, halfD * 0.82f), 1.05f, 3.4f);
            CreateCloudCluster("Cloud_SE", backdropRoot, new Vector3(halfW + 4.7f, -4.8f, -halfD * 0.86f), 0.9f, 4.7f);
        }

        private void CreateMiniFloatingIsland(string name, Transform parent, Vector3 pos, float size, bool pineTree, float phase)
        {
            GameObject island = new GameObject(name);
            island.transform.SetParent(parent, false);
            island.transform.localPosition = pos;

            BackgroundFloatAnimator anim = island.AddComponent<BackgroundFloatAnimator>();
            anim.Amplitude = 0.12f;
            anim.Frequency = 0.65f;
            anim.PhaseOffset = phase;

            CreateBox("Grass", island.transform, Vector3.zero, new Vector3(size, 0.32f, size), islandGrassMaterial, false);
            CreateBox("RockTop", island.transform, new Vector3(0f, -0.44f, -0.18f), new Vector3(size * 0.88f, 0.58f, size * 0.92f), islandRockUpperMaterial, false);
            CreateBox("RockBottom", island.transform, new Vector3(0f, -0.88f, -0.34f), new Vector3(size * 0.56f, 0.48f, size * 0.64f), islandRockLowerMaterial, false);

            if (pineTree)
            {
                CreateLowPolyPineTree("Tree", island.transform, new Vector3(0f, 0.16f, 0f), size * 0.45f);
            }
            else
            {
                CreateLowPolyRoundTree("Tree", island.transform, new Vector3(0f, 0.16f, 0f), size * 0.45f);
            }
        }

        private void CreateCloudCluster(string name, Transform parent, Vector3 pos, float scale, float phase)
        {
            GameObject cloud = new GameObject(name);
            cloud.transform.SetParent(parent, false);
            cloud.transform.localPosition = pos;

            BackgroundFloatAnimator anim = cloud.AddComponent<BackgroundFloatAnimator>();
            anim.Amplitude = 0.16f;
            anim.Frequency = 0.45f;
            anim.PhaseOffset = phase;

            CreateSphere("PuffCenter", cloud.transform, Vector3.zero, new Vector3(1.6f, 0.65f, 1.05f) * scale, cloudMaterial);
            CreateSphere("PuffLeft", cloud.transform, new Vector3(-0.7f, -0.08f, 0.05f) * scale, new Vector3(1.05f, 0.5f, 0.85f) * scale, cloudMaterial);
            CreateSphere("PuffRight", cloud.transform, new Vector3(0.72f, -0.06f, -0.05f) * scale, new Vector3(1.1f, 0.52f, 0.88f) * scale, cloudMaterial);
        }

        private void CreateLowPolyPineTree(string name, Transform parent, Vector3 localPos, float scale)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = localPos;
            tree.transform.localScale = Vector3.one * scale;

            CreateBox("Trunk", tree.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.28f, 0.5f, 0.28f), treeTrunkMaterial, false);
            CreateBox("Tier1", tree.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.95f, 0.42f, 0.95f), treeFoliageMaterial, false).transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
            CreateBox("Tier2", tree.transform, new Vector3(0f, 1.02f, 0f), new Vector3(0.68f, 0.38f, 0.68f), treeFoliageMaterial, false).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            CreateBox("Tier3", tree.transform, new Vector3(0f, 1.32f, 0f), new Vector3(0.40f, 0.32f, 0.40f), treeFoliageMaterial, false);
        }

        private void CreateLowPolyRoundTree(string name, Transform parent, Vector3 localPos, float scale)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = localPos;
            tree.transform.localScale = Vector3.one * scale;

            CreateBox("Trunk", tree.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.26f, 0.56f, 0.26f), treeTrunkMaterial, false);
            CreateSphere("CanopyMain", tree.transform, new Vector3(0f, 0.88f, 0f), new Vector3(1.05f, 0.88f, 1.05f), treeFoliageMaterial);
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material material, bool keepCollider)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;

            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!keepCollider)
            {
                Collider col = obj.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(col);
                    }
                    else
                    {
                        DestroyImmediate(col);
                    }
                }
            }

            return obj;
        }

        private static GameObject CreateSphere(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material material)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;

            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(col);
                }
                else
                {
                    DestroyImmediate(col);
                }
            }

            return obj;
        }

        private void EnsureMaterials()
        {
            if (floorLightMaterial == null) floorLightMaterial = CreateFallbackMaterial("FloorLight", new Color(0.54f, 0.81f, 0.32f), 0.20f);
            if (floorDarkMaterial == null) floorDarkMaterial = CreateFallbackMaterial("FloorDark", new Color(0.48f, 0.74f, 0.26f), 0.20f);
            if (wallBaseMaterial == null) wallBaseMaterial = CreateFallbackMaterial("WallBase", new Color(0.55f, 0.59f, 0.64f), 0.28f);
            if (wallCapMaterial == null) wallCapMaterial = CreateFallbackMaterial("WallCap", new Color(0.69f, 0.73f, 0.78f), 0.32f);
            if (islandGrassMaterial == null) islandGrassMaterial = CreateFallbackMaterial("IslandGrass", new Color(0.44f, 0.73f, 0.24f), 0.18f);
            if (islandRockUpperMaterial == null) islandRockUpperMaterial = CreateFallbackMaterial("RockUpper", new Color(0.55f, 0.38f, 0.28f), 0.12f);
            if (islandRockLowerMaterial == null) islandRockLowerMaterial = CreateFallbackMaterial("RockLower", new Color(0.42f, 0.29f, 0.21f), 0.10f);
            if (startPadMaterial == null) startPadMaterial = CreateFallbackMaterial("StartPad", new Color(0.85f, 0.95f, 0.47f), 0.35f);
            if (exitFrameMaterial == null) exitFrameMaterial = CreateFallbackMaterial("ExitFrame", new Color(0.12f, 0.74f, 0.95f), 0.60f, new Color(0.10f, 0.85f, 1.0f) * 1.4f);
            if (exitCoreMaterial == null) exitCoreMaterial = CreateFallbackMaterial("ExitCore", new Color(0.70f, 0.98f, 1.0f), 0.80f, new Color(0.35f, 0.95f, 1.0f) * 2.4f);
            if (playerCubeMaterial == null) playerCubeMaterial = CreateFallbackMaterial("PlayerCube", new Color(1.0f, 0.58f, 0.11f), 0.45f, new Color(1.0f, 0.42f, 0.0f) * 0.18f);
            if (playerTopMaterial == null) playerTopMaterial = CreateFallbackMaterial("PlayerTop", new Color(1.0f, 0.74f, 0.32f), 0.50f);
            if (treeFoliageMaterial == null) treeFoliageMaterial = CreateFallbackMaterial("TreeFoliage", new Color(0.35f, 0.66f, 0.20f), 0.15f);
            if (treeTrunkMaterial == null) treeTrunkMaterial = CreateFallbackMaterial("TreeTrunk", new Color(0.44f, 0.29f, 0.20f), 0.12f);
            if (cloudMaterial == null) cloudMaterial = CreateFallbackMaterial("CloudWhite", new Color(0.96f, 0.98f, 1.0f), 0.05f, new Color(0.82f, 0.91f, 1.0f) * 0.22f);
        }

        private Material CreateFallbackMaterial(string name, Color baseColor, float smoothness, Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", emission.Value);
                }
            }

            _runtimeFallbackMaterials.Add(mat);
            return mat;
        }
    }
}
