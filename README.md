# ⚡ QuickJPG - Fast Image Viewer & Rapid Renamer

A lightweight, high-performance Windows desktop application designed specifically for ultra-fast viewing and batch renaming of JPG/image files.

---

## ✨ Features

- **🚀 Rapid Arrow Key Navigation**:
  - `Left Arrow` / `A` / `PageUp`: Previous image.
  - `Right Arrow` / `D` / `Space` / `PageDown`: Next image.
  - Instant zero-lock image loader (files are never held open by Windows locks, allowing immediate renaming and deletion).

- **⚡ Rapid Renaming Workflow**:
  - **Quick Focus**: Press `F2` or `R` anytime to jump straight into the rename box.
  - **Custom Prefix**: Prepend custom text (e.g. `raw_`, `batch1_`).
  - **Custom Suffix**: Append custom text (e.g. `_suffix`, `_labeled`).
  - **Quick Suffix Preset Buttons**: One-click tags (`_suffix`, `_front`, `_back`, `_side`, `_valid`, `_crop`, `_raw`).
  - **📋 Clipboard Renaming**: Press `Ctrl+V`, `Alt+V`, or click **Paste Clip** to rename instantly to whatever text is currently in your clipboard.
  - **Auto-Sanitize**: Invalid Windows filename characters (`\ / : * ? " < > |`) are automatically sanitized.

- **🔄 Silent Auto-Increment on Duplicate (No Confirm Popups!)**:
  - If you enter `hand_suffix.jpg` and `hand_suffix.jpg` already exists in the folder, it is automatically named `hand_suffix_1.jpg`.
  - If `hand_suffix_1.jpg` also exists, it becomes `hand_suffix_2.jpg`, `hand_suffix_3.jpg`, etc.
  - **Zero popup interruptions** — a smooth green status toast confirms the rename in the corner.

- **⏩ Auto-Advance**:
  - Renaming an image with `Enter` automatically advances to the next image immediately, making large batch renaming effortless.

- **🖼️ Viewer Controls**:
  - Smooth Pan & Drag with Left Mouse Button.
  - Zoom with Mouse Wheel or `+` / `-`.
  - Fit to Window (`0` or `W`) and 100% actual size (`1`).
  - 90° Rotation (`↷ Rotate` button).
  - Fullscreen mode (`F11` or `F`).
  - Collapsible Sidebar (`Tab`) with search filter and green checkmarks for renamed files.
  - Move to Recycle Bin (`Delete` key).

---

## ⌨️ Keyboard Shortcuts Reference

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

---

## 🚀 How to Run

1. **Launch Directly**:
   Double-click `Run.bat` or `QuickJPG.exe` in this folder:
   ```
   C:\Users\ADMIN\.gemini\antigravity\scratch\QuickJPG\QuickJPG.exe
   ```

2. **Open with a specific folder or image**:
   ```powershell
   .\QuickJPG.exe "C:\Users\ADMIN\.gemini\antigravity\scratch\QuickJPG\sample_images"
   ```
   Or drag-and-drop any image file or folder directly into the window.

3. **Rebuild from Source**:
   Run the included build script:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Build.ps1
   ```
