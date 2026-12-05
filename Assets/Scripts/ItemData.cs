using UnityEngine;

public enum EquipSlot { None, Head, Torso, Shoulders, Legs, Hands, Weapon }
public enum WeaponClass { None, Sword, Dagger, Axe, Spear, Bow }

[CreateAssetMenu(fileName = "NewItem", menuName = "Tienda/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Identidad")]
    public string displayName = "Objeto";
    public EquipSlot slot = EquipSlot.Weapon;
    public WeaponClass weaponClass = WeaponClass.None;
    [Min(1)] public int tier = 1;

    [Header("Propiedades")]
    [Tooltip("Solo los objetos metálicos se pueden probar en el yunque.")]
    public bool isMetal = true;
    [Range(0f, 1f)]
    [Tooltip("Probabilidad de que cada unidad de este objeto venga agrietada de fábrica.")]
    public float defectChance = 0.25f;

    [Header("Mejora")]
    [Tooltip("Versión del siguiente tier (hierro -> acero). Vacío = no se puede mejorar más.")]
    public ItemData upgradedVersion;

    [Header("Prefabs")]
    [Tooltip("Prefab del objeto en el mundo. Debe tener el componente Item.")]
    public GameObject worldPrefab;
    [Tooltip("Opcional: lo que aparece cuando se rompe (trozos).")]
    public GameObject brokenPrefab;

    [Header("Sonidos")]
    public AudioClip crackClip;
    public AudioClip breakClip;

    public bool IsEdged =>
        weaponClass == WeaponClass.Sword || weaponClass == WeaponClass.Dagger ||
        weaponClass == WeaponClass.Axe || weaponClass == WeaponClass.Spear;

    public bool IsBow => weaponClass == WeaponClass.Bow;

    public bool CanBeUpgraded => upgradedVersion != null && upgradedVersion.worldPrefab != null;
}
