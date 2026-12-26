# Pet Cursor 🐱🐕🐦

A fun Windows desktop application that replaces your mouse cursor with a laser pointer dot that pets chase and swat at!

## Available Pets

| Keys | Pet | Description |
|------|-----|-------------|
| `Ctrl+Shift+1` | 🐈 Cat | Black cat with green eyes |
| `Ctrl+Shift+2` | 🐕 Husky | Brown and white husky puppy |
| `Ctrl+Shift+3` | 🐦 Bird | Small green sparrow/swallow |

## Features

- 🖱️ **Hidden system cursor** - The default arrow is hidden
- 🔴 **Laser pointer dot** - A glowing red dot follows your mouse
- 🐾 **Multiple pets** - Switch between cat, husky, and bird with keyboard shortcuts
- 🏃 **Chase behavior** - Pets smoothly move toward the laser dot
- 👾 **Swat animation** - Pets lunge at the dot when you click
- 🖥️ **Full-screen overlay** - Works across all your monitors
- ⌨️ **Safe hotkeys** - Ctrl+Shift combinations don't interfere with typing

## Keyboard Shortcuts

| Keys | Action |
|------|--------|
| `Ctrl+Shift+1` | Switch to Cat |
| `Ctrl+Shift+2` | Switch to Husky |
| `Ctrl+Shift+3` | Switch to Bird |
| `Ctrl+Shift+Q` | Exit application |

> **Note:** All hotkeys require `Ctrl+Shift` to be pressed simultaneously, so normal typing is never interrupted.

## Requirements

- Windows 10 or later
- .NET 8.0 Desktop Runtime

## Building

```bash
# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Run the application
dotnet run
```

## How to Use

1. Run the application
2. Move your mouse - the pet will chase the laser dot
3. Click anywhere - the pet will swat at the dot
4. Press `Ctrl+Shift+1`, `Ctrl+Shift+2`, or `Ctrl+Shift+3` to switch between pets
5. Press `Ctrl+Shift+Q` to exit and restore your normal cursor

## Project Structure

```
CatCursor/
├── CatCursor.sln          # Visual Studio solution
├── CatCursor.csproj       # Project file
├── App.xaml               # Application definition
├── App.xaml.cs            # Application code-behind
├── MainWindow.xaml        # Main window UI (all pets)
├── MainWindow.xaml.cs     # Main window logic
└── README.md              # Documentation
```

## Customization

Edit these values in `MainWindow.xaml.cs`:
- `PET_SPEED` — How fast pets move (default: 8.0)
- `SWAT_DURATION` — Length of swat animation (default: 0.3s)

You can also customize each pet's appearance by editing the XAML shapes in `MainWindow.xaml`.

## Future Enhancements

- [ ] Add real image assets for each pet
- [ ] Sound effects (meow, bark, chirp)
- [ ] More animals (dog, bird, fish, etc.)
- [ ] Customizable laser colors
- [ ] Pet size settings
- [ ] System tray icon
- [ ] Settings window with GUI
- [ ] Sleep/idle behaviors
- [ ] Configurable hotkeys
