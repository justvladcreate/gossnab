using System.Collections.Generic;
using UnityEngine;

namespace Gossnab
{
    public class ConveyorBelt : MonoBehaviour
    {
        private class MovingPackage
        {
            public Package Package;
            public float Speed;
        }

        private readonly List<MovingPackage> _moving = new List<MovingPackage>();
        private readonly List<Transform> _cleats = new List<Transform>();
        private readonly List<Transform> _rollers = new List<Transform>();
        private MeshRenderer _beltRenderer;
        private Material _beltMaterial;
        private BoxCollider _trigger;
        private BoxCollider _physical;
        private float _startZ;
        private float _endZ;
        private float _topY;
        private Vector2 _beltOffset;

        public float StartZ { get { return _startZ; } }
        public float EndZ { get { return _endZ; } }
        public float TopY { get { return _topY; } }
        public float Width { get { return 2.1f; } }

        public void Configure(MeshRenderer beltRenderer, Material beltMaterial, float startZ, float endZ,
            float topY, BoxCollider trigger, BoxCollider physical)
        {
            _beltRenderer = beltRenderer;
            _beltMaterial = beltMaterial;
            _startZ = startZ;
            _endZ = endZ;
            _topY = topY;
            _trigger = trigger;
            _physical = physical;

            var cleatMat = WarehouseBuilder.GetMaterial("belt_cleat", new Color(0.95f, 0.68f, 0.08f), 0.25f);
            for (int i = 0; i < 12; i++)
            {
                var cleatGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cleatGo.name = "BELT_CLEAT";
                cleatGo.transform.SetParent(transform, false);
                cleatGo.transform.localPosition = new Vector3(0f, topY + 0.015f,
                    startZ + i * (endZ - startZ) / 12f);
                cleatGo.transform.localScale = new Vector3(2.0f, 0.025f, 0.12f);
                Object.Destroy(cleatGo.GetComponent<Collider>());
                cleatGo.GetComponent<MeshRenderer>().sharedMaterial = cleatMat;
                _cleats.Add(cleatGo.transform);
            }

            foreach (Transform child in transform)
            {
                if (child.name.Contains("ROLLER")) _rollers.Add(child);
            }
        }

        public void SetCrossable(bool crossable)
        {
            if (_physical != null)
            {
                _physical.enabled = !crossable;
            }
        }

        public void AcceptPackage(Package package)
        {
            if (package == null || package.IsOnConveyor) return;
            package.PlaceOnBelt();
            _moving.Add(new MovingPackage { Package = package, Speed = 1.8f });
        }

        public bool TryGetPlacement(Vector3 rayHit, out Vector3 position)
        {
            position = Vector3.zero;
            float x = Mathf.Clamp(rayHit.x, -0.85f, 0.85f);
            float z = Mathf.Clamp(rayHit.z, _startZ + 0.8f, _endZ - 1.2f);
            if (rayHit.z < _startZ - 1.2f || rayHit.z > _endZ + 1.5f) return false;
            position = new Vector3(x, _topY + 0.5f, z);
            return true;
        }

        public Vector3 GetPlacementPosition(Vector3 rayHit, float packageHeight)
        {
            float x = Mathf.Clamp(rayHit.x, -0.86f, 0.86f);
            float z = Mathf.Clamp(rayHit.z, _startZ + 0.9f, _endZ + 0.6f);
            return new Vector3(x, _topY + packageHeight * 0.5f + 0.02f, z);
        }

        private void Update()
        {
            if (_beltMaterial != null)
            {
                _beltOffset.y -= Time.deltaTime * 0.75f;
                _beltMaterial.mainTextureOffset = _beltOffset;
                if (_beltMaterial.HasProperty("_BaseMap")) _beltMaterial.SetTextureOffset("_BaseMap", _beltOffset);
            }

            float beltSpeed = 1.8f;
            for (int i = 0; i < _cleats.Count; i++)
            {
                var cleat = _cleats[i];
                if (cleat == null) continue;
                cleat.localPosition += Vector3.forward * beltSpeed * Time.deltaTime;
                if (cleat.localPosition.z > _endZ - 0.5f)
                {
                    cleat.localPosition = new Vector3(0f, _topY + 0.015f, _startZ + 0.3f);
                }
            }
            for (int i = 0; i < _rollers.Count; i++)
            {
                if (_rollers[i] != null) _rollers[i].Rotate(Vector3.up * 220f * Time.deltaTime, Space.Self);
            }

            for (int i = _moving.Count - 1; i >= 0; i--)
            {
                var item = _moving[i];
                if (item.Package == null)
                {
                    _moving.RemoveAt(i);
                    continue;
                }
                item.Package.transform.position += Vector3.forward * item.Speed * Time.deltaTime;
                if (item.Package.transform.position.z > _endZ + 3.5f)
                {
                    Destroy(item.Package.gameObject);
                    _moving.RemoveAt(i);
                }
            }

            // Physics is the source of truth: any package that physically lands in the
            // belt volume is accepted, even if it was dropped or thrown there.
            var game = GameManager.Instance;
            if (game != null)
            {
                for (int i = 0; i < game.ActivePackages.Count; i++)
                {
                    var package = game.ActivePackages[i];
                    if (package == null || package.IsCarried || package.OnEquipment ||
                        package.IsOnConveyor || package.IsBroken) continue;
                    Vector3 position = package.transform.position;
                    if (position.z < _startZ || position.z > _endZ) continue;
                    if (Mathf.Abs(position.x) > 1.55f) continue;
                    if (position.y < _topY - 0.5f || position.y > _topY + 2.2f) continue;
                    game.PlacePackageOnConveyor(package);
                }
            }
        }
    }
}
