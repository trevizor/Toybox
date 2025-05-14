using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Languages {
    PTBR = 0,
    EN = 1
}

public class LC : MonoBehaviour
{
    static LC _instance;
    public I18N langService;
    public SortedList buttonMaps = new SortedList();
    public SortedList buttonMapsTranslation = new SortedList();
    public string COLONYTag = "(COLONY_PLANET)";
    public string CEOTag = "(FELON_HUSK)";
    public string COMPANYTag = "(SPACEY)";
    public string ENDINGTag = "[ENDING_PLANET]";
    public string TIERTag = "(TIER";
    public List<string> tierTranslates = new List<string>();
    public string CEOReplace = "BERONJELISONBUTESBLKESHSTNAULTMURRYWACHAELSLLLMERBERLOSBIVELARBANIJONARDELFFELFFETTGAOOMBERGMUEVEARSKSTERENMIIMBAZOSCALLAMBS";
    public string COMPANYReplace = "%MISSING_COMPANY_NAME%";
    public string currentLanguage = "PTBR";
    private bool hasInit = false;

    // Start is called before the first frame update
    public static LC _i {
        get {
            if (_instance == null)
            {
                _instance = GameObject.FindObjectOfType<LC>();
                if (_instance == null) {
                    _instance = new GameObject("LanguageController").AddComponent<LC>();
                    if (_instance.langService == null) _instance.langService = Resources.Load("Resources/Managers/I18N") as I18N;
                } 
                _instance.Start();
            }
            return _instance;
        }
    }
    //TODO remove instances of Settings from this file, make sure settings updates the values here
    public void Start()
    {
        if (!hasInit)
        {
            if (_instance == null) _instance = GameObject.FindObjectOfType<LC>();
            if (_instance == null)
            {
                _instance = GameObject.FindObjectOfType<LC>();
                if (_instance == null)
                {
                    _instance = new GameObject("LanguageController").AddComponent<LC>();
                    if (_instance.langService == null) _instance.langService = Resources.Load("Resources/Managers/I18N") as I18N;
                }
            }
            if (langService == null) langService = Resources.Load("Resources/Managers/I18N") as I18N;
            if (langService)
            {
                langService.init();
            } else
            {
                Invoke(nameof(Start), 0.1f);
                return;
            }
            int startIndex = Random.Range(0, _instance.CEOReplace.Length - 10);
            _instance.CEOReplace = "%" + _instance.CEOReplace.Substring(startIndex, 9) + "%";
            switch (Settings.Instance.language) //Sets the current language and the defaults
            {
                case "PTBR":
                    langService.setLanguage(LanguageCode.PTBR);
                    break;
                case "EN":
                    langService.setLanguage(LanguageCode.EN);
                    break;
                default:
                    langService.setLanguage(LanguageCode.EN);
                    break;
            }
            UpdateControllerMapButtons();
            hasInit = true;
        }
        
    }


    public void UpdateControllerMapButtons ()
    {
        
        _instance.buttonMapsTranslation = new SortedList();
        _instance.buttonMaps = new SortedList();

        //debug
        //Settings.Instance.isUsingPlaystationController = true;


        //_instance.buttonMaps.Add("(F)", "(RIGHT)");
         if (!Settings.Instance.isUsingPlaystationController)
        {
            _instance.buttonMaps.Add("(SCROLL_WHEEL)", "<sprite name=\"d_l\">/<sprite name=\"d_r\">");
            _instance.buttonMaps.Add("(X_KEYBOARD)", "<sprite name=\"xbox_x\">");
            _instance.buttonMaps.Add("(X)", "<sprite name=\"xbox_y\">");
            _instance.buttonMaps.Add("(W)", "<sprite name=\"d_u\">");
            _instance.buttonMaps.Add("(S)", "<sprite name=\"d_d\">");
            _instance.buttonMaps.Add("(E)", "<sprite name=\"xbox_x\">");
            _instance.buttonMaps.Add("(SPACE)", "<sprite name=\"xbox_a\">");
            _instance.buttonMaps.Add("(SHIFT)", "<sprite name=\"lb\">");
            _instance.buttonMaps.Add("(WASD)", "<sprite name=\"ls\">");
            _instance.buttonMaps.Add("(MOUSE)", "<sprite name=\"rs\">");
            _instance.buttonMaps.Add("(ACTION)", "<sprite name=\"rt\">");
            _instance.buttonMaps.Add("(1)", "<sprite name=\"d_l\">");
            _instance.buttonMaps.Add("(2)", "<sprite name=\"d_r\">");
            _instance.buttonMaps.Add("(3)", "<sprite name=\"d_d\">");
            _instance.buttonMaps.Add("(4)", "<sprite name=\"d_u\">");
            _instance.buttonMaps.Add("(F)", "<sprite name=\"d_d\">");
            _instance.buttonMaps.Add("(WS)", "<sprite name=\"d_d\"><sprite name=\"d_u\">");
            _instance.buttonMaps.Add("(AD)", "<sprite name=\"d_l\"><sprite name=\"d_r\">");
            _instance.buttonMaps.Add("(HK_F)", "<sprite name=\"ps_d_d\">");
            _instance.buttonMaps.Add("(TAB)", "<sprite name=\"xbox_b\">");
            _instance.buttonMaps.Add("(Z)", "<sprite name=\"xbox_b\">");
            _instance.buttonMaps.Add("(Q)", "<sprite name=\"r3\">");
            _instance.buttonMaps.Add("(CTRL)", "<sprite name=\"l3\">");
            _instance.buttonMaps.Add("(ESC)", "<sprite name=\"xbox_start\">");
            _instance.buttonMaps.Add("(Setas)", "");
            _instance.buttonMaps.Add("(Clique)", "");
            _instance.buttonMaps.Add("(Arrows)", "");
            _instance.buttonMaps.Add("(Click)", "");

        }
        else
        {
            _instance.buttonMaps.Add("(SCROLL_WHEEL)", "<sprite name=\"ps_d_l\">/<sprite name=\"ps_d_r\">");
            _instance.buttonMaps.Add("(X_KEYBOARD)", "<sprite name=\"ps_square\">");
            _instance.buttonMaps.Add("(X)", "<sprite name=\"ps_triangle\">");
            _instance.buttonMaps.Add("(W)", "<sprite name=\"ps_d_u\">");
            _instance.buttonMaps.Add("(S)", "<sprite name=\"ps_d_d\">");
            _instance.buttonMaps.Add("(E)", "<sprite name=\"ps_square\">");
            _instance.buttonMaps.Add("(SPACE)", "<sprite name=\"ps_x\">");
            _instance.buttonMaps.Add("(SHIFT)", "<sprite name=\"l1\">");
            _instance.buttonMaps.Add("(WASD)", "<sprite name=\"ls\">");
            _instance.buttonMaps.Add("(MOUSE)", "<sprite name=\"rs\">");
            _instance.buttonMaps.Add("(ACTION)", "<sprite name=\"r2\">");
            _instance.buttonMaps.Add("(1)", "<sprite name=\"ps_d_l\">");
            _instance.buttonMaps.Add("(2)", "<sprite name=\"ps_d_r\">");
            _instance.buttonMaps.Add("(3)", "<sprite name=\"ps_d_d\">");
            _instance.buttonMaps.Add("(4)", "<sprite name=\"ps_d_u\">");
            _instance.buttonMaps.Add("(F)", "<sprite name=\"ps_d_d\">");
            _instance.buttonMaps.Add("(WS)", "<sprite name=\"ps_d_d\"><sprite name=\"ps_d_u\">");
            _instance.buttonMaps.Add("(AD)", "<sprite name=\"ps_d_l\"><sprite name=\"ps_d_r\">");
            _instance.buttonMaps.Add("(HK_F)", "<sprite name=\"ps_d_d\">");
            _instance.buttonMaps.Add("(TAB)", "<sprite name=\"ps_circle\">");
            _instance.buttonMaps.Add("(Z)", "<sprite name=\"ps_circle\">");
            _instance.buttonMaps.Add("(Q)", "<sprite name=\"r3\">");
            _instance.buttonMaps.Add("(CTRL)", "<sprite name=\"l3\">");
            _instance.buttonMaps.Add("(ESC)", "<sprite name=\"ps_options\">");
            _instance.buttonMaps.Add("(Setas)", "");
            _instance.buttonMaps.Add("(Clique)", "");
            _instance.buttonMaps.Add("(Arrows)", "");
            _instance.buttonMaps.Add("(Click)", "");
        }

        _instance.buttonMapsTranslation.Add("(X_KEYBOARD)", "(X)");

        if (langService.gameLang == LanguageCode.PTBR) //translation for keyboard maps
        {
            _instance.buttonMapsTranslation.Add("(LEFT / RIGHT)", "(ESQUERDA / DIREITA)");
            _instance.buttonMapsTranslation.Add("(SCROLL_WHEEL)", "(RODA DO MOUSE)");
            _instance.buttonMapsTranslation.Add("(SPACE)", "(ESPAÇO)");
            _instance.buttonMapsTranslation.Add("(SQUARE)", "(QUADRADO)");
            _instance.buttonMapsTranslation.Add("(LEFT)", "(ESQUERDA)");
            _instance.buttonMapsTranslation.Add("(RIGHT)", "(DIREITA)");
            _instance.buttonMapsTranslation.Add("(DOWN)", "(BAIXO)");
            _instance.buttonMapsTranslation.Add("(UP)", "(CIMA)");
            _instance.buttonMapsTranslation.Add("(CIRCLE)", "(CIRCULO)");
        } else
        {
            _instance.buttonMapsTranslation.Add("(SCROLL_WHEEL)", "(SCROLL WHEEL)");
        }

        if (!Settings.Instance.useControllerButtons)
        {
            _instance.buttonMapsTranslation.Add("(HK_1)", "(1)");
            _instance.buttonMapsTranslation.Add("(HK_2)", "(2)");
            _instance.buttonMapsTranslation.Add("(HK_3)", "(3)");
            _instance.buttonMapsTranslation.Add("(HK_F)", "(F)");
            _instance.buttonMapsTranslation.Add("(ACTION)", "(Mouse 1)");
        } else
        {
            _instance.buttonMaps.Add("(HK_1)", "");
            _instance.buttonMaps.Add("(HK_2)", "");
            _instance.buttonMaps.Add("(HK_3)", "");
            //_instance.buttonMaps.Add("(HK_F)", "(UP)");
        }
        //tier translations I guess
        _instance.buttonMapsTranslation.Add("(TIER0)", LC._i.getString("tier0"));
        _instance.buttonMapsTranslation.Add("(TIER1)", LC._i.getString("tier1"));
        _instance.buttonMapsTranslation.Add("(TIER2)", LC._i.getString("tier2"));
        _instance.buttonMapsTranslation.Add("(TIER3)", LC._i.getString("tier3"));
        _instance.buttonMapsTranslation.Add("(TIER4)", LC._i.getString("tier4"));
        _instance.buttonMapsTranslation.Add("(TIER5)", LC._i.getString("tier5"));
        _instance.buttonMapsTranslation.Add("(TIER6)", LC._i.getString("tier6"));
        _instance.buttonMapsTranslation.Add("(TIER7)", LC._i.getString("tier7"));
        _instance.buttonMapsTranslation.Add("(TIER8)", LC._i.getString("tier8"));
        _instance.buttonMapsTranslation.Add("(TIER9)", LC._i.getString("tier9"));
        _instance.buttonMapsTranslation.Add("(TIER10)", LC._i.getString("tier10"));
        _instance.buttonMapsTranslation.Add("(TIER11)", LC._i.getString("tier11"));
    }

    public string getString(string _key)
    {
        if (!langService) return "service unavailable";
        _key = _key.ToLower();
        _key.Replace(" ", "");
        string translationValue = langService.getValue(_key);
        if (Settings.Instance.useControllerButtons)
        {
            for (int i = 0; i < buttonMaps.Count; i++)
            {
                translationValue = translationValue.Replace(buttonMaps.GetKey(i).ToString(), buttonMaps.GetByIndex(i).ToString());
            }
        }
        for (int i = 0; i < buttonMapsTranslation.Count; i++)
        {
            translationValue = translationValue.Replace(buttonMapsTranslation.GetKey(i).ToString(), buttonMapsTranslation.GetByIndex(i).ToString());
        }
        if (SaveManager.Instance.currentPlayerProgress != null)
        {
            string colony_name = SaveManager.Instance.currentPlayerProgress.colony_name;
            translationValue = translationValue.Replace(COLONYTag, colony_name); //TODO: save which planet the user has found the colony and use it here
        }
        
        translationValue = translationValue.Replace(CEOTag, CEOReplace);
        translationValue = translationValue.Replace(COMPANYTag, COMPANYReplace);

        if (SaveManager.Instance.currentPlayerProgress != null) translationValue = translationValue.Replace(ENDINGTag, SaveManager.Instance.currentPlayerProgress.tutorialPlanetSeed.ToString());
        
        return translationValue;
    }
    
    public void ChangeLanguage()
    {
        if (langService.gameLang == LanguageCode.EN)
        {
            langService.setLanguage(LanguageCode.PTBR);
        } else
        {
            langService.setLanguage(LanguageCode.EN);
        }
        UpdateControllerMapButtons();
    }

    public void ChangeLanguage(LanguageCode _target)
    {
        langService.setLanguage(_target);
        UpdateControllerMapButtons();
    }

}
