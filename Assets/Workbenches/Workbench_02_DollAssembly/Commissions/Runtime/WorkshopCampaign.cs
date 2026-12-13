using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dollwright.RetrievalDemo
{
    public sealed class WorkshopCampaign : MonoBehaviour
    {
        public const string SaveKey="Dollwright.Workbench2.PaperCommissions.v1";
        public static readonly string[] Titles={"工作室","街道 1","街道 2","工厂 1（炼钢炉）","工厂 2（流水线 A）","工厂 3（流水线 B）"};
        [Serializable] public struct Piece { public int kind; public Vector3 position; public Quaternion rotation; }
        [Serializable] public class Progress
        {
            public int unlocked=1, hints, assemblyLineBExits;
            public bool hook, wing, checkpoint, steel, factoryCheckpoint, steelHelmet;
            public List<Piece> factoryPlateA;
            public List<Piece> outfit;
        }
        public Progress progress {get;private set;}
        public CampaignStage stage {get;private set;}
        public Font Font {get;private set;}
        RetrievalDemoController bench;
        readonly BoxCollider[] papers=new BoxCollider[Titles.Length];

        public bool Available(int k)=>k==0||k==1||k==3||k==FreeAssembly.RightArm||
            (k==FreeAssembly.Hook && progress.hook)||(k==FreeAssembly.Wing && progress.wing)||(k==FreeAssembly.Boots && progress.steel)||
            (k==FreeAssembly.SteelHelmet && progress.steelHelmet);

        public void Initialize(RetrievalDemoController owner,Font font)
        {
            bench=owner;Font=font;
            progress=PlayerPrefs.HasKey(SaveKey)?JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(SaveKey)):new Progress();
            progress.unlocked=Mathf.Clamp(progress.unlocked,1,Titles.Length);
            // A legacy save with the wing and no refit checkpoint has finished Street 2.
            if(progress.unlocked==3 && progress.wing && !progress.checkpoint)progress.unlocked=4;
            if(progress.unlocked==4 && progress.steel && !progress.factoryCheckpoint)progress.unlocked=5;
            if(progress.unlocked==5 && progress.steelHelmet)progress.unlocked=6;
            for(int i=0;i<papers.Length;i++)BuildPaper(i);
            RefreshPapers();
        }

        void BuildPaper(int i)
        {
            var sheet=new GameObject("委托纸样_"+Titles[i],typeof(RectTransform),typeof(Canvas),typeof(Image),typeof(BoxCollider));
            var rect=(RectTransform)sheet.transform;rect.SetParent(transform,false);
            var rotation=WorkbenchProjection.ProjectionFrame;
            rect.SetPositionAndRotation(WorkbenchProjection.PaperCenter+rotation*new Vector3((i%3-1)*.27f,i<3?.22f:-.10f,-.045f),rotation*Quaternion.Euler(0,0,(1-i%3)*1.5f));
            rect.localScale=Vector3.one*.00145f;rect.sizeDelta=new Vector2(155,195);
            var canvas=sheet.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=bench.view;
            sheet.GetComponent<Image>().color=new Color(.86f,.79f,.65f);
            var label=new GameObject("Title",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(rect,false);label.rectTransform.sizeDelta=rect.sizeDelta;
            label.font=Font;label.fontSize=32;label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.19f,.15f,.12f);label.text=i==3?"工厂 1\n炼钢炉":i==4?"工厂 2\n流水线 A":i==5?"工厂 3\n流水线 B":Titles[i];
            var pin=new GameObject("Pin",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            pin.transform.SetParent(rect,false);pin.rectTransform.sizeDelta=new Vector2(9,9);pin.rectTransform.anchoredPosition=new Vector2(0,83);pin.color=new Color(.39f,.27f,.13f);
            papers[i]=sheet.GetComponent<BoxCollider>();papers[i].size=new Vector3(155,195,2);
        }
        void RefreshPapers(){for(int i=0;i<papers.Length;i++)papers[i].gameObject.SetActive(i<progress.unlocked);}
        public bool ClickPaper(Vector2 screen)
        {
            var ray=bench.view.ScreenPointToRay(screen);
            for(int i=0;i<progress.unlocked;i++)if(papers[i].Raycast(ray,out _,30)){Enter(i+1);return true;}
            return false;
        }
        public List<Piece> Outfit(){
            var pieces=new List<Piece>();var f=bench.Free;
            for(int i=0;i<f.Slots;i++)if(f.equipped[i])pieces.Add(new Piece{kind=f.Kind(i),position=f.positions[i],rotation=f.rotations[i]});
            return pieces;
        }
        public void RestoreDoll()
        {
            bench.OpenAssembly();var f=bench.Free;f.ResetParts();
            if(progress.outfit==null){foreach(int k in new[]{0,1,FreeAssembly.RightArm,3})f.Equip(k);}
            else foreach(var piece in progress.outfit)if(Available(piece.kind))
                f.Place(f.AvailableSlot(piece.kind),piece.position,piece.rotation);
            f.selected=-1;bench.ReturnHome();
        }
        public bool Enter(int level)
        {
            if(stage||level<1||level>progress.unlocked)return false;
            if(bench.State!=RetrievalDemoController.Mode.Assembly)bench.OpenAssembly();
            bench.Free.CancelGesture();bench.Free.Validate();
            if(!bench.Free.Complete)return false;
            var parts=Outfit();
            if(level==5 || (level==4 && progress.factoryCheckpoint)){
                if(!Requires(FreeAssembly.Boots))return false;
            }else if(level==4){
                if(parts.Exists(p=>p.kind==FreeAssembly.Boots || p.kind==FreeAssembly.SteelHelmet)){
                    bench.warehouse.ShowReturnedPart(parts.Exists(p=>p.kind==FreeAssembly.Boots)?3:0);
                    bench.Free.Require("过炉需要滑翔翼。请先换回基础部件。");
                    return false;
                }
                if(!Requires(FreeAssembly.Hook)||!Requires(FreeAssembly.Wing))return false;
            }else if(level==6){
                bool Wears(int kind)=>parts.Exists(p=>p.kind==kind);
                bool hook=Wears(FreeAssembly.Hook), helmet=Wears(FreeAssembly.SteelHelmet);
                bool canGlide=hook && Wears(FreeAssembly.Wing) && Wears(0) && Wears(3);
                // The hook can also carry the doll across the shaft to the lower belt.
                bool canReachHeadRail=helmet && (Wears(FreeAssembly.Boots) || hook);
                if(!canGlide && !canReachHeadRail){
                    if(helmet)bench.warehouse.ShowReturnedPart(FreeAssembly.Boots);
                    bench.Free.Require(helmet?"入口磁力墙需要钢铁双腿，也可以用吊环右臂越过。":
                        "上路需要基础头、基础双腿、吊环右臂和滑翔翼；下路可用钢铁头盔和钢铁双腿。");
                    return false;
                }
            }else if(level>=2 && !Requires(level==3 && progress.checkpoint?FreeAssembly.Wing:FreeAssembly.Hook)){
                return false;
            }

            bool Requires(int kind){
                if(parts.Exists(p=>p.kind==kind))return true;
                bench.warehouse.ShowReturnedPart(kind);
                bench.Free.Require("这张委托需要"+bench.Free.names[kind]+"。");
                return false;
            }
            progress.outfit=parts;Save();bench.BeginTrial();
            var g=new GameObject("纸样关卡_"+Titles[level-1]);g.transform.position=new Vector3(0,150,0);
            stage=g.AddComponent<CampaignStage>();stage.Initialize(this,level,parts,bench.Free);
            return true;
        }
        internal void Return(CampaignStage run,bool won,bool refit,bool keepSurvivors)
        {
            if(stage!=run)return;
            if(keepSurvivors)progress.outfit=run.Remaining();
            if(won){
                progress.unlocked=Mathf.Max(progress.unlocked,Mathf.Min(Titles.Length,run.Level+1));
                if(run.Level==1)progress.hook=true;
                if(run.Level==3)progress.checkpoint=false;
                if(run.Level==4){progress.factoryCheckpoint=false;progress.factoryPlateA=null;}
                if(run.Level==5)progress.steelHelmet=true;
                if(run.Level==6)progress.assemblyLineBExits|=run.LineBExit;
            }
            if(refit && run.Level==4){
                progress.steel=true;progress.factoryCheckpoint=true;progress.factoryPlateA=run.PartsOnPlate(0);
            }else if(refit){
                progress.wing=true;progress.checkpoint=true;
            }
            Save();run.gameObject.SetActive(false);Destroy(run.gameObject);stage=null;bench.EndTrial();RestoreDoll();RefreshPapers();
            if(refit){bench.OpenAssembly();bench.warehouse.ShowReturnedPart(run.Level==4?FreeAssembly.Boots:FreeAssembly.Wing);}
        }
        internal bool FirstHint(int bit){
            if((progress.hints&bit)!=0)return false;
            progress.hints|=bit;Save();return true;
        }
        void Save(){PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(progress));PlayerPrefs.Save();}
    }
}
