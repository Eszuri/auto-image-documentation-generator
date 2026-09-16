# 📄 Dokumentasi Gambar Generator v1.0.1

[![Version 1.0.1](https://img.shields.io/badge/Versi-1.0.1-007ACC?style=for-the-badge&logo=visualstudio)](README.md)
[![.NET 8.0](https://img.shields.io/badge/.NET-8.0--windows-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/Tampilan-WPF-0078D4?style=for-the-badge&logo=windows)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![OpenXML](https://img.shields.io/badge/Engine-OpenXML_SDK_v3-008080?style=for-the-badge)](https://github.com/dotnet/Open-XML-SDK)
[![GitHub Actions](https://img.shields.io/badge/CI%2FCD-GitHub_Actions-2088FF?style=for-the-badge&logo=githubactions)](https://github.com/features/actions)
[![Lisensi: MIT](https://img.shields.io/badge/Lisensi-MIT-yellow.svg?style=for-the-badge)](LICENSE)

Aplikasi desktop native Windows C# WPF berkinerja tinggi yang dirancang untuk menyusun dan menata tata letak banyak gambar (foto, tangkapan layar, dokumentasi laporan) secara otomatis ke dalam dokumen Microsoft Word (`.docx`) dengan ukuran dan presisi fisik yang presisi.

---

## 🌟 Fitur Utama

* 📥 **Impor Gambar Fleksibel**:
  * **Menu Klik-Kanan Windows Explorer (Context Menu)**: Klik-kanan pada satu atau beberapa gambar di Windows Explorer $\rightarrow$ **"📄 Buat Dokumentasi DOCX"** untuk membuat dokumen `.docx` secara otomatis di **latar belakang** (*silent background process* via System Tray Icon), dan tersimpan otomatis di folder gambar yang sama.
  * **Tarik & Lepas (Drag & Drop)**: Tarik file atau seluruh folder gambar langsung ke jendela aplikasi.
  * **Pemilih File Massal**: Pilih banyak file gambar sekaligus menggunakan dialog penelusuran.
  * **Pemindai Folder**: Memindai semua format yang didukung (`.png`, `.jpg`, `.jpeg`, `.bmp`, `.webp`, `.gif`).
* 🔍 **Modal Pratinjau Zoom Gambar (Full-Resolution Viewer)**:
  * **Klik Ikon 🔍 (Kaca Pembesar)**: Membuka antarmuka pratinjau resolusi penuh (*Fullscreen Modal Zoom Overlay*) pada sudut kanan atas setiap kartu gambar.
  * **Klik di Area Kartu Gambar (Luar Ikon 🔍)**: Memilih gambar pada daftar (select biasa / multiselect dengan Ctrl/Shift).
  * Dilengkapi informasi detail gambar (dimensi piksel, ukuran file, posisi urutan gambar) serta tombol navigasi Gambar Sebelumnya (`◀`), Gambar Selanjutnya (`▶`), atau tombol penutup (`✕` / tombol `Esc`).
* 🎯 **Pembatalan Pilihan Cerdas (Smart Unselect Outside Click)**:
  * Mengeklik latar belakang kosong di luar kartu gambar akan membatalkan pilihan gambar (*unselect*).
  * Mengeklik tombol-tombol kontrol (**Naik**, **Turun**, **Hapus**, **Undo**, **Redo**, dll.) **TIDAK** akan membatalkan pilihan gambar, sehingga fungsi tombol dapat langsung dieksekusi pada gambar terpilih.
* ⌨️ **Dukungan Pintasan Keyboard (Shortcuts System)**:
  * `Ctrl + O`: Tambah File Gambar | `Ctrl + F`: Tambah Folder Gambar.
  * `Ctrl + Z`: Undo (Batal Tindakan) | `Ctrl + Y`: Redo (Ulangi Tindakan).
  * `Ctrl + S`: Buat Dokumen Word (`.docx`) | `Ctrl + B`: Telusuri Lokasi Simpan.
  * `Delete`: Hapus Gambar Terpilih | `Ctrl + Delete`: Kosongkan Semua Gambar.
  * `Alt + ↑ / ↓`: Pindahkan Urutan Gambar Naik / Turun.
  * `F1`: Menampilkan Panduan Dialog Pintasan Keyboard.
* ↩️ **Sistem Undo & Redo (Riwayat Tindakan)**:
  * Tombol **`↩ Undo`** (`Ctrl + Z`) untuk membatalkan penambahan, penghapusan, pengosongan, atau pengubahan posisi urutan gambar.
  * Tombol **`↪ Redo`** (`Ctrl + Y` / `Ctrl + Shift + Z`) untuk mengulangi tindakan yang sebelumnya dibatalkan.
* ✋ **Fitur Grab & Drop Interaktif Real-Time (Live Drag Reordering)**:
  * Klik, tahan (*grab*), dan geser (*drag*) kartu thumbnail gambar. Gambar-gambar lain di dalam daftar akan **bergeser secara otomatis dan halus di waktu nyata (real-time)** mengikuti gerakan kursor tanpa perlu menunggu tombol mouse dilepas (*drop*).
  * Pengguna dapat melihat animasi pratinjau posisi susunan baru secara instan sebelum melakukan konfirmasi *drop*.
  * Terintegrasi penuh dengan sistem riwayat **Undo & Redo** (`Ctrl + Z` / `Ctrl + Y`).
* ✨ **Animasi Mikro Interaktif (Rich Micro-Animations & Dynamic Styling)**:
  * **Hover Lift & Scale**: Kartu gambar terangkat (`TranslateY = -4px`), membesar halus, serta berganti warna garis tepi secara alami saat kursor melintas (*hover*).
  * **Pancaran Bayangan (Glowing Drop Shadow)**: Efek bayangan berpendar pada tombol aksi utama dan dialog modal.
  * **Umpan Balik Tekan (Tactile Button Scale)**: Umpan balik visual saat tombol ditekan (*press effect*) yang memberikan kesan aplikasi yang sangat responsif, modern, dan premium.
* 📐 **Modus Tata Letak Pintar**:
  * **Kiri ke Kanan (Alur Otomatis)** *(Default)*: Gambar mengalir berdampingan dari kiri ke kanan, dan otomatis pindah ke baris bawah saat menyentuh batas margin kanan.
  * **1 Gambar per Baris (Rata Tengah)**: Tata letak terpusat di tengah dengan satu gambar per baris.
  * **1 Gambar per Halaman (Ganti Halaman)**: Menyisipkan pemisah halaman (*page break*) setelah setiap gambar.
* 📏 **Pengaturan Dimensi & Satuan Presisi (Lebar & Tinggi)**:
  * **Mode Acuan Ukuran**: Pilih acuan **Berdasarkan Lebar** atau **Berdasarkan Tinggi**. Menghitung dimensi pasangan secara proporsional untuk menjaga rasio aspek gambar tanpa distorsi.
  * Beralih satuan antara **Centimeter (`cm`)** dan **Inci (`"`)**.
  * Sesuaikan ukuran via *Slider* interaktif atau **Tombol `➕` / `➖`** (ukuran langkah: `0.5 cm` atau `0.1"`).
  * Konversi nilai otomatis saat mengganti satuan unit.
* 🎯 **Mesin Kompensasi DPI (DPI Compensation Engine)**:
  * Membaca metadata DPI asli gambar (72 DPI, 96 DPI, 300 DPI, dll.) dan melakukan kompensasi skala OpenXML EMU otomatis.
  * Memastikan ukuran fisik **15 cm** atau **2.5"** di aplikasi tampil tepat sesuai ukuran fisik sebenarnya di Microsoft Word.
* 📄 **Preset Margin Lengkap**:
  * **Normal**: `2.54 cm` (1")
  * **Sempit**: `1.27 cm` (0.5")
  * **Sedang**: `Atas/Bawah 2.54 cm`, `Kiri/Kanan 1.91 cm` (0.75")
  * **Lebar**: `Atas/Bawah 2.54 cm`, `Kiri/Kanan 5.08 cm` (2")
  * **Tanpa Margin**: `0 cm` (Gambar penuh)
* 💾 **Persistensi Sesi Pengguna**:
  * Menyimpan konfigurasi pengguna (dimensi, acuan ukuran, unit, tata letak, margin, jalur simpan) secara otomatis ke `%APPDATA%\AutoDocxGenerator\user_settings.json`.
* ⚡ **Performa Tinggi & Hemat Memori**:
  * Menggunakan dekoder thumbnail `BitmapDecoder` berukuran rendah untuk menjaga konsumsi RAM tetap minim meskipun mengolah ratusan gambar beresolusi tinggi.
  * Pembuatan dokumen dilakukan langsung melalui OpenXML SDK tanpa memerlukan Microsoft Word terinstal.

---

## 🛠️ Teknologi & Arsitektur

* **Framework**: .NET 8.0 (WPF / C#)
* **Pola Arsitektur**: Pola MVVM (`CommunityToolkit.Mvvm`)
* **Pengolah Dokumen**: `DocumentFormat.OpenXml` v3.5
* **Target Sistem Operasi**: Windows 10 / 11 (x64)

```
AutoDocxGenerator/
├── Models/
│   └── ImageItem.cs           # Model metadata gambar & thumbnail ringan
├── Services/
│   ├── ContextMenuService.cs  # Layanan registrasi menu klik-kanan Windows Registry (HKCU)
│   ├── SingleInstanceService.cs # Pengumpul batch multi-select file via Named Pipe IPC
│   ├── TrayNotificationService.cs # Layanan notifikasi System Tray Icon & Balloon Tip
│   ├── IDocxGeneratorService.cs
│   ├── DocxGeneratorService.cs# Mesin pembuat DOCX & kompensasi DPI OpenXML
│   └── SettingsService.cs     # Layanan simpan preferensi JSON
├── ViewModels/
│   └── MainViewModel.cs        # Pengendali UI utama & perintah asinkron
├── Views/
│   ├── MainWindow.xaml        # Tata letak WPF & antarmuka responsif
│   └── MainWindow.xaml.cs     # Pengelola event Drag-and-Drop window
├── .github/workflows/
│   └── build-and-release.yml  # Workflow CI/CD kompilasi & rilis otomatis GitHub Actions
├── app_icon.ico               # Icon biner aplikasi Win32
└── app_icon.png               # Icon sumber jendela WPF
```

---

## 🤖 CI/CD & Installer Setup Wizard

Proyek ini dilengkapi dengan script **Inno Setup** (`installer.iss`) dan **GitHub Actions** (`.github/workflows/build-and-release.yml`) untuk otomatisasi pembentukan installer:
- **`DokumentasiGambarGenerator-v1.0.1-Setup.exe`**: File Wizard Penginstal Windows resmi yang membuat pintasan Start Menu, Desktop, serta mendaftarkan opsi menu klik-kanan (*Context Menu*) Explorer secara otomatis.
- **`AutoDocxGenerator-win-x64-Portable.zip`**: Versi Portable tanpa penginstalan.
- **Rilis Otomatis GitHub**: Setiap kali tag versi (`v1.0.1`) di-push ke repositori, GitHub Actions akan otomatis mengompilasi biner .NET 8, membangun file installer Setup Wizard `.exe`, dan mempublikasikannya ke halaman **GitHub Releases**.

---

## 🚀 Memulai Aplikasi

### Prasyarat
* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) atau versi lebih baru.

### Kompilasi & Jalankan

1. Clone repositori:
   ```bash
   git clone https://github.com/username-anda/auto-image-documentation-generator.git
   cd auto-image-documentation-generator
   ```

2. Jalankan dalam mode Debug:
   ```bash
   dotnet run
   ```

3. Publikasikan rilis Release:
   ```bash
   dotnet build -c Release
   ```
   File eksekusi binary akan dihasilkan di lokasi:
   `bin/Release/net8.0-windows/AutoDocxGenerator.exe`

---

## 📄 Lisensi

Proyek ini dilisensikan di bawah Lisensi MIT - lihat file [LICENSE](LICENSE) untuk detail selengkapnya.
