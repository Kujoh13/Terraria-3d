using UnityEngine;

[CreateAssetMenu(fileName = "ItemDropSettings", menuName = "Item Drop/ItemDropSettings")]
public class ItemDropSettings : ScriptableObject
{
    [Header("Pickup")]
    public float pickupRange = 3f;
    public float moveSpeed = 5f;

    [Header("Stacking")]
    public float mergeRadius = 1.5f;
    public float mergeInterval = 0.5f;
    public float dropTime = 2f;

    [Header("Visual")]
    public float floatAmplitude = 0.1f;
    public float floatSpeed = 2f;
    public float rotateSpeed = 120f;
}
