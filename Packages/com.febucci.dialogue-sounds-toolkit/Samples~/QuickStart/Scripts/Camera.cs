using UnityEngine;

namespace Febucci.DialogueSounds.Samples
{
    public class Camera : MonoBehaviour
    {
        [SerializeField] float speed = 1.0f;
        [SerializeField] float strength = 1.0f;
        [SerializeField] float rotStrength = 1.0f;

        private void Update()
        {
            var pos = transform.localPosition;
            pos.x += Mathf.Sin(Time.time * speed) * strength;
            pos.y += Mathf.Cos(Time.time * speed * 2.0f + 10.0f) * strength;
            transform.localPosition = pos;

            var rot = transform.localEulerAngles;
            rot.z = Mathf.Sin(Time.time * speed) * rotStrength;
            transform.localEulerAngles = rot;
        }
    }
}
