using System.Collections.Generic;
using UnityEngine;

public class OpenWorldAdventure : MonoBehaviour
{
    private Transform player, cameraRig;
    private CharacterController controller;
    private float yaw=0f, pitch=18f, verticalSpeed=0f, stamina=100f;
    private int crystals=0, beacons=0;
    private bool finished=false;
    private Vector2 lookTouch, moveTouch, moveOrigin, lookOrigin;
    private int lookFinger=-1, moveFinger=-1;
    private readonly List<GameObject> worldObjects=new List<GameObject>();
    private readonly List<Transform> crystalsInWorld=new List<Transform>();
    private readonly List<Transform> beaconsInWorld=new List<Transform>();
    private Material grass, darkGrass, stone, wood, gold, water, accent, leaf, skin, cloth;
    private GUIStyle titleStyle, hudStyle, buttonStyle, smallStyle;
    private float dayClock=0f, messageTimer=5f;
    private bool jumpRequested=false;
    private string message="Explore the island. Find the ancient beacons.";

    private void Start()
    {
        Application.targetFrameRate=60;
        QualitySettings.vSyncCount=0;
        QualitySettings.shadowDistance=55f;
        QualitySettings.antiAliasing=2;
        CreateMaterials();
        CreateWorld();
        CreatePlayer();
        CreateLighting();
        CreateCamera();
    }

    private Material MakeMat(Color c, float metallic=0f, float smooth=0.25f)
    {
        Shader s=Shader.Find("Standard");
        Material m=new Material(s);
        m.color=c; m.SetFloat("_Metallic",metallic); m.SetFloat("_Glossiness",smooth);
        return m;
    }

    private void CreateMaterials()
    {
        grass=MakeMat(new Color(.28f,.62f,.31f));
        darkGrass=MakeMat(new Color(.13f,.38f,.23f));
        stone=MakeMat(new Color(.43f,.48f,.53f));
        wood=MakeMat(new Color(.42f,.24f,.13f));
        gold=MakeMat(new Color(1f,.68f,.12f),.55f,.75f);
        water=MakeMat(new Color(.08f,.48f,.68f),.25f,.8f);
        accent=MakeMat(new Color(.18f,.78f,.9f),.25f,.6f);
        leaf=MakeMat(new Color(.12f,.48f,.27f));
        skin=MakeMat(new Color(.83f,.57f,.38f));
        cloth=MakeMat(new Color(.18f,.28f,.72f));
    }

    private GameObject Cube(string n, Vector3 p, Vector3 scale, Material mat, Transform parent=null)
    {
        GameObject g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=n; g.transform.position=p; g.transform.localScale=scale;
        if(parent) g.transform.SetParent(parent,true);
        g.GetComponent<Renderer>().material=mat;
        return g;
    }
    private GameObject Sphere(string n, Vector3 p, Vector3 scale, Material mat, Transform parent=null)
    {
        GameObject g=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name=n; g.transform.position=p; g.transform.localScale=scale;
        if(parent) g.transform.SetParent(parent,true);
        g.GetComponent<Renderer>().material=mat;
        return g;
    }
    private void CreateWorld()
    {
        GameObject ocean=GameObject.CreatePrimitive(PrimitiveType.Plane);
        ocean.name="Endless turquoise ocean"; ocean.transform.position=new Vector3(0,-3.8f,0);
        ocean.transform.localScale=new Vector3(16,1,16); ocean.GetComponent<Renderer>().material=water;
        Destroy(ocean.GetComponent<Collider>());

        int resolution=72; float size=150f;
        Vector3[] v=new Vector3[(resolution+1)*(resolution+1)];
        int[] triangles=new int[resolution*resolution*6];
        for(int z=0;z<=resolution;z++) for(int x=0;x<=resolution;x++)
        {
            float wx=((float)x/resolution-.5f)*size;
            float wz=((float)z/resolution-.5f)*size;
            float radius=Mathf.Sqrt(wx*wx+wz*wz);
            float edge=Mathf.Clamp01(1f-radius/76f);
            float h=-2.5f+Mathf.Pow(edge,1.5f)*7f;
            h+=Mathf.Sin(wx*.11f)*.7f+Mathf.Cos(wz*.13f)*.55f+Mathf.PerlinNoise((wx+100)*.035f,(wz+100)*.035f)*1.8f;
            v[z*(resolution+1)+x]=new Vector3(wx,h,wz);
        }
        int t=0;
        for(int z=0;z<resolution;z++) for(int x=0;x<resolution;x++)
        {
            int a=z*(resolution+1)+x,b=a+1,c=a+resolution+1,d=c+1;
            triangles[t++]=a;triangles[t++]=c;triangles[t++]=b;
            triangles[t++]=b;triangles[t++]=c;triangles[t++]=d;
        }
        Mesh mesh=new Mesh(); mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices=v;mesh.triangles=triangles;mesh.RecalculateNormals();
        GameObject island=new GameObject("Verdant Isle - sculpted terrain");
        island.transform.position=Vector3.zero;
        MeshFilter mf=island.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
        MeshRenderer mr=island.AddComponent<MeshRenderer>();mr.material=grass;
        MeshCollider mc=island.AddComponent<MeshCollider>();mc.sharedMesh=mesh;

        // A winding exploration path and distinct landmarks.
        for(int i=0;i<34;i++)
        {
            float a=i*.43f; float r=13f+i*1.45f;
            Vector3 p=new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r);
            float y=TerrainHeight(p.x,p.z);
            GameObject path=Cube("Warm stone trail",new Vector3(p.x,y+.08f,p.z),new Vector3(3.4f,.16f,2.5f),stone);
            path.transform.rotation=Quaternion.Euler(0,a* Mathf.Rad2Deg,0);
            Destroy(path.GetComponent<Collider>());
        }
        // Low-poly trees in clustered groves.
        Random.InitState(741);
        for(int i=0;i<95;i++)
        {
            float a=Random.Range(0f,Mathf.PI*2f),r=Random.Range(23f,65f);
            Vector3 p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
            if(Mathf.Abs(p.x)<12&&Mathf.Abs(p.z)<12) continue;
            p.y=TerrainHeight(p.x,p.z);
            float h=Random.Range(2.6f,4.4f);
            GameObject trunk=Cube("Stylized tree trunk",p+Vector3.up*h*.35f,new Vector3(.48f,h*.7f,.48f),wood);
            GameObject crown=Sphere("Rounded canopy",p+Vector3.up*h,new Vector3(h*1.05f,h*1.05f,h*1.05f),leaf);
            Destroy(trunk.GetComponent<Collider>());Destroy(crown.GetComponent<Collider>());
        }
        // Rock formations and small ruins.
        for(int i=0;i<28;i++)
        {
            float a=i*2.399f,r=Random.Range(18f,68f);
            Vector3 p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
            p.y=TerrainHeight(p.x,p.z);
            GameObject rock=Sphere("Island boulder",p+Vector3.up*.65f,new Vector3(Random.Range(1.5f,3.5f),Random.Range(1f,2.4f),Random.Range(1.4f,3f)),stone);
            rock.transform.rotation=Random.rotation;Destroy(rock.GetComponent<Collider>());
        }
        BuildTemple(new Vector3(0,TerrainHeight(0,0),0));
        BuildBeacon(new Vector3(28,TerrainHeight(28,8),8),0);
        BuildBeacon(new Vector3(-34,TerrainHeight(-34,-18),-18),1);
        BuildBeacon(new Vector3(8,TerrainHeight(8,48),48),2);
        for(int i=0;i<18;i++)
        {
            float a=i*2.4f,r=Random.Range(9f,59f);
            Vector3 p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);p.y=TerrainHeight(p.x,p.z)+1.2f;
            GameObject c=Sphere("Floating sun crystal",p,Vector3.one*.72f,gold);
            c.transform.localScale=new Vector3(.65f,1.05f,.65f);
            c.GetComponent<Collider>().isTrigger=true;
            c.AddComponent<AdventureCollectible>().Init(this,false);
            crystalsInWorld.Add(c.transform);
        }
    }
    private float TerrainHeight(float x,float z)
    {
        float radius=Mathf.Sqrt(x*x+z*z),edge=Mathf.Clamp01(1f-radius/76f);
        return -2.5f+Mathf.Pow(edge,1.5f)*7f+Mathf.Sin(x*.11f)*.7f+Mathf.Cos(z*.13f)*.55f+Mathf.PerlinNoise((x+100)*.035f,(z+100)*.035f)*1.8f;
    }
    private void BuildTemple(Vector3 p)
    {
        Cube("Ancient temple platform",p+Vector3.up*.25f,new Vector3(13,.5f,13),stone);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4f;
            Vector3 q=p+new Vector3(Mathf.Cos(a)*5.2f,2f,Mathf.Sin(a)*5.2f);
            Cube("Temple pillar",q,new Vector3(1.1f,4f,1.1f),gold);
        }
        Cube("Temple lintel",p+Vector3.up*4.2f,new Vector3(12,.65f,1.2f),stone);
        Sphere("Temple heart",p+Vector3.up*3f,Vector3.one*1.5f,accent);
    }
    private void BuildBeacon(Vector3 p,int id)
    {
        Cube("Beacon plinth",p+Vector3.up*.6f,new Vector3(2.4f,1.2f,2.4f),stone);
        GameObject core=Sphere("Ancient beacon "+id,p+Vector3.up*2.4f,new Vector3(1.1f,2f,1.1f),accent);
        core.GetComponent<Collider>().isTrigger=true;
        core.AddComponent<AdventureCollectible>().Init(this,true);
        beaconsInWorld.Add(core.transform);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI/2f;
            Sphere("Beacon orbit light",p+new Vector3(Mathf.Cos(a)*2.1f,2.3f,Mathf.Sin(a)*2.1f),Vector3.one*.35f,gold);
        }
    }
    private void CreatePlayer()
    {
        GameObject hero=new GameObject("Explorer");
        hero.transform.position=new Vector3(0,TerrainHeight(0,-8)+1.2f,-8);
        controller=hero.AddComponent<CharacterController>();
        controller.height=1.8f;controller.radius=.42f;controller.center=new Vector3(0,.9f,0);
        player=hero.transform;
        GameObject body=Cube("Explorer body",player.position+Vector3.up*1.15f,new Vector3(.72f,.95f,.42f),cloth,player);
        body.transform.localPosition=new Vector3(0,1.05f,0);Destroy(body.GetComponent<Collider>());
        GameObject head=Sphere("Explorer head",player.position+Vector3.up*1.85f,new Vector3(.55f,.58f,.52f),skin,player);
        head.transform.localPosition=new Vector3(0,1.83f,0);Destroy(head.GetComponent<Collider>());
        GameObject pack=Cube("Explorer backpack",player.position+new Vector3(0,1.2f,-.32f),new Vector3(.52f,.7f,.24f),gold,player);
        pack.transform.localPosition=new Vector3(0,1.2f,-.34f);Destroy(pack.GetComponent<Collider>());
    }
    private void CreateLighting()
    {
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.58f,.66f,.74f);
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.55f,.75f,.83f);RenderSettings.fogDensity=.0035f;
        GameObject sun=new GameObject("Warm island sunlight");
        Light l=sun.AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.15f;l.color=new Color(1f,.91f,.75f);
        l.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(48,-32,0);
    }
    private void CreateCamera()
    {
        GameObject cam=new GameObject("Adventure camera");Camera c=cam.AddComponent<Camera>();
        c.fieldOfView=62;c.nearClipPlane=.1f;c.farClipPlane=220;c.allowHDR=false;c.allowMSAA=true;
        cam.AddComponent<AudioListener>();cameraRig=cam.transform;
    }
    private void Update()
    {
        if(player==null||finished)return;
        dayClock+=Time.deltaTime*.012f;
        messageTimer-=Time.deltaTime;
        HandleMovement();
        AnimateWorld();
        UpdateCamera();
    }
    private void HandleMovement()
    {
        float h=Input.GetAxis("Horizontal"),v=Input.GetAxis("Vertical");
        for(int i=0;i<Input.touchCount;i++)
        {
            Touch touch=Input.GetTouch(i);
            if(touch.phase==TouchPhase.Began)
            {
                if(touch.position.x<Screen.width*.48f){moveFinger=touch.fingerId;moveOrigin=touch.position;}
                else{lookFinger=touch.fingerId;lookOrigin=touch.position;}
            }
            if(touch.fingerId==moveFinger)
            {
                Vector2 delta=(touch.position-moveOrigin)/95f;
                moveTouch=Vector2.ClampMagnitude(delta,1f);
                if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled){moveFinger=-1;moveTouch=Vector2.zero;}
            }
            if(touch.fingerId==lookFinger)
            {
                Vector2 delta=touch.deltaPosition;
                yaw+=delta.x*.18f;pitch=Mathf.Clamp(pitch-delta.y*.12f,8f,48f);
                if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)lookFinger=-1;
            }
        }
        Vector2 mobile=moveFinger>=0?moveTouch:Vector2.zero;
        h=Mathf.Clamp(h+mobile.x,-1,1);v=Mathf.Clamp(v+mobile.y,-1,1);
        if(Input.GetMouseButton(1)){yaw+=Input.GetAxis("Mouse X")*3f;pitch-=Input.GetAxis("Mouse Y")*2f;}
        yaw+=Input.GetAxis("Mouse X")*0.15f;
        Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        Vector3 right=Quaternion.Euler(0,yaw,0)*Vector3.right;
        Vector3 move=forward*v+right*h;
        if(move.sqrMagnitude>1)move.Normalize();
        bool sprint=Input.GetKey(KeyCode.LeftShift)&&stamina>1;
        float speed=sprint?8.2f:5.2f;
        if(sprint&&move.sqrMagnitude>.1f)stamina=Mathf.Max(0,stamina-23f*Time.deltaTime);
        else stamina=Mathf.Min(100,stamina+15f*Time.deltaTime);
        if(controller.isGrounded)verticalSpeed=-1.5f;
        if(controller.isGrounded&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.JoystickButton0)||jumpRequested)){verticalSpeed=8f;jumpRequested=false;}
        verticalSpeed+=Physics.gravity.y*Time.deltaTime;
        controller.Move((move*speed+Vector3.up*verticalSpeed)*Time.deltaTime);
        if(move.sqrMagnitude>.02f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(move),Time.deltaTime*12f);
    }
    private void UpdateCamera()
    {
        Quaternion rot=Quaternion.Euler(pitch,yaw,0);
        Vector3 target=player.position+Vector3.up*1.45f;
        Vector3 desired=target+rot*new Vector3(0,1.1f,-6.5f);
        cameraRig.position=Vector3.Lerp(cameraRig.position,desired,Time.deltaTime*7f);
        cameraRig.LookAt(target);
    }
    private void AnimateWorld()
    {
        for(int i=0;i<crystalsInWorld.Count;i++)if(crystalsInWorld[i])
        {Transform t=crystalsInWorld[i];t.Rotate(Vector3.up,65*Time.deltaTime,Space.World);Vector3 p=t.position;p.y+=Mathf.Sin(Time.time*2f+i)*.002f;t.position=p;}
        for(int i=0;i<beaconsInWorld.Count;i++)if(beaconsInWorld[i])beaconsInWorld[i].Rotate(Vector3.up,35*Time.deltaTime,Space.World);
    }
    public void Collect(bool beacon)
    {
        if(beacon){beacons++;message="Ancient beacon awakened!";if(beacons>=3){finished=true;message="ISLAND RESTORED — YOU ARE THE WAYFINDER!";}}
        else{crystals++;message="Crystal collected!";}
        messageTimer=3f;
    }
    private void OnGUI()
    {
        if(titleStyle==null)
        {
            titleStyle=new GUIStyle(GUI.skin.label);titleStyle.fontSize=26;titleStyle.fontStyle=FontStyle.Bold;titleStyle.normal.textColor=Color.white;
            hudStyle=new GUIStyle(GUI.skin.box);hudStyle.fontSize=17;hudStyle.alignment=TextAnchor.MiddleLeft;hudStyle.normal.textColor=Color.white;
            buttonStyle=new GUIStyle(GUI.skin.button);buttonStyle.fontSize=22;buttonStyle.fontStyle=FontStyle.Bold;
            smallStyle=new GUIStyle(GUI.skin.label);smallStyle.fontSize=13;smallStyle.normal.textColor=Color.white;
        }
        float s=Mathf.Clamp(Screen.width/420f,.8f,1.5f);
        GUI.Box(new Rect(12,12,245*s,88*s),"");
        GUI.Label(new Rect(25,18,220*s,34*s),"WAYFINDER",titleStyle);
        GUI.Label(new Rect(25,52,220*s,30*s),"CRYSTALS  "+crystals+" / 18     BEACONS  "+beacons+"/3",smallStyle);
        GUI.Box(new Rect(Screen.width-145*s,12,132*s,48*s),"STAMINA "+Mathf.RoundToInt(stamina)+"%",hudStyle);
        GUI.Label(new Rect(14,Screen.height-48,Screen.width-28,35),messageTimer>0?message:"WASD / left stick: move   •   drag right side: look   •   Space: jump",smallStyle);
        if(finished){GUI.Box(new Rect(Screen.width*.18f,Screen.height*.35f,Screen.width*.64f,Screen.height*.2f),"ISLAND RESTORED\nAll three beacons are active.\nExplore freely.");}
        if(GUI.Button(new Rect(Screen.width-125,Screen.height-155,105,92),"JUMP",buttonStyle))jumpRequested=true;
    }
}
public class AdventureCollectible : MonoBehaviour
{
    private OpenWorldAdventure game; private bool beacon;
    public void Init(OpenWorldAdventure owner,bool isBeacon){game=owner;beacon=isBeacon;}
    private void OnTriggerEnter(Collider other){if(other.GetComponent<CharacterController>()!=null){game.Collect(beacon);Destroy(gameObject);}}
    private void Update(){transform.Rotate(Vector3.up,55f*Time.deltaTime,Space.World);}
}