using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum SFX
{
    SFXSlash = 0,
    SFXImpact = 1,
    SFXOnImpact = 2,
    SFXBounce = 3,
    SFXWaterSplash = 4,
    SFXAtomBomb = 5,
    SFXJump = 6,
}

public enum FootStepSoundType
{
    GROUND, METAL, WATER, DIRT
}


public class SoundManager : MonoBehaviour
{
    public float AmbientModifier = 0.3f;
    public FootStepSoundType currentFootStepType = FootStepSoundType.GROUND;
    public List<AudioSource> SFXSources;
    public List<AudioSource> BGMSources;
    [Header("-----UI Sounds")]
    public AudioClip[] clickSFX;
    public AudioClip confirmSFX;
    public AudioClip cancelSFX;
    public AudioClip UIEnableSFX;
    public AudioClip UIGoodSFX;
    public AudioClip UIBadSFX;
    public AudioClip UINeutralSFX;
    public AudioClip[] dialogSFX;
    [Header("-----FootSteps")]
    public AudioClip[] footsteps;
    public AudioClip[] groundFootsteps;
    public AudioClip[] metalfootsteps;
    public AudioClip[] dirtFootsteps;
    public AudioClip[] waterfootsteps;
    public AudioClip[] underwaterfootsteps;
    public AudioClip[] clothMovement;
    [Header("-----SFX Library")]
    public AudioClip[] SFX; //how to make this a dynamic named list?
    public AudioClip[] DoorInteraction; //how to make this a dynamic named list?
    public AudioClip creatureDamage;
    public AudioClip lightDamage;
    public AudioClip heavyDamage;
    [Header("-----Music Library")]
    public AudioClip[] Ambient; //how to make this a dynamic named list? //we get this from planet settings
    public SoundTrack[] SoundTrack;
    public SoundTrack[] PlanetSoundTrack;
    public SoundTrack currentTrack;
    [SerializeReference]
    private List<AudioSource> sfxGo;
    [SerializeReference]
    private List<AudioSource> sfxGoOnHold;
    [Header("-----Ambient Sounds")]
    public AudioClip ambient_rain;
    private float audioDist = 50f;
    private static SoundManager _instance;
    public static SoundManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<SoundManager>();
                if (_instance == null)
                {
                    GameObject go = Resources.Load("Managers/SoundManager") as GameObject;
                    GameObject.Instantiate(go);
                    _instance = go.GetComponent<SoundManager>();
                }
            }

            return _instance;
        }
    }

    private List<AudioClip> SFXList = new List<AudioClip>();
    // Start is called before the first frame update
    void Start()
    {
        if(SoundManager.Instance != null){
            if(SoundManager.Instance != this){
                Destroy(this.gameObject);
                return;
            }
        }
        SFXSources = new List<AudioSource>();
        BGMSources = new List<AudioSource>(); //WIP
        if (sfxGo == null) sfxGo = new List<AudioSource>();
        if (sfxGoOnHold == null) sfxGoOnHold = new List<AudioSource>();
        DontDestroyOnLoad(this.gameObject);
        ChangeFootStepType(currentFootStepType);
        foreach (AudioClip ac in SFX)
        {
            ac.LoadAudioData();
        }
        isPlayingDialogSFX = false;
        jumpSound = GetSoundByName("jump-01");
        groundHitSound = GetSoundByName("groundhit-01");
    }

    public AudioClip GetSoundByName(string _name)
    {
        _name = _name.ToUpper();
        AudioClip audio = null;
        foreach (AudioClip ac in SFX)
        {
            if (ac.name.ToUpper() == _name)
            {
                audio = ac;
                break;
            }
        }
        if (audio == null) Debug.LogError("Could not find audio: " + _name);
        return audio;
    }

    private void FixedUpdate()
    {
        if (sfxGo.Count > 0)
        {
            GarbageCollectAudio();
        }

        if(mainOSTSource) mainOSTSource.transform.position = Camera.main.transform.position;
    }

    public bool isPlayingOST = false;
    public float minTimeBetweenOST = 15f;
    public float maxTimeBetweenOST = 60f;
    public AudioSource introOSTSource;
    public AudioSource mainOSTSource;
    public AudioSource extraOSTSource;
    public AudioSource actionOSTSource;
    public AudioSource outroOSTSource;
    public string currentPlayingOSTName = "";
    public string lastPlayedOSTName = "";
    public void SelectSoundTrack()
    {
        if (!isPlayingOST)
        {
            lastPlayedOSTName = currentPlayingOSTName;
            //Debug.Log(SoundTrack.Length + " is the amount of soundtracks");
            SoundTrack[] targetOSTs = SoundTrack;
            if (PlanetSoundTrack.Length > 0) targetOSTs = PlanetSoundTrack;
            if(targetOSTs.Length > 1)
            {
                SoundTrack chosenOST = targetOSTs[Random.Range(0, targetOSTs.Length)];
                int i = 10;
                while (chosenOST.title == lastPlayedOSTName)
                {
                    chosenOST = targetOSTs[Random.Range(0, targetOSTs.Length)];
                    i--;
                    if (i < 0) chosenOST.title = "broke";
                }
                PlaySoundTrack(chosenOST);
            } else
            {
                PlaySoundTrack(targetOSTs[0]);
            }
            
            
        }
    }

    public void PlaySoundTrack(SoundTrack target)
    {
        CancelInvoke();
        isPlayingOST = false;
        UpdateSoundTrackVolume();
        currentTrack = target;
        currentPlayingOSTName = target.title;
        /*introOSTSource.clip = currentTrack.intro;*/
        mainOSTSource.clip = currentTrack.baseMusic[Random.Range(0, currentTrack.baseMusic.Length - 1)];
        /*extraOSTSource.clip = currentTrack.baseMusic[Random.Range(0, currentTrack.baseMusic.Length - 1)];
        actionOSTSource.clip = currentTrack.dangerBeat;
        outroOSTSource.clip = currentTrack.outro;
        introOSTSource.time = 0f;*/
        mainOSTSource.time = 0f;
        /*extraOSTSource.time = 0f;
        actionOSTSource.time = 0f;
        outroOSTSource.time = 0f;*/
        isPlayingOST = true;
        PlayOSTIntro();
    }

    public void UpdateAmbientVolume()
    {
        
    }

    public void PlayDoorSound(Vector3 _position)
    {
        AudioClip target = DoorInteraction[Random.Range(0, DoorInteraction.Length)];
        float pitchVar = Random.Range(0.85f, 1.15f);
        PlaySoundInternal(target, _position, 0.5f, pitchVar);
    }

    public void UpdateSoundTrackVolume()
    {
        float targetBGMVolume = Settings.Instance.vol_bgm * Settings.Instance.vol_master;
        if (mainOSTSource == null) SetupOSTSources();
        if (!this.gameObject.activeInHierarchy) this.gameObject.SetActive(true);
        StartCoroutine(SetVolumeTo(targetBGMVolume, 0.01f, mainOSTSource));
        /*StartCoroutine(SetVolumeTo(targetBGMVolume, 0.01f, introOSTSource));
        StartCoroutine(SetVolumeTo(targetBGMVolume, 0.01f, extraOSTSource));
        StartCoroutine(SetVolumeTo(targetBGMVolume, 0.01f, actionOSTSource));
        StartCoroutine(SetVolumeTo(targetBGMVolume, 0.01f, outroOSTSource));*/
    }

    private void PlayOSTIntro()
    {
        PlayOSTBase();
        //introOSTSource.Play();
        //Invoke(nameof(PlayOSTBase), introOSTSource.clip.length);
    }

    private void PlayOSTBase()
    {
        mainOSTSource.Play();
        Invoke(nameof(PlayOSTOutro), mainOSTSource.clip.length); //calls the next ost
    }
    private void PlayOSTExtraBase() //doesn't exist right now
    {
        PlayOSTOutro();
        //extraOSTSource.Play();
        //Invoke(nameof(PlayOSTOutro), extraOSTSource.clip.length);
    }

    private void PlayOSTOutro()
    {
        //outroOSTSource.Play();
        Invoke(nameof(finishCurrentSoundtrack), Random.Range(minTimeBetweenOST, maxTimeBetweenOST));

    }

    public void UpdateOSTVolume()
    {
        float targetBGMVolume = Settings.Instance.vol_bgm * Settings.Instance.vol_master;
        if (mainOSTSource == null) SetupOSTSources();
        //introOSTSource.volume = targetBGMVolume;
        mainOSTSource.volume = targetBGMVolume;
        //extraOSTSource.volume = targetBGMVolume;
        //actionOSTSource.volume = targetBGMVolume;
        //outroOSTSource.volume = targetBGMVolume;
    }

    public void StopCurrentSoundTrack(float _time = 2f)
    {
        CancelInvoke();
        //these could be an audiouSourceArray
        if (mainOSTSource != null)
        {
            //StartCoroutine(SetVolumeTo(0.0f, _time, introOSTSource));
            StartCoroutine(SetVolumeTo(0.0f, _time, mainOSTSource));
            /*StartCoroutine(SetVolumeTo(0.0f, _time, extraOSTSource));
            StartCoroutine(SetVolumeTo(0.0f, _time, actionOSTSource));
            StartCoroutine(SetVolumeTo(0.0f, _time, outroOSTSource));*/
            Invoke(nameof(disableIsPlayingOSTBool), _time);
            isPlayingOST = false;
        }
    }

    public bool cancelVolumeChange = false;
    IEnumerator SetVolumeTo(float aValue, float aTime, AudioSource _target)
    {
        float originalVolume = _target.volume;
        for (float t = 0.0f; t < 1.0f; t += Time.deltaTime / aTime)
        {
            float newVolume = Mathf.Lerp(originalVolume, aValue, t);
            _target.volume = newVolume;
            if (cancelVolumeChange) t = 1f;
            yield return null;
        }
        _target.volume = aValue;
    }

    private void disableIsPlayingOSTBool()
    {
        isPlayingOST = false;
    }

    private void finishCurrentSoundtrack()
    {
        isPlayingOST = false;
        Invoke(nameof(SelectSoundTrack), Random.Range(15f, 25f));
    }

    private bool isPlayingDialogSFX = false;
    private float dialogSFXDelay = 0.094f;
    public void PlayDialogSFX(float forcedPitch = 1f)
    {
        if (!isPlayingDialogSFX)
        {
            PlaySoundInternal(dialogSFX[Random.Range(0, dialogSFX.Length)], 0.1f, forcedPitch);
            isPlayingDialogSFX = true;
            Invoke(nameof(resetDialogSFXStatus), dialogSFXDelay * Time.timeScale);
        }
    }

    private void resetDialogSFXStatus()
    {
        isPlayingDialogSFX = false;
    }
    private void SetupOSTSources()
    {
        float targetBGMVolume = Settings.Instance.vol_bgm * Settings.Instance.vol_master;
        GameObject go = new GameObject("MainOSTSource");
        mainOSTSource = go.AddComponent<AudioSource>();
        go.transform.parent = gameObject.transform;
        ///extraOSTSource = go.AddComponent<AudioSource>();
        //actionOSTSource = go.AddComponent<AudioSource>();
        //introOSTSource = go.AddComponent<AudioSource>();
        //outroOSTSource = go.AddComponent<AudioSource>();
        go.transform.parent = gameObject.transform;
        go.transform.position = Vector3.zero;


        mainOSTSource.volume = targetBGMVolume;
        mainOSTSource.priority = 0;
        mainOSTSource.loop = false;
        mainOSTSource.spatialBlend = 0f;
        mainOSTSource.rolloffMode = AudioRolloffMode.Linear;
        /*extraOSTSource.volume = targetBGMVolume;
        extraOSTSource.loop = false;
        extraOSTSource.spatialBlend = 0f;
        extraOSTSource.rolloffMode = AudioRolloffMode.Linear;
        actionOSTSource.volume = targetBGMVolume;
        actionOSTSource.loop = false;
        actionOSTSource.spatialBlend = 0f;
        actionOSTSource.rolloffMode = AudioRolloffMode.Linear;
        introOSTSource.volume = targetBGMVolume;
        introOSTSource.loop = false;
        introOSTSource.spatialBlend = 0f;
        introOSTSource.rolloffMode = AudioRolloffMode.Linear;
        introOSTSource.volume = targetBGMVolume;
        introOSTSource.loop = false;
        introOSTSource.spatialBlend = 0f;*/
    }

    private void GarbageCollectAudio()
    {
        for (int i = 0; i < 20; i++)
        {
            if (i < sfxGo.Count)
            {
                if (sfxGo[i] == null)
                {
                    sfxGo[i] = GetAudioSource();
                }
                else
                {
                    if (!sfxGo[i].isPlaying)
                    {
                        AudioSource audioSource = sfxGo[i];
                        audioSource.volume = 0;
                        audioSource.clip = null;
                        sfxGo.RemoveAt(i);
                        Destroy(audioSource.gameObject);
                        /*
                        //
                        sfxGoOnHold.Add(audioSource);
                        audioSource.gameObject.transform.parent = null;
                        audioSource.gameObject.SetActive(false);
                        //
                        */
                    }
                }
            }
        }
    }
    public AudioClip PlaySoundInternal(AudioClip target, Vector3 _position, float volumeOverride = 1f, float pitch = 1f)
    {
        if (GameManager.Instance.enableSFX)
        {
            if (target != null)
            {
                AudioSource newAS = GetAudioSource();
                newAS.transform.position = _position;
                newAS.transform.parent = null;
                newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * volumeOverride;
                newAS.rolloffMode = AudioRolloffMode.Logarithmic;
                newAS.maxDistance = audioDist;
                newAS.spatialBlend = 1f;
                newAS.clip = target;
                newAS.pitch = pitch;
                newAS.PlayDelayed(0.001f);
                if (sfxGo != null) sfxGo.Add(newAS);
            }
            return target;
        }
        return null;
    }
    public AudioClip PlaySoundInternal(string _audioName, Transform _parent, float volumeOverride = 1f, float pitch = 1f)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioClip target = GetSoundByName(_audioName);
            if (target != null)
            {
                AudioSource newAS = GetAudioSource();
                newAS.transform.position = _parent.transform.position;
                newAS.transform.parent = _parent;
                newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * volumeOverride;
                newAS.rolloffMode = AudioRolloffMode.Logarithmic;
                newAS.maxDistance = audioDist;
                newAS.spatialBlend = 1f;
                newAS.clip = target;
                newAS.pitch = pitch;
                newAS.PlayDelayed(0.001f);
                if (sfxGo != null) sfxGo.Add(newAS);
            }
            return target;
        }
        return null;
    }

    public AudioClip PlaySoundInternal(string _audioName, Vector3 _position, float volumeOverride = 1f, float pitch = 1f)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioClip target = GetSoundByName(_audioName);
            if (target != null)
            {
                AudioSource newAS = GetAudioSource();
                newAS.transform.position = _position;
                newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * volumeOverride;
                newAS.rolloffMode = AudioRolloffMode.Logarithmic;
                newAS.maxDistance = audioDist;
                newAS.spatialBlend = 1f;
                newAS.clip = target;
                newAS.pitch = pitch;
                newAS.PlayDelayed(0.001f);
                if (sfxGo != null) sfxGo.Add(newAS);
            }
            return target;
        }
        return null;
    }

    public AudioClip PlaySoundInternal(string _audioName, Transform _parent)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioClip target = GetSoundByName(_audioName);
            if (target != null)
            {
                AudioSource newAS = GetAudioSource();
                newAS.transform.parent = _parent;
                newAS.transform.localPosition = Vector3.zero;
                newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master;
                newAS.rolloffMode = AudioRolloffMode.Logarithmic;
                newAS.maxDistance = audioDist;
                newAS.spatialBlend = 0.995f;
                newAS.clip = target;
                newAS.PlayDelayed(0.001f);
                if (sfxGo != null) sfxGo.Add(newAS);
            }
            return target;
        }
        return null;
    }

    public AudioClip PlaySoundInternal(AudioClip _audio)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioClip target = _audio;
            if (target != null)
            {
                AudioSource newAS = GetAudioSource();
                newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master;
                newAS.transform.position = Camera.main.transform.position;
                newAS.rolloffMode = AudioRolloffMode.Logarithmic;
                newAS.maxDistance = audioDist;
                newAS.spatialBlend = 0f;
                newAS.clip = target;
                newAS.PlayDelayed(0.001f);
                if (sfxGo != null) sfxGo.Add(newAS);
            }
            return target;
        }
        return null;
    }

    public AudioClip PlaySoundInternal(AudioClip _audio, float _volume, float pitch = 1f)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioClip target = _audio;
            if (target != null)
            {
                AudioSource newAS = GetAudioSource();
                newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * _volume;
                newAS.transform.position = Camera.main.transform.position;
                newAS.rolloffMode = AudioRolloffMode.Logarithmic;
                newAS.maxDistance = audioDist;
                newAS.spatialBlend = 0f;
                newAS.clip = target;
                ///newAS.pitch = pitch;
                newAS.PlayDelayed(0.001f);
                if (sfxGo != null) sfxGo.Add(newAS);
            }
            return target;
        }
        return null;
    }
/*
    public AudioClip PlaySoundInternal(AudioClip _audio, Vector3 _position, float _volume = 1f)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioClip target = _audio;
            if (target != null)
            {
                AudioSource newAS = GetAudioSource();
                newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * _volume;
                newAS.transform.position = _position;
                newAS.rolloffMode = AudioRolloffMode.Logarithmic;
                newAS.maxDistance = audioDist;
                newAS.spatialBlend = 0.995f;
                newAS.clip = target;
                newAS.PlayDelayed(0.001f);
                if (sfxGo != null) sfxGo.Add(newAS);
            }
            return target;
        }
        return null;
    }*/

    private float UISoundMultiplier = 0.5f;
    public void PlayUINeutral()
    {
        PlaySoundInternal(UINeutralSFX, UISoundMultiplier);
    }
    public void PlayUIGood()
    {
        PlaySoundInternal(UIGoodSFX, UISoundMultiplier);
    }

    public void PlayUIVeryGood()
    {
        PlaySoundInternal(UIEnableSFX, UISoundMultiplier);
    }

    public void PlayUITechUnlock()
    {
        PlaySoundInternal(UIGoodSFX, UISoundMultiplier);
    }
    public void PlayUIBad()
    {
        PlaySoundInternal(UIBadSFX, UISoundMultiplier);
    }

    public void PlayClickSound()
    {
        PlaySoundInternal(clickSFX[Random.Range(0, clickSFX.Length)], UISoundMultiplier);
    }

    public void PlayConfirmSound()
    {
        PlaySoundInternal(confirmSFX, UISoundMultiplier);
    }

    public void PlaySound(string _audioName)
    {
        PlaySoundInternal(_audioName, Camera.main.transform.position);
    }

    public void PlaySound(string _audioName, float _volume)
    {
        PlaySoundInternal(_audioName, Camera.main.transform.position, _volume);
    }

    public void PlaySound(string _audioName, Vector3 _position)
    {
        PlaySoundInternal(_audioName, _position);
    }

    public void PlaySound(AudioClip _audio, Vector3 _position)
    {
        PlaySoundInternal(_audio, _position);
    }

    public void PlaySound(string _audioName, Vector3 _position, float _overrideVolume = 1f)
    {
        PlaySoundInternal(_audioName, _position, _overrideVolume);
    }

    public void PlaySound(string _audioName, Transform _parent, float _overrideVolume = 1f)
    {
        PlaySoundInternal(_audioName, _parent, _overrideVolume);
    }

    public void PlaySound(string _audioName, Vector3 _position, float _overrideVolume = 1f, float _pitch = 1f)
    {
        PlaySoundInternal(_audioName, _position, _overrideVolume, _pitch);
    }

    public void PlaySound(AudioClip _audio, Vector3 _position, float _overrideVolume = 1f)
    {
        PlaySoundInternal(_audio, _position, _overrideVolume);
    }
    public void PlaySound(AudioClip _audio, Vector3 _position, float _overrideVolume = 1f, float _pitch = 1)
    {
        PlaySoundInternal(_audio, _position, _overrideVolume, _pitch);
    }

    private void PlaySound(AudioClip _audio)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioSource newAS = GetAudioSource();
            newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master;
            newAS.clip = _audio;
            newAS.spatialBlend = 0f;
            newAS.transform.position = Camera.main.transform.position;
            newAS.Play();
            sfxGo.Add(newAS);
        }
    }

    private AudioSource GetAudioSource()
    {
        GameObject go;
        AudioSource newAS;
        if (sfxGoOnHold.Count == 0)
        {
            go = new GameObject("AudioSourceOBJECT");
            newAS = go.AddComponent<AudioSource>();
            newAS.playOnAwake = false;
            DontDestroyOnLoad(go);
        }
        else
        {
            newAS = sfxGoOnHold[0];
            sfxGoOnHold.RemoveAt(0);
            newAS.playOnAwake = false;
            newAS.gameObject.SetActive(true);
        }
        newAS.priority = 15;
        newAS.pitch = 1f;
        return newAS;
    }

    public AudioClip jumpSound;
    public AudioClip groundHitSound;
    public void PlayJumpSFX()
    {
        PlaySound(jumpSound);
    }

    public void PlayGroundHitSFX()
    {
        PlaySound(groundHitSound);
    }
    // Update is called once per frame
    public void PlaySFX(AudioClip _audio)
    {
        PlaySound(_audio);
    }

    public void PlaySFX(string _audio, Vector3 _position)
    {
        PlaySound(_audio, _position);
    }

    public void PlaySFX(string _audio, Transform _parent)
    {
        PlaySound(_audio, _parent);
    }

    public void PlaySFX(AudioClip _audio, Vector3 _position)
    {
        PlaySound(_audio, _position);
    }

    public void PlaySFXbyID(int index)
    {
        PlaySound(SFXList[index]);
    }

    public void ChangeFootStepType(FootStepSoundType _target)
    {
        currentFootStepType = _target;
        switch (currentFootStepType)
        {
            case FootStepSoundType.GROUND:
                footsteps = groundFootsteps;
                break;
            case FootStepSoundType.METAL:
                footsteps = metalfootsteps;
                break;
            case FootStepSoundType.WATER:
                footsteps = waterfootsteps;
                break;
            case FootStepSoundType.DIRT:
                footsteps = dirtFootsteps;
                break;
        }
    }

    public void PlayClothSound(Vector3 _position, float volumeMultiplier = 1f)
    {
        if (GameManager.Instance.enableSFX)
        {
            AudioSource newAS = GetAudioSource();
            newAS.transform.position = _position;
            newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * volumeMultiplier;
            newAS.clip = clothMovement[Random.Range(0, clothMovement.Length)];
            newAS.PlayDelayed(0.001f);
            sfxGo.Add(newAS);
        }
    }

    public void PlayGroundCollisionSound(Vector3 _position, float volumeMultiplier = 1f) //TODO: get better sounds
    {
        if (GameManager.Instance.enableSFX)
        {
            if (footsteps.Length == 0) ChangeFootStepType(FootStepSoundType.GROUND);
            AudioSource newAS = GetAudioSource();
            newAS.transform.position = _position;
            newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * volumeMultiplier;
            newAS.clip = footsteps[Random.Range(0, footsteps.Length)];
            newAS.pitch = Random.Range(0.9f, 1.05f);
            newAS.time = newAS.clip.length * 0.25f;
            newAS.Play();
            sfxGo.Add(newAS);
        }
    }

    public void PlayFootstep(Vector3 _position, float volumeMultiplier = 1f, bool _instant = false)
    {
        if (GameManager.Instance.enableSFX)
        {
            if (footsteps.Length == 0) ChangeFootStepType(FootStepSoundType.GROUND);
            PlayClothSound(_position, volumeMultiplier * 0.09f);
            AudioSource newAS = GetAudioSource();
            if (_instant) volumeMultiplier += 0.1f;
            newAS.transform.position = _position;
            newAS.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * volumeMultiplier;
            newAS.clip = footsteps[Random.Range(0, footsteps.Length)];
            newAS.pitch = Random.Range(0.9f, 1.05f);
            float footstepDelay = 0.15f;
            if (_instant) footstepDelay = 0f;
            newAS.PlayDelayed(footstepDelay);
            sfxGo.Add(newAS);
        }
    }
}
