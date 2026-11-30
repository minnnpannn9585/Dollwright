using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Dollwright.RetrievalDemo;

namespace Dollwright.Graybox.Tests
{
 public class WorkshopCampaignTests
 {
    string backup;
    [SetUp] public void StartFresh(){backup=PlayerPrefs.GetString(WorkshopCampaign.SaveKey,null);PlayerPrefs.DeleteKey(WorkshopCampaign.SaveKey);}
    [TearDown] public void RestoreSave(){if(string.IsNullOrEmpty(backup))PlayerPrefs.DeleteKey(WorkshopCampaign.SaveKey);else PlayerPrefs.SetString(WorkshopCampaign.SaveKey,backup);PlayerPrefs.Save();}

    [UnityTest] public IEnumerator LostHeadReturnsHomeWithRemainingParts(){
        yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
        var b=Object.FindObjectOfType<RetrievalDemoController>();var c=b.campaign;
        Assert.IsTrue(c.Enter(1));var s=c.stage;Assert.IsTrue(s.Drop(0));
        for(int i=0;i<40 && c.stage;i++)s.Advance(1,false,.02f);
        Assert.IsFalse(c.stage);Assert.AreEqual(RetrievalDemoController.Mode.Workbench,b.State);
        Assert.AreEqual(3,c.Outfit().Count);Assert.IsFalse(b.Free.HasHead);Assert.AreEqual(1,c.progress.unlocked);
        yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
        b=Object.FindObjectOfType<RetrievalDemoController>();Assert.IsFalse(b.Free.HasHead);Assert.IsTrue(b.Free.HasDrive);
    }
    [UnityTest] public IEnumerator ThreePapersPlayedInOrder(){
        yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
        var b=Object.FindObjectOfType<RetrievalDemoController>();var c=b.campaign;var f=b.Free;
        Assert.IsFalse(c.Available(FreeAssembly.Wing));Assert.IsNull(GameObject.Find("委托纸样_街道 1"));
        Assert.AreEqual(4,c.Outfit().Count);
        b.OpenAssembly();f.Equip(1);Assert.AreEqual(4,c.Outfit().Count);
        f.selected=1;Assert.IsTrue(f.SetAxisValue(0,-.20f));Assert.IsTrue(f.Equip(1));int duplicate=f.selected;
        Assert.AreEqual(1,f.Kind(duplicate));Assert.GreaterOrEqual(duplicate,FreeAssembly.PartCount);
        f.ReturnPart(duplicate);b.ReturnHome();Physics.SyncTransforms();
        void Paper(int n){var g=GameObject.Find("委托纸样_"+WorkshopCampaign.Titles[n-1]);Assert.IsNotNull(g);
            var p=b.view.WorldToScreenPoint(g.transform.position);Assert.Greater(p.z,0);Assert.IsTrue(c.ClickPaper(p));Assert.IsTrue(c.stage);Assert.AreEqual(n,c.stage.Level);}
        CampaignStage s;
        void Walk(float x,bool fly=false){
            for(int i=0;i<450 && c.stage && Mathf.Abs(s.Feet.x-x)>.06f;i++)s.Advance(Mathf.Sign(x-s.Feet.x),fly,.02f);
            if(c.stage)Assert.That(s.Feet.x,Is.EqualTo(x).Within(.08f),"Walk "+x+" at "+s.Feet);
        }
        void Wait(int ticks,float axis=0,bool use=false){for(int i=0;i<ticks&&c.stage;i++)s.Advance(axis,use,.02f);}
        void Crest(){for(int n=0;n<280;n++){s.Advance(0,true,.02f);if(s.Hanging&&s.SwingAngle>1.32f)return;}Assert.Fail("Cannot reach crest at "+s.Feet);}
        int Index(int kind)=>c.progress.outfit.FindIndex(p=>p.kind==kind);
        Paper(1);s=c.stage;Assert.AreEqual(5,s.Weight);
        s.Drop(Index(0));s.Rewind(1);Assert.AreEqual(5,s.Weight);
        Walk(2);Assert.IsTrue(s.Drop(Index(1)));s.Rewind(1);Assert.AreEqual(5,s.Weight);s.Drop(Index(1));
        Walk(6.7f);s.Drop(Index(FreeAssembly.RightArm));Walk(12);
        var before=s.Feet;Wait(150);Assert.IsTrue(c.stage);Assert.Less(s.Feet.y,1.5f,"Leaving the plate alone must not deliver the doll");s.Rewind(150);Assert.AreEqual(before,s.Feet);
        s.Drop(Index(3));Wait(400);
        Assert.IsFalse(c.stage,"Unpowered run to first exit at "+s.Feet);Assert.AreEqual(2,c.progress.unlocked);Assert.AreEqual(1,c.Outfit().Count);Assert.IsTrue(c.Available(FreeAssembly.Hook));
        b.OpenAssembly();f.Equip(1);f.Equip(3);f.Equip(FreeAssembly.Hook);
        Paper(2);s=c.stage;Crest();s.Advance(0,false,.02f);Walk(5.5f);Crest();s.Advance(0,false,.02f);Walk(10.5f);Wait(90);
        Assert.That(s.Feet.y,Is.EqualTo(0).Within(.12f),"Second route button");
        s.Drop(Index(1));Walk(14.1f);Crest();s.Advance(1,false,.02f);Walk(20);Wait(100);
        Assert.IsFalse(c.stage,"Street 1 exit at "+s.Feet);Assert.AreEqual(3,c.progress.unlocked);
        b.OpenAssembly();f.Equip(1);Paper(3);s=c.stage;Crest();s.Advance(0,false,.02f);Assert.IsFalse(s.Reward);
        Walk(5.45f);Wait(4,0,true);s.Advance(0,false,.02f);Assert.IsFalse(s.Reward,"Releasing early must miss the wing");s.Rewind(5);Crest();s.Advance(0,false,.02f);Assert.IsTrue(s.Reward);s.Rewind(1);Assert.IsFalse(s.Reward);
        s.Advance(0,false,.02f);Walk(11.25f);Wait(100);
        Assert.IsTrue(c.progress.wing && c.progress.checkpoint);Assert.IsFalse(c.stage);
        f.Equip(FreeAssembly.Wing);Paper(3);s=c.stage;Assert.Greater(s.Feet.x,13);
        var spawn=s.Feet;bool fell=false,respawned=false;
        for(int k=0;k<180;k++){s.Advance(1,false,.02f);fell|=s.Feet.y<1;if(fell&&s.Feet==spawn){respawned=true;break;}}
        Assert.IsTrue(respawned,"Thorns should return the doll to the refit ledge");
        Walk(20.6f,true);Wait(100);Assert.That(s.Feet.y,Is.EqualTo(3.65f).Within(.15f));
        Walk(20.6f);s.Drop(Index(1));Wait(20);Walk(29.5f,true);Wait(100);Walk(29.5f);s.Drop(Index(FreeAssembly.Hook));
        Wait(500);Assert.IsFalse(c.stage,"Final belt at "+s.Feet);Assert.IsFalse(c.progress.checkpoint);
    }
 }
}
