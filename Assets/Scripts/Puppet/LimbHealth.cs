using UnityEngine;

[RequireComponent(typeof(LimbController))]
public class LimbHealth : MonoBehaviour
{
    [SerializeField] private float hitCooldown = 0.5f;

    private LimbController limbController;
    private float nextHitTime;

    private void Awake()
    {
        limbController = GetComponent<LimbController>();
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
        limbController.PuppetRunner.ApplyLimbHit();
    }
}

