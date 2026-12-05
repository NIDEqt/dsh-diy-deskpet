using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace DeepSeekPet
{
    internal enum PetState
    {
        Idle,
        Walk,
        Talk,
        Interact,
        Drag
    }

    internal sealed class PetPose
    {
        public PetState State;
        public float Time;
        public float Jump;
        public bool Blink;
        public float Facing = 1f;
        public float BubbleBottom;
        public float InteractPhase;
        public float BubbleAlpha = 1f;
        public float BubbleOffsetY;
    }

    /// <summary>用 GDI+ 绘制的“蓝毛大肥鱼女仆”，带毛绒渐变质感。</summary>
    internal static class Character
    {
        public const int Width = 340;
        public const int Height = 520;

        private const float CX = 170f;
        private const float FloorY = 404f;
        private const float CharacterShift = 0f;
        private const float CharacterAnchorY = 526f;
        private const float CharacterScale = 0.5f;
        private const int BubbleMaxHeight = 280;

        private static readonly Color HairLight = Color.FromArgb(158, 205, 246);
        private static readonly Color HairMid = Color.FromArgb(94, 157, 226);
        private static readonly Color HairDark = Color.FromArgb(44, 96, 165);
        private static readonly Color HairDeep = Color.FromArgb(28, 66, 120);

        private static readonly Color SkinLight = Color.FromArgb(255, 236, 222);
        private static readonly Color SkinDark = Color.FromArgb(240, 197, 168);

        private static readonly Color DressLight = Color.FromArgb(74, 81, 95);
        private static readonly Color DressDark = Color.FromArgb(28, 32, 40);

        private static readonly Color FinLight = Color.FromArgb(150, 199, 245);
        private static readonly Color FinDark = Color.FromArgb(48, 102, 172);

        private static readonly Color Blush = Color.FromArgb(120, 247, 156, 172);

        private static readonly Font BubbleFont = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
        private static readonly Font BubbleSmallFont = new Font("Microsoft YaHei UI", 9f);

        private static float _renderScale = 1f;

        /// <summary>在加载贴图前告诉 Character 当前 DPI 缩放，贴图会一次性缩放到最终显示尺寸。</summary>
        public static void SetRenderScale(float scale)
        {
            _renderScale = Math.Max(0.5f, scale);
        }

        public static void Draw(Graphics g, PetPose pose, string bubble)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            float bob;
            float lean;
            float tail;
            float stretch;
            float squash;
            ComputeAnimation(pose, out bob, out lean, out tail, out stretch, out squash);

            Bitmap sprite = SpriteFor(pose.State, pose.Time);

            GraphicsState state = g.Save();
            g.TranslateTransform(CX, CharacterAnchorY);
            g.ScaleTransform(CharacterScale, CharacterScale);
            g.TranslateTransform(-CX, -CharacterAnchorY);

            DrawShadow(g, pose.Jump, squash);

            g.TranslateTransform(CX, FloorY + bob - pose.Jump);
            g.RotateTransform(lean);
            g.ScaleTransform(pose.Facing * stretch, squash);
            g.TranslateTransform(-CX, -FloorY);

            if (sprite != null)
            {
                DrawSprite(g, sprite);
            }
            else
            {
                DrawTail(g, tail);
                DrawDress(g);
                DrawArms(g);
                DrawNeck(g);
                DrawHairBack(g);
                DrawFinEars(g);
                DrawFace(g);
                DrawBangs(g, pose);
                DrawHeaddress(g);
                DrawFeatures(g, pose);
            }

            g.Restore(state);

            if (bubble != null && bubble.Length > 0 && pose.BubbleAlpha > 0.01f)
            {
                PointF head = HeadPoint(pose);
                float bottom = pose.BubbleBottom > 0f ? pose.BubbleBottom : head.Y - 8f;
                DrawBubble(g, bubble, bottom, head.X, pose.BubbleAlpha, pose.BubbleOffsetY);
            }
        }

        private static void ComputeAnimation(
            PetPose pose, out float bob, out float lean, out float tail,
            out float stretch, out float squash)
        {
            float t = pose.Time;
            bob = 0f;
            lean = 0f;
            tail = 0f;
            stretch = 1f;
            squash = 1f;

            switch (pose.State)
            {
                case PetState.Walk:
                    bob = (float)Math.Sin(t * 8.5f) * 3.2f;
                    lean = (float)Math.Sin(t * 8.5f) * 3.2f;
                    tail = (float)Math.Sin(t * 8.5f) * 6f;
                    stretch = 1f + (float)Math.Abs(Math.Sin(t * 8.5f)) * 0.012f;
                    break;
                case PetState.Talk:
                    bob = (float)Math.Sin(t * 4.2f) * 2.2f;
                    tail = (float)Math.Sin(t * 2.4f) * 5f;
                    break;
                case PetState.Interact:
                    // 用点击后的相对进度驱动挤压，保证和气泡弹出时机同步
                    float phase = Math.Min(1f, Math.Max(0f, pose.InteractPhase) / 0.55f);
                    float k = (float)Math.Sin(phase * Math.PI);
                    squash = 1f - k * 0.07f;
                    stretch = 1f + k * 0.05f;
                    tail = (float)Math.Sin(t * 12f) * 10f;
                    break;
                case PetState.Drag:
                    lean = (float)Math.Sin(t * 9f) * 2f;
                    tail = (float)Math.Sin(t * 9f) * 4f;
                    stretch = 1.02f;
                    break;
                default:
                    bob = (float)Math.Sin(t * 2.1f) * 2.4f;
                    stretch = 1f + (float)Math.Sin(t * 2.1f) * 0.012f;
                    tail = (float)Math.Sin(t * 1.6f) * 7f;
                    break;
            }
        }

        /// <summary>角色在画布中的可视左右边界（按图片不透明像素计算，含朝向镜像）。</summary>
        public static void VisualXRange(PetState state, float time, float facing, out float left, out float right)
        {
            Bitmap sprite = SpriteFor(state, time);
            if (sprite == null)
            {
                left = Width / 2f - 42.5f;
                right = Width / 2f + 42.5f;
                return;
            }

            float maxWidth = Width - 20f;
            float maxHeight = FloorY - 62f;
            float fit = Math.Min(maxWidth / sprite.Width, maxHeight / sprite.Height);
            float drawnWidth = sprite.Width * fit;
            float x0 = CX - drawnWidth / 2f;

            float[] fractions = VisibleFractions(sprite);
            float l = x0 + fractions[0] * drawnWidth;
            float r = x0 + fractions[1] * drawnWidth;

            // 画布坐标：横向绕 CX 缩放，并叠加当前朝向（含翻转动画中的中间值）
            l = CX + (l - CX) * CharacterScale * facing;
            r = CX + (r - CX) * CharacterScale * facing;
            if (l > r)
            {
                float swap = l;
                l = r;
                r = swap;
            }

            left = l;
            right = r;
        }

        private static readonly System.Collections.Generic.Dictionary<Bitmap, float[]> VisibleFractionCache =
            new System.Collections.Generic.Dictionary<Bitmap, float[]>();

        /// <summary>图片不透明区域的边界比例（left, right, top, bottom）。</summary>
        private static float[] VisibleFractions(Bitmap sprite)
        {
            float[] cached;
            if (VisibleFractionCache.TryGetValue(sprite, out cached))
            {
                return cached;
            }

            float leftFraction = 0f;
            float rightFraction = 1f;
            float topFraction = 0f;
            float bottomFraction = 1f;

            try
            {
                int width = sprite.Width;
                int height = sprite.Height;
                BitmapData data = sprite.LockBits(
                    new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                byte[] buffer = new byte[stride * height];
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);
                sprite.UnlockBits(data);

                int minX = width;
                int maxX = -1;
                int minY = height;
                int maxY = -1;
                for (int y = 0; y < height; y++)
                {
                    int row = y * stride;
                    for (int x = 0; x < width; x++)
                    {
                        if (buffer[row + x * 4 + 3] > 8)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }

                if (maxX >= 0)
                {
                    leftFraction = minX / (float)width;
                    rightFraction = (maxX + 1) / (float)width;
                    topFraction = minY / (float)height;
                    bottomFraction = (maxY + 1) / (float)height;
                }
            }
            catch (Exception)
            {
            }

            float[] result = new float[] { leftFraction, rightFraction, topFraction, bottomFraction };
            VisibleFractionCache[sprite] = result;
            return result;
        }

        /// <summary>角色脚底在画布中的 Y 坐标（用于垂直方向的边界限制）。</summary>
        public static float FeetY(PetState state, float time)
        {
            return CharacterAnchorY + (FloorY - CharacterAnchorY) * CharacterScale;
        }

        /// <summary>角色在画布中的可视宽度（用于拖动转向阈值等）。</summary>
        public static float VisualWidth(PetState state, float time)
        {
            Bitmap sprite = SpriteFor(state, time);
            if (sprite == null)
            {
                return 85f;
            }
            float maxWidth = Width - 20f;
            float maxHeight = FloorY - 62f;
            float fit = Math.Min(maxWidth / sprite.Width, maxHeight / sprite.Height);
            return sprite.Width * fit * CharacterScale;
        }

        /// <summary>头部中心点在画布中的位置（含待机/跳跃/挤压等动画，用于气泡和输入条定位）。</summary>
        public static PointF HeadPoint(PetPose pose)
        {
            Bitmap sprite = SpriteFor(pose.State, pose.Time);

            float localX = CX;
            float localTop = 112f;
            if (sprite != null)
            {
                float maxWidth = Width - 20f;
                float maxHeight = FloorY - 62f;
                float fit = Math.Min(maxWidth / sprite.Width, maxHeight / sprite.Height);
                float width = sprite.Width * fit;
                float height = sprite.Height * fit;
                localX = CX - width / 2f + HeadFraction(sprite) * width;
                localTop = FloorY + 2f - height;
            }

            // 第一段：整体缩放（横向绕 CX，纵向绕 CharacterAnchorY）
            float x = CX + (localX - CX) * CharacterScale;
            float y = CharacterAnchorY + (localTop - CharacterAnchorY) * CharacterScale;

            // 第二段：上下浮动、旋转、挤压
            float bob;
            float lean;
            float tail;
            float stretch;
            float squash;
            ComputeAnimation(pose, out bob, out lean, out tail, out stretch, out squash);

            float originY = FloorY + bob - pose.Jump;
            float dx = x - CX;
            float dy = y - originY;
            double radians = lean * Math.PI / 180.0;
            float rx = (float)(dx * Math.Cos(radians) - dy * Math.Sin(radians));
            float ry = (float)(dx * Math.Sin(radians) + dy * Math.Cos(radians));
            rx *= pose.Facing * stretch;
            ry *= squash;

            return new PointF(rx + CX, ry + originY);
        }

        private static readonly System.Collections.Generic.Dictionary<Bitmap, float> HeadFractions =
            new System.Collections.Generic.Dictionary<Bitmap, float>();

        /// <summary>估算图片中“头部”的水平中心比例（取不透明区域顶部 25% 的平均 X）。</summary>
        private static float HeadFraction(Bitmap sprite)
        {
            float fraction;
            if (HeadFractions.TryGetValue(sprite, out fraction))
            {
                return fraction;
            }

            fraction = 0.5f;
            try
            {
                int top = sprite.Height;
                int bottom = -1;
                int step = 2;
                for (int y = 0; y < sprite.Height; y += step)
                {
                    bool rowHasPixel = false;
                    for (int x = 0; x < sprite.Width; x += step)
                    {
                        if (sprite.GetPixel(x, y).A > 32)
                        {
                            rowHasPixel = true;
                            break;
                        }
                    }
                    if (rowHasPixel)
                    {
                        if (top == sprite.Height)
                        {
                            top = y;
                        }
                        bottom = y;
                    }
                }

                if (bottom > top)
                {
                    int band = Math.Max(4, (bottom - top) / 4);
                    long sum = 0;
                    int count = 0;
                    for (int y = top; y <= top + band && y < sprite.Height; y += step)
                    {
                        for (int x = 0; x < sprite.Width; x += step)
                        {
                            if (sprite.GetPixel(x, y).A > 32)
                            {
                                sum += x;
                                count++;
                            }
                        }
                    }
                    if (count > 0)
                    {
                        fraction = (sum / (float)count) / sprite.Width;
                    }
                }
            }
            catch (Exception)
            {
            }

            HeadFractions[sprite] = fraction;
            return fraction;
        }

        // ---------------- 自定义图片 / 序列帧 / GIF ----------------

        private sealed class SpriteClip
        {
            public readonly System.Collections.Generic.List<Bitmap> Frames =
                new System.Collections.Generic.List<Bitmap>();
            public readonly System.Collections.Generic.List<int> Delays =
                new System.Collections.Generic.List<int>();

            public void Add(Bitmap frame, int delayMs)
            {
                Frames.Add(frame);
                Delays.Add(Math.Max(20, delayMs));
            }

            public Bitmap Pick(float seconds)
            {
                if (Frames.Count == 0)
                {
                    return null;
                }
                if (Frames.Count == 1)
                {
                    return Frames[0];
                }

                int total = 0;
                for (int i = 0; i < Delays.Count; i++)
                {
                    total += Delays[i];
                }
                if (total <= 0)
                {
                    return Frames[0];
                }

                float ms = (seconds * 1000f) % total;
                int acc = 0;
                for (int i = 0; i < Frames.Count; i++)
                {
                    acc += Delays[i];
                    if (ms < acc)
                    {
                        return Frames[i];
                    }
                }
                return Frames[Frames.Count - 1];
            }
        }

        private static readonly System.Collections.Generic.Dictionary<PetState, SpriteClip> StateClips =
            new System.Collections.Generic.Dictionary<PetState, SpriteClip>();
        private static SpriteClip _defaultClip;
        private static bool _spritesLoaded;

        /// <summary>切换自定义形象后清空贴图缓存，下一次绘制会重新读取 char.png。</summary>
        public static void ResetSprites()
        {
            _spritesLoaded = false;
            _defaultClip = null;
            StateClips.Clear();
            HeadFractions.Clear();
            VisibleFractionCache.Clear();
            SquashCache.Clear();
            StretchCache.Clear();
        }

        /// <summary>
        /// 支持按状态导入静态图、GIF 或 PNG 序列：
        ///   char.png / char.gif                通用形象（兜底）
        ///   char-idle.png / .gif               待机
        ///   char-walk.png / .gif               行走
        ///   char-walk-1.png、-2 ...            行走 PNG 序列（最多 16 帧）
        ///   char-talk.png / .gif               对话
        ///   char-interact.png / .gif           交互
        ///   char-drag.png / .gif               拖拽
        /// 状态图缺省时用 char.png / char.gif 顶上；都没有则用代码绘制。
        /// </summary>
        private static void EnsureSprites()
        {
            if (_spritesLoaded)
            {
                return;
            }
            _spritesLoaded = true;

            try
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                _defaultClip = LoadClip(System.IO.Path.Combine(dir, "char.gif"))
                    ?? LoadClip(System.IO.Path.Combine(dir, "char.png"));

                PetState[] states = new PetState[]
                {
                    PetState.Idle, PetState.Walk, PetState.Talk, PetState.Interact, PetState.Drag
                };
                foreach (PetState state in states)
                {
                    string baseName = "char-" + StateName(state);

                    SpriteClip clip = LoadSequence(dir, baseName);
                    if (clip == null)
                    {
                        clip = LoadClip(System.IO.Path.Combine(dir, baseName + ".gif"))
                            ?? LoadClip(System.IO.Path.Combine(dir, baseName + ".png"));
                    }

                    if (clip != null)
                    {
                        StateClips[state] = clip;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static SpriteClip LoadSequence(string dir, string baseName)
        {
            SpriteClip clip = new SpriteClip();
            for (int i = 1; i <= 16; i++)
            {
                string png = System.IO.Path.Combine(dir, baseName + "-" + i + ".png");
                string gif = System.IO.Path.Combine(dir, baseName + "-" + i + ".gif");
                SpriteClip frameClip = LoadClip(png) ?? LoadClip(gif);
                if (frameClip == null)
                {
                    break;
                }
                for (int f = 0; f < frameClip.Frames.Count; f++)
                {
                    clip.Add(frameClip.Frames[f], frameClip.Delays[f]);
                }
            }
            return clip.Frames.Count > 0 ? clip : null;
        }

        private static SpriteClip LoadClip(string path)
        {
            try
            {
                if (!System.IO.File.Exists(path))
                {
                    return null;
                }

                if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
                {
                    return LoadGifClip(path);
                }

                Bitmap image = LoadImage(path);
                if (image == null)
                {
                    return null;
                }
                SpriteClip clip = new SpriteClip();
                clip.Add(image, 110);
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static SpriteClip LoadGifClip(string path)
        {
            using (Image gif = Image.FromFile(path))
            {
                if (gif.FrameDimensionsList.Length == 0)
                {
                    return null;
                }

                FrameDimension dimension = new FrameDimension(gif.FrameDimensionsList[0]);
                int count = gif.GetFrameCount(dimension);
                if (count <= 1)
                {
                    Bitmap single = new Bitmap(gif);
                    SpriteClip one = new SpriteClip();
                    one.Add(single, 110);
                    return one;
                }

                // 控制内存：过大的 GIF 先按最大 640px 缩放
                float scale = Math.Min(1f, 512f / gif.Width);
                int width = Math.Max(1, (int)(gif.Width * scale));
                int height = Math.Max(1, (int)(gif.Height * scale));

                SpriteClip clip = new SpriteClip();
                for (int i = 0; i < count && i < 60; i++)
                {
                    gif.SelectActiveFrame(dimension, i);
                    Bitmap frame = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(frame))
                    {
                        g.Clear(Color.Transparent);
                        g.DrawImage(gif, 0, 0, width, height);
                    }
                    frame.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    Bitmap scaledFrame = PreScaleForDisplay(frame);
                    if (!ReferenceEquals(scaledFrame, frame))
                    {
                        frame.Dispose();
                    }
                    clip.Add(scaledFrame, GetGifDelay(gif, i));
                }
                return clip;
            }
        }

        private static int GetGifDelay(Image gif, int index)
        {
            try
            {
                PropertyItem item = gif.GetPropertyItem(0x5100);
                if (item != null && item.Value != null && item.Value.Length >= (index + 1) * 4)
                {
                    int delay = BitConverter.ToInt32(item.Value, index * 4) * 10;
                    if (delay < 30)
                    {
                        delay = 100;
                    }
                    return Math.Min(delay, 800);
                }
            }
            catch (Exception)
            {
            }
            return 110;
        }

        private static string StateName(PetState state)
        {
            switch (state)
            {
                case PetState.Walk:
                    return "walk";
                case PetState.Talk:
                    return "talk";
                case PetState.Interact:
                    return "interact";
                case PetState.Drag:
                    return "drag";
                default:
                    return "idle";
            }
        }

        private static Bitmap LoadImage(string path)
        {
            try
            {
                if (!System.IO.File.Exists(path))
                {
                    return null;
                }
                using (Bitmap source = new Bitmap(path))
                {
                    Bitmap copy = new Bitmap(source);
                    // 当前素材需要水平镜像后才是正确朝向
                    copy.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    Bitmap scaled = PreScaleForDisplay(copy);
                    if (!ReferenceEquals(scaled, copy))
                    {
                        copy.Dispose();
                    }
                    return scaled;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>把贴图一次性缩放到最终显示尺寸（物理像素），之后每帧 1:1 绘制。</summary>
        private static Bitmap PreScaleForDisplay(Bitmap source)
        {
            try
            {
                float aspect = source.Width / (float)source.Height;
                float logicalWidth = Math.Min(Width - 20f, (FloorY - 62f) * aspect);
                int targetWidth = Math.Max(1, (int)Math.Round(logicalWidth * CharacterScale * _renderScale));
                int targetHeight = Math.Max(1, (int)Math.Round(targetWidth / aspect));

                if (targetWidth >= source.Width || targetHeight >= source.Height)
                {
                    return source;
                }

                Bitmap scaled = new Bitmap(targetWidth, targetHeight, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.Clear(Color.Transparent);
                    g.DrawImage(source, 0, 0, targetWidth, targetHeight);
                }
                return scaled;
            }
            catch (Exception)
            {
                return source;
            }
        }

        private static readonly System.Collections.Generic.Dictionary<Bitmap, Bitmap> SquashCache =
            new System.Collections.Generic.Dictionary<Bitmap, Bitmap>();
        private static readonly System.Collections.Generic.Dictionary<Bitmap, Bitmap> StretchCache =
            new System.Collections.Generic.Dictionary<Bitmap, Bitmap>();

        /// <summary>预渲染挤压/回弹帧，绘制时仍是 1:1，不会发虚。</summary>
        private static Bitmap GetVariant(Bitmap source, bool squash)
        {
            System.Collections.Generic.Dictionary<Bitmap, Bitmap> cache = squash ? SquashCache : StretchCache;
            Bitmap cached;
            if (cache.TryGetValue(source, out cached))
            {
                return cached;
            }

            Bitmap variant = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            try
            {
                using (Graphics g = Graphics.FromImage(variant))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.Clear(Color.Transparent);

                    float scaleX = squash ? 1.06f : 0.97f;
                    float scaleY = squash ? 0.92f : 1.05f;
                    float width = source.Width * scaleX;
                    float height = source.Height * scaleY;
                    // 底部对齐，看起来像踩在地上压扁/回弹
                    g.DrawImage(source, new RectangleF(
                        (source.Width - width) / 2f, source.Height - height, width, height));
                }
            }
            catch (Exception)
            {
                return source;
            }

            cache[source] = variant;
            return variant;
        }

        private static Bitmap SpriteFor(PetState state, float time)
        {
            EnsureSprites();
            SpriteClip clip;
            if (StateClips.TryGetValue(state, out clip))
            {
                return clip.Pick(time);
            }
            return _defaultClip == null ? null : _defaultClip.Pick(time);
        }

        private static void DrawSprite(Graphics g, Bitmap sprite)
        {
            float maxWidth = Character.Width - 20f;
            float maxHeight = FloorY - 62f;
            float scale = Math.Min(maxWidth / sprite.Width, maxHeight / sprite.Height);
            float width = sprite.Width * scale;
            float height = sprite.Height * scale;
            float x = CX - width / 2f;
            float y = FloorY + 2f - height;
            g.DrawImage(sprite, x, y, width, height);
        }

        // ---------------- 身体各部件 ----------------

        private static void DrawShadow(Graphics g, float jump, float squash)
        {
            float scale = (1f - Math.Min(0.35f, jump / 90f)) * (0.86f + 0.14f * squash);
            RectangleF rect = new RectangleF(
                CX - 90f * scale, FloorY + CharacterShift - 16f, 180f * scale, 32f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(rect);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Color.FromArgb(70, 24, 40, 66);
                    brush.SurroundColors = new Color[] { Color.FromArgb(0, 24, 40, 66) };
                    g.FillPath(brush, path);
                }
            }
        }

        private static void DrawTail(Graphics g, float tailAngle)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(CX, 392f);
            g.RotateTransform(tailAngle);
            g.TranslateTransform(-CX, -392f);

            // 胖胖的鱼尾巴
            RectangleF tailRect = new RectangleF(CX - 80f, 300f, 160f, 104f);
            using (GraphicsPath tail = new GraphicsPath())
            {
                tail.AddEllipse(tailRect);
                FillGradient(g, tail, FinLight, FinDark, new PointF(CX - 18f, 332f));
                using (Pen pen = new Pen(Color.FromArgb(60, 20, 52, 96), 2f))
                {
                    g.DrawPath(pen, tail);
                }
            }

            // 尾鳍：画在尾巴前方底部，向两侧展开
            using (GraphicsPath leftFluke = FlukePath(-1))
            using (GraphicsPath rightFluke = FlukePath(1))
            {
                FillGradient(g, leftFluke, FinLight, FinDark, new PointF(CX - 44f, 404f));
                FillGradient(g, rightFluke, FinLight, FinDark, new PointF(CX + 44f, 404f));
                using (Pen pen = new Pen(Color.FromArgb(70, 20, 52, 96), 2f))
                {
                    g.DrawPath(pen, leftFluke);
                    g.DrawPath(pen, rightFluke);
                }
            }

            // 尾部高光与鳞片纹理
            using (SolidBrush shine = new SolidBrush(Color.FromArgb(80, 255, 255, 255)))
            {
                g.FillEllipse(shine, CX - 46f, 318f, 54f, 26f);
            }
            using (Pen scale = new Pen(Color.FromArgb(30, 255, 255, 255), 1.6f))
            {
                for (int i = 0; i < 3; i++)
                {
                    g.DrawArc(scale, CX - 56f + i * 28f, 340f + i * 5f, 62f, 32f, 200f, 140f);
                }
            }

            g.Restore(state);
        }

        private static GraphicsPath FlukePath(int side)
        {
            GraphicsPath path = new GraphicsPath();
            if (side < 0)
            {
                path.AddBezier(CX - 4f, 386f, CX - 44f, 390f, CX - 84f, 398f, CX - 88f, 412f);
                path.AddBezier(CX - 88f, 412f, CX - 70f, 422f, CX - 26f, 414f, CX - 2f, 396f);
            }
            else
            {
                path.AddBezier(CX + 4f, 386f, CX + 44f, 390f, CX + 84f, 398f, CX + 88f, 412f);
                path.AddBezier(CX + 88f, 412f, CX + 70f, 422f, CX + 26f, 414f, CX + 2f, 396f);
            }
            path.CloseFigure();
            return path;
        }

        private static void DrawDress(Graphics g)
        {
            // 裙摆
            using (GraphicsPath skirt = new GraphicsPath())
            {
                skirt.AddBezier(120f, 292f, 108f, 322f, 96f, 340f, 94f, 354f);
                skirt.AddBezier(94f, 354f, 118f, 362f, 222f, 362f, 246f, 354f);
                skirt.AddBezier(246f, 354f, 244f, 340f, 232f, 322f, 220f, 292f);
                skirt.CloseFigure();
                FillGradient(g, skirt, DressLight, DressDark, new PointF(150f, 310f));
                using (Pen pen = new Pen(Color.FromArgb(90, 10, 14, 20), 2f))
                {
                    g.DrawPath(pen, skirt);
                }
            }

            // 裙摆白色蕾丝边
            using (Pen lace = new Pen(Color.White, 7f))
            {
                lace.StartCap = LineCap.Round;
                lace.EndCap = LineCap.Round;
                using (GraphicsPath hem = new GraphicsPath())
                {
                    hem.AddBezier(96f, 352f, 120f, 360f, 220f, 360f, 244f, 352f);
                    g.DrawPath(lace, hem);
                }
            }
            using (SolidBrush scallop = new SolidBrush(Color.White))
            {
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f;
                    float x = 100f + t * 140f;
                    float y = 354f + (float)Math.Sin(t * Math.PI) * 5f;
                    g.FillEllipse(scallop, x - 7f, y - 4f, 14f, 11f);
                }
            }

            // 上身
            using (GraphicsPath bodice = new GraphicsPath())
            {
                bodice.AddBezier(132f, 250f, 124f, 268f, 122f, 286f, 124f, 298f);
                bodice.AddLine(124f, 298f, 216f, 298f);
                bodice.AddBezier(216f, 298f, 218f, 286f, 216f, 268f, 208f, 250f);
                bodice.CloseFigure();
                FillGradient(g, bodice, DressLight, DressDark, new PointF(150f, 268f));
                using (Pen pen = new Pen(Color.FromArgb(90, 10, 14, 20), 2f))
                {
                    g.DrawPath(pen, bodice);
                }
            }

            // 头部投在肩上的阴影
            using (LinearGradientBrush headShade = new LinearGradientBrush(
                new RectangleF(CX - 60f, 246f, 120f, 34f),
                Color.FromArgb(70, 8, 12, 18), Color.FromArgb(0, 8, 12, 18),
                LinearGradientMode.Vertical))
            {
                g.FillEllipse(headShade, CX - 60f, 246f, 120f, 34f);
            }

            // 围裙
            using (GraphicsPath apron = new GraphicsPath())
            {
                apron.AddBezier(146f, 258f, 136f, 282f, 134f, 308f, 140f, 330f);
                apron.AddBezier(140f, 330f, 158f, 336f, 182f, 336f, 200f, 330f);
                apron.AddBezier(200f, 330f, 206f, 308f, 204f, 282f, 194f, 258f);
                apron.CloseFigure();
                FillGradient(g, apron, Color.White, Color.FromArgb(220, 228, 240), new PointF(164f, 276f));
                using (Pen pen = new Pen(Color.FromArgb(80, 150, 165, 190), 1.6f))
                {
                    g.DrawPath(pen, apron);
                }
            }

            // 围裙小蝴蝶结
            using (SolidBrush bow = new SolidBrush(Color.FromArgb(34, 38, 46)))
            {
                g.FillEllipse(bow, 162f, 262f, 16f, 12f);
                g.FillPolygon(bow, new PointF[]
                {
                    new PointF(168f, 268f), new PointF(154f, 262f), new PointF(155f, 274f)
                });
                g.FillPolygon(bow, new PointF[]
                {
                    new PointF(172f, 268f), new PointF(186f, 262f), new PointF(185f, 274f)
                });
            }

            // 领口白边
            using (SolidBrush collar = new SolidBrush(Color.White))
            {
                g.FillEllipse(collar, 138f, 246f, 30f, 14f);
                g.FillEllipse(collar, 172f, 246f, 30f, 14f);
            }
        }

        private static void DrawArms(Graphics g)
        {
            DrawArm(g, false);
            DrawArm(g, true);
        }

        private static void DrawArm(Graphics g, bool right)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(right ? 224f : 116f, 292f);
            g.RotateTransform(right ? -14f : 14f);

            using (GraphicsPath sleeve = new GraphicsPath())
            {
                sleeve.AddEllipse(-2f, -4f, 26f, 40f);
                FillGradient(g, sleeve, DressLight, DressDark, new PointF(8f, 6f));
            }
            using (SolidBrush cuff = new SolidBrush(Color.White))
            {
                g.FillEllipse(cuff, 0f, 26f, 22f, 14f);
            }
            using (GraphicsPath hand = new GraphicsPath())
            {
                hand.AddEllipse(2f, 31f, 19f, 19f);
                FillGradient(g, hand, SkinLight, SkinDark, new PointF(8f, 37f));
            }

            g.Restore(state);
        }

        private static void DrawNeck(Graphics g)
        {
            using (SolidBrush skin = new SolidBrush(Color.FromArgb(246, 210, 186)))
            {
                g.FillRectangle(skin, 158f, 236f, 24f, 22f);
            }
        }

        private static void DrawHairBack(Graphics g)
        {
            RectangleF back = new RectangleF(CX - 82f, 112f, 164f, 158f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(back);
                FillGradient(g, path, HairMid, HairDeep, new PointF(CX - 22f, 140f));
            }

            // 两侧发束
            DrawPlushShape(g, LockPath(-1), HairMid, HairDark, new PointF(104f, 200f));
            DrawPlushShape(g, LockPath(1), HairMid, HairDark, new PointF(236f, 200f));

            // 头发高光
            using (SolidBrush shine = new SolidBrush(Color.FromArgb(42, 255, 255, 255)))
            {
                g.FillEllipse(shine, CX - 66f, 122f, 60f, 36f);
            }
        }

        private static GraphicsPath LockPath(int side)
        {
            GraphicsPath path = new GraphicsPath();
            float x = CX + side * 62f;
            path.AddBezier(x, 150f, x + side * 18f, 160f, x + side * 22f, 206f, x + side * 8f, 246f);
            path.AddBezier(x + side * 8f, 246f, x + side * 2f, 258f, x - side * 12f, 256f, x - side * 16f, 244f);
            path.AddBezier(x - side * 16f, 244f, x - side * 12f, 208f, x - side * 12f, 176f, x - side * 6f, 150f);
            path.CloseFigure();
            return path;
        }

        private static void DrawFinEars(Graphics g)
        {
            DrawFin(g, false);
            DrawFin(g, true);
        }

        private static void DrawFin(Graphics g, bool right)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(right ? 234f : 106f, 196f);
            g.RotateTransform(right ? 38f : -38f);

            GraphicsPath fin = new GraphicsPath();
            fin.AddBezier(0f, 0f, 22f, -18f, 46f, -14f, 52f, 2f);
            fin.AddBezier(52f, 2f, 40f, 12f, 16f, 14f, 0f, 0f);
            fin.CloseFigure();

            FillGradient(g, fin, FinLight, FinDark, new PointF(20f, -4f));
            using (Pen pen = new Pen(Color.FromArgb(60, 24, 60, 104), 1.8f))
            {
                g.DrawPath(pen, fin);
            }
            using (Pen line = new Pen(Color.FromArgb(55, 255, 255, 255), 1.4f))
            {
                g.DrawBezier(line, 8f, 1f, 20f, -6f, 34f, -6f, 44f, 1f);
            }
            g.Restore(state);
        }

        private static void DrawFace(Graphics g)
        {
            RectangleF face = new RectangleF(CX - 61f, 136f, 122f, 116f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(face);
                FillGradient(g, path, SkinLight, SkinDark, new PointF(CX - 16f, 160f));
                using (Pen pen = new Pen(Color.FromArgb(50, 214, 160, 130), 1.6f))
                {
                    g.DrawPath(pen, path);
                }
            }

            // 刘海投在脸上的柔和阴影
            using (LinearGradientBrush shade = new LinearGradientBrush(
                new RectangleF(CX - 62f, 136f, 124f, 46f),
                Color.FromArgb(48, 96, 64, 44), Color.FromArgb(0, 96, 64, 44),
                LinearGradientMode.Vertical))
            {
                g.FillEllipse(shade, CX - 61f, 136f, 122f, 46f);
            }
        }

        private static void DrawBangs(Graphics g, PetPose pose)
        {
            GraphicsPath bangs = new GraphicsPath();
            bangs.AddBezier(106f, 196f, 104f, 152f, 128f, 122f, 170f, 120f);
            bangs.AddBezier(170f, 120f, 212f, 122f, 236f, 152f, 234f, 196f);
            bangs.AddBezier(234f, 196f, 224f, 172f, 220f, 190f, 210f, 178f);
            bangs.AddBezier(210f, 178f, 200f, 196f, 190f, 174f, 180f, 186f);
            bangs.AddBezier(180f, 186f, 170f, 200f, 160f, 176f, 150f, 184f);
            bangs.AddBezier(150f, 184f, 140f, 198f, 128f, 174f, 118f, 186f);
            bangs.AddBezier(118f, 186f, 112f, 192f, 108f, 194f, 106f, 196f);
            bangs.CloseFigure();

            FillGradient(g, bangs, HairLight, HairDark, new PointF(CX - 20f, 140f));
            using (Pen pen = new Pen(Color.FromArgb(70, 26, 70, 130), 1.8f))
            {
                g.DrawPath(pen, bangs);
            }

            // 发丝高光
            using (Pen strand = new Pen(Color.FromArgb(90, 226, 243, 255), 2.2f))
            {
                strand.StartCap = LineCap.Round;
                strand.EndCap = LineCap.Round;
                g.DrawBezier(strand, 132f, 160f, 142f, 138f, 164f, 130f, 186f, 132f);
                g.DrawBezier(strand, 150f, 166f, 158f, 148f, 172f, 142f, 190f, 144f);
            }

            DrawFuzz(g, new RectangleF(CX - 66f, 118f, 132f, 84f), HairLight, 46, 0.35f);

            // 呆毛
            using (Pen pen = new Pen(Color.FromArgb(110, 40, 88, 150), 5.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawBezier(pen, 170f, 134f, 174f, 114f, 188f, 108f, 193f, 119f);
            }
            using (Pen pen = new Pen(HairLight, 3f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawBezier(pen, 170f, 134f, 174f, 114f, 188f, 108f, 193f, 119f);
            }
        }

        private static void DrawHeaddress(Graphics g)
        {
            GraphicsPath band = new GraphicsPath();
            band.AddBezier(108f, 158f, 120f, 128f, 220f, 128f, 232f, 158f);
            band.AddBezier(232f, 158f, 220f, 150f, 120f, 150f, 108f, 158f);
            band.CloseFigure();

            using (SolidBrush white = new SolidBrush(Color.White))
            {
                g.FillPath(white, band);
            }
            using (Pen pen = new Pen(Color.FromArgb(70, 150, 170, 200), 1.4f))
            {
                g.DrawPath(pen, band);
            }
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                for (int i = 0; i < 7; i++)
                {
                    float t = i / 6f;
                    float x = 112f + t * 116f;
                    float y = 136f + (float)Math.Sin(t * Math.PI) * 10f;
                    g.FillEllipse(white, x - 8f, y, 16f, 12f);
                }
            }

            // 小蝴蝶结
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(34, 38, 46)))
            {
                g.FillEllipse(dark, 158f, 130f, 24f, 8f);
                g.FillPolygon(dark, new PointF[]
                {
                    new PointF(166f, 134f), new PointF(150f, 126f), new PointF(152f, 142f)
                });
                g.FillPolygon(dark, new PointF[]
                {
                    new PointF(174f, 134f), new PointF(190f, 126f), new PointF(188f, 142f)
                });
            }
        }

        private static void DrawFeatures(Graphics g, PetPose pose)
        {
            if (pose.Blink)
            {
                using (Pen pen = new Pen(Color.FromArgb(40, 44, 60), 3.2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, 132f, 196f, 26f, 14f, 20f, 140f);
                    g.DrawArc(pen, 182f, 196f, 26f, 14f, 20f, 140f);
                }
            }
            else
            {
                DrawEye(g, 145f);
                DrawEye(g, 195f);
            }

            using (SolidBrush blush = new SolidBrush(Blush))
            {
                g.FillEllipse(blush, 116f, 218f, 30f, 15f);
                g.FillEllipse(blush, 194f, 218f, 30f, 15f);
            }

            bool talking = pose.State == PetState.Talk && ((int)(pose.Time * 8f) % 2 == 0);
            if (talking)
            {
                using (SolidBrush mouthFill = new SolidBrush(Color.FromArgb(200, 122, 74, 78)))
                using (Pen lip = new Pen(Color.FromArgb(130, 70, 50, 50), 1.8f))
                {
                    g.FillEllipse(mouthFill, 163f, 221f, 14f, 12f);
                    g.DrawEllipse(lip, 163f, 221f, 14f, 12f);
                }
            }
            else
            {
                using (Pen mouth = new Pen(Color.FromArgb(150, 70, 50, 50), 2.4f))
                {
                    mouth.StartCap = LineCap.Round;
                    mouth.EndCap = LineCap.Round;
                    g.DrawArc(mouth, 162f, 222f, 16f, 10f, 20f, 140f);
                }
            }
        }

        private static void DrawEye(Graphics g, float x)
        {
            RectangleF eye = new RectangleF(x - 14f, 184f, 28f, 32f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(eye);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterPoint = new PointF(x - 4f, 192f);
                    brush.CenterColor = Color.FromArgb(58, 108, 176);
                    brush.SurroundColors = new Color[] { Color.FromArgb(20, 32, 54) };
                    g.FillPath(brush, path);
                }
                using (Pen pen = new Pen(Color.FromArgb(90, 18, 26, 42), 1.6f))
                {
                    g.DrawPath(pen, path);
                }
            }

            using (SolidBrush white = new SolidBrush(Color.White))
            {
                g.FillEllipse(white, x - 8f, 188f, 11f, 10f);
                g.FillEllipse(white, x + 1f, 204f, 5f, 4f);
            }
            using (SolidBrush pupil = new SolidBrush(Color.FromArgb(16, 24, 40)))
            {
                g.FillEllipse(pupil, x - 3f, 198f, 7f, 8f);
            }
        }

        // ---------------- 工具方法 ----------------

        private static void DrawPlushShape(Graphics g, GraphicsPath path, Color light, Color dark, PointF focus)
        {
            FillGradient(g, path, light, dark, focus);
            using (Pen pen = new Pen(Color.FromArgb(50, 18, 44, 84), 2f))
            {
                g.DrawPath(pen, path);
            }
        }

        private static void FillGradient(Graphics g, GraphicsPath path, Color light, Color dark, PointF focus)
        {
            using (PathGradientBrush brush = new PathGradientBrush(path))
            {
                brush.CenterPoint = focus;
                brush.CenterColor = light;
                brush.SurroundColors = new Color[] { dark };
                g.FillPath(brush, path);
            }
        }

        /// <summary>沿椭圆边缘向外画短绒毛，营造布偶质感。</summary>
        private static void DrawFuzz(Graphics g, RectangleF ellipse, Color color, int count, float lengthScale)
        {
            Random rng = new Random(20261108);
            using (Pen pen = new Pen(Color.FromArgb(52, color), 1.4f))
            {
                for (int i = 0; i < count; i++)
                {
                    double angle = rng.NextDouble() * Math.PI * 2;
                    float cx = ellipse.X + ellipse.Width / 2f;
                    float cy = ellipse.Y + ellipse.Height / 2f;
                    float rx = ellipse.Width / 2f;
                    float ry = ellipse.Height / 2f;
                    float px = cx + (float)Math.Cos(angle) * rx;
                    float py = cy + (float)Math.Sin(angle) * ry;
                    float len = 3f + (float)rng.NextDouble() * 6f * lengthScale;
                    float dx = (float)Math.Cos(angle) * len;
                    float dy = (float)Math.Sin(angle) * len;
                    g.DrawLine(pen, px, py, px + dx, py + dy);
                }
            }
        }

        private static SizeF MeasureBubble(Graphics g, string text)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Trimming = StringTrimming.Word;
                return g.MeasureString(text, BubbleFont, new SizeF(220f, 1000f), format);
            }
        }

        private static void DrawBubble(Graphics g, string text, float bottomY, float centerX,
            float alpha, float offsetY)
        {
            alpha = Math.Min(1f, Math.Max(0f, alpha));
            int padX = 16;
            int padY = 10;

            float available = Math.Max(48f, bottomY - 10f);
            float maxHeight = Math.Min(BubbleMaxHeight, available);

            string shown = text;
            SizeF measured = MeasureBubble(g, shown);
            int guard = 0;
            while ((measured.Height + padY * 2) > maxHeight && shown.Length > 6 && guard < 400)
            {
                guard++;
                shown = shown.Substring(0, Math.Max(4, shown.Length - 6)).TrimEnd() + "…";
                measured = MeasureBubble(g, shown);
            }

            int width = (int)Math.Min(260, Math.Max(96, Math.Ceiling(measured.Width) + padX * 2));
            int height = (int)Math.Min(maxHeight, Math.Ceiling(measured.Height) + padY * 2);
            float left = centerX - width / 2f;
            float top = bottomY - height;
            if (top < 6f)
            {
                top = 6f;
            }
            top += offsetY;

            RectangleF box = new RectangleF(left, top, width, height);

            int shadowAlpha = (int)Math.Round(28 * alpha);
            int fillAlpha = (int)Math.Round(250 * alpha);
            int borderAlpha = (int)Math.Round(220 * alpha);
            int inkAlpha = (int)Math.Round(255 * alpha);

            using (GraphicsPath shadow = RoundedRect(new RectangleF(left + 3f, top + 4f, width, height), 14f))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(shadowAlpha, 20, 30, 50)))
            {
                g.FillPath(shadowBrush, shadow);
            }

            using (GraphicsPath path = RoundedRect(box, 14f))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(fillAlpha, 255, 255, 255)))
                {
                    g.FillPath(fill, path);
                }
                using (Pen pen = new Pen(Color.FromArgb(borderAlpha, 30, 34, 42), 2.2f))
                {
                    // 在三角形接口处留出缺口，避免气泡主体与三角形之间出现黑线
                    Region oldClip = g.Clip;
                    g.SetClip(new RectangleF(centerX - 9f, top + height - 3f, 18f, 6f),
                        CombineMode.Exclude);
                    g.DrawPath(pen, path);
                    g.Clip = oldClip;
                }
            }

            // 指向头顶的小三角
            PointF tip = new PointF(centerX, top + height + 12f);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(fillAlpha, 255, 255, 255)))
            using (Pen pen = new Pen(Color.FromArgb(borderAlpha, 30, 34, 42), 2.2f))
            {
                PointF[] triangle = new PointF[]
                {
                    new PointF(centerX - 9f, top + height),
                    new PointF(centerX + 9f, top + height),
                    tip
                };
                g.FillPolygon(fill, triangle);
                g.DrawLines(pen, new PointF[] { triangle[0], triangle[2], triangle[1] });
            }

            using (StringFormat drawFormat = new StringFormat())
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(inkAlpha, 24, 28, 36)))
            {
                drawFormat.Trimming = StringTrimming.Word;
                drawFormat.FormatFlags = StringFormatFlags.LineLimit;
                g.DrawString(shown, BubbleFont, ink,
                    new RectangleF(left + padX, top + padY, width - padX * 2, height - padY * 2),
                    drawFormat);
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
}
