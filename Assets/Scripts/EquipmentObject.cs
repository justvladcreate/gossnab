using UnityEngine;

namespace Gossnab
{
    public enum EquipmentType
    {
        Rohlja,
        Cart,
        Ladder,
        Forklift
    }

    public class EquipmentObject : MonoBehaviour
    {
        public EquipmentType Type;
        public GameManager Game;
        public Package Cargo;
        public bool IsControlled { get; private set; }
        public bool IsBridge { get; private set; }
        public float BridgeTopY { get { return transform.position.y + 0.68f; } }

        private Rigidbody _rigidbody;
        private BoxCollider _collider;
        private Transform _cargoPoint;
        private Light _lamp;
        private Vector3 _followVelocity;

        public string DisplayName
        {
            get
            {
                switch (Type)
                {
                    case EquipmentType.Rohlja: return "рохля";
                    case EquipmentType.Cart: return "тележка";
                    case EquipmentType.Forklift: return "погрузчик";
                    default: return "лестница";
                }
            }
        }

        public void Setup(EquipmentType type, GameManager game)
        {
            Type = type;
            Game = game;
            BuildModel();

            _rigidbody = gameObject.AddComponent<Rigidbody>();
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
            _rigidbody.interpolation = RigidbodyInterpolation.None;

            _collider = gameObject.AddComponent<BoxCollider>();
            if (type == EquipmentType.Ladder)
            {
                _collider.center = new Vector3(0f, 0.6f, 0f);
                _collider.size = new Vector3(0.9f, 0.7f, 4.6f);
            }
            else if (type == EquipmentType.Cart)
            {
                _collider.center = new Vector3(0f, 0.5f, 0f);
                _collider.size = new Vector3(1.1f, 1f, 1.35f);
            }
            else if (type == EquipmentType.Forklift)
            {
                _collider.center = new Vector3(0f, 0.9f, 0.05f);
                _collider.size = new Vector3(1.6f, 1.8f, 2.6f);
            }
            else
            {
                _collider.center = new Vector3(0f, 0.28f, 0.05f);
                _collider.size = new Vector3(0.7f, 0.5f, 1.15f);
            }
        }

        private void BuildModel()
        {
            var ozanBlue = WarehouseBuilder.GetMaterial("equipment_blue", new Color(0.0f, 0.36f, 1f), 0.42f, 0.35f);
            var ozanPink = WarehouseBuilder.GetMaterial("equipment_pink", new Color(0.95f, 0.08f, 0.35f), 0.35f, 0.2f);
            var metal = WarehouseBuilder.GetMaterial("equipment_metal", new Color(0.5f, 0.55f, 0.6f), 0.55f, 0.65f);
            var dark = WarehouseBuilder.GetMaterial("equipment_dark", new Color(0.08f, 0.1f, 0.12f), 0.3f);
            var tire = WarehouseBuilder.GetMaterial("equipment_tire", new Color(0.025f, 0.025f, 0.03f), 0.1f);

            _cargoPoint = new GameObject("CARGO_POINT").transform;
            _cargoPoint.SetParent(transform, false);

            if (Type == EquipmentType.Rohlja)
            {
                _cargoPoint.localPosition = new Vector3(0f, 1.0f, 0.15f);
                WarehouseBuilder.MakeBox(transform, "ROHLJA_FRAME", new Vector3(0f, 0.34f, 0.1f),
                    new Vector3(1.25f, 0.12f, 1.9f), ozanBlue, false);
                WarehouseBuilder.MakeBox(transform, "ROHLJA_FORK_L", new Vector3(-0.45f, 0.18f, 0.65f),
                    new Vector3(0.22f, 0.08f, 1.5f), metal, false);
                WarehouseBuilder.MakeBox(transform, "ROHLJA_FORK_R", new Vector3(0.45f, 0.18f, 0.65f),
                    new Vector3(0.22f, 0.08f, 1.5f), metal, false);
                WarehouseBuilder.MakeBox(transform, "ROHLJA_HANDLE", new Vector3(0f, 1.05f, -0.78f),
                    new Vector3(0.08f, 1.35f, 0.08f), metal, false);
                WarehouseBuilder.MakeBox(transform, "ROHLJA_GRIP", new Vector3(0f, 1.72f, -0.78f),
                    new Vector3(0.72f, 0.1f, 0.1f), dark, false);
                WarehouseBuilder.MakeBox(transform, "ROHLJA_STRIPE", new Vector3(0f, 0.4f, 1.02f),
                    new Vector3(1.27f, 0.08f, 0.08f), ozanPink, false);
                AddWheel(new Vector3(-0.55f, 0.22f, -0.6f), 0.23f, tire);
                AddWheel(new Vector3(0.55f, 0.22f, -0.6f), 0.23f, tire);
                AddWheel(new Vector3(-0.5f, 0.16f, 0.8f), 0.17f, tire);
                AddWheel(new Vector3(0.5f, 0.16f, 0.8f), 0.17f, tire);
            }
            else if (Type == EquipmentType.Cart)
            {
                _cargoPoint.localPosition = new Vector3(0f, 0.98f, 0f);
                WarehouseBuilder.MakeBox(transform, "CART_BED", new Vector3(0f, 0.5f, 0f),
                    new Vector3(1.05f, 0.1f, 1.3f), ozanBlue, false);
                WarehouseBuilder.MakeBox(transform, "CART_SIDE_L", new Vector3(-0.5f, 0.7f, 0f),
                    new Vector3(0.06f, 0.4f, 1.25f), ozanBlue, false);
                WarehouseBuilder.MakeBox(transform, "CART_SIDE_R", new Vector3(0.5f, 0.7f, 0f),
                    new Vector3(0.06f, 0.4f, 1.25f), ozanBlue, false);
                WarehouseBuilder.MakeBox(transform, "CART_SIDE_F", new Vector3(0f, 0.7f, 0.62f),
                    new Vector3(1.0f, 0.4f, 0.06f), ozanPink, false);
                WarehouseBuilder.MakeBox(transform, "CART_HANDLE", new Vector3(0f, 1.0f, -0.72f),
                    new Vector3(0.08f, 1.1f, 0.08f), metal, false);
                WarehouseBuilder.MakeBox(transform, "CART_GRIP", new Vector3(0f, 1.55f, -0.72f),
                    new Vector3(0.7f, 0.09f, 0.09f), dark, false);
                AddWheel(new Vector3(-0.48f, 0.24f, -0.47f), 0.23f, tire);
                AddWheel(new Vector3(0.48f, 0.24f, -0.47f), 0.23f, tire);
                AddWheel(new Vector3(-0.48f, 0.24f, 0.47f), 0.23f, tire);
                AddWheel(new Vector3(0.48f, 0.24f, 0.47f), 0.23f, tire);
            }
            else if (Type == EquipmentType.Forklift)
            {
                _cargoPoint.localPosition = new Vector3(0f, 0.88f, 1.05f);
                WarehouseBuilder.MakeBox(transform, "FORKLIFT_BODY", new Vector3(0f, 0.55f, -0.15f),
                    new Vector3(1.35f, 0.9f, 1.9f), ozanBlue, false);
                WarehouseBuilder.MakeBox(transform, "FORKLIFT_STRIPE", new Vector3(0f, 0.72f, 0.45f),
                    new Vector3(1.37f, 0.12f, 0.35f), ozanPink, false);
                WarehouseBuilder.MakeBox(transform, "FORKLIFT_COUNTERWEIGHT", new Vector3(0f, 0.5f, -1.15f),
                    new Vector3(1.35f, 0.75f, 0.45f), dark, false);
                WarehouseBuilder.MakeBox(transform, "FORKLIFT_SEAT", new Vector3(0f, 1.02f, -0.3f),
                    new Vector3(0.62f, 0.16f, 0.62f), dark, false);
                WarehouseBuilder.MakeBox(transform, "FORKLIFT_SEAT_BACK", new Vector3(0f, 1.4f, -0.62f),
                    new Vector3(0.62f, 0.7f, 0.14f), dark, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    WarehouseBuilder.MakeBox(transform, "FORKLIFT_GUARD_" + side,
                        new Vector3(side * 0.62f, 1.65f, -0.4f), new Vector3(0.09f, 1.15f, 0.09f), metal, false);
                    WarehouseBuilder.MakeBox(transform, "FORKLIFT_GUARD_FRONT_" + side,
                        new Vector3(side * 0.62f, 1.65f, 0.35f), new Vector3(0.09f, 1.15f, 0.09f), metal, false);
                    WarehouseBuilder.MakeBox(transform, "FORKLIFT_MAST_" + side,
                        new Vector3(side * 0.48f, 1.35f, 0.95f), new Vector3(0.11f, 2.2f, 0.11f), metal, false);
                    WarehouseBuilder.MakeBox(transform, "FORKLIFT_FORK_" + side,
                        new Vector3(side * 0.34f, 0.28f, 1.55f), new Vector3(0.13f, 0.08f, 1.35f), metal, false);
                }
                WarehouseBuilder.MakeBox(transform, "FORKLIFT_GUARD_TOP", new Vector3(0f, 2.25f, -0.02f),
                    new Vector3(1.35f, 0.08f, 1.0f), metal, false);
                AddWheel(new Vector3(-0.62f, 0.3f, 0.7f), 0.3f, tire);
                AddWheel(new Vector3(0.62f, 0.3f, 0.7f), 0.3f, tire);
                AddWheel(new Vector3(-0.62f, 0.3f, -0.85f), 0.3f, tire);
                AddWheel(new Vector3(0.62f, 0.3f, -0.85f), 0.3f, tire);
            }
            else
            {
                _cargoPoint.localPosition = new Vector3(0f, 0.5f, 0f);
                for (int side = -1; side <= 1; side += 2)
                {
                    WarehouseBuilder.MakeBox(transform, "LADDER_RAIL", new Vector3(side * 0.38f, 0.62f, 0f),
                        new Vector3(0.1f, 0.1f, 4.5f), metal, false);
                }
                for (int rung = 0; rung < 12; rung++)
                {
                    WarehouseBuilder.MakeBox(transform, "LADDER_RUNG", new Vector3(0f, 0.62f, -1.9f + rung * 0.34f),
                        new Vector3(0.86f, 0.055f, 0.08f), ozanPink, false);
                }
                WarehouseBuilder.MakeBox(transform, "LADDER_MARK", new Vector3(0f, 0.66f, -2.2f),
                    new Vector3(1.0f, 0.08f, 0.12f), ozanBlue, false);
            }
        }

        private void AddWheel(Vector3 localPosition, float radius, Material material)
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "WHEEL";
            wheel.transform.SetParent(transform, false);
            wheel.transform.localPosition = localPosition;
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(radius * 2f, 0.08f, radius * 2f);
            Object.Destroy(wheel.GetComponent<Collider>());
            wheel.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        public bool CanAccept(Package package)
        {
            if (package == null) return false;
            if (Type == EquipmentType.Rohlja)
                return package.Info.Section == PackageSection.Oversized ||
                       package.Info.HasTrait(CargoTrait.Heavy);
            if (Type == EquipmentType.Forklift) return true;
            if (Type == EquipmentType.Cart) return package.Info.Section == PackageSection.Medium;
            return false;
        }

        public bool Load(Package package)
        {
            if (Cargo != null || !CanAccept(package)) return false;
            Cargo = package;
            if (Game != null) Game.ReleaseSlot(package);
            if (Game != null && Game.ScannerSystemActive && Game.AutoScannerOwned) package.MarkScanned();
            package.PlaceOnEquipment(_cargoPoint);
            return true;
        }

        public void UnloadToBelt()
        {
            if (Cargo == null) return;
            var package = Cargo;
            Cargo = null;
            package.DetachFromEquipment();
            Game.PlacePackageOnConveyor(package);
        }

        public bool DisposeCargo()
        {
            if (Cargo == null) return false;
            var package = Cargo;
            if (Game.PremiumOrder != null && Game.PremiumOrder.Target == package)
            {
                Game.DisposePackage(package);
                return false;
            }
            Cargo = null;
            package.DetachFromEquipment();
            return Game.DisposePackage(package);
        }

        public void SetControlled(bool active)
        {
            IsControlled = active;
            if (_collider != null) _collider.enabled = !active;
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;

            if (Type == EquipmentType.Ladder)
            {
                if (active)
                {
                    Game.Conveyor.SetCrossable(true);
                }
                else
                {
                    bool nearBelt = Mathf.Abs(transform.position.x) < 7f;
                    Game.Conveyor.SetCrossable(nearBelt);
                    if (nearBelt)
                    {
                        transform.position = new Vector3(0f, Game.Conveyor.TopY + 0.18f, transform.position.z);
                        transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    }
                    if (_collider != null) _collider.enabled = false;
                }
            }
        }

        public void DeployAsBridge()
        {
            IsBridge = true;
            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = true;
                _rigidbody.useGravity = false;
            }
            if (_collider != null)
            {
                _collider.center = new Vector3(0f, 0.64f, 0f);
                _collider.size = new Vector3(0.9f, 0.08f, 4.5f);
                _collider.enabled = true;
            }
        }

        public void Follow(Vector3 position, Quaternion rotation)
        {
            if (!IsControlled) return;
            float smoothTime = Type == EquipmentType.Forklift ? 0.035f : 0.085f;
            transform.position = Vector3.SmoothDamp(transform.position, position, ref _followVelocity, smoothTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * 9f);
        }

        private void LateUpdate()
        {
            if (Cargo == null || _cargoPoint == null) return;
            Cargo.SetEquipmentPose(_cargoPoint.position, _cargoPoint.rotation);
        }
    }
}
