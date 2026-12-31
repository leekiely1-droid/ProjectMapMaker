# LCK Map Maker: instructions for Claude

You run this project for its owner. The owner has GTA 6, extracted map files, and usually no programming experience. Speak plainly, say what to look at in game, and never call something fixed that nobody has seen in game.

## What it does
Reads maps of GTA IV / GTA V that the owner extracted from their own games, cuts them into solid tiles (`.zdr`: model + pictures + collision in one file) and writes a script that puts each tile in its place in the sea of GTA 6.

- `LCKMapMaker.exe` is the builder. You call it with `--city` (through `research/city.sh` for GTA IV, `research/city5.sh` for GTA V). Its window alone makes no map.
- `ProjectMapPorter.txt` holds the full working notes, newest in the upper half. **Search it before you try something**: most problems (invisible, not solid, flicker, holes, crashes) were met and solved there. "Things learned the hard way" and "Checks to run every time" are sections of it.
- Folders like `ls9a`, `ls17_kaa`, `n4`, `y4` are recipes (`slots.txt`) of the pieces of a map. The meaning of each word in a recipe: `source/MapCity.cs`.

## Rules
1. Game files are only read, never changed. Do not break encrypted archives; the owner extracts with OpenIV.
2. Never put Rockstar's files or finished maps into anything that is shared or uploaded. Say so if the owner wants to.
3. Close the game before you install. Check: `tasklist | grep -i 'scarlett\|mydevkit\|gta6'`. Never stop it yourself.
4. Keep the version that works until the owner has seen the new one in game. Ask before you delete it.
5. Do not download or run anything from the internet without the owner's yes.

## First session
1. Check: Python 3 (`python --version`), Pillow (`python -c "import PIL"`), Git Bash, `C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe`.
2. Ask the owner for the folders, copy `settings.example.txt` to `settings.txt`, fill it in, run `python setup.py`. The scripts carry marks (two at-signs, a name, two at-signs) where a folder belongs; setup.py replaces them. An empty answer leaves its marks open: fill it in later and run setup.py again. `python setup.py check` shows what is missing.
3. `bash build_tools.sh` builds the small check programs from source. (`source/build-mapmaker.cmd` rebuilds the main program.)
4. `bash get_stock.sh <openrage.exe>` takes two small files out of the owner's GTA 6. See `NEEDED-GAME-FILES.txt`.
5. Build North Yankton first.

## North Yankton, step by step
```
bash research/joiny.sh                          # builds y4 (map), d1 and d2 (bank depot), joins them in y5, makes types file and script
python research/check_own.py y5/install         # must say 0 bad
python research/wide.py look y5/install         # must say too small: 0
for f in y5/install/*.zdr; do python research/raytest_own.py $f; done     # solid? "wrong: 0" for every tile; run several at once
bash research/slots.sh                          # room for models left?
```
`log.txt` and `slots_missing.txt` of a piece name the models and pictures that were not in the export. Ask the owner to extract those, then build again.

Install (game closed): copy `y5/install/*.zdr`, `*.ztyp` and `own.txt` to `../MyDevKit-play/bin/mods/stream/GTAMULTIVERSE/lckmap_yankton/`, and `y5/scripts/lckmap_yankton.luau` to `../MyDevKit-play/bin/scripts/`. In game Ctrl+Alt+N goes there and back. What the script does stands in `bin/vise.log` under `[LCK Yankton]`.

## Liberty City, a first small piece (tested on a fresh copy)
Needs `research/gta4` (the lists, see `NEEDED-GAME-FILES.txt`) and `GTA4EXPORT`. Eight tiles of Broker in a few seconds:
```
bash research/city_b.sh bka 640 905 -960 -413.333 364 -6848 115
for f in bka/install/*.zdr; do python research/raytest_own.py $f; done
python research/mkmap.py bka/install lckt_types 1500 && python research/check_own.py bka/install
```

## The other maps
| Map | Our place = game place + | Recipe | Join and script |
|---|---|---|---|
| Liberty City | 364, -6848, 115 | j1, m*, n*, x*, s*, w*, bk* (`research/city.sh`, `city_b.sh`) | `research/join*.sh`, `research/mkscript.py` |
| Los Santos | -12200, 2000, 0 | ls2* to ls17*, li*, lsk* (`research/build*.sh`, `ls17/build.sh`) | `research/joinls.sh`, `research/mksantos.py` |
| Cayo Perico | -2100, 12800, 0 | ls18* (`ls18/build.sh`, `ls18/rooms.sh`) | `ls18/join.sh`, `ls18/mkcayo.py` |
| North Yankton | -1210, 1800, -64 | y4, d1, d2 | `research/joiny.sh` |

Lines that start with BUILD in the notes give the exact order. Do one district at a time and let the owner walk through it before the next.
A spot to land, for any teleport: Liberty City 1464 -6744 149.5, Los Santos -12070 640 28.3, Cayo Perico 2340 8300 3.2, North Yankton 2080 -3040 46.8.
Scripts that join a map want all pieces of it to be built. Scripts called `install.sh` and `INSTALL.ps1` compare with backups of the first owner's PC: read them, but install by copying as above.

## A map that is not in here yet
Make a recipe with `python research/mkls.py <folder/slots.txt> <prefix> x0 x1 y0 y1 <tile size>` (96 to 192 m), build with `city5.sh <folder> x0 x1 y0 y1 dx dy dz`, make the types file with `research/mkmap.py` and the script by the pattern of `research/mkyank.py`. Pick a place in the sea that touches no other map. Each tile name must exist only once in all maps.

## Limits
- About 4,097 `.zdr` files for all maps together; stay 200 below. Bundle squares where land is empty (`research/bundle.py`).
- One tile under 64 MB, better under 40.
- A script: under 262,144 bytes, and 120,000 Luau steps in one tick. Count them with `research/test_script.py`.
- Edge of the world: GTA 6 kills the player far outside its map (Los Santos). A separate mod is needed.
- The game decides by the size of the solid shape whether an object is on the screen. The program writes the full size since 30 Dec 2026 (`FullSize` in `MapCity.cs`).

## How to work
- Prove your changes on files before the owner has to start the game. One change at a time.
- Ask for a screenshot and the place when something looks wrong, then look at the same spot with `research/views.py`.
- Write what you learn into `ProjectMapPorter.txt`, short, with [done] only for what the owner has seen in game.
