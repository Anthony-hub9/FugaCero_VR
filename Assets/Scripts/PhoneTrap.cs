using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Celular interactivo:
/// - VR: agárralo (GRIP) y presiona el GATILLO para llamar a Bomberos y luego a Policía.
/// - PC: F para tomarlo, luego [1 / C] Bomberos y [2 / V] Policía.
/// Usarlo dentro de la casa con gas = chispa y explosión. Afuera = llamada segura al 911.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class PhoneTrap : MonoBehaviour, IFugaInteractable
{
    public Renderer screen;
    public Color screenOff = new Color(0.05f, 0.05f, 0.08f);
    public Color screenOn = new Color(0.25f, 0.80f, 1f);

    public bool HeldByKeyboard { get; private set; }
    public bool HeldByVR { get; private set; }
    public bool IsHeld => HeldByKeyboard || HeldByVR;

    public string Prompt => IsHeld
        ? "Celular listo: [1/C] Bomberos | [2/V] Policía"
        : "Tomar celular (llamar a Bomberos / Policía)";

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        var grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(_ => { HeldByVR = true; SetScreen(true); });
        grab.selectExited.AddListener(_ => { HeldByVR = false; });
        grab.activated.AddListener(_ => CallNextService());
        SetScreen(false);
    }

    /// <summary>Tecla F: tomar el celular en modo PC.</summary>
    public void Interact()
    {
        var gm = FugaGameManager.Instance;
        if (gm != null && !gm.AcceptsInput) return;
        if (HeldByKeyboard) { CallNextService(); return; }

        var cam = Camera.main;
        if (cam == null) return;
        HeldByKeyboard = true;
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        transform.SetParent(cam.transform, false);
        transform.localPosition = new Vector3(0.20f, -0.18f, 0.38f);
        transform.localRotation = Quaternion.Euler(-58f, -10f, 0f);
        SetScreen(true);
        if (gm != null) gm.Toast("Tomaste el celular. ¡Sal primero! Afuera presiona [1/C] Bomberos o [2/V] Policía.");
    }

    public void CallNextService()
    {
        var gm = FugaGameManager.Instance;
        if (gm == null || !gm.AcceptsInput) return;
        if (!gm.CalledFirefighters) CallFirefighters();
        else CallPolice();
    }

    public void CallFirefighters()
    {
        var gm = FugaGameManager.Instance;
        if (gm == null || !gm.AcceptsInput) return;
        SetScreen(true);
        gm.CallEmergencyService(transform.position, EmergencyService.Firefighters);
    }

    public void CallPolice()
    {
        var gm = FugaGameManager.Instance;
        if (gm == null || !gm.AcceptsInput) return;
        SetScreen(true);
        gm.CallEmergencyService(transform.position, EmergencyService.Police);
    }

    void SetScreen(bool on)
    {
        if (screen == null) return;
        var block = new MaterialPropertyBlock();
        screen.GetPropertyBlock(block);
        var c = on ? screenOn : screenOff;
        block.SetColor("_BaseColor", c);
        block.SetColor("_EmissionColor", on ? c * 1.8f : Color.black);
        screen.SetPropertyBlock(block);
    }
}
