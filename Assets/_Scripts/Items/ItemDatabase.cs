using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Database/Items")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemData> items;
}