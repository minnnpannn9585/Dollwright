using System;using System.IO;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEngine.EventSystems;
namespace Dollwright.RetrievalDemo.Editor {
 [InitializeOnLoad]public static class RetrievalDemoBridge {
  [Serializable]class Request{public string id,command,file;}
  static double next;static string pending;static int frames;
  static RetrievalDemoBridge(){EditorApplication.update+=Poll;}
  static void Poll(){if(pending!=null&&++frames>30){ScreenCapture.CaptureScreenshot(RetrievalDemoBuilder.Output+"/"+pending);pending=null;}if(EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.3;string path=RetrievalDemoBuilder.Reports+"/request.json";if(!File.Exists(path))return;var r=JsonUtility.FromJson<Request>(File.ReadAllText(path));if(r.id==SessionState.GetString("RetrievalDemo.Request",""))return;SessionState.SetString("RetrievalDemo.Request",r.id);
   try{var c=UnityEngine.Object.FindObjectOfType<RetrievalDemoController>();switch(r.command){case "save_workbench":RetrievalDemoBuilder.SaveWorkbenchLayout();break;case "focus_test":FocusTest(c);break;case "home":c.ReturnHome();break;case "open":RetrievalDemoBuilder.Open();break;case "play":EditorApplication.isPlaying=true;break;case "stop":EditorApplication.isPlaying=false;break;case "assembly":c.OpenAssembly();break;case "requirements_test":RequirementsTest(c);break;case "unified_test":UnifiedTest(c);break;case "controls_test":ControlsTest(c);break;case "warehouse_test":TestWarehouse(c);break;case "capture":pending=Path.GetFileName(r.file);frames=0;EditorApplication.ExecuteMenuItem("Window/General/Game");break;default:throw new ArgumentException("Unknown workbench command: "+r.command);}
   File.WriteAllText(RetrievalDemoBuilder.Reports+"/state.json","{\"id\":\""+r.id+"\",\"result\":\"ok\"}");}catch(Exception e){File.WriteAllText(RetrievalDemoBuilder.Reports+"/state.json",JsonUtility.ToJson(new Failure{id=r.id,error=e.ToString()},true));Debug.LogException(e);}}
  [Serializable]class Failure{public string id,error;}
  static void Check(bool b,string s){if(!b)throw new Exception(s);}
  static void FocusTest(RetrievalDemoController c){Check(c.layoutSaved,"Layout was not saved in scene");c.ReturnHome();var board=GameObject.Find("Workbench_2_0_Art_Model").GetComponentsInChildren<Transform>(true);var positions=new Vector3[board.Length];for(int i=0;i<board.Length;i++)positions[i]=board[i].position;
   var light=c.GetComponent<WorkbenchProjection>().transform.Find("Assembly_Projection_Light");Check(light&&!light.gameObject.activeSelf,"Home projection light remains on");Color ambient=RenderSettings.ambientSkyColor;
   var shade=GameObject.Find("Lamp_Bell_Shade").transform;var rest=shade.rotation;
   c.OpenAssembly();c.projection.SendMessage("AdvanceLamp",.29f);
   Check(Quaternion.Angle(rest,shade.rotation)>10,"Shade did not lift");
   Check((light.position-(shade.position-shade.forward*.176f)).sqrMagnitude<.000001f,"Shaft detached from shade");
   c.projection.SendMessage("AdvanceLamp",1f);Check(light.gameObject.activeSelf,"Assembly light missing");Check(RenderSettings.ambientSkyColor.maxColorComponent<ambient.maxColorComponent,"Environment not dimmed");
   Vector3 axis=light.forward,toDoll=(c.Doll.transform.position-light.position).normalized,toPaper=(WorkbenchProjection.PaperCenter-light.position).normalized;Check(Vector3.Dot(axis,toDoll)>.999f&&Vector3.Dot(axis,toPaper)>.999f,"Light/doll/paper are not aligned");
   c.ReturnHome();c.projection.SendMessage("AdvanceLamp",1f);Check(Quaternion.Angle(rest,shade.rotation)<.01f,"Lamp did not return to rest");Check(!light.gameObject.activeSelf&&RenderSettings.ambientSkyColor==ambient,"Lighting not restored");for(int i=0;i<board.Length;i++)Check(Vector3.Distance(board[i].position,positions[i])<.0001f,"Runtime rearranged furniture");
   File.WriteAllText(RetrievalDemoBuilder.Output+"/focus-verification.txt","PASS persistent layout; no runtime furniture moves; focus beam only in assembly; source/doll/paper aligned; environment restored on exit.\n");}
  static void RequirementsTest(RetrievalDemoController c){c.OpenAssembly();var f=c.Free;f.ResetParts();
   Check(!f.Complete,"Empty doll passed");f.Equip(0);f.Equip(1);Check(!f.Complete,"Missing drive");
   f.Equip(3);Check(f.Complete && f.HasDrive,"Paired legs should complete assembly");
   f.ReturnPart(3);Check(!f.Complete,"Removing the paired legs must remove the drive");}
  static void UnifiedTest(RetrievalDemoController c){c.OpenAssembly();Check(Mathf.Abs(Vector3.Dot(c.view.transform.forward,Vector3.up))<.2f,"Wrong camera angle");ControlsTest(c);}
  static void ControlsTest(RetrievalDemoController c){c.OpenAssembly();var f=c.Free;f.ResetParts();
   Check(f.Equip(FreeAssembly.RightArm),"Default right shoulder");var first=f.positions[FreeAssembly.RightArm];
   Check(f.Equip(1) && f.Transfer(FreeAssembly.Face.Right),"Second arm on right");
   Check(f.positions[FreeAssembly.RightArm]==first && f.connected[1],"Transfer disturbed another piece");
   Check(!f.Transfer(FreeAssembly.Face.Back) && f.Transfer(FreeAssembly.Face.Left) && f.SetAxisValue(0,.08f),"Arm side restriction or trim failed");
  }
  static void TestWarehouse(RetrievalDemoController c){c.OpenAssembly();c.Free.ResetParts();var f=c.Free;
   var evt=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
   c.warehouse.slots[0].OnPointerClick(evt);Check(f.connected[0] && !f.dragging,"Click should equip directly");
   f.ReturnPart(0);Check(!f.equipped[0],"Return failed");
  }
 }
}

