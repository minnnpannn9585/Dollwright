using UnityEngine;

namespace Dollwright.RetrievalDemo
{
    public sealed partial class CampaignStage
    {
        enum LineBMode { Free, Shaft, Belt, Magnet, Clamp }
        static readonly Vector2 BeltPivot=new Vector2(3.0f,-4.40f), BeltTip=new Vector2(9.24f,-1.22f);
        static readonly Vector2 MagnetStart=new Vector2(7.08f,-.89f), MagnetElbow=new Vector2(12.40f,1.82f);
        const float ShaftX=.66f, TransferLeft=12.48f, TransferRight=14.90f, TransferY=-.46f;
        const float ClampTravelHeight=.60f, HeadHeight=1.18f;
        static readonly Vector2 ExitB=new Vector2(21.35f,-1.48f);
        Transform beltFrame, lineBFan, fanArrow, clamp, clampStem, jawLeft, jawRight;
        float MagnetSlopeLength=>Vector2.Distance(MagnetStart,MagnetElbow);
        float BeltLength=>Vector2.Distance(BeltPivot,BeltTip);
        Vector2 BeltDirection=>Vector2.Lerp(Vector2.up,(BeltTip-BeltPivot).normalized,now.beltTime).normalized;
        bool InClampZone=>now.feet.x>=TransferLeft-.016f && now.feet.x<=TransferRight+.016f &&
            now.feet.y>=TransferY-.08f && now.feet.y<=TransferY+1.12f;
        bool CanUseClamp=>now.lineBMode==LineBMode.Free && InClampZone && Mathf.Abs(now.feet.y-TransferY)<.065f;
        internal int LineBExit=>now.lineBMode==LineBMode.Clamp && Vector2.Distance(now.feet,ExitB)<.045f?2:
            Has(FreeAssembly.Wing) && !HasSteel && Vector2.Distance(now.feet,finish)<.45f?1:0;

        void LayoutLineB()
        {
            steel=Paint(new Color(.58f,.66f,.71f));
            heat=Paint(new Color(.92f,.32f,.16f));
            var magnet=Paint(new Color(.30f,.68f,.65f));

            Floor(-1.4f,ShaftX,0);
            var shaft=Segment(new Vector2(ShaftX,BeltPivot.y),new Vector2(ShaftX,0),wall:true);
            shaft.mesh.name="入口磁力墙";
            shaft.mesh.GetComponent<Renderer>().sharedMaterial=magnet;
            Floor(ShaftX,3.38f,BeltPivot.y);
            Plate(2.0f,BeltPivot.y);
            Ring(1.75f,2.85f,3.68f,ceiling:true);

            // The upright and sloped belt in the plan are the two poses of the same hinge.
            beltFrame=new GameObject("活板齿轮带").transform;
            beltFrame.SetParent(transform,false);
            beltFrame.localPosition=BeltPivot;
            Shape("齿轮带",new Vector3(BeltLength*.5f,-.18f,.06f),
                new Vector3(BeltLength,.34f,.42f),stone,PrimitiveType.Cube,beltFrame);
            for(int i=0;i<=12;i++){
                var hub=Shape("滚轮",new Vector3(BeltLength*i/12,-.18f,-.20f),
                    new Vector3(.32f,.07f,.32f),steel,PrimitiveType.Cylinder,beltFrame);
                hub.localRotation=Quaternion.Euler(90,0,0);
                lineRollers.Add(Shape("轮辐",new Vector3(BeltLength*i/12,-.18f,-.27f),
                    new Vector3(.28f,.045f,.08f),brass,PrimitiveType.Cube,beltFrame));
            }

            Floor(3.48f,5.95f,.05f);
            Plate(4.82f,.05f);
            lineBFan=FactoryFan(new Vector2(6.78f,-3.7f),0);
            fanArrow=Arrow(6.72f,1.55f);
            Floor(7.82f,9.70f,4.42f);
            Plate(8.85f,4.42f);
            Segment(new Vector2(9.70f,4.42f),new Vector2(9.70f,6.83f),2,new Vector2(12.08f,4.05f));
            Floor(12.08f,15.94f,4.05f);
            Plate(14.68f,4.05f);
            Segment(new Vector2(15.94f,4.05f),new Vector2(15.94f,6.52f),3,new Vector2(18.41f,4.05f));
            Arrow(19.12f,5.20f);
            Floor(20.10f,22f,6.62f);
            finish=new Vector2(21.34f,6.62f);
            FactoryLabel("A",finish+Vector2.up*1.88f);

            void BeamPart(string name,Vector2 a,Vector2 b,float width,Material material,float z){
                Beam(Shape(name,Vector3.zero,Vector3.one,material),a,b,width,z);
            }
            BeamPart("倒置磁力墙",MagnetStart,MagnetElbow,.18f,magnet,.10f);
            BeamPart("磁力墙水平端",MagnetElbow,new Vector2(TransferRight,MagnetElbow.y),.18f,magnet,.10f);
            for(int i=0;i<4;i++){
                Vector2 marker=Vector2.Lerp(MagnetStart,MagnetElbow,i/4f);
                Shape("磁极",marker,new Vector3(.16f,.14f,.48f),brass);
            }
            Floor(TransferLeft,TransferRight,TransferY);
            Shape("夹取区",new Vector3((TransferLeft+TransferRight)*.5f,TransferY-.08f,-.22f),
                new Vector3(TransferRight-TransferLeft,.10f,.10f),brass);
            Vector2 trackStart=new Vector2(TransferLeft,2.75f),trackTurn=new Vector2(18.1f,2.75f);
            BeamPart("夹头导轨",trackStart,trackTurn,.18f,steel,.25f);
            BeamPart("夹头下行导轨",trackTurn,new Vector2(ExitB.x,2.75f+ExitB.y-ClampTravelHeight),.18f,steel,.25f);
            clamp=new GameObject("自动夹头").transform;
            clamp.SetParent(transform,false);
            clampStem=Shape("伸缩杆",Vector3.zero,Vector3.one,steel);
            Shape("夹座",Vector3.zero,new Vector3(.69f,.14f,.25f),brass,PrimitiveType.Cube,clamp);
            jawLeft=Shape("左夹爪",Vector3.zero,new Vector3(.13f,.42f,.25f),brass,PrimitiveType.Cube,clamp);
            jawRight=Shape("右夹爪",Vector3.zero,new Vector3(.13f,.42f,.25f),brass,PrimitiveType.Cube,clamp);
            Shape("熔钢",new Vector3(14.30f,-4.68f,.10f),new Vector3(15.92f,.35f,1),heat);
            Floor(20.72f,22f,ExitB.y);
            Shape("出口 B",new Vector3(ExitB.x,ExitB.y+.78f,.54f),new Vector3(.88f,1.56f,.18f),teal);
            FactoryLabel("B",ExitB+Vector2.up*1.85f);
        }

        Vector2 LineBNormal()
        {
            if(now.lineBMode==LineBMode.Shaft)return Vector2.right;
            if(now.lineBMode!=LineBMode.Magnet)return Vector2.up;
            Vector2 tangent=(MagnetElbow-MagnetStart).normalized;
            Vector2 slopeNormal=new Vector2(-tangent.y,tangent.x);
            // Rotate about the helmet while its contact point follows both rail segments.
            const float turnHalfLength=.8f;
            float turn=Mathf.InverseLerp(-turnHalfLength,turnHalfLength,now.railDistance-MagnetSlopeLength);
            return Vector2.Lerp(slopeNormal,Vector2.up,Mathf.SmoothStep(0,1,turn)).normalized;
        }

        void PlaceOnHeadRail(){
            Vector2 contact=now.railDistance<MagnetSlopeLength?
                Vector2.MoveTowards(MagnetStart,MagnetElbow,now.railDistance):
                MagnetElbow+Vector2.right*(now.railDistance-MagnetSlopeLength);
            now.feet=contact-LineBNormal()*HeadHeight;
        }

        bool HelmetInReach(out float distance){
            Vector2 tangent=(MagnetElbow-MagnetStart).normalized;
            Vector2 head=now.feet+Vector2.up*HeadHeight;
            distance=Vector2.Dot(head-MagnetStart,tangent);
            return distance>=-.08f && distance<=MagnetSlopeLength &&
                Vector2.Distance(head,MagnetStart+tangent*distance)<.55f;
        }

        void ReleaseLineBMagnet(){
            if(now.lineBMode==LineBMode.Shaft)now.feet.x+=.37f;
            now.lineBMode=LineBMode.Free;
            now.velocity=Vector2.zero;
        }

        bool AdvanceLineB(float axis,bool fDown,bool interact,float dt)
        {
            now.beltTime=Mathf.MoveTowards(now.beltTime,pressed[0]?1:0,2.1f*dt);
            if(now.lineBMode==LineBMode.Free){
                if(interact && CanUseClamp){
                    // One rewind frame restores every head and the pre-handoff state together.
                    now.loose=(LoosePiece[])now.loose.Clone();
                    for(int i=0;i<outfit.Count;i++)
                        if(!now.loose[i].used && (outfit[i].kind==0 || outfit[i].kind==FreeAssembly.SteelHelmet))
                            now.loose[i]=new LoosePiece{used=true,at=now.feet,rotation=outfit[i].rotation,
                                time=now.time,floor=TransferY};
                    now.clampPickupX=now.feet.x;
                    now.railDistance=0;
                    now.lineBMode=LineBMode.Clamp;
                }else if(Has(FreeAssembly.Boots) && axis>0 && now.feet.x>=ShaftX-.36f &&
                    now.feet.x<ShaftX+.08f && Mathf.Abs(now.feet.y)<.10f){
                    now.lineBMode=LineBMode.Shaft;
                    now.feet=new Vector2(ShaftX,0);
                }else if(!HasLegs && now.beltTime>.98f && now.feet.x>=switches[0].x-.50f &&
                    now.feet.x<=BeltPivot.x+.3f && Mathf.Abs(now.feet.y-BeltPivot.y)<.10f){
                    now.lineBMode=LineBMode.Belt;
                    now.railDistance=now.feet.x-BeltPivot.x;
                }else return false;
                now.velocity=Vector2.zero;
            }

            switch(now.lineBMode){
                case LineBMode.Shaft:
                    now.feet.y=Mathf.Clamp(now.feet.y-axis*3.1f*dt,BeltPivot.y,0);
                    if(now.feet.y<=BeltPivot.y+.001f)ReleaseLineBMagnet();
                    else if(axis<0 && now.feet.y>=0){
                        now.lineBMode=LineBMode.Free;
                        now.feet=new Vector2(ShaftX-.18f,0);
                    }
                    break;
                case LineBMode.Belt:
                    if(fDown && Has(FreeAssembly.SteelHelmet) && HelmetInReach(out float distance)){
                        now.lineBMode=LineBMode.Magnet;
                        now.railDistance=Mathf.Max(0,distance);
                        PlaceOnHeadRail();
                        break;
                    }
                    now.railDistance+=2.75f*dt;
                    now.feet=BeltPivot+(now.railDistance<0?Vector2.right:BeltDirection)*now.railDistance;
                    if(now.railDistance>=BeltLength){
                        now.lineBMode=LineBMode.Free;
                        now.velocity=BeltDirection*2.75f;
                    }
                    break;
                case LineBMode.Magnet:
                    if(fDown){ReleaseLineBMagnet();break;}
                    now.railDistance=Mathf.Clamp(now.railDistance+axis*3.1f*dt,0,MagnetSlopeLength+TransferRight-MagnetElbow.x);
                    PlaceOnHeadRail();
                    break;
                case LineBMode.Clamp:
                    now.railDistance+=dt;
                    float lift=Mathf.Clamp01((now.railDistance-.32f)/.45f);
                    float x=Mathf.Min(ExitB.x,now.clampPickupX+Mathf.Max(0,now.railDistance-.77f)*3.6f);
                    float y=Mathf.Lerp(TransferY,ClampTravelHeight,lift)+
                        Mathf.InverseLerp(18.1f,ExitB.x,x)*(ExitB.y-ClampTravelHeight);
                    now.feet=new Vector2(x,y);
                    break;
            }
            now.ring=-1;
            return true;
        }

        void ApplyLineBWind(Vector2 p,bool glide)
        {
            if(!glide || HasSteel)return;
            if(pressed[1] && p.x>=5.62f && p.x<=8.40f && p.y<4.94f)
                now.velocity.y=Mathf.Clamp((4.94f-p.y)*4f,0,4.9f);
            else if(p.x>=18.22f && p.x<=20.64f && p.y>=3.42f && p.y<7.24f)
                now.velocity.y=Mathf.Clamp((7.24f-p.y)*4f,0,4.6f);
            else now.velocity.y=Mathf.Max(now.velocity.y,-1.45f);
        }

        bool LineBFell()=>now.feet.y<-6f || (now.feet.x>=6.34f && now.feet.y<=-4.48f);

        void SyncLineB()
        {
            Vector2 dir=BeltDirection;
            beltFrame.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
            foreach(var spoke in lineRollers)spoke.localRotation=Quaternion.Euler(0,0,-now.time*270);
            fanArrow.gameObject.SetActive(pressed[1]);
            lineBFan.localRotation=Quaternion.Euler(0,0,pressed[1]?now.time*250:0);
            bool carrying=now.lineBMode==LineBMode.Clamp;
            float x=carrying?Mathf.Lerp((TransferLeft+TransferRight)*.5f,now.feet.x,Mathf.Clamp01(now.railDistance/.23f)):
                (TransferLeft+TransferRight)*.5f;
            float railY=2.75f+Mathf.InverseLerp(18.1f,ExitB.x,x)*(ExitB.y-ClampTravelHeight);
            float height=carrying?Mathf.Lerp(1.56f,now.feet.y+1.0f,Mathf.Clamp01(now.railDistance/.30f)):1.56f;
            clamp.localPosition=new Vector3(x,height,-.48f);
            Beam(clampStem,new Vector2(x,height),new Vector2(x,railY),.11f,-.24f);
            float spread=carrying?Mathf.Lerp(.35f,.23f,Mathf.Clamp01(now.railDistance/.32f)):.35f;
            jawLeft.localPosition=new Vector3(-spread,-.15f,0);
            jawRight.localPosition=new Vector3(spread,-.15f,0);
            jawLeft.localRotation=Quaternion.Euler(0,0,carrying?12:-20);
            jawRight.localRotation=Quaternion.Euler(0,0,carrying?-12:20);
            cameraView.orthographicSize=Mathf.Max(3.78f,5.5f/Mathf.Max(.1f,cameraView.aspect));
            cameraView.transform.localPosition=new Vector3(now.feet.x+1.58f,now.feet.y+.90f,-12);
        }

        void HintLineB(){
            if(now.lineBMode==LineBMode.Magnet)Hint(4096,"A / D 沿磁力墙移动   ·   F 松开");
            else if(now.lineBMode==LineBMode.Belt && Has(FreeAssembly.SteelHelmet))Hint(2048,"接近磁力墙时按 F 吸附");
            else if(now.feet.x>5 && now.feet.x<8.4f && pressed[1] && Has(FreeAssembly.Wing) && !HasSteel)
                Hint(8,"风中按住 F 展翼");
        }
    }
}
