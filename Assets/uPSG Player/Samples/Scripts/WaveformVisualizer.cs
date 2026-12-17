using UnityEngine;

public class WaveformVisualizer : MonoBehaviour
{
    /**** v1.0.0 ****/

    public AudioSource audioSource;
    public LineRenderer lineRenderer;

#if UNITY_WEBGL
    private int numSamples = 512;
    private float scale = 0.2f;
    private int samplesOffset = 0;
    private float[] clipData;
    private int clipLength;
    private bool audioClipReady = false;
#else
    private int numSamples = 1024;
    private float scale = 1f;
#endif

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        if (audioSource == null || lineRenderer == null)
        {
            Debug.LogError("AudioSource and LineRenderer must be assigned.");
            enabled = false;
            return;
        }

        lineRenderer.positionCount = numSamples;
        lineRenderer.useWorldSpace = false; // Display in local coordinates
        lineRenderer.startWidth = 0.005f;
        lineRenderer.endWidth = 0.005f;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
#if UNITY_WEBGL
        if (audioSource.clip != null && !audioClipReady)
        {
            clipLength = audioSource.clip.samples;
            clipData = new float[clipLength];
            audioSource.clip.GetData(clipData, 0);
            audioClipReady = true;
        }

        if (audioSource.isPlaying)
        {
            for (int i = 0; i < numSamples; i++)
            {
                float y = clipData[i + samplesOffset] * scale;
                lineRenderer.SetPosition(i, new Vector3(i * (1f / numSamples), y, 0));
            }
            samplesOffset = audioSource.timeSamples;
            if (samplesOffset > clipLength - numSamples)
            {
                samplesOffset = clipLength - numSamples;
            }
        }
        else
        {
            for (int i = 0; i < numSamples; i++)
            {
                float y = 0;
                lineRenderer.SetPosition(i, new Vector3(i * (1f / numSamples), y, 0));
            }
            samplesOffset = 0;
            audioClipReady = false;
        }
#else
        float[] samples = new float[numSamples];
        audioSource.GetOutputData(samples, 0);

        for (int i = 0; i < numSamples; i++)
        {
            float y = samples[i] * scale;
            lineRenderer.SetPosition(i, new Vector3(i * (1f / numSamples), y, 0));
        }
#endif
    }
}
