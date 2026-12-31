using Unity.Netcode;
using UnityEngine;

public class NetworkPickup : NetworkBehaviour
{
    private NetworkVariable<bool> taken = new NetworkVariable<bool>();
    public bool IsTaken => taken.Value;

    public override void OnNetworkSpawn()
    {
        if (IsServer) taken.Value = false;

        taken.OnValueChanged += OnTakenChanged;
        SetVisible(!taken.Value);
    }

    public override void OnNetworkDespawn()
    {
        taken.OnValueChanged -= OnTakenChanged;
    }

    [Rpc(SendTo.Server)]
    public void TakeRpc(RpcParams rpcParams = default)
    {
        // Only the first request wins
        if (taken.Value) return;

        taken.Value = true;
        ulong playerId = rpcParams.Receive.SenderClientId;
        GiveItemRpc(RpcTarget.Single(playerId, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void GiveItemRpc(RpcParams rpcParams)
    {
        if (TryGetComponent(out ItemsType item))
            SaveScript.itemAmts[(int)item.chooseItem]++;
        else if (TryGetComponent(out WeaponType weapon))
            SaveScript.weaponAmts[(int)weapon.chooseWeapon]++;
        else if (TryGetComponent(out AmmoType ammo))
            SaveScript.ammoAmts[(int)ammo.chooseAmmo]++;

        SaveScript.change = true;
    }

    private void OnTakenChanged(bool oldValue, bool newValue)
    {
        SetVisible(!newValue);
    }

    private void SetVisible(bool visible)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = visible;
    }
}