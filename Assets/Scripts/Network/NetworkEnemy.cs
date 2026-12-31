using System;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NetworkEnemy : NetworkBehaviour
{
    [SerializeField] private float chaseRadius = 20f;
    [SerializeField] private float catchDistance = 1.5f;
    [SerializeField] private float catchCooldown = 2f;

    private NavMeshAgent agent;
    private Vector3 startPosition;
    private float nextCatchTime;
    private float nextLocalCatch;

    private NetworkVariable<bool> ownerCheck = new NetworkVariable<bool>(true);

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        startPosition = transform.position;
    }

    public override void OnNetworkSpawn()
    {
        // Clients only show the position from the server
        agent.enabled = IsServer;
    }

    private void Update()
    {
        if (!IsSpawned) return;

        if (IsServer && Input.GetKeyDown(KeyCode.F11)) ownerCheck.Value = !ownerCheck.Value;

        if (IsClient && ownerCheck.Value) CheckLocalPlayer();
        if (IsServer) MoveEnemy();
    }

    private void MoveEnemy()
    {
        if (!agent.isOnNavMesh || Time.time < nextCatchTime) return;

        NetworkObject target = FindNearestPlayer(out float distance);
        if (target == null)
        {
            agent.SetDestination(startPosition);
            return;
        }

        agent.SetDestination(target.transform.position);

        if (!ownerCheck.Value && distance <= catchDistance)
        {
            target.GetComponent<NetworkPlayer>().RespawnRpc();
            GoHome();
        }
    }

    // Each player checks the catch on their own screen
    private void CheckLocalPlayer()
    {
        if (Time.time < nextLocalCatch) return;

        NetworkObject player = NetworkManager.LocalClient.PlayerObject;
        if (player == null) return;
        if (Vector3.Distance(transform.position, player.transform.position) > catchDistance) return;

        nextLocalCatch = Time.time + catchCooldown;
        player.GetComponent<NetworkPlayer>().Respawn();
        ReportCatchRpc();
    }

    [Rpc(SendTo.Server)]
    private void ReportCatchRpc()
    {
        GoHome();
    }

    private void GoHome()
    {
        agent.SetDestination(startPosition);
        nextCatchTime = Time.time + catchCooldown;
    }

    public void LogCatch(Vector3 playerPosition)
    {
        float distance = Vector3.Distance(transform.position, playerPosition);
        string mode = ownerCheck.Value ? "client" : "server";
        string path = Path.Combine(Application.persistentDataPath, "catch_distance.csv");
        string line = FormattableString.Invariant($"{DateTime.UtcNow:HH:mm:ss},{NetStats.condition},{mode},{distance:0.0}\n");
        File.AppendAllText(path, line);
    }

    private void OnGUI()
    {
        if (!IsSpawned) return;
        GUI.Label(new Rect(10, 90, 400, 25), "Catch check: " + (ownerCheck.Value ? "client" : "server"));
    }

    private NetworkObject FindNearestPlayer(out float nearest)
    {
        NetworkObject result = null;
        nearest = chaseRadius;

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;

            float distance = Vector3.Distance(transform.position, client.PlayerObject.transform.position);
            if (distance < nearest)
            {
                nearest = distance;
                result = client.PlayerObject;
            }
        }

        return result;
    }
}