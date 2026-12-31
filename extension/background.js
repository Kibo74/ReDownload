// The only part of the extension that talks to the app. The popup asks this file to do it, because Chrome
// closes the popup as soon as the app's window comes to the front.

// BrowserConnection.cs registers the app under this name
const APP = "redownload.bridge";

/** Sends one message to the app. Resolves to { ok: true } or { ok: false, error }. */
async function ask(message) {
  try {
    return await chrome.runtime.sendNativeMessage(APP, message);
  } catch {
    // Chrome couldn't find or start the app, or got no answer from it
    return { ok: false, error: "not-connected" };
  }
}

const isLink = (text) => /^https?:\/\//i.test(text ?? "");

async function openLink(link) {
  return isLink(link) ? ask({ link }) : { ok: false, error: "not-a-link" };
}

// The menu and the shortcut have no window of their own to explain a problem in
async function openLinkOrExplain(link) {
  const { ok, error } = await openLink(link);
  if (!ok && error !== "not-a-link") chrome.tabs.create({ url: "connect.html" });
}

chrome.runtime.onInstalled.addListener(({ reason }) => {
  chrome.contextMenus.removeAll(() => {
    const title = "Open in ReDownload";
    chrome.contextMenus.create({ id: "link", title, contexts: ["link"], targetUrlPatterns: ["http://*/*", "https://*/*"] });
    chrome.contextMenus.create({
      id: "page", title, contexts: ["page", "image", "video", "audio"], documentUrlPatterns: ["http://*/*", "https://*/*"],
    });
  });
  if (reason === chrome.runtime.OnInstalledReason.INSTALL) chrome.tabs.create({ url: "connect.html" });
});

chrome.contextMenus.onClicked.addListener((info) => {
  openLinkOrExplain(info.menuItemId === "link" ? info.linkUrl : info.pageUrl);
});

chrome.commands.onCommand.addListener((command, tab) => {
  if (command === "open-page") openLinkOrExplain(tab?.url);
});

// Messages from popup.js and connect.js. Websites can't send these.
chrome.runtime.onMessage.addListener((message, _sender, reply) => {
  (message.check ? ask({ check: true }) : openLink(message.link)).then(reply);
  return true; // keeps the line open until reply is called
});
