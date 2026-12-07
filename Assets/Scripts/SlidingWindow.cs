using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Ventana corrediza: al abrirla ventila la cocina.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class SlidingWindow : MonoBehaviour, IFugaInteractable
{
    public Transform pane;
    public Vector3 openOffset = new Vector3(0.7f, 0f, 0f);
    public bool IsOpen { get; private set; }
    public bool WasEverOpened { get; private set; }
    public string Prompt => IsOpen ? "Cerrar ventana" : "Abrir ventana para ventilar";

    Vector3 closedPos;

    void Awake()
    {
        if (pane != null) closedPos = pane.localPosition;
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args) => Interact();

    public void Interact()
    {
        var gm = FugaGameManager.Instance;
        if (gm != null && !gm.AcceptsInput) return;
        IsOpen = !IsOpen;
        if (IsOpen) WasEverOpened = true;
        if (gm != null) gm.OnOpeningChanged(this, IsOpen);
    }

    void Update()
    {
        if (pane == null) return;
        var target = IsOpen ? closedPos + openOffset : closedPos;
        pane.localPosition = Vector3.MoveTowards(pane.localPosition, target, 1.5f * Time.deltaTime);
    }
}
