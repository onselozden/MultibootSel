import subprocess, sys, time, os, io, base64, shutil
from PIL import Image, ImageGrab
k = os.path.join(os.environ['RUNNER_TEMP'], 'mbs'); q = r'C:\Program Files\qemu'
def bas(ad, im, w, h):
    b = io.BytesIO(); im.convert('RGB').resize((w, h)).quantize(24).save(b, 'PNG', optimize=True)
    s = base64.b64encode(b.getvalue()).decode()
    for i in range(0, len(s), 3000): print('RESIM', ad, i // 3000, s[i:i+3000], flush=True)
if sys.argv[1] == 'qemu':
    for m in ('legacy', 'uefi'):
        shutil.copy(os.path.join(q, 'share', 'edk2-i386-vars.fd'), os.path.join(k, 'vars.fd'))
        a = [os.path.join(q, 'qemu-system-x86_64.exe'), '-machine', 'q35', '-m', '1024', '-display', 'none', '-monitor', 'stdio', '-net', 'none', '-snapshot',
             '-drive', 'if=none,id=d,format=vhdx,file=' + os.path.join(k, 'gpt.vhdx'), '-device', 'qemu-xhci', '-device', 'usb-storage,drive=d,bootindex=1']
        if m == 'uefi':
            a += ['-drive', 'if=pflash,format=raw,readonly=on,file=' + os.path.join(q, 'share', 'edk2-x86_64-code.fd'), '-drive', 'if=pflash,format=raw,file=' + os.path.join(k, 'vars.fd')]
        p = subprocess.Popen(a, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, cwd=k)
        time.sleep(80)
        try: out, _ = p.communicate('screendump %s.ppm\nquit\n' % m, timeout=40)
        except Exception as e: p.kill(); out = repr(e)
        print(out[-600:])
        f = os.path.join(k, m + '.ppm')
        if os.path.exists(f): i = Image.open(f); print(m, i.size); bas(m, i, 800, 500)
else:
    d = os.path.join(os.environ['APPDATA'], 'MultibootSel'); os.makedirs(d, exist_ok=True)
    open(os.path.join(d, 'ayar.txt'), 'w', encoding='utf8').write('kurmasor=1.0\nkalip=' + [os.path.join(k, x) for x in os.listdir(k) if 'Kal' in x and x.endswith('.vhdx')][0] + '\n')
    p = subprocess.Popen(['MultibootSel.exe']); time.sleep(12)
    import ctypes; u = ctypes.windll.user32
    h = u.FindWindowW(None, 'MultibootSel'); r = (ctypes.c_long * 4)(); u.SetForegroundWindow(h); u.GetWindowRect(h, r); print('pencere', h, list(r))
    def tik(x, y): u.SetCursorPos(r[0] + x, r[1] + y); u.mouse_event(2, 0, 0, 0, 0); u.mouse_event(4, 0, 0, 0, 0)
    bas('g1', ImageGrab.grab(), 1024, 768)
    tik(100, 200); time.sleep(2); tik(1015, 135); time.sleep(8); bas('g2', ImageGrab.grab(), 1024, 768)
    print('açık' if p.poll() is None else 'KAPANDI'); u.PostMessageW(h, 0x10, 0, 0)
    try: print('çıkış', p.wait(20))
    except Exception: print('kapanmadı'); p.kill()
    print(open(os.path.join(d, 'kayit.txt'), encoding='utf8').read()[-1500:])
