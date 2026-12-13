import glob, numpy as np
from PIL import Image
rows=[]
for f in sorted(glob.glob('exports/textures/T_*_Normal.png')):
    a=np.asarray(Image.open(f).convert('RGB')).astype(float)
    dev=np.abs(a-np.array([128,128,255])).max(2); nz=np.clip(a[...,2]/255*2-1,-1,1)
    rows.append((f.split('/')[-1][2:-11], 100*(dev>10).mean(), np.degrees(np.arccos(nz)).mean(), dev.max()))
rows.sort(key=lambda r:r[2])
print(len(rows)); [print('%-32s %6.2f%% %5.2fdeg max%d'%r) for r in rows[:6]]; print('...'); [print('%-32s %6.2f%% %5.2fdeg max%d'%r) for r in rows[-3:]]
