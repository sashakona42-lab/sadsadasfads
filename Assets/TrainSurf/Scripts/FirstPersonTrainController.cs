using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonTrainController : MonoBehaviour
{
    [Header("Ссылки")]
    public CharacterController characterController;
    public Transform cameraPivot;
    public GripSystem gripSystem;
    public WorldScroller world;

    [Header("Движение")]
    public float walkSpeed = 5.2f;
    public float crouchSpeed = 2.6f;
    public float groundAcceleration = 38f;
    public float airAcceleration = 12f;
    public float jumpHeight = 1.35f;
    public float gravity = -26f;
    public float coyoteTime = 0.12f;
    public float jumpBufferTime = 0.12f;

    [Header("Приседание")]
    public float standHeight = 1.8f;
    public float crouchHeight = 1.0f;
    public float standEyeHeight = 1.62f;
    public float crouchEyeHeight = 0.9f;
    public float crouchSmoothSpeed = 9f;
    public float standCheckRadius = 0.28f;
    public LayerMask standBlockMask = ~0;

    [Header("Ветер и инерция")]
    public float maxWindDrift = 5.2f;
    public float crouchWindExposure = 0.12f;
    public float airWindExposure = 0.8f;
    public float gustBoost = 0.55f;

    [Header("Мышь")]
    public float maxPitch = 85f;
    public bool invertY;

    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float crouchT;
    private float currentHeight;
    private float yaw;
    private float pitch;
    private float coyoteTimer;
    private float jumpBuffer;
    private Vector3 deathVelocity;
    private float deathTime;
    private bool wasGroundedLastFrame;

    public bool IsGrounded { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsCrouched { get { return crouchT > 0.6f; } }
    public float CrouchNormalized { get { return crouchT; } }
    public Vector3 HorizontalVelocity { get { return horizontalVelocity; } }
    public float CurrentHeight { get { return currentHeight; } }
    public float EyeHeight { get { return cameraPivot != null ? cameraPivot.localPosition.y : standEyeHeight; } }
    public bool IsControlEnabled { get { return characterController != null && characterController.enabled; } }
    public Bounds ControllerBounds { get { return characterController.bounds; } }

    private void Awake()
    {
        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }

        if (gripSystem == null)
        {
            gripSystem = GetComponent<GripSystem>();
        }

        if (cameraPivot == null)
        {
            cameraPivot = transform.Find("CameraPivot");
        }

        if (world == null)
        {
            world = FindObjectOfType<WorldScroller>();
        }
    }

    private void Start()
    {
        currentHeight = standHeight;
        characterController.height = currentHeight;
        characterController.center = new Vector3(0f, currentHeight * 0.5f, 0f);
        yaw = transform.eulerAngles.y;
        pitch = 0f;
        bool groundBelow = Physics.CheckSphere(transform.position + Vector3.up * 0.12f, 0.25f, standBlockMask, QueryTriggerInteraction.Ignore);
        IsGrounded = characterController.isGrounded || groundBelow;
        wasGroundedLastFrame = IsGrounded;
        coyoteTimer = IsGrounded ? coyoteTime : 0f;

        if (cameraPivot != null)
        {
            cameraPivot.localPosition = new Vector3(0f, standEyeHeight, 0f);
            cameraPivot.localRotation = Quaternion.identity;
        }
    }

    private void Update()
    {
        if (IsDead)
        {
            UpdateDeathFall(Time.deltaTime);
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Running)
        {
            return;
        }

        if (characterController == null || cameraPivot == null)
        {
            return;
        }

        UpdateLook();

        if (gripSystem == null)
        {
            gripSystem = GetComponent<GripSystem>();
        }

        if (gripSystem != null && gripSystem.IsGripping)
        {
            return;
        }

        bool wantCrouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        UpdateCrouchShape(wantCrouch, dt);

        Vector3 inputDirection = ReadMoveDirection();
        float targetSpeed = (wantCrouch || IsCrouched) ? crouchSpeed : walkSpeed;
        Vector3 wishVelocity = inputDirection * targetSpeed;

        float windStrength = 1f;
        if (world != null)
        {
            windStrength = world.SpeedNormalized * (1f + gustBoost * world.GustIntensity);
        }

        float exposure = IsGrounded ? Mathf.Lerp(1f, crouchWindExposure, crouchT) : airWindExposure;
        Vector3 targetVelocity = wishVelocity + Vector3.back * (maxWindDrift * windStrength * exposure);
        float acceleration = IsGrounded ? groundAcceleration : airAcceleration;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * dt);

        if (characterController.isGrounded)
        {
            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer -= dt;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBuffer = jumpBufferTime;
        }
        else
        {
            jumpBuffer -= dt;
        }

        if (jumpBuffer > 0f && coyoteTimer > 0f)
        {
            verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
            jumpBuffer = 0f;
            coyoteTimer = 0f;
            IsGrounded = false;
        }

        verticalVelocity += gravity * dt;

        Vector3 motion = (horizontalVelocity + Vector3.up * verticalVelocity) * dt;
        CollisionFlags flags = characterController.Move(motion);
        bool groundedNow = (flags & CollisionFlags.Below) != 0 || characterController.isGrounded;
        float landingSpeed = Mathf.Abs(verticalVelocity);

        if (groundedNow && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        IsGrounded = groundedNow;

        if (groundedNow)
        {
            coyoteTimer = coyoteTime;
        }

        if (groundedNow && !wasGroundedLastFrame)
        {
            CameraEffects effects = cameraPivot.GetComponentInChildren<CameraEffects>();
            if (effects != null)
            {
                effects.AddLandingImpact(Mathf.Clamp01(landingSpeed / 12f));
            }
        }

        wasGroundedLastFrame = groundedNow;
    }

    private void UpdateLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        float sensitivity = TrainSurfSettings.MouseSensitivity;
        float mouseX = Input.GetAxisRaw("Mouse X") * sensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * sensitivity;
        if (invertY)
        {
            mouseY = -mouseY;
        }

        yaw += mouseX;
        pitch = Mathf.Clamp(pitch - mouseY, -maxPitch, maxPitch);
        transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private Vector3 ReadMoveDirection()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (Input.GetKey(KeyCode.A))
        {
            horizontal -= 1f;
        }

        if (Input.GetKey(KeyCode.D))
        {
            horizontal += 1f;
        }

        if (Input.GetKey(KeyCode.S))
        {
            vertical -= 1f;
        }

        if (Input.GetKey(KeyCode.W))
        {
            vertical += 1f;
        }

        Vector3 direction = transform.forward * vertical + transform.right * horizontal;
        if (direction.sqrMagnitude > 1f)
        {
            direction.Normalize();
        }

        return direction;
    }

    private void UpdateCrouchShape(bool wantCrouch, float dt)
    {
        float target = wantCrouch ? 1f : 0f;
        if (target < crouchT && !CanStandUp())
        {
            target = crouchT;
        }

        crouchT = Mathf.MoveTowards(crouchT, target, dt * crouchSmoothSpeed);
        float targetHeight = Mathf.Lerp(standHeight, crouchHeight, crouchT);

        if (Mathf.Abs(targetHeight - currentHeight) > 0.0001f)
        {
            currentHeight = targetHeight;
            characterController.height = currentHeight;
            characterController.center = new Vector3(0f, currentHeight * 0.5f, 0f);
        }

        float eye = Mathf.Lerp(standEyeHeight, crouchEyeHeight, crouchT);
        cameraPivot.localPosition = new Vector3(0f, eye, 0f);
    }

    private bool CanStandUp()
    {
        if (!IsGrounded)
        {
            return true;
        }

        float castDistance = standHeight - crouchHeight + 0.05f;
        Vector3 origin = transform.position + Vector3.up * (crouchHeight - 0.1f);
        return !Physics.SphereCast(origin, standCheckRadius, Vector3.up, out RaycastHit hit, castDistance, standBlockMask, QueryTriggerInteraction.Ignore);
    }

    public void EnterHang(Vector3 rootPosition)
    {
        characterController.enabled = false;
        transform.position = rootPosition;
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        jumpBuffer = 0f;
        coyoteTimer = 0f;
        IsGrounded = false;
        wasGroundedLastFrame = false;
    }

    public void ExitHang(Vector3 rootPosition, Vector3 releaseVelocity)
    {
        transform.position = rootPosition;
        horizontalVelocity = new Vector3(releaseVelocity.x, 0f, releaseVelocity.z);
        verticalVelocity = releaseVelocity.y;
        characterController.enabled = true;
        IsGrounded = false;
        coyoteTimer = 0f;
        wasGroundedLastFrame = false;
    }

    public void BeginDeathFall(Vector3 initialVelocity)
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        deathTime = 0f;
        deathVelocity = initialVelocity;
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        characterController.enabled = false;
    }

    private void UpdateDeathFall(float dt)
    {
        if (dt <= 0f)
        {
            return;
        }

        deathTime += dt;
        deathVelocity.y += gravity * 1.15f * dt;
        transform.position += deathVelocity * dt;

        if (cameraPivot != null)
        {
            cameraPivot.localPosition += Vector3.down * (2.2f * dt);
            cameraPivot.localRotation *= Quaternion.Euler(62f * dt, 0f, 95f * dt);
        }
    }
}
