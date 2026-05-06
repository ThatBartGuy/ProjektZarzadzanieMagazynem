using Microsoft.Maui.Graphics;

namespace MASI
{
  public class GraphDrawable : IDrawable
  {
    public List<WarehouseNode> Nodes { get; set; } = new();
    public List<WarehouseEdge> Edges { get; set; } = new();
    public bool HidePaths { get; set; } = false;
    public int GridSize { get; set; } = 40;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
      canvas.StrokeColor = Colors.DarkGray.WithAlpha(0.2f);
      canvas.StrokeSize = 1;
      canvas.StrokeDashPattern = new float[] { 4, 4 };
      for (float x = 0; x <= dirtyRect.Width; x += GridSize) canvas.DrawLine(x, 0, x, dirtyRect.Height);
      for (float y = 0; y <= dirtyRect.Height; y += GridSize) canvas.DrawLine(0, y, dirtyRect.Width, y);
      canvas.StrokeDashPattern = null;

      canvas.StrokeColor = Colors.Black;
      canvas.StrokeSize = 2;
      canvas.DrawRectangle(0, 0, dirtyRect.Width, dirtyRect.Height);

      foreach (var edge in Edges)
      {
        PathF path = new PathF();
        path.MoveTo(edge.Start.X, edge.Start.Y);
        foreach (var wp in edge.Waypoints) path.LineTo((float)wp.X, (float)wp.Y);
        path.LineTo(edge.End.X, edge.End.Y);

        canvas.StrokeColor = edge.IsSelected ? Colors.Orange : Colors.Gray;
        canvas.StrokeSize = edge.IsSelected ? 4 : 2;
        canvas.DrawPath(path);

        if (edge.IsSelected)
        {
          canvas.FillColor = Colors.Orange;
          canvas.StrokeColor = Colors.Black;
          foreach (var wp in edge.Waypoints)
          {
            canvas.FillCircle((float)wp.X, (float)wp.Y, 8);
            canvas.DrawCircle((float)wp.X, (float)wp.Y, 8);
          }
        }
      }

      // 4. Węzły
      foreach (var node in Nodes)
      {
        if (node is PathNode && HidePaths) continue;

        canvas.FillColor = node.DefaultColor;
        if (node.IsSelected)
        {
          canvas.StrokeColor = Colors.Black;
          canvas.StrokeSize = 4;
          canvas.DrawCircle(node.X, node.Y, 12);
        }
        canvas.FillCircle(node.X, node.Y, 10);
      }
    }
  }
}
