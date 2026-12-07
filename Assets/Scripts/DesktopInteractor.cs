using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interacción y detección visual para PC (simulador / sin visor):
/// - Resalta y muestra el mensaje de cualquier objeto interactivo al mirarlo.
/// - F = interactuar / tomar celular.
/// - 1 o C = llamar a Bomberos (con celular tomado).
/// - 2 o V = llamar a Policía (con celular tomado).
/// </summary>
public class DesktopInteractor : MonoBehaviour
{
    public float reach = 2.8f;
    public PhoneTrap phone;

    InteractionHighlight lastHighlight;

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;

        var gm = FugaGameManager.Instance;
        bool playing = gm != null && gm.AcceptsInput;

        IFugaInteractable target = playing ? FindTarget(cam) : null;
        UpdateHighlight(target);

        var kb = Keyboard.current;
        if (kb == null || !playing) return;

        if (kb.fKey.wasPressedThisFrame)
        {
            if (target != null) target.Interact();
            else if (phone != null && phone.IsHeld) phone.CallNextService();
        }

        if (phone != null && phone.IsHeld)
        {
            if (kb.cKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame)
                phone.CallFirefighters();
            else if (kb.vKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame)
                phone.CallPolice();
        }
    }

    void UpdateHighlight(IFugaInteractable target)
    {
        InteractionHighlight current = null;
        if (target is Component comp)
            current = comp.GetComponentInParent<InteractionHighlight>() ?? comp.GetComponentInChildren<InteractionHighlight>();

        if (lastHighlight != null && lastHighlight != current)
            lastHighlight.SetDesktopHover(false);

        if (current != null)
            current.SetDesktopHover(true);

        lastHighlight = current;
    }

    public IFugaInteractable FindTarget(Camera cam)
    {
        var ray = new Ray(cam.transform.position, cam.transform.forward);
        var hits = Physics.SphereCastAll(ray, 0.10f, reach, ~0, QueryTriggerInteraction.Collide);
        float best = float.MaxValue;
        IFugaInteractable result = null;
        foreach (var h in hits)
        {
            var it = h.collider.GetComponentInParent<IFugaInteractable>();
            if (it == null) continue;
            if (phone != null && phone.HeldByKeyboard && (Object)it == phone) continue;
            if (h.distance < best) { best = h.distance; result = it; }
        }
        return result;
    }
}
