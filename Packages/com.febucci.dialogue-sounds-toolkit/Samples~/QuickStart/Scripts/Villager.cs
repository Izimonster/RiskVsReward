using Febucci.DialogueSounds.Players;
using Febucci.DialogueSounds.SoundClips;
using UnityEngine;

namespace Febucci.DialogueSounds.Samples
{
    public sealed class Villager : MonoBehaviour
    {
        [SerializeField] Sprite sprite;
        [SerializeField] string[] lines;
        [SerializeField] GameObject visualRoot;
        [SerializeField] bool flipX;
        [SerializeField] GameObject uiRoot;
        [SerializeField] GameObject interactionPromptRoot;
        [SerializeField] SimpleTypewriter typewriter;
        [SerializeField] float scaleSpeed = 1.0f;

        int currentLineIndex = -1;
        bool isPlayerNearby;

        public bool IsPlaying { get; private set; }
        public int CurrentLineIndex => currentLineIndex;

        void Awake()
        {
            ApplyPresentation();
            Stop();
        }

        void OnValidate()
        {
            ApplyPresentation();
        }

        void ApplyPresentation()
        {
            if (visualRoot != null && visualRoot.TryGetComponent(out SpriteRenderer spriteRenderer))
            {
                spriteRenderer.sprite = sprite;
                spriteRenderer.flipX = flipX;
            }
        }

        void Update()
        {
            UpdateSprite();
            UpdateInteractionPrompt();
        }

        void UpdateSprite()
        {
            if (!typewriter.IsPlaying())
            {
                visualRoot.transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, Time.deltaTime * 20.0f);
                return;
            }

            visualRoot.transform.localScale = QuickStartAnimation.GetBreathingScale(
                visualRoot.transform.localScale,
                Time.time,
                scaleSpeed);
        }

        public void Interact()
        {
            if (!IsPlaying)
                Play();

            PlayNextLine();
        }

        public void SetPlayerNearby(bool value)
        {
            isPlayerNearby = value;
            UpdateInteractionPrompt();
        }

        public void Play()
        {
            IsPlaying = true;

            if (uiRoot != null)
                uiRoot.SetActive(true);

            UpdateInteractionPrompt();
        }

        public void Stop()
        {
            IsPlaying = false;

            if (uiRoot != null)
                uiRoot.SetActive(false);

            typewriter.Stop();
            UpdateInteractionPrompt();
        }

        public void PlayNextLine()
        {
            if (typewriter.IsPlaying())
            {
                typewriter.Skip();
                return;
            }

            if (lines == null || lines.Length == 0)
            {
                Stop();
                return;
            }

            currentLineIndex = Mathf.Min(currentLineIndex + 1, lines.Length - 1);

            if (typewriter != null)
                typewriter.ShowText(lines[currentLineIndex]);

            UpdateInteractionPrompt();
        }

        void UpdateInteractionPrompt()
        {
            if (interactionPromptRoot == null)
                return;

            var shouldShowPrompt = isPlayerNearby && !typewriter.IsPlaying();
            if (interactionPromptRoot.activeSelf != shouldShowPrompt)
                interactionPromptRoot.SetActive(shouldShowPrompt);
        }

        void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }
    }
}
