using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEditor.Searcher;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Sistema de pila de objetos: abre la verja del techo, deja caer los objetos de la pool de forma caótica
/// y avisa cuando la pila se ha asentado (ahí arranca el timer). Se puede activar cuando el jugador mira
/// la zona de caída, al empezar la escena o desde otro sistema con StartDrop().
/// Colócalo en la zona de aparición, justo encima de la verja.
/// </summary>
public class PileDropper : MonoBehaviour
{
    public enum DropTrigger { Manual, OnStart, WhenLookedAt }

    struct Dropped
    {
        public Rigidbody body;
        public XRGrabInteractable grab;
    }

    [Header("Referencias")]
    [SerializeField] ObjectPool pool;
    [SerializeField] ObjectPool poolTier3;
    [SerializeField] PileGrate grate;
    [Tooltip("Punto hacia el que se gira la vista del jugador. Vacío = este objeto.")]
    [SerializeField] Transform lookTarget;
    [Tooltip("Vacío = se busca el XR Origin de la escena.")]
    [SerializeField] XROrigin xrOrigin;

    [Header("Inicio")]
    [Tooltip("Manual: otro sistema llama a StartDrop(). OnStart: al empezar la escena. WhenLookedAt: cuando el jugador mira la zona de caída.")]
    [SerializeField] DropTrigger trigger = DropTrigger.WhenLookedAt;
    [Tooltip("Espera desde que se activa hasta que se abre la verja.")]
    [SerializeField, Min(0f)] float startDelay = 0f;

    [Header("Activar al mirar")]
    [Tooltip("Punto del suelo donde cae la pila. Cuenta mirar a cualquier punto entre este y la verja.")]
    [SerializeField] Transform landingPoint;
    [Tooltip("Ángulo máximo entre la mirada y la zona de caída (grados).")]
    [SerializeField, Range(1f, 45f)] float lookAngle = 12f;
    [Tooltip("Segundos seguidos mirando para que se active.")]
    [SerializeField, Min(0f)] float lookTime = 0.4f;
    [Tooltip("Más lejos que esto no cuenta (m).")]
    [SerializeField, Min(0.5f)] float lookMaxDistance = 20f;

    [Header("Caída")]
    [Tooltip("Objetos que caen esta ronda. 0 = todos los que haya en la pool.")]
    [SerializeField, Min(0)] int dropCount = 0;
    [Tooltip("Tamaño de la zona donde aparecen los objetos, centrada en este objeto.")]
    [SerializeField] Vector3 spawnAreaSize = new Vector3(1.2f, 0.4f, 1.2f);
    [Tooltip("Tiempo aleatorio entre un objeto y el siguiente (mín, máx).")]
    [SerializeField] Vector2 spawnInterval = new Vector2(0.03f, 0.18f);
    [Tooltip("Velocidad lateral aleatoria máxima al aparecer (m/s).")]
    [SerializeField, Min(0f)] float sidewaysSpeed = 1.2f;
    [Tooltip("Velocidad inicial hacia abajo (m/s).")]
    [SerializeField, Min(0f)] float downSpeed = 1f;
    [Tooltip("Giro aleatorio máximo al aparecer (rad/s).")]
    [SerializeField, Min(0f)] float maxSpin = 6f;
    [Tooltip("Capas que cuentan como ocupadas al buscar hueco para un objeto nuevo.")]
    [SerializeField] LayerMask spawnBlockers = ~0;
    [Tooltip("Velocidad máxima con la que la física separa objetos solapados (m/s).")]
    [SerializeField, Min(0.1f)] float maxDepenetrationSpeed = 3f;
    [Tooltip("Frenado de giro al llegar al suelo. Sin él, los objetos redondos (rocas) ruedan sin parar.")]
    [SerializeField, Min(0f)] float landedAngularDamping = 5f;
    [Tooltip("Segundos tras aparecer en los que se aplica ese frenado (lo que tarda en llegar al suelo). En el aire giran libres.")]
    [SerializeField, Min(0f)] float landingDelay = 0.9f;

    [Header("Fin de la caída")]
    [Tooltip("Por debajo de esta velocidad un objeto se considera quieto (m/s).")]
    [SerializeField, Min(0f)] float settleSpeed = 0.15f;
    [Tooltip("Tiempo que tiene que estar todo quieto para dar la pila por terminada.")]
    [SerializeField, Min(0f)] float settleTime = 0.75f;
    [Tooltip("Si pasa este tiempo desde que cae el último objeto, se termina igualmente.")]
    [SerializeField, Min(0f)] float maxSettleWait = 8f;
    [SerializeField] bool closeGrateWhenDone = true;

    [Header("Vista del jugador")]
    [Tooltip("Gira al jugador hacia la caída al empezar. Puede seguir moviéndose y mirando. Con 'WhenLookedAt' no hace falta: ya está mirando.")]
    [SerializeField] bool redirectView = true;
    [Tooltip("Duración del giro. 0 = instantáneo.")]
    [SerializeField, Min(0f)] float redirectDuration = 0.4f;

    [Header("Eventos")]
    public UnityEvent onDropStarted;
    [Tooltip("La pila ha terminado de caer: aquí arranca el timer de la ronda.")]
    public UnityEvent onPileLanded;

    readonly List<Dropped> dropped = new List<Dropped>();
    readonly Dictionary<GameObject, float> radiusCache = new Dictionary<GameObject, float>();
    readonly Dictionary<Rigidbody, float> baseAngularDamping = new Dictionary<Rigidbody, float>();
    Coroutine routine;

    bool triggered;
    float lookTimer;

    public bool IsDropping => routine != null;

    public bool fiebreDeOroObj = false;
    private bool esCaidaDeOro = false;
    public int startOfTier3Obj = 30;

    void Start()
    {
        if (xrOrigin == null) xrOrigin = FindFirstObjectByType<XROrigin>();
        if (trigger == DropTrigger.OnStart)
        {
            triggered = true;
            StartDrop(startDelay);
        }
    }

    void Update()
    {
        if (fiebreDeOroObj)
        {
            fiebreDeOroObj = false;
            esCaidaDeOro = true;
            StartDrop();
        }

        if (trigger != DropTrigger.WhenLookedAt || triggered || routine != null) return;

        lookTimer = IsLookedAt() ? lookTimer + Time.deltaTime : 0f;
        if (lookTimer < lookTime) return;

        triggered = true;
        
        StartDrop(startDelay);
        
    }

    // Mira a algún punto de la columna que va del suelo de la caída a la verja.
    bool IsLookedAt()
    {
        Camera cam = xrOrigin != null && xrOrigin.Camera != null ? xrOrigin.Camera : Camera.main;
        if (cam == null) return false;

        Vector3 eye = cam.transform.position;
        Vector3 forward = cam.transform.forward;
        Vector3 bottom = landingPoint != null ? landingPoint.position : transform.position;
        float cosLimit = Mathf.Cos(lookAngle * Mathf.Deg2Rad);

        const int samples = 8;
        for (int i = 0; i <= samples; i++)
        {
            Vector3 to = Vector3.Lerp(bottom, transform.position, i / (float)samples) - eye;
            float distance = to.magnitude;
            if (distance < 0.01f || distance > lookMaxDistance) continue;
            if (Vector3.Dot(forward, to / distance) >= cosLimit) return true;
        }
        return false;
    }

    [ContextMenu("Soltar pila")]
    public void StartDrop() => StartDrop(0f);

    public void StartDrop(float delay)
    {
        if (!Application.isPlaying) return;
        if (pool == null)
        {
            Debug.LogError("PileDropper no tiene pool asignada.", this);
            return;
        }
        if (routine != null)
        {
            Debug.LogWarning("La pila ya está cayendo.", this);
            return;
        }
        routine = StartCoroutine(DropRoutine(delay));
    }

    /// <summary>Recoge los objetos a la pool y cierra la verja, listo para otra ronda (vuelve a activarse al mirar).</summary>
    [ContextMenu("Reiniciar pila")]
    public void ResetPile()
    {
        if (!Application.isPlaying) return;
        StopAllCoroutines();
        routine = null;
        triggered = false;
        lookTimer = 0f;
        dropped.Clear();
        if (pool != null) pool.ReturnAll();
        if (poolTier3 != null) poolTier3.ReturnAll();
        if (grate != null) grate.CloseInstant();
    }

    IEnumerator DropRoutine(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        onDropStarted?.Invoke();

        if (grate != null)
        {
            grate.Open();
            while (grate.IsMoving) yield return null;
        }

        dropped.Clear();
        int total = dropCount > 0 ? Mathf.Min(dropCount, pool.AvailableCount) : pool.AvailableCount;
        int totalTier3 = poolTier3.AvailableCount;


        Debug.Log("pila: empiezo caida, fiebre?" + esCaidaDeOro);

        if(esCaidaDeOro)
        {
            for (int i = 0; i < totalTier3; i++)
            {
                Debug.Log("pila: suelto objeto de oro");
                var go = poolTier3.Get();
                if (go == null) break;

                // Espera a que haya hueco: si aparece solapado, la física lo expulsa a gran velocidad.
                float radius = EstimateRadius(go);
                Vector3 position;
                float waitedForSpace = 0f;
                while (!TryFindFreeSpot(radius, out position) && waitedForSpace < 2f)
                {
                    waitedForSpace += Time.deltaTime;
                    yield return null;
                }

                Launch(go, position);
                yield return new WaitForSeconds(Random.Range(spawnInterval.x, spawnInterval.y));
            }
        }
        else
        {
            for (int i = 0; i < total; i++)
            {
                var go = pool.Get();
                if (go == null) break;

                // Espera a que haya hueco: si aparece solapado, la física lo expulsa a gran velocidad.
                float radius = EstimateRadius(go);
                Vector3 position;
                float waitedForSpace = 0f;
                while (!TryFindFreeSpot(radius, out position) && waitedForSpace < 2f)
                {
                    waitedForSpace += Time.deltaTime;
                    yield return null;
                }

                Launch(go, position);
                yield return new WaitForSeconds(Random.Range(spawnInterval.x, spawnInterval.y));
            }
        }
        float quiet = 0f, waited = 0f;
        while (quiet < settleTime && waited < maxSettleWait)
        {
            quiet = AllSettled() ? quiet + Time.deltaTime : 0f;
            waited += Time.deltaTime;
            yield return null;
        }

        if (closeGrateWhenDone && grate != null) grate.Close();
        routine = null;
        if(!esCaidaDeOro)
        {
            Debug.Log($"[Pila] Han caído {dropped.Count} objetos. Empieza la ronda.", this);
            onPileLanded?.Invoke();
        }
        else
        {
            Debug.Log("Fiebre de oro terminada");
        }
        
        esCaidaDeOro = false;
    }

    bool TryFindFreeSpot(float radius, out Vector3 position)
    {
        Vector3 half = spawnAreaSize * 0.5f;
        position = transform.position;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            var local = new Vector3(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y), Random.Range(-half.z, half.z));
            position = transform.position + transform.rotation * local;
            if (!Physics.CheckSphere(position, radius, spawnBlockers, QueryTriggerInteraction.Ignore))
                return true;
        }
        return false;
    }

    // Radio de una esfera que envuelve los colliders del objeto (funciona con el objeto desactivado).
    float EstimateRadius(GameObject go)
    {
        if (radiusCache.TryGetValue(go, out float cached)) return cached;

        float radius = 0.05f;
        foreach (var col in go.GetComponentsInChildren<Collider>(true))
        {
            if (col.isTrigger) continue;
            Transform t = col.transform;
            Vector3 s = t.lossyScale;
            s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            float maxScale = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            Vector3 center = Vector3.zero;
            float extent;

            switch (col)
            {
                case BoxCollider box:
                    center = box.center;
                    extent = Vector3.Scale(box.size, s).magnitude * 0.5f;
                    break;
                case SphereCollider sphere:
                    center = sphere.center;
                    extent = sphere.radius * maxScale;
                    break;
                case CapsuleCollider capsule:
                    center = capsule.center;
                    extent = Mathf.Max(capsule.height * 0.5f, capsule.radius) * maxScale;
                    break;
                case MeshCollider mesh when mesh.sharedMesh != null:
                    center = mesh.sharedMesh.bounds.center;
                    extent = Vector3.Scale(mesh.sharedMesh.bounds.extents, s).magnitude;
                    break;
                default:
                    extent = 0.3f;
                    break;
            }

            Vector3 offset = t.position + t.rotation * Vector3.Scale(center, s) - go.transform.position;
            radius = Mathf.Max(radius, offset.magnitude + extent);
        }

        radiusCache[go] = radius;
        return radius;
    }

    void Launch(GameObject go, Vector3 position)
    {
        go.transform.SetPositionAndRotation(position, Random.rotation);
        go.SetActive(true);

        if (!go.TryGetComponent(out Rigidbody rb)) return;

        // Caen desde varios metros: evita que los objetos finos atraviesen el suelo.
        if (rb.collisionDetectionMode == CollisionDetectionMode.Discrete)
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        // Si dos objetos se solapan, que se separen sin salir disparados.
        rb.maxDepenetrationVelocity = maxDepenetrationSpeed;

        if (!baseAngularDamping.TryGetValue(rb, out float baseDamping))
            baseAngularDamping[rb] = baseDamping = rb.angularDamping;
        rb.angularDamping = baseDamping;
        StartCoroutine(DampAfterLanding(rb, Mathf.Max(baseDamping, landedAngularDamping)));

        Vector2 side = Random.insideUnitCircle * sidewaysSpeed;
        rb.linearVelocity = new Vector3(side.x, -downSpeed, side.y);
        rb.angularVelocity = Random.insideUnitSphere * maxSpin;

        dropped.Add(new Dropped { body = rb, grab = go.GetComponent<XRGrabInteractable>() });
    }

    IEnumerator DampAfterLanding(Rigidbody rb, float damping)
    {
        yield return new WaitForSeconds(landingDelay);
        if (rb != null) rb.angularDamping = damping;
    }

    bool AllSettled()
    {
        float limit = settleSpeed * settleSpeed;
        foreach (var d in dropped)
        {
            if (d.body == null || !d.body.gameObject.activeInHierarchy) continue; // roto o recogido
            if (d.grab != null && d.grab.isSelected) continue;                     // lo tiene el jugador
            if (d.body.position.y < transform.position.y - 30f) continue;          // se ha caído del mapa
            if (d.body.isKinematic || d.body.IsSleeping()) continue;
            if (d.body.linearVelocity.sqrMagnitude > limit) return false;
        }
        return true;
    }

    void OnDrawGizmos()
    {
        if (landingPoint != null)
        {
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.8f);
            Gizmos.DrawLine(landingPoint.position, transform.position);
            Gizmos.DrawWireSphere(landingPoint.position, 0.15f);
        }

        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, spawnAreaSize);
    }
}
