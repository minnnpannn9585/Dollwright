using System.Collections.Generic;
using UnityEngine;

namespace Dollwright.RetrievalDemo
{
    public sealed partial class CampaignStage
    {
        const string PaperAssets = "Workshop01Paper/";

        sealed class PaperBelt
        {
            public Surface surface;
            public Transform root, rail, leftGear, rightGear;
            public Transform[] links;
            public float gearScale;
        }

        readonly List<Transform> plateBases = new List<Transform>();
        Transform exitFrame, exitLeaf;
        Transform workshopArt, workshopBackdrop;
        float backdropAspect;
        readonly List<PaperBelt> paperBelts = new List<PaperBelt>();
        Transform[] buttonCaps;
        Vector3[] buttonRestPositions;

        void BuildWorkshopArt()
        {
            var blocks = new[] {
                Resources.Load<GameObject>(PaperAssets+"Paper_Block_A"),
                Resources.Load<GameObject>(PaperAssets+"Paper_Block_B"),
                Resources.Load<GameObject>(PaperAssets+"Paper_Block_C"),
            };
            var link = Resources.Load<GameObject>(PaperAssets+"Chain_Link");
            var rail = Resources.Load<GameObject>(PaperAssets+"Chain_Rail_1m");
            var cog = Resources.Load<GameObject>(PaperAssets+"Gear_Cog");
            var exit = Resources.Load<GameObject>(PaperAssets+"Workshop_Exit");
            var button = Resources.Load<GameObject>(PaperAssets+"Weight_Button");
            var background = Resources.Load<Texture2D>(PaperAssets+"Workshop01_Background");
            var albedo = Resources.Load<Texture2D>(PaperAssets+"Textures/Paper_Albedo");
            var normal = Resources.Load<Texture2D>(PaperAssets+"Textures/Paper_Normal");
            var paperShader = Resources.Load<Shader>(PaperAssets+"WorkshopPaper");
            var backdropShader = Shader.Find("Universal Render Pipeline/Unlit");
            if(!blocks[0] || !blocks[1] || !blocks[2] || !link || !rail || !cog || !exit ||
               !button || !background || !albedo || !normal || !paperShader || !backdropShader)
                return;

            var paper = new Material(paperShader) { name = "Workshop Paper" };
            paper.SetTexture("_BaseMap", albedo);
            paper.SetTexture("_BumpMap", normal);
            materials.Add(paper);
            var shadowPaper = new Material(paper) { name = "Workshop Paper - Lower Course" };
            shadowPaper.SetColor("_Tint", new Color(.83f,.81f,.77f));
            materials.Add(shadowPaper);
            var backdrop = new Material(backdropShader) { name = "Workshop Backdrop" };
            backdrop.SetTexture("_BaseMap", background);
            backdrop.SetColor("_BaseColor", new Color(.89f,.89f,.88f));
            materials.Add(backdrop);
            backdropAspect = (float)background.width/background.height;

            workshopArt=ArtGroup("Workshop01 Paper Art", transform);
            workshopBackdrop=Shape("2D workshop background", Vector3.zero, Vector3.one,
                                   backdrop, PrimitiveType.Quad, workshopArt);
            foreach(var surface in surfaces)
            {
                if(surface.belt==0)
                    DressFloor(surface, blocks, paper, shadowPaper);
                else
                    DressBelt(surface, link, rail, cog, paper);
                surface.mesh.GetComponent<Renderer>().enabled=false;
                if(surface.teeth!=null)
                    foreach(var tooth in surface.teeth)tooth.GetComponent<Renderer>().enabled=false;
            }

            buttonCaps=new Transform[switches.Count];
            buttonRestPositions=new Vector3[switches.Count];
            for(int i=0;i<switches.Count;i++)
            {
                Vector2 point=switches[i];
                var model=PaperModel(button, workshopArt, paper);
                model.name="Paper pressure plate "+(i+1);
                model.localPosition=new Vector3(point.x,point.y,-.37f);
                model.localScale=new Vector3(1.04f,.73f,.94f);
                model.localRotation=Quaternion.Euler(-10,0,0);
                buttonCaps[i]=FindArtPart(model,"Plate_Cap_Pivot");
                if(buttonCaps[i])buttonRestPositions[i]=transform.InverseTransformPoint(buttonCaps[i].position);
                plateBases[i].GetComponent<Renderer>().enabled=false;
                caps[i].GetComponent<Renderer>().enabled=false;
            }
            var door=PaperModel(exit, workshopArt, paper);
            door.name="Paper exit door";
            door.localPosition=new Vector3(finish.x,finish.y,.39f);
            door.localScale=new Vector3(.87f,.93f,1);
            door.localRotation=Quaternion.Euler(0,-8,0);
            exitFrame.GetComponent<Renderer>().enabled=false;
            exitLeaf.GetComponent<Renderer>().enabled=false;
        }

        void DressFloor(Surface surface, GameObject[] blocks, Material paper, Material shadowPaper)
        {
            float width=surface.b.x-surface.a.x;
            int count=Mathf.Max(1,Mathf.RoundToInt(width/.79f));
            float tileWidth=width/count;
            var floor=ArtGroup("Cardstock platform",workshopArt);
            for(int row=0;row<3;row++)
                for(int i=0;i<count;i++)
                {
                    int pattern=(i*3+row*2)%11;
                    int variant=pattern==5 || pattern==9?2:pattern%2;
                    var tile=PaperModel(blocks[variant],floor,row==0?paper:shadowPaper);
                    tile.localPosition=new Vector3(surface.a.x+(i+.5f)*tileWidth,surface.a.y-row*.67f,.015f);
                    tile.localScale=new Vector3(tileWidth,.67f,1.05f);
                }
        }

        void DressBelt(Surface surface, GameObject link, GameObject rail, GameObject cog, Material paper)
        {
            var root=ArtGroup("Paper conveyor",workshopArt);
            var belt=new PaperBelt {surface=surface,root=root};
            belt.rail=PaperModel(rail,root,paper);
            belt.leftGear=PaperModel(cog,root,paper);
            belt.rightGear=PaperModel(cog,root,paper);
            float length=Mathf.Max(Vector2.Distance(surface.a,surface.off),Vector2.Distance(surface.a,surface.on));
            belt.gearScale=Mathf.Min(.85f,length*1.03f);
            belt.links=new Transform[Mathf.Max(3,Mathf.RoundToInt(length/.26f))];
            for(int i=0;i<belt.links.Length;i++)belt.links[i]=PaperModel(link,root,paper);
            paperBelts.Add(belt);
        }

        void SyncWorkshopArt()
        {
            foreach(var belt in paperBelts)
            {
                var surface=belt.surface;
                Vector2 first=surface.a, last=surface.b;
                if(first.x>last.x)(first,last)=(last,first);
                Vector2 delta=last-first;
                float length=delta.magnitude;
                belt.root.localPosition=new Vector3(first.x,first.y,-.17f);
                belt.root.localRotation=Quaternion.AngleAxis(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,Vector3.forward);
                belt.rail.localScale=new Vector3(length,.85f,1);
                float pitch=length/belt.links.Length;
                float distance=now.time*Belt(surface);
                for(int i=0;i<belt.links.Length;i++)
                {
                    var tread=belt.links[i];
                    float center=Mathf.Repeat((i+.5f)*pitch+distance,length);
                    // Fold the links off the running surface as they enter either end roller.
                    float end=Mathf.Clamp01(Mathf.Min(center,length-center)/(pitch*.54f));
                    tread.localPosition=new Vector3(center,-.063f*(1-end),0);
                    tread.localRotation=Quaternion.AngleAxis((center<length*.5f?1:-1)*32f*(1-end),Vector3.forward);
                    tread.localScale=new Vector3(Mathf.Max(.03f,end)*pitch/.19f,.82f,1);
                }
                float inset=Mathf.Min(.19f,length*.21f);
                float gearHeight=-.267f*belt.gearScale;
                belt.leftGear.localPosition=new Vector3(inset,gearHeight,-.304f);
                belt.rightGear.localPosition=new Vector3(length-inset,gearHeight,-.304f);
                var spin=Quaternion.AngleAxis(-distance/(.23f*belt.gearScale)*Mathf.Rad2Deg,Vector3.forward);
                belt.leftGear.localRotation=spin;
                belt.rightGear.localRotation=spin;
                belt.leftGear.localScale=belt.rightGear.localScale=Vector3.one*belt.gearScale;
            }
            for(int i=0;i<buttonCaps.Length;i++)
                if(buttonCaps[i])
                    buttonCaps[i].position=transform.TransformPoint(buttonRestPositions[i]-
                                                                    Vector3.up*(pressed[i]?.075f:0));

            float viewHeight=cameraView.orthographicSize*2;
            float viewWidth=viewHeight*cameraView.aspect;
            float height=Mathf.Max(viewHeight,viewWidth/backdropAspect)*1.15f;
            float width=height*backdropAspect;
            var cameraCenter=cameraView.transform.localPosition;
            float x=Mathf.Clamp((6-cameraCenter.x)*.12f,-(width-viewWidth)*.5f,(width-viewWidth)*.5f);
            float y=Mathf.Clamp((2-cameraCenter.y)*.14f,-(height-viewHeight)*.5f,(height-viewHeight)*.5f);
            workshopBackdrop.localPosition=new Vector3(cameraCenter.x+x,cameraCenter.y+y,8);
            workshopBackdrop.localScale=new Vector3(width,height,1);
        }

        static Transform FindArtPart(Transform model,string name)
        {
            foreach(var part in model.GetComponentsInChildren<Transform>())
                if(part.name==name)return part;
            return null;
        }

        static Transform ArtGroup(string name, Transform parent)
        {
            var root=new GameObject(name).transform;
            root.gameObject.layer=Layer;
            root.SetParent(parent,false);
            return root;
        }

        static Transform PaperModel(GameObject source, Transform parent, Material material)
        {
            var pivot=ArtGroup(source.name,parent);
            var model=Instantiate(source,pivot,false).transform;
            // Blender FBX imports face +Z. Keep the axis correction below the animation pivot.
            model.localRotation=Quaternion.AngleAxis(180,Vector3.up)*model.localRotation;
            foreach(var node in model.GetComponentsInChildren<Transform>(true))node.gameObject.layer=Layer;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=material;
            foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            return pivot;
        }
    }
}
