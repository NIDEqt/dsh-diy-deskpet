using System;
using System.Drawing;
using System.Windows.Forms;

namespace DeepSeekPet
{
    /// <summary>按系统 DPI 缩放绝对布局（字体已是 DPI 感知，不再缩放字号）。</summary>
    internal static class UiScale
    {
        public static float Factor()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                return g.DpiX / 96f;
            }
        }

        public static void Apply(Form form, float scale)
        {
            if (Math.Abs(scale - 1f) < 0.01f)
            {
                return;
            }

            ScaleChildren(form, scale);
            form.ClientSize = new Size(
                (int)Math.Round(form.ClientSize.Width * scale),
                (int)Math.Round(form.ClientSize.Height * scale));
        }

        private static void ScaleChildren(Control parent, float scale)
        {
            foreach (Control child in parent.Controls)
            {
                child.Bounds = new Rectangle(
                    (int)Math.Round(child.Left * scale),
                    (int)Math.Round(child.Top * scale),
                    (int)Math.Round(child.Width * scale),
                    (int)Math.Round(child.Height * scale));
                ScaleChildren(child, scale);
            }
        }
    }
}
