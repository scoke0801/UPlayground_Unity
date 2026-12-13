using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Editor
{
    public sealed partial class SealHallAuthoring
    {
        // 이전 미궁 283칸의 행과 가로 구간. 원점 (2616,1497), 간격 8m.
        private static readonly (int row,int from,int to)[] OldPaving =
        {
                (-5,44,52),
                (-4,40,45),(-4,52,52),
                (-3,40,45),(-3,52,52),
                (-2,11,20),(-2,40,45),(-2,52,54),
                (-1,11,11),(-1,15,20),(-1,40,45),(-1,54,54),
                (0,0,0),(0,5,11),(0,15,23),(0,40,49),(0,54,54),
                (1,-2,2),(1,5,5),(1,15,20),(1,23,23),(1,36,45),(1,49,49),(1,54,54),
                (2,-2,5),(2,15,20),(2,23,23),(2,36,36),(2,49,54),(2,57,62),
                (3,-2,2),(3,5,5),(3,14,17),(3,23,23),(3,26,32),(3,36,36),(3,54,54),(3,57,62),
                (4,-2,2),(4,5,5),(4,14,14),(4,17,17),(4,23,36),(4,54,62),
                (5,1,1),(5,5,5),(5,14,14),(5,26,32),(5,36,37),(5,57,62),
                (6,1,1),(6,5,5),(6,14,14),(6,22,32),(6,37,37),(6,57,62),
                (7,1,5),(7,14,14),(7,23,23),(7,25,34),(7,37,37),(7,57,62),
                (8,14,23),(8,26,32),(8,34,34),(8,37,37),
                (9,14,14),(9,21,22),(9,34,37)
        };

        // 네 지형의 공유 경계도 같은 격자에서 한 번만 계산한다.
        private const int Left = 2570, Bottom = 1390, Width = 591, Height = 281;
        public static string GradePassages(bool apply)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("플레이 중");
            var hub = GameObject.Find("RiverBasinStoneMaze").transform.Find("네 수호문");
            var c = hub.position;
            if (Vector3.Distance(c,new Vector3(2716,57.7f,1532))>.1f)
                throw new InvalidOperationException("미궁 위치 변경");
            var tiles = Terrain.activeTerrains.Where(t=>
                t.transform.position.x is 2560 or 3072 && t.transform.position.z is 1024 or 1536).ToArray();
            if (tiles.Length!=4 || tiles.Any(t=>t.terrainData.heightmapResolution!=513 ||
                t.terrainData.size!=new Vector3(512,800,512) || t.transform.position.y!=-32 ||
                !AssetDatabase.GetAssetPath(t.terrainData).EndsWith("_MarkedFields.asset") ||
                EditorUtility.IsDirty(t.terrainData))) throw new InvalidOperationException("지형 원본 확인 필요");

            var field = new float[Width*Height];
            var patches = new List<(Terrain tile,int x,int z,float[,] data)>();
            foreach (var tile in tiles)
            {
                int x = Mathf.RoundToInt(tile.transform.position.x)-Left;
                int z = Mathf.RoundToInt(tile.transform.position.z)-Bottom;
                int a = Math.Max(x,0), b = Math.Max(z,0);
                var h = tile.terrainData.GetHeights(a-x,b-z,Math.Min(Width,x+513)-a,Math.Min(Height,z+513)-b);
                for (int j=0;j<h.GetLength(0);j++)
                for (int i=0;i<h.GetLength(1);i++)
                    field[(j+b)*Width+a+i] = h[j,i]*800-32;
                patches.Add((tile,x,z,h));
            }

            var weights = new float[field.Length];
            foreach (var (row,from,to) in OldPaving)
            {
                int x0 = 2616+8*from-Left, x1=2616+8*to-Left, z0=1497+8*row-Bottom;
                for (int j=z0-29;j<=z0+29;j++)
                for (int i=x0-29;i<=x1+29;i++)
                {
                    float d = new Vector2(i-Mathf.Clamp(i,x0,x1),j-z0).magnitude;
                    int k = j*Width+i;
                    weights[k] = Mathf.Max(weights[k],Mathf.SmoothStep(1,0,(d-13)/16));
                }
            }
            // 외곽의 자연 사면은 고정하고, 안쪽은 이웃 높이를 따라 보간한다.
            var surface = (float[])field.Clone();
            var inside = Enumerable.Range(0,field.Length).Where(k=>weights[k]>0).ToArray();
            for (int pass=0;pass<240;pass++)
            foreach (int k in inside)
            {
                float mean = (surface[k-1]+surface[k+1]+surface[k-Width]+surface[k+Width])*.25f;
                surface[k] += (mean-surface[k])*1.82f;
            }
            foreach (int k in inside) surface[k] = Mathf.Lerp(field[k],surface[k],weights[k]);
            for (int z=0;z<Height;z++)
            for (int x=0;x<Width;x++)
            {
                int k=z*Width+x;
                float dx=x+Left-c.x, dz=z+Bottom-c.z;
                if (Mathf.Abs(dx)>139 || Mathf.Abs(dz)>139) continue;
                float y=surface[k]-c.y;
                float distance = Mathf.Sqrt(dx*dx+dz*dz)-24;
                for (int i=0;i<4;i++)
                {
                    float along = i==0 ? dz : i==1 ? dx : i==2 ? -dz : -dx;
                    float across = Mathf.Abs(i%2==0 ? dx : dz);
                    float edge = Radii[i];
                    float court = i==0 ? 18 : i==3 ? 20 : 13;
                    float room = i%2==0 ? 32 : 23;
                    float Rect(float w,float center,float len) =>
                        new Vector2(Mathf.Max(0,across-w),Mathf.Max(0,Mathf.Abs(along-center)-len)).magnitude;
                    distance = Mathf.Min(distance,Mathf.Min(Rect(room,edge-12,13),Rect(court,edge*.5f,edge*.5f-23)));
                }
                y = Mathf.Lerp(y,Mathf.Clamp(y,-9.8f,-1.95f),Mathf.SmoothStep(1,0,(distance-2)/29));
                for (int i=0;i<4;i++)
                {
                    float along = (i==0 ? dz : i==1 ? dx : i==2 ? -dz : -dx)-Radii[i];
                    float across = Mathf.Abs(i%2==0 ? dx : dz);
                    float length = ApproachLengths[i];
                    float d = new Vector2(Mathf.Max(0,across-5),Mathf.Max(0,Mathf.Abs(along-length*.5f)-length*.5f-2)).magnitude;
                    if (d>=26) continue;
                    float t = Mathf.Clamp01(along/length);
                    float target = -Drops[i]*t-Mathf.Lerp(3,-.12f,t);
                    y = Mathf.Lerp(y,target,Mathf.SmoothStep(1,0,d/26));
                }
                surface[k]=y+c.y;
            }

            float Roughness(float[] h) => inside.Average(k=>Mathf.Abs(h[k-1]+h[k+1]+h[k-Width]+h[k+Width]-4*h[k]));
            int count=0;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                foreach (var (tile,x,z,h) in patches)
                {
                    int a = Math.Max(x,0), b = Math.Max(z,0);
                    for (int j=0;j<h.GetLength(0);j++)
                    for (int i=0;i<h.GetLength(1);i++)
                    {
                        int k=(j+b)*Width+i+a;
                        if (Mathf.Abs(surface[k]-field[k])<.012f) continue;
                        h[j,i]=(surface[k]+32)/800;
                        count++;
                    }
                    if (!apply) continue;
                    Undo.RegisterCompleteObjectUndo(tile.terrainData,"석조 미궁 옛 기단 복원");
                    tile.terrainData.SetHeights(a-x,b-z,h);
                    tile.Flush();
                    EditorUtility.SetDirty(tile.terrainData);
                }
                if (apply) foreach (var tile in tiles) AssetDatabase.SaveAssetIfDirty(tile.terrainData);
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            return $"높이 {count}점, 옛 기단 굴곡 {Roughness(field):F4} → {Roughness(surface):F4}, 저장 {apply}";
        }
    }
}
