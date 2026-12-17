using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class uPSGDPCMSample : MonoBehaviour
{
    /**** v1.0.0 ****/

    /// <summary>
    /// This is a sample that uses 5 PSG players to play 4 PSG sounds and 1 DPCM sound.
    /// DPCM data is loaded and used from binary files generated in advance by DpcmConverter.
    /// In this sample, DPCM data is assigned only to Channel E, so DPCM will not play on the other channels.
    /// Also, since DPCM has trouble reproducing particularly high frequencies, I've turned up the volume on the AudioSource in Channel E.
    /// </summary>

    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private MultiChannelController multiChannelController;   // Register the placed MultiChannelController component.
    [SerializeField] private AudioMixer audioMixer; // Use AudioMixer to easily adjust the volume.
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_InputField interruptSampleInputField;
    [SerializeField] private GameObject asyncRenderPanel;
    [SerializeField] private GameObject playMixToggle;
    [SerializeField] private TMP_Dropdown playModeDropdown;
    [SerializeField] private GameObject renderingPanel;
    [SerializeField] private RectTransform progressBar;

    [SerializeField] private PSGPlayer dpcmPlayer; // PSG Player for playing DPCM datas.

    public string mmlString;
    private int audioSampleRate = 44100;
    private string[] sampleMml = {
        "sample-PSG_and_DPCM_MML",
        "sample-PSG_and_DPCM_MML2"
    };
    private int sampleMmlIndex = 0;
    private bool[] isMute = new bool[5];

    // The number of samples processed per frame during asynchronous rendering.
    // The higher the value, the shorter the rendering time, but since the number of operations increases, this leads to a drop in frame rate.
    private int interruptSample = 10000;

    private int playMode = 0;
    private bool isPlayMixed = false;
    private bool isAsyncRendering = false;

    private float renderStartTime;


    private void Start()
    {
        multiChannelController.SetAllChannelsSampleRate(audioSampleRate);    // Set the sample rate for all PSG Players.
        mmlString = Resources.Load<TextAsset>(sampleMml[sampleMmlIndex]).text; // Load sample MML from the Resources folder.
        inputField.text = mmlString;

        // Load the DPCM datas from the Resources folder and register it in PSGPlayer's dpcmDataList.
        dpcmPlayer.dpcmDataList.Clear();
        byte[] dpcmData1 = Resources.Load<TextAsset>("dpcm_woodblock-max_Rate_24_28kHz").bytes;
        dpcmPlayer.dpcmDataList.Add(dpcmData1);
        byte[] dpcmData2 = Resources.Load<TextAsset>("dpcm_timbales-max_Rate_24_28kHz").bytes;
        dpcmPlayer.dpcmDataList.Add(dpcmData2);
        byte[] dpcmData3 = Resources.Load<TextAsset>("dcpm_kick_Rate_24_28kHz").bytes;
        dpcmPlayer.dpcmDataList.Add(dpcmData3);
        byte[] dpcmData4 = Resources.Load<TextAsset>("dcpm_snare_Rate_24_28kHz").bytes;
        dpcmPlayer.dpcmDataList.Add(dpcmData4);
        Resources.UnloadUnusedAssets();

        audioMixer.GetFloat("PSG-Mix", out float _vol);
        _vol = Mathf.Clamp(_vol, -80f, 20f);
        float val = Mathf.Clamp01(Mathf.Pow(10f, _vol / 20f));
        volumeSlider.value = val;
        renderingPanel.SetActive(false);
        asyncRenderPanel.SetActive(false);
#if UNITY_WEBGL
        playMixToggle.SetActive(true);
        var items = new List<string>{ "Rendered", "Async Rendered" };
#else
        playMixToggle.SetActive(false);
        var items = new List<string> { "Stream", "Rendered", "Async Rendered" };
#endif
        playModeDropdown.options.Clear();
        playModeDropdown.AddOptions(items);
        playModeDropdown.value = playMode;
        playModeDropdown.RefreshShownValue();
    }

    private void Update()
    {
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
                playMixToggle.SetActive(true);
                break;
            case 1:
                asyncRenderPanel.SetActive(true);
                playMixToggle.SetActive(true);
                break;
        }
#else
        switch (playMode)
        {
            case 0:
                asyncRenderPanel.SetActive(false);
                playMixToggle.SetActive(false);
                break;
            case 1:
                asyncRenderPanel.SetActive(false);
                playMixToggle.SetActive(true);
                break;
            case 2:
                asyncRenderPanel.SetActive(true);
                playMixToggle.SetActive(true);
                break;
        }
#endif
    }

    public void OnPlayMixToggle(bool isOn)
    {
        isPlayMixed = isOn;
    }

    public void OnInterruptSampleInputEdited(string inputText)
    {
        interruptSample = int.Parse(inputText);
        interruptSample = Mathf.Clamp(interruptSample, 100, 100000);
        interruptSampleInputField.text = interruptSample.ToString();
    }

    public void OnInputChange(string inputText)
    {
        mmlString = inputText.Replace("\r", "");
        if (mmlString != inputText)
        {
            inputField.text = mmlString;
        }
    }

    public void OnVolumeChange(float val)
    {
        val = Mathf.Clamp(val, 0.0001f, 10f);
        audioMixer.SetFloat("PSG-Mix", 20f * Mathf.Log10(val));
    }

    public void OnCopyMml()
    {
        GUIUtility.systemCopyBuffer = mmlString;
    }

    public void OnClearMml()
    {
        mmlString = "";
        inputField.text = mmlString;
    }

    public void OnNextButton()
    {
        SceneManager.LoadScene("DTMFsample");
    }

    public void OnReloadMml()
    {
        mmlString = Resources.Load<TextAsset>(sampleMml[sampleMmlIndex]).text;
        Resources.UnloadUnusedAssets();
        inputField.text = mmlString;
    }

    public void OnChangeMml()
    {
        sampleMmlIndex++;
        if (sampleMmlIndex > sampleMml.Length - 1)
        {
            sampleMmlIndex = 0;
        }
        OnReloadMml();
    }

    public void OnMuteToggleA(bool _isMute)
    {
        isMute[0] = _isMute;
        OnMute(0, isMute[0]);
    }
    public void OnMuteToggleB(bool _isMute)
    {
        isMute[1] = _isMute;
        OnMute(1, isMute[1]);
    }
    public void OnMuteToggleC(bool _isMute)
    {
        isMute[2] = _isMute;
        OnMute(2, isMute[2]);
    }
    public void OnMuteToggleD(bool _isMute)
    {
        isMute[3] = _isMute;
        OnMute(3, isMute[3]);
    }
    public void OnMuteToggleE(bool _isMute)
    {
        isMute[4] = _isMute;
        OnMute(4, isMute[4]);
    }

    private void OnMute(int _ch, bool _isMute)
    {
#if UNITY_WEBGL
        multiChannelController.MuteChannel(_ch, _isMute);   // Mute the channel.
#else
        if (playMode == 0)
        {
            multiChannelController.NoteSyncMuteChannel(_ch, _isMute);   // Mute the channel with note sync.
        }
        else
        {
            multiChannelController.MuteChannel(_ch, _isMute);   // Mute the channel.
        }
#endif
    }
}
