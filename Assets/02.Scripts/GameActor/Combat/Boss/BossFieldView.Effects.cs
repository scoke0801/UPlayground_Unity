using UnityEngine;
using UnityEngine.Rendering;

namespace UPlayGround.Combat
{
    internal sealed partial class BossFieldView
    {
        static readonly int Phase=Shader.PropertyToID("_Phase");
        static readonly int Tint=Shader.PropertyToID("_Tint");
        static readonly int Pulse=Shader.PropertyToID("_Pulse");
        readonly Transform[] _swords=new Transform[16];
        readonly Transform[] _imprints=new Transform[2];
        readonly MaterialPropertyBlock _properties=new();
        ParticleSystem _twister, _dust;
        ParticleSystem.Particle[] _motes;
        int _swordCount, _decalCount, _alive;
        bool _spinning;
        float _spinTick;
        BossTrialEffects Fx=>_motion.effects;

        Transform Part(string name, Mesh mesh, Material material)
        {
            var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            item.transform.SetParent(_root.transform,false);
            item.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return item.transform;
        }

        // 입자는 월드 좌표로 놓고 초기화부터 소멸까지 시전자의 누적 시간만 쓴다.
        void Mote(Vector3 p,float size,Color c,float alpha)
        {
            if(alpha<=0 || size<=0 || !Fx) return;
            if(!_dust)
            {
                var item=new GameObject("TrialParticles");
                item.transform.SetParent(_root.transform,false);
                _dust=item.AddComponent<ParticleSystem>();
                _dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=_dust.main;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.scalingMode=ParticleSystemScalingMode.Shape;
                main.playOnAwake=false;
                main.maxParticles=Fx.motes;
                var emission=_dust.emission;
                emission.enabled=false;
                var r=item.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial=Fx.dust;
                r.renderMode=ParticleSystemRenderMode.Billboard;
                r.maxParticleSize=1;
                r.shadowCastingMode=ShadowCastingMode.Off;
                _motes=new ParticleSystem.Particle[Fx.motes];
                _dust.Play(false);
                _dust.Pause(false);
            }
            if(_alive>=_motes.Length) return;
            ref var part=ref _motes[_alive++];
            part.position=p;
            part.startColor=Glow(c,alpha);
            part.rotation=_alive*137.508f;
            part.startSize=size;
            part.startLifetime=part.remainingLifetime=1;
            part.randomSeed=(uint)_alive;
        }

        void Imprint(Vector3 at,Vector3 dir,float width,float length,Vector4 phase,Color tint)
        {
            if(!Fx || _decalCount>=_imprints.Length) return;
            var obj=_imprints[_decalCount];
            if(!obj)obj=_imprints[_decalCount]=Part("GroundDecal",Fx.projector,Fx.decal);
            _decalCount++;
            obj.gameObject.SetActive(true);
            obj.SetPositionAndRotation(at,Quaternion.LookRotation(dir));
            obj.localScale=Vector3.Scale(Reciprocal(_root.transform.lossyScale),new Vector3(width,.42f,length));
            _properties.Clear();
            _properties.SetVector(Phase,phase);
            _properties.SetColor(Tint,tint);
            obj.GetComponent<MeshRenderer>().SetPropertyBlock(_properties);
        }

        public void Bait(Vector3 p,float r,bool web)
        {
            if(!Fx)return;
            if(web)
            {
                float size=2*r*Fx.webScale;
                Imprint(p,Vector3.forward,size,size,new Vector4(-1,0,0,_time),Color.white);
                for(int i=0;i<26;i++)
                {
                    var a=i*2.39996f;
                    var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    float t=Mathf.Repeat(_time*.56f+i*.618f,1);
                    Mote(p+v*r*.86f+Vector3.up*(.04f+.38f*t),.09f,new Color(.94f,.75f,1),Mathf.Sin(t*Mathf.PI));
                }
                return;
            }
            if(!_twister)
            {
                // 원본이 켜지면서 자동 재생되기 전에 복제본에서만 궤도 축의 보간 모드를 통일한다.
                var holder=new GameObject("TrialGust");
                holder.transform.SetParent(_root.transform,false);
                holder.SetActive(false);
                var obj=Object.Instantiate(Fx.cyclone,holder.transform,false);
                _twister=obj.GetComponent<ParticleSystem>();
                if(_twister)
                {
                    _twister.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    foreach(var ps in obj.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main=ps.main;
                        main.playOnAwake=false;
                        main.stopAction=ParticleSystemStopAction.None;
                        main.loop=true;
                        var velocity=ps.velocityOverLifetime;
                        if(velocity.orbitalY.mode!=ParticleSystemCurveMode.TwoConstants)continue;
                        var x=velocity.orbitalX;
                        var z=velocity.orbitalZ;
                        if(x.mode==ParticleSystemCurveMode.Constant)
                            velocity.orbitalX=new ParticleSystem.MinMaxCurve(x.constant,x.constant);
                        if(z.mode==ParticleSystemCurveMode.Constant)
                            velocity.orbitalZ=new ParticleSystem.MinMaxCurve(z.constant,z.constant);
                    }
                }
                obj.SetActive(false);
                holder.SetActive(true);
            }
            if(!_twister) return;
            _spinning=true;
            if(!_twister.gameObject.activeSelf || _spinTick<=0)
            {
                _twister.gameObject.SetActive(true);
                _twister.transform.position=p;
                _twister.transform.localScale=Vector3.Scale(Reciprocal(_root.transform.lossyScale),
                    Fx.cyclone.transform.localScale*Fx.cycloneScale);
                _twister.Simulate(.24f,true,true,false);
                _spinTick=_time;
            }
            _twister.transform.position=p;
            _twister.Simulate(Mathf.Max(0,_time-_spinTick),true,false,false);
            _spinTick=_time;
        }

        /// <summary>공중검을 배치하고 실제 가드 위치를 돌려줘 잔광의 끝을 맞춘다.</summary>
        public Vector3 Blade(Vector3 from,Vector3 to,float progress)
        {
            if(!Fx || _swordCount>=_swords.Length)return from;
            var obj=_swords[_swordCount];
            if(!obj)obj=_swords[_swordCount]=Part("AstralEdge",Fx.sword,Fx.steel);
            _swordCount++;
            var axis=(to-from).normalized;
            if(axis.sqrMagnitude<.1f)axis=Vector3.down;
            float t=Mathf.InverseLerp(.65f,1,progress);
            var point=Vector3.Lerp(from,to-axis*Fx.bladeLength,t*t);
            var normal=Mathf.Abs(axis.y)>.88f?_root.transform.forward:Vector3.up;
            obj.gameObject.SetActive(true);
            obj.SetPositionAndRotation(point,Quaternion.LookRotation(axis,normal));
            obj.localScale=Reciprocal(_root.transform.lossyScale);
            _properties.Clear();
            _properties.SetVector(Pulse,new Vector4(_time+_swordCount*.12f,t,0,0));
            obj.GetComponent<MeshRenderer>().SetPropertyBlock(_properties);
            for(int i=0;i<9;i++)
            {
                float k=Mathf.Repeat(_time*1.42f+i*.618f,1);
                var pos=point+axis*(k*1.62f)+obj.right*Mathf.Sin(i*3.7f+_time*2)*.16f;
                Mote(pos,.045f+.074f*k,new Color(.86f,.52f,1),Mathf.Sin(k*Mathf.PI));
            }
            return point;
        }

        public void Focus(Vector3 point,float progress)
        {
            float t=Mathf.Clamp01(progress);
            var tint=Color.Lerp(_motion.accent,Color.white,.24f);
            Mote(point,.54f+.38f*t,tint,.42f);
            for(int i=0;i<24;i++)
            {
                float k=Mathf.Repeat(_time*1.4f+i*.618f,1);
                float a=i*2.4f+k*2;
                var v=new Vector3(Mathf.Cos(a),Mathf.Sin(a),Mathf.Sin(i*5));
                Mote(point+v*(.08f+.47f*k),.126f*(1-k*k),tint,1-k);
            }
        }

        static void Hide(Transform[] pool,int used)
        {
            for(int i=used;i<pool.Length && pool[i];i++)
                if(pool[i].gameObject.activeSelf)pool[i].gameObject.SetActive(false);
        }

        void FlushEffects()
        {
            if(_dust)_dust.SetParticles(_motes,_alive);
            Hide(_swords,_swordCount);
            Hide(_imprints,_decalCount);
            for(int i=_orbCount;i<_orbs.Length && _orbs[i];i++)
                if(_orbs[i].gameObject.activeSelf)_orbs[i].gameObject.SetActive(false);
            if(!_spinning && _twister && _twister.gameObject.activeSelf)
            {
                _twister.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                _twister.gameObject.SetActive(false);
                _spinTick=0;
            }
        }
    }
}
