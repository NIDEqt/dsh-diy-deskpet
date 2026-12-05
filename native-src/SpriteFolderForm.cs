using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DeepSeekPet
{
    /// <summary>自定义桌宠：管理用户保存的形象预设，点击即可切换。</summary>
    internal sealed class SpriteFolderForm : Form
    {
        private readonly float _scale = UiScale.Factor();
        private readonly PetConfig _config;
        private readonly Action _onApplied;
        private readonly PresetStore _store;
        private readonly ListView _list;
        private readonly ImageList _thumbs;
        private readonly Label _status;
        private bool _loading;

        public SpriteFolderForm(PetConfig config, Action onApplied)
        {
            _config = config;
            _onApplied = onApplied;
            _store = PetPresets.EnsureDefault(config);

            Text = "自定义桌宠";
            ClientSize = new Size(620, 500);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label title = new Label();
            title.Text = "自定义桌宠";
            title.Font = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(18, 22, 30);
            title.AutoSize = true;
            title.Location = new Point(20, 12);
            Controls.Add(title);

            Label tip = new Label();
            tip.Text = "双击已保存的预设即可切换，单击只选中；也可以新建一套专属形象。";
            tip.ForeColor = Color.FromArgb(110, 116, 128);
            tip.AutoSize = true;
            tip.Location = new Point(22, 48);
            Controls.Add(tip);

            GroupBox box = new GroupBox();
            box.Text = "预设自定义形象";
            box.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            box.ForeColor = Color.FromArgb(40, 44, 52);
            box.Location = new Point(20, 72);
            box.Size = new Size(400, 360);
            Controls.Add(box);

            _list = new ListView();
            _list.Location = new Point(12, 24);
            _list.Size = new Size(372, 320);
            _list.View = View.LargeIcon;
            _list.MultiSelect = false;
            _list.HideSelection = false;
            _list.BorderStyle = BorderStyle.None;
            _list.BackColor = Color.White;
            _list.Font = new Font("Microsoft YaHei UI", 8.5f);
            _thumbs = new ImageList();
            _thumbs.ImageSize = new Size(90, 90);
            _thumbs.ColorDepth = ColorDepth.Depth32Bit;
            _list.LargeImageList = _thumbs;
            _list.OwnerDraw = true;
            _list.DrawItem += OnDrawPresetItem;
            _list.SelectedIndexChanged += delegate
            {
                if (!_loading)
                {
                    UpdateSelectionStatus();
                }
            };
            _list.ItemActivate += delegate { ApplySelected(); };
            box.Controls.Add(_list);

            Button create = MakeButton("新建自定义桌宠", 440, 72, 160, 42, true);
            create.Click += delegate { CreatePreset(); };
            Controls.Add(create);

            Button edit = MakeButton("编辑选中预设", 440, 124, 160, 38, false);
            edit.Click += delegate { EditSelected(); };
            Controls.Add(edit);

            Button remove = MakeButton("删除选中预设", 440, 174, 160, 38, false);
            remove.Click += delegate { RemoveSelected(); };
            Controls.Add(remove);

            Button export = MakeButton("导出当前预设包", 440, 224, 160, 38, false);
            export.Click += delegate { ExportSelected(); };
            Controls.Add(export);

            Button import = MakeButton("导入选中预设包", 440, 274, 160, 38, false);
            import.Click += delegate { ImportPackage(); };
            Controls.Add(import);

            _status = new Label();
            _status.ForeColor = Color.FromArgb(140, 146, 158);
            _status.AutoSize = false;
            _status.Location = new Point(20, 444);
            _status.Size = new Size(440, 30);
            _status.TextAlign = ContentAlignment.MiddleLeft;
            _status.Font = new Font("Microsoft YaHei UI", 8.5f);
            Controls.Add(_status);

            Button close = MakeButton("关闭", 480, 438, 120, 38, false);
            close.Click += delegate { Close(); };
            Controls.Add(close);
            CancelButton = close;

            UiScale.Apply(this, _scale);
            RefreshList();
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

        private void OnDrawPresetItem(object sender, DrawListViewItemEventArgs e)
        {
            PetPreset preset = e.Item.Tag as PetPreset;
            bool active = preset != null && preset.Id == _store.ActiveId;

            using (SolidBrush background = new SolidBrush(Color.White))
            {
                e.Graphics.FillRectangle(background, e.Bounds);
            }

            Image image = null;
            if (preset != null && _thumbs.Images.ContainsKey(preset.Id))
            {
                image = _thumbs.Images[preset.Id];
            }

            int imageSize = 76;
            int left = e.Bounds.Left + (e.Bounds.Width - imageSize) / 2;
            Rectangle imageRect = new Rectangle(left, e.Bounds.Top + 4, imageSize, imageSize);
            if (image != null)
            {
                e.Graphics.DrawImage(image, imageRect);
            }

            Rectangle textRect = new Rectangle(
                e.Bounds.Left + 2, imageRect.Bottom + 2,
                e.Bounds.Width - 4, e.Bounds.Bottom - imageRect.Bottom - 4);
            TextRenderer.DrawText(e.Graphics, e.Item.Text, _list.Font, textRect,
                Color.FromArgb(28, 32, 40),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);

            // 黑框只表示“当前单击选中”的预设；正在使用的预设用 ✓ 标记
            if (e.Item.Selected)
            {
                using (Pen pen = new Pen(Color.FromArgb(20, 20, 20), 2f))
                {
                    e.Graphics.DrawRectangle(pen, e.Bounds.Left + 2, e.Bounds.Top + 2,
                        e.Bounds.Width - 5, e.Bounds.Height - 5);
                }
            }
        }

        private void UpdateActiveMarker()
        {
            foreach (ListViewItem item in _list.Items)
            {
                PetPreset preset = item.Tag as PetPreset;
                if (preset == null)
                {
                    continue;
                }
                string name = (preset.Id == _store.ActiveId ? "✓ " : string.Empty) + preset.Name;
                if (item.Text != name)
                {
                    item.Text = name;
                }
            }
            _list.Invalidate();
        }

        private void RefreshList()
        {
            _loading = true;
            try
            {
                _list.BeginUpdate();
                _list.Items.Clear();
                _thumbs.Images.Clear();

                foreach (PetPreset preset in _store.Presets)
                {
                    string key = preset.Id;
                    try
                    {
                        string path = PetPresets.Resolve(preset.ImageFile);
                        if (!File.Exists(path))
                        {
                            continue;
                        }
                        using (Image source = Image.FromFile(path))
                        {
                            // 缩略图按最终显示方向展示（程序内部会再镜像一次）
                            Bitmap thumb = new Bitmap(source, 90, 90);
                            if (!preset.Mirror)
                            {
                                thumb.RotateFlip(RotateFlipType.RotateNoneFlipX);
                            }
                            _thumbs.Images.Add(key, thumb);
                        }
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    ListViewItem item = new ListViewItem(
                        (preset.Id == _store.ActiveId ? "✓ " : string.Empty) + preset.Name, key);
                    item.Tag = preset;
                    item.ToolTipText = preset.Name;
                    _list.Items.Add(item);
                }
            }
            finally
            {
                _list.EndUpdate();
                _loading = false;
            }

            _status.Text = "共 " + _store.Presets.Count + " 个预设 · 双击预设即可使用";
        }

        private void UpdateSelectionStatus()
        {
            if (_list.SelectedItems.Count == 0)
            {
                _status.Text = "共 " + _store.Presets.Count + " 个预设 · 双击预设即可使用";
                return;
            }
            PetPreset preset = _list.SelectedItems[0].Tag as PetPreset;
            if (preset == null)
            {
                return;
            }
            if (preset.Id == _store.ActiveId)
            {
                _status.Text = "已选中：" + preset.Name + "（当前使用中）";
            }
            else
            {
                _status.Text = "已选中：" + preset.Name + " · 双击使用";
            }
        }

        private void ApplySelected()
        {
            if (_list.SelectedItems.Count == 0)
            {
                return;
            }

            PetPreset preset = _list.SelectedItems[0].Tag as PetPreset;
            if (preset == null)
            {
                return;
            }

            try
            {
                PetPresets.Apply(_store, preset, _config);
                UpdateActiveMarker();
                _status.Text = "已应用：" + preset.Name + " · 双击预设即可使用";
                if (_onApplied != null)
                {
                    _onApplied();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "应用预设失败：" + ex.Message, "自定义桌宠",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EditSelected()
        {
            if (_list.SelectedItems.Count == 0)
            {
                return;
            }
            PetPreset preset = _list.SelectedItems[0].Tag as PetPreset;
            if (preset == null)
            {
                return;
            }

            using (PresetEditorForm editor = new PresetEditorForm(_store, _config, preset))
            {
                if (editor.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
            }

            if (_store.ActiveId == preset.Id)
            {
                try
                {
                    PetPresets.Apply(_store, preset, _config);
                    UpdateActiveMarker();
                    if (_onApplied != null)
                    {
                        _onApplied();
                    }
                }
                catch (Exception)
                {
                }
            }
            RefreshList();
            _status.Text = "预设已更新：" + preset.Name;
        }

        private void CreatePreset()
        {
            using (PresetEditorForm editor = new PresetEditorForm(_store, _config))
            {
                if (editor.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshList();
                    _status.Text = "预设已保存 · 双击它即可使用";
                }
            }
        }

        private void RemoveSelected()
        {
            if (_list.SelectedItems.Count == 0)
            {
                return;
            }
            PetPreset preset = _list.SelectedItems[0].Tag as PetPreset;
            if (preset == null)
            {
                return;
            }
            if (preset.Id == _store.ActiveId)
            {
                MessageBox.Show(this, "当前预设形象正在使用中，无法删除。\n请先切换到其他预设，再删除它。",
                    "自定义桌宠", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, "确定删除预设“" + preset.Name + "”吗？", "自定义桌宠",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            PetPresets.Delete(_store, preset);
            RefreshList();
        }

        private void ExportSelected()
        {
            if (_list.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "请先单击选中要导出的预设。", "自定义桌宠",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            PetPreset preset = _list.SelectedItems[0].Tag as PetPreset;
            if (preset == null)
            {
                return;
            }

            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择导出位置（会在其中创建这个预设的预设包文件夹）";
                dialog.ShowNewFolderButton = true;
                dialog.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    string parent = PresetPackages.NormalizeFolder(dialog.SelectedPath);
                    string folder = PresetPackages.Export(_store, preset, parent);
                    _status.Text = "预设包已导出：" + folder;
                    MessageBox.Show(this, "已导出到：\n" + folder, "自定义桌宠",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (UnauthorizedAccessException)
                {
                    DialogResult fallback = MessageBox.Show(this,
                        "无法写入所选文件夹（访问被拒绝）。\n\n"
                        + "如果程序由受限环境启动，请直接从资源管理器双击 DesktopPet.exe 后再导出到其他磁盘。\n\n"
                        + "是否改为导出到程序目录下的 exports 文件夹？",
                        "导出失败", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (fallback != DialogResult.Yes)
                    {
                        return;
                    }
                    try
                    {
                        string safeFolder = Path.Combine(PetPresets.BaseDir, "exports");
                        Directory.CreateDirectory(safeFolder);
                        string folder = PresetPackages.Export(_store, preset, safeFolder);
                        _status.Text = "预设包已导出：" + folder;
                        MessageBox.Show(this, "已导出到程序目录：\n" + folder
                            + "\n\n可以再手动把这个文件夹复制到其他磁盘。", "自定义桌宠",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "导出失败：" + ex.Message, "自定义桌宠",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "导出失败：" + ex.Message, "自定义桌宠",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void ImportPackage()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择导出过的预设包文件夹（里面包含 preset.json）";
                dialog.ShowNewFolderButton = false;
                dialog.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    PresetImport data = PresetPackages.Load(
                        PresetPackages.NormalizeFolder(dialog.SelectedPath));
                    using (PresetEditorForm editor = new PresetEditorForm(_store, _config))
                    {
                        editor.PrefillImport(data);
                        if (editor.ShowDialog(this) == DialogResult.OK)
                        {
                            RefreshList();
                            _status.Text = "预设已导入 · 双击它即可使用";
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "导入失败：" + ex.Message, "自定义桌宠",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

    }
}
