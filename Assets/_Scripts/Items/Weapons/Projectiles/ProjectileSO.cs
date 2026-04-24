using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProjectileSO", menuName = "Data/ProjectileSO")]
public class ProjectileSO : ScriptableObject
{
    public List<Projectile> projectiles;
}