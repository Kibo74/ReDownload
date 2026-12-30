# ReDownload

A Windows desktop app for [yt-dlp](https://github.com/yt-dlp/yt-dlp), built with C#, .NET 10 and Avalonia. Paste a link, pick a quality, and download the whole video or only a part of it.

![ReDownload with a video ready to download](docs/screenshot.png)

## What it does

- Shows a video's title, length and picture before you download it
- Cuts a clip with a two-handle timeline or by typing the times
- Pauses and resumes downloads, and cleans up after cancelled ones
- Offers best quality, 1080p, MP3, or your own mix of resolution, codec, file type and yt-dlp options
- Has a dark and a light theme

## Run it from source

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download), and two programs that are not part of this repository:

1. Make a folder called `tools` next to `src`.
2. Put [`yt-dlp.exe`](https://github.com/yt-dlp/yt-dlp/releases) in it.
3. Put `ffmpeg.exe` and `ffprobe.exe` in it, together with their `.dll` files if you use a shared build. yt-dlp's documentation links to [builds that work with it](https://github.com/yt-dlp/FFmpeg-Builds).
4. Run `dotnet run --project src/App`.

To make a `ReDownload.exe` that also runs on computers without .NET, run `dotnet publish src/App -o publish`. It ends up in the `publish` folder together with your `tools`, but without `cookies.txt`.

Some sites need your login. For those, export your cookies in Netscape format and choose the file under Settings. A cookies file works like a password, so never share it or commit it. Git ignores the `tools` folder for that reason.

## How it's built

| Folder | What's in it |
| --- | --- |
| `src/Core` | Building yt-dlp commands, running them and reading their output. It doesn't know there is a window. |
| `src/App` | The Avalonia interface, using MVVM with CommunityToolkit.Mvvm. |

`Motion.axaml` holds every animation. The app leaves it out when animations are turned off in Windows.

## Privacy

ReDownload has no account, server, ads or analytics. It connects to the site you paste a link from and to wherever that site keeps its video and picture. Your settings stay on your computer, in `%AppData%\ReDownload\settings.json`.

## Use it responsibly

Download only videos that you own, that are in the public domain or openly licensed, or that you otherwise have permission to download. You are responsible for following copyright law and the terms of the site you use. ReDownload does not remove DRM.

ReDownload is an independent project. It is not affiliated with yt-dlp, FFmpeg or any video site.

## Licence

[MIT](LICENSE). Work by others is listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
