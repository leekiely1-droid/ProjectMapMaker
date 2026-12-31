# LCK Map Maker

Brings maps from **your own copies** of GTA IV and GTA V into **your own** GTA 6, as solid islands in the sea. With it we ported all of Liberty City, all of Los Santos, North Yankton and Cayo Perico.

**There are no maps and no game files in here.** You build the maps yourself, from games you own.

## Read this first

**Opening `LCKMapMaker.exe` does not make a map.** It only opens a small window for looking at one block of GTA IV. The real work is done by about 500 scripts that run in the right order, and **Claude runs them for you**. This folder is a project for Claude: it holds the program, its source code, all the research, and the notes about what works and what does not.

## What you need

| | |
|---|---|
| Windows 10 or 11 | |
| Claude with Claude Code | the desktop app (Code tab) or the command line |
| GTA 6 that starts from a `MyDevKit-play` folder | |
| VISE, in `MyDevKit-play\bin` | loads the maps |
| s21carloader, in `MyDevKit-play\mods` | the Map Maker reads your game through its `s21build.exe` |
| GTA IV, for Liberty City | your own copy |
| GTA V, for Los Santos, North Yankton, Cayo Perico | your own copy, the older PC version (Legacy) |
| OpenIV | to extract the map files |
| OpenRage | to take two small files out of your own GTA 6 |
| Python 3 with Pillow, and Git for Windows | Claude can help you install them |
| Disk space | a finished Los Santos is 28 GB, Liberty City 10 GB; have twice that free |

None of these are included. Get each one from its own maker.

## How to start

1. Download this folder and put it **next to** your `-play` folder, like this:
   ```
   C:\Mods\-play
   C:\Mods\LCKMapMaker
   ```
   Use a place without spaces in the name.
2. Extract the map files of the map you want with OpenIV (see below).
3. Open Claude Code and **select this folder as your project folder**.
4. Tell Claude: *"Read CLAUDE.md, set the project up for my PC, and build North Yankton."*
5. Claude asks for your folders, builds the map, checks it and tells you when to start the game.

**Start with North Yankton.** It is the smallest map and is built in about a minute. When it stands in your game, you know that everything works.

## Which map files to extract

Extract with OpenIV into a folder of your own. "Extract" gives you the files as they are; do not use "Export to openFormats".

| Map | From | What |
|---|---|---|
| North Yankton | GTA V | everything that starts with `prologue`, and its props |
| Los Santos | GTA V | one district at a time, for example `sc1_`, `dt1_`, `hw1_`, `bh1_`, `kt1_`, `vb_`, `sm_`, `ch1_`, `ap1_`, `po1_`, `cs1_` ... and the shared props, roads and textures |
| Cayo Perico | GTA V with the Cayo Perico update | the `h4_` map files |
| Liberty City | GTA IV | the `.img` files of the map areas, and the shared props and textures (`gtxd.img`) |

You will not get everything the first time. When something is missing, Claude tells you its name, you extract it, and Claude goes on.

## Good to know

- **It takes time.** The first Liberty City and Los Santos took several days of building, looking and fixing. The recipes are here now, so yours goes faster, but you still have to walk around in the map and tell Claude what you see. Screenshots help a lot.
- **All four maps together** use 3,892 of about 4,097 models the game has room for. A fifth big map does not fit beside them.
- **The edge of the world:** Los Santos stands so far west that GTA 6 kills you there. You need a mod that takes the world limits away. It is not part of this project.
- **Close the game** before a map is installed.
- Our own mod menu is not included. How to get to the maps is in `CLAUDE.md`.

## Rules

- Use only games you own.
- **Do not upload finished maps.** They are made from Rockstar's files. Share this Map Maker instead.
- This is a free fan project. It has nothing to do with Rockstar Games or Take-Two Interactive.

## Licence

GPL-3.0, see `LICENSE`. You may use, change and share it. If you share it, share the source too, under the same licence, and keep the credits in `CREDITS.md`. There is no warranty.
