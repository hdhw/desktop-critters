# desktop critters

Tiny pixel pets that live on your Windows desktop, powered by [Fo](https://wajo.ai). One .exe, nothing else to install.

![All 42 critters](docs/critters.gif)

You can throw them.

![A critter being thrown](docs/throw.gif)

They have their own TV channel. It's not good TV.

![Critters putting on a cooking show inside a little pixel TV](docs/show.gif)

They stack up. It never lasts.

![Critters climbing into a tower that topples](docs/tower.gif)

They have outfits.

![Critters in hats, glasses, scarves and bow ties](docs/wardrobe.gif)

They make noises, talk to each other, and remember who their friends are.

![Two besties chatting](docs/talk.gif)

They have beef.

![Two critters staring, brawling in a dust cloud, and making up](docs/fight.gif)

![Eating, rolling, breathing fire, sliding, walking, jumping, dancing and more](docs/tricks.gif)

## Get one

Download `DesktopCritters.exe` from Releases and double-click it. It needs 64-bit Windows 10 or 11. The first time, it asks whether to start with Windows.

The exe isn't signed, so Windows may warn you the first time you open it.

## What they do

- **Click** for a hop, **rub** with the mouse for hearts, **drag** to carry, **swing and let go** to throw. They land on their side, wobble, and hop back up while a friend freaks out (or an enemy laughs).
- Their eyes follow your cursor, and now and then they dance, yawn, sneeze, twirl, blow bubbles, get hiccups or the zoomies, or meet a butterfly.
- Each one has its own trick: bunnies hop, bees fly, the penguin belly-slides, the donut rolls.
- Sometimes they pull out a food bowl. Click to feed them, or don't. There's no penalty.
- Bring out up to 12 at once, or let the menu surprise you. They cuddle with friends and throw dance parties. They chat, and every pair is somewhere between enemies and besties. Right-click one to see how it feels about the others on screen.
- If one stares at another too weirdly, they may fight. Most make up, but enemies hold a grudge. Pick one up to break it up, or turn on **Play nice** in the menu.
- Right-click one and pick **Dress up** for hats, glasses and neckwear. In December they start out in Santa hats. Your own pictures can wear hats too.
- **Do something!**, **Dance party**, **Critter tower**, **Parade** and **Play tag** in the menu make things happen right away. They also do it all on their own.
- **Watch a show** in the menu and a little TV pops up. Two or three critters put on costumes and act out one of 10 shows, from a cooking show to court, while everyone else sits outside and watches. Grab an actor to take it off the air. Clicks go through the TV. Every so often one airs by itself while you're not touching the PC.
- **Infinite TV** plays one show after another until you pick **Turn off TV**, or until you haven't touched the PC for 20 minutes. With a Fo key and screen peeking on, Fo keeps writing new episodes, some of them about your day. Otherwise you get reruns of the 20 built-in ones.
- After a minute away they roam your screen. Come back and they panic and jump at your cursor.
- **Right-click** to choose critters, give a snack, turn off their noises, mute them completely, or change the settings. Opening the exe again also brings up the menu.

## Chat with Fo

![The chat in light and dark mode](docs/chat.png)

**Double-click** a critter to chat. The moon button turns on dark mode. The first time, paste in your own Wajo API key. It's saved in plain text in `%APPDATA%\claude-pet` on your PC.

"Open Spotify" or "Head to google.com" happen right away. For anything else on your PC, you see the command and it only runs if you click Allow.

## Screen peeking

A minute or two after it starts, and then every 10 to 20 minutes, a critter says "\*peeks\*", takes a screenshot of the monitor you're using, and lets Fo see it through a random Cloudflare link that lasts 90 seconds at most. With one critter out, Fo writes a tease. With more, Fo writes a few chats about what you're doing and other things, and gets the critters' names, relationships and recent fights too. Fo sees everything on that monitor. This needs a Fo key and [cloudflared](https://developers.cloudflare.com/cloudflare-one/connections/connect-networks/downloads/), and you can turn it off in the right-click menu. When a show starts or the critters get new chats, Fo may also write a few new TV episodes. For that it gets the last chats about you, but no new screenshot. With peeking off, nothing is sent, and the critters use their built-in chats and episodes. Without cloudflared, a group still gets chats from Fo, just not about your screen.

## Add your own

Right-click and pick **+ Add your own critter**, then choose any picture. A plain background is cut out for you. Busy photo backgrounds are left alone, so those work best with the background already removed.

Your critters stay on your PC in `%APPDATA%\claude-pet\skins`. Delete a file there to remove its critter.

## For tinkering

You need the .NET 10 SDK.

- `dotnet publish -c Release -o dist` builds the exe.
- `DesktopCritters.exe --check` runs the self-check. It exits with 0 if all is well.
- `DesktopCritters.exe --previews <folder>` draws the frames for the pictures above.
