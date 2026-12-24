using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class NetworkPuppetSync : NetworkBehaviour
{
    private readonly NetworkVariable<byte> activeInputMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<float> distanceTravelled = new(0f);
    private readonly NetworkVariable<float> currentSpeed = new(0f);
    private readonly NetworkVariable<bool> isDead = new(false);
    private readonly NetworkVariable<bool> isRunStarted = new(false);

    private readonly Dictionary<ulong, byte> clientInputMasks = new();
    private PuppetRunner puppetRunner;
    private LimbController[] limbControllers;
    private byte localAllowedInputMask;
    private byte lastSentInputMask;
    private float lastSentHorizontalInput;
    private SpiderFollower spiderFollower;

    public bool IsRunStarted => isRunStarted.Value;

    public override void OnNetworkSpawn()
    {
        puppetRunner = GetComponent<PuppetRunner>();
        limbControllers = puppetRunner.LimbControllers;
        spiderFollower = FindFirstObjectByType<SpiderFollower>();
        puppetRunner.SetNetworkSession(true, IsServer);
        Debug.Log($"Puppet network synchronization active. Server authority: {IsServer}.", this);
        activeInputMask.OnValueChanged += OnInputMaskChanged;
        distanceTravelled.OnValueChanged += OnStateChanged;
        currentSpeed.OnValueChanged += OnStateChanged;
        isDead.OnValueChanged += OnStateChanged;
        isRunStarted.OnValueChanged += OnRunStartedChanged;
        ApplyReplicatedState();
        OnInputMaskChanged(0, activeInputMask.Value);

        NetworkManager.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;

        if (IsServer)
        {
            clientInputMasks[NetworkManager.LocalClientId] = 0;
            RefreshControlAssignments();
            PublishRunnerState();
        }

        NetworkSessionController sessionController = FindFirstObjectByType<NetworkSessionController>();
        if (sessionController != null)
        {
            sessionController.OnPuppetNetworkSpawned(this);
        }

        ApplyRunStartedState(isRunStarted.Value);
    }

    public override void OnNetworkDespawn()
    {
        activeInputMask.OnValueChanged -= OnInputMaskChanged;
        distanceTravelled.OnValueChanged -= OnStateChanged;
        currentSpeed.OnValueChanged -= OnStateChanged;
        isDead.OnValueChanged -= OnStateChanged;
        isRunStarted.OnValueChanged -= OnRunStartedChanged;
        NetworkManager.OnClientConnectedCallback -= OnClientConnected;
        NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        puppetRunner.SetNetworkSession(false, true);
        Debug.Log("Puppet network synchronization stopped.", this);
    }

    private void Update()
    {
        if (!IsClient)
        {
            return;
        }

        byte inputMask = ReadLocalInputMask();
        float horizontalInput = ReadHorizontalInput();
        if (IsServer)
        {
            clientInputMasks[NetworkManager.LocalClientId] = inputMask;
            RefreshInputMask();
            PublishRunnerState();
            spiderFollower?.SetNetworkHorizontalInput(horizontalInput);
        }
        else
        {
            if (inputMask != lastSentInputMask)
            {
                lastSentInputMask = inputMask;
                SubmitInputServerRpc(inputMask);
            }

            if (!Mathf.Approximately(horizontalInput, lastSentHorizontalInput))
            {
                lastSentHorizontalInput = horizontalInput;
                SubmitHorizontalInputServerRpc(horizontalInput);
            }
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SubmitInputServerRpc(byte inputMask, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!NetworkManager.ConnectedClientsIds.Contains(clientId))
        {
            return;
        }

        clientInputMasks[clientId] = (byte)(inputMask & GetAllowedInputMask(clientId));
        RefreshInputMask();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SubmitHorizontalInputServerRpc(float horizontalInput, RpcParams rpcParams = default)
    {
        if (!NetworkManager.ConnectedClientsIds.Contains(rpcParams.Receive.SenderClientId))
        {
            return;
        }

        spiderFollower?.SetNetworkHorizontalInput(Mathf.Clamp(horizontalInput, -1f, 1f));
    }

    private float ReadHorizontalInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return 0f;
        }

        return (keyboard.rightArrowKey.isPressed ? 1f : 0f)
            - (keyboard.leftArrowKey.isPressed ? 1f : 0f);
    }

    private void OnInputMaskChanged(byte previousValue, byte newValue)
    {
        for (int i = 0; i < limbControllers.Length; i++)
        {
            limbControllers[i].SetNetworkInputPressed((newValue & (1 << i)) != 0);
        }
    }

    private void OnStateChanged<T>(T previousValue, T newValue)
    {
        ApplyReplicatedState();
    }

    private void OnRunStartedChanged(bool previousValue, bool newValue)
    {
        ApplyRunStartedState(newValue);
    }

    private void ApplyRunStartedState(bool started)
    {
        if (!started)
        {
            return;
        }

        GameManager gameManager = GameManager.instance;
        if (gameManager == null)
        {
            Debug.LogError("Cannot start the networked run because GameManager is missing from the scene.", this);
            return;
        }

        gameManager.BeginRun();
        GameUIController gameUI = FindFirstObjectByType<GameUIController>();
        if (gameUI != null)
        {
            gameUI.StartGame();
        }
    }

    public void StartRunOnServer()
    {
        if (!IsServer || isRunStarted.Value)
        {
            return;
        }

        GameManager gameManager = GameManager.instance;
        if (gameManager == null)
        {
            Debug.LogError("Cannot start the networked run because GameManager is missing from the scene.", this);
            return;
        }

        puppetRunner.PrepareForRun();
        gameManager.BeginRun();
        PublishRunnerState();
        isRunStarted.Value = true;
        ApplyRunStartedState(true);
        Debug.Log("Networked run started by the host.", this);
    }

    private void ApplyReplicatedState()
    {
        if (IsServer)
        {
            return;
        }

        puppetRunner.ApplyNetworkState(distanceTravelled.Value, currentSpeed.Value, isDead.Value);
    }

    private byte ReadLocalInputMask()
    {
        byte inputMask = 0;
        for (int i = 0; i < limbControllers.Length; i++)
        {
            if ((localAllowedInputMask & (1 << i)) != 0 && limbControllers[i].IsActivationPressed())
            {
                inputMask |= (byte)(1 << i);
            }
        }

        return inputMask;
    }

    private byte GetAllowedInputMask(ulong clientId)
    {
        IReadOnlyList<ulong> clients = NetworkManager.ConnectedClientsIds;
        int clientSlot = -1;
        for (int i = 0; i < clients.Count; i++)
        {
            if (clients[i] == clientId)
            {
                clientSlot = i;
                break;
            }
        }

        if (clientSlot < 0)
        {
            return 0;
        }

        byte mask = 0;
        for (int limbIndex = 0; limbIndex < limbControllers.Length; limbIndex++)
        {
            int assignedSlot = limbIndex * clients.Count / limbControllers.Length;
            if (assignedSlot == clientSlot)
            {
                mask |= (byte)(1 << limbIndex);
            }
        }

        return mask;
    }

    [ClientRpc]
    private void SetInputAssignmentClientRpc(byte inputMask, ClientRpcParams rpcParams = default)
    {
        localAllowedInputMask = inputMask;
        lastSentInputMask = byte.MaxValue;
    }

    private void RefreshControlAssignments()
    {
        foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
        {
            byte inputMask = GetAllowedInputMask(clientId);
            if (clientId == NetworkManager.LocalClientId)
            {
                localAllowedInputMask = inputMask;
            }
            else
            {
                SetInputAssignmentClientRpc(
                    inputMask,
                    new ClientRpcParams
                    {
                        Send = new ClientRpcSendParams { TargetClientIds = new[] { clientId } }
                    });
            }
        }

        RefreshInputMask();
    }

    private void RefreshInputMask()
    {
        byte combinedMask = 0;
        foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
        {
            if (clientInputMasks.TryGetValue(clientId, out byte clientMask))
            {
                combinedMask |= (byte)(clientMask & GetAllowedInputMask(clientId));
            }
        }

        activeInputMask.Value = combinedMask;
    }

    private void PublishRunnerState()
    {
        distanceTravelled.Value = puppetRunner.DistanceTravelled;
        currentSpeed.Value = puppetRunner.CurrentSpeed;
        isDead.Value = puppetRunner.IsDead;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (IsServer)
        {
            clientInputMasks[clientId] = 0;
            RefreshControlAssignments();
        }

        if (clientId == NetworkManager.LocalClientId)
        {
            lastSentInputMask = byte.MaxValue;
            lastSentHorizontalInput = float.NaN;
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (IsServer)
        {
            clientInputMasks.Remove(clientId);
            RefreshControlAssignments();
        }
    }
}
