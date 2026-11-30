using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
namespace Dollwright.RetrievalDemo {
 // Fixed-scale parallel projection onto the actual workbench picture. No pass/fail assistance.
 public class WorkbenchProjection:MonoBehaviour {
  public static readonly Vector3 AssemblyCenter=new Vector3(.05f,1.55f,-.55f),PaperCenter=new Vector3(.85f,1.65f,.15f);
  public static Quaternion ProjectionFrame=>Quaternion.LookRotation((PaperCenter-AssemblyCenter).normalized,Vector3.up);
  GameObject focusRoot;
  Transform shade, bulb;
  Quaternion restShade, restBulb;
  Vector3 restDirection, bulbOffset;
  Light focusLight, idlePool;
  Material beamMaterial;
  Mesh beamMesh;
  Light[] environmentLights;
  float[] lightLevels;
  Color sky,equator,ground;
  float reflection, lift;
  bool focused;
  const float ShadeDepth = .176f, StartRadius = .125f, EndRadius = .34f;
  RetrievalDemoController c;
  public void Initialize(RetrievalDemoController owner){c=owner;CreateFocusLight();}
  void CreateFocusLight(){var env=GameObject.Find("Lighting_Warm_Window_And_Lamp");environmentLights=env?env.GetComponentsInChildren<Light>(true):new Light[0];lightLevels=new float[environmentLights.Length];for(int i=0;i<lightLevels.Length;i++)lightLevels[i]=environmentLights[i].intensity;
   sky=RenderSettings.ambientSkyColor;equator=RenderSettings.ambientEquatorColor;ground=RenderSettings.ambientGroundColor;reflection=RenderSettings.reflectionIntensity;
   shade=GameObject.Find("Lamp_Bell_Shade").transform;
   bulb=GameObject.Find("Lamp_Bulb").transform;
   idlePool=GameObject.Find("Lamp_Warm_Pool").GetComponent<Light>();
   restShade=shade.rotation;
   restBulb=bulb.rotation;
   restDirection=-shade.forward;
   bulbOffset=bulb.position-shade.position;
   focusRoot=new GameObject("Assembly_Projection_Light");
   focusRoot.transform.SetParent(transform);
   focusLight=focusRoot.AddComponent<Light>();
   focusLight.type=LightType.Spot;
   focusLight.color=new Color(1,.86f,.64f);
   focusLight.range=2.8f;
   focusLight.spotAngle= 66;
   focusLight.innerSpotAngle=52;
   focusLight.cullingMask=1 | (1<<29);
   focusLight.shadows=LightShadows.None;
   beamMaterial=new Material(Shader.Find("Dollwright/Workbench2/LampBeam"));
   beamMaterial.SetColor("_BeamColor",new Color(1,.82f,.55f));
   beamMaterial.SetVector("_BeamRadii",new Vector4(StartRadius,EndRadius,0,0));
   const int sides=20;
   var v=new List<Vector3>();var tris=new List<int>();
   for(int row=0;row<2;row++)for(int i=0;i<sides;i++){
    float angle=i*Mathf.PI*2/sides;
    float radius=row==0?StartRadius:EndRadius;
    v.Add(new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,row));
   }
   for(int i=0;i<sides;i++){int j=(i+1)%sides;tris.AddRange(new[]{i,j,sides+j,i,sides+j,sides+i});}v.Add(Vector3.zero);v.Add(Vector3.forward);for(int i=0;i<sides;i++){int j=(i+1)%sides;tris.AddRange(new[]{sides*2,j,i,sides*2+1,sides+i,sides+j});}
   beamMesh=new Mesh{name="Assembly_Light_Shaft"};beamMesh.SetVertices(v);beamMesh.SetTriangles(tris,0);beamMesh.RecalculateBounds();focusRoot.AddComponent<MeshFilter>().sharedMesh=beamMesh;var r=focusRoot.AddComponent<MeshRenderer>();r.sharedMaterial=beamMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;focusRoot.SetActive(false);
  }
  public void SetVisible(bool visible){
   focused=visible;
   ApplyLampPose();
  }

  void AdvanceLamp(float seconds){
   float nextLift=Mathf.MoveTowards(lift,focused?1f:0f,seconds/.58f);
   if(nextLift==lift)return;
   lift=nextLift;
   ApplyLampPose();
  }

  void ApplyLampPose(){
   float t=Mathf.SmoothStep(0,1,lift);
   Vector3 direction=Vector3.Slerp(restDirection,ProjectionFrame*Vector3.forward,t);
   Quaternion delta=Quaternion.FromToRotation(restDirection,direction);
   shade.rotation=delta*restShade;
   bulb.SetPositionAndRotation(shade.position+delta*bulbOffset,delta*restBulb);
   Vector3 mouth=shade.position+direction*ShadeDepth;
   float length=Vector3.Distance(mouth,PaperCenter);
   focusRoot.transform.SetPositionAndRotation(mouth,Quaternion.LookRotation(direction));
   focusRoot.transform.localScale=new Vector3(1,1,length);
   // Let the physical spotlight follow the shade. Dust in the beam appears as it settles.
   focusRoot.SetActive(focused || (lift>0 && c.State==RetrievalDemoController.Mode.Workbench));
   idlePool.transform.SetPositionAndRotation(mouth,focusRoot.transform.rotation);
   idlePool.enabled=c.State==RetrievalDemoController.Mode.Workbench || focused;
   idlePool.intensity=.68f*(1-t);
   idlePool.spotAngle=63;
   focusLight.intensity=Mathf.Lerp(.04f,1.48f,t);
   beamMaterial.SetFloat("_Density",.26f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,t)));
   beamMaterial.SetVector("_BeamOrigin",mouth);
   beamMaterial.SetVector("_BeamAxis",new Vector4(direction.x,direction.y,direction.z,length));
   for(int i=0;i<environmentLights.Length;i++)
    if(environmentLights[i] && environmentLights[i]!=idlePool)environmentLights[i].intensity=lightLevels[i]*Mathf.Lerp(1,.79f,t);
   float ambient=Mathf.Lerp(1,.84f,t);
   RenderSettings.ambientSkyColor=sky*ambient;
   RenderSettings.ambientEquatorColor=equator*ambient;
   RenderSettings.ambientGroundColor=ground*ambient;
   RenderSettings.reflectionIntensity=reflection*ambient;
  }
  void LateUpdate(){AdvanceLamp(Time.unscaledDeltaTime);}
  public void Refresh(){} // Kept for the archived retrieval editor tools.
  void OnDestroy(){if(c && focusRoot && shade && bulb && idlePool && focusLight && beamMaterial){lift=0;SetVisible(false);}if(focusRoot)Destroy(focusRoot);if(beamMaterial)Destroy(beamMaterial);if(beamMesh)Destroy(beamMesh);}
 }
}

