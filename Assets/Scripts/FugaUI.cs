using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>Interfaz en realidad virtual (canvases en espacio de mundo) creada por código.</summary>
public class FugaUI : MonoBehaviour
{
    static readonly Color Orange = new Color(0.92f, 0.35f, 0.05f);
    static readonly Color Teal = new Color(0.05f, 0.58f, 0.53f);
    static readonly Color Red = new Color(0.86f, 0.15f, 0.15f);
    static readonly Color Dark = new Color(0.06f, 0.09f, 0.16f, 0.94f);
    static readonly Color Card = new Color(0.12f, 0.16f, 0.24f, 1f);
    static readonly Color Light = new Color(0.95f, 0.96f, 0.98f);
    static readonly Color Muted = new Color(0.62f, 0.67f, 0.75f);

    Camera cam;
    Canvas hud, overlay, intro, results, promptCanvas;
    TextMeshProUGUI timerText, gasText, toastText, statusText, crosshair, promptText, phoneBarText;
    Image gasFill, overlayImage, promptBg;
    string activePrompt;
    float toastUntil;
    Color overlayColor = Color.clear;
    Material uiOnTop;

    public void Init(Camera c)
    {
        cam = c;
        uiOnTop = new Material(Shader.Find("UI/Default"));
        uiOnTop.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
        BuildHud();
        BuildOverlay();
    }

    // ------------------------------------------------------------ HUD

    void BuildHud()
    {
        if (cam == null) return;
        hud = MakeCanvas("HUD", cam.transform, new Vector2(900, 330), 0.00055f, false);
        hud.transform.localPosition = new Vector3(0f, -0.2f, 0.62f);
        hud.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        hud.sortingOrder = 10;

        var bg = MakePanel(hud.transform, new Color(0.03f, 0.05f, 0.1f, 0.72f), new Vector2(0, 0.45f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
        timerText = MakeText(bg.transform, "01:00", 64, Light, TextAlignmentOptions.MidlineLeft, new Vector2(0, 0), new Vector2(0.4f, 1), new Vector2(30, 0), Vector2.zero);
        timerText.fontStyle = FontStyles.Bold;
        gasText = MakeText(bg.transform, "GAS 25%", 44, Light, TextAlignmentOptions.MidlineRight, new Vector2(0.4f, 0.45f), new Vector2(1, 1), Vector2.zero, new Vector2(-30, 0));
        gasText.fontStyle = FontStyles.Bold;
        var barBg = MakePanel(bg.transform, new Color(1, 1, 1, 0.15f), new Vector2(0.42f, 0.18f), new Vector2(1, 0.38f), Vector2.zero, new Vector2(-30, 0));
        gasFill = MakePanel(barBg.transform, Orange, new Vector2(0, 0), new Vector2(0.25f, 1), Vector2.zero, Vector2.zero);

        statusText = MakeText(hud.transform, "", 30, Muted, TextAlignmentOptions.TopLeft, new Vector2(0, 0.22f), new Vector2(1, 0.45f), new Vector2(20, 0), new Vector2(-20, -6));
        toastText = MakeText(hud.transform, "", 32, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Top, new Vector2(0, 0), new Vector2(1, 0.22f), new Vector2(10, 0), new Vector2(-10, 0));
        toastText.fontStyle = FontStyles.Bold;

        // Mira central + píldora de interacción para verificar que se puede interactuar
        promptCanvas = MakeCanvas("MiraEInteraccion", cam.transform, new Vector2(760, 170), 0.00055f, false);
        promptCanvas.transform.localPosition = new Vector3(0, -0.02f, 0.6f);
        promptCanvas.sortingOrder = 12;
        crosshair = MakeText(promptCanvas.transform, "+", 54, new Color(1, 1, 1, 0.85f), TextAlignmentOptions.Center, new Vector2(0.42f, 0.58f), new Vector2(0.58f, 1f), Vector2.zero, Vector2.zero);
        promptBg = MakePanel(promptCanvas.transform, new Color(0.05f, 0.10f, 0.18f, 0.88f), new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.56f), Vector2.zero, Vector2.zero);
        promptText = MakeText(promptBg.transform, "", 28, new Color(0.25f, 0.96f, 0.82f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
        promptText.fontStyle = FontStyles.Bold;
        promptBg.gameObject.SetActive(false);

        phoneBarText = MakeText(promptCanvas.transform, "", 24, new Color(0.55f, 0.90f, 1f), TextAlignmentOptions.Center, new Vector2(0f, 0f), new Vector2(1f, 0.22f), Vector2.zero, Vector2.zero);
        phoneBarText.fontStyle = FontStyles.Bold;

        ApplyOnTop(promptCanvas.gameObject);
        promptCanvas.gameObject.SetActive(false);

        ApplyOnTop(hud.gameObject);
        hud.gameObject.SetActive(false);
    }

    void BuildOverlay()
    {
        if (cam == null) return;
        overlay = MakeCanvas("Overlay", cam.transform, new Vector2(2000, 2000), 0.001f, false);
        overlay.transform.localPosition = new Vector3(0, 0, 0.32f);
        overlay.sortingOrder = 20;
        overlayImage = MakePanel(overlay.transform, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        overlayImage.raycastTarget = false;
        ApplyOnTop(overlay.gameObject);
    }

    public void SetInteractPrompt(string label, bool danger)
    {
        activePrompt = label;
        if (promptBg == null || promptText == null) return;
        promptBg.gameObject.SetActive(true);
        promptText.text = "[F / GRIP]  " + label;
        promptText.color = danger ? new Color(1f, 0.45f, 0.35f) : new Color(0.25f, 0.96f, 0.82f);
        if (crosshair != null) crosshair.color = promptText.color;
    }

    public void ClearInteractPrompt(string label)
    {
        if (label != null && activePrompt != label) return;
        activePrompt = null;
        if (promptBg != null) promptBg.gameObject.SetActive(false);
        if (crosshair != null) crosshair.color = new Color(1, 1, 1, 0.85f);
    }

    public void Toast(string msg, float seconds = 4f)
    {
        if (toastText == null) return;
        toastText.text = msg;
        toastUntil = Time.time + seconds;
    }

    public void Flash(Color c)
    {
        if (overlayImage != null) overlayImage.color = c;
        overlayColor = new Color(c.r, c.g, c.b, c.a * 0.55f);
    }

    public void Refresh(FugaGameManager gm, bool inside)
    {
        if (overlayImage != null)
        {
            var target = overlayColor;
            if (gm.State == FugaState.Playing && inside && gm.GasLevel > 70f)
            {
                float pulse = 0.12f + 0.1f * Mathf.Sin(Time.time * 4f);
                target = new Color(0.45f, 0.5f, 0.15f, pulse * (gm.GasLevel - 70f) / 30f);
            }
            overlayImage.color = Color.Lerp(overlayImage.color, target, Time.deltaTime * 1.5f);
        }

        if (hud == null) return;
        bool showHud = gm.State == FugaState.Playing || gm.State == FugaState.Evacuated;
        if (hud.gameObject.activeSelf != showHud) hud.gameObject.SetActive(showHud);
        if (promptCanvas != null && promptCanvas.gameObject.activeSelf != showHud) promptCanvas.gameObject.SetActive(showHud);
        if (!showHud) return;

        var phone = Object.FindFirstObjectByType<PhoneTrap>();
        if (phoneBarText != null)
        {
            if (phone != null && phone.IsHeld)
                phoneBarText.text = inside
                    ? "CELULAR EN MANO — ¡NO LLAMES ADENTRO! Sal primero"
                    : "CELULAR:  [1/C] Bomberos   |   [2/V] Policía   (VR: Gatillo)";
            else
                phoneBarText.text = "";
        }

        int secs = Mathf.CeilToInt(gm.TimeLeft);
        timerText.text = $"{secs / 60:00}:{secs % 60:00}";
        timerText.color = secs <= 10 ? Red : Light;
        gasText.text = $"GAS {Mathf.RoundToInt(gm.GasLevel)}%";
        var fillRt = gasFill.rectTransform;
        fillRt.anchorMax = new Vector2(Mathf.Clamp01(gm.GasLevel / 100f), 1f);
        gasFill.color = gm.GasLevel > 70f ? Red : (gm.GasLevel > 40f ? Orange : new Color(0.95f, 0.75f, 0.2f));

        if (gm.GuidedMode)
        {
            string ok = "<color=#34D399>OK</color>", no = "<color=#F87171>--</color>";
            statusText.text =
                $"{(gm.ValveClosed ? ok : no)} Llave de paso     " +
                $"{(gm.AnyWindowEverOpened ? ok : no)} Ventanas ({gm.OpenWindowCount})     " +
                $"{(gm.ReachedSafeZone ? ok : no)} Afuera\n" +
                $"{(gm.CalledFirefighters ? ok : no)} Bomberos     " +
                $"{(gm.CalledPolice ? ok : no)} Policía";
        }
        else
        {
            statusText.text = inside ? "Estás dentro de la casa." : "Estás afuera.";
        }

        if (Time.time > toastUntil) toastText.text = "";
    }

    // ------------------------------------------------------------ Intro

    public void ShowIntro()
    {
        var gm = FugaGameManager.Instance;
        intro = MakeCanvas("Intro", null, new Vector2(1200, 860), 0.0013f, true);
        PlaceInFront(intro.transform, 1.7f);

        MakePanel(intro.transform, Dark, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var title = MakeText(intro.transform, "FugaCero VR", 84, Orange, TextAlignmentOptions.Top, new Vector2(0, 0.84f), new Vector2(1, 1), Vector2.zero, new Vector2(0, -30));
        title.fontStyle = FontStyles.Bold;
        MakeText(intro.transform, "Simulador de protocolo seguro ante fuga de gas en el hogar", 32, Muted, TextAlignmentOptions.Top, new Vector2(0, 0.77f), new Vector2(1, 0.86f), Vector2.zero, Vector2.zero);

        var card = MakePanel(intro.transform, Card, new Vector2(0.05f, 0.3f), new Vector2(0.95f, 0.76f), Vector2.zero, Vector2.zero);
        MakeText(card.transform,
            "<b><color=#FDBA74>Situación:</color></b> estás en tu casa y huele fuertemente a gas en la cocina. Tienes <b>90 segundos</b> para actuar.\n\n" +
            "<b><color=#FDBA74>Protocolo:</color></b>\n" +
            "1. NO enciendas la luz ni uses el celular adentro (una chispa = explosión).\n" +
            "2. Cierra la <b>llave de paso</b> (tubería amarilla junto a la estufa).\n" +
            "3. Abre las <b>ventanas</b> para ventilar.\n" +
            "4. Sal por la puerta al <b>punto de reunión</b> (zona verde).\n" +
            "5. Ya afuera, llama al <b>911</b> con el celular.",
            28, Light, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(30, 20), new Vector2(-30, -20));

        MakeText(intro.transform,
            "VR: apunta y presiona GRIP para interactuar, GATILLO para llamar.   PC: WASD + mouse, F interactuar, 1/C Bomberos, 2/V Policía, R reiniciar.",
            20, Muted, TextAlignmentOptions.Center, new Vector2(0.03f, 0.24f), new Vector2(0.97f, 0.30f), Vector2.zero, Vector2.zero);

        // Selector rápido de casas
        string[] houseScenes = { "CocinaFuga", "Casa1_Departamento", "Casa2_Familiar", "Casa3_DosPisos", "Casa4_ResidenciaLujo" };
        string[] houseLabels = { "Original", "Casa 1 (1P)", "Casa 2 (1P+)", "Casa 3 (2P)", "Casa 4 (2P+)" };
        string cur = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        for (int i = 0; i < houseScenes.Length; i++)
        {
            string sName = houseScenes[i];
            float x0 = 0.05f + i * 0.182f;
            Color c = (cur == sName) ? Orange : new Color(0.20f, 0.26f, 0.36f);
            MakeButton(intro.transform, houseLabels[i], c, new Vector2(x0, 0.155f), new Vector2(x0 + 0.172f, 0.23f), () => gm.LoadHouseScene(sName));
        }

        MakeButton(intro.transform, "ENTRENAMIENTO (con guía)  [1]", Teal, new Vector2(0.05f, 0.03f), new Vector2(0.48f, 0.135f), () => gm.StartGame(true));
        MakeButton(intro.transform, "EVALUACIÓN (sin ayuda)  [2]", Orange, new Vector2(0.52f, 0.03f), new Vector2(0.95f, 0.135f), () => gm.StartGame(false));
    }

    public void HideIntro()
    {
        if (intro != null) Destroy(intro.gameObject);
    }

    // ------------------------------------------------------------ Resultados

    public void ShowResults(FugaGameManager gm)
    {
        if (results != null) return;
        results = MakeCanvas("Resultados", null, new Vector2(1200, 920), 0.0013f, true);
        PlaceInFront(results.transform, 1.6f);
        MakePanel(results.transform, Dark, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        string title; Color titleColor;
        switch (gm.Outcome)
        {
            case FugaOutcome.Explosion: title = "¡EXPLOSIÓN!"; titleColor = Red; break;
            case FugaOutcome.Intoxication: title = "INTOXICACIÓN POR GAS"; titleColor = Red; break;
            case FugaOutcome.Timeout: title = "TIEMPO AGOTADO"; titleColor = Red; break;
            default: title = "¡EVACUACIÓN EXITOSA!"; titleColor = new Color(0.2f, 0.83f, 0.6f); break;
        }
        var t = MakeText(results.transform, title, 72, titleColor, TextAlignmentOptions.Top, new Vector2(0, 0.86f), new Vector2(1, 1), Vector2.zero, new Vector2(0, -24));
        t.fontStyle = FontStyles.Bold;
        MakeText(results.transform, gm.EndReason, 28, Light, TextAlignmentOptions.Top, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.87f), Vector2.zero, Vector2.zero);

        var steps = gm.StepResults();
        int correct = 0; foreach (var s in steps) if (s) correct++;
        float tUsed = gm.ElapsedAtEnd;
        StatCard(results.transform, 0, $"{(int)tUsed / 60:00}:{(int)tUsed % 60:00}", "Tiempo", new Color(0.38f, 0.65f, 0.98f));
        StatCard(results.transform, 1, $"{correct} / 4", "Pasos correctos", new Color(0.2f, 0.83f, 0.6f));
        StatCard(results.transform, 2, $"{gm.Score()}", "Puntuación", Orange);

        string[] labels =
        {
            "No generar chispas (luz / celular adentro)",
            "Cerrar la llave de paso del gas",
            "Abrir ventanas para ventilar",
            "Salir al punto de reunión seguro",
        };
        string[] tips =
        {
            "Apagadores, timbres y celulares producen chispas que encienden el gas.",
            "La llave de paso corta el suministro y detiene la fuga.",
            "Ventilar dispersa el gas y baja la concentración por debajo del nivel explosivo.",
            "Aléjate del inmueble; el gas puede seguir acumulado adentro.",
        };
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 4; i++)
        {
            sb.Append(steps[i] ? "<color=#34D399><b>OK</b></color>  " : "<color=#F87171><b>X</b></color>   ");
            sb.Append(labels[i]);
            if (!steps[i]) sb.Append($"\n      <size=22><color=#94A3B8>{tips[i]}</color></size>");
            sb.Append('\n');
        }
        sb.Append(gm.CalledFirefighters
            ? "<color=#34D399><b>OK</b></color>  Extra: llamaste a Bomberos desde afuera\n"
            : "<color=#94A3B8>--  Extra: recuerda llamar a Bomberos (911) afuera</color>\n");
        sb.Append(gm.CalledPolice
            ? "<color=#34D399><b>OK</b></color>  Extra: llamaste a Policía desde afuera"
            : "<color=#94A3B8>--  Extra: recuerda llamar a Policía (911) afuera</color>");
        var card = MakePanel(results.transform, Card, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.56f), Vector2.zero, Vector2.zero);
        MakeText(card.transform, sb.ToString(), 27, Light, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(26, 14), new Vector2(-26, -14));

        MakeButton(results.transform, "REINTENTAR  [R]", Teal, new Vector2(0.05f, 0.03f), new Vector2(0.48f, 0.14f), gm.Restart);
        MakeButton(results.transform, "SALIR", new Color(0.3f, 0.34f, 0.42f), new Vector2(0.52f, 0.03f), new Vector2(0.95f, 0.14f), gm.Quit);
        if (hud != null) hud.gameObject.SetActive(false);
    }

    void StatCard(Transform parent, int index, string value, string label, Color color)
    {
        float x0 = 0.05f + index * 0.305f;
        var c = MakePanel(parent, Card, new Vector2(x0, 0.59f), new Vector2(x0 + 0.28f, 0.76f), Vector2.zero, Vector2.zero);
        var v = MakeText(c.transform, value, 56, color, TextAlignmentOptions.Center, new Vector2(0, 0.35f), Vector2.one, Vector2.zero, Vector2.zero);
        v.fontStyle = FontStyles.Bold;
        MakeText(c.transform, label, 24, Muted, TextAlignmentOptions.Center, Vector2.zero, new Vector2(1, 0.38f), Vector2.zero, Vector2.zero);
    }

    // ------------------------------------------------------------ Helpers

    void PlaceInFront(Transform t, float distance)
    {
        var c = cam != null ? cam : Camera.main;
        Vector3 pos = c != null ? c.transform.position : new Vector3(0, 1.6f, 0);
        Vector3 fwd = c != null ? Vector3.ProjectOnPlane(c.transform.forward, Vector3.up) : Vector3.forward;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        // Ajustar distancia si hay una pared enfrente para que el menú nunca quede detrás de un muro
        float d = distance;
        if (Physics.Raycast(pos, fwd, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            d = Mathf.Clamp(hit.distance - 0.18f, 0.75f, distance);
        t.position = pos + fwd * d;
        t.rotation = Quaternion.LookRotation(fwd, Vector3.up);
    }

    void ApplyOnTop(GameObject root)
    {
        foreach (var g in root.GetComponentsInChildren<Graphic>(true))
        {
            if (g is TextMeshProUGUI tmp)
            {
                var m = tmp.fontMaterial; // instancia
                if (m.HasProperty("unity_GUIZTestMode")) m.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
                if (m.HasProperty("_ZTestMode")) m.SetInt("_ZTestMode", (int)CompareFunction.Always);
            }
            else
            {
                g.material = uiOnTop;
            }
        }
    }

    static Canvas MakeCanvas(string name, Transform parent, Vector2 size, float scale, bool interactive)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one * scale;
        if (interactive)
        {
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
        }
        return canvas;
    }

    static Image MakePanel(Transform parent, Color color, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
    {
        var go = new GameObject("Panel", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = offMin; rt.offsetMax = offMax;
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color, TextAlignmentOptions align,
        Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = offMin; rt.offsetMax = offMax;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.richText = true;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Button MakeButton(Transform parent, string label, Color bg, Vector2 aMin, Vector2 aMax, UnityAction onClick)
    {
        var img = MakePanel(parent, bg, aMin, aMax, Vector2.zero, Vector2.zero);
        img.gameObject.name = "Boton " + label;
        var btn = img.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
        var txt = MakeText(img.transform, label, 32, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        txt.fontStyle = FontStyles.Bold;
        return btn;
    }
}
