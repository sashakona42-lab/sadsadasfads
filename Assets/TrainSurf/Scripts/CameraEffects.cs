using UnityEngine;

public class CameraEffects : MonoBehaviour
{
    [Header("Ссылки")]
    public Camera targetCamera;
    public FirstPersonTrainController controller;
    public WorldScroller world;

    [Header("FOV")]
    public float baseFov = 72f;
    public float speedFovBonus = 10f;
    public float fovSmooth = 3f;

    [Header("Тряска")]
    public float maxShakeAmplitude = 0.055f;
    public float maxShakeAngle = 0.35f;
    public float shakeFrequency = 14f;
    public float railJointSpacing = 16f;

    [Header("Крен в повороте")]
    public float maxRoll = 4f;
    public float rollSmooth = 3.5f;

    private Vector3 baseLocalPosition;
    private Quaternion baseLocalRotation;
    private float currentFov;
    private float currentRoll;
    private float impactPulse;
    private float lastDistance;
    private float lastClackDistance;
    private float shakeSeed;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        if (controller == null)
        {
            controller = GetComponentInParent<FirstPersonTrainController>();
        }

        if (world == null)
        {
            world = FindObjectOfType<WorldScroller>();
        }

        baseLocalPosition = transform.localPosition;
        baseLocalRotation = transform.localRotation;
        currentFov = baseFov;
        shakeSeed = transform.position.x * 0.13f + transform.position.z * 0.07f + 3.17f;
    }

    private void LateUpdate()
    {
        if (targetCamera == null || controller == null || controller.IsDead)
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

        if (world == null)
        {
            world = FindObjectOfType<WorldScroller>();
        }

        float speedNorm = world != null ? world.SpeedNormalized : 0f;
        float gust = world != null ? world.GustIntensity : 0f;

        UpdateRailClacks(speedNorm);
        impactPulse = Mathf.MoveTowards(impactPulse, 0f, dt * 2.8f);

        float targetFov = baseFov + speedFovBonus * Mathf.Clamp01(speedNorm * (1f + 0.25f * gust));
        currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-fovSmooth * dt));
        targetCamera.fieldOfView = currentFov;

        float targetRoll = world != null ? -world.TurnIntensity * maxRoll * (0.45f + 0.55f * speedNorm) : 0f;
        currentRoll = Mathf.Lerp(currentRoll, targetRoll, 1f - Mathf.Exp(-rollSmooth * dt));

        float time = Time.time * (shakeFrequency + 6f * speedNorm);
        float nx = Mathf.PerlinNoise(time, shakeSeed) * 2f - 1f;
        float ny = Mathf.PerlinNoise(shakeSeed + 5.3f, time * 1.13f) * 2f - 1f;
        float nz = Mathf.PerlinNoise(time * 0.77f, shakeSeed + 9.1f) * 2f - 1f;

        float amplitude = speedNorm * (1f + 0.6f * gust) + impactPulse;
        Vector3 offset = new Vector3(nx, ny, 0f) * (maxShakeAmplitude * amplitude);
        transform.localPosition = Vector3.Lerp(transform.localPosition, baseLocalPosition + offset, 1f - Mathf.Exp(-18f * dt));

        float pitchShake = ny * maxShakeAngle * amplitude;
        float yawShake = nx * maxShakeAngle * amplitude;
        float rollShake = nz * maxShakeAngle * 0.8f * amplitude;
        transform.localRotation = baseLocalRotation * Quaternion.Euler(pitchShake, yawShake, currentRoll + rollShake);
    }

    private void UpdateRailClacks(float speedNorm)
    {
        if (world == null)
        {
            return;
        }

        float distance = world.DistanceMeters;
        if (lastDistance <= 0f)
        {
            lastDistance = distance;
            lastClackDistance = distance;
            return;
        }

        lastDistance = distance;

        if (distance - lastClackDistance >= railJointSpacing)
        {
            lastClackDistance = distance;
            impactPulse = Mathf.Min(1.2f, impactPulse + 0.55f);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PlayRailClack(Mathf.Lerp(0.35f, 0.75f, speedNorm));
            }
        }
    }

    public void AddLandingImpact(float strength)
    {
        impactPulse = Mathf.Min(1.3f, impactPulse + 0.35f + Mathf.Clamp01(strength) * 0.45f);
    }
}
