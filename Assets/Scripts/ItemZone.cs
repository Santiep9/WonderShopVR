using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ItemZone : MonoBehaviour
{
    static readonly Collider[] buffer = new Collider[64];
    static readonly List<Item> temp = new List<Item>();

    BoxCollider box;

    void Awake() => box = GetComponent<BoxCollider>();

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    public void Query(List<Item> results)
    {
        results.Clear();
        if (box == null) box = GetComponent<BoxCollider>();

        Vector3 s = box.transform.lossyScale;
        Vector3 half = new Vector3(
            Mathf.Abs(box.size.x * s.x),
            Mathf.Abs(box.size.y * s.y),
            Mathf.Abs(box.size.z * s.z)) * 0.5f;
        Vector3 center = box.transform.TransformPoint(box.center);

        int n = Physics.OverlapBoxNonAlloc(center, half, buffer, box.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var item = buffer[i].GetComponentInParent<Item>();
            if (item != null && !results.Contains(item))
                results.Add(item);
        }
    }

    public bool Contains(Item item)
    {
        Query(temp);
        return temp.Contains(item);
    }

    void OnDrawGizmos()
    {
        var b = GetComponent<BoxCollider>();
        if (b == null) return;
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
        Gizmos.matrix = b.transform.localToWorldMatrix;
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
