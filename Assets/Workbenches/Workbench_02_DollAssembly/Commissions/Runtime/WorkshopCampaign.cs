using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dollwright.RetrievalDemo
{
    public sealed class WorkshopCampaign : MonoBehaviour
    {
        public const string SaveKey="Dollwright.Workbench2.PaperCommissions.v1";
        public static readonly string[] Titles={"工作室","街道 1","街道 2"};
        [Serializable] public struct Piece { public int kind; public Vector3 position; public Quaternion rotation; }
        [Serializable] public class Progress
        {
            public int unlocked=1, hints;
            public bool hook, wing, checkpoint;
            public List<Piece> outfit;
        }
        public Progress progress {get;private set;}
        public CampaignStage stage {get;private set;}
        public Font Font {get;private set;}
        RetrievalDemoController bench;
        readonly BoxCollider[] papers=new BoxCollider[3];

        public bool Available(int k)=>k==0||k==1||k==3||k==FreeAssembly.RightArm||
            (k==FreeAssembly.Hook && progress.hook)||(k==FreeAssembly.Wing && progress.wing);

        public void Initialize(RetrievalDemoController owner,Font font)
        {
            bench=owner;Font=font;
            progress=PlayerPrefs.HasKey(SaveKey)?JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(SaveKey)):new Progress();
            progress.unlocked=Mathf.Clamp(progress.unlocked,1,3);
            for(int i=0;i<3;i++)BuildPaper(i);
            RefreshPapers();
        }

        void BuildPaper(int i)
        {
            var sheet=new GameObject("委托纸样_"+Titles[i],typeof(RectTransform),typeof(Canvas),typeof(Image),typeof(BoxCollider));
            var rect=(RectTransform)sheet.transform;rect.SetParent(transform,false);
            var rotation=WorkbenchProjection.ProjectionFrame;
            rect.SetPositionAndRotation(WorkbenchProjection.PaperCenter+rotation*new Vector3((i-1)*.34f,.08f,-.045f),rotation*Quaternion.Euler(0,0,(1-i)*3));
            rect.localScale=Vector3.one*.002f;rect.sizeDelta=new Vector2(155,195);
            var canvas=sheet.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=bench.view;
            sheet.GetComponent<Image>().color=new Color(.86f,.79f,.65f);
            var label=new GameObject("Title",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(rect,false);label.rectTransform.sizeDelta=rect.sizeDelta;
            label.font=Font;label.fontSize=32;label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.19f,.15f,.12f);label.text=Titles[i];
            var pin=new GameObject("Pin",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            pin.transform.SetParent(rect,false);pin.rectTransform.sizeDelta=new Vector2(9,9);pin.rectTransform.anchoredPosition=new Vector2(0,83);pin.color=new Color(.39f,.27f,.13f);
            papers[i]=sheet.GetComponent<BoxCollider>();papers[i].size=new Vector3(155,195,2);
        }
        void RefreshPapers(){for(int i=0;i<3;i++)papers[i].gameObject.SetActive(i<progress.unlocked);}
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
            if(level>=2){
                int required=level==3 && progress.checkpoint?FreeAssembly.Wing:FreeAssembly.Hook;
                if(!parts.Exists(p=>p.kind==required)){
                    bench.warehouse.ShowReturnedPart(required);
                    return false;
                }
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
            if(won){progress.unlocked=Mathf.Max(progress.unlocked,Mathf.Min(3,run.Level+1));if(run.Level==1)progress.hook=true;if(run.Level==3)progress.checkpoint=false;}
            if(refit){progress.wing=true;progress.checkpoint=true;}
            Save();run.gameObject.SetActive(false);Destroy(run.gameObject);stage=null;bench.EndTrial();RestoreDoll();RefreshPapers();
            if(refit){bench.OpenAssembly();bench.warehouse.ShowReturnedPart(FreeAssembly.Wing);}
        }
        internal bool FirstHint(int bit){
            if((progress.hints&bit)!=0)return false;
            progress.hints|=bit;Save();return true;
        }
        void Save(){PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(progress));PlayerPrefs.Save();}
    }
}
