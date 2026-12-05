using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public enum StressResult { Ok, Cracked, Broken }
public enum DefectMode { Random, ForceGood, ForceDefective }

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class Item : MonoBehaviour
{
    [SerializeField] ItemData data;
    [Tooltip("Random usa la probabilidad del ItemData. Los otros sirven para probar.")]
    [SerializeField] DefectMode defectMode = DefectMode.Random;

    public UnityEvent onCracked;
    public UnityEvent onBroken;

    Rigidbody rb;
    XRGrabInteractable grab;

    public ItemData Data => data;
    public Rigidbody Body => rb;
    public XRGrabInteractable Grab => grab;
    public float Mass => rb.mass;
    public bool IsHeld => grab != null && grab.isSelected;
    public bool IsDefective { get; private set; }
    public int StressCount { get; private set; }
    public bool IsBroken { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
        RollDefect();
    }

    void RollDefect()
    {
        switch (defectMode)
        {
            case DefectMode.ForceGood: IsDefective = false; break;
            case DefectMode.ForceDefective: IsDefective = true; break;
            default: IsDefective = data != null && Random.value < data.defectChance; break;
        }
    }

    public void Setup(ItemData newData) => data = newData;

    public void InheritState(Item other)
    {
        IsDefective = other.IsDefective;
        StressCount = other.StressCount;
    }

    public StressResult RegisterStress()
    {
        if (IsBroken) return StressResult.Broken;
        StressCount++;

        if (!IsDefective) return StressResult.Ok;

        if (StressCount == 1)
        {
            if (data != null && data.crackClip != null)
                AudioSource.PlayClipAtPoint(data.crackClip, transform.position);
            onCracked?.Invoke();
            return StressResult.Cracked;
        }

        Break();
        return StressResult.Broken;
    }

    void Break()
    {
        IsBroken = true;
        if (data != null)
        {
            if (data.breakClip != null)
                AudioSource.PlayClipAtPoint(data.breakClip, transform.position);
            if (data.brokenPrefab != null)
                Instantiate(data.brokenPrefab, transform.position, transform.rotation);
        }
        onBroken?.Invoke();
        Destroy(gameObject);
    }

    public Bounds GetBounds()
    {
        var cols = GetComponentsInChildren<Collider>();
        if (cols.Length == 0) return new Bounds(transform.position, Vector3.zero);
        var b = cols[0].bounds;
        for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);
        return b;
    }
}
