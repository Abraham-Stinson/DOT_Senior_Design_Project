using UnityEngine;

namespace PirateGame.Gameplay.Buildings
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    internal sealed class TeamColorVisual : MonoBehaviour
    {
        internal static Color Resolve(SpriteRenderer renderer, Color team)
        {
            if (renderer.TryGetComponent<TeamColorVisual>(out _))
                return team;

            Color authored = renderer.color;
            authored.a = team.a;
            return authored;
        }
    }
}
