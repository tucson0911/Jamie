using System;
using System.Collections;
using System.Collections.Generic;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Jamie.Gameplay
{
    [Serializable]
    public sealed class EndingCredit
    {
        public string role;
        public string name;
    }

    [DisallowMultipleComponent]
    public sealed class EndingSequence : MonoBehaviour
    {
        [Header("Room 502")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform bedFocus;
        [SerializeField] private SpriteRenderer jamieVisual;
        [SerializeField] private Material focusMaterial;
        [SerializeField] private Behaviour[] suspendDuringEnding = Array.Empty<Behaviour>();
        [SerializeField] private Canvas[] hideDuringEnding = Array.Empty<Canvas>();

        [Header("Presentation")]
        [SerializeField] private Canvas endingCanvas;
        [SerializeField] private CanvasGroup blackout;
        [SerializeField] private CanvasGroup messageGroup;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_FontAsset titleFont;
        [SerializeField] private CanvasGroup creditsGroup;
        [SerializeField] private TMP_Text creditsText;
        [SerializeField] private EndingCredit[] credits = Array.Empty<EndingCredit>();
        [SerializeField] private string menuScene = "TitleScreen";

        [SerializeField] private GameObject creditsMusicPlayer;
        private StudioEventEmitter creditsMusicEmitter;

        [Header("Timing (seconds)")]
        [SerializeField, Min(0.1f)] private float cameraMoveSeconds = 3.2f;
        [SerializeField, Min(0.1f)] private float zoomSize = 1.6f;
        [SerializeField, Min(0f)] private float bedHoldSeconds = 2f;
        [SerializeField, Min(0.1f)] private float blackoutSeconds = 2.2f;
        [SerializeField, Min(0f)] private float textFadeSeconds = 1f;
        [SerializeField, Min(0f)] private float accusationHoldSeconds = 3.5f;
        [SerializeField, Min(0f)] private float silenceDelaySeconds = 2f;
        [SerializeField, Min(0.1f)] private float audioFadeSeconds = 2.5f;
        [SerializeField, Min(0f)] private float screechHoldSeconds = 4f;
        [SerializeField, Min(0f)] private float titleHoldSeconds = 3.5f;
        [SerializeField, Min(1f)] private float creditsSeconds = 24f;

        [Header("Blackout distortion")]
        [SerializeField, Range(0f, 0.5f)] private float distortionStrength = 0.24f;

        [Header("Audio hooks for Mikkel")]
        [SerializeField, Tooltip("Optional music/ambience emitters to fade. Leave empty to fade active emitters in this scene. The player's master volume stays unchanged.")]
        private StudioEventEmitter[] sceneAudioToFade = Array.Empty<StudioEventEmitter>();
        [SerializeField] private EventReference finalScreech;
        [SerializeField] private UnityEvent onMusicFadeStarted = new UnityEvent();
        [SerializeField] private UnityEvent onFinalScreech = new UnityEvent();

        private readonly List<Behaviour> suspended = new();
        private readonly List<Canvas> hidden = new();
        private readonly List<(FMOD.Studio.EventInstance sound, float volume)> sounds = new();
        private FMOD.Studio.EventInstance screech;
        private Volume distortionVolume;
        private VolumeProfile distortionProfile;
        private LensDistortion lens;
        private ChromaticAberration chromatic;
        private UniversalAdditionalCameraData cameraData;
        private bool previousPostProcessing;
        private Material previousMaterial;
        private Vector3 previousPosition;
        private float previousZoom;
        private float previousTimeScale;
        private bool started;

        public bool IsPlaying { get; private set; }
        public string Stage { get; private set; } = "Idle";

        private void Start()
        {
            if (creditsMusicPlayer != null)
            {
                creditsMusicEmitter = creditsMusicPlayer.GetComponent<StudioEventEmitter>();
            }
        }

        private void PlayCreditsMusic()
        {
            if (creditsMusicEmitter != null)
            {
                creditsMusicEmitter.Play();
            }
        }

        private void StopCreditsMusic()
        {
            if (creditsMusicEmitter != null && creditsMusicEmitter.IsPlaying())
            {
                creditsMusicEmitter.Stop();
            }
        }

        private void Awake()
        {
            if (endingCanvas != null) endingCanvas.enabled = false;
            if (blackout != null) { blackout.alpha = 0f; blackout.blocksRaycasts = false; }
            if (messageGroup != null) messageGroup.alpha = 0f;
            if (creditsGroup != null) creditsGroup.alpha = 0f;
        }

        public void BeginEnding()
        {
            if (started || !isActiveAndEnabled)
                return;
            if (viewCamera == null || bedFocus == null || endingCanvas == null || blackout == null ||
                message == null || messageGroup == null || creditsText == null || creditsGroup == null)
            {
                Debug.LogError("Assign the bed, camera and presentation references on EndingSequence.", this);
                return;
            }

            started = true;
            IsPlaying = true;
            previousTimeScale = Time.timeScale;
            previousPosition = viewCamera.transform.position;
            previousZoom = viewCamera.orthographicSize;
            foreach (Behaviour component in suspendDuringEnding)
                if (component != null && component != this && component.enabled)
                { suspended.Add(component); component.enabled = false; }
            foreach (Canvas canvas in hideDuringEnding)
                if (canvas != null && canvas != endingCanvas && canvas.enabled)
                { hidden.Add(canvas); canvas.enabled = false; }

            Time.timeScale = 0f;
            endingCanvas.enabled = true;
            blackout.blocksRaycasts = true;
            if (jamieVisual != null && focusMaterial != null)
            {
                previousMaterial = jamieVisual.sharedMaterial;
                jamieVisual.sharedMaterial = focusMaterial;
            }
            StartCoroutine(PlayEnding());
        }

        private IEnumerator PlayEnding()
        {
            Stage = "Bed focus";
            Vector3 destination = jamieVisual != null ? jamieVisual.bounds.center : bedFocus.position;
            destination.z = previousPosition.z;
            yield return Animate(cameraMoveSeconds, t =>
            {
                float smooth = Mathf.SmoothStep(0f, 1f, t);
                viewCamera.transform.position = Vector3.Lerp(previousPosition, destination, smooth);
                viewCamera.orthographicSize = Mathf.Lerp(previousZoom, zoomSize, smooth);
            });
            yield return new WaitForSecondsRealtime(bedHoldSeconds);

            Stage = "Distorted blackout";
            CreateDistortion();
            yield return Animate(blackoutSeconds, t =>
            {
                blackout.alpha = Mathf.SmoothStep(0f, 1f, t);
                float bend = Mathf.Sin(t * Mathf.PI) * distortionStrength;
                lens.intensity.value = -bend * (0.85f + 0.15f * Mathf.Sin(t * 19f));
                chromatic.intensity.value = bend * 0.9f;
            });
            ClearDistortion();
            Stage = "Accusation";
            yield return ShowMessage("How could you do this to me?", new Color(0.85f, 0.035f, 0.025f),
                accusationHoldSeconds, null, 62f);
            yield return new WaitForSecondsRealtime(silenceDelaySeconds);

            Stage = "Audio fade";
            onMusicFadeStarted.Invoke();
            StudioEventEmitter[] emitters = sceneAudioToFade.Length > 0 ? sceneAudioToFade :
                FindObjectsByType<StudioEventEmitter>(FindObjectsSortMode.None);
            foreach (StudioEventEmitter emitter in emitters)
                if (emitter != null && emitter.EventInstance.isValid() &&
                    (sceneAudioToFade.Length > 0 || emitter.gameObject.scene == gameObject.scene) &&
                    emitter.EventInstance.getVolume(out float volume) == FMOD.RESULT.OK)
                    sounds.Add((emitter.EventInstance, volume));

            yield return Animate(audioFadeSeconds, t =>
            {
                foreach (var sound in sounds)
                    if (sound.sound.isValid())
                        sound.sound.setVolume(sound.volume * (1f - t));
            });

            foreach (var sound in sounds)
            {
                if (sound.sound.isValid())
                {
                    sound.sound.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                    sound.sound.setVolume(sound.volume); // Optional: restore original volume if reused later
                }
            }

            Stage = "Final screech";
            onFinalScreech.Invoke();
            if (!finalScreech.IsNull)
            {
                screech = RuntimeManager.CreateInstance(finalScreech);
                screech.start();
            }
            yield return new WaitForSecondsRealtime(screechHoldSeconds);


            PlayCreditsMusic();
            Stage = "Title";
            yield return ShowMessage("Jamie", new Color32(143, 174, 121, 255), titleHoldSeconds, titleFont, 180f);
            Stage = "Credits";
            var lines = new List<string> { "<size=64>JAMIE</size>", "" };
            foreach (EndingCredit credit in credits)
            {
                if (credit == null) continue;
                lines.Add("<size=28>" + credit.role + "</size>\n<size=46>" + credit.name + "</size>\n");
            }
            lines.Add("\n<size=48>Thank you for playing</size>");
            creditsText.text = string.Join("\n", lines);
            creditsText.ForceMeshUpdate();
            RectTransform rect = creditsText.rectTransform;
            float height = creditsText.preferredHeight;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            float screenHeight = ((RectTransform)endingCanvas.transform).rect.height;
            creditsGroup.alpha = 1f;
            yield return Animate(creditsSeconds, t => rect.anchoredPosition =
                new Vector2(0f, Mathf.Lerp(-height - 80f, screenHeight + 80f, t)));
            creditsGroup.alpha = 0f;
            yield return new WaitForSecondsRealtime(1f);

            Stage = "Main menu";
            if (!Application.CanStreamedLevelBeLoaded(menuScene))
            {
                Debug.LogError($"Add '{menuScene}' to the enabled Build Profiles scene list.", this);
                yield break;
            }
            StopCreditsMusic();
            yield return SceneManager.LoadSceneAsync(menuScene, LoadSceneMode.Single);
        }

        private IEnumerator ShowMessage(string text, Color color, float hold, TMP_FontAsset font, float size)
        {
            message.text = text;
            if (font != null) message.font = font;
            message.color = color;
            message.fontSize = size;
            yield return Animate(textFadeSeconds, t => messageGroup.alpha = t);
            yield return new WaitForSecondsRealtime(hold);
            yield return Animate(textFadeSeconds, t => messageGroup.alpha = 1f - t);
        }

        private static IEnumerator Animate(float seconds, Action<float> sample)
        {
            sample(0f);
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                sample(Mathf.Clamp01(elapsed / seconds));
                yield return null;
            }
            sample(1f);
        }

        private void CreateDistortion()
        {
            cameraData = viewCamera.GetUniversalAdditionalCameraData();
            previousPostProcessing = cameraData.renderPostProcessing;
            cameraData.renderPostProcessing = true;
            var go = new GameObject("Ending distortion");
            // Use a layer that this camera already includes in its volume mask.
            int mask = cameraData.volumeLayerMask.value;
            for (int layer = 0; layer < 32; layer++)
                if ((mask & (1 << layer)) != 0) { go.layer = layer; break; }
            distortionVolume = go.AddComponent<Volume>();
            distortionVolume.isGlobal = true;
            distortionVolume.priority = 1000f;
            distortionProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            distortionVolume.sharedProfile = distortionProfile;
            lens = distortionProfile.Add<LensDistortion>(true);
            chromatic = distortionProfile.Add<ChromaticAberration>(true);
        }

        private void ClearDistortion()
        {
            if (distortionVolume != null) Destroy(distortionVolume.gameObject);
            if (distortionProfile != null)
            {
                foreach (VolumeComponent component in distortionProfile.components) Destroy(component);
                Destroy(distortionProfile);
            }
            if (cameraData != null) cameraData.renderPostProcessing = previousPostProcessing;
        }

        private void OnDisable()
        {
            if (!IsPlaying) return;
            StopAllCoroutines();
            ClearDistortion();
            foreach (var sound in sounds)
                if (sound.sound.isValid()) sound.sound.setVolume(sound.volume);
            if (screech.isValid()) { screech.stop(FMOD.Studio.STOP_MODE.IMMEDIATE); screech.release(); }
            if (jamieVisual != null && previousMaterial != null) jamieVisual.sharedMaterial = previousMaterial;
            if (viewCamera != null)
            { viewCamera.transform.position = previousPosition; viewCamera.orthographicSize = previousZoom; }
            foreach (Behaviour component in suspended) if (component != null) component.enabled = true;
            foreach (Canvas canvas in hidden) if (canvas != null) canvas.enabled = true;
            if (endingCanvas != null) endingCanvas.enabled = false;
            Time.timeScale = previousTimeScale;
            IsPlaying = false;
        }
    }
}
