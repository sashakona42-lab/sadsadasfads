using System.Collections.Generic;
using UnityEngine;

public class HazardZone : MonoBehaviour
{
    public static readonly List<HazardZone> Active = new List<HazardZone>();

    public HazardType type;
    public string displayName = "ОПАСНОСТЬ";
    public BoxCollider zoneCollider;
    public float warningDistance = 65f;
    public ParticleSystem sparks;
    public AudioSource audioSource;

    private bool warningActive;
    private float warningCooldown;
    private FirstPersonTrainController player;
    private GameManager gameManager;

    public bool IsWarningActive { get { return warningActive; } }

    private void Awake()
    {
        if (zoneCollider == null)
        {
            zoneCollider = GetComponent<BoxCollider>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        if (!Active.Contains(this))
        {
            Active.Add(this);
        }

        warningActive = false;
        warningCooldown = 0.5f;
        player = null;
        gameManager = null;
    }

    private void OnDisable()
    {
        Active.Remove(this);
        SetWarning(false);
    }

    private void Update()
    {
        CacheReferences();

        if (player == null || zoneCollider == null)
        {
            return;
        }

        if (gameManager != null && gameManager.State != GameState.Running)
        {
            SetWarning(false);
            return;
        }

        float dt = Time.deltaTime;
        warningCooldown = Mathf.Max(0f, warningCooldown - dt);

        float ahead = transform.position.z - player.transform.position.z;
        bool shouldWarn = ahead > -4f && ahead < warningDistance;
        SetWarning(shouldWarn);

        if (!player.IsDead && player.IsControlEnabled && zoneCollider.bounds.Intersects(player.ControllerBounds))
        {
            TriggerHit();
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

    private void SetWarning(bool active)
    {
        if (active == warningActive)
        {
            return;
        }

        warningActive = active;

        if (sparks != null)
        {
            if (active && type == HazardType.Wire)
            {
                sparks.Play();
            }
            else if (!active)
            {
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        if (active && warningCooldown <= 0f)
        {
            warningCooldown = 0.8f;
            PlayWarningSound();
        }
    }

    private void PlayWarningSound()
    {
        if (audioSource == null)
        {
            return;
        }

        AudioClip clip;
        switch (type)
        {
            case HazardType.Wire:
                clip = ProceduralAudio.Zap;
                break;
            case HazardType.OncomingTrain:
                clip = ProceduralAudio.Horn;
                break;
            default:
                clip = ProceduralAudio.Beep;
                break;
        }

        audioSource.PlayOneShot(clip, 1f);
    }

    private void TriggerHit()
    {
        if (gameManager == null)
        {
            return;
        }

        string reason;
        switch (type)
        {
            case HazardType.LowBridge:
                reason = "Не успели пригнуться — удар о низкий мост";
                break;
            case HazardType.Tunnel:
                reason = "Портал тоннеля: не хватило приседания";
                break;
            case HazardType.Wire:
                reason = "Поражение электрическим током контактной сети";
                break;
            default:
                reason = "Сбиты встречным поездом";
                break;
        }

        gameManager.TriggerGameOver(reason);
    }
}
