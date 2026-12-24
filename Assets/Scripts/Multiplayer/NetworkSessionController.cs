using System.Net;
using System.Net.Sockets;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class NetworkSessionController : MonoBehaviour
{
    [SerializeField] private TMP_InputField serverAddressInput;
    [SerializeField] private TMP_Text connectionStatusText;
    [SerializeField] private string hostAddress = "127.0.0.1";
    [SerializeField] private int port = 7777;

    private NetworkManager networkManager;
    private UnityTransport transport;

    private void Awake()
    {
        transport = GetComponent<UnityTransport>();
        if (transport == null)
        {
            transport = gameObject.AddComponent<UnityTransport>();
        }

        networkManager = GetComponent<NetworkManager>();
        if (networkManager == null)
        {
            networkManager = gameObject.AddComponent<NetworkManager>();
        }

        if (networkManager.NetworkConfig == null)
        {
            networkManager.NetworkConfig = new NetworkConfig();
        }

        networkManager.NetworkConfig.NetworkTransport = transport;
    }

    private void OnEnable()
    {
        networkManager.OnClientConnectedCallback += OnClientConnected;
        networkManager.OnClientDisconnectCallback += OnClientDisconnected;
    }

    private void OnDisable()
    {
        networkManager.OnClientConnectedCallback -= OnClientConnected;
        networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
    }

    public void StartHost()
    {
        if (networkManager.IsListening)
        {
            SetStatus("Already connected to a session.");
            return;
        }

        if (!TryGetPort(out ushort sessionPort))
        {
            return;
        }

        transport.SetConnectionData("127.0.0.1", sessionPort, "0.0.0.0");
        if (!networkManager.StartHost())
        {
            SetStatus("Could not start host.");
            return;
        }

        SetStatus("Hosting. Share your IP address and port " + sessionPort + ".");
    }

    public void JoinHost()
    {
        if (networkManager.IsListening)
        {
            SetStatus("Already connected to a session.");
            return;
        }

        string addressText = serverAddressInput != null ? serverAddressInput.text.Trim() : hostAddress.Trim();
        if (!IPAddress.TryParse(addressText, out IPAddress address) ||
            address.AddressFamily != AddressFamily.InterNetwork)
        {
            SetStatus("Set a valid host IPv4 address in the Inspector.");
            return;
        }

        if (!TryGetPort(out ushort sessionPort))
        {
            return;
        }

        transport.SetConnectionData(address.ToString(), sessionPort);
        if (!networkManager.StartClient())
        {
            SetStatus("Could not connect to host.");
            return;
        }

        SetStatus("Connecting to " + address + ":" + sessionPort + "...");
    }

    public void LeaveSession()
    {
        if (networkManager.IsListening)
        {
            networkManager.Shutdown();
        }

        SetStatus("Disconnected.");
    }

    private void OnClientConnected(ulong clientId)
    {
        if (networkManager.IsServer)
        {
            SetStatus("Connected players: " + networkManager.ConnectedClientsIds.Count);
        }
        else if (clientId == networkManager.LocalClientId)
        {
            SetStatus("Connected to host.");
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (clientId == networkManager.LocalClientId)
        {
            SetStatus("Disconnected from host.");
        }
        else if (networkManager.IsServer)
        {
            SetStatus("A player disconnected. Connected players: " + networkManager.ConnectedClientsIds.Count);
        }
    }

    private bool TryGetPort(out ushort sessionPort)
    {
        if (port < 1 || port > ushort.MaxValue)
        {
            Debug.LogError("Network port must be between 1 and 65535.", this);
            SetStatus("Network port must be between 1 and 65535.");
            sessionPort = 0;
            return false;
        }

        sessionPort = (ushort)port;
        return true;
    }

    private void SetStatus(string message)
    {
        Debug.Log(message, this);
        if (connectionStatusText != null)
        {
            connectionStatusText.text = message;
        }
    }
}
