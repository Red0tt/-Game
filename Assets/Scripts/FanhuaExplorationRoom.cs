using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class FanhuaExplorationRoom : MonoBehaviour
{
    [Serializable] public sealed class Exit
    {
        public Vector3 position, spawn;
        public string target, label;
        public bool locked, shortcut;
    }
    public string roomId, title;
    public PrototypePlayer player;
    public Exit[] exits = new Exit[0];
    public Transform keyVisual, finishVisual;
    public GameObject lockVisual;
    public PrototypePressureGate challengeGate;
    bool transitioning;
    float armedAt;
    string message="";
    Font font;
    bool showMap=true;
    void Awake()
    {
        var state=FanhuaExplorationProgress.Current;
        if(state.room==roomId) player.transform.position=state.spawn;
        FanhuaExplorationProgress.Checkpoint(roomId,player.transform.position);
        state.visited |= 1 << (roomId[8]-'A');
        FanhuaExplorationProgress.Save();
        armedAt=Time.unscaledTime+.6f;
    }
    void Start()
    {
        font=PrototypePlayer.CreateChineseHudFont(19);
        if(roomId=="Petal01_C" && FanhuaExplorationProgress.Current.corridorOpen && challengeGate!=null)
            challengeGate.KeepOpen();
    }
    bool Near(Vector3 p) { var d=player.transform.position-p; return Mathf.Abs(d.x)<.45f && Mathf.Abs(d.z)<.45f; }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.M)) showMap=!showMap;
        var state=FanhuaExplorationProgress.Current;
        if(keyVisual!=null) keyVisual.gameObject.SetActive(!state.key);
        if(lockVisual!=null) lockVisual.SetActive(!state.door);
        if(roomId=="Petal01_C" && challengeGate!=null && challengeGate.IsOpen && !state.corridorOpen)
        {
            state.corridorOpen=true; challengeGate.KeepOpen(); FanhuaExplorationProgress.Save();
        }
        if(transitioning || Time.unscaledTime<armedAt || player.Mode!=PlayerMode.Grid) return;
        message="";
        if(keyVisual!=null && !state.key && Near(keyVisual.position))
        { state.key=true; FanhuaExplorationProgress.Save(); }
        if(finishVisual!=null && Near(finishVisual.position))
        {
            if(challengeGate!=null && !challengeGate.IsOpen) { message="先让翻花压住黄色花纹，再完成区域"; return; }
            state.complete=true; FanhuaExplorationProgress.Save();
            StartCoroutine(Travel("FanhuaWorldMap",Vector3.zero)); return;
        }
        foreach(var exit in exits)
        {
            if(!Near(exit.position)) continue;
            if(exit.locked && !state.door)
            {
                if(!state.key) { message="花锁门：缺少花钥 · 从中庭北侧寻找"; return; }
                state.door=true; FanhuaExplorationProgress.Save();
            }
            if(exit.shortcut && !state.shortcut)
            {
                if(roomId!="Petal01_D") { message="近路尚未从另一侧打开"; return; }
                if(!state.key) { message="先拾取花钥，再打开回中庭的近路"; return; }
                state.shortcut=true; FanhuaExplorationProgress.Save();
            }
            if(challengeGate!=null && !challengeGate.IsOpen && exit.target=="Petal01_D")
            { message="先将翻花压在黄色花纹上，再离开挑战房"; return; }
            StartCoroutine(Travel(exit.target,exit.spawn)); return;
        }
    }
    public void ReturnToMap()
    {
        StopAllCoroutines();
        StartCoroutine(Travel("FanhuaWorldMap",Vector3.zero));
    }
    IEnumerator Travel(string target,Vector3 spawn)
    {
        if(!Application.CanStreamedLevelBeLoaded(target)) { message="目标场景未加入构建列表："+target; yield break; }
        transitioning=true; player.enabled=false;
        yield return new WaitForSecondsRealtime(.15f);
        if(FanhuaExplorationProgress.ValidRoom(target)) FanhuaExplorationProgress.Checkpoint(target,spawn);
        SceneManager.LoadScene(target);
    }
    void OnGUI()
    {
        if(font==null) return;
        var style=new GUIStyle(GUI.skin.box){font=font,fontSize=19,alignment=TextAnchor.MiddleCenter};
        var s=FanhuaExplorationProgress.Current;
        GUI.Box(new Rect(12,12,Screen.width-24,116),title+" · 花瓣探索\n"+
            (s.key?"花钥已取得":"目标：寻找花钥")+"  |  "+(s.door?"花锁已开":"花锁未开")+"  |  "+(s.shortcut?"近路已开":"近路未开")+
            "\nWASD移动/拖动翻花 · Q换配色 · 右Shift切换 · R重置本房 · Esc返回 · M地图\n"+Objective(s),style);
        if(message!="") GUI.Box(new Rect(20,Screen.height-70,Screen.width-40,48),message,style);
        if(showMap) DrawMap(style,s);
        foreach(var exit in exits)
        {
            if(Camera.main==null) break;
            var p=Camera.main.WorldToScreenPoint(exit.position);
            GUI.Label(new Rect(p.x-100,Screen.height-p.y-30,200,30),exit.label,new GUIStyle(style){fontSize=16});
        }
        if(transitioning) GUI.Box(new Rect(0,0,Screen.width,Screen.height),"翻过一片花瓣……",style);
    }
    string Objective(FanhuaExplorationProgress.Data state)
    {
        switch(roomId)
        {
            case "Petal01_A": return "沿右侧青色出口进入中庭";
            case "Petal01_B": return state.key ? "花钥已取得：前往南侧花锁门" : "南侧门需要花钥：先向北探索回廊";
            case "Petal01_C": return state.corridorOpen ? "回廊机关已解开：可自由往返中庭与藏钥花台" : "站在翻花右侧向右拉开，让黄色纸面压住花纹，再去右侧出口";
            case "Petal01_D": return state.key ? "从南侧开启近路，回中庭开门" : "找到并走近金色花钥，再从南侧开启近路";
            case "Petal01_E": return "花锁已解开：从右侧进入盛放庭院";
            default: return "拉开翻花压住黄色花纹，再走向右侧粉色盛放标记";
        }
    }
    void DrawMap(GUIStyle style,FanhuaExplorationProgress.Data state)
    {
        float y=Mathf.Max(140,Screen.height-260);
        GUI.Box(new Rect(12,y,260,185),"",style);
        var small=new GUIStyle(style){fontSize=14};
        GUI.Label(new Rect(18,y+4,245,25),"寻钥花瓣 · M收起",small);
        var nodes=new[]{new Vector2(38,86),new Vector2(112,86),new Vector2(112,40),new Vector2(205,40),new Vector2(112,140),new Vector2(205,140)};
        int[,] edges={{0,1},{1,2},{2,3},{1,4},{4,5},{1,3}};
        Color saved=GUI.color;
        for(int i=0;i<6;i++)
        {
            int a=edges[i,0],b=edges[i,1];
            if((state.visited&(1<<a))==0 || (state.visited&(1<<b))==0) continue;
            GUI.color=i==5&&!state.shortcut || i==3&&!state.door ? new Color(.7f,.45f,.65f) : new Color(.45f,.7f,.6f);
            Vector2 start=nodes[a]+new Vector2(12,y+12),end=nodes[b]+new Vector2(12,y+12);
            GUI.DrawTexture(new Rect(Mathf.Min(start.x,end.x),start.y,Mathf.Max(2,Mathf.Abs(start.x-end.x)),2),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(end.x,Mathf.Min(start.y,end.y),2,Mathf.Max(2,Mathf.Abs(start.y-end.y))),Texture2D.whiteTexture);
        }
        for(int i=0;i<6;i++)
        {
            bool seen=(state.visited&(1<<i))!=0;
            GUI.color=roomId[8]=='A'+i ? new Color(1,.8f,.35f) : seen?Color.white:new Color(.6f,.6f,.6f);
            GUI.Box(new Rect(nodes[i].x-10,y+nodes[i].y,44,25),seen?((char)('A'+i)).ToString():"?",small);
        }
        GUI.color=saved;
    }
    void OnDestroy() { if(font!=null) Destroy(font); }
}
