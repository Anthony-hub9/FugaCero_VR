using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum FugaState { Intro, Playing, Evacuated, Won, Lost }
public enum FugaOutcome { None, Evacuated, Explosion, Intoxication, Timeout }
public enum EmergencyService { Firefighters, Police }

/// <summary>
/// Lógica principal de FugaCero VR: temporizador de 60 s, nivel de gas,
/// trampas de chispa (apagador / celular), ventilación, evacuación y reporte final.
/// </summary>
public class FugaGameManager : MonoBehaviour
{
    public static FugaGameManager Instance { get; private set; }

    [Header("Reglas")]
    public float timeLimit = 90f;
    public float startGas = 25f;
    [Tooltip("% de gas por segundo con la llave abierta")] public float leakRate = 1.6f;
    [Tooltip("% de gas que retira cada ventana/puerta abierta por segundo")] public float ventPerOpening = 1.1f;
    [Tooltip("Arriba de este % una chispa provoca explosión")] public float sparkThreshold = 8f;
    public float graceAfterEvacuation = 18f;

    [Header("Zonas (coordenadas de mundo)")]
    public Bounds houseBounds = new Bounds(new Vector3(0f, 1.3f, 0f), new Vector3(6f, 2.6f, 4.5f));
    public Bounds safeZone = new Bounds(new Vector3(1.85f, 1f, -6.8f), new Vector3(3.2f, 4f, 3.2f));

    [Header("Aparición aleatoria")]
    public bool randomSpawn = true;
    public Transform playerRig;
    public Transform[] customSpawnPoints;
    public string SpawnRoomName { get; private set; } = "";

    [Header("Referencias")]
    public GasValve valve;
    public SlidingWindow[] windows;
    public HingedDoor door;
    public ParticleSystem gasParticles;
    public AudioSource hissSource;
    public ParticleSystem explosionParticles;
    public Light explosionLight;
    public FugaUI ui;

    public FugaState State { get; private set; } = FugaState.Intro;
    public FugaOutcome Outcome { get; private set; } = FugaOutcome.None;
    public bool GuidedMode { get; private set; } = true;
    public float GasLevel { get; private set; }
    public float TimeLeft { get; private set; }
    public bool ValveClosed => valve != null && valve.IsClosed;
    public bool AcceptsInput => State == FugaState.Playing || State == FugaState.Evacuated;

    public bool AnyWindowEverOpened
    {
        get
        {
            if (windows == null) return false;
            foreach (var w in windows) if (w != null && w.WasEverOpened) return true;
            return false;
        }
    }

    public int OpenWindowCount
    {
        get
        {
            int n = 0;
            if (windows != null) foreach (var w in windows) if (w != null && w.IsOpen) n++;
            return n;
        }
    }

    public bool DoorOpen => door != null && door.IsOpen;
    public bool CalledFirefighters { get; private set; }
    public bool CalledPolice { get; private set; }
    public bool Called911 => CalledFirefighters || CalledPolice;
    public bool CalledBothServices => CalledFirefighters && CalledPolice;
    public bool UsedRiskInside { get; private set; }
    public bool ReachedSafeZone { get; private set; }
    public float ElapsedAtEnd { get; private set; }
    public string EndReason { get; private set; } = "";

    float elapsed;
    float evacuatedAt;
    float nextBeep;
    AudioSource sfx2D;
    AudioClip beepClip, explosionClip, ringClip;
    Camera cam;

    void Awake()
    {
        Instance = this;
        GasLevel = startGas;
        TimeLeft = timeLimit;

        sfx2D = gameObject.AddComponent<AudioSource>();
        sfx2D.playOnAwake = false;
        sfx2D.spatialBlend = 0f;
        beepClip = ProceduralAudio.Beep();
        explosionClip = ProceduralAudio.Explosion();
        ringClip = ProceduralAudio.PhoneRing();

        if (hissSource != null)
        {
            hissSource.clip = ProceduralAudio.Hiss();
            hissSource.loop = true;
            hissSource.spatialBlend = 1f;
            hissSource.minDistance = 0.6f;
            hissSource.maxDistance = 9f;
            hissSource.rolloffMode = AudioRolloffMode.Linear;
            hissSource.volume = 0.7f;
            hissSource.Play();
        }

        if (explosionLight != null) explosionLight.intensity = 0f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.82f, 0.85f, 0.72f);
        RenderSettings.fogDensity = 0.004f;

        if (randomSpawn) PlacePlayerInRandomRoom();
    }

    void PlacePlayerInRandomRoom()
    {
        if (playerRig == null)
        {
            var rigGo = GameObject.Find("XR Origin (XR Rig)") ?? GameObject.Find("FallbackCameraRig");
            if (rigGo != null) playerRig = rigGo.transform;
        }
        if (playerRig == null) return;

        Vector3 pickPos;
        float pickYaw;

        if (customSpawnPoints != null && customSpawnPoints.Length > 0)
        {
            var pt = customSpawnPoints[Random.Range(0, customSpawnPoints.Length)];
            SpawnRoomName = pt.name;
            pickPos = pt.position;
            pickYaw = pt.eulerAngles.y;
        }
        else
        {
            var spots = new (string name, Vector3 pos, float yaw)[]
            {
                ("Recámara Principal", new Vector3(-3.75f, 0.02f, 3.20f), 160f),
                ("Recámara 2",         new Vector3(-0.10f, 0.02f, 3.30f), 180f),
                ("Sala",               new Vector3( 0.00f, 0.02f, -4.85f), 0f),
                ("Baño",               new Vector3(-4.00f, 0.02f, 1.55f), 90f),
                ("Garaje",             new Vector3(-2.75f, 0.02f, -1.10f), 90f),
            };
            var pick = spots[Random.Range(0, spots.Length)];
            SpawnRoomName = pick.name;
            pickPos = pick.pos;
            pickYaw = pick.yaw;
        }

        var cc = playerRig.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        playerRig.position = pickPos;
        playerRig.rotation = Quaternion.Euler(0f, pickYaw, 0f);
        if (cc != null) cc.enabled = true;
        Debug.Log($"[FugaCero] Aparición aleatoria en: {SpawnRoomName} @ {pickPos}");
    }

    IEnumerator Start()
    {
        // Esperar a que el rig XR / simulador coloque la cámara
        yield return null;
        yield return new WaitForSeconds(0.25f);
        cam = Camera.main;
        if (ui != null)
        {
            ui.Init(cam);
            if (State == FugaState.Intro) ui.ShowIntro();
        }
    }

    // ---------------------------------------------------------------- Flujo

    public void StartGame(bool guided)
    {
        if (State != FugaState.Intro) return;
        GuidedMode = guided;
        State = FugaState.Playing;
        elapsed = 0f;
        if (ui != null)
        {
            ui.HideIntro();
            string loc = string.IsNullOrEmpty(SpawnRoomName) ? "" : $"Estás en: {SpawnRoomName}. ";
            ui.Toast(guided
                ? $"{loc}¡Huele a gas! Ve a la cocina y sigue el protocolo."
                : $"{loc}¡Huele a gas! Actúa correctamente antes de que se acabe el tiempo.");
        }
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadHouseScene(string sceneName)
    {
        if (Application.CanStreamedLevelBeLoaded(sceneName))
            SceneManager.LoadScene(sceneName);
        else
            Toast($"Escena '{sceneName}' no encontrada en Build Settings.");
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        HandleKeyboardShortcuts();

        Vector3 player = cam != null ? cam.transform.position : Vector3.zero;
        bool inside = IsInsideHouse(player);

        if (State == FugaState.Playing || State == FugaState.Evacuated)
        {
            float dt = Time.deltaTime;
            int openings = OpenWindowCount + (DoorOpen ? 1 : 0);
            GasLevel += (ValveClosed ? 0f : leakRate) * dt - openings * ventPerOpening * dt;
            GasLevel = Mathf.Clamp(GasLevel, 0f, 100f);
        }

        if (State == FugaState.Playing)
        {
            elapsed += Time.deltaTime;
            TimeLeft = Mathf.Max(0f, timeLimit - elapsed);

            if (inside && GasLevel >= 100f)
            {
                Lose(FugaOutcome.Intoxication, "El gas llenó la cocina y perdiste el conocimiento por intoxicación.");
            }
            else if (IsInSafeZone(player))
            {
                ReachedSafeZone = true;
                State = FugaState.Evacuated;
                evacuatedAt = Time.time;
                ElapsedAtEnd = elapsed;
                if (CalledBothServices) Win();
                else if (ui != null) ui.Toast("¡Estás a salvo! Usa el celular: [1/C] Bomberos y [2/V] Policía (o GATILLO en VR).");
            }
            else if (TimeLeft <= 0f)
            {
                if (inside) Lose(FugaOutcome.Timeout, "Se agotó el tiempo y seguías dentro de la casa con gas.");
                else { ElapsedAtEnd = elapsed; Win(); }
            }

            if (inside && GasLevel > 60f && Time.time >= nextBeep)
            {
                sfx2D.PlayOneShot(beepClip, 0.5f);
                nextBeep = Time.time + Mathf.Lerp(1.2f, 0.25f, (GasLevel - 60f) / 40f);
            }
        }
        else if (State == FugaState.Evacuated)
        {
            if (CalledBothServices || Time.time - evacuatedAt >= graceAfterEvacuation) Win();
        }

        UpdateAtmosphere(inside);
        if (ui != null) ui.Refresh(this, inside);
    }

    void HandleKeyboardShortcuts()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (State == FugaState.Intro)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame) StartGame(true);
            else if (kb.digit2Key.wasPressedThisFrame) StartGame(false);
        }
        if (kb.rKey.wasPressedThisFrame && State != FugaState.Intro) Restart();
    }

    void UpdateAtmosphere(bool inside)
    {
        float k = GasLevel / 100f;
        float fogK = Mathf.Clamp01((GasLevel - 45f) / 55f);
        float targetDensity = inside ? Mathf.Lerp(0.004f, 0.085f, fogK) : 0.002f;
        if (State == FugaState.Lost && Outcome == FugaOutcome.Explosion) targetDensity = 0.10f;
        RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetDensity, Time.deltaTime * 2f);

        if (gasParticles != null)
        {
            var em = gasParticles.emission;
            em.rateOverTime = ValveClosed ? 1.5f : Mathf.Lerp(6f, 22f, k);
        }
        if (hissSource != null)
        {
            float vol = (ValveClosed || State == FugaState.Lost) ? 0f : 0.75f;
            hissSource.volume = Mathf.MoveTowards(hissSource.volume, vol, Time.deltaTime);
        }
    }

    // ---------------------------------------------------------- Eventos

    public void Toast(string msg)
    {
        if (ui != null) ui.Toast(msg);
    }

    public void OnValveChanged(bool closed)
    {
        if (ui == null) return;
        ui.Toast(closed ? "Cerraste la llave de paso. La fuga se detuvo." : "Abriste la llave de paso: el gas vuelve a salir.");
    }

    public void OnOpeningChanged(Component opening, bool open)
    {
        if (ui == null) return;
        if (opening is SlidingWindow) ui.Toast(open ? "Ventana abierta: el gas empieza a dispersarse." : "Cerraste la ventana.");
        else if (opening is HingedDoor) ui.Toast(open ? "Puerta abierta. ¡Sal al punto de reunión!" : "Cerraste la puerta.");
    }

    /// <summary>Cualquier fuente de chispa dentro de la casa (apagador, celular...).</summary>
    public void Spark(string reason)
    {
        if (!AcceptsInput) return;
        if (GasLevel >= sparkThreshold)
        {
            Explode(reason);
        }
        else
        {
            UsedRiskInside = true;
            if (ui != null) ui.Toast("¡PELIGRO! Hubo poco gas y no explotó, pero NUNCA generes chispas durante una fuga.");
        }
    }

    public void UsePhone(Vector3 phonePosition) => CallEmergencyService(phonePosition, EmergencyService.Firefighters);

    public void CallEmergencyService(Vector3 phonePosition, EmergencyService service)
    {
        if (!AcceptsInput) return;
        if (IsInsideHouse(phonePosition))
        {
            Spark("Usaste el celular dentro de la casa: la batería y la pantalla pueden generar una chispa.");
            return;
        }
        if (service == EmergencyService.Firefighters && !CalledFirefighters)
        {
            CalledFirefighters = true;
            sfx2D.PlayOneShot(ringClip, 0.8f);
            if (ui != null) ui.Toast("¡Llamaste a BOMBEROS (911)! Unidad de fugas en camino.");
        }
        else if (service == EmergencyService.Police && !CalledPolice)
        {
            CalledPolice = true;
            sfx2D.PlayOneShot(ringClip, 0.8f);
            if (ui != null) ui.Toast("¡Llamaste a POLICÍA (911)! Patrulla en camino para acordonar.");
        }
    }

    // ---------------------------------------------------------- Final

    void Win()
    {
        if (State == FugaState.Won || State == FugaState.Lost) return;
        if (ElapsedAtEnd <= 0f) ElapsedAtEnd = elapsed;
        State = FugaState.Won;
        Outcome = FugaOutcome.Evacuated;
        EndReason = ReachedSafeZone
            ? "Llegaste al punto de reunión seguro."
            : "Saliste de la casa, pero no llegaste al punto de reunión.";
        if (ui != null) ui.ShowResults(this);
    }

    void Lose(FugaOutcome outcome, string reason)
    {
        if (State == FugaState.Won || State == FugaState.Lost) return;
        State = FugaState.Lost;
        Outcome = outcome;
        EndReason = reason;
        ElapsedAtEnd = elapsed;
        if (ui != null)
        {
            ui.Flash(outcome == FugaOutcome.Intoxication ? new Color(0.25f, 0.3f, 0.1f, 0.85f) : new Color(0f, 0f, 0f, 0.8f));
            StartCoroutine(ShowResultsDelayed(1.2f));
        }
    }

    void Explode(string reason)
    {
        if (State == FugaState.Won || State == FugaState.Lost) return;
        State = FugaState.Lost;
        Outcome = FugaOutcome.Explosion;
        EndReason = reason;
        ElapsedAtEnd = elapsed;
        UsedRiskInside = true;

        sfx2D.PlayOneShot(explosionClip, 1f);
        if (explosionParticles != null) explosionParticles.Play();
        if (gasParticles != null) gasParticles.Stop();
        RenderSettings.fogColor = new Color(1f, 0.45f, 0.1f);
        StartCoroutine(ExplosionFlash());
        if (ui != null) ui.Flash(new Color(1f, 0.35f, 0.05f, 0.9f));
        StartCoroutine(ShowResultsDelayed(2.2f));
    }

    IEnumerator ExplosionFlash()
    {
        if (explosionLight == null) yield break;
        float t = 0f;
        while (t < 1.6f)
        {
            t += Time.deltaTime;
            explosionLight.intensity = Mathf.Lerp(60f, 0f, t / 1.6f) * (0.8f + 0.2f * Mathf.Sin(t * 60f));
            yield return null;
        }
        explosionLight.intensity = 0f;
    }

    IEnumerator ShowResultsDelayed(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (ui != null) ui.ShowResults(this);
    }

    // ---------------------------------------------------------- Utilidades

    public bool IsInsideHouse(Vector3 p)
    {
        var b = houseBounds;
        return p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y < b.max.y + 0.5f;
    }

    public bool IsInSafeZone(Vector3 p)
    {
        var b = safeZone;
        return p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z;
    }

    /// <summary>Resultados: 4 pasos del protocolo.</summary>
    public bool[] StepResults()
    {
        bool noSpark = !UsedRiskInside;
        bool valveOk = ValveClosed;
        bool ventOk = AnyWindowEverOpened;
        bool exitOk = ReachedSafeZone && Outcome == FugaOutcome.Evacuated;
        return new[] { noSpark, valveOk, ventOk, exitOk };
    }

    public int Score()
    {
        int s = 0;
        foreach (var ok in StepResults()) if (ok) s += 25;
        return s;
    }
}
