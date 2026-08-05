using UnityEngine;

[System.Serializable]
public class DialogueGroup
{
    public DialogueType type;

    [TextArea(2, 5)]
    public string[] lines;
}