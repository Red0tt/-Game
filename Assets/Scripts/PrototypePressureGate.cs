using UnityEngine;

public sealed class PrototypePressureGate : MonoBehaviour
{
    [SerializeField] private Transform plate;
    [SerializeField] private Transform flowerPlate;
    [SerializeField] private Transform stonePlate;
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

    internal void Refresh(PrototypePushBox[] boxes, PrototypeFanhua[] flowers, PrototypeFallingBlock[] fallingBlocks = null)
    {
        if(pairedMaterialPlates.Length>0)
        {
            var level=transform.root.GetComponentInChildren<PrototypeWaterLevel>();
            Transform paperPlate=null, stonePlatePressed=null;
            bool allPressed=true, hasDistinctPair=false;
            PaperPressed=false;StonePressed=false;ClosePressed=false;
            foreach(var materialPlate in pairedMaterialPlates)
            {
                if(materialPlate==null)
                {
                    allPressed=false;
                    continue;
                }

                var cell=Vector2Int.RoundToInt(new Vector2(materialPlate.position.x,materialPlate.position.z));
                bool paper=System.Array.Exists(flowers,f=>f.PressesPlate(cell));
                bool stone=level!=null&&level.ContainsStone(cell);
                PaperPressed|=paper;
                StonePressed|=stone;
                allPressed&=paper||stone;
                hasDistinctPair|=(paper&&stonePlatePressed!=null&&stonePlatePressed!=materialPlate)
                    ||(stone&&paperPlate!=null&&paperPlate!=materialPlate);
                if(paper&&paperPlate==null)paperPlate=materialPlate;
                if(stone&&stonePlatePressed==null)stonePlatePressed=materialPlate;

                if(materialPlate.TryGetComponent<Renderer>(out var visual))
                {
                    if(plateProperties==null)plateProperties=new MaterialPropertyBlock();
                    visual.GetPropertyBlock(plateProperties);
                    plateProperties.SetColor("_Color",paper||stone?new Color(.35f,1f,.65f):new Color(.04f,.33f,.28f));
                    visual.SetPropertyBlock(plateProperties);
                }
            }
            bool needsPair=requireStoneAndPaperPair&&pairedMaterialPlates.Length>1;
            SetDoorOpen(allPressed&&(!needsPair||hasDistinctPair));
            return;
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
        bool paperOnBoxPlate = false;
        if (plate != null)
        {
            var position = new Vector2(plate.position.x, plate.position.z);
            var cell = Vector2Int.RoundToInt(position);
            paperOnBoxPlate = System.Array.Exists(flowers, flower => flower.PressesPlate(cell));
            boxPressed |= fallingBlocks != null && System.Array.Exists(fallingBlocks, block =>
                block.CurrentState.Gray && !block.CurrentState.Lost &&
                (block.CurrentState.Position - position).sqrMagnitude < .0225f);
        }
        bool flowerPressed = false;
        if (flowerPlate != null)
        {
            var cell = Vector2Int.RoundToInt(new Vector2(flowerPlate.position.x, flowerPlate.position.z));
            flowerPressed = System.Array.Exists(flowers, flower => flower.PressesPlate(cell));
        }
        PaperPressed=flowerPressed || paperOnBoxPlate;
        StonePressed=false;
        bool open = plate == null ? flowerPressed : (boxPressed || paperOnBoxPlate) && (flowerPlate == null || flowerPressed);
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
            ClosePressed=System.Array.Exists(flowers,flower=>flower.PressesPlate(cell));
            open &= !ClosePressed;
            UpdatePlateVisual(closePlate,ClosePressed);
        }
        SetDoorOpen(open);

        if (plate != null)
            UpdatePlateVisual(plate, boxPressed || paperOnBoxPlate);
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
