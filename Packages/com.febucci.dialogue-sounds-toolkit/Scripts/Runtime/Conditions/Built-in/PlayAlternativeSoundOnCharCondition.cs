using Febucci.DialogueSounds.SoundClips;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>selects an alternative sound clip when a character matches</summary>
    [CreateAssetMenu(
        fileName = "Play Alternative Sound On Char Condition",
        menuName = "Dialogue Sounds/Conditions/Play Alternative Sound On Char Condition")]
    public class PlayAlternativeSoundOnCharCondition :
        CharacterConditionBaseScriptable
    {

        [SerializeField, Tooltip("Each entry adds its characters to the match list. Empty entries are ignored.")]
        string[] characters = System.Array.Empty<string>();

        [SerializeField, Tooltip("Sound Clip selected when the current character matches")]
        SoundClipData alternativeClip = SoundClipData.Default;

        readonly HashSet<char> matchingCharacters = new();

        /// <inheritdoc />
        public override CharacterConditionResult Evaluate(
            char character,
            CharacterConditionResult? previousResult = null)
        {
            if (!matchingCharacters.Contains(character))
                return new CharacterConditionResult(true);

            return new CharacterConditionResult(
                true,
                shouldPlayAlternativeClip: true,
                alternativeClip: alternativeClip);
        }

        void OnEnable() => RebuildCharacters();

        void OnValidate() => RebuildCharacters();

        void RebuildCharacters()
        {
            matchingCharacters.Clear();
            if (characters == null)
                return;

            foreach (var entry in characters)
            {
                if (string.IsNullOrEmpty(entry))
                    continue;

                foreach (var character in entry)
                    matchingCharacters.Add(character);
            }
        }
    }
}
