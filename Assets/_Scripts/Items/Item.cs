using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class Item : ScriptableObject
{
    public int id;
    public string itemName;
    public string description;
    public int maxStack;
    public int row, col;
    public List<ItemRecipe> recipe;
    public CraftingStationItem craftingStation;
}

[Serializable]
public struct ItemRecipe
{
    public Item item;
    public int amount;
} 