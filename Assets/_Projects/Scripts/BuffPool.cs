using System.Collections.Generic;
using UnityEngine;

// Kartlarda çıkabilecek buff'ların listesi. Tek bir asset; tüm arenalar aynı havuzu kullanabilir.
[CreateAssetMenu(menuName = "Roguelite/Buff Pool", fileName = "BuffPool")]
public class BuffPool : ScriptableObject
{
    public List<BuffDefinition> buffs = new List<BuffDefinition>();
}
