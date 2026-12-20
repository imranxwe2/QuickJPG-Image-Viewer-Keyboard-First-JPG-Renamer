<img src="portfolio-cover.svg" width="100%" alt="QuickJPG · image preview and the F2 rename shortcut">

# QuickJPG · Keyboard-first image viewer and renamer for Windows

Inspect a photo, give it a useful filename and move straight to the next one. QuickJPG is a C# desktop utility built with Windows Presentation Foundation (WPF).

**[Download QuickJPG.exe](https://github.com/imranxwe2/QuickJPG-Image-Viewer-Keyboard-First-JPG-Renamer/releases/download/releases/QuickJPG.exe)** · [Release notes](https://github.com/imranxwe2/QuickJPG-Image-Viewer-Keyboard-First-JPG-Renamer/releases/latest) · [Keyboard shortcuts](#keyboard-shortcuts)

## Rename your first folder

1. Launch QuickJPG and press **Ctrl + O** to open a folder. You can also drag a file or folder into the window.
2. Press **F2**, type a name and press **Enter**. QuickJPG renames the file and advances to the next image.
3. Use a prefix or a suffix such as `_front` or `_back` for recurring labels. If `hand_front.jpg` already exists, the next matching name becomes `hand_front_1.jpg`.

**Clipboard shortcuts rename immediately.** Check the clipboard first. Invalid filename characters are sanitized. The sidebar lets you search and see which files you have renamed.

## Keyboard shortcuts

| Shortcut | Action |
| :--- | :--- |
| **`Right Arrow` / `D` / `Space` / `PageDown`** | Next Image |
| **`Left Arrow` / `A` / `PageUp`** | Previous Image |
| **`Home` / `End`** | Jump to First / Last Image |
| **`F2` or `R`** | Focus & Select Rename Box |
| **`Enter`** (in Rename box) | Execute Rename & Auto-advance |
| **`Ctrl+V` / `Alt+V`** | Paste Clipboard text and Rename |
| **`0` or `W`** | Reset Zoom / Fit to Window |
| **`1`** | 100% Actual Size |
| **`Ctrl + Mouse Wheel` / `+` / `-`** | Zoom In / Out |
| **`Left Click + Drag`** | Pan image when zoomed in |
| **`F11` or `F`** | Toggle Fullscreen |
| **`Tab`** | Toggle Files Sidebar |
| **`Delete`** | Move current image to Windows Recycle Bin |
| **`F5`** | Refresh current folder |
| **`Ctrl + O`** | Open Folder Dialog |
| **`Esc`** | Unfocus input / Exit Fullscreen / Close Help |
| **`?` or `F1`** | Open Keyboard Shortcuts Cheat Sheet |

Use the Rotate button for a quarter turn. If the layout looks clipped on first launch, resize the window once.

## Running from a terminal

```powershell
.\QuickJPG.exe "$HOME\Pictures"
```

The [WPF source](QuickJPG.cs) and [PowerShell build script](Build.ps1) are included. The script uses the .NET Framework compiler and machine-specific source and output paths. Update those paths for your checkout before building.
