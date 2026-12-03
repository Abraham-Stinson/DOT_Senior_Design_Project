using UnityEngine;

namespace PirateGame.Gameplay.Buildings
{
    [CreateAssetMenu(menuName = "Pirate Game/Building Cards")]
    public sealed class BuildingCardCatalog : ScriptableObject
    {
        [System.Serializable]
        public sealed class Card
        {
            public GameObject prefab;
            [Min(0)] public int cost;
            public Sprite icon;
        }

        [SerializeField] Card[] cards;
        public int Count => cards?.Length ?? 0;
        public Card Get(int index) => index >= 0 && index < Count ? cards[index] : null;
    }
}
