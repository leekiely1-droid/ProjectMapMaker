# bash build_tools.sh   builds the small check programs (research/tools, research/minimap ...) from their source, with the C# compiler of Windows
C=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe; S='source\MapCore.cs source\Gta4.cs source\Gta5.cs source\MapMaker.cs source\Prop6.cs source\Solid6.cs source\Mesh6.cs source\PropMod.cs source\MapSlot.cs source\MapCity.cs source\Sheet4.cs source\shared\CarCore.cs source\shared\Pics.cs source\shared\Scene.cs'; ok=0; bad=0
for f in research/tools/*.cs research/minimap/*.cs fix1/*.cs fix2/*.cs ls13/*.cs ls18/*.cs; do
  w=$(echo "${f%.cs}" | tr / '\\'); more=; grep -q 'LckMapMaker\|LckCarMaker' $f && { m=$(grep -oE 'class [A-Za-z0-9_]+' $f | while read _ n; do grep -q "static .*Main(" $f && echo $n; done | tail -1); more=$S; }
  if [ -n "$more" ]; then ns=$(grep -oE '^ *namespace [A-Za-z0-9_.]+' $f | awk '{print $2}' | head -1); r=1; for n in $(grep -oE 'class [A-Za-z0-9_]+' $f | awk '{print $2}'); do MSYS_NO_PATHCONV=1 $C -nologo -nowarn:1690,0675,0162,0168,0219,0649 -optimize+ -main:${ns:+$ns.}$n -out:$w.exe -reference:System.Windows.Forms.dll -reference:System.Drawing.dll '-resource:source\shared\switch.dll,switch.dll' "$w.cs" $more > /tmp/bt.txt 2>&1 && { r=0; break; }; done
  else MSYS_NO_PATHCONV=1 $C -nologo -nowarn:1690,0675,0162,0168,0219,0649 -optimize+ -unsafe+ -out:$w.exe -reference:System.Drawing.dll "$w.cs" > /tmp/bt.txt 2>&1; r=$?; fi
  if [ $r = 0 ]; then ok=$((ok+1)); else bad=$((bad+1)); echo "NOT BUILT $f: $(grep -m1 error /tmp/bt.txt | cut -c1-200)"; fi
done; echo "built $ok, not built $bad"
