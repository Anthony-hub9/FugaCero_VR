using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Resalta visualmente cualquier objeto interactivo (brillo al apuntar en VR o con la mira en PC)
/// y avisa a FugaUI para mostrar el mensaje de acción.
/// </summary>
public class InteractionHighlight : MonoBehaviour
{
    public Color hoverGlow = new Color(0.15f, 0.85f, 0.75f);
    public Color dangerGlow = new Color(1.0f, 0.25f, 0.15f);
    public bool isDanger;

    Renderer[] renderers;
    MaterialPropertyBlock block;
    IFugaInteractable interactable;
    bool vrHover;
    bool desktopHover;

    public bool IsHighlighted => vrHover || desktopHover;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        interactable = GetComponentInParent<IFugaInteractable>();

        var xr = GetComponent<XRBaseInteractable>();
        if (xr != null)
        {
            xr.hoverEntered.AddListener(_ => SetVrHover(true));
            xr.hoverExited.AddListener(_ => SetVrHover(false));
        }
    }

    void SetVrHover(bool on)
    {
        vrHover = on;
        NotifyUI();
    }

    public void SetDesktopHover(bool on)
    {
        if (desktopHover == on) return;
        desktopHover = on;
        NotifyUI();
    }

    void NotifyUI()
    {
        var gm = FugaGameManager.Instance;
        if (gm == null || gm.ui == null) return;
        if (IsHighlighted && interactable != null && gm.AcceptsInput)
            gm.ui.SetInteractPrompt(interactable.Prompt, isDanger);
        else
            gm.ui.ClearInteractPrompt(interactable != null ? interactable.Prompt : null);
    }

    void Update()
    {
        if (renderers == null || renderers.Length == 0) return;
        Color baseGlow = isDanger ? dangerGlow : hoverGlow;
        float strength = IsHighlighted
            ? 0.55f + 0.15f * Mathf.Sin(Time.time * 7f)
            : 0.08f + 0.06f * Mathf.Sin(Time.time * 2.5f);

        Color emission = baseGlow * strength;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", emission);
            r.SetPropertyBlock(block);
        }
    }
}
