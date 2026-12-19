using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class LimbController : MonoBehaviour
{
    [SerializeField] private Key activationKey = Key.Q;
    [SerializeField] private PuppetRunner puppetRunner;
    [SerializeField] private Transform restPoint;
    [SerializeField] private Transform targetPoint;
    [SerializeField] private float pullForce = 90f;
    [SerializeField] private float returnForce = 60f;
    [SerializeField] private float damping = 10f;

    private Rigidbody body;

    public bool IsDisabled { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (IsDisabled)
        {
            return;
        }

        bool isPressed = Keyboard.current[activationKey].isPressed;
        Transform destination = isPressed ? targetPoint : restPoint;
        float strength = isPressed ? pullForce : returnForce;

        Vector3 displacement = destination.position - body.position;
        Vector3 relativeVelocity = body.linearVelocity - puppetRunner.Velocity;
        Vector3 springForce = displacement * strength - relativeVelocity * damping;

        body.AddForce(springForce, ForceMode.Acceleration);
    }

    public void DisableLimb()
    {
        IsDisabled = true;
    }
}
