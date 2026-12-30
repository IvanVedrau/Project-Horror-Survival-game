using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine.UI;
using UnityEngine;



public class ConnectionMenu : MonoBehaviour
{
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private Camera menuCamera;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private InputField addressField;
    [SerializeField] private ushort port = 7777;

    [SerializeField] private Text statusText;
    private bool wasConnected;
    private void Start()
    {
        hostButton.onClick.AddListener(OnHostClicked);
        clientButton.onClick.AddListener(OnClientClicked);

        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
    }

    private void OnHostClicked()
    {
        ConfigureTransport(addressField.text, true);

        if (NetworkManager.Singleton.StartHost())
        {
            HideMenu();
        }
    }

    private void OnClientClicked()
    {
        ConfigureTransport(addressField.text, false);
        wasConnected = false;

        if (NetworkManager.Singleton.StartClient())
        {
            statusText.text = "Connecting...";
            SetButtons(false);
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (clientId != NetworkManager.Singleton.LocalClientId) return;

        wasConnected = true;
        HideMenu();
    }

    private void SetButtons(bool active)
    {
        hostButton.interactable = active;
        clientButton.interactable = active;
    }

    private void HideMenu()
    {
        menuRoot.SetActive(false);
        menuCamera.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        // The host gets this for every player who leaves, only a client goes back to the menu
        if (NetworkManager.Singleton.IsServer) return;

        statusText.text = wasConnected ? "Connection lost" : "Could not connect";
        SetButtons(true);

        ShowMenu();
    }

    private void ShowMenu()
    {
        menuRoot.SetActive(true);
        menuCamera.gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ConfigureTransport(string address, bool asHost)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            address = "127.0.0.1";
        }

        address = address.Trim();
        UnityTransport transport =
            (UnityTransport)NetworkManager.Singleton.NetworkConfig.NetworkTransport;

        if (asHost)
        {
            // 0.0.0.0 lets machines on the local network reach this host.
            transport.SetConnectionData(address, port, "0.0.0.0");
        }
        else
        {
            transport.SetConnectionData(address, port);
        }
    }
}

