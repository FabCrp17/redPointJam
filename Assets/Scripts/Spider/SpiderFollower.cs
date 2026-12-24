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

    [Header("Animator")]
    [SerializeField] private Animator _animator;
    [SerializeField] private float animatorSpeedMultiplier = 0.5f;

    private Vector3 neutralOffset;
    private float lateralOffset;
    private float networkHorizontalInput;
    private PuppetRunner puppetRunner;

    public void SetPuppet(Transform puppetTransform)
    {
        puppet = puppetTransform;
    }

    public void SetRunner(PuppetRunner runner)
    {
        puppetRunner = runner;
    }

    public void SetTrackedLimbs(Transform[] limbs)
    {
        trackedLimbs = limbs;
        neutralOffset = GetLimbsAverageOffset();
    }

    private void Start()
    {
        neutralOffset = GetLimbsAverageOffset();
    }

    private void LateUpdate()
    {
        if (puppet == null || trackedLimbs == null || trackedLimbs.Length == 0)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        float horizontalInput = puppetRunner != null && puppetRunner.IsNetworkSession
            ? (puppetRunner.IsNetworkAuthority ? networkHorizontalInput : 0f)
            : keyboard == null
                ? 0f
                : (keyboard.rightArrowKey.isPressed ? 1f : 0f)
                    - (keyboard.leftArrowKey.isPressed ? 1f : 0f);

        if (Time.deltaTime > 0f)
        {
            float newLateralOffset = Mathf.Clamp(
                lateralOffset + horizontalInput * lateralSpeed * Time.deltaTime,
                -maxLateralOffset,
                maxLateralOffset
            );

            float lateralMovement = newLateralOffset - lateralOffset;
            lateralOffset = newLateralOffset;

            if (puppetRunner != null)
            {
                puppetRunner.QueueLateralMovement(lateralMovement);
            }
        }

        Vector3 previousPosition = transform.position;

        Vector3 targetPosition = new Vector3(
            puppet.position.x + followOffset.x + (puppetRunner == null ? lateralOffset : 0f),
            ceilingHeight,
            puppet.position.z + followOffset.z
        );

        transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);

        float movementSpeed = Time.deltaTime > 0f
            ? Vector3.Distance(previousPosition, transform.position) / Time.deltaTime
            : 0f;
        float animationSpeed = puppetRunner != null
            ? puppetRunner.CurrentSpeed
            : movementSpeed;

        if (_animator != null)
        {
            _animator.speed = animationSpeed * animatorSpeedMultiplier;
        }

        Vector3 pull = GetLimbsAverageOffset() - neutralOffset;
        Quaternion targetRotation = Quaternion.Euler(
            pull.y * tiltAmount,
            pull.x * yawAmount,
            -pull.x * tiltAmount
        );

        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
    }

    public void SetNetworkHorizontalInput(float horizontalInput)
    {
        networkHorizontalInput = horizontalInput;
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