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
    private Rigidbody targetBody;
    private Vector3 targetPositionOffset;
    private bool networkInputPressed;

    public PuppetRunner PuppetRunner => puppetRunner;

    private void Awake()
    {
        body = targetBody != null ? targetBody : GetComponent<Rigidbody>();
    }

    public void ConfigureTarget(PuppetRunner runner, Rigidbody newTargetBody, Vector3 positionOffset)
    {
        puppetRunner = runner;
        targetBody = newTargetBody;
        targetPositionOffset = positionOffset;
        body = targetBody;
    }

    public bool IsActivationPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard[activationKey].isPressed;
    }

    public void SetNetworkInputPressed(bool isPressed)
    {
        networkInputPressed = isPressed;
    }

    private void FixedUpdate()
    {
        if (puppetRunner == null || puppetRunner.IsDead || body == null || body.isKinematic)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (!puppetRunner.IsNetworkSession && keyboard == null)
        {
            return;
        }

        bool isPressed = puppetRunner.IsNetworkSession
            ? networkInputPressed
            : keyboard[activationKey].isPressed;
        Transform destination = isPressed ? targetPoint : restPoint;
        float strength = isPressed ? pullForce : returnForce;

        Vector3 displacement = destination.position + targetPositionOffset - body.position;
        Vector3 relativeVelocity = body.linearVelocity - puppetRunner.Velocity;
        Vector3 springForce = displacement * strength - relativeVelocity * damping;

        body.AddForce(springForce, ForceMode.Acceleration);
    }
}
