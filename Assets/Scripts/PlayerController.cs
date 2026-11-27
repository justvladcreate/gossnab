using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Gossnab
{
    public class PlayerController : MonoBehaviour
    {
        public GameManager Game;
        public Camera PlayerCamera { get; private set; }
        public Package CarriedPackage { get { return _carried; } }
        public string PromptText { get; private set; }
        public bool HasPrompt { get; private set; }
        public bool IsLookingAtConveyor { get; private set; }
        public float CarryFatigue { get { return _carryFatigue; } }
        public EquipmentObject ActiveEquipment { get { return _activeEquipment; } }
        public Vector3 CarryAnchorPosition { get { return _carryMarker != null ? _carryMarker.position : Vector3.zero; } }

        private const float CarryMarkerDistance = 1.9f;
        private const float CarryStiffness = 340f;
        private const float CarryMaxAcceleration = 38f;

        private CharacterController _controller;
        private float _yaw;
        private float _pitch;
        private float _verticalVelocity;
        private Package _carried;
        private float _carryTime;
        private float _heavyInjuryTimer;
        private bool _crouching;
        private float _bobTime;
        private float _radiationFlashTimer;
        private Vector3 _cameraLocalBase;
        private Vector3 _lastCarryPosition;
        private Vector3 _carryVelocity;
        private Transform _carryMarker;
        private MeshRenderer _carryMarkerRenderer;
        private bool _hasCarrySample;
        private float _footstepTimer;
        private float _carryFatigue;
        private float _staminaRegenDelay;
        private float _shakeStrength;
        private float _shakeSeed;
        private int _skipLookFrames;
        private bool _wasBlocked;
        private EquipmentObject _activeEquipment;
        private bool _debugHoldCarry;
        private bool _debugForceE;
        private bool _carrySuspended;
        private float _carryReleaseTimer;
        private float _extractUntil;
        private float _extractDistance;
        private bool _extractCollisionRestored = true;
        private readonly RaycastHit[] _markerHits = new RaycastHit[8];
        private readonly Collider[] _exitHits = new Collider[12];
        private Vector3 _lastSafePlayerPosition;

        public void Setup(GameManager game)
        {
            Game = game;
            _controller = GetComponent<CharacterController>();
            if (_controller == null)
            {
                _controller = gameObject.AddComponent<CharacterController>();
                _controller.height = 1.75f;
                _controller.radius = 0.33f;
                _controller.center = new Vector3(0f, 0.9f, 0f);
                _controller.slopeLimit = 45f;
                _controller.stepOffset = 0.28f;
                _controller.skinWidth = 0.04f;
            }

            var camGo = new GameObject("PLAYER_CAMERA");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            PlayerCamera = camGo.AddComponent<Camera>();
            PlayerCamera.tag = "MainCamera";
            PlayerCamera.fieldOfView = 72f;
            PlayerCamera.nearClipPlane = 0.045f;
            PlayerCamera.farClipPlane = 100f;
            PlayerCamera.clearFlags = CameraClearFlags.SolidColor;
            PlayerCamera.backgroundColor = new Color(0.09f, 0.12f, 0.16f);
            camGo.AddComponent<AudioListener>();
            var cameraData = PlayerCamera.GetUniversalAdditionalCameraData();
            if (cameraData != null) cameraData.renderPostProcessing = true;
            _cameraLocalBase = camGo.transform.localPosition;

            var markerGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            markerGo.name = "CARRY_MARKER";
            var markerCollider = markerGo.GetComponent<Collider>();
            if (markerCollider != null)
            {
                markerCollider.enabled = false;
                Object.Destroy(markerCollider);
            }
            markerGo.transform.SetParent(transform, false);
            markerGo.transform.localScale = Vector3.one * 0.075f;
            _carryMarker = markerGo.transform;
            _carryMarkerRenderer = markerGo.GetComponent<MeshRenderer>();
            _carryMarkerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var markerMaterial = WarehouseBuilder.GetMaterial("carry_marker",
                new Color(0.28f, 0.92f, 1f), 0.15f, 0f, true);
            if (markerMaterial != null)
            {
                markerMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
                markerMaterial.SetInt("_ZWrite", 0);
                markerMaterial.renderQueue = 4000;
                _carryMarkerRenderer.sharedMaterial = markerMaterial;
            }
            markerGo.SetActive(false);

            _yaw = transform.eulerAngles.y;
            _pitch = 0f;
            _shakeSeed = Random.Range(0f, 100f);
            _lastSafePlayerPosition = transform.position;
        }

        private void Update()
        {
            if (Game == null) return;

            IsLookingAtConveyor = false;
            if (!Game.CanPlay)
            {
                _wasBlocked = true;
                if (_carried != null && _carried.IsCarried)
                {
                    _carried.SuspendCarryPhysics();
                    _carrySuspended = true;
                }
                if (_carryMarker != null) _carryMarker.gameObject.SetActive(false);
                SetPrompt("");
                return;
            }

            if (_carrySuspended)
            {
                if (_carried != null && _carried.IsCarried) _carried.ResumeCarryPhysics();
                _carrySuspended = false;
            }

            if (_wasBlocked)
            {
                _wasBlocked = false;
                _skipLookFrames = 2;
            }

            if (_activeEquipment == null && _controller != null && _controller.isGrounded)
            {
                _lastSafePlayerPosition = transform.position;
            }

            Look();
            Move();
            UpdateCarryMarker();
            UpdateActiveEquipment();
            CarriedEffects();
            TrackCarryVelocity();
            Interactions();
            ApplyCameraShake();

            if (_carried != null && !_extractCollisionRestored && Time.time >= _extractUntil)
            {
                _carried.SetCarryCollider(true);
                _extractCollisionRestored = true;
            }
        }

        private void FixedUpdate()
        {
            if (Game == null || !Game.CanPlay || _carried == null || !_carried.IsCarried ||
                _carryMarker == null) return;
            Rigidbody body = _carried.Body;
            if (body == null || body.isKinematic) return;

            Vector3 delta = _carryMarker.position - body.position;
            float mass = Mathf.Max(0.5f, body.mass);
            float damping = 2f * Mathf.Sqrt(CarryStiffness * mass) * 0.8f;
            Vector3 force = delta * CarryStiffness - body.linearVelocity * damping;
            force = Vector3.ClampMagnitude(force, mass * CarryMaxAcceleration);
            body.AddForce(force, ForceMode.Force);
            body.WakeUp();
        }

        private void UpdateCarryMarker()
        {
            if (_carryMarker == null) return;
            _carryMarker.gameObject.SetActive(true);

            Vector3 origin = PlayerCamera.transform.position;
            Vector3 forward = PlayerCamera.transform.forward;
            float distance;
            if (_carried != null && Time.time < _extractUntil)
            {
                distance = _extractDistance;
            }
            else
            {
                distance = CarryMarkerDistance;
                int count = Physics.RaycastNonAlloc(origin, forward, _markerHits, distance, ~0,
                    QueryTriggerInteraction.Ignore);
                float closest = distance;
                for (int i = 0; i < count; i++)
                {
                    var hit = _markerHits[i];
                    if (hit.collider == null) continue;
                    if (_carried != null && hit.collider.GetComponentInParent<Package>() == _carried) continue;
                    if (hit.collider.GetComponentInParent<PlayerController>() != null) continue;
                    if (hit.distance < closest) closest = hit.distance;
                }
                if (closest < distance) distance = Mathf.Max(0.65f, closest - 0.08f);

                if (_carried != null)
                {
                    float packageDistance = Vector3.Distance(origin, _carried.transform.position);
                    distance = Mathf.Min(distance, Mathf.Max(1.3f, packageDistance - 0.05f));
                }
            }

            _carryMarker.position = origin + forward * distance;
            float pulse = 1f + Mathf.Sin(Time.time * 4.2f) * 0.08f;
            _carryMarker.localScale = Vector3.one * 0.075f * pulse;
        }

        private void UpdateActiveEquipment()
        {
            if (_activeEquipment == null) return;
            float forward = _activeEquipment.Type == EquipmentType.Ladder ? 0.9f
                : _activeEquipment.Type == EquipmentType.Forklift ? 0f : 1.6f;
            Vector3 target = transform.position + transform.forward * forward;
            target.y = 0.06f;
            _activeEquipment.Follow(target, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        private void Look()
        {
            if (Mouse.current == null) return;
            Vector2 delta = Mouse.current.delta.ReadValue();
            if (_skipLookFrames > 0)
            {
                _skipLookFrames--;
                delta = Vector2.zero;
            }
            delta.x = Mathf.Clamp(delta.x, -80f, 80f);
            delta.y = Mathf.Clamp(delta.y, -80f, 80f);
            float sensitivity = 0.075f;
            _yaw += delta.x * sensitivity;
            _pitch -= delta.y * sensitivity;
            _pitch = Mathf.Clamp(_pitch, -82f, 82f);

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (PlayerCamera != null)
            {
                PlayerCamera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void Move()
        {
            if (Keyboard.current == null) return;
            float x = 0f;
            float z = 0f;
            if (Keyboard.current.aKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.sKey.isPressed) z -= 1f;
            if (Keyboard.current.wKey.isPressed) z += 1f;

            Vector3 move = transform.right * x + transform.forward * z;
            if (move.sqrMagnitude > 1f) move.Normalize();

            bool driving = _activeEquipment != null && _activeEquipment.Type == EquipmentType.Forklift;
            bool crouch = !driving && Game.HasSneakers &&
                          (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed);
            if (crouch != _crouching) SetCrouch(crouch);
            bool run = !driving && Game.HasSneakers && !crouch && Game.Stamina > 0.5f &&
                       (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

            float speed = driving ? (Game.HasForkliftUpgrade ? 9.5f : 5.9f) * Game.SpeedMultiplier : 4.35f * Game.SpeedMultiplier;
            if (Game.HerniaActive) speed *= 0.75f;
            if (!driving && _carried != null)
            {
                var info = _carried.Info;
                float weightFactor = 1f - Mathf.Clamp01(info.Weight / 78f) * 0.58f;
                speed *= Mathf.Clamp(weightFactor, 0.34f, 1f);
                speed *= 1f - _carryFatigue * 0.16f;
                if (info.Section == PackageSection.Oversized) speed *= 0.18f;
                if (Game.Stamina <= 0.5f) speed *= 0.68f;
            }
            if (crouch) speed *= 0.55f;
            else if (run) speed *= 1.55f;

            if (_controller.isGrounded)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity -= 24f * Time.deltaTime;
            }

            Vector3 beforeMove = transform.position;
            Vector3 velocity = move * speed;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            float traveled = Vector3.Distance(beforeMove, transform.position);
            bool moving = move.sqrMagnitude > 0.01f && traveled > 0.002f;
            if (driving)
            {
                Game.RegenStamina(16f * Time.deltaTime);
                _staminaRegenDelay = 0f;
            }
            else if (_carried != null && moving)
            {
                Game.DrainStamina((1.05f + _carried.Info.Weight * 0.12f) * traveled +
                                  (run ? 4f * Time.deltaTime : 0f));
                _staminaRegenDelay = 1.1f;
            }
            else if (run && moving)
            {
                Game.DrainStamina(15f * Time.deltaTime);
                _staminaRegenDelay = 1.1f;
            }
            else
            {
                if (_staminaRegenDelay > 0f)
                {
                    _staminaRegenDelay -= Time.deltaTime;
                }
                else if (_carried == null)
                {
                    Game.RegenStamina(11f * Time.deltaTime);
                }
            }

            if (_carried != null && Game.Stamina <= 0.01f)
            {
                Game.UI.ShowToast("Руки устали — груз выпал", new Color(1f, 0.65f, 0.4f), 3f);
                DropCarried();
            }

            if (moving && _controller.isGrounded)
            {
                _footstepTimer -= Time.deltaTime;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = _carried == null ? 0.43f : 0.56f;
                    if (Game.Audio != null) Game.Audio.PlayFootstep();
                }
                _bobTime += Time.deltaTime * (_carried == null ? 6.2f : 4.1f);
                float bob = Mathf.Sin(_bobTime) * 0.025f;
                if (PlayerCamera != null)
                {
                    Vector3 camBase = driving
                        ? new Vector3(_cameraLocalBase.x, 1.72f, _cameraLocalBase.z)
                        : _cameraLocalBase;
                    PlayerCamera.transform.localPosition = camBase + Vector3.up * bob;
                }
            }
            else
            {
                _footstepTimer = 0.08f;
                if (PlayerCamera != null)
                {
                    Vector3 camBase = driving
                        ? new Vector3(_cameraLocalBase.x, 1.72f, _cameraLocalBase.z)
                        : _cameraLocalBase;
                    PlayerCamera.transform.localPosition = Vector3.Lerp(PlayerCamera.transform.localPosition,
                        camBase, Time.deltaTime * 9f);
                }
            }
        }

        private void SetCrouch(bool crouch)
        {
            _crouching = crouch;
            float height = crouch ? 1.15f : 1.75f;
            if (_controller != null)
            {
                _controller.height = height;
                _controller.center = new Vector3(0f, height * 0.5f, 0f);
            }
            _cameraLocalBase = new Vector3(0f, crouch ? 1.05f : 1.62f, 0f);
            if (PlayerCamera != null) PlayerCamera.transform.localPosition = _cameraLocalBase;
        }

        private void CarriedEffects()
        {
            if (_carried == null)
            {
                _carryTime = 0f;
                _heavyInjuryTimer = 0f;
                _radiationFlashTimer = 0f;
                _carryFatigue = Mathf.MoveTowards(_carryFatigue, 0f, Time.deltaTime * 0.065f);
                return;
            }

            if (!_carried.IsCarried)
            {
                _carried = null;
                return;
            }

            _carryTime += Time.deltaTime;
            var info = _carried.Info;
            float weight01 = Mathf.Clamp01(info.Weight / 55f);
            _carryFatigue = Mathf.Clamp01(_carryFatigue + Time.deltaTime * (0.01f + weight01 * 0.042f));

            bool heavy = info.HasTrait(CargoTrait.Heavy);
            if (heavy)
            {
                _heavyInjuryTimer += Time.deltaTime;
                while (_heavyInjuryTimer >= 1f)
                {
                    _heavyInjuryTimer -= 1f;
                    if (Random.value < 0.05f) Game.ApplyHeavyBackInjury();
                }
            }
            else
            {
                _heavyInjuryTimer = 0f;
            }

            if (info.HasTrait(CargoTrait.Radioactive) && !Game.HasHazmat)
            {
                Game.ApplyRadiation(Time.deltaTime);
                _radiationFlashTimer -= Time.deltaTime;
                if (_radiationFlashTimer <= 0f)
                {
                    _radiationFlashTimer = 0.4f;
                    Game.UI.FlashDamage(0.22f);
                    AddCameraShake(0.09f);
                }
            }
        }

        public void AddCameraShake(float strength)
        {
            _shakeStrength = Mathf.Clamp(_shakeStrength + strength, 0f, 0.45f);
        }

        private void ApplyCameraShake()
        {
            if (PlayerCamera == null) return;
            float strain = 0f;
            if (_carried != null)
            {
                float weight01 = Mathf.Clamp01(_carried.Info.Weight / 55f);
                strain = Mathf.Max(0f, weight01 - 0.28f) * 0.025f + _carryFatigue * 0.02f;
            }

            _shakeStrength = Mathf.MoveTowards(_shakeStrength, 0f, Time.unscaledDeltaTime * 2.1f);
            float total = _shakeStrength + strain;
            if (total < 0.0005f) return;

            float t = Time.time * 32f;
            float nx = (Mathf.PerlinNoise(t, _shakeSeed) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(_shakeSeed, t) - 0.5f) * 2f;
            PlayerCamera.transform.localPosition += new Vector3(nx, ny, 0f) * total * 0.18f;
            PlayerCamera.transform.localRotation = Quaternion.Euler(
                _pitch + ny * total * 5.5f,
                nx * total * 5.5f,
                -nx * total * 2f);
        }

        private void TrackCarryVelocity()
        {
            if (_carried == null)
            {
                _hasCarrySample = false;
                _carryVelocity = Vector3.zero;
                return;
            }

            Vector3 current = _carried.transform.position;
            if (_hasCarrySample)
            {
                Vector3 instant = (current - _lastCarryPosition) / Mathf.Max(0.008f, Time.deltaTime);
                _carryVelocity = Vector3.Lerp(_carryVelocity, instant, 0.45f);
            }
            else
            {
                _hasCarrySample = true;
                _carryVelocity = Vector3.zero;
            }
            _lastCarryPosition = current;
        }

        private void Interactions()
        {
            if (_debugHoldCarry && _carried != null)
            {
                SetPrompt("");
                Game.UI.SetCrosshairActive(true);
                return;
            }

            Ray ray = new Ray(PlayerCamera.transform.position, PlayerCamera.transform.forward);
            RaycastHit hit;
            bool hasHit = Physics.SphereCast(ray, 0.11f, out hit, 3.65f, ~0, QueryTriggerInteraction.Collide);

            ConveyorBelt conveyor = null;
            Package rayPackage = null;
            if (hasHit)
            {
                conveyor = hit.collider.GetComponentInParent<ConveyorBelt>();
                rayPackage = hit.collider.GetComponentInParent<Package>();
                IsLookingAtConveyor = conveyor != null;
            }
            if (rayPackage == null && _carried == null)
            {
                rayPackage = FindPackageNearCrosshair();
            }

            bool nearShop = IsNear(Game.World.ShopPoint, 3.3f);
            bool nearTrash = IsNear(Game.World.TrashPoint, 2.8f);
            bool nearPvz = Game.PvzActive && Game.World.PvzRoot != null &&
                           IsNear(Game.World.PvzPoint, 3.2f);
            bool nearColleague = !Game.KolyFired && Game.Colleague != null &&
                                 IsNear(Game.Colleague.transform.position, 3.4f);
            var mouse = Mouse.current;
            bool ePressed = _debugForceE ||
                            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
            _debugForceE = false;
            EquipmentObject nearEquipment = Game.GetNearestEquipment(transform.position, 2.8f);

            if (_activeEquipment != null)
            {
                if (nearPvz && _activeEquipment.Cargo != null && Game.PvzOrder != null &&
                    _activeEquipment.Cargo == Game.PvzOrder.Target)
                {
                    SetPrompt("[E] Отдать заказ в ПВЗ");
                    if (ePressed)
                    {
                        var cargo = _activeEquipment.Cargo;
                        _activeEquipment.Cargo = null;
                        cargo.DetachFromEquipment();
                        Game.CompletePvzOrder(cargo);
                        return;
                    }
                    Game.UI.SetCrosshairActive(true);
                    return;
                }

                if (_activeEquipment.Cargo != null && nearTrash)
                {
                    SetPrompt("[E] Выбросить груз в мусор");
                    if (ePressed)
                    {
                        _activeEquipment.DisposeCargo();
                        return;
                    }
                    Game.UI.SetCrosshairActive(true);
                    return;
                }

                if (_activeEquipment.Type == EquipmentType.Forklift)
                {
                    bool forkliftNearBelt = EquipmentNearBelt(_activeEquipment);
                    if (_activeEquipment.Cargo != null)
                    {
                        if (forkliftNearBelt)
                        {
                            SetPrompt("[E] Снять груз на ленту");
                            if (ePressed)
                            {
                                _activeEquipment.UnloadToBelt();
                                return;
                            }
                        }
                        else
                        {
                            SetPrompt("[E] Выйти из погрузчика");
                            if (ePressed)
                            {
                                ExitActiveEquipment();
                                return;
                            }
                        }
                    }
                    else if (rayPackage != null && !rayPackage.OnEquipment && !rayPackage.IsOnConveyor)
                    {
                        if (Game.IsRackAwaitingCount(rayPackage.Info.RackCode))
                        {
                            SetPrompt("Сначала пересчитайте товар на опечатанном стеллаже");
                        }
                        else
                        {
                            SetPrompt("[E] Погрузить посылку #" + rayPackage.Info.Number);
                            if (ePressed)
                            {
                                _activeEquipment.Load(rayPackage);
                                return;
                            }
                        }
                    }
                    else
                    {
                        SetPrompt("[E] Выйти из погрузчика");
                        if (ePressed)
                        {
                            ExitActiveEquipment();
                            return;
                        }
                    }
                    Game.UI.SetCrosshairActive(true);
                    return;
                }

                bool nearBelt = EquipmentNearBelt(_activeEquipment);
                if (_activeEquipment.Cargo != null && nearBelt)
                {
                    SetPrompt("[E] Снять груз на ленту");
                    if (ePressed)
                    {
                        _activeEquipment.UnloadToBelt();
                        return;
                    }
                }
                else if (_activeEquipment.Cargo != null)
                {
                    SetPrompt("[E] Отпустить " + _activeEquipment.DisplayName);
                    if (ePressed)
                    {
                        var equipment = _activeEquipment;
                        _activeEquipment = null;
                        equipment.SetControlled(false);
                        return;
                    }
                }
                else
                {
                    SetPrompt("[E] Отпустить " + _activeEquipment.DisplayName);
                    if (ePressed)
                    {
                        var equipment = _activeEquipment;
                        _activeEquipment = null;
                        equipment.SetControlled(false);
                        return;
                    }
                }
                Game.UI.SetCrosshairActive(true);
                return;
            }

            if (_carried != null)
            {
                if (nearPvz && Game.PvzOrder != null && _carried == Game.PvzOrder.Target)
                {
                    SetPrompt(WithScanPrompt("[E] Отдать заказ в ПВЗ"));
                    bool handOver = ePressed ||
                                    (mouse != null && mouse.leftButton.wasPressedThisFrame);
                    if (handOver)
                    {
                        var package = _carried;
                        _carried = null;
                        Game.CompletePvzOrder(package);
                        return;
                    }
                    if (Game.ScannerSystemActive && Game.ScannerOwned && !Game.AutoScannerOwned &&
                        !_carried.IsScanned && mouse != null &&
                        mouse.rightButton.wasPressedThisFrame)
                    {
                        Game.ScanPackage(_carried);
                    }
                    Game.UI.SetCrosshairActive(true);
                    return;
                }

                if (Game.ScannerSystemActive && Game.ScannerOwned && !Game.AutoScannerOwned &&
                    !_carried.IsScanned && Mouse.current != null &&
                    Mouse.current.rightButton.wasPressedThisFrame)
                {
                    Game.ScanPackage(_carried);
                }

                EquipmentObject compatible = FindCompatibleEquipment(_carried);
                if (compatible != null)
                {
                    SetPrompt(WithScanPrompt("[E] Погрузить на " + compatible.DisplayName));
                    if (ePressed)
                    {
                        if (compatible.Load(_carried)) _carried = null;
                        return;
                    }
                }
                else if (nearTrash)
                {
                    SetPrompt(WithScanPrompt("[E] Выбросить в мусор"));
                    if (ePressed)
                    {
                        if (Game.DisposePackage(_carried)) _carried = null;
                        return;
                    }
                }
                else if (IsCarriedOverBelt(_carried))
                {
                    SetPrompt(WithScanPrompt("[ЛКМ] Положить на ленту"));
                }
                else
                {
                    SetPrompt(WithScanPrompt("[ЛКМ] Отпустить"));
                }

                if (mouse == null || !mouse.leftButton.isPressed)
                {
                    _carryReleaseTimer += Time.deltaTime;
                    if (_carryReleaseTimer >= 0.12f)
                    {
                        if (IsCarriedOverBelt(_carried))
                        {
                            PlaceCarriedOnBelt();
                        }
                        else
                        {
                            DropCarried();
                        }
                        return;
                    }
                }
                else
                {
                    _carryReleaseTimer = 0f;
                }

                Game.UI.SetCrosshairActive(true);
                return;
            }
            else if (rayPackage != null)
            {
                if (Game.IsRackAwaitingCount(rayPackage.Info.RackCode))
                {
                    SetPrompt("[ЛКМ] Пересчитать посылку #" + rayPackage.Info.Number);
                    if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        Game.CountRackPackage(rayPackage);
                        return;
                    }
                }
                else
                {
                    bool canScan = Game.ScannerSystemActive && Game.ScannerOwned &&
                                   !Game.AutoScannerOwned && !rayPackage.IsScanned;
                    SetPrompt("[ЛКМ] Взять посылку #" + rayPackage.Info.Number +
                              (canScan ? "   [ПКМ] Сканировать" : ""));
                    if (canScan && mouse != null && mouse.rightButton.wasPressedThisFrame)
                    {
                        Game.ScanPackage(rayPackage);
                        return;
                    }
                    if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        PickUp(rayPackage);
                        return;
                    }
                }
            }
            else if (nearEquipment != null)
            {
                if (nearEquipment.Cargo != null && IsLookingAtEquipmentCargo(nearEquipment))
                {
                    SetPrompt("[ЛКМ] Снять груз с " + nearEquipment.DisplayName +
                              "   ·   [E] Взять управление");
                    if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        if (TakeCargoFromEquipment(nearEquipment)) return;
                    }
                }
                else
                {
                    SetPrompt("[E] Взять управление: " + nearEquipment.DisplayName);
                }
                if (ePressed)
                {
                    _activeEquipment = nearEquipment;
                    if (nearEquipment.Type == EquipmentType.Forklift)
                    {
                        nearEquipment.transform.position =
                            new Vector3(transform.position.x, 0.06f, transform.position.z);
                        nearEquipment.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                    }
                    _activeEquipment.SetControlled(true);
                    return;
                }
            }
            else if (nearColleague)
            {
                bool canHelp = Game.CanKolyHelpCurrentOrder();
                if (Game.Colleague.OnBreak)
                {
                    SetPrompt(Loc.T("Коля на перерыве — ещё ") +
                      Mathf.CeilToInt(Game.Colleague.BreakTimeLeft) + Loc.T(" с"));
                }
                else if (Game.Colleague.Busy)
                {
                    SetPrompt("Коля уже несёт заказ");
                }
                else if (canHelp)
                {
                    SetPrompt("[E] Попросить Колю помочь — " + GossnabText.Money(Game.ColleaguePrice));
                    if (ePressed)
                    {
                        Game.TryHireColleague();
                        return;
                    }
                }
                else
                {
                    SetPrompt(Game.CurrentOrderIsContraband()
                        ? "Коля не берёт контрабанду"
                        : Game.KolyAcceptsAnyGoods
                            ? "Коля ждёт активный заказ"
                            : "Коля поможет только с тяжёлым или крупногабаритным грузом");
                }
            }
            else if (nearShop)
            {
                SetPrompt("[E] Открыть магазин");
                if (ePressed)
                {
                    Game.OpenShop();
                    return;
                }
            }
            else if (CanDeployLadder())
            {
                SetPrompt("[E] Поставить лестницу-мостик");
                if (ePressed)
                {
                    Game.DeployLadder(transform.position);
                    return;
                }
            }
            else
            {
                SetPrompt("");
            }

            Game.UI.SetCrosshairActive(rayPackage != null || conveyor != null || nearShop ||
                                       nearEquipment != null || nearColleague || CanDeployLadder() ||
                                       (nearTrash && _carried != null));
        }

        private void ExitActiveEquipment()
        {
            var equipment = _activeEquipment;
            _activeEquipment = null;
            if (equipment == null) return;

            if (equipment.Type == EquipmentType.Forklift && _controller != null)
            {
                Vector3 center = equipment.transform.position;
                Vector3 exit = center;
                bool found = false;
                Vector3[] directions =
                {
                    equipment.transform.right, -equipment.transform.right,
                    -equipment.transform.forward, equipment.transform.forward
                };
                float[] distances = { 1.9f, 2.4f };
                for (int d = 0; d < distances.Length && !found; d++)
                {
                    for (int i = 0; i < directions.Length; i++)
                    {
                        Vector3 candidate = center + directions[i] * distances[d];
                        candidate.y = transform.position.y;
                        if (Game.World != null)
                        {
                            Bounds b = Game.World.WarehouseBounds;
                            candidate.x = Mathf.Clamp(candidate.x, b.min.x + 1f, b.max.x - 1f);
                            candidate.z = Mathf.Clamp(candidate.z, b.min.z + 1f, b.max.z - 1f);
                        }
                        if (IsExitClear(candidate))
                        {
                            exit = candidate;
                            found = true;
                            break;
                        }
                    }
                }

                if (!found)
                {
                    exit = _lastSafePlayerPosition;
                    if (exit == Vector3.zero && Game.World != null)
                    {
                        exit = Game.World.PlayerStart;
                    }
                    exit.y = transform.position.y;
                }

                _controller.enabled = false;
                transform.position = exit;
                Physics.SyncTransforms();
                _controller.enabled = true;
                _lastSafePlayerPosition = exit;
            }
            equipment.SetControlled(false);
        }

        private bool IsExitClear(Vector3 position)
        {
            Vector3 low = position + Vector3.up * 0.35f;
            Vector3 high = position + Vector3.up * 1.45f;
            int count = Physics.OverlapCapsuleNonAlloc(low, high, 0.3f, _exitHits, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = _exitHits[i];
                if (hit == null) continue;
                if (hit.GetComponentInParent<PlayerController>() != null) continue;
                if (hit.GetComponentInParent<EquipmentObject>() != null) continue;
                if (hit.GetComponentInParent<Package>() != null) continue;
                if (hit.GetComponentInParent<ColleagueActor>() != null) continue;
                return false;
            }
            return true;
        }

        private bool CanDeployLadder()
        {            if (Game == null || !Game.HasLadder || Game.IsLadderDeployed || Game.Conveyor == null)
                return false;
            Vector3 p = transform.position;
            return p.z >= Game.Conveyor.StartZ && p.z <= Game.Conveyor.EndZ &&
                   Mathf.Abs(p.x) <= 3.2f;
        }

        private EquipmentObject FindCompatibleEquipment(Package package)
        {
            EquipmentObject best = null;
            float bestDistance = 3.6f;
            for (int i = 0; i < Game.EquipmentObjects.Count; i++)
            {
                var equipment = Game.EquipmentObjects[i];
                if (equipment == null || equipment.Cargo != null || !equipment.CanAccept(package)) continue;
                float distance = Vector3.Distance(transform.position, equipment.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = equipment;
                }
            }
            return best;
        }

        private bool EquipmentNearBelt(EquipmentObject equipment)
        {
            if (equipment == null || Game.Conveyor == null) return false;
            Vector3 p = equipment.transform.position;
            return p.z >= Game.Conveyor.StartZ - 1.5f && p.z <= Game.Conveyor.EndZ + 1.5f &&
                   Mathf.Abs(p.x) < 3.2f;
        }

        private bool IsLookingAtEquipmentCargo(EquipmentObject equipment)
        {
            if (equipment == null || equipment.Cargo == null || PlayerCamera == null) return false;
            Vector3 to = equipment.Cargo.transform.position - PlayerCamera.transform.position;
            float distance = to.magnitude;
            if (distance < 0.2f || distance > 3.9f) return false;
            return Vector3.Dot(PlayerCamera.transform.forward, to / distance) > 0.68f;
        }

        private bool IsNear(Vector3 point, float radius)
        {
            Vector3 a = transform.position;
            Vector3 b = point;
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b) <= radius;
        }

        private Package FindPackageNearCrosshair()
        {
            Vector3 origin = PlayerCamera.transform.position;
            Vector3 forward = PlayerCamera.transform.forward;
            Vector3 searchCenter = origin + forward * 1.9f;
            var colliders = Physics.OverlapSphere(searchCenter, 1.0f, ~0, QueryTriggerInteraction.Ignore);
            Package best = null;
            float bestDot = 0.72f;
            for (int i = 0; i < colliders.Length; i++)
            {
                var package = colliders[i].GetComponentInParent<Package>();
                if (package == null || package.IsOnConveyor || package.IsCarried || package.OnEquipment) continue;
                Vector3 to = package.transform.position - origin;
                float distance = to.magnitude;
                if (distance > 3.7f || distance < 0.2f) continue;
                float dot = Vector3.Dot(forward, to / distance);
                if (dot < bestDot) continue;

                RaycastHit obstruction;
                if (Physics.Linecast(origin, package.transform.position, out obstruction, ~0,
                        QueryTriggerInteraction.Ignore))
                {
                    var blockingPackage = obstruction.collider.GetComponentInParent<Package>();
                    bool softObstacle = obstruction.collider.GetComponentInParent<EquipmentObject>() != null ||
                                        obstruction.collider.GetComponentInParent<ColleagueActor>() != null;
                    if (blockingPackage != null && blockingPackage != package) continue;
                    if (blockingPackage == null && !softObstacle) continue;
                }

                bestDot = dot;
                best = package;
            }
            return best;
        }

        private string WithScanPrompt(string text)
        {
            if (_carried != null && Game.ScannerSystemActive && Game.ScannerOwned &&
                !Game.AutoScannerOwned && !_carried.IsScanned)
            {
                return text + "   [ПКМ] Сканировать";
            }
            return text;
        }

        private void PickUp(Package package)
        {
            if (package == null || package.IsOnConveyor || package.OnEquipment) return;
            if (Game != null && Game.IsRackAwaitingCount(package.Info.RackCode))
            {
                Game.UI.ShowToast("Сначала пересчитайте товар на опечатанном стеллаже.",
                    new Color(1f, 0.72f, 0.35f), 2.5f);
                return;
            }
            if (Game != null && Game.ColleagueTarget == package)
            {
                Game.UI.ShowToast("Коля уже идёт за этой посылкой.", new Color(1f, 0.72f, 0.45f), 2.5f);
                return;
            }
            _carried = package;
            _carryTime = 0f;
            _heavyInjuryTimer = 0f;
            _hasCarrySample = false;
            _carryVelocity = Vector3.zero;
            _carryReleaseTimer = 0f;
            bool oversized = package.Info.Section == PackageSection.Oversized;
            if (oversized)
            {
                float packageDistance = Vector3.Distance(PlayerCamera.transform.position,
                    package.transform.position);
                _extractUntil = Time.time + 0.75f;
                _extractDistance = Mathf.Clamp(packageDistance - 0.55f, 1.2f, CarryMarkerDistance);
                _extractCollisionRestored = false;
            }
            else
            {
                _extractUntil = 0f;
                _extractDistance = CarryMarkerDistance;
                _extractCollisionRestored = true;
            }
            package.BeginCarry(PlayerCamera.transform);
            if (oversized) package.SetCarryCollider(false);
            _lastCarryPosition = package.transform.position;
            _hasCarrySample = true;
            Game.OnPackagePicked(package);
        }

        private bool TakeCargoFromEquipment(EquipmentObject equipment)
        {
            if (equipment == null || equipment.Cargo == null) return false;
            var package = equipment.Cargo;
            if (Game != null && Game.IsRackAwaitingCount(package.Info.RackCode))
            {
                Game.UI.ShowToast("Сначала пересчитайте товар на опечатанном стеллаже.",
                    new Color(1f, 0.72f, 0.35f), 2.5f);
                return false;
            }
            if (Game != null && Game.ColleagueTarget == package)
            {
                Game.UI.ShowToast("Коля уже идёт за этой посылкой.", new Color(1f, 0.72f, 0.45f), 2.5f);
                return false;
            }
            equipment.Cargo = null;
            package.DetachFromEquipment();
            PickUp(package);
            return _carried == package;
        }

        private bool IsCarriedOverBelt(Package package)
        {
            var belt = Game.Conveyor;
            if (belt == null || package == null) return false;
            Vector3 p = package.transform.position;
            if (Mathf.Abs(p.x) > 1.35f) return false;
            if (p.z < belt.StartZ - 0.5f || p.z > belt.EndZ + 0.9f) return false;
            return p.y >= belt.TopY - 1.8f && p.y <= belt.TopY + 2.4f;
        }

        private void PlaceCarriedOnBelt()
        {
            if (_carried == null) return;
            _carryReleaseTimer = 0f;
            var package = _carried;
            _carried = null;
            Game.PlacePackageOnConveyor(package);
        }

        private void DropCarried()
        {
            if (_carried == null) return;
            _carryReleaseTimer = 0f;
            var package = _carried;
            _carried = null;
            float releaseSpeed = _carryVelocity.magnitude;
            Vector3 velocity = Vector3.ClampMagnitude(_carryVelocity * 0.5f, 4.5f);
            package.transform.SetParent(Game.PackageRoot, true);
            package.Release(velocity, releaseSpeed > 3.2f);
        }

        private void SetPrompt(string text)
        {
            HasPrompt = !string.IsNullOrEmpty(text);
            PromptText = text;
            if (Game.UI != null) Game.UI.SetPrompt(HasPrompt, text);
        }

        public void DebugForceInteract()
        {
            _debugForceE = true;
        }

        public void DebugHoldCarried()
        {
            _debugHoldCarry = true;
        }

        public void SeatOnLadder(Vector3 position, float yaw)
        {
            if (_controller != null) _controller.enabled = false;
            transform.position = position;
            _verticalVelocity = 0f;
            _yaw = yaw;
            _pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (PlayerCamera != null) PlayerCamera.transform.localRotation = Quaternion.identity;
            _skipLookFrames = 2;
            if (_controller != null) _controller.enabled = true;
        }

        public void DebugReleaseCarried()
        {
            _debugHoldCarry = false;
            _carrySuspended = false;
            _extractCollisionRestored = true;
            _carryReleaseTimer = 0f;
            if (_carried == null) return;
            var package = _carried;
            _carried = null;
            package.Release(Vector3.zero, false);
        }
    }
}
