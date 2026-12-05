using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

public class ScalePlate : MonoBehaviour
{
    [Tooltip("Hijo de la viga, en el extremo del que cuelga este plato.")]
    [SerializeField] Transform hangPoint;
    [Tooltip("Centro del plato, donde se posa el objeto.")]
    [SerializeField] Transform itemAnchor;
    [Tooltip("Zona encima del plato donde debe estar el objeto para poder colocarlo.")]
    [SerializeField] ItemZone placeZone;
    [Tooltip("Objeto con el aviso (p. ej. un Canvas World Space). Se activa solo.")]
    [SerializeField] GameObject promptRoot;
    [Tooltip("Acción del gatillo derecho (p. ej. XRI Right Interaction/Activate).")]
    [SerializeField] InputActionReference placeAction;

    readonly List<Item> found = new List<Item>();
    Vector3 hangOffset;
    bool placing;

    public Item Placed { get; private set; }
    public float Mass => Placed != null ? Placed.Mass : 0f;

    void Start()
    {
        hangOffset = transform.position - hangPoint.position;
        if (promptRoot != null) promptRoot.SetActive(false);
    }

    void OnEnable()
    {
        if (placeAction != null) placeAction.action.Enable();
    }

    void Update()
    {
        if (placing) return;

        Item candidate = null;
        if (Placed == null)
        {
            placeZone.Query(found);
            foreach (var it in found)
                if (it.IsHeld) { candidate = it; break; }
        }

        bool show = candidate != null;
        if (promptRoot != null && promptRoot.activeSelf != show)
            promptRoot.SetActive(show);

        if (show && placeAction != null && placeAction.action.WasPressedThisFrame())
            StartCoroutine(PlaceRoutine(candidate));
    }

    void LateUpdate()
    {
        transform.position = hangPoint.position + hangOffset;
    }

    IEnumerator PlaceRoutine(Item item)
    {
        placing = true;
        if (promptRoot != null) promptRoot.SetActive(false);

        var grab = item.Grab;
        var interactor = grab.firstInteractorSelecting;
        if (interactor != null) grab.interactionManager.SelectExit(interactor, grab);
        yield return null;

        if (item == null) { placing = false; yield break; }

        item.transform.SetParent(itemAnchor, true);
        item.transform.position = itemAnchor.position;
        Physics.SyncTransforms();
        float lift = itemAnchor.position.y - item.GetBounds().min.y;
        item.transform.position += Vector3.up * lift;

        item.Body.constraints = RigidbodyConstraints.FreezeAll;
        Placed = item;
        grab.selectEntered.AddListener(OnPlacedItemGrabbed);

        placing = false;
    }

    void OnPlacedItemGrabbed(SelectEnterEventArgs args)
    {
        if (Placed == null) return;
        var item = Placed;
        item.Grab.selectEntered.RemoveListener(OnPlacedItemGrabbed);
        item.Body.constraints = RigidbodyConstraints.None;
        item.transform.SetParent(null, true);
        Placed = null;
    }
}