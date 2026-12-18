using System;
using UnityEngine;

public enum TrainerGesture { Talk, Point, Nod, Shake, ThumbsUp, Wave }

[Serializable]
public class TrainerLine
{
    public AudioClip clip;
    [TextArea] public string text;
    public TrainerGesture gesture;

    public bool IsEmpty => clip == null && string.IsNullOrEmpty(text);
}
