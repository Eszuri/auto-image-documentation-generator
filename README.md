# 📄 Dokumentasi Gambar Generator

[![.NET 8.0](https://img.shields.io/badge/.NET-8.0--windows-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-0078D4?style=for-the-badge&logo=windows)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![OpenXML](https://img.shields.io/badge/Engine-OpenXML_SDK_v3-008080?style=for-the-badge)](https://github.com/dotnet/Open-XML-SDK)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](LICENSE)

A high-performance, native Windows C# WPF application designed to automatically compile and format large batches of images (photos, screenshots, report documentations) into Microsoft Word (`.docx`) documents with uniform width and precision layout.

---

## 🌟 Key Features

* 📥 **Flexible Image Import**:
  * **Windows Explorer Context Menu**: Right-click single or multiple selected images in Windows Explorer $\rightarrow$ **"📄 Buat Dokumentasi DOCX"** to auto-generate `.docx` documents instantly in the **background** (saved in the exact same folder as the source images).
  * **Drag & Drop**: Drop files or entire folders directly into the app window.
  * **Batch File Selector**: Multi-select images via `OpenFileDialog`.
  * **Folder Scanner**: Scans all supported formats (`.png`, `.jpg`, `.jpeg`, `.bmp`, `.webp`, `.gif`).
* 📐 **Smart Layout Modes**:
  * **Left to Right (Auto-Wrap)** *(Default)*: Images flow continuously from left to right, automatically wrapping down to the next row when reaching the right page margin.
  * **Single Column (Centered)**: Centered layout with one image per line.
  * **Page Break**: Inserts a new page break after every single image.
* 📏 **Precise Dimension & Unit Control (Width & Height)**:
  * Select target **Dimension Mode**: **Based on Width (Lebar)** or **Based on Height (Tinggi)**. Automatically calculates proportional dimension to preserve image aspect ratio without stretching.
  * Toggle units between **Centimeters (`cm`)** and **Inches (`"`)**.
  * Adjust dimensions via interactive Slider or **`➕` / `➖` Buttons** (step size: `0.5 cm` or `0.1"`).
  * Auto-converts values seamlessly when switching units.
* 🎯 **DPI Compensation Engine**:
  * Reads native image DPI metadata (72 DPI, 96 DPI, 300 DPI, etc.) and performs automatic OpenXML EMU scaling compensation.
  * Ensures that a **2.5"** or **15 cm** setting in the app outputs to the **exact physical dimension** inside Microsoft Word without distortion.
* 📄 **Complete Margin Presets**:
  * **Normal**: `2.54 cm` (1")
  * **Narrow**: `1.27 cm` (0.5")
  * **Moderate**: `Top/Bottom 2.54 cm`, `Left/Right 1.91 cm` (0.75")
  * **Wide**: `Top/Bottom 2.54 cm`, `Left/Right 5.08 cm` (2")
  * **Zero**: `0 cm` (Full-bleed images)
* 💾 **Session Persistence**:
  * Automatically saves user settings (width, unit, layout, margins, output path) to `%APPDATA%\AutoDocxGenerator\user_settings.json`.
* ⚡ **High Performance & Low Memory**:
  * Uses `BitmapDecoder` thumbnail decoding to keep RAM consumption minimal even when handling hundreds of high-resolution images.
  * OpenXML SDK generates documents directly without requiring Microsoft Word installed.

---

## 🛠️ Tech Stack & Architecture

* **Framework**: .NET 8.0 (WPF / C#)
* **Architecture**: MVVM Pattern (CommunityToolkit.Mvvm)
* **Word Processing**: DocumentFormat.OpenXml v3.5
* **Target OS**: Windows 10 / 11 (x64)

```
AutoDocxGenerator/
├── Models/
│   └── ImageItem.cs           # Image metadata & preview thumbnail model
├── Services/
│   ├── IDocxGeneratorService.cs
│   ├── DocxGeneratorService.cs# OpenXML DOCX generator & DPI scaling engine
│   └── SettingsService.cs     # JSON session persistence service
├── ViewModels/
│   └── MainViewModel.cs        # Main UI Controller & Async commands
├── Views/
│   ├── MainWindow.xaml        # Modern WPF layout & responsive UI
│   └── MainWindow.xaml.cs     # Drag-and-drop window handlers
├── app_icon.ico               # Win32 PE executable icon
└── app_icon.png               # WPF Window resource icon
```

---

## 🚀 Getting Started

### Prerequisites
* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or higher.

### Building & Running

1. Clone the repository:
   ```bash
   git clone https://github.com/your-username/auto-image-documentation-generator.git
   cd auto-image-documentation-generator/AutoDocxGenerator
   ```

2. Build and run in Debug mode:
   ```bash
   dotnet run
   ```

3. Publish Release build:
   ```bash
   dotnet build -c Release
   ```
   The executable binary will be generated at:
   `bin/Release/net8.0-windows/AutoDocxGenerator.exe`

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
