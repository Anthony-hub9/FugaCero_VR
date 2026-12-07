using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>Activa el XR Device Simulator solo cuando no hay un visor VR conectado.</summary>
public class SimulatorToggle : MonoBehaviour
{
    public GameObject simulator;

    void Start()
    {
        var displays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);
        bool headset = displays.Exists(d => d.running);
        if (simulator != null) simulator.SetActive(!headset);
        Debug.Log(headset ? "[FugaCero] Visor VR detectado." : "[FugaCero] Sin visor: usando XR Device Simulator (teclado y mouse).");
    }
}
