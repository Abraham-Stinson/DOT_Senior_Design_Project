using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    internal sealed class CampaignOpeningCinematic
    {
        internal const string SeenKey = "BoomAndBalloon.Campaign.OpeningSeen.v1";
        internal const float SkipSeconds = 1.5f;
        private const float FadeSeconds = .32f;
        private static readonly Color Cream = new Color32(255, 244, 222, 255);
        private static readonly Color Gold = new Color32(244, 202, 112, 255);

#if UNITY_EDITOR
        internal static string EditorTestSaveKey { get; set; }
#endif

        internal static bool Seen
        {
            get
            {
#if UNITY_EDITOR
                if (EditorTestSaveKey != null) return PlayerPrefs.GetInt(EditorTestSaveKey) == 1;
                // Existing isolated gameplay fixtures need direct access to the Campaign map.
                if (CampaignPreviewProgress.EditorTestSaveKey != null) return true;
#endif
                return PlayerPrefs.GetInt(SeenKey) == 1;
            }
        }

        internal static void RecordSeen()
        {
            string key = SeenKey;
#if UNITY_EDITOR
            key = EditorTestSaveKey ?? key;
#endif
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }

        private enum Phase { FadeIn, Playing, FadeOut, Returning, Complete }
        private readonly CampaignOpeningStory story;
        private readonly CanvasGroup presentation;
        private readonly RectTransform world;
        private readonly Image map, route, sea, blue, red, escort, curtain;
        private readonly RectMask2D blueWater, redWater, escortWater;
        private readonly RectTransform fill;
        private readonly RawImage flash;
        private readonly TMP_Text title, narration;
        private readonly AudioSource audio;
        private Phase phase;
        private float phaseTime, shotTime, skipTime;
        private int shotIndex;
        private bool escapeReleased;

        internal GameObject Root { get; }
        internal bool AtMenuTransition => phase == Phase.Returning && phaseTime == 0f;
        internal bool Complete => phase == Phase.Complete;
        internal float Progress => skipTime / SkipSeconds;

        internal CampaignOpeningCinematic(Transform canvas, CampaignOpeningStory story)
        {
            this.story = story;
            var root = Box(canvas, "Campaign Opening Cinematic", Vector2.zero, Vector2.zero);
            Stretch(root);
            Root = root.gameObject;
            var blocker = root.gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            blocker.raycastTarget = true;

            var picture = Box(root, "Cinematic Presentation", Vector2.zero, Vector2.zero);
            Stretch(picture);
            presentation = picture.gameObject.AddComponent<CanvasGroup>();
            presentation.alpha = 0f;
            presentation.blocksRaycasts = false;
            var black = Paint(picture, "Background", Vector2.zero, Vector2.zero, Color.black);
            Stretch(black.rectTransform);

            world = Box(picture, "Moving Camera", Vector2.zero, new(1920, 1080));
            map = Paint(world, "Azure Isles", Vector2.zero, new(3040, 1140), Color.white, story.map);
            route = Paint(world, "Sea Route", Vector2.zero, map.rectTransform.sizeDelta, Color.white, story.route);
            sea = Paint(world, "Sky and Sea", Vector2.zero, new(2080, 1170), Color.white, story.sea);
            blueWater = CreateWaterMask(world, "Blue Waterline");
            blue = Paint(blueWater.transform, "Blue Fleet", Vector2.zero, new(570, 410), Color.white, story.blueShip);
            escortWater = CreateWaterMask(world, "Escort Waterline");
            escort = Paint(escortWater.transform, "Red Escort", Vector2.zero, new(350, 252), Color.white, story.redShip);
            redWater = CreateWaterMask(world, "Red Waterline");
            red = Paint(redWater.transform, "Red Fleet", Vector2.zero, new(535, 385), Color.white, story.redShip);
            flash = Box(world, "Cannon Flash", Vector2.zero, new(190, 190)).gameObject.AddComponent<RawImage>();
            flash.texture = story.impactSheet;
            flash.raycastTarget = false;

            var upper = Paint(picture, "Upper Letterbox", new(0, -46), new(0, 92), new Color32(14, 36, 50, 255));
            AnchorBar(upper.rectTransform, 1f);
            var lower = Paint(picture, "Lower Letterbox", new(0, 89), new(0, 178), new Color32(14, 36, 50, 255));
            AnchorBar(lower.rectTransform, 0f);
            title = Label(upper.rectTransform, "Chapter", story.heading, 46, Vector2.zero, new(1100, 78), Gold);
            narration = Label(lower.rectTransform, "Narration", story.body, 34, new(0, 18), new(1280, 106), Cream);
            narration.textWrappingMode = TextWrappingModes.Normal;

            var skip = Paint(picture, "Hold to Skip", new(-166, 43), new(292, 58), Color.white, story.panel);
            skip.type = Image.Type.Sliced;
            skip.rectTransform.anchorMin = skip.rectTransform.anchorMax = new Vector2(1, 0);
            AddKeycap(skip.transform, story, "ESC", new(-105, 3), new(54, 33), 20);
            Label(skip.transform, "Skip Label", story.body, 24, new(31, 4), new(195, 38), Cream).text = "Hold to Skip";
            var track = Paint(skip.transform, "Skip Progress Track", new(0, -20), new(244, 4), new Color32(84, 111, 127, 255));
            fill = Paint(track.transform, "Skip Progress", Vector2.zero, Vector2.zero, Gold).rectTransform;
            Stretch(fill);
            fill.anchorMax = Vector2.up;

            curtain = Paint(root, "Transition", Vector2.zero, Vector2.zero, Color.clear);
            Stretch(curtain.rectTransform);
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            SetShot(0);
        }

        internal void Tick(float delta, bool escapeHeld)
        {
            phaseTime += delta;
            switch (phase)
            {
                case Phase.FadeIn:
                    if (!escapeHeld) escapeReleased = true;
                    if (phaseTime < FadeSeconds) Shade(phaseTime / FadeSeconds);
                    else
                    {
                        presentation.alpha = 1f;
                        Shade(2f - phaseTime / FadeSeconds);
                        if (phaseTime >= FadeSeconds * 2f)
                        {
                            Enter(Phase.Playing);
                            PlayShotAudio();
                        }
                    }
                    break;
                case Phase.Playing:
                    if (!escapeHeld) escapeReleased = true;
                    skipTime = escapeHeld && escapeReleased ? skipTime + delta : 0f;
                    fill.anchorMax = new Vector2(Mathf.Clamp01(Progress), 1f);
                    shotTime += delta;
                    while (shotTime >= story.shots[shotIndex].seconds && shotIndex + 1 < story.shots.Length)
                    {
                        shotTime -= story.shots[shotIndex].seconds;
                        SetShot(shotIndex + 1);
                        PlayShotAudio();
                    }
                    if (skipTime >= SkipSeconds || shotTime >= story.shots[shotIndex].seconds)
                    {
                        Enter(Phase.FadeOut);
                        break;
                    }
                    RenderShot();
                    break;
                case Phase.FadeOut:
                    Shade(phaseTime / FadeSeconds);
                    if (phaseTime >= FadeSeconds)
                    {
                        presentation.alpha = 0f;
                        audio.Stop();
                        Enter(Phase.Returning);
                    }
                    break;
                case Phase.Returning:
                    Shade(1f - phaseTime / FadeSeconds);
                    if (phaseTime >= FadeSeconds) Enter(Phase.Complete);
                    break;
            }
        }

        private void SetShot(int index)
        {
            shotIndex = index;
            var shot = story.shots[index];
            title.text = shot.title;
            narration.text = shot.narration;
            map.enabled = route.enabled = shot.mapView;
            sea.enabled = !shot.mapView;
            blue.enabled = shot.showBlue;
            blue.sprite = shot.mapView ? story.mapShip : story.blueShip;
            blue.rectTransform.sizeDelta = shot.mapView ? new Vector2(142, 88) : new Vector2(570, 410);
            blue.rectTransform.localScale = new Vector3(!shot.mapView && shot.blueTo.x > shot.blueFrom.x ? -1f : 1f, 1f, 1f);
            red.enabled = escort.enabled = shot.showRed;
            blueWater.enabled = redWater.enabled = escortWater.enabled = shot.showRed && !shot.mapView;
            red.rectTransform.localScale = escort.rectTransform.localScale = new Vector3(shot.redTo.x > shot.redFrom.x ? -1f : 1f, 1f, 1f);
            RenderShot();
        }

        private void RenderShot()
        {
            var shot = story.shots[shotIndex];
            float progress = Mathf.Clamp01(shotTime / shot.seconds);
            float t = Mathf.SmoothStep(0f, 1f, progress);
            float bob = Mathf.Sin(shotTime * 2.15f);
            world.anchoredPosition = Vector2.Lerp(shot.cameraFrom, shot.cameraTo, t);
            world.localScale = Vector3.one * Mathf.Lerp(shot.zoomFrom, shot.zoomTo, t);
            Color atmosphere = shot.atmosphere;
            bool leavingRaid = shotIndex > 0 && story.shots[shotIndex - 1].flashes is { Length: > 0 };
            if (leavingRaid)
                atmosphere = Color.Lerp(story.shots[shotIndex - 1].atmosphere, atmosphere,
                    Mathf.SmoothStep(0f, 1f, shotTime / .85f));
            map.color = sea.color = atmosphere;
            route.color = new Color(1f, 1f, 1f, .82f);
            blue.rectTransform.anchoredPosition = Vector2.Lerp(shot.blueFrom, shot.blueTo, t) + new Vector2(0, 7 * bob);
            blue.rectTransform.localRotation = Quaternion.Euler(0, 0, 1.45f * bob);
            if (shot.mapView && shot.showBlue) FollowSeaRoute(shot.voyageArcPixels, progress);
            red.rectTransform.anchoredPosition = Vector2.Lerp(shot.redFrom, shot.redTo, t) + new Vector2(0, -5 * bob);
            red.rectTransform.localRotation = Quaternion.Euler(0, 0, -1.25f * bob);
            float escortBob = Mathf.Sin(shotTime * 2.15f + .8f);
            escort.rectTransform.localRotation = Quaternion.Euler(0, 0, -1.1f * escortBob);
            if (redWater.enabled)
            {
                var blueContact = Vector2.Lerp(shot.blueFrom, shot.blueTo, t);
                var redContact = Vector2.Lerp(shot.redFrom, shot.redTo, t);
                PlaceHullAtWater(blue, blueWater, blueContact, 7f * bob);
                PlaceHullAtWater(red, redWater, redContact, -5f * bob);
                PlaceHullAtWater(escort, escortWater, redContact + new Vector2(335, 50), -4f * escortBob);
            }
            blue.color = red.color = escort.color = Color.Lerp(Color.white, atmosphere, .28f);
            flash.enabled = false;
            if (story.impactSheet && shot.flashes != null)
                foreach (float time in shot.flashes)
                {
                    float age = shotTime - time;
                    if (age < 0f || age >= .38f) continue;
                    flash.enabled = true;
                    // The existing Cannon contact sheet is seven frames in a four-by-two grid.
                    int frame = Mathf.Min(6, Mathf.FloorToInt(age / .38f * 7f));
                    flash.uvRect = new Rect(frame % 4 * .25f, (1 - frame / 4) * .5f, .25f, .5f);
                    flash.rectTransform.anchoredPosition = blue.rectTransform.anchoredPosition + new Vector2(160, 28);
                    flash.color = new Color(1f, .83f, .55f, 1f - age / .4f);
                    world.anchoredPosition += Vector2.right * (7f * (1f - age / .38f) * Mathf.Sin(age * 71f));
                    break;
                }
            float seam = shotIndex == 0 ? 0f : 1f - Mathf.Clamp01(shotTime / .32f);
            if (leavingRaid) seam *= .45f;
            if (shotIndex + 1 < story.shots.Length)
                seam = Mathf.Max(seam, (shot.flashes is { Length: > 0 } ? .45f : 1f) *
                    (1f - Mathf.Clamp01((shot.seconds - shotTime) / .25f)));
            Shade(seam);
        }

        private void FollowSeaRoute(Vector2 arcPixels, float progress)
        {
            var geometry = story.mapGeometry;
            // Arc length keeps the ship's speed consistent while the camera eases independently.
            float distance = Mathf.Lerp(arcPixels.x, arcPixels.y, progress);
            geometry.Route.Evaluate(distance, out var pixels, out var tangent);
            var scale = map.rectTransform.sizeDelta / geometry.WorldSize;
            blue.rectTransform.anchoredPosition = geometry.ToMapLocal(pixels) * scale;
            float angle = Mathf.Atan2(-tangent.y * scale.y, tangent.x * scale.x) * Mathf.Rad2Deg;
            blue.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static RectMask2D CreateWaterMask(Transform parent, string name)
        {
            // Leave room for each ship to enter and exit offscreen.
            var mask = Box(parent, name, Vector2.zero, new(4600, 1080)).gameObject.AddComponent<RectMask2D>();
            mask.softness = new Vector2Int(0, 5);
            return mask;
        }

        private static void PlaceHullAtWater(Image ship, RectMask2D mask, Vector2 contact, float bob)
        {
            var rect = ship.rectTransform;
            // Both Classic Pirate composites put the hull waterline 6% above the texture's bottom edge.
            Vector2 hullOffset = rect.localRotation * Vector2.down * (rect.rect.height * .44f);
            rect.anchoredPosition = contact + Vector2.up * bob - hullOffset;
            // The sea behind the soft edge shows through the submerged strip as the ship bobs.
            mask.padding = new Vector4(0f, contact.y + 540f - 2f, 0f, 0f);
        }

        private void PlayShotAudio()
        {
            audio.Stop();
            audio.clip = story.shots[shotIndex].audio;
            if (audio.clip) audio.Play();
        }

        private void Shade(float amount) => curtain.color = new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, amount));
        private void Enter(Phase next) { phase = next; phaseTime = 0f; }

        internal static RectTransform AddKeycap(Transform parent, CampaignOpeningStory story, string key,
            Vector2 position, Vector2 size, float textSize)
        {
            var keycap = Paint(parent, key + " Keycap", position, size, Color.white, story.keycap);
            keycap.type = Image.Type.Sliced;
            Label(keycap.transform, key, story.body, textSize, Vector2.zero, size, story.replayButton.Style.darkText).text = key;
            return keycap.rectTransform;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
        private static Image Paint(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
        {
            var image = Box(parent, name, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, float size,
            Vector2 position, Vector2 bounds, Color color)
        {
            var text = Box(parent, name, position, bounds).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static void AnchorBar(RectTransform rect, float edge)
        {
            rect.anchorMin = new Vector2(0, edge);
            rect.anchorMax = new Vector2(1, edge);
        }
    }
}
