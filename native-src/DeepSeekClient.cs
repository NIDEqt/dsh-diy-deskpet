using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace DeepSeekPet
{
    internal sealed class ChatTurn
    {
        public string Role;
        public string Content;

        public ChatTurn(string role, string content)
        {
            Role = role;
            Content = content;
        }
    }

    internal static class DeepSeekClient
    {
        /// <summary>调用 DeepSeek 的 chat/completions，返回回复文本。失败时抛出带中文说明的异常。</summary>
        public static string Ask(PetConfig config, List<ChatTurn> history, string userText)
        {
            string baseUrl = config.BaseUrl.Trim().TrimEnd('/');
            if (!baseUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                baseUrl = "https://" + baseUrl;
            }
            string url = baseUrl + "/chat/completions";

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["model"] = config.Model;
            payload["temperature"] = 0.9;
            payload["max_tokens"] = 80;
            payload["stream"] = false;

            List<object> messages = new List<object>();
            string persona = config.Persona ?? string.Empty;
            string name = config.CharacterName;
            if (!string.IsNullOrEmpty(name) && name != "桌宠" && !persona.Contains(name))
            {
                // 人物设定没有明确写名字时，使用自定义预设里填写的名称
                persona += "\n你的名字是「" + name + "」，请以这个身份说话。";
            }
            string systemPrompt = persona
                + "\n\n回复要求：每次回答必须控制在 25 个汉字以内，尽量短、可爱、口语化。";
            messages.Add(new Dictionary<string, object> { { "role", "system" }, { "content", systemPrompt } });
            foreach (ChatTurn turn in history)
            {
                messages.Add(new Dictionary<string, object> { { "role", turn.Role }, { "content", turn.Content } });
            }
            messages.Add(new Dictionary<string, object> { { "role", "user" }, { "content", userText } });
            payload["messages"] = messages;

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(payload);
            byte[] body = Encoding.UTF8.GetBytes(json);

            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentType = "application/json";
            request.Accept = "application/json";
            request.Headers["Authorization"] = "Bearer " + config.ApiKey.Trim();
            request.Timeout = 60000;
            request.ReadWriteTimeout = 60000;
            request.ContentLength = body.Length;

            try
            {
                using (Stream requestStream = request.GetRequestStream())
                {
                    requestStream.Write(body, 0, body.Length);
                }

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                {
                    string text = reader.ReadToEnd();
                    return ExtractContent(text);
                }
            }
            catch (WebException ex)
            {
                string detail = string.Empty;
                if (ex.Response != null)
                {
                    try
                    {
                        using (StreamReader reader = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                        {
                            detail = ExtractErrorMessage(reader.ReadToEnd());
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                if (detail.Length == 0)
                {
                    detail = ex.Status == WebExceptionStatus.Timeout
                        ? "请求超时了，检查一下网络？"
                        : ex.Message;
                }
                throw new Exception(detail);
            }
        }

        internal static string ExtractContentForTest(string json)
        {
            return ExtractContent(json);
        }

        internal static string ExtractErrorMessageForTest(string json)
        {
            return ExtractErrorMessage(json);
        }

        private static string ExtractContent(string json)
        {
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
                object choicesObject;
                if (root != null && root.TryGetValue("choices", out choicesObject))
                {
                    System.Collections.IList choices = choicesObject as System.Collections.IList;
                    if (choices != null && choices.Count > 0)
                    {
                        Dictionary<string, object> first = choices[0] as Dictionary<string, object>;
                        object messageObject;
                        if (first != null && first.TryGetValue("message", out messageObject))
                        {
                            Dictionary<string, object> message = messageObject as Dictionary<string, object>;
                            object contentObject;
                            if (message != null && message.TryGetValue("content", out contentObject) && contentObject != null)
                            {
                                string content = contentObject.ToString().Trim();
                                if (content.Length > 0)
                                {
                                    return content;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return "咕噜……大肥鱼没听清，再说一遍嘛。";
        }

        private static string ExtractErrorMessage(string json)
        {
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
                object errorObject;
                if (root != null && root.TryGetValue("error", out errorObject))
                {
                    Dictionary<string, object> error = errorObject as Dictionary<string, object>;
                    object messageObject;
                    if (error != null && error.TryGetValue("message", out messageObject) && messageObject != null)
                    {
                        return "接口返回：" + messageObject.ToString();
                    }
                }
            }
            catch (Exception)
            {
            }
            return string.Empty;
        }
    }
}
