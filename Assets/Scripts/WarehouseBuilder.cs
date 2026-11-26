using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
        public GameObject SecurityCameras;
        public Vector3 PvzPoint;
        public GameObject PvzRoot;
        public GameObject PvzCustomer;
        public Bounds WarehouseBounds;
    }

    public class WarehouseBuilder
    {
        private static Font _font;
        private static Material _baseMaterial;
        private static Material _textMaterial;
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
            world.WarehouseBounds = new Bounds(new Vector3(0f, 3f, 0f), new Vector3(40f, 8f, 64f));

            SetupLighting();
            BuildFloor(root);
            BuildWalls(root);
            BuildStructure(root);
            BuildConveyor(root, world);
            BuildRacks(root, world);
            BuildShop(root, world);
            BuildPvz(root, world);
            BuildLoadingDock(root);
            BuildProps(root);
            BuildDetails(root);
            BuildLights(root);
            BuildSecurityCameras(root, world);

            world.PlayerStart = new Vector3(0f, 0.25f, -27.5f);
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
            RenderSettings.ambientLight = new Color(0.19f, 0.22f, 0.27f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 115f;
            RenderSettings.fogColor = new Color(0.08f, 0.1f, 0.13f);
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowDistance = 55f;

            // Interior lighting comes from ceiling lamps; no directional sun, so corners stay dark.
            var fillGo = new GameObject("WAREHOUSE_FILL");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.55f, 0.68f, 0.88f);
            fill.intensity = 0.12f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(70f, 145f, 0f);

            var volumeGo = new GameObject("POST_VOLUME");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.18f);
            bloom.threshold.Override(1.02f);
            bloom.scatter.Override(0.45f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.78f));
            bloom.highQualityFiltering.Override(true);
            volume.profile = profile;
        }

        private static void BuildFloor(Transform parent)
        {
            var concrete = GetMaterial("concrete", new Color(0.31f, 0.33f, 0.36f), 0.12f);
            var floorTex = MakeNoiseTexture(new Color(0.37f, 0.39f, 0.42f), new Color(0.27f, 0.29f, 0.32f), 0.42f);
            floorTex.wrapMode = TextureWrapMode.Repeat;
            floorTex.filterMode = FilterMode.Bilinear;
            concrete.mainTexture = floorTex;
            concrete.mainTextureScale = new Vector2(10f, 18f);

            var floor = MakeBox(parent, "FLOOR", new Vector3(0f, -0.1f, 0f), new Vector3(40f, 0.2f, 64f), concrete);
            floor.isStatic = true;

            var lineMat = GetMaterial("floor_yellow", new Color(0.95f, 0.69f, 0.08f), 0.2f);
            var lineDark = GetMaterial("floor_dark", new Color(0.16f, 0.19f, 0.22f), 0.1f);

            for (int side = -1; side <= 1; side += 2)
            {
                MakeBox(parent, "SAFE_LINE_" + side, new Vector3(side * 2.15f, 0.012f, 3.5f),
                    new Vector3(0.09f, 0.024f, 44f), lineMat, false);
            }

            MakeBox(parent, "WALK_STRIPE_W", new Vector3(-6.2f, 0.012f, 2f), new Vector3(0.07f, 0.024f, 50f), lineDark, false);
            MakeBox(parent, "WALK_STRIPE_E", new Vector3(6.2f, 0.012f, 2f), new Vector3(0.07f, 0.024f, 50f), lineDark, false);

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
            var blue = GetMaterial("ozan_blue", new Color(0.0f, 0.36f, 1f), 0.35f);
            var pink = GetMaterial("ozan_pink", new Color(0.95f, 0.08f, 0.35f), 0.3f);
            var steel = GetMaterial("steel", new Color(0.42f, 0.46f, 0.5f), 0.5f, 0.45f);

            MakeBox(parent, "WALL_W", new Vector3(-20f, 3.8f, 0f), new Vector3(0.5f, 7.6f, 64f), wallMat);
            MakeBox(parent, "WALL_E", new Vector3(20f, 3.8f, 0f), new Vector3(0.5f, 7.6f, 64f), wallMat);
            MakeBox(parent, "WALL_S", new Vector3(0f, 3.8f, -32f), new Vector3(40f, 7.6f, 0.5f), wallMat);

            MakeBox(parent, "WALL_W_LOW", new Vector3(-19.72f, 0.75f, 0f), new Vector3(0.08f, 1.5f, 63.5f), wallLower, false);
            MakeBox(parent, "WALL_E_LOW", new Vector3(19.72f, 0.75f, 0f), new Vector3(0.08f, 1.5f, 63.5f), wallLower, false);
            MakeBox(parent, "BLUE_STRIPE_W", new Vector3(-19.7f, 1.62f, 0f), new Vector3(0.07f, 0.16f, 63.5f), blue, false);
            MakeBox(parent, "BLUE_STRIPE_E", new Vector3(19.7f, 1.62f, 0f), new Vector3(0.07f, 0.16f, 63.5f), blue, false);
            MakeBox(parent, "PINK_STRIPE_W", new Vector3(-19.7f, 1.82f, 0f), new Vector3(0.07f, 0.07f, 63.5f), pink, false);
            MakeBox(parent, "PINK_STRIPE_E", new Vector3(19.7f, 1.82f, 0f), new Vector3(0.07f, 0.07f, 63.5f), pink, false);

            // North wall around the conveyor opening.
            MakeBox(parent, "WALL_N_LEFT", new Vector3(-11.5f, 3.8f, 32f), new Vector3(17f, 7.6f, 0.5f), wallMat);
            MakeBox(parent, "WALL_N_RIGHT", new Vector3(11.5f, 3.8f, 32f), new Vector3(17f, 7.6f, 0.5f), wallMat);
            MakeBox(parent, "WALL_N_TOP", new Vector3(0f, 6.2f, 32f), new Vector3(6f, 2.8f, 0.5f), wallMat);
            MakeBox(parent, "PORTAL_FRAME_L", new Vector3(-3.15f, 2.6f, 31.75f), new Vector3(0.6f, 5.2f, 0.8f), steel);
            MakeBox(parent, "PORTAL_FRAME_R", new Vector3(3.15f, 2.6f, 31.75f), new Vector3(0.6f, 5.2f, 0.8f), steel);
            MakeBox(parent, "PORTAL_FRAME_T", new Vector3(0f, 5.0f, 31.75f), new Vector3(6.9f, 0.6f, 0.8f), steel);
            MakeBox(parent, "PORTAL_STRIPE", new Vector3(0f, 5.34f, 31.3f), new Vector3(6.1f, 0.12f, 0.08f), blue, false);

            // Bright exit the conveyor disappears into.
            var glow = GetMaterial("portal_glow", new Color(0.92f, 0.95f, 1f), 0f, 0f, true);
            glow.SetColor("_EmissionColor", new Color(0.75f, 0.9f, 1f) * 2.4f);
            var outside = MakeBox(parent, "OUTSIDE_LIGHT", new Vector3(0f, 2.6f, 35f), new Vector3(11f, 5.2f, 0.15f), glow, false);
            outside.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var street = GetMaterial("street", new Color(0.75f, 0.82f, 0.82f), 0.05f);
            MakeBox(parent, "STREET", new Vector3(0f, 0.02f, 37.5f), new Vector3(15f, 0.1f, 10f), street, false);

            // Prevent the player from walking out through the loading portal.
            var invisible = GetMaterial("invisible", new Color(0f, 0f, 0f, 0f), 0f);
            var barrier = MakeBox(parent, "PORTAL_BARRIER", new Vector3(0f, 2.6f, 31.2f), new Vector3(5.9f, 5.2f, 0.15f), invisible, true);
            barrier.GetComponent<MeshRenderer>().enabled = false;

            BuildTextPlate(parent, "ВЫХОД НА ПОГРУЗКУ", new Vector3(0f, 5.7f, 31.35f), Quaternion.identity,
                1.45f, new Color(0.78f, 0.9f, 1f));

            // South entrance.
            var door = GetMaterial("door", new Color(0.2f, 0.26f, 0.31f), 0.3f);
            MakeBox(parent, "DOOR_S", new Vector3(0f, 2f, -31.7f), new Vector3(4f, 4f, 0.2f), door);
            MakeBox(parent, "DOOR_FRAME_L", new Vector3(-2.15f, 2f, -31.65f), new Vector3(0.3f, 4.2f, 0.25f), steel);
            MakeBox(parent, "DOOR_FRAME_R", new Vector3(2.15f, 2f, -31.65f), new Vector3(0.3f, 4.2f, 0.25f), steel);
            MakeBox(parent, "DOOR_GREEN", new Vector3(0f, 2.5f, -31.55f), new Vector3(0.22f, 0.22f, 0.08f), GetMaterial("green_light", new Color(0.2f, 0.9f, 0.5f), 0.2f, 0f, true), false);
            BuildTextPlate(parent, "ВХОД / СМЕНА", new Vector3(0f, 4.35f, -31.55f), Quaternion.Euler(0f, 180f, 0f),
                0.95f, new Color(0.6f, 0.8f, 0.95f));

            // High windows on the east wall.
            var windowMat = GetMaterial("window_glow", new Color(0.72f, 0.84f, 0.95f), 0.1f, 0f, true);
            windowMat.SetColor("_EmissionColor", new Color(0.55f, 0.72f, 0.9f) * 1.1f);
            for (int i = 0; i < 5; i++)
            {
                MakeBox(parent, "WINDOW_E_" + i, new Vector3(19.71f, 5.6f, -20f + i * 10f), new Vector3(0.06f, 1.25f, 5f), windowMat, false);
            }
        }

        private static void BuildStructure(Transform parent)
        {
            var steel = GetMaterial("structure_steel", new Color(0.38f, 0.42f, 0.46f), 0.45f, 0.4f);
            var ceiling = GetMaterial("ceiling", new Color(0.18f, 0.21f, 0.25f), 0.1f);

            for (int i = 0; i < 7; i++)
            {
                float z = -28f + i * 10f;
                MakeBox(parent, "CEILING_BEAM_W_" + i, new Vector3(-8.7f, 7.3f, z), new Vector3(0.32f, 0.35f, 0.5f), steel, false);
                MakeBox(parent, "CEILING_BEAM_E_" + i, new Vector3(8.7f, 7.3f, z), new Vector3(0.32f, 0.35f, 0.5f), steel, false);
                MakeBox(parent, "CEILING_BEAM_" + i, new Vector3(0f, 7.3f, z), new Vector3(40f, 0.32f, 0.35f), steel, false);
            }

            MakeBox(parent, "CEILING", new Vector3(0f, 7.65f, 0f), new Vector3(40f, 0.25f, 64f), ceiling, false);

            for (int i = 0; i < 4; i++)
            {
                float z = -24f + i * 16f;
                MakeBox(parent, "COLUMN_W_" + i, new Vector3(-18.8f, 3.7f, z), new Vector3(0.45f, 7.4f, 0.45f), steel);
                MakeBox(parent, "COLUMN_E_" + i, new Vector3(18.8f, 3.7f, z), new Vector3(0.45f, 7.4f, 0.45f), steel);
            }

            // Big warehouse sign.
            var signPlate = GetMaterial("sign_plate", new Color(0.025f, 0.035f, 0.05f), 0.25f);
            MakeBox(parent, "SIGN_BACK", new Vector3(0f, 6.2f, -31.45f), new Vector3(9.5f, 1.55f, 0.18f), signPlate, false);
            BuildTextPlate(parent, "OZAN  •  СОРТИРОВОЧНЫЙ ЦЕНТР", new Vector3(0f, 6.2f, -31.3f), Quaternion.Euler(0f, 180f, 0f),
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
                float rackX = west ? -14.3f : 14.3f;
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

        public static void SetRackSeal(string rackCode, bool sealedNow)
        {
            var sign = GameObject.Find("RACK_END_SIGN_" + rackCode);
            if (sign == null) return;
            var existing = sign.transform.Find("RACK_SEAL");
            if (sealedNow)
            {
                if (existing != null) return;
                var sealMat = GetMaterial("rack_seal", new Color(0.95f, 0.08f, 0.1f), 0.2f, 0f, true);
                sealMat.SetColor("_EmissionColor", new Color(0.8f, 0.04f, 0.04f) * 1.8f);
                var seal = MakeBox(sign.transform, "RACK_SEAL", new Vector3(0f, -0.16f, 0f),
                    new Vector3(0.1f, 0.22f, 2.05f), sealMat, false);
                seal.transform.localRotation = Quaternion.identity;
            }
            else if (existing != null)
            {
                Object.Destroy(existing.gameObject);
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

            MakeBox(shop, "SHOP_MAT", new Vector3(-17.0f, 0.012f, -20.5f), new Vector3(2.4f, 0.024f, 8.4f), counter, false);
            MakeBox(shop, "SHOP_BACK", new Vector3(-19.68f, 2.2f, -20.5f), new Vector3(0.12f, 4.3f, 10.5f), dark);
            MakeBox(shop, "SHOP_COUNTER", new Vector3(-18.25f, 0.75f, -20.5f), new Vector3(1.2f, 1.5f, 7.4f), counter);
            MakeBox(shop, "SHOP_FRONT", new Vector3(-17.64f, 0.82f, -20.5f), new Vector3(0.06f, 0.86f, 7.2f), blue, false);
            MakeBox(shop, "SHOP_KICK", new Vector3(-17.64f, 0.2f, -20.5f), new Vector3(0.07f, 0.4f, 7.2f), dark, false);
            MakeBox(shop, "SHOP_TOP", new Vector3(-18.25f, 1.52f, -20.5f), new Vector3(1.45f, 0.12f, 7.7f), blue);
            MakeBox(shop, "SHOP_SHELF", new Vector3(-19.25f, 2.4f, -20.5f), new Vector3(0.7f, 0.1f, 7.6f), dark, false);
            MakeBox(shop, "SHOP_DISPLAY", new Vector3(-19.45f, 3.05f, -20.5f), new Vector3(0.06f, 1.3f, 7.8f), glass, false);
            MakeBox(shop, "SHOP_GLOW", new Vector3(-19.58f, 3.98f, -20.5f), new Vector3(0.05f, 0.1f, 7.5f), warm, false);

            var lightGo = new GameObject("SHOP_LIGHT");
            lightGo.transform.SetParent(shop);
            lightGo.transform.position = new Vector3(-18.55f, 3.45f, -20.5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.68f, 0.35f);
            light.intensity = 5.6f;
            light.range = 12f;

            BuildTextPlate(shop, "МАГАЗИН", new Vector3(-19.56f, 4.25f, -20.5f), Quaternion.Euler(0f, -90f, 0f), 1.05f,
                new Color(0.32f, 0.8f, 1f), true);
            BuildTextPlate(shop, "ВСЁ ДЛЯ СМЕНЫ", new Vector3(-19.56f, 3.8f, -20.5f), Quaternion.Euler(0f, -90f, 0f), 0.45f,
                new Color(1f, 0.78f, 0.4f), false);

            // Small shelf clutter.
            var productA = GetMaterial("shop_product_a", new Color(0.94f, 0.5f, 0.22f), 0.18f);
            var productB = GetMaterial("shop_product_b", new Color(0.2f, 0.7f, 0.65f), 0.18f);
            for (int i = 0; i < 6; i++)
            {
                MakeBox(shop, "SHOP_PRODUCT", new Vector3(-19.15f, 2.58f, -23.5f + i * 1.2f),
                    new Vector3(0.45f, 0.28f, 0.4f), i % 2 == 0 ? productA : productB, false);
            }

            // Desk bell and till.
            MakeBox(shop, "TILL", new Vector3(-18.25f, 1.7f, -18.1f), new Vector3(0.55f, 0.3f, 0.45f), dark, false);

            BuildColleague(parent);
            world.ShopPoint = new Vector3(-16.45f, 0.2f, -20.5f);
            world.ShopSignPoint = new Vector3(-19.2f, 4.25f, -20.5f);

            // Trash container. It is separate, near the conveyor start.
            var trash = new GameObject("TRASH").transform;
            trash.SetParent(parent);
            var trashMat = GetMaterial("trash", new Color(0.12f, 0.28f, 0.18f), 0.18f);
            var trashDark = GetMaterial("trash_dark", new Color(0.05f, 0.08f, 0.07f), 0.1f);
            MakeBox(trash, "TRASH_BIN", new Vector3(17.2f, 0.75f, -30.5f), new Vector3(1.4f, 1.5f, 1.4f), trashMat);
            MakeBox(trash, "TRASH_LID", new Vector3(17.2f, 1.56f, -30.5f), new Vector3(1.55f, 0.14f, 1.55f), trashDark);
            MakeBox(trash, "TRASH_HOLE", new Vector3(17.2f, 1.53f, -30.5f), new Vector3(0.9f, 0.04f, 0.55f), trashDark, false);
            var trashSignMat = GetMaterial("trash_sign", new Color(0.78f, 0.84f, 0.78f), 0.2f);
            MakeBox(trash, "TRASH_SIGN_BG", new Vector3(16.45f, 1.05f, -30.5f), new Vector3(0.025f, 0.5f, 1.25f), trashSignMat, false);
            BuildTextPlate(trash, "МУСОР", new Vector3(16.425f, 1.05f, -30.5f), Quaternion.Euler(0f, 90f, 0f), 0.52f,
                new Color(0.05f, 0.07f, 0.05f), false);
            world.TrashPoint = new Vector3(17.2f, 0.2f, -30.5f);

            BuildShopMarker(parent, world);
        }

        private static void BuildShopMarker(Transform parent, WarehouseWorld world)
        {
            var markerRoot = new GameObject("SHOP_WAYPOINT");
            markerRoot.transform.SetParent(parent, false);
            markerRoot.transform.position = new Vector3(-18.0f, 5.5f, -20.5f);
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
            light.range = 12f;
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
            chair.position = new Vector3(-18.35f, 0f, -28.75f);
            chair.rotation = Quaternion.Euler(0f, 90f, 0f);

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

        private static void BuildPvz(Transform parent, WarehouseWorld world)
        {
            var root = new GameObject("PVZ");
            root.transform.SetParent(parent, false);
            var dark = GetMaterial("pvz_dark", new Color(0.03f, 0.06f, 0.08f), 0.25f);
            var blue = GetMaterial("pvz_blue", new Color(0.04f, 0.5f, 0.42f), 0.3f);
            var counter = GetMaterial("pvz_counter", new Color(0.18f, 0.24f, 0.26f), 0.32f);
            var warm = GetMaterial("pvz_warm", new Color(1f, 0.72f, 0.32f), 0.2f, 0f, true);
            warm.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.1f) * 1.4f);

            MakeBox(root.transform, "PVZ_BACK", new Vector3(19.68f, 2.2f, -23f), new Vector3(0.12f, 4.3f, 9f), dark);
            MakeBox(root.transform, "PVZ_FLOOR", new Vector3(18.35f, 0.02f, -23f), new Vector3(2.95f, 0.04f, 7.0f), counter, false);
            MakeBox(root.transform, "PVZ_CEILING", new Vector3(18.35f, 3.22f, -23f), new Vector3(2.95f, 0.12f, 7.0f), dark, false);
            MakeBox(root.transform, "PVZ_SIDE_N", new Vector3(18.35f, 1.6f, -26.35f), new Vector3(2.75f, 3.2f, 0.25f), dark);
            MakeBox(root.transform, "PVZ_SIDE_S", new Vector3(18.35f, 1.6f, -19.65f), new Vector3(2.75f, 3.2f, 0.25f), dark);
            MakeBox(root.transform, "PVZ_DOOR_HEADER", new Vector3(17.0f, 3.0f, -23f), new Vector3(0.2f, 0.45f, 6.8f), dark);
            MakeBox(root.transform, "PVZ_DOOR_POST_N", new Vector3(17.0f, 1.5f, -26.35f), new Vector3(0.2f, 3.0f, 0.4f), dark);
            MakeBox(root.transform, "PVZ_DOOR_POST_S", new Vector3(17.0f, 1.5f, -19.65f), new Vector3(0.2f, 3.0f, 0.4f), dark);
            MakeBox(root.transform, "PVZ_COUNTER", new Vector3(18.35f, 0.75f, -23f), new Vector3(1.2f, 1.5f, 6.3f), counter);
            MakeBox(root.transform, "PVZ_FRONT", new Vector3(17.74f, 0.85f, -23f), new Vector3(0.06f, 0.9f, 6.1f), blue, false);
            MakeBox(root.transform, "PVZ_TOP", new Vector3(18.35f, 1.54f, -23f), new Vector3(1.45f, 0.12f, 6.5f), blue);
            MakeBox(root.transform, "PVZ_GLOW", new Vector3(19.58f, 4.0f, -23f), new Vector3(0.05f, 0.1f, 7f), warm, false);

            var lightGo = new GameObject("PVZ_LIGHT");
            lightGo.transform.SetParent(root.transform);
            lightGo.transform.position = new Vector3(18.0f, 2.85f, -23f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.38f);
            light.intensity = 4.2f;
            light.range = 7f;

            BuildTextPlate(root.transform, "ПВЗ", new Vector3(19.55f, 4.25f, -23f),
                Quaternion.Euler(0f, 90f, 0f), 1.05f, new Color(0.35f, 1f, 0.82f), true);
            BuildTextPlate(root.transform, "ВЫДАЧА ЗАКАЗОВ", new Vector3(19.55f, 3.82f, -23f),
                Quaternion.Euler(0f, 90f, 0f), 0.42f, new Color(0.72f, 1f, 0.9f), false);
            BuildTextPlate(root.transform, "ВХОД В ПВЗ", new Vector3(16.96f, 3.5f, -23f),
                Quaternion.Euler(0f, 90f, 0f), 0.42f, new Color(0.45f, 1f, 0.8f), true);

            var customer = new GameObject("PVZ_CUSTOMER");
            customer.transform.SetParent(root.transform, false);
            customer.transform.position = new Vector3(19.05f, 0f, -23f);
            customer.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var pants = GetMaterial("pvz_customer_pants", new Color(0.16f, 0.2f, 0.28f), 0.15f);
            var shirt = GetMaterial("pvz_customer_shirt", new Color(0.7f, 0.3f, 0.32f), 0.15f);
            var skin = GetMaterial("pvz_customer_skin", new Color(0.74f, 0.55f, 0.4f), 0.1f);
            MakeBox(customer.transform, "CUST_LEGS", new Vector3(0f, 0.55f, 0f), new Vector3(0.48f, 1.1f, 0.4f), pants, false);
            MakeBox(customer.transform, "CUST_TORSO", new Vector3(0f, 1.45f, 0f), new Vector3(0.68f, 0.72f, 0.45f), shirt, false);
            MakeBox(customer.transform, "CUST_HEAD", new Vector3(0f, 1.98f, 0f), new Vector3(0.4f, 0.42f, 0.4f), skin, false);
            MakeBox(customer.transform, "CUST_ARM_L", new Vector3(-0.4f, 1.45f, 0f), new Vector3(0.14f, 0.62f, 0.16f), shirt, false);
            MakeBox(customer.transform, "CUST_ARM_R", new Vector3(0.4f, 1.45f, 0f), new Vector3(0.14f, 0.62f, 0.16f), shirt, false);
            MakeBox(customer.transform, "CUST_HAIR", new Vector3(0f, 2.2f, 0f), new Vector3(0.43f, 0.08f, 0.43f), dark, false);
            customer.SetActive(false);

            root.SetActive(false);
            world.PvzRoot = root;
            world.PvzCustomer = customer;
            world.PvzPoint = new Vector3(17.1f, 0.2f, -23f);
        }

        private static void BuildLoadingDock(Transform parent)
        {
            var dock = new GameObject("LOADING_DOCK").transform;
            dock.SetParent(parent);
            var dark = GetMaterial("dock_dark", new Color(0.12f, 0.15f, 0.18f), 0.2f);
            var yellow = GetMaterial("dock_yellow", new Color(0.96f, 0.68f, 0.1f), 0.2f);
            var truckMat = GetMaterial("truck", new Color(0.7f, 0.73f, 0.75f), 0.32f);
            var glass = GetMaterial("truck_glass", new Color(0.12f, 0.22f, 0.3f), 0.7f);

            MakeBox(dock, "DOCK_GATE", new Vector3(-19.62f, 3.1f, 18f), new Vector3(0.18f, 6.2f, 10f), dark);
            for (int i = 0; i < 8; i++)
            {
                MakeBox(dock, "DOCK_LINE_" + i, new Vector3(-19.5f, 0.5f + i * 0.74f, 18f),
                    new Vector3(0.08f, 0.22f, 9.5f), i % 2 == 0 ? yellow : dark, false);
            }
            MakeBox(dock, "DOCK_PLATFORM", new Vector3(-17f, 0.65f, 18f), new Vector3(4f, 1.3f, 10f), dark);
            BuildTextPlate(dock, "ВЫГРУЗКА", new Vector3(-19.4f, 6.65f, 18f), Quaternion.Euler(0f, -90f, 0f), 0.82f,
                new Color(1f, 0.8f, 0.35f), false);

            // A simplified truck backed into the dock.
            var truckRoot = new GameObject("TRUCK").transform;
            truckRoot.SetParent(dock);
            truckRoot.position = new Vector3(-17.2f, 0f, 18f);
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
                    cylinder.transform.localScale = new Vector3(i == 0 ? 0.12f : 0.07f, 32f, i == 0 ? 0.12f : 0.07f);
                    cylinder.GetComponent<MeshRenderer>().sharedMaterial = i == 0 ? pipeBlue : pipe;
                    Object.Destroy(cylinder.GetComponent<Collider>());
                }
            }

            var posterLight = GetMaterial("poster", new Color(0.76f, 0.8f, 0.82f), 0.2f);
            var posterBlue = GetMaterial("poster_blue", new Color(0.06f, 0.34f, 0.65f), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                float z = -18f + i * 14f;
                MakeBox(details, "POSTER_W", new Vector3(-19.62f, 3.5f, z), new Vector3(0.04f, 1.4f, 1.9f), posterLight, false);
                MakeBox(details, "POSTER_E", new Vector3(19.62f, 3.5f, z + 5f), new Vector3(0.04f, 1.4f, 1.9f), posterBlue, false);
            }

            var red = GetMaterial("extinguisher", new Color(0.78f, 0.09f, 0.08f), 0.35f);
            var dark = GetMaterial("detail_dark", new Color(0.09f, 0.11f, 0.14f), 0.25f);
            for (int i = 0; i < 4; i++)
            {
                var ext = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ext.name = "EXTINGUISHER";
                ext.transform.SetParent(details);
                ext.transform.position = new Vector3(-18.6f, 1.2f, -24f + i * 16f);
                ext.transform.localScale = new Vector3(0.16f, 0.45f, 0.16f);
                ext.GetComponent<MeshRenderer>().sharedMaterial = red;
                Object.Destroy(ext.GetComponent<Collider>());
                MakeBox(details, "EXT_HOSE", new Vector3(-18.4f, 1.45f, -24f + i * 16f),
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

        private static void BuildSecurityCameras(Transform parent, WarehouseWorld world)
        {
            var root = new GameObject("SECURITY_CAMERAS");
            root.transform.SetParent(parent, false);
            var dark = GetMaterial("camera_dark", new Color(0.055f, 0.065f, 0.08f), 0.3f, 0.2f);
            var metal = GetMaterial("camera_metal", new Color(0.36f, 0.4f, 0.45f), 0.55f, 0.55f);
            var lens = GetMaterial("camera_lens", new Color(0.02f, 0.05f, 0.09f), 0.9f, 0.2f);
            var red = GetMaterial("camera_red", new Color(1f, 0.1f, 0.1f), 0.2f, 0f, true);
            red.SetColor("_EmissionColor", new Color(1f, 0.04f, 0.04f) * 2.2f);

            BuildSecurityCamera(root.transform, new Vector3(-19.42f, 6.2f, -30.2f), 35f, dark, metal, lens, red);
            BuildSecurityCamera(root.transform, new Vector3(19.42f, 6.2f, -30.2f), -35f, dark, metal, lens, red);
            BuildSecurityCamera(root.transform, new Vector3(-19.42f, 6.2f, 30.2f), 145f, dark, metal, lens, red);
            BuildSecurityCamera(root.transform, new Vector3(19.42f, 6.2f, 30.2f), -145f, dark, metal, lens, red);

            root.SetActive(false);
            world.SecurityCameras = root;
        }

        private static void BuildSecurityCamera(Transform parent, Vector3 position, float yaw,
            Material dark, Material metal, Material lens, Material red)
        {
            var camera = new GameObject("SECURITY_CAMERA").transform;
            camera.SetParent(parent, false);
            camera.position = position;
            camera.rotation = Quaternion.Euler(32f, yaw, 0f);

            MakeBox(camera, "CAM_MOUNT", new Vector3(0f, 0.12f, -0.05f),
                new Vector3(0.34f, 0.5f, 0.12f), metal, false);
            MakeBox(camera, "CAM_ARM", new Vector3(0f, -0.16f, 0.16f),
                new Vector3(0.09f, 0.09f, 0.42f), metal, false);
            MakeBox(camera, "CAM_BODY", new Vector3(0f, -0.28f, 0.42f),
                new Vector3(0.36f, 0.3f, 0.66f), dark, false);
            MakeBox(camera, "CAM_HOOD", new Vector3(0f, -0.12f, 0.47f),
                new Vector3(0.4f, 0.06f, 0.74f), metal, false);

            var lensGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lensGo.name = "CAM_LENS";
            lensGo.transform.SetParent(camera, false);
            lensGo.transform.localPosition = new Vector3(0f, -0.28f, 0.78f);
            lensGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lensGo.transform.localScale = new Vector3(0.17f, 0.06f, 0.17f);
            Object.Destroy(lensGo.GetComponent<Collider>());
            lensGo.GetComponent<MeshRenderer>().sharedMaterial = lens;

            MakeBox(camera, "CAM_LED", new Vector3(0.12f, -0.17f, 0.34f),
                new Vector3(0.06f, 0.06f, 0.06f), red, false);

            var lightGo = new GameObject("CAM_RED_LIGHT");
            lightGo.transform.SetParent(camera, false);
            lightGo.transform.localPosition = new Vector3(0.12f, -0.17f, 0.38f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.08f, 0.08f);
            light.intensity = 0.45f;
            light.range = 2.2f;
            light.shadows = LightShadows.None;
        }

        private static void BuildLights(Transform parent)
        {            var lampMat = GetMaterial("lamp_panel", new Color(0.85f, 0.93f, 1f), 0.2f, 0f, true);
            lampMat.SetColor("_EmissionColor", new Color(0.65f, 0.8f, 1f) * 2.2f);

            for (int i = 0; i < 9; i++)
            {
                float z = -28f + i * 7f;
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
                    light.intensity = 5.8f;
                    light.range = 22f;
                    light.shadows = LightShadows.None;
                }
            }

            // Side lamps over the rack aisles.
            float[] sideLampZ = { -21f, -7f, 7f, 21f };
            for (int i = 0; i < sideLampZ.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var panel = MakeBox(parent, "SIDE_LAMP", new Vector3(side * 11.4f, 7.35f, sideLampZ[i]),
                        new Vector3(2.2f, 0.08f, 0.42f), lampMat, false);
                    panel.GetComponent<MeshRenderer>().sharedMaterial = lampMat;

                    var lightGo = new GameObject("SIDE_CEILING_LIGHT");
                    lightGo.transform.SetParent(parent);
                    lightGo.transform.position = new Vector3(side * 11.4f, 6.8f, sideLampZ[i]);
                    var light = lightGo.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(0.8f, 0.88f, 1f);
                    light.intensity = 4.8f;
                    light.range = 18f;
                    light.shadows = LightShadows.None;
                }
            }

            // Warm light at the loading portal.
            var portalLightGo = new GameObject("PORTAL_LIGHT");
            portalLightGo.transform.SetParent(parent);
            portalLightGo.transform.position = new Vector3(0f, 4f, 28.5f);
            var portalLight = portalLightGo.AddComponent<Light>();
            portalLight.type = LightType.Point;
            portalLight.color = new Color(0.65f, 0.82f, 1f);
            portalLight.intensity = 6.2f;
            portalLight.range = 22f;

            // Centered fill along the conveyor aisle.
            for (int i = 0; i < 5; i++)
            {
                float z = -23f + i * 11.5f;
                var fillGo = new GameObject("AISLE_FILL_LIGHT");
                fillGo.transform.SetParent(parent);
                fillGo.transform.position = new Vector3(0f, 4.8f, z);
                var fill = fillGo.AddComponent<Light>();
                fill.type = LightType.Point;
                fill.color = new Color(0.74f, 0.84f, 0.98f);
                fill.intensity = 3.0f;
                fill.range = 18f;
                fill.shadows = LightShadows.None;

                var spotGo = new GameObject("CEILING_SPOT");
                spotGo.transform.SetParent(parent);
                spotGo.transform.position = new Vector3(0f, 6.9f, z);
                spotGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var spot = spotGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, 0.9f, 0.76f);
                spot.intensity = 8.0f;
                spot.range = 26f;
                spot.spotAngle = 84f;
                spot.innerSpotAngle = 48f;
                spot.shadows = LightShadows.Soft;
                spot.shadowStrength = 0.65f;
            }

            // Warm light over the wall shop and Koly's corner.
            for (int i = 0; i < 2; i++)
            {
                var shopSpotGo = new GameObject("SHOP_CEILING_SPOT");
                shopSpotGo.transform.SetParent(parent);
                shopSpotGo.transform.position = new Vector3(-17.2f, 6.9f, i == 0 ? -20.5f : -28.5f);
                shopSpotGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var shopSpot = shopSpotGo.AddComponent<Light>();
                shopSpot.type = LightType.Spot;
                shopSpot.color = new Color(1f, 0.88f, 0.7f);
                shopSpot.intensity = 8.5f;
                shopSpot.range = 18f;
                shopSpot.spotAngle = 72f;
                shopSpot.innerSpotAngle = 44f;
                shopSpot.shadows = LightShadows.Soft;
                shopSpot.shadowStrength = 0.6f;
            }

            var kolyLightGo = new GameObject("KOLY_CORNER_LIGHT");
            kolyLightGo.transform.SetParent(parent);
            kolyLightGo.transform.position = new Vector3(-17.0f, 2.5f, -28.4f);
            var kolyLight = kolyLightGo.AddComponent<Light>();
            kolyLight.type = LightType.Point;
            kolyLight.color = new Color(1f, 0.82f, 0.58f);
            kolyLight.intensity = 3.6f;
            kolyLight.range = 6.5f;
            kolyLight.shadows = LightShadows.None;

            // Extra downward light over the shop / equipment area.
            for (int side = -1; side <= 1; side += 2)
            {
                var equipmentSpotGo = new GameObject("SHOP_CEILING_SPOT");
                equipmentSpotGo.transform.SetParent(parent);
                equipmentSpotGo.transform.position = new Vector3(side * 5.8f, 6.9f, -18.5f);
                equipmentSpotGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var equipmentSpot = equipmentSpotGo.AddComponent<Light>();
                equipmentSpot.type = LightType.Spot;
                equipmentSpot.color = new Color(1f, 0.9f, 0.76f);
                equipmentSpot.intensity = 6.5f;
                equipmentSpot.range = 18f;
                equipmentSpot.spotAngle = 76f;
                equipmentSpot.innerSpotAngle = 46f;
                equipmentSpot.shadows = LightShadows.Soft;
                equipmentSpot.shadowStrength = 0.6f;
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

        private static Material WorldTextMaterial
        {
            get
            {
                if (_textMaterial != null) return _textMaterial;
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("GUI/Text Shader");
                _textMaterial = new Material(shader);
                _textMaterial.name = "MAT_WORLD_TEXT";
                if (UiFont != null && UiFont.material != null)
                {
                    _textMaterial.mainTexture = UiFont.material.mainTexture;
                }
                _textMaterial.color = Color.white;
                _textMaterial.renderQueue = 3000;
                Debug.Log("WORLD_TEXT_MATERIAL shader=" + _textMaterial.shader.name);
                return _textMaterial;
            }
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
            renderer.sharedMaterial = WorldTextMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (withBacking)
            {
                var backingMat = GetMaterial("text_backing", new Color(0.02f, 0.03f, 0.045f, 1f), 0.1f);
                var backing = MakeBox(parent, "TEXT_BACKING", position + rotation * new Vector3(0f, 0f, 0.022f),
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
            renderer.sharedMaterial = WorldTextMaterial;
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
