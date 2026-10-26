using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class DedicatedServerBootstrap : MonoBehaviour
{
    [SerializeField] private ushort port = 7777;
    [SerializeField] private int serverFrameRate = 60;

    private void Start()
    {
#if UNITY_SERVER
        StartDedicatedServer();
#endif
    }

    private void StartDedicatedServer()
    {
        Application.targetFrameRate = serverFrameRate;

        UnityTransport transport =
            (UnityTransport)NetworkManager.Singleton.NetworkConfig.NetworkTransport;
        transport.SetConnectionData("0.0.0.0", port, "0.0.0.0");

        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;

        if (NetworkManager.Singleton.StartServer())
        {
            Debug.Log($"Dedicated server listening on UDP port {port}");
        }
        else
        {
            Debug.LogError("Dedicated server failed to start");
            Application.Quit(1);
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
    }

    private void HandleClientConnected(ulong clientId)
    {
        int online = NetworkManager.Singleton.ConnectedClientsIds.Count;
        Debug.Log($"[{System.DateTime.Now:HH:mm:ss}] Client {clientId} connected, {online} online");
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        Debug.Log($"[{System.DateTime.Now:HH:mm:ss}] Client {clientId} disconnected");
    }
}