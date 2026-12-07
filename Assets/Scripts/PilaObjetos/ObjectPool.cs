using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Pool de objetos que ya están creados en la escena (no se instancian en runtime).
/// Los objetos son hijos de este GameObject y esperan desactivados hasta que se piden con Get().
/// </summary>
public class ObjectPool : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public GameObject prefab;
        [Min(0)] public int count = 1;
    }

    [Tooltip("Qué objetos forman la pool. Tras cambiarla, usa 'Regenerar pool' en el menú contextual del componente.")]
    [SerializeField] List<Entry> composition = new List<Entry>();

    [Tooltip("Objetos de la pool ya colocados en la escena. Se rellena con 'Regenerar pool'.")]
    [SerializeField] List<GameObject> objects = new List<GameObject>();

    readonly List<GameObject> available = new List<GameObject>();
    readonly HashSet<GameObject> inUse = new HashSet<GameObject>();
    readonly List<GameObject> scratch = new List<GameObject>();

    /// <summary>Objetos de la pool que siguen existiendo (los rotos o mejorados se destruyen).</summary>
    public int Count
    {
        get
        {
            int n = 0;
            foreach (var go in objects) if (go != null) n++;
            return n;
        }
    }

    public int AvailableCount
    {
        get
        {
            available.RemoveAll(go => go == null);
            return available.Count;
        }
    }

    void Awake()
    {
        foreach (var go in objects)
        {
            if (go == null) continue;
            Park(go);
            available.Add(go);
        }
    }

    /// <summary>Saca un objeto al azar de la pool. Lo devuelve desactivado: quien lo pide lo coloca y lo activa.</summary>
    public GameObject Get()
    {
        available.RemoveAll(go => go == null);
        if (available.Count == 0) return null;

        int i = Random.Range(0, available.Count);
        var go = available[i];
        available[i] = available[available.Count - 1];
        available.RemoveAt(available.Count - 1);
        inUse.Add(go);
        return go;
    }

    /// <summary>Devuelve un objeto a la pool: se desactiva y vuelve a su sitio.</summary>
    public void Return(GameObject go)
    {
        if (go == null || !inUse.Remove(go)) return;
        Park(go);
        available.Add(go);
    }

    /// <summary>Recoge todos los objetos que están fuera (para empezar otra ronda).</summary>
    public void ReturnAll()
    {
        scratch.Clear();
        scratch.AddRange(inUse);
        foreach (var go in scratch) Return(go);
        inUse.RemoveWhere(go => go == null);
    }

    void Park(GameObject go)
    {
        go.SetActive(false);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
    }

#if UNITY_EDITOR
    [ContextMenu("Regenerar pool")]
    public void RebuildInEditor()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("La pool solo se puede regenerar fuera de Play.", this);
            return;
        }

        for (int i = transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);

        Undo.RecordObject(this, "Regenerar pool");
        objects.Clear();

        foreach (var entry in composition)
        {
            if (entry.prefab == null) continue;
            for (int n = 0; n < entry.count; n++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab, transform);
                go.name = $"{entry.prefab.name} {n + 1:00}";
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.SetActive(false);
                Undo.RegisterCreatedObjectUndo(go, "Regenerar pool");
                objects.Add(go);
            }
        }

        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log($"Pool regenerada con {objects.Count} objetos.", this);
    }
#endif
}
