import json
import os
import re
import subprocess

import fo

FOLDERS = {"downloads": "Downloads", "documents": "Personal", "pictures": "My Pictures", "desktop": "Desktop", "videos": "My Video", "music": "My Music"}
SITE = re.compile(r"(?:https?://)?(?:[a-z0-9-]+\.)+[a-z]{2,}(?::\d+)?(?:[/?#]\S*)?", re.I)
FILE = re.compile(r"[^/]+\.(?:txt|pdf|docx?|xlsx?|pptx?|png|jpe?g|gif|mp[34]|zip|exe|msi|bat|cmd|ps1|py|js|json|md|html?)", re.I)


def parse(text):
    match = re.fullmatch(r"(?:please\s+|can you\s+)?(open|launch|start|head to|go to|visit)\b[\s,:]*(.+?)[\s!.?]*(?:\bplease\b[\s!.?]*)?", text.strip(), re.I)
    if not match:
        return None
    verb, target = match[1].lower(), re.sub(r"^(?:up|the|my)\s+", "", match[2], flags=re.I)
    if SITE.fullmatch(target) and not FILE.fullmatch(target):
        return "site", target if re.match(r"https?://", target, re.I) else "https://" + target
    if verb in ("head to", "go to", "visit"):
        return None
    folder = re.sub(r"\s+folder$", "", target.lower())
    return ("folder", folder) if folder in FOLDERS else ("app", target)


def pick(apps, wanted):
    wanted = wanted.lower()
    apps = [a for a in apps if "uninstall" not in a["Name"].lower()]
    for test in (lambda n: n == wanted, lambda n: n.startswith(wanted), lambda n: re.search(rf"\b{re.escape(wanted)}\b", n)):
        found = [a for a in apps if test(a["Name"].lower())]
        if found:
            return min(found, key=lambda a: len(a["Name"]))


def explore(place):
    subprocess.Popen(["explorer.exe", "shell:" + place])


# These run without asking, so they are limited to installed apps, known folders and http(s) sites.
def act(text):
    action = parse(text)
    if not action:
        return None
    kind, target = action
    if kind == "site":
        os.startfile(target)
        return f"off to {target} :3"
    if kind == "folder":
        explore(FOLDERS[target])
        return f"opened {target}!"
    listing = fo.run("ConvertTo-Json -Compress @(Get-StartApps | Select-Object Name, AppID)")
    start = listing.find("[")
    app = pick(json.loads(listing[start:]), target) if start >= 0 else None
    if not app:
        return None
    explore("AppsFolder\\" + app["AppID"])
    return f"opened {app['Name']}!"
