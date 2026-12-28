using UnityEngine;

public class OncomingTrainMover : MonoBehaviour
{
    public Vector3 startLocalPosition = new Vector3(-5.6f, 0.4f, 30f);
    public float endLocalZ = -40f;
    public float extraSpeed = 24f;

    private Renderer[] renderers;
    private Collider[] colliders;
    private HazardZone hazard;
    private bool passed;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        hazard = GetComponentInChildren<HazardZone>(true);
    }

    private void OnEnable()
    {
        ResetTrain();
    }

    public void ResetTrain()
    {
        transform.localPosition = startLocalPosition;
        transform.localRotation = Quaternion.identity;
        passed = false;
        SetVisible(true);

        if (hazard != null)
        {
            hazard.enabled = true;
        }
    }

    private void SetVisible(bool visible)
    {
        if (renderers != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = visible;
                }
            }
        }

        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = visible;
                }
            }
        }
    }

    private void Update()
    {
        if (passed)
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

        Vector3 position = transform.localPosition;
        position.z -= extraSpeed * dt;

        if (position.z <= endLocalZ)
        {
            position.z = endLocalZ;
            passed = true;
            SetVisible(false);

            if (hazard != null)
            {
                hazard.enabled = false;
            }
        }

        transform.localPosition = position;
    }
}
