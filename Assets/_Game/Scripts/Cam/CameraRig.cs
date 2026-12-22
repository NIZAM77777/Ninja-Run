using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// Side-view follow camera: dead zone, eased look-ahead, platform-snapped height, level bounds,
    /// and trauma-based shake applied last so it never fights the follow. Runs in LateUpdate.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I { get; private set; }

        public Camera cam;
        public PlayerController target;
        public Rect bounds = new Rect(-1000f, -1000f, 2000f, 2000f);   // world rect the view must stay inside
        public float distance = 16f, fov = 30f, lookAhead = 2.6f, heightOffset = 2.97f, tilt = 5f;
        public Vector2 deadZone = new Vector2(0.9f, 0.6f);
        public float shakeScale = 1f;          // settings: 0 disables shake

        Vector2 _focus, _vel, _base;
        float _look, _lookVel, _refY, _trauma, _fovOffset, _fovVel, _fovTarget;

        public static CameraRig Create()
        {
            var existing = Camera.main;
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else { go = new GameObject("Main Camera"); go.tag = "MainCamera"; go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            var rig = go.GetComponent<CameraRig>();
            if (rig == null) rig = go.AddComponent<CameraRig>();
            rig.cam = go.GetComponent<Camera>();
            rig.cam.orthographic = false;
            rig.cam.fieldOfView = rig.fov;
            rig.cam.nearClipPlane = 0.5f; rig.cam.farClipPlane = 300f;
            rig.cam.clearFlags = CameraClearFlags.SolidColor;
            I = rig;
            return rig;
        }

        void Awake() { I = this; }

        public void SnapTo(Vector2 p)
        {
            _focus = p; _refY = p.y; _vel = Vector2.zero; _look = 0f;
            _base = new Vector2(p.x, p.y + heightOffset);
            LateUpdate();
        }

        /// <summary>Add screen-shake trauma (0..1). Small hits barely move, big hits punch.</summary>
        public void AddTrauma(float amount) { _trauma = Mathf.Clamp01(_trauma + amount); }

        /// <summary>Push the field of view in (negative) or out for combat framing.</summary>
        public void SetZoom(float fovOffset) { _fovTarget = fovOffset; }

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.unscaledDeltaTime;
            if (target != null)
            {
                Vector2 tp = target.transform.position;
                float dx = tp.x - _focus.x;
                if (Mathf.Abs(dx) > deadZone.x) _focus.x = tp.x - Mathf.Sign(dx) * deadZone.x;

                // height: follow the ground the player last stood on; only chase jumps that leave the comfort band
                if (target.grounded || target.state == MoveState.LedgeHang) _refY = tp.y;
                else if (tp.y > _refY + 2.6f) _refY = tp.y - 2.6f;
                else if (tp.y < _refY - 0.4f) _refY = tp.y + 0.4f;
                _focus.y = _refY;

                float speed = Mathf.Abs(target.Velocity.x);
                float wantLook = target.facing * lookAhead * (speed > 1f ? 1f : 0.35f);
                _look = Mathf.SmoothDamp(_look, wantLook, ref _lookVel, 0.45f, 100f, dt);
            }

            Vector2 want = new Vector2(_focus.x + _look, _focus.y + heightOffset);
            float nx = Mathf.SmoothDamp(_base.x, want.x, ref _vel.x, 0.10f, 200f, dt);
            float ny = Mathf.SmoothDamp(_base.y, want.y, ref _vel.y, 0.18f, 200f, dt);

            _fovOffset = Mathf.SmoothDamp(_fovOffset, _fovTarget, ref _fovVel, 0.35f, 100f, dt);
            cam.fieldOfView = fov + _fovOffset;

            // clamp the visible rectangle (at the gameplay plane) to the level bounds
            float halfH = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfW = halfH * cam.aspect;
            if (bounds.width > halfW * 2f) nx = Mathf.Clamp(nx, bounds.xMin + halfW, bounds.xMax - halfW);
            if (bounds.height > halfH * 2f) ny = Mathf.Clamp(ny, bounds.yMin + halfH, bounds.yMax - halfH);

            // shake: decays at 1.2/s, strength = trauma squared, smooth noise instead of per-frame random
            _trauma = Mathf.Max(0f, _trauma - 1.2f * dt);
            float sh = _trauma * _trauma * shakeScale;
            float t = Time.unscaledTime * 28f;
            Vector3 offset = new Vector3((Mathf.PerlinNoise(t, 1.3f) - 0.5f) * 0.9f, (Mathf.PerlinNoise(3.7f, t) - 0.5f) * 0.6f, 0f) * sh;
            float roll = (Mathf.PerlinNoise(t, 9.1f) - 0.5f) * 5f * sh;

            _base = new Vector2(nx, ny);          // un-shaken position, so shake never feeds back into the follow
            transform.rotation = Quaternion.Euler(tilt, 0f, roll);
            transform.position = new Vector3(nx, ny, -distance) + offset;
        }
    }
}
