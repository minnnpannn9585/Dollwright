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
        void Crest(float angle=1.32f){for(int n=0;n<280;n++){s.Advance(0,true,.02f);if(s.Hanging&&s.SwingAngle>angle)return;}Assert.Fail("Cannot reach crest at "+s.Feet);}
        int Index(int kind)=>c.progress.outfit.FindIndex(p=>p.kind==kind);
        Paper(1);s=c.stage;Assert.AreEqual(5,s.Weight);
        s.Drop(Index(0));s.Rewind(1);Assert.AreEqual(5,s.Weight);
        Wait(140,1);Assert.That(s.Feet.x,Is.InRange(4.4f,4.95f),"Lowered trapdoor should block walking");s.Rewind(140);
        Walk(2);Assert.IsTrue(s.Drop(Index(1)));s.Rewind(1);Assert.AreEqual(5,s.Weight);s.Drop(Index(1));
        Walk(12);Wait(30);
        var before=s.Feet;Wait(75,-1);Assert.Less(s.Feet.y,.2f,"Leaving the plate empty must close the ramp");s.Rewind(75);
        Assert.AreEqual(before,s.Feet);Assert.IsTrue(s.Drop(Index(FreeAssembly.RightArm)));
        Wait(35);Assert.AreEqual(before,s.Feet,"A trapdoor must not move the doll automatically");
        Walk(6.7f);Assert.That(s.Feet.y,Is.EqualTo(2.2f).Within(.08f));
        Walk(-.45f);
        Assert.IsFalse(c.stage,"First exit at "+s.Feet);Assert.AreEqual(2,c.progress.unlocked);Assert.AreEqual(2,c.Outfit().Count);Assert.IsTrue(b.Free.HasDrive);Assert.IsTrue(c.Available(FreeAssembly.Hook));
        b.OpenAssembly();f.Equip(1);f.Equip(FreeAssembly.Hook);

        Paper(2);s=c.stage;
        s.Advance(0,true,.02f);Assert.IsFalse(s.Hanging,"First ring should require approaching the edge");
        Walk(.85f);Crest(1.08f);
        s.Advance(1,false,.02f);Assert.IsFalse(s.Hanging);
        s.Advance(1,true,.02f);Assert.IsTrue(s.Hanging,"Second ring must catch directly from the first");
        Crest();Assert.Greater(s.Feet.x,10,"Regrabbing should select ring 2");
        s.Advance(0,false,.02f);Walk(10.5f);Wait(90);
        Assert.That(s.Feet.y,Is.EqualTo(0).Within(.12f),"Second route button");
        s.Drop(Index(1));Wait(30);Walk(14.1f);Crest();s.Advance(1,false,.02f);Walk(20);Wait(100);
        Assert.IsFalse(c.stage,"Street 1 exit at "+s.Feet);Assert.AreEqual(3,c.progress.unlocked);
        b.OpenAssembly();f.Equip(1);Paper(3);s=c.stage;
        Crest(1.25f);s.Advance(1,false,.02f);
        Assert.IsFalse(s.Reward);Assert.Greater(s.Feet.y,1,"Ring transfer starts in the air");
        s.Advance(1,true,.02f);Assert.IsTrue(s.Hanging,"Must be able to catch ring 2 without a landing");
        s.Advance(0,false,.02f);Assert.IsFalse(s.Reward,"Releasing early must miss the wing");
        s.Rewind(1);Crest(1.19f);
        Assert.Greater(s.Feet.x,9.9f,"The player should be swinging from ring 2");
        Assert.Less(s.SwingAngle,1.30f,"Exercise the widened pickup range below the old threshold");
        s.Advance(0,false,.02f);Assert.IsTrue(s.Reward);s.Rewind(1);Assert.IsFalse(s.Reward);
        s.Advance(0,false,.02f);Walk(10.7f);Wait(90);
        if(c.stage)Walk(11.25f);
        Assert.IsTrue(c.progress.wing && c.progress.checkpoint,"Wing refit station was not reached from the earlier release at "+s.Feet);
        Assert.IsFalse(c.stage);
        f.Equip(FreeAssembly.Wing);Paper(3);s=c.stage;Assert.Greater(s.Feet.x,13);
        var spawn=s.Feet;bool fell=false,respawned=false;
        for(int k=0;k<180;k++){s.Advance(1,false,.02f);fell|=s.Feet.y<1;if(fell&&s.Feet==spawn){respawned=true;break;}}
        Assert.IsTrue(respawned,"Thorns should return the doll to the refit ledge");
        Walk(20.6f,true);Wait(100);Assert.That(s.Feet.y,Is.EqualTo(3.65f).Within(.15f));
        Walk(20.6f);s.Drop(Index(1));Wait(20);Walk(30.05f,true);Wait(100);Walk(30.05f);s.Drop(Index(FreeAssembly.Hook));
        Wait(30);Walk(24.65f);Assert.IsFalse(c.stage,"Final trapdoor at "+s.Feet);Assert.IsFalse(c.progress.checkpoint);Assert.AreEqual(4,c.progress.unlocked);
    }
    [UnityTest] public IEnumerator FactoryPaperCarriesPlateAndSteelThroughRefit(){
        // The old save format recorded Street 2 completion through the cleared refit checkpoint.
        PlayerPrefs.SetString(WorkshopCampaign.SaveKey,"{\"unlocked\":3,\"hook\":true,\"wing\":true,\"checkpoint\":false}");
        yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
        var bench=Object.FindObjectOfType<RetrievalDemoController>();
        var campaign=bench.campaign;
        Assert.IsFalse(campaign.Available(FreeAssembly.Boots));
        CampaignStage run=null;

        void EnterFactory(){
            var paper=GameObject.Find("委托纸样_"+WorkshopCampaign.Titles[3]);
            Assert.IsNotNull(paper);
            Physics.SyncTransforms();
            var screen=bench.view.WorldToScreenPoint(paper.transform.position);
            Assert.That(screen.x,Is.InRange(0f,(float)Screen.width));
            Assert.That(screen.y,Is.InRange(0f,(float)Screen.height));
            Assert.IsTrue(campaign.ClickPaper(screen));
            run=campaign.stage;
            Assert.IsTrue(run,"Factory entry: "+bench.Free.Notice);
            Assert.AreEqual(4,run.Level);
        }
        void Tick(int count,float axis=0,bool f=false){
            for(int n=0;n<count && campaign.stage;n++)run.Advance(axis,f,.02f);
        }
        void Walk(float x,bool f=false){
            for(int n=0;n<450 && run.isActiveAndEnabled && Mathf.Abs(run.Feet.x-x)>.055f;n++)
                run.Advance(Mathf.Sign(x-run.Feet.x),f,.02f);
            if(run.isActiveAndEnabled)Assert.That(run.Feet.x,Is.EqualTo(x).Within(.075f),"Walk to "+x+" from "+run.Feet);
        }
        void AtY(float y)=>Assert.That(run.Feet.y,Is.EqualTo(y).Within(.08f));
        int Index(int kind)=>campaign.progress.outfit.FindIndex(p=>p.kind==kind);

        bench.OpenAssembly();
        foreach(int kind in new[]{0,1,FreeAssembly.RightArm,3})Assert.IsTrue(bench.Free.Equip(kind));
        Assert.IsTrue(bench.Free.Equip(FreeAssembly.Hook));
        Assert.IsTrue(bench.Free.Equip(FreeAssembly.Wing));
        EnterFactory();
        Vector2 arrival=run.Feet;
        Tick(130,-1);
        Assert.That(run.Feet.x,Is.InRange(-2.51f,-2.45f),"The start must not bypass the furnace");
        run.Rewind(130);
        Assert.AreEqual(arrival,run.Feet);

        const int landingTicks=75;
        void LandFromFirstSwing(int releaseTick){
            Tick(releaseTick,0,true);
            Assert.IsTrue(run.Hanging);
            Tick(landingTicks);
            Assert.That(run.Feet.y,Is.EqualTo(2.25f).Within(.08f),
                "First swing should reach platform A when released at tick "+releaseTick+": "+run.Feet);
            Assert.That(run.Feet.x,Is.InRange(2.14f,5.81f));
        }
        // Test early release, near the crest, and shortly after it, without steering.
        foreach(int releaseTick in new[]{29,49,58}){
            LandFromFirstSwing(releaseTick);
            run.Rewind(releaseTick+landingTicks);
            Assert.AreEqual(arrival,run.Feet);
        }
        void SwingToA(){
            LandFromFirstSwing(49);
            Walk(4.75f);
            AtY(2.25f);
        }

        SwingToA();
        Vector2 atA=run.Feet;
        Tick(140,1);
        Assert.That(run.Feet.x,Is.EqualTo(5.49f).Within(.08f),"The wall past A must stop the player");
        AtY(2.25f);
        run.Rewind(140);
        Assert.AreEqual(atA,run.Feet);
        // Without a part left on A, flying over the furnace resets to the first spawn.
        for(int n=0;n<230;n++){
            Tick(1,-1,true);
            if(run.Feet==arrival)break;
        }
        Assert.AreEqual(arrival,run.Feet);
        SwingToA();
        Assert.IsTrue(run.Drop(Index(1)));
        Tick(12);
        Walk(-6.45f,true);
        Tick(35);
        Assert.IsTrue(run.Reward,"Steel pickup at "+run.Feet);
        Walk(-8.02f);
        Assert.IsFalse(campaign.stage);
        Assert.IsTrue(campaign.progress.factoryCheckpoint);
        Assert.IsTrue(campaign.Available(FreeAssembly.Boots));
        Assert.AreEqual(1,campaign.progress.factoryPlateA.Count);
        Assert.AreEqual(1,campaign.progress.factoryPlateA[0].kind);

        yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
        bench=Object.FindObjectOfType<RetrievalDemoController>();
        campaign=bench.campaign;
        bench.OpenAssembly();
        bench.Free.ReturnPart(3);
        Assert.IsTrue(bench.Free.Equip(FreeAssembly.Boots));
        Assert.IsTrue(bench.Free.Equip(1));
        EnterFactory();
        AtY(1.15f);
        Assert.IsNotNull(run.transform.Find("A 上留下的左短臂"));
        Tick(45,0,true);
        AtY(-1.58f);
        run.Rewind(45);
        AtY(1.15f);
        Tick(45,0,true);
        AtY(-1.58f);
        Tick(1);
        Tick(45,0,true);
        AtY(-4.4f);
        Tick(100,1);
        Assert.That(run.Feet.x,Is.EqualTo(-9.21f).Within(.1f),"The raised bridge must block the player.");
        Walk(-11.55f);
        Assert.IsTrue(run.Drop(Index(1)));
        Tick(38);
        Walk(2.87f);
        AtY(-4.4f);
        Tick(12,1,true);
        Assert.LessOrEqual(run.Feet.x,2.92f,"The duct entrance must block sideways movement until the doll drops below its roof");
        Tick(38,1);
        AtY(-7.18f);
        Assert.Greater(run.Feet.x,3.5f,"The doll should be able to continue inside the ventilation duct");
        Assert.IsNotNull(run.transform.Find("通风管道顶板"));
        Walk(8.12f);
        Assert.IsFalse(campaign.stage);
        Assert.IsFalse(campaign.progress.factoryCheckpoint);
        Assert.IsTrue(campaign.Available(FreeAssembly.Boots));
        Assert.AreEqual(5,campaign.progress.unlocked);
    }

    [UnityTest] public IEnumerator AssemblyLinePaperCanFinishByMagnetOrByBelt(){
        PlayerPrefs.SetString(WorkshopCampaign.SaveKey,"{\"unlocked\":4,\"steel\":true,\"factoryCheckpoint\":false}");
        yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
        var bench=Object.FindObjectOfType<RetrievalDemoController>();
        var campaign=bench.campaign;
        var free=bench.Free;
        CampaignStage run=null;
        Assert.IsFalse(campaign.Available(FreeAssembly.SteelHelmet));

        int ticks=0;
        void Advance(int count,float axis=0,bool f=false){
            for(int i=0;i<count && campaign.stage;i++){run.Advance(axis,f,.02f);ticks++;}
        }
        void Until(System.Func<bool> arrived,float axis=0){
            for(int i=0;i<420 && campaign.stage && !arrived();i++)Advance(1,axis);
            Assert.IsTrue(arrived(),"Position: "+run.Feet);
        }
        void Walk(float x){
            Until(()=>!campaign.stage || Mathf.Abs(run.Feet.x-x)<.07f,Mathf.Sign(x-run.Feet.x));
        }
        void AtY(float y)=>Assert.That(run.Feet.y,Is.EqualTo(y).Within(.08f));
        int Part(int kind)=>campaign.progress.outfit.FindIndex(p=>p.kind==kind);
        void Paper(){
            var paper=GameObject.Find("委托纸样_"+WorkshopCampaign.Titles[4]);
            Assert.IsNotNull(paper);
            Physics.SyncTransforms();
            var screen=bench.view.WorldToScreenPoint(paper.transform.position);
            Assert.That(screen.x,Is.InRange(0f,(float)Screen.width));
            Assert.That(screen.y,Is.InRange(0f,(float)Screen.height));
            Assert.IsTrue(campaign.ClickPaper(screen));
            run=campaign.stage;
            Assert.IsTrue(run,"Assembly line entry: "+free.Notice);
            Assert.AreEqual(5,run.Level);
        }
        void ToFork(){
            Until(()=>run.Feet.y>5.68f && Mathf.Abs(run.Feet.x-.48f)<.055f,1);
            AtY(5.72f);
            Assert.Less(run.transform.Find("人偶").up.y,-.98f,"A is accessed upside down");
            Assert.IsTrue(run.Drop(Part(1)));
            Advance(45);
            Until(()=>run.Feet.x>3.68f && run.Feet.y>7.42f,1);
            Walk(4.5f);
            Advance(30,0,true);
            AtY(7.50f);
            Walk(10.72f);
            Assert.IsTrue(run.Reward);
            Advance(95,1);
            Assert.That(run.Feet.x,Is.EqualTo(11.45f).Within(.08f),"The scrap doll must stop forward movement");
            AtY(7.50f);
            Walk(4.5f);
            Advance(45,0,true);
            AtY(4.63f);
        }

        bench.OpenAssembly();
        foreach(int kind in new[]{0,1,FreeAssembly.RightArm,FreeAssembly.Boots})Assert.IsTrue(free.Equip(kind));
        Paper();
        ToFork();
        Until(()=>run.Feet.y>6.8f && run.Feet.x>3.75f,-1);
        Until(()=>!campaign.stage || (run.Feet.x>6.05f && Mathf.Abs(run.Feet.y-3.91f)<.08f),1);
        Assert.IsTrue(
            System.Array.Exists(run.GetComponentsInChildren<Transform>(),node=>node.name=="铁门"),
            "The second iron door remains usable on this route");
        Walk(18.65f);
        Assert.IsFalse(campaign.stage);
        Assert.IsTrue(campaign.Available(FreeAssembly.SteelHelmet));
        bench.OpenAssembly();
        free.ReturnPart(0);
        Assert.IsTrue(free.Equip(FreeAssembly.SteelHelmet));
        Assert.IsTrue(free.HasHead,"The unlocked helmet can be worn as the doll's head");
        Assert.IsTrue(free.Equip(1));

        Paper();
        ToFork();
        Advance(1);
        Advance(55,0,true);
        AtY(0);
        Walk(6.45f);
        Vector2 button=run.Feet;
        int buttonTick=ticks;
        Walk(8.12f);
        Assert.IsTrue(run.Drop(Part(FreeAssembly.Boots)));
        Advance(50);
        Assert.That(run.Feet.x,Is.EqualTo(8.12f).Within(.10f),"An empty B must stop the conveyor");
        run.Rewind(ticks-buttonTick+1);
        // Restore the point immediately before leaving B using gameplay again, with legs equipped.
        if(run.Feet.y>1f)Until(()=>Mathf.Abs(run.Feet.y)<.08f);
        Walk(button.x);
        Assert.IsTrue(run.Drop(Part(FreeAssembly.RightArm)));
        Advance(12);
        Walk(8.12f);
        Advance(75,1);
        Assert.That(run.Feet.x,Is.EqualTo(8.23f).Within(.10f),"Even a running belt rejects a doll wearing legs");
        Assert.IsTrue(run.Drop(Part(FreeAssembly.Boots)));
        Until(()=>!campaign.stage);
        Assert.IsTrue(campaign.Available(FreeAssembly.SteelHelmet));
        Assert.IsTrue(campaign.Outfit().Exists(piece=>piece.kind==FreeAssembly.SteelHelmet));
    }

 }
}
