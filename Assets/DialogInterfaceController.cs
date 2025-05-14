using System.Collections;
using System.Collections.Generic;
using Rewired;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum TextStatus
{
    INPROGRESS,
    DONE,
    AWAITING_CHOICE,
    HIDDEN
}

public class DialogInterfaceController : MonoBehaviour
{
    public GameObject dialogContainer;
    public GameObject dialogBG;
    public GameObject dialogBGColor;
    public Image dialogBackground;
    public Image headerBackground;
    public GameObject nextIndicator;
    public GameObject choiceIndicator;
    public GameObject indicatorYes;
    public GameObject indicatorNo;
    public TextMeshProUGUI dialogText;
    public TextMeshProUGUI transmissionText;
    public TextMeshProUGUI transmissionBackText;
    public DialogParsedData currentDialog;
    public string currentString;
    public int currentDialogStep;
    public bool isDisplaying;
    public Player player;
    public PlayerManager pm;
    public float textUpdateRate = 0.5f;
    private float originalUpdateRate;
    private int currentStringLetterIndex = 0;
    public TextStatus currentStatus = TextStatus.HIDDEN;
    public DialogManager dm;
    private bool chosenPositiveOption = true;
    private bool hasChoice = false;
    private bool isLastSentence = false;
    private Vector3 originalContainerScale = Vector3.one;
    private Vector3 targetContainerScale = Vector3.zero;
    private float scaleSpeed = 0.15f;
    private Vector3 zeroY = new Vector3(1f,0f,1f);
    private float dialogSpeedMult = 0.1f;
    // Start is called before the first frame update
    void Start()
    {
        SetSpeakerName(LC._i.getString("unknown_header"));
        originalContainerScale = this.transform.localScale;
        zeroY = new Vector3(originalContainerScale.x, 0f, originalContainerScale.z);
        pm = GameManager.Instance.player;
        dm = pm.dialogManager;
        dialogContainer.SetActive(false);
        choiceIndicator.SetActive(false);
        indicatorYes.SetActive(false);
        nextIndicator.SetActive(false);
        indicatorNo.SetActive(false);
        isDisplaying = false;
        currentDialogStep = 0;
        ShowDialogBox(false);
        originalUpdateRate = textUpdateRate;
    }

    public bool isOnDialogStartDelay = false;
    public void StartDialog(DialogParsedData _dialog)
    {

        if (!dm) return;
        forceDialogDelay = true;
        Invoke(nameof(resetForceDialog), 0.1f);
        currentStatus = TextStatus.INPROGRESS;
        currentDialog = _dialog;
        currentDialogStep = -1;
        hasChoice = false;
        textUpdateRate = originalUpdateRate;
        if (dm.fastMode) textUpdateRate = originalUpdateRate / 2f;
        if (currentDialog.negative_rewards != null && currentDialog.negative_rewards.Length >= 1) hasChoice = true;
        dm.hasDialog = true;
        SoundManager.Instance.PlaySound("sfx_transmission");
        //dm.pm.hud.pauseMenu.ToggleLogo(false);
        isOnDialogStartDelay = true;
        dialogText.text = "";
        Invoke(nameof(ShowDialogBoxWrapper), 0.33f * Time.timeScale);
        Invoke(nameof(NextDialogStep), 0.66f * Time.timeScale);
        
    }

    public void SetSpeakerName(string _name)
    {
        SetSpeakerName(_name, Color.white);
    }
    public void SetSpeakerName(string _name, Color _col)
    {
        transmissionText.text = _name;
        transmissionBackText.text = _name;
        dialogBackground.color = _col;
        headerBackground.color = _col;
    }

    public void ShowDialogBoxWrapper()
    {
        CancelInvoke(nameof(ShowDialogBox));
        ShowDialogBox(true); //Make dialog box transition in here
    }

    public void NextDialogStep()
    {
        CancelInvoke(nameof(NextDialogStep));
        if (Settings.Instance.dialog_slowdown)
        {
            if (!dm.fastMode) Time.timeScale = dialogSpeedMult;
        }
        dialogText.text = "";
        currentString = "";
        currentDialogStep++;
        isOnDialogStartDelay = false;
        if (currentDialog.name != null && currentDialogStep < currentDialog.phrases.Length) {
            isLastSentence = false;
            nextIndicator.SetActive(true);
            choiceIndicator.SetActive(false);
            currentStatus = TextStatus.INPROGRESS;
            if (currentDialogStep == currentDialog.phrases.Length-1) isLastSentence = true;
            DisplayDialogStep();
            ShowDialogBox(true);
            UpdateDisplayText();
        } else
        {
            dm.hasDialog = false;
            currentStatus = TextStatus.HIDDEN;
            FinishDialog(chosenPositiveOption);
            ShowDialogBox(false);
        }
        
    }

    private void FinishDialog(bool positive = true)
    {
        currentDialogStep = 1000;
        currentDialog.name = "none__";
        currentString = "";
        dialogText.text = "";
        dm.hasDialog = false;
        dm.FinishDialog(positive);
    }

    private void Awake()
    {
        player = ReInput.players.GetPlayer(0);
    }

    void DisplayDialogStep()
    {
        dialogText.text = "";
        currentStringLetterIndex = 0;
        currentString = LC._i.getString(currentDialog.phrases[currentDialogStep]);
        UpdateDisplayText();
    }

    void ForceDialog(string _text)
    {
        forceDialogDelay = true;
        Invoke( nameof(resetForceDialog), 0.1f * Time.timeScale);
        currentStringLetterIndex = 0;
        currentString = _text;
        
        UpdateDisplayText();
    }

    public float forcedPitch = 1f;
    public bool skipAudio = false;
    public float messageSpeedMult = 1f;
    public void UpdateDisplayText ()
    {
        if (currentString == "") return;
        if (currentStatus != TextStatus.HIDDEN)
        {
            CancelInvoke(nameof(UpdateDisplayText));
            if (currentStringLetterIndex < currentString.Length)
            {
                messageSpeedMult = 0.75f;
                skipAudio = false;
                currentStringLetterIndex++;
                int targetId = currentStringLetterIndex;
                targetId = Mathf.Clamp(targetId, 2, currentString.Length);
                string targetText = currentString.Substring(0, targetId-1);
                char currentChar = targetText[targetText.Length-1];
                float currentCharMultiplier = 0.25f;
                messageSpeedMult = 1f;
                switch (currentChar)
                {
                    case '|':
                        currentCharMultiplier = 5f;
                        skipAudio = true;
                        break;
                    case ',':
                        skipAudio = true;
                        currentCharMultiplier = 5f;
                        break;
                    case '.':
                    case '?':
                    case '!':
                        skipAudio = true;
                        currentCharMultiplier = 7f;
                        break;
                };
                if (char.IsWhiteSpace(currentChar) || currentChar == ' ')
                {
                    currentCharMultiplier = 1f;
                    skipAudio = true;
                }
                dialogText.text = targetText.Replace("|", "");
                if(!skipAudio) SoundManager.Instance.PlayDialogSFX(forcedPitch);
                Invoke(nameof(UpdateDisplayText), textUpdateRate * currentCharMultiplier * Time.timeScale * messageSpeedMult);
                currentStatus = TextStatus.INPROGRESS;
                nextIndicator.SetActive(false);

            }
            else
            {
                dialogText.text = currentString.Replace("|", "");
                int lastSentenceLength = currentString.Length;
                Invoke(nameof(SetStatusToDone), 0.25f * Time.timeScale); //delay to prevent skipping phrases by accident
                if (dm.fastMode)
                {
                    Invoke(nameof(CalculateInputWithDelay), (1f + 0.04f * lastSentenceLength * Time.timeScale) );
                    Debug.Log((1f + 0.04f * lastSentenceLength));
                }
            }
        }
    }

    public void SetStatusToDone()
    {
        if (hasChoice && isLastSentence)
        {
            currentStatus = TextStatus.AWAITING_CHOICE;
            nextIndicator.SetActive(false);
            choiceIndicator.SetActive(true);
        } else
        {
            nextIndicator.SetActive(true);
            choiceIndicator.SetActive(false);
            currentStatus = TextStatus.DONE;
        }
    }


    public void ShowDialogBox(bool status)
    {
        currentStatus = TextStatus.INPROGRESS;
        if (status && !dialogContainer.activeInHierarchy) this.transform.localScale = zeroY;
        dialogBG.SetActive(status);
        dialogBGColor.SetActive(status);
        dialogContainer.SetActive(status);
        dialogText.gameObject.SetActive(status);
        if (status)
        {
            targetContainerScale = originalContainerScale;
        } else
        {
            targetContainerScale = Vector3.zero;
        }
        if (!status) {
            currentStatus = TextStatus.HIDDEN;
            dialogText.text = "";
            nextIndicator.SetActive(false);
            indicatorYes.SetActive(false);
            indicatorNo.SetActive(false);
            
        }
        
        UpdateDisplayText();
    }
    private void FixedUpdate()
    {
        if(this.transform.localScale != targetContainerScale) this.transform.localScale = Vector3.MoveTowards(this.transform.localScale, targetContainerScale, scaleSpeed);
    }

    public void DisplayText(string _text)
    {
        currentStatus = TextStatus.INPROGRESS;
        nextIndicator.SetActive(false);
        currentStringLetterIndex = 0;
        ShowDialogBox(true);
        currentString = _text;
        UpdateDisplayText();
    }

    public void InstantFinishPhrase ()
    {
        currentStringLetterIndex = currentString.Length;
        dialogText.text = currentString.Substring(0, currentStringLetterIndex);
    }

    public void resetForceDialog()
    {
        CancelInvoke(nameof(resetForceDialog));
        forceDialogDelay = false;
    }

    bool forceDialogDelay = false;
    // Update is called once per frame
    void Update()
    {
        if (!dm.hasDialog) return;
        if (player.GetButtonDown("Interact") || player.GetButtonDown("AltInteract") && !forceDialogDelay && currentStatus != TextStatus.HIDDEN && !isOnDialogStartDelay) {
            Invoke(nameof(CalculateInputWithDelay), 0.01f);
        }

        if(currentStatus == TextStatus.AWAITING_CHOICE)
        {
            if (player.GetButtonDown("ChoseYes"))
            {
                Invoke(nameof(PositiveChoice), 0.01f * Time.timeScale);
            }
            if (player.GetButtonDown("ChoseNo"))
            {
                Invoke(nameof(NegativeChoice), 0.01f * Time.timeScale);
            }
        }
        
    }

    void CalculateInputWithDelay()
    {
        CancelInvoke(nameof(CalculateInputWithDelay));
        switch (currentStatus)
        {
            case TextStatus.INPROGRESS:
                //skip to end
                currentStringLetterIndex = currentString.Length-1;
                UpdateDisplayText();
                break;
            case TextStatus.DONE:
                //next phrase
                NextDialogStep();
                SoundManager.Instance.PlayClickSound();
                break;
        }
    }

    void PositiveChoice()
    {
        SelectOption(true);
    }

    void NegativeChoice()
    {
        SelectOption(false);
    }

    void SelectOption(bool choice)
    {
        chosenPositiveOption = choice;
        NextDialogStep();
    }
}
