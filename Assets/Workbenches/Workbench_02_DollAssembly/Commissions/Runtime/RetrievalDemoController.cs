using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Dollwright.RetrievalDemo {
 public sealed class RetrievalDemoController:MonoBehaviour {
  public enum Mode{Workbench,Assembly,Trial}
  public Camera view;public Collider tableTarget;public Transform assemblyAnchor;public Material ivory,teal,gold,ink;
  public Mode State{get;private set;} public DollAssembly Recipe{get;private set;}=DollAssembly.Default;
  public RetrievalDoll Doll{get;private set;} public FreeAssembly Free{get;private set;}
  public bool Ready{get;private set;} public bool layoutSaved;
  Vector3 homePos;Quaternion homeRot,assemblyRotation=WorkbenchProjection.ProjectionFrame;float homeFov;Color homeBg;int homeMask;CameraClearFlags homeClear;
  readonly List<GameObject> pages=new List<GameObject>();Font font;Text status,mountTitle;GameObject mountPanel;
  readonly InputField[] coordinate=new InputField[2];readonly Text[] axisLabels=new Text[2];int editFrame=-1;
  RectTransform leftColumn,canvasBounds;
  readonly Text[] requirementChecks=new Text[3];readonly GameObject[] requirementStrikes=new GameObject[3];
  Color dark=new Color(.08f,.075f,.06f,.8f),paper=new Color(.84f,.81f,.73f);
  public WorkshopCampaign campaign;
  public void BeginTrial(){Free.CancelGesture();State=Mode.Trial;Show(-1);projection.SetVisible(false);Doll.gameObject.SetActive(false);view.enabled=false;}
  public void EndTrial(){view.enabled=true;ReturnHome();}
  public WorkbenchProjection projection;public PartWarehouse warehouse;
  void Start(){Application.runInBackground=true;homePos=view.transform.position;homeRot=view.transform.rotation;homeFov=view.fieldOfView;homeBg=view.backgroundColor;homeMask=view.cullingMask&~(1<<28);view.cullingMask=homeMask;homeClear=view.clearFlags;font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Arial"},22);
   State=Mode.Assembly;var g=new GameObject("Commission_Doll");g.layer=29;Doll=g.AddComponent<RetrievalDoll>();Doll.ivory=ivory;Doll.teal=teal;Doll.brass=gold;Doll.ink=ink;
   Free=g.AddComponent<FreeAssembly>();Free.Initialize(this,Doll);campaign=gameObject.AddComponent<WorkshopCampaign>();campaign.Initialize(this,font);MakeUI();projection=gameObject.AddComponent<WorkbenchProjection>();projection.Initialize(this);ReturnHome();Ready=true;campaign.RestoreDoll();WindmillCommission.Restore(this);
  }
  void Update(){if(!Ready)return;
   if((State==Mode.Workbench||State==Mode.Assembly) && Input.GetMouseButtonDown(0) && !(EventSystem.current&&EventSystem.current.IsPointerOverGameObject()) && campaign.ClickPaper(Input.mousePosition))return;
   if(State==Mode.Workbench){if(Input.GetKeyDown(KeyCode.Return))OpenAssembly();if(Input.GetMouseButtonDown(0)&&!(EventSystem.current&&EventSystem.current.IsPointerOverGameObject())&&tableTarget.Raycast(view.ScreenPointToRay(Input.mousePosition),out _,30))OpenAssembly();}
   else if(State==Mode.Assembly){bool typing=coordinate[0].isFocused||coordinate[1].isFocused||Time.frameCount==editFrame;Free.Tick();if(!typing && Input.GetKeyDown(KeyCode.Delete)&&Free.selected>=0&&Free.selected<Free.Slots)Free.Toggle(Free.selected);if(!typing && Input.GetKeyDown(KeyCode.Escape)){Free.CancelGesture();ReturnHome();}
    RefreshRequirements();
    status.text=Free.selected>=0&&Free.selected<Free.Slots&&!Free.connected[Free.selected]?Free.reasons[Free.selected]:Free.Notice;SyncMountPanel();

   }
  }
  void LateUpdate(){if(!Ready)return;
   if(State==Mode.Assembly){
    var layout=(RectTransform)leftColumn.parent;
    float margin=26f+(layout.rect.width-canvasBounds.rect.width)*.5f;
    leftColumn.anchoredPosition=new Vector2(margin,0);
   }
  }
  public void OpenAssembly(){Free.CancelGesture();assemblyAnchor.position=WorkbenchProjection.AssemblyCenter;State=Mode.Assembly;Doll.gameObject.SetActive(true);Doll.transform.SetParent(assemblyAnchor,false);Doll.transform.localPosition=Vector3.zero;Doll.transform.localScale=Vector3.one*.32f;Doll.transform.rotation=assemblyRotation;Doll.Rebuild(Recipe);view.backgroundColor=homeBg;SetAssemblyView(false);Show(1);projection.SetVisible(true);RefreshRequirements();}
  public void SetAssemblyView(bool top){view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.055f,.065f,.055f);view.cullingMask=homeMask;view.transform.position=new Vector3(-.55f,1.8f,-3.3f);view.transform.LookAt(new Vector3(.25f,1.55f,.15f));view.fieldOfView=35;}
  public void ReturnHome(){Free.CancelGesture();State=Mode.Workbench;Doll.gameObject.SetActive(false);if(projection)projection.SetVisible(false);view.transform.SetPositionAndRotation(homePos,homeRot);view.fieldOfView=homeFov;view.backgroundColor=homeBg;view.cullingMask=homeMask;view.clearFlags=homeClear;Show(0);}
  void MakeUI(){var go=new GameObject("Scan_Commission_UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var ca=go.GetComponent<Canvas>();ca.renderMode=RenderMode.ScreenSpaceOverlay;ca.sortingOrder=30;var sc=go.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1440,900);sc.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
   var frame=new GameObject("Layout",typeof(RectTransform));frame.transform.SetParent(go.transform,false);var fr=(RectTransform)frame.transform;fr.anchorMin=fr.anchorMax=fr.pivot=new Vector2(.5f,.5f);fr.sizeDelta=new Vector2(1440,900);
   if(!EventSystem.current)new GameObject("Input",typeof(EventSystem),typeof(StandaloneInputModule));
   for(int i=0;i<2;i++){var p=new GameObject(((Mode)i).ToString(),typeof(RectTransform));p.transform.SetParent(frame.transform,false);var rt=(RectTransform)p.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;pages.Add(p);}
   Button(pages[0].transform,"开始组装 →",1230,795,170,40,OpenAssembly);
   var a=pages[1].transform;
   leftColumn=new GameObject("Workbench_Left_Column",typeof(RectTransform)).GetComponent<RectTransform>();
   leftColumn.SetParent(a,false);
   leftColumn.anchorMin=leftColumn.anchorMax=leftColumn.pivot=new Vector2(0,1);
   canvasBounds=ca.GetComponent<RectTransform>();
   
   warehouse=gameObject.AddComponent<PartWarehouse>();
   var warehouseButton=Button(leftColumn,"部件仓库",0,189,220,32,warehouse.Toggle);
   warehouse.Initialize(this,leftColumn,font,warehouseButton);
   MakeRequirements(a);
   BuildMountPanel(a);
   Button(a,"视角复位",600,790,120,36,()=>Doll.transform.rotation=WorkbenchProjection.ProjectionFrame);
   Button(a,"返回",1300,30,100,36,ReturnHome);
   // Keep overlay text legible as the window brightens behind the assembly camera.
   foreach(var page in new[]{pages[0],pages[1]}){
    foreach(var label in page.GetComponentsInChildren<Text>(true)){
     var shadow=label.gameObject.AddComponent<Shadow>();
     shadow.effectColor=new Color(.09f,.065f,.04f,.85f);
     shadow.effectDistance=new Vector2(1.15f,-1.4f);
    }
   }
   status=Label(frame.transform,"",435,835,700,30,14);
  }
  void BuildMountPanel(Transform parent){
   mountPanel=Box(parent,"Mount coordinates",1164,473,246,184,new Color(.10f,.09f,.08f,.38f));var p=mountPanel.transform;
   mountPanel.GetComponent<Image>().raycastTarget=true;
   mountTitle=Label(p,"",9,3,229,34,17);
   for(int row=0;row<2;row++){
    int index=row;float y=42+row*42;
    axisLabels[row]=Label(p,"",9,y,68,32,15);
    Button(p,"−",77,y,32,32,()=>{if(Free.HasSelection)Free.SetAxisValue(index,Free.AxisValue(index)-.01f);});
    var box=Box(p,"Coordinate_"+row,112,y,72,32,new Color(.15f,.14f,.12f,.9f));box.GetComponent<Image>().raycastTarget=true;
    var field=coordinate[row]=box.AddComponent<InputField>();field.targetGraphic=box.GetComponent<Image>();
    field.textComponent=Label(box.transform,"",2,0,68,32,16);field.textComponent.alignment=TextAnchor.MiddleCenter;field.contentType=InputField.ContentType.DecimalNumber;field.characterLimit=9;
    field.onEndEdit.AddListener(raw=>{editFrame=Time.frameCount;if(Free.HasSelection && !field.wasCanceled && float.TryParse(raw.Replace(',','.'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var val))Free.SetAxisValue(index,val);});
    Button(p,"+",189,y,35,32,()=>{if(Free.HasSelection)Free.SetAxisValue(index,Free.AxisValue(index)+.01f);});
   }
   Button(p,"放回仓库",10,131,112,34,()=>{if(Free.HasSelection)Free.ReturnPart(Free.selected);});
   mountPanel.SetActive(false);
  }
  void SyncMountPanel(){
   mountPanel.SetActive(Free.HasSelection);if(!Free.HasSelection)return;
   mountTitle.text=Free.names[Free.selected]+"  ·  "+FreeAssembly.NameOf(Free.FaceOf(Free.selected));
   for(int i=0;i<2;i++){axisLabels[i].text=Free.AxisName(i);if(!coordinate[i].isFocused)coordinate[i].SetTextWithoutNotify(Free.AxisValue(i).ToString("0.000",System.Globalization.CultureInfo.InvariantCulture));}
  }
  void MakeRequirements(Transform parent){string[] titles={"一个头部","至少一条手臂","一种前进方式"};for(int i=0;i<3;i++){
   float y=175+i*35;requirementChecks[i]=Label(parent,"",1200,y,25,30,16);requirementChecks[i].name="Requirement_Check_"+i;
   var label=Label(parent,titles[i],1230,y,180,30,16);label.name="AssemblyRequirement_"+i;
   requirementStrikes[i]=Box(label.transform,"Completed_Strike",0,15,label.preferredWidth,1,paper);requirementStrikes[i].SetActive(false);
  }}
  void RefreshRequirements(){bool head=Free.HasHead,arm=Free.HasArm,move=Free.HasDrive;
   SetRequirement(0,head);SetRequirement(1,arm);SetRequirement(2,move);
  }
  void SetRequirement(int i,bool done){requirementChecks[i].text=done?"✓":"";requirementStrikes[i].SetActive(done);}
  GameObject Box(Transform p,string name,float x,float y,float w,float h,Color c){var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(p,false);var rt=(RectTransform)g.transform;rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);g.GetComponent<Image>().color=c;g.GetComponent<Image>().raycastTarget=false;return g;}
  Text Label(Transform p,string s,float x,float y,float w,float h,int size){var g=Box(p,"Text",x,y,w,h,Color.clear);DestroyImmediate(g.GetComponent<Image>());var t=g.AddComponent<Text>();t.font=font;t.text=s;t.color=paper;t.fontSize=size;t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;return t;}
  Button Button(Transform p,string s,float x,float y,float w,float h,Action action){var g=Box(p,s,x,y,w,h,Color.clear);g.GetComponent<Image>().raycastTarget=true;var b=g.AddComponent<Button>();b.onClick.AddListener(()=>action());var label=Label(g.transform,s,0,0,w,h,16);b.targetGraphic=label;var colors=b.colors;colors.highlightedColor=new Color(1,.93f,.76f);colors.pressedColor=new Color(.72f,.65f,.51f);colors.disabledColor=new Color(.5f,.5f,.5f,.5f);b.colors=colors;return b;}
  void Show(int i){for(int j=0;j<pages.Count;j++)pages[j].SetActive(i==j);if(status)status.text="";}
  void OnDestroy(){if(Doll)Destroy(Doll.gameObject);}
 }
}
