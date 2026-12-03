using System;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.UI;

public class FmodUiVignetteMeter : MonoBehaviour
{
    [Header("FMOD Bus (Metering Only)")]
    [SerializeField] private string meterBusPath = "bus:/VignetteMeter";
    [SerializeField] private float gain = 8.0f;
    [SerializeField] private float smoothSpeed = 12f;

    [Header("UI Vignette")]
    [SerializeField] private Image vignetteImage;
    [SerializeField] private float maxAlpha = 0.65f;
    [SerializeField] [Range(0.05f, 0.9f)] private float innerRadius = 0.35f;
    [SerializeField] [Range(0.1f, 1.2f)] private float outerRadius = 0.85f;

    [Header("Debug")]
    [SerializeField] private bool logMetering = false;

    private Bus _meterBus;
    private DSP _meteringDsp;
    private bool _meteringReady;
    private float _currentAlpha;
    private Texture2D _generatedTex;
    private Sprite _generatedSprite;

    private void Start()
    {
        if (vignetteImage != null && vignetteImage.sprite == null)
        {
            BuildProceduralVignetteSprite(256);
        }

        if (!string.IsNullOrWhiteSpace(meterBusPath))
        {
            _meterBus = RuntimeManager.GetBus(meterBusPath);
            if (_meterBus.isValid())
            {
                _meterBus.lockChannelGroup();
            }
        }
    }

    private void BuildProceduralVignetteSprite(int size)
    {
        _generatedTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        _generatedTex.wrapMode = TextureWrapMode.Clamp;

        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(innerRadius, outerRadius, dist));
                _generatedTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        _generatedTex.Apply();
        _generatedSprite = Sprite.Create(
            _generatedTex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );
        vignetteImage.sprite = _generatedSprite;
        vignetteImage.color = new Color(0f, 0f, 0f, 0f);
        vignetteImage.raycastTarget = false;
    }

    private void Update()
    {
        if (vignetteImage == null) return;

        if (!_meteringReady && _meterBus.isValid())
        {
            TryEnableMetering();
        }

        float targetAlpha = 0f;
        if (_meteringReady && _meteringDsp.hasHandle())
        {
            RESULT res = _meteringDsp.getMeteringInfo(IntPtr.Zero, out DSP_METERING_INFO outputInfo);

            if (res == RESULT.OK && outputInfo.numchannels > 0)
            {
                int count = Mathf.Min(outputInfo.numchannels, 32);
                float sum = 0f;
                for (int i = 0; i < count; i++)
                {
                    sum += outputInfo.rmslevel[i];
                }
                float rms = count > 0 ? sum / count : 0f;
                targetAlpha = Mathf.Clamp01(rms * gain) * maxAlpha;

                if (logMetering)
                {
                    UnityEngine.Debug.Log($"Ch: {outputInfo.numchannels} | Meter RMS: {rms:F4} | Target Alpha: {targetAlpha:F3}");
                }
            }
        }

        _currentAlpha = Mathf.Lerp(_currentAlpha, targetAlpha, Time.deltaTime * smoothSpeed);
        Color c = vignetteImage.color;
        c.r = 0f;
        c.g = 0f;
        c.b = 0f;
        c.a = _currentAlpha;
        vignetteImage.color = c;
    }

    private void TryEnableMetering()
    {
        if (_meterBus.getChannelGroup(out ChannelGroup cg) != RESULT.OK || !cg.hasHandle())
            return;

        if (RuntimeManager.CoreSystem.createDSPByType(DSP_TYPE.FADER, out _meteringDsp) != RESULT.OK || !_meteringDsp.hasHandle())
            return;

        _meteringDsp.setActive(true);

        RESULT meterRes = _meteringDsp.setMeteringEnabled(false, true);
        RESULT addFader = cg.addDSP(CHANNELCONTROL_DSP_INDEX.HEAD, _meteringDsp);

        if (meterRes == RESULT.OK && addFader == RESULT.OK)
        {
            _meteringReady = true;
        }
        else
        {
            CleanupDsp(cg);
        }
    }

    private void CleanupDsp(ChannelGroup cg)
    {
        if (_meteringDsp.hasHandle())
        {
            _meteringDsp.setMeteringEnabled(false, false);
            if (cg.hasHandle()) cg.removeDSP(_meteringDsp);
            _meteringDsp.release();
        }
    }

    private void OnDestroy()
    {
        if (_generatedSprite != null) Destroy(_generatedSprite);
        if (_generatedTex != null) Destroy(_generatedTex);

        ChannelGroup cg = default;
        if (_meterBus.isValid() && _meterBus.getChannelGroup(out cg) == RESULT.OK && cg.hasHandle())
        {
            CleanupDsp(cg);
        }

        if (_meterBus.isValid())
        {
            _meterBus.unlockChannelGroup();
        }
    }
}