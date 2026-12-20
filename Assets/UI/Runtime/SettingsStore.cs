using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PirateGame.UI
{
    internal sealed class SettingsStore
    {
        private readonly string path;
        private JObject values;

        // A null path keeps Editor sessions independent from the player's settings file.
        internal SettingsStore(string path)
        {
            this.path = path;
            values = Read(path);
        }

        private static JObject Read(string path)
        {
            if (path == null) return new JObject();
            try { return JObject.Parse(File.ReadAllText(path)); }
            catch (FileNotFoundException) { return new JObject(); }
            catch (DirectoryNotFoundException) { return new JObject(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                Debug.LogWarning($"Settings could not be read. Startup defaults will be used. ({error.GetType().Name})");
                return new JObject();
            }
        }

        internal int? Integer(string key) => Integer(values[key]);

        private static int? Integer(JToken token)
        {
            return token?.Type == JTokenType.Integer && int.TryParse(token.ToString(),out int value) ? value : null;
        }

        internal bool? Boolean(string key) => values[key] is JValue { Type: JTokenType.Boolean, Value: bool value }
            ? value : null;

        internal (int? width,int? height,int? mode) StartupDisplay()
        {
            var accepted = (width: Integer("width"),height: Integer("height"),mode: Integer("displayMode"));
            if (values["startupDisplay"] is not JObject baseline) return accepted;
            return (accepted.width ?? Integer(baseline["width"]),accepted.height ?? Integer(baseline["height"]),
                accepted.mode ?? Integer(baseline["mode"]));
        }

        internal bool ProtectDisplay(DisplaySetting current)
        {
            // Unity can remember window geometry itself, including requests made before Keep Changes.
            if (values["startupDisplay"] is JObject ||
                (Integer("width").HasValue && Integer("height").HasValue && Integer("displayMode").HasValue)) return true;
            var next = (JObject)values.DeepClone();
            next["startupDisplay"] = new JObject { ["width"] = current.Size.x, ["height"] = current.Size.y, ["mode"] = (int)current.Mode };
            return Save(next);
        }

        internal void SaveDisplay(DisplaySetting value)
        {
            var next = (JObject)values.DeepClone();
            next["width"] = value.Size.x;
            next["height"] = value.Size.y;
            next["displayMode"] = (int)value.Mode;
            next.Remove("startupDisplay");
            Save(next);
        }

        internal void SaveOptions(bool vsync,int fps,Vector3Int audio)
        {
            var next = (JObject)values.DeepClone();
            next["vsync"] = vsync;
            next["fpsLimit"] = fps;
            next["masterVolume"] = audio.x;
            next["musicVolume"] = audio.y;
            next["sfxVolume"] = audio.z;
            Save(next);
        }

        private bool Save(JObject next)
        {
            if (path == null) { values = next; return true; }
            next["version"] ??= new JValue(1);
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var stream = new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None))
                {
                    using (var writer = new StreamWriter(stream,new UTF8Encoding(false),1024,true))
                    {
                        writer.Write(next.ToString(Formatting.Indented));
                    }
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temporary,path,null);
                else File.Move(temporary,path);
                values = next;
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                Debug.LogWarning($"Settings could not be saved. ({error.GetType().Name})");
                return false;
            }
        }
    }
}
