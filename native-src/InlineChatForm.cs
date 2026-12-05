using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DeepSeekPet
{
    /// <summary>桌宠旁边的聊天输入框：白底、黑边、圆角矩形。</summary>
    internal sealed class InlineChatForm : Form
    {
        private readonly string _hintText;

        private readonly TextBox _input;
        private readonly Label _send;
        private readonly Action<string> _onSend;
        private readonly Action _onTyping;
        private readonly float _scale = UiScale.Factor();
        private readonly ChatCloseHandle _handle;
        private bool _busy;
        private bool _petOnLeft = true;
        private int _lastStepTicks;
        private bool _opening;
        private bool _closing;
        private Point _targetLocation;
        private Point _petOrigin;
        private Point _animFrom;
        private int _animStart;
        private float _followX;
        private float _followY;
        private bool _hasTarget;
        private float _slideDir = 1f;
        private const int AnimMs = 240;

        public InlineChatForm(PetConfig config, Action<string> onSend, Action onTyping)
        {
            _onSend = onSend;
            _onTyping = onTyping;
            _hintText = "和" + (config != null ? config.CharacterName : "桌宠") + "说点什么…";

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            ClientSize = new Size(380, 56);
            Font = new Font("Microsoft YaHei UI", 10f);
            DoubleBuffered = true;

            _input = new TextBox();
            _input.BorderStyle = BorderStyle.None;
            _input.Font = new Font("Microsoft YaHei UI", 10.5f);
            _input.Location = new Point(18, 17);
            _input.Width = 262;
            _input.ForeColor = Color.FromArgb(24, 28, 36);
            _input.ImeMode = ImeMode.On;
            _input.KeyDown += OnInputKeyDown;
            _input.TextChanged += delegate
            {
                if (_onTyping != null && _input.Text.Length > 0)
                {
                    _onTyping();
                }
            };
            Controls.Add(_input);

            _send = new Label();
            _send.Text = "发送";
            _send.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            _send.Location = new Point(294, 13);
            _send.Size = new Size(68, 30);
            _send.BackColor = Color.White;
            _send.ForeColor = Color.Black;
            _send.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _send.Cursor = Cursors.Hand;
            _send.Click += delegate { Submit(); };
            Controls.Add(_send);

            AcceptButton = null;
            UiScale.Apply(this, _scale);
            RebuildRegion();

            _handle = new ChatCloseHandle(this);
            FormClosed += delegate
            {
                if (_handle != null && !_handle.IsDisposed)
                {
                    _handle.Close();
                }
            };

            MouseDown += delegate { ForceForeground(Handle); Activate(); };
            Shown += delegate
            {
                ForceForeground(Handle);
                Activate();
                _input.Focus();
                SendMessage(_input.Handle, 0x1501, (IntPtr)1, _hintText);
                _handle.Show();
                _handle.Opacity = _opening ? 0 : 1;
                UpdateHandlePosition();
            };
        }

        public void ShowSlide(bool fromRight)
        {
            if (!_hasTarget)
            {
                return;
            }

            _slideDir = fromRight ? 1f : -1f;
            _opening = true;
            _closing = false;
            _animStart = Environment.TickCount;
            _animFrom = new Point(
                _targetLocation.X + (int)Math.Round(46f * _scale * _slideDir),
                _targetLocation.Y);
            _followX = _targetLocation.X;
            _followY = _targetLocation.Y;
            Location = _animFrom;
            Opacity = 0;
            if (_handle != null && !_handle.IsDisposed)
            {
                _handle.Opacity = 0;
            }
            Show();
            Activate();
        }

        public void SetTargetLocation(Point location)
        {
            _targetLocation = location;
            _hasTarget = true;
        }

        public void SetPetOrigin(Point origin)
        {
            _petOrigin = origin;
        }

        /// <summary>由桌宠的渲染帧驱动，保证聊天框跟随和桌宠同步，不会出现节奏不一致的卡顿。</summary>
        public void StepAnimation(int now)
        {
            if (!Visible)
            {
                return;
            }
            if (_lastStepTicks == 0)
            {
                _lastStepTicks = now;
            }
            float dt = Math.Min(0.1f, Math.Max(0.005f, (now - _lastStepTicks) / 1000f));
            _lastStepTicks = now;
            OnUiTick(now, dt);
        }

        private void OnUiTick(int now, float dt)
        {
            if (_opening)
            {
                float t = Math.Min(1f, (now - _animStart) / (float)AnimMs);
                float e = t * t * (3f - 2f * t);
                Location = new Point(
                    (int)Math.Round(_animFrom.X + (_targetLocation.X - _animFrom.X) * e),
                    (int)Math.Round(_animFrom.Y + (_targetLocation.Y - _animFrom.Y) * e));
                Opacity = e;
                if (_handle != null && !_handle.IsDisposed)
                {
                    _handle.Opacity = e;
                }
                if (t >= 1f)
                {
                    _opening = false;
                    Opacity = 1;
                    _followX = _targetLocation.X;
                    _followY = _targetLocation.Y;
                    if (_handle != null && !_handle.IsDisposed)
                    {
                        _handle.Opacity = 1;
                        _handle.Show();
                        UpdateHandlePosition();
                    }
                }
                return;
            }

            if (_closing)
            {
                float t = Math.Min(1f, (now - _animStart) / (float)AnimMs);
                float e = t * t * (3f - 2f * t);
                int endX = _targetLocation.X + (int)Math.Round(46f * _scale * _slideDir);
                Location = new Point(
                    (int)Math.Round(_animFrom.X + (endX - _animFrom.X) * e),
                    (int)Math.Round(_animFrom.Y + (_targetLocation.Y - _animFrom.Y) * e));
                Opacity = 1f - e;
                if (_handle != null && !_handle.IsDisposed)
                {
                    _handle.Opacity = 1f - e;
                }
                if (t >= 1f)
                {
                    Close();
                }
                return;
            }

            // 跟随桌宠：延迟更小，并且用与桌宠同一帧的时间步长平滑
            float follow = 1f - (float)Math.Exp(-dt / 0.04f);
            _followX += (_targetLocation.X - _followX) * follow;
            _followY += (_targetLocation.Y - _followY) * follow;
            float bob = (float)Math.Sin(now / 1000.0 * 2.0) * 3f * _scale;
            Location = new Point(
                (int)Math.Round(_followX),
                (int)Math.Round(_followY + bob));
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            UpdateHandlePosition();
        }

        public void SetPetSide(bool petOnLeft)
        {
            if (_petOnLeft == petOnLeft)
            {
                return;
            }
            _petOnLeft = petOnLeft;
            if (_handle != null && !_handle.IsDisposed)
            {
                _handle.SetPointLeft(petOnLeft);
            }
            UpdateHandlePosition();
        }

        private void UpdateHandlePosition()
        {
            if (_handle == null || _handle.IsDisposed || !_handle.Visible)
            {
                return;
            }
            int size = _handle.Width;
            int x = _petOnLeft ? Left - size - 6 : Left + Width + 6;
            int y = Top + (Height - size) / 2;
            _handle.Location = new Point(x, y);
        }

        public void PlayCloseAnimation()
        {
            if (_closing)
            {
                return;
            }
            _closing = true;
            _opening = false;
            _animFrom = Location;
            _animStart = Environment.TickCount;
            if (_handle != null && !_handle.IsDisposed)
            {
                _handle.Show();
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        private static void ForceForeground(IntPtr handle)
        {
            try
            {
                IntPtr foreground = GetForegroundWindow();
                uint processId;
                uint foregroundThread = GetWindowThreadProcessId(foreground, out processId);
                uint currentThread = GetCurrentThreadId();
                bool attached = false;

                if (foregroundThread != 0 && foregroundThread != currentThread)
                {
                    attached = AttachThreadInput(currentThread, foregroundThread, true);
                }

                SetForegroundWindow(handle);

                if (attached)
                {
                    AttachThreadInput(currentThread, foregroundThread, false);
                }
            }
            catch (Exception)
            {
            }
        }

        public void SetBusy(bool busy)
        {
            _busy = busy;
            _send.Enabled = !busy;
            _send.Text = busy ? "…" : "发送";
        }

        internal void SetTextForPreview(string text)
        {
            _input.Text = text;
        }

        private void Submit()
        {
            string text = _input.Text.Trim();
            if (_busy || text.Length == 0)
            {
                return;
            }

            _input.Clear();
            _busy = true;
            _send.Enabled = false;
            _send.Text = "…";
            _onSend(text);
            _input.Focus();
        }

        private void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Submit();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = 16f * _scale;
            RectangleF rect = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            using (GraphicsPath path = RoundedRect(rect, radius))
            using (Pen pen = new Pen(Color.Black, 2f * _scale))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void RebuildRegion()
        {
            using (GraphicsPath path = RoundedRect(new RectangleF(0f, 0f, Width, Height), 16f * _scale))
            {
                Region = new Region(path);
            }
        }

        private static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>聊天框旁边的小圆形箭头，点一下收起聊天框。</summary>
    internal sealed class ChatCloseHandle : Form
    {
        private readonly InlineChatForm _owner;
        private readonly float _scale = UiScale.Factor();
        private bool _pointLeft = true;

        public ChatCloseHandle(InlineChatForm owner)
        {
            _owner = owner;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            int size = (int)Math.Round(26 * _scale);
            ClientSize = new Size(size, size);
            MinimumSize = new Size(size, size);
            MaximumSize = new Size(size, size);
            Click += delegate { _owner.PlayCloseAnimation(); };
            UpdateRegion();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(new RectangleF(0f, 0f, Width, Height));
                Region = new Region(path);
            }
        }

        public void SetPointLeft(bool pointLeft)
        {
            _pointLeft = pointLeft;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF rect = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(rect);
                using (SolidBrush fill = new SolidBrush(Color.White))
                {
                    e.Graphics.FillPath(fill, path);
                }
                using (Pen pen = new Pen(Color.Black, 2f * _scale))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }

            float cx = Width / 2f;
            float cy = Height / 2f;
            float d = 5.5f * _scale;
            PointF[] points;
            if (_pointLeft)
            {
                points = new PointF[]
                {
                    new PointF(cx + d * 0.5f, cy - d),
                    new PointF(cx - d * 0.5f, cy),
                    new PointF(cx + d * 0.5f, cy + d)
                };
            }
            else
            {
                points = new PointF[]
                {
                    new PointF(cx - d * 0.5f, cy - d),
                    new PointF(cx + d * 0.5f, cy),
                    new PointF(cx - d * 0.5f, cy + d)
                };
            }

            using (Pen pen = new Pen(Color.Black, 2f * _scale))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                e.Graphics.DrawLines(pen, points);
            }
        }
    }
}
