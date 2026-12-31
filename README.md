# ReDownload

A Windows desktop app for [yt-dlp](https://github.com/yt-dlp/yt-dlp), built with C#, .NET 10 and Avalonia. Paste a link, pick a quality, and download the whole video or only a part of it.

![ReDownload with a video ready to download](docs/screenshot.png)

## What it does

- Shows a video's title, length and picture before you download it
- Cuts a clip with a two-handle timeline or by typing the times
- Pauses and resumes downloads, and cleans up after cancelled ones
- Offers best quality, 1080p, MP3, or your own mix of resolution, codec, file type and yt-dlp options
- Gets yt-dlp and ffmpeg for you, and updates yt-dlp with one click
- Has a dark and a light theme
- Opens links straight from Chrome, with the [extension](extension/README.md) in this repository

## Install

1. Download the newest zip from [Releases](https://github.com/Kibo74/ReDownload/releases) and unpack it into a folder where it can stay, such as one in Documents.
2. Open `ReDownload.exe`. It isn't signed, so Windows may warn you the first time. Click **More info**, then **Run anyway**.
3. Click **Download yt-dlp and ffmpeg**. The app gets both from the [yt-dlp](https://github.com/yt-dlp/yt-dlp) and [FFmpeg-Builds](https://github.com/yt-dlp/FFmpeg-Builds) pages and puts them in a `tools` folder next to itself.

You need 64-bit Windows, but not .NET.

## Run it from source

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download). Run `dotnet run --project src/App`, and let the app download yt-dlp and ffmpeg.

To use your own copies, put `yt-dlp.exe`, `ffmpeg.exe` and `ffprobe.exe` in a folder called `tools` next to `src`, together with ffmpeg's `.dll` files if it has any. Every build then copies them.

To make a `ReDownload.exe` that also runs on computers without .NET, run `dotnet publish src/App -o publish`. It ends up in the `publish` folder, together with your `tools` if you have them, but without `cookies.txt`.

To make the zip for a release, run this in PowerShell afterwards. It leaves out `tools`, because yt-dlp and ffmpeg have their own licences.

```powershell
Compress-Archive publish\ReDownload.exe, LICENSE, THIRD-PARTY-NOTICES.md, extension publish\ReDownload-1.0.0.zip
```

Some sites need your login. For those, export your cookies in Netscape format and choose the file under Settings. A cookies file works like a password, so never share it or commit it. Git ignores the `tools` folder for that reason.

If a site stops working, an old yt-dlp is the most likely reason. **Update yt-dlp** under Settings gets the newest version.

## Connect it to Chrome

The [extension](extension/README.md) adds **Open in ReDownload** to Chrome's toolbar and right-click menu. Open ReDownload once, then load the `extension` folder in Chrome. Its README has the steps.

If you move the app to another folder, start it once so that Chrome can find it again.

## How it's built

| Folder | What's in it |
| --- | --- |
| `src/Core` | Getting yt-dlp and ffmpeg, building yt-dlp commands, running them and reading their output. It doesn't know there is a window. |
| `src/App` | The Avalonia interface, using MVVM with CommunityToolkit.Mvvm. |
| `extension` | The Chrome extension, in plain JavaScript. |

A link from Chrome travels like this:

```
extension → Chrome → BrowserBridge → SingleInstance → MainViewModel.OpenLink
```

- **`BrowserBridge`** is `ReDownload.exe` started by Chrome without a window. It takes one link, passes it on and quits.
- **`BrowserConnection`** tells Chrome where the app is and which extension may use it.
- **`SingleInstance`** keeps the app to one window. A second start hands its link to the first.

`Motion.axaml` holds every animation. The app leaves it out when animations are turned off in Windows.

## Privacy

ReDownload has no account, server, ads or analytics. It connects to the site you paste a link from and to wherever that site keeps its video and picture. Downloading or updating yt-dlp and ffmpeg connects to GitHub. Your settings stay on your computer, in `%AppData%\ReDownload\settings.json`.

The app also tells Chrome where it is, so the extension can open it. For that it writes `%LocalAppData%\ReDownload\browser-bridge.json` and one registry entry each time it starts. To remove both after you delete the app, delete that file and run:

```
reg delete "HKCU\Software\Google\Chrome\NativeMessagingHosts\redownload.bridge" /f
```

The extension has its own [privacy page](extension/PRIVACY.md).

## Use it responsibly

Download only videos that you own, that are in the public domain or openly licensed, or that you otherwise have permission to download. You are responsible for following copyright law and the terms of the site you use. ReDownload does not remove DRM.

ReDownload is an independent project. It is not affiliated with yt-dlp, FFmpeg, Google or any video site.

## Licence

[MIT](LICENSE). Work by others is listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
