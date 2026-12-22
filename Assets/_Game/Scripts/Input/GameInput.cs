using System;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>One frame of player intent. Everything in the game reads this, never devices directly.</summary>
    public struct InputFrame
    {
        public Vector2 move;
        public bool jumpDown, jumpHeld;
        public bool lightDown, heavyDown, dashDown, pauseDown, throwDown;
    }

    /// <summary>
    /// Keyboard, gamepad and the on-screen touch controls, read through Unity's built-in input. No input package is
    /// needed, which keeps the phone build small. The touch buttons write straight into the fields below.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        public static GameInput I { get; private set; }

        public InputFrame Frame { get; private set; }
        /// <summary>When set (automated playtests), replaces device input.</summary>
        public Func<InputFrame> Override;

        // on-screen buttons write here; held states stay until released, presses are consumed once per frame
        [NonSerialized] public bool touchSlide, touchJumpHeld, touchJump, touchLight, touchHeavy, touchDash, touchThrow;
        [NonSerialized] public Vector2 touchStick;      // the on-screen stick, -1..1 each way
        /// <summary>True while the hero is on, or beside, something he can climb. Only then does the on-screen stick go up and down.</summary>
        [NonSerialized] public bool climbNear;

        void Awake() { I = this; }

        static float Held(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f; }
        static bool Down(KeyCode key, KeyCode pad) { return Input.GetKeyDown(key) || Input.GetKeyDown(pad); }

        void Update()
        {
            if (Override != null) { Frame = Override(); return; }
            // the on-screen stick runs him left and right; it only goes up and down where there is a ladder or rope
            Vector2 touch = new Vector2(Mathf.Abs(touchStick.x) > 0.28f ? Mathf.Sign(touchStick.x) : 0f, 0f);
            if (climbNear && Mathf.Abs(touchStick.y) > 0.35f) touch.y = Mathf.Sign(touchStick.y);
            if (touchSlide) touch.y = -1f;
            Vector2 keys = new Vector2(Held(KeyCode.D, KeyCode.RightArrow) - Held(KeyCode.A, KeyCode.LeftArrow),
                                       Held(KeyCode.W, KeyCode.UpArrow) - Held(KeyCode.S, KeyCode.DownArrow));
            Frame = new InputFrame
            {
                move = Vector2.ClampMagnitude(keys + Pad.Move + touch, 1f),
                jumpDown = Down(KeyCode.Space, Pad.South) || touchJump,
                jumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(Pad.South) || touchJumpHeld,
                lightDown = Down(KeyCode.J, Pad.West) || touchLight,
                heavyDown = Down(KeyCode.K, Pad.North) || touchHeavy,
                dashDown = Down(KeyCode.LeftShift, Pad.R1) || touchDash,
                pauseDown = Down(KeyCode.Escape, Pad.Start),                   // Escape is also the phone's Back button
                throwDown = Down(KeyCode.I, Pad.L1) || Input.GetKeyDown(KeyCode.U) || touchThrow,
            };
            touchJump = touchLight = touchHeavy = touchDash = touchThrow = false;
        }
    }

    /// <summary>
    /// A gamepad through the built-in input. The button numbers are the same for an Xbox-style pad on Windows and on Android;
    /// the stick and d-pad come from the "Pad…" axes in the project's Input Manager.
    /// </summary>
    public static class Pad
    {
        public const KeyCode South = KeyCode.JoystickButton0, East = KeyCode.JoystickButton1, West = KeyCode.JoystickButton2, North = KeyCode.JoystickButton3,
                             L1 = KeyCode.JoystickButton4, R1 = KeyCode.JoystickButton5;
        public static KeyCode Start { get { return Application.platform == RuntimePlatform.Android ? KeyCode.JoystickButton10 : KeyCode.JoystickButton7; } }

        static bool _broken, _present, _trusted;
        static float _checkAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _broken = false; _present = false; _trusted = false; _checkAt = 0f; }

        /// <summary>Left stick and d-pad together, -1..1 each way; zero when there is no pad.</summary>
        public static Vector2 Move
        {
            get
            {
                if (_broken) return Vector2.zero;
                if (Time.unscaledTime >= _checkAt)
                {
                    _checkAt = Time.unscaledTime + 2f;
                    _present = false;
                    foreach (string n in Input.GetJoystickNames()) if (!string.IsNullOrEmpty(n)) { _present = true; break; }
                }
                if (!_present) return Vector2.zero;
                // some phones list a sensor as a "joystick": its axes are believed only once a real pad button has been pressed
                if (!_trusted)
                {
                    if (!Application.isMobilePlatform) _trusted = true;
                    else for (KeyCode k = KeyCode.JoystickButton0; k <= KeyCode.JoystickButton10; k++) if (Input.GetKey(k)) { _trusted = true; break; }
                    if (!_trusted) return Vector2.zero;
                }
                try
                {
                    bool android = Application.platform == RuntimePlatform.Android;
                    var v = new Vector2(Input.GetAxisRaw("PadX"), Input.GetAxisRaw("PadY"));
                    if (v.magnitude < 0.25f) v = Vector2.zero;
                    float dx = Input.GetAxisRaw(android ? "Pad5" : "Pad6"), dy = Input.GetAxisRaw(android ? "Pad6" : "Pad7");
                    if (android) dy = -dy;                                      // Android's d-pad reads the other way up
                    if (Mathf.Abs(dx) > 0.5f) v.x = Mathf.Sign(dx);
                    if (Mathf.Abs(dy) > 0.5f) v.y = Mathf.Sign(dy);
                    return v;
                }
                catch (ArgumentException) { _broken = true; return Vector2.zero; }     // the axes are missing from the Input Manager
            }
        }
    }

    /// <summary>Menus: one step for each push of an arrow key, WASD, the stick or the d-pad.</summary>
    public static class MenuInput
    {
        static int _frame = -1;
        static Vector2Int _held, _step;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _frame = -1; _held = Vector2Int.zero; _step = Vector2Int.zero; }

        static void Poll()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            Vector2 m = Pad.Move;
            var now = new Vector2Int(m.x > 0.5f ? 1 : m.x < -0.5f ? -1 : 0, m.y > 0.5f ? 1 : m.y < -0.5f ? -1 : 0);
            _step = new Vector2Int(now.x != _held.x ? now.x : 0, now.y != _held.y ? now.y : 0);
            _held = now;
        }

        /// <summary>+1 right, -1 left, on the frame it is pushed.</summary>
        public static int StepX
        {
            get
            {
                Poll();
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return 1;
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return -1;
                return _step.x;
            }
        }

        /// <summary>+1 up, -1 down, on the frame it is pushed.</summary>
        public static int StepY
        {
            get
            {
                Poll();
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) return 1;
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return -1;
                return _step.y;
            }
        }

        public static bool Submit { get { return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(Pad.South); } }
        /// <summary>Escape, the phone's Back button, or B on a pad.</summary>
        public static bool Back { get { return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Pad.East); } }
    }
}
