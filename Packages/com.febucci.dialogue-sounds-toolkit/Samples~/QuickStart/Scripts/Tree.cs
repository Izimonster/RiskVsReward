using UnityEngine;

namespace Febucci.DialogueSounds.Samples
{
    public class Tree : MonoBehaviour
    {
        const float SortingOrdersPerUnit = 100.0f;

        [SerializeField] float rotSpeed = 1.0f;
        [SerializeField] float maxAmp = 10.0f;
        [SerializeField] float scaleSpeed = 1.0f;

        private void Start()
        {
            if (TryGetComponent<SpriteRenderer>(out SpriteRenderer sprite))
            {
                var sortingOrder = short.MaxValue / 2 - Mathf.RoundToInt(transform.position.y * SortingOrdersPerUnit);
                sprite.sortingOrder = Mathf.Clamp(sortingOrder, 0, short.MaxValue);
            }
        }

        private void Update()
        {
            UpdateRotation();
            UpdateScale();
        }

        void UpdateRotation()
        {
            var currentAngle = transform.eulerAngles;
            var offset = transform.position.x + transform.position.y;
            currentAngle.z = Mathf.Sin(Time.time * rotSpeed + offset) * maxAmp;
            transform.eulerAngles = currentAngle;
        }

        void UpdateScale()
        {
            var offset = transform.position.x + transform.position.y;
            transform.localScale = QuickStartAnimation.GetBreathingScale(
                transform.localScale,
                Time.time,
                scaleSpeed,
                offset);
        }
    }
}
