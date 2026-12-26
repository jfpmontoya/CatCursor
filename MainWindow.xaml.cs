using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;

namespace CatCursor
{
    public partial class MainWindow : Window
    {
        private Point _mousePosition;
        private Point _petPosition;
        private bool _isSwatting = false;
        private const double PET_SPEED = 8.0;
        private const double SWAT_DURATION = 0.3;
        
        private enum PetType { Cat, Husky, Bird }
        private PetType _currentPet = PetType.Cat;
        
        // Win32 API for cursor manipulation
        [DllImport("user32.dll")]
        private static extern bool ShowCursor(bool bShow);

        public MainWindow()
        {
            InitializeComponent();
            
            // Make window cover all screens
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;
            
            // Hide the default cursor
            this.Cursor = Cursors.None;
            ShowCursor(false);
            
            // Initialize positions
            _petPosition = new Point(400, 300);
            
            // Set up event handlers
            this.MouseMove += OnMouseMove;
            this.MouseDown += OnMouseDown;
            
            // Start the game loop
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(16); // ~60 FPS
            timer.Tick += OnTimerTick;
            timer.Start();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            // Require Ctrl+Shift for all hotkeys to avoid interfering with typing
            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 
                (ModifierKeys.Control | ModifierKeys.Shift))
            {
                return;
            }

            if (e.Key == Key.Q)
            {
                Close();
            }
            else if (e.Key == Key.D1)
            {
                SwitchPet(PetType.Cat);
            }
            else if (e.Key == Key.D2)
            {
                SwitchPet(PetType.Husky);
            }
            else if (e.Key == Key.D3)
            {
                SwitchPet(PetType.Bird);
            }
        }

        private void SwitchPet(PetType pet)
        {
            _currentPet = pet;
            
            // Hide all pets
            CatCanvas.Visibility = Visibility.Collapsed;
            HuskyCanvas.Visibility = Visibility.Collapsed;
            BirdCanvas.Visibility = Visibility.Collapsed;
            
            // Show selected pet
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

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            _mousePosition = e.GetPosition(this);
            LaserDot.Visibility = Visibility.Visible;
            
            // Show current pet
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
            
            // Position laser dot at mouse
            LaserDot.Margin = new Thickness(_mousePosition.X - 6, _mousePosition.Y - 6, 0, 0);
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_isSwatting)
            {
                TriggerSwat();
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
            if (_isSwatting) return;
            
            // Move pet towards laser dot
            double dx = _mousePosition.X - _petPosition.X;
            double dy = _mousePosition.Y - _petPosition.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            
            double stopDistance = _currentPet == PetType.Bird ? 30 : 50;
            
            if (distance > stopDistance)
            {
                _petPosition.X += (dx / distance) * PET_SPEED;
                _petPosition.Y += (dy / distance) * PET_SPEED;
            }
            
            // Update pet position
            var translate = GetCurrentTranslate();
            double petSize = GetPetSize();
            translate.X = _petPosition.X - petSize / 2;
            translate.Y = _petPosition.Y - petSize / 2;
        }

        private void TriggerSwat()
        {
            _isSwatting = true;
            
            var translate = GetCurrentTranslate();
            double petSize = GetPetSize();
            
            // Create swat animation - pet lunges toward the dot
            DoubleAnimation xAnimation = new DoubleAnimation
            {
                From = translate.X,
                To = _mousePosition.X - petSize / 2,
                Duration = TimeSpan.FromSeconds(SWAT_DURATION),
                AutoReverse = true
            };
            
            DoubleAnimation yAnimation = new DoubleAnimation
            {
                From = translate.Y,
                To = _mousePosition.Y - petSize / 2,
                Duration = TimeSpan.FromSeconds(SWAT_DURATION),
                AutoReverse = true
            };
            
            xAnimation.Completed += (s, e) =>
            {
                _isSwatting = false;
            };
            
            translate.BeginAnimation(TranslateTransform.XProperty, xAnimation);
            translate.BeginAnimation(TranslateTransform.YProperty, yAnimation);
        }

        protected override void OnClosed(EventArgs e)
        {
            ShowCursor(true);
            base.OnClosed(e);
        }
    }
}
