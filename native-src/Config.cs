using System;
using System.IO;
using System.Web.Script.Serialization;

namespace DeepSeekPet
{
    internal sealed class PetConfig
    {
        public string ApiKey { get; set; }
        public string BaseUrl { get; set; }
        public string Model { get; set; }
        public string Persona { get; set; }
        public int PosX { get; set; }
        public int PosY { get; set; }
        public bool FreeMove { get; set; }
        public string ClickSoundPath { get; set; }
        public string InteractLines { get; set; }
        /// <summary>自定义形象预设的名称，作为默认角色名。</summary>
        public string DisplayName { get; set; }

        public static readonly string DefaultInteractLines =
            "主人～\n咕噜咕噜…\n要摸摸头吗？\n大肥鱼在这里陪你～\n噗～\n双击我就可以聊天啦\n今天也要开心哦";

        public PetConfig()
        {
            ApiKey = string.Empty;
            BaseUrl = "https://api.deepseek.com";
            Model = "deepseek-chat";
            PosX = -1;
            PosY = -1;
            FreeMove = true;
            ClickSoundPath = string.Empty;
            InteractLines = DefaultInteractLines;
            DisplayName = string.Empty;
            Persona =
                "你叫大肥鱼，是一只蓝毛的大肥鱼女仆，也是主人电脑上的桌面宠物。"
                + "说话软萌、简短、活泼，称呼用户为“主人”，偶尔用“咕噜”“噗”这样的拟声词。"
                + "回答尽量控制在两三句话以内，可以用可爱的语气撒娇，但要有分寸。"
                + "每次回答不超过 25 个汉字。"
                + "不要提到自己是 AI 或语言模型，也不要说教，像真的小宠物一样陪主人聊天。";
        }

        public static string FilePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pet-config.json"); }
        }

        /// <summary>角色名：人物设定里明确写了名字就优先用它，否则用自定义预设的名称。</summary>
        public string CharacterName
        {
            get
            {
                string fromPersona = ParseNameFromPersona(Persona);
                if (!string.IsNullOrEmpty(fromPersona))
                {
                    return fromPersona;
                }
                if (!string.IsNullOrEmpty(DisplayName))
                {
                    return DisplayName;
                }
                return "桌宠";
            }
        }

        private static string ParseNameFromPersona(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            int index = text.IndexOf("你叫", StringComparison.Ordinal);
            int skip = 2;
            if (index < 0)
            {
                index = text.IndexOf("名叫", StringComparison.Ordinal);
                skip = 2;
            }
            if (index < 0)
            {
                return null;
            }

            string rest = text.Substring(index + skip).TrimStart();
            int end = rest.IndexOfAny(new char[]
            {
                '，', ',', '。', '、', ' ', '\n', '\r', '；', ';', '：', ':'
            });
            string name = end > 0 ? rest.Substring(0, end) : rest;
            name = name.Trim();
            if (name.Length > 12)
            {
                name = name.Substring(0, 12);
            }
            return name.Length > 0 ? name : null;
        }

        public static PetConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    PetConfig config = serializer.Deserialize<PetConfig>(File.ReadAllText(FilePath));
                    if (config != null)
                    {
                        if (config.BaseUrl == null || config.BaseUrl.Trim().Length == 0)
                        {
                            config.BaseUrl = "https://api.deepseek.com";
                        }
                        if (config.Model == null || config.Model.Trim().Length == 0)
                        {
                            config.Model = "deepseek-chat";
                        }
                        if (config.Persona == null || config.Persona.Trim().Length == 0)
                        {
                            config.Persona = new PetConfig().Persona;
                        }
                        else if (config.Persona.Contains("小蓝"))
                        {
                            // 旧名字迁移
                            config.Persona = config.Persona.Replace("小蓝", "大肥鱼");
                        }
                        if (config.ApiKey == null)
                        {
                            config.ApiKey = string.Empty;
                        }
                        if (config.ClickSoundPath == null)
                        {
                            config.ClickSoundPath = string.Empty;
                        }
                        if (config.DisplayName == null)
                        {
                            config.DisplayName = string.Empty;
                        }
                        if (string.IsNullOrEmpty(config.InteractLines))
                        {
                            config.InteractLines = DefaultInteractLines;
                        }
                        return config;
                    }
                }
            }
            catch (Exception)
            {
            }
            return new PetConfig();
        }

        public void Save()
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            File.WriteAllText(FilePath, serializer.Serialize(this));
        }

        internal static string SerializeForTest(PetConfig config)
        {
            return new JavaScriptSerializer().Serialize(config);
        }

        internal static PetConfig DeserializeForTest(string json)
        {
            return new JavaScriptSerializer().Deserialize<PetConfig>(json);
        }
    }
}
