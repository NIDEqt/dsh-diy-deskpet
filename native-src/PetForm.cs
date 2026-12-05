using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DeepSeekPet
{
    internal sealed class PetForm : Form
    {
        private const int WsExLayered = 0x00080000;
        private const int WsExToolWindow = 0x00000080;
        private const int WsExNoActivate = 0x08000000;
        private const int UlwAlpha = 0x00000002;
        private const float PositionCompensation = 113f;
        // 屏幕四周限制区宽度（0 表示紧贴屏幕边缘）
        private const float EdgeMargin = 0f;
        // 拖动掉头阈值：约为形象宽度的三分之一（可调）
        private const float DragFlipFraction = 1f / 3f;
        private const float FlipDuration = 220f;

        private readonly PetConfig _config;
        private readonly Bitmap _canvas;
        private readonly float _scale;
        private readonly Random _rng = new Random();
        private readonly ContextMenuStrip _menu;
        private bool _restoreNoActivate;
        private IntPtr _mouseHook;
        private LowLevelMouseProc _mouseProc;
        internal int HookCalls;
        internal int HookError;
        internal int MenuTicks;
        internal int LastPressed;
        internal string LastCursor = "";
        private readonly System.Windows.Forms.Timer _menuWatch;
        private int _menuOpenedAt;
        internal string HookState
        {
            get
            {
                return "hook=" + _mouseHook + " calls=" + HookCalls + " err=" + HookError
                    + " visible=" + (_menu != null && _menu.Visible)
                    + " ticks=" + MenuTicks + " pressed=" + LastPressed
                    + " cursor=" + LastCursor
                    + " bounds=" + (_menu == null ? "" : _menu.Bounds.ToString());
            }
        }
        private uint _mmTimerId;
        private TimerProc _mmTimerProc;

        private InlineChatForm _chatBar;
        private bool _chatOnLeft;
        private SettingsForm _settings;
        private SpriteFolderForm _spriteFolder;
        private readonly List<ChatTurn> _history = new List<ChatTurn>();
        private bool _waitingReply;
        private int _interactUntil;
        private bool _clickBubbleHold;

        private float _bobPhase;
        private float _jump;
        private int _jumpStart = -1;
        private int _nextBlink;
        private int _blinkStart;
        private string _bubble;
        private int _bubbleUntil;
        private string _pendingBubbleText;
        private int _pendingBubbleAt = -1;
        private int _pendingBubbleDuration;
        private int _bubbleShownAt;
        private bool _bubbleClosing;
        private int _bubbleCloseStart;
        private float _bubbleAlpha = 1f;
        private float _bubbleOffsetY;

        private bool _dragging;
        private bool _dragged;
        private float _facing = 1f;
        private float _renderFacing = 1f;
        private float _flipFrom = 1f;
        private float _flipTo = 1f;
        private int _flipStart = -1;
        private int _interactStart = -1;
        private float _frameDt = 0.016f;
        private int _lastFrameTicks;
        private IntPtr _dib;
        private IntPtr _memoryDc;
        private IntPtr _oldDib;
        private IntPtr _dibBits;
        private byte[] _frameBuffer;
        private ToolStripMenuItem _freeMoveItem;
        private float _dragLastX;
        private float _dragFlipAccum;
        private float _dragFlipThreshold = 80f;
        private Point _dragStartScreen;
        private Point _dragStartLocation;

        private bool _walking = true;
        private int _walkDir = 1;
        private float _walkX;
        private int _nextDecision;
        private int _pauseUntil;

        private int _pendingClickAt = -1;
        private int _suppressClickUntil;
        private int _posX;
        private int _posY;
        private bool _testSolid;
        private bool _frozen;
        private float _headTop = 176f;
        private float _headCenterX = 170f;
        private float _lastBubbleBottom;

        internal void TestFreeze()
        {
            StopRendering();
            _frozen = true;
            _walking = false;
            _pendingClickAt = -1;
        }

        internal void TestMoveTo(int x, int y)
        {
            _posX = x;
            _posY = y;
            _walkX = x;
        }

        internal void TestOpenChat()
        {
            OpenChatBar(false);
        }

        internal void TestShowBubble(string text)
        {
            ShowBubble(text, 60000);
        }

        internal string TestLayout()
        {
            return "posX=" + _posX + " posY=" + _posY
                + " headTop=" + _headTop
                + " scale=" + _scale
                + " barHeight=" + (_chatBar == null || _chatBar.IsDisposed ? 0 : _chatBar.Height)
                + " bubbleBottom=" + _lastBubbleBottom;
        }

        internal void TestEnableSolid()
        {
            _testSolid = true;
        }

        internal bool LastRenderOk;
        internal string LastRenderError = string.Empty;

        internal int TestPosX
        {
            get { return _posX; }
        }

        internal int TestPosY
        {
            get { return _posY; }
        }

        internal string TestRender()
        {
            OnFrame();
            _canvas.Save("preview-canvas.png", ImageFormat.Png);
            return "location=" + Left + "," + Top + " visible=" + Visible
                + " handle=" + (Handle != IntPtr.Zero)
                + " render=" + LastRenderOk + " error=" + LastRenderError
                + " alphaPixels=- " + ZOrderInfo();
        }

        private string ZOrderInfo()
        {
            int exStyle = GetWindowLong(Handle, -20);
            StringBuilder aboveTitle = new StringBuilder();
            IntPtr above = GetWindow(Handle, 3);
            if (above != IntPtr.Zero)
            {
                StringBuilder buffer = new StringBuilder(256);
                GetWindowText(above, buffer, buffer.Capacity);
                aboveTitle.Append(buffer);
            }
            return "topmost=" + ((exStyle & 0x8) != 0) + " above=" + aboveTitle;
        }

        public PetForm()
        {
            _config = PetConfig.Load();
            _walking = _config.FreeMove;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;

            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }
            Character.SetRenderScale(_scale);
            _canvas = new Bitmap(
                (int)Math.Round(Character.Width * _scale),
                (int)Math.Round(Character.Height * _scale),
                PixelFormat.Format32bppPArgb);
            ClientSize = new Size(_canvas.Width, _canvas.Height);
            SetStyle(ControlStyles.Opaque, true);

            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            if (_config.PosX >= 0 && _config.PosY >= 0)
            {
                Location = new Point(_config.PosX,
                    _config.PosY - (int)Math.Round(PositionCompensation * _scale));
            }
            else
            {
                Location = new Point(area.Right - Width - 60, area.Bottom - Height + 14);
            }
            _posX = Left;
            _posY = Top;
            _walkX = _posX;

            _menu = new ContextMenuStrip();
            _mouseProc = new LowLevelMouseProc(MouseHookProc);
            _menuWatch = new System.Windows.Forms.Timer();
            _menuWatch.Interval = 15;
            _menuWatch.Tick += delegate { OnMenuWatch(); };
            _menu.Opening += delegate
            {
                _menuOpenedAt = Environment.TickCount;
                _menuWatch.Start();
            };
            _menu.Opened += delegate
            {
                BeginInvoke(new Action(UpdateMenuBounds));
            };
            _menu.Closed += delegate
            {
                _menuWatch.Stop();
                RestoreNoActivate();
            };
            _menu.Items.Add("聊天", null, delegate { OpenChatBar(false); });
            _menu.Items.Add("设置", null, delegate { OpenSettings(); });

            _freeMoveItem = new ToolStripMenuItem("自由移动");
            _freeMoveItem.CheckOnClick = true;
            _freeMoveItem.Checked = _config.FreeMove;
            _freeMoveItem.CheckedChanged += delegate
            {
                _config.FreeMove = _freeMoveItem.Checked;
                try { _config.Save(); } catch (Exception) { }
                if (_freeMoveItem.Checked)
                {
                    _pauseUntil = Environment.TickCount + 400;
                }
                else
                {
                    _walking = false;
                }
            };
            _menu.Items.Add(_freeMoveItem);

            _menu.Items.Add("自定义桌宠", null, delegate { OpenSpriteFolder(); });
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("退出", null, delegate { Close(); });

            timeBeginPeriod(1);
            _mmTimerProc = new TimerProc(OnMultimediaTick);

            MouseDown += OnPetMouseDown;
            MouseMove += OnPetMouseMove;
            MouseUp += OnPetMouseUp;
            MouseDoubleClick += delegate { ToggleChatBar(); };

            Shown += delegate
            {
                ShowBubble("双击我聊天哦～", 3600);
                int now = Environment.TickCount;
                _nextBlink = now + 1500;
                _nextDecision = now + 2500;
                StartRendering();
            };

            FormClosing += delegate
            {
                timeEndPeriod(1);
                UninstallMouseHook();
                StopRendering();
                ReleaseDib();
                if (WindowState == FormWindowState.Normal)
                {
                    _config.PosX = _posX;
                    _config.PosY = _posY + (int)Math.Round(PositionCompensation * _scale);
                    try { _config.Save(); } catch (Exception) { }
                }
            };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WsExLayered | WsExToolWindow | WsExNoActivate;
                return cp;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
        }

        // ---------------- 帧循环 ----------------

        private void OnFrame()
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                int now = Environment.TickCount;
                if (_lastFrameTicks == 0)
                {
                    _lastFrameTicks = now;
                }
                _frameDt = Math.Min(0.08f, Math.Max(0.004f, (now - _lastFrameTicks) / 1000f));
                _lastFrameTicks = now;
                UpdateTimers(now);

                _bobPhase = now / 1000f;

                if (_jumpStart >= 0)
                {
                    float p = (now - _jumpStart) / 430f;
                    if (p >= 1f)
                    {
                        _jumpStart = -1;
                        _jump = 0f;
                    }
                    else
                    {
                        _jump = (float)Math.Sin(p * Math.PI) * 20f;
                    }
                }

                bool blink = now - _blinkStart < 130;
                bool chatOpen = _chatBar != null && !_chatBar.IsDisposed && _chatBar.Visible;

                PetState state;
                bool clickBubbleAlive = _pendingBubbleText != null || _bubble != null;
                if (_dragging && chatOpen)
                {
                    // 拖拽时如果聊天框开着，保持对话形态
                    state = PetState.Talk;
                }
                else if (_dragging)
                {
                    state = PetState.Drag;
                }
                else if (now < _interactUntil
                    || (_clickBubbleHold && clickBubbleAlive))
                {
                    // 单击后保持点击状态，直到头顶气泡完全消失
                    state = PetState.Interact;
                }
                else if (chatOpen)
                {
                    // 只有打开聊天框后才使用对话状态图片；单击只播放点击状态
                    state = PetState.Talk;
                }
                else if (_walking)
                {
                    state = PetState.Walk;
                }
                else
                {
                    state = PetState.Idle;
                }

                PetPose pose = new PetPose();
                pose.State = state;
                pose.Time = _bobPhase;
                pose.Jump = _jump;
                pose.Blink = blink;
                // 朝向：行走时跟随行走方向，停下后保持最后朝向
                if (_walking)
                {
                    SetFacing(_walkDir);
                }
                AnimateFacing(now);
                pose.Facing = _renderFacing;
                pose.InteractPhase = state == PetState.Interact
                    ? Math.Min(1f, Math.Max(0f, (now - _interactStart) / 620f))
                    : 0f;

                PointF head = Character.HeadPoint(pose);
                _headTop = head.Y;
                _headCenterX = head.X;
                ClampPosition();
                pose.BubbleBottom = _headTop - 8f;
                pose.BubbleAlpha = _bubbleAlpha;
                pose.BubbleOffsetY = _bubbleOffsetY;
                _lastBubbleBottom = pose.BubbleBottom;

                PositionChatBar();

                using (Graphics g = Graphics.FromImage(_canvas))
                {
                    g.Clear(Color.Transparent);
                    if (_testSolid)
                    {
                        g.Clear(Color.FromArgb(255, 255, 0, 255));
                    }
                    else
                    {
                        g.ScaleTransform(_scale, _scale);
                        Character.Draw(g, pose, _bubble);
                    }
                }

                PushFrame();
            }
            catch (Exception)
            {
            }
            finally
            {
                watch.Stop();
                _frameCount++;
                _frameMsTotal += watch.Elapsed.TotalMilliseconds;
            }
        }

        private int _frameCount;
        private double _frameMsTotal;
        private int _frameQueued;

        internal string TestFps()
        {
            return "frames=" + _frameCount
                + " avgMs=" + (_frameCount > 0 ? (_frameMsTotal / _frameCount).ToString("F2") : "0");
        }

        private void UpdateTimers(int now)
        {
            if (_frozen)
            {
                return;
            }

            if (now >= _nextBlink)
            {
                _blinkStart = now;
                _nextBlink = now + 2200 + _rng.Next(3200);
            }

            if (_pendingBubbleText != null && now >= _pendingBubbleAt)
            {
                ShowBubble(_pendingBubbleText, _pendingBubbleDuration);
                _pendingBubbleText = null;
            }

            if (_bubble != null)
            {
                if (_bubbleClosing)
                {
                    float t = (now - _bubbleCloseStart) / 320f;
                    if (t >= 1f)
                    {
                        ClearBubble();
                    }
                    else
                    {
                        _bubbleAlpha = 1f - t;
                        _bubbleOffsetY = 16f * t;
                    }
                }
                else if (now >= _bubbleUntil)
                {
                    _bubbleClosing = true;
                    _bubbleCloseStart = now;
                }
                else
                {
                    float appear = Math.Min(1f, (now - _bubbleShownAt) / 120f);
                    _bubbleAlpha = appear;
                    _bubbleOffsetY = 8f * (1f - appear);
                }
            }

            bool chatOpen = _chatBar != null && !_chatBar.IsDisposed && _chatBar.Visible;
            if (chatOpen || _bubble != null)
            {
                _walking = false;
                if (_pauseUntil < now + 300)
                {
                    _pauseUntil = now + 600;
                }
            }

            if (_pendingClickAt >= 0 && now - _pendingClickAt >= 260)
            {
                _pendingClickAt = -1;
                React();
            }

            if (!_dragging)
            {
                if (!_config.FreeMove)
                {
                    _walking = false;
                }
                else if (_walking)
                {
                    float nextX = _walkX + _walkDir * (40f * _frameDt);
                    Rectangle area = Screen.PrimaryScreen.Bounds;
                    float minX;
                    float maxX;
                    GetHorizontalBounds(area, out minX, out maxX);

                    if (nextX < minX)
                    {
                        nextX = minX;
                        _walkDir = 1;
                    }
                    if (nextX > maxX)
                    {
                        nextX = maxX;
                        _walkDir = -1;
                    }
                    _walkX = nextX;
                    _posX = (int)Math.Round(_walkX);

                    if (now >= _nextDecision)
                    {
                        if (_rng.Next(100) < 45)
                        {
                            _walking = false;
                            _pauseUntil = now + 1200 + _rng.Next(2600);
                        }
                        else if (_rng.Next(100) < 30)
                        {
                            _walkDir = -_walkDir;
                        }
                        _nextDecision = now + 1800 + _rng.Next(2600);
                    }
                }
                else if (_config.FreeMove && now >= _pauseUntil)
                {
                    _walking = true;
                }
            }
        }

        /// <summary>把桌宠的可视区域限制在主屏幕桌面范围内。</summary>
        private void ClampPosition()
        {
            Rectangle area = Screen.PrimaryScreen.Bounds;
            float minX;
            float maxX;
            GetHorizontalBounds(area, out minX, out maxX);
            _posX = (int)Math.Round(Math.Max(minX, Math.Min(maxX, (float)_posX)));

            float feet = Character.FeetY(PetState.Idle, _bobPhase);
            float topLimit = area.Top - _headTop * _scale;
            float bottomLimit = area.Bottom - feet * _scale;
            if (bottomLimit < topLimit)
            {
                float middle = (topLimit + bottomLimit) / 2f;
                topLimit = middle;
                bottomLimit = middle;
            }
            _posY = (int)Math.Round(Math.Max(topLimit, Math.Min(bottomLimit, (float)_posY)));
            _walkX = _posX;
        }

        /// <summary>左右两侧留出的空气墙范围（返回窗口 X 的允许区间）。</summary>
        private void GetHorizontalBounds(Rectangle area, out float minX, out float maxX)
        {
            float left;
            float right;
            Character.VisualXRange(PetState.Idle, _bobPhase, _facing, out left, out right);
            float margin = EdgeMargin * _scale;

            minX = area.Left + margin - left * _scale;
            maxX = area.Right - margin - right * _scale;

            if (maxX < minX)
            {
                float mid = (minX + maxX) / 2f;
                minX = mid;
                maxX = mid;
            }
        }

        private void SetFacing(float target)
        {
            if (Math.Abs(target - _facing) < 0.001f)
            {
                return;
            }
            _facing = target;
            _flipFrom = _renderFacing;
            _flipTo = target;
            _flipStart = Environment.TickCount;
        }

        private void AnimateFacing(int now)
        {
            if (_flipStart < 0)
            {
                _renderFacing = _flipTo;
                return;
            }

            float t = (now - _flipStart) / FlipDuration;
            if (t >= 1f)
            {
                _renderFacing = _flipTo;
                _flipStart = -1;
                return;
            }

            // 纸片翻转：先压扁到 0，再展开成另一面
            float eased = t * t * (3f - 2f * t);
            _renderFacing = _flipFrom + (_flipTo - _flipFrom) * eased;
        }

        private string[] GetInteractLines()
        {
            string raw = _config.InteractLines;
            if (!string.IsNullOrEmpty(raw))
            {
                List<string> lines = new List<string>();
                foreach (string part in raw.Split(new char[] { '\n', '\r', '|' },
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    string line = part.Trim();
                    if (line.Length > 0)
                    {
                        lines.Add(line);
                    }
                }
                if (lines.Count > 0)
                {
                    return lines.ToArray();
                }
            }

            return PetConfig.DefaultInteractLines.Split(
                new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private void React()
        {
            ClickSound.Play(_config.ClickSoundPath);
            _clickBubbleHold = true;
            string[] lines = GetInteractLines();
            // 气泡在挤压结束、开始回弹时弹出
            _pendingBubbleText = lines[_rng.Next(lines.Length)];
            _pendingBubbleDuration = 2400;
            _pendingBubbleAt = Environment.TickCount + 220;
            _jumpStart = Environment.TickCount;
            _interactStart = Environment.TickCount;
            _interactUntil = Environment.TickCount + 620;
        }

        private void ShowBubble(string text, int durationMs)
        {
            _bubble = text;
            _bubbleUntil = Environment.TickCount + durationMs;
            _bubbleShownAt = Environment.TickCount;
            _bubbleAlpha = 0f;
            _bubbleOffsetY = 8f;
            _bubbleClosing = false;
        }

        private void ClearBubble()
        {
            _bubble = null;
            _bubbleUntil = 0;
            _bubbleClosing = false;
            _bubbleAlpha = 1f;
            _bubbleOffsetY = 0f;
            _clickBubbleHold = false;
        }

        // ---------------- 鼠标交互 ----------------

        private void OnPetMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragged = false;
                // 开始拖拽时立即结束点击互动状态，回到默认形态
                _clickBubbleHold = false;
                _interactUntil = 0;
                _dragStartScreen = Cursor.Position;
                _dragLastX = Cursor.Position.X;
                _dragFlipAccum = 0f;
                _dragFlipThreshold = Math.Max(24f,
                    Character.VisualWidth(PetState.Idle, _bobPhase) * DragFlipFraction * _scale);
                _dragStartLocation = new Point(_posX, _posY);
                _walking = false;
            }
        }

        private void OnPetMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                Point current = Cursor.Position;
                int dx = current.X - _dragStartScreen.X;
                int dy = current.Y - _dragStartScreen.Y;
                if (Math.Abs(dx) + Math.Abs(dy) > 4)
                {
                    _dragged = true;
                }
                if (_dragged)
                {
                    // 拖动方向与当前朝向相反时，需要累计移动超过阈值才掉头
                    float stepX = current.X - _dragLastX;
                    _dragLastX = current.X;
                    if (stepX > 0)
                    {
                        if (_facing < 0f)
                        {
                            _dragFlipAccum += stepX;
                            if (_dragFlipAccum >= _dragFlipThreshold)
                            {
                                SetFacing(1f);
                                _dragFlipAccum = 0f;
                            }
                        }
                        else
                        {
                            _dragFlipAccum = 0f;
                        }
                    }
                    else if (stepX < 0)
                    {
                        if (_facing > 0f)
                        {
                            _dragFlipAccum += -stepX;
                            if (_dragFlipAccum >= _dragFlipThreshold)
                            {
                                SetFacing(-1f);
                                _dragFlipAccum = 0f;
                            }
                        }
                        else
                        {
                            _dragFlipAccum = 0f;
                        }
                    }

                    _posX = _dragStartLocation.X + dx;
                    _posY = _dragStartLocation.Y + dy;

                    Rectangle area = Screen.PrimaryScreen.Bounds;
                    float minX;
                    float maxX;
                    GetHorizontalBounds(area, out minX, out maxX);
                    _posX = (int)Math.Round(Math.Max(minX, Math.Min(maxX, (float)_posX)));
                    ClampPosition();

                    _walkX = _posX;
                }
            }
        }

        private void OnPetMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                _restoreNoActivate = true;
                try
                {
                    int ex = GetWindowLong(Handle, -20);
                    SetWindowLong(Handle, -20, ex & ~0x08000000);
                }
                catch (Exception)
                {
                }
                SetForegroundWindow(Handle);
                _menu.Show(Cursor.Position);
                return;
            }
            if (e.Button != MouseButtons.Left || !_dragging)
            {
                return;
            }
            _dragging = false;
            if (_dragged)
            {
                _pauseUntil = Environment.TickCount + 800;
                _walking = false;
                try
                {
                    _config.PosX = _posX;
                    _config.PosY = _posY + (int)Math.Round(PositionCompensation * _scale);
                    _config.Save();
                }
                catch (Exception)
                {
                }
            }
            else
            {
                if (Environment.TickCount >= _suppressClickUntil)
                {
                    _pendingClickAt = Environment.TickCount;
                }
            }
        }

        private void OpenChatBar(bool fromDoubleClick)
        {
            if (_chatBar != null && !_chatBar.IsDisposed && _chatBar.Visible)
            {
                _chatBar.Activate();
                return;
            }

            if (fromDoubleClick)
            {
                // 双击打开聊天时先完整播放一次单击互动，等互动气泡消失后再切对话形态
                _suppressClickUntil = Environment.TickCount + 500;
                _pendingClickAt = -1;
                bool clickActive = _clickBubbleHold
                    && (_pendingBubbleText != null || _bubble != null);
                if (!clickActive && Environment.TickCount >= _interactUntil)
                {
                    React();
                }
            }
            else
            {
                _pendingClickAt = -1;
                _pendingBubbleText = null;
                ClearBubble();
            }

            _chatOnLeft = _facing < 0f;
            if (_chatBar == null || _chatBar.IsDisposed)
            {
                _chatBar = new InlineChatForm(_config, SendChat, delegate
                {
                    // 开始打字时清掉回复气泡，给输入法候选框让出位置
                    _pendingBubbleText = null;
                    ClearBubble();
                });
                _chatBar.FormClosed += delegate
                {
                    _pauseUntil = Environment.TickCount + 700;
                    _walking = false;
                };
            }
            PositionChatBar();
            Point target = ComputeChatTarget();
            _chatBar.SetTargetLocation(target);
            _chatBar.SetPetOrigin(PetOrigin());
            _chatBar.ShowSlide(!_chatOnLeft);
            _walking = false;
        }

        private void ToggleChatBar()
        {
            if (_chatBar != null && !_chatBar.IsDisposed && _chatBar.Visible)
            {
                _pendingClickAt = -1;
                _pendingBubbleText = null;
                ClearBubble();
                _chatBar.PlayCloseAnimation();
                return;
            }
            OpenChatBar(true);
        }

        private Point PetOrigin()
        {
            return new Point(
                _posX + (int)Math.Round(_headCenterX * _scale),
                _posY + (int)Math.Round(_headTop * _scale));
        }

        private Point ComputeChatTarget()
        {
            int width = _chatBar.Width;
            int height = _chatBar.Height;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;

            float left;
            float right;
            Character.VisualXRange(PetState.Idle, _bobPhase, _renderFacing, out left, out right);
            int gap = (int)Math.Round(36f * _scale);

            // 默认放在形象右侧；右侧放不下就翻到左侧，左右间距保持一致
            int rightX = _posX + (int)Math.Round(right * _scale) + gap;
            int leftX = _posX + (int)Math.Round(left * _scale) - gap - width;

            // 一旦因为贴边翻到另一侧，就保持在那一侧，直到真的碰到另一侧屏幕边缘
            bool chatOnLeft = _chatOnLeft;
            if (!chatOnLeft)
            {
                if (rightX + width > area.Right - 8)
                {
                    chatOnLeft = true;
                }
            }
            else
            {
                if (leftX < area.Left + 8)
                {
                    chatOnLeft = false;
                }
            }

            int x = chatOnLeft ? leftX : rightX;
            x = Math.Max(area.Left + 8, Math.Min(x, area.Right - width - 8));

            int y = _posY + (int)Math.Round((_headTop + 100f) * _scale) - height / 2;
            y = Math.Max(area.Top + 8, Math.Min(y, area.Bottom - height - 8));
            _chatOnLeft = chatOnLeft;
            _chatBar.SetPetSide(!chatOnLeft);
            return new Point(x, y);
        }

        private void PositionChatBar()
        {
            if (_chatBar == null || _chatBar.IsDisposed || !_chatBar.Visible)
            {
                return;
            }

            _chatBar.SetTargetLocation(ComputeChatTarget());
            _chatBar.SetPetOrigin(PetOrigin());
            _chatBar.StepAnimation(Environment.TickCount);
        }

        private void SendChat(string text)
        {
            if (_waitingReply)
            {
                return;
            }

            if (_config.ApiKey == null || _config.ApiKey.Trim().Length == 0)
            {
                ShowBubble("先右键我 → 设置，填上 API Key 才能聊天呀～", 4200);
                if (_chatBar != null && !_chatBar.IsDisposed)
                {
                    _chatBar.SetBusy(false);
                }
                return;
            }

            _waitingReply = true;
            ShowBubble("……", 60000);
            _history.Add(new ChatTurn("user", text));
            if (_history.Count > 14)
            {
                _history.RemoveRange(0, _history.Count - 14);
            }

            Task<string> task = Task.Factory.StartNew(delegate
            {
                return DeepSeekClient.Ask(_config, _history, text);
            });

            task.ContinueWith(delegate(Task<string> finished)
            {
                _waitingReply = false;
                if (IsDisposed)
                {
                    return;
                }

                if (finished.IsFaulted)
                {
                    string message = finished.Exception.GetBaseException().Message;
                    ShowBubble("咕噜…出错了：" + message, 5600);
                }
                else
                {
                    string answer = finished.Result;
                    _history.Add(new ChatTurn("assistant", answer));
                    if (_history.Count > 14)
                    {
                        _history.RemoveRange(0, _history.Count - 14);
                    }
                    int duration = Math.Min(14000, 2800 + answer.Length * 60);
                    ShowBubble(answer, duration);
                }

                if (_chatBar != null && !_chatBar.IsDisposed)
                {
                    _chatBar.SetBusy(false);
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void OpenSpriteFolder()
        {
            if (_spriteFolder == null || _spriteFolder.IsDisposed)
            {
                _spriteFolder = new SpriteFolderForm(_config, delegate
                {
                    // 切换预设后清空对话历史，并关闭聊天框，避免沿用旧角色的称呼
                    _history.Clear();
                    if (_chatBar != null && !_chatBar.IsDisposed && _chatBar.Visible)
                    {
                        _chatBar.PlayCloseAnimation();
                    }
                    ShowBubble("形象换好啦～", 1800);
                });
            }
            _spriteFolder.Show();
            _spriteFolder.Activate();
        }

        private void OpenSettings()
        {
            if (_settings == null || _settings.IsDisposed)
            {
                _settings = new SettingsForm(_config);
            }
            if (_settings.ShowDialog(this) == DialogResult.OK)
            {
                ShowBubble("设置好啦～", 2000);
            }
        }

        // ---------------- 分层窗口绘制 ----------------

        private void InstallMouseHook()
        {
            try
            {
                if (_mouseHook == IntPtr.Zero)
                {
                    _mouseHook = SetWindowsHookEx(14, _mouseProc, GetModuleHandle(null), 0);
                    if (_mouseHook == IntPtr.Zero)
                    {
                        HookError = Marshal.GetLastWin32Error();
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private void UninstallMouseHook()
        {
            try
            {
                if (_mouseHook != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(_mouseHook);
                    _mouseHook = IntPtr.Zero;
                }
            }
            catch (Exception)
            {
            }
        }

        private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0 && _menu != null && _menu.Visible)
                {
                    HookCalls++;
                    int message = wParam.ToInt32();
                    if (message == 0x0201 || message == 0x0204 || message == 0x0207)
                    {
                        NativePoint point = (NativePoint)Marshal.PtrToStructure(lParam, typeof(NativePoint));
                        if (!_menu.Bounds.Contains(point.X, point.Y))
                        {
                            BeginInvoke(new Action(delegate
                            {
                                if (_menu.Visible)
                                {
                                    _menu.Close();
                                }
                            }));
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        public void TestShowMenu(Point point)
        {
            _menu.Show(point);
        }

        private void UpdateMenuBounds()
        {
            if (_menu != null && _menu.Visible)
            {
                _menuOpenedAt = Environment.TickCount;
            }
        }

        private void RestoreNoActivate()
        {
            if (_restoreNoActivate)
            {
                _restoreNoActivate = false;
                try
                {
                    int ex = GetWindowLong(Handle, -20);
                    SetWindowLong(Handle, -20, ex | 0x08000000);
                }
                catch (Exception)
                {
                }
            }
        }

        private void OnMenuWatch()
        {
            MenuTicks++;
            if (_menu == null || !_menu.Visible)
            {
                _menuWatch.Stop();
                return;
            }
            if (Environment.TickCount - _menuOpenedAt < 200)
            {
                return;
            }

            bool pressed = (GetAsyncKeyState(0x01) & 0x8001) != 0
                || (GetAsyncKeyState(0x02) & 0x8001) != 0
                || (GetAsyncKeyState(0x04) & 0x8001) != 0;
            LastPressed = pressed ? 1 : 0;
            Point cursor = Cursor.Position;
            LastCursor = cursor.X + "," + cursor.Y;
            if (!pressed)
            {
                return;
            }

            if (!_menu.Bounds.Contains(cursor))
            {
                _menu.Close();
            }
        }

        private void StartRendering()
        {
            if (_mmTimerId != 0)
            {
                return;
            }
            _mmTimerId = timeSetEvent(16, 1, _mmTimerProc, IntPtr.Zero, 1);
        }

        private void StopRendering()
        {
            if (_mmTimerId != 0)
            {
                timeKillEvent(_mmTimerId);
                _mmTimerId = 0;
            }
        }

        private void OnMultimediaTick(uint id, uint msg, IntPtr user, IntPtr p1, IntPtr p2)
        {
            if (!IsHandleCreated || IsDisposed)
            {
                return;
            }
            if (Interlocked.CompareExchange(ref _frameQueued, 1, 0) != 0)
            {
                return;
            }
            try
            {
                BeginInvoke(new Action(OnFrameQueued));
            }
            catch (Exception)
            {
                Interlocked.Exchange(ref _frameQueued, 0);
            }
        }

        private void OnFrameQueued()
        {
            try
            {
                OnFrame();
            }
            finally
            {
                Interlocked.Exchange(ref _frameQueued, 0);
            }
        }

        private void PushFrame()
        {
            int width = _canvas.Width;
            int height = _canvas.Height;

            if (_dib == IntPtr.Zero)
            {
                IntPtr screen = GetDC(IntPtr.Zero);
                _memoryDc = CreateCompatibleDC(screen);
                ReleaseDC(IntPtr.Zero, screen);

                BitmapInfo info = new BitmapInfo();
                info.Header.Size = (uint)Marshal.SizeOf(typeof(BitmapInfoHeader));
                info.Header.Width = width;
                info.Header.Height = -height;
                info.Header.Planes = 1;
                info.Header.BitCount = 32;
                info.Header.Compression = 0;

                _dib = CreateDIBSection(_memoryDc, ref info, 0, out _dibBits, IntPtr.Zero, 0);
                if (_dib == IntPtr.Zero)
                {
                    return;
                }
                _oldDib = SelectObject(_memoryDc, _dib);
            }

            BitmapData data = _canvas.LockBits(
                new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int stride = data.Stride;
                int bytes = stride * height;
                if (_frameBuffer == null || _frameBuffer.Length < bytes)
                {
                    _frameBuffer = new byte[bytes];
                }
                Marshal.Copy(data.Scan0, _frameBuffer, 0, bytes);

                if (stride == width * 4)
                {
                    Marshal.Copy(_frameBuffer, 0, _dibBits, width * height * 4);
                }
                else
                {
                    for (int y = 0; y < height; y++)
                    {
                        Marshal.Copy(_frameBuffer, y * stride, _dibBits + y * width * 4, width * 4);
                    }
                }
            }
            finally
            {
                _canvas.UnlockBits(data);
            }

            IntPtr screenDc = GetDC(IntPtr.Zero);
            try
            {
                NativeSize size = new NativeSize();
                size.cx = width;
                size.cy = height;
                NativePoint src = new NativePoint();
                NativePoint dst = new NativePoint();
                dst.X = _posX;
                dst.Y = _posY;
                BlendFunction blend = new BlendFunction();
                blend.BlendOp = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = 1;

                LastRenderOk = UpdateLayeredWindow(
                    Handle, screenDc, ref dst, ref size, _memoryDc, ref src, 0, ref blend, UlwAlpha);
                if (!LastRenderOk)
                {
                    LastRenderError = new System.ComponentModel.Win32Exception(
                        Marshal.GetLastWin32Error()).Message;
                }
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private void ReleaseDib()
        {
            if (_memoryDc != IntPtr.Zero)
            {
                if (_oldDib != IntPtr.Zero)
                {
                    SelectObject(_memoryDc, _oldDib);
                }
                if (_dib != IntPtr.Zero)
                {
                    DeleteObject(_dib);
                }
                DeleteDC(_memoryDc);
            }
            _dib = IntPtr.Zero;
            _memoryDc = IntPtr.Zero;
            _oldDib = IntPtr.Zero;
            _dibBits = IntPtr.Zero;
        }

        // ---------------- Win32 ----------------

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public int cx;
            public int cy;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public uint Size;
            public int Width;
            public int Height;
            public ushort Planes;
            public ushort BitCount;
            public uint Compression;
            public uint SizeImage;
            public int XPelsPerMeter;
            public int YPelsPerMeter;
            public uint ClrUsed;
            public uint ClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public BitmapInfoHeader Header;
            public uint Colors;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateDIBSection(
            IntPtr hdc, ref BitmapInfo pbmi, uint usage, out IntPtr bits, IntPtr section, uint offset);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref NativePoint pptDst, ref NativeSize psize,
            IntPtr hdcSrc, ref NativePoint pptSrc, int crKey, ref BlendFunction pblend, int flags);

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint period);

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(
            int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(
            IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private delegate void TimerProc(uint id, uint msg, IntPtr user, IntPtr p1, IntPtr p2);

        [DllImport("winmm.dll")]
        private static extern uint timeSetEvent(
            uint delay, uint resolution, TimerProc callback, IntPtr user, uint eventType);

        [DllImport("winmm.dll")]
        private static extern uint timeKillEvent(uint id);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}