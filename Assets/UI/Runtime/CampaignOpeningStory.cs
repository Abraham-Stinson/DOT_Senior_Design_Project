using System;
using TMPro;
using UnityEngine;

namespace PirateGame.UI
{
    internal sealed class CampaignOpeningStory : ScriptableObject
    {
        [Serializable]
        internal sealed class Shot
        {
            public string title;
            [TextArea] public string narration;
            [Min(.1f)] public float seconds;
            public bool mapView;
            public Vector2 cameraFrom, cameraTo;
            public float zoomFrom = 1f, zoomTo = 1f;
            public bool showBlue, showRed;
            public Vector2 blueFrom, blueTo, redFrom, redTo;
            public Vector2 voyageArcPixels;
            public Color atmosphere = Color.white;
            public float[] flashes;
            public AudioClip audio;
        }

        public Sprite map, route, mapShip, sea, blueShip, redShip, panel, keycap;
        public Texture2D impactSheet;
        public CampaignMapGeometry mapGeometry;
        public TMP_FontAsset heading, body;
        public MenuKitButton replayButton;
        public Shot[] shots;

        internal bool Ready => map && route && mapShip && sea && blueShip && redShip && panel && keycap && replayButton &&
            mapGeometry && mapGeometry.TryInitialize() &&
            heading && body && shots is { Length: > 0 } &&
            Array.TrueForAll(shots, shot => shot != null && shot.seconds > 0);
    }
}
