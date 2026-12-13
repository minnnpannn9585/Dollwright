using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dollwright.RetrievalDemo
{
    public sealed partial class CampaignStage
    {
        static readonly Vector2 FactoryStart = new Vector2(-1.8f, 2.65f);
        static readonly Vector2 FactoryCheckpoint = new Vector2(-11f, 1.15f);
        const float FurnaceLeft = -5.8f, FurnaceRight = 5.9f;
        const float BridgeStart = -8.9f, BridgeEnd = -6.45f, Basement = -4.4f;
        const float VentRoof = -5.35f, VentFloor = -7.18f;
        const int FactoryExitDoor = 1 << 2;
        Material steel, heat;
        Transform furnaceFan, basementFan;
        readonly List<Transform> furnaceWind = new List<Transform>();

        void LayoutFactory()
        {
            steel=Paint(new Color(.58f,.66f,.71f));
            heat=Paint(new Color(.90f,.30f,.13f));

            Floor(-2.8f,-.88f,FactoryStart.y);
            Segment(new Vector2(-2.8f,FactoryStart.y),new Vector2(-2.8f,8),wall:true);
            Ring(0,5.05f,3.66f,ceiling:true);
            Floor(2.15f,5.8f,2.25f);
            var rightWall=Segment(new Vector2(5.8f,VentRoof),new Vector2(5.8f,8),wall:true);
            rightWall.mesh.name="按钮 A 右侧挡墙";
            Plate(4.75f,2.25f);
            FactoryLabel("A",new Vector2(4.75f,2.66f));
            furnaceFan = FactoryFan(new Vector2(4.92f,.48f),56);
            for(int i=0;i<5;i++){
                var arrow=Arrow(3.1f-i*1.76f,.88f+i*.27f);
                arrow.localRotation=Quaternion.Euler(0,0,56);
                furnaceWind.Add(arrow);
            }
            Shape("炼钢炉",new Vector3(.05f,-.69f,.28f),new Vector3(FurnaceRight-FurnaceLeft,1.4f,1.2f),wood);
            Shape("熔钢",new Vector3(.05f,-.05f,-.07f),new Vector3(FurnaceRight-FurnaceLeft,.17f,1.3f),heat);

            Floor(-8.9f,FurnaceLeft,1.15f);
            prizePoint=new Vector2(-6.5f,1.15f);
            refitPoint=new Vector2(-8.02f,1.15f);
            var refitBench=Shape("返回工作台",refitPoint+Vector2.up*.4f,
                new Vector3(1.05f,.8f,.48f),wood);
            refitBench.localPosition+=Vector3.forward*.38f;
            FactoryLabel("工作台",refitPoint+Vector2.up*1.0f);
            Shape("重生点",new Vector3(FactoryCheckpoint.x,FactoryCheckpoint.y+.10f,.16f),
                new Vector3(.65f,.05f,.47f),teal);

            Segment(new Vector2(-12.8f,1.15f),new Vector2(BridgeStart,1.15f),breakBit:1);
            Segment(new Vector2(-12.8f,-1.58f),new Vector2(BridgeStart,-1.58f),breakBit:2);
            Floor(-12.8f,BridgeStart,Basement);
            Plate(-11.55f,Basement);
            FactoryLabel("B",new Vector2(-11.55f,Basement+.44f));
            Segment(new Vector2(BridgeStart,Basement),new Vector2(BridgeStart,Basement+BridgeEnd-BridgeStart),
                1,new Vector2(BridgeEnd,Basement));
            Shape("地坑",new Vector3((BridgeStart+BridgeEnd)*.5f,-5.56f,.10f),
                new Vector3(BridgeEnd-BridgeStart,.48f,.64f),heat);
            Floor(BridgeEnd,1,Basement);
            Segment(new Vector2(1,Basement),new Vector2(3.2f,Basement),breakBit:FactoryExitDoor);
            Segment(new Vector2(3.2f,VentRoof),new Vector2(3.2f,-1.58f),wall:true);
            basementFan = FactoryFan(new Vector2(3.48f,-3.50f),90);
            for(int i=0;i<5;i++){
                var arrow=Arrow(2.4f-i*2.35f,-3.47f);
                arrow.localRotation=Quaternion.Euler(0,0,90);
            }
            Floor(.75f,9.05f,VentFloor);
            var ventRoof=Segment(new Vector2(3.2f,VentRoof),new Vector2(9.05f,VentRoof));
            ventRoof.mesh.name="通风管道顶板";
            ventRoof.mesh.GetComponent<Renderer>().sharedMaterial=steel;
            blockers.Add(ventRoof);
            var ductWall=Paint(new Color(.19f,.25f,.29f));
            Shape("通风管道内壁",new Vector3(6.125f,(VentFloor+VentRoof)*.5f,.57f),
                new Vector3(5.85f,VentRoof-VentFloor,.18f),ductWall);
            for(int i=0;i<4;i++)
                Shape("管道接缝",new Vector3(4.08f+i*1.46f,(VentFloor+VentRoof)*.5f,.44f),
                    new Vector3(.06f,VentRoof-VentFloor,.06f),stone);
            finish=new Vector2(8.12f,VentFloor);
        }

        Transform FactoryFan(Vector2 point,float direction)
        {
            var mount=Shape("风扇外壳",new Vector3(point.x,point.y,.67f),new Vector3(1.25f,.14f,1.25f),
                stone,PrimitiveType.Cylinder);
            mount.localRotation=Quaternion.Euler(90,0,0);
            var rotor=new GameObject("风扇叶片").transform;
            rotor.SetParent(transform,false);
            rotor.localPosition=new Vector3(point.x,point.y,.48f);
            rotor.localRotation=Quaternion.Euler(0,0,direction);
            for(int i=0;i<4;i++){
                var blade=Shape("扇叶",Vector3.zero,new Vector3(.78f,.15f,.12f),steel,PrimitiveType.Cube,rotor);
                blade.localRotation=Quaternion.Euler(0,0,i*90+18);
                blade.localPosition=blade.right*.23f;
            }
            return rotor;
        }

        GameObject FactoryLabel(string title, Vector2 point)
        {
            var g=new GameObject(title,typeof(RectTransform),typeof(Canvas),typeof(Text));
            var rect=(RectTransform)g.transform;
            rect.SetParent(transform,false);
            rect.localPosition=new Vector3(point.x,point.y,.3f);
            rect.localScale=Vector3.one*.008f;
            rect.sizeDelta=new Vector2(140,45);
            g.layer=Layer;
            g.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var label=g.GetComponent<Text>();
            label.font=owner.Font;
            label.fontSize=28;
            label.text=title;
            label.color=new Color(.96f,.86f,.67f);
            label.alignment=TextAnchor.MiddleCenter;
            label.raycastTarget=false;
            return g;
        }

        bool Unbroken(Surface surface) => (now.brokenDoors & surface.breakBit)==0;

        Surface IronDoorUnderfoot()
        {
            foreach(var surface in surfaces)
                if(surface.breakBit!=0 && Unbroken(surface) && surface.Covers(now.feet.x)
                    && Mathf.Abs(now.feet.y-surface.a.y)<.08f && Mathf.Abs(now.velocity.y)<.1f)
                    return surface;
            return null;
        }

        bool BreakIronDoor()
        {
            if(!Has(FreeAssembly.Boots))return false;
            var door=IronDoorUnderfoot();
            if(door==null)return false;
            if(Level==5 && !now.reward)return false;
            now.brokenDoors |= door.breakBit;
            now.velocity.y=-2.4f;
            return true;
        }

        void ApplyFactoryWind(Vector2 position,bool glide,float dt)
        {
            if(HasSteel)return;

            bool overFurnace=position.x>=FurnaceLeft-.25f && position.x<=3.28f && position.y>-.03f && position.y<3.45f;
            bool airborne=position.y>FloorBelow(position)+.08f || now.velocity.y>0;
            if(airborne && pressed[0] && overFurnace){
                if(glide){
                    now.velocity.y=Mathf.Clamp((1.58f-position.y)*4,-1.5f,3.5f);
                    now.feet.x-=.68f*dt;
                }else{
                    now.velocity.y+=4.5f*dt;
                }
            }else if(glide && airborne){
                now.velocity.y=Mathf.Max(now.velocity.y,-1.45f);
            }

            if(position.x>BridgeStart+.25f && position.x<3.26f && position.y>=Basement-.16f && position.y<-2.25f)
                now.feet.x-=4.25f*dt;
        }

        bool FactoryHazard()
        {
            Vector2 p=now.feet;
            return (p.x>FurnaceLeft && p.x<FurnaceRight && p.y<.08f && p.y>=-1.45f)
                || (p.x>BridgeStart && p.x<BridgeEnd && p.y<-5.22f)
                || p.y<-8.45f;
        }

        internal List<WorkshopCampaign.Piece> PartsOnPlate(int plate)
        {
            var parts=new List<WorkshopCampaign.Piece>();
            for(int i=0;i<now.loose.Length;i++){
                var drop=now.loose[i];
                if(!drop.used)continue;
                var position=LoosePosition(drop);
                if(OverPlate(position,plate))
                    parts.Add(new WorkshopCampaign.Piece{
                        kind=outfit[i].kind,position=new Vector3(position.x,position.y+.13f,-.5f),rotation=outfit[i].rotation
                    });
            }
            return parts;
        }

        void RestoreFactoryPlate(FreeAssembly free)
        {
            if(owner.progress.factoryPlateA==null)return;
            foreach(var piece in owner.progress.factoryPlateA){
                var source=free.parts[piece.kind].transform;
                var dropped=Shape("A 上留下的"+source.name,piece.position,source.localScale,
                    piece.kind==FreeAssembly.Boots?steel:teal);
                dropped.GetComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
                dropped.localRotation=piece.rotation;
            }
        }

        void SyncFactoryView()
        {
            foreach(var arrow in furnaceWind)arrow.gameObject.SetActive(pressed[0]);
            furnaceFan.localRotation=Quaternion.Euler(0,0,56+(pressed[0]?now.time*260:0));
            basementFan.localRotation=Quaternion.Euler(0,0,90+now.time*260);
            cameraView.orthographicSize=Mathf.Max(3.35f,5.4f/Mathf.Max(.1f,cameraView.aspect));
            cameraView.transform.localPosition=new Vector3(now.feet.x+.75f,now.feet.y+.86f,-12);
        }
    }
}
