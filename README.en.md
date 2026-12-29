<div align="center">
  <img src="docs/pad.png" width="84" height="84" alt="Starlit Pad">
  <h1>Starlit Pad</h1>
  <p><strong>A Windows editor for SDTech macro pads</strong><br>Map keys and dials, preview lighting and compare your draft with the active profile.</p>
  <p>
    <a href="https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Setup.exe"><img alt="Install on Windows x64" src="https://img.shields.io/badge/Windows_x64-Setup_EXE_%E2%86%93-cbf760?style=for-the-badge&amp;labelColor=1b2026"></a>
    <a href="https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Portable.zip"><img alt="Download portable ZIP" src="https://img.shields.io/badge/Portable-ZIP_%E2%86%93-70dbcd?style=for-the-badge&amp;labelColor=1b2026"></a>
  </p>
  <p>
    <a href="https://github.com/hfatih/Starlit-Pad/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/hfatih/Starlit-Pad?label=version&amp;style=flat-square&amp;color=cbf760"></a>
    <a href="https://github.com/hfatih/Starlit-Pad/releases"><img alt="Downloads" src="https://img.shields.io/github/downloads/hfatih/Starlit-Pad/total?label=downloads&amp;style=flat-square&amp;color=70dbcd"></a>
    <a href="LICENSE"><img alt="GPL-3.0-only" src="https://img.shields.io/badge/license-GPL--3.0--only-9aaeff?style=flat-square"></a>
  </p>
  <p><a href="README.md">Türkçe</a> · <b>English</b> · <a href="docs/Kullanim.md">Guide (TR)</a> · <a href="https://github.com/hfatih/Starlit-Pad/releases/latest/download/SHA256SUMS.txt">SHA-256</a></p>
</div>

![Offline lighting editor with per-key colours and three rotary controls](docs/aydinlatma.png)

## Start here

Starlit Pad is an independent Windows application with a **Turkish interface**. Both downloads include .NET 10 and run on Windows 10 or 11 x64. The binaries are unsigned.

- [Install for your Windows account](https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Setup.exe) or [extract the portable ZIP](https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Portable.zip) and open `StarlitPad.exe`.
- **Try the sample layout** under Modeller → K12HUBN3 (0819:D18A) → Örnek düzeni aç. Edit a shortcut, paint the LEDs and save your draft locally with **Dosyaya kaydet**.
- **With a pad connected**, close SDTech Options if it is running. Installation of SDTech Options is optional. Starlit Pad starts in read-only mode. Back up the active profile under Cihaz → Bakım ve kurtarma → Etkin profili yedekle.

## Compatibility

| Device | Editing and reading | USB writes |
|---|---|---|
| K12HUBN3 · `0819:D18A` · V101 | 12 keys, 3 rotary controls, 16 macro slots, lighting and profiles | Experimental, one-click save |
| 26 additional pad layouts | Offline drafts and experimental USB reads | Disabled |
| 36 reference entries | Catalogue only | Disabled |

Check the USB ID under **Modeller**. Devices with similar names can use different layouts. See the [model list](PadModel.cs).

![Selecting a key and editing a keyboard shortcut in the offline example](docs/atamalar.png)

## Editing safely

Select a key, dial centre or direction arrow under **Atamalar**. Choose an action and click **Cihaza kaydet** to back up the active profile and immediately write all supported changes, including your current selection. This button is the final confirmation. After readback, the app saves the verified settings to the matching local profile and the last JSON file opened or saved for that profile. If you have not chosen a file, it creates a separate JSON file in the local profiles folder. To prepare several assignments, click **Seçimi uygula** before moving to the next key. Use **Farklar → Taslağı denetle** to check empty macro references and incomplete steps.

**Yazmayı incele** compares one assignment against the active device profile. **Yalnız bu atamayı yaz** confirms that single change. In read-only mode this grants one-time permission. Reloading a device profile returns the app to read-only mode.

**Farklar → Tümünü incele** previews a batch of assignments, macros and lighting changes before a single confirmation. The app backs up the active profile and verifies each step. Locked keys and their stored colours stay out of the batch. A disconnect can leave partial changes.

**Aydınlatma** lets you preview effects and paint individual LEDs. A single LED can be sent separately when both profiles use **Tuşa özel**. The **Efekt 06** preview shows steady lights with illustrative colours. **Donanım testleri** checks physical input. Windows still acts on assigned media commands during tests.

> [!WARNING]
> A batch containing a key assignment, a dial direction, a two-step macro and a single LED colour was written to one K12HUBN3 V101 and verified over USB. Undo restored all 4,292 bytes and six lighting presets. Macro playback and persistence after a power cycle remain unverified. Back up the active profile first. Keep the device connected and the profile unchanged during writes. There is no firmware flasher.

Local backups, drafts, macros and USB reports may contain private data. Keep them out of public issues. No SDTech software or firmware is bundled.

[Build and test on Windows](docs/Build.md) · [Detailed Turkish guide](docs/Kullanim.md) · [GPL-3.0-only](LICENSE) · [HidSharp 2.6.4, Apache-2.0](HidSharp-LICENSE.txt)
