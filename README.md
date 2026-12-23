# desktop critters

Tiny pixel pets that live on your Windows desktop, powered by [Fo](https://wajo.ai).

![All the critters](docs/critters.gif)

You can throw them.

![A critter being thrown](docs/throw.gif)

![Walking, jumping, being petted, falling and napping](docs/tricks.gif)

## What they do

- **Click** for a hop, **rub** with the mouse for hearts, **drag** to carry, **swing and let go** to throw.
- After a minute away they roam your screen. Come back and they panic and jump at your cursor.
- **Double-click** to chat with Fo. "Open Spotify" or "Head to google.com" happen right away. For anything else on your PC, you see the command and it only runs if you click Allow.
- **Right-click** to pick a critter, mute it, or change the settings.

## Setup

You need Windows 10 or 11, [Python 3.12+](https://www.python.org/downloads/) and the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Download the zip from Releases, unzip it, and double-click `pet.pyw`. The first time, it asks whether to start with Windows.
2. To use Fo, put your own Wajo API key in `%APPDATA%\claude-pet\fo_key.txt`. Never put it in this folder.
3. For screen teasing, install [cloudflared](https://developers.cloudflare.com/cloudflare-one/connections/connect-networks/downloads/).

From source, build the menu first with the .NET 10 SDK: `dotnet build -c Release panel`

## Screen peeking

Every 10 to 20 minutes the pet says "\*peeks\*", takes a screenshot of the monitor you're using, and lets Fo see it through a random Cloudflare link that lasts 90 seconds at most. Fo sees everything on that monitor. It only happens if you've added a Fo key, and you can turn it off in the right-click menu.

## Add your own

Right-click and pick **+ Add your own critter**, then choose any picture. A plain background is cut out for you. Busy photo backgrounds are left alone, so those work best with the background already removed.

Your critters stay on your PC in `skins/`, which git ignores. Delete a file there to remove its critter.

## For tinkering

`python pet.pyw --check` runs the self-check. `python tools/make_gifs.py` redraws the GIFs (needs Pillow).
