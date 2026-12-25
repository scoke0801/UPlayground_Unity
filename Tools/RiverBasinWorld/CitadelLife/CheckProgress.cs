// Unity의 컴파일 결과로 진행 기록의 독립 복제와 구버전 JSON 호환을 검사한다.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UPlayGround.Data.Save;

class CheckProgress
{
    static void Main()
    {
        var legacy = JsonConvert.DeserializeObject<WorldStateSaveData>("{\"elementRandomSeed\":812}");
        if (legacy.residents.Count != 0 || legacy.elementRandomSeed != 812) throw new Exception("이전 저장");
        var method = Type.GetType("UPlayGround.Components.LivingWorld.NpcRoutine, UPlayGround.Actor", true)
            .GetMethod("BreakStart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var meal = (Func<int,int,int,string,int>)Delegate.CreateDelegate(typeof(Func<int,int,int,string,int>), method);
        foreach (int count in new[]{10,30,50,100,200,400})
        {
            var world = new WorldStateSaveData();
            var slots = new HashSet<int>();
            for (int i=0; i<count; i++)
            {
                var key = "house." + i;
                int start = meal(360,1080,30,key);
                if (start < 690 || start > 750 || start != meal(360,1080,30,key)) throw new Exception(key);
                slots.Add(start);
                var resident = new ResidentProgress { mapId="test",residentId=key,day=3,minute=start,
                    period=1,pointId="point."+i,workedSeconds=i*.5f,takingBreak=i%2==0 };
                world.residents.Add(resident.Copy());
                resident.pointId=null;
            }
            var json=JsonConvert.SerializeObject(world);
            for (int k=0;k<10;k++)
                world=JsonConvert.DeserializeObject<WorldStateSaveData>(JsonConvert.SerializeObject(world));
            if (JsonConvert.SerializeObject(world)!=json || world.residents.Count!=count) throw new Exception("왕복");
            for (int i=0;i<count;i++)
                if (world.residents[i].pointId!="point."+i || world.residents[i].workedSeconds!=i*.5f)
                    throw new Exception("작업 복원");
            Console.WriteLine("{0}명 / 식사 시작 {1}개 분 / JSON {2}바이트 / 10회 왕복 통과",count,slots.Count,json.Length);
        }
    }
}
