using PirateGame.Gameplay.Territory;

namespace PirateGame.UI
{
    public static class BuildingCardCatalogBinding
    {
        public static void Show(this BuildingCardView view, PreviewCatalog catalog, int index,
            TerritoryOwner team, BuildingCardContext context, BuildingCardState state)
        {
            var entry = catalog && catalog.gameplayCards ? catalog.gameplayCards.Get(index) : null;
            var cards = catalog ? catalog.cards : null;
            var description = cards != null && index >= 0 && index < cards.Length ? cards[index] : null;
            string title = description?.title;
            if (string.IsNullOrEmpty(title) && entry?.prefab) title = entry.prefab.name;
            view.Show(entry?.PortraitFor(team), entry?.prefab ? entry.cost : null, context, state,
                title, description?.requiredVictory ?? 0);
        }
    }
}
