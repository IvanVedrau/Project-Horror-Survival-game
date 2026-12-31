using System;
using System.IO;
using Unity.Netcode;
using UnityEngine;

public class DoorType : NetworkBehaviour
{
    public enum typeOfDoor
    {
        cabinet,
        house,
        cabin
    }

    public static bool predict = true;

    public typeOfDoor chooseDoor;
    public bool opened = false;
    [SerializeField] private NetworkPickup key;
    public bool locked => key != null && !key.IsTaken;

    [HideInInspector]
    public string message = "Press E to open the door";
    private Animator anim;
    private float pressTime = -1f;
    private float checkTime = -1f;

    private NetworkVariable<bool> isOpen = new NetworkVariable<bool>();

    private void Awake()
    {
        anim = GetComponent<Animator>();
    }

    private void Start()
    {
        if (opened) ShowState(true);
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer) isOpen.Value = opened;

        isOpen.OnValueChanged += OnDoorChanged;

        // Late joiners get the current state here
        if (isOpen.Value != opened) ShowState(isOpen.Value);
    }

    public override void OnNetworkDespawn()
    {
        isOpen.OnValueChanged -= OnDoorChanged;
        pressTime = -1f;
        checkTime = -1f;
    }

    private void Update()
    {
        if (checkTime < 0f || Time.time < checkTime) return;

        // Roll back if the server did not agree
        checkTime = -1f;
        pressTime = -1f;
        if (opened != isOpen.Value) ShowState(isOpen.Value);
    }

    public void RequestOpen(bool open)
    {
        if (locked) return;

        pressTime = Time.realtimeSinceStartup;
        checkTime = Time.time + 2f;

        if (predict) ShowState(open);
        SetOpenRpc(open);
    }

    [Rpc(SendTo.Server)]
    private void SetOpenRpc(bool open)
    {
        if (locked) return;

        isOpen.Value = open;
    }

    private void OnDoorChanged(bool oldValue, bool newValue)
    {
        if (newValue != opened) ShowState(newValue);
    }

    private void ShowState(bool open)
    {
        opened = open;
        message = open ? "Press E to close the door" : "Press E to open the door";
        anim.SetTrigger(open ? "Open" : "Close");

        if (pressTime >= 0f) LogDelay();
    }

    private void LogDelay()
    {
        float ms = (Time.realtimeSinceStartup - pressTime) * 1000f;
        pressTime = -1f;

        string path = Path.Combine(Application.persistentDataPath, "door_delay.csv");
        string line = FormattableString.Invariant($"{DateTime.UtcNow:HH:mm:ss},{NetStats.condition},{predict},{ms:0}\n");
        File.AppendAllText(path, line);
    }
}