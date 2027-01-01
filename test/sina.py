import subprocess, sys, time, os, io, base64, ctypes
from PIL import ImageGrab
k=os.path.join(os.environ['RUNNER_TEMP'],'mbs'); u=ctypes.windll.user32; hata=0
def bas(ad):
    b=io.BytesIO(); ImageGrab.grab().convert('RGB').resize((1024,768)).quantize(32).save(b,'PNG',optimize=True); s=base64.b64encode(b.getvalue()).decode()
    for i in range(0,len(s),3000): print('RESIM',ad,i//3000,s[i:i+3000],flush=True)
def sina(*a):
    global hata
    p=subprocess.Popen(['Sina.exe',*a],stdout=subprocess.PIPE,stderr=subprocess.STDOUT); return p
def bit(p,ad):
    global hata
    o=p.communicate(timeout=240)[0].decode('utf8','replace'); print('##',ad,p.returncode,o,flush=True)
    if p.returncode: hata+=1
bit(sina('hazirla'),'hazirla')
if hata: sys.exit(1)
for a in (('flash','legacy'),('flash','uefi'),('kalip','legacy'),('kalip','uefi')):
    p=sina(*a,'50')
    for i in range(300):   # pencere görünene kadar
        if u.FindWindowW('SDL_app',None): break
        time.sleep(.5)
    time.sleep(45); bas('-'.join(a)); bit(p,a)
# Program: sayfa, başlat, pencereyi kapat
d=os.path.join(os.environ['APPDATA'],'MultibootSel'); os.makedirs(d,exist_ok=True)
kal=[os.path.join(k,x) for x in os.listdir(k) if 'Kal' in x and x.endswith('.vhdx')][0]
open(os.path.join(d,'ayar.txt'),'w',encoding='utf8').write('kurmasor=1.2 deneme\nkalip='+kal+'\n')
import shutil; shutil.rmtree(r'C:\Program Files\MultibootSel\qemu')   # programın kendisi indirsin
p=subprocess.Popen([sys.argv[1]]); time.sleep(10)
h=u.FindWindowW(None,'MultibootSel'); r=(ctypes.c_long*4)(); u.SetWindowPos(h,0,-90,0,0,0,1); u.SetForegroundWindow(h); u.GetWindowRect(h,r); print('pencere',h,list(r))
def tik(x,y): u.SetCursorPos(r[0]+x,r[1]+y); u.mouse_event(2,0,0,0,0); u.mouse_event(4,0,0,0,0)
tik(100,372); time.sleep(5); bas('p1'); tik(1006,700); time.sleep(1.5); bas('p2')
for i in range(120):
    q=u.FindWindowW('SDL_app',None)
    if q: break
    time.sleep(.5)
print('sanal pencere',q,i/2); time.sleep(40); bas('p3'); u.PostMessageW(q,0x10,0,0); time.sleep(6); bas('p4')
print('program açık' if p.poll() is None else 'PROGRAM KAPANDI'); hata+=p.poll() is not None or not q
u.PostMessageW(h,0x10,0,0)
try: print('çıkış',p.wait(20))
except Exception: print('kapanmadı'); hata+=1; p.kill()
print(open(os.path.join(d,'kayit.txt'),encoding='utf8').read()[-3500:]); print('HATA SAYISI',hata); sys.exit(1 if hata else 0)
