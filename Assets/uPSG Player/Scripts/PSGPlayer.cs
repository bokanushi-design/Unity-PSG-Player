using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using uPSG;

public class PSGPlayer : MonoBehaviour
{
    /**** v0.9.12beta ****/

    /// <summary>
    /// Specify the MML Decoder component
    /// </summary>
    [Tooltip("Specify the MML Decoder component")]
    [SerializeField] private MMLDecoder mmlDecoder;
    /// <summary>
    /// Specifies the destination AudioSource
    /// </summary>
    [Tooltip("Specifies the destination AudioSource")]
    [SerializeField] private AudioSource audioSource;
    /// <summary>
    /// Sample rate
    /// </summary>
    [Tooltip("Sample rate")]
    public int sampleRate = ConstValue.DEFAULT_SAMPLE_RATE;
    /// <summary>
    /// AudioClip duration (milliseconds)
    /// </summary>
    [Tooltip("AudioClip duration (milliseconds)")]
    public int audioClipSizeMilliSec = ConstValue.DEFAULT_AUDIO_CLIP_SIZE;
    /// <summary>
    /// Frequency of the A note at the 4th octave
    /// </summary>
    [Tooltip("Frequency of the A note at the 4th octave")]
    public float a4Freq = ConstValue.DEFAULT_A4_FREQ;
    /// <summary>
    /// 1 beat (quarter note) resolution
    /// </summary>
    [Tooltip("1 beat (quarter note) resolution")]
    public int tickPerNote = ConstValue.DEFAULT_TICK_PER_NOTE;
    /// <summary>
    /// Tone number
    /// </summary>
    [Tooltip("Tone number")]
    public VOICE_NUM programChange = (VOICE_NUM)ConstValue.DEFAULT_PROGRAM_CHANGE;

    private int audioPosition = 0;
    private int audioPositionSetCount = 0;
    private int audioClipSamplesInAudioSource = 0;
    private bool stopAudio = false;
    private int noteNumber;
    private float directFreq = 0;
    private Queue<float> waveQueue = new();
    private float waveFreq;
    private double waveLength;
    private uint wavePositon;
    private float waveVolume = 1f;
    private double waveNextEventPosition;
    private double waveDevide;
    private bool waveHigh = true;
    private float waveSample;
    private bool waveTie = false;
    private readonly float[] pulseWidth = { 12.5f, 25f, 50f, 75f };
    private float[] triangleTable = new float[ConstValue.TRIANGLE_TABLE_LENGTH];
    private int ttIndex;
    private int noiseReg;
    private bool noiseShortFreq;
    private readonly int[] noiseTable = { 
        0x002, 0x004, 0x008, 0x010, 0x020, 0x030, 0x040, 0x050, 
        0x065, 0x07f, 0x0be, 0x0fe, 0x17d, 0x1fc, 0x39f, 0x7f2 
    };
    private int hexKey = 0;
    private bool noiseShort = false;

    private uint seqPosition = 0;
    private float seqVolume = 1f;
    private double seqNextEventPosition = 0d;
    private double seqNextGatePosition = 0d;
    private double seqEndPosition = 0d;
    private List<int> seqRepeatIndexList = new();
    private List<int> seqRepeatCountList = new();
    private bool seqLoop = false;
    private int seqLoopIndex = 0;
    /// <summary>
    /// Sequence data playback position
    /// </summary>
    [Tooltip("Sequence data playback position")]
    [SerializeField] private int seqListIndex = 0;
    /// <summary>
    /// Sequence data
    /// </summary>
    [Tooltip("Sequence data")]
    [SerializeField] private List<SeqEvent> seqList = new();
    private int seqTempo = ConstValue.DEFAULT_TEMPO;
    private float gateStepRate = ConstValue.DEFAULT_GATE_STEP_RATE;
    private int sweepPitch = 0;
    private int sweepPitchRate = 0;
    private int sweepDulation;
    private uint sweepNextEventPosition;
    private readonly int PITCH_MAX = (ConstValue.NOTE_NUM_MAX - ConstValue.A4_NOTE_NUM) * 100;
    private readonly int PITCH_MIN = (ConstValue.NOTE_NUM_MIN - ConstValue.A4_NOTE_NUM) * 100;
    private List<EnvPat> envPatList = new();
    private int envPatIndex = 0;
    private int envPatId = 0;
    private int envLoopIndex;
    private int envVolIndex = 0;
    private List<int> envParamList = new();
    private int envDulation;
    private uint envNextEventPosition;
    private bool isEnvOn = false;
    private List<LfoPat> lfoPatList = new();
    private int lfoPatIndex = 0;
    private int lfoPatId = 0;
    private int lfoDelay = 0;
    private int lfoSpeed = 0;
    private int lfoDepth = 0;
    private int lfoCount = 0;
    private float lfoPitch = 0;
    private int lfoDulation;
    private uint lfoNextEventPosition;
    private bool isLfoOn = false;

    private bool seqMute = false;

    private Queue<uint> noteOnEventPositionQueue = new();
    private uint nextNoteOnEventPosition = 0;
    private bool isSyncMuteOffReady = false;
    private bool isNextNoteOnEventPositionUpdated = true;
    private int audioSourcePosition = 0;
    private int audioSourceLoopCount = 0;
    private int seqLoopCount = 0;

    /// <summary>
    /// List of DPCM datas
    /// </summary>
    [Tooltip("List of DPCM datas")]
    public List<byte[]> dpcmDataList = new();
    private int dpcmProgram = 0;
    private float dpcmRate = DpcmValue.DPCM_FREQ_TABLE[(int)DPCM_RATE_INDEX.Rate_33_14kHz];
    private int dpcmDataIndex = 0;
    private int currentBitIndex = 0;
    private int currentDpcmLevel = 64;

    private List<WavetablePat> wavetablePatList = new();
    private int wavetablePatIndex = 0;
    private int wavetablePatId = 0;
    private List<int> wavetableParamList = new();
    private float[] wavetableDatas;
    private int wavetableLength;
    private int wavetableResolution;

    public MultiChannelController multiChannelController;
    public int channelId = 0;
    private List<int> chSyncIndexList = new();

    /// <summary>
    /// True when asynchronous rendering completes
    /// </summary>
    public bool asyncRenderIsDone { get; private set; } = false;
    /// <summary>
    /// Progress during asynchronous rendering
    /// </summary>
    public float asyncRenderProgress { get; private set; } = 0f;
    /// <summary>
    /// Rendered clip data
    /// </summary>
    public float[] renderedDatas { get; private set; }

    /// <summary>
    /// Sample position of loop point in rendered data (-1 if no loop position)
    /// </summary>
    public int loopPointSamplePos = -1;
    private bool isRenderedLoopPlaying = false;

    /// <summary>
    /// MML data for playback
    /// </summary>
    [Tooltip("MML data for playback")]
    [Multiline] public string mmlString = "";

    private void Awake()
    {
        if (mmlDecoder == null)
        {
            mmlDecoder = gameObject.AddComponent<MMLDecoder>();
        }
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;

        GenerateTriangleTable();
    }

    void Update()
    {
        if (stopAudio)
        {
            // Since you cannot directly manipulate the AudioSource from the callback, stop it from the main thread.
            audioSource.loop = false;
            if (audioSource.timeSamples > seqEndPosition % sampleRate)
            {
                if (isSyncMuteOffReady)
                {
                    audioSource.mute = false;
                    isSyncMuteOffReady = false;
                }
                Stop();
                stopAudio = false;
            }
        }
        if (audioSource.loop == false && !audioSource.isPlaying && audioSource.clip != null && !isRenderedLoopPlaying)
        {
            audioSource.clip = null;
        }

        if (audioSource.isPlaying)
        {
            // Synchronize the NoteSyncMute release timing with the note-on event.
            if (audioSource.timeSamples < audioSourcePosition)
            {
                audioSourceLoopCount++;
            }
            audioSourcePosition = audioSource.timeSamples;
            int aPos = audioSourcePosition + (audioClipSamplesInAudioSource * audioSourceLoopCount - (int)seqEndPosition * seqLoopCount);
            if (aPos >= nextNoteOnEventPosition)
            {
                if (isNextNoteOnEventPositionUpdated)
                {
                    if (isSyncMuteOffReady)
                    {
                        audioSource.mute = false;
                        isSyncMuteOffReady = false;
                    }
                }
                isNextNoteOnEventPositionUpdated = false;
                while (true)
                {
                    if (noteOnEventPositionQueue.Count == 0) { break; }
                    nextNoteOnEventPosition = noteOnEventPositionQueue.Dequeue();
                    if (nextNoteOnEventPosition > aPos)
                    {
                        isNextNoteOnEventPositionUpdated = true;
                        break;
                    }
                }
            }
        }

        if (isRenderedLoopPlaying && (loopPointSamplePos > -1))
        {
            if (audioSource.isPlaying)
            {
                if (audioSource.timeSamples >= (renderedDatas.Length - 2))
                {
                    audioSource.timeSamples = loopPointSamplePos;
                }
            }
            else
            {
                audioSource.Play();
                audioSource.timeSamples = loopPointSamplePos;
            }
        }
    }

    /// <summary>
    /// Decode and play MML
    /// </summary>
    public void Play()
    {
        if (DecodeMML()) {
            PlayDecoded();
        }
    }

    /// <summary>
    /// Decode and play the MML specified in _mmlString
    /// </summary>
    /// <param name="_mmlString">MML string</param>
    public void Play(string _mmlString)
    {
        mmlString = _mmlString;
        Play();
    }

    /// <summary>
    /// Decode MML into sequence data
    /// </summary>
    /// <returns>True if decoding succeeded</returns>
    public bool DecodeMML()
    {
        if (mmlString == "") {
            Debug.Log("No MML string : " + gameObject.name);
            return false;
        }
        seqList.Clear();
        seqList.AddRange(mmlDecoder.Decode(mmlString, tickPerNote)); // Convert to sequence data (List) using MML Decoder
        if (seqList.Count == 0) {
            Debug.Log("No sequence data : " + gameObject.name);
            return false;
        }
        return true;
    }

    /// <summary>
    /// Playback of decoded sequence data
    /// </summary>
    public void PlayDecoded()
    {
        if (audioSource == null)
        {
            Debug.LogError("AudioSource not attached : " + gameObject.name);
            return;
        }
        if (audioSource.isPlaying)
        {
            audioSource.Stop();
            isRenderedLoopPlaying = false;
        }

        InitSequence();

        audioClipSizeMilliSec = Mathf.Clamp(audioClipSizeMilliSec, ConstValue.AUDIO_CLIP_SIZE_MIN, ConstValue.AUDIO_CLIP_SIZE_MAX);
        audioClipSamplesInAudioSource = (int)(sampleRate * ((float)audioClipSizeMilliSec / 1000f));
        // Generate an AudioClip for stream playback (requests samples for the buffer via OnAudioRead during generation)
        AudioClip channelClip = AudioClip.Create("PSG Sound", audioClipSamplesInAudioSource, 1, sampleRate, true, OnAudioRead, OnAudioSetPosition);
        audioSource.clip = channelClip;
        audioSource.loop = true;
        audioSource.Play();
    }

    public void Loop(bool val)
    {
        audioSource.loop = val;
    }

    /// <summary>
    /// Stop playback
    /// </summary>
    public void Stop()
    {
        if (audioSource.isPlaying)
        {
            audioSource.Stop();
            audioSource.clip = null;
            audioSource.loop = false;
            isRenderedLoopPlaying = false;
            audioSource.mute = false;
            isSyncMuteOffReady = false;
        }
    }

    /// <summary>
    /// Is the AudioSource clip playing?
    /// </summary>
    /// <returns>True while playing</returns>
    public bool IsPlaying()
    {
        return audioSource.isPlaying;
    }

    /// <summary>
    /// Mute the volume of the currently playing audio to silence it
    /// </summary>
    /// <param name="isOn">True enables mute</param>
    public void Mute(bool isOn)
    {
        audioSource.mute = isOn;
    }

    /// <summary>
    /// Playback of sequence data (same as PlayDecoded())
    /// </summary>
    public void PlaySequence()
    {
        PlayDecoded();
    }

    /// <summary>
    /// Mutes the volume of the currently playing audio, and the unmute timing aligns with the start of the next note.
    /// </summary>
    /// <param name="isOn">True enables mute, and False to unmute on the next note-on event.</param>
    public void NoteSyncMute(bool isOn)
    {
        if (isOn)
        {
            audioSource.mute = true;
        }
        else
        {
            isSyncMuteOffReady = true;
        }
    }

    /// <summary>
    /// Set the generated sound data to silent.
    /// Primarily used for rendering.
    /// </summary>
    /// <param name="isOn">Set to True for silent data.</param>
    public void SeqMute(bool isOn)
    {
        seqMute = isOn;
    }

    /// <summary>
    /// Convert sequence data to JSON and return a string
    /// </summary>
    /// <param name="_prettyPrint">If True, format the output for readability</param>
    /// <returns>JSON formatted string</returns>
    public string ExportSeqJson(bool _prettyPrint = false)
    {
        if (seqList.Count < 1) { return null; }
        string jsonString = JsonUtility.ToJson(GetSeqJson(), _prettyPrint);
        return jsonString;
    }

    /// <summary>
    /// Return sequence data in SeqJson class object
    /// </summary>
    /// <returns>SeqJson Class Object</returns>
    public SeqJson GetSeqJson()
    {
        SeqJson seqJson = new();
        seqJson.jsonTickPerNote = tickPerNote;
        seqJson.jsonSeqList.Clear();
        seqJson.jsonSeqList.AddRange(seqList);
        return seqJson;
    }

    /// <summary>
    /// Decode MML and convert sequence data to JSON
    /// </summary>
    /// <param name="_prettyPrint">If True, format the output for readability</param>
    /// <returns>JSON formatted string</returns>
    public string DecodeAndExportSeqJson(bool _prettyPrint = false)
    {
        if (!DecodeMML()) { return null; }
        return ExportSeqJson(_prettyPrint);
    }

    /// <summary>
    /// Read JSON as sequence data
    /// </summary>
    /// <param name="_jsonString">JSON formatted string</param>
    /// <returns>True if import succeeded</returns>
    public bool ImportSeqJson(string _jsonString)
    {
        SeqJson seqJson = JsonUtility.FromJson<SeqJson>(_jsonString);
        return SetSeqJson(seqJson);
    }

    /// <summary>
    /// Import the SeqJson class object directly into sequence data
    /// </summary>
    /// <param name="_seqJson">SeqJson Class Object</param>
    /// <returns>True if import succeeded</returns>
    public bool SetSeqJson(SeqJson _seqJson)
    {
        if (_seqJson.jsonTickPerNote > 0 && _seqJson.jsonSeqList.Count > 0)
        {
            tickPerNote = _seqJson.jsonTickPerNote;
            seqList.Clear();
            seqList.AddRange(_seqJson.jsonSeqList);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Renders the sequence and returns the sample data for AudioClip.
    /// </summary>
    /// <returns>Sample data consisting of a float array</returns>
    public float[] RenderSequenceTodClipData()
    {
        if (seqList.Count == 0) { return null; }
        List<float> dataList = new();
        dataList.Clear();
        float[] data = { 0 };
        int dataPosition = 0;
        seqEndPosition = -1;
        InitSequence();
        while (true)
        {
            OnAudioRead(data);
            dataList.Add(data[0]);
            dataPosition++;
            if (seqEndPosition > 0 && dataPosition > seqEndPosition) { break; }
        }
        renderedDatas = new float[dataList.Count];
        renderedDatas = dataList.ToArray();
        dataList.Clear();
        return renderedDatas;
    }

    /// <summary>
    /// Render the sequence and export an AudioClip.
    /// </summary>
    /// <param name="isAsyncRendered">If true, export audiio clip after asynchronous processing</param>
    /// <returns>Rendered AudioClip</returns>
    public AudioClip ExportRenderedAudioClip(bool isAsyncRendered = false)
    {
        float[] clipData;
        if (isAsyncRendered)
        {
            clipData = renderedDatas;
        }
        else
        {
            clipData = RenderSequenceTodClipData();
        }
        if (clipData == null) { return null; }
        AudioClip audioClip = AudioClip.Create("Rendered Sound", clipData.Length, 1, sampleRate, false);
        audioClip.SetData(clipData, 0);
        return audioClip;
    }

    /// <summary>
    /// Renders the sequence for AudioClip data asynchronic.
    /// </summary>
    /// <param name="interruptSample">Number of samples at which processing is interrupted</param>
    /// <returns>True if succeess to start rendering</returns>
    public bool RenderSeqToClipDataAsync(int interruptSample = ConstValue.DEFAULT_ASYNC_INTERRUPT)
    {
        if (seqList.Count == 0) { return false; }
        renderedDatas = null;
        asyncRenderIsDone = false;
        asyncRenderProgress = 0f;
        StartCoroutine(RenderSeqCoroutine(interruptSample, CalcSeqSample(), (dataList) =>
        {
            renderedDatas = new float[dataList.Count];
            renderedDatas = dataList.ToArray();
            dataList.Clear();
            asyncRenderIsDone = true;
            asyncRenderProgress = 1f;
        }));
        return true;
    }

    IEnumerator RenderSeqCoroutine(int _interruptSample, int _seqSampleLength, UnityAction<List<float>> callback)
    {
        InitSequence();
        List<float> _dataList = new();
        _dataList.Clear();
        float[] data = { 0 };
        int dataPosition = 0;
        seqEndPosition = -1;
        while (true)
        {
            OnAudioRead(data);
            _dataList.Add(data[0]);
            dataPosition++;
            if (seqEndPosition > 0 && dataPosition > seqEndPosition) { break; }
            if (dataPosition % _interruptSample == 0)
            {
                asyncRenderProgress = dataPosition / (float)_seqSampleLength;
                yield return null;
            }
        }
        callback(_dataList);
    }

    /// <summary>
    /// Calculate the size of the clip data to be rendered.
    /// </summary>
    /// <returns>Number of samples at clip length</returns>
    public int CalcSeqSample()
    {
        if (seqList.Count == 0) { return 0; }
        InitSequence();
        seqEndPosition = -1;
        while(seqEndPosition < 0)
        {
            GetSeqEvent();
            seqPosition = (uint)System.Math.Round(seqNextEventPosition, 0, System.MidpointRounding.AwayFromZero);
        }
        return (int)seqEndPosition;
    }

    /// <summary>
    /// Play the rendered clip.
    /// </summary>
    /// <param name="isLoop">If true, loop playback</param>
    /// <returns>True if succeed</returns>
    public bool PlayRenderedClipData(bool isLoop = false)
    {
        if (renderedDatas == null) { return false; }
        AudioClip audioClip = AudioClip.Create("Rendered Sound", renderedDatas.Length, 1, sampleRate, false);
        audioClip.SetData(renderedDatas, 0);
        audioSource.clip = audioClip;
        isRenderedLoopPlaying = isLoop;
#if UNITY_WEBGL
        StartCoroutine("WaitForClipLoadedThenPlay");
#else
        audioSource.Play();
#endif
        return true;
    }

#if UNITY_WEBGL
    /// <summary>
    /// The sample data of audio clips is loaded asynchronously on the WebGL platform.
    /// This means it is necessary to check the loadState of an AudioClip before reading the sample data.
    /// </summary>
    private IEnumerator WaitForClipLoadedThenPlay()
    {
        int timeOutCount = 0;
        while ((audioSource.clip.loadState != AudioDataLoadState.Loaded) && (timeOutCount < 120))
        {
            timeOutCount++;
            yield return null;
        }
        if (timeOutCount < 120)
        {
            audioSource.Play();
        }
        else
        {
            Debug.LogWarning("WaitClipLoadedThenPlay() : Time out.");
        }
    }
#endif

    /*********************************/

    private void InitSequence()
    {
        audioPosition = 0;
        audioPositionSetCount = 0;
        stopAudio = false;
        waveVolume = 1f;
        seqListIndex = 0;
        seqPosition = 0;
        seqNextEventPosition = 0d;
        seqNextGatePosition = 0d;
        seqRepeatIndexList.Clear();
        seqRepeatCountList.Clear();
        seqLoop = false;
        seqTempo = ConstValue.DEFAULT_TEMPO;
        gateStepRate = ConstValue.DEFAULT_GATE_STEP_RATE;
        directFreq = 0;
        waveTie = false;
        noiseShort = false;
        programChange = (VOICE_NUM)ConstValue.DEFAULT_PROGRAM_CHANGE;
        envPatIndex = 0;
        envDulation = sampleRate / ConstValue.PERFORM_DIVISOR;
        envPatList.Clear();
        envVolIndex = 0;
        sweepPitch = 0;
        sweepPitchRate = 0;
        sweepDulation = sampleRate / ConstValue.PERFORM_DIVISOR;
        isLfoOn = false;
        lfoPatList.Clear();
        lfoDelay = 0;
        lfoDepth = 0;
        lfoSpeed = 1;
        lfoCount = 0;
        lfoDulation = sampleRate / ConstValue.PERFORM_DIVISOR;
        dpcmProgram = 0;
        noteOnEventPositionQueue.Clear();
        nextNoteOnEventPosition = 0;
        isNextNoteOnEventPositionUpdated = true;
        seqLoopCount = 0;
        audioSourcePosition = 0;
        audioSourceLoopCount = 0;
        loopPointSamplePos = -1;
        isRenderedLoopPlaying = false;
        ScanChannelSyncIndex();
    }

    private void ScanChannelSyncIndex()
    {
        chSyncIndexList.Clear();
        for (int i=0; i<seqList.Count; i++)
        {
            SeqEvent seqEvent = seqList[i];
            if (seqEvent.seqCmd == SEQ_CMD.CH_SYNC)
            {
                chSyncIndexList.Add(i);
            }
        }
    }

    private void OnAudioRead(float[] data)
    {
        // During playback, it is intermittently called to generate blocks of sample data from the AudioClip.
        GenerateSound(data.Length); // Generating sample data
        for (int i=0; i<data.Length; i++)
        {
            // Read from queue to buffer
            data[i] = (waveQueue.Count > 0) ? waveQueue.Dequeue() : 0;
        }
    }

    private void OnAudioSetPosition(int newPosition)
    {
        // Called when the clip loops or changes the playback position.
        audioPosition = newPosition;
        if (seqListIndex < 0)
        {
            // Since AudioSource can only be manipulated on the main thread, set the stopAudio true.
            stopAudio = seqEndPosition < (audioPositionSetCount * audioClipSamplesInAudioSource);
        }
        if (audioPosition == 0)
        {
            // The moment the clip looped
            audioPositionSetCount++;
        }
    }

    private void GenerateSound(int bufferSize)
    {
        // Generate sound sample data sequentially
        float _sample;
        for (int i = 0; i < bufferSize; i++)
        {
            if (seqPosition >= System.Math.Round(seqNextGatePosition, 0, System.MidpointRounding.AwayFromZero))
            {
                /*** GATE ***/
                waveFreq = 0;
            }

            if (seqPosition >= System.Math.Round(seqNextEventPosition, 0, System.MidpointRounding.AwayFromZero))
            {
                // Sequence processing
                GetSeqEvent();
            }

            if (waveFreq != 0 && !seqMute)
            {
                /****** WAVE VOLUME ******/

                if (isEnvOn)
                {
                    /*** ENVELOPE ***/
                    if (wavePositon >= envNextEventPosition && envPatIndex < envPatList.Count)
                    {
                        waveVolume = envPatList[envPatIndex].envVolList[envVolIndex] / (float)ConstValue.SEQ_VOL_MAX;
                        envVolIndex++;
                        if (envVolIndex >= envPatList[envPatIndex].envVolList.Count)
                        {
                            envVolIndex = envLoopIndex;
                        }
                        envNextEventPosition += (uint)envDulation;
                    }
                }
                else
                {
                    /*** VOLUME ***/
                    waveVolume = seqVolume;
                }

                /****** WAVE FREQUENCY ******/

                if (sweepPitchRate != 0)
                {
                    /*** SWEEP ***/
                    if (wavePositon >= sweepNextEventPosition)
                    {
                        int x = (Mathf.Clamp(noteNumber, ConstValue.NOTE_NUM_MIN, ConstValue.NOTE_NUM_MAX) - ConstValue.A4_NOTE_NUM) * 100 + sweepPitch;
                        if (x >= PITCH_MAX || x <= PITCH_MIN)
                        {
                            // When the swept frequency reaches the lower or upper limit, stop the sound.
                            waveFreq = 0;
                            waveLength = sampleRate / a4Freq;
                        }
                        else
                        {
                            // Calculate the frequency
                            waveFreq = (float)(a4Freq * System.Math.Pow(2d, x / (double)ConstValue.CENT_IN_OCTAVE));
                            waveLength = sampleRate / waveFreq;
                            sweepPitch += sweepPitchRate;
                        }
                        sweepNextEventPosition += (uint)sweepDulation;
                    }
                }
                else
                {
                    //sweepPitch = 0;
                    if (!isLfoOn)
                    {
                        int x = (Mathf.Clamp(noteNumber, ConstValue.NOTE_NUM_MIN, ConstValue.NOTE_NUM_MAX) - ConstValue.A4_NOTE_NUM) * 100 + sweepPitch;
                        waveFreq = (float)(a4Freq * System.Math.Pow(2d, x / (double)ConstValue.CENT_IN_OCTAVE));
                        waveLength = sampleRate / waveFreq;
                    }
                    sweepNextEventPosition = wavePositon;
                }

                if (isLfoOn)
                {
                    /*** LFO ***/
                    if (wavePositon >= lfoNextEventPosition)
                    {
                        if (wavePositon < lfoDulation * lfoDelay / 2)
                        {
                            // Do not apply the LFO for the duration set in lfoDelay.
                            lfoNextEventPosition = (uint)(lfoDulation * lfoDelay / 2);
                        }
                        else
                        {
                            // The pitch is calculated by multiplying the triangle wave table value by lfoDepth.
                            lfoPitch = (triangleTable[lfoCount] * lfoDepth * 100f / 255f);
                            int x = (Mathf.Clamp(noteNumber, ConstValue.NOTE_NUM_MIN, ConstValue.NOTE_NUM_MAX) - ConstValue.A4_NOTE_NUM) * 100 + (int)lfoPitch;
                            waveFreq = (float)(a4Freq * System.Math.Pow(2d, x / (double)ConstValue.CENT_IN_OCTAVE));
                            waveLength = sampleRate / waveFreq;
                            lfoCount++;
                            if (lfoCount >= triangleTable.Length) { lfoCount -= triangleTable.Length; }
                            // Process at the interval set by lfoSpeed
                            lfoNextEventPosition += (uint)(sampleRate / (lfoSpeed * 2));
                        }
                    }
                }

                if (directFreq > 0)
                {
                    /*** Direct Frequency ***/
                    // If directFreq is not zero, the frequency is forcibly fixed.
                    waveFreq = directFreq;
                    waveLength = sampleRate / waveFreq;
                }
            }

            if (waveFreq == 0 || seqMute)
            {
                /*** REST ***/
                // Treat frequency 0 as silent
                _sample = 0;
            }
            else
            {
                // Generate samples from frequency and volume
                if (programChange <= VOICE_NUM.PULSE_075)
                {
                    GenerateSquareSound();
                }
                if (programChange == VOICE_NUM.TRIANGLE)
                {
                    GenerateTriangleSound();
                }
                if (programChange == VOICE_NUM.NOISE || programChange == VOICE_NUM.HI_NOISE)
                {
                    GenerateNoiseSound();
                }
                if (programChange == VOICE_NUM.GBNOISE || programChange == VOICE_NUM.HI_GBNOISE)
                {
                    GenerateGBNoiseSound();
                }
                if (programChange == VOICE_NUM.DPCM)
                {
                    GenerateDPCM();
                }
                if (programChange == VOICE_NUM.WAVE_TABLE)
                {
                    GenerateWavetable();
                }
                _sample = waveSample * waveVolume;
            }
            waveQueue.Enqueue(_sample);
            wavePositon++;
            seqPosition++;
        }
    }

    private void GetSeqEvent()
    {
        // Sequence data processing
        if (seqListIndex < 0) { return; }
        if ((seqListIndex == seqLoopIndex) && seqLoop)
        {
            seqNextEventPosition = 0d;
            seqPosition = 0;
        }
        directFreq = 0;
        bool tieGate = false;
        bool eos = false;
        int _duration = 0;
        while(_duration == 0)
        {
            // Process all commands with Dulation 0
            switch (seqList[seqListIndex].seqCmd)
            {
                case SEQ_CMD.SET_TEMPO:
                    seqTempo = seqList[seqListIndex].seqParam;
                    break;
                case SEQ_CMD.NOTE_ON:
                    noteNumber = seqList[seqListIndex].seqParam;
                    if (noteNumber < 0)
                    {
                        // For negative note numbers, since they are tied notes, set the gate to 100%.
                        tieGate = true;
                        noteNumber = -noteNumber;
                    }
                    if (programChange <= VOICE_NUM.TRIANGLE || programChange == VOICE_NUM.WAVE_TABLE)
                    {
                        // When the swept frequency reaches the lower or upper limit, mute the sound.
                        int x = (Mathf.Clamp(noteNumber, ConstValue.NOTE_NUM_MIN, ConstValue.NOTE_NUM_MAX) - ConstValue.A4_NOTE_NUM) * 100 + sweepPitch;   // Noten umber 69 is A4
                        if (x >=PITCH_MAX || x <= PITCH_MIN)
                        {
                            waveFreq = 0;
                            waveLength = sampleRate / a4Freq;
                        }
                        else
                        {
                            waveFreq = (float)(a4Freq * System.Math.Pow(2d, x / (double)ConstValue.CENT_IN_OCTAVE));
                            waveLength = sampleRate / waveFreq;
                        }
                    }
                    else if (programChange == VOICE_NUM.NOISE || programChange == VOICE_NUM.HI_NOISE || programChange == VOICE_NUM.DPCM)
                    {
                        // The pitch of noise and DPCM ranges from 0 to 15, so set the note number to the remainder when divided by 16.
                        waveFreq = a4Freq;
                        hexKey = noteNumber % noiseTable.Length;
                    }
                    else
                    {
                        // programChange == VOICE_NUM.GBNOISE || VOICE_NUM.HI_GBNOISE
                        waveFreq = a4Freq;
                    }
                    PrepareSound();
                    break;
                case SEQ_CMD.DIRECT_FREQ:
                    directFreq = seqList[seqListIndex].seqParam;
                    if (directFreq < 0)
                    {
                        // For negative note numbers, since they are tied notes, set the gate to 100%.
                        tieGate = true;
                        directFreq = -directFreq;
                    }
                    if (programChange <= VOICE_NUM.TRIANGLE || programChange == VOICE_NUM.WAVE_TABLE)
                    {
                        waveFreq = directFreq;
                        waveLength = sampleRate / waveFreq;
                    }
                    else
                    {
                        waveFreq = 0;
                    }
                    PrepareSound();
                    break;
                case SEQ_CMD.NOTE_TIE:
                    waveTie = true;
                    break;
                case SEQ_CMD.GATE_STEP_RATE:
                    gateStepRate = seqList[seqListIndex].seqParam / 100f;
                    break;
                case SEQ_CMD.REST:
                    waveFreq = 0;
                    sweepPitch = 0;
                    waveLength = sampleRate / a4Freq;
                    break;
                    /*****************************************************************/
                case SEQ_CMD.PROGRAM_CHANGE:
                    programChange = (VOICE_NUM)seqList[seqListIndex].seqParam;
                    break;
                case SEQ_CMD.DPCM:
                    programChange = VOICE_NUM.DPCM;
                    dpcmProgram = seqList[seqListIndex].seqParam;
                    break;
                    /*****************************************************************/
                case SEQ_CMD.WAVE_TABLE:
                    wavetablePatId = seqList[seqListIndex].seqParam;
                    wavetablePatIndex = -1;
                    for (int i = 0; i < wavetablePatList.Count; i++)
                    {
                        // Is the wavetable number registered?
                        if (wavetablePatList[i].wtId == wavetablePatId)
                        {
                            wavetablePatIndex = i;
                            break;
                        }
                    }
                    if (wavetablePatIndex < 0)
                    {
                        // OFF if not registered.
                        programChange = VOICE_NUM.SQUARE;
                    }
                    else
                    {
                        programChange = VOICE_NUM.WAVE_TABLE;
                        wavetableLength = wavetablePatList[wavetablePatIndex].wtParamList[0];
                        wavetableResolution = wavetablePatList[wavetablePatIndex].wtParamList[1];
                        List<float> wtParam = new();
                        for (int i=0; i<wavetableLength; i++)
                        {
                            var val = wavetablePatList[wavetablePatIndex].wtParamList[2 + i] * 2f / (wavetableResolution -1) - 1f;
                            wtParam.Add(val);
                        }
                        wavetableDatas = new float[wavetableLength];
                        wavetableDatas = wtParam.ToArray();
                    }

                    break;
                case SEQ_CMD.WAVE_PARAM_START:
                    wavetablePatId = seqList[seqListIndex].seqParam;
                    wavetableParamList.Clear();
                    break;
                case SEQ_CMD.WAVE_PARAM:
                    wavetableParamList.Add(seqList[seqListIndex].seqParam);
                    break;
                case SEQ_CMD.WAVE_PARAM_END:
                    for (int i = 0; i < wavetablePatList.Count; i++)
                    {
                        if (wavetablePatList[i].wtId == wavetablePatId)
                        {
                            // If an wavetable number is registered, delete it.
                            wavetablePatList.RemoveAt(i);
                            break;
                        }
                    }
                    wavetablePatList.Add(new WavetablePat(wavetablePatId, wavetableParamList));
                    wavetablePatId = wavetablePatList.Count;
                    wavetableParamList.Clear();
                    break;
                    /*****************************************************************/
                case SEQ_CMD.VOLUME:
                    seqVolume = Mathf.Clamp01(seqList[seqListIndex].seqParam / (float)ConstValue.SEQ_VOL_MAX);
                    waveVolume = seqVolume;
                    isEnvOn = false;
                    break;
                    /*****************************************************************/
                case SEQ_CMD.REPEAT_START:
                    // Remember the repeat start position.
                    seqRepeatIndexList.Add(seqListIndex);
                    // Set counter to -1.
                    seqRepeatCountList.Add(-1);
                    break;
                case SEQ_CMD.REPEAT_END:
                    if (seqRepeatCountList[seqRepeatCountList.Count - 1] > -1)
                    {
                        // If the counter is 0 or greater, subtract 1.
                        seqRepeatCountList[seqRepeatCountList.Count - 1]--;
                    }
                    else
                    {
                        // If the counter is -1 (before repeating), remember the repeat count.
                        seqRepeatCountList[seqRepeatCountList.Count - 1] = seqList[seqListIndex].seqParam - 1;
                    }

                    if (seqRepeatCountList[seqRepeatCountList.Count - 1] > 0)
                    {
                        // If the counter is 1 or greater, return to the repeat start position.
                        seqListIndex = seqRepeatIndexList[seqRepeatIndexList.Count - 1];
                    }
                    else
                    {
                        // When the counter reaches 0, remove last counter and index (repeat ends).
                        seqRepeatCountList.RemoveAt(seqRepeatCountList.Count - 1);
                        seqRepeatIndexList.RemoveAt(seqRepeatIndexList.Count - 1);
                    }
                    break;
                    /*****************************************************************/
                case SEQ_CMD.SWEEP:
                    sweepPitchRate = seqList[seqListIndex].seqParam;
                    break;
                    /*****************************************************************/
                case SEQ_CMD.ENV_ON:
                    envPatId = seqList[seqListIndex].seqParam;
                    if (envPatId <= 0)
                    {
                        envPatId = 0;
                        isEnvOn = false;
                        break;
                    }
                    envPatIndex = -1;
                    for (int i=0; i<envPatList.Count; i++)
                    {
                        // Is the envelope number registered?
                        if (envPatList[i].envId == envPatId)
                        {
                            envPatIndex = i;
                            break;
                        }
                    }
                    if (envPatIndex < 0)
                    {
                        // OFF if not registered.
                        isEnvOn = false;
                    }
                    else
                    {
                        isEnvOn = true;
                        envVolIndex = 0;
                        envLoopIndex = envPatList[envPatIndex].envLoopIndex;
                        envNextEventPosition = 0;
                    }
                    break;
                case SEQ_CMD.ENV_PARAM_START:
                    // Preparing Envelope Settings
                    envPatId = seqList[seqListIndex].seqParam;
                    envParamList.Clear();
                    envLoopIndex = -1;
                    break;
                case SEQ_CMD.ENV_PARAM:
                    if (seqList[seqListIndex].seqParam < 0)
                    {
                        // The location at -1 is the loop point.
                        envLoopIndex = envParamList.Count;
                    }
                    else
                    {
                        envParamList.Add(seqList[seqListIndex].seqParam);
                    }
                    break;
                case SEQ_CMD.ENV_PARAM_END:
                    if (envPatId <= 0) { break; }
                    if (envParamList.Count < 1) { break; }
                    if (envLoopIndex < 0 || envLoopIndex >= envParamList.Count)
                    {
                        // If no loop point is set, loop the last parameter.
                        envLoopIndex = envParamList.Count - 1;
                    }
                    for (int i = 0; i < envPatList.Count; i++)
                    {
                        if (envPatList[i].envId == envPatId)
                        {
                            // If an envelope number is registered, delete it.
                            envPatList.RemoveAt(i);
                            break;
                        }
                    }
                    envPatList.Add(new EnvPat(envPatId, envParamList, envLoopIndex));
                    envPatIndex = envPatList.Count;
                    envParamList.Clear();
                    break;
                    /*****************************************************************/
                case SEQ_CMD.LFO_SET:
                    lfoPatId = seqList[seqListIndex].seqParam;
                    if (lfoPatId <= 0)
                    {
                        // If the LFO number is 0 or less, disable the LFO.
                        lfoPatId = 0;
                        isLfoOn = false;
                        break;
                    }
                    lfoPatIndex = -1;
                    for (int i = 0; i < lfoPatList.Count; i++)
                    {
                        // Check if the LFO number is registered in the LFO list
                        if (lfoPatList[i].lfoId == lfoPatId)
                        {
                            lfoPatIndex = i;
                            break;
                        }
                    }
                    if (lfoPatIndex < 0)
                    {
                        // If not registered, disable LFO.
                        isLfoOn = false;
                    }
                    else
                    {
                        isLfoOn = true;
                        lfoCount = 0;
                        lfoDelay = lfoPatList[lfoPatIndex].lfoDelay;
                        lfoDepth = lfoPatList[lfoPatIndex].lfoDeapth;
                        lfoSpeed = lfoPatList[lfoPatIndex].lfoSpeed;
                        lfoNextEventPosition = 0;
                    }
                    break;
                case SEQ_CMD.LFO_DELAY:
                    lfoDelay = seqList[seqListIndex].seqParam;
                    break;
                case SEQ_CMD.LFO_DEPTH:
                    lfoDepth = seqList[seqListIndex].seqParam;
                    break;
                case SEQ_CMD.LFO_SPEED:
                    lfoSpeed = seqList[seqListIndex].seqParam;
                    lfoSpeed = Mathf.Clamp(lfoSpeed, 1, 255);
                    break;
                case SEQ_CMD.LFO_PARAM_END:
                    if (lfoPatId <= 0)
                    {
                        break;
                    }
                    lfoPatIndex = -1;
                    for (int i = 0; i < lfoPatList.Count; i++)
                    {
                        // If the LFO number is registered, delete it.
                        if (lfoPatList[i].lfoId == lfoPatId)
                        {
                            lfoPatList.RemoveAt(i);
                            break;
                        }
                    }
                    lfoPatList.Add(new LfoPat(lfoPatId, lfoDelay, lfoDepth, lfoSpeed));
                    isLfoOn = true;
                    break;
                    /*****************************************************************/
                case SEQ_CMD.LOOP_POINT:
                    seqLoopIndex = seqListIndex;
                    seqLoop = true;
                    loopPointSamplePos = (int)seqPosition;
                    break;
                case SEQ_CMD.TUNE:
                    a4Freq = seqList[seqListIndex].seqParam;
                    break;
                case SEQ_CMD.CH_SYNC:
                    if (multiChannelController != null)
                    {
                        int syncIndex = chSyncIndexList.IndexOf(seqListIndex);
                        if (syncIndex >= 0)
                        {
                            seqNextEventPosition = multiChannelController.ChannelSyncManager(channelId, syncIndex, seqPosition);
                        }
                    }
                    break;
                    /*****************************************************************/
                case SEQ_CMD.END_OF_SEQ:
                    eos = true;
                    seqEndPosition = seqNextEventPosition + sampleRate * 60d / seqTempo * seqList[seqListIndex].seqStep / tickPerNote;
                    break;
            }
            _duration = seqList[seqListIndex].seqStep;
            seqNextGatePosition = seqNextEventPosition + sampleRate * 60d / seqTempo * _duration * (tieGate ? 1f : gateStepRate) / tickPerNote;
            seqNextEventPosition += sampleRate * 60d / seqTempo * _duration / tickPerNote;
            seqListIndex++;
            if (eos) { break; }
        }
        if (seqListIndex >= seqList.Count)
        {
            // Processing after sequence completion
            if (seqLoop)
            {
                seqListIndex = seqLoopIndex;
                noteOnEventPositionQueue.Clear();
                nextNoteOnEventPosition = 0;
                seqLoopCount++;
            }
            else
            {
                seqListIndex = -1;
                waveFreq = 0;
            }
        }
    }

    private void PrepareSound()
    {
        // Preprocessing for sound generation
        if (programChange <= VOICE_NUM.PULSE_075)
        {
            PrepareSquareSound();
        }
        if (programChange == VOICE_NUM.TRIANGLE)
        {
            PrepareTriangleSound();
        }
        if (programChange == VOICE_NUM.NOISE || programChange == VOICE_NUM.HI_NOISE)
        {
            noiseShort = (programChange == VOICE_NUM.NOISE) ? false : true;
            PrepareNoiseSound(hexKey, noiseShort);
        }
        if (programChange == VOICE_NUM.GBNOISE || programChange == VOICE_NUM.HI_GBNOISE)
        {
            noiseShort = (programChange == VOICE_NUM.GBNOISE) ? false : true;
            PrepareGBNoiseSound(noiseShort);
        }
        if (programChange == VOICE_NUM.DPCM)
        {
            PrepareDPCM(hexKey);
        }
        if (programChange == VOICE_NUM.WAVE_TABLE)
        {
            PrepareWavetable();
        }
        if (!waveTie) {
            wavePositon = 0;
            envVolIndex = 0;
            envNextEventPosition = 0;
            sweepPitch = 0;
            sweepNextEventPosition = 0;
            lfoCount = 0;
            lfoNextEventPosition = 0;
            // Queue the timing for releasing NoteSyncMute.
            noteOnEventPositionQueue.Enqueue(seqPosition);
        }
        else
        {
            waveTie = false;
        }
    }

    private void PrepareSquareSound()
    {
        if (!waveTie)
        {
            waveNextEventPosition = waveDevide;
            waveHigh = true;
            waveSample = waveHigh ? 1 : -1;
        }
    }

    private void GenerateSquareSound()
    {
        waveDevide = waveLength * pulseWidth[Mathf.Clamp((int)programChange, 0, pulseWidth.Length)] / 100d;
        if (wavePositon >= System.Math.Round(waveNextEventPosition, 0, System.MidpointRounding.AwayFromZero))
        {
            waveHigh = !waveHigh;
            waveSample = waveHigh ? 1 : -1;
            waveNextEventPosition += (waveSample > 0) ? (waveLength - waveDevide) : waveDevide;
        }
    }

    private void PrepareTriangleSound()
    {
        if (!waveTie)
        {
            waveNextEventPosition = waveDevide;
            ttIndex = 0;
            waveSample = triangleTable[ttIndex];
        }
    }

    private void GenerateTriangleSound()
    {
        waveDevide = waveLength / triangleTable.Length;
        if (wavePositon > System.Math.Round(waveNextEventPosition, 0, System.MidpointRounding.AwayFromZero))
        {
            do
            {
                ttIndex++;
                if (ttIndex >= triangleTable.Length)
                {
                    ttIndex = 0;
                }
                waveNextEventPosition += waveDevide;

            } while (wavePositon >= waveNextEventPosition);
        }
        waveSample = triangleTable[ttIndex];
    }

    private void PrepareNoiseSound(int _noiseIndex, bool _noiseShort)
    {
        int noiseFreq = noiseTable[_noiseIndex];
        noiseShortFreq = _noiseShort;
        if (!waveTie)
        {
            noiseReg = ConstValue.NOISE_REG;
            waveNextEventPosition = waveDevide;
        }
        waveDevide = noiseFreq * sampleRate / ConstValue.NES_FREQ;
    }

    private void GenerateNoiseSound()
    {
        if (wavePositon >= System.Math.Round(waveNextEventPosition, 0, System.MidpointRounding.AwayFromZero))
        {
            int output = 0;
            double dummyPos = 0;
            int sSum = 0;
            int sNum = 0;
            do
            {
                noiseReg >>= 1;
                noiseReg |= ((noiseReg ^ (noiseReg >> (noiseShortFreq ? 6 : 1))) & 1) << 15;
                output = noiseReg & 1;
                dummyPos += waveDevide;
                sSum += output;
                sNum++;
            } while (dummyPos < 1);
            waveSample = ((float)sSum / (float)sNum * 2f - 1f);
            waveNextEventPosition += dummyPos;
        }
    }

    private void PrepareGBNoiseSound(bool _noiseShort)
    {
        noiseShortFreq = _noiseShort;
        if (!waveTie)
        {
            noiseReg = 0x7fff;
            waveNextEventPosition = waveDevide;
        }
        int rId = Mathf.Clamp((noteNumber / 14), 0, 7);
        int r = (rId == 0) ? 8 : 16 * rId;
        int s = noteNumber % 14;
        double noiseFreq = ConstValue.GB_FREQ / (r * (1 << s));
        waveDevide = sampleRate / noiseFreq;
    }

    private void GenerateGBNoiseSound()
    {
        if (wavePositon >= System.Math.Round(waveNextEventPosition, 0, System.MidpointRounding.AwayFromZero))
        {
            int output = 0;
            double dummyPos = 0;
            int sSum = 0;
            int sNum = 0;
            do
            {
                int xnorResult = ((noiseReg & 1) ^ ((noiseReg >> 1) & 1));
                noiseReg >>= 1;
                noiseReg |= (ushort)(xnorResult << 14);
                if (noiseShortFreq)
                {
                    noiseReg = (ushort)(noiseReg & ~(1 << 6));
                    noiseReg |= (ushort)(xnorResult << 6);
                }
                output = noiseReg & 1;
                dummyPos += waveDevide;
                sSum += output;
                sNum++;
            } while (dummyPos < 1);
            waveSample = ((float)sSum / (float)sNum * 2f - 1f);
            waveNextEventPosition += dummyPos;
        }
    }

    private void PrepareDPCM(int _hexKey)
    {
        DPCM_RATE_INDEX rateIndex = (DPCM_RATE_INDEX)_hexKey;
        dpcmRate = DpcmValue.DPCM_FREQ_TABLE[(int)rateIndex];
        if (!waveTie)
        {
            waveNextEventPosition = 0;
            dpcmDataIndex = 0;
            currentBitIndex = 0;
            currentDpcmLevel = 64;
        }
    }

    private void GenerateDPCM()
    {
        if (dpcmDataList.Count == 0 || dpcmProgram >= dpcmDataList.Count)
        {
            waveSample = 0;
            return;
        }
        if (wavePositon >= waveNextEventPosition)
        {
            if (dpcmDataIndex >= dpcmDataList[dpcmProgram].Length)
            {
                waveSample = 0;
                return;
            }

            int direction = (dpcmDataList[dpcmProgram][dpcmDataIndex] & (1 << currentBitIndex)) != 0 ? 1 : 0;
            if (direction == 1)
            {
                currentDpcmLevel = Mathf.Min(127, currentDpcmLevel + 2);
            }
            else
            {
                currentDpcmLevel = Mathf.Max(0, currentDpcmLevel - 2);
            }

            // Inverse mapping of a 7-bit counter value (0–127) to the Unity audio range (-1.0–1.0)
            waveSample = (currentDpcmLevel / 63.5f) - 1.0f;

            currentBitIndex++;
            if (currentBitIndex >= 8)
            {
                currentBitIndex = 0;
                dpcmDataIndex++;
            }

            waveNextEventPosition += (double)sampleRate / dpcmRate;
        }
        else
        {
            waveDevide = (currentDpcmLevel / 63.5f) - 1.0f;
        }
    }

    private void PrepareWavetable()
    {
        if (!waveTie)
        {
            waveNextEventPosition = waveDevide;
            ttIndex = 0;
            waveSample = wavetableDatas[ttIndex];
        }
    }

    private void GenerateWavetable()
    {
        waveDevide = waveLength / wavetableLength;
        if (wavePositon > System.Math.Round(waveNextEventPosition, 0, System.MidpointRounding.AwayFromZero))
        {
            do
            {
                ttIndex++;
                if (ttIndex >= wavetableLength)
                {
                    ttIndex = 0;
                }
                waveNextEventPosition += waveDevide;

            } while (wavePositon >= waveNextEventPosition);
        }
        waveSample = wavetableDatas[ttIndex];
    }

    private void GenerateTriangleTable()
    {
        // 4-bit resolution triangle wave table
        float tVal = 0f;
        bool tRise = true;
        for (int i=0; i<triangleTable.Length; i++)
        {
            if (tRise)
            {
                // Ascending
                tVal += 1f / 8f;
                if (tVal >= 1f)
                {
                    tVal = 1f;
                    tRise = false;
                }
            }
            else
            {
                // Descending
                tVal -= 1f / 8f;
                if (tVal <= -1)
                {
                    tVal = -1f;
                    tRise = true;
                }
            }
            triangleTable[i] = tVal;
        }
    }
}
