using Unity.Netcode;
using UnityEngine;

public class ExitZone : NetworkBehaviour
{
    [SerializeField] private NetworkPickup cabinKey;
    [SerializeField] private NetworkPickup jerryCan;
    [SerializeField] private float radius = 4f;

    private NetworkVariable<bool> won = new NetworkVariable<bool>();
    private NetworkVariable<int> inside = new NetworkVariable<int>();
    private NetworkVariable<int> total = new NetworkVariable<int>();

    public override void OnNetworkSpawn()
    {
        if (IsServer) won.Value = false;
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer || won.Value) return;

        int count = 0;
        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;

            float distance = Vector3.Distance(client.PlayerObject.transform.position, transform.position);
            if (distance <= radius) count++;
        }

        inside.Value = count;
        total.Value = NetworkManager.ConnectedClientsList.Count;

        if (jerryCan.IsTaken && total.Value > 0 && count == total.Value)
        {
            won.Value = true;
        }
    }

    private string GetObjective()
    {
        if (won.Value) return "You escaped! Press Esc to leave";
        if (!cabinKey.IsTaken) return "Find the cabin key";
        if (!jerryCan.IsTaken) return "Find the jerry can in the cabin";
        return $"Go to the exit together ({inside.Value}/{total.Value})";
    }

    private void OnGUI()
    {
        if (!IsSpawned) return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 28;
        style.alignment = TextAnchor.UpperCenter;
        GUI.Label(new Rect(0, 20, Screen.width, 40), GetObjective(), style);
    }
}