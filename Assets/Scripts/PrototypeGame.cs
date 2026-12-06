using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Runtime-generated playable colony prototype. No external art required.</summary>
public sealed class PrototypeGame : MonoBehaviour
{
    const int W = 54, H = 38;
    enum Ground { Grass, Forest, Rock, Water }
    enum Build { None, Hut, Well, CrystalMill }
    sealed class Pawn { public string name; public Vector2 pos; public float hunger=100, thirst=100, mood=100; public int wood, stone, crystal; }
    Ground[,] ground = new Ground[W,H];
    int[,] resources = new int[W,H]; // 1 wood, 2 stone, 3 crystal
    bool[,] buildings = new bool[W,H];
    Build[,] buildingType = new Build[W,H];
    readonly List<Pawn> pawns = new List<Pawn>();
    readonly List<Vector3> verts = new List<Vector3>(); readonly List<int> tris = new List<int>(); readonly List<Color> colors = new List<Color>();
    MeshFilter mapFilter; Mesh mapMesh; Camera cam; System.Random rng; int seed; int food=24, water=24, day=1;
    float simClock; bool paused; Build selectedBuild; string notice="Добро пожаловать. Выберите действие справа."; float noticeUntil;
    int panelWidth=280; bool newSeedPending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (UnityEngine.Object.FindFirstObjectByType<PrototypeGame>() == null) new GameObject("BWorld Prototype").AddComponent<PrototypeGame>(); }

    void Start()
    {
        seed = UnityEngine.Random.Range(10000, 999999); SetupCamera();
        var map = new GameObject("Generated world"); mapFilter=map.AddComponent<MeshFilter>(); var mr=map.AddComponent<MeshRenderer>(); mr.material=new Material(Shader.Find("Sprites/Default")); mapMesh=new Mesh { indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 }; mapFilter.sharedMesh=mapMesh;
        pawns.Add(new Pawn{name="Элара",pos=new Vector2(W/2f-1,H/2f)}); pawns.Add(new Pawn{name="Бран",pos=new Vector2(W/2f+1,H/2f)});
        Generate(seed); BuildMap(); FitCamera();
    }
    void SetupCamera(){ cam=Camera.main; if(!cam){var go=new GameObject("Prototype Camera");cam=go.AddComponent<Camera>();go.tag="MainCamera";} cam.orthographic=true;cam.transform.position=new Vector3(W/2f,H/2f,-10);cam.backgroundColor=new Color(.07f,.1f,.13f); }
    void FitCamera(){ cam.orthographicSize=H*.58f; }
    void Generate(int s)
    {
        seed=s; rng=new System.Random(seed); ground=new Ground[W,H];resources=new int[W,H];buildings=new bool[W,H];buildingType=new Build[W,H];
        float ox=(float)rng.NextDouble()*100, oy=(float)rng.NextDouble()*100;
        int riverX=W/2+rng.Next(-7,8);
        for(int y=0;y<H;y++) for(int x=0;x<W;x++){
            float n=Mathf.PerlinNoise((x+ox)*.075f,(y+oy)*.075f), detail=Mathf.PerlinNoise((x+ox)*.21f,(y+oy)*.21f);
            int bend=Mathf.RoundToInt(Mathf.Sin((y+oy)*.16f)*3f); bool river=Mathf.Abs(x-(riverX+bend))<=1;
            Ground g=river||n<.16f?Ground.Water:n>.68f?Ground.Rock:n>.48f&&detail>.46f?Ground.Forest:Ground.Grass;
            ground[x,y]=g;
            if(g==Ground.Forest&&rng.NextDouble()<.12)resources[x,y]=1;
            else if(g==Ground.Rock&&rng.NextDouble()<.16)resources[x,y]=2;
            else if(g==Ground.Rock&&rng.NextDouble()<.055)resources[x,y]=3;
        }
        // Guarantee a clear, resource-accessible starting clearing
        int cx=W/2,cy=H/2; for(int y=cy-5;y<=cy+5;y++)for(int x=cx-6;x<=cx+6;x++){ground[x,y]=Ground.Grass;resources[x,y]=0;}
        for(int i=0;i<32;i++){int x=rng.Next(2,W-2),y=rng.Next(2,H-2);if(resources[x,y]==0&&ground[x,y]!=Ground.Water)resources[x,y]=rng.Next(3)==0?3:rng.Next(2)==0?1:2;}
        food=24;water=24;day=1; paused=false;selectedBuild=Build.None;
        if(pawns.Count>0){pawns[0].pos=new Vector2(cx-1,cy);pawns[1].pos=new Vector2(cx+1,cy);}
        notice="Мир сгенерирован · seed "+seed; noticeUntil=Time.time+6;
    }
    Color TileColor(Ground g,int x,int y){float variation=((x*17+y*31)%9)*.006f; switch(g){case Ground.Water:return new Color(.16f,.38f,.48f);case Ground.Forest:return new Color(.17f,.32f,.22f)+Color.white*variation;case Ground.Rock:return new Color(.42f,.42f,.39f)+Color.white*variation;default:return new Color(.34f,.43f,.28f)+Color.white*variation;}}
    void Quad(float x,float y,float z,float size,Color c){int i=verts.Count;verts.Add(new Vector3(x,y,z));verts.Add(new Vector3(x+size,y,z));verts.Add(new Vector3(x+size,y+size,z));verts.Add(new Vector3(x,y+size,z));tris.Add(i);tris.Add(i+1);tris.Add(i+2);tris.Add(i);tris.Add(i+2);tris.Add(i+3);for(int k=0;k<4;k++)colors.Add(c);}
    void BuildMap(){verts.Clear();tris.Clear();colors.Clear();for(int y=0;y<H;y++)for(int x=0;x<W;x++){Quad(x,y,0,1,TileColor(ground[x,y],x,y));if(resources[x,y]>0){Color c=resources[x,y]==1?new Color(.1f,.65f,.19f):resources[x,y]==2?new Color(.65f,.64f,.59f):new Color(.62f,.27f,.91f);Quad(x+.28f,y+.28f,-.05f,.44f,c);}if(buildings[x,y]){Color c=buildingType[x,y]==Build.Hut?new Color(.73f,.48f,.24f):buildingType[x,y]==Build.Well?new Color(.22f,.75f,.82f):new Color(.72f,.3f,.92f);Quad(x+.12f,y+.12f,-.1f,.76f,c);}}
        for(int p=0;p<pawns.Count;p++){var q=pawns[p].pos;Quad(Mathf.Floor(q.x)+.2f,Mathf.Floor(q.y)+.2f,-.2f,.6f,p==0?new Color(.95f,.78f,.35f):new Color(.65f,.8f,.92f));}
        mapMesh.Clear();mapMesh.SetVertices(verts);mapMesh.SetTriangles(tris,0);mapMesh.SetColors(colors);mapMesh.RecalculateBounds();
    }
    void Update(){if(paused)return;simClock+=Time.deltaTime;if(simClock>=1f){simClock=0;Tick();} if(newSeedPending){newSeedPending=false;Generate(UnityEngine.Random.Range(10000,999999));BuildMap();}}
    void Tick(){for(int i=0;i<pawns.Count;i++){var p=pawns[i];p.hunger=Mathf.Max(0,p.hunger-.08f);p.thirst=Mathf.Max(0,p.thirst-.12f);
        if(p.thirst<45&&water>0){water--;p.thirst=Mathf.Min(100,p.thirst+35);} if(p.hunger<45&&food>0){food--;p.hunger=Mathf.Min(100,p.hunger+30);}
        if(p.thirst<20||p.hunger<20)p.mood=Mathf.Max(0,p.mood-.35f);else p.mood=Mathf.Min(100,p.mood+.08f);
        if(p.thirst<35){var waterPos=FindGround(Ground.Water,p.pos);Move(p,waterPos);if(Vector2.Distance(p.pos,waterPos)<2&&water<30){water++;p.thirst=Mathf.Min(100,p.thirst+1.2f);}}
        else if(p.hunger<35){food++;p.hunger=Mathf.Min(100,p.hunger+.5f);}
        else if(p.wood<8||p.stone<6||p.crystal<2){int kind=p.wood<8?1:p.stone<6?2:3;Vector2 target=FindResource(kind,p.pos);Move(p,target);if(Vector2.Distance(p.pos,target)<1.5f&&target!=Vector2.zero){int x=Mathf.RoundToInt(target.x),y=Mathf.RoundToInt(target.y);if(resources[x,y]==kind){resources[x,y]=0;if(kind==1)p.wood+=2;else if(kind==2)p.stone+=2;else p.crystal++;}}}
        else {p.mood=Mathf.Min(100,p.mood+.1f);}
    } if(Time.time%120<1)day++;BuildMap();}
    Vector2 FindGround(Ground g,Vector2 from){float best=999;Vector2 at=from;for(int y=0;y<H;y++)for(int x=0;x<W;x++)if(ground[x,y]==g){float d=Vector2.Distance(from,new Vector2(x,y));if(d<best){best=d;at=new Vector2(x,y);}}return at;}
    Vector2 FindResource(int k,Vector2 from){float best=999;Vector2 at=Vector2.zero;for(int y=0;y<H;y++)for(int x=0;x<W;x++)if(resources[x,y]==k){float d=Vector2.Distance(from,new Vector2(x,y));if(d<best){best=d;at=new Vector2(x,y);}}return at;}
    void Move(Pawn p,Vector2 target){if(target==Vector2.zero)return;Vector2 d=target-p.pos;if(d.magnitude>.5f)p.pos+=d.normalized*.65f;}
    void OnGUI(){GUI.skin.label.fontSize=15;float pw=panelWidth;GUI.Box(new Rect(12,12,pw,Screen.height-24),"");GUILayout.BeginArea(new Rect(26,24,pw-28,Screen.height-45));GUILayout.Label("BВORЛD · колония кристалла",Heading());GUILayout.Label("День "+day+"     seed: "+seed);GUILayout.Space(8);GUILayout.Label("ПОСЕЛЕНИЕ",Sub());GUILayout.Label($"🍞 Запасы пищи: {food}     💧 вода: {water}");foreach(var p in pawns){GUILayout.Label(p.name+"   еда "+p.hunger.ToString("0")+"   вода "+p.thirst.ToString("0"));GUILayout.Label("   настроение "+p.mood.ToString("0")+"   дерево "+p.wood+" камень "+p.stone+" кристалл "+p.crystal);}
        GUILayout.Space(10);GUILayout.Label("СТРОИТЕЛЬСТВО",Sub());if(GUILayout.Button("Построить хижину (4 дерева, 2 камня)"))SetBuild(Build.Hut);if(GUILayout.Button("Построить колодец (3 камня)"))SetBuild(Build.Well);if(GUILayout.Button("Кристаллическая мельница (2 кристалла, 3 камня)"))SetBuild(Build.CrystalMill);
        GUILayout.Label(selectedBuild==Build.None?"Выберите постройку, затем клетку карты.":"Режим: "+BuildName(selectedBuild)+" · кликните клетку",Tint(Color.yellow));
        GUILayout.Space(6);if(GUILayout.Button(paused?"▶ Продолжить":"Ⅱ Пауза"))paused=!paused;if(GUILayout.Button("Новый случайный мир"))newSeedPending=true;if(GUILayout.Button("Сохранить игру"))SaveGame();if(GUILayout.Button("Загрузить игру"))LoadGame();GUILayout.Space(8);GUILayout.Label("УПРАВЛЕНИЕ",Sub());GUILayout.Label("Клик по клетке в режиме постройки — разместить здание. Карта генерируется по seed; лес, камень, вода и кристаллы доступны для добычи.",Wrap());if(Time.time<noticeUntil)GUILayout.Label(notice,Tint(Color.cyan));GUILayout.EndArea();HandleWorldClick(pw);}
    GUIStyle Tint(Color color){return new GUIStyle(GUI.skin.label){normal={textColor=color}};} GUIStyle Heading(){return new GUIStyle(GUI.skin.label){fontSize=21,fontStyle=FontStyle.Bold,normal={textColor=new Color(.91f,.77f,.45f)}};} GUIStyle Sub(){return new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,normal={textColor=new Color(.6f,.83f,.72f)}};} GUIStyle Wrap(){return new GUIStyle(GUI.skin.label){wordWrap=true};}
    string BuildName(Build b)=>b==Build.Hut?"Хижина":b==Build.Well?"Колодец":"Кристаллическая мельница";
    void SetBuild(Build b){selectedBuild=b;notice="Выберите свободную клетку на суше.";noticeUntil=Time.time+4;}
    void HandleWorldClick(float pw){if(selectedBuild==Build.None||Mouse.current==null||!Mouse.current.leftButton.wasPressedThisFrame)return;Vector2 screen=Mouse.current.position.ReadValue();if(screen.x<pw+20)return;Vector3 w=cam.ScreenToWorldPoint(new Vector3(screen.x,screen.y,10));int x=Mathf.FloorToInt(w.x),y=Mathf.FloorToInt(w.y);if(x<0||x>=W||y<0||y>=H){Notice("Кликните по клетке карты.");return;}if(ground[x,y]==Ground.Water||resources[x,y]>0||buildings[x,y]){Notice("Клетка занята или непригодна для строительства.");return;}var p=pawns[0];int wood=selectedBuild==Build.Hut?4:0,stone=selectedBuild==Build.Hut?2:selectedBuild==Build.Well?3:3,crystal=selectedBuild==Build.CrystalMill?2:0;if(p.wood<wood||p.stone<stone||p.crystal<crystal){Notice("Не хватает ресурсов. Колонисты добывают материалы автоматически.");return;}p.wood-=wood;p.stone-=stone;p.crystal-=crystal;buildings[x,y]=true;buildingType[x,y]=selectedBuild;Notice(BuildName(selectedBuild)+" построена.");selectedBuild=Build.None;BuildMap();}
    void Notice(string s){notice=s;noticeUntil=Time.time+5;}
    [Serializable] class SaveData{public int seed,food,water,day;public int[] ground,resources,buildingType;public bool[] buildings;public float[] pos,hunger,thirst,mood;public int[] wood,stone,crystal;}
    void SaveGame(){var d=new SaveData{seed=seed,food=food,water=water,day=day,ground=new int[W*H],resources=new int[W*H],buildingType=new int[W*H],buildings=new bool[W*H],pos=new float[pawns.Count*2],hunger=new float[pawns.Count],thirst=new float[pawns.Count],mood=new float[pawns.Count],wood=new int[pawns.Count],stone=new int[pawns.Count],crystal=new int[pawns.Count]};for(int y=0;y<H;y++)for(int x=0;x<W;x++){int i=y*W+x;d.ground[i]=(int)ground[x,y];d.resources[i]=resources[x,y];d.buildings[i]=buildings[x,y];d.buildingType[i]=(int)buildingType[x,y];}for(int i=0;i<pawns.Count;i++){var p=pawns[i];d.pos[i*2]=p.pos.x;d.pos[i*2+1]=p.pos.y;d.hunger[i]=p.hunger;d.thirst[i]=p.thirst;d.mood[i]=p.mood;d.wood[i]=p.wood;d.stone[i]=p.stone;d.crystal[i]=p.crystal;}PlayerPrefs.SetString("BWorldSave",JsonUtility.ToJson(d));PlayerPrefs.Save();Notice("Игра сохранена на этом устройстве.");}
    void LoadGame(){if(!PlayerPrefs.HasKey("BWorldSave")){Notice("Сохранение не найдено.");return;}try{var d=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString("BWorldSave"));seed=d.seed;food=d.food;water=d.water;day=d.day;for(int y=0;y<H;y++)for(int x=0;x<W;x++){int i=y*W+x;ground[x,y]=(Ground)d.ground[i];resources[x,y]=d.resources[i];buildings[x,y]=d.buildings[i];buildingType[x,y]=(Build)d.buildingType[i];}for(int i=0;i<pawns.Count;i++){var p=pawns[i];p.pos=new Vector2(d.pos[i*2],d.pos[i*2+1]);p.hunger=d.hunger[i];p.thirst=d.thirst[i];p.mood=d.mood[i];p.wood=d.wood[i];p.stone=d.stone[i];p.crystal=d.crystal[i];}BuildMap();Notice("Сохранение загружено.");}catch(Exception){Notice("Не удалось загрузить сохранение.");}}
}
