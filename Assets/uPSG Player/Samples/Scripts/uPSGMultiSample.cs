using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class uPSGMultiSample : MonoBehaviour
{
    /**** v1.0.0 ****/

    /// <summary>
    /// This is a sample that synthesizes polyphonic sound using four PSG Players and an MultiChannelController.
    /// This script is attached to the SceneController in the MultiChannelSample scene.
    /// The MML is displayed in the InputField at the center of the screen and streamed using the "Play / Stop" button.
    /// The sample MML loads the MML text file located in the Resource folder.
    /// MML can be manually rewritten and will be reflected each time it is played back.
    /// Select "Rendered" in the "Play Mode" dropdown to render the entire MML into an AudioClip.
    /// Regular rendering places a load on the CPU, so playback may freeze briefly until it starts.
    /// Select "Async Rendered" in the "Play Mode" dropdown to render asynchronously.
    /// Since asynchronous rendering renders each frame separately based on the value of the "Interrupt Sample", it takes time but helps distribute the CPU load.
    /// During rendering, you can combine them into a single AudioClip by turning on "Mix All Channels".
    /// The volume of mixed AudioClips is reduced to prevent distortion.
    /// Pressing "Import Sequence" will load the JSON file from the Resources folder and play it as a stream.
    /// Pressing "Export Sequence" displays the decoded MML sequence in JSON format.
    /// </summary>

    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private MultiChannelController multiChannelController;   // Register the placed MultiChannelController component.
    [SerializeField] private AudioMixer audioMixer; // Use AudioMixer to easily adjust the volume.
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private AudioSource audioSource;   // AudioSource for playing rendered clip.
    [SerializeField] private TMP_InputField interruptSampleInputField;

    [SerializeField] private GameObject asyncRenderPanel;
    [SerializeField] private GameObject playMixToggle;

    [SerializeField] private GameObject jsonPanel;
    [SerializeField] private TMP_InputField multiSeqJsonField;  // Field for JSON display.

    [SerializeField] private TMP_Dropdown playModeDropdown;
    [SerializeField] private GameObject renderingPanel;
    [SerializeField] private RectTransform progressBar;
    private int playMode = 0;
    private bool isPlayMixed = false;
    private bool isAsyncRendering = false;

    public string mmlString;
    private bool[] isMute = new bool[4];

    private int audioSampleRate = 32000;

    // The number of samples processed per frame during asynchronous rendering.
    // The higher the value, the shorter the rendering time, but since the number of operations increases, this leads to a drop in frame rate.
    private int interruptSample = 10000;

    private string[] sampleMml = {
        "sample-multi_channel_MML",
        "sample-wavetable_MML"
    };
    private int sampleMmlIndex = 0;

    private float renderStartTime;

    void Start()
    {
        multiChannelController.SetAllChannelsSampleRate(32000);    // Set the sample rate for all PSG Players.
        mmlString = Resources.Load<TextAsset>(sampleMml[sampleMmlIndex]).text; // Load sample MML from the Resources folder.
        Resources.UnloadUnusedAssets();
        inputField.text = mmlString;
        interruptSampleInputField.text = interruptSample.ToString();

        audioMixer.GetFloat("PSG-Mix", out float _vol);
        _vol = Mathf.Clamp(_vol, -80f, 20f);
        float val = Mathf.Clamp01(Mathf.Pow(10f, _vol / 20f));
        volumeSlider.value = val;
        jsonPanel.SetActive(false);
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

    public void OnInputChange(string inputText)
    {
        mmlString = inputText.Replace("\r", "");
        if (mmlString != inputText)
        {
            inputField.text = mmlString;
        }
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

    public void OnInterruptSampleInputEdited(string inputText)
    {
        interruptSample = int.Parse(inputText);
        interruptSample = Mathf.Clamp(interruptSample, 100, 100000);
        interruptSampleInputField.text = interruptSample.ToString();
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

    public void OnNextButton()
    {
        SceneManager.LoadScene("MusicAndEffectSample");
    }

    public void OnVolumeChange(float val)
    {
        val = Mathf.Clamp(val, 0.0001f, 10f);
        audioMixer.SetFloat("PSG-Mix", 20f * Mathf.Log10(val));
    }

    public void OnExportJson()
    {
        jsonPanel.SetActive(true);
        multiChannelController.SplitMML(mmlString);
        multiSeqJsonField.text = multiChannelController.DecodeAndExportMultiSeqJson(false);    // Serialize the sequence into JSON.
    }

    public void OnCopyJson()
    {
        GUIUtility.systemCopyBuffer = multiChannelController.DecodeAndExportMultiSeqJson(true);
    }

    public void OnImportJson()
    {
        if (multiChannelController.IsAnyChannelPlaying())  // Either a PSG Player is currently playing.
        {
            multiChannelController.StopAllChannels();  // Stop playing all PSG Players.
        }
        else
        {
            string multiSeqJson = Resources.Load<TextAsset>("sample-multi-sequence_json").text; // Load the sample JSON file.
            multiChannelController.ImportMultiSeqJson(multiSeqJson);   // Deserialize JSON into a sequence.
#if UNITY_WEBGL
            multiChannelController.RenderMultiSeqToClipData(audioSampleRate);
            multiChannelController.PlayAllChannelsRenderedClipData(true);
#else
            multiChannelController.PlayAllChannelsDecoded();   // Play the sequence.
#endif
        }
    }

    public void OnJsonClose()
    {
        jsonPanel.SetActive(false);
    }
}
