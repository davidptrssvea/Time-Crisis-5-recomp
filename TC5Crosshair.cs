using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using TC5Input;

namespace TC5Crosshair
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int processId);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);


        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        const int GWL_STYLE = -16;
        const int WS_CAPTION = 0x00C00000;
        const int WS_THICKFRAME = 0x00040000;
        const int WS_BORDER = 0x00800000;
        const int WS_EX_LAYERED = 0x80000;
        const int WS_EX_TRANSPARENT = 0x20;
        const int WS_EX_TOPMOST = 0x8;
        const int WS_EX_TOOLWINDOW = 0x80;
        const int WS_EX_NOACTIVATE = 0x08000000;
        const int VK_F8 = 0x77;
        const int SW_HIDE = 0;
        const int SW_SHOWNOACTIVATE = 4;
        const uint SWP_NOSIZE = 0x0001;
        const uint SWP_NOMOVE = 0x0002;
        const uint SWP_NOACTIVATE = 0x0010;
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        static string _style = "TacticalRed";
        static string _size = "Medium";
        static bool _borderless;
        static bool _overlay;

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                try
                {
                    if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware();
                }
                catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
                int gameId = 0;
                int width = 0, height = 0;
                foreach (string arg in args)
                {
                    if (arg.StartsWith("--pid=", StringComparison.Ordinal)) int.TryParse(arg.Substring(6), out gameId);
                    else if (arg.StartsWith("--width=", StringComparison.Ordinal)) int.TryParse(arg.Substring(8), out width);
                    else if (arg.StartsWith("--height=", StringComparison.Ordinal)) int.TryParse(arg.Substring(9), out height);
                    else if (arg.StartsWith("--style=", StringComparison.Ordinal)) _style = arg.Substring(8);
                    else if (arg.StartsWith("--size=", StringComparison.Ordinal)) _size = arg.Substring(7);
                    else if (arg == "--borderless=1") _borderless = true;
                    else if (arg == "--overlay=1") _overlay = true;
                }
                if (gameId <= 0 || (_borderless && (width <= 0 || height <= 0))) return 2;

                using (Process game = Process.GetProcessById(gameId))
                {
                    IntPtr window = WaitForGameWindow(game);
                    if (window == IntPtr.Zero) return game.HasExited ? 0 : 3;
                    if (_borderless) ApplyBorderless(window, width, height);
                    RECT client;
                    if (GetClientRect(window, out client))
                        LogDisplay(String.Format("Game PID {0}, client {1}x{2}, borderless={3}, overlay={4}.",
                            game.Id, client.Right - client.Left, client.Bottom - client.Top, _borderless, _overlay));
                    if (_overlay) Application.Run(new CrosshairForm(game, window));
                }
                return 0;
            }
            catch (Exception error)
            {
                try
                {
                    LogDisplay(error.ToString());
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return 1;
            }
        }

        static void LogDisplay(string message)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs", "latest-display.log");
            File.AppendAllText(path, DateTime.Now.ToString("s") + "  " + message + Environment.NewLine);
        }

        static IntPtr WaitForGameWindow(Process game)
        {
            Stopwatch elapsed = Stopwatch.StartNew();
            while (!game.HasExited && elapsed.Elapsed < TimeSpan.FromSeconds(30))
            {
                game.Refresh();
                IntPtr window = game.MainWindowHandle;
                int owner;
                RECT client;
                if (window != IntPtr.Zero && game.MainWindowTitle.StartsWith("TimeCrisis Game", StringComparison.Ordinal)
                    && GetWindowThreadProcessId(window, out owner) != 0 && owner == game.Id
                    && GetClientRect(window, out client) && client.Right > client.Left && client.Bottom > client.Top)
                    return window;
                Thread.Sleep(100);
            }
            return IntPtr.Zero;
        }

        static void ApplyBorderless(IntPtr window, int width, int height)
        {
            // Keep the requested viewport and its aspect ratio on the game's monitor.
            Rectangle bounds = Screen.FromHandle(window).Bounds;
            double fit = Math.Min(1.0, Math.Min((double)bounds.Width / width, (double)bounds.Height / height));
            width = (int)Math.Round(width * fit);
            height = (int)Math.Round(height * fit);
            int style = GetWindowLong(window, GWL_STYLE);
            SetWindowLong(window, GWL_STYLE, style & ~(WS_CAPTION | WS_THICKFRAME | WS_BORDER));
            const uint flags = 0x0020 | 0x0010 | 0x0004; // Frame changed, no activation, no z-order change.
            if (!SetWindowPos(window, IntPtr.Zero, bounds.X + (bounds.Width - width) / 2,
                              bounds.Y + (bounds.Height - height) / 2, width, height, flags))
                throw new InvalidOperationException("Could not position the game's borderless window.");
        }

        internal class CrosshairForm : Form
        {
            readonly Process _proc;
            readonly IntPtr _gameHwnd;
            readonly System.Windows.Forms.Timer _timer;
            readonly string _spriteStyle;
            readonly string _spriteSize;
            Bitmap _sprite;
            int _lastX = -9999, _lastY = -9999;
            bool _shown;
            bool _enabled = true;
            bool _toggleWasDown;
            IntPtr _spriteHandle;

            public CrosshairForm(Process proc, IntPtr gameHwnd, string spriteStyle = null, string spriteSize = null)
            {
                _proc = proc;
                _gameHwnd = gameHwnd;
                _spriteStyle = spriteStyle ?? _style;
                _spriteSize = spriteSize ?? _size;

                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
                StartPosition = FormStartPosition.Manual;
                Location = new Point(-32000, -32000);
                Size = new Size(1, 1);

                BuildSprite(1.0f);

                _timer = new System.Windows.Forms.Timer();
                _timer.Interval = 15;
                _timer.Tick += OnTick;
                if (_proc != null) _timer.Start();
            }

            protected override bool ShowWithoutActivation { get { return true; } }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                    return cp;
                }
            }

            float _currentScale = 1.0f;

            void BuildSprite(float scale)
            {
                _currentScale = scale;
                int dim = Math.Max(48, (int)(96 * scale));
                if (dim % 2 != 0) dim++;
                if (_sprite != null) _sprite.Dispose();
                if (_spriteHandle != IntPtr.Zero) DeleteObject(_spriteHandle);
                _spriteHandle = IntPtr.Zero;
                _sprite = new Bitmap(dim, dim, PixelFormat.Format32bppPArgb);

                using (var g = Graphics.FromImage(_sprite))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.Transparent);

                    float c = dim / 2.0f;
                    Color mainColor = Color.FromArgb(245, 255, 45, 45);
                    if (_spriteStyle.Equals("ArcadeCyan", StringComparison.OrdinalIgnoreCase))
                        mainColor = Color.FromArgb(245, 0, 230, 255);
                    else if (_spriteStyle.Equals("NeonGreen", StringComparison.OrdinalIgnoreCase))
                        mainColor = Color.FromArgb(245, 50, 255, 90);
                    else if (_spriteStyle.Equals("WhiteDot", StringComparison.OrdinalIgnoreCase))
                        mainColor = Color.FromArgb(250, 255, 255, 255);

                    float rOuter = 20f * scale;
                    float gap = 6f * scale;
                    float arm = 12f * scale;
                    float stroke = Math.Max(1.8f, 2.4f * scale);
                    float outline = stroke + Math.Max(1.6f, 2.0f * scale);

                    using (var penOut = new Pen(Color.FromArgb(190, 0, 0, 0), outline) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var penMain = new Pen(mainColor, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var brushOut = new SolidBrush(Color.FromArgb(210, 0, 0, 0)))
                    using (var brushMain = new SolidBrush(mainColor))
                    {
                        if (_spriteStyle.Equals("WhiteDot", StringComparison.OrdinalIgnoreCase))
                        {
                            float dotR = 4.5f * scale;
                            g.FillEllipse(brushOut, c - dotR - 1.5f * scale, c - dotR - 1.5f * scale, (dotR + 1.5f * scale) * 2, (dotR + 1.5f * scale) * 2);
                            g.FillEllipse(brushMain, c - dotR, c - dotR, dotR * 2, dotR * 2);
                        }
                        else if (_spriteStyle.Equals("ArcadeCyan", StringComparison.OrdinalIgnoreCase))
                        {
                            // Outer arcs + crisp crosshair + center dot
                            g.DrawArc(penOut, c - rOuter, c - rOuter, rOuter * 2, rOuter * 2, -35, 70);
                            g.DrawArc(penOut, c - rOuter, c - rOuter, rOuter * 2, rOuter * 2, 145, 70);
                            g.DrawArc(penMain, c - rOuter, c - rOuter, rOuter * 2, rOuter * 2, -35, 70);
                            g.DrawArc(penMain, c - rOuter, c - rOuter, rOuter * 2, rOuter * 2, 145, 70);

                            DrawCrossLines(g, penOut, c, gap, arm);
                            DrawCrossLines(g, penMain, c, gap, arm);

                            float dotR = 2.5f * scale;
                            g.FillEllipse(brushOut, c - dotR - 1f, c - dotR - 1f, (dotR + 1f) * 2, (dotR + 1f) * 2);
                            g.FillEllipse(brushMain, c - dotR, c - dotR, dotR * 2, dotR * 2);
                        }
                        else
                        {
                            // TacticalRed / NeonGreen: Crisp circle + 4 ticks + center dot
                            float rRing = 15f * scale;
                            g.DrawEllipse(penOut, c - rRing, c - rRing, rRing * 2, rRing * 2);
                            g.DrawEllipse(penMain, c - rRing, c - rRing, rRing * 2, rRing * 2);

                            DrawCrossLines(g, penOut, c, gap + 2f * scale, arm + 2f * scale);
                            DrawCrossLines(g, penMain, c, gap + 2f * scale, arm + 2f * scale);

                            float dotR = 2.6f * scale;
                            g.FillEllipse(brushOut, c - dotR - 1f, c - dotR - 1f, (dotR + 1f) * 2, (dotR + 1f) * 2);
                            g.FillEllipse(brushMain, c - dotR, c - dotR, dotR * 2, dotR * 2);
                        }
                    }
                }
            }

            static void DrawCrossLines(Graphics g, Pen p, float c, float gap, float arm)
            {
                g.DrawLine(p, c - gap - arm, c, c - gap, c);
                g.DrawLine(p, c + gap, c, c + gap + arm, c);
                g.DrawLine(p, c, c - gap - arm, c, c - gap);
                g.DrawLine(p, c, c + gap, c, c + gap + arm);
            }

            void OnTick(object sender, EventArgs e)
            {
                if (_proc.HasExited || !IsWindow(_gameHwnd))
                {
                    _timer.Stop();
                    Close();
                    return;
                }

                bool toggleDown = GetAsyncKeyState(VK_F8) < 0;
                bool active = GetForegroundWindow() == _gameHwnd && IsWindowVisible(_gameHwnd) && !IsIconic(_gameHwnd);
                if (active && toggleDown && !_toggleWasDown) _enabled = !_enabled;
                _toggleWasDown = toggleDown;

                RECT client;
                POINT origin = new POINT();
                if (!active || !_enabled || !GetClientRect(_gameHwnd, out client) || !ClientToScreen(_gameHwnd, ref origin))
                {
                    HideSprite();
                    return;
                }

                int width = client.Right - client.Left;
                int height = client.Bottom - client.Top;
                POINT aim;
                if (width <= 0 || height <= 0 || !TryGetAim(origin, width, height, out aim))
                {
                    HideSprite();
                    return;
                }

                ShowSprite(new Point(aim.X, aim.Y), height);
            }

            private int _lastZOrderUpdate;

            internal void ShowSprite(Point aim, int height, bool keepAboveCabinet = false)
            {
                float size = 1.0f;
                if (_spriteSize == "Small") size = 0.72f;
                else if (_spriteSize == "Large") size = 1.35f;
                float scale = (height / 1080.0f) * size;
                if (Math.Abs(scale - _currentScale) > 0.05f)
                {
                    BuildSprite(scale);
                    _lastX = -9999;
                }

                int x = aim.X - _sprite.Width / 2;
                int y = aim.Y - _sprite.Height / 2;
                if (!_shown || x != _lastX || y != _lastY)
                {
                    RenderLayered(x, y);
                    _lastX = x;
                    _lastY = y;
                    if (!_shown) ShowWindow(Handle, SW_SHOWNOACTIVATE);
                }

                // In local co-op either cabinet can move to the front when it receives focus.
                int now = Environment.TickCount;
                if (keepAboveCabinet && (!_shown || unchecked(now - _lastZOrderUpdate) >= 100))
                {
                    SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
                    _lastZOrderUpdate = now;
                }
                _shown = true;
            }

            internal void HideSprite()
            {
                if (!_shown) return;
                ShowWindow(Handle, SW_HIDE);
                _shown = false;
            }

            bool TryGetAim(POINT origin, int width, int height, out POINT aim)
            {
                if (!GetCursorPos(out aim) || aim.X < origin.X || aim.X >= origin.X + width
                    || aim.Y < origin.Y || aim.Y >= origin.Y + height)
                    return false;

                aim.X = origin.X + TC5CursorResponse.MapAxis(aim.X - origin.X, width);
                aim.Y = origin.Y + TC5CursorResponse.MapAxis(aim.Y - origin.Y, height);
                return true;
            }

            void RenderLayered(int x, int y)
            {
                IntPtr screenDc = GetDC(IntPtr.Zero);
                IntPtr memDc = CreateCompatibleDC(screenDc);
                IntPtr oldBitmap = IntPtr.Zero;
                try
                {
                    if (_spriteHandle == IntPtr.Zero) _spriteHandle = _sprite.GetHbitmap(Color.FromArgb(0));
                    oldBitmap = SelectObject(memDc, _spriteHandle);

                    SIZE size = new SIZE { cx = _sprite.Width, cy = _sprite.Height };
                    POINT src = new POINT { X = 0, Y = 0 };
                    POINT dst = new POINT { X = x, Y = y };
                    BLENDFUNCTION blend = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };

                    UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2);
                }
                finally
                {
                    if (oldBitmap != IntPtr.Zero) SelectObject(memDc, oldBitmap);
                    DeleteDC(memDc);
                    ReleaseDC(IntPtr.Zero, screenDc);
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) {
                    _timer.Dispose();
                    if (_spriteHandle != IntPtr.Zero) DeleteObject(_spriteHandle);
                    _spriteHandle = IntPtr.Zero;
                    if (_sprite != null) _sprite.Dispose();
                    _sprite = null;
                }
                base.Dispose(disposing);
            }
        }
    }
}
