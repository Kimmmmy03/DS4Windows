# Forza Horizon 6 adaptive triggers

Updated: 2026-12-13 23:02

This feature turns local Forza Data Out telemetry into adaptive trigger effects on connected DualSense controllers. It is on by default and can be disabled in DS4Windows Settings under Forza Horizon 6. While the service is running, DS4Windows checks for the process `forzahorizon6` every 5 seconds and listens for telemetry only while the game runs. Stopping it, leaving a race, or receiving no valid packet for one second restores the profile's trigger effects.

In the game, open Settings > HUD and Gameplay > Data Out. Turn Data Out on once in the game, set IP to 127.0.0.1, and set the port to the DS4Windows setting (default 20055). Change the port before enabling the checkbox. Allowed ports are 1024–65535; ports 5200–5300 are used by the game itself. The Xbox app version was tested on 2026-12-13 and needed no Windows loopback exemption. The Steam version has not been tested.

Only 324-byte packets are accepted. The offsets below come from a community project, not the official Forza page. Multibyte values are little endian; nonfinite slip or speed values are rejected.

| Byte offset | Value |
|---|---|
| 0 | Race active, signed 32-bit integer |
| 84, 88, 92, 96 | Tire slip ratios, 32-bit floats; largest absolute value is used |
| 256 | Speed in m/s, 32-bit float |
| 315 | Accelerator, byte |
| 316 | Brake, byte |
| 319 | Gear, byte; 0 is reverse, 11 is ignored while shifting |

| Trigger and condition | Effect |
|---|---|
| R2: gear changes from the last non-11 gear | Vibration(30, 180, 0) for 90 ms; first gear after reset causes no kick |
| R2: accelerator > 25 and slip > 1 | Vibration(35, amplitude, 0) |
| R2: otherwise, speed below 1 m/s | No effect |
| R2: otherwise | Resistance(40, 30) |
| L2: brake > 40, speed > 3 m/s, slip > 1 | Vibration(20, amplitude, 0) |
| L2: otherwise, speed below 1 m/s | No effect |
| L2: otherwise | Resistance(20, brake strength) |

Tuning constants: slip amplitude rises linearly from 40 at slip 1 to 200 at slip 3 and above. Brake strength is 30 + 150 × brake / 255. Slip amplitude and brake strength are rounded down to multiples of 16; the fixed gear kick amplitude of 180 and normal R2 resistance strength of 30 are unchanged. Resistance uses mode 0x01; vibration uses mode 0x06. Effects are applied when changed, at most once every 33 ms, and an unchanged effect is sent again every second so a controller connected while driving gets it; pending changes wait for the next packet. Silence releases effects after 1000 ms.
