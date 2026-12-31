const title = document.getElementById("title");
const address = document.getElementById("address");
const button = document.getElementById("open");
const note = document.getElementById("note");

// "activeTab" lets the extension see this one tab, and only because you clicked its button
const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });

if (/^https?:\/\//i.test(tab?.url ?? "")) {
  const { host, pathname, search } = new URL(tab.url);
  title.textContent = tab.title || host;
  address.textContent = host.replace(/^www\./, "") + (pathname === "/" ? "" : pathname) + search;
  address.title = tab.url;
  button.disabled = false;
  button.onclick = openPage;
} else {
  title.textContent = "Nothing to open here";
  address.hidden = true;
  note.textContent = "Go to a page with a video and try again.";
}

async function openPage() {
  button.disabled = true;
  button.textContent = "Opening…";
  const { ok, error } = await chrome.runtime.sendMessage({ link: tab.url });

  if (ok) {
    button.textContent = "Opened";
    button.classList.add("done");
    setTimeout(() => window.close(), 900);
    return;
  }

  button.disabled = false;
  note.classList.replace("quiet", "error");
  if (error === "not-connected") {
    note.textContent = "Chrome can't reach the app yet.";
    button.textContent = "Connect ReDownload";
    button.onclick = () => {
      chrome.tabs.create({ url: "connect.html" });
      window.close();
    };
  } else {
    note.textContent = "ReDownload didn't answer. Close the app and try again.";
    button.textContent = "Try again";
  }
}

// Enter works right away, without a focus ring around the button every time the popup opens
document.addEventListener("keydown", (e) => {
  if (e.key === "Enter" && document.activeElement === document.body) button.click();
});
