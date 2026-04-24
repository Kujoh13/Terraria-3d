using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class ItemData : ScriptableObject
{
    public int id;
    public string itemName;
    public string description;
    public int maxStack;
    public int row, col;
    public List<ItemRecipe> recipe;
    public ItemData craftingStation;
}

[Serializable]
public struct ItemRecipe
{
    public int id;
    public int amount;
} 