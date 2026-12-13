using System.Collections.Generic;
using UnityEngine;

namespace Dollwright.RetrievalDemo
{
    public sealed partial class CampaignStage:MonoBehaviour
    {
        const float Rope=3.05f,MaxAngle=1.36f,Gravity=15f;
        const float WingPickupRadius=.60f;
        struct LoosePiece { public bool used;public Vector2 at;public Quaternion rotation;public float floor,time; }
        struct Frame {
            public Vector2 feet,velocity;
            public int ring,brokenDoors;
            public LineRail lineRail;
            public LineBMode lineBMode;
            public float clampPickupX;
            public float railDistance,beltTime;
            public float phase,amplitude,time,door1,door2,dark;
            public bool reward,fHeld;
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
        bool HasSteel=>Has(FreeAssembly.Boots)||Has(FreeAssembly.SteelHelmet);
        static bool IsSteel(int kind)=>kind==FreeAssembly.Boots||kind==FreeAssembly.SteelHelmet;
        int CountDropped(){int n=0;foreach(var d in now.loose)if(d.used)n++;return n;}
        bool Has(int kind){for(int i=0;i<outfit.Count;i++)if(outfit[i].kind==kind&&!now.loose[i].used)return true;return false;}
        public List<WorkshopCampaign.Piece> Remaining(){
            var result=new List<WorkshopCampaign.Piece>();for(int i=0;i<outfit.Count;i++)if(!now.loose[i].used)result.Add(outfit[i]);return result;
        }
        string hint;float hintEnd;bool menu,clampRequested,lineBFPressed;Vector2 menuScroll;
        GUIStyle hintStyle,choiceStyle;

        public void Initialize(WorkshopCampaign campaign,int level,List<WorkshopCampaign.Piece> pieces,FreeAssembly free){
            Level=level;owner=campaign;outfit=pieces;Layout();pressed=new bool[switches.Count];
            actor=new GameObject("人偶").transform;actor.SetParent(transform,false);
            Shape("躯干",Vector3.zero,FreeAssembly.TorsoSize,pale,PrimitiveType.Cube,actor);
            foreach(var p in outfit){
                var t=Instantiate(free.parts[p.kind].gameObject,actor).transform;t.localPosition=p.position;t.localRotation=p.rotation;t.gameObject.SetActive(true);
                foreach(var node in t.GetComponentsInChildren<Transform>(true))node.gameObject.layer=Layer;
                foreach(var c in t.GetComponentsInChildren<Collider>())c.enabled=false;
                foreach(var r in t.GetComponentsInChildren<Renderer>()){r.SetPropertyBlock(null);r.sharedMaterial=r.name=="Eye"?stone:Level>=4 && IsSteel(p.kind)?steel:teal;}
                visuals.Add(t);
            }
            var viewer=new GameObject("横版镜头");viewer.transform.SetParent(transform,false);
            cameraView=viewer.AddComponent<Camera>();cameraView.orthographic=true;cameraView.cullingMask=1<<Layer;
            cameraView.clearFlags=CameraClearFlags.SolidColor;cameraView.backgroundColor=new Color(.14f,.18f,.22f);cameraView.farClipPlane=50;
            if(Level==1)BuildWorkshopArt();
            bool streetRefit=level==3 && owner.progress.checkpoint;
            bool factoryRefit=level==4 && owner.progress.factoryCheckpoint;
            if(factoryRefit)RestoreFactoryPlate(free);
            start=new Frame{
                feet=level==4?(factoryRefit?FactoryCheckpoint:FactoryStart):streetRefit?new Vector2(13.45f,3.4f):Vector2.zero,
                ring=-1,loose=new LoosePiece[outfit.Count],reward=streetRefit||factoryRefit
            };
            now=start;SyncView();Hint(1,"A / D 移动     长按 Z 回溯");
        }
        void Hint(int bit,string text){if(Time.unscaledTime<hintEnd || !owner.FirstHint(bit))return;hint=text;hintEnd=Time.unscaledTime+3.2f;}
        Vector2 LoosePosition(LoosePiece d){float t=now.time-d.time;return new Vector2(d.at.x,Mathf.Max(d.floor,d.at.y-.5f*Gravity*t*t));}
        float FloorBelow(Vector2 p){float best=-8;foreach(var s in surfaces)if(Unbroken(s)&&s.Walkable&&s.Covers(p.x)){float h=s.Height(p.x);if(h<=p.y+.10f)best=Mathf.Max(best,h);}return best;}
        bool OverPlate(Vector2 p,int i)=>Mathf.Abs(p.x-switches[i].x)<=.49f && Mathf.Abs(p.y-switches[i].y)<.24f;
        void Weigh(){
            for(int i=0;i<pressed.Length;i++){
                int weight=OverPlate(now.feet,i)?Weight:0;
                if(Level==4 && i==0 && owner.progress.factoryCheckpoint)weight+=owner.progress.factoryPlateA?.Count??0;
                foreach(var drop in now.loose)if(drop.used&&OverPlate(LoosePosition(drop),i))weight++;
                pressed[i]=weight>=1;
                caps[i].localPosition=new Vector3(switches[i].x,switches[i].y+(pressed[i]?.075f:.15f),-.21f);
            }
            if(windArrow)windArrow.localRotation=Quaternion.Euler(0,0,pressed[0]?0:180);
        }
        void PoseDoors(){
            for(int i=0;i<trapdoors.Count;i++){
                var door=trapdoors[i];
                float openness=i==0?now.door1:now.door2;
                door.b=door.a+(Vector2)Vector3.Slerp(door.off-door.a,door.on-door.a,openness);
                DrawSurface(door);
            }
        }
        public bool Drop(int i){
            if(now.dark>0||now.lineBMode==LineBMode.Clamp||i<0||i>=outfit.Count||now.loose[i].used)return false;
            history.Add(now);
            now.loose=(LoosePiece[])now.loose.Clone();
            var pos=now.feet+(Level==5?LineNormal():Vector2.up)*.26f;
            now.loose[i]=new LoosePiece{used=true,at=pos,rotation=actor.localRotation*outfit[i].rotation,time=now.time,floor=FloorBelow(pos)};
            if(!Has(FreeAssembly.Hook))now.ring=-1;
            if(Level==5 && IsOnMagnet && !Has(FreeAssembly.Boots))LeaveMagnet(false);
            if(Level==6 && ((now.lineBMode==LineBMode.Shaft && !Has(FreeAssembly.Boots)) ||
                (now.lineBMode==LineBMode.Magnet && !Has(FreeAssembly.SteelHelmet))))ReleaseLineBMagnet();
            if(!Has(0) && !Has(FreeAssembly.SteelHelmet) && !(Level==6 && InClampZone))now.dark=.65f;
            menu=false;SyncView();return true;
        }
        public void Rewind(int frames){
            menu=false;clampRequested=false;lineBFPressed=false;
            for(int i=0;i<frames && history.Count>0;i++){int last=history.Count-1;now=history[last];history.RemoveAt(last);}
            SyncView();
        }
        int NearRing(){
            float best=1.001f;int found=-1;
            for(int i=0;i<rings.Count;i++){
                // In the overlap, prefer the ring deeper inside its usable reach.
                float ratio=Vector2.Distance(now.feet,rings[i])/ringReach[i];
                if(ratio<=1&&ratio<best){best=ratio;found=i;}
            }
            return found;
        }
        void Swing(int ring,float dt){
            if(now.ring!=ring){
                now.ring=ring;var d=now.feet-rings[ring];
                float angle=Mathf.Clamp(Mathf.Atan2(d.x,-d.y),-1.18f,1.18f);
                float firstSwingAmplitude=Level==4?.86f:.68f;
                now.amplitude=Mathf.Max(firstSwingAmplitude,Mathf.Abs(angle)+.03f);
                now.phase=Mathf.Asin(angle/now.amplitude);
            }
            now.amplitude=Mathf.MoveTowards(now.amplitude,MaxAngle,.34f*dt);
            now.phase+=dt*2.45f;
            float a=SwingAngle;now.feet=rings[ring]+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*Rope;
            now.velocity=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Rope*now.amplitude*Mathf.Cos(now.phase)*2.45f;
        }
        bool BlockByDoors(Vector2 previous){
            const float bodyHeight=.96f;
            const float sideClearance=.31f;
            bool blocked=false;
            foreach(var door in blockers){
                if(!Unbroken(door))continue;
                if(door.Walkable){
                    if(!door.Covers(previous.x)||!door.Covers(now.feet.x))continue;
                    float previousGap=door.Height(previous.x)-.20f-(previous.y+bodyHeight);
                    float newGap=door.Height(now.feet.x)-.20f-(now.feet.y+bodyHeight);
                    if(previousGap<-.001f||newGap>=0||newGap>=previousGap)continue;
                    float fraction=Mathf.Clamp01(previousGap/(previousGap-newGap));
                    now.feet=Vector2.Lerp(previous,now.feet,fraction);
                    now.velocity=Vector2.zero;
                    blocked=true;
                    continue;
                }

                Vector2 lower=door.a.y<door.b.y?door.a:door.b;
                Vector2 upper=door.a.y<door.b.y?door.b:door.a;
                float bottom=Mathf.Max(lower.y,Mathf.Min(previous.y,now.feet.y));
                float top=Mathf.Min(upper.y,Mathf.Max(previous.y,now.feet.y)+bodyHeight);
                if(bottom>=top)continue;
                float x1=Mathf.Lerp(lower.x,upper.x,Mathf.InverseLerp(lower.y,upper.y,bottom));
                float x2=Mathf.Lerp(lower.x,upper.x,Mathf.InverseLerp(lower.y,upper.y,top));
                float left=Mathf.Min(x1,x2)-sideClearance;
                float right=Mathf.Max(x1,x2)+sideClearance;
                if(previous.x<=left&&now.feet.x>left){
                    now.feet.x=left; now.velocity.x=0; blocked=true;
                }else if(previous.x>=right&&now.feet.x<right){
                    now.feet.x=right; now.velocity.x=0; blocked=true;
                }
            }
            return blocked;
        }
        void Travel(float axis,bool glide,float dt){
            var prev=now.feet;float ground=FloorBelow(prev);bool grounded=Mathf.Abs(prev.y-ground)<.11f&&now.velocity.y<=.05f;
            bool canWalk=Has(3)||Has(FreeAssembly.Boots);
            float walking=canWalk?axis*3.1f:0;
            if(grounded)now.velocity.x=walking;
            else if(canWalk)now.velocity.x=Mathf.MoveTowards(now.velocity.x,walking,dt*4.4f);
            now.velocity.y-=Gravity*dt;
            if(glide && Level==3 && !HasSteel){
                bool fixedWind=prev.x>=15.1f&&prev.x<19.4f;
                bool variable=prev.x>=21.4f&&prev.x<27.55f;
                if(variable&&!pressed[0])now.velocity.y=-4.6f;
                else if(fixedWind||variable)now.velocity.y=Mathf.Clamp((5.35f-prev.y)*4,-2,4.6f);
                else now.velocity.y=Mathf.Max(now.velocity.y,-1.45f);
            }
            if(Level==4)ApplyFactoryWind(prev,glide,dt);
            if(Level==6)ApplyLineBWind(prev,glide);
            now.feet+=now.velocity*dt;
            BlockByDoors(prev);
            foreach(var s in surfaces){
                if(!Unbroken(s)||!s.Walkable||!s.Covers(now.feet.x))continue;
                float h=s.Height(now.feet.x);
                bool follows=grounded && Mathf.Abs(h-prev.y)<.14f;
                if(now.velocity.y<=0 && now.feet.y<=h+.065f && (prev.y>=h-.06f || follows)){
                    now.feet.y=h;now.velocity.y=0;
                }
            }
            now.feet.x=Level==4?Mathf.Clamp(now.feet.x,-12.65f,8.8f):Mathf.Clamp(now.feet.x,-1.4f,Level==1?13:Level==2?21:Level==3?31.3f:Level==6?22f:19.35f);
        }
        public void Advance(float axis,bool f,float dt,bool interact=false){
            if(!isActiveAndEnabled)return;
            history.Add(now);now.time+=dt;
            if(now.dark>0){now.dark-=dt;if(now.dark<=0)owner.Return(this,false,false,true);return;}
            Weigh();
            now.door1=Mathf.MoveTowards(now.door1,pressed[trapdoors[0].plate]?1:0,dt*2.4f);
            if(trapdoors.Count>1)
                now.door2=Mathf.MoveTowards(now.door2,pressed[trapdoors[1].plate]?1:0,dt*2.4f);
            PoseDoors();
            bool fDown=f && !now.fHeld;
            bool stomp=(Level==4 || Level==5) && !IsOnMagnet && fDown && BreakIronDoor();
            now.fHeld=f;
            bool canCatchRing=Level!=4 || now.feet.y>=FactoryStart.y-.15f;
            bool riding=Level==6 && AdvanceLineB(axis,fDown,interact,dt);
            int ring=!riding && !stomp && f && Has(FreeAssembly.Hook)?(Hanging?now.ring:canCatchRing?NearRing():-1):-1;
            if(ring>=0){
                Vector2 previous=now.feet;
                Swing(ring,dt);
                if(BlockByDoors(previous))now.ring=-1;
                if(Level==3 && ring==1 && Vector2.Distance(now.feet,prizePoint)<=WingPickupRadius)
                    now.reward=true;
            }
            else{
                now.ring=-1;
                if(!riding && (Level!=5 || !AdvanceLineRail(axis,dt)))Travel(axis,f&&Has(FreeAssembly.Wing),dt);
            }
            if((Level==1 || Level==4 || Level==5) && Vector2.Distance(now.feet,prizePoint)<.65f)now.reward=true;
            if(((Level==3 && !owner.progress.checkpoint) || (Level==4 && !owner.progress.factoryCheckpoint)) && now.reward && Vector2.Distance(now.feet,refitPoint)<.75f){owner.Return(this,false,true,true);return;}
            bool reachedExit=Vector2.Distance(now.feet,finish)<.48f || (Level==5 && now.lineRail==LineRail.Belt &&
                Vector2.Distance(now.feet,LineBeltExit)<.38f);
            if(Level==6 ? LineBExit!=0 : reachedExit && (Level==2||now.reward) && (Level!=4 || (now.brokenDoors&FactoryExitDoor)!=0)){
                owner.Return(this,true,false,true);return;
            }
            if(Level==6 && now.lineBMode!=LineBMode.Clamp && !InClampZone && !Has(0) && !Has(FreeAssembly.SteelHelmet))
                now.dark=.65f;
            bool died=Level==4?FactoryHazard():Level==6?LineBFell():now.feet.y<(Level==3&&now.feet.x>13?-1:-4);
            if(died){now=start;history.Clear();}
            SyncView();
        }
        void SyncView(){
            PoseDoors();Weigh();
            Vector2 normal=Level==5?LineNormal():Level==6?LineBNormal():Vector2.up;
            actor.localPosition=(Vector3)(now.feet+normal*.61f)+Vector3.back*.45f;
            actor.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-normal.x,normal.y)*Mathf.Rad2Deg);
            for(int i=0;i<visuals.Count;i++){
                var t=visuals[i];var d=now.loose[i];
                t.SetParent(d.used?transform:actor,false);
                if(d.used){var p=LoosePosition(d);t.localPosition=new Vector3(p.x,p.y+.13f,-.5f);}
                else t.localPosition=outfit[i].position;
                t.localRotation=d.used?d.rotation:outfit[i].rotation;
            }
            cord.gameObject.SetActive(Hanging);if(Hanging)Beam(cord,rings[now.ring],now.feet+Vector2.up*.4f,.045f,-.24f);
            if(prize)prize.gameObject.SetActive(!now.reward);
            cameraView.orthographicSize=Mathf.Max(3.75f,5.4f/Mathf.Max(.1f,cameraView.aspect));
            cameraView.transform.localPosition=new Vector3(Mathf.Max(2.6f,now.feet.x+1.6f),Mathf.Max(2,now.feet.y+1),-12);
            if(Level>=4)
                foreach(var surface in surfaces)
                    if(surface.breakBit!=0)surface.mesh.gameObject.SetActive(Unbroken(surface));
            if(Level==4)SyncFactoryView();
            if(Level==5)SyncAssemblyLine();
            if(Level==6)SyncLineB();
            if(workshopArt)SyncWorkshopArt();
        }
        void Update(){
            if(Input.GetKeyDown(KeyCode.Escape)){owner.Return(this,false,false,false);return;}
            if(Input.GetKey(KeyCode.Z)){menu=false;return;}
            if(now.dark>0)return;
            if(Input.GetMouseButtonDown(1) && now.lineBMode!=LineBMode.Clamp)menu=!menu;
            if(Level==6 && !menu && CanUseClamp && Input.GetKeyDown(KeyCode.E))clampRequested=true;
            if(Level==6 && !menu && Input.GetKeyDown(KeyCode.F))lineBFPressed=true;
            foreach(var p in switches)if(Vector2.Distance(now.feet,p)<1.7f)Hint(16,"右键打开部件菜单  ·  左键选择放下");
            if(Has(FreeAssembly.Hook)&&NearRing()>=0){
                if(Level==2)Hint(32,"按住 F 抓环  ·  松开后再按 F 换环");
                else Hint(4,"按住 F 抓环摆荡，松开脱环");
            }
            if((Level==3&&owner.progress.checkpoint) || (Level==4 && Has(FreeAssembly.Wing) && !HasSteel && now.feet.x>3.25f))Hint(8,"风中按住 F 展翼");
            if(Level>=4 && Has(FreeAssembly.Boots) && IronDoorUnderfoot()!=null && (Level==4 || now.reward))Hint(64,"站在铁门上按 F 砸穿");
            if(Level==5)HintAssemblyLine();
            if(Level==6)HintLineB();
        }
        void FixedUpdate(){
            if(Input.GetKey(KeyCode.Z)){Rewind(3);return;}
            if(!menu)Advance((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),Input.GetKey(KeyCode.F)||lineBFPressed,Time.fixedDeltaTime,clampRequested);
            clampRequested=false;lineBFPressed=false;
        }
        void OnGUI(){
            if(now.dark>0){GUI.color=Color.black;GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;return;}
            if(hintStyle==null){hintStyle=new GUIStyle(GUI.skin.box){font=owner.Font,fontSize=17,alignment=TextAnchor.MiddleCenter};choiceStyle=new GUIStyle(GUI.skin.button){font=owner.Font,fontSize=16};}
            if(menu){
                int count=Weight-1;var rect=new Rect(Screen.width*.5f-110,Screen.height*.45f,220,Mathf.Min(Screen.height*.48f,count*34+10));
                GUI.Box(rect,"");GUILayout.BeginArea(rect);menuScroll=GUILayout.BeginScrollView(menuScroll);
                for(int i=0;i<outfit.Count;i++)if(!now.loose[i].used && GUILayout.Button(visuals[i].name.Replace("(Clone)","")+"  ·  "+(i+1),choiceStyle,GUILayout.Height(30)))Drop(i);
                GUILayout.EndScrollView();GUILayout.EndArea();
            }else if(Level==6 && CanUseClamp)GUI.Box(new Rect(Screen.width*.5f-84,Screen.height-58,168,34),"E  ·  交给夹子",hintStyle);
            else if(now.lineBMode==LineBMode.Belt && Has(FreeAssembly.SteelHelmet) && HelmetInReach(out _))
                GUI.Box(new Rect(Screen.width*.5f-84,Screen.height-58,168,34),"F  ·  头盔吸附",hintStyle);
            else if(Time.unscaledTime<hintEnd)GUI.Box(new Rect(Screen.width*.5f-160,Screen.height-58,320,34),hint,hintStyle);
        }
    }
}
