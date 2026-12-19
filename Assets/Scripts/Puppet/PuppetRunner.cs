using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PuppetRunner : MonoBehaviour
{
    [SerializeField] private float startSpeed = 5f;
    [SerializeField] private float maxSpeed = 12f;
    [SerializeField] private float acceleration = 0.2f;

    private Rigidbody body;

    public float CurrentSpeed { get; private set; }
    public Vector3 Velocity => Vector3.forward * CurrentSpeed;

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
        CurrentSpeed = Mathf.Min(CurrentSpeed + acceleration * Time.fixedDeltaTime, maxSpeed);
        body.MovePosition(body.position + Velocity * Time.fixedDeltaTime);
    }
}
