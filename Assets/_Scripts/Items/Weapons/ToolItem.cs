using UnityEngine;

[CreateAssetMenu(menuName = "Items/Tool")]
public class ToolItem : WeaponItem
{
    public int power;
    public ToolBehaviour toolBehaviour;
}