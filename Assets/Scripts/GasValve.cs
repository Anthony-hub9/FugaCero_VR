using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Llave de paso del gas (palanca). Paralela al tubo = abierta; perpendicular = cerrada.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class GasValve : MonoBehaviour, IFugaInteractable
{
    public Transform handle;
    public float closedAngle = 90f;
    public bool IsClosed { get; private set; }
    public string Prompt => IsClosed ? "Abrir llave de paso del gas" : "Cerrar llave de paso del gas";

    float currentAngle;

    void Awake()
    {
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args) => Interact();

    public void Interact()
    {
        var gm = FugaGameManager.Instance;
        if (gm != null && !gm.AcceptsInput) return;
        IsClosed = !IsClosed;
        if (gm != null) gm.OnValveChanged(IsClosed);
    }

    void Update()
    {
        if (handle == null) return;
        float target = IsClosed ? closedAngle : 0f;
        currentAngle = Mathf.MoveTowards(currentAngle, target, 360f * Time.deltaTime);
        handle.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
    }
}
