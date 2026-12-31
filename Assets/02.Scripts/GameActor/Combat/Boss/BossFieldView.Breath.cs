using UnityEngine;
using UPlayGround.Data.Combat;

namespace UPlayGround.Combat
{
    internal sealed partial class BossFieldView
    {
        static readonly int PlayerMask=Shader.PropertyToID("_Player");
        Light _glare;
        bool _emitting;
        static readonly Color Flame=new(1,.34f,.045f);
        static readonly Color Soul=new(.56f,.16f,.97f);
        static readonly Color Storm=new(.16f,.68f,1);
        static readonly Color Petal=new(1,.42f,.68f);

        void EndBreath()
        {
            if(_dust && _emitting)_dust.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(null);
            _emitting=false;
            if(_glare)_glare.enabled=false;
        }

        public void WarnJet(Vector3 floor,Vector3 aim,StrikeField field,float startRadius,float progress)
        {
            Imprint(floor+aim*(field.length*.5f),aim,field.radius*2,field.length,
                new Vector4(startRadius/field.radius,progress,-1,_time),_motion.accent);
        }

        public void Breathe(Vector3 mouth,Vector3 floor,Vector3 aim,StrikeField field,float age,
            float windup,float end,float front,float startRadius,Vector3 player)
        {
            if(!Fx)return;
            bool fire=_motion.jetForm==BossPatternMotion.BreathForm.Flame;
            bool vortex=_motion.jetForm==BossPatternMotion.BreathForm.Vortex;
            bool arc=_motion.jetForm==BossPatternMotion.BreathForm.Lightning;
            Color tint=fire?Flame:vortex?Soul:arc?Storm:Petal;
            var side=Vector3.Cross(Vector3.up,aim);
            float charge=Mathf.Clamp01(age/windup);
            if(!_glare)
            {
                _glare=new GameObject("BreathLight").AddComponent<Light>();
                _glare.transform.SetParent(_root.transform,false);
                _glare.type=LightType.Point;
                _glare.shadows=LightShadows.None;
                _glare.range=5;
            }
            _glare.enabled=true;
            _glare.color=tint;
            _glare.intensity=charge*charge*(3.2f+.55f*Mathf.Sin(age*43));
            _glare.transform.position=mouth+aim*.65f;
            Mote(mouth,charge*1.8f,tint,.72f);
            Mote(mouth,charge*.82f,Color.white,.94f);
            if(age<windup)
            {
                for(int i=0;i<90;i++)
                {
                    float t=Mathf.Repeat(age*(1.2f+.11f*(i%3))+i*.618f,1);
                    float a=i*2.39996f+t*1.6f;
                    var v=side*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a)+aim*(.23f+i%5*.1f);
                    Mote(mouth+v*(2*(1-t*t)),.08f+t*.19f,Color.Lerp(tint,Color.white,t*.7f),t*charge);
                }
                return;
            }
            if(!_emitting && _motion.jetSound) Sound(_motion.jetSound,_motion.jetVolume);
            _emitting=true;
            _properties.Clear();
            _properties.SetVector(PlayerMask,new Vector4(player.x,player.y,player.z,Fx.silhouetteRadius));
            _dust.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(_properties);
            if(front<=.001f)return;
            float fade=Mathf.Clamp01((end-age)*9);
            float width=field.radius;
            float length=field.length;
            Imprint(floor+aim*(length*.5f),aim,width*2,length,new Vector4(startRadius/width,front,fade,age),tint);
            var tip=floor+aim*length+Vector3.up*.2f;
            // 발사축을 따라 입자가 전진한다. 앞선 입자가 도달하지 않은 위치에는 불씨도 생기지 않는다.
            if(arc)
            {
                var prev=mouth;
                for(int j=1;j<=38;j++)
                {
                    float k=front*j/38;
                    float span=Mathf.Lerp(startRadius,width,k);
                    float jump=Mathf.Sin(j*73.1f+Mathf.Floor(age*21));
                    var p=Vector3.Lerp(mouth,tip,k)+span*(side*jump*.29f+Vector3.up*(Mathf.Cos(j*49+jump)*.41f));
                    for(int q=0;q<11;q++)
                    {
                        var pos=Vector3.Lerp(prev,p,q/11f);
                        Mote(pos,Fx.sparkSize*2.84f,tint,.42f*fade);
                        Mote(pos,Fx.sparkSize,Color.white,fade);
                    }
                    if(j%6==1)
                    {
                        var v=(side*jump+Vector3.up*.55f)*span*.6f;
                        for(int q=0;q<18;q++)
                        {
                            float t=q/18f;
                            Mote(p+v*t+aim*(Mathf.Abs(t-.4f)*.83f-.3f),.093f,tint,fade*(1-t));
                        }
                    }
                    prev=p;
                }
            }
            else
            {
                int total=Fx.streamCount;
                for(int i=0;i<total;i++)
                {
                    float k=Mathf.Repeat(age*(1.08f+i%5*.061f)+i*.618034f,1);
                    if(k>front)continue;
                    float a=i*2.39996f+Fx.turnRate*age+k*(vortex?15:5);
                    float span=Mathf.Lerp(startRadius,width,k);
                    float noise=Mathf.Sin(i*57.43f+age*5);
                    float radius=(vortex?.66f:.57f)*span*(.58f+.36f*noise);
                    var v=Vector3.up*Mathf.Sin(a)+side*Mathf.Cos(a);
                    var p=Vector3.Lerp(mouth,tip,k);
                    float strength=fade*Mathf.Clamp01((front-k)*16+.25f);
                    float size=(fire?Fx.fireSize:Fx.soulSize)*Mathf.Lerp(.49f,1.14f,k);
                    var shell=fire?Color.Lerp(new Color(.72f,.085f,.015f),tint,.5f+.45f*noise):
                        vortex?Color.Lerp(new Color(.16f,.027f,.4f),tint,.48f+.39f*noise):tint;
                    Mote(p+v*radius,size*(1.23f+.34f*noise),shell,.54f*strength);
                    var heart=vortex?new Color(.57f,.88f,1):fire?new Color(1,.85f,.26f):Color.white;
                    float coreOffset=(.18f+.14f*Mathf.Sin(i*37.74f))*span;
                    var core=p+v*coreOffset+aim*(noise*.31f);
                    Mote(core,size*(.54f+.17f*noise),heart,.53f*strength);
                    Mote(core-aim*(.2f*size),size*.45f,tint,.34f*strength);
                    float curl=k*(vortex?23:11)-age*Fx.turnRate+i%3*2.0944f+noise*(vortex?.22f:1.8f);
                    var orbit=side*Mathf.Cos(curl)+Vector3.up*Mathf.Sin(curl);
                    Mote(p+orbit*((.68f+.22f*noise)*span),.13f+.16f*(noise+1),Color.Lerp(tint,Color.white,.4f),strength*.73f);
                    if(i%2==0)Mote(p+v*span+Vector3.up*k*.25f,.068f+.073f*k,heart,strength);
                }
            }
            for(int i=0;i<Fx.surfaceCount;i++)
            {
                float k=Mathf.Repeat((i+.5f)*.618034f,1);
                if(k>front)continue;
                float t=Mathf.Repeat(age*(1.48f+i%4*.28f)+i*.4167f,1);
                float span=Mathf.Lerp(startRadius,width,k);
                var p=floor+aim*(k*length)+side*(span*.82f*Mathf.Sin(i*17.6f));
                var offset=Vector3.up*(.06f+t*t*(fire?1.05f:arc?.35f:.58f));
                Mote(p+offset,arc?.16f:.34f*(1-t)+.18f,tint,fade*(1-t*t));
                Mote(p+offset*1.7f,.071f,Color.Lerp(tint,Color.white,.61f),fade*(1-t));
            }
        }

        public void Transfer(Vector3 from,Vector3 to,float t,bool drain)
        {
            var side=Vector3.Cross((to-from).normalized,Vector3.up);
            for(int i=0;i<32;i++)
            {
                float k=Mathf.Clamp01(t*1.25f-i*.009f);
                float a=k*7+i*.065f;
                var p=Vector3.Lerp(from,to,k)+Vector3.up*Mathf.Sin(k*Mathf.PI)*1.45f+
                    side*(.5f*Mathf.Sin(a)*Mathf.Sin(k*Mathf.PI));
                var color=drain?new Color(.24f,.97f,.83f):_motion.accent;
                Mote(p,.4f*(1-i/33f),color,1-k*k);
            }
        }
    }
}
