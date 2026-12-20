using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StatusDatabase", menuName = "Roll && Ruin/Status Database")]
public class StatusDatabase : ScriptableObject
{
    public List<StatusDefinition> statuses = new List<StatusDefinition>();

    private Dictionary<string, StatusDefinition> lookup;

    public StatusDefinition GetById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (lookup == null)
        {
            lookup = new Dictionary<string, StatusDefinition>();
            foreach (var s in statuses)
            {
                if (s != null && !string.IsNullOrEmpty(s.id) && !lookup.ContainsKey(s.id))
                {
                    lookup.Add(s.id, s);
                }
            }
        }

        lookup.TryGetValue(id, out var def);
        return def;
    }
}