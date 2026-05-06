using Microsoft.Maui.Graphics;

namespace MASI
{
  public partial class MainPage : ContentPage
  {
    private GraphDrawable _graphLogic;
    private WarehouseNode? _selectedNode = null;
    private WarehouseEdge? _selectedEdge = null;
    private WarehouseNode? _lastCreatedNode = null;
    private int? _selectedWaypointIndex = null;
    private bool _isDragging = false;
    private bool _isDraggingGroup = false;
    private Point _dragStartPos;
    private const int GridStep = 40;

    public MainPage()
    {
      InitializeComponent();
      _graphLogic = new GraphDrawable { GridSize = GridStep };
      MapCanvas.Drawable = _graphLogic;

      var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
      doubleTap.Tapped += OnCanvasDoubleTapped;
      MapCanvas.GestureRecognizers.Add(doubleTap);

      this.Loaded += (s, e) => MapCanvas.Invalidate();
    }

    private void OnPointerPressed(object sender, PointerEventArgs e)
    {
      var pos = e.GetPosition(MapCanvas);
      if (!pos.HasValue) return;

      float targetX = (float)pos.Value.X;
      float targetY = (float)pos.Value.Y;

      if (GridSnappingCb.IsChecked)
      {
        targetX = (float)(Math.Round(targetX / GridStep) * GridStep);
        targetY = (float)(Math.Round(targetY / GridStep) * GridStep);
      }

      bool isCtrlPressed = false;
#if WINDOWS
            isCtrlPressed = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
#endif

      if (_isDragging || _isDraggingGroup)
      {
        _isDragging = false; _isDraggingGroup = false; _selectedWaypointIndex = null;
        MapCanvas.Invalidate(); return;
      }

      if (_selectedEdge != null && !isCtrlPressed)
      {
        for (int i = 0; i < _selectedEdge.Waypoints.Count; i++)
        {
          if (Math.Abs(_selectedEdge.Waypoints[i].X - pos.Value.X) < 20 && Math.Abs(_selectedEdge.Waypoints[i].Y - pos.Value.Y) < 20)
          {
            _selectedWaypointIndex = i; _isDragging = true;
            MapCanvas.Invalidate(); return;
          }
        }
      }

      var clickedNode = _graphLogic.Nodes.FirstOrDefault(n => n.X == targetX && n.Y == targetY);
      if (clickedNode != null)
      {
        if (clickedNode.IsSelected && EditModeCb.IsChecked && !isCtrlPressed)
        {
          _isDraggingGroup = true;
          _dragStartPos = pos.Value;
        }
        else HandleNodeInteraction(clickedNode, isCtrlPressed);
      }
      else
      {
        if (EditModeCb.IsChecked) TrySelectEdge((float)pos.Value.X, (float)pos.Value.Y, isCtrlPressed);
        else CreateNewNode(targetX, targetY);
      }
      _graphLogic.HidePaths = HidePathsCb.IsChecked;
      MapCanvas.Invalidate();
    }

    private void OnPointerMoved(object sender, PointerEventArgs e)
    {
      var pos = e.GetPosition(MapCanvas);
      if (!pos.HasValue) return;

      float currentX = (float)pos.Value.X;
      float currentY = (float)pos.Value.Y;

      if (GridSnappingCb.IsChecked)
      {
        currentX = (float)(Math.Round(currentX / GridStep) * GridStep);
        currentY = (float)(Math.Round(currentY / GridStep) * GridStep);
      }

      if (_isDraggingGroup)
      {
        float dx = (float)(Math.Round((pos.Value.X - _dragStartPos.X) / (GridSnappingCb.IsChecked ? GridStep : 1)) * (GridSnappingCb.IsChecked ? GridStep : 1));
        float dy = (float)(Math.Round((pos.Value.Y - _dragStartPos.Y) / (GridSnappingCb.IsChecked ? GridStep : 1)) * (GridSnappingCb.IsChecked ? GridStep : 1));

        if (dx != 0 || dy != 0)
        {
          foreach (var n in _graphLogic.Nodes.Where(node => node.IsSelected)) { n.X += dx; n.Y += dy; }
          _dragStartPos = new Point(_dragStartPos.X + dx, _dragStartPos.Y + dy);
          MapCanvas.Invalidate();
        }
      }
      else if (_isDragging)
      {
        if (_selectedWaypointIndex.HasValue && _selectedEdge != null)
          _selectedEdge.Waypoints[_selectedWaypointIndex.Value] = new Point(currentX, currentY);
        else if (_selectedNode != null) { _selectedNode.X = currentX; _selectedNode.Y = currentY; }
        MapCanvas.Invalidate();
      }
    }

    private void HandleNodeInteraction(WarehouseNode clickedNode, bool isMulti)
    {
      if (isMulti) { clickedNode.IsSelected = !clickedNode.IsSelected; _selectedNode = null; }
      else
      {
        if (_selectedNode == null) { ClearSelection(); _selectedNode = clickedNode; _selectedNode.IsSelected = true; }
        else if (_selectedNode == clickedNode) _isDragging = true;
        else { if (!EditModeCb.IsChecked) AddEdge(_selectedNode, clickedNode); ClearSelection(); }
      }
    }

    private void CreateNewNode(float x, float y)
    {
      ClearSelection();
      WarehouseNode newNode = ShelfRb.IsChecked ? new ShelfNode() : StairsRb.IsChecked ? new StairsNode() : LoadingRb.IsChecked ? new LoadingNode() : new PathNode();
      newNode.X = x; newNode.Y = y;
      _graphLogic.Nodes.Add(newNode);
      SplitEdgeIfNecessary(newNode);
      if (ConnectNodesCb.IsChecked && _lastCreatedNode != null) AddEdge(_lastCreatedNode, newNode);
      _lastCreatedNode = newNode;
    }

    private void SplitEdgeIfNecessary(WarehouseNode newNode)
    {
      var edgeToSplit = _graphLogic.Edges.FirstOrDefault(e => IsPointNearAnySegment(newNode.X, newNode.Y, e));
      if (edgeToSplit != null)
      {
        int idx = FindInsertionIndex(edgeToSplit, newNode.X, newNode.Y);
        if (idx != -1)
        {
          var p1 = new WarehouseEdge(edgeToSplit.Start, newNode) { Waypoints = edgeToSplit.Waypoints.Take(idx).ToList() };
          var p2 = new WarehouseEdge(newNode, edgeToSplit.End) { Waypoints = edgeToSplit.Waypoints.Skip(idx).ToList() };
          _graphLogic.Edges.Add(p1); _graphLogic.Edges.Add(p2); _graphLogic.Edges.Remove(edgeToSplit);
        }
      }
    }

    private void TrySelectEdge(float x, float y, bool isMulti)
    {
      var edge = _graphLogic.Edges.FirstOrDefault(e => IsPointNearAnySegment(x, y, e));
      if (edge != null) { if (!isMulti) ClearSelection(); edge.IsSelected = !edge.IsSelected; _selectedEdge = edge.IsSelected ? edge : null; }
      else if (!isMulti) ClearSelection();
    }

    private void ClearSelection()
    {
      foreach (var n in _graphLogic.Nodes) n.IsSelected = false;
      foreach (var e in _graphLogic.Edges) e.IsSelected = false;
      _selectedNode = null; _selectedEdge = null;
    }

    private bool IsPointNearAnySegment(float px, float py, WarehouseEdge edge)
    {
      var p = new List<Point> { new Point(edge.Start.X, edge.Start.Y) };
      p.AddRange(edge.Waypoints); p.Add(new Point(edge.End.X, edge.End.Y));
      for (int i = 0; i < p.Count - 1; i++)
        if (IsPointNearLine(px, py, (float)p[i].X, (float)p[i].Y, (float)p[i + 1].X, (float)p[i + 1].Y)) return true;
      return false;
    }

    private bool IsPointNearLine(float px, float py, float x1, float y1, float x2, float y2)
    {
      float lenSq = (float)(Math.Pow(x2 - x1, 2) + Math.Pow(y2 - y1, 2));
      if (lenSq == 0) return false;
      float t = Math.Max(0, Math.Min(1, ((px - x1) * (x2 - x1) + (py - y1) * (y2 - y1)) / lenSq));
      return Math.Sqrt(Math.Pow(px - (x1 + t * (x2 - x1)), 2) + Math.Pow(py - (y1 + t * (y2 - y1)), 2)) < 15f;
    }

    private int FindInsertionIndex(WarehouseEdge edge, float px, float py)
    {
      var p = new List<Point> { new Point(edge.Start.X, edge.Start.Y) };
      p.AddRange(edge.Waypoints); p.Add(new Point(edge.End.X, edge.End.Y));
      for (int i = 0; i < p.Count - 1; i++)
        if (IsPointNearLine(px, py, (float)p[i].X, (float)p[i].Y, (float)p[i + 1].X, (float)p[i + 1].Y)) return i;
      return -1;
    }

    private void AddEdge(WarehouseNode start, WarehouseNode end)
    {
      if (start == end || _graphLogic.Edges.Any(e => (e.Start == start && e.End == end) || (e.Start == end && e.End == start))) return;
      _graphLogic.Edges.Add(new WarehouseEdge(start, end));
    }

    private void OnCanvasDoubleTapped(object? sender, TappedEventArgs e)
    {
      var pos = e.GetPosition(MapCanvas);
      if (pos.HasValue && _selectedEdge != null)
      {
        float sx = (float)pos.Value.X;
        float sy = (float)pos.Value.Y;
        if (GridSnappingCb.IsChecked) { sx = (float)(Math.Round(sx / GridStep) * GridStep); sy = (float)(Math.Round(sy / GridStep) * GridStep); }
        int idx = FindInsertionIndex(_selectedEdge, (float)pos.Value.X, (float)pos.Value.Y);
        if (idx != -1) _selectedEdge.Waypoints.Insert(idx, new Point(sx, sy));
        else _selectedEdge.Waypoints.Add(new Point(sx, sy));
        MapCanvas.Invalidate();
      }
    }

    private void OnDeleteClicked(object sender, EventArgs e)
    {
      var nodesToRemove = _graphLogic.Nodes.Where(n => n.IsSelected).ToList();
      foreach (var n in nodesToRemove) { _graphLogic.Edges.RemoveAll(edge => edge.Start == n || edge.End == n); _graphLogic.Nodes.Remove(n); if (_lastCreatedNode == n) _lastCreatedNode = null; }
      var edgesToRemove = _graphLogic.Edges.Where(edge => edge.IsSelected).ToList();
      foreach (var edge in edgesToRemove) _graphLogic.Edges.Remove(edge);
      ClearSelection();
      MapCanvas.Invalidate();
    }

    private void OnFilterChanged(object sender, CheckedChangedEventArgs e)
    {
      if (_graphLogic != null)
      {
        _graphLogic.HidePaths = HidePathsCb.IsChecked;

        MapCanvas.Invalidate();
      }
    }
  }
}
