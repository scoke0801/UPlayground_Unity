using UnityEngine;
using UPlayGround.Data.Combat;
using UPlayGround.Manager;

namespace UPlayGround.Combat
{
    internal sealed partial class BossFieldView
    {
        // EclipseIntercept의 UV.z 순서. 이전 폭발과 다음 조준을 한 메시 안에서 각각 진행한다.
        enum Seal { Aim=1, Locked, Charge, Shock, Wake, Circle, Cut }
        float _interceptRadius;
        Color _interceptColor;
        bool _airBurst;
        // 이전 핵의 잔류 효과와 다음 조준을 같은 프레임에 표시한다.
        readonly MeshRenderer[] _orbs=new MeshRenderer[5];
        int _orbCount;

        void Sigil(Seal layer, Vector3 center, Vector3 right, Vector3 up, Color tint, float progress)
        {
            _block.SetVector(Pulse,new Vector4(_time,Fx.coreExtent,0,0));
            int first=_points.Count;
            Quad(center-right-up,center+right-up,center+right+up,center-right+up,tint);
            _uv[first]=new Vector4(-1,-1,(int)layer,progress);
            _uv[first+1]=new Vector4(1,-1,(int)layer,progress);
            _uv[first+2]=new Vector4(1,1,(int)layer,progress);
            _uv[first+3]=new Vector4(-1,1,(int)layer,progress);
        }

        // 원의 안쪽 반경은 정점 알파에 담아 일식의 안전지대도 판정과 같은 비율로 비운다.
        void SwordSeal(StrikeField field,Vector3 center,Vector3 direction,float progress)
        {
            center+=Vector3.up*.055f;
            var right=Vector3.Cross(Vector3.up,direction)*field.radius;
            var ink=Fx.rupture;
            ink.a=field.inner/field.radius;
            if(field.shape==FieldShape.Line)
            {
                var half=direction*(field.length*.5f);
                Sigil(Seal.Cut,center+half,right,half,ink,progress);
            }
            else Sigil(Seal.Circle,center,right,direction*field.radius,ink,progress);
        }

        internal void Edge(Vector3 last,Vector3 tip,Vector3 root)
        {
            if ((last-tip).sqrMagnitude<.0001f) return;
            var tint=_motion.accent;
            Beam(last,tip,.026f,tint);
            Beam(root,tip,.012f,Color.Lerp(tint,Color.white,.6f));
            Mote(tip,.14f,tint,.86f);
        }

        internal void FlyingBlade(Vector3 start,Vector3 end,float k)
        {
            Vector3 axis=(end-start).normalized;
            Blade(start-axis*Fx.bladeLength,end,.65f+.35f*Mathf.Sqrt(k));
        }

        internal void Wave(Vector3 at,Vector3 direction,float radius)
        {
            var side=Vector3.Cross(Vector3.up,direction)*radius;
            Vector3 center=at+Vector3.up*.75f;
            Sigil(Seal.Wake,center,side,Vector3.up*.84f,_motion.accent,1);
            Beam(center-side,center+side,.06f,Color.white);
            for(int i=0;i<16;i++)
                Mote(center+side*(i/8f-1)-direction*Mathf.Repeat(_time*4+i*.44f,1),.17f,Fx.rupture,.85f);
        }

        void Sphere(Vector3 center,float radius,Material surface,Color tint,Vector4 phase)
        {
            if(_orbCount>=_orbs.Length || !Fx.sphere || !surface)return;
            var item=_orbs[_orbCount];
            if(!item)item=_orbs[_orbCount]=Part("EclipseOrb",Fx.sphere,surface).GetComponent<MeshRenderer>();
            _orbCount++;
            if(item.sharedMaterial!=surface)item.sharedMaterial=surface;
            if(!item.gameObject.activeSelf)item.gameObject.SetActive(true);
            var tr=item.transform;
            tr.SetPositionAndRotation(center,Quaternion.identity);
            // 내장 Sphere.fbx의 반지름은 1m다. 입자 궤도와 굴절 폭도 같은 월드 반경을 쓴다.
            tr.localScale=Reciprocal(_root.transform.lossyScale)*radius;
            _properties.Clear();
            // 바닥 사선의 정점 색과 같은 선형 광량을 쓴다.
            _properties.SetVector(Tint,tint);
            _properties.SetVector(Phase,phase);
            item.SetPropertyBlock(_properties);
        }

        void Core(Vector3 center,Color tint,float progress,bool aligned=false)
        {
            float radius=Fx.coreExtent*(.36f+.065f*progress+.015f*Mathf.Sin(_time*8));
            Sphere(center,radius,Fx.plasma,tint,new Vector4(_time,progress,aligned?1:0,0));
            Sphere(center,radius*1.68f,Fx.refraction,tint,new Vector4(_time,progress,-1,0));
            // 기울기가 다른 궤도 위에 짧은 꼬리를 남긴다. 핵 뒤로 넘어가는 입자는 구의 깊이에 가린다.
            for(int i=0;i<26;i++)
            {
                float t=Mathf.Repeat(_time*(aligned?1.55f:.83f)+i*.618034f,1);
                float a=i*2.4f+t*4.8f;
                float slope=i*1.27f;
                var axis=new Vector3(0,Mathf.Sin(slope),Mathf.Cos(slope));
                float orbit=radius*(1.01f+(1-t)*(aligned?.48f:1.05f));
                float strength=Mathf.Sin(t*Mathf.PI);
                for(int j=0;j<4;j++)
                {
                    float angle=a-j*.062f;
                    var v=Vector3.right*Mathf.Cos(angle)+axis*Mathf.Sin(angle);
                    Mote(center+v*orbit,radius*(.32f-.054f*j),tint,strength*(1-.22f*j));
                }
                if(i%2==0)
                    Mote(center+axis*radius*Mathf.Sin(a)+Vector3.right*(radius*Mathf.Cos(a)),radius*.97f,tint,.32f*strength);
            }
        }

        /// <summary>추적 중에는 핵과 사선을 같은 색으로 묶고 고정된 피해 폭은 항상 위험색으로 표시한다.</summary>
        public void InterceptSight(Vector3 origin,Vector3 direction,StrikeField line,Vector3 core,
            bool aligned,bool tracking,float progress)
        {
            var tint=aligned?Fx.linked:Fx.seeking;
            var side=Vector3.Cross(Vector3.up,direction);
            var half=direction*(line.length*.5f);
            Sigil(tracking?Seal.Aim:Seal.Locked,origin+half+Vector3.up*.055f,
                side*line.radius,half,tracking?tint:Fx.rupture,progress);
            var lift=Vector3.up*Fx.coreHeight;
            Core(core+lift,tint,tracking?progress:1,aligned);
            if(tracking)return;

            var start=origin+lift;
            var guard=Blade(start,start+half*2,progress);
            var trail=(guard-start)*.5f;
            if(trail.sqrMagnitude<.001f)return;
            Sigil(Seal.Wake,start+trail,side*line.radius,trail,_motion.accent,progress);
            Sigil(Seal.Wake,start+trail,Vector3.up*line.radius,trail,_motion.accent,progress);
        }

        /// <summary>요격에 실패한 핵만 지면으로 떨어지며 폭발 직전까지 범위를 남긴다.</summary>
        public void InterceptCharge(Vector3 core,float radius,float progress)
        {
            Sigil(Seal.Charge,core+Vector3.up*.06f,Vector3.right*radius,Vector3.forward*radius,Fx.rupture,progress);
            Core(core+Vector3.up*(Fx.coreHeight*(1-progress*progress)),Fx.rupture,1-progress);
        }

        /// <summary>검에 깨지는 핵과 지면 폭발을 판정 프레임에 한 번씩 재생한다.</summary>
        public void InterceptImpact(Vector3 core,Vector3 direction,bool aligned,float radius=0)
        {
            if(_time-_soundTime>=.09f)ImpactSound(aligned);
            // 빗나간 검은 아직 터지지 않은 핵에 파열을 만들지 않는다.
            if(!aligned && radius<=0)return;
            _burstTime=_time;
            _airBurst=aligned;
            _interceptColor=aligned?Fx.linked:Fx.rupture;
            _interceptRadius=aligned?Fx.coreExtent:radius;
            _burst=aligned?core+Vector3.up*Fx.coreHeight:core;

            // 피격으로 행동이 끝나도 이미 터진 파편은 풀에서 자연 소멸한다.
            var prefab=aligned?Fx.coreShatter:Fx.groundBurst;
            if(!prefab || !Services.TryGet<IParticleEffectService>(out var pool))return;
            var tint=_interceptColor / Mathf.Max(.001f,_interceptColor.maxColorComponent);
            tint.a=1;
            var particles=pool.RentParticles(prefab,Fx.impactCapacity,tint);
            if(!particles)return;
            particles.transform.SetPositionAndRotation(_burst,Quaternion.LookRotation(-direction));
            particles.transform.localScale=prefab.transform.localScale*(aligned?Fx.shatterScale:Fx.burstScale);
            particles.Simulate(.001f,true,true,false);
            particles.Play(true);
            pool.ReturnAfterPlayback(particles);
        }

        void Shatter(float elapsed)
        {
            if(elapsed<0 || elapsed>=Fx.shatterTime)return;
            float t=elapsed/Fx.shatterTime;
            if(!_airBurst)
            {
                Sigil(Seal.Shock,_burst+Vector3.up*.075f,Vector3.right*_interceptRadius,
                    Vector3.forward*_interceptRadius,_interceptColor,t);
                return;
            }
            float wave=1-(1-t)*(1-t)*(1-t);
            float radius=Mathf.Lerp(_interceptRadius*.62f,Fx.waveRadius,wave);
            Sphere(_burst,radius,Fx.refraction,_interceptColor,new Vector4(_time,t,Fx.refractionStrength,radius));
            // 구 표면에서 깊이 방향으로도 튀어나오는 파편. 판정과 동일한 시계로 감속한다.
            for(int i=0;i<38;i++)
            {
                float h=(i+.5f)/19f-1;
                float planar=Mathf.Sqrt(1-h*h);
                float a=i*2.399963f;
                var v=new Vector3(planar*Mathf.Cos(a),h,planar*Mathf.Sin(a));
                var p=_burst+v*(radius*(.52f+.074f*(i%8)));
                Mote(p,_interceptRadius*(.13f+.037f*(i%4))*(1-t),_interceptColor,1-t*t);
            }
        }
    }
}
