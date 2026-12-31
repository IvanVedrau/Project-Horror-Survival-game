using System;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Multiplayer.Tools.NetworkSimulator.Runtime;
using UnityEngine;

public class NetStats : MonoBehaviour
{
    [SerializeField] private float sampleInterval = 1f;

    [SerializeField] private NetworkSimulator simulator;
    public static string condition = "none";

    private UnityTransport transport;
    private float nextSampleTime;
    private float rtt;
    private float lastRtt = -1f;
    private float jitter;
    private StreamWriter log;

    private void Start()
    {
        transport = (UnityTransport)NetworkManager.Singleton.NetworkConfig.NetworkTransport;
    }

    private void Update()
    {
        NetworkManager nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsConnectedClient || nm.IsServer) return;
        HandleKeys();
        if (Time.time < nextSampleTime) return;
        nextSampleTime = Time.time + sampleInterval;

        rtt = transport.GetCurrentRtt(NetworkManager.ServerClientId);
        if (rtt <= 0f) return;

        if (lastRtt >= 0f)
        {
            jitter += (Mathf.Abs(rtt - lastRtt) - jitter) / 16f;
        }
        lastRtt = rtt;

        WriteSample();
    }

    private void HandleKeys()
    {
        if (simulator == null) return;

        if (Input.GetKeyDown(KeyCode.F5)) SetPreset(NetworkSimulatorPresets.None, "none");
        if (Input.GetKeyDown(KeyCode.F6)) SetPreset(NetworkSimulatorPresets.HomeBroadband, "broadband");
        if (Input.GetKeyDown(KeyCode.F7)) SetPreset(NetworkSimulatorPresets.Mobile4G, "4g");
        if (Input.GetKeyDown(KeyCode.F8)) SetPreset(NetworkSimulatorPresets.Mobile3G, "3g");

        if (Input.GetKeyDown(KeyCode.F9))
        {
            simulator.TriggerLagSpike(TimeSpan.FromSeconds(3));
            condition = "lagspike";
        }

        if (Input.GetKeyDown(KeyCode.F10)) DoorType.predict = !DoorType.predict;
    }

    private void SetPreset(INetworkSimulatorPreset preset, string label)
    {
        simulator.ConnectionPreset = preset;
        condition = label;
    }

    private void WriteSample()
    {
        if (log == null)
        {
            string path = Path.Combine(Application.persistentDataPath,
                $"netstats_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            log = new StreamWriter(path);
            log.WriteLine("time_utc,condition,rtt_ms,jitter_ms");
            Debug.Log($"NetStats log: {path}");
        }

        // Invariant so Finnish locale doesn't write 12,5 and break the CSV
        log.WriteLine(FormattableString.Invariant(
            $"{DateTime.UtcNow:HH:mm:ss},{condition},{rtt:0},{jitter:0.0}"));
        log.Flush();
    }

    private void OnGUI()
    {
        if (lastRtt < 0f) return;
        GUI.Label(new Rect(10, 40, 400, 25), $"[{condition}] RTT {rtt:0} ms   jitter {jitter:0.0} ms");
        GUI.Label(new Rect(10, 65, 400, 25), $"Door prediction: {DoorType.predict}");
    }

    private void OnDestroy()
    {
        log?.Close();
    }
}