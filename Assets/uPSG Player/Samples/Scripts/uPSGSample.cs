using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class uPSGSample : MonoBehaviour
{
    /**** v1.0.0 ****/

    /// <summary>
    /// This is a sample that synthesizes a monophonic sound using one PSG Player.
    /// This script is attached to the SceneController in the SingleChannelSample scene.
    /// The MML is displayed in the central InputField, and pressing the ÅgPlay / StopÅh button starts streaming playback.
    /// Click the "Change Sample MML" button to change the sample MML.
    /// MML can be manually rewritten and will be reflected each time it is played back.
    /// Select "Rendered" in the "Play Mode" dropdown to render the entire MML into an AudioClip.
    /// Regular rendering places a load on the CPU, so playback may freeze briefly until it starts.
    /// Select "Async Rendered" in the "Play Mode" dropdown to render asynchronously.
    /// Since asynchronous rendering renders each frame separately based on the value of the "Interrupt Sample", it takes time but helps distribute the CPU load.
    /// Pressing "Import Sequence" will load the JSON file from the Resources folder and play it as a stream.
    /// Pressing "Export Sequence" displays the decoded MML sequence in JSON format.
    /// </summary>

    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private PSGPlayer psgPlayer;   // Register the placed PSG Player prefab.
    [SerializeField] private AudioSource audioSource;   // AudioSource for playing rendered clip.
    [SerializeField] private Slider volumeSlider;

    public string mmlString;

    [SerializeField] private GameObject jsonPanel;
    [SerializeField] private TMP_InputField jsonField;  // Field for JSON display.
    [SerializeField] private GameObject renderingPanel;
    [SerializeField] private RectTransform progressBar;
    [SerializeField] private GameObject asyncRenderPanel;
    [SerializeField] private TMP_InputField interruptSampleInputField;
    [SerializeField] private TMP_Dropdown playModeDropdown;

    private string[] sampleMMLs;
    private int sampleMMLIndex;
    private bool isAsyncRendering;
    private int playMode = 0;
    // The number of samples processed per frame during asynchronous rendering.
    // The higher the value, the shorter the rendering time, but since the number of operations increases, this leads to a drop in frame rate.
    private int interruptSample = 10000;

    private float renderStartTime;

    void Start()
    {
        sampleMMLIndex = 0;
        sampleMMLs = new string[] {
            "// CURSE\nt150@1v15l16\no2 b>b<b->b-< b>b<b->b-< b>b<b->b-< b>b<b->b-\ne8.g32a-32<b-",
            "// NOISE\nt150@5v15l8\no5 g g- f e e- d d- c < b b- a a- g g- f e",
            "// LOOP\nt150@2v12l16\no5Lc>c<b>cec<b>c<\nc>c<b->cec<b>c<\nc>c<a>cec<b>c<\nc>c<b->cec<b>c<",
            "// JUMP\nt120@2V1{15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,14,13,12,11,10,9,8,7,6,5,4,3,2,1,0}\nv15l4o4S-10a32&@1S+40V1aS0",
            "// KICK\nt120@2V1{9,10,11,12,13,14,15}\nl16G90V1S+80o4b->fS0",
            "// MUSHROOM\nt120@2v15l64G99o4c32gg+c+32g+ad32aa+d+32a+be32b>c<f32>cc+<f+32>c+d<g32>dd+",
            "// 1UP\nt200@2V1{15,14,13,12,11,10,9,8,7,6}\nV1l8o6eg>ecdg",
            "// COIN\nt120@2V1{15,14,14,13,13,12,12,11,11,10,10,9,9,8,8,7,6,6,5,4,4,3,2,2,1,0}\nv15G99o5l4b32>V1e"
        };
        mmlString = sampleMMLs[sampleMMLIndex];
        inputField.text = mmlString;
        psgPlayer.mmlString = mmlString;    // Insert MML into the mmlString variable of the PSG Player.
        psgPlayer.sampleRate = 44100;   // Set the sample rate for the PSG Player.
        jsonPanel.SetActive(false);
        volumeSlider.value = psgPlayer.GetComponent<AudioSource>().volume;
        interruptSampleInputField.text = interruptSample.ToString();
        isAsyncRendering = false;
        renderingPanel.SetActive(false);
        asyncRenderPanel.SetActive(false);
#if UNITY_WEBGL
        var items = new List<string>{ "Rendered", "Async Rendered" };
#else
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
            progressBar.localScale = new Vector3(psgPlayer.asyncRenderProgress, 1, 1);
            if (psgPlayer.asyncRenderIsDone)    // Check if asynchronic rendering is done.
            {
                psgPlayer.ExportRenderedAudioClip(true);    // Render sequence to AudioClip.
                psgPlayer.PlayRenderedClipData(true);
                isAsyncRendering = false;
                renderingPanel.SetActive(false);
                Debug.Log($"AsyncRenderTime:{Time.realtimeSinceStartup - renderStartTime}sec.");
            }
        }
    }

    public void OnPlayButton()
    {
        if (psgPlayer.IsPlaying())  // Is the PSG Player playing?
        {
            psgPlayer.Stop();   // Stop playback.
            return;
        }
        renderStartTime = Time.realtimeSinceStartup;
#if UNITY_WEBGL
        switch (playMode)
        {
            case 0:
                OnRenderAudioClip();
                break;
            case 1:
                OnAsyncRenderAudioClip();
                break;
        }
#else
        switch (playMode)
        {
            case 0:
                psgPlayer.Play();   // Decode MML and play.
                Debug.Log($"StreamPrepareTime:{Time.realtimeSinceStartup - renderStartTime}sec.");
                break;
            case 1:
                OnRenderAudioClip();
                break;
            case 2:
                OnAsyncRenderAudioClip();
                break;
        }
#endif
    }

    public void OnRenderAudioClip()
    {
        if (audioSource.isPlaying) { audioSource.Stop(); return; }
        psgPlayer.DecodeMML();  // Decode MML in PSG Player.
        psgPlayer.ExportRenderedAudioClip(false);  // Render sequence to AudioClip.
        psgPlayer.PlayRenderedClipData(true);
        Debug.Log($"RenderTime:{Time.realtimeSinceStartup - renderStartTime}sec.");
    }

    public void OnAsyncRenderAudioClip()
    {
        if (audioSource.isPlaying || isAsyncRendering) { audioSource.Stop(); return; }
        psgPlayer.DecodeMML();  // Decode MML in PSG Player.
        psgPlayer.RenderSeqToClipDataAsync(interruptSample);  // Render sequence to AudioClip asynchronic.
        isAsyncRendering = true;
        renderingPanel.SetActive(true);
    }

    public void OnChangeSampleMML()
    {
        sampleMMLIndex++;
        if (sampleMMLIndex >= sampleMMLs.Length) { sampleMMLIndex = 0; }
        mmlString = sampleMMLs[sampleMMLIndex];
        inputField.text = mmlString;
        psgPlayer.mmlString = mmlString;
    }

    public void OnInputChange(string inputText)
    {
        mmlString = inputText.Replace("\r", "");
        if (mmlString != inputText)
        {
            inputField.text = mmlString;
        }
        psgPlayer.mmlString = mmlString;
    }

    public void OnCopyMml()
    {
        GUIUtility.systemCopyBuffer = mmlString;
    }

    public void OnClearMml()
    {
        mmlString = "";
        inputField.text = mmlString;
        psgPlayer.mmlString = mmlString;
    }

    public void OnNextButton()
    {
        SceneManager.LoadScene("MultiChannelSample");
    }

    public void OnVolumeChange(float val)
    {
        psgPlayer.GetComponent<AudioSource>().volume = val;
    }

    public void OnInterruptSampleInputEdited(string inputText)
    {
        interruptSample = int.Parse(inputText);
        interruptSample = Mathf.Clamp(interruptSample, 100, 100000);
        interruptSampleInputField.text = interruptSample.ToString();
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

    public void OnExportJson()
    {
        jsonPanel.SetActive(true);
        jsonField.text = psgPlayer.DecodeAndExportSeqJson(true);    // Serialize the sequence into JSON.
    }

    public void OnCopyJson()
    {
        GUIUtility.systemCopyBuffer = psgPlayer.DecodeAndExportSeqJson(true);
    }

    public void OnJsonClose()
    {
        jsonPanel.SetActive(false);
    }

    public void OnImportJson()
    {
        string jsonString = Resources.Load<TextAsset>("sample-sequence_json").text; // Load the sample JSON file.
        Resources.UnloadUnusedAssets();
        if (psgPlayer.ImportSeqJson(jsonString))    // Deserialize JSON into a sequence.
        {
#if UNITY_WEBGL
            psgPlayer.RenderSequenceTodClipData();
            psgPlayer.PlayRenderedClipData(true);
#else
            psgPlayer.PlaySequence();
#endif
        }
    }
}
