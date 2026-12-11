using System.Collections;
using Febucci.DialogueSounds.Players;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Febucci.DialogueSounds.Samples
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class SimpleTypewriter : MonoBehaviour
    {

        [SerializeField, Tooltip("Text component used to display the typewriter output")]
        TMP_Text textComponent;

        [SerializeField, Tooltip("Optional Dialogue Sound Player notified for every revealed currentChar")]
        DialogueSoundPlayer soundPlayer;

        [SerializeField, Multiline()]
        string text;


        [SerializeField, Min(0f), Tooltip("Wait time for letters")]
        float shortCharacterWait = 0.025f;
        [SerializeField, Min(0f), Tooltip("Wait time soft punctuation like commas or columns")]
        float mediumCharacterWait = 0.15f;
        [SerializeField, Min(0f), Tooltip("Wait time hard punctuation like full stops and exclamation points")]
        float longCharacterWait = 0.15f;

        [SerializeField]
        bool playOnStart = false;

        [SerializeField, Tooltip("Invoked after a currentChar becomes visible")]
        UnityEvent<char> onCharacterShown = new();

        [SerializeField, Tooltip("Invoked after the full text becomes visible")]
        UnityEvent onTextShown = new();

        Coroutine typewriter;



        public bool IsPlaying() => typewriter != null;


        void Awake()
        {
            if (textComponent == null)
                textComponent = GetComponent<TMP_Text>();
        }

        private void Start()
        {
            if (playOnStart)
                ShowText();
        }


        void Reset() => textComponent = GetComponent<TMP_Text>();


        public void ShowText() => ShowText(text);


        public void Stop()
        {
            if (typewriter != null)
                StopCoroutine(typewriter);
            typewriter = null;
        }

        public void Skip()
        {
            Stop();
            textComponent.maxVisibleCharacters = textComponent.textInfo.characterCount;
            onTextShown.Invoke();
        }


        public void ShowText(string value)
        {
            text = value ?? string.Empty;

            if (typewriter != null)
                StopCoroutine(typewriter);

            typewriter = StartCoroutine(RevealText());
        }


        bool IsCharHardPunctuation(char value)
        {
            return value switch
            {
                '.' or '!' or '?' => true,
                _ => false,
            };
        }


        bool IsCharSoftPunctuation(char value)
        {
            return value switch
            {
                ':' or ',' or '-' => true,
                _ => false,
            };
        }


        IEnumerator RevealText()
        {
            textComponent.text = text;
            textComponent.maxVisibleCharacters = 0;
            textComponent.ForceMeshUpdate();

            var characterCount = textComponent.textInfo.characterCount;
            var visibleCharacterCount = 0;


            while (visibleCharacterCount < characterCount)
            {
                var currentChar = textComponent.textInfo.characterInfo[visibleCharacterCount].character;
                float currentWait = shortCharacterWait;

                if (IsCharHardPunctuation(currentChar))
                    currentWait = longCharacterWait;

                if (IsCharSoftPunctuation(currentChar))
                    currentWait = mediumCharacterWait;


                if (soundPlayer != null)
                    soundPlayer.Play(currentChar);

                visibleCharacterCount++;
                textComponent.maxVisibleCharacters = visibleCharacterCount;

                onCharacterShown.Invoke(currentChar);

                if (visibleCharacterCount < characterCount)
                    yield return new WaitForSeconds(currentWait);
            }

            typewriter = null;
            onTextShown.Invoke();
        }
    }
}
