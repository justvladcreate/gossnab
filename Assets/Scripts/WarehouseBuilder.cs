using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gossnab
{
    public class WarehouseWorld
    {
        public Transform Root;
        public List<WarehouseSlot> Slots = new List<WarehouseSlot>();
        public ConveyorBelt Conveyor;
        public Vector3 ShopPoint;
        public Vector3 TrashPoint;
        public Vector3 ShopSignPoint;
        public Vector3 PlayerStart;
        public Transform PlayerStartRotation;
        public ShopWaypoint ShopMarker;
        public Bounds WarehouseBounds;
    }

    public class WarehouseBuilder
    {
        private static Font _font;
        private static Material _baseMaterial;
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        public static Font UiFont
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("Fonts/PT_Sans-Web-Bold");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return _font;
            }
        }

        public static WarehouseWorld Build()
        {
            var world = new WarehouseWorld();
            var root = new GameObject("WAREHOUSE").transform;
            world.Root = root;
            world.WarehouseBounds = new Bounds(new Vector3(0f, 3f, 0f), new Vector3(34f, 8f, 56f));

            SetupLighting();
            BuildFloor(root);
            BuildWalls(root);
            BuildStructure(root);
            BuildConveyor(root, world);
            BuildRacks(root, world);
            BuildShop(root, world);
            BuildLoadingDock(root);
            BuildProps(root);
            BuildDetails(root);
            BuildLights(root);

            world.PlayerStart = new Vector3(0f, 0.25f, -23.5f);
            var startRot = new GameObject("PLAYER_START").transform;
            startRot.SetParent(root);
            startRot.position = world.PlayerStart;
            startRot.rotation = Quaternion.Euler(0f, 0f, 0f);
            world.PlayerStartRotation = startRot;

            return world;
        }

        private static void SetupLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.ambientIntensity = 1.2f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 34f;
            RenderSettings.fogEndDistance = 85f;
            RenderSettings.fogColor = new Color(0.4f, 0.45f, 0.52f);
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 55f;

            var sunGo = new GameObject("SUN");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.89f, 0.72f);
            sun.intensity = 1.75f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);

            var fillGo = new GameObject("WAREHOUSE_FILL");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.58f, 0.7f, 0.88f);
            fill.intensity = 0.42f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(70f, 145f, 0f);
        }

        private static void BuildFloor(Transform parent)
        {
            var concrete = GetMaterial("concrete", new Color(0.31f, 0.33f, 0.36f), 0.12f);
            var floorTex = MakeNoiseTexture(new Color(0.37f, 0.39f, 0.42f), new Color(0.27f, 0.29f, 0.32f), 0.42f);
            floorTex.wrapMode = TextureWrapMode.Repeat;
            floorTex.filterMode = FilterMode.Bilinear;
            concrete.mainTexture = floorTex;
            concrete.mainTextureScale = new Vector2(10f, 18f);

            var floor = MakeBox(parent, "FLOOR", new Vector3(0f, -0.1f, 0f), new Vector3(34f, 0.2f, 56f), concrete);
            floor.isStatic = true;

            var lineMat = GetMaterial("floor_yellow", new Color(0.95f, 0.69f, 0.08f), 0.2f);
            var lineDark = GetMaterial("floor_dark", new Color(0.16f, 0.19f, 0.22f), 0.1f);

            for (int side = -1; side <= 1; side += 2)
            {
                MakeBox(parent, "SAFE_LINE_" + side, new Vector3(side * 2.15f, 0.012f, 3.5f),
                    new Vector3(0.09f, 0.024f, 37f), lineMat, false);
            }

            MakeBox(parent, "WALK_STRIPE_W", new Vector3(-6.2f, 0.012f, 2f), new Vector3(0.07f, 0.024f, 44f), lineDark, false);
            MakeBox(parent, "WALK_STRIPE_E", new Vector3(6.2f, 0.012f, 2f), new Vector3(0.07f, 0.024f, 44f), lineDark, false);

            for (int i = 0; i < 7; i++)
            {
                MakeBox(parent, "CONV_HAZARD_" + i, new Vector3(0f, 0.013f, -14f + i * 5.8f),
                    new Vector3(2.9f, 0.026f, 0.16f), i % 2 == 0 ? lineMat : lineDark, false);
            }
        }

        private static void BuildWalls(Transform parent)
        {
            var wallMat = GetMaterial("wall", new Color(0.53f, 0.56f, 0.6f), 0.08f);
            var wallLower = GetMaterial("wall_lower", new Color(0.3f, 0.34f, 0.39f), 0.12f);
            var blue = GetMaterial("ozon_blue", new Color(0.0f, 0.36f, 1f), 0.35f);
            var pink = GetMaterial("ozon_pink", new Color(0.95f, 0.08f, 0.35f), 0.3f);
            var steel = GetMaterial("steel", new Color(0.42f, 0.46f, 0.5f), 0.5f, 0.45f);

            MakeBox(parent, "WALL_W", new Vector3(-17f, 3.8f, 0f), new Vector3(0.5f, 7.6f, 56f), wallMat);
            MakeBox(parent, "WALL_E", new Vector3(17f, 3.8f, 0f), new Vector3(0.5f, 7.6f, 56f), wallMat);
            MakeBox(parent, "WALL_S", new Vector3(0f, 3.8f, -28f), new Vector3(34f, 7.6f, 0.5f), wallMat);

            MakeBox(parent, "WALL_W_LOW", new Vector3(-16.72f, 0.75f, 0f), new Vector3(0.08f, 1.5f, 55.5f), wallLower, false);
            MakeBox(parent, "WALL_E_LOW", new Vector3(16.72f, 0.75f, 0f), new Vector3(0.08f, 1.5f, 55.5f), wallLower, false);
            MakeBox(parent, "BLUE_STRIPE_W", new Vector3(-16.7f, 1.62f, 0f), new Vector3(0.07f, 0.16f, 55.5f), blue, false);
            MakeBox(parent, "BLUE_STRIPE_E", new Vector3(16.7f, 1.62f, 0f), new Vector3(0.07f, 0.16f, 55.5f), blue, false);
            MakeBox(parent, "PINK_STRIPE_W", new Vector3(-16.7f, 1.82f, 0f), new Vector3(0.07f, 0.07f, 55.5f), pink, false);
            MakeBox(parent, "PINK_STRIPE_E", new Vector3(16.7f, 1.82f, 0f), new Vector3(0.07f, 0.07f, 55.5f), pink, false);

            // North wall around the conveyor opening.
            MakeBox(parent, "WALL_N_LEFT", new Vector3(-10f, 3.8f, 28f), new Vector3(14f, 7.6f, 0.5f), wallMat);
            MakeBox(parent, "WALL_N_RIGHT", new Vector3(10f, 3.8f, 28f), new Vector3(14f, 7.6f, 0.5f), wallMat);
            MakeBox(parent, "WALL_N_TOP", new Vector3(0f, 6.2f, 28f), new Vector3(6f, 2.8f, 0.5f), wallMat);
            MakeBox(parent, "PORTAL_FRAME_L", new Vector3(-3.15f, 2.6f, 27.75f), new Vector3(0.6f, 5.2f, 0.8f), steel);
            MakeBox(parent, "PORTAL_FRAME_R", new Vector3(3.15f, 2.6f, 27.75f), new Vector3(0.6f, 5.2f, 0.8f), steel);
            MakeBox(parent, "PORTAL_FRAME_T", new Vector3(0f, 5.0f, 27.75f), new Vector3(6.9f, 0.6f, 0.8f), steel);
            MakeBox(parent, "PORTAL_STRIPE", new Vector3(0f, 5.34f, 27.3f), new Vector3(6.1f, 0.12f, 0.08f), blue, false);

            // Bright exit the conveyor disappears into.
            var glow = GetMaterial("portal_glow", new Color(0.92f, 0.95f, 1f), 0f, 0f, true);
            glow.SetColor("_EmissionColor", new Color(0.75f, 0.9f, 1f) * 2.4f);
            var outside = MakeBox(parent, "OUTSIDE_LIGHT", new Vector3(0f, 2.6f, 31f), new Vector3(11f, 5.2f, 0.15f), glow, false);
            outside.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var street = GetMaterial("street", new Color(0.75f, 0.82f, 0.82f), 0.05f);
            MakeBox(parent, "STREET", new Vector3(0f, 0.02f, 33.5f), new Vector3(15f, 0.1f, 10f), street, false);

            // Prevent the player from walking out through the loading portal.
            var invisible = GetMaterial("invisible", new Color(0f, 0f, 0f, 0f), 0f);
            var barrier = MakeBox(parent, "PORTAL_BARRIER", new Vector3(0f, 2.6f, 27.2f), new Vector3(5.9f, 5.2f, 0.15f), invisible, true);
            barrier.GetComponent<MeshRenderer>().enabled = false;

            BuildTextPlate(parent, "ВЫХОД НА ПОГРУЗКУ", new Vector3(0f, 5.7f, 27.35f), Quaternion.identity,
                1.45f, new Color(0.78f, 0.9f, 1f));

            // South entrance.
            var door = GetMaterial("door", new Color(0.2f, 0.26f, 0.31f), 0.3f);
            MakeBox(parent, "DOOR_S", new Vector3(0f, 2f, -27.7f), new Vector3(4f, 4f, 0.2f), door);
            MakeBox(parent, "DOOR_FRAME_L", new Vector3(-2.15f, 2f, -27.65f), new Vector3(0.3f, 4.2f, 0.25f), steel);
            MakeBox(parent, "DOOR_FRAME_R", new Vector3(2.15f, 2f, -27.65f), new Vector3(0.3f, 4.2f, 0.25f), steel);
            MakeBox(parent, "DOOR_GREEN", new Vector3(0f, 2.5f, -27.55f), new Vector3(0.22f, 0.22f, 0.08f), GetMaterial("green_light", new Color(0.2f, 0.9f, 0.5f), 0.2f, 0f, true), false);
            BuildTextPlate(parent, "ВХОД / СМЕНА", new Vector3(0f, 4.35f, -27.55f), Quaternion.Euler(0f, 180f, 0f),
                0.95f, new Color(0.6f, 0.8f, 0.95f));

            // High windows on the east wall.
            var windowMat = GetMaterial("window_glow", new Color(0.72f, 0.84f, 0.95f), 0.1f, 0f, true);
            windowMat.SetColor("_EmissionColor", new Color(0.55f, 0.72f, 0.9f) * 1.1f);
            for (int i = 0; i < 5; i++)
            {
                MakeBox(parent, "WINDOW_E_" + i, new Vector3(16.71f, 5.6f, -18f + i * 9f), new Vector3(0.06f, 1.25f, 5f), windowMat, false);
            }
        }

        private static void BuildStructure(Transform parent)
        {
            var steel = GetMaterial("structure_steel", new Color(0.38f, 0.42f, 0.46f), 0.45f, 0.4f);
            var ceiling = GetMaterial("ceiling", new Color(0.18f, 0.21f, 0.25f), 0.1f);

            for (int i = 0; i < 6; i++)
            {
                float z = -24f + i * 10f;
                MakeBox(parent, "CEILING_BEAM_W_" + i, new Vector3(-8.7f, 7.3f, z), new Vector3(0.32f, 0.35f, 0.5f), steel, false);
                MakeBox(parent, "CEILING_BEAM_E_" + i, new Vector3(8.7f, 7.3f, z), new Vector3(0.32f, 0.35f, 0.5f), steel, false);
                MakeBox(parent, "CEILING_BEAM_" + i, new Vector3(0f, 7.3f, z), new Vector3(34f, 0.32f, 0.35f), steel, false);
            }

            MakeBox(parent, "CEILING", new Vector3(0f, 7.65f, 0f), new Vector3(34f, 0.25f, 56f), ceiling, false);

            for (int i = 0; i < 4; i++)
            {
                float z = -20f + i * 13f;
                MakeBox(parent, "COLUMN_W_" + i, new Vector3(-15.8f, 3.7f, z), new Vector3(0.45f, 7.4f, 0.45f), steel);
                MakeBox(parent, "COLUMN_E_" + i, new Vector3(15.8f, 3.7f, z), new Vector3(0.45f, 7.4f, 0.45f), steel);
            }

            // Big warehouse sign.
            var signPlate = GetMaterial("sign_plate", new Color(0.025f, 0.035f, 0.05f), 0.25f);
            MakeBox(parent, "SIGN_BACK", new Vector3(0f, 6.2f, -27.45f), new Vector3(9.5f, 1.55f, 0.18f), signPlate, false);
            BuildTextPlate(parent, "OZON  •  СОРТИРОВОЧНЫЙ ЦЕНТР", new Vector3(0f, 6.2f, -27.3f), Quaternion.Euler(0f, 180f, 0f),
                1.35f, new Color(0.25f, 0.65f, 1f));
        }

        private static void BuildConveyor(Transform parent, WarehouseWorld world)
        {
            var conveyorRoot = new GameObject("CONVEYOR").transform;
            conveyorRoot.SetParent(parent);

            const float startZ = -15f;
            const float endZ = 23f;
            const float topY = 0.92f;
            float length = endZ - startZ;
            float centerZ = (startZ + endZ) * 0.5f;

            var beltMat = GetMaterial("conveyor_belt", new Color(0.075f, 0.085f, 0.1f), 0.42f);
            var beltTex = MakeBeltTexture();
            beltTex.wrapMode = TextureWrapMode.Repeat;
            beltTex.filterMode = FilterMode.Bilinear;
            beltMat.mainTexture = beltTex;
            beltMat.mainTextureScale = new Vector2(1f, length / 2.1f);
            beltMat.mainTextureOffset = Vector2.zero;

            var frame = GetMaterial("conveyor_frame", new Color(0.035f, 0.22f, 0.52f), 0.32f, 0.35f);
            var blue = GetMaterial("conveyor_blue", new Color(0.0f, 0.36f, 1f), 0.32f);
            var pink = GetMaterial("conveyor_pink", new Color(0.95f, 0.08f, 0.35f), 0.3f);
            var yellow = GetMaterial("conveyor_yellow", new Color(0.96f, 0.67f, 0.08f), 0.3f);
            var metal = GetMaterial("conveyor_metal", new Color(0.46f, 0.5f, 0.55f), 0.58f, 0.65f);

            var belt = MakeBox(conveyorRoot, "BELT_SURFACE", new Vector3(0f, topY - 0.08f, centerZ),
                new Vector3(2.25f, 0.1f, length), beltMat);
            var beltRenderer = belt.GetComponent<MeshRenderer>();

            MakeBox(conveyorRoot, "FRAME_L", new Vector3(-1.28f, topY - 0.28f, centerZ), new Vector3(0.28f, 0.48f, length), frame);
            MakeBox(conveyorRoot, "FRAME_R", new Vector3(1.28f, topY - 0.28f, centerZ), new Vector3(0.28f, 0.48f, length), frame);
            MakeBox(conveyorRoot, "RAIL_L", new Vector3(-1.42f, topY + 0.04f, centerZ), new Vector3(0.1f, 0.2f, length), metal);
            MakeBox(conveyorRoot, "RAIL_R", new Vector3(1.42f, topY + 0.04f, centerZ), new Vector3(0.1f, 0.2f, length), metal);
            MakeBox(conveyorRoot, "BLUE_STRIPE_L", new Vector3(-1.45f, topY - 0.38f, centerZ), new Vector3(0.08f, 0.17f, length), blue, false);
            MakeBox(conveyorRoot, "BLUE_STRIPE_R", new Vector3(1.45f, topY - 0.38f, centerZ), new Vector3(0.08f, 0.17f, length), blue, false);
            MakeBox(conveyorRoot, "PINK_STRIPE_L", new Vector3(-1.45f, topY - 0.25f, centerZ), new Vector3(0.06f, 0.06f, length), pink, false);
            MakeBox(conveyorRoot, "PINK_STRIPE_R", new Vector3(1.45f, topY - 0.25f, centerZ), new Vector3(0.06f, 0.06f, length), pink, false);

            for (int i = 0; i < 10; i++)
            {
                float z = startZ + 1.5f + i * (length - 3f) / 9f;
                MakeBox(conveyorRoot, "LEG_L_" + i, new Vector3(-1.05f, 0.31f, z), new Vector3(0.18f, 0.62f, 0.18f), metal, false);
                MakeBox(conveyorRoot, "LEG_R_" + i, new Vector3(1.05f, 0.31f, z), new Vector3(0.18f, 0.62f, 0.18f), metal, false);
                MakeBox(conveyorRoot, "LEG_BAR_" + i, new Vector3(0f, 0.12f, z), new Vector3(2.3f, 0.12f, 0.12f), metal, false);

                if (i % 2 == 0)
                {
                    var roller = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    roller.name = "ROLLER_" + i;
                    roller.transform.SetParent(conveyorRoot);
                    roller.transform.position = new Vector3(-1.52f, topY - 0.17f, z);
                    roller.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    roller.transform.localScale = new Vector3(0.2f, 0.06f, 0.2f);
                    roller.GetComponent<MeshRenderer>().sharedMaterial = metal;
                    Object.Destroy(roller.GetComponent<Collider>());
                }
            }

            // Raised yellow guards at the start and near the portal.
            MakeBox(conveyorRoot, "START_GUARD", new Vector3(0f, topY + 0.25f, startZ), new Vector3(3.3f, 0.15f, 0.18f), yellow, false);
            MakeBox(conveyorRoot, "END_GUARD", new Vector3(0f, topY + 0.25f, endZ), new Vector3(3.3f, 0.15f, 0.18f), yellow, false);

            var physical = conveyorRoot.gameObject.AddComponent<BoxCollider>();
            physical.center = new Vector3(0f, 0.6f, centerZ);
            physical.size = new Vector3(2.4f, 1.2f, length);

            var triggerGo = new GameObject("CONVEYOR_TRIGGER");
            triggerGo.transform.SetParent(conveyorRoot);
            var trigger = triggerGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, topY + 0.35f, centerZ);
            trigger.size = new Vector3(2.35f, 0.7f, length);
            var beltComponent = conveyorRoot.gameObject.AddComponent<ConveyorBelt>();
            beltComponent.Configure(beltRenderer, beltMat, startZ, endZ, topY, trigger, physical);
            world.Conveyor = beltComponent;
        }

        private static void BuildRacks(Transform parent, WarehouseWorld world)
        {
            var sections = new[]
            {
                PackageSection.Oversized,
                PackageSection.Medium,
                PackageSection.Small,
                PackageSection.Premium
            };
            float[] centersZ = { -11f, -4f, 3f, 10f };

            for (int side = 0; side < 2; side++)
            {
                bool west = side == 0;
                float rackX = west ? -12.0f : 12.0f;
                Quaternion rackRotation = west ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(0f, -90f, 0f);
                Quaternion packageFacing = Quaternion.Euler(0f, 180f, 0f);
                int sideNumber = west ? 1 : 2;

                for (int s = 0; s < sections.Length; s++)
                {
                    var section = sections[s];
                    string letter = section == PackageSection.Oversized ? "A" :
                        section == PackageSection.Medium ? "B" :
                        section == PackageSection.Small ? "C" : "P";
                    string rackCode = letter + sideNumber;
                    BuildRack(parent, world, rackX, centersZ[s], rackCode, section, west, rackRotation, packageFacing);
                    BuildRackSign(parent, rackCode, section, rackX, centersZ[s], west);
                }
            }
        }

        private static void BuildRackSign(Transform parent, string rackCode, PackageSection section,
            float rackX, float rackZ, bool west)
        {
            var signRoot = new GameObject("RACK_END_SIGN_" + rackCode).transform;
            signRoot.SetParent(parent);
            signRoot.position = new Vector3(rackX + (west ? 3.28f : -3.28f), 3.2f, rackZ);

            var board = GetMaterial("rack_board", new Color(0.61f, 0.66f, 0.7f), 0.35f, 0.2f);
            var accent = GetMaterial("rack_board_accent", new Color(0.95f, 0.08f, 0.35f), 0.25f);
            MakeBox(signRoot, "SIGN_BOARD", Vector3.zero, new Vector3(0.08f, 0.9f, 2.0f), board);
            MakeBox(signRoot, "SIGN_STRIPE", new Vector3(0f, -0.38f, 0f), new Vector3(0.07f, 0.08f, 2.0f), accent, false);
            Quaternion textRotation = west ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.Euler(0f, 90f, 0f);
            BuildTextPlate(signRoot, rackCode + " / " + SectionNameForSign(section),
                new Vector3(west ? 0.05f : -0.05f, 0.08f, 0f), textRotation, 0.34f,
                new Color(0.04f, 0.07f, 0.1f), false);
        }

        private static void BuildRack(Transform parent, WarehouseWorld world, float x, float z, string rackCode,
            PackageSection section, bool west, Quaternion rackRotation, Quaternion packageFacing)
        {
            var rackRoot = new GameObject("RACK_" + rackCode).transform;
            rackRoot.SetParent(parent);
            rackRoot.position = new Vector3(x, 0f, z);
            rackRoot.rotation = rackRotation;

            var steel = GetMaterial(section == PackageSection.Premium ? "rack_gold" : "rack_steel",
                section == PackageSection.Premium ? new Color(0.48f, 0.38f, 0.12f) : new Color(0.21f, 0.25f, 0.29f),
                0.42f, 0.35f);
            var shelfMat = GetMaterial(section == PackageSection.Premium ? "shelf_gold" : "shelf_steel",
                section == PackageSection.Premium ? new Color(0.8f, 0.62f, 0.18f) : new Color(0.3f, 0.34f, 0.38f),
                0.38f, 0.3f);
            var blue = GetMaterial("rack_blue", new Color(0.04f, 0.35f, 0.72f), 0.25f);
            var yellow = GetMaterial("rack_yellow", new Color(0.96f, 0.65f, 0.08f), 0.3f);

            const float rackWidth = 6.3f;
            const float rackDepth = 2.3f;
            const float height = 5.55f;
            float frontX = west ? rackDepth * 0.5f : -rackDepth * 0.5f;
            float aisleX = west ? rackDepth : -rackDepth;

            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    MakeBox(rackRoot, "POST", new Vector3(i * (rackDepth * 0.5f - 0.07f), height * 0.5f, j * (rackWidth * 0.5f - 0.06f)),
                        new Vector3(0.14f, height, 0.12f), steel);
                }
            }

            float[] shelfY = { 0.08f, 1.35f, 2.62f, 3.89f, 5.08f };
            for (int level = 0; level < shelfY.Length; level++)
            {
                MakeBox(rackRoot, "SHELF_" + level, new Vector3(0f, shelfY[level], 0f),
                    new Vector3(rackDepth, 0.12f, rackWidth), shelfMat);
                MakeBox(rackRoot, "SHELF_EDGE_" + level, new Vector3(aisleX * 0.47f, shelfY[level] + 0.03f, 0f),
                    new Vector3(0.08f, 0.2f, rackWidth), level == 0 ? yellow : blue, false);

                for (int bay = 0; bay < 3; bay++)
                {
                    float bz = (bay - 1) * 2.0f;
                    if (level < 2)
                    {
                        var slot = new WarehouseSlot
                        {
                            Position = rackRoot.TransformPoint(new Vector3((west ? 0.68f : -0.68f), shelfY[level] + 0.5f, bz)),
                            Rotation = packageFacing,
                            RackCode = rackCode,
                            Section = section,
                            Level = level,
                            Accessible = true
                        };
                        world.Slots.Add(slot);

                        var bayPlate = GetMaterial("bay_plate", new Color(0.87f, 0.88f, 0.86f), 0.2f);
                        MakeBox(rackRoot, "BAY_PLATE", new Vector3(aisleX * 0.485f, shelfY[level] + 0.09f, bz),
                            new Vector3(0.02f, 0.15f, 0.45f), bayPlate, false);
                        BuildTextPlate(rackRoot, (bay + 1).ToString(), new Vector3(aisleX * 0.49f, shelfY[level] + 0.09f, bz),
                            west ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.Euler(0f, 90f, 0f), 0.25f,
                            new Color(0.08f, 0.1f, 0.12f), false);
                    }
                }
            }

            MakeBox(rackRoot, "TOP_BEAM", new Vector3(0f, height - 0.02f, 0f), new Vector3(rackDepth, 0.16f, rackWidth), steel);
            MakeBox(rackRoot, "RACK_BLUE", new Vector3(aisleX * 0.46f, height * 0.55f, 0f), new Vector3(0.06f, 0.22f, rackWidth), blue, false);

            // Fixed ladder leaning against the rack. The whole ladder is one tilted object,
            // so rails and rungs stay aligned.
            float ladderTilt = west ? 10f : -10f;
            var ladderRoot = new GameObject("LADDER").transform;
            ladderRoot.SetParent(rackRoot, false);
            ladderRoot.localPosition = new Vector3(aisleX * 0.92f, 0f, rackWidth * 0.27f);
            ladderRoot.localRotation = Quaternion.Euler(0f, 0f, ladderTilt);

            var ladderMetal = GetMaterial("ladder", new Color(0.72f, 0.58f, 0.16f), 0.45f, 0.6f);
            for (int rail = -1; rail <= 1; rail += 2)
            {
                MakeBox(ladderRoot, "LADDER_RAIL", new Vector3(0f, 2.55f, rail * 0.44f),
                    new Vector3(0.1f, 5.0f, 0.1f), ladderMetal, false);
            }
            for (int rung = 0; rung < 11; rung++)
            {
                MakeBox(ladderRoot, "LADDER_RUNG", new Vector3(0f, 0.35f + rung * 0.45f, 0f),
                    new Vector3(0.08f, 0.065f, 0.98f), ladderMetal, false);
            }
            MakeBox(ladderRoot, "LADDER_BRACE", new Vector3(0.06f, 4.8f, 0f),
                new Vector3(0.08f, 0.08f, 1.0f), ladderMetal, false);

            if (section == PackageSection.Premium)
            {
                var glow = GetMaterial("premium_light", new Color(1f, 0.75f, 0.2f), 0.2f, 0f, true);
                glow.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.08f) * 1.5f);
                var strip = MakeBox(rackRoot, "PREMIUM_GLOW", new Vector3(aisleX * 0.51f, 5.1f, 0f),
                    new Vector3(0.05f, 0.12f, rackWidth - 0.4f), glow, false);
                strip.GetComponent<MeshRenderer>().sharedMaterial = glow;

                var lightGo = new GameObject("PREMIUM_POINT");
                lightGo.transform.SetParent(rackRoot);
                lightGo.transform.position = new Vector3(x + aisleX * 0.2f, 3.2f, z);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.62f, 0.2f);
                light.intensity = 2.2f;
                light.range = 8f;
            }

            // Decorative stock on upper shelves.
            var decoMat = GetMaterial("deco_cardboard", new Color(0.48f, 0.3f, 0.16f), 0.1f);
            for (int level = 2; level < 4; level++)
            {
                for (int bay = 0; bay < 3; bay++)
                {
                    if ((level + bay + (west ? 1 : 0)) % 3 == 0) continue;
                    float bz = (bay - 1) * 2.0f;
                    var deco = MakeBox(rackRoot, "DECO_BOX", new Vector3(0f, shelfY[level] + 0.34f, bz),
                        new Vector3(Random.Range(0.9f, 1.4f), Random.Range(0.45f, 0.66f), Random.Range(0.8f, 1.2f)), decoMat);
                    deco.transform.rotation = Quaternion.Euler(0f, Random.Range(-9f, 9f), 0f);
                }
            }
        }

        private static string SectionNameForSign(PackageSection section)
        {
            switch (section)
            {
                case PackageSection.Oversized: return "КРУПНОГАБАРИТ";
                case PackageSection.Small: return "МАЛЫЕ";
                case PackageSection.Premium: return "ПРЕМИУМ";
                default: return "СРЕДНИЕ";
            }
        }

        private static void BuildShop(Transform parent, WarehouseWorld world)
        {
            var shop = new GameObject("SHOP").transform;
            shop.SetParent(parent);

            var dark = GetMaterial("shop_dark", new Color(0.035f, 0.055f, 0.08f), 0.25f);
            var blue = GetMaterial("shop_blue", new Color(0.02f, 0.38f, 0.86f), 0.3f);
            var counter = GetMaterial("shop_counter", new Color(0.16f, 0.2f, 0.24f), 0.32f);
            var glass = GetMaterial("shop_glass", new Color(0.25f, 0.55f, 0.75f, 0.55f), 0.65f);
            var warm = GetMaterial("shop_warm", new Color(1f, 0.66f, 0.25f), 0.2f, 0f, true);
            warm.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.12f) * 1.35f);

            var platform = MakeBox(shop, "SHOP_PLATFORM", new Vector3(-12.2f, 0.08f, -20.5f), new Vector3(8.5f, 0.16f, 10.5f), dark);
            MakeBox(shop, "SHOP_BACK", new Vector3(-15.6f, 2.2f, -20.5f), new Vector3(0.25f, 4.3f, 9.5f), dark);
            MakeBox(shop, "SHOP_SIDE_N", new Vector3(-12.2f, 2.2f, -25.2f), new Vector3(6.7f, 4.3f, 0.25f), dark);
            MakeBox(shop, "SHOP_SIDE_S", new Vector3(-12.2f, 2.2f, -15.8f), new Vector3(6.7f, 4.3f, 0.25f), dark);
            MakeBox(shop, "SHOP_COUNTER", new Vector3(-12.1f, 0.95f, -20.5f), new Vector3(1.3f, 1.05f, 7.4f), counter);
            MakeBox(shop, "SHOP_TOP", new Vector3(-12.1f, 1.52f, -20.5f), new Vector3(1.55f, 0.12f, 7.7f), blue);
            MakeBox(shop, "SHOP_DISPLAY", new Vector3(-13.7f, 3.0f, -20.5f), new Vector3(0.5f, 1.5f, 7.8f), glass, false);
            MakeBox(shop, "SHOP_SHELF", new Vector3(-13.5f, 2.4f, -20.5f), new Vector3(0.8f, 0.1f, 7.6f), dark);
            MakeBox(shop, "SHOP_GLOW", new Vector3(-15.4f, 4.0f, -20.5f), new Vector3(0.05f, 0.1f, 7.5f), warm, false);

            var lightGo = new GameObject("SHOP_LIGHT");
            lightGo.transform.SetParent(shop);
            lightGo.transform.position = new Vector3(-12.5f, 3.6f, -20.5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.68f, 0.35f);
            light.intensity = 2.1f;
            light.range = 9f;

            BuildTextPlate(shop, "МАГАЗИН", new Vector3(-15.35f, 4.25f, -20.5f), Quaternion.Euler(0f, -90f, 0f), 1.05f,
                new Color(0.32f, 0.8f, 1f), false);
            BuildTextPlate(shop, "ВСЁ ДЛЯ СМЕНЫ", new Vector3(-15.35f, 3.8f, -20.5f), Quaternion.Euler(0f, -90f, 0f), 0.45f,
                new Color(1f, 0.78f, 0.4f), false);

            // Small shelf clutter.
            var productA = GetMaterial("shop_product_a", new Color(0.94f, 0.5f, 0.22f), 0.18f);
            var productB = GetMaterial("shop_product_b", new Color(0.2f, 0.7f, 0.65f), 0.18f);
            for (int i = 0; i < 6; i++)
            {
                MakeBox(shop, "SHOP_PRODUCT", new Vector3(-13.4f, 2.58f, -23.5f + i * 1.2f),
                    new Vector3(0.45f, 0.28f, 0.4f), i % 2 == 0 ? productA : productB, false);
            }

            // Desk bell and till.
            MakeBox(shop, "TILL", new Vector3(-12.15f, 1.7f, -18.1f), new Vector3(0.55f, 0.3f, 0.45f), dark, false);

            // Sleeping colleague and chair.
            BuildColleague(shop);
            world.ShopPoint = new Vector3(-10.3f, 0.2f, -20.5f);
            world.ShopSignPoint = new Vector3(-12.0f, 4.25f, -20.5f);

            // Trash container. It is separate, near the conveyor start.
            var trash = new GameObject("TRASH").transform;
            trash.SetParent(parent);
            var trashMat = GetMaterial("trash", new Color(0.12f, 0.28f, 0.18f), 0.18f);
            var trashDark = GetMaterial("trash_dark", new Color(0.05f, 0.08f, 0.07f), 0.1f);
            MakeBox(trash, "TRASH_BIN", new Vector3(5.2f, 0.75f, -13.2f), new Vector3(1.4f, 1.5f, 1.4f), trashMat);
            MakeBox(trash, "TRASH_LID", new Vector3(5.2f, 1.56f, -13.2f), new Vector3(1.55f, 0.14f, 1.55f), trashDark);
            MakeBox(trash, "TRASH_HOLE", new Vector3(5.2f, 1.53f, -13.2f), new Vector3(0.9f, 0.04f, 0.55f), trashDark, false);
            BuildTextPlate(trash, "МУСОР", new Vector3(5.2f, 2.05f, -13.2f), Quaternion.Euler(0f, 90f, 0f), 0.55f,
                new Color(0.5f, 0.9f, 0.6f), false);
            world.TrashPoint = new Vector3(5.2f, 0.2f, -13.2f);

            BuildShopMarker(parent, world);
        }

        private static void BuildShopMarker(Transform parent, WarehouseWorld world)
        {
            var markerRoot = new GameObject("SHOP_WAYPOINT");
            markerRoot.transform.SetParent(parent, false);
            markerRoot.transform.position = new Vector3(-11.5f, 5.5f, -20.5f);
            var waypoint = markerRoot.AddComponent<ShopWaypoint>();

            var visual = new GameObject("SHOP_WAYPOINT_VISUAL").transform;
            visual.SetParent(markerRoot.transform, false);
            visual.localPosition = Vector3.zero;
            waypoint.visual = visual;

            var glow = GetMaterial("waypoint_glow", new Color(0.16f, 0.72f, 1f), 0.1f, 0f, true);
            glow.SetColor("_EmissionColor", new Color(0.12f, 0.6f, 1f) * 2.2f);
            if (glow.HasProperty("_Cull")) glow.SetFloat("_Cull", 0f);

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "WAYPOINT_SHAFT";
            shaft.transform.SetParent(visual, false);
            shaft.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            shaft.transform.localScale = new Vector3(0.11f, 0.9f, 0.11f);
            Object.Destroy(shaft.GetComponent<Collider>());
            shaft.GetComponent<MeshRenderer>().sharedMaterial = glow;

            var cone = CreateCone(visual, "WAYPOINT_ARROW", new Vector3(0f, 0.15f, 0f), 0.38f, 0.72f, glow);

            var lightGo = new GameObject("WAYPOINT_LIGHT");
            lightGo.transform.SetParent(markerRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.2f, 0.68f, 1f);
            light.intensity = 2.4f;
            light.range = 9f;
            light.shadows = LightShadows.None;

            world.ShopMarker = waypoint;
            markerRoot.SetActive(false);
        }

        private static GameObject CreateCone(Transform parent, string name, Vector3 localPosition,
            float radius, float height, Material material)
        {
            const int segments = 20;
            var mesh = new Mesh();
            mesh.name = "MESH_" + name;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            vertices.Add(new Vector3(0f, -height * 0.5f, 0f));
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                vertices.Add(new Vector3(Mathf.Cos(a) * radius, height * 0.5f, Mathf.Sin(a) * radius));
            }
            for (int i = 1; i <= segments; i++)
            {
                triangles.Add(0);
                triangles.Add(i);
                triangles.Add(i + 1);
            }
            int center = vertices.Count;
            vertices.Add(new Vector3(0f, height * 0.5f, 0f));
            for (int i = 1; i <= segments; i++)
            {
                triangles.Add(center);
                triangles.Add(i + 1);
                triangles.Add(i);
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static void BuildColleague(Transform parent)
        {
            var chair = new GameObject("COLLEAGUE").transform;
            chair.SetParent(parent);
            chair.position = new Vector3(-14.0f, 0f, -16.4f);
            chair.rotation = Quaternion.Euler(0f, 65f, 0f);

            var dark = GetMaterial("colleague_pants", new Color(0.12f, 0.16f, 0.22f), 0.15f);
            var shirt = GetMaterial("colleague_shirt", new Color(0.22f, 0.38f, 0.65f), 0.12f);
            var skin = GetMaterial("colleague_skin", new Color(0.72f, 0.52f, 0.38f), 0.1f);
            var chairMat = GetMaterial("chair", new Color(0.08f, 0.08f, 0.09f), 0.2f);

            MakeBox(chair, "CHAIR_SEAT", new Vector3(0f, 0.72f, 0f), new Vector3(0.9f, 0.14f, 0.9f), chairMat);
            MakeBox(chair, "CHAIR_BACK", new Vector3(0f, 1.25f, -0.42f), new Vector3(0.9f, 1.0f, 0.12f), chairMat);
            MakeBox(chair, "CHAIR_LEG", new Vector3(0f, 0.34f, 0f), new Vector3(0.12f, 0.7f, 0.12f), chairMat, false);

            MakeBox(chair, "LEGS", new Vector3(0f, 1.02f, 0.02f), new Vector3(0.68f, 0.55f, 0.55f), dark);
            MakeBox(chair, "TORSO", new Vector3(0f, 1.58f, -0.05f), new Vector3(0.72f, 0.8f, 0.48f), shirt);
            MakeBox(chair, "HEAD", new Vector3(0f, 2.12f, 0.02f), new Vector3(0.46f, 0.46f, 0.44f), skin);
            MakeBox(chair, "CAP", new Vector3(0f, 2.37f, 0.02f), new Vector3(0.52f, 0.1f, 0.5f), dark);
            MakeBox(chair, "ARM_L", new Vector3(-0.45f, 1.58f, 0.05f), new Vector3(0.16f, 0.62f, 0.18f), shirt, false);
            MakeBox(chair, "ARM_R", new Vector3(0.45f, 1.58f, 0.05f), new Vector3(0.16f, 0.62f, 0.18f), shirt, false);
            BuildTextPlate(chair, "Z z z", new Vector3(0.55f, 2.25f, 0f), Quaternion.Euler(0f, -90f, 0f), 0.42f,
                new Color(0.55f, 0.75f, 0.95f), false);
        }

        private static void BuildLoadingDock(Transform parent)
        {
            var dock = new GameObject("LOADING_DOCK").transform;
            dock.SetParent(parent);
            var dark = GetMaterial("dock_dark", new Color(0.12f, 0.15f, 0.18f), 0.2f);
            var yellow = GetMaterial("dock_yellow", new Color(0.96f, 0.68f, 0.1f), 0.2f);
            var truckMat = GetMaterial("truck", new Color(0.7f, 0.73f, 0.75f), 0.32f);
            var glass = GetMaterial("truck_glass", new Color(0.12f, 0.22f, 0.3f), 0.7f);

            MakeBox(dock, "DOCK_GATE", new Vector3(-16.62f, 3.1f, 18f), new Vector3(0.18f, 6.2f, 10f), dark);
            for (int i = 0; i < 8; i++)
            {
                MakeBox(dock, "DOCK_LINE_" + i, new Vector3(-16.5f, 0.5f + i * 0.74f, 18f),
                    new Vector3(0.08f, 0.22f, 9.5f), i % 2 == 0 ? yellow : dark, false);
            }
            MakeBox(dock, "DOCK_PLATFORM", new Vector3(-14f, 0.65f, 18f), new Vector3(4f, 1.3f, 10f), dark);
            BuildTextPlate(dock, "ВЫГРУЗКА", new Vector3(-16.4f, 6.65f, 18f), Quaternion.Euler(0f, -90f, 0f), 0.82f,
                new Color(1f, 0.8f, 0.35f), false);

            // A simplified truck backed into the dock.
            var truckRoot = new GameObject("TRUCK").transform;
            truckRoot.SetParent(dock);
            truckRoot.position = new Vector3(-14.2f, 0f, 18f);
            truckRoot.rotation = Quaternion.Euler(0f, 90f, 0f);
            MakeBox(truckRoot, "CARGO", new Vector3(0f, 2.6f, -2.4f), new Vector3(2.5f, 2.8f, 4.8f), truckMat);
            MakeBox(truckRoot, "CAB", new Vector3(0f, 1.8f, 1.1f), new Vector3(2.3f, 2.1f, 1.8f), truckMat);
            MakeBox(truckRoot, "WINDOW", new Vector3(0f, 2.2f, 2.02f), new Vector3(1.7f, 0.72f, 0.06f), glass, false);
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "WHEEL";
                    wheel.transform.SetParent(truckRoot);
                    wheel.transform.localPosition = new Vector3(i * 1.15f, 0.8f, j * 1.7f);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheel.transform.localScale = new Vector3(1.5f, 0.23f, 1.5f);
                    wheel.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("tire", new Color(0.04f, 0.04f, 0.045f), 0.1f);
                }
            }
        }

        private static void BuildProps(Transform parent)
        {
            var wood = GetMaterial("pallet_wood", new Color(0.42f, 0.28f, 0.14f), 0.1f);
            var cardboard = GetMaterial("loose_cardboard", new Color(0.55f, 0.37f, 0.2f), 0.1f);
            var plastic = GetMaterial("plastic", new Color(0.12f, 0.25f, 0.35f), 0.25f);

            var props = new GameObject("PROPS").transform;
            props.SetParent(parent);

            for (int i = 0; i < 9; i++)
            {
                float x = (i % 2 == 0) ? -6.2f : 6.2f;
                float z = -18f + (i / 2) * 8f + Random.Range(-0.5f, 0.5f);
                if (z > 24f) continue;
                MakeBox(props, "PALLET", new Vector3(x, 0.09f, z), new Vector3(1.3f, 0.18f, 1.1f), wood, false);
                var box = MakeBox(props, "LOOSE_BOX", new Vector3(x, 0.55f, z),
                    new Vector3(Random.Range(0.7f, 1.05f), Random.Range(0.55f, 0.8f), Random.Range(0.65f, 0.9f)), cardboard);
                box.transform.rotation = Quaternion.Euler(0f, Random.Range(-8f, 8f), 0f);
            }

            // Forklift silhouette, tucked away to the east.
            var forklift = new GameObject("FORKLIFT").transform;
            forklift.SetParent(props);
            forklift.position = new Vector3(12.5f, 0f, 20.5f);
            forklift.rotation = Quaternion.Euler(0f, -30f, 0f);
            MakeBox(forklift, "BODY", new Vector3(0f, 0.8f, 0f), new Vector3(1.4f, 1.3f, 2.2f), plastic);
            MakeBox(forklift, "CAGE", new Vector3(0f, 1.9f, -0.2f), new Vector3(1.2f, 1.6f, 1.2f), plastic, false);
            MakeBox(forklift, "MAST", new Vector3(0f, 1.7f, 1.3f), new Vector3(0.15f, 3.3f, 0.15f), GetMaterial("fork_metal", new Color(0.5f, 0.53f, 0.56f), 0.5f, 0.6f));
            for (int i = -1; i <= 1; i += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "FORK_WHEEL";
                wheel.transform.SetParent(forklift);
                wheel.transform.localPosition = new Vector3(i * 0.78f, 0.45f, -0.65f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.8f, 0.2f, 0.8f);
                wheel.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("tire", new Color(0.04f, 0.04f, 0.045f), 0.1f);
            }

            // A couple of safety cones around the conveyor end.
            var orange = GetMaterial("cone", new Color(0.95f, 0.35f, 0.08f), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cone.name = "CONE";
                cone.transform.SetParent(props);
                cone.transform.position = new Vector3(-3.3f + i * 0.6f, 0.35f, -13.8f - i * 0.7f);
                cone.transform.localScale = new Vector3(0.3f, 0.35f, 0.3f);
                cone.GetComponent<MeshRenderer>().sharedMaterial = orange;
            }
        }

        private static void BuildDetails(Transform parent)
        {
            var details = new GameObject("WAREHOUSE_DETAILS").transform;
            details.SetParent(parent);

            var pipe = GetMaterial("pipe", new Color(0.28f, 0.33f, 0.4f), 0.45f, 0.5f);
            var pipeBlue = GetMaterial("pipe_blue", new Color(0.05f, 0.34f, 0.64f), 0.35f, 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    cylinder.name = "OVERHEAD_PIPE";
                    cylinder.transform.SetParent(details);
                    cylinder.transform.position = new Vector3(side * (14.1f + i * 0.45f), 6.45f, 0f);
                    cylinder.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    cylinder.transform.localScale = new Vector3(i == 0 ? 0.12f : 0.07f, 28f, i == 0 ? 0.12f : 0.07f);
                    cylinder.GetComponent<MeshRenderer>().sharedMaterial = i == 0 ? pipeBlue : pipe;
                    Object.Destroy(cylinder.GetComponent<Collider>());
                }
            }

            var posterLight = GetMaterial("poster", new Color(0.76f, 0.8f, 0.82f), 0.2f);
            var posterBlue = GetMaterial("poster_blue", new Color(0.06f, 0.34f, 0.65f), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                float z = -14f + i * 12f;
                MakeBox(details, "POSTER_W", new Vector3(-16.62f, 3.5f, z), new Vector3(0.04f, 1.4f, 1.9f), posterLight, false);
                MakeBox(details, "POSTER_E", new Vector3(16.62f, 3.5f, z + 5f), new Vector3(0.04f, 1.4f, 1.9f), posterBlue, false);
            }

            var red = GetMaterial("extinguisher", new Color(0.78f, 0.09f, 0.08f), 0.35f);
            var dark = GetMaterial("detail_dark", new Color(0.09f, 0.11f, 0.14f), 0.25f);
            for (int i = 0; i < 4; i++)
            {
                var ext = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ext.name = "EXTINGUISHER";
                ext.transform.SetParent(details);
                ext.transform.position = new Vector3(-15.6f, 1.2f, -20f + i * 13f);
                ext.transform.localScale = new Vector3(0.16f, 0.45f, 0.16f);
                ext.GetComponent<MeshRenderer>().sharedMaterial = red;
                Object.Destroy(ext.GetComponent<Collider>());
                MakeBox(details, "EXT_HOSE", new Vector3(-15.4f, 1.45f, -20f + i * 13f),
                    new Vector3(0.06f, 0.38f, 0.06f), dark, false);
            }

            var floorPaint = GetMaterial("floor_paint", new Color(0.82f, 0.84f, 0.82f), 0.12f);
            for (int i = 0; i < 5; i++)
            {
                float z = -16f + i * 8f;
                for (int side = -1; side <= 1; side += 2)
                {
                    MakeBox(details, "FLOOR_ARROW", new Vector3(side * 4.5f, 0.018f, z),
                        new Vector3(0.16f, 0.02f, 0.8f), floorPaint, false);
                    var head = MakeBox(details, "FLOOR_ARROW_HEAD", new Vector3(side * 4.5f, 0.018f, z + 0.35f),
                        new Vector3(0.48f, 0.02f, 0.35f), floorPaint, false);
                    head.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                }
            }

            var wood = GetMaterial("pallet_wood", new Color(0.42f, 0.28f, 0.14f), 0.1f);
            var cardboard = GetMaterial("loose_cardboard", new Color(0.55f, 0.37f, 0.2f), 0.1f);
            for (int i = 0; i < 3; i++)
            {
                float x = 12.8f;
                float z = -12f + i * 2.3f;
                MakeBox(details, "STACK_PALLET", new Vector3(x, 0.1f + i * 0.22f, z),
                    new Vector3(1.6f, 0.18f, 1.3f), wood, false);
                MakeBox(details, "STACK_BOX", new Vector3(x, 0.65f + i * 0.22f, z),
                    new Vector3(1.05f, 0.8f, 0.9f), cardboard);
                MakeBox(details, "STACK_BOX_SMALL", new Vector3(x + 0.1f, 1.15f + i * 0.22f, z),
                    new Vector3(0.55f, 0.42f, 0.55f), cardboard, false);
            }

            // A few wet-floor / caution boards around the loading zone.
            var yellow = GetMaterial("caution_yellow", new Color(0.95f, 0.7f, 0.1f), 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                var post = MakeBox(details, "CAUTION_POST", new Vector3(side * 2.8f, 0.65f, 20f),
                    new Vector3(0.12f, 1.3f, 0.12f), yellow, false);
                post.transform.rotation = Quaternion.Euler(0f, 0f, side * 5f);
                MakeBox(details, "CAUTION_SIGN", new Vector3(side * 2.9f, 1.3f, 20f),
                    new Vector3(0.55f, 0.42f, 0.04f), yellow, false);
            }
        }

        private static void BuildLights(Transform parent)
        {            var lampMat = GetMaterial("lamp_panel", new Color(0.85f, 0.93f, 1f), 0.2f, 0f, true);
            lampMat.SetColor("_EmissionColor", new Color(0.65f, 0.8f, 1f) * 2.2f);

            for (int i = 0; i < 7; i++)
            {
                float z = -23f + i * 8f;
                for (int side = -1; side <= 1; side++)
                {
                    if (side == 0) continue;
                    var panel = MakeBox(parent, "LAMP", new Vector3(side * 5.8f, 7.35f, z),
                        new Vector3(2.8f, 0.08f, 0.45f), lampMat, false);
                    panel.GetComponent<MeshRenderer>().sharedMaterial = lampMat;

                    var lightGo = new GameObject("CEILING_LIGHT");
                    lightGo.transform.SetParent(parent);
                    lightGo.transform.position = new Vector3(side * 5.8f, 6.8f, z);
                    var light = lightGo.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(0.72f, 0.84f, 1f);
                    light.intensity = 4.2f;
                    light.range = 18f;
                    light.shadows = LightShadows.None;
                }
            }

            // Warm light at the loading portal.
            var portalLightGo = new GameObject("PORTAL_LIGHT");
            portalLightGo.transform.SetParent(parent);
            portalLightGo.transform.position = new Vector3(0f, 4f, 24.5f);
            var portalLight = portalLightGo.AddComponent<Light>();
            portalLight.type = LightType.Point;
            portalLight.color = new Color(0.65f, 0.82f, 1f);
            portalLight.intensity = 6.2f;
            portalLight.range = 22f;

            // Centered fill along the conveyor aisle.
            for (int i = 0; i < 4; i++)
            {
                var fillGo = new GameObject("AISLE_FILL_LIGHT");
                fillGo.transform.SetParent(parent);
                fillGo.transform.position = new Vector3(0f, 4.8f, -19f + i * 12f);
                var fill = fillGo.AddComponent<Light>();
                fill.type = LightType.Point;
                fill.color = new Color(0.74f, 0.84f, 0.98f);
                fill.intensity = 2.6f;
                fill.range = 18f;
                fill.shadows = LightShadows.None;
            }
        }

        public static GameObject MakeBox(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            if (!collider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            return go;
        }

        public static void BuildTextPlate(Transform parent, string text, Vector3 position, Quaternion rotation,
            float size, Color color, bool withBacking = false)
        {
            var go = new GameObject("TEXT_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;

            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = UiFont;
            mesh.fontSize = 72;
            mesh.characterSize = 0.07f * size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            mesh.richText = true;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = UiFont.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (withBacking)
            {
                var backingMat = GetMaterial("text_backing", new Color(0.02f, 0.03f, 0.045f, 1f), 0.1f);
                var backing = MakeBox(parent, "TEXT_BACKING", position + rotation * new Vector3(0f, 0f, 0.012f),
                    new Vector3(size * text.Length * 0.32f, size * 0.55f, 0.02f), backingMat, false);
                backing.transform.rotation = rotation;
                backing.transform.SetSiblingIndex(go.transform.GetSiblingIndex());
            }
        }

        public static TextMesh CreateWorldText(Transform parent, string text, Vector3 position, float characterSize,
            Color color, int fontSize = 64)
        {
            var go = new GameObject("WORLD_TEXT");
            go.transform.SetParent(parent);
            go.transform.localPosition = position;
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = UiFont;
            mesh.fontSize = fontSize;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            mesh.richText = true;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = UiFont.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return mesh;
        }

        public static Material GetMaterial(string key, Color color, float smoothness = 0.2f, float metallic = 0f, bool emission = false)
        {
            Material cached;
            if (MaterialCache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            if (_baseMaterial == null)
            {
                _baseMaterial = Resources.Load<Material>("GossnabBase");
            }

            Material mat;
            if (_baseMaterial != null)
            {
                mat = new Material(_baseMaterial);
            }
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null)
                {
                    Debug.LogError("Gossnab: no usable shader found. Add a URP Lit material to Assets/Resources/GossnabBase.mat.");
                    return null;
                }
                mat = new Material(shader);
            }
            mat.name = "MAT_" + key;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 1.3f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
            mat.enableInstancing = true;
            MaterialCache[key] = mat;
            return mat;
        }

        private static Texture2D MakeNoiseTexture(Color a, Color b, float scale)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * scale, y * scale);
                    float grain = Random.value * 0.06f;
                    pixels[y * size + x] = Color.Lerp(a, b, n) + new Color(grain, grain, grain, 0f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBeltTexture()
        {
            const int w = 64;
            const int h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool rib = (y % 16) < 3;
                    float v = rib ? 0.24f : 0.11f;
                    if (x < 2 || x >= w - 2) v += 0.04f;
                    pixels[y * w + x] = new Color(v, v + 0.008f, v + 0.018f, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}

