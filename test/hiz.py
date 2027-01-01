import subprocess, sys, time, os, socket, io, base64, shutil
from PIL import Image
k=os.path.join(os.environ['RUNNER_TEMP'],'mbs'); no=open(k+r'\pe.no').read().strip(); q=os.path.abspath('qemu'); S=q+r'\share'
env=dict(os.environ, PATH=r'C:\Windows\System32;C:\Windows')
def bas(ad, im):
    b=io.BytesIO(); im.convert('RGB').resize((640,400)).quantize(16).save(b,'PNG',optimize=True); s=base64.b64encode(b.getvalue()).decode()
    for i in range(0,len(s),3000): print('RESIM',ad,i//3000,s[i:i+3000],flush=True)
def dene(ad, acc, cpu, uefi, ayg, sure, mak='q35', port=4555):
    a=[q+r'\qemu-system-x86_64.exe','-L',S,'-machine',mak,'-smp','2','-m','3072','-display','none','-nic','none','-rtc','base=localtime','-monitor','tcp:127.0.0.1:%d,server,nowait'%port]
    for x in acc: a+=['-accel',x]
    if cpu: a+=['-cpu',cpu]
    a+=['-drive',r'if=none,id=d,format=raw,snapshot=on,file=\\.\PhysicalDrive'+no]
    a+={'usb':['-device','qemu-xhci','-device','usb-storage,drive=d,bootindex=1,removable=on'],'ahci':['-device','ide-hd,drive=d,bootindex=1']}[ayg]
    a+=['-drive','if=none,id=b,driver=null-co,size=64G,read-zeroes=on,snapshot=on','-device','ide-hd,drive=b,bootindex=9']
    if uefi=='pflash': a+=['-drive','if=pflash,format=raw,readonly=on,file='+S+r'\edk2-x86_64-code.fd','-drive','if=pflash,format=raw,snapshot=on,file='+S+r'\edk2-i386-vars.fd']
    if uefi=='bios':
        o=k+r'\ovmf.fd'; open(o,'wb').write(open(S+r'\edk2-i386-vars.fd','rb').read()+open(S+r'\edk2-x86_64-code.fd','rb').read()); a+=['-bios',o]
    print('=====',ad,flush=True); p=subprocess.Popen(a,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,env=env); t0=time.time(); son=None; n=0; im=None
    def mon(c):
        s=socket.create_connection(('127.0.0.1',port),5); s.settimeout(1); time.sleep(.2); s.sendall((c+'\n').encode()); o=b''
        try:
            while True:
                x=s.recv(4096)
                if not x: break
                o+=x
        except Exception: pass
        s.close(); return o
    while time.time()-t0<sure and p.poll() is None:
        time.sleep(3)
        try:
            f=k+r'\e.ppm'
            if os.path.exists(f): os.remove(f)
            mon('screendump "'+f.replace('\\','/')+'"'); im=Image.open(f).convert('RGB'); c=im.resize((80,50)); h=hash(c.tobytes())
            if h!=son: son=h; cs=len(im.getcolors(1<<24) or []); print('  %5.1f sn %s renk=%d'%(time.time()-t0,im.size,cs),flush=True); n+=1
        except Exception as e: print('  ',repr(e)[:150])
    if p.poll() is None: p.kill()
    print('  cikis',p.wait(),p.stdout.read().decode('utf8','replace')[:700],flush=True)
    if im: bas(ad,im)
def hepsi():
    for a in (['--version'],['-accel','help'],['-cpu','help']):
        r=subprocess.run([q+r'\qemu-system-x86_64.exe']+a,capture_output=True,text=True,env=env); print(hex(r.returncode & 0xffffffff),r.stdout[:300],r.stderr[:300])
    if r.returncode: sys.exit('QEMU calismiyor')
    W=['whpx']; WK=['whpx,kernel-irqchip=off']
    dene('whpx-legacy-ahci',W,None,None,'ahci',60)
    dene('whpxoff-legacy-ahci',WK,None,None,'ahci',60)
    dene('whpx-host-legacy-usb',W,'host',None,'usb',60)
    dene('whpx-host-uefi-pflash-ahci',W,'host','pflash','ahci',70)
    dene('whpxoff-max-uefi-bios-ahci',WK,'max','bios','ahci',70)
    dene('whpx-max-uefi-pflash-usb',W,'max','pflash','usb',70)
    dene('tcg-max-legacy-ahci',['tcg,thread=multi'],'max',None,'ahci',150)
hepsi()
