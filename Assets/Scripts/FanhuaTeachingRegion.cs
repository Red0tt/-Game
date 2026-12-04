using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Rooms share world space: one player, one simulation, both sides visible during the camera push.
public sealed class FanhuaTeachingRegion : MonoBehaviour
{
    [Serializable] public sealed class Room
    {
        public string title, instruction;
        public RectInt cells;
        public Vector3 focus, checkpoint;
        public int left=-1,right=-1,up=-1,down=-1;
    }
    public Room[] rooms=Array.Empty<Room>();
    public PrototypeCamera roomCamera;
    public PrototypePressureGate contactGate;
    [Range(.1f,1f)] public float scrollDuration=.42f;
    public int CurrentRoom { get; private set; }
    public bool Scrolling { get; private set; }
    public float ScrollProgress { get; private set; }
    public int ScrollCount { get; private set; }
    PrototypePlayer player;
    Font font;
    string notice;
    bool completed;
    void Start()
    {
        player=GetComponent<PrototypePlayer>();
        font=PrototypePlayer.CreateChineseHudFont(20);
        roomCamera.SetRoomFocus(rooms[0].focus);
    }
    public bool TryCrossGridBoundary(Vector3 position,Vector3 step)
    {
        if(Scrolling)return true;
        var next=Vector2Int.RoundToInt(new Vector2(position.x+step.x,position.z+step.z));
        var room=rooms[CurrentRoom];
        if(room.cells.Contains(next))return false;
        int target=next.x<room.cells.xMin?room.left:next.x>=room.cells.xMax?room.right:next.y<room.cells.yMin?room.down:room.up;
        if(target<0)
        {
            if(CurrentRoom==rooms.Length-1 && next.x>=room.cells.xMax) Complete();
            return true;
        }
        Vector3 destination=position+step;
        if(!player.CanCrossTeachingSeam(destination)) { notice="先回到边缘的安全纸路，再跨过去";return true; }
        StartCoroutine(Scroll(target,position,destination));return true;
    }
    public bool TryCrossPlatformBoundary()
    {
        if(Scrolling)return true;
        var position=player.GetComponent<Rigidbody>().position;var room=rooms[CurrentRoom];
        int target=-1;
        if(position.x<room.cells.xMin-.5f)target=room.left;
        else if(position.x>room.cells.xMax-.5f)target=room.right;
        else return false;
        if(target<0)
        {
            if(CurrentRoom==rooms.Length-1&&position.x>room.cells.xMax-.5f)Complete();
            return false;
        }
        // Continue from the same world position and preserve velocity/mode.
        StartCoroutine(Scroll(target,position,position));return true;
    }
    IEnumerator Scroll(int target,Vector3 start,Vector3 destination)
    {
        Scrolling=true;ScrollProgress=0;notice=null;
        player.BeginRoomScroll();
        Vector3 from=rooms[CurrentRoom].focus,to=rooms[target].focus;
        float elapsed=0;
        while(elapsed<scrollDuration)
        {
            elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f);ScrollProgress=Mathf.Clamp01(elapsed/scrollDuration);
            float t=Mathf.SmoothStep(0,1,ScrollProgress);
            roomCamera.SetRoomFocus(Vector3.Lerp(from,to,t));
            player.MoveDuringRoomScroll(Vector3.Lerp(start,destination,t));
            yield return null;
        }
        CurrentRoom=target;roomCamera.SetRoomFocus(to);
        // Keep the crossed row for grid checkpoints if it has safe floor; otherwise use authored ground.
        Vector3 checkpoint=rooms[target].checkpoint;
        if(player.Mode==PlayerMode.Grid)checkpoint=destination;
        player.FinishRoomScroll(destination,checkpoint);
        ScrollProgress=1;ScrollCount++;Scrolling=false;
    }
    void Complete()
    {
        if(completed)return;
        completed=true;PlayerPrefs.SetInt("Fanhua.TeachingScroll.Completed",1);PlayerPrefs.Save();
        notice="连续教学完成 · Enter 返回翻花大地图 · 也可以原路回看";
    }
    void Update()
    {
        if(completed&&Input.GetKeyDown(KeyCode.Return))SceneManager.LoadScene("FanhuaWorldMap");
    }
    string Instruction()
    {
        if(CurrentRoom==2 && contactGate!=null && contactGate.IsOpen)
            return "门已开：向上离开纸端，把纸留在花纹上，再向右穿过门走到边缘";
        return rooms[CurrentRoom].instruction;
    }
    void OnGUI()
    {
        if(font==null||rooms.Length==0)return;
        float scale=Mathf.Min(Screen.width/1000f,Screen.height/620f);
        var matrix=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        var style=new GUIStyle(GUI.skin.box){font=font,fontSize=20,alignment=TextAnchor.MiddleCenter,wordWrap=true};
        float width=Screen.width/scale;
        GUI.Box(new Rect(12,12,width-24,90),$"{CurrentRoom+1}/{rooms.Length} · {rooms[CurrentRoom].title}\n{Instruction()}",style);
        GUI.Box(new Rect(12,Screen.height/scale-54,width-24,42),notice??"WASD 移动/贴边拉花　右Shift 切换形态　空格 跳　Q 换色　Z 撤销　R 重试本房　Esc 大地图",new GUIStyle(style){fontSize=16});
        GUI.matrix=matrix;
    }
    void OnDestroy(){if(font!=null)Destroy(font);}
}
