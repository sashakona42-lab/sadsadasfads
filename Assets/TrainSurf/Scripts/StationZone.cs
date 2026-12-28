using UnityEngine;

public class StationZone : MonoBehaviour
{
    public Transform[] guards;
    public float range = 24f;
    public float fovDegrees = 95f;
    public float detectionTime = 0.9f;
    public float decayRate = 0.7f;
    public float crouchHideThreshold = 0.6f;

    private float alert;
    private float cooldown;
    private bool reported;
    private FirstPersonTrainController player;
    private GameManager gameManager;

    private void OnEnable()
    {
        alert = 0f;
        cooldown = 0f;
        reported = false;
        player = null;
        gameManager = null;
    }

    private void OnDisable()
    {
        alert = 0f;
        if (gameManager != null)
        {
            gameManager.SetPatrolAlert(0f);
        }
    }

    private void Update()
    {
        CacheReferences();

        if (player == null)
        {
            return;
        }

        if (gameManager != null && gameManager.State != GameState.Running)
        {
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        if (cooldown > 0f)
        {
            cooldown -= dt;
        }

        float visibility = ComputeVisibility();
        if (visibility > 0f)
        {
            alert += dt * Mathf.Lerp(0.65f, 1.35f, visibility) / Mathf.Max(0.05f, detectionTime);
        }
        else
        {
            alert -= dt * decayRate;
        }

        alert = Mathf.Clamp01(alert);

        if (gameManager != null)
        {
            gameManager.SetPatrolAlert(alert);
        }

        if (alert >= 1f && !reported && cooldown <= 0f)
        {
            reported = true;
            if (gameManager != null)
            {
                gameManager.TriggerGameOver("Вас заметил патруль на станции");
            }
        }
    }

    private void CacheReferences()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<FirstPersonTrainController>();
            }
        }

        if (gameManager == null)
        {
            gameManager = GameManager.Instance;
        }
    }

    private float ComputeVisibility()
    {
        if (guards == null || guards.Length == 0)
        {
            return 0f;
        }

        Vector3 eye = player.transform.position + Vector3.up * Mathf.Max(0.8f, player.EyeHeight * 0.9f);
        bool hiddenByCrouch = player.CrouchNormalized >= crouchHideThreshold;
        float best = 0f;

        for (int i = 0; i < guards.Length; i++)
        {
            Transform guard = guards[i];
            if (guard == null)
            {
                continue;
            }

            Vector3 toPlayer = eye - guard.position;
            float distance = toPlayer.magnitude;
            if (distance > range || distance < 0.01f)
            {
                continue;
            }

            Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
            if (flatToPlayer.sqrMagnitude < 0.0001f)
            {
                continue;
            }

            float angle = Vector3.Angle(guard.forward, flatToPlayer);
            if (angle > fovDegrees * 0.5f)
            {
                continue;
            }

            float visibility = 1f - Mathf.Clamp01(distance / range);

            if (hiddenByCrouch)
            {
                visibility *= 0.12f;
            }

            if (visibility > best)
            {
                best = visibility;
            }
        }

        return best;
    }
}
