using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class uPSGMusicEffectSample : MonoBehaviour
{
    /**** v0.9.12beta ****/

    /// <summary>
    /// This is a sample that synthesizes background music using four PSG Players and an MultiChannelController, and synthesizes sound effects using an additional PSG Player.
    /// This script is attached to the SceneController in the MusicAndEffectSample scene.
    /// The MML is displayed in the InputField at the center of the screen and streamed using the "Play / Stop" button.
    /// The sample MML loads the MML text file located in the Resources folder.
    /// MML can be manually rewritten and will be reflected each time it is played back.
    /// Pressing the "SE 1 – 5" buttons mutes one BGM channel and streams the sound effects.
    /// Select "Rendered" in the "SE Play Mode" dropdown to plays the sound effect AudioClip rendered at startup.
    /// </summary>

    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private MultiChannelController multiChannelController;   // MultiChannelController for BGM
    [SerializeField] private PSGPlayer psgPlayerSE; // PSG Player for Sound Effects
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider volumeBgmSlider;
    [SerializeField] private Slider volumeSeSlider;
    [SerializeField] private TMP_InputField interruptSampleInputField;
    [SerializeField] private GameObject asyncRenderPanel;
    [SerializeField] private TMP_Dropdown playModeDropdown;
    [SerializeField] private GameObject renderingPanel;
    [SerializeField] private RectTransform progressBar;
    [SerializeField] private GameObject seModePanel;

    [SerializeField] private AudioSource SEAudioSource;   // AudioSource for playing rendered clip.

    public string mmlString;
    private string bgmMML;
    private string[] seMMLs;
    private int seMMLIndex;
    private bool isMute = false;
    private AudioClip[] seClips;
    private int playMode = 0;
    private bool isPlayMixed = false;
    private bool isAsyncRendering = false;
    private int seMode = 0;

    private int audioSampleRate = 32000;

    // The number of samples processed per frame during asynchronous rendering.
    // The higher the value, the shorter the rendering time, but since the number of operations increases, this leads to a drop in frame rate.
    private int interruptSample = 10000;

    private float renderStartTime;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        seMMLIndex = -1;
        seMMLs = new string[] {
            "// JUMP\nt120@2V1{,,,,,,,,,,,,,,,,,,14,13,12,11,10,9,8,7,6,5,4,3,2,1,0}\nv15l4o4S-10a32&@1S+40V1aS0" ,
            "// KICK\nt120@2V1{9,10,11,12,13,14,15}\nl16G90V1S+80o4b->fS0" ,
            "// MUSHROOM\nt120@2v15l64G99o4c32gg+c+32g+ad32aa+d+32a+be32b>c<f32>cc+<f+32>c+d<g32>dd+" ,
            "// 1UP\nt200@2V1{15,14,13,12,11,10,9,8,7,6}\nV1l8o6eg>ecdg" ,
            "// COIN\nt120@2V1{15,14,,13,,12,,11,,10,,9,,8,,7,6,,5,4,,3,2,,1,0}\nv15G99o5l4b32>V1e"
        };
        bgmMML = Resources.Load<TextAsset>("sample-bgm_MML").text;
        Resources.UnloadUnusedAssets();
        inputField.text = bgmMML;
        mmlString = bgmMML;
        multiChannelController.SetAllChannelsSampleRate(audioSampleRate);    // Set the BGM sample rate
        multiChannelController.SetAllChannelClipSize(200); // Set the length of the BGM AudioClip

        audioMixer.GetFloat("PSG-Mix", out float _volBgm);
        _volBgm = Mathf.Clamp(_volBgm, -80f, 20f);
        volumeBgmSlider.value = Mathf.Clamp01(Mathf.Pow(10f, _volBgm / 20f));

        audioMixer.GetFloat("PSG-Mix", out float _volSe);
        _volSe = Mathf.Clamp(_volSe, -80f, 20f);
        volumeSeSlider.value = Mathf.Clamp01(Mathf.Pow(10f, _volSe / 20f));

        seClips = new AudioClip[seMMLs.Length];
        for(int seId = 0; seId < seMMLs.Length; seId++)
        {
            // Pre-render the MML for sound effects and prepare them as AudioClips.
            psgPlayerSE.mmlString = seMMLs[seId];
            psgPlayerSE.DecodeMML();
            seClips[seId] = psgPlayerSE.ExportRenderedAudioClip(false);
        }

        renderingPanel.SetActive(false);
        asyncRenderPanel.SetActive(false);
#if UNITY_WEBGL
        seMode = 1;
        seModePanel.SetActive(false);
        var items = new List<string>{ "Rendered", "Async Rendered" };
#else
        var items = new List<string> { "Stream", "Rendered", "Async Rendered" };
#endif
        playModeDropdown.options.Clear();
        playModeDropdown.AddOptions(items);
        playModeDropdown.value = playMode;
        playModeDropdown.RefreshShownValue();
    }

    // Update is called once per frame
    void Update()
    {
        // Mute BGM channel A while sound effects are playing
        if (isMute && !psgPlayerSE.IsPlaying())
        {
#if UNITY_WEBGL
            multiChannelController.MuteChannel(0, false);
#else
            if (playMode == 0)
            {
                multiChannelController.NoteSyncMuteChannel(0, false);
            }
            else
            {
                multiChannelController.MuteChannel(0, false);
            }
#endif
            isMute = false;
        }

        if (isAsyncRendering)
        {
            progressBar.localScale = new Vector3(multiChannelController.asyncMultiRenderProgress, 1, 1);
            if (multiChannelController.asyncMultiRenderIsDone) // Check if asynchronic rendering is done.
            {
                multiChannelController.ExportMixedAudioClip(audioSampleRate, true);
                if (isPlayMixed)
                {
                    multiChannelController.PlayMixedRenderedAudioClip(true);    // Play mixed rendered audio clip.
                }
                else
                {
                    multiChannelController.PlayAllChannelsRenderedClipData(true);    // Play rendered clip at each channels.
                }

                isAsyncRendering = false;
                renderingPanel.SetActive(false);
                Debug.Log($"AsyncRenderTime:{Time.realtimeSinceStartup - renderStartTime}sec.");
            }
        }
    }

    public void OnPlayButton()
    {
        if (multiChannelController.IsAnyChannelPlaying())  // Either a PSG Player is currently playing.
        {
            multiChannelController.StopAllChannels();  // Stop playing all PSG Players.
            return;
        }
        renderStartTime = Time.realtimeSinceStartup;
#if UNITY_WEBGL
        switch (playMode)
        {
            case 0:
                PlayRendered();
                break;
            case 1:
                PlayRenderedAsync();
                break;
        }
#else
        switch (playMode)
        {
            case 0:
                PlayStream();
                break;
            case 1:
                PlayRendered();
                break;
            case 2:
                PlayRenderedAsync();
                break;
        }
#endif
    }

    private void PlayStream()
    {
        multiChannelController.SplitMML(mmlString);    // Distribute the multi-channel MML to each PSG Player.
        multiChannelController.PlayAllChannels();  // Decode and play on all PSG Players.
        Debug.Log($"StreamPrepareTime:{Time.realtimeSinceStartup - renderStartTime}sec.");
    }

    private void PlayRendered()
    {
        multiChannelController.SplitMML(mmlString);    // Distribute the multi-channel MML to each PSG Player.
        multiChannelController.DecodeAllChannels();    // Decode on all PSG Players.
        multiChannelController.ExportMixedAudioClip(audioSampleRate, false);  // Render sequence to AudioClip.
        if (isPlayMixed)
        {
            multiChannelController.PlayMixedRenderedAudioClip(true);
        }
        else
        {
            multiChannelController.PlayAllChannelsRenderedClipData(true);
        }
        Debug.Log($"RenderTime:{Time.realtimeSinceStartup - renderStartTime}sec.");
    }

    private void PlayRenderedAsync()
    {
        multiChannelController.SplitMML(mmlString);    // Distribute the multi-channel MML to each PSG Player.
        multiChannelController.DecodeAllChannels();    // Decode on all PSG Players.
        isAsyncRendering = multiChannelController.RenderMultiSeqToClipDataAsync(audioSampleRate, interruptSample);  // Start rendering asynchronous.
        if (isAsyncRendering) { renderingPanel.SetActive(true); }
    }

    public void OnChangePlayMode(int id)
    {
        playMode = id;
#if UNITY_WEBGL
        switch (playMode)
        {
            case 0:
                asyncRenderPanel.SetActive(false);
                break;
            case 1:
                asyncRenderPanel.SetActive(true);
                break;
        }
#else
        switch (playMode)
        {
            case 0:
                asyncRenderPanel.SetActive(false);
                break;
            case 1:
                asyncRenderPanel.SetActive(false);
                break;
            case 2:
                asyncRenderPanel.SetActive(true);
                break;
        }
#endif
    }
    public void OnInterruptSampleInputEdited(string inputText)
    {
        interruptSample = int.Parse(inputText);
        interruptSample = Mathf.Clamp(interruptSample, 100, 100000);
        interruptSampleInputField.text = interruptSample.ToString();
    }

    public void OnSeButton(int id)
    {
#if UNITY_WEBGL
        PlayRenderedSe(id);
#else
        if (seMode == 0)
        {
            PlayStreamSe(id);
        }
        else
        {
            PlayRenderedSe(id);
        }
#endif
    }

    public void OnChangeSeMode(int id)
    {
        seMode = id;
    }

    private void PlayStreamSe(int id)
    {
        if (psgPlayerSE.IsPlaying())    // Is the sound effect playing?
        {
            psgPlayerSE.Stop(); // Stop sound effects
        }
        if (seMMLIndex == id)
        {
            psgPlayerSE.PlayDecoded();  // If the same sound effect plays consecutively, play it without decoding the MML.
        }
        else
        {
            psgPlayerSE.mmlString = seMMLs[id];    // Pass the new MML
            psgPlayerSE.Play(); // Decode and play sound effects
        }
        seMMLIndex = id;
        multiChannelController.NoteSyncMuteChannel(0, true);    // Mute BGM Channel A
        isMute = true;
    }

    private void PlayRenderedSe(int id)
    {
        // Play pre-rendered sound effects
        if (SEAudioSource.isPlaying)
        {
            SEAudioSource.Stop();
        }
        SEAudioSource.clip = seClips[id];
        SEAudioSource.loop = false;
        SEAudioSource.Play();
        multiChannelController.MuteChannel(0, true);    // Mute the channel.
        isMute = true;
    }

    public void OnInputChange(string inputText)
    {
        mmlString = inputText.Replace("\r", "");
        if (mmlString != inputText)
        {
            inputField.text = mmlString;
        }
    }

    public void OnNextButton()
    {
        SceneManager.LoadScene("PsgAndDpcmSample");
    }

    public void OnBgmVolumeChange(float val)
    {
        val = Mathf.Clamp(val, 0.0001f, 10f);
        audioMixer.SetFloat("PSG-Mix", 20f * Mathf.Log10(val));
    }
    public void OnSeVolumeChange(float val)
    {
        val = Mathf.Clamp(val, 0.0001f, 10f);
        audioMixer.SetFloat("PSG-SE", 20f * Mathf.Log10(val));
    }
}
