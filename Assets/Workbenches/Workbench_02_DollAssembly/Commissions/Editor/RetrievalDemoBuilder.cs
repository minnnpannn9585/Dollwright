using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Dollwright.RetrievalDemo.Editor
{
    public static class RetrievalDemoBuilder
    {
        public const string Root="Assets/Workbenches/Workbench_02_DollAssembly/Commissions";
        public const string ScenePath="Assets/Workbenches/Workbench_02_DollAssembly.unity";
        public const string Reports="Logs/RetrievalDemo";
        public const string Output=@"C:/Users/86135/Documents/Codex/2026-09-29/blender-stylized-low-poly-3d-reference/outputs/Warehouse_20261104";

        [MenuItem("Dollwright/Prototypes/Retrieval Demo/Save Workbench Layout")]
        public static void SaveWorkbenchLayout(){if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");var c=UnityEngine.Object.FindObjectOfType<RetrievalDemoController>();if(!c||c.gameObject.scene.path!=ScenePath)throw new InvalidOperationException("Open the retrieval test scene.");
         if(!c.layoutSaved){var model=GameObject.Find("Workbench_2_0_Art_Model");var children=model.GetComponentsInChildren<Transform>(true);var clue=children.First(t=>t.name=="Clue_Board");var shelf=children.First(t=>t.name=="Doll_Display_Cabinet");
          Bounds old=VisualBounds(clue),cabinet=VisualBounds(shelf);Undo.RecordObject(shelf,"Place display cabinet");shelf.position+=new Vector3(old.center.x-cabinet.center.x,old.min.y-cabinet.min.y,old.max.z-cabinet.max.z);PrefabUtility.RecordPrefabInstancePropertyModifications(shelf);
          Undo.RecordObject(clue,"Place projection board");clue.localScale*=1.12f/old.size.y;clue.rotation=WorkbenchProjection.ProjectionFrame*clue.rotation;clue.position+=WorkbenchProjection.PaperCenter+WorkbenchProjection.ProjectionFrame*Vector3.forward*.10f-VisualBounds(clue).center;PrefabUtility.RecordPrefabInstancePropertyModifications(clue);
          foreach(var r in clue.GetComponentsInChildren<Renderer>(true))if(r.name.StartsWith("Clue_Paper")||r.name.StartsWith("Clue_String")||r.name.StartsWith("Clue_Clip")){Undo.RecordObject(r,"Clear projection board");r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
          c.layoutSaved=true;EditorUtility.SetDirty(c);
         }
         var beam=GameObject.Find("Lamp_Beam_To_Crafting_Platform");if(beam){Undo.RecordObject(beam,"Remove idle beam");beam.SetActive(false);}
         var lamp=GameObject.Find("Lamp_Warm_Pool");if(lamp){Undo.RecordObject(lamp.GetComponent<Light>(),"Disable idle spotlight");lamp.GetComponent<Light>().enabled=false;}
         EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveScene(c.gameObject.scene);AssetDatabase.SaveAssets();
        }
        static Bounds VisualBounds(Transform t){var rs=t.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}

        [MenuItem("Dollwright/工作台 1 · 梦境探索",false,1)]
        public static void OpenDreamWorkbench()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/Workbenches/Workbench_01_DreamExploration.unity");
        }

        [MenuItem("Dollwright/工作台 2 · 人偶委托",false,2)]
        public static void Open()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(ScenePath);EditorApplication.ExecuteMenuItem("Window/General/Game");
        }
    }
}


