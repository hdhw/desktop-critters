import base64
import json
import os
import re
import subprocess
import time
import urllib.request
from pathlib import Path

URL = "https://mcp.api.wajo.ai/fo"
KEY_FILE = Path(os.environ["APPDATA"]) / "claude-pet" / "fo_key.txt"
CONTEXT = (
    "[Sent from a desktop pet, a small critter on the user's Windows PC. Reply in a sentence or two, casual and cute. "
    "If the request needs something done or looked up on the PC, include exactly one ```powershell code block. "
    "The pet shows it to the user, runs it in Windows PowerShell 5.1 only if they allow it, and sends you the output. "
    "Never claim it ran before you see output. Without a PC task, include no code block.]\n\n"
)


def parse_event(raw):
    messages = [json.loads(line[5:]) for line in raw.splitlines() if line.startswith("data:")]
    message = next(m for m in messages if "result" in m or "error" in m)
    if "error" in message:
        raise RuntimeError(message["error"].get("message", "Fo returned an error"))
    result = message["result"]
    if result.get("isError") or "structuredContent" not in result:
        raise RuntimeError(" ".join(c.get("text", "") for c in result.get("content", [])) or "Fo returned an error")
    return result["structuredContent"]


def call(tool, arguments):
    body = {"jsonrpc": "2.0", "id": 1, "method": "tools/call", "params": {"name": tool, "arguments": arguments}}
    request = urllib.request.Request(URL, json.dumps(body).encode(), {
        "Authorization": "Bearer " + KEY_FILE.read_text().strip(),
        "Content-Type": "application/json",
        "Accept": "application/json, text/event-stream",
        "User-Agent": "desktop-pet",
    })
    with urllib.request.urlopen(request, timeout=90) as response:
        return parse_event(response.read().decode("utf-8"))


def ask(text, conversation=None, context=CONTEXT):
    where = {"conversationId": conversation} if conversation else {"newConversation": True}
    reply = call("ask_fo", {"message": context + text, **where})
    conversation = reply.get("conversationId", conversation)
    deadline = time.monotonic() + 600
    while reply["status"] == "working":
        if "waiting for" in json.dumps(reply).lower() and reply.get("progress"):
            return reply["progress"], conversation
        if time.monotonic() > deadline:
            return "still working on it! ask me again in a bit", conversation
        time.sleep(1)
        reply = call("get_fo_reply", {"conversationId": conversation})
    return reply.get("response") or reply.get("progress") or "Fo couldn't finish that one", conversation


# Only a single, clearly fenced block is offered, and pet.pyw runs it only after a click on Allow.
def split_command(text):
    blocks = re.findall(r"```(?:powershell|ps1)\s*\n(.*?)```", text, re.S | re.I)
    said = re.sub(r"```(?:powershell|ps1)\s*\n.*?```", "", text, flags=re.S | re.I).strip()
    return said, blocks[0].strip() if len(blocks) == 1 else None


def run(command):
    script = "$ProgressPreference='SilentlyContinue'\n[Console]::OutputEncoding=[Text.Encoding]::UTF8\n" + command
    encoded = base64.b64encode(script.encode("utf-16-le")).decode()
    try:
        done = subprocess.run(
            ["powershell.exe", "-NoProfile", "-NonInteractive", "-OutputFormat", "Text", "-EncodedCommand", encoded],
            stdin=subprocess.DEVNULL, capture_output=True, timeout=120, creationflags=subprocess.CREATE_NO_WINDOW)
    except subprocess.TimeoutExpired:
        return "Timed out after 2 minutes."
    return f"Exit code {done.returncode}\n" + (done.stdout + done.stderr).decode("utf-8", "replace").strip()
