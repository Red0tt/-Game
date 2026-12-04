using System;
using UnityEngine;

// Region progress is separate from the player's temporary undo/reset snapshots.
public static class FanhuaExplorationProgress
{
    const string SaveKey = "Fanhua.Exploration.Petal01.v1";
    [Serializable] public sealed class Data
    {
        public int version = 1;
        public bool key, door, shortcut, complete, corridorOpen;
        public int visited;
        public string room = "Petal01_A";
        public Vector3 spawn = new Vector3(0,.7f,0);
    }
    static Data current;
    public static Data Current
    {
        get
        {
            if (current != null) return current;
            try { current = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(SaveKey, "")); }
            catch (ArgumentException) { current = null; }
            if(current == null || current.version != 1) current = new Data();
            if (!ValidRoom(current.room) || !Finite(current.spawn.x) || !Finite(current.spawn.z) ||
                Mathf.Abs(current.spawn.x)>5 || Mathf.Abs(current.spawn.z)>5)
            { current.room="Petal01_A"; current.spawn=new Vector3(0,.7f,0); }
            current.spawn.y=.7f;
            return current;
        }
    }
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    public static bool ValidRoom(string room) => room != null && room.Length==9 && room.StartsWith("Petal01_") && room[8]>='A' && room[8]<='F';
    public static void Save() { PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(Current)); PlayerPrefs.Save(); }
    public static void Checkpoint(string room, Vector3 spawn)
    { Current.room=room; Current.spawn=spawn; Save(); }
}
