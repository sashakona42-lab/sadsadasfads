using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Running = 0,
    Paused = 1,
    GameOver = 2
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Ссылки сцены")]
    public WorldScroller world;
    public FirstPersonTrainController player;
    public GripSystem grip;
    public CameraEffects cameraEffects;
    public UIManager ui;

    [Header("Правила")]
    public float fallKillY = 2.2f;

    private AudioSource windSource;
    private AudioSource clackSource;
    private float patrolAlert;

    public GameState State { get; private set; }
    public WorldScroller World { get { return world; } }
    public float PatrolAlert { get { return patrolAlert; } }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        State = GameState.Running;
        Time.timeScale = 1f;
        LockCursor();
        TrainSurfSettings.EnsureLoaded();

        if (world == null)
        {
            world = FindObjectOfType<WorldScroller>();
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<FirstPersonTrainController>();
            }
        }

        if (player != null)
        {
            if (grip == null)
            {
                grip = player.GetComponent<GripSystem>();
            }

            if (cameraEffects == null)
            {
                cameraEffects = player.GetComponentInChildren<CameraEffects>();
            }
        }

        if (ui == null)
        {
            ui = FindObjectOfType<UIManager>();
        }

        if (ui != null)
        {
            ui.Bind(this);
        }

        int playerLayer = LayerMask.NameToLayer("Player");
        int gripLayer = LayerMask.NameToLayer("GripPoints");
        if (playerLayer >= 0 && gripLayer >= 0)
        {
            Physics.IgnoreLayerCollision(playerLayer, gripLayer, true);
        }

        SetupAudio();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void SetupAudio()
    {
        GameObject audioObject = new GameObject("TrainSurf Audio");
        audioObject.transform.SetParent(transform, false);

        windSource = audioObject.AddComponent<AudioSource>();
        windSource.clip = ProceduralAudio.Wind;
        windSource.loop = true;
        windSource.playOnAwake = false;
        windSource.spatialBlend = 0f;
        windSource.volume = 0.08f;
        windSource.priority = 64;
        windSource.Play();

        clackSource = audioObject.AddComponent<AudioSource>();
        clackSource.playOnAwake = false;
        clackSource.spatialBlend = 0f;
        clackSource.priority = 80;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscape();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
            return;
        }

        if (State == GameState.Running)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                LockCursor();
            }

            if (player != null && player.IsControlEnabled && player.transform.position.y < fallKillY)
            {
                TriggerGameOver("Вы сорвались с поезда");
            }

            UpdateAudio(Time.deltaTime);
        }
    }

    private void HandleEscape()
    {
        if (State == GameState.Paused)
        {
            if (ui != null && ui.IsSettingsOpen)
            {
                ui.CloseSettings();
                return;
            }

            Resume();
            return;
        }

        if (State == GameState.Running)
        {
            Pause();
        }
    }

    private void UpdateAudio(float dt)
    {
        if (windSource == null || world == null || dt <= 0f)
        {
            return;
        }

        float speedNorm = world.SpeedNormalized;
        float gust = world.GustIntensity;
        float targetVolume = Mathf.Lerp(0.04f, 0.4f, speedNorm) + 0.18f * gust;
        windSource.volume = Mathf.MoveTowards(windSource.volume, Mathf.Clamp01(targetVolume), dt * 0.8f);
        windSource.pitch = Mathf.Lerp(0.85f, 1.25f, speedNorm) + gust * 0.15f;
    }

    public void SetPatrolAlert(float value)
    {
        patrolAlert = Mathf.Clamp01(value);
    }

    public void PlayRailClack(float volume)
    {
        if (clackSource != null)
        {
            clackSource.PlayOneShot(ProceduralAudio.Clack, Mathf.Clamp01(volume));
        }
    }

    public void Pause()
    {
        if (State != GameState.Running)
        {
            return;
        }

        State = GameState.Paused;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetGameplayEnabled(false);

        if (windSource != null)
        {
            windSource.Pause();
        }

        if (ui != null)
        {
            ui.ShowPause(true);
        }
    }

    public void Resume()
    {
        if (State != GameState.Paused)
        {
            return;
        }

        State = GameState.Running;
        Time.timeScale = 1f;
        LockCursor();
        SetGameplayEnabled(true);

        if (windSource != null)
        {
            windSource.UnPause();
        }

        if (ui != null)
        {
            ui.ShowPause(false);
        }
    }

    private void SetGameplayEnabled(bool enabled)
    {
        if (world != null)
        {
            world.enabled = enabled;
        }

        if (player != null)
        {
            player.enabled = enabled;
        }

        if (grip != null)
        {
            grip.enabled = enabled;
        }

        if (cameraEffects != null)
        {
            cameraEffects.enabled = enabled;
        }
    }

    public void TriggerGameOver(string reason)
    {
        if (State == GameState.GameOver)
        {
            return;
        }

        if (State == GameState.Paused)
        {
            Time.timeScale = 1f;
            SetGameplayEnabled(true);
            if (windSource != null)
            {
                windSource.UnPause();
            }
        }

        State = GameState.GameOver;
        Time.timeScale = 1f;

        if (grip != null)
        {
            grip.ForceReleaseForGameOver();
        }

        if (world != null)
        {
            world.SetFrozen(true);
        }

        if (player != null)
        {
            float side = player.transform.position.x >= 0f ? 1f : -1f;
            float backwardSpeed = world != null ? Mathf.Min(world.CurrentSpeed * 0.3f, 9f) : 4f;
            Vector3 deathVelocity = Vector3.back * backwardSpeed + player.transform.right * (side * 1.7f) + Vector3.up * 1.5f;
            player.BeginDeathFall(deathVelocity);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (ui != null)
        {
            ui.ShowGameOver(true, reason);
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(activeScene.name);
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
