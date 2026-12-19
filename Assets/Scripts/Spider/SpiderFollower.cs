using UnityEngine;
using UnityEngine.InputSystem;

public class SpiderFollower : MonoBehaviour
{
    [SerializeField] private Transform puppet;
    [SerializeField] private Transform[] trackedLimbs;
    [SerializeField] private float ceilingHeight = 4.2f;
    [SerializeField] private Vector3 followOffset;
    [SerializeField] private float followSpeed = 10f;
    [SerializeField] private float lateralSpeed = 4f;
    [SerializeField] private float maxLateralOffset = 3f;
    [SerializeField] private float rotateSpeed = 8f;
    [SerializeField] private float tiltAmount = 25f;
    [SerializeField] private float yawAmount = 35f;

    private Vector3 neutralOffset;
    private float lateralOffset;

    private void Start()
    {
        neutralOffset = GetLimbsAverageOffset();
    }

    private void LateUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            float horizontalInput = (keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.leftArrowKey.isPressed ? 1f : 0f);
            lateralOffset = Mathf.Clamp(
                lateralOffset + horizontalInput * lateralSpeed * Time.deltaTime,
                -maxLateralOffset,
                maxLateralOffset
            );
        }

        Vector3 targetPosition = new Vector3(
            puppet.position.x + followOffset.x + lateralOffset,
            ceilingHeight,
            puppet.position.z + followOffset.z
        );

        transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);

        Vector3 pull = GetLimbsAverageOffset() - neutralOffset;
        Quaternion targetRotation = Quaternion.Euler(pull.y * tiltAmount, pull.x * yawAmount, -pull.x * tiltAmount);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
    }

    private Vector3 GetLimbsAverageOffset()
    {
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < trackedLimbs.Length; i++)
        {
            sum += trackedLimbs[i].position - puppet.position;
        }

        return sum / trackedLimbs.Length;
    }
}

