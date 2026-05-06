namespace MASI
{
  public abstract class WarehouseNode
  {
    public float X { get; set; }
    public float Y { get; set; }
    public bool IsSelected { get; set; }
    public abstract string TypeName { get; }
    public abstract Color DefaultColor { get; }
  }

  public class PathNode : WarehouseNode
  {
    public override string TypeName => "Ścieżka";
    public override Color DefaultColor => Colors.Red;
  }

  public class ShelfNode : WarehouseNode
  {
    public override string TypeName => "Półka";
    public override Color DefaultColor => Colors.Blue;
  }

  public class StairsNode : WarehouseNode
  {
    public override string TypeName => "Schody";
    public override Color DefaultColor => Colors.Green;
  }

  public class LoadingNode : WarehouseNode
  {
    public override string TypeName => "Strefa ładowania";
    public override Color DefaultColor => Colors.Orange;
  }
}
