using System.Collections.Generic;
using UnityEngine;

namespace Dollwright.RetrievalDemo
{
    public sealed partial class CampaignStage
    {
        enum LineRail { None, OuterWall, InnerWall, Belt }

        const float LineWallX=1.9f, LineWallTop=5.72f, LineUpperFloor=7.50f, LineReturnLedge=2.42f;
        const float LineForkFloor=4.63f, LineOverpass=3.91f;
        static readonly Vector2 LineBeltStart=new Vector2(8.20f,0);
        static readonly Vector2 LineBeltTurn=new Vector2(11.65f,2.30f);
        static readonly Vector2 LineBeltExit=new Vector2(18.65f,2.30f);
        readonly List<Transform> lineRollers=new List<Transform>();
        static readonly Vector2 LineBeltEnd=LineBeltExit+Vector2.right*.72f;
        Surface lineFlap;
        GameObject unloadLegsLabel;
        bool AtRunningBeltEntrance=>now.lineRail==LineRail.None && pressed[1] &&
            Vector2.Distance(now.feet,LineBeltStart)<.26f;

        bool IsOnMagnet=>now.lineRail==LineRail.OuterWall || now.lineRail==LineRail.InnerWall;
        bool HasLegs=>Has(3)||Has(4)||Has(FreeAssembly.Runners)||Has(FreeAssembly.Boots);

        void LayoutAssemblyLine()
        {
            steel=Paint(new Color(.58f,.66f,.71f));
            var magnetColor=Paint(new Color(.23f,.64f,.61f));
            var darkMetal=Paint(new Color(.24f,.30f,.35f));

            Floor(-1.4f,LineWallX,0);
            var hinge=new Vector2(LineWallX,LineWallTop);
            Segment(new Vector2(LineWallX,0),hinge,wall:true);
            blockers[blockers.Count-1].mesh.name="双面磁力墙";
            blockers[blockers.Count-1].mesh.GetComponent<Renderer>().sharedMaterial=magnetColor;

            Segment(hinge,hinge+Vector2.left*2.50f,0,new Vector2(3.655f,LineUpperFloor));
            lineFlap=trapdoors[0];
            lineFlap.mesh.name="磁力活板门";
            lineFlap.mesh.GetComponent<Renderer>().sharedMaterial=magnetColor;
            Floor(.12f,.84f,4.18f);
            Plate(.48f,4.18f);
            FactoryLabel("A",new Vector2(.48f,4.65f));

            Floor(lineFlap.on.x,3.95f,LineUpperFloor);
            Segment(new Vector2(3.95f,LineUpperFloor),new Vector2(5.04f,LineUpperFloor),breakBit:1);
            Floor(5.04f,12.8f,LineUpperFloor);
            prizePoint=new Vector2(10.72f,LineUpperFloor);
            var scrap=Shape("废弃人偶",new Vector3(12.05f,LineUpperFloor+.35f,.02f),
                new Vector3(.38f,.58f,.24f),darkMetal);
            scrap.localRotation=Quaternion.Euler(0,0,-26);
            Shape("废弃人偶头部",new Vector3(12.28f,LineUpperFloor+.73f,.02f),
                new Vector3(.35f,.34f,.31f),stone,PrimitiveType.Sphere);

            // Match the scrap silhouette to the campaign's side-view collision surfaces.
            const float scrapLeft=11.76f, scrapRight=12.46f;
            float scrapTop=LineUpperFloor+.9f;
            blockers.Add(new Surface{a=new Vector2(scrapLeft,LineUpperFloor),b=new Vector2(scrapLeft,scrapTop),wall=true});
            blockers.Add(new Surface{a=new Vector2(scrapRight,LineUpperFloor),b=new Vector2(scrapRight,scrapTop),wall=true});
            surfaces.Add(new Surface{a=new Vector2(scrapLeft,scrapTop),b=new Vector2(scrapRight,scrapTop)});

            // Walking left off the second door reaches the other side of the same wall.
            Floor(LineWallX,3.38f,LineReturnLedge);
            Segment(new Vector2(3.38f,LineForkFloor),new Vector2(5.07f,LineForkFloor),breakBit:2);
            Segment(new Vector2(5.26f,LineForkFloor),new Vector2(5.26f,5.55f),wall:true);
            FactoryLabel("←",new Vector2(3.12f,LineForkFloor+.20f));
            Floor(5.55f,19.35f,LineOverpass);
            finish=new Vector2(18.65f,LineOverpass);

            Floor(3.05f,8.30f,0);
            Plate(6.45f,0);
            FactoryLabel("B",new Vector2(6.45f,.46f));
            Segment(new Vector2(8.54f,-.24f),new Vector2(8.54f,.53f),wall:true);
            unloadLegsLabel=FactoryLabel("卸下双腿",new Vector2(8.72f,1.04f));

            Vector2[] beltGuide={LineBeltStart,LineBeltTurn,LineBeltEnd};
            for(int i=1;i<beltGuide.Length;i++){
                Vector2 a=beltGuide[i-1], b=beltGuide[i];
                Beam(Shape("齿轮带框架",Vector3.zero,Vector3.one,darkMetal),
                    a+Vector2.down*.24f,b+Vector2.down*.24f,.38f,.11f);
                int count=Mathf.CeilToInt(Vector2.Distance(a,b)/.64f);
                for(int n=i==1?0:1;n<=count;n++){
                    Vector2 center=Vector2.Lerp(a,b,n/(float)count)+Vector2.down*.24f;
                    var roller=new GameObject("齿轮").transform;
                    roller.SetParent(transform,false);
                    roller.localPosition=new Vector3(center.x,center.y,-.21f);
                    lineRollers.Add(roller);
                    var hub=Shape("轮芯",Vector3.zero,new Vector3(.39f,.065f,.39f),steel,
                        PrimitiveType.Cylinder,roller);
                    hub.localRotation=Quaternion.Euler(90,0,0);
                    for(int tooth=0;tooth<4;tooth++){
                        var spoke=Shape("轮齿",Vector3.zero,new Vector3(.52f,.11f,.12f),steel,
                            PrimitiveType.Cube,roller);
                        spoke.localRotation=Quaternion.Euler(0,0,tooth*45);
                    }
                }
            }
            Shape("齿轮带出口",LineBeltExit+Vector2.up*.66f,
                new Vector3(.83f,1.32f,.16f),wood).localPosition+=Vector3.forward*.54f;
        }

        float WallBase=>now.lineRail==LineRail.InnerWall?LineReturnLedge:0;
        float WallLength=>LineWallTop-WallBase;
        Vector2 FlapDirection=>(lineFlap.b-lineFlap.a).normalized;

        Vector2 LineNormal()
        {
            if(!IsOnMagnet)return Vector2.up;
            Vector2 tangent=now.railDistance<=WallLength?Vector2.up:FlapDirection;
            Vector2 normal=new Vector2(-tangent.y,tangent.x);
            return now.lineRail==LineRail.InnerWall?-normal:normal;
        }

        bool AdvanceLineRail(float axis,float dt)
        {
            if(pressed[1])now.beltTime+=dt;
            if(now.lineRail==LineRail.None){
                if(Has(FreeAssembly.Boots) && axis>0 && now.feet.x>=LineWallX-.40f &&
                    now.feet.x<LineWallX && Mathf.Abs(now.feet.y)<.10f){
                    now.lineRail=LineRail.OuterWall;
                }else if(Has(FreeAssembly.Boots) && axis<0 && now.feet.x>LineWallX &&
                    now.feet.x<=LineWallX+.40f && Mathf.Abs(now.feet.y-LineReturnLedge)<.10f){
                    now.lineRail=LineRail.InnerWall;
                }else if(AtRunningBeltEntrance && !HasLegs){
                    now.lineRail=LineRail.Belt;
                }else return false;

                now.railDistance=0;
                now.velocity=Vector2.zero;
            }

            if(now.lineRail==LineRail.Belt){
                if(pressed[1])now.railDistance+=2.6f*dt;
                float slopeLength=Vector2.Distance(LineBeltStart,LineBeltTurn);
                now.feet=now.railDistance<=slopeLength?
                    Vector2.MoveTowards(LineBeltStart,LineBeltTurn,now.railDistance):
                    Vector2.MoveTowards(LineBeltTurn,LineBeltEnd,now.railDistance-slopeLength);
                return true;
            }

            float climbInput=now.lineRail==LineRail.InnerWall?-axis:axis;
            float railEnd=WallLength+Vector2.Distance(lineFlap.a,lineFlap.b);
            if(now.railDistance+climbInput*3.1f*dt<0){
                LeaveMagnet(false);
                return false;
            }
            now.railDistance=Mathf.Min(railEnd,now.railDistance+climbInput*3.1f*dt);
            now.feet=now.railDistance<=WallLength?
                new Vector2(LineWallX,WallBase+now.railDistance):
                lineFlap.a+FlapDirection*(now.railDistance-WallLength);
            if(climbInput>0 && now.railDistance>=railEnd && now.door1>.999f)LeaveMagnet(true);
            return true;
        }

        void LeaveMagnet(bool atTip)
        {
            Vector2 normal=LineNormal();
            bool innerSide=now.lineRail==LineRail.InnerWall;
            now.lineRail=LineRail.None;
            if(atTip && !innerSide){
                now.feet=lineFlap.on+Vector2.right*.02f;
                now.velocity=Vector2.zero;
            }else if(atTip){
                now.feet=lineFlap.b+normal*.28f;
                now.velocity=new Vector2(4.2f,-.25f);
            }else{
                now.feet+=normal*.34f;
                now.velocity=Vector2.zero;
            }
        }

        void SyncAssemblyLine()
        {
            unloadLegsLabel.SetActive(AtRunningBeltEntrance && HasLegs);
            for(int i=0;i<lineRollers.Count;i++)
                lineRollers[i].localRotation=Quaternion.Euler(0,0,i*17-now.beltTime*310);
            cameraView.orthographicSize=Mathf.Max(3.45f,5.4f/Mathf.Max(.1f,cameraView.aspect));
            cameraView.transform.localPosition=new Vector3(now.feet.x+1.1f,Mathf.Max(1.3f,now.feet.y+.65f),-12);
        }

        void HintAssemblyLine()
        {
            if(IsOnMagnet && now.railDistance<WallLength)
                Hint(128,"钢铁双腿吸附磁力墙 · 继续沿墙行走");
            if(IsOnMagnet && Mathf.Abs(now.feet.x-switches[0].x)<.50f && now.feet.y>switches[0].y+.8f)
                Hint(256,"倒挂时放下一个部件，压住 A");
            if(!now.reward && IronDoorUnderfoot()!=null)
                Hint(512,"先向右拾取废弃人偶旁的钢铁头盔");
        }
    }
}
