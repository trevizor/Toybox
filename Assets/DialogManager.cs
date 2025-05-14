using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public struct DialogParsedData
{
    public string name;
    public string[] required_tags;
    public string[] prohibited_tags;
    public string[] rewards;
    public string[] phrases;
    public string[] after_response_dialog;
    public string[] negative_rewards;
    public bool repeatable;
    public string next_dialog;
}

public class DialogManager : MonoBehaviour
{
    private DialogTable dialogTable;
    public List<string> dialog_queue = new List<string>();
    public List<string> priority_queue = new List<string>();
    public List<DialogParsedData> dialogs;
    public DialogParsedData currentDialog;
    public bool hasDialog = false;
    public DialogInterfaceController dialogInterface;
    public PlayerManager pm;
    private bool hasInit = false;
    public bool fastMode = false;
    public bool disableDialogs = false;
    // Start is called before the first frame update
    void Start()
    {
        if (hasInit) return;
        pm = GameManager.Instance.player;
        GameManager.Instance.dialogManager = this;
        dialogInterface = pm.dialogInterface;
        LoadDialogAssets();
        hasInit = true;
        dialog_queue = SaveManager.Instance.currentPlayerProgress.dialog_queue;
        updateAvailableDialogs();
        
        //this invoke right here should be controlled by other things in the scene, like the game manager or some other thing
        //Invoke(nameof(checkIfWeCanTriggerDialog), 10f);
    }

    public DialogParsedData GetDialogByName(string _title)
    {
        GetAllDialogs();
        DialogParsedData nDialog = new DialogParsedData();
        nDialog.name = "not_found";
        foreach (DialogData data in dialogTable.table)
        {
            if (data.name.ToUpper() == _title.ToUpper())
            {
                nDialog.phrases = data.dialog_sequence.Replace(" ", "").Split(",");
                nDialog.rewards = data.reward_tags.Replace(" ", "").Split(",");
                nDialog.after_response_dialog = data.after_response_dialog.Replace(" ", "").Split(",");
                nDialog.negative_rewards = (data.negative_rewards != "") ? data.negative_rewards.Replace(" ", "").Split(",") : new string[0];
                nDialog.repeatable = data.repeatable == "TRUE" ? true : false;
                nDialog.next_dialog = data.next_dialog;
                nDialog.name = data.name;
                break;
            }
        }
        if (nDialog.name == "not_found")
        {
            nDialog.name = _title;
            nDialog.phrases = new string[] { _title };
            nDialog.required_tags = new string[] { "FORCED_ONLY" };
        }
        return nDialog;
    }

    public void SetFastMode(bool _target)
    {
        fastMode = _target;
    }

    public void LoadDialogAssets()
    {
        TextAsset file;
        string loadedJson;
        file = Resources.Load("Dialog/main_dialog") as TextAsset;
        loadedJson = file.ToString();
        string convertedFile = "{\"table\":" + loadedJson + "}"; //this gambiarra makes my life easier
        dialogTable = JsonUtility.FromJson<DialogTable>(convertedFile);
    }

    public void TriggerQueueDialog()
    {
        if (hasDialog) return;
        while (dialog_queue.IndexOf("") != -1)
        {
            dialog_queue.Remove("");
        }
        SaveManager.Instance.currentPlayerProgress.dialog_queue = dialog_queue;
        if (dialog_queue.Count > 0)
        {
            dialog_queue = dialog_queue.Distinct().ToList();
            //Debug.Log("forced dialog: " + dialog_queue[0]);
            if (SaveManager.Instance.HasPastDialog(dialog_queue[0]))
            {
                dialog_queue.RemoveAt(0);
                SaveManager.Instance.currentPlayerProgress.dialog_queue = dialog_queue;
                checkIfWeCanTriggerDialog();
                return;
            }
            StartForcedDialog(dialog_queue[0], true);
            if (hasDialog)
            {
                SaveManager.Instance.currentPlayerProgress.dialog_queue = dialog_queue;
            }
        } else
        {
            if(dialogs.Count > 3)
            {
                Invoke(nameof(checkIfWeCanTriggerDialog), Random.Range(30f, 90f));
            }
        }
    }

    public void checkIfWeCanTriggerDialog()
    {
        updateAvailableDialogs();
        if (!hasDialog) getNewDialog();
    }
    void GetAllDialogs()
    {
        if (dialogTable == null) LoadDialogAssets();
        dialogs = new List<DialogParsedData>();
        foreach (DialogData data in dialogTable.table)
        {

            DialogParsedData nDialog = new DialogParsedData();
            nDialog.required_tags = data.required_tags.Replace(" ", "").Split(",");
            nDialog.prohibited_tags = data.prohibited_tags.Replace(" ", "").Split(",");
            nDialog.phrases = data.dialog_sequence.Replace(" ", "").Split(",");
            nDialog.rewards = data.reward_tags.Replace(" ", "").Split(",");
            nDialog.after_response_dialog = data.after_response_dialog.Replace(" ", "").Split(",");
            nDialog.negative_rewards = (data.negative_rewards != "") ? data.negative_rewards.Replace(" ", "").Split(",") : new string[0];
            nDialog.repeatable = data.repeatable == "TRUE" ? true : false;
            nDialog.next_dialog = data.next_dialog;
            nDialog.name = data.name;
            dialogs.Add(nDialog);
        }
        //Debug.Log("got all dialogs");
    }
    void updateAvailableDialogs()
    {
        if (dialogTable == null) LoadDialogAssets();
        dialogs = new List<DialogParsedData>();
        foreach (DialogData data in dialogTable.table)
        {
            bool hasAlltags = true;
            DialogParsedData nDialog = new DialogParsedData();
            nDialog.required_tags = data.required_tags.Replace(" ", "").Split(",");
            nDialog.prohibited_tags = data.prohibited_tags.Replace(" ", "").Split(",");
            if (SaveManager.Instance.HasPastDialog(data.name)) hasAlltags = false;
            if (hasAlltags)
            {
                foreach (string tag in nDialog.prohibited_tags)
                {
                    if (tag != "" && SaveManager.Instance.hasTag(tag)) hasAlltags = false;
                }
            }
            if (hasAlltags)
            {
                foreach (string tag in nDialog.required_tags)
                {
                    if (tag != "" && !SaveManager.Instance.hasTag(tag)) {
                        hasAlltags = false;
                        break;
                    }
                    
                }
            }
            if (hasAlltags)
            {
                nDialog.phrases = data.dialog_sequence.Replace(" ", "").Split(",");
                nDialog.rewards = data.reward_tags.Replace(" ", "").Split(",");
                nDialog.after_response_dialog = data.after_response_dialog.Replace(" ", "").Split(",");
                nDialog.negative_rewards = (data.negative_rewards != "") ? data.negative_rewards.Replace(" ", "").Split(",") : new string[0];
                nDialog.repeatable = data.repeatable == "TRUE" ? true : false;
                nDialog.next_dialog = data.next_dialog;
                nDialog.name = data.name;
                dialogs.Add(nDialog);
            }
        }
    }

    public void DebugGetNewDialog()
    {
        updateAvailableDialogs();
        getNewDialog();
    }

    public void StartForcedDialog(string _dialogName, bool forceSingleLineDialog = false)
    {
        if (dialogTable == null) LoadDialogAssets();
        if (_dialogName == "") return; //this is WRONG
        if (!dialogInterface)
        {
            pm = GameManager.Instance.player;
            dialogInterface = pm.dialogInterface;
        }
        if (disableDialogs) return;
        if (hasDialog) {
            if (dialogInterface.currentDialog.name == _dialogName)
            {
                if (dialog_queue.IndexOf(_dialogName) != -1)
                {
                    dialog_queue.Remove(_dialogName);
                }
                return;
            }
            if (dialog_queue.IndexOf(_dialogName) == -1) dialog_queue.Add(_dialogName);
            //Invoke(nameof(TriggerQueueDialog), 5f);
            return;
        }
        DialogParsedData nDialog = new DialogParsedData();
        nDialog.name = "not_found";
        foreach (DialogData data in dialogTable.table)
        {
            if (data.name == _dialogName)
            {
                nDialog.phrases = data.dialog_sequence.Replace(" ", "").Split(",");
                nDialog.rewards = data.reward_tags.Replace(" ", "").Split(",");
                nDialog.after_response_dialog = data.after_response_dialog.Replace(" ", "").Split(",");
                nDialog.negative_rewards = (data.negative_rewards != "") ? data.negative_rewards.Replace(" ", "").Split(",") : new string[0];
                nDialog.repeatable = data.repeatable == "TRUE" ? true : false;
                nDialog.next_dialog = data.next_dialog;
                nDialog.name = data.name;
                break;
            }
        }
        if (nDialog.name == "not_found") { 
            
            if (forceSingleLineDialog)
            {
                nDialog.name = _dialogName;
                nDialog.phrases = new string[] { _dialogName };
                nDialog.required_tags = new string[] { "FORCED_ONLY"};
            } else
            {
                hasDialog = false;
                return;
            }
            
        }
        currentDialog = nDialog;
        hasDialog = true;
        dialogInterface.StartDialog(nDialog);
    }

    public bool ignoreRepeating = false; //makes the selection do not trigger a repeating dialog ONE time
    void getNewDialog()
    {
        if (disableDialogs) return;
        if(dialog_queue.Count > 0)
        {
            TriggerQueueDialog();
            return;
        }
        if (dialogs.Count <= 0) return;
        int i = Random.Range(0, dialogs.Count);
        currentDialog = dialogs[i];
        if (currentDialog.repeatable) //if the selected dialog can be repeated, try another one to decrease the rate in which repeatable dialogs trigger compared to unique ones
        {
            if (ignoreRepeating)
            {
                ignoreRepeating = false;
                return;
            }
            i = Random.Range(0, dialogs.Count);
            currentDialog = dialogs[i];
        }
        dialogInterface.StartDialog(currentDialog);
        ignoreRepeating = false;
    }

    public void ReturnSpeedToNormal ()
    {
        if (Settings.Instance.dialog_slowdown) Time.timeScale = 1f;
    }

    public void FinishDialog(bool positive = true)
    {
        hasDialog = false;
        Invoke(nameof(ReturnSpeedToNormal), 0.4f*Time.timeScale);
        if (currentDialog.name == null) currentDialog = dialogInterface.currentDialog;
        string[] rewards = positive ? currentDialog.rewards : currentDialog.negative_rewards;
        if(rewards != null && rewards.Length > 0)
        {
            foreach (string tag in rewards)
            {
                SaveManager.Instance.SaveTag(tag);
            }
        }
        pm.UpdatePermanentKeys();
        //only saves the dialog if it's not repeatable
        string dialogName = currentDialog.name;
        if (currentDialog.repeatable) dialogName += "__repeat";
        SaveManager.Instance.SavePastDialog(dialogName);
        while(dialog_queue.IndexOf(currentDialog.name) != -1)
        {
            dialog_queue.Remove(currentDialog.name);
        }
        if (currentDialog.next_dialog != null)
        {
            dialog_queue.Insert(0,currentDialog.next_dialog);
        }
        currentDialog.name = "";
        float nextQueueDialogTime = Random.Range(2f, 10f);
        SaveManager.Instance.currentPlayerProgress.dialog_queue = dialog_queue;
        updateAvailableDialogs();
        Invoke(nameof(TriggerQueueDialog), nextQueueDialogTime);
    }

}
