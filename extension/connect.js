const steps = document.getElementById("steps");
const connected = document.getElementById("connected");
const button = document.getElementById("check");
const note = document.getElementById("note");
let checking = false;

async function check() {
  if (checking || !connected.hidden) return;
  checking = true;
  const { ok } = await chrome.runtime.sendMessage({ check: true });
  checking = false;

  steps.hidden = ok;
  connected.hidden = !ok;
  if (ok) connected.querySelector("h1").focus(); // screen readers continue from here
  return ok;
}

button.onclick = async () => {
  note.textContent = "Checking…";
  if (!(await check())) note.textContent = "Not connected yet.";
};

// Coming back from the app is the last step, so check by itself
window.addEventListener("focus", check);
check();

// Chrome leaves the shortcut empty if another extension already uses it
const [command] = (await chrome.commands.getAll()).filter(({ name }) => name === "open-page");
if (command?.shortcut) document.getElementById("shortcut").textContent = command.shortcut;
