using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    public enum MoveState { Idle, Crouch, Walk, Run }

    /// <summary>
    /// First-person movement: WASD, mouse look, Shift = run, C / Left Ctrl = crouch.
    /// Every footstep makes a noise whose radius depends on the movement state (GDD noise system).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        public Transform cameraRoot;
        public AudioSource footstepSource;

        [Header("Movement")]
        public float walkSpeed = 3.2f;
        public float runSpeed = 5.8f;
        public float crouchSpeed = 1.6f;
        public float gravity = -20f;
        public float lookSensitivity = 0.12f;

        [Header("Crouch")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.1f;
        public float standCameraY = 1.65f;
        public float crouchCameraY = 1.0f;

        [Header("Noise radius (metres)")]
        public float crouchNoise = 2f;
        public float walkNoise = 7f;
        public float runNoise = 14f;

        [Header("Footsteps")]
        public AudioClip[] crouchSteps;
        public AudioClip[] walkSteps;
        public AudioClip[] runSteps;

        public MoveState State { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool InputLocked { get; set; }

        CharacterController controller;
        float pitch;
        float verticalVelocity;
        float stepTimer;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        void Start()
        {
            LockCursor(true);
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (InputLocked || Time.timeScale == 0f)
            {
                State = MoveState.Idle;
                return;
            }

            // ---- look ----
            Vector2 delta = mouse.delta.ReadValue() * lookSensitivity * GameState.MouseSensitivity;
            if (Time.timeSinceLevelLoad < 0.4f || delta.sqrMagnitude > 2500f) delta = Vector2.zero; // ignore the cursor jump when the game starts / the window gets focus
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
            cameraRoot.localEulerAngles = new Vector3(pitch, 0f, 0f);

            // ---- crouch ----
            bool wantCrouch = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
            if (!wantCrouch && IsCrouching && Physics.Raycast(transform.position + Vector3.up * crouchHeight, Vector3.up, standHeight - crouchHeight + 0.1f))
                wantCrouch = true; // something above us: stay crouched
            IsCrouching = wantCrouch;
            float targetHeight = IsCrouching ? crouchHeight : standHeight;
            controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * 10f);
            controller.center = new Vector3(0f, controller.height / 2f, 0f);
            Vector3 cam = cameraRoot.localPosition;
            cam.y = Mathf.Lerp(cam.y, IsCrouching ? crouchCameraY : standCameraY, Time.deltaTime * 10f);
            cameraRoot.localPosition = cam;

            // ---- move ----
            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);

            bool running = kb.leftShiftKey.isPressed && !IsCrouching && input.y > 0f;
            float speed = IsCrouching ? crouchSpeed : (running ? runSpeed : walkSpeed);
            Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;
            controller.Move(move * Time.deltaTime);

            if (input.sqrMagnitude < 0.01f) State = MoveState.Idle;
            else State = IsCrouching ? MoveState.Crouch : (running ? MoveState.Run : MoveState.Walk);

            HandleFootsteps();
        }

        void HandleFootsteps()
        {
            if (State == MoveState.Idle || !controller.isGrounded) { stepTimer = 0f; return; }
            float interval = State == MoveState.Run ? 0.33f : (State == MoveState.Walk ? 0.5f : 0.75f);
            stepTimer -= Time.deltaTime;
            if (stepTimer > 0f) return;
            stepTimer = interval;

            AudioClip[] set = State == MoveState.Run ? runSteps : (State == MoveState.Walk ? walkSteps : crouchSteps);
            if (footstepSource != null && set != null && set.Length > 0)
            {
                footstepSource.pitch = Random.Range(0.92f, 1.08f);
                footstepSource.PlayOneShot(set[Random.Range(0, set.Length)]);
            }
            NoiseSystem.Emit(transform.position, CurrentNoiseRadius());
        }

        public float CurrentNoiseRadius()
        {
            switch (State)
            {
                case MoveState.Run: return runNoise;
                case MoveState.Walk: return walkNoise;
                case MoveState.Crouch: return crouchNoise;
                default: return 0f;
            }
        }
    }
}
