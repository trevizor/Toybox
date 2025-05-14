using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]

public class DialogData
{
    public string name;
    public string required_tags;
    public string prohibited_tags;
    public string dialog_sequence;
    public string reward_tags;
    public string after_response_dialog;
    public string negative_rewards;
    public string repeatable;
    public string next_dialog;
}