using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Gossnab
{
    public class Package : MonoBehaviour
    {
        public PackageInfo Info;
        public GameManager Game;
        public WarehouseSlot Slot;
        public bool IsCarried { get; private set; }
        public bool IsOnConveyor { get; private set; }
        public bool OnEquipment { get; private set; }
        public bool CarryCollisionsEnabled { get { return _collider != null && _collider.enabled; } }
        public bool CarryGravityEnabled { get { return _rigidbody != null && _rigidbody.useGravity; } }
        public Rigidbody Body { get { return _rigidbody; } }

        public bool IsScanned { get; private set; }

        public void MarkScanned()
        {
            IsScanned = true;
        }

        public void SetCarryCollider(bool enabled)
        {
            if (_collider != null) _collider.enabled = enabled;
        }
        public bool IsBroken { get; private set; }

        private Rigidbody _rigidbody;
        private BoxCollider _collider;
        private GameObject _labelRoot;
        private GameObject _backPlaque;
        private Text _numberText;
        private Text _detailText;
        private GameObject _numberBillboard;
        private Text _numberBillboardText;
        private Collider _ignoredPlayerCollider;
        private float _labelVisibilityCheckAt;
        private bool _billboardVisible = true;
        private GameObject _premiumBeam;
        private Light _premiumLight;
        private float _releasedAt;
        private float _spawnedAt;
        private Vector3 _size;
        private GameObject _visual;
        private float _lastBreakFx;
        private float _lastImpactSound;
        private SpringJoint _carryJoint;

        public Vector3 Size { get { return _size; } }
        public float HalfHeight { get { return _size.y * 0.5f; } }

        public static Package Create(GameManager game, PackageInfo info, Vector3 position, Quaternion rotation, Transform parent)
        {
            var root = new GameObject("PACKAGE_" + info.Number);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = rotation;

            var package = root.AddComponent<Package>();
            package.Initialize(game, info);
            return package;
        }

        private void Initialize(GameManager game, PackageInfo info)
        {
            Game = game;
            Info = info;
            _spawnedAt = Time.time;
            _size = SizeForSection(info.Section);
            transform.position += Vector3.up * ((_size.y - 0.82f) * 0.5f + 0.04f);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "BOX_VISUAL";
            visual.transform.SetParent(transform, false);
            visual.transform.localScale = _size;
            Object.Destroy(visual.GetComponent<Collider>());
            _visual = visual;

            var cardboard = WarehouseBuilder.GetMaterial("package_cardboard", new Color(0.56f, 0.38f, 0.2f), 0.12f);
            var sectionTint = Color.Lerp(Color.white, info.SectionColor, 0.22f);
            var packageMat = new Material(cardboard);
            packageMat.name = "MAT_PACKAGE_" + info.Number;
            var tinted = new Color(cardboard.color.r * sectionTint.r, cardboard.color.g * sectionTint.g,
                cardboard.color.b * sectionTint.b, 1f);
            if (packageMat.HasProperty("_BaseColor")) packageMat.SetColor("_BaseColor", tinted);
            if (packageMat.HasProperty("_Color")) packageMat.SetColor("_Color", tinted);
            visual.GetComponent<MeshRenderer>().sharedMaterial = packageMat;

            var tapeMat = WarehouseBuilder.GetMaterial("package_tape", new Color(0.78f, 0.72f, 0.55f), 0.35f);
            var tape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tape.name = "TAPE";
            tape.transform.SetParent(transform, false);
            tape.transform.localPosition = new Vector3(0f, _size.y * 0.5f + 0.004f, 0f);
            tape.transform.localScale = new Vector3(_size.x * 0.2f, 0.012f, _size.z * 0.95f);
            Object.Destroy(tape.GetComponent<Collider>());
            tape.GetComponent<MeshRenderer>().sharedMaterial = tapeMat;

            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.size = _size;
            _collider.center = Vector3.zero;

            _rigidbody = gameObject.AddComponent<Rigidbody>();
            _rigidbody.mass = Mathf.Clamp(info.Weight * 0.45f, 1.5f, 28f);
            _rigidbody.linearDamping = 0.25f;
            _rigidbody.angularDamping = 1.2f;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.isKinematic = true;

            BuildShippingPlaque();
            BuildTypeEffects();
        }

        private void BuildShippingPlaque()
        {
            const float plaqueWidth = 300f;
            const float plaqueHeight = 145f;
            _labelRoot = new GameObject("SHIPPING_PLAQUE", typeof(RectTransform), typeof(Canvas));
            _labelRoot.transform.SetParent(transform, false);
            _labelRoot.transform.localPosition = new Vector3(0f, 0.01f, _size.z * 0.5f + 0.014f);
            _labelRoot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _labelRoot.transform.localScale = Vector3.one * (_size.x / plaqueWidth * 0.88f);

            var canvas = _labelRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 22;
            var rect = _labelRoot.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(plaqueWidth, plaqueHeight);

            var backgroundGo = new GameObject("PLAQUE_BG", typeof(RectTransform), typeof(Image));
            backgroundGo.transform.SetParent(_labelRoot.transform, false);
            var backgroundRect = backgroundGo.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            var background = backgroundGo.GetComponent<Image>();
            background.color = new Color(0.94f, 0.92f, 0.84f, 1f);
            background.raycastTarget = false;

            var topStrip = new GameObject("PLAQUE_STRIP", typeof(RectTransform), typeof(Image));
            topStrip.transform.SetParent(_labelRoot.transform, false);
            var topStripRect = topStrip.GetComponent<RectTransform>();
            topStripRect.anchorMin = new Vector2(0f, 1f);
            topStripRect.anchorMax = new Vector2(1f, 1f);
            topStripRect.pivot = new Vector2(0.5f, 1f);
            topStripRect.anchoredPosition = Vector2.zero;
            topStripRect.sizeDelta = new Vector2(0f, 9f);
            var topStripImage = topStrip.GetComponent<Image>();
            topStripImage.color = Info.SectionColor;
            topStripImage.raycastTarget = false;

            _numberText = AddPlaqueText("PLAQUE_NUMBER", "#" + Info.Number, 34, new Color(0.1f, 0.12f, 0.14f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -6f),
                new Vector2(235f, 54f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _numberText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _numberText.verticalOverflow = VerticalWrapMode.Overflow;

            _detailText = AddPlaqueText("PLAQUE_DETAILS",
                Info.RackCode + " · " + Info.Weight.ToString("0") + " " + Loc.T("кг"), 17,
                new Color(0.26f, 0.28f, 0.3f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -60f), new Vector2(190f, 25f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _detailText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var contentText = AddPlaqueText("PLAQUE_CONTENT", Loc.T(Info.Content), 15, new Color(0.34f, 0.35f, 0.34f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -84f),
                new Vector2(175f, 42f), TextAnchor.UpperLeft, FontStyle.Normal);
            contentText.horizontalOverflow = HorizontalWrapMode.Wrap;
            contentText.verticalOverflow = VerticalWrapMode.Truncate;

            var iconKeys = new List<string>
            {
                IconFactory.SectionKey(Info.Section),
                IconFactory.TraitKey(Info.Trait)
            };
            if (Info.HasSecondaryTrait)
            {
                iconKeys.Add(IconFactory.TraitKey(Info.SecondaryTrait));
            }

            for (int i = 0; i < iconKeys.Count; i++)
            {
                var iconGo = new GameObject("PLAQUE_ICON_" + i, typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(_labelRoot.transform, false);
                var iconRect = iconGo.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(1f, 1f);
                iconRect.anchorMax = new Vector2(1f, 1f);
                iconRect.pivot = new Vector2(1f, 1f);
                iconRect.anchoredPosition = new Vector2(-10f - i * 35f, -52f);
                iconRect.sizeDelta = new Vector2(30f, 30f);
                var image = iconGo.GetComponent<Image>();
                image.sprite = IconFactory.GetSprite(iconKeys[i]);
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            var barcodeRoot = new GameObject("BARCODE", typeof(RectTransform));
            barcodeRoot.transform.SetParent(_labelRoot.transform, false);
            var barcodeRect = barcodeRoot.GetComponent<RectTransform>();
            barcodeRect.anchorMin = new Vector2(1f, 0f);
            barcodeRect.anchorMax = new Vector2(1f, 0f);
            barcodeRect.pivot = new Vector2(1f, 0f);
            barcodeRect.anchoredPosition = new Vector2(-10f, 8f);
            barcodeRect.sizeDelta = new Vector2(130f, 27f);
            for (int i = 0; i < 15; i++)
            {
                var bar = new GameObject("BAR", typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(barcodeRoot.transform, false);
                var barRect = bar.GetComponent<RectTransform>();
                barRect.anchorMin = new Vector2(0f, 0f);
                barRect.anchorMax = new Vector2(0f, 1f);
                barRect.pivot = new Vector2(0f, 0.5f);
                barRect.anchoredPosition = new Vector2(i * 8.4f, 0f);
                barRect.sizeDelta = new Vector2(i % 3 == 0 ? 3.2f : 1.8f, 0f);
                var barImage = bar.GetComponent<Image>();
                barImage.color = new Color(0.08f, 0.09f, 0.1f);
                barImage.raycastTarget = false;
            }

            var backPlaque = Object.Instantiate(_labelRoot, transform, false);
            backPlaque.name = "SHIPPING_PLAQUE_BACK";
            backPlaque.transform.localPosition = new Vector3(0f, 0.01f, -_size.z * 0.5f - 0.014f);
            backPlaque.transform.localRotation = Quaternion.identity;
            _backPlaque = backPlaque;
        }

        private Text AddPlaqueText(string name, string text, int size, Color color, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta, TextAnchor alignment, FontStyle fontStyle)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_labelRoot.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            var label = go.GetComponent<Text>();
            label.font = WarehouseBuilder.UiFont;
            label.fontSize = size;
            label.fontStyle = fontStyle;
            label.color = color;
            label.alignment = alignment;
            label.text = text;
            label.supportRichText = false;
            label.raycastTarget = false;
            return label;
        }

        private void BuildNumberBillboard()
        {
            _numberBillboard = new GameObject("PACKAGE_NUMBER", typeof(RectTransform), typeof(Canvas));
            _numberBillboard.transform.SetParent(transform, false);
            _numberBillboard.transform.localPosition = new Vector3(0f, _size.y * 0.5f + 0.4f, 0f);
            _numberBillboard.transform.localScale = Vector3.one * 0.0042f;
            var canvas = _numberBillboard.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 30;
            var rect = _numberBillboard.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(185f, 56f);

            var bgGo = new GameObject("NUMBER_BG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(_numberBillboard.transform, false);
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bg = bgGo.GetComponent<Image>();
            bg.color = new Color(0.015f, 0.025f, 0.04f, 0.92f);
            bg.raycastTarget = false;

            var textGo = new GameObject("NUMBER_TEXT", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(_numberBillboard.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(4f, 2f);
            textRect.offsetMax = new Vector2(-4f, -2f);
            _numberBillboardText = textGo.GetComponent<Text>();
            _numberBillboardText.font = WarehouseBuilder.UiFont;
            _numberBillboardText.fontSize = 38;
            _numberBillboardText.fontStyle = FontStyle.Bold;
            _numberBillboardText.alignment = TextAnchor.MiddleCenter;
            _numberBillboardText.color = Info.Trait == CargoTrait.Premium
                ? new Color(1f, 0.82f, 0.25f)
                : new Color(0.45f, 0.82f, 1f);
            _numberBillboardText.text = "#" + Info.Number;
            _numberBillboardText.raycastTarget = false;
            _numberBillboardText.supportRichText = false;
        }

        private void BuildTypeEffects()
        {
            if (Info.Trait == CargoTrait.Premium)
            {
                var lightGo = new GameObject("PREMIUM_GLOW");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = Vector3.up * 0.6f;
                _premiumLight = lightGo.AddComponent<Light>();
                _premiumLight.type = LightType.Point;
                _premiumLight.color = new Color(1f, 0.69f, 0.22f);
                _premiumLight.intensity = 1.4f;
                _premiumLight.range = 4.5f;
                _premiumLight.shadows = LightShadows.None;

                _premiumBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _premiumBeam.name = "PREMIUM_BEAM";
                _premiumBeam.transform.SetParent(transform, false);
                _premiumBeam.transform.localPosition = new Vector3(0f, 2.8f, 0f);
                _premiumBeam.transform.localScale = new Vector3(0.35f, 3f, 0.35f);
                Object.Destroy(_premiumBeam.GetComponent<Collider>());
                var beamMat = WarehouseBuilder.GetMaterial("premium_beam", new Color(1f, 0.65f, 0.15f), 0.1f, 0f, true);
                beamMat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.08f) * 2.2f);
                _premiumBeam.GetComponent<MeshRenderer>().sharedMaterial = beamMat;
                _premiumBeam.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            if (Info.HasTrait(CargoTrait.Radioactive))
            {
                var lightGo = new GameObject("RADIO_GLOW");
                lightGo.transform.SetParent(transform, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.45f, 1f, 0.25f);
                light.intensity = 0.9f;
                light.range = 2.5f;
                light.shadows = LightShadows.None;

                var glow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                glow.name = "RADIO_STRIPE";
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = new Vector3(0f, _size.y * 0.48f, 0f);
                glow.transform.localScale = new Vector3(_size.x * 0.9f, 0.018f, _size.z * 0.9f);
                Object.Destroy(glow.GetComponent<Collider>());
                var mat = WarehouseBuilder.GetMaterial("radio_stripe", new Color(0.4f, 1f, 0.2f), 0.1f, 0f, true);
                mat.SetColor("_EmissionColor", new Color(0.3f, 1f, 0.15f) * 1.7f);
                glow.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            if (Info.HasTrait(CargoTrait.Contraband))
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "RISK_STRIPE";
                strip.transform.SetParent(transform, false);
                strip.transform.localPosition = new Vector3(0f, -_size.y * 0.42f, _size.z * 0.505f);
                strip.transform.localScale = new Vector3(_size.x * 0.82f, 0.035f, 0.012f);
                Object.Destroy(strip.GetComponent<Collider>());
                var mat = WarehouseBuilder.GetMaterial("risk_stripe", new Color(0.95f, 0.12f, 0.16f), 0.1f, 0f, true);
                mat.SetColor("_EmissionColor", new Color(0.9f, 0.05f, 0.1f) * 1.2f);
                strip.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        private static Vector3 SizeForSection(PackageSection section)
        {
            switch (section)
            {
                case PackageSection.Oversized: return new Vector3(1.5f, 1.15f, 1.3f);
                case PackageSection.Small: return new Vector3(0.62f, 0.55f, 0.6f);
                case PackageSection.Premium: return new Vector3(0.9f, 0.78f, 0.85f);
                default: return new Vector3(0.98f, 0.82f, 0.9f);
            }
        }

        public void PickUp(Transform cameraTransform)
        {
            BeginCarry(cameraTransform);
        }

        public void BeginCarry(Transform cameraTransform)
        {
            IsCarried = true;
            OnEquipment = false;
            _collider.enabled = true;
            var playerCollider = cameraTransform.GetComponentInParent<CharacterController>();
            if (playerCollider != null)
            {
                Physics.IgnoreCollision(_collider, playerCollider, true);
                _ignoredPlayerCollider = playerCollider;
            }
            _rigidbody.isKinematic = false;
            _rigidbody.useGravity = true;
            _rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rigidbody.linearDamping = 0.35f;
            _rigidbody.angularDamping = 4f;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            transform.SetParent(Game.PackageRoot, true);
            _rigidbody.position = transform.position;
            _rigidbody.WakeUp();

            if (_numberBillboard != null) _numberBillboard.SetActive(false);
            if (_premiumBeam != null) _premiumBeam.SetActive(false);
            if (_premiumLight != null) _premiumLight.enabled = false;
        }

        public void SuspendCarryPhysics()
        {
            if (!IsCarried || _rigidbody == null) return;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.useGravity = false;
            _rigidbody.isKinematic = true;
            _rigidbody.interpolation = RigidbodyInterpolation.None;
        }

        public void ResumeCarryPhysics()
        {
            if (!IsCarried || _rigidbody == null) return;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.isKinematic = false;
            _rigidbody.useGravity = true;
            _rigidbody.WakeUp();
        }

        public void ReturnToShelf(Vector3 position, Quaternion rotation)
        {
            IsCarried = false;
            IsOnConveyor = false;
            OnEquipment = false;
            DestroyCarryJoint();
            RestorePlayerCollision();
            transform.SetParent(Game.PackageRoot, true);
            transform.localScale = Vector3.one;
            transform.position = position;
            transform.rotation = rotation;
            _collider.enabled = true;
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.constraints = RigidbodyConstraints.None;
            _rigidbody.interpolation = RigidbodyInterpolation.None;
            _rigidbody.position = position;
            _rigidbody.rotation = rotation;
            if (_numberBillboard != null) _numberBillboard.SetActive(false);
            if (_premiumBeam != null) _premiumBeam.SetActive(Info.Trait == CargoTrait.Premium);
            if (_premiumLight != null) _premiumLight.enabled = Info.Trait == CargoTrait.Premium;
        }

        public void Release(Vector3 velocity, bool thrown)
        {
            IsCarried = false;
            DestroyCarryJoint();
            RestorePlayerCollision();
            Vector3 releasePosition = transform.position;
            Quaternion releaseRotation = transform.rotation;
            transform.SetParent(Game.PackageRoot, true);
            _collider.enabled = true;
            _rigidbody.isKinematic = false;
            _rigidbody.useGravity = true;
            _rigidbody.constraints = RigidbodyConstraints.None;
            _rigidbody.linearDamping = 0.25f;
            _rigidbody.angularDamping = 1.2f;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.position = releasePosition;
            _rigidbody.rotation = releaseRotation;
            transform.position = releasePosition;
            transform.rotation = releaseRotation;
            _rigidbody.linearVelocity = velocity;
            _releasedAt = Time.time;
            if (thrown)
            {
                _rigidbody.angularVelocity = new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f),
                    Random.Range(-3f, 3f));
            }
            if (_numberBillboard != null) _numberBillboard.SetActive(true);
            if (_premiumBeam != null) _premiumBeam.SetActive(true);
            if (_premiumLight != null) _premiumLight.enabled = true;
        }

        public void PlaceOnBelt()
        {
            IsCarried = false;
            IsOnConveyor = true;
            OnEquipment = false;
            DestroyCarryJoint();
            RestorePlayerCollision();
            transform.SetParent(Game.PackageRoot, true);
            _collider.enabled = false;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.isKinematic = true;
            _rigidbody.interpolation = RigidbodyInterpolation.None;
            _rigidbody.constraints = RigidbodyConstraints.None;
            if (_numberBillboard != null) _numberBillboard.SetActive(false);
            if (_premiumBeam != null) _premiumBeam.SetActive(false);
            if (_premiumLight != null) _premiumLight.enabled = false;
        }

        public void PlaceOnEquipment(Transform platform)
        {
            IsCarried = false;
            IsOnConveyor = false;
            OnEquipment = true;
            DestroyCarryJoint();
            RestorePlayerCollision();
            _collider.enabled = false;
            _rigidbody.useGravity = false;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.isKinematic = true;
            _rigidbody.interpolation = RigidbodyInterpolation.None;
            _rigidbody.constraints = RigidbodyConstraints.None;
            transform.SetParent(Game.PackageRoot, true);
            transform.localScale = Vector3.one;
            transform.position = platform.position;
            transform.rotation = platform.rotation;
            _rigidbody.position = platform.position;
            _rigidbody.rotation = platform.rotation;
            if (_numberBillboard != null) _numberBillboard.SetActive(false);
            if (_premiumBeam != null) _premiumBeam.SetActive(false);
            if (_premiumLight != null) _premiumLight.enabled = false;
        }

        public void SetEquipmentPose(Vector3 position, Quaternion rotation)
        {
            if (!OnEquipment) return;
            transform.position = position;
            transform.rotation = rotation;
            if (_rigidbody != null)
            {
                _rigidbody.position = position;
                _rigidbody.rotation = rotation;
            }
        }

        public void DetachFromEquipment()
        {
            OnEquipment = false;
            transform.SetParent(Game.PackageRoot, true);
            if (_rigidbody != null)
            {
                _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                _rigidbody.position = transform.position;
                _rigidbody.rotation = transform.rotation;
            }
        }

        private void DestroyCarryJoint()
        {
            if (_carryJoint == null) return;
            _carryJoint.spring = 0f;
            _carryJoint.damper = 0f;
            _carryJoint.connectedBody = null;
            Object.Destroy(_carryJoint);
            _carryJoint = null;
        }

        private void RestorePlayerCollision()
        {
            if (_ignoredPlayerCollider != null && _collider != null)
            {
                Physics.IgnoreCollision(_collider, _ignoredPlayerCollider, false);
                _ignoredPlayerCollider = null;
            }
        }

        private void LateUpdate()
        {
            if (_numberBillboard == null) return;
            bool shouldShow = !IsCarried && !IsOnConveyor && !IsBroken;
            if (!shouldShow)
            {
                if (_numberBillboard.activeSelf) _numberBillboard.SetActive(false);
                return;
            }

            Camera camera = Game != null && Game.Player != null ? Game.Player.PlayerCamera : null;
            if (camera == null) return;
            Vector3 labelPosition = _numberBillboard.transform.position;
            float distance = Vector3.Distance(camera.transform.position, labelPosition);
            if (distance > 14f)
            {
                if (_numberBillboard.activeSelf) _numberBillboard.SetActive(false);
                return;
            }

            _numberBillboard.transform.rotation = Quaternion.LookRotation(
                labelPosition - camera.transform.position, Vector3.up);

            if (Time.time >= _labelVisibilityCheckAt)
            {
                _labelVisibilityCheckAt = Time.time + 0.18f;
                RaycastHit hit;
                _billboardVisible = true;
                if (Physics.Linecast(camera.transform.position, labelPosition, out hit, ~0,
                        QueryTriggerInteraction.Ignore))
                {
                    var hitPackage = hit.collider.GetComponentInParent<Package>();
                    if (hitPackage != this) _billboardVisible = false;
                }
            }

            if (_numberBillboard.activeSelf != _billboardVisible) _numberBillboard.SetActive(_billboardVisible);
        }

        public void SetOnBeltPosition(Vector3 position)
        {
            transform.position = new Vector3(position.x, position.y + _size.y * 0.5f - 0.5f, position.z);
        }

        public void DamageFragileVisual()
        {
            Info.Damaged = true;
            if (_visual != null)
            {
                var renderer = _visual.GetComponent<MeshRenderer>();
                var mat = new Material(renderer.sharedMaterial);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.42f, 0.31f, 0.2f));
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.42f, 0.31f, 0.2f));
                renderer.sharedMaterial = mat;
            }
            if (_detailText != null)
            {
                _detailText.text = Info.RackCode + " · " + Info.Weight.ToString("0") + " кг · ПОМЯТА";
                _detailText.color = new Color(0.55f, 0.24f, 0.12f);
            }
        }

        public void MarkBroken()
        {
            IsBroken = true;
            if (_labelRoot != null) _labelRoot.SetActive(false);
            if (_backPlaque != null) _backPlaque.SetActive(false);
            if (_premiumBeam != null) _premiumBeam.SetActive(false);
        }

        public void SetHighlightOff()
        {
            if (_premiumBeam != null) _premiumBeam.SetActive(false);
            if (_premiumLight != null) _premiumLight.enabled = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsCarried || IsOnConveyor || OnEquipment || IsBroken) return;
            var belt = other.GetComponentInParent<ConveyorBelt>();
            if (belt != null && Game != null)
            {
                Game.PlacePackageOnConveyor(this);
            }
        }

        private void Update()
        {
            if (Game == null || IsCarried || IsOnConveyor || OnEquipment || IsBroken) return;
            if (Time.time - _releasedAt < 0.08f) return;
            var belt = Game.Conveyor;
            if (belt == null) return;
            Vector3 position = transform.position;
            if (position.z < belt.StartZ || position.z > belt.EndZ) return;
            if (Mathf.Abs(position.x) > 1.5f) return;
            float top = belt.TopY;
            if (position.y < top - 0.3f || position.y > top + 1.8f) return;
            Game.PlacePackageOnConveyor(this);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsCarried || IsOnConveyor || OnEquipment || IsBroken) return;
            if (Time.time - _releasedAt < 0.12f) return;
            if (Time.time - _spawnedAt < 0.3f) return;
            if (Time.time - _lastBreakFx < 0.5f) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact > 1.2f && Time.time - _lastImpactSound > 0.16f)
            {
                _lastImpactSound = Time.time;
                if (Game != null && Game.Audio != null) Game.Audio.PlayPackageImpact(impact, transform.position);
            }
            if (impact < 3.6f) return;
            if (Info.Trait == CargoTrait.Premium && Game != null)
            {
                Game.HandlePremiumImpact(this, impact);
            }
            if (Info.Trait != CargoTrait.Glass && Info.Trait != CargoTrait.Fragile &&
                !Info.HasSecondaryTrait) return;
            bool isGlass = Info.HasTrait(CargoTrait.Glass);
            bool isFragile = Info.HasTrait(CargoTrait.Fragile);
            if (!isGlass && !isFragile) return;

            float chance = Mathf.Clamp01(0.18f + (impact - 3.6f) * 0.085f) * Game.BreakChanceMultiplier;
            if (Random.value > chance) return;

            _lastBreakFx = Time.time;
            if (isGlass)
            {
                Game.HandleGlassBroken(this);
            }
            else
            {
                Game.HandleFragileDamaged(this);
            }
        }

        private void OnDestroy()
        {
            if (Game != null && Game.ActivePackages.Contains(this))
            {
                Game.ActivePackages.Remove(this);
            }
        }
    }
}

