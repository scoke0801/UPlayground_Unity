using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UPlayGround.Data.Combat;
using UPlayGround.Manager;

namespace UPlayGround.Combat
{
    /// <summary>같은 공격자의 경계와 파편을 재사용한다. 표시와 판정에는 같은 월드 좌표를 전달한다.</summary>
    internal sealed partial class BossFieldView
    {
        readonly GameObject _root;
        readonly Mesh _mesh;
        readonly MeshRenderer _renderer;
        readonly AudioSource _voice;
        readonly List<Vector3> _points = new(16384);
        readonly List<Color> _colors = new(16384);
        readonly List<Vector4> _uv = new(16384);
        readonly List<int> _triangles = new(24576);
        readonly MaterialPropertyBlock _block = new();
        readonly Transform[] _rocks = new Transform[18];
        readonly int[] _holes = { Shader.PropertyToID("_Refuge0"), Shader.PropertyToID("_Refuge1"), Shader.PropertyToID("_Refuge2") };
        BossPatternMotion _motion;
        int _used;
        float _time, _burstTime, _soundTime;
        Vector3 _burst;
        bool _danger;
        static readonly Color Safe = new(.08f, 1.5f, .84f, 1f);
        static readonly Color Hot = new(2.3f, .11f, .055f, 1f);

        public BossFieldView(Transform owner)
        {
            _root = new GameObject("BossField", typeof(MeshFilter), typeof(MeshRenderer), typeof(AudioSource));
            _root.transform.SetParent(owner, false);
            _mesh = new Mesh { name = "BossField" };
            _mesh.MarkDynamic();
            _root.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _root.GetComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _voice = _root.GetComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = .7f;
            _voice.minDistance = 6;
            _voice.maxDistance = 32;
        }

        public void Begin(BossPatternMotion motion,bool playSound=true)
        {
            _motion = motion;
            _renderer.sharedMaterial = motion.fieldMaterial;
            _root.SetActive(true);
            _burstTime = _soundTime = -10f;
            _interceptRadius=0;
            if (playSound && motion.call) Sound(motion.call, motion.voiceVolume);
        }

        void Sound(AudioClip clip,float volume)
        {
            _voice.PlayOneShot(clip,volume);
#if UNITY_EDITOR
            BossPatternMotion.RecordSound(clip,volume);
#endif
        }

        public void Clear()
        {
            if (!_root) return;
            EndBreath();
            _alive=_swordCount=_decalCount=_orbCount=0;
            _spinning=false;
            FlushEffects();
            _voice.Stop();
            _mesh.Clear();
            _root.SetActive(false);
            for (int i = 0; i < _rocks.Length; i++) if (_rocks[i]) _rocks[i].gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (_mesh) UnityEngine.Object.Destroy(_mesh);
            if (_root) UnityEngine.Object.Destroy(_root);
        }

        public void Frame(float time)
        {
            _time = time;
            _alive=_swordCount=_decalCount=_orbCount=0;
            _spinning=false;
            _used = 0;
            _points.Clear();
            _triangles.Clear();
            _uv.Clear();
            _colors.Clear();
            _block.Clear();
            _danger = false;
            if (_glare) _glare.enabled=false;
        }

        public void Flash(Vector3 point, bool counter = false)
        {
            if (_time - _soundTime < .09f) return;
            ImpactSound(counter);
            _burstTime = _time;
            _interceptRadius=0;
            _burst = point;
            if (!string.IsNullOrEmpty(_motion.effect)) ActorSvc.Objects?.ShowFX(_motion.effect, point, duration: .53f);
        }

        void ImpactSound(bool counter)
        {
            _soundTime=_time;
            Sound(counter ? _motion.flinch : _motion.impact, _motion.impactVolume);
        }

        public void Stone(Vector3 at, Vector3 scale, Quaternion rotation)
        {
            if (_used == _rocks.Length) return;
            Transform part = _rocks[_used];
            if (!part)
            {
                var rock = new GameObject("Basalt", typeof(MeshFilter), typeof(MeshRenderer));
                part = _rocks[_used] = rock.transform;
                part.SetParent(_root.transform, false);
                rock.GetComponent<MeshFilter>().sharedMesh = _motion.stone;
                rock.GetComponent<MeshRenderer>().sharedMaterial = _motion.stoneMaterial;
            }
            _used++;
            part.gameObject.SetActive(true);
            part.SetPositionAndRotation(at, rotation);
            part.localScale = Vector3.Scale(scale, Reciprocal(_root.transform.lossyScale));
        }

        static Vector3 Reciprocal(Vector3 v) => new(1f / v.x, 1f / v.y, 1f / v.z);

        public void Finish()
        {
            float t = _time - _burstTime;
            if(_interceptRadius>0) Shatter(t);
            else if(t>=0 && t<.4f)
            {
                float k=t/.4f;
                Mote(_burst,2f+3.5f*k,_motion.accent,1-k);
                for(int i=0;i<52;i++)
                {
                    float a=i*2.4f;
                    var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(i*.8f)*.64f+.45f,Mathf.Sin(a));
                    Mote(_burst+dir*(k*(.65f+.46f*(i%6))),(.12f+.09f*(i%3))*(1-k),_motion.accent,1-k*k);
                }
            }
            if (t >= 0 && t < .54f && _motion.stoneImpact)
            {
                var glow=Color.Lerp(_motion.accent,Color.white,.48f);
                float wave=1-(1-t/.54f)*(1-t/.54f);
                Vector3 surface=_burst+Vector3.up*.09f;
                Arc(surface,Vector3.forward,360,wave*3.7f,wave*3.7f+.28f*(1-wave),Glow(glow,1-wave));
                for(int i=0;i<32;i++)
                {
                    var u=Quaternion.Euler(0,i*137,0)*Vector3.forward;
                    var side=Vector3.Cross(u,Vector3.up);
                    var velocity=u*(3+i%7)+Vector3.up*(1.75f+i%10);
                    Vector3 head=surface+velocity*t+Vector3.down*(11*t*t);
                    Vector3 tail=head-velocity*(.038f*(1-wave));
                    float width=(.032f+.014f*(i%3))*(1-wave);
                    Quad(tail,head-side*width,head+velocity*.012f,head+side*width,Glow(glow,1-wave));
                    if(i%2==0) continue;
                    var seam=surface+u*(.38f+wave*(1.4f+i%4));
                    var pivot=Vector3.Lerp(surface,seam,.62f)+side*(.22f*Mathf.Sin(i));
                    Beam(surface,pivot,width,Glow(_motion.accent,1-wave));
                    Beam(pivot,seam,width*.48f,Glow(glow,1-wave));
                }
                for (int i = 0; i < 13; i++)
                {
                    var q = Quaternion.Euler(i * 71 + t*440,i*137,t*270);
                    var velocity = Quaternion.Euler(0,i * 137,0) * Vector3.forward * (2.4f + i%4);
                    Stone(_burst + velocity*t + Vector3.up * Mathf.Max(0, t*(3.8f+i%5-12*t)),
                        Vector3.one*(.09f+.053f*(i%3))*(1-t/.54f),q);
                }
            }
            for (int i = _used; i < _rocks.Length && _rocks[i]; i++) _rocks[i].gameObject.SetActive(false);
            _mesh.Clear();
            FlushEffects();
            if (_points.Count == 0) return;
            _mesh.SetVertices(_points);
            _mesh.SetColors(_colors);
            _mesh.SetUVs(0,_uv);
            _mesh.SetTriangles(_triangles,0);
            _renderer.SetPropertyBlock(_block);
        }

        static Color Glow(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        void Vertex(Vector3 p, Color c)
        {
            _points.Add(_root.transform.InverseTransformPoint(p));
            _colors.Add(c);
            _uv.Add(_motion.swordSeals ? new Vector4(0,0,-1,0) : _danger ? new Vector4(1,0,0,0) : Vector4.zero);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int n = _points.Count;
            Vertex(a, color); Vertex(b, color); Vertex(c, color); Vertex(d, color);
            _triangles.Add(n); _triangles.Add(n+1); _triangles.Add(n+2);
            _triangles.Add(n); _triangles.Add(n+2); _triangles.Add(n+3);
        }

        void Arc(Vector3 p, Vector3 d, float angle, float inner, float outer, Color color)
        {
            if (angle <= 0 || outer <= inner) return;
            int n = Mathf.Max(3, Mathf.CeilToInt(angle/6));
            Vector3 from = Quaternion.AngleAxis(-angle*.5f, Vector3.up)*d;
            Quaternion step = Quaternion.AngleAxis(angle/n,Vector3.up);
            for(int i=0;i<n;i++)
            {
                Vector3 to = step*from;
                Quad(p+from*inner, p+from*outer,p+to*outer,p+to*inner,color);
                from = to;
            }
        }

        public void Beam(Vector3 a, Vector3 b, float width, Color color)
        {
            var axis=(b-a).normalized;
            var r = Vector3.Cross(axis,Mathf.Abs(axis.y)>.95f?Vector3.forward:Vector3.up).normalized*width;
            Quad(a-r,a+r,b+r,b-r,color);
            r = Vector3.Cross(axis,r);
            Quad(a-r,a+r,b+r,b-r,color);
        }

        public void Comet(Vector3 point,Vector3 tangent,float amount)
        {
            for(int i=0;i<32;i++)
            {
                float k=Mathf.Repeat(_time*1.83f+i*.618f,1);
                var offset=new Vector3(Mathf.Sin(i*7),Mathf.Cos(i*2.71f),Mathf.Sin(i*2.71f));
                Mote(point+offset*(.39f+.43f*k)-tangent.normalized*(k*amount*2),.12f+k*.45f,_motion.accent,(1-k)*amount);
            }
        }

        public void Perimeter(Vector3 center,float radius,Vector3 heading)
        {
            center.y+=.05f;
            var edge=Glow(_motion.accent,.9f);
            Arc(center,heading,360,radius-.11f,radius,edge);
            for(int i=0;i<72;i++)
            {
                var u=Quaternion.AngleAxis(5*i,Vector3.up)*heading;
                var p=center+u*radius;
                var r=Vector3.Cross(u,Vector3.up)*.62f;
                float h=.26f+.23f*Mathf.Pow(Mathf.Max(0,Vector3.Dot(u,heading)),4);
                Quad(p-r,p+r,p+r+Vector3.up*h,p-r+Vector3.up*h,Glow(edge,.28f));
                Beam(p,p+Vector3.up*(h+.16f),.028f,edge);
            }
        }

        // 목적지가 시야 밖으로 나가도 발밑에서 찾을 수 있는 길잡이. 도착하거나 반격이 열리면 즉시 거둔다.
        public void Guide(Vector3 player,Vector3 point,float radius)
        {
            var delta=Vector3.ProjectOnPlane(point-player,Vector3.up);
            if(delta.sqrMagnitude<radius*radius) return;
            var step=delta.normalized;
            var side=Vector3.Cross(step,Vector3.up);
            for(int i=0;i<3;i++)
            {
                float k=Mathf.Repeat(_time*1.75f+i/3f,1);
                var tip=player+step*(.94f+k*.88f)+Vector3.up*.13f;
                var c=Glow(Safe,(1-k*k)*.95f);
                Beam(tip,tip-step*.18f+side*.21f,.043f,c);
                Beam(tip,tip-step*.18f-side*.21f,.043f,c);
            }
        }

        public void Gold(Vector3 p,float radius)
        {
            p.y+=.11f;
            var gold=new Color(2,1.2f,.09f);
            Arc(p,Vector3.forward,360,radius*.84f,radius,gold);
            for(int i=0;i<6;i++)
            {
                var u=Quaternion.AngleAxis(i*60,Vector3.up)*Vector3.forward;
                Arc(p+u*radius*.38f,u,360,radius*.23f,radius*.29f,gold);
            }
        }

        public void Follow(Transform owner,int count,float time)
        {
            if(!_motion || !_root)return;
            if(!_root.activeSelf)Begin(_motion,false);
            Frame(time);
            Rack(owner,count);
            Finish();
        }

        public void Rack(Transform owner,int count)
        {
            for(int i=0;i<count;i++)
            {
                var pt=owner.position+owner.right*((i%2==0?-1:1)*(1+i/2*.53f))+Vector3.up*(2.65f-i/2*.3f);
                float sign=i%2==0?-1:1;
                pt+=Vector3.up*(.083f*Mathf.Sin(_time*3.4f+i));
                Blade(pt,pt+owner.forward*.4f-Vector3.up*1.6f+owner.right*(sign*(i/2)*.23f),0);
            }
        }

        public void Beacon(Vector3 p, float radius, float charge, int hole = -1)
        {
            if (hole >= 0) _block.SetVector(_holes[hole],new Vector4(p.x,p.z,radius,0));
            p.y += .065f;
            Arc(p,Vector3.forward,360,0,radius,Glow(Safe,.13f));
            Arc(p,Vector3.forward,360,radius-.075f,radius,Safe);
            for(int i=0;i<24;i++)
            {
                var u=Quaternion.AngleAxis(15*i,Vector3.up)*Vector3.forward;
                Vector3 q=p+u*(radius-.11f);
                Beam(q,q-u*(i%3==0?.16f:.076f),.015f,Glow(Safe,.82f));
                float k=Mathf.Repeat(_time*1.45f+i*.618f,1);
                Vector3 mote=q-u*(.23f*k)+Vector3.up*k*(.45f+.49f*charge);
                Beam(mote,mote+Vector3.up*.1f,.018f,Glow(Safe,1-k));
            }
            float sweep = Mathf.Clamp01(charge)*360;
            Arc(p,Quaternion.AngleAxis(sweep*.5f,Vector3.up)*Vector3.forward,sweep,radius*.73f,radius*.89f,Safe);
            for (int i=0;i<4;i++)
            {
                var u = Quaternion.Euler(0,i*90+_time*32,0)*Vector3.forward;
                var v = Vector3.Cross(Vector3.up,u);
                var a = p+u*radius*.5f;
                Beam(a+v*.19f,a-u*.18f,.034f,Safe);
                Beam(a-v*.19f,a-u*.18f,.034f,Safe);
            }
        }

        public void Field(StrikeField f, Vector3 p, Vector3 d, float progress, bool rush=false)
        {
            if (_motion.swordSeals && f.shape!=FieldShape.Fan)
            {
                SwordSeal(f,p,d,progress);
                return;
            }
            // 돌진 전 가시 범위는 바닥에 투영하고 양옆으로 흩어지는 입자로 방향을 알린다.
            if(rush && f.shape==FieldShape.Line && Fx && _decalCount<_imprints.Length && f.length>0 && f.radius>0)
            {
                Imprint(p+d*(f.length*.5f),d,2*f.radius,f.length,new Vector4(1,progress,-2,_time),Hot);
                var side=Vector3.Cross(Vector3.up,d);
                for(int i=0;i<48;i++)
                {
                    float t=Mathf.Repeat(_time*.97f+i*.618034f,1);
                    float w=f.radius*(i%2==0?1:-1)*(.76f+.2f*Mathf.Cos(i*17));
                    Mote(p+d*(t*f.length)+side*w+Vector3.up*(.06f+.18f*t),.17f,new Color(1,.38f,.12f),.92f*Mathf.Sin(t*Mathf.PI));
                }
                return;
            }
            _danger = true;
            p.y += .048f;
            var c = Color.Lerp(Hot,_motion.accent,.26f);
            Color edge = Glow(c,.98f), fill = Glow(c,.19f+.27f*progress);
            var r = Vector3.Cross(Vector3.up,d)*f.radius;
            if (f.shape == FieldShape.Line)
            {
                var b = p+d*f.length;
                var t = Vector3.Lerp(b,p,progress);
                Quad(p-r,p+r,b+r,b-r,Glow(Hot,.14f));
                Quad(t-r,t+r,b+r,b-r,fill);
                Beam(p-r,b-r,.053f,edge); Beam(p+r,b+r,.053f,edge);
                Beam(t-r,t+r,.044f,edge); Beam(b-r,b+r,.05f,edge);
                for(int i=0;i<6;i++)
                {
                    var head=p+d*(Mathf.Repeat(.15f*i+_time*.38f,1)*f.length);
                    Beam(head,head-d*.48f+r*.26f,.048f,edge);
                    Beam(head,head-d*.48f-r*.26f,.048f,edge);
                }
            }
            else
            {
                float angle = f.shape == FieldShape.Fan ? f.angle : 360;
                float start = Mathf.Lerp(f.radius,f.inner,progress);
                Arc(p,d,angle,f.inner,f.radius,Glow(Hot,.13f));
                Arc(p,d,angle,start,f.radius,fill);
                Arc(p,d,angle,f.radius-.082f,f.radius,edge);
                Arc(p,d,angle,Mathf.Max(f.inner,start-.055f),start,edge);
                if (f.inner>0) Arc(p,d,angle,f.inner,f.inner+.075f,edge);
                int ticks=Mathf.Max(6,Mathf.FloorToInt(angle/10));
                for(int i=0;i<ticks;i++)
                {
                    var h=Quaternion.AngleAxis(angle*((i+.5f)/ticks-.5f),Vector3.up)*d;
                    var dot=p+h*(f.radius-.1f);
                    Beam(dot,dot-h*(i%3==0?.3f:.13f),.024f,edge);
                }
                if (angle<360) for(int i=-1;i<=1;i+=2)
                    Beam(p,p+Quaternion.AngleAxis(i*angle*.5f,Vector3.up)*d*f.radius,.04f,edge);
            }
            _danger = false;
        }
    }
}
