using UnityEngine;

public static class ItemUpgrader
{
    public static Item Upgrade(Item old)
    {
        if (old == null || old.Data == null || !old.Data.CanBeUpgraded) return null;

        var next = old.Data.upgradedVersion;
        var go = Object.Instantiate(next.worldPrefab, old.transform.position, old.transform.rotation);
        var item = go.GetComponent<Item>();
        if (item == null)
        {
            Debug.LogError($"El worldPrefab de '{next.name}' no tiene el componente Item.", next);
            Object.Destroy(go);
            return null;
        }

        item.Setup(next);
        item.InheritState(old);
        Object.Destroy(old.gameObject);
        return item;
    }
}
