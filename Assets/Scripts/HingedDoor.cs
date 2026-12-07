using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Puerta con bisagra: hay que abrirla para salir y también ayuda a ventilar.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class HingedDoor : MonoBehaviour, IFugaInteractable
{
    public Transform pivot;
    public float openAngle = -100f;
    public bool IsOpen { get; private set; }
    public string Prompt => IsOpen ? "Cerrar puerta principal" : "Abrir puerta principal para salir";

    float angle;

    void Awake()
    {
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args) => Interact();

    public void Interact()
    {
        var gm = FugaGameManager.Instance;
        if (gm != null && !gm.AcceptsInput) return;
        IsOpen = !IsOpen;
        if (gm != null) gm.OnOpeningChanged(this, IsOpen);
    }

    void Update()
    {
        if (pivot == null) return;
        angle = Mathf.MoveTowards(angle, IsOpen ? openAngle : 0f, 160f * Time.deltaTime);
        pivot.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
