using UnityEngine;

namespace NeonRush3D
{
    /// 3D synthwave chase camera behind & slightly above the DeLorean,
    /// framing the wet reflective highway, wireframe palms, mountains, and horizon sun.
    public class ChaseCamera3D : MonoBehaviour
    {
        private Camera _cam;
        private float _shakeTimer;
        private float _shakeMagnitude;
        private float _currentRoll;
        private float _currentFov = 60f;
        private Vector3 _smoothPos;
        private bool _initialized;

        public void Initialize(Camera cam)
        {
            _cam = cam;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.01f, 0.03f, 0.14f, 1f);
            _cam.nearClipPlane = 0.3f;
            _cam.farClipPlane = 900f;
            _cam.fieldOfView = 60f;
        }

        public void SnapTo(Vector3 carPos, float roadAheadX)
        {
            _smoothPos = new Vector3(carPos.x, 4.15f, carPos.z - 10.2f);
            transform.position = _smoothPos;
            transform.LookAt(new Vector3(roadAheadX, 2.30f, carPos.z + 40f));
            _currentRoll = 0f;
            _initialized = true;
        }

        public void AddShake(float duration, float magnitude)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
        }

        public void UpdateChase(Vector3 carPos, float roadAheadX, float steerSmooth, float speedNorm)
        {
            if (!_initialized) SnapTo(carPos, roadAheadX);

            float dt = Time.unscaledDeltaTime;

            // Adapt FOV slightly for portrait viewports so all 4 lanes + palms stay visible
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 1.77f;
            float portraitBoost = aspect < 1.0f ? Mathf.Lerp(14f, 0f, Mathf.InverseLerp(0.5f, 1.0f, aspect)) : 0f;
            float targetFov = 58f + speedNorm * 9f + portraitBoost;
            _currentFov = Mathf.Lerp(_currentFov, targetFov, 1f - Mathf.Exp(-6f * dt));
            if (_cam != null) _cam.fieldOfView = _currentFov;

            bool isMenu = GameManager3D.Instance != null && GameManager3D.Instance.State == GameState.Menu;
            Vector3 desiredPos = new Vector3(
                Mathf.Lerp(carPos.x, roadAheadX, 0.12f),
                isMenu ? 4.45f : 4.15f,
                carPos.z - (isMenu ? 11.4f : 10.2f)
            );

            _smoothPos.x = Mathf.Lerp(_smoothPos.x, desiredPos.x, 1f - Mathf.Exp(-10f * dt));
            _smoothPos.y = Mathf.Lerp(_smoothPos.y, desiredPos.y, 1f - Mathf.Exp(-8f * dt));
            _smoothPos.z = desiredPos.z;

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                float s = Mathf.Clamp01(_shakeTimer * 2.5f) * _shakeMagnitude;
                shakeOffset = new Vector3(Random.Range(-s, s), Random.Range(-s * 0.7f, s * 0.7f), 0f);
            }

            transform.position = _smoothPos + shakeOffset;

            Vector3 lookTarget = new Vector3(
                Mathf.Lerp(carPos.x, roadAheadX, 0.42f),
                isMenu ? 1.55f : 2.30f,
                carPos.z + 40f
            );
            transform.LookAt(lookTarget);

            float targetRoll = -steerSmooth * 2.6f;
            _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, 1f - Mathf.Exp(-8f * dt));
            transform.Rotate(0f, 0f, _currentRoll, Space.Self);
        }
    }
}
