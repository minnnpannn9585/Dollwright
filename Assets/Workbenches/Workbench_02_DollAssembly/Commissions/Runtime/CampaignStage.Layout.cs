using System.Collections.Generic;
using UnityEngine;

namespace Dollwright.RetrievalDemo
{
    public sealed partial class CampaignStage
    {
        sealed class Surface
        {
            public Vector2 a,b,off,on;
            public int mechanism;
            public float belt,blend;
            public Transform mesh;
            public Transform[] teeth;
            public float Height(float x)=>Mathf.Lerp(a.y,b.y,Mathf.InverseLerp(a.x,b.x,x));
            public bool Covers(float x)=>x>=Mathf.Min(a.x,b.x)-.015f&&x<=Mathf.Max(a.x,b.x)+.015f;
        }
        readonly List<Surface> surfaces=new List<Surface>();
        readonly List<Vector2> switches=new List<Vector2>(),rings=new List<Vector2>();
        readonly List<Transform> caps=new List<Transform>();
        readonly List<Material> materials=new List<Material>();
        Material stone,wood,brass,teal,pale,rose;
        Transform prize,windArrow,cord;Vector2 finish,prizePoint,refitPoint;
        const int Layer=27;

        Material Paint(Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetColor("_BaseColor",color);materials.Add(m);return m;}
        Transform Shape(string name,Vector3 pos,Vector3 size,Material material,PrimitiveType type=PrimitiveType.Cube,Transform parent=null){
            var obj=GameObject.CreatePrimitive(type);obj.name=name;obj.layer=Layer;
            obj.GetComponent<Collider>().enabled=false;
            var t=obj.transform;t.SetParent(parent?parent:transform,false);t.localPosition=pos;t.localScale=size;
            obj.GetComponent<Renderer>().sharedMaterial=material;return t;
        }
        void Beam(Transform t,Vector2 a,Vector2 b,float width,float z){
            Vector2 center=(a+b)*.5f,d=b-a;t.localPosition=new Vector3(center.x,center.y,z);
            t.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            t.localScale=new Vector3(d.magnitude,width,.44f);
        }
        void Segment(Vector2 a,Vector2 b,float belt=0,int mechanism=0,Vector2? active=null){
            var s=new Surface{a=a,b=b,off=b,on=active??b,belt=belt,mechanism=mechanism};
            s.mesh=Shape(belt==0?"平台":"齿轮带",Vector3.zero,Vector3.one,belt==0?stone:wood);
            if(belt!=0){
                int n=Mathf.Max(2,Mathf.RoundToInt((a-b).magnitude/.45f));
                s.teeth=new Transform[n];
                for(int i=0;i<n;i++)s.teeth[i]=Shape("带齿",new Vector3((i+.5f)/n-.5f,.15f,-.51f),new Vector3(.07f/n,.66f,.12f),brass,PrimitiveType.Cube,s.mesh);
            }
            surfaces.Add(s);DrawSurface(s);
        }
        void DrawSurface(Surface s){Beam(s.mesh,s.a-Vector2.up*.1f,s.b-Vector2.up*.1f,.2f,.05f);}
        void Floor(float x,float end,float y,float belt=0)=>Segment(new Vector2(x,y),new Vector2(end,y),belt);
        void Plate(float x,float y){
            switches.Add(new Vector2(x,y));
            plateBases.Add(Shape("按钮底座",new Vector3(x,y+.04f,-.18f),new Vector3(1,.09f,.65f),stone));
            caps.Add(Shape("重量按钮",new Vector3(x,y+.13f,-.2f),new Vector3(.84f,.12f,.64f),brass));
        }
        void Ring(float x,float y){
            rings.Add(new Vector2(x,y));
            Shape("路灯柱",new Vector3(x+.48f,(y-1)*.5f,.8f),new Vector3(.08f,y+1,.1f),wood);
            Shape("悬臂",new Vector3(x+.24f,y+.17f,.55f),new Vector3(.57f,.08f,.12f),wood);
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var t=Shape("吊环",new Vector3(x+.18f*Mathf.Cos(a),y+.18f*Mathf.Sin(a),0),new Vector3(.11f,.055f,.10f),brass);t.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90);}
        }
        Transform Arrow(float x,float y){
            var pivot=new GameObject("风向").transform;pivot.SetParent(transform,false);pivot.localPosition=new Vector3(x,y,.7f);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2){
                var t=Shape("风纹",new Vector3(j*.15f,i*.95f,0),new Vector3(.43f,.065f,.1f),teal,PrimitiveType.Cube,pivot);
                t.localRotation=Quaternion.Euler(0,0,-j*43);
            }
            return pivot;
        }
        void Layout(){
            stone=Paint(new Color(.30f,.38f,.40f));wood=Paint(new Color(.53f,.39f,.25f));brass=Paint(new Color(.96f,.71f,.32f));
            teal=Paint(new Color(.41f,.81f,.75f));pale=Paint(new Color(.94f,.86f,.73f));rose=Paint(new Color(.72f,.37f,.35f));
            if(Level==1){
                Floor(-2,13,0);Floor(-1,1.3f,4.1f,-2.8f);
                Segment(new Vector2(5,2.2f),new Vector2(5.1f,.4f),-2.8f,1,new Vector2(1.3f,4.1f));
                Floor(5,8.8f,2.2f,-2.8f);
                Segment(new Vector2(8.8f,2.2f),new Vector2(12,0),-2.8f,2,new Vector2(11.8f,4.4f));
                Segment(new Vector2(11.65f,0),new Vector2(12.7f,0),-2.8f,5);
                Plate(2,0);Plate(6.7f,0);Plate(12,0);prizePoint=new Vector2(.7f,4.1f);finish=new Vector2(-.45f,4.1f);
            }else if(Level==2){
                Floor(-1.6f,1,0);Floor(4.1f,6.3f,0);Floor(9.3f,11,0);
                Ring(2.2f,3.1f);Ring(7.7f,3.25f);Ring(15.8f,5.35f);
                Plate(10.5f,0);Segment(new Vector2(13.8f,2.5f),new Vector2(11,4.85f),2.4f,3,new Vector2(10.75f,0));
                Floor(13.8f,14.8f,2.5f);Floor(18.5f,21,2.25f);finish=new Vector2(20,2.25f);
            }else{
                Floor(-1.7f,1,0);Ring(2.2f,3.25f);Ring(7.2f,3.8f);
                Floor(4,6,0);Floor(8.8f,12.5f,-.55f);refitPoint=new Vector2(11.25f,-.55f);
                Shape("中转工作台",refitPoint+Vector2.up*.42f,new Vector3(1.1f,.85f,.65f),wood);
                Floor(12.7f,15.4f,3.4f);Floor(19,21.7f,3.65f);Plate(20.6f,3.65f);
                Arrow(17,2);windArrow=Arrow(24.2f,2);
                Floor(27.2f,31.4f,1.2f);Plate(29.75f,1.2f);
                Segment(new Vector2(29.18f,1.2f),new Vector2(29.78f,1.2f),2.7f,6);
                Segment(new Vector2(29.77f,1.2f),new Vector2(30.3f,1.2f),-2.7f,6);
                Segment(new Vector2(26.1f,6.4f),new Vector2(30,8.5f),-2.7f,4,new Vector2(29.8f,1.2f));
                Floor(24.2f,26.1f,6.4f,-2.7f);finish=new Vector2(24.65f,6.4f);
                for(int i=0;i<36;i++){var t=Shape("荆棘",new Vector3(14+i*.5f,-1.22f,.2f),new Vector3(.37f,.37f,.32f),rose);t.localRotation=Quaternion.Euler(0,0,45);}
                // The second ring's right crest and the pickup share the same fixed rope length.
                prizePoint=rings[1]+new Vector2(Mathf.Sin(MaxAngle),-Mathf.Cos(MaxAngle))*Rope;
            }
            if(Level!=2){
                prize=Shape(Level==1?"吊环手":"滑翔翼",prizePoint+Vector2.up*.5f,new Vector3(.62f,.46f,.22f),brass);
                RouteParts.Shape(prize.gameObject,Level==1?FreeAssembly.Hook:FreeAssembly.Wing);
            }
            exitFrame=Shape("出口门",finish+Vector2.up*.85f,new Vector3(.9f,1.7f,.15f),wood);
            exitFrame.localPosition+=Vector3.forward*.55f;
            exitLeaf=Shape("出口门内",finish+Vector2.up*.72f,new Vector3(.65f,1.44f,.12f),teal);
            exitLeaf.localPosition+=Vector3.forward*.42f;
            cord=Shape("吊线",Vector3.zero,Vector3.one,brass);
        }
        void OnDestroy(){foreach(var m in materials)if(m)Destroy(m);}
    }
}
