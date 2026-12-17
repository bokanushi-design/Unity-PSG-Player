using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using uPSG;

public class MultiChannelController : MonoBehaviour
{
    /**** v1.0.0 ****/

    /// <summary>
    /// PSG Player component for each channel
    /// </summary>
    [Tooltip("PSG Player component for each channel")]
    [SerializeField] private PSGPlayer[] psgPlayers;
    /// <summary>
    /// MML data to split
    /// </summary>
    [Tooltip("MML data to split")]
    public string multiChMMLString;
    /// <summary>
    /// MML data after splitting
    /// </summary>
    [Tooltip("MML data after splitting")]
    private string[] mmlStrings;

    /// <summary>
    /// True when asynchronous rendering completes on all channels
    /// </summary>
    public bool asyncMultiRenderIsDone { get; private set; } = false;
    /// <summary>
    /// Progress during asynchronous rendering on all channels
    /// </summary>
    public float asyncMultiRenderProgress { get; private set; } = 0f;

    private List<bool> renderStartedList = new();
    private bool isAsyncMultiRendering = false;
    private int allChSampleRate = ConstValue.DEFAULT_SAMPLE_RATE;

    private List<double> chSyncPositionList = new();
    private float chSyncToleranceTime = ConstValue.DEFAULT_TOLERANCE_TIME;

    /// <summary>
    /// AudioClip output by ExportMixedAudioClip()
    /// </summary>
    public AudioClip mixedRenderedAudioClip;
    /// <summary>
    /// Sample position of loop point in mixed rendered data (-1 if no loop position)
    /// </summary>
    public int loopPointSamplePos = -1;
    private bool isRenderedLoopPlaying = false;

    private AudioSource audioSourceForMixedAudioClip;


    private void Awake()
    {
        if (!CheckPlayersReady())
        {
            Debug.LogError("PSG Player component not attached : " + gameObject.name);
        }
    }

    private void Start()
    {
        if (CheckPlayersReady()) {
            int channelId = 0;
            foreach (var pPlayer in psgPlayers)
            {
                pPlayer.multiChannelController = this;
                pPlayer.channelId = channelId;
                channelId++;
            }
            audioSourceForMixedAudioClip = psgPlayers[0].gameObject.GetComponent<AudioSource>();
        }
    }

    private void Update()
    {
        if (isAsyncMultiRendering)
        {
            int pNum = 0;
            float pSum = 0;
            int pIndex = 0;
            asyncMultiRenderIsDone = true;
            foreach (var pPlayer in psgPlayers)
            {
                if (renderStartedList[pIndex])
                {
                    asyncMultiRenderIsDone &= pPlayer.asyncRenderIsDone;
                    pSum += pPlayer.asyncRenderProgress;
                    pNum++;
                }
                pIndex++;
            }
            asyncMultiRenderProgress = pSum / pNum;
            isAsyncMultiRendering = !asyncMultiRenderIsDone;
        }

        if (isRenderedLoopPlaying && (loopPointSamplePos > -1))
        {
            if (audioSourceForMixedAudioClip.isPlaying)
            {
                if (audioSourceForMixedAudioClip.timeSamples >= (mixedRenderedAudioClip.samples - 2))
                {
                    audioSourceForMixedAudioClip.timeSamples = loopPointSamplePos;
                }
            }
            else
            {
                audioSourceForMixedAudioClip.Play();
                audioSourceForMixedAudioClip.timeSamples = loopPointSamplePos;
            }
        }
    }

    private bool CheckPlayersReady()
    {
        bool isOk = true;
        if (psgPlayers.Length == 0)
        {
            isOk = false;
        }
        else
        {
            foreach (var player in psgPlayers)
            {
                if (player == null)
                {
                    isOk = false;
                }
            }
        }
        return isOk;
    }

    /// <summary>
    /// Split the MML and send it to the PSG Player
    /// </summary>
    public void SplitMML()
    {
        if (!CheckPlayersReady())
        {
            Debug.LogError("PSG Player componet not attached : " + gameObject.name);
            return;
        }
        mmlStrings = new string[psgPlayers.Length];
        bool[] sendCh = new bool[psgPlayers.Length];
        StringReader reader = new StringReader(RemoveComments(multiChMMLString));   // Omit comments and put multiChMMLString into a StringReader
        string line;
        sendCh[0] = true;
        while ((line = reader.ReadLine()) != null)  // Process one line at a time
        {
            bool chFound = false;
            bool changeSend = false;
            bool[] _sendCh = new bool[psgPlayers.Length];
            int charCount = 0;
            while (charCount < line.Length)
            {
                char chr = line[charCount];
                if (chr >= 'A' && chr <= ('A' + psgPlayers.Length) || chr == ' ')   // If the character at the beginning of a line is an uppercase letter or a space
                {
                    if (chr != ' ')
                    {
                        // For uppercase letters, set the _sendCh property of the corresponding channel to True
                        int chId = chr - 'A';
                        if (chId < _sendCh.Length)
                        {
                            _sendCh[chId] = true;
                        }
                        chFound = true;
                    }
                    else
                    {
                        // If the character is a space, confirm the channel change
                        if (chFound) { changeSend = true; }
                    }
                }
                else
                {
                    break;
                }
                charCount++;
            }

            if (changeSend)
            {
                // If a channel change occurs, determine which channel to send the MML to
                sendCh = _sendCh;
            }

            for (int i = 0; i < sendCh.Length; i++)
            {
                if (sendCh[i])
                {
                    mmlStrings[i] += line.Substring(charCount) + "\n";
                }
            }
        }
        reader.Close();
        int idx = 0;
        foreach (var mml in mmlStrings)
        {
            psgPlayers[idx].mmlString = (mml != null) ? mml : "";
            idx++;
        }
    }

    /// <summary>
    /// Split the MML specified in the _multiChMMLString and send it to the PSG Player.
    /// </summary>
    /// <param name="_multiChMMLString"></param>
    public void SplitMML(string _multiChMMLString)
    {
        multiChMMLString = _multiChMMLString;
        SplitMML();
    }

    /// <summary>
    /// Start playing all PSG Player simultaneously
    /// </summary>
    public void PlayAllChannels()
    {
        if (!CheckPlayersReady()) { return; }
        chSyncPositionList.Clear();
        foreach (var player in psgPlayers)
        {
            player.Play();
        }
    }

    /// <summary>
    /// Start simultaneous playback of decoded sequences on all PSG player
    /// </summary>
    public void PlayAllChannelsDecoded()
    {
        if (!CheckPlayersReady()) { return; }
        chSyncPositionList.Clear();
        foreach (var player in psgPlayers)
        {
            player.PlayDecoded();
        }
    }

    /// <summary>
    /// Start simultaneous playback of sequences on all PSG player (same as PlayAllChannelsDecoded())
    /// </summary>
    public void PlayAllChannelsSequence()
    {
        PlayAllChannelsDecoded();
    }

    /// <summary>
    /// Decode MML on all PSG players
    /// </summary>
    public void DecodeAllChannels()
    {
        if (!CheckPlayersReady()) { return; }
        foreach (var pPlayer in psgPlayers)
        {
            pPlayer.DecodeMML();
        }
    }

    /// <summary>
    /// Stop all PSG Player playback
    /// </summary>
    public void StopAllChannels()
    {
        if (!CheckPlayersReady()) { return; }
        foreach (var player in psgPlayers)
        {
            player.Stop();
        }
        isRenderedLoopPlaying = false;
    }

    /// <summary>
    /// Mute the specified channel
    /// </summary>
    /// <param name="channel">Specifying the channel</param>
    /// <param name="isOn">Set to True to mute</param>
    public void MuteChannel(int channel, bool isOn)
    {
        if (!CheckPlayersReady()) { return; }
        psgPlayers[channel].Mute(isOn);
    }

    /// <summary>
    /// Mutes the volume of the currently playing audio, and the unmute timing aligns with the start of the next note.
    /// </summary>
    /// <param name="channel">Specifying the channel</param>
    /// <param name="isOn">True enables mute, and False to unmute on the next note-on event.</param>
    public void NoteSyncMuteChannel(int channel, bool isOn)
    {
        if (!CheckPlayersReady()) { return; }
        psgPlayers[channel].NoteSyncMute(isOn);
    }

    /// <summary>
    /// Set all PSG player sample rates
    /// </summary>
    /// <param name="_rate">Sample rate (Hz)</param>
    public void SetAllChannelsSampleRate(int _rate)
    {
        allChSampleRate = _rate;
        if (!CheckPlayersReady()) { return; }
        foreach (var player in psgPlayers)
        {
            player.sampleRate = _rate;
        }
    }

    /// <summary>
    /// Set the length of AudioClips all PSG Player that stream playback
    /// </summary>
    /// <param name="_msec">AudioClip duration (milliseconds)</param>
    public void SetAllChannelClipSize(int _msec)
    {
        if (!CheckPlayersReady()) { return; }
        foreach (var player in psgPlayers)
        {
            player.audioClipSizeMilliSec = _msec;
        }
    }

    /// <summary>
    /// Is any PSG Player's AudioSource clip currently playing?
    /// </summary>
    /// <returns>If any are playing, True</returns>
    public bool IsAnyChannelPlaying()
    {
        if (!CheckPlayersReady()) { return false; }
        bool result = false;
        foreach (var player in psgPlayers)
        {
            result |= player.IsPlaying();
        }
        return result;
    }

    /// <summary>
    /// Export decoded multi-channel sequences as JSON
    /// </summary>
    /// <param name="_prettyPrint">If True, format the output for readability</param>
    /// <returns>JSON formatted string</returns>
    public string ExportMultiSeqJson(bool _prettyPrint = false)
    {
        if (!CheckPlayersReady()) { return ""; }
        MultiSeqJson multiSeqJson = new();
        foreach (var pPlayer in psgPlayers)
        {
            SeqJson seqJson = pPlayer.GetSeqJson();
            multiSeqJson.seqJsonList.Add(seqJson);
        }
        string multiSeqJsonString = JsonUtility.ToJson(multiSeqJson, _prettyPrint);
        return multiSeqJsonString;
    }

    /// <summary>
    /// Decode multi-channel MML into sequences and export JSON
    /// </summary>
    /// <param name="_prettyPrint">If True, format the output for readability</param>
    /// <returns>JSON formatted string</returns>
    public string DecodeAndExportMultiSeqJson(bool _prettyPrint = false)
    {
        DecodeAllChannels();
        return ExportMultiSeqJson(_prettyPrint);
    }

    /// <summary>
    /// Import multichannel JSON data into sequences
    /// </summary>
    /// <param name="_jsonString">JSON formatted string</param>
    public void ImportMultiSeqJson(string _jsonString)
    {
        if (!CheckPlayersReady()) { return; }
        MultiSeqJson multiSeqJson = JsonUtility.FromJson<MultiSeqJson>(_jsonString);
        int seqJsonCount = 0;
        foreach (var pPlayer in psgPlayers)
        {
            if (seqJsonCount < multiSeqJson.seqJsonList.Count)
            {
                SeqJson seqJson = multiSeqJson.seqJsonList[seqJsonCount];
                pPlayer.SetSeqJson(seqJson);
            }
            else
            {
                SeqJson seqJson = new();
                seqJson.jsonTickPerNote = ConstValue.DEFAULT_TICK_PER_NOTE;
                SeqEvent seqEvent = new SeqEvent(SEQ_CMD.END_OF_SEQ, 0, 0);
                seqJson.jsonSeqList.Add(seqEvent);
                pPlayer.SetSeqJson(seqJson);
            }
            seqJsonCount++;
        }
    }

    /// <summary>
    /// Mix the waveform data rendered by each PSG Player and export it as an AudioClip.
    /// </summary>
    /// <param name="_sampleRate">Sample rate</param>
    /// <param name="isAsyncRendered">If true, use asynchronously rendered data.</param>
    /// <returns>Rendered AudioClip</returns>
    public AudioClip ExportMixedAudioClip(int _sampleRate, bool isAsyncRendered = false)
    {
        if (!CheckPlayersReady()) { return null; }
        chSyncPositionList.Clear();
        List<float[]> channelClipData = new();
        int mixedDataLength = 0;
        loopPointSamplePos = -1;
        SetAllChannelsSampleRate(_sampleRate);
        foreach (var pPlayer in psgPlayers)
        {
            float[] clipData = isAsyncRendered ? pPlayer.renderedDatas : pPlayer.RenderSequenceTodClipData();
            channelClipData.Add(clipData);
            if (clipData.Length > mixedDataLength) { mixedDataLength = clipData.Length; };
            if (loopPointSamplePos < pPlayer.loopPointSamplePos)
            {
                loopPointSamplePos = pPlayer.loopPointSamplePos;
            }
        }

        float[] mixedData = new float[mixedDataLength];
        for (int dataCount = 0; dataCount < mixedDataLength; dataCount++)
        {
            float data = 0;
            for (int chCount = 0; chCount < channelClipData.Count; chCount++)
            {
                if (dataCount < channelClipData[chCount].Length)
                {
                    data += channelClipData[chCount][dataCount];
                }
            }
            mixedData[dataCount] = data / channelClipData.Count;
        }

        channelClipData.Clear();
        mixedRenderedAudioClip = AudioClip.Create("Mixed Rendered Sound", mixedDataLength, 1, _sampleRate, false);
        mixedRenderedAudioClip.SetData(mixedData, 0);
        return mixedRenderedAudioClip;
    }

    /// <summary>
    /// Start rendering on all channels.
    /// </summary>
    /// <param name="_sampleRate">Samople rate</param>
    public void RenderMultiSeqToClipData(int _sampleRate)
    {
        if (!CheckPlayersReady()) { return; }
        chSyncPositionList.Clear();
        SetAllChannelsSampleRate(_sampleRate);
        foreach (var pPlayer in psgPlayers)
        {
            pPlayer.RenderSequenceTodClipData();
        }
    }

    /// <summary>
    /// Start asynchronous rendering on all channels.
    /// </summary>
    /// <param name="_sampleRate">Sample rate</param>
    /// <param name="interruptSample">Number of samples at which processing is interrupted</param>
    /// <returns>True if rendering has started on any channel</returns>
    public bool RenderMultiSeqToClipDataAsync(int _sampleRate, int interruptSample = ConstValue.DEFAULT_ASYNC_INTERRUPT)
    {
        if (!CheckPlayersReady()) { return false; }
        chSyncPositionList.Clear();
        SetAllChannelsSampleRate(_sampleRate);
        renderStartedList.Clear();
        isAsyncMultiRendering = false;
        foreach (var pPlayer in psgPlayers)
        {
            bool rs = pPlayer.RenderSeqToClipDataAsync(interruptSample);
            renderStartedList.Add(rs);
            isAsyncMultiRendering |= rs;
        }
        return isAsyncMultiRendering;
    }

    /// <summary>
    /// Play the rendered clip on each channels.
    /// </summary>
    /// <param name="isLoop">If true, loop playback</param>
    public void PlayAllChannelsRenderedClipData(bool isLoop = false)
    {
        if (!CheckPlayersReady()) { return; }
        foreach (var pPlayer in psgPlayers)
        {
            pPlayer.PlayRenderedClipData(isLoop);
        }
    }

    /// <summary>
    /// Play the mixed rendered clip.
    /// </summary>
    /// <param name="isLoop">If true, loop playback</param>
    public void PlayMixedRenderedAudioClip(bool isLoop = false)
    {
        if (!CheckPlayersReady()) { return; }
        isRenderedLoopPlaying = isLoop;
        audioSourceForMixedAudioClip.clip = mixedRenderedAudioClip;
#if UNITY_WEBGL
        StartCoroutine("WaitForClipLoadedThenPlay");
#else
        audioSourceForMixedAudioClip.Play();
#endif
    }

#if UNITY_WEBGL
    /// <summary>
    /// The sample data of audio clips is loaded asynchronously on the WebGL platform.
    /// This means it is necessary to check the loadState of an AudioClip before reading the sample data.
    /// </summary>
    private IEnumerator WaitForClipLoadedThenPlay()
    {
        int timeOutCount = 0;
        while ((audioSourceForMixedAudioClip.clip.loadState != AudioDataLoadState.Loaded) && (timeOutCount < 120))
        {
            timeOutCount++;
            yield return null;
        }
        if (timeOutCount < 120)
        {
            audioSourceForMixedAudioClip.Play();
        }
        else
        {
            Debug.LogWarning("WaitClipLoadedThenPlay() : Time out.");
        }
    }
#endif

    /// <summary>
    /// A manager that corrects timing between channels.
    /// Called by each PSGPlayer and returns a correction value.
    /// </summary>
    /// <param name="channelId">Channel ID of the called PSG Player</param>
    /// <param name="syncIndex">Order of the Channel Sync Markers</param>
    /// <param name="eventPosition">Event position of the Channel Sync Marker</param>
    /// <returns>New event position to correct</returns>
    public double ChannelSyncManager(int channelId, int syncIndex, double eventPosition)
    {
        string logText;
        double result = eventPosition;
        if (chSyncPositionList.Count < syncIndex + 1)
        {
            // Store event position.
            chSyncPositionList.Add(eventPosition);
            logText = "store:" + eventPosition.ToString();
        }
        else
        {
            if (Mathf.Abs((float)(eventPosition - chSyncPositionList[syncIndex])) <= allChSampleRate * chSyncToleranceTime)
            {
                // Return stored position.
                result = chSyncPositionList[syncIndex];
                logText = "correction:" + (result - eventPosition).ToString();
            }
            else
            {
                // Update stored position.
                chSyncPositionList[syncIndex] = eventPosition;
                result = eventPosition;
                logText = "update:" + eventPosition.ToString();
            }
        }
        Debug.Log("[Ch Sync] channelId:" + channelId.ToString() + " / index:" + syncIndex.ToString() + " / " + logText);
        return result;
    }

    private string RemoveComments(string sourceString)
    {
        string resultString = "";
        int strCount = 0;
        bool isCommentLine = false;
        bool isCommentBlock = false;
        while (strCount < sourceString.Length)
        {
            char chr = sourceString[strCount];

            if (!isCommentBlock || !isCommentLine)
            {
                if (chr == MMLCommand.MML_COMMENT_LINE)
                {
                    isCommentLine = true;
                    strCount++;
                    continue;
                }
                if (chr == MMLCommand.MML_COMMENT_BLOCK_1)
                {
                    if (strCount + 1 < sourceString.Length)
                    {
                        char subChr = sourceString[strCount + 1];
                        if (subChr == MMLCommand.MML_COMMENT_BLOCK_1)
                        {
                            isCommentLine = true;
                            strCount++;
                        }
                        if (subChr == MMLCommand.MML_COMMENT_BLOCK_2)
                        {
                            isCommentBlock = true;
                            strCount++;
                        }
                    }
                    strCount++;
                    continue;
                }
            }
            if (isCommentLine)
            {
                if (chr == '\n')
                {
                    isCommentLine = false;
                }
                strCount++;
                continue;
            }
            if (isCommentBlock)
            {
                if (chr == MMLCommand.MML_COMMENT_BLOCK_2)
                {
                    if (strCount + 1 < sourceString.Length)
                    {
                        if (sourceString[strCount + 1] == MMLCommand.MML_COMMENT_BLOCK_1)
                        {
                            isCommentBlock = false;
                            strCount++;
                        }
                    }
                }
                strCount++;
                continue;
            }
            resultString += chr.ToString();
            strCount++;
        }
        return resultString;
    }
}
