using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PirateGame.UI
{
    internal sealed class SettingsMenuView : IDisposable
    {
        static readonly Color Navy = new Color32(30,64,86,255);
        static readonly Color Dark = new Color32(25,56,76,255);
        static readonly Color Cream = new Color32(255,244,222,255);
        static readonly Color Gold = new Color32(244,202,112,255);
        static readonly Color Muted = new Color32(173,192,204,255);
        static readonly string[] Categories = { "DISPLAY", "GRAPHICS", "AUDIO" };
        private readonly RectTransform frame;
        private readonly Transform content;
        private readonly Transform layout;
        private readonly TMP_FontAsset boldFace, extraFace;
        private readonly MenuKitStyle style;
        private readonly MenuKitButton buttonPrefab;
        private readonly SettingsState state;
        private readonly GameObject dialog;
        private readonly TMP_Text countdown;
        private readonly Button[] answers;
        private readonly Action back;
        private int category, focus, answer;
        private bool confirmArmed, keepQueued;
        private double displaySettledAt;
        private int lastSecond = -1;
        internal int Category => category;
        internal SettingsState State => state;

        internal SettingsMenuView(Transform parent, GameObject dialogPrefab, SettingsState state, Sprite backdrop,
            Color? dim, TMP_FontAsset titleFace, TMP_FontAsset boldFace, TMP_FontAsset extraFace,
            MenuKitButton buttonPrefab, Action back, int category = 0, int focus = -1)
        {
            this.state = state;
            this.back = back;
            this.category = category;
            this.focus = focus;
            this.boldFace = boldFace;
            this.extraFace = extraFace;
            this.buttonPrefab = buttonPrefab;
            style = buttonPrefab.Style;
            var root = Rect(parent,"Settings Layout",0,0,0,0);
            Stretch(root);
            layout = root;
            if (backdrop)
            {
                var background = ImageAt(root,"Backdrop",0,0,0,0,Color.white,backdrop);
                Stretch(background.rectTransform);
            }
            if (dim is { } tint)
                Stretch(ImageAt(root,"Pause Dimmer",0,0,0,0,tint).rectTransform);
            frame = Rect(root,"Reference Layout",0,0,1920,1080);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
            frame.anchoredPosition = Vector2.zero;
            Text(frame,"SETTINGS",460,112,1000,128,92,dim.HasValue ? Cream : Dark,titleFace).alignment = TextAlignmentOptions.Center;
            content = ImageAt(frame,"Settings panel",454,258,1012,548,Navy,style.normal,true).transform;

            dialog = Object.Instantiate(dialogPrefab,frame,false);
            dialog.name = "Display Confirmation";
            var title = dialog.transform.Find("Title").GetComponent<TMP_Text>();
            title.text = "KEEP THESE DISPLAY SETTINGS?";
            title.fontSize = 33;
            countdown = dialog.transform.Find("Description").GetComponent<TMP_Text>();
            answers = dialog.transform.Find("ButtonGroup").GetComponentsInChildren<Button>();
            answers[0].GetComponentInChildren<TMP_Text>().text = "Keep Changes";
            answers[1].GetComponentInChildren<TMP_Text>().text = "Revert";
            foreach (var button in answers)
            {
                button.enabled = false;
                foreach (var graphic in button.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
            }
            dialog.SetActive(false);
            Draw();
        }

        internal readonly struct Input
        {
            public readonly int X,Y;
            public readonly bool Confirm,Released,Back;
            public Input(int x,int y,bool confirm,bool released,bool back) =>
                (X,Y,Confirm,Released,Back) = (x,y,confirm,released,back);
        }

        internal static Input ReadKeyboard(Keyboard keys)
        {
            if (keys == null) return default;
            int x = (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame ? 1 : 0) -
                (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            int y = (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame ? 1 : 0) -
                (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame ? 1 : 0);
            return new Input(x,y,keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame,
                !keys.enterKey.isPressed && !keys.spaceKey.isPressed,keys.escapeKey.wasPressedThisFrame);
        }

        internal void Tick(Input input,double now)
        {
            if (state.Confirming)
            {
                state.Tick(now);
                UpdateDialog(now);
                if (!state.Confirming) return;
                if (input.Back) FinishDisplay(false,now);
                else if (input.X != 0)
                {
                    answer = input.X < 0 ? 0 : 1;
                    PaintAnswers();
                }
                else if (input.Confirm && confirmArmed)
                {
                    if (answer == 0 && now < displaySettledAt) keepQueued = true;
                    else FinishDisplay(answer == 0,now);
                }
                if (keepQueued && now >= displaySettledAt) FinishDisplay(true,now);
                if (input.Released) confirmArmed = true;
                return;
            }
            if (input.Back) { back(); return; }
            if (input.Released) confirmArmed = true;
            if (input.X == 0 && input.Y == 0 && !input.Confirm) return;
            int count = SettingsState.Labels[category].Length;
            int last = count + (state.Dirty ? 2 : 1);
            if (input.Y != 0)
                focus = focus >= count ? (input.Y < 0 ? count - 1 : focus) : Mathf.Clamp(focus + input.Y,-1,count);
            else if (input.X != 0)
            {
                if (focus < 0) category = (category + input.X + Categories.Length) % Categories.Length;
                else if (focus >= count) focus = Mathf.Clamp(focus + input.X,count,last);
                else state.Change(category,focus,input.X);
            }
            else if (input.Confirm && confirmArmed)
            {
                confirmArmed = false;
                if (focus == count) { back(); return; }
                if (focus == count + 1) state.Defaults();
                else if (focus == count + 2)
                {
                    state.Apply(now);
                    answer = 1;
                    UpdateDialog(now);
                }
                else if (focus < 0) focus = 0;
            }
            if (!state.Dirty && focus == count + 2) focus--;
            Draw();
        }

        private void FinishDisplay(bool keep,double now)
        {
            state.ResolveDisplay(keep);
            confirmArmed = false;
            keepQueued = false;
            UpdateDialog(now);
        }

        private void UpdateDialog(double now)
        {
            if (!state.Confirming)
            {
                if (dialog.activeSelf)
                {
                    keepQueued = false;
                    dialog.SetActive(false);
                    content.gameObject.SetActive(true);
                    focus = SettingsState.Labels[category].Length + 1;
                    Draw();
                }
                return;
            }
            if (!dialog.activeSelf)
            {
                displaySettledAt = now + .75;
                dialog.SetActive(true);
                content.gameObject.SetActive(false);
                PaintAnswers();
                lastSecond = -1;
            }
            int seconds = state.Remaining(now);
            if (seconds == lastSecond) return;
            lastSecond = seconds;
            countdown.text = $"Reverting in {seconds} s";
        }

        private void PaintAnswers()
        {
            for (int i = 0; i < answers.Length; i++)
            {
                answers[i].transform.Find("Visual/Surface").GetComponent<Image>().sprite = i == answer ? style.selected : style.normal;
                answers[i].GetComponentInChildren<TMP_Text>().color = i == answer ? Dark : Cream;
            }
        }

        public void Dispose()
        {
            state.Close();
            if (!layout) return;
            layout.gameObject.SetActive(false);
            Object.Destroy(layout.gameObject);
        }
        void Draw()
        {
            foreach (Transform child in content)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
            int rowCount = SettingsState.Labels[category].Length;
            int footerY = rowCount == 3 ? 444 : 347;
            ((RectTransform)content).sizeDelta = new Vector2(1012,footerY + 104);
            for (int i = 0; i < Categories.Length; i++)
            {
                bool active = i == category;
                int x = 34 + i * 318;
                if (active && focus == -1) ImageAt(content,"Category Focus",x+106,91,96,4,Gold,style.selected,true);
                ImageAt(content,Categories[i] + " Tab",x,26,308,56,active ? Gold : Dark,style.normal,true);
                Text(content,Categories[i],x,26,308,56,28,active ? Dark : Cream,extraFace).alignment = TextAlignmentOptions.Center;
            }
            for (int i = 0; i < SettingsState.Labels[category].Length; i++)
                DrawRow(i);

            int action = focus - rowCount;
            AddButton("Back",34,footerY,216,action == 0,true);
            AddButton("Reset to Defaults",474,footerY,250,action == 1,true);
            AddButton("Apply",744,footerY,234,action == 2,state.Dirty);
        }

        void DrawRow(int row)
        {
            bool active = focus == row;
            int value = category == 2 ? state.Audio[row] : 0;
            bool available = state.CanChange(category,row);
            int y = 123 + row * 97;
            var surface = ImageAt(content,SettingsState.Labels[category][row] + " Row",34,y,944,78,active ? Gold : Dark,style.normal,true);
            if (active) ImageAt(surface.transform,"Focused Surface",3,3,938,72,Dark,style.normal,true);
            Text(surface.transform,SettingsState.Labels[category][row],24,0,380,78,32,active ? Gold : available ? Cream : Muted,extraFace);
            if (category == 2)
            {
                ImageAt(surface.transform,"Slider Track",486,34,305,10,Navy,style.normal,true);
                float width = 305 * value / 100f;
                if (width > 0) ImageAt(surface.transform,"Slider Value",486,34,width,10,Gold,style.normal,true);
                ImageAt(surface.transform,"Slider Handle",478 + width,29,16,20,active ? Gold : Cream,style.normal,true);
                Text(surface.transform,value + "%",800,0,86,78,29,Cream,boldFace).alignment = TextAlignmentOptions.Right;
            }
            else
            {
                ImageAt(surface.transform,"Value Well",475,12,416,54,Navy,style.normal,true);
                Text(surface.transform,state.Value(category,row),523,0,320,78,30,available ? Cream : Muted,boldFace).alignment = TextAlignmentOptions.Center;
                if (!available) return;
                Text(surface.transform,"<",481,0,50,78,29,active ? Gold : Muted,extraFace).alignment = TextAlignmentOptions.Center;
                Text(surface.transform,">",835,0,50,78,29,active ? Gold : Muted,extraFace).alignment = TextAlignmentOptions.Center;
            }
        }

        void AddButton(string label,int x,int y,int width,bool focused,bool available)
        {
            var button = Object.Instantiate(buttonPrefab,content);
            button.name = label + " Button";
            button.enabled = false;
            Position((RectTransform)button.transform,x,y,width,66);
            var text = button.GetComponentInChildren<TMP_Text>();
            text.text = label;
            text.fontSize = 27;
            var surface = button.transform.Find("Visual/Surface").GetComponent<Image>();
            surface.sprite = focused ? style.selected : available ? style.normal : style.disabled;
            surface.color = Color.white;
            text.color = focused || !available ? Dark : Cream;
            foreach (var graphic in button.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }

        static RectTransform Rect(Transform parent,string name,float x,float y,float width,float height)
        {
            var transform = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            transform.SetParent(parent,false);
            Position(transform,x,y,width,height);
            return transform;
        }

        static void Position(RectTransform rect,float x,float y,float width,float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(width,height);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        Image ImageAt(Transform parent,string name,float x,float y,float width,float height,Color tint,
            Sprite sprite = null,bool sliced = false)
        {
            var image = Rect(parent,name,x,y,width,height).gameObject.AddComponent<Image>();
            if (sliced && sprite == style.normal)
            {
                if (tint == Gold) { sprite = style.selected; tint = Color.white; }
                else if (tint == Navy) tint = Color.white;
                else if (tint == Dark) tint = new Color(25f/30,56f/64,76f/86);
            }
            else if (sprite == style.selected && tint == Gold) tint = Color.white;
            image.sprite = sprite;
            image.color = tint;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Text(Transform parent,string value,float x,float y,float width,float height,float size,Color ink,TMP_FontAsset font)
        {
            var text = Rect(parent,value,x,y,width,height).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = ink;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
