using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DeepSeekPet
{
    internal sealed class SettingsForm : Form
    {
        private readonly PetConfig _config;
        private readonly float _scale = UiScale.Factor();
        private readonly TextBox _apiKey;
        private readonly TextBox _baseUrl;
        private readonly TextBox _model;
        private readonly Label _testResult;
        private readonly Button _testButton;

        public SettingsForm(PetConfig config)
        {
            _config = config;

            Text = config.CharacterName + " · 设置";
            ClientSize = new Size(480, 470);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;

            Label title = new Label();
            title.Text = "设置";
            title.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(24, 28, 36);
            title.AutoSize = true;
            title.Location = new Point(22, 16);
            Controls.Add(title);

            Label tip = new Label();
            tip.Text = "API Key 只保存在本机 pet-config.json 中，聊天时才会发送给 DeepSeek。";
            tip.Font = new Font("Microsoft YaHei UI", 8.5f);
            tip.ForeColor = Color.FromArgb(140, 146, 158);
            tip.AutoSize = true;
            tip.Location = new Point(24, 48);
            Controls.Add(tip);

            Controls.Add(MakeLabel("API Key", 24, 84));
            _apiKey = MakeTextBox(24, 106, 432, false);
            _apiKey.Text = config.ApiKey;
            _apiKey.UseSystemPasswordChar = true;
            Controls.Add(_apiKey);

            CheckBox show = new CheckBox();
            show.Text = "显示";
            show.AutoSize = true;
            show.Location = new Point(24, 136);
            show.ForeColor = Color.FromArgb(90, 96, 108);
            show.CheckedChanged += delegate { _apiKey.UseSystemPasswordChar = !show.Checked; };
            Controls.Add(show);

            Controls.Add(MakeLabel("接口地址 Base URL", 24, 166));
            _baseUrl = MakeTextBox(24, 188, 432, false);
            _baseUrl.Text = config.BaseUrl;
            Controls.Add(_baseUrl);

            Controls.Add(MakeLabel("模型 Model", 24, 230));
            _model = MakeTextBox(24, 252, 200, false);
            _model.Text = config.Model;
            Controls.Add(_model);

            Button save = new Button();
            save.Text = "保存";
            save.Location = new Point(24, 344);
            save.Size = new Size(120, 44);
            save.FlatStyle = FlatStyle.Flat;
            save.FlatAppearance.BorderSize = 0;
            save.BackColor = Color.FromArgb(24, 28, 36);
            save.ForeColor = Color.White;
            save.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            save.TextAlign = ContentAlignment.MiddleCenter;
            save.Cursor = Cursors.Hand;
            save.Click += delegate { SaveAndClose(); };
            Controls.Add(save);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Location = new Point(156, 344);
            cancel.Size = new Size(96, 44);
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.FlatAppearance.BorderColor = Color.FromArgb(180, 186, 196);
            cancel.BackColor = Color.White;
            cancel.ForeColor = Color.FromArgb(24, 28, 36);
            cancel.Font = new Font("Microsoft YaHei UI", 10f);
            cancel.TextAlign = ContentAlignment.MiddleCenter;
            cancel.Cursor = Cursors.Hand;
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            _testButton = new Button();
            _testButton.Text = "测试连接";
            _testButton.Location = new Point(336, 344);
            _testButton.Size = new Size(120, 44);
            _testButton.FlatStyle = FlatStyle.Flat;
            _testButton.FlatAppearance.BorderColor = Color.FromArgb(180, 186, 196);
            _testButton.BackColor = Color.White;
            _testButton.ForeColor = Color.FromArgb(24, 28, 36);
            _testButton.Font = new Font("Microsoft YaHei UI", 10f);
            _testButton.TextAlign = ContentAlignment.MiddleCenter;
            _testButton.Cursor = Cursors.Hand;
            _testButton.Click += delegate { TestConnection(); };
            Controls.Add(_testButton);

            _testResult = new Label();
            _testResult.AutoSize = false;
            _testResult.Location = new Point(24, 398);
            _testResult.Size = new Size(432, 56);
            _testResult.TextAlign = ContentAlignment.MiddleLeft;
            _testResult.Font = new Font("Microsoft YaHei UI", 8.5f);
            _testResult.ForeColor = Color.FromArgb(120, 126, 138);
            string summary = (config.Persona ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
            if (summary.Length > 64)
            {
                summary = summary.Substring(0, 64) + "…";
            }
            _testResult.Text = "当前人设：" + config.CharacterName + "｜" + summary;
            Controls.Add(_testResult);

            AcceptButton = save;
            CancelButton = cancel;

            UiScale.Apply(this, _scale);
        }

        private static Label MakeLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.ForeColor = Color.FromArgb(60, 66, 78);
            label.Location = new Point(x, y);
            return label;
        }

        private static TextBox MakeTextBox(int x, int y, int width, bool multiline)
        {
            TextBox box = new TextBox();
            box.Location = new Point(x, y);
            box.Width = width;
            box.Font = new Font("Microsoft YaHei UI", 10f);
            box.BorderStyle = BorderStyle.FixedSingle;
            if (multiline)
            {
                box.Multiline = true;
                box.Height = 112;
                box.ScrollBars = ScrollBars.Vertical;
                box.AcceptsReturn = true;
            }
            return box;
        }

        private void TestConnection()
        {
            PetConfig temp = new PetConfig();
            temp.ApiKey = _apiKey.Text.Trim();
            temp.BaseUrl = _baseUrl.Text.Trim();
            temp.Model = _model.Text.Trim();
            temp.Persona = _config.Persona;
            temp.InteractLines = _config.InteractLines;

            if (temp.ApiKey.Length == 0)
            {
                _testResult.ForeColor = Color.FromArgb(200, 60, 60);
                _testResult.Text = "先填 API Key";
                return;
            }

            _testButton.Enabled = false;
            _testResult.ForeColor = Color.FromArgb(140, 146, 158);
            _testResult.Text = "测试中…";

            Task<string> task = Task.Factory.StartNew(delegate
            {
                return DeepSeekClient.Ask(temp, new System.Collections.Generic.List<ChatTurn>(), "你好呀，用一句话打个招呼。");
            });
            task.ContinueWith(delegate(Task<string> finished)
            {
                if (IsDisposed)
                {
                    return;
                }
                _testButton.Enabled = true;
                if (finished.IsFaulted)
                {
                    _testResult.ForeColor = Color.FromArgb(200, 60, 60);
                    _testResult.Text = "失败：" + finished.Exception.GetBaseException().Message;
                }
                else
                {
                    _testResult.ForeColor = Color.FromArgb(30, 130, 80);
                    string reply = finished.Result;
                    if (reply.Length > 24)
                    {
                        reply = reply.Substring(0, 24) + "…";
                    }
                    _testResult.Text = "连接正常：" + reply;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void SaveAndClose()
        {
            _config.ApiKey = _apiKey.Text.Trim();
            string baseUrl = _baseUrl.Text.Trim();
            _config.BaseUrl = baseUrl.Length == 0 ? "https://api.deepseek.com" : baseUrl;
            string model = _model.Text.Trim();
            _config.Model = model.Length == 0 ? "deepseek-chat" : model;

            try
            {
                _config.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
