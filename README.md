# FanPlugin.Test

# FanPlugin.Test

FanPlugin.Test is a standalone Windows Forms utility for testing supported fan models without the full application integration.

## Tabs

The Fan V2, Fan V3, and Fan20320 tabs provide controls for their respective protocols. Each has editable server and timeout settings. Fan20320 plays `.bin` files already stored on the fan; for example, ID `5` selects `000005.bin`. It does not upload files.

The FanHttp tab provides:

- Editable server IP (`192.168.4.1`), server port (`80`), connect timeout (`3000` ms), and socket timeout (`3000` ms).
- Get File List and Get Playback Status actions.
- Play Video for IDs from `0` to `99`; ID `5` is sent as `000005`.

Actions run off the UI thread and are serialized. Results and errors appear in the log with the model and endpoint. The log does not include credentials or other sensitive settings.

## Hardware status

These controls have not been verified against physical fan hardware. Confirm the model, network address, and protocol before use.
