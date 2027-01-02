using System;
using UnityEngine;

namespace UPlayGround.Data.Combat
{
    public enum FieldShape { Circle, Ring, Line, Fan }
    /// <summary>검술과 공중검의 접촉·이동 방식을 정한다. 일반 전장 기술은 None이다.</summary>
    public enum DuelMove
    {
        None, Sweep, Lift, Palm, Combo, Chase, Landing, Thrust, Judgment,
        Split, Drop, Crown, Eclipse, Charge, Volley, Recall, Intercept
    }
    public enum FieldAnchor { Caster, Target, Plate, Shelter, Trail, Mirror, Flank, Jaw }
    public enum CounterRule
    {
        Avoid, Weight, Pillar, Snap, Still, Passage, FlankStrike, Interrupt, Shelter,
        Return, Trap, Lure, Breath, Collect, Cross, Dodge, Jump, Vacate, Intercept, Recall, Volley,
        Muster, Shift, Bounce, Coal, Pollen, Fuse, Mirror, Relay, Absorb, Thunder
    }

    /// <summary>원과 부채꼴은 반지름, 직선은 절반 폭과 길이로 정의한다.</summary>
    [Serializable]
    public struct StrikeField
    {
        public FieldShape shape;
        public FieldAnchor anchor;
        public float radius, inner, length, angle, yaw, side, forward, height;
        public int phase;
        // 직선 예고의 양 끝을 넘지 않도록 이번 틱에 검끝이 통과한 길이만 검사한다.
        public bool CrossesLane(Vector3 delta,Vector3 direction,float from,float to)
        {
            float along=Vector3.Dot(delta,direction);
            return along>=from && along<=to && Contains(delta,direction);
        }

        public bool Contains(Vector3 delta, Vector3 direction)
        {
            if (delta.y >= height) return false;
            delta.y = 0f;
            float along = Vector3.Dot(delta, direction);
            if (shape == FieldShape.Line)
                return along >= 0f && along < length && Mathf.Abs(delta.x * direction.z - delta.z * direction.x) < radius;
            float sq = delta.sqrMagnitude;
            if (sq >= radius * radius || sq < inner * inner) return false;
            return shape != FieldShape.Fan || along >= Mathf.Sqrt(sq) * Mathf.Cos(angle * Mathf.Deg2Rad * .5f);
        }
    }

    /// <summary>공격별 위치 파훼, 이동 범위, 반격 보상. 실제 피해는 Payload의 HitPhase에서 가져온다.</summary>
    public sealed class BossPatternSO : ScriptableObject
    {
        public CounterRule rule;
        public DuelMove duel;
        public float commit, contactWindow, bladeRadius, counterWindow;
        public int pressureHits;
        public bool IsDuel => duel != DuelMove.None;
        public bool UsesBlade => duel is DuelMove.Sweep or DuelMove.Lift or DuelMove.Combo or DuelMove.Chase;
        public BreathSettings jet;
        public Vector2 coreStart, coreEnd;
        public StrikeField[] fields;
        public float radius, height, required, decay, offset, limit, returnTime, launchHeight, arcRise, arcFall;
        public float recovery, opening, flinch, exposure, heal, wallStun, speed, reach, acceleration, arenaRadius;
        public int count;
        public bool realStun, major;
        public float pullSpeed;
        public float minHp, maxHp;
        public bool once;
        // 전투 중 누적한 결과와 원본의 발동 조건을 분리한다.
        public string code, after;
        public UPlayGround.Data.Actor.ActorDefinitionSO helper;
        public float spread;
        public int priority, brood, hatch, capacity, misses, need, heatRequired;
        public bool first;
        public float beyond, within, rearSpace, late;
        public bool Available(float health,float gap,int swords,int missed,int heat,bool hasBrood,float rear)
        {
            return health>=minHp && health<=maxHp && (beyond<=0 || gap>beyond) && (within<=0 || gap<within)
                && swords>=need && missed>=misses && heat>=heatRequired && rear>=rearSpace
                && (brood==0 || (brood>0)==hasBrood);
        }

        // 조준 고정 뒤 물리 충돌로만 밀린 경우와, 경로가 막혀 도달하지 못한 경우를 모두 제외한다.
        public bool CrossedBait(Vector3 origin, Vector3 facing, Vector3 last, Vector3 current, Vector3 bait) =>
            Swept(last,current,bait,radius) && Swept(origin,origin+facing*reach,bait,radius);

        public static bool Swept(Vector3 from,Vector3 to,Vector3 p,float radius)
        {
            Vector3 d=to-from;
            d.y=0;
            Vector3 offset=p-from;
            offset.y=0;
            float u=Mathf.Clamp01(Vector3.Dot(offset,d)/Mathf.Max(.000001f,d.sqrMagnitude));
            return (offset-d*u).sqrMagnitude<radius*radius;
        }
    }

    [Serializable]
    public struct ContactAilment
    {
        public float damage, interval, slow;
        public int ticks;
        public bool drain, rollOff;
    }

    [Serializable]
    public struct BreathSettings
    {
        public string upper, lower, skull;
        public float start, bias, track, cooldown, sweep, retreatAt, retreatTo, hopStart, hopTime, hopHeight;

        public bool Touches(StrikeField field, Vector3 footFromMouth, Vector3 direction,
            float travel, float bodyRadius, float height, float drop)
        {
            if (travel<=0 || field.length<=0) return false;
            float along=Mathf.Clamp(Vector3.Dot(direction,footFromMouth),0,field.length*travel);
            float u=along/field.length;
            float radius=Mathf.Lerp(start,field.radius,u);
            float y=-drop*u;
            if(footFromMouth.y>=y+radius || footFromMouth.y+height<=y-radius) return false;
            footFromMouth.y=0;
            float reach=radius+bodyRadius*.8f;
            return (footFromMouth-direction*along).sqrMagnitude<reach*reach;
        }
        public float[] angles;
        public ContactAilment element;

        public static float Travel(float age,float duration)
            => Mathf.Clamp01(Mathf.Min((age+.03f)*3.6f,(duration-age)*5));

        public bool Contains(StrikeField field,Vector3 pos,Vector3 direction,float travel,float bodyRadius)
        {
            if(pos.y>=field.height || travel<=0 || field.length<=0) return false;
            pos.y=0;
            float along=Mathf.Clamp(Vector3.Dot(direction,pos),0,field.length*travel);
            float r=Mathf.Lerp(start,field.radius,along/field.length)+bodyRadius*.8f;
            return (pos-direction*along).sqrMagnitude < r*r;
        }
    }

    /// <summary>마지막 유효 구간까지만 합산하고 같은 틱이면 성공을 먼저 확정한다.</summary>
    public struct PressurePlate
    {
        public enum Outcome { Waiting, Returned, Dropped }
        public float Elapsed { get; private set; }
        public float Held { get; private set; }
        public Outcome Result { get; private set; }

        public Outcome Step(BossPatternSO pattern, float delta, bool controlled, bool grounded, Vector3 offset, bool struck=false)
        {
            if (Result != Outcome.Waiting || delta <= 0f) return Result;
            float dt = Mathf.Min(delta, pattern.limit - Elapsed);
            bool inside = controlled && grounded && Mathf.Abs(offset.y) < pattern.height
                && offset.x * offset.x + offset.z * offset.z < pattern.radius * pattern.radius;
            Held = Mathf.Clamp(Held + (inside ? dt : -dt * pattern.decay), 0f, pattern.required);
            Elapsed += dt;
            if (inside && struck && Held + .00001f >= pattern.required) Result = Outcome.Returned;
            else if (Elapsed + .00001f >= pattern.limit) Result = Outcome.Dropped;
            return Result;
        }
    }
}
