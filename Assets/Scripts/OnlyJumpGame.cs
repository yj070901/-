using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class OnlyJumpGame : MonoBehaviour
{
    public static OnlyJumpGame Instance;
    public Transform player;
    public Rigidbody body;
    public float bestHeight;
    public int checkpoint;
    public bool gameOver;
    public bool won;
    public bool started;
    public bool menuOpen = true;
    public bool settingsOpen;
    public bool checkpointUnlocked;
    public float steeringAcceleration = 10f;
    public int coins;
    readonly Color ink = new Color(.07f,.1f,.18f), pink = new Color(1f,.25f,.55f), cyan = new Color(.2f,.92f,1f), violet = new Color(.43f,.3f,.95f);
    Material mat;
    Vector3 spawn;
    Vector3 checkpointSpawn;
    Camera cam;
    OnlyJumpSkater skater;
    Transform characterModel;
    Transform worldRoot;
    float cameraYaw;
    float cameraPitch=12f;
    float cameraDistance=17f;
    float mouseSensitivity=.16f;
    public float CameraYaw => cameraYaw;
    const int SkyWidth=256, SkyHeight=128;
    const string SkyTexturePath="Assets/RollingJumpGenerated/PixelSky.asset";
    const string SkyMaterialPath="Assets/RollingJumpGenerated/PixelSky.mat";
    Texture2D skyTexture;
    Material skyMaterial;
    Color[] daySkyPixels, spaceSkyPixels;
    Color[] blendedSkyPixels;
    float lastSkyBlend=-1f;

    void Awake()
    {
        Instance=this;
        Application.targetFrameRate=60;
        RenderSettings.ambientLight=new Color(.72f,.76f,.9f);
        RenderSettings.fog=true; RenderSettings.fogColor=new Color(.42f,.61f,.84f); RenderSettings.fogMode=FogMode.Exponential; RenderSettings.fogDensity=.003f;
        var light=new GameObject("Sun over the city").AddComponent<Light>(); light.type=LightType.Directional; light.intensity=1.35f; light.color=new Color(1f,.86f,.7f); light.transform.rotation=Quaternion.Euler(38,-28,0);
        cam=Camera.main;
        if(cam==null){cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";}
        cam.fieldOfView=48; cam.backgroundColor=new Color(.42f,.72f,.96f);
        SetupSkybox();
        if(player==null)BuildWorld();
        else
        {
            body=player.GetComponent<Rigidbody>();characterModel=player.Find("Skater Model");skater=player.GetComponent<OnlyJumpSkater>();
            if(skater!=null)skater.game=this;spawn=player.position;checkpointSpawn=spawn;
            worldRoot=GameObject.Find("Pixel Platform World")?.transform;
        }
        SetCameraPose();
    }
    Material Mat(Color c, float glow=0)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
#if UNITY_EDITOR
        if(!Application.isPlaying)
        {
            const string folder="Assets/RollingJumpGenerated/Materials";
            if(!AssetDatabase.IsValidFolder("Assets/RollingJumpGenerated"))AssetDatabase.CreateFolder("Assets","RollingJumpGenerated");
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/RollingJumpGenerated","Materials");
            string path=folder+"/Pixel_"+ColorUtility.ToHtmlStringRGB(c)+"_"+Mathf.RoundToInt(glow*10)+".mat";
            var saved=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(saved!=null)return saved;
            var asset=new Material(shader);asset.color=c;
            if(glow>0){asset.EnableKeyword("_EMISSION");asset.SetColor("_EmissionColor",c*glow);}
            AssetDatabase.CreateAsset(asset,path);return asset;
        }
#endif
        var m=new Material(shader);m.color=c;if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*glow);}return m;
    }
    void SetupSkybox()
    {
        var shader=Shader.Find("Skybox/Panoramic");
        if(shader==null){cam.clearFlags=CameraClearFlags.SolidColor;return;}
#if UNITY_EDITOR
        if(!Application.isPlaying)
        {
            if(!AssetDatabase.IsValidFolder("Assets/RollingJumpGenerated"))AssetDatabase.CreateFolder("Assets","RollingJumpGenerated");
            skyTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexturePath);
            if(skyTexture==null){skyTexture=new Texture2D(SkyWidth,SkyHeight,TextureFormat.RGBA32,false);skyTexture.name="PixelSky";AssetDatabase.CreateAsset(skyTexture,SkyTexturePath);}
            skyMaterial=AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if(skyMaterial==null){skyMaterial=new Material(shader);skyMaterial.name="PixelSky";AssetDatabase.CreateAsset(skyMaterial,SkyMaterialPath);}
        }
        else
#endif
        {
            skyMaterial=RenderSettings.skybox;
            skyTexture=skyMaterial!=null?skyMaterial.GetTexture("_MainTex") as Texture2D:null;
        }
        if(skyMaterial==null||skyMaterial.shader!=shader)
        {
#if UNITY_EDITOR
            if(!Application.isPlaying)
            {
                skyMaterial=AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
                if(skyMaterial==null){skyMaterial=new Material(shader);skyMaterial.name="PixelSky";AssetDatabase.CreateAsset(skyMaterial,SkyMaterialPath);}
            }
            else
#endif
                skyMaterial=new Material(shader);
        }
        if(skyTexture==null)skyTexture=new Texture2D(SkyWidth,SkyHeight,TextureFormat.RGBA32,false);
        skyTexture.filterMode=FilterMode.Point;skyTexture.wrapMode=TextureWrapMode.Repeat;
        if(skyMaterial==null)skyMaterial=new Material(shader);
        skyMaterial.SetColor("_Tint",Color.white);skyMaterial.SetFloat("_Exposure",1f);skyMaterial.SetTexture("_MainTex",skyTexture);
        RenderSettings.skybox=skyMaterial;cam.clearFlags=CameraClearFlags.Skybox;
        BuildSkyPixels();SetSkyBlend(0);
    }
    void BuildSkyPixels()
    {
        int count=SkyWidth*SkyHeight;daySkyPixels=new Color[count];spaceSkyPixels=new Color[count];blendedSkyPixels=new Color[count];lastSkyBlend=-1f;
        for(int y=0;y<SkyHeight;y++)
        {
            float t=(float)y/(SkyHeight-1);
            Color day=Color.Lerp(new Color(.74f,.91f,1f),new Color(.12f,.58f,.96f),Mathf.SmoothStep(0,1,t));
            Color night=Color.Lerp(new Color(.018f,.055f,.16f),new Color(.025f,.008f,.075f),Mathf.SmoothStep(0,1,t));
            for(int x=0;x<SkyWidth;x++){int index=y*SkyWidth+x;daySkyPixels[index]=day;spaceSkyPixels[index]=night;}
        }
        uint seed=0x51A7u;
        for(int i=0;i<260;i++)
        {
            seed=seed*1664525u+1013904223u;int x=(int)(seed%SkyWidth);
            seed=seed*1664525u+1013904223u;int y=SkyHeight/4+(int)(seed%(SkyHeight*3/4));
            Color star=(i%9==0)?new Color(.55f,.82f,1f):new Color(.92f,.94f,1f);
            spaceSkyPixels[y*SkyWidth+x]=star;
            if(i%12==0&&x+1<SkyWidth)spaceSkyPixels[y*SkyWidth+x+1]=new Color(.36f,.56f,.9f);
        }
        // A soft, pixel-sized nebula band becomes visible only in the upper atmosphere.
        for(int y=SkyHeight/2-7;y<SkyHeight/2+7;y++)for(int x=0;x<SkyWidth;x++)
        {
            int index=y*SkyWidth+x;float wave=.5f+.5f*Mathf.Sin(x*.075f+y*.16f);
            Color nebula=new Color(.095f,.028f,.19f)*(.15f+.28f*wave);
            spaceSkyPixels[index]=Color.Lerp(spaceSkyPixels[index],nebula,.58f);
        }
    }
    void SetSkyBlend(float blend)
    {
        if(skyTexture==null||daySkyPixels==null||spaceSkyPixels==null||Mathf.Abs(lastSkyBlend-blend)<.004f)return;
        lastSkyBlend=blend;
        for(int i=0;i<blendedSkyPixels.Length;i++)blendedSkyPixels[i]=Color.Lerp(daySkyPixels[i],spaceSkyPixels[i],blend);
        skyTexture.SetPixels(blendedSkyPixels);skyTexture.Apply(false,false);
    }
    GameObject Box(string n, Vector3 p, Vector3 s, Material m, bool collider=true){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.position=p;o.transform.localScale=s;if(worldRoot!=null)o.transform.SetParent(worldRoot,true);o.GetComponent<Renderer>().sharedMaterial=m;if(!collider)DestroyImmediateOrDestroy(o.GetComponent<Collider>());return o;}
    GameObject Ball(string n,Vector3 p,Vector3 s,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=n;o.transform.position=p;o.transform.localScale=s;if(worldRoot!=null)o.transform.SetParent(worldRoot,true);o.GetComponent<Renderer>().sharedMaterial=m;DestroyImmediateOrDestroy(o.GetComponent<Collider>());return o;}
    void DestroyImmediateOrDestroy(Object obj){if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    void BuildWorld()
    {
        worldRoot=new GameObject("Pixel Platform World").transform;
        var asphalt=Mat(new Color(.19f,.55f,.68f));var concrete=Mat(new Color(.98f,.54f,.22f));
        var roof=Mat(new Color(.66f,.29f,.2f));var spaceDeck=Mat(new Color(.23f,.54f,.9f));
        var grass=Mat(new Color(.18f,.72f,.31f),.12f);var dirt=Mat(new Color(.72f,.35f,.16f));
        var neon=Mat(cyan,1.2f);var pinkMat=Mat(pink,1.3f);var gold=Mat(new Color(1f,.72f,.12f),1.4f);
        var window=Mat(new Color(.65f,.84f,1f),1.4f);var warning=Mat(new Color(.93f,.2f,.22f),.5f);
        var star=Mat(new Color(.7f,.86f,1f),2.4f);var cloud=Mat(new Color(.9f,.96f,1f));
        Box("City street",new Vector3(0,-.55f,0),new Vector3(22,.35f,22),asphalt);
        for(int i=-4;i<=4;i++)Box("Road dash",new Vector3(0,-.36f,i*2.5f),new Vector3(.18f,.035f,1.1f),gold,false);
        // City blocks frame the first climb; the route rises from the street over their rooftops.
        for(int i=0;i<8;i++)
        {
            float side=i%2==0?-1:1, z=-5+(i/2)*6.2f, h=10+(i*7%13), x=side*(17f+(i%3)*3f);
            Box("City tower",new Vector3(x,h*.5f,z),new Vector3(5.5f,h,5.4f),i%2==0?roof:concrete,false);
            for(int row=0;row<Mathf.FloorToInt(h/2.2f);row++)for(int col=0;col<3;col++)
                Box("Lit city window",new Vector3(x-1.6f+col*1.6f,row*2.15f+1,-7.7f+(i/2)*6.2f),new Vector3(.55f,.85f,.04f),window,false);
            Box("Rooftop antenna",new Vector3(x,h+.8f,z),new Vector3(.12f,1.6f,.12f),pinkMat,false);
        }
        // Chunky treetops and a waterfall give the lower climb the bright platform-game look.
        for(int t=0;t<4;t++)
        {
            float x=t%2==0?-11f:11f,z=-5f+t*3.3f,h=7f+(t%3)*2f;
            Box("Pixel tree trunk",new Vector3(x,h*.5f,z),new Vector3(1.2f,h,1.2f),dirt,false);
            Box("Pixel tree canopy",new Vector3(x,h+1.5f,z),new Vector3(5,3,4),grass,false);
            Box("Pixel leaf highlight",new Vector3(x+(t%2==0?1:-1),h+2.2f,z-.2f),new Vector3(2.3f,1.1f,2.3f),Mat(new Color(.28f,.86f,.35f)),false);
        }
        var waterfall=Mat(new Color(.18f,.78f,1f),.8f);
        Box("Pixel waterfall",new Vector3(10,18,8),new Vector3(2.8f,14,.28f),waterfall,false);
        for(int i=0;i<4;i++)Box("Waterfall pixel glint",new Vector3(9.2f+i*.55f,16+(i%2)*2,7.82f),new Vector3(.18f,1.7f,.08f),Mat(new Color(.75f,.96f,1f),1),false);
        // Route knots (x,z): each landing is a little higher, then moves around the previous one.
        Vector2[] route={
            new Vector2(-2,1),new Vector2(0,2),new Vector2(2,0),new Vector2(2,-2),new Vector2(0,-1),new Vector2(-2,1),
            new Vector2(-2,3),new Vector2(0,2),new Vector2(2,0),new Vector2(1,-2),new Vector2(-1,-2),new Vector2(-3,0),
            new Vector2(-1,2),new Vector2(1,1),new Vector2(3,-1),new Vector2(2,-3),new Vector2(0,-1),new Vector2(-2,1),
            new Vector2(-2,3),new Vector2(0,2),new Vector2(2,0),new Vector2(1,-2),new Vector2(-1,-2),new Vector2(-3,0),
            new Vector2(-1,2),new Vector2(1,1),new Vector2(3,-1),new Vector2(2,-3),new Vector2(0,-1),new Vector2(-2,1),
            new Vector2(-2,3),new Vector2(0,2)
        };
        Box("START DECK",new Vector3(0,0,0),new Vector3(7,.55f,7),dirt);
        Box("Start grass top",new Vector3(0,.29f,0),new Vector3(7,.12f,7),grass,false);
        Box("Start neon edge",new Vector3(0,.36f,-3.4f),new Vector3(6.9f,.06f,.14f),pinkMat,false);
        for(int i=1;i<=route.Length;i++)
        {
            float y=i*3.15f;Vector2 q=route[i-1];Vector3 pos=new Vector3(q.x,y,q.y);
            bool checkpointStage=i%6==0, boostStage=i%9==0;
            bool city=i<=8,atmosphere=i>8&&i<=18;
            var deckMat=checkpointStage?gold:(city?dirt:(atmosphere?concrete:spaceDeck));
            float deckWidth=checkpointStage?4.1f:3.5f;
            Box(checkpointStage?"CHECKPOINT":"Landing platform",pos,new Vector3(deckWidth,.46f,3.5f),deckMat);
            if(i<=18)Box("Pixel grass platform top",new Vector3(pos.x,y+.275f,pos.z),new Vector3(deckWidth,.1f,3.5f),grass,false);
            else Box("Space platform top",new Vector3(pos.x,y+.275f,pos.z),new Vector3(deckWidth,.1f,3.5f),neon,false);
            Box("Landing guide",new Vector3(pos.x,y+.34f,pos.z-1.35f),new Vector3(2.2f,.05f,.1f),checkpointStage?gold:(city?pinkMat:neon),false);
            if(city)Box("Pixel rooftop support",new Vector3(pos.x,y-.7f,pos.z),new Vector3(.9f,1.05f,.9f),roof,false);
            if(checkpointStage)
            {
                Box("Checkpoint beacon",new Vector3(pos.x,y+1.45f,pos.z),new Vector3(.14f,2.8f,.14f),gold,false);
                Ball("Checkpoint light",new Vector3(pos.x,y+3f,pos.z),Vector3.one*.55f,gold);
            }
            if(boostStage)
            {
                Box("Launch Pad",new Vector3(pos.x,y+.31f,pos.z),new Vector3(1.35f,.16f,1.35f),neon);
                Box("Launch pad arrow",new Vector3(pos.x,y+.405f,pos.z),new Vector3(.55f,.03f,.65f),pinkMat,false);
            }
            else if(i%4==2)
            {
                // Low, solid hurdles are placed on alternating sides so the player can jump over or steer around them.
                float side=(i%2==0)?1:-1;
                Box(i<9?"Rooftop vent":"Space hurdle",new Vector3(pos.x+side*.72f,y+.82f,pos.z),new Vector3(1.05f,1.18f,.8f),warning);
                Box("Hurdle glow",new Vector3(pos.x+side*.72f,y+1.44f,pos.z-.42f),new Vector3(1.06f,.09f,.08f),pinkMat,false);
            }
            if(i%3==1)
            {
                var coin=new GameObject("Pixel coin");coin.transform.position=pos+Vector3.up*1.45f;coin.transform.SetParent(worldRoot,true);
                var coinMesh=GameObject.CreatePrimitive(PrimitiveType.Cylinder);coinMesh.name="Coin pixel art";coinMesh.transform.SetParent(coin.transform,false);coinMesh.transform.localPosition=Vector3.zero;coinMesh.transform.localRotation=Quaternion.Euler(90,0,0);coinMesh.transform.localScale=new Vector3(.48f,.09f,.48f);coinMesh.GetComponent<Renderer>().sharedMaterial=gold;
                DestroyImmediateOrDestroy(coinMesh.GetComponent<Collider>());
                var trigger=coin.AddComponent<SphereCollider>();trigger.isTrigger=true;trigger.radius=.75f;
                coin.AddComponent<OnlyJumpCoin>();
            }
        }
        // Cloud belt and a distant Earth mark the change from city to orbit.
        for(int i=0;i<16;i++)
        {
            float a=i*Mathf.PI*2/16f;float y=31+(i%4)*2.2f;
            Ball("Cloud bank",new Vector3(Mathf.Cos(a)*12,y,Mathf.Sin(a)*12),new Vector3(5,1.6f,3.5f),cloud);
        }
        Ball("Earth below",new Vector3(22,45,20),new Vector3(18,18,18),Mat(new Color(.12f,.35f,.82f),.6f));
        // Stars only appear in the high part of the climb.
        Random.InitState(1234);
        for(int i=0;i<180;i++)
        {
            Vector3 p=new Vector3(Random.Range(-38f,38f),Random.Range(53f,112f),Random.Range(-34f,34f));
            Ball("Star",p,Vector3.one*Random.Range(.07f,.17f),star);
        }
        // A simple orbital station is the finish landmark.
        float goalY=(route.Length+1)*3.15f;
        Box("Orbital landing deck",new Vector3(0,goalY,0),new Vector3(8,.65f,7),gold);
        Ball("Space station core",new Vector3(0,goalY+3,5),new Vector3(3,2.2f,3),spaceDeck);
        Box("Station solar wing L",new Vector3(-5,goalY+3,5),new Vector3(6,.15f,2),neon,false);
        Box("Station solar wing R",new Vector3(5,goalY+3,5),new Vector3(6,.15f,2),neon,false);
        Box("Summit sign",new Vector3(0,goalY+5,5),new Vector3(.18f,3,.18f),gold,false);
        spawn=new Vector3(0,.3f,0);
        checkpointSpawn=spawn;
        player=new GameObject("Skater").transform;player.position=spawn;
        body=player.gameObject.AddComponent<Rigidbody>();body.constraints=RigidbodyConstraints.FreezeRotation;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.Continuous;body.mass=1;
        var capsule=player.gameObject.AddComponent<CapsuleCollider>();capsule.height=1.65f;capsule.radius=.34f;capsule.center=new Vector3(0,.84f,0);
        characterModel=new GameObject("Skater Model").transform;characterModel.SetParent(player,false);
        if(!TryCreateUPCharacterModel())
        {
            var jacket=Mat(new Color(.12f,.85f,.9f),.35f);var skin=Mat(new Color(1f,.69f,.52f));var hair=Mat(new Color(.12f,.08f,.21f));var wheels=Mat(new Color(.12f,.11f,.23f));
            Part("Jacket",new Vector3(0,1.05f,0),new Vector3(.67f,.72f,.36f),jacket);
            Part("Head",new Vector3(0,1.65f,0),new Vector3(.48f,.48f,.45f),skin);
            Part("Hair",new Vector3(0,1.88f,-.02f),new Vector3(.49f,.18f,.46f),hair);
            Part("Left leg",new Vector3(-.19f,.48f,0),new Vector3(.18f,.58f,.2f),hair);Part("Right leg",new Vector3(.19f,.48f,0),new Vector3(.18f,.58f,.2f),hair);
            Part("Left skate",new Vector3(-.2f,.18f,.08f),new Vector3(.28f,.13f,.52f),pinkMat);Part("Right skate",new Vector3(.2f,.18f,.08f),new Vector3(.28f,.13f,.52f),pinkMat);
            for(int i=0;i<4;i++){Part("Left wheel",new Vector3(-.2f,.08f,-.1f+i*.12f),new Vector3(.09f,.12f,.09f),wheels);Part("Right wheel",new Vector3(.2f,.08f,-.1f+i*.12f),new Vector3(.09f,.12f,.09f),wheels);}
        }
        skater=player.gameObject.AddComponent<OnlyJumpSkater>();skater.game=this;
        bestHeight=0;checkpoint=0;
    }
#if UNITY_EDITOR
    bool TryCreateUPCharacterModel()
    {
        if(Application.isPlaying)return false;
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/UP/UP.obj");
        if(source==null)return false;
        var model=PrefabUtility.InstantiatePrefab(source) as GameObject;
        if(model==null)return false;
        model.name="UP Pixel Skater";model.transform.SetParent(characterModel,false);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length==0)return true;
        Bounds bounds=renderers[0].bounds;
        for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
        Vector3 center=characterModel.InverseTransformPoint(bounds.center);
        Vector3 bottom=characterModel.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
        float scale=1.9f/Mathf.Max(.01f,bounds.size.y);
        model.transform.localScale=Vector3.one*scale;
        model.transform.localPosition=new Vector3(-center.x*scale,-bottom.y*scale,-center.z*scale);
        return true;
    }
#else
    bool TryCreateUPCharacterModel(){return false;}
#endif
    void Part(string n,Vector3 local,Vector3 size,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.SetParent(characterModel,false);o.transform.localPosition=local;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;DestroyImmediateOrDestroy(o.GetComponent<Collider>());}
    void SetCameraPose()
    {
        if(cam==null||player==null)return;
        Vector3 lookTarget=player.position+Vector3.up*1.2f;
        Quaternion orbit=Quaternion.Euler(cameraPitch,cameraYaw,0);
        Vector3 offset=orbit*new Vector3(0,2.2f,-cameraDistance);
        Vector3 desired=player.position+offset;
        cam.transform.position=Application.isPlaying?Vector3.Lerp(cam.transform.position,desired,Time.deltaTime*7f):desired;
        Quaternion look=Quaternion.LookRotation(lookTarget-cam.transform.position,Vector3.up);
        cam.transform.rotation=Application.isPlaying?Quaternion.Slerp(cam.transform.rotation,look,Time.deltaTime*8f):look;
    }
    void LateUpdate()
    {
        if(player==null)return;
        float y=player.position.y;bestHeight=Mathf.Max(bestHeight,y);
        var mouse=Mouse.current;
        if(started&&!menuOpen&&mouse!=null)
        {
            if(mouse.rightButton.isPressed||mouse.middleButton.isPressed||mouse.leftButton.isPressed){var delta=mouse.delta.ReadValue();cameraYaw+=delta.x*mouseSensitivity;cameraPitch=Mathf.Clamp(cameraPitch-delta.y*mouseSensitivity,-8f,38f);}
            float wheel=mouse.scroll.ReadValue().y;if(Mathf.Abs(wheel)>0.01f)cameraDistance=Mathf.Clamp(cameraDistance-wheel*.012f,8f,20f);
        }
        SetCameraPose();
        float spaceBlend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(15f,85f,y));
        var sky=Color.Lerp(new Color(.42f,.68f,.86f),new Color(.018f,.025f,.11f),spaceBlend);
        SetSkyBlend(spaceBlend);cam.backgroundColor=sky;RenderSettings.ambientLight=Color.Lerp(new Color(.72f,.76f,.9f),new Color(.08f,.1f,.22f),spaceBlend);
        RenderSettings.fogColor=sky;RenderSettings.fogDensity=Mathf.Lerp(.003f,.0002f,spaceBlend);
        if(characterModel!=null)
        {
            Quaternion facing=skater!=null&&skater.MoveDirection.sqrMagnitude>.04f
                ? Quaternion.LookRotation(skater.MoveDirection,Vector3.up)
                : Quaternion.Euler(0,cameraYaw,0);
            characterModel.rotation=Quaternion.Slerp(characterModel.rotation,facing,Time.deltaTime*8f);
        }
        if(y< -9f&&!gameOver&&!won){gameOver=true;}
    }
    public void ReachCheckpoint(Vector3 point){checkpointUnlocked=true;if(point.y>checkpointSpawn.y){checkpointSpawn=point;checkpointSpawn.y+=.25f;}}
    public void CollectCoin(){coins++;}
    public void ReachSummit(){won=true;}
    public void LaunchPlayer(){if(body!=null&&!body.isKinematic){var v=body.linearVelocity;v.y=14f;body.linearVelocity=v;}}
    public void StartFromStart(){StartAt(spawn);}
    public void StartFromCheckpoint(){if(checkpointUnlocked)StartAt(checkpointSpawn);}
    public void ResetRun(){StartAt(checkpointUnlocked?checkpointSpawn:spawn);}
    void StartAt(Vector3 point){gameOver=false;won=false;started=true;menuOpen=false;settingsOpen=false;body.isKinematic=false;body.linearVelocity=Vector3.zero;player.position=point;bestHeight=point.y;}
    public void ToggleMenu(){if(gameOver||won)return;menuOpen=!menuOpen;settingsOpen=false;body.isKinematic=menuOpen;}
    void OnGUI()
    {
        GUI.color=Color.white;
        var title=new GUIStyle(GUI.skin.label){fontSize=30,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};title.normal.textColor=Color.white;
        var sub=new GUIStyle(GUI.skin.label){fontSize=15,alignment=TextAnchor.MiddleCenter};sub.normal.textColor=new Color(.75f,.85f,1f);
        if(started&&!menuOpen&&!gameOver&&!won)
        {
            var hud=new GUIStyle(title){fontSize=26,alignment=TextAnchor.MiddleLeft};GUI.Label(new Rect(28,18,350,40),"롤링점프",hud);
            GUI.Label(new Rect(Screen.width-220,20,200,28),"높이  " + Mathf.Max(0,Mathf.FloorToInt(bestHeight)) + " m",sub);
            string zone=bestHeight<25?"도시":(bestHeight<57?"대기권":"우주");
            GUI.Label(new Rect(Screen.width-220,48,200,24),zone+"     🪙 "+coins,sub);
            var hearts=new GUIStyle(sub){fontSize=23,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};hearts.normal.textColor=new Color(1,.22f,.28f);
            GUI.Label(new Rect(24,62,200,30),"♥ ♥ ♥",hearts);
            GUI.Label(new Rect(24,Screen.height-35,900,24),"W A S D 이동   SPACE 점프   SHIFT 브레이크   마우스 드래그 카메라   ESC 메뉴",sub);
            if(GUI.Button(new Rect(Screen.width-120,68,90,32),"메뉴"))ToggleMenu();
        }
        if(menuOpen&&!gameOver&&!won)DrawStartMenu(title,sub);
        if(gameOver||won)DrawResult(title,sub);
    }
    void DrawStartMenu(GUIStyle title,GUIStyle sub)
    {
        float w=520,h=settingsOpen?390:(started?400:350),x=(Screen.width-w)/2,y=(Screen.height-h)/2;
        GUI.color=new Color(.22f,.13f,.12f,.96f);GUI.Box(new Rect(x,y,w,h),"");GUI.color=Color.white;
        var logo=new GUIStyle(title){fontSize=48,fontStyle=FontStyle.Bold};logo.normal.textColor=new Color(1f,.78f,.16f);
        GUI.Label(new Rect(x+23,y+27,w-40,62),"롤링점프",new GUIStyle(logo){normal={textColor=new Color(.17f,.1f,.08f)}});
        GUI.Label(new Rect(x+20,y+24,w-40,62),"롤링점프",logo);
        GUI.Label(new Rect(x+30,y+84,w-60,30),"구름섬을 지나 우주까지 점프!",sub);
        if(settingsOpen)
        {
            GUI.Label(new Rect(x+50,y+132,170,30),"조작 반응 속도",sub);
            steeringAcceleration=GUI.HorizontalSlider(new Rect(x+220,y+143,230,20),steeringAcceleration,5f,16f);
            GUI.Label(new Rect(x+50,y+163,420,28),"속도를 높이면 방향 전환이 빨라져요.",sub);
            GUI.backgroundColor=new Color(.24f,.68f,.92f);
            if(GUI.Button(new Rect(x+80,y+220,360,46),"저장하고 돌아가기"))settingsOpen=false;
            GUI.backgroundColor=Color.white;
        }
        else
        {
            if(started)
            {
                GUI.backgroundColor=new Color(.28f,.82f,.28f);
                if(GUI.Button(new Rect(x+80,y+130,360,52),"계속하기")){menuOpen=false;body.isKinematic=false;}
            }
            else
            {
                GUI.backgroundColor=new Color(.28f,.82f,.28f);
                if(GUI.Button(new Rect(x+80,y+130,360,52),"시작하기   ▶"))StartFromStart();
            }
            GUI.backgroundColor=new Color(.28f,.63f,.9f);
            if(GUI.Button(new Rect(x+80,y+193,360,46),"설정"))settingsOpen=true;
            GUI.backgroundColor=new Color(.93f,.55f,.13f);
            GUI.enabled=checkpointUnlocked;
            if(GUI.Button(new Rect(x+80,y+250,360,46),"⚑ 체크포인트 지점으로 가기"))StartFromCheckpoint();
            GUI.enabled=true;
            GUI.backgroundColor=Color.white;
            GUI.Label(new Rect(x+30,y+302,w-60,26),checkpointUnlocked?"가장 최근 체크포인트에서 출발합니다.":"플레이 중 체크포인트를 먼저 찾아보세요.",sub);
        }
    }
    void DrawResult(GUIStyle title,GUIStyle sub)
    {
        float w=500,h=260,x=(Screen.width-w)/2,y=(Screen.height-h)/2;
        GUI.color=new Color(.22f,.13f,.12f,.96f);GUI.Box(new Rect(x,y,w,h),"");GUI.color=Color.white;
        GUI.Label(new Rect(x+20,y+22,w-40,52),won?"정상 도착!":"게임 오버",title);
        string message=won?"우주 정거장에 도착했어.":(checkpointUnlocked?"체크포인트에서 다시 시작할 수 있어.":"체크포인트가 없습니다.");
        GUI.Label(new Rect(x+20,y+78,w-40,40),message,sub);
        string restartLabel=won?"처음부터 다시 시작":(checkpointUnlocked?"체크포인트로 돌아가기":"시작 지점으로 돌아가기");
        GUI.backgroundColor=new Color(.28f,.82f,.28f);
        if(GUI.Button(new Rect(x+55,y+132,w-110,48),restartLabel))
        {
            if(won)StartFromStart();else ResetRun();
        }
        GUI.backgroundColor=new Color(.93f,.55f,.13f);
        if(GUI.Button(new Rect(x+55,y+190,w-110,38),"시작 화면")){gameOver=false;won=false;menuOpen=true;settingsOpen=false;body.isKinematic=true;}
        GUI.backgroundColor=Color.white;
    }
}




