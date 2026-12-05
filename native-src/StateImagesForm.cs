using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DeepSeekPet
{
    /// <summary>二级状态图片选择：默认 / 点击 / 对话，只有默认状态必填。</summary>
    internal sealed class StateImagesForm : Form
    {
        private readonly float _scale = UiScale.Factor();
        private readonly bool _mirror;
        private string _defaultPath;
        private string _interactPath;
        private string _talkPath;
        private readonly PictureBox _defaultBox;
        private readonly PictureBox _interactBox;
        private readonly PictureBox _talkBox;
        private readonly Label _defaultHint;
        private readonly Label _interactHint;
        private readonly Label _talkHint;
        private readonly Label _defaultInfo;
        private readonly Label _interactInfo;
        private readonly Label _talkInfo;

        public string DefaultImagePath { get { return _defaultPath; } }
        public string InteractImagePath { get { return _interactPath; } }
        public string TalkImagePath { get { return _talkPath; } }

        public StateImagesForm(string defaultPath, string interactPath, string talkPath, bool mirror)
        {
            _mirror = mirror;
            _defaultPath = defaultPath;
            _interactPath = interactPath;
            _talkPath = talkPath;

            Text = "上传状态图片";
            ClientSize = new Size(560, 560);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label title = new Label();
            title.Text = "上传状态图片";
            title.Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(18, 22, 30);
            title.AutoSize = true;
            title.Location = new Point(20, 12);
            Controls.Add(title);

            Label tip = new Label();
            tip.Text = "默认状态必填；点击/对话状态不上传时会沿用默认图片。";
            tip.ForeColor = Color.FromArgb(140, 146, 158);
            tip.AutoSize = true;
            tip.Location = new Point(22, 46);
            Controls.Add(tip);

            BuildRow(78, "默认状态（必填）", true,
                out _defaultBox, out _defaultHint, out _defaultInfo);

            BuildRow(212, "点击状态（可选）", false,
                out _interactBox, out _interactHint, out _interactInfo);

            BuildRow(346, "对话状态（可选）", false,
                out _talkBox, out _talkHint, out _talkInfo);

            Button ok = MakeButton("确定", 20, 500, 120, 40, true);
            ok.Click += delegate { Confirm(); };
            Controls.Add(ok);

            Button cancel = MakeButton("取消", 150, 500, 90, 36, false);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;

            LoadPreview(_defaultPath, _defaultBox, _defaultHint, _defaultInfo, "未上传（必填）");
            LoadPreview(_interactPath, _interactBox, _interactHint, _interactInfo, "未上传（使用默认图）");
            LoadPreview(_talkPath, _talkBox, _talkHint, _talkInfo, "未上传（使用默认图）");

            UiScale.Apply(this, _scale);
        }

        private void BuildRow(int y, string title, bool required,
            out PictureBox preview, out Label hint, out Label info)
        {
            Label label = new Label();
            label.Text = title;
            label.ForeColor = Color.FromArgb(50, 56, 66);
            label.AutoSize = true;
            label.Location = new Point(20, y);
            Controls.Add(label);

            preview = new PictureBox();
            preview.Location = new Point(20, y + 22);
            preview.Size = new Size(100, 100);
            preview.BorderStyle = BorderStyle.FixedSingle;
            preview.BackColor = Color.FromArgb(246, 247, 249);
            preview.SizeMode = PictureBoxSizeMode.Zoom;
            preview.Cursor = Cursors.Hand;
            Controls.Add(preview);

            hint = new Label();
            hint.Text = "未上传";
            hint.TextAlign = ContentAlignment.MiddleCenter;
            hint.ForeColor = Color.FromArgb(150, 156, 168);
            hint.BackColor = Color.FromArgb(246, 247, 249);
            hint.Bounds = new Rectangle(
                preview.Left + 2, preview.Top + 2, preview.Width - 4, preview.Height - 4);
            hint.Cursor = Cursors.Hand;
            Controls.Add(hint);
            hint.BringToFront();

            info = new Label();
            info.ForeColor = Color.FromArgb(130, 136, 148);
            info.AutoEllipsis = true;
            info.Location = new Point(135, y + 84);
            info.Size = new Size(390, 20);
            Controls.Add(info);

            PictureBox previewBox = preview;
            Label hintLabel = hint;
            Label infoLabel = info;

            string buttonText = required ? "上传默认状态图片" : "上传" + title.Substring(0, 2) + "状态图片";
            Button upload = MakeButton(buttonText, 135, y + 42, 170, 36, false);
            upload.Click += delegate
            {
                string path = PickImage();
                if (path == null)
                {
                    return;
                }
                if (required)
                {
                    _defaultPath = path;
                    LoadPreview(_defaultPath, previewBox, hintLabel, infoLabel, "未上传（必填）");
                }
                else if (title.StartsWith("点击"))
                {
                    _interactPath = path;
                    LoadPreview(_interactPath, previewBox, hintLabel, infoLabel, "未上传（使用默认图）");
                }
                else
                {
                    _talkPath = path;
                    LoadPreview(_talkPath, previewBox, hintLabel, infoLabel, "未上传（使用默认图）");
                }
            };
            Controls.Add(upload);

            if (!required)
            {
                Button clear = MakeButton("清除", 315, y + 42, 80, 36, false);
                clear.Click += delegate
                {
                    if (title.StartsWith("点击"))
                    {
                        _interactPath = null;
                        LoadPreview(null, previewBox, hintLabel, infoLabel, "未上传（使用默认图）");
                    }
                    else
                    {
                        _talkPath = null;
                        LoadPreview(null, previewBox, hintLabel, infoLabel, "未上传（使用默认图）");
                    }
                };
                Controls.Add(clear);
            }
        }

        private string PickImage()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择状态图片";
                dialog.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*";
                return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
            }
        }

        private void LoadPreview(string path, PictureBox preview, Label hint, Label info, string emptyText)
        {
            Image old = preview.Image;
            preview.Image = null;
            if (old != null)
            {
                old.Dispose();
            }

            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    using (Image source = Image.FromFile(path))
                    {
                        Bitmap copy = new Bitmap(source);
                        if (!_mirror)
                        {
                            copy.RotateFlip(RotateFlipType.RotateNoneFlipX);
                        }
                        preview.Image = copy;
                    }
                    hint.Visible = false;
                    info.Text = Path.GetFileName(path);
                    return;
                }
                catch (Exception)
                {
                }
            }

            hint.Text = emptyText;
            hint.Visible = true;
            info.Text = string.Empty;
        }

        private void Confirm()
        {
            if (string.IsNullOrEmpty(_defaultPath) || !File.Exists(_defaultPath))
            {
                MessageBox.Show(this, "默认状态图片必须上传", "自定义桌宠",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private static Button MakeButton(string text, int x, int y, int width, int height, bool primary)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            button.BackColor = primary ? Color.FromArgb(24, 28, 36) : Color.White;
            button.ForeColor = primary ? Color.White : Color.FromArgb(24, 28, 36);
            button.Font = new Font("Microsoft YaHei UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
            button.Cursor = Cursors.Hand;
            return button;
        }
    }
}
