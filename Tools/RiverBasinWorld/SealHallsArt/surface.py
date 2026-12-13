"""Blender 내부에서 ImageGen 돌 표면의 줄눈과 결을 읽어 높이, 노멀, 반사 채널로 변환한다."""
from pathlib import Path
import bpy, numpy as np
folder=Path(__file__).parent/'Export'
stone=bpy.data.images.load(str(folder/'Ashlar_Color.png'),check_existing=False)
stone.colorspace_settings.name='Non-Color'
w,h=stone.size
pixels=np.empty(w*h*4,'f')
stone.pixels.foreach_get(pixels)
luma=pixels.reshape(h,w,4)[:,:,:3] @ np.array([.23,.67,.10],dtype='f')
bpy.data.images.remove(stone)

def blur(a,n):
    for _ in range(n):
        for axis in [0,1]:
            a=(np.roll(a,1,axis)+2*a+np.roll(a,-1,axis))*.25
    return a

# 돌의 큰 명암보다는 줄눈의 깊이와 작은 파임을 구분한다.
smooth=blur(luma,4)
mortar=np.clip((.64-smooth)*5.4,0,1)
height=np.clip(.73-.55*blur(mortar,8)+.14*(smooth-.7)+.45*(luma-smooth),.08,.95)
basis=blur(height,1)
dx=(np.roll(basis,1,1)-np.roll(basis,-1,1))*3.8
dy=(np.roll(basis,1,0)-np.roll(basis,-1,0))*3.8
inv=1/np.sqrt(1+dx*dx+dy*dy)
roughness=np.clip(.74+.12*mortar-.45*(luma-.68),.54,.98)

def bake(suffix,channels):
    data=np.empty((h,w,4),'f')
    for i,channel in enumerate(channels):
        data[:,:,i]=channel
    out=bpy.data.images.new("SH_"+suffix,w,h,alpha=True)
    out.colorspace_settings.name='Non-Color'
    out.pixels.foreach_set(data.ravel())
    out.filepath_raw=str(folder/('Ashlar_'+suffix+'.png'))
    out.file_format='PNG'
    out.save()
    bpy.data.images.remove(out)

bake('Height',[height]*3+[1])
bake('Normal',[.5+.5*dx*inv,.5+.5*dy*inv,.5+.5*inv,1])
bake('Mask',[0,1-.42*mortar,0,1-roughness])
bake('Roughness',[roughness]*3+[1])
result={'resolution':[w,h],'height':[float(height.min()),float(height.max())],'normal_z':float(inv.mean())}
