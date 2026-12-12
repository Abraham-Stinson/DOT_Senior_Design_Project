using UnityEngine;

namespace PirateGame.UI
{
    public sealed class MenuKitStyle : ScriptableObject
    {
        public Sprite normal, selected, pressed, disabled, secondaryFocus;
        public Color lightText = new Color32(255, 244, 222, 255);
        public Color darkText = new Color32(25, 56, 76, 255);
        public Color disabledTint = new Color32(112, 131, 141, 255);
        [Min(1)] public float selectedScale = 1.05f;
        [Min(0)] public float pressSeconds = .085f;
    }
}
