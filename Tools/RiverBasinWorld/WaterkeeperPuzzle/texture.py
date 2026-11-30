"""ImageGen 석회암 원본의 양끝을 연결하고 미세 요철·거칠기를 도출한다."""
from pathlib import Path
import struct
import zlib

import bpy
import numpy as np


def png(path, data):
    data=np.ascontiguousarray(np.clip(data*255+.5,0,255).astype(np.uint8))
    if data.ndim==2:
        data=data[:,:,None]
    h,w,c=data.shape
    def chunk(label,payload):
        return struct.pack(">I",len(payload))+label+payload+struct.pack(">I",zlib.crc32(label+payload))
    lines=b"".join(b"\0"+row.tobytes() for row in data[::-1])
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+
                     chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,{1:0,3:2}[c],0,0,0))+
                     chunk(b"IDAT",zlib.compress(lines,7))+chunk(b"IEND",b""))


def run(source, output):
    image=bpy.data.images.load(str(source))
    image.colorspace_settings.name="Non-Color"
    image.scale(1024,1024)
    values=np.empty(1024*1024*4,dtype=np.float32)
    image.pixels.foreach_get(values)
    bpy.data.images.remove(image)
    rgb=values.reshape(1024,1024,4)[:,:,:3]
    # 반대 경계의 값 차이에서 완만한 추세만 분리하는 주기 성분 분해.
    delta=np.zeros_like(rgb)
    delta[0]=rgb[-1]-rgb[0]
    delta[-1]=-delta[0]
    delta[:,0]+=rgb[:,-1]-rgb[:,0]
    delta[:,-1]+=rgb[:,0]-rgb[:,-1]
    f=2*np.cos(2*np.pi*np.fft.fftfreq(1024))
    denominator=f[:,None]+f[None,:]-4
    denominator[0,0]=1
    smooth=np.fft.fft2(delta,axes=(0,1))/denominator[:,:,None]
    smooth[0,0]=0
    rgb=rgb-np.fft.ifft2(smooth,axes=(0,1)).real
    gray=rgb@np.array([.30,.59,.11])
    # 석재의 얼룩·광물층은 저주파 색차를 남겨 멀리서도 읽히게 한다.
    freq=np.fft.fftfreq(1024)
    dist=freq[:,None]**2+freq[None,:]**2
    broad=np.fft.ifft2(np.fft.fft2(gray)*np.exp(-dist/.00019)).real
    rgb=(rgb*.84+gray[:,:,None]*.16)*[.97,.99,.99]
    rgb+=(broad-gray.mean())[:,:,None]*.73
    lichen=np.clip((gray.mean()-broad-.034)*2.6,0,.25)
    rgb=rgb*(1-lichen[:,:,None])+np.array([.24,.29,.20])*lichen[:,:,None]
    gy=(np.roll(gray,-1,0)-np.roll(gray,1,0))*.85
    gx=(np.roll(gray,-1,1)-np.roll(gray,1,1))*.85
    n=np.stack((-gx,-gy,np.ones_like(gx)),axis=-1)
    n/=np.linalg.norm(n,axis=-1)[:,:,None]
    output=Path(output)
    png(output/"WK_Stone_Albedo.png",rgb)
    png(output/"WK_Stone_Normal.png",n*.5+.5)
    png(output/"WK_Stone_Roughness.png",np.clip(.83-(gray-gray.mean())*.46,.64,.96))
