using UnityEngine;

namespace PirateGame.Gameplay.Buildings
{
    [DisallowMultipleComponent]
    public sealed class WaterDeathPoint : MonoBehaviour
    {
        private void OnDrawGizmos()
        {
            Color previous = Gizmos.color;
            Gizmos.color = new Color(.18f, .85f, 1f);
            Gizmos.DrawWireSphere(transform.position, .045f);
            Gizmos.DrawLine(transform.position - transform.right * .09f,
                transform.position + transform.right * .09f);
            Gizmos.color = previous;
        }
    }
}
