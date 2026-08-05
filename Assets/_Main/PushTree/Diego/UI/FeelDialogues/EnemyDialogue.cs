using System.Collections.Generic;
using UnityEngine;

public class EnemyDialogue : MonoBehaviour
{
    [SerializeField]
    private DialogueGroup[] groups;
    
    public string GetRandomLine(DialogueType type)
    {
        foreach (DialogueGroup group in groups)
        {
            if (group.type == type)
            {
                if (group.lines == null || group.lines.Length == 0)
                    return "";

                int random = Random.Range(0, group.lines.Length);

                return group.lines[random];
            }
        }

        return "";
    }

    public string GetRandomLine()
    {
        List<string> allLines = new List<string>();

        foreach (DialogueGroup group in groups)
        {
            if (group.lines == null)
                continue;

            allLines.AddRange(group.lines);
        }

        if (allLines.Count == 0)
            return "";

        int random = Random.Range(0, allLines.Count);

        return allLines[random];
    }
}