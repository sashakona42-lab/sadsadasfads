using UnityEngine;

public class GripSystem : MonoBehaviour
{
    [Header("Ссылки")]
    public FirstPersonTrainController controller;
    public Transform cameraTransform;
    public WorldScroller world;
    public LayerMask gripMask;

    [Header("Луч хвата")]
    public float gripDistance = 3.4f;
    public float gripCastRadius = 0.09f;
    public float hangOffset = 0.42f;

    [Header("Расход выносливости")]
    public float baseHangingDrain = 0.085f;
    public float baseStandingGripDrain = 0.025f;
    public float swingDrain = 0.06f;
    public float turnDrain = 0.07f;
    public float gustDrain = 0.08f;

    [Header("Восстановление")]
    public float crouchedRegen = 0.26f;
    public float calmRegen = 0.1f;
    public float calmSpeedThreshold = 0.35f;
    public float calmGustThreshold = 0.3f;

    private Transform gripCollider;
    private Vector3 gripLocalPoint;
    private Vector3 gripLocalNormal;
    private bool isGripping;
    private bool isHanging;
    private float stamina = 1f;
    private bool refsResolved;

    public float Stamina { get { return stamina; } }
    public bool IsGripping { get { return isGripping; } }
    public bool IsHanging { get { return isHanging; } }

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (controller == null)
        {
            controller = GetComponent<FirstPersonTrainController>();
        }

        if (world == null)
        {
            world = FindObjectOfType<WorldScroller>();
        }

        if (cameraTransform == null && controller != null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
            {
                cameraTransform = childCamera.transform;
            }
        }

        if (gripMask.value == 0)
        {
            int layer = LayerMask.NameToLayer("GripPoints");
            gripMask = layer >= 0 ? (1 << layer) : ~0;
        }

        refsResolved = controller != null && cameraTransform != null;
    }

    private void Update()
    {
        if (!refsResolved)
        {
            ResolveReferences();
            if (!refsResolved)
            {
                return;
            }
        }

        if (controller.IsDead)
        {
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Running)
        {
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        bool holdGrip = Input.GetMouseButton(0) || Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.LeftShift);

        if (!isGripping)
        {
            Regenerate(dt);

            if (holdGrip && stamina > 0.05f && TryFindGrip(out RaycastHit hit))
            {
                BeginGrip(hit);
            }

            return;
        }

        if (!holdGrip)
        {
            ReleaseGrip();
            return;
        }

        DrainStamina(dt);

        if (stamina <= 0f)
        {
            stamina = 0f;
            bool wasHanging = isHanging;
            ReleaseGrip();

            if (wasHanging && GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver("Хват ослаб — вы сорвались с поезда");
            }
        }
    }

    private void LateUpdate()
    {
        if (!isGripping || !isHanging || controller == null || controller.IsDead || gripCollider == null)
        {
            return;
        }

        controller.transform.position = ComputeHangRootPosition();
    }

    private void Regenerate(float dt)
    {
        if (stamina >= 1f || controller == null || !controller.IsGrounded)
        {
            return;
        }

        float regen = 0f;

        if (controller.IsCrouched)
        {
            regen = crouchedRegen;
        }
        else if (world != null && world.SpeedNormalized < calmSpeedThreshold && world.GustIntensity < calmGustThreshold)
        {
            regen = calmRegen;
        }

        stamina = Mathf.Clamp01(stamina + regen * dt);
    }

    private void DrainStamina(float dt)
    {
        float speedScale = world != null ? Mathf.Lerp(0.8f, 1.25f, world.SpeedNormalized) : 1f;
        float turn = world != null ? Mathf.Abs(world.TurnIntensity) : 0f;
        float gust = world != null ? world.GustIntensity : 0f;
        float drain;

        if (isHanging)
        {
            float swing = Mathf.Abs(Input.GetAxisRaw("Horizontal")) + Mathf.Abs(Input.GetAxisRaw("Vertical")) * 0.5f;
            drain = baseHangingDrain + swing * swingDrain + turn * turnDrain + gust * gustDrain;
        }
        else
        {
            drain = baseStandingGripDrain + turn * turnDrain * 0.6f + gust * gustDrain * 0.7f;
        }

        stamina = Mathf.Clamp01(stamina - drain * speedScale * dt);
    }

    private bool TryFindGrip(out RaycastHit hit)
    {
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (Physics.SphereCast(ray, gripCastRadius, out hit, gripDistance, gripMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && hit.collider.GetComponentInParent<GripPoint>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private void BeginGrip(RaycastHit hit)
    {
        Transform hitTransform = hit.collider.transform;
        Vector3 normal = hit.normal.sqrMagnitude > 0.001f ? hit.normal.normalized : -cameraTransform.forward;

        gripCollider = hitTransform;
        gripLocalPoint = gripCollider.InverseTransformPoint(hit.point);
        gripLocalNormal = gripCollider.InverseTransformDirection(normal).normalized;
        isGripping = true;
        isHanging = !controller.IsGrounded;

        if (isHanging)
        {
            controller.EnterHang(ComputeHangRootPosition());
        }
    }

    private Vector3 ComputeHangRootPosition()
    {
        Vector3 anchor = gripCollider.TransformPoint(gripLocalPoint);
        Vector3 normal = gripCollider.TransformDirection(gripLocalNormal).normalized;
        return anchor + normal * hangOffset - Vector3.up * controller.EyeHeight;
    }

    public void ReleaseGrip()
    {
        if (!isGripping)
        {
            return;
        }

        bool wasHanging = isHanging;
        Vector3 normal = gripCollider != null ? gripCollider.TransformDirection(gripLocalNormal).normalized : Vector3.right;
        isGripping = false;
        isHanging = false;
        gripCollider = null;

        if (wasHanging && controller != null)
        {
            Vector3 releaseVelocity = normal * 1.6f + Vector3.back * 1.2f;
            releaseVelocity.y = -0.8f;
            controller.ExitHang(controller.transform.position, releaseVelocity);
        }
    }

    public void ForceReleaseForGameOver()
    {
        if (isGripping)
        {
            ReleaseGrip();
        }
    }

    public void Refill()
    {
        stamina = 1f;
    }
}
