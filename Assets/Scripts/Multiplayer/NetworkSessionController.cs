using System.Collections;
using System.Net;
using System.Net.Sockets;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkSessionController : MonoBehaviour
{
    [SerializeField] private TMP_InputField serverAddressInput;
    [SerializeField] private TMP_Text connectionStatusText;
    [SerializeField] private string hostAddress = "127.0.0.1";
    [SerializeField] private int port = 7777;

    private NetworkManager networkManager;
    private UnityTransport transport;

    public bool IsNetworkSessionActive => networkManager != null && networkManager.IsListening;

    private void Awake()
    {
        networkManager = NetworkManager.Singleton;
        if (networkManager == null)
        {
            networkManager = FindFirstObjectByType<NetworkManager>();
        }

        if (networkManager == null)
        {
            GameObject networkManagerObject = new GameObject("NetworkManager");
            DontDestroyOnLoad(networkManagerObject);
            transport = networkManagerObject.AddComponent<UnityTransport>();
            networkManager = networkManagerObject.AddComponent<NetworkManager>();
        }
        else
        {
            DontDestroyOnLoad(networkManager.gameObject);
            transport = networkManager.GetComponent<UnityTransport>();
            if (transport == null)
            {
                transport = networkManager.gameObject.AddComponent<UnityTransport>();
            }
        }

        if (networkManager.NetworkConfig == null)
        {
            networkManager.NetworkConfig = new NetworkConfig();
        }

        networkManager.NetworkConfig.NetworkTransport = transport;
        networkManager.NetworkConfig.EnableSceneManagement = true;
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
        if (clientId == networkManager.LocalClientId)
        {
            StartCoroutine(ValidatePuppetSpawn());
        }

        if (networkManager.IsServer)
        {
            SetStatus("Connected players: " + networkManager.ConnectedClientsIds.Count);
        }
        else if (clientId == networkManager.LocalClientId)
        {
            SetStatus("Connected to host.");
        }
    }

    public void OnPuppetNetworkSpawned(NetworkPuppetSync puppetSync)
    {
        if (!puppetSync.IsSpawned || !networkManager.IsListening)
        {
            return;
        }

        PuppetRunner puppetRunner = puppetSync.GetComponent<PuppetRunner>();
        puppetRunner.SetNetworkSession(true, networkManager.IsServer);

        GameUIController gameUI = FindFirstObjectByType<GameUIController>();
        if (gameUI != null)
        {
            gameUI.StartGame();
        }
    }

    public bool RestartNetworkSession()
    {
        if (!networkManager.IsListening)
        {
            return false;
        }

        if (!networkManager.IsServer)
        {
            SetStatus("Only the host can restart the shared game.");
            return true;
        }

        SceneEventProgressStatus status = networkManager.SceneManager.LoadScene(
            SceneManager.GetActiveScene().name,
            LoadSceneMode.Single
        );

        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError("The host could not start a synchronized scene reload: " + status, this);
            SetStatus("Could not restart the shared game.");
        }

        return true;
    }

    private IEnumerator ValidatePuppetSpawn()
    {
        yield return new WaitForSecondsRealtime(2f);

        if (!networkManager.IsListening)
        {
            yield break;
        }

        NetworkPuppetSync puppetSync = FindFirstObjectByType<NetworkPuppetSync>();
        if (puppetSync != null && puppetSync.IsSpawned)
        {
            yield break;
        }

        NetworkObject puppetObject = FindFirstObjectByType<PuppetRunner>()?.GetComponent<NetworkObject>();
        string objectStatus = puppetObject == null
            ? "Puppet has no NetworkObject component."
            : $"Puppet NetworkObject is not spawned. InScenePlaced={puppetObject.InScenePlaced}, PrefabIdHash={puppetObject.PrefabIdHash}, Scene={puppetObject.gameObject.scene.name}.";
        Debug.LogError($"NGO did not spawn the puppet after scene synchronization. {objectStatus} Check NGO scene synchronization and the in-scene NetworkObject setup.", this);
        SetStatus("Connected, but the puppet NetworkObject did not spawn. See Console.");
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
