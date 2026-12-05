using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Web.Script.Serialization;

namespace DeepSeekPet
{
    internal sealed class PetPreset
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Persona { get; set; }
        public string ImageFile { get; set; }
        public string InteractImageFile { get; set; }
        public string TalkImageFile { get; set; }
        public string SoundFile { get; set; }
        public string InteractLines { get; set; }
        public bool Mirror { get; set; }
    }

    internal sealed class PresetStore
    {
        public string ActiveId { get; set; }
        public List<PetPreset> Presets { get; set; }

        public PresetStore()
        {
            ActiveId = string.Empty;
            Presets = new List<PetPreset>();
        }
    }

    /// <summary>自定义桌宠预设：保存形象图片、人物设定和点击音效，可随时切换。</summary>
    internal static class PetPresets
    {
        public const string FolderName = "presets";
        public const string StoreFileName = "presets.json";

        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string StorePath
        {
            get { return Path.Combine(BaseDir, StoreFileName); }
        }

        public static string PresetFolder(string id)
        {
            return Path.Combine(Path.Combine(BaseDir, FolderName), id);
        }

        public static string Resolve(string relative)
        {
            if (string.IsNullOrEmpty(relative))
            {
                return string.Empty;
            }
            return Path.IsPathRooted(relative) ? relative : Path.Combine(BaseDir, relative);
        }

        public static PresetStore Load()
        {
            try
            {
                if (File.Exists(StorePath))
                {
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    PresetStore store = serializer.Deserialize<PresetStore>(File.ReadAllText(StorePath));
                    if (store != null)
                    {
                        if (store.Presets == null)
                        {
                            store.Presets = new List<PetPreset>();
                        }
                        if (store.ActiveId == null)
                        {
                            store.ActiveId = string.Empty;
                        }
                        return store;
                    }
                }
            }
            catch (Exception)
            {
            }
            return new PresetStore();
        }

        public static void Save(PresetStore store)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            File.WriteAllText(StorePath, serializer.Serialize(store));
        }

        /// <summary>首次使用预设功能时，把当前 char.png 保存为“默认形象”。</summary>
        public static PresetStore EnsureDefault(PetConfig config)
        {
            PresetStore store = Load();
            if (store.Presets.Count > 0)
            {
                if (string.IsNullOrEmpty(store.ActiveId))
                {
                    store.ActiveId = store.Presets[0].Id;
                }

                // 旧预设补齐互动台词（不覆盖用户已编辑的内容）
                bool changed = false;
                foreach (PetPreset item in store.Presets)
                {
                    if (string.IsNullOrEmpty(item.InteractLines))
                    {
                        item.InteractLines = PetConfig.DefaultInteractLines;
                        changed = true;
                    }
                }
                if (changed)
                {
                    try { Save(store); } catch (Exception) { }
                }
                return store;
            }

            try
            {
                string id = "default";
                Directory.CreateDirectory(PresetFolder(id));
                string source = Path.Combine(BaseDir, "char.png");
                string target = Path.Combine(PresetFolder(id), "image.png");
                if (File.Exists(source))
                {
                    File.Copy(source, target, true);
                }

                PetPreset preset = new PetPreset();
                preset.Id = id;
                preset.Name = "默认形象";
                preset.Persona = new PetConfig().Persona;
                preset.InteractLines = PetConfig.DefaultInteractLines;
                preset.ImageFile = FolderName + "/" + id + "/image.png";
                preset.SoundFile = string.Empty;
                store.Presets.Add(preset);
                store.ActiveId = id;
                Save(store);
            }
            catch (Exception)
            {
            }
            return store;
        }

        public static PetPreset CreateFromFiles(
            PresetStore store, string name, string imagePath, string interactImagePath,
            string talkImagePath, string persona, string interactLines,
            string soundPath, bool mirror)
        {
            string id = "p" + DateTime.Now.Ticks.ToString("x");
            Directory.CreateDirectory(PresetFolder(id));

            string imageRelative = FolderName + "/" + id + "/image.png";
            string imageTarget = Path.Combine(BaseDir, imageRelative);
            using (Image image = Image.FromFile(imagePath))
            {
                image.Save(imageTarget, ImageFormat.Png);
            }

            string interactRelative = SaveStateImage(id, interactImagePath, "image-interact.png");
            string talkRelative = SaveStateImage(id, talkImagePath, "image-talk.png");

            string soundRelative = string.Empty;
            if (!string.IsNullOrEmpty(soundPath) && File.Exists(soundPath))
            {
                soundRelative = FolderName + "/" + id + "/click.wav";
                File.Copy(soundPath, Path.Combine(BaseDir, soundRelative), true);
            }

            PetPreset preset = new PetPreset();
            preset.Id = id;
            preset.Name = name;
            preset.Persona = persona ?? string.Empty;
            preset.InteractLines = string.IsNullOrEmpty(interactLines)
                ? PetConfig.DefaultInteractLines
                : interactLines;
            preset.ImageFile = imageRelative;
            preset.InteractImageFile = interactRelative;
            preset.TalkImageFile = talkRelative;
            preset.Mirror = mirror;
            preset.SoundFile = soundRelative;
            store.Presets.Add(preset);
            Save(store);
            return preset;
        }

        private static string SaveStateImage(string id, string sourcePath, string fileName)
        {
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                return string.Empty;
            }
            string relative = FolderName + "/" + id + "/" + fileName;
            using (Image image = Image.FromFile(sourcePath))
            {
                image.Save(Path.Combine(BaseDir, relative), ImageFormat.Png);
            }
            return relative;
        }

        public static void UpdateFromFiles(
            PresetStore store, PetPreset preset, string name, string imagePath,
            string interactImagePath, string talkImagePath,
            string persona, string interactLines, string soundPath, bool mirror)
        {
            string currentImage = Resolve(preset.ImageFile);
            if (!string.Equals(Path.GetFullPath(imagePath), Path.GetFullPath(currentImage),
                StringComparison.OrdinalIgnoreCase))
            {
                string target = Path.Combine(PresetFolder(preset.Id), "image.png");
                using (Image image = Image.FromFile(imagePath))
                {
                    image.Save(target, ImageFormat.Png);
                }
                preset.ImageFile = FolderName + "/" + preset.Id + "/image.png";
            }

            string currentSound = Resolve(preset.SoundFile);
            bool soundChanged = !string.Equals(
                string.IsNullOrEmpty(soundPath) ? string.Empty : Path.GetFullPath(soundPath),
                string.IsNullOrEmpty(currentSound) ? string.Empty : Path.GetFullPath(currentSound),
                StringComparison.OrdinalIgnoreCase);
            if (soundChanged)
            {
                if (string.IsNullOrEmpty(soundPath))
                {
                    preset.SoundFile = string.Empty;
                }
                else
                {
                    string target = Path.Combine(PresetFolder(preset.Id), "click.wav");
                    File.Copy(soundPath, target, true);
                    preset.SoundFile = FolderName + "/" + preset.Id + "/click.wav";
                }
            }

            preset.Name = name;
            preset.Persona = persona ?? string.Empty;
            preset.InteractLines = string.IsNullOrEmpty(interactLines)
                ? PetConfig.DefaultInteractLines
                : interactLines;
            preset.Mirror = mirror;
            preset.InteractImageFile = UpdateStateImage(
                preset.Id, preset.InteractImageFile, interactImagePath, "image-interact.png");
            preset.TalkImageFile = UpdateStateImage(
                preset.Id, preset.TalkImageFile, talkImagePath, "image-talk.png");
            Save(store);
        }

        private static string UpdateStateImage(
            string id, string currentRelative, string sourcePath, string fileName)
        {
            string current = Resolve(currentRelative);
            bool same = !string.IsNullOrEmpty(sourcePath) && !string.IsNullOrEmpty(current)
                && string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(current),
                    StringComparison.OrdinalIgnoreCase);
            if (same)
            {
                return currentRelative;
            }

            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                if (!string.IsNullOrEmpty(currentRelative))
                {
                    try { File.Delete(current); } catch (Exception) { }
                }
                return string.Empty;
            }

            return SaveStateImage(id, sourcePath, fileName);
        }

        public static void Apply(PresetStore store, PetPreset preset, PetConfig config)
        {
            string image = Resolve(preset.ImageFile);
            string target = Path.Combine(BaseDir, "char.png");
            if (File.Exists(image))
            {
                using (Image source = Image.FromFile(image))
                using (Bitmap copy = new Bitmap(source))
                {
                    if (preset.Mirror)
                    {
                        copy.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    }
                    copy.Save(target, ImageFormat.Png);
                }
            }

            WriteStateChar(preset.InteractImageFile, "char-interact.png", preset.Mirror);
            WriteStateChar(preset.TalkImageFile, "char-talk.png", preset.Mirror);

            config.Persona = preset.Persona;
            config.ClickSoundPath = preset.SoundFile;
            config.InteractLines = string.IsNullOrEmpty(preset.InteractLines)
                ? PetConfig.DefaultInteractLines
                : preset.InteractLines;
            config.DisplayName = preset.Name;
            config.Save();

            store.ActiveId = preset.Id;
            Save(store);
            Character.ResetSprites();
        }

        private static void WriteStateChar(string relative, string targetName, bool mirror)
        {
            string target = Path.Combine(BaseDir, targetName);
            try
            {
                if (File.Exists(target))
                {
                    File.Delete(target);
                }
            }
            catch (Exception)
            {
            }

            string source = Resolve(relative);
            if (string.IsNullOrEmpty(source) || !File.Exists(source))
            {
                return;
            }

            try
            {
                using (Image image = Image.FromFile(source))
                using (Bitmap copy = new Bitmap(image))
                {
                    if (mirror)
                    {
                        copy.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    }
                    copy.Save(target, ImageFormat.Png);
                }
            }
            catch (Exception)
            {
            }
        }

        public static void Delete(PresetStore store, PetPreset preset)
        {
            store.Presets.Remove(preset);
            if (store.ActiveId == preset.Id)
            {
                store.ActiveId = string.Empty;
            }
            Save(store);
            try
            {
                string folder = PresetFolder(preset.Id);
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
