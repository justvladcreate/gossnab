using UnityEngine;

namespace Gossnab
{
    public class ShopWaypoint : MonoBehaviour
    {
        public Transform visual;
        private Vector3 _baseLocalPosition;
        private float _phase;

        private void Awake()
        {
            if (visual != null) _baseLocalPosition = visual.localPosition;
            _phase = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            if (visual == null) return;
            float t = Time.time + _phase;
            visual.localPosition = _baseLocalPosition + Vector3.up * Mathf.Sin(t * 2.4f) * 0.16f;
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }
    }
}
