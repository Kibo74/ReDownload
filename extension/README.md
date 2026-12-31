# ReDownload for Chrome

Opens a web page or a link in the [ReDownload](../README.md) app for Windows, with the link already filled in. The app then does the downloading.

![The extension's popup in dark and light](docs/popup.png)

## Install it

You need Chrome 116 or newer and the ReDownload app. The extension isn't in the Chrome Web Store, so you load it yourself:

1. If you installed ReDownload from a release, the `extension` folder is already next to the app. Otherwise download this repository (**Code > Download ZIP**) and unpack it somewhere it can stay. Chrome reads the files from that folder every time it starts.
2. Open `chrome://extensions` and turn on **Developer mode** in the top right corner.
3. Click **Load unpacked** and choose the `extension` folder.
4. Open ReDownload once, so Chrome knows where it is. If you move the app later, open it once more.

The page that opens after step 3 tells you when Chrome and the app are connected.

To update, replace the files and click the reload arrow on the extension's card. To remove it, click **Remove** on the card.

## Use it

- **Toolbar button:** opens the page you're on. Pin it from Chrome's puzzle-piece menu.
- **Right-click:** opens the link under the mouse, or the page if there isn't one.
- **Alt+Shift+D:** opens the page you're on. You can change it at `chrome://extensions/shortcuts`.

If the app is closed, it starts. If it's in the middle of a download, the link waits until that is done.

## What it may do

| Permission | Why it's needed |
| --- | --- |
| `activeTab` | Reads the address and title of the tab you're on, only after you click the button or press the shortcut |
| `contextMenus` | Adds **Open in ReDownload** to the right-click menu |
| `nativeMessaging` | Hands the link to the app on your computer |

It has no access to the contents of websites, your history or your cookies. See [PRIVACY.md](PRIVACY.md).

## How it works

```
popup.js, or the right-click menu
   → background.js             checks that it's a web link
   → Chrome                    starts ReDownload.exe and passes on the message
   → BrowserBridge.cs          checks the link again
   → the ReDownload window     fills it in
```

Chrome calls this [native messaging](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging). The app answers only this extension, and the only thing it accepts is one `http` or `https` link. It never accepts download options, so a website can't use the extension to change how the app behaves.

| File | What it does |
| --- | --- |
| `background.js` | The menu, the shortcut, and all contact with the app |
| `popup.*` | The window under the toolbar button |
| `connect.*` | The page that helps you connect Chrome and the app |
| `style.css` | Colours and buttons, the same as in the app |

There's no build step and there are no dependencies. The `key` in `manifest.json` is a public key. It gives the extension the same id on every computer, and the app needs that id to recognise it.

## Use it responsibly

Download only videos that you own, that are openly licensed or in the public domain, or that you otherwise have permission to download. You are responsible for following copyright law and the terms of the site you use.

This is an independent project. It is not affiliated with Google, yt-dlp or any video site. Chrome is a trademark of Google LLC.

## Licence

[MIT](LICENSE). The extension contains no code, fonts or images by others.
