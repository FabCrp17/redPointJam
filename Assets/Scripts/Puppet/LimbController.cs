using UnityEngine;
using UnityEngine.InputSystem;

public class LimbController : MonoBehaviour
{
    [SerializeField] private Key activationKey = Key.Q;
    [SerializeField] private Transform restPoint;
    [SerializeField] private Transform targetPoint;
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float returnSpeed = 6f;

    public bool IsDisabled { get; private set; }

    private void Update()
    {
        bool isPressed = !IsDisabled && Keyboard.current[activationKey].isPressed;
        Transform destination = isPressed ? targetPoint : restPoint;
        float speed = isPressed ? moveSpeed : returnSpeed;

        transform.localPosition = Vector3.Lerp(transform.localPosition, destination.localPosition, speed * Time.deltaTime);
    }

    public void DisableLimb()
    {
        IsDisabled = true;
    }
}

