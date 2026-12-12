using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>All guide cards of the game, in sheet order (tab "guide").</summary>
    [CreateAssetMenu(menuName = "MyVrGame/UI/Guide Card Set", fileName = "GuideCards")]
    public sealed class GuideCardSet : ScriptableObject
    {
        [SerializeField] private GuideCardDefinition[] cards = new GuideCardDefinition[0];

        public int Count => cards.Length;

        public GuideCardDefinition this[int index] => cards[index];

        /// <summary>Index of the card with <paramref name="id"/>, -1 when unknown (ordinal, case-sensitive).</summary>
        public int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return -1;
            }
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null && string.Equals(cards[i].Id, id, System.StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
