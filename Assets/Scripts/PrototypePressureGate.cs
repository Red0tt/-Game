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

    private static readonly int Pressed = Shader.PropertyToID("_Pressed");
    private MaterialPropertyBlock plateProperties;

    public bool PaperPressed { get; private set; }
    public bool StonePressed { get; private set; }
    public bool IsOpen => !door.enabled;

    internal void Refresh(PrototypePushBox[] boxes, PrototypeFanhua[] flowers)
    {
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
        door.enabled = !open;
        doorVisual.enabled = !open;

        if (plate != null)
            UpdatePlateVisual(plate, boxPressed);
        if (flowerPlate != null)
            UpdatePlateVisual(flowerPlate, flowerPressed);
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
