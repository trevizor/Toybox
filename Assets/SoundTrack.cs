using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SoundTrack object", menuName = "BGM Track", order = 1)]
public class SoundTrack : ScriptableObject
{
    public string title = "untitled";
    public AudioClip intro;
    public AudioClip[] baseMusic;
    public AudioClip dangerBeat;
    public AudioClip outro;
}
