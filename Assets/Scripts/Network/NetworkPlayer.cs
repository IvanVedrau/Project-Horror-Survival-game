using Unity.Netcode;
using UnityEngine;
using Unity.Netcode.Components;

public class NetworkPlayer : NetworkBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener playerAudioListener;
    [SerializeField] private Canvas playerHud;
    [SerializeField] private MonoBehaviour[] ownerOnlyScripts;
    private Vector3 startPosition;

    public override void OnNetworkSpawn()
    {
        startPosition = transform.position;
        if (IsOwner) return;

        // Remote copies are displayed, not played no camera, no sound, no input
        playerCamera.enabled = false;
        playerAudioListener.enabled = false;
        playerHud.gameObject.SetActive(false);

        for (int i = 0; i < ownerOnlyScripts.Length; i++)
        {
            ownerOnlyScripts[i].enabled = false;
        }

    }

    [Rpc(SendTo.Owner)]
    public void RespawnRpc()
    {
        Respawn();
    }

    public void Respawn()
    {
        FindFirstObjectByType<NetworkEnemy>().LogCatch(transform.position);

        CharacterController controller = GetComponent<CharacterController>();
        controller.enabled = false;
        GetComponent<NetworkTransform>().Teleport(startPosition, transform.rotation, transform.localScale);
        controller.enabled = true;
    }

    private void Update()
    {
        if (!IsOwner || SaveScript.inventoryOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ConnectionMenu.leftByPlayer = true;
            NetworkManager.Singleton.Shutdown();
        }
    }
}
