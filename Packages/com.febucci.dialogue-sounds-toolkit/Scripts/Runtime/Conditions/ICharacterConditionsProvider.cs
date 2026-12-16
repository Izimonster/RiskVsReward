namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>
    /// provides ordered character conditions to a dialogue sound player
    /// </summary>
    public interface ICharacterConditionsProvider
    {
        /// <summary>
        /// gets the character conditions supplied by this provider
        /// </summary>
        /// <returns>the supplied character conditions</returns>
        public CharacterConditions GetConditions();
    }
}
