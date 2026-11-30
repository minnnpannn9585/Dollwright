using System.Collections.Generic;
using UnityEngine;

namespace Dollwright.RetrievalDemo
{
    public sealed partial class CampaignStage:MonoBehaviour
    {
        const float Rope=3.05f,MaxAngle=1.36f,Gravity=15f;
        struct LoosePiece { public bool used;public Vector2 at;public float floor,time; }
        struct Frame {
            public Vector2 feet,velocity;
            public int ring;
            public float phase,amplitude,time,tilt1,tilt2,dark;
            public bool reward;
            // Copy on drop: previous frames keep the exact same immutable array.
            public LoosePiece[] loose;
        }
        Frame now,start;
        readonly List<Frame> history=new List<Frame>();
        readonly List<Transform> visuals=new List<Transform>();
        List<WorkshopCampaign.Piece> outfit;
        WorkshopCampaign owner;
        Transform actor; Camera cameraView;
        bool[] pressed;
        public int Level{get;private set;}
        public Vector2 Feet=>now.feet;
        public bool Hanging=>now.ring>=0;
        public float SwingAngle=>now.amplitude*Mathf.Sin(now.phase);
        public bool Reward=>now.reward;
        public int Weight=>1+outfit.Count-CountDropped();
        int CountDropped(){int n=0;foreach(var d in now.loose)if(d.used)n++;return n;}
        bool Has(int kind){for(int i=0;i<outfit.Count;i++)if(outfit[i].kind==kind&&!now.loose[i].used)return true;return false;}
        public List<WorkshopCampaign.Piece> Remaining(){
            var result=new List<WorkshopCampaign.Piece>();for(int i=0;i<outfit.Count;i++)if(!now.loose[i].used)result.Add(outfit[i]);return result;
        }
        string hint;float hintEnd,eTime;bool menu,eConsumed;Vector2 menuScroll;
        GUIStyle hintStyle,choiceStyle;

        public void Initialize(WorkshopCampaign campaign,int level,List<WorkshopCampaign.Piece> pieces,FreeAssembly free){
            Level=level;owner=campaign;outfit=pieces;Layout();pressed=new bool[switches.Count];
            actor=new GameObject("人偶").transform;actor.SetParent(transform,false);
            Shape("躯干",Vector3.zero,FreeAssembly.TorsoSize,pale,PrimitiveType.Cube,actor);
            foreach(var p in outfit){
                var t=Instantiate(free.parts[p.kind].gameObject,actor).transform;t.localPosition=p.position;t.localRotation=p.rotation;t.gameObject.SetActive(true);
                foreach(var node in t.GetComponentsInChildren<Transform>(true))node.gameObject.layer=Layer;
                foreach(var c in t.GetComponentsInChildren<Collider>())c.enabled=false;
                foreach(var r in t.GetComponentsInChildren<Renderer>()){r.SetPropertyBlock(null);r.sharedMaterial=r.name=="Eye"?stone:teal;}
                visuals.Add(t);
            }
            var viewer=new GameObject("横版镜头");viewer.transform.SetParent(transform,false);
            cameraView=viewer.AddComponent<Camera>();cameraView.orthographic=true;cameraView.cullingMask=1<<Layer;
            cameraView.clearFlags=CameraClearFlags.SolidColor;cameraView.backgroundColor=new Color(.14f,.18f,.22f);cameraView.farClipPlane=50;
            if(Level==1)BuildWorkshopArt();
            start=new Frame{feet=level==3&&owner.progress.checkpoint?new Vector2(13.45f,3.4f):Vector2.zero,ring=-1,loose=new LoosePiece[outfit.Count],reward=level==3&&owner.progress.checkpoint};
            if(level==1)start.tilt2=-1;
            now=start;SyncView();Hint(1,"A / D 移动     长按 Z 回溯");
        }
        void Hint(int bit,string text){if(Time.unscaledTime<hintEnd || !owner.FirstHint(bit))return;hint=text;hintEnd=Time.unscaledTime+3.2f;}
        Vector2 LoosePosition(LoosePiece d){float t=now.time-d.time;return new Vector2(d.at.x,Mathf.Max(d.floor,d.at.y-.5f*Gravity*t*t));}
        float FloorBelow(Vector2 p){float best=-8;foreach(var s in surfaces)if(s.Covers(p.x)){float h=s.Height(p.x);if(h<=p.y+.10f)best=Mathf.Max(best,h);}return best;}
        bool OverPlate(Vector2 p,int i)=>Mathf.Abs(p.x-switches[i].x)<=.49f && Mathf.Abs(p.y-switches[i].y)<.24f;
        void Weigh(){
            for(int i=0;i<pressed.Length;i++){
                int weight=OverPlate(now.feet,i)?Weight:0;
                foreach(var drop in now.loose)if(drop.used&&OverPlate(LoosePosition(drop),i))weight++;
                pressed[i]=weight>=1;
                caps[i].localPosition=new Vector3(switches[i].x,switches[i].y+(pressed[i]?.075f:.15f),-.21f);
            }
            if(windArrow)windArrow.localRotation=Quaternion.Euler(0,0,pressed[0]?0:180);
        }
        bool Active(int mechanism){
            switch(mechanism){
                case 1:return pressed[0];case 2:return pressed[1]&&!pressed[2];
                case 3:return pressed[0];case 4:return pressed[1];case 5:return pressed[1]&&pressed[2]&&Mathf.Abs(now.tilt2)<.04f;case 6:return pressed[1]&&now.tilt2>.96f;default:return false;
            }
        }
        void PoseBelts(){
            foreach(var s in surfaces)if(s.mechanism!=0){
                s.blend=(s.mechanism==2||s.mechanism==4)?now.tilt2:now.tilt1;
                Vector2 target=s.on;
                if(s.mechanism==2 && s.blend<0)target=new Vector2(s.a.x+.15f,.1f);
                s.b=s.a+(Vector2)Vector3.Slerp(s.off-s.a,target-s.a,Mathf.Abs(s.blend));DrawSurface(s);
            }
        }
        float Belt(Surface s){
            if(s.mechanism==2 && (!pressed[1]||!pressed[2]))return 0;
            if(s.mechanism!=0 && s.mechanism!=2 && !Active(s.mechanism))return 0;
            return s.belt;
        }
        public bool Drop(int i){
            if(now.dark>0||i<0||i>=outfit.Count||now.loose[i].used)return false;
            history.Add(now);
            now.loose=(LoosePiece[])now.loose.Clone();
            var pos=now.feet+Vector2.up*.26f;
            now.loose[i]=new LoosePiece{used=true,at=pos,time=now.time,floor=FloorBelow(pos)};
            if(!Has(FreeAssembly.Hook))now.ring=-1;
            if(!Has(0))now.dark=.65f;
            menu=false;eConsumed=true;SyncView();return true;
        }
        public void Rewind(int frames){
            menu=false;
            for(int i=0;i<frames && history.Count>0;i++){int last=history.Count-1;now=history[last];history.RemoveAt(last);}
            SyncView();
        }
        int NearRing(){
            float reach=3.95f;int found=-1;
            for(int i=0;i<rings.Count;i++){
                float d=Vector2.Distance(now.feet,rings[i]);
                if(d<=reach){reach=d;found=i;}
            }
            return found;
        }
        void Swing(int ring,float dt){
            if(now.ring!=ring){
                now.ring=ring;var d=now.feet-rings[ring];
                float angle=Mathf.Clamp(Mathf.Atan2(d.x,-d.y),-1.18f,1.18f);
                now.amplitude=Mathf.Max(.68f,Mathf.Abs(angle)+.03f);now.phase=Mathf.Asin(angle/now.amplitude);
            }
            now.amplitude=Mathf.MoveTowards(now.amplitude,MaxAngle,.34f*dt);
            now.phase+=dt*2.45f;
            float a=SwingAngle;now.feet=rings[ring]+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*Rope;
            now.velocity=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Rope*now.amplitude*Mathf.Cos(now.phase)*2.45f;
        }
        void Travel(float axis,bool glide,float dt){
            var prev=now.feet;float ground=FloorBelow(prev);bool grounded=Mathf.Abs(prev.y-ground)<.11f&&now.velocity.y<=.05f;
            Surface ride=null;
            if(grounded)foreach(var s in surfaces)if(s.Covers(prev.x)&&Mathf.Abs(prev.y-s.Height(prev.x))<.11f && (ride==null || (Mathf.Abs(Belt(s))>Mathf.Abs(Belt(ride)) || s.mechanism==4&&Belt(s)!=0)))ride=s;
            float walking=Has(3)?axis*3.1f:0;
            if(grounded)now.velocity.x=walking+(ride==null?0:Belt(ride));
            else if(Has(3))now.velocity.x=Mathf.MoveTowards(now.velocity.x,walking,dt*4.4f);
            now.velocity.y-=Gravity*dt;
            if(glide&&Level==3){
                bool fixedWind=prev.x>=15.1f&&prev.x<19.4f;
                bool variable=prev.x>=21.4f&&prev.x<27.55f;
                if(variable&&!pressed[0])now.velocity.y=-4.6f;
                else if(fixedWind||variable)now.velocity.y=Mathf.Clamp((5.35f-prev.y)*4,-2,4.6f);
                else now.velocity.y=Mathf.Max(now.velocity.y,-1.45f);
            }
            now.feet+=now.velocity*dt;
            foreach(var s in surfaces){
                if(!s.Covers(now.feet.x))continue;
                float h=s.Height(now.feet.x);
                bool follows=grounded && (ride==s || Mathf.Abs(h-prev.y)<.14f);
                if(now.velocity.y<=0 && now.feet.y<=h+.065f && (prev.y>=h-.06f || follows)){
                    now.feet.y=h;now.velocity.y=0;
                }
            }
            now.feet.x=Mathf.Clamp(now.feet.x,-1.4f,Level==1?13:Level==2?21:31.3f);
        }
        public void Advance(float axis,bool f,float dt){
            if(!isActiveAndEnabled)return;
            history.Add(now);now.time+=dt;
            if(now.dark>0){now.dark-=dt;if(now.dark<=0)owner.Return(this,false,false,true);return;}
            Weigh();
            now.tilt1=Mathf.MoveTowards(now.tilt1,Active(Level==1?1:3)?1:0,dt*2.4f);
            if(Level==1||Level==3){float target=Level==1&&!pressed[1]?-1:Active(Level==1?2:4)?1:0;now.tilt2=Mathf.MoveTowards(now.tilt2,target,dt*2.4f);}
            PoseBelts();
            int ring=f&&Has(FreeAssembly.Hook)?(Hanging?now.ring:NearRing()):-1;
            if(ring>=0)Swing(ring,dt);
            else{
                if(Level==3 && now.ring==1 && !now.reward && SwingAngle>MaxAngle-.055f && Vector2.Distance(now.feet,prizePoint)<.22f)now.reward=true;
                now.ring=-1;Travel(axis,f&&Has(FreeAssembly.Wing),dt);
            }
            if(Level==1 && Vector2.Distance(now.feet,prizePoint)<.65f)now.reward=true;
            if(Level==3 && !owner.progress.checkpoint && now.reward && Vector2.Distance(now.feet,refitPoint)<.75f){owner.Return(this,false,true,true);return;}
            if(Vector2.Distance(now.feet,finish)<.48f && (Level==2||now.reward)){owner.Return(this,true,false,true);return;}
            if(now.feet.y < (Level==3&&now.feet.x>13?-1:-4)){now=start;history.Clear();}
            SyncView();
        }
        void SyncView(){
            PoseBelts();Weigh();
            foreach(var s in surfaces)if(s.teeth!=null){
                float phase=now.time*Belt(s)*Mathf.Sign(s.b.x-s.a.x)/Mathf.Max(.1f,Vector2.Distance(s.a,s.b));
                for(int i=0;i<s.teeth.Length;i++){var p=s.teeth[i].localPosition;p.x=Mathf.Repeat((i+.5f)/s.teeth.Length+phase,1)-.5f;s.teeth[i].localPosition=p;}
            }
            actor.localPosition=(Vector3)now.feet+new Vector3(0,.61f,-.45f);
            for(int i=0;i<visuals.Count;i++){
                var t=visuals[i];var d=now.loose[i];
                t.SetParent(d.used?transform:actor,false);
                if(d.used){var p=LoosePosition(d);t.localPosition=new Vector3(p.x,p.y+.13f,-.5f);}
                else t.localPosition=outfit[i].position;
            }
            cord.gameObject.SetActive(Hanging);if(Hanging)Beam(cord,rings[now.ring],now.feet+Vector2.up*.4f,.045f,-.24f);
            if(prize)prize.gameObject.SetActive(!now.reward);
            cameraView.orthographicSize=Mathf.Max(3.75f,5.4f/Mathf.Max(.1f,cameraView.aspect));
            cameraView.transform.localPosition=new Vector3(Mathf.Max(2.6f,now.feet.x+1.6f),Mathf.Max(2,now.feet.y+1),-12);
            if(workshopArt)SyncWorkshopArt();
        }
        void Update(){
            if(Input.GetKeyDown(KeyCode.Escape)){owner.Return(this,false,false,false);return;}
            if(Input.GetKey(KeyCode.Z)){menu=false;eTime=0;return;}
            if(Input.GetKey(KeyCode.E)&&!eConsumed && now.dark<=0){eTime+=Time.unscaledDeltaTime;if(eTime>=.18f)menu=true;}
            if(!Input.GetKey(KeyCode.E)){eTime=0;eConsumed=false;menu=false;}
            if(now.dark>0)return;
            foreach(var p in switches)if(Vector2.Distance(now.feet,p)<1.7f)Hint(2,"长按 E  ·  选择放下的部件");
            if(Has(FreeAssembly.Hook)&&NearRing()>=0)Hint(4,"按住 F 抓环摆荡，松开脱环");
            if(Level==3&&owner.progress.checkpoint)Hint(8,"风中按住 F 展翼");
        }
        void FixedUpdate(){
            if(Input.GetKey(KeyCode.Z)){Rewind(3);return;}
            if(!menu)Advance((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),Input.GetKey(KeyCode.F),Time.fixedDeltaTime);
        }
        void OnGUI(){
            if(now.dark>0){GUI.color=Color.black;GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;return;}
            if(hintStyle==null){hintStyle=new GUIStyle(GUI.skin.box){font=owner.Font,fontSize=17,alignment=TextAnchor.MiddleCenter};choiceStyle=new GUIStyle(GUI.skin.button){font=owner.Font,fontSize=16};}
            if(menu){
                int count=Weight-1;var rect=new Rect(Screen.width*.5f-110,Screen.height*.45f,220,Mathf.Min(Screen.height*.48f,count*34+10));
                GUI.Box(rect,"");GUILayout.BeginArea(rect);menuScroll=GUILayout.BeginScrollView(menuScroll);
                for(int i=0;i<outfit.Count;i++)if(!now.loose[i].used && GUILayout.Button(visuals[i].name.Replace("(Clone)","")+"  ·  "+(i+1),choiceStyle,GUILayout.Height(30)))Drop(i);
                GUILayout.EndScrollView();GUILayout.EndArea();
            }else if(Time.unscaledTime<hintEnd)GUI.Box(new Rect(Screen.width*.5f-160,Screen.height-58,320,34),hint,hintStyle);
        }
    }
}
