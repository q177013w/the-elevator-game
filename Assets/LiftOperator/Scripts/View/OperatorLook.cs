using UnityEngine;

namespace LiftOperator
{
    public sealed class OperatorLook : MonoBehaviour
    {
        [Range(5, 65)] public float gazeAngle = 26;
        public float maxYaw = 76;
        public float maxPitch = 36;
        Quaternion start;
        float yaw, pitch;

        void Awake() => start = transform.localRotation;

        public void Center()
        {
            yaw = pitch = 0;
            transform.localRotation = start;
        }

        public void Look()
        {
            if (Input.GetMouseButton(1))
            {
                float speed = SettingsPanel.Sensitivity;
                yaw = Mathf.Clamp(yaw + Input.GetAxisRaw("Mouse X") * speed, -maxYaw, maxYaw);
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * speed, -maxPitch, maxPitch);
                transform.localRotation = start * Quaternion.Euler(pitch, yaw, 0);
            }
            if (Input.GetKeyDown(KeyCode.Space)) Center();
        }

        public bool IsLookingAt(Transform point)
        {
            if (!point) return true;
            Vector3 direction = (point.position - transform.position).normalized;
            return Vector3.Dot(transform.forward, direction) >= Mathf.Cos(gazeAngle * Mathf.Deg2Rad);
        }
    }
}
