using Microsoft.Maui.Graphics;

namespace MASI
{
  public class WarehouseEdge
  {
    public WarehouseNode Start { get; set; }
    public WarehouseNode End { get; set; }
    public List<Point> Waypoints { get; set; } = new();
    public bool IsSelected { get; set; }

    public WarehouseEdge(WarehouseNode start, WarehouseNode end)
    {
      Start = start;
      End = end;
    }
  }
}
