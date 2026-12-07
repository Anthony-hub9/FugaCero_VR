using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Apagador de luz: TRAMPA. Accionarlo con gas acumulado genera la chispa que detona la explosión.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class LightSwitchTrap : MonoBehaviour, IFugaInteractable
{
    public Transform toggle;
    public Light roomLight;
    bool on;
    public string Prompt => on ? "Apagar luz (¡Peligro de chispa!)" : "Encender luz (¡Peligro de chispa!)";

    void Awake()
    {
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args) => Interact();

    public void Interact()
    {
        var gm = FugaGameManager.Instance;
        if (gm != null && !gm.AcceptsInput) return;
        on = !on;
        if (toggle != null) toggle.localRotation = Quaternion.Euler(on ? -18f : 18f, 0f, 0f);
        if (roomLight != null) roomLight.enabled = on;
        if (gm != null) gm.Spark("Accionaste el apagador de la luz: el arco eléctrico del interruptor encendió el gas acumulado.");
    }
}
