using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Esfera física que sigue a una mano o mando para apartar objetos con las manos (rebuscar en la pila).
/// No choca con el propio jugador ni con los objetos que se están sujetando.
/// Ponlo en cada mano y en cada mando del XR Origin.
/// </summary>
public class HandPusher : MonoBehaviour
{
    [SerializeField, Min(0.01f)] float radius = 0.07f;
    [Tooltip("Desplazamiento local respecto a la mano.")]
    [SerializeField] Vector3 offset = Vector3.zero;
    [Tooltip("Interactores de esta mano. Vacío = se buscan en los hijos.")]
    [SerializeField] XRBaseInteractor[] interactors = new XRBaseInteractor[0];
    [Tooltip("Si la mano salta más que esto en un paso de física, se teletransporta sin empujar (m).")]
    [SerializeField, Min(0.05f)] float teleportDistance = 0.5f;

    static readonly List<HandPusher> all = new List<HandPusher>();
    static readonly HashSet<IXRSelectInteractable> held = new HashSet<IXRSelectInteractable>();
    static readonly List<IXRSelectInteractable> released = new List<IXRSelectInteractable>();
    static float lastCleanup = -1f;

    Rigidbody body;
    SphereCollider sphere;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        all.Clear();
        held.Clear();
        lastCleanup = -1f;
    }

    void Awake()
    {
        if (interactors == null || interactors.Length == 0)
            interactors = GetComponentsInChildren<XRBaseInteractor>(true);

        var go = new GameObject($"HandPusher ({name})");
        go.SetActive(false);
        body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        sphere = go.AddComponent<SphereCollider>();
        sphere.radius = radius;
    }

    void OnEnable()
    {
        all.Add(this);
        foreach (var interactor in interactors)
            if (interactor != null) interactor.selectEntered.AddListener(OnSelectEntered);

        // Las colisiones ignoradas se pierden al desactivar el collider: se vuelven a aplicar al activarlo.
        body.transform.position = Target;
        body.gameObject.SetActive(true);
        IgnorePlayer();
        foreach (var h in held) SetIgnore(h, true);
    }

    void OnDisable()
    {
        all.Remove(this);
        foreach (var interactor in interactors)
            if (interactor != null) interactor.selectEntered.RemoveListener(OnSelectEntered);
        if (body != null) body.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (body != null) Destroy(body.gameObject);
    }

    Vector3 Target => transform.TransformPoint(offset);

    void FixedUpdate()
    {
        Vector3 target = Target;
        // Un salto grande (teletransporte, pérdida de tracking) no es un aspaviento:
        // se mueve sin barrer el camino para no lanzar los objetos por los aires.
        if ((target - body.position).sqrMagnitude > teleportDistance * teleportDistance)
            body.position = target;
        else
            body.MovePosition(target);

        ReleaseDropped();
    }

    void IgnorePlayer()
    {
        var origin = GetComponentInParent<XROrigin>();
        if (origin == null) return;
        foreach (var c in origin.GetComponentsInChildren<Collider>(true))
            Physics.IgnoreCollision(sphere, c, true);
    }

    static void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (!(args.interactableObject is XRGrabInteractable grab) || !held.Add(grab)) return;
        foreach (var p in all) p.SetIgnore(grab, true);
    }

    // Cuando se suelta un objeto, la mano vuelve a poder empujarlo.
    static void ReleaseDropped()
    {
        if (lastCleanup == Time.fixedTime) return;
        lastCleanup = Time.fixedTime;

        released.Clear();
        foreach (var h in held)
            if ((h as Object) == null || !h.isSelected) released.Add(h);

        foreach (var h in released)
        {
            held.Remove(h);
            if ((h as Object) == null) continue;
            foreach (var p in all) p.SetIgnore(h, false);
        }
    }

    void SetIgnore(IXRSelectInteractable interactable, bool ignore)
    {
        if (sphere == null || !sphere.gameObject.activeInHierarchy) return;
        foreach (var c in interactable.colliders)
            if (c != null) Physics.IgnoreCollision(sphere, c, ignore);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.6f);
        Gizmos.DrawWireSphere(transform.TransformPoint(offset), radius);
    }
}
