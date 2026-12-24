using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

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
    [SerializeField] private Vector3 frontCameraLocalPosition = new Vector3(0f, 1.8f, 6f);
    [SerializeField] private Vector3 frontCameraLocalRotation = new Vector3(8f, 180f, 0f);
    public float BaseSpeed { get; private set; }

    private readonly Dictionary<LimbHealth, int> limbObstacleContacts = new Dictionary<LimbHealth, int>();
    private Rigidbody body;
    private Rigidbody ragdollBody;
    private Rigidbody[] ragdollBodies;
    private float speedRestoreTimer;
    private float pendingLateralMovement;
    private Camera gameplayCamera;
    private Vector3 defaultCameraLocalPosition;
    private Quaternion defaultCameraLocalRotation;
    private bool isFrontCameraActive;
    private bool networkSessionActive;
    private bool networkServerAuthority;
    private NetworkPuppetSync networkPuppetSync;

    [Header("Ragdoll References")]
    [SerializeField] private Transform ragdollRoot;
    [SerializeField] private Transform oldLimbsRoot;

    [Header("Limb Rigidbody Targets")]
    [SerializeField] private Rigidbody leftHand;
    [SerializeField] private Rigidbody rightHand;
    [SerializeField] private Rigidbody leftFoot;
    [SerializeField] private Rigidbody rightFoot;

    public float CurrentSpeed { get; private set; }
    public float DistanceTravelled { get; private set; }
    public Vector3 Velocity => Vector3.forward * CurrentSpeed;
    public bool IsDead { get; private set; }
    public LimbController[] LimbControllers { get; private set; }
    public bool IsNetworkSession => networkSessionActive;
    public bool IsNetworkAuthority => !networkSessionActive || networkServerAuthority;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        networkPuppetSync = GetComponent<NetworkPuppetSync>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        ConfigureCamera();
        ConfigureRagdoll();
    }

    private void Start()
    {
        CurrentSpeed = startSpeed;
        BaseSpeed = startSpeed;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame)
        {
            isFrontCameraActive = !isFrontCameraActive;
        }
    }

    private void LateUpdate()
    {
        if (gameplayCamera == null)
        {
            return;
        }

        Transform cameraTransform = gameplayCamera.transform;
        cameraTransform.localPosition = isFrontCameraActive
            ? frontCameraLocalPosition
            : defaultCameraLocalPosition;
        cameraTransform.localRotation = isFrontCameraActive
            ? Quaternion.Euler(frontCameraLocalRotation)
            : defaultCameraLocalRotation;
    }

    private void FixedUpdate()
    {
        if (networkPuppetSync != null && networkPuppetSync.IsSpawned)
        {
            if (!networkPuppetSync.IsServer || !networkPuppetSync.IsRunStarted)
            {
                return;
            }

            if (GameManager.instance == null)
            {
                Debug.LogError("The networked run started, but GameManager is missing.", this);
                return;
            }

            if (!IsDead && (!GameManager.instance.IsRunActive || Time.timeScale <= 0f))
            {
                Debug.LogWarning("Restoring the active networked run after a stale local pause state.", this);
                GameManager.instance.BeginRun();
            }
        }
        else if (networkSessionActive || GameManager.instance == null ||
                 !GameManager.instance.IsRunActive)
        {
            return;
        }

        if (IsDead)
        {
            return;
        }

        BaseSpeed = Mathf.Min(BaseSpeed + acceleration * Time.fixedDeltaTime, maxSpeed);

        if (speedRestoreTimer > 0f)
        {
            speedRestoreTimer -= Time.fixedDeltaTime;
        }
        else
        {
            CurrentSpeed = Mathf.Min(CurrentSpeed + acceleration * Time.fixedDeltaTime, maxSpeed);
        }

        DistanceTravelled += CurrentSpeed * Time.fixedDeltaTime;
        Vector3 movement = Velocity * Time.fixedDeltaTime + Vector3.right * pendingLateralMovement;
        pendingLateralMovement = 0f;
        body.MovePosition(body.position + movement);

        if (ragdollBody != null)
        {
            ragdollBody.MovePosition(ragdollBody.position + movement);
        }
    }

    public void QueueLateralMovement(float distance)
    {
        if (!IsDead && IsNetworkAuthority)
        {
            pendingLateralMovement += distance;
        }
    }

    public void PrepareForRun()
    {
        if (networkSessionActive && !networkServerAuthority)
        {
            return;
        }

        IsDead = false;
        CurrentSpeed = startSpeed;
        BaseSpeed = startSpeed;
        DistanceTravelled = 0f;
        speedRestoreTimer = 0f;
        pendingLateralMovement = 0f;
        limbObstacleContacts.Clear();
    }

    public void ApplyLimbHit()
    {
        if ((networkSessionActive && !networkServerAuthority) || IsDead)
        {
            return;
        }

        CurrentSpeed = Mathf.Max(minimumSpeed, CurrentSpeed - speedLossPerHit);
        speedRestoreTimer = speedRestoreDelay;
    }

    public void RegisterLimbContact(LimbHealth limb)
    {
        if (networkSessionActive && !networkServerAuthority)
        {
            return;
        }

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
        if ((networkSessionActive && !networkServerAuthority) || IsDead)
        {
            return;
        }

        IsDead = true;
        CurrentSpeed = 0f;
        if (ragdollBodies != null)
        {
            foreach (Rigidbody ragdollPart in ragdollBodies)
            {
                ragdollPart.isKinematic = false;
                ragdollPart.useGravity = true;
            }
        }

        Debug.Log("Puppet is dead.", this);
        if (GameManager.instance != null)
        {
            GameManager.instance.GameOver();
        }
        else
        {
            Debug.LogError("Puppet died, but GameManager is missing; the game-over screen cannot be shown.", this);
        }
    }

    private void ConfigureCamera()
    {
        gameplayCamera = Camera.main;
        if (gameplayCamera == null)
        {
            Debug.LogWarning("Main Camera was not found; camera toggle is unavailable.", this);
            return;
        }

        defaultCameraLocalPosition = gameplayCamera.transform.localPosition;
        defaultCameraLocalRotation = gameplayCamera.transform.localRotation;
    }

    private void ConfigureRagdoll()
    {
        if (ragdollRoot == null || oldLimbsRoot == null)
        {
            Debug.LogError("Ragdoll Root or Old Limbs Root is not assigned.", this);
            return;
        }

        CharacterJoint[] ragdollJoints = ragdollRoot.GetComponentsInChildren<CharacterJoint>(true);
        Rigidbody[] allBodies = ragdollRoot.GetComponentsInChildren<Rigidbody>(true);

        ragdollBodies = GetBodiesConnectedByJoints(ragdollJoints);
        ragdollBody = FindCentralRigidbody(allBodies, ragdollJoints);

        if (ragdollBody == null || ragdollBodies.Length == 0)
        {
            Debug.LogError("Could not find a valid ragdoll Rigidbody setup.", ragdollRoot);
            return;
        }

        string[] limbNames = { "LeftArm", "RightArm", "LeftLeg", "RightLeg" };

        Rigidbody[] limbBodies =
        {
        leftHand,
        rightHand,
        leftFoot,
        rightFoot
    };

        Transform[] trackedLimbs = new Transform[4];
        LimbController[] controllers = new LimbController[4];

        for (int i = 0; i < limbNames.Length; i++)
        {
            Transform oldLimb = oldLimbsRoot.Find(limbNames[i]);

            controllers[i] = oldLimb != null
                ? oldLimb.GetComponent<LimbController>()
                : null;

            if (oldLimb == null || controllers[i] == null || limbBodies[i] == null)
            {
                Debug.LogError($"Missing reference for {limbNames[i]}.", this);
                ragdollBodies = null;
                return;
            }

            if (!limbBodies[i].transform.IsChildOf(ragdollRoot))
            {
                Debug.LogError($"{limbNames[i]} Rigidbody is not inside the assigned Ragdoll Root.", limbBodies[i]);
                ragdollBodies = null;
                return;
            }

            trackedLimbs[i] = limbBodies[i].transform;
        }

        LimbControllers = controllers;
        ragdollRoot.position += transform.position - ragdollBody.position;

        foreach (Rigidbody ragdollPart in ragdollBodies)
        {
            //ragdollPart.useGravity = false;
            //ragdollPart.isKinematic = ragdollPart == ragdollBody;
        }

        ragdollBody.interpolation = RigidbodyInterpolation.Interpolate;

        for (int i = 0; i < limbNames.Length; i++)
        {
            Transform oldLimb = oldLimbsRoot.Find(limbNames[i]);

            Vector3 positionOffset = limbBodies[i].position - oldLimb.position;

            controllers[i].ConfigureTarget(this, limbBodies[i], positionOffset);

            Rigidbody oldBody = oldLimb.GetComponent<Rigidbody>();
            if (oldBody != null)
            {
                oldBody.isKinematic = true;
                oldBody.useGravity = false;
            }

            LimbHealth limbHealth = limbBodies[i].GetComponent<LimbHealth>();
            if (limbHealth == null)
            {
                limbHealth = limbBodies[i].gameObject.AddComponent<LimbHealth>();
            }

            limbHealth.Initialize(this);

            foreach (Collider oldCollider in oldLimb.GetComponentsInChildren<Collider>(true))
            {
                oldCollider.enabled = false;
            }

            foreach (Renderer oldRenderer in oldLimb.GetComponentsInChildren<Renderer>(true))
            {
                oldRenderer.enabled = false;
            }

            LimbHealth oldHealth = oldLimb.GetComponent<LimbHealth>();
            if (oldHealth != null)
            {
                oldHealth.enabled = false;
            }
        }

        Transform oldVisuals = transform.Find("Visuals");
        if (oldVisuals != null)
        {
            foreach (Renderer oldRenderer in oldVisuals.GetComponentsInChildren<Renderer>(true))
            {
                oldRenderer.enabled = false;
            }
        }

        SpiderFollower spider = FindObjectOfType<SpiderFollower>();
        if (spider != null)
        {
            spider.SetPuppet(ragdollBody.transform);
            spider.SetRunner(this);
            spider.SetTrackedLimbs(trackedLimbs);
        }

        foreach (WebThread thread in FindObjectsOfType<WebThread>())
        {
            for (int i = 0; i < limbNames.Length; i++)
            {
                if (thread.name == $"Thread_{limbNames[i]}")
                {
                    thread.SetEndPoint(trackedLimbs[i]);
                    break;
                }
            }
        }

        ConfigureNetworkSync();
        Debug.Log("Ragdoll connected to runner and limb controls.", ragdollRoot);
    }

    private void ConfigureNetworkSync()
    {
        if (GetComponent<NetworkObject>() == null)
        {
            Debug.LogError("Puppet requires a NetworkObject to synchronize its movement.", this);
            return;
        }

        if (GetComponent<NetworkTransform>() == null)
        {
            gameObject.AddComponent<NetworkTransform>();
        }

        foreach (Rigidbody ragdollPart in ragdollBodies)
        {
            if (ragdollPart.GetComponent<NetworkTransform>() == null)
            {
                ragdollPart.gameObject.AddComponent<NetworkTransform>();
            }

            if (ragdollPart.GetComponent<NetworkRigidbody>() == null)
            {
                ragdollPart.gameObject.AddComponent<NetworkRigidbody>();
            }
        }
    }

    public void SetNetworkSession(bool active, bool isServer)
    {
        networkSessionActive = active;
        networkServerAuthority = isServer;
    }

    public void ApplyNetworkState(float distanceTravelled, float currentSpeed, bool isDead)
    {
        DistanceTravelled = distanceTravelled;
        CurrentSpeed = currentSpeed;
        IsDead = isDead;
    }

    private static Rigidbody[] GetBodiesConnectedByJoints(CharacterJoint[] joints)
    {
        HashSet<Rigidbody> bodies = new HashSet<Rigidbody>();
        foreach (CharacterJoint joint in joints)
        {
            Rigidbody jointBody = joint.GetComponent<Rigidbody>();
            if (jointBody != null)
            {
                bodies.Add(jointBody);
            }
            if (joint.connectedBody != null)
            {
                bodies.Add(joint.connectedBody);
            }
        }

        Rigidbody[] result = new Rigidbody[bodies.Count];
        bodies.CopyTo(result);
        return result;
    }

    private static Rigidbody FindCentralRigidbody(Rigidbody[] bodies, CharacterJoint[] joints)
    {
        Rigidbody centralBody = null;
        int highestJointCount = 0;

        foreach (Rigidbody candidate in bodies)
        {
            int jointCount = 0;
            foreach (CharacterJoint joint in joints)
            {
                if (joint.connectedBody == candidate || joint.GetComponent<Rigidbody>() == candidate)
                {
                    jointCount++;
                }
            }

            if (jointCount > highestJointCount)
            {
                centralBody = candidate;
                highestJointCount = jointCount;
            }
        }

        return centralBody;
    }

    

    
}
