using UnityEngine;

/// <summary>
/// Mantiene la colisión física del jugador sincronizada con la cámara (tanto en VR como en
/// el XR Device Simulator con WASD) para que nunca atraviese muros, puertas cerradas ni muebles.
/// </summary>
public class PlayerCollisionEnforcer : MonoBehaviour
{
    public float radius = 0.26f;
    public float height = 1.75f;
    public float skin = 0.02f;

    CharacterController cc;
    CapsuleCollider probe;
    Camera cam;
    readonly Collider[] hits = new Collider[32];

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.radius = radius;
            cc.height = height;
            cc.stepOffset = 0.25f;
            cc.skinWidth = 0.04f;
        }

        // Cápsula auxiliar para resolver penetraciones cuando el simulador mueve la cámara directo
        var probeGo = new GameObject("_PlayerCollisionProbe");
        probeGo.transform.SetParent(transform, false);
        probe = probeGo.AddComponent<CapsuleCollider>();
        probe.radius = radius;
        probe.height = height;
        probe.isTrigger = true;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // 1. Sincronizar el CharacterController con la posición XZ de la cabeza
        Vector3 localCam = transform.InverseTransformPoint(cam.transform.position);
        if (cc != null)
        {
            cc.height = Mathf.Clamp(localCam.y + 0.15f, 1.2f, 2.0f);
            cc.center = new Vector3(localCam.x, cc.height * 0.5f, localCam.z);
        }

        // 2. Resolver penetración contra muros, puertas cerradas y muebles (ej. movimiento HMD del simulador)
        Vector3 camPos = cam.transform.position;
        float floorY = transform.position.y;
        Vector3 p0 = new Vector3(camPos.x, floorY + radius + 0.12f, camPos.z);
        Vector3 p1 = new Vector3(camPos.x, floorY + height - radius, camPos.z);

        probe.transform.position = new Vector3(camPos.x, floorY + height * 0.5f, camPos.z);
        probe.transform.rotation = Quaternion.identity;

        for (int iter = 0; iter < 3; iter++)
        {
            int count = Physics.OverlapCapsuleNonAlloc(p0, p1, radius + skin, hits, ~0, QueryTriggerInteraction.Ignore);
            Vector3 totalPush = Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                var other = hits[i];
                if (other == null || other == probe || other == cc) continue;
                if (other.transform.IsChildOf(transform)) continue; // Ignora manos/objetos tomados

                if (Physics.ComputePenetration(
                    probe, probe.transform.position, probe.transform.rotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 dir, out float dist))
                {
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.0001f)
                        totalPush += dir.normalized * (dist + 0.002f);
                }
            }

            if (totalPush.sqrMagnitude < 0.00001f) break;

            transform.position += totalPush;
            p0 += totalPush;
            p1 += totalPush;
            probe.transform.position += totalPush;
        }
    }
}
