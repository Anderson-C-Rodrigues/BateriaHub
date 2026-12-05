# BateriaHub

A local Windows system tray battery monitor with automatic peripheral discovery. It reads battery percentages exposed by Windows drivers, including supported Bluetooth devices, and keeps direct USB receiver support for the **Logitech G321 LIGHTSPEED** and **DELUX M900 Pro**. The interface is currently in Brazilian Portuguese.

[Download Windows build](https://github.com/Anderson-C-Rodrigues/BateriaHub/releases/tag/v0.2.1) · [Português](README.md) · [Contributing](CONTRIBUTING.md)

## Compatibility

Direct USB reading was validated on one PC with a G321 receiver `046D:0B39` and a DELUX Xenta receiver `1D57:FA65`. The decoder also recognizes `FA60` receivers with report models `30` / `50`; those hardware revisions need additional validation. USB peripherals without exposed battery data are filtered out, avoiding wired keyboards and other irrelevant entries. The generic Windows/Bluetooth provider has automated coverage but still needs validation with real Bluetooth peripherals.

Detection does not guarantee battery access: devices without a percentage supplied by their driver display **Bateria não informada**. Proprietary USB receivers may need a dedicated integration. There is no direct GATT reader. Windows may cache readings, and an optional Bluetooth driver property used as fallback is not a documented Microsoft API contract. Discovery alone does not establish a connection; unconfirmed or disconnected devices do not produce live readings or battery alerts.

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
