using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DeepSeekPet
{
    /// <summary>二级编辑界面：上传形象、编辑人物设定、选择点击音效，保存为预设。</summary>
    internal sealed class PresetEditorForm : Form
    {
        private readonly float _scale = UiScale.Factor();
        private readonly PresetStore _store;
        private readonly PetPreset _editing;
        private readonly TextBox _nameBox;
        private readonly TextBox _personaBox;
        private readonly TextBox _interactBox;
        private readonly PictureBox _preview;
        private readonly Label _soundLabel;
        private readonly CheckBox _mirrorBox;
        private string _imagePath;
        private string _interactImagePath;
        private string _talkImagePath;
        private string _soundPath = string.Empty;
        private bool _mirror;

        public PresetEditorForm(PresetStore store, PetConfig config, PetPreset editing = null)
        {
            _store = store;
            _editing = editing;
            bool isEdit = editing != null;
            Text = isEdit ? "编辑自定义桌宠" : "新建自定义桌宠";
            ClientSize = new Size(620, 650);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label title = new Label();
            title.Text = isEdit ? "编辑自定义桌宠" : "新建自定义桌宠";
            title.Font = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(18, 22, 30);
            title.AutoSize = true;
            title.Location = new Point(20, 12);
            Controls.Add(title);

            Label nameLabel = new Label();
            nameLabel.Text = "名称";
            nameLabel.Location = new Point(20, 58);
            nameLabel.AutoSize = true;
            Controls.Add(nameLabel);

            _nameBox = new TextBox();
            _nameBox.Location = new Point(82, 54);
            _nameBox.Size = new Size(300, 28);
            _nameBox.Font = new Font("Microsoft YaHei UI", 10f);
            _nameBox.Text = isEdit ? editing.Name : string.Empty;
            Controls.Add(_nameBox);

            Label imageLabel = new Label();
            imageLabel.Text = "形象图片";
            imageLabel.Location = new Point(20, 96);
            imageLabel.AutoSize = true;
            Controls.Add(imageLabel);

            _preview = new PictureBox();
            _preview.Location = new Point(20, 120);
            _preview.Size = new Size(180, 210);
            _preview.BorderStyle = BorderStyle.FixedSingle;
            _preview.BackColor = Color.FromArgb(248, 249, 251);
            _preview.SizeMode = PictureBoxSizeMode.Zoom;
            Controls.Add(_preview);

            Button pickImage = MakeButton("上传状态图片", 20, 338, 180, 36, false);
            pickImage.Click += delegate { OpenStateImages(); };
            Controls.Add(pickImage);

            Label imageHint = new Label();
            imageHint.Text = "支持 PNG / JPG，透明背景的 PNG 效果最好";
            imageHint.ForeColor = Color.FromArgb(140, 146, 158);
            imageHint.AutoSize = false;
            imageHint.Location = new Point(20, 380);
            imageHint.Size = new Size(180, 44);
            Controls.Add(imageHint);

            _mirrorBox = new CheckBox();
            _mirrorBox.Text = "镜像反转（左右翻转）";
            _mirrorBox.AutoSize = false;
            _mirrorBox.Location = new Point(20, 424);
            _mirrorBox.Size = new Size(180, 24);
            _mirrorBox.ForeColor = Color.FromArgb(60, 66, 78);
            _mirrorBox.Checked = editing != null && editing.Mirror;
            _mirror = _mirrorBox.Checked;
            _mirrorBox.CheckedChanged += delegate
            {
                _mirror = _mirrorBox.Checked;
                LoadPreview();
            };
            Controls.Add(_mirrorBox);

            Label mirrorHint = new Label();
            mirrorHint.Text = "导入后朝向相反时勾选";
            mirrorHint.ForeColor = Color.FromArgb(140, 146, 158);
            mirrorHint.AutoSize = true;
            mirrorHint.Location = new Point(20, 450);
            Controls.Add(mirrorHint);

            Label personaLabel = new Label();
            personaLabel.Text = "人物设定";
            personaLabel.Location = new Point(220, 96);
            personaLabel.AutoSize = true;
            Controls.Add(personaLabel);

            _personaBox = new TextBox();
            _personaBox.Location = new Point(220, 120);
            _personaBox.Size = new Size(380, 150);
            _personaBox.Multiline = true;
            _personaBox.ScrollBars = ScrollBars.Vertical;
            _personaBox.AcceptsReturn = true;
            _personaBox.Font = new Font("Microsoft YaHei UI", 9.5f);
            _personaBox.Text = isEdit ? editing.Persona : string.Empty;
            Controls.Add(_personaBox);

            Label personaHint = new Label();
            personaHint.Text = "会作为聊天时的人物性格设定";
            personaHint.ForeColor = Color.FromArgb(140, 146, 158);
            personaHint.AutoSize = true;
            personaHint.Location = new Point(220, 274);
            Controls.Add(personaHint);

            Label interactLabel = new Label();
            interactLabel.Text = "互动台词";
            interactLabel.Location = new Point(220, 304);
            interactLabel.AutoSize = true;
            Controls.Add(interactLabel);

            _interactBox = new TextBox();
            _interactBox.Location = new Point(220, 326);
            _interactBox.Size = new Size(380, 110);
            _interactBox.Multiline = true;
            _interactBox.ScrollBars = ScrollBars.Vertical;
            _interactBox.AcceptsReturn = true;
            _interactBox.Font = new Font("Microsoft YaHei UI", 9.5f);
            _interactBox.Text = NormalizeLines(isEdit ? editing.InteractLines : string.Empty);
            Controls.Add(_interactBox);

            Label interactHint = new Label();
            interactHint.Text = "点击桌宠时气泡里说的话，每行一句";
            interactHint.ForeColor = Color.FromArgb(140, 146, 158);
            interactHint.AutoSize = true;
            interactHint.Location = new Point(220, 440);
            Controls.Add(interactHint);

            Label soundLabel = new Label();
            soundLabel.Text = "点击音效";
            soundLabel.Location = new Point(20, 478);
            soundLabel.AutoSize = true;
            Controls.Add(soundLabel);

            _soundLabel = new Label();
            _soundLabel.Text = "内置泡泡音";
            _soundLabel.ForeColor = Color.FromArgb(120, 126, 138);
            _soundLabel.AutoEllipsis = true;
            _soundLabel.Location = new Point(86, 478);
            _soundLabel.Size = new Size(316, 22);
            Controls.Add(_soundLabel);

            Button pickSound = MakeButton("选择 WAV…", 410, 472, 100, 30, false);
            pickSound.Click += delegate { PickSound(); };
            Controls.Add(pickSound);

            Button previewSound = MakeButton("试听", 518, 472, 82, 30, false);
            previewSound.Click += delegate { ClickSound.Play(_soundPath); };
            Controls.Add(previewSound);

            Button defaultSound = MakeButton("使用默认音效", 410, 508, 190, 28, false);
            defaultSound.Click += delegate
            {
                _soundPath = string.Empty;
                _soundLabel.Text = "内置泡泡音";
            };
            Controls.Add(defaultSound);

            Button save = MakeButton("保存为预设自定义形象", 20, 578, 250, 42, true);
            save.Click += delegate { SavePreset(); };
            Controls.Add(save);

            Button cancel = MakeButton("取消", 282, 578, 100, 38, false);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            AcceptButton = save;
            CancelButton = cancel;

            if (isEdit)
            {
                string editImage = PetPresets.Resolve(editing.ImageFile);
                if (File.Exists(editImage))
                {
                    _imagePath = editImage;
                    LoadPreview();
                }
                string editInteract = PetPresets.Resolve(editing.InteractImageFile);
                if (!string.IsNullOrEmpty(editing.InteractImageFile) && File.Exists(editInteract))
                {
                    _interactImagePath = editInteract;
                }
                string editTalk = PetPresets.Resolve(editing.TalkImageFile);
                if (!string.IsNullOrEmpty(editing.TalkImageFile) && File.Exists(editTalk))
                {
                    _talkImagePath = editTalk;
                }
                string editSound = PetPresets.Resolve(editing.SoundFile);
                if (!string.IsNullOrEmpty(editing.SoundFile) && File.Exists(editSound))
                {
                    _soundPath = editSound;
                    _soundLabel.Text = Path.GetFileName(editSound);
                }
            }

            UiScale.Apply(this, _scale);
        }

        private static string NormalizeLines(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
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

        private void PickImage()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择桌宠形象图片";
                dialog.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                _imagePath = dialog.FileName;
                LoadPreview();
            }
        }

        private void OpenStateImages()
        {
            using (StateImagesForm dialog = new StateImagesForm(
                _imagePath, _interactImagePath, _talkImagePath, _mirror))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                _imagePath = dialog.DefaultImagePath;
                _interactImagePath = dialog.InteractImagePath;
                _talkImagePath = dialog.TalkImagePath;
                LoadPreview();
            }
        }

        private void LoadPreview()
        {
            try
            {
                using (Image source = Image.FromFile(_imagePath))
                {
                    Bitmap copy = new Bitmap(source);
                    // 程序内部会统一做一次水平镜像；这里按最终显示方向预览
                    if (!_mirror)
                    {
                        copy.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    }
                    Image old = _preview.Image;
                    _preview.Image = copy;
                    if (old != null)
                    {
                        old.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "读取图片失败：" + ex.Message, "自定义桌宠",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PickSound()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择点击音效";
                dialog.Filter = "WAV 音频|*.wav";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                _soundPath = dialog.FileName;
                _soundLabel.Text = Path.GetFileName(_soundPath);
                ClickSound.Play(_soundPath);
            }
        }

        /// <summary>把导入包里的设定自动填入新建界面，用户确认保存即可创建新预设。</summary>
        public void PrefillImport(PresetImport data)
        {
            if (data == null)
            {
                return;
            }

            Text = "导入自定义桌宠";
            _nameBox.Text = data.Name ?? string.Empty;
            _personaBox.Text = data.Persona ?? string.Empty;
            _interactBox.Text = NormalizeLines(data.InteractLines);
            _imagePath = data.ImagePath;
            _interactImagePath = data.InteractImagePath;
            _talkImagePath = data.TalkImagePath;
            _soundPath = data.SoundPath ?? string.Empty;
            _mirror = data.Mirror;
            if (_mirrorBox.Checked != data.Mirror)
            {
                _mirrorBox.Checked = data.Mirror;
            }
            LoadPreview();
            if (!string.IsNullOrEmpty(_soundPath) && File.Exists(_soundPath))
            {
                _soundLabel.Text = Path.GetFileName(_soundPath);
            }
            else
            {
                _soundPath = string.Empty;
                _soundLabel.Text = "内置泡泡音";
            }
        }

        private void SavePreset()
        {
            string name = _nameBox.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show(this, "自定义形象名字不能为空", "自定义桌宠",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (string.IsNullOrEmpty(_imagePath) || !File.Exists(_imagePath))
            {
                MessageBox.Show(this, "请先选择一张形象图片。", "自定义桌宠",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                if (_editing != null)
                {
                    PetPresets.UpdateFromFiles(_store, _editing, name, _imagePath,
                        _interactImagePath, _talkImagePath,
                        _personaBox.Text.Trim(), _interactBox.Text.Trim(), _soundPath, _mirror);
                }
                else
                {
                    PetPresets.CreateFromFiles(_store, name, _imagePath,
                        _interactImagePath, _talkImagePath,
                        _personaBox.Text.Trim(), _interactBox.Text.Trim(), _soundPath, _mirror);
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存预设失败：" + ex.Message, "自定义桌宠",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
