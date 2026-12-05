# BateriaHub

A local Windows system tray battery monitor with automatic peripheral discovery. It reads battery percentages exposed by Windows drivers, including supported Bluetooth devices, and keeps direct USB receiver support for the **Logitech G321 LIGHTSPEED** and **DELUX M900 Pro**. The interface is currently in Brazilian Portuguese.

[Download Windows build](https://github.com/Anderson-C-Rodrigues/BateriaHub/releases/tag/v0.3.0) · [Português](README.md) · [Contributing](CONTRIBUTING.md)

## Compatibility

Direct USB reading was validated on one PC with a G321 receiver `046D:0B39` and a DELUX Xenta receiver `1D57:FA65`. The decoder also recognizes `FA60` receivers with report models `30` / `50`; those hardware revisions need additional validation. USB peripherals without exposed battery data are filtered out, avoiding wired keyboards and other irrelevant entries. The generic Windows/Bluetooth provider has automated coverage but still needs validation with real Bluetooth peripherals.

Version 0.3 adds direct Bluetooth LE Battery Service reads (`180F/2A19`), standard HID Battery Strength Feature reads (`0006:0020`) and receiver readers for four Redragon families: Areson `25A7:FA07/FA08`, Sinowealth `258A:002F`, Compx `3554:F55D/F5D5` and Evision `320F:226F`. USB IDs and interface capabilities must both match. These new readers have protocol-based automated tests but have not been validated on the corresponding physical devices here. There is no guarantee of the majority of a brand's catalog.

Redragon headsets use the Windows, Bluetooth or standard HID paths when available. There is no confirmed proprietary USB reader for all Zeus Pro/Ire Pro variants. Open **Testar compatibilidade.cmd** to identify a model and export a local diagnostic. The report contains model IDs and capabilities, without serial numbers, Bluetooth addresses or device paths. It is never uploaded automatically. See the Portuguese [test guide](TESTE_EM_OUTRO_PC.md).

Detection does not guarantee battery access: devices without a valid reading display **Bateria não informada**. Proprietary USB receivers may need another integration. Windows or the receiver may cache values. Bluetooth Battery Service reads explicitly request a fresh device value and use the minimum valid value if several exposed batteries are readable. Each provider runs separately; a stalled provider does not refresh another provider's stale timestamp. HID reads only the battery Feature report, without reading keyboard, pointer or audio events.

The dashboard, history and per-device settings support a variable number of devices. Individual tray icons require a current battery reading or charging state, or a present supported wireless receiver. Otherwise only the main app icon remains. Hide unwanted entries in **Personalizar > Dispositivos > Ocultar este dispositivo**; hidden entries remain in settings while discovered. New installations do not show nonexistent G321/M900 cards. Windows discovery runs every 30 seconds; **Atualizar** requests a refresh.

The G321 reports its percentage but not a direct charging flag. Charging is inferred from two consistent percentage increases and is labeled as estimated. For the M900 Pro, the charging percentage may be frozen; the app waits for the separate full-charge state rather than inventing progress.

## Getting started

Download the Windows x64 ZIP from Releases, extract it into a writable folder and run `BateriaHub.exe`. It starts in the system tray. Left-click opens a compact summary; right-click opens the menu. Closing the dashboard keeps monitoring active. Use **Sair do BateriaHub** to exit.

Requires 64-bit Windows 10/11 and .NET Framework 4.8 or a later 4.x runtime. No Node, Python, NuGet packages or vendor app is needed. The initial executable is unsigned; SHA-256 checksums are provided with each release.

## Features

- Custom device names, RGB colors, eight built-in icons and imported PNG/JPG/ICO images.
- Optional separate tray icons per device.
- Low-battery thresholds, full-charge alerts, optional sound and adjustable duration.
- Nine notification positions, monitor selection and 75–175% notification scaling.
- Notification snooze, notification history with CSV export and local battery history.

All settings, images and history stay in `data` beside the executable. No telemetry, microphone access, audio recording or local web server is used. The release package contains no personal configuration or history.

## Development

```powershell
.\build.ps1
.\scripts\test.ps1
.\scripts\package-release.ps1
```

Build outputs are stored in `artifacts`. The automated tests do not replace testing with real hardware. See the Portuguese [contribution guide](CONTRIBUTING.md) for the protocol boundaries and validation requirements.

Licensed under [MIT](LICENSE). See [third-party notices](THIRD_PARTY_NOTICES.md) for protocol references. This is an independent project, not affiliated with Logitech, DELUX or Microsoft.
