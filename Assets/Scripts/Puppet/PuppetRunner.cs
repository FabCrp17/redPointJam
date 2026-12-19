using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PuppetRunner : MonoBehaviour
{
    private const int RequiredLimbCount = 4;

    [SerializeField] private float startSpeed = 5f;
    [SerializeField] private float maxSpeed = 12f;
    [SerializeField] private float acceleration = 0.2f;
    [SerializeField] private float speedLossPerHit = 1f;
    [SerializeField] private float minimumSpeed = 1f;
    [SerializeField] private float speedRestoreDelay = 2f;

    private readonly Dictionary<LimbHealth, int> limbObstacleContacts = new Dictionary<LimbHealth, int>();
    private Rigidbody body;
    private float speedRestoreTimer;

    public float CurrentSpeed { get; private set; }
    public Vector3 Velocity => Vector3.forward * CurrentSpeed;
    public bool IsDead { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Start()
    {
        CurrentSpeed = startSpeed;
    }

    private void FixedUpdate()
    {
        if (IsDead)
        {
            return;
        }

        if (speedRestoreTimer > 0f)
        {
            speedRestoreTimer -= Time.fixedDeltaTime;
            if (speedRestoreTimer <= 0f)
            {
                CurrentSpeed = maxSpeed;
            }
        }
        else
        {
            CurrentSpeed = Mathf.Min(CurrentSpeed + acceleration * Time.fixedDeltaTime, maxSpeed);
        }

        body.MovePosition(body.position + Velocity * Time.fixedDeltaTime);
    }

    public void ApplyLimbHit()
    {
        if (IsDead)
        {
            return;
        }

        CurrentSpeed = Mathf.Max(minimumSpeed, CurrentSpeed - speedLossPerHit);
        speedRestoreTimer = speedRestoreDelay;
    }

    public void RegisterLimbContact(LimbHealth limb)
    {
        if (limbObstacleContacts.TryGetValue(limb, out int obstacleContactCount))
        {
            limbObstacleContacts[limb] = obstacleContactCount + 1;
            return;
        }

        limbObstacleContacts.Add(limb, 1);
        if (limbObstacleContacts.Count >= RequiredLimbCount)
        {
            Die();
        }
    }

    public void UnregisterLimbContact(LimbHealth limb)
    {
        if (!limbObstacleContacts.TryGetValue(limb, out int obstacleContactCount))
        {
            return;
        }

        if (obstacleContactCount <= 1)
        {
            limbObstacleContacts.Remove(limb);
        }
        else
        {
            limbObstacleContacts[limb] = obstacleContactCount - 1;
        }
    }

    public void Die()
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        CurrentSpeed = 0f;
        Debug.Log("Puppet is dead.", this);
    }
}
