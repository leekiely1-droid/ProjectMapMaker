# bash get_stock.sh <path of openrage.exe>   takes the two files every map needs out of YOUR OWN GTA 6 into research/stock (reads the game, changes nothing). Run setup.py first
O=${1:?"say where openrage.exe is"}; export OPENRAGE_GAME_DIR='@@GTA6:b@@'; A=levels.rpf/levels/americas/map; mkdir -p research/stock/vis research/stock/vise
"$O" extract "$A/terrain/s13_e01_s16_e04/s14_e03_metadata.rpf/s14_e03.#typ" -o research/stock/vis; "$O" extract "$A/environment/sea_01/sea_tr_metadata.rpf/entries/000876_f59d1ba2bccabfad.#map" -o research/stock/vise
for f in 'vis/s14_e03.#typ' 'vise/000876_f59d1ba2bccabfad.#map'; do [ -s "research/stock/$f" ] && echo "ok $f" || { echo "MISSING $f"; r=1; }; done; exit ${r:-0}
