# FanPlugin.Test

FanPlugin.Test is a standalone Windows Forms utility for testing supported fan models without Virtual Pinball software integration. No COM registration is needed.

Download and extract the tester package, then run `FanPlugin.Test.exe` from the extracted folder.

The integrated plugin is available at [FanPlugin.Wrapper](https://github.com/buzzibaer/FanPlugin.Wrapper). See its [static IP configuration guide](https://github.com/buzzibaer/FanPlugin.Wrapper#configuring-the-fan-to-static-ip) before connecting.

## Tabs

The Fan V2, Fan V3, and Fan20320 tabs provide controls for their respective protocols. Each has editable server and timeout settings.

Fan20320 plays `.bin` files already stored on the fan; for example, ID `5` selects `000005.bin`. The tester obtains the file list automatically when it first connects and caches it for that TCP session. Changing endpoint or timeout settings resets the connection, and the next playback reconnects and fetches the list again. It does not upload files.

The FanHttp tab provides:

- Editable server IP (`192.168.4.1`), server port (`80`), connect timeout (`3000` ms), and socket timeout (`3000` ms).
- Get File List and Get Playback Status actions.
- Play Video for IDs from `0` to `99`; ID `5` is passed to the wrapper as `5`, which selects `000005.bin`.

Actions run off the UI thread. Only one FanHttp action can run at a time; the FanHttp controls are disabled while it runs. Results and errors appear in the log with the model and endpoint.

## Hardware status

Fan V3, Fan20320, and FanHttp have not been verified against physical fan hardware. Confirm the model, network address, and protocol before use.
