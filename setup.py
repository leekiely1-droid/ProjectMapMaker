# python setup.py          asks for your folders (once), checks them, and writes them into the scripts of this project
# python setup.py check    only looks whether everything is there
# The scripts carry marks like @ @PLAY:f@ @ (without the spaces) where a folder belongs. Your answers are kept in settings.txt.
import os,re,sys,shutil,subprocess
HERE=os.path.dirname(os.path.abspath(__file__)).replace('\\','/')
ASK=[('PLAY','the folder MyDevKit-play that starts your GTA 6 (with VISE in bin and s21carloader in mods). It MUST stand beside this project folder',1),
 ('GTA6','the folder with the GTA 6 game files (levels.rpf is in it)',1),
 ('GTA4','your GTA IV folder (pc/data/maps is in it); empty if you do not make Liberty City',0),
 ('GTA4EXPORT','what you extracted from GTA IV with OpenIV; empty if you do not make Liberty City',0),
 ('GTA5EXPORT','what you extracted from GTA V with OpenIV (Los Santos, Cayo Perico); empty if you do not make them',0),
 ('YANKTONEXPORT','what you extracted from GTA V for North Yankton; empty if you do not make it',0),
 ('GTA5','your GTA V folder; may be empty',0)]
MARK=re.compile('@'+'@([A-Z0-9]+):([fbdu])@'+'@')
def shape(p,k): p=p.replace('\\','/').rstrip('/'); return {'f':p,'b':p.replace('/','\\'),'d':p.replace('/','\\\\'),'u':'/'+p[0].lower()+p[2:]}[k]
def read():
    S={}
    if os.path.exists(HERE+'/settings.txt'):
        for l in open(HERE+'/settings.txt',encoding='utf8'):
            if '=' in l and not l.startswith('#'): k,v=l.split('=',1); S[k.strip()]=v.strip().strip('"').replace('\\','/').rstrip('/')
    return S
def fill(S):
    S=dict(S,PROJECT=HERE,DESKTOP=os.path.dirname(HERE),HOME=os.path.expanduser('~').replace('\\','/')); n=0; none=set()
    for a,D,F in os.walk(HERE):
        D[:]=[d for d in D if d not in('.git','source')]
        for f in F:
            if f=='setup.py' or not f.lower().endswith(('.py','.sh','.cs','.ps1','.cmd','.txt','.luau')): continue
            p=os.path.join(a,f); s=open(p,encoding='utf-8',errors='surrogateescape',newline='').read()
            def put(m):
                if not S.get(m.group(1)): none.add(m.group(1)); return m.group(0)
                return shape(S[m.group(1)],m.group(2))
            t=MARK.sub(put,s)
            if t!=s: open(p,'w',encoding='utf-8',errors='surrogateescape',newline='').write(t); n+=1
    print(n,'files got your folders;','still open (fill in settings.txt and run again when you need them): '+', '.join(sorted(none)) if none else 'nothing left open')
def check(S):
    bad=0
    def say(ok,what,must=True):
        nonlocal bad; bad+=(not ok and must); print(('  ok      ' if ok else '  MISSING ' if must else '  not yet ')+what)
    P=S.get('PLAY',''); G=S.get('GTA6',''); say(os.path.isdir(P+'/bin/mods/stream'),'VISE: '+P+'/bin/mods/stream'); say(os.path.exists(P+'/mods/s21carloader/s21build.exe'),'s21carloader: '+P+'/mods/s21carloader/s21build.exe'); say(os.path.normcase(os.path.dirname(P))==os.path.normcase(os.path.dirname(HERE)),'MyDevKit-play stands beside this folder')
    say(os.path.exists(G+'/levels.rpf'),'GTA 6: '+G+'/levels.rpf'); say(' ' not in HERE+P+S.get('GTA5EXPORT','')+S.get('YANKTONEXPORT',''),'no spaces in the names of this folder, MyDevKit-play and the exports'); say(os.path.exists('C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe'),'the C# compiler of Windows'); say(shutil.which('bash') is not None,'Git Bash (bash)')
    say(bool(S.get('GTA4')) and os.path.isdir(S['GTA4']+'/pc/data/maps'),'GTA IV (Liberty City)',False)
    for k in('GTA4EXPORT','GTA5EXPORT','YANKTONEXPORT'): v=S.get(k,''); say(bool(v) and os.path.isdir(v) and bool(os.listdir(v)),k+' '+v,False)
    say(os.path.isdir(HERE+'/research/stock') and bool(os.listdir(HERE+'/research/stock')),'research/stock: files out of your own GTA 6 (see NEEDED-GAME-FILES.txt)',False); return bad
if __name__=='__main__':
    S=read()
    if sys.argv[1:]!=['check']:
        if not S:
            if not sys.stdin.isatty(): print('Write settings.txt first (see settings.example.txt), then run this again.'); sys.exit(1)
            for k,w,must in ASK:
                v=input('\n%s\n  %s\n  > '%(k,w)).strip().strip('"').replace('\\','/').rstrip('/')
                S[k]=v
            open(HERE+'/settings.txt','w',encoding='utf8').write(''.join('%s=%s\n'%x for x in S.items()))
        fill(S)
    sys.exit(check(S)>0)
