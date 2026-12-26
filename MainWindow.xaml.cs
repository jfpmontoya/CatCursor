using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace CatCursor
{
    public partial class MainWindow : Window
    {
        private const int WH_MOUSE_LL = 14;
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int VK_Q = 0x51;
        private const int VK_D1 = 0x31;
        private const int VK_D2 = 0x32;
        private const int VK_D3 = 0x33;
        private const int VK_CONTROL = 0x11;
        private const int VK_SHIFT = 0x10;

        private delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public NativePoint pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ShowCursor(bool bShow);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string? lpModuleName);

        private static readonly LowLevelHookProc MouseHookProc = OnMouseHook;
        private static readonly LowLevelHookProc KeyboardHookProc = OnKeyboardHook;
        private static IntPtr _mouseHook = IntPtr.Zero;
        private static IntPtr _keyboardHook = IntPtr.Zero;
        private static MainWindow? _instance;

        private readonly DispatcherTimer? _timer;
        private Point _mousePosition;
        private Point _petPosition;
        private bool _isSwatting;
        private Ellipse? _activePaw;
        private DateTime _swatEndTime;
        private int _cursorHideCount;
        private const double PET_SPEED = 8.0;
        private const double SWAT_DURATION = 0.3;

        private enum PetType { Cat, Husky, Bird }
        private PetType _currentPet = PetType.Cat;

        public MainWindow()
        {
            InitializeComponent();

            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;

            _petPosition = new Point(Width / 2, Height / 2);
            _instance = this;

            ShowCursor(false);
            _cursorHideCount = 1;

            IntPtr moduleHandle;
            using (Process process = Process.GetCurrentProcess())
            {
                moduleHandle = GetModuleHandle(process.MainModule?.ModuleName);
            }

            _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, MouseHookProc, moduleHandle, 0);
            int mouseError = _mouseHook == IntPtr.Zero ? Marshal.GetLastWin32Error() : 0;
            _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, KeyboardHookProc, moduleHandle, 0);
            int keyboardError = _keyboardHook == IntPtr.Zero ? Marshal.GetLastWin32Error() : 0;

            if (_mouseHook == IntPtr.Zero || _keyboardHook == IntPtr.Zero)
            {
                string message = $"Hook installation failed. Mouse hook: {_mouseHook} (error {mouseError}). Keyboard hook: {_keyboardHook} (error {keyboardError}).";
                Console.WriteLine(message);
                Loaded += (s, e) => Close();
                MessageBox.Show(message, "CatCursor");
                return;
            }

            Console.WriteLine("CatCursor running. Move the mouse; Ctrl+Shift+Q to exit.");

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(16);
            _timer.Tick += OnTimerTick;
            _timer.Start();
        }

        private static IntPtr OnMouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            IntPtr hook = _mouseHook;
            if (nCode >= 0 && _instance != null)
            {
                _instance.HandleMouseHook(wParam, lParam);
            }
            return CallNextHookEx(hook, nCode, wParam, lParam);
        }

        private static IntPtr OnKeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            IntPtr hook = _keyboardHook;
            if (nCode >= 0 && _instance != null)
            {
                _instance.HandleKeyboardHook(wParam, lParam);
            }
            return CallNextHookEx(hook, nCode, wParam, lParam);
        }

        private void HandleMouseHook(IntPtr wParam, IntPtr lParam)
        {
            int message = wParam.ToInt32();
            var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

            if (message == WM_MOUSEMOVE)
            {
                UpdatePointer(info.pt.X, info.pt.Y);
            }
            else if (message == WM_LBUTTONDOWN)
            {
                TriggerSwat();
            }
        }

        private void HandleKeyboardHook(IntPtr wParam, IntPtr lParam)
        {
            int message = wParam.ToInt32();
            if (message != WM_KEYDOWN && message != WM_SYSKEYDOWN)
            {
                return;
            }

            bool ctrl = (GetKeyState(VK_CONTROL) & 0x8000) != 0;
            bool shift = (GetKeyState(VK_SHIFT) & 0x8000) != 0;
            if (!ctrl || !shift)
            {
                return;
            }

            var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            int key = (int)info.vkCode;

            if (key == VK_Q)
            {
                Close();
            }
            else if (key == VK_D1)
            {
                SwitchPet(PetType.Cat);
            }
            else if (key == VK_D2)
            {
                SwitchPet(PetType.Husky);
            }
            else if (key == VK_D3)
            {
                SwitchPet(PetType.Bird);
            }
        }

        private void UpdatePointer(int screenX, int screenY)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out RECT rect))
            {
                return;
            }

            double physicalWidth = rect.right - rect.left;
            double physicalHeight = rect.bottom - rect.top;
            if (physicalWidth <= 0 || physicalHeight <= 0)
            {
                return;
            }

            double x = (screenX - rect.left) * (Width / physicalWidth);
            double y = (screenY - rect.top) * (Height / physicalHeight);
            _mousePosition = new Point(x, y);

            LaserDot.Visibility = Visibility.Visible;
            LaserDot.Margin = new Thickness(x - 6, y - 6, 0, 0);

            switch (_currentPet)
            {
                case PetType.Cat:
                    CatCanvas.Visibility = Visibility.Visible;
                    break;
                case PetType.Husky:
                    HuskyCanvas.Visibility = Visibility.Visible;
                    break;
                case PetType.Bird:
                    BirdCanvas.Visibility = Visibility.Visible;
                    break;
            }
        }

        private void SwitchPet(PetType pet)
        {
            _currentPet = pet;

            CatCanvas.Visibility = Visibility.Collapsed;
            HuskyCanvas.Visibility = Visibility.Collapsed;
            BirdCanvas.Visibility = Visibility.Collapsed;

            switch (pet)
            {
                case PetType.Cat:
                    CatCanvas.Visibility = Visibility.Visible;
                    break;
                case PetType.Husky:
                    HuskyCanvas.Visibility = Visibility.Visible;
                    break;
                case PetType.Bird:
                    BirdCanvas.Visibility = Visibility.Visible;
                    break;
            }
        }

        private TranslateTransform GetCurrentTranslate()
        {
            return _currentPet switch
            {
                PetType.Cat => CatTranslate,
                PetType.Husky => HuskyTranslate,
                PetType.Bird => BirdTranslate,
                _ => CatTranslate
            };
        }

        private Ellipse GetCurrentPaw()
        {
            return _currentPet switch
            {
                PetType.Cat => CatPaw,
                PetType.Husky => HuskyPaw,
                PetType.Bird => BirdPaw,
                _ => CatPaw
            };
        }

        private double GetPetSize()
        {
            return _currentPet switch
            {
                PetType.Cat => 64,
                PetType.Husky => 64,
                PetType.Bird => 48,
                _ => 64
            };
        }

        private void OnTimerTick(object? sender, EventArgs e)
        {
            ShowCursor(false);
            _cursorHideCount++;

            if (_isSwatting && DateTime.UtcNow >= _swatEndTime)
            {
                _isSwatting = false;
                if (_activePaw != null)
                {
                    var pawTranslate = (TranslateTransform)_activePaw.RenderTransform;
                    pawTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                    pawTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                    _activePaw.Visibility = Visibility.Collapsed;
                    _activePaw = null;
                }
                SwatFlash.BeginAnimation(Ellipse.WidthProperty, null);
                SwatFlash.BeginAnimation(Ellipse.HeightProperty, null);
                SwatFlash.BeginAnimation(Ellipse.OpacityProperty, null);
                SwatFlash.Visibility = Visibility.Hidden;
            }

            if (_isSwatting)
            {
                return;
            }

            double dx = _mousePosition.X - _petPosition.X;
            double dy = _mousePosition.Y - _petPosition.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);

            double stopDistance = _currentPet == PetType.Bird ? 30 : 50;

            if (distance > stopDistance)
            {
                _petPosition.X += (dx / distance) * PET_SPEED;
                _petPosition.Y += (dy / distance) * PET_SPEED;
            }

            var translate = GetCurrentTranslate();
            double petSize = GetPetSize();
            translate.X = _petPosition.X - petSize / 2;
            translate.Y = _petPosition.Y - petSize / 2;
        }

        private void TriggerSwat()
        {
            _isSwatting = true;
            _swatEndTime = DateTime.UtcNow.AddSeconds(SWAT_DURATION * 2);

            var translate = GetCurrentTranslate();
            double petSize = GetPetSize();

            Ellipse paw = GetCurrentPaw();
            _activePaw = paw;
            var pawTranslate = (TranslateTransform)paw.RenderTransform;

            double restX = petSize / 2 - 7;
            double restY = petSize / 2 - 7;
            double targetX = _mousePosition.X - translate.X - 7;
            double targetY = _mousePosition.Y - translate.Y - 7;

            paw.Visibility = Visibility.Visible;
            pawTranslate.X = restX;
            pawTranslate.Y = restY;

            DoubleAnimation pawX = new DoubleAnimation(restX, targetX, TimeSpan.FromSeconds(SWAT_DURATION))
            {
                AutoReverse = true,
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            DoubleAnimation pawY = new DoubleAnimation(restY, targetY, TimeSpan.FromSeconds(SWAT_DURATION))
            {
                AutoReverse = true,
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            pawTranslate.BeginAnimation(TranslateTransform.XProperty, pawX);
            pawTranslate.BeginAnimation(TranslateTransform.YProperty, pawY);

            SwatFlash.Visibility = Visibility.Visible;
            SwatFlash.Opacity = 1;
            SwatFlash.Width = 12;
            SwatFlash.Height = 12;
            SwatFlash.Margin = new Thickness(_mousePosition.X - 6, _mousePosition.Y - 6, 0, 0);

            DoubleAnimation growX = new DoubleAnimation(12, 60, TimeSpan.FromSeconds(SWAT_DURATION))
            {
                FillBehavior = FillBehavior.Stop
            };
            DoubleAnimation growY = new DoubleAnimation(12, 60, TimeSpan.FromSeconds(SWAT_DURATION))
            {
                FillBehavior = FillBehavior.Stop
            };
            DoubleAnimation fade = new DoubleAnimation(1.0, 0.0, TimeSpan.FromSeconds(SWAT_DURATION))
            {
                FillBehavior = FillBehavior.Stop
            };

            SwatFlash.BeginAnimation(Ellipse.WidthProperty, growX);
            SwatFlash.BeginAnimation(Ellipse.HeightProperty, growY);
            SwatFlash.BeginAnimation(Ellipse.OpacityProperty, fade);
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer?.Stop();

            if (_mouseHook != IntPtr.Zero)
            {
                UnhookWindowsEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }
            if (_keyboardHook != IntPtr.Zero)
            {
                UnhookWindowsEx(_keyboardHook);
                _keyboardHook = IntPtr.Zero;
            }

            _instance = null;
            while (_cursorHideCount > 0)
            {
                ShowCursor(true);
                _cursorHideCount--;
            }
            base.OnClosed(e);
        }
    }
}
