using System.Collections;
using UnityEngine;

namespace Gossnab
{
    public class ColleagueActor : MonoBehaviour
    {
        private GameManager _game;
        private Transform _body;
        private Transform _head;
        private Transform _armL;
        private Transform _armR;
        private Transform _legL;
        private Transform _legR;
        private Transform _carryPoint;
        private GameObject _sleepText;
        private Package _carriedPackage;
        private Vector3 _home;
        private Quaternion _homeRotation;
        private bool _seated;
        private bool _carrying;
        private float _breakUntil;

        public bool Busy { get; private set; }
        public bool OnBreak { get { return Time.time < _breakUntil; } }
        public float BreakTimeLeft { get { return Mathf.Max(0f, _breakUntil - Time.time); } }

        public void Setup(GameManager game, Vector3 home, Quaternion homeRotation)
        {
            _game = game;
            _home = home;
            _homeRotation = homeRotation;
            transform.position = home;
            transform.rotation = homeRotation;
            BuildModel();
            SetSeated(true);
        }

        private void BuildModel()
        {
            var shirt = WarehouseBuilder.GetMaterial("colleague_shirt", new Color(0.22f, 0.38f, 0.65f), 0.12f);
            var pants = WarehouseBuilder.GetMaterial("colleague_pants", new Color(0.12f, 0.16f, 0.22f), 0.15f);
            var skin = WarehouseBuilder.GetMaterial("colleague_skin", new Color(0.72f, 0.52f, 0.38f), 0.1f);
            var cap = WarehouseBuilder.GetMaterial("colleague_cap", new Color(0.08f, 0.1f, 0.13f), 0.2f);

            _body = new GameObject("BODY").transform;
            _body.SetParent(transform, false);

            MakePart(_body, "TORSO", new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 0.75f, 0.4f), shirt);
            _head = new GameObject("HEAD_PIVOT").transform;
            _head.SetParent(_body, false);
            _head.localPosition = new Vector3(0f, 1.88f, 0f);
            MakePart(_head, "HEAD", Vector3.zero, new Vector3(0.43f, 0.43f, 0.4f), skin);
            MakePart(_head, "CAP", new Vector3(0f, 0.28f, 0f), new Vector3(0.49f, 0.08f, 0.46f), cap);
            MakePart(_body, "NECK", new Vector3(0f, 1.64f, 0f), new Vector3(0.2f, 0.22f, 0.2f), skin);

            _armL = MakePivot(_body, "ARM_L", new Vector3(-0.42f, 1.55f, 0f));
            MakePart(_armL, "ARM_L_MESH", new Vector3(0f, -0.3f, 0f), new Vector3(0.16f, 0.6f, 0.16f), shirt);
            _armR = MakePivot(_body, "ARM_R", new Vector3(0.42f, 1.55f, 0f));
            MakePart(_armR, "ARM_R_MESH", new Vector3(0f, -0.3f, 0f), new Vector3(0.16f, 0.6f, 0.16f), shirt);

            _legL = MakePivot(_body, "LEG_L", new Vector3(-0.18f, 0.88f, 0f));
            MakePart(_legL, "LEG_L_MESH", new Vector3(0f, -0.4f, 0f), new Vector3(0.2f, 0.8f, 0.2f), pants);
            _legR = MakePivot(_body, "LEG_R", new Vector3(0.18f, 0.88f, 0f));
            MakePart(_legR, "LEG_R_MESH", new Vector3(0f, -0.4f, 0f), new Vector3(0.2f, 0.8f, 0.2f), pants);

            _carryPoint = new GameObject("COLLEAGUE_CARRY").transform;
            _carryPoint.SetParent(_body, false);
            _carryPoint.localPosition = new Vector3(0f, 2.3f, 0f);

            var sleepMesh = WarehouseBuilder.CreateWorldText(_body, "Z z z",
                new Vector3(0.42f, 2.32f, 0.04f), 0.075f,
                new Color(0.62f, 0.82f, 1f), 64);
            _sleepText = sleepMesh.gameObject;
        }

        private static Transform MakePivot(Transform parent, string name, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        private static void MakePart(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        private void SetSeated(bool seated)
        {
            _seated = seated;
            _body.localPosition = new Vector3(0f, seated ? -0.08f : 0f, 0f);
            _legL.localRotation = Quaternion.Euler(seated ? 78f : 0f, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(seated ? 78f : 0f, 0f, 0f);
            _armL.localRotation = Quaternion.Euler(seated ? -18f : 0f, 0f, 0f);
            _armR.localRotation = Quaternion.Euler(seated ? -18f : 0f, 0f, 0f);
            if (_sleepText != null) _sleepText.SetActive(seated);
        }

        public void Run(Package target, Order order)
        {
            if (Busy || target == null || order == null) return;
            StartCoroutine(RunSequence(target, order));
        }

        private IEnumerator RunSequence(Package target, Order order)
        {
            Busy = true;
            if (_game != null && _game.Audio != null) _game.Audio.StopSleepAmbience();

            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                _head.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 5f, 0f, 0f);
                yield return null;
            }

            Vector3 startBody = _body.localPosition;
            if (_sleepText != null) _sleepText.SetActive(false);
            float wake = 0f;
            while (wake < 0.8f)
            {
                wake += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, wake / 0.8f);
                _body.localPosition = Vector3.Lerp(startBody, Vector3.zero, k);
                _legL.localRotation = Quaternion.Euler(Mathf.Lerp(78f, 0f, k), 0f, 0f);
                _legR.localRotation = Quaternion.Euler(Mathf.Lerp(78f, 0f, k), 0f, 0f);
                _armL.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 0f, k), 0f, 0f);
                _armR.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 0f, k), 0f, 0f);
                yield return null;
            }
            _head.localRotation = Quaternion.identity;
            SetSeated(false);

            Vector3 targetPosition = target.transform.position;
            Vector3 approach = targetPosition + target.transform.forward * 1.1f;
            approach.y = 0f;
            yield return WalkTo(approach, 2.35f);

            yield return PickUp(target);

            Vector3 dropPoint = new Vector3(-2.6f, 0f,
                Mathf.Clamp(targetPosition.z, _game.Conveyor.StartZ + 2f, _game.Conveyor.EndZ - 2f));
            yield return WalkTo(dropPoint, 2.2f);

            _game.DeliverColleaguePackage(order, target);
            _carriedPackage = null;
            _carrying = false;
            _armL.localRotation = Quaternion.identity;
            _armR.localRotation = Quaternion.identity;

            yield return WalkTo(_home, 2.1f);
            transform.rotation = _homeRotation;
            yield return SitAndSleep();
            Busy = false;
        }

        private IEnumerator WalkTo(Vector3 target, float speed)
        {
            target.y = transform.position.y;
            float swing = 0f;
            while (Vector3.Distance(transform.position, target) > 0.12f)
            {
                Vector3 direction = target - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(direction), Time.deltaTime * 9f);
                }
                transform.position = Vector3.MoveTowards(transform.position, target,
                    speed * Time.deltaTime);
                swing += Time.deltaTime * 10f;
                float angle = Mathf.Sin(swing) * 28f;
                _legL.localRotation = Quaternion.Euler(angle, 0f, 0f);
                _legR.localRotation = Quaternion.Euler(-angle, 0f, 0f);
                if (_carrying)
                {
                    _armL.localRotation = Quaternion.Euler(-155f, 0f, 0f);
                    _armR.localRotation = Quaternion.Euler(-155f, 0f, 0f);
                }
                else
                {
                    _armL.localRotation = Quaternion.Euler(-angle * 0.7f, 0f, 0f);
                    _armR.localRotation = Quaternion.Euler(angle * 0.7f, 0f, 0f);
                }
                _body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(swing)) * 0.025f, 0f);
                yield return null;
            }
            _legL.localRotation = Quaternion.identity;
            _legR.localRotation = Quaternion.identity;
            if (!_carrying)
            {
                _armL.localRotation = Quaternion.identity;
                _armR.localRotation = Quaternion.identity;
            }
            _body.localPosition = Vector3.zero;
        }

        private IEnumerator PickUp(Package package)
        {
            Vector3 direction = package.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }

            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 0.45f);
                _armL.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -155f, k), 0f, 0f);
                _armR.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -155f, k), 0f, 0f);
                yield return null;
            }

            if (_game != null) _game.ReleaseSlot(package);
            package.PlaceOnEquipment(_carryPoint);
            package.SetCarryCollider(false);
            _carriedPackage = package;
            _carrying = true;
            yield return new WaitForSeconds(0.25f);
        }

        private IEnumerator SitAndSleep()
        {
            yield return new WaitForSeconds(0.3f);
            SetSeated(true);
            if (_game != null && _game.Audio != null) _game.Audio.ResumeSleepAmbience();
            _breakUntil = Time.time + Random.Range(13f, 18f);
            Busy = false;
        }

        private void LateUpdate()
        {
            if (_sleepText != null && _sleepText.activeSelf)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Vector3 away = _sleepText.transform.position - cam.transform.position;
                    if (away.sqrMagnitude > 0.001f)
                    {
                        _sleepText.transform.rotation = Quaternion.LookRotation(away);
                    }
                }
            }
            if (_carrying && _carriedPackage != null && _carryPoint != null)
            {
                _carriedPackage.SetEquipmentPose(_carryPoint.position, _carryPoint.rotation);
            }
        }
    }
}
