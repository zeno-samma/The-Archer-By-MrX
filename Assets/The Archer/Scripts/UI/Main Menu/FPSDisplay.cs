using UnityEngine;
using UnityEngine.Rendering;

public class FPSDisplay : MonoBehaviour
{
    [SerializeField] private TMPro.TMP_Text fpsText;

    private const double SampleSeconds = 0.5;
    private double sampleStart;
    private int renderedFrames;
    private int displayedFps;

    // Players never see the counter. The Editor and development builds keep it.
    private void Awake()
    {
        if (!Debug.isDebugBuild) gameObject.SetActive(false);
    }

    private void OnEnable() => ResetSample();

    private void OnApplicationFocus(bool focused)
    {
        if (focused) ResetSample();
    }

    private void ResetSample()
    {
        sampleStart = Time.realtimeSinceStartupAsDouble;
        renderedFrames = 0;
        displayedFps = -1;
        if (fpsText) fpsText.SetText("-- FPS");
    }

    private void Update()
    {
        // Count rendered frames over wall time, independently of simulation speed.
        if (!OnDemandRendering.willCurrentFrameRender) return;
        renderedFrames++;
        double now = Time.realtimeSinceStartupAsDouble;
        double elapsed = now - sampleStart;
        if (elapsed < SampleSeconds) return;

        int fps = Mathf.RoundToInt((float)(renderedFrames / elapsed));
        renderedFrames = 0;
        sampleStart = now;
        if (fps == displayedFps || !fpsText) return;
        displayedFps = fps;
        fpsText.SetText("{0:0} FPS", fps);
    }
}
