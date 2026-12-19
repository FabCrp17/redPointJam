using UnityEngine;

[RequireComponent(typeof(LimbController))]
public class LimbHealth : MonoBehaviour
{
    [SerializeField] private int maxHits = 4;
    [SerializeField] private float hitCooldown = 0.5f;

    private LimbController limbController;
    private int hitsRemaining;
    private float nextHitTime;

    public int HitsRemaining => hitsRemaining;
    public float Integrity => (float)hitsRemaining / maxHits;
    public bool IsDisabled => hitsRemaining <= 0;

    private void Awake()
    {
        limbController = GetComponent<LimbController>();
        hitsRemaining = maxHits;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryTakeHit(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryTakeHit(collision.gameObject);
    }

    private void TryTakeHit(GameObject other)
    {
        if (IsDisabled || Time.time < nextHitTime)
        {
            return;
        }

        if (!other.TryGetComponent<Obstacle>(out _))
        {
            return;
        }

        nextHitTime = Time.time + hitCooldown;
        hitsRemaining--;
        Debug.Log($"{name} hit! Integrity: {Integrity * 100f:0}%", this);

        if (IsDisabled)
        {
            limbController.DisableLimb();
            Debug.Log($"{name} is disabled!", this);
        }
    }
}

