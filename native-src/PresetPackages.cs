using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace DeepSeekPet
{
    internal sealed class PresetManifest
    {
        public string Name { get; set; }
        public string Persona { get; set; }
        public string InteractLines { get; set; }
        public bool Mirror { get; set; }
        public bool HasInteract { get; set; }
        public bool HasTalk { get; set; }
        public bool HasSound { get; set; }
    }

    /// <summary>导入后交给编辑界面的数据，路径都指向预设包文件夹里的文件。</summary>
    internal sealed class PresetImport
    {
        public string Name;
        public string Persona;
        public string InteractLines;
        public bool Mirror;
        public string ImagePath;
        public string InteractImagePath;
        public string TalkImagePath;
        public string SoundPath;
        public string Folder;
    }

    internal static class PresetPackages
    {
        public const string ManifestName = "preset.json";
        public const string ImageName = "image.png";
        public const string InteractName = "image-interact.png";
        public const string TalkName = "image-talk.png";
        public const string SoundName = "sound.wav";

        public static string Export(PresetStore store, PetPreset preset, string parentFolder)
        {
            if (preset == null)
            {
                throw new InvalidOperationException("请先选择一个预设");
            }
            parentFolder = NormalizeFolder(parentFolder);
            string sourceImage = PetPresets.Resolve(preset.ImageFile);
            if (!File.Exists(sourceImage))
            {
                throw new InvalidOperationException("这个预设缺少默认形象图片");
            }

            string baseName = Sanitize(preset.Name);
            if (baseName.Length == 0)
            {
                baseName = "预设";
            }
            string folder = Path.Combine(parentFolder, baseName + "-预设包");
            int suffix = 2;
            while (Directory.Exists(folder))
            {
                folder = Path.Combine(parentFolder, baseName + "-预设包-" + suffix);
                suffix++;
            }
            Directory.CreateDirectory(folder);

            File.Copy(sourceImage, Path.Combine(folder, ImageName), true);
            bool hasInteract = CopyIfExists(
                PetPresets.Resolve(preset.InteractImageFile), Path.Combine(folder, InteractName));
            bool hasTalk = CopyIfExists(
                PetPresets.Resolve(preset.TalkImageFile), Path.Combine(folder, TalkName));
            bool hasSound = CopyIfExists(
                PetPresets.Resolve(preset.SoundFile), Path.Combine(folder, SoundName));

            PresetManifest manifest = new PresetManifest();
            manifest.Name = preset.Name;
            manifest.Persona = preset.Persona ?? string.Empty;
            manifest.InteractLines = string.IsNullOrEmpty(preset.InteractLines)
                ? PetConfig.DefaultInteractLines
                : preset.InteractLines;
            manifest.Mirror = preset.Mirror;
            manifest.HasInteract = hasInteract;
            manifest.HasTalk = hasTalk;
            manifest.HasSound = hasSound;

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            File.WriteAllText(Path.Combine(folder, ManifestName),
                serializer.Serialize(manifest), new UTF8Encoding(false));
            return folder;
        }

        public static PresetImport Load(string folder)
        {
            string manifestPath = FindManifest(folder);
            if (manifestPath == null)
            {
                throw new InvalidOperationException(
                    "这个文件夹不是有效的预设包\n（缺少 preset.json）");
            }

            string baseDir = Path.GetDirectoryName(manifestPath);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            PresetManifest manifest = serializer.Deserialize<PresetManifest>(
                File.ReadAllText(manifestPath, Encoding.UTF8));
            if (manifest == null)
            {
                throw new InvalidOperationException("预设包内容损坏");
            }

            string image = Path.Combine(baseDir, ImageName);
            if (!File.Exists(image))
            {
                throw new InvalidOperationException("预设包里缺少默认形象图片");
            }

            PresetImport import = new PresetImport();
            import.Name = string.IsNullOrEmpty(manifest.Name) ? "导入的预设" : manifest.Name;
            import.Persona = manifest.Persona ?? string.Empty;
            import.InteractLines = string.IsNullOrEmpty(manifest.InteractLines)
                ? PetConfig.DefaultInteractLines
                : manifest.InteractLines;
            import.Mirror = manifest.Mirror;
            import.Folder = baseDir;
            import.ImagePath = image;

            string interact = Path.Combine(baseDir, InteractName);
            if (manifest.HasInteract && File.Exists(interact))
            {
                import.InteractImagePath = interact;
            }
            string talk = Path.Combine(baseDir, TalkName);
            if (manifest.HasTalk && File.Exists(talk))
            {
                import.TalkImagePath = talk;
            }
            string sound = Path.Combine(baseDir, SoundName);
            if (manifest.HasSound && File.Exists(sound))
            {
                import.SoundPath = sound;
            }
            return import;
        }

        private static string FindManifest(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return null;
            }
            string direct = Path.Combine(folder, ManifestName);
            if (File.Exists(direct))
            {
                return direct;
            }

            string found = null;
            try
            {
                foreach (string child in Directory.GetDirectories(folder))
                {
                    string candidate = Path.Combine(child, ManifestName);
                    if (File.Exists(candidate))
                    {
                        if (found != null)
                        {
                            return null; // 有多个包，让用户选具体那个
                        }
                        found = candidate;
                    }
                }
            }
            catch (Exception)
            {
            }
            return found;
        }

        private static bool CopyIfExists(string source, string target)
        {
            if (string.IsNullOrEmpty(source) || !File.Exists(source))
            {
                return false;
            }
            try
            {
                File.Copy(source, target, true);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string Sanitize(string name)
        {
            string text = (name ?? string.Empty).Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                text = text.Replace(invalid, '_');
            }
            return text.Trim();
        }

        /// <summary>避免 “E:” 被 Path.Combine 当成盘符相对路径。</summary>
        public static string NormalizeFolder(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return path;
            }
            if (path.Length == 2 && path[1] == ':')
            {
                return path + "\\";
            }
            return path;
        }
    }
}
