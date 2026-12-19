using UnityEngine;

public class LimbHealth : MonoBehaviour
{
    [SerializeField] private float hitCooldown = 0.5f;

    private PuppetRunner puppetRunner;
    private float nextHitTime;

    public PuppetRunner PuppetRunner => puppetRunner;

    private void Awake()
    {
        LimbController limbController = GetComponent<LimbController>();
        if (limbController != null)
        {
            puppetRunner = limbController.PuppetRunner;
        }
    }

    public void Initialize(PuppetRunner runner)
    {
        puppetRunner = runner;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryApplyHit(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryApplyHit(collision.collider);
    }

    private void TryApplyHit(Collider other)
    {
        if (Time.time < nextHitTime || other.GetComponentInParent<Obstacle>() == null)
        {
            return;
        }

        nextHitTime = Time.time + hitCooldown;
        if (puppetRunner != null)
        {
            puppetRunner.ApplyLimbHit();
        }
    }
}

