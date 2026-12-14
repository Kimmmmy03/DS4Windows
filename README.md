# DS4Windows

Use a DualShock 4, DualSense, Switch Pro or JoyCon controller on Windows as if it were an Xbox 360 controller, so it works in many more games.

This is a community fork of [ds4windowsapp/DS4Windows](https://github.com/ds4windowsapp/DS4Windows), which continues the work of Jays2Kings, Ryochan7 and schmaldeo. It is not affiliated with Sony, Microsoft or Nintendo.

![Controllers page, dark theme](doc/images/controllers-dark.png)

| Light theme | Profiles |
|---|---|
| ![Controllers page, light theme](doc/images/controllers-light.png) | ![Profiles page](doc/images/profiles-dark.png) |

![Profile editor with the DualSense drawing](doc/images/editor-dark.png)

*Screenshots show sample controllers.*

## Contents

- [What is new in 4.0.0](#what-is-new-in-400)
- [Download](#download)
- [Requirements](#requirements)
- [Getting started](#getting-started)
- [Forza Horizon 6 adaptive triggers](#forza-horizon-6-adaptive-triggers)
- [Troubleshooting](#troubleshooting)
- [Build from source](#build-from-source)
- [Contributing](#contributing)
- [Credits](#credits)
- [License](#license)

## What is new in 4.0.0

- **New interface** with light and dark themes, and icons that stay sharp at any display scale. A few smaller windows still have their old layout.
- **Controller drawings** of the DualSense and DualShock 4 on the Controllers page, in the connect popup and in the profile editor. In the editor, click a button on the drawing to change what it does.
- **Battery percentage** corrected for DualShock 4 and DualSense: 80% no longer shows as 100%.
- **Forza Horizon 6 adaptive triggers** on a DualSense, through the game's own Data Out feature. See [how to set it up](#forza-horizon-6-adaptive-triggers).
- **Touchpad profile switching** no longer clicks or moves the cursor. Fix by [POD-io](https://github.com/POD-io), from [schmaldeo/DS4Windows#102](https://github.com/schmaldeo/DS4Windows/pull/102).
- **Startup:** the app starts in the tray and starts with Windows by default (you can turn this off in Settings). A small popup shows when a controller connects.
- **Short disconnects:** the virtual controller stays for 10 seconds after a controller disconnects.
- **Driver installers** are checked before they are started.
- **.NET 10** is now used. It is included in the single `DS4Windows.exe`.
- **English only:** the translations were removed from this fork.

## Download

Get `DS4Windows.exe` from the [latest release](https://github.com/Kimmmmy03/DS4Windows/releases/latest). It is one 64-bit file with everything inside, including .NET. Windows may show a SmartScreen warning, because the file is not signed.

You can also [build it from source](#build-from-source).

## Requirements

- Windows 10 or newer
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), only for the zip downloads. The single `DS4Windows.exe` has it inside.
- Visual C++ 2015-2022 Redistributable ([x64](https://aka.ms/vs/17/release/vc_redist.x64.exe) or [x86](https://aka.ms/vs/17/release/vc_redist.x86.exe))
- [ViGEmBus](https://github.com/nefarius/ViGEmBus) driver (DS4Windows can install it for you)
- A supported controller. Only first-party hardware is supported.
- A USB cable, the Sony Wireless Adapter, or Bluetooth 4.0 or newer with the Microsoft Bluetooth driver

## Getting started

1. Put `DS4Windows.exe` in a folder of its own. There is no installer.
2. Run `DS4Windows.exe` and follow the welcome window to install the ViGEmBus driver.
3. Connect the controller by USB, or pair it in the Windows Bluetooth settings.
4. Click the tray icon to open the window, then choose or edit a profile.

## Forza Horizon 6 adaptive triggers

With a DualSense, L2 gets stiffer as you brake, both triggers vibrate when the tires slip, and R2 gives a short kick when you change gear.

You need a DualSense and DS4Windows running. The feature is on by default. There is no separate profile to choose: the effects work on top of your current profile, and only while you drive.

Set it up once in the game:

1. Open **Settings > HUD and Gameplay > Data Out**.
2. Set the IP address to `127.0.0.1`.
3. Set the port to `20055`.
4. Turn **Data Out** on. Do this last, after the port is set.
5. Start driving. DS4Windows shows a small popup when the first data arrives.

If the triggers do not change:

- Make sure you are driving. The game sends no data in menus.
- Check that the port in the game is the same as in DS4Windows, under **Settings > Forza Horizon 6**, and that the feature is turned on there.
- Turn Data Out off and on again after changing the port.
- Look for "Forza trigger listener started" on the Log page. It appears a few seconds after the game starts.

Tested with the Xbox app version of the game and a DualSense over USB. The Steam version and Bluetooth have not been tested. The [technical notes](doc/dev/forza_triggers.md) describe the data format and the effects.

## Troubleshooting

- **A game reacts twice to one button:** turn off **PlayStation Configuration Support** and **Xbox Configuration Support** in Steam.
- **Bluetooth does not work:** CSR Bluetooth drivers do not work with the DualShock 4; use the Microsoft driver. Toshiba adapters are not supported.
- **Delay over Bluetooth:** turning off **Enable output data** in the profile can help, but it also turns off the lightbar and rumble.
- **Something else:** the Log page in the app shows what went wrong.

## Build from source

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Clone or download this repository, then run these commands in its folder:

```bash
dotnet build DS4WindowsWPF.sln -c Release -p:Platform=x64
dotnet test DS4WindowsTests/DS4WindowsTests.csproj -p:Platform=x64
```

To build one `DS4Windows.exe` with everything inside, including .NET:

```bash
dotnet publish DS4Windows/DS4WinWPF.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -o ./bin/one-file
```

The ViGEmBus driver is still installed separately.

## Contributing

Pull requests are welcome. Keep each one to a single change, run the tests before you send it, and make sure saved profiles from older versions still load. The [profile version notes](doc/dev/profile_version_info.md) explain how the profile format changes.

## Credits

- [Jays2Kings](https://github.com/Jays2Kings) and Ryochan7: the original DS4Windows
- [schmaldeo](https://github.com/schmaldeo/DS4Windows): button debouncing, the stick drift tool and later maintenance
- [sunnyqeen](https://github.com/sunnyqeen): pitch and roll simulation for the DualShock 3
- [POD-io](https://github.com/POD-io): touchpad profile switching fix
- Everyone listed in [contributors.txt](contributors.txt)

## License

DS4Windows is licensed under the GNU General Public License version 3. See [LICENSE.txt](LICENSE.txt) and [NOTICE.txt](NOTICE.txt).
