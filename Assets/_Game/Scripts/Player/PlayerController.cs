using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using FMODUnity;

namespace Jamie
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float walkSpeed = 3f;
        [SerializeField, Min(0.1f)] private float sprintSpeed = 4.8f;
        [SerializeField, Min(1f)] private float aimTurnSpeed = 180f;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform facing;
        [SerializeField] private Light2D visionCone;
        [SerializeField] private Light2D flashlight;
        [SerializeField] private bool useLegacyFlashlightInput = true;
        [SerializeField] private GameObject walkingSoundPlayer;
        private StudioEventEmitter walkingSoundEmitter;


        private Rigidbody2D body;
        private Vector2 movement;
        private Vector2 spawn;
        private bool sprinting;
        private int oxygenMinutes;
        private int oxygenSeconds;

        public bool FlashlightEnabled => visionCone != null && flashlight.enabled;
        public Vector2 FacingDirection => facing != null ? (Vector2)facing.up : Vector2.up;

        public void Configure(Camera camera, Transform visual, Light2D light)
        {
            viewCamera = camera;
            facing = visual;
            visionCone = light;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            spawn = body.position;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                movement = Vector2.zero;
                sprinting = false;
                return;
            }
            Keyboard keyboard = Keyboard.current;
            movement = Vector2.zero;
            sprinting = false;
            if (keyboard != null)
            {
                movement.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                movement.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                    - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                movement = Vector2.ClampMagnitude(movement, 1f);
                sprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;


                if (useLegacyFlashlightInput &&
                    keyboard.fKey.wasPressedThisFrame &&
                    flashlight != null)
                {
                    bool nextState = !flashlight.enabled;
                    flashlight.enabled = nextState;

                    if (visionCone != null)
                        visionCone.enabled = nextState;
                }
                if (keyboard.rKey.wasPressedThisFrame)
                    ResetToSpawn();
            }

            if (Mouse.current != null && viewCamera != null && facing != null)
            {
                Vector2 target = viewCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                Vector2 direction = target - (Vector2)transform.position;
                if (direction.sqrMagnitude > 0.01f)
                {
                    float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

                    Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);

                    facing.rotation = Quaternion.RotateTowards(
                        facing.rotation,
                        targetRotation,
                        aimTurnSpeed * Time.deltaTime);
                }
            }
        }

        private void UpdateWalkingAudio()
        {
            if (walkingSoundEmitter == null)
                return;

            bool isMoving = body.linearVelocity.sqrMagnitude > 0.01f;

            if (isMoving && !walkingSoundEmitter.IsPlaying())
            {
                walkingSoundEmitter.Play();
            }
            else if (!isMoving && walkingSoundEmitter.IsPlaying())
            {
                walkingSoundEmitter.Stop();
            }
        }

        private void OxygenDeath()
        {
            Debug.Log("Player is very dead :(");
        }

        private void Start()
        {
            oxygenMinutes = 0;
            oxygenSeconds = 10;
            Debug.unityLogger.logEnabled = true;
            if (walkingSoundPlayer != null)
            {
                walkingSoundEmitter = walkingSoundPlayer.GetComponent<StudioEventEmitter>();
                if (walkingSoundEmitter != null)
                {
                    Debug.Log($"walkingSoundEmitter ready on: {walkingSoundEmitter.name}");
                }
                else
                {
                    Debug.Log("Unable to fetch walkingSoundEmitter");
                }
            }
            else
            {
                Debug.Log("Couldnt find walkingSoundPlayer");
            }
        }

        private void DecrementOxygen()
        {
            Debug.Log(oxygenMinutes + ":" + oxygenSeconds); // Display timer to console

            if (oxygenSeconds <= 0 && oxygenMinutes <= 0)
            {
                OxygenDeath();
            }
            if (oxygenSeconds > 0)
            {
                oxygenSeconds--;
            }
            else
            {
                oxygenMinutes--;
                oxygenSeconds = 60 - 1; // Reset seconds counter to a minute with one deducted for consistant time
            }
        }

        private void FixedUpdate()
        {
            body.linearVelocity = movement * (sprinting ? sprintSpeed : walkSpeed);
            UpdateWalkingAudio();
        }

        private void OnDisable()
        {
            movement = Vector2.zero;
            if (body != null)
                body.linearVelocity = Vector2.zero;
        }

        public void RespawnAt(Vector2 position)
        {
            if (body == null)
                body = GetComponent<Rigidbody2D>();

            body.position = position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            movement = Vector2.zero;
            sprinting = false;

            transform.position = new Vector3(
                position.x, position.y, transform.position.z);
            Physics2D.SyncTransforms();
        }

        public void ResetToSpawn()
        {
            body.position = spawn;
            body.linearVelocity = Vector2.zero;
            movement = Vector2.zero;
        }
    }
}
