# LinkBuds Speaker Desktop Client

English | [简体中文](README.zh-CN.md)

An unofficial Windows client for the **Sony LinkBuds Speaker (SRS-LS1)**. It talks to the speaker directly over Bluetooth
RFCOMM/SPP using Sony's second-generation headphone protocol (v2), without the phone app.

![Screenshot](docs/screenshot.en.png)

## Features

- Auto-discovers and connects a paired LinkBuds Speaker; you can also pick a device manually (connected / not connected are labelled)
- Stereo Pair aware: shows "2 speakers detected" and connects to the master that actually holds the link
- Battery level and charging state (polls every 8 s; device-pushed updates are applied immediately)
- DSEE HX toggle (read back after writing)
- 6-band custom equalizer: Clear Bass + 5 bands, `-10 ~ +10 dB`
- Multipoint: list paired hosts, move playback to another one, allow/deny takeover from other devices
- **Battery care** switch (on = charging stops at 90%, off = charges to 100%; the reported level follows the device's care scale)
- **Bluetooth standby** switch (turn off the red standby lamp: once off, powering down no longer lights the red lamp)
- Firmware version, current codec, multipoint device count; one-click hide for the Bluetooth address (for screenshots/sharing)
- Protocol log (expandable, for troubleshooting)
- Fluent UI (WPF-UI 4.x) with Mica backdrop, dark theme
- UI in Chinese and English (Settings → Language, follows the system language by default)
- Light / dark / follow-system theme (Settings → Theme)

## About Stereo Pair

When two LinkBuds Speakers form a Stereo Pair, Windows keeps only **one** audio + control link: the slave connects to the
master and shows up as "paired, not connected" (audio endpoint state `8 = not plugged in`); its SPP control channel also
times out (`WSAETIMEDOUT 10060` in testing).

The client therefore:

- lists both units in the device dropdown, marked connected / not connected;
- automatically connects the **connected** master;
- shows an info bar explaining that the slave cannot be controlled separately;
- gives a clear reason instead of hanging on a timeout if you pick the disconnected unit.

EQ / DSEE writes go to the master, which mirrors them to the slave, so both speakers get the same tuning.
The slave's own battery can't be read yet: the master's protocol does not forward slave battery commands
(`22 09` / `22 0A` get no reply); confirming this needs a phone-side capture.

## Not included

- **No noise cancelling / ambient sound / sound position**: the SRS-LS1 has no such hardware; it only ACKs commands
  like `66 17`, `72 01` without answering.
- **No volume control**: Sony's protocol here has no volume-write command; use system volume or the speaker buttons (AVRCP).

## Running

Environment: Windows 10/11. Building requires the .NET 8 SDK or later; running a published build requires the
.NET 8 Desktop Runtime.

1. Connect the LinkBuds Speaker in Windows Bluetooth settings and play some audio to confirm the link is up;
2. `dotnet run --project LinkBudsSpeakerClient.csproj -c Release`, or build a release (see below) and double-click `LinkBudsSpeaker.exe`;
3. The app finds the speaker and connects automatically.

> The speaker accepts only **one** control link at a time. If Sound Connect on your phone is on the device page, the PC
> cannot connect (`WSAEHOSTDOWN 10064` in the log). Close the phone app, wait a few seconds, then click Connect.

## Build

```powershell
dotnet build LinkBudsSpeakerClient.csproj -c Release
dotnet publish LinkBudsSpeakerClient.csproj -c Release -r win-x64 --self-contained false -o publish
```

`publish/` is excluded via `.gitignore`.

Or let CI do it: every push to `main` that changes code triggers GitHub Actions (docs-only commits are skipped),
which builds and publishes a release tagged `v1.0.<run_number>` with `LinkBudsSpeaker-win-x64-*.zip` attached.
Extract the zip and run `LinkBudsSpeaker.exe` (requires the .NET 8 Desktop Runtime).

## Protocol quick reference (measured on firmware 2190)

Transport: RFCOMM, service UUID `956C7B26-D49A-4BA8-B03F-B17D393CB6E2` (v2).
Frame format: `3E <escaped>(<type> <seq> <4-byte BE length> <payload> <checksum>) 3C`, table 1 = `0x0C`, table 2 = `0x0E`.
Every data frame from the device must be ACKed with `0x01` (seq inverted), otherwise it is retransmitted.

| Purpose | Table | Request | Reply |
|---|---|---|---|
| Handshake | 1 | `00 00` | `01 00 03 00 20 09 00 00` (last two bytes `00 00` = both tables supported) |
| Battery | 1 | `22 00` | `23 00 <level> <charge status>` |
| Read DSEE | 1 | `E6 01` | `E7 01 <0/1>` |
| Write DSEE | 1 | `E8 01 <0/1>` | ACK only |
| Read EQ | 1 | `56 00` | `57 00 <preset> 06 <6 values>` |
| Write EQ | 1 | `58 00 A1 06 <6 values>` | ACK only |
| Firmware | 1 | `04 02` | `05 02 <length> <ASCII>` |
| Paired devices | 2 | `36 00` | `37 00 <count> (<address 17> <slot> <name len> <name>)* <playing slot>` |
| Playback takeover state | 2 | `36 01` | `37 01 <0=fixed / 1=free>` |
| Switch playback | 2 | `3C 01 <address 17>` | `3D 01 <result> <address 17>` |
| Read setting | 1 | `26 <id>` | `27 <id> <value>` |
| Write setting | 1 | `28 <id> <value>` | `29 <id> <value>`; some settings first send a `99 <a> <b> …` confirmation, answer immediately with `98 <a> <b> 01` |
| Notification | 1 | none | `25 00 <level> <charge status>`, also needs an ACK |

Charge status: `0` = on battery, `1` = charging, `3` = charging paused/completed (care limit 90% or fully charged;
captures show `23 00 5a 03`, `25 00 64 03`).
The level is reported in ~10% steps. With battery care on, the device treats 90% as the full point: writing `28 0c 01`
(off) is followed 38 ms later by `25 00 64 03` (100%), and writing `28 0c 00` (on) by `25 00 5a 01` (90%) — the same
physical charge on two different scales, not a parsing bug.
`25 0C` / `25 0D` also fire when battery care / standby lamp change, but the trailing byte is always `00` in captures and
does not represent the setting value; read setting state via `26/27` instead.

Setting ids (measured): `0x0C` = battery care (`0` on / limit 90%, `1` off / charge to 100%); `0x0D` = **Bluetooth standby**
(`0` on / `1` off, **inverted**). It is not a lamp control per se: with standby on, the status lamp lights red after
power-off; turn it off to stop the red lamp.
Cross-checked with the phone app: standby on reads `00`, off reads `01`.
Note `0x28` is **write** and `0x26` is **read**. Using `0x28` as a read (missing parameter) is treated as a malformed
write and scrambles switch state.
`98 <a> <b> 01` only answers a device `99 …`; **never** send it after every setting write: the device treats it as a
request and replies `99`, which desynchronizes later `29` replies (observed as writing `00` but getting `29 0D 01`,
repeated battery-frame retransmissions, and failed writes).

EQ values are raw device values (`0~20`); actual dB = value − 10.

## Status document (CS)

A handy command: table 1 `12 00` returns a whole JSON status document (`type: "CS"`), which is what the phone app's home
screen renders:

```json
{"type":"CS","formatVer":"BT15",
 "deviceInfo":{"model":"LinkBuds Speaker","softVer":"2190"},
 "battStatus":{"battLevel":"90","battCare":"On","chargeSupply":"1.5","fullChargeCount":"18","battCareFullChgCnt":"16"},
 "btInfo":{"codec":"S","connectQuality":"C"},
 "input":{"function":"BLUETOOTH","volume":"6"},
 "multiOp":{"stereoPair":"On"}}
```

The client uses this document for battery care (on/off) and codec; the multipoint count comes from the table-2 paired
device list. Note that with `battCare: "On"` charging stops at **90%**, not 80%.

## Known limitations

- **EQ preset writes only accept `0xA1`**: headphones use `0xA0` (manual); this speaker silently ignores `0xA0` and only
  stores `0xA1` (verified on hardware: write `+2 dB` → read back → reset to zero).
- **Single control link**: can't connect while the phone app holds it; the device needs a few seconds after a disconnect
  before accepting a new link; the client retries 5 times.
- **Bluetooth standby (red lamp)**: `0x0D` write `0` = on, `1` = off (inverted); read via `26 0D` → `27 0D <0/1>`.
  After disabling standby the red lamp only goes dark after **power-off**; flipping the switch while powered on shows no
  visible change, and the control link may briefly drop.
- **Auto-play / quick access** write commands are unverified; there are no fake buttons for them.
- Multipoint "play here" is only verified for link up/down in a single-device setup; actual switching between two devices
  is untested.

## Layout

```
Protocol/SonyTransport.cs     transport: framing, escaping, ACK, reader thread, reconnect, timeout
Protocol/SpeakerDevice.cs     device commands: battery / DSEE / EQ / multipoint / firmware
Protocol/BluetoothDevices.cs  enumerate connected Bluetooth devices via bthprops.cpl
ViewModels/MainViewModel.cs   state, polling, connection management
Localization/Loc.cs           zh/en string tables, runtime language switch
Views/DevicePage.xaml/.cs     device page (NavigationView page)
Views/SettingsPage.xaml/.cs   language and theme page
AppPageProvider.cs            navigation page factory (injects the view model)
SettingsStore.cs              settings.json (last device, language, theme)
ThemeService.cs               light/dark/follow-system theme
MainWindow.xaml               Fluent window + NavigationView shell
tools/capture.ps1             screenshot helper (PrintWindow)
tools/ui-test-eq.ps1          UI Automation end-to-end test
tools/make-icon.ps1           generate the Fluent-style app icon (Assets/app.ico + app-icon.png)
```

## Acknowledgements

- [Plutoberth/SonyHeadphonesClient](https://github.com/Plutoberth/SonyHeadphonesClient) — the original cross-platform client and protocol documentation that decoded Sony's Bluetooth protocol; this project's frame format and command IDs build on that work.
- [mos9527/SonyHeadphonesClient](https://github.com/mos9527/SonyHeadphonesClient) — the successor implementation with support for newer devices and Sound Connect; a key reference for the v2 protocol.
- [WPF-UI](https://github.com/lepoco/wpfui) — the Fluent UI framework this app's interface and theming are built on.

## Notes

Unofficial project, not affiliated with Sony. The protocol was reverse-engineered for personal interoperability; use at
your own risk.

## License

MIT, see [LICENSE](LICENSE).
