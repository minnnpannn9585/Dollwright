using System.Collections;
using Dollwright.RetrievalDemo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dollwright.Graybox.Tests
{
 public sealed class AssemblyMountTests
 {
  [UnityTest] public IEnumerator ClickTrimDragOrbitAndRestore()
  {
   yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
   var bench=Object.FindObjectOfType<RetrievalDemoController>();bench.OpenAssembly();var free=bench.Free;free.ResetParts();
   bench.campaign.progress.hook=bench.campaign.progress.wing=true;
   void Click(int index){
    bench.warehouse.SelectCategory(FreeAssembly.DefaultFace(index));
    var evt=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
    ExecuteEvents.Execute(bench.warehouse.slots[index].gameObject,evt,ExecuteEvents.pointerClickHandler);
    Assert.AreEqual(index,free.selected);Assert.IsTrue(free.connected[index]);
   }
   Click(FreeAssembly.RightArm);Vector3 first=free.positions[FreeAssembly.RightArm];Assert.AreEqual(FreeAssembly.Face.Right,free.FaceOf(FreeAssembly.RightArm));
   Click(1);Assert.AreEqual(FreeAssembly.Face.Left,free.FaceOf(1));
   Assert.IsTrue(free.Transfer(FreeAssembly.Face.Right));Assert.AreEqual(first,free.positions[FreeAssembly.RightArm]);Assert.IsTrue(free.connected[1]);
   Assert.AreNotEqual(first,free.positions[1]);var prior=free.positions[1];Assert.IsFalse(free.SetAxisValue(0,first.y));Assert.AreEqual(prior,free.positions[1]);
   Assert.IsTrue(free.Transfer(FreeAssembly.Face.Left));yield return null;
   var field=GameObject.Find("Coordinate_0").GetComponent<InputField>();field.onEndEdit.Invoke("-0.100");
   Assert.That(free.positions[1].y,Is.EqualTo(-.1f).Within(.001f));Assert.AreEqual("前后 Z",free.AxisName(1));
   Vector3 tuned=free.positions[1];Assert.AreEqual(tuned,free.positions[1]);
   Assert.IsFalse(free.Transfer(FreeAssembly.Face.Front));Assert.AreEqual(tuned,free.positions[1]);
   free.transform.rotation=Quaternion.LookRotation((free.transform.position-bench.view.transform.position).normalized,Vector3.up);
   Physics.SyncTransforms();
   Vector2 screen(Vector3 local)=>bench.view.WorldToScreenPoint(free.transform.TransformPoint(local));
   var from=screen(free.positions[1]);
   free.PointerDown(from);Assert.AreEqual(1,free.selected);
   var center=screen(Vector3.zero);
   free.PointerMove(center,false);free.PointerUp(center,false);Assert.AreEqual(tuned,free.positions[1]);StringAssert.Contains("左侧或右侧",free.Notice);
   Vector2 blank=center+new Vector2(-160,80);var old=free.transform.rotation;
   free.PointerDown(blank);free.PointerMove(blank+new Vector2(-150,0),false);free.PointerUp(blank+new Vector2(-150,0),false);
   Assert.Greater(Quaternion.Angle(old,free.transform.rotation),40);Assert.AreEqual(tuned,free.positions[1]);
   Assert.AreEqual(1,free.selected,"Turning the doll should keep the trim panel selected");
   Click(0);Click(3);Click(FreeAssembly.Wing);Assert.AreEqual(FreeAssembly.Face.Back,free.FaceOf(FreeAssembly.Wing));
   Vector3 wing=free.positions[FreeAssembly.Wing];Click(FreeAssembly.Hook);Assert.IsTrue(free.Complete);
   WindmillCommission.Launch(free,PaperRoute.SwingScene);yield return new WaitForSeconds(.2f);
   var route=Object.FindObjectOfType<PaperRoute>();Assert.IsTrue(route.parts[FreeAssembly.RightArm].gameObject.activeSelf);
   WindmillCommission.BackToBench();yield return new WaitForSeconds(.2f);
   free=Object.FindObjectOfType<RetrievalDemoController>().Free;Assert.IsTrue(free.Complete);
   Assert.AreEqual(wing,free.positions[FreeAssembly.Wing]);Assert.IsTrue(free.equipped[FreeAssembly.RightArm]);
  }

  [UnityTest] public IEnumerator EachPartOnlyAcceptsItsPermittedFaces()
  {
   yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
   var bench=Object.FindObjectOfType<RetrievalDemoController>();bench.OpenAssembly();
   var free=bench.Free;free.ResetParts();
   for(int i=0;i<FreeAssembly.PartCount;i++){
    Assert.IsTrue(free.Equip(i));
    foreach(FreeAssembly.Face face in System.Enum.GetValues(typeof(FreeAssembly.Face))){
     bool allowed;
     switch(i){
      case 0:case FreeAssembly.Magnet:case FreeAssembly.SteelHelmet:allowed=face==FreeAssembly.Face.Top;break;
      case 3:case 4:case 5:case FreeAssembly.Runners:case FreeAssembly.Boots:allowed=face==FreeAssembly.Face.Bottom;break;
      case FreeAssembly.Wing:allowed=face==FreeAssembly.Face.Back;break;
      case FreeAssembly.Pleats:allowed=true;break;
      default:allowed=face==FreeAssembly.Face.Left || face==FreeAssembly.Face.Right;break;
     }
     var position=free.positions[i];var rotation=free.rotations[i];
     Assert.AreEqual(allowed,free.Transfer(face),free.names[i]+" / "+face);
     if(allowed)Assert.AreEqual(face,free.FaceOf(i));
     else {Assert.AreEqual(position,free.positions[i]);Assert.AreEqual(rotation,free.rotations[i]);}
     Assert.IsTrue(free.connected[i]);
    }
    free.ReturnPart(i);
   }
   free.Equip(0);
   free.Place(0,new Vector3(.522f,0,0),Quaternion.identity);
   Assert.IsFalse(free.HasHead);Assert.IsFalse(free.SetAxisValue(0,0));
   Assert.IsTrue(free.Transfer(FreeAssembly.Face.Top));Assert.IsTrue(free.HasHead);
  }

  [UnityTest] public IEnumerator WarehouseFiltersAndReturnsDraggedParts()
  {
   yield return SceneManager.LoadSceneAsync("Workbench_02_DollAssembly");yield return null;
   var bench=Object.FindObjectOfType<RetrievalDemoController>();bench.OpenAssembly();yield return null;
   var free=bench.Free;free.ResetParts();var store=bench.warehouse;
   Vector2 Center(RectTransform rect)=>RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
   void ClickUI(Transform target){
    Canvas.ForceUpdateCanvases();
    var pointer=new PointerEventData(EventSystem.current){position=Center((RectTransform)target),button=PointerEventData.InputButton.Left};
    var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
    Assert.IsNotEmpty(hits);
    Assert.AreEqual(target.gameObject,ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),
     "Pointer "+pointer.position+" hit "+string.Join(", ",hits.ConvertAll(hit=>hit.gameObject.name+" @ "+hit.depth)));
    ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
   }
   void Category(FreeAssembly.Face face,params int[] expected){
    ClickUI(store.panel.Find("分类_"+FreeAssembly.NameOf(face)));
    for(int i=0;i<store.slots.Length;i++)
     Assert.AreEqual(System.Array.IndexOf(expected,i)>=0,store.slots[i].gameObject.activeInHierarchy,face+" / "+free.names[i]);
   }
   bench.campaign.progress.hook=bench.campaign.progress.wing=true;
   bench.campaign.progress.steel=false;
   bench.campaign.progress.steelHelmet=true;
   Category(FreeAssembly.Face.Top,0,FreeAssembly.SteelHelmet);
   Category(FreeAssembly.Face.Right,FreeAssembly.Hook,FreeAssembly.RightArm);
   Category(FreeAssembly.Face.Bottom,3);
   Category(FreeAssembly.Face.Front);
   Category(FreeAssembly.Face.Back,FreeAssembly.Wing);
   Category(FreeAssembly.Face.Left,1);
   yield return null;
   ClickUI(store.slots[1].transform);
   var original=free.positions[1];Assert.IsTrue(free.Transfer(FreeAssembly.Face.Right));Assert.IsTrue(free.SetAxisValue(0,-.1f));
   free.transform.rotation=Quaternion.LookRotation((free.transform.position-bench.view.transform.position).normalized,Vector3.up);
   Physics.SyncTransforms();
   Vector2 Arm()=>bench.view.WorldToScreenPoint(free.parts[1].transform.position);
   free.PointerDown(Arm());free.PointerUp(Arm(),false);Assert.IsTrue(free.equipped[1]);
   Category(FreeAssembly.Face.Back,FreeAssembly.Wing);
   var drop=Center((RectTransform)store.slots[FreeAssembly.Wing].transform);
   free.PointerDown(Arm());yield return new WaitForSecondsRealtime(.26f);
   Assert.IsTrue(free.HoldingPart);
   free.PointerMove(drop,true);free.PointerUp(drop,true);
   Assert.IsFalse(free.equipped[1]);Assert.IsFalse(free.HasSelection);Assert.IsFalse(free.HasArm);
   Assert.IsTrue(store.slots[1].gameObject.activeInHierarchy,"A remounted arm returns to its default category");
   yield return null;
   ClickUI(store.slots[1].transform);Assert.AreEqual(original,free.positions[1]);Assert.AreEqual(Quaternion.identity,free.rotations[1]);
   Assert.IsTrue(free.Transfer(FreeAssembly.Face.Right));
   var header=GameObject.Find("部件仓库").transform;ClickUI(header);Assert.IsFalse(store.panel.gameObject.activeSelf);
   drop=Center((RectTransform)header);free.PointerDown(Arm());free.PointerMove(drop,true);free.PointerUp(drop,true);
   Assert.IsFalse(free.equipped[1]);Assert.IsTrue(store.slots[1].gameObject.activeInHierarchy);
  }
 }
}
