using UnityEngine;

public sealed class PrototypePressureGate : MonoBehaviour
{
    [SerializeField] private Transform plate;
    [SerializeField] private Transform flowerPlate;
    [SerializeField] private Transform stonePlate;
    [SerializeField] private bool acceptAnyPaper;
    [SerializeField] private Transform closePlate;
    public bool ClosePressed { get; private set; }
    [SerializeField] private BoxCollider door;
    [SerializeField] private Renderer doorVisual;

    [SerializeField] private Transform[] pairedMaterialPlates = new Transform[0];

    [SerializeField] private bool requireStoneAndPaperPair=true;
    [SerializeField] private BoxCollider[] linkedDoors=new BoxCollider[0];

    private bool permanentlyOpen;
    public void KeepOpen()
    {
        permanentlyOpen=true;
        SetDoorOpen(true);
    }

    private static readonly int Pressed = Shader.PropertyToID("_Pressed");
    private MaterialPropertyBlock plateProperties;

    public bool PaperPressed { get; private set; }
    public bool StonePressed { get; private set; }
    internal bool OwnsDoor(BoxCollider shape) => door == shape || System.Array.IndexOf(linkedDoors, shape) >= 0;
    public bool IsOpen => !door.enabled;

    internal void Refresh(PrototypePushBox[] boxes, PrototypeFanhua[] flowers)
    {
        if(pairedMaterialPlates.Length==2)
        {
            var level=transform.root.GetComponentInChildren<PrototypeWaterLevel>();
            var paper=new bool[2];var stone=new bool[2];
            for(int i=0;i<2;i++)
            {
                var p=pairedMaterialPlates[i];var cell=Vector2Int.RoundToInt(new Vector2(p.position.x,p.position.z));
                paper[i]=System.Array.Exists(flowers,f=>f.PressesPlate(cell));
                stone[i]=level!=null && level.ContainsStone(cell);
                if(p.TryGetComponent<Renderer>(out var visual))
                {
                    var props=new MaterialPropertyBlock();visual.GetPropertyBlock(props);
                    props.SetColor("_Color",paper[i]||stone[i]?new Color(.35f,1f,.65f):new Color(.04f,.33f,.28f));visual.SetPropertyBlock(props);
                }
            }
            PaperPressed=paper[0]||paper[1];StonePressed=stone[0]||stone[1];ClosePressed=false;
            bool paired=requireStoneAndPaperPair ? paper[0]&&stone[1] || stone[0]&&paper[1] : (paper[0]||stone[0])&&(paper[1]||stone[1]);
            SetDoorOpen(paired);return;
        }
        bool boxPressed = false;
        foreach (PrototypePushBox box in boxes)
        {
            if (plate == null)
                break;
            Vector3 offset = box.Position - plate.position;
            if (Mathf.Abs(offset.x) < 0.15f && Mathf.Abs(offset.z) < 0.15f)
            {
                boxPressed = true;
                break;
            }
        }
        bool flowerPressed = false;
        if (flowerPlate != null)
        {
            var cell = Vector2Int.RoundToInt(new Vector2(flowerPlate.position.x, flowerPlate.position.z));
            flowerPressed = System.Array.Exists(flowers, flower => acceptAnyPaper ? flower.Axis!=0 && flower.OverlapsPaper(cell) : flower.PressesPlate(cell));
        }
        PaperPressed=flowerPressed;
        StonePressed=false;
        bool open = plate == null ? flowerPressed : boxPressed && (flowerPlate == null || flowerPressed);
        if(stonePlate!=null)
        {
            bool pressed=false;
            var level=transform.root.GetComponentInChildren<PrototypeWaterLevel>();
            if(level!=null&&level.Simulation!=null)
            {
                var cell=Vector2Int.RoundToInt(new Vector2(stonePlate.position.x,stonePlate.position.z));
                foreach(var stone in level.Simulation.StoneCells)if(stone==cell){pressed=true;break;}
            }
            StonePressed=pressed;
            open=(flowerPlate==null&&plate==null?true:open)&&pressed;
            UpdatePlateVisual(stonePlate,pressed);
        }
        ClosePressed=false;
        if(closePlate!=null)
        {
            var cell=Vector2Int.RoundToInt(new Vector2(closePlate.position.x,closePlate.position.z));
            ClosePressed=System.Array.Exists(flowers,flower=>flower.Axis!=0&&flower.OverlapsPaper(cell));
            open &= !ClosePressed;
            UpdatePlateVisual(closePlate,ClosePressed);
        }
        SetDoorOpen(open);

        if (plate != null)
            UpdatePlateVisual(plate, boxPressed);
        if (flowerPlate != null)
            UpdatePlateVisual(flowerPlate, flowerPressed);
    }

    private void SetDoorOpen(bool open)
    {
        open |= permanentlyOpen;
        door.enabled=!open;doorVisual.enabled=!open;
        foreach(var linked in linkedDoors)
        {
            if(linked==null)continue;linked.enabled=!open;
            if(linked.TryGetComponent<Renderer>(out var visual))visual.enabled=!open;
        }
    }
    private void UpdatePlateVisual(Transform target, bool pressed)
    {
        if (!target.TryGetComponent(out Renderer visual) ||
            visual.sharedMaterial == null || !visual.sharedMaterial.HasProperty(Pressed))
            return;

        if (plateProperties == null)
            plateProperties = new MaterialPropertyBlock();
        visual.GetPropertyBlock(plateProperties);
        plateProperties.SetFloat(Pressed, pressed ? 1f : 0f);
        visual.SetPropertyBlock(plateProperties);
    }
}
