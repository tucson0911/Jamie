using System;
using UnityEngine;

namespace Jamie.Gameplay
{
    public enum DialoguePresentation
    {
        BottomBox,
        BlackScreen
    }

    [Serializable]
    public sealed class DialogueLine
    {
        public string speaker;
        [TextArea(2, 6)] public string text;
        [Min(0.5f)] public float holdSeconds = 5f;
    }

    [CreateAssetMenu(fileName = "Dialogue", menuName = "Jamie/Dialogue Sequence")]
    public sealed class DialogueSequence : ScriptableObject
    {
        [SerializeField] private string dialogueId;
        [SerializeField] private bool playOncePerSession = true;
        [SerializeField] private DialoguePresentation presentation;
        [SerializeField] private DialogueLine[] lines = Array.Empty<DialogueLine>();

        public string Id => string.IsNullOrWhiteSpace(dialogueId) ? name : dialogueId;
        public bool PlayOncePerSession => playOncePerSession;
        public DialoguePresentation Presentation => presentation;
        public DialogueLine[] Lines => lines;
    }
}
