using System;
using UnityEngine;

// One text box shown before a level starts
[Serializable]
public class IntroLine
{
    [Tooltip("Name above the text. When empty the unit's name is used, and with no unit the line is narration.")]
    public string speaker;
    [Tooltip("Optional. Shows this unit's portrait beside the text.")]
    public UnitData unit;
    [TextArea(2, 5)] public string text;
}
