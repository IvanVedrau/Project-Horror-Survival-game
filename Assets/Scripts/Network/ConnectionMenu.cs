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
    private void Start()
    {
        hostButton.onClick.AddListener(OnHostClicked);
        clientButton.onClick.AddListener(OnClientClicked);

        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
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

        if (NetworkManager.Singleton.StartClient())
        {
            HideMenu();
        }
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
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        // The host gets this for every player who leaves, only a client goes back to the menu
        if (NetworkManager.Singleton.IsServer) return;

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

