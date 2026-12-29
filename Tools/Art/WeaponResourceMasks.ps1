param([string]$Only)
# 선택한 원화 한 장에서 음각선, 채움 명도, 반사광을 같은 좌표로 분리한다.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
public static class WeaponPrint {
 public static void Bake(string folder,string target,string name) {
   using(var crop=new Bitmap(Path.Combine(folder,name+".png")))
   using(var mono=new Bitmap(128,128))
   using(var down=Graphics.FromImage(mono))
   using(var atlas=new Bitmap(384,128)){
    down.InterpolationMode=InterpolationMode.HighQualityBicubic;
    down.PixelOffsetMode=PixelOffsetMode.Half;
    down.DrawImage(crop,2,2,124,124);
    for(int y=0;y<128;y++)for(int x=0;x<128;x++){
     var c=mono.GetPixel(x,y);
     double v=Math.Min(1,Math.Max(0,(c.G-47)/181.0));
     double edge=0;
     for(int j=-2;j<=2;j++)for(int k=-2;k<=2;k++){
      var q=mono.GetPixel(Math.Max(0,Math.Min(127,x+k)),Math.Max(0,Math.Min(127,y+j)));
      edge=Math.Max(edge,Math.Min(1,(c.G-q.G)/160.0)*q.A/255);
     }
     int tone=(int)(48+206*v);
     atlas.SetPixel(x,y,Color.FromArgb((int)(c.A*(1-v)*.94),255,255,255));
     atlas.SetPixel(x+128,y,Color.FromArgb(c.A,tone,tone,tone));
     atlas.SetPixel(x+256,y,Color.FromArgb((int)(c.A*v*(.04+.25*Math.Max(0,(c.G-222)/33.0)+.62*edge)),255,255,255));
    }
    atlas.Save(Path.Combine(target,"Cell"+name+".png"),ImageFormat.Png);
  }
 }
}
"@
$folder=Join-Path $PSScriptRoot 'WeaponEmblems'
$target=Join-Path $PSScriptRoot '../../Assets/04.Images/UI/WeaponResource'
$names='Moon','Cross','Edge','Guard','Ember','Star','Mark','Cleave'
foreach($name in $names){
 if(!$Only -or $Only -eq $name){[WeaponPrint]::Bake($folder,$target,$name)}
}
