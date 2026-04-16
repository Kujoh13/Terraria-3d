using System.Collections.Generic;
using UnityEngine;

public abstract class ToolBehaviour : ScriptableObject
{
    public abstract void Use(float range, int power, Camera camera, LayerMask groundMask, World world);
}
