# FanPlugin.Test

[![Latest release](https://img.shields.io/github/v/release/buzzibaer/FanPlugin.Test)](https://github.com/buzzibaer/FanPlugin.Test/releases/latest)
![Downloads](https://img.shields.io/github/downloads/buzzibaer/FanPlugin.Test/total)
![Windows](https://img.shields.io/badge/platform-Windows-blue)
![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.7.2-purple)

Find out which protocol controls your 3D holographic fan over Wi-Fi. Play a video from the fan's SD card, check the response and save the working settings for your cabinet. The tester runs on its own without Virtual Pinball, PupScript or COM registration.

**[Download the latest tester](https://github.com/buzzibaer/FanPlugin.Test/releases/latest)** · [Virtual Pinball integration](#virtual-pinball-integration) · [Report an issue](#reporting-a-compatibility-issue)

## Quick start

You need Windows with .NET Framework 4.7.2 or later, a Wi-Fi adapter and a video you can recognize on the fan. The tester selects existing videos only. Use the manufacturer's software to convert or upload media.

1. Download the **Release ZIP** from [Releases](https://github.com/buzzibaer/FanPlugin.Test/releases/latest). Extract everything into one folder and run `FanPlugin.Test.exe` alongside the bundled `FanPlugin.Wrapper.dll`.
2. Connect your PC to the fan's Wi-Fi and close the manufacturer's phone app. Windows may show **No Internet** on this connection.
3. Choose a [tab](#choosing-a-tab) and leave its default settings in place for the first attempt. Request the file list if the tab offers that button.
4. Choose a clip different from the one playing. Enter its **Video ID** and click **Set Video on Fan** or **Play Video**.
5. **Watch the fan.** If the expected clip appears, use **Copy PupScript Configuration** to [configure your cabinet](#virtual-pinball-integration). If it doesn't, check **Log output** and the [troubleshooting guide](#troubleshooting).

![FanPlugin.Test 1.5.0 with FanHttp selected, video ID 5 and the shared log below the controls](docmedia/fan-http.png)

## Choosing a tab

Each tab speaks a different protocol. Fan V2 and Fan V3 even share the same port, so changing the port alone won't switch between them.

| Tester control | Fan V2 | Fan V3 | Fan20320 | FanHttp |
|---|---|---|---|---|
| Default connection | TCP 5233 | TCP 5233 | TCP 20320 | HTTP 80 |
| Play by ID | Yes | Yes | Yes | Yes |
| File list | Button | Button | Automatic | Button |
| Playback status | — | — | — | Snapshot |
| Single / loop mode | Yes | Yes | — | — |
| Play last / old video | Yes | Yes | — | — |
| Power on / off | — | Yes | — | — |

**Hardware status:** A Missyou MS4 owner [confirmed](https://github.com/buzzibaer/FanPlugin.Wrapper/issues/2#issuecomment-8266364134) that Tester 1.4.0 could list files, read status and switch videos using **FanHttp** at `192.168.4.1:80` with six-digit `.bin` filenames. Fan V3 and Fan20320 have not been verified on physical hardware.

```mermaid
flowchart TD
    A[Join the fan Wi-Fi and choose a tab] --> B{File list button?}
    B -->|Yes| C[Request the file list]
    B -->|No| D[Play a known video ID]
    C -->|List received| D
    C -->|Error| E[Check the log and network settings]
    D --> F{Expected clip playing?}
    F -->|Yes| G[Record the working tab and settings]
    F -->|No| E
    E --> H[Check the ID mapping or try another tab]
```

### Video IDs and tab controls

Enter an ID from **0 to 99**. For Fan V2 and Fan V3, the number is sent directly to the fan. Verify the mapping on your device before assuming that ID `5` plays `000005.bin`.

<details>
<summary><strong>Fan V2</strong> — numeric ID and playback modes</summary>

Click **Get File List From Fan**, then **Set Video on Fan**. ID `5` sends `05`. Use **Single Video Mode** to keep one clip selected or **Loop through Videos** to cycle through clips.

![Fan V2 controls for file listing, numeric video selection and playback modes](docmedia/fan-v2.png)

</details>

<details>
<summary><strong>Fan V3</strong> — device index and power controls</summary>

Use **Get File List From Fan** and **Set Video on Fan** to test a device index. ID `5` sends index `05` using V3 commands. This tab also includes **Turn Fan ON** and **Turn Fan OFF**. Keep clear of the blades before powering on.

![Fan V3 controls including the power buttons](docmedia/fan-v3.png)

</details>

<details>
<summary><strong>Fan20320</strong> — automatic file lookup</summary>

If `000005.bin` is on the card, enter `5` and click **Play Video**. The tester finds the filename in the fan's list and sends its position for you. It caches the list for the TCP session. Changing the IP, port or either timeout resets that session. Restart the tester after changing card contents to refresh the list.

![Fan20320 showing the Play Video button and automatic file lookup note](docmedia/fan-20320.png)

</details>

**FanHttp** (pictured above): Click **Get File List**, then **Get Playback Status**. If the list includes `000005.bin`, enter `5` and click **Play Video** to request that file by name. The controls are disabled while a request runs. Click **Get Playback Status** again for a fresh reading.

In builds from the current source, **Get File List** also fills the **File from SD card** dropdown. Choose a file such as `05anglerfish.bin` and click **Play Selected File** to use its exact name without renaming it. **Play Video** still uses the six-digit ID convention, as PupScript does. Both actions check that the requested file is listed on the fan before sending a playback command.

## Network settings

Each tab has its own settings. **Server IP** is the fan's IPv4 address, typically `192.168.4.1`. Enter a port from `1` to `65535`. **Connect Timeout ms** and **Socket Timeout ms** both default to `3000`; the tester requires positive values.

The tester remembers the selected tab and each tab's valid address, port, timeouts and video ID in `%LOCALAPPDATA%\FanPlugin.Test\settings.xml`. **Reset Defaults** restores only the selected tab. Changing these settings does not reconfigure the fan itself.

If joining the fan's Wi-Fi interrupts internet access, see the [dedicated adapter and static IP guide](https://github.com/buzzibaer/FanPlugin.Wrapper#configuring-the-fan-to-static-ip).

## Troubleshooting

Commands run in the background. While a command runs, its tab's controls are disabled to prevent duplicate requests. All four tabs share **Log output**. Check the timestamp, tab, target address, action, result and elapsed time. A successful send alone cannot confirm which video appeared.

Use **Clear Log** before reproducing a problem, then **Copy Log** or **Save Log** to keep the results. The log drops older entries as it fills up. Review filenames and device details before sharing.

| What you see | What to check |
|---|---|
| `Invalid configuration` or `Invalid videoID` | Check the IP, port, positive timeouts and ID range. |
| Connection refused, even though ping works | Verify the fan's address and the selected tab's port. Ping cannot confirm that a control service is listening. |
| `Network timeout` | Check that the PC is still on the fan's Wi-Fi. Close other controllers and retry. |
| `Video ID 5 not found on fan.` | Check for `000005.bin` and restart the tester to refresh the Fan20320 list. |
| `Device rejected HTTP command.` | Try the file list and status separately. Note which action failed. |
| The wrong video plays | Check the device index on V2/V3 or the six-digit filename on Fan20320/FanHttp. |

### Reporting a compatibility issue

Copy this into a [new issue](https://github.com/buzzibaer/FanPlugin.Test/issues/new). Remove personal filenames and device identifiers from the log.

```text
Fan manufacturer, model and diameter:
Manufacturer app, version and whether it works:
Windows and FanPlugin.Test versions:
PC connected to fan Wi-Fi:
Tab, server IP and port:
Connect / socket timeouts (ms):
Action and video ID:
Expected result:
What the fan actually displayed:
Relevant log lines:
```

## Virtual Pinball integration

On the working tab, click **Copy PupScript Configuration**. Back up `pupscript_js.pup`, then replace the five configuration variables at the top with the copied lines. Keep your table's video IDs and event mappings in the script. The hardware selector follows this mapping:

| Fan V2 | Fan V3 | Fan20320 | FanHttp |
|---|---|---|---|
| `2` | `3` | `20320` | `80` |

The export includes the current IP, port and timeouts. It leaves your files untouched. In PupScript, zero for a port or timeout keeps the protocol default. Follow the [wrapper installation instructions](https://github.com/buzzibaer/FanPlugin.Wrapper#installation) for registration and event mapping.

## Building from source

On Windows, install the .NET SDK and the .NET Framework 4.7.2 Developer Pack. The tester references the wrapper project by relative path. From a common parent directory, run:

```powershell
git clone https://github.com/buzzibaer/FanPlugin.Wrapper.git
git clone https://github.com/buzzibaer/FanPlugin.Test.git
cd FanPlugin.Test
dotnet build FanPlugin.sln -c Release
```

Run `bin\Release\FanPlugin.Test.exe` from the tester repository.
