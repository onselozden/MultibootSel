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

V=[('tabletsiz',' -device usb-tablet>',{}),('yazilim','',{'SDL_RENDER_DRIVER':'software'}),('glsiz','-display sdl>-display sdl,gl=off',{}),('gtk','-display sdl>-display gtk',{}),('gtktabletsiz','-display sdl>-display gtk| -device usb-tablet>',{}),('sdltekcpu','-smp 2>-smp 1',{})]
for ad,dg,ev in V:
  for m in ('legacy','uefi'):
    os.environ['MBS_DEGIS']=dg
    for x,y in ev.items(): os.environ[x]=y
    p=sina('flash',m,'60')
    q=0
    for i in range(100):
        q=u.FindWindowW('SDL_app',None) or u.FindWindowW('gdkWindowToplevel',None)
        if q: break
        time.sleep(.5)
    time.sleep(38); bas(ad+'-'+m); u.PostMessageW(q,0x10,0,0); t=time.time()
    bit(p,(ad,m)); print('kapanma %.1f sn'%(time.time()-t))
    for x in ev: del os.environ[x]
