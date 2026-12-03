using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jamie.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class DialoguePlayer : MonoBehaviour
    {
        [Header("Bottom Dialogue Box")]
        [SerializeField] private CanvasGroup subtitleGroup;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text bodyLabel;

        [Header("Black Screen Introduction")]
        [SerializeField] private CanvasGroup introductionGroup;
        [SerializeField] private CanvasGroup introductionTextGroup;
        [SerializeField] private TMP_Text introductionLabel;

        [Header("Fade Timing")]
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.4f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.5f;
        [SerializeField, Min(0f)] private float revealWorldSeconds = 1.2f;

        private readonly Queue<DialogueSequence> queue = new();
        private readonly HashSet<string> pendingIds = new();
        private bool running;
        private GameSession session;
        private bool ready;
        private bool ownsPause;
        private bool skipIntroduction;
        private float previousTimeScale = 1f;

        public bool IsPlaying => CurrentSequence != null;
        public DialogueSequence CurrentSequence { get; private set; }
        public event Action<DialogueSequence> SequenceCompleted;

        private void Awake()
        {
            ready = subtitleGroup != null && speakerLabel != null &&
                bodyLabel != null && introductionGroup != null &&
                introductionTextGroup != null && introductionLabel != null;

            if (!ready)
            {
                Debug.LogError("Assign all DialoguePlayer UI references.", this);
                enabled = false;
                return;
            }

            session = GameSession.GetOrCreate();
            HideAll();
        }

        public void Play(DialogueSequence sequence)
        {
            TryPlay(sequence);
        }

        public bool TryPlay(DialogueSequence sequence)
        {
            if (!ready || !isActiveAndEnabled || sequence == null ||
                sequence.Lines.Length == 0 ||
                (sequence.PlayOncePerSession &&
                    (session.HasPlayedDialogue(sequence.Id) || pendingIds.Contains(sequence.Id))))
                return false;

            queue.Enqueue(sequence);
            if (sequence.PlayOncePerSession)
                pendingIds.Add(sequence.Id);

            if (!running)
            {
                running = true;
                StartCoroutine(PlayQueue());
            }

            return true;
        }

        private IEnumerator PlayQueue()
        {
            while (queue.Count > 0)
            {
                // Notes, the journal, and death transitions already pause the game.
                while (Time.timeScale <= 0f)
                    yield return null;

                DialogueSequence sequence = queue.Dequeue();
                if (sequence == null)
                    continue;

                if (sequence.PlayOncePerSession && session.HasPlayedDialogue(sequence.Id))
                {
                    pendingIds.Remove(sequence.Id);
                    continue;
                }

                CurrentSequence = sequence;
                skipIntroduction = false;
                bool blackScreen = sequence.Presentation == DialoguePresentation.BlackScreen;

                if (blackScreen || sequence.PauseGameplay)
                {
                    previousTimeScale = Time.timeScale;
                    ownsPause = true;
                    Time.timeScale = 0f;
                }

                if (blackScreen)
                {
                    introductionGroup.alpha = 1f;
                    introductionGroup.blocksRaycasts = true;
                }

                foreach (DialogueLine line in sequence.Lines)
                {
                    if (line == null || string.IsNullOrWhiteSpace(line.text))
                        continue;

                    CanvasGroup group = blackScreen ? introductionTextGroup : subtitleGroup;
                    if (blackScreen)
                        introductionLabel.text = line.text;
                    else
                    {
                        speakerLabel.text = line.speaker;
                        speakerLabel.gameObject.SetActive(!string.IsNullOrWhiteSpace(line.speaker));
                        bodyLabel.text = line.text;
                    }

                    yield return Fade(group, 1f, fadeInSeconds, blackScreen);
                    yield return Hold(group, Mathf.Max(0.5f, line.holdSeconds), blackScreen);
                    yield return Fade(group, 0f, fadeOutSeconds, blackScreen);
                    if (skipIntroduction)
                        break;
                }

                if (blackScreen)
                {
                    yield return Fade(introductionGroup, 0f, revealWorldSeconds, false);
                    introductionGroup.blocksRaycasts = false;
                }

                ReleasePause();

                if (sequence.PlayOncePerSession)
                    session.MarkDialoguePlayed(sequence.Id);

                pendingIds.Remove(sequence.Id);
                CurrentSequence = null;
                SequenceCompleted?.Invoke(sequence);
                yield return null;
            }

            running = false;
        }

        private bool ReadIntroInput(bool blackScreen)
        {
            if (!blackScreen || Keyboard.current == null)
                return false;

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
                skipIntroduction = true;

            return skipIntroduction || Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        private IEnumerator Hold(CanvasGroup group, float seconds, bool blackScreen)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                if (ReadIntroInput(blackScreen))
                    yield break;

                if (ownsPause || Time.timeScale > 0f)
                {
                    group.alpha = 1f;
                    elapsed += Time.unscaledDeltaTime;
                }
                else
                    group.alpha = 0f;

                yield return null;
            }
        }

        private IEnumerator Fade(CanvasGroup group, float alpha, float seconds, bool blackScreen)
        {
            float initialAlpha = group.alpha;
            float elapsed = 0f;
            while (elapsed < seconds && !skipIntroduction)
            {
                // Escape skips the introduction, but never dismisses gameplay UI.
                if (blackScreen && Keyboard.current != null &&
                    Keyboard.current.escapeKey.wasPressedThisFrame)
                    skipIntroduction = true;

                if (ownsPause || Time.timeScale > 0f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    group.alpha = Mathf.Lerp(initialAlpha, alpha,
                        Mathf.Clamp01(elapsed / seconds));
                }
                else
                    group.alpha = 0f;

                yield return null;
            }

            group.alpha = alpha;
        }

        private void ReleasePause()
        {
            if (!ownsPause)
                return;

            Time.timeScale = previousTimeScale;
            ownsPause = false;
        }

        private void HideAll()
        {
            if (subtitleGroup != null) subtitleGroup.alpha = 0f;
            if (introductionGroup != null)
            {
                introductionGroup.alpha = 0f;
                introductionGroup.blocksRaycasts = false;
            }
            if (introductionTextGroup != null) introductionTextGroup.alpha = 0f;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            queue.Clear();
            pendingIds.Clear();
            running = false;
            CurrentSequence = null;
            ReleasePause();
            HideAll();
        }
    }
}
