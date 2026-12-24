using Godot;

namespace AstralForge.Editor;

/// <summary>
/// Interactive 2D sketch editor. Closed profiles are stored as polygon contours;
/// circles are tessellated into editable polygon vertices for the current preview kernel.
/// </summary>
public partial class SketchCanvas : Control
{
    public enum SketchTool { Pen, Line, Rectangle, Circle, Ellipse, Select }

    private const float PixelsPerMetre = 70f;
    private readonly List<Vector2> _points = [];
    private Vector2 _cursor;
    private Vector2 _dragOrigin;
    private Vector2 _dragPointOrigin;
    private int _draggedPoint = -1;
    private bool _shapeDragging;
    private bool _lineDragging;
    private SketchTool _tool = SketchTool.Pen;
    private float _segmentLength;
    private float _shapeWidth;
    private float _shapeHeight;
    private float _shapeRadius;

    public event Action? FinishRequested;
    public event Action? CancelRequested;
    public IReadOnlyList<Vector2> Points => _points;
    public SketchTool ActiveTool => _tool;
    public float SegmentLength => _segmentLength;

    public void SetSegmentLength(float metres)
    {
        _segmentLength = Mathf.Max(0f, metres);
        QueueRedraw();
    }

    public void SetShapeDimensions(float width, float height, float radius)
    {
        _shapeWidth = Mathf.Max(0f, width);
        _shapeHeight = Mathf.Max(0f, height);
        _shapeRadius = Mathf.Max(0f, radius);
        if (_shapeDragging) UpdateDragShape(_cursor);
        QueueRedraw();
    }

    public SketchCanvas()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        FocusMode = FocusModeEnum.All;
        Visible = false;
    }

    public void SetTool(SketchTool tool)
    {
        _tool = tool;
        _draggedPoint = -1;
        _shapeDragging = false;
        _lineDragging = false;
        QueueRedraw();
    }

    public void Begin(IEnumerable<Vector2>? initialPoints = null, SketchTool tool = SketchTool.Pen)
    {
        _points.Clear();
        if (initialPoints is not null) _points.AddRange(initialPoints);
        _tool = tool;
        _draggedPoint = -1;
        _shapeDragging = false;
        _lineDragging = false;
        _cursor = Size * 0.5f;
        Visible = true;
        MouseFilter = MouseFilterEnum.Stop;
        QueueRedraw();
        GrabFocus();
    }

    public void End()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        _points.Clear();
        _draggedPoint = -1;
        _shapeDragging = false;
        _lineDragging = false;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouse)
        {
            if (mouse.ButtonIndex == MouseButton.Left && mouse.Pressed)
            {
                _cursor = mouse.Position;
                if (_tool == SketchTool.Select)
                {
                    _draggedPoint = FindPointNear(mouse.Position);
                    if (_draggedPoint < 0)
                    {
                        _points.Add(SketchPoint(mouse.Position, Input.IsKeyPressed(Key.Shift)));
                        _draggedPoint = _points.Count - 1;
                    }
                    _dragPointOrigin = _points[_draggedPoint];
                }
                else if (_tool == SketchTool.Line)
                {
                    _dragOrigin = _points.Count > 0 ? _points[^1] : SnapToGrid(ToSketch(mouse.Position));
                    _lineDragging = true;
                }
                else if (_tool is SketchTool.Rectangle or SketchTool.Circle or SketchTool.Ellipse)
                {
                    _dragOrigin = SnapToGrid(ToSketch(mouse.Position));
                    _shapeDragging = true;
                    _points.Clear();
                }
                else
                {
                    _points.Add(SketchPoint(mouse.Position, mouse.ShiftPressed));
                }
                QueueRedraw();
                AcceptEvent();
            }
            else if (mouse.ButtonIndex == MouseButton.Left && !mouse.Pressed)
            {
                if (_shapeDragging)
                {
                    UpdateDragShape(mouse.Position);
                    _shapeDragging = false;
                }
                if (_lineDragging)
                {
                    var end = GetSegmentEndpoint(_dragOrigin, mouse.Position, Input.IsKeyPressed(Key.Shift));
                    if (_dragOrigin.DistanceTo(end) >= 0.05f)
                    {
                        if (_points.Count == 0) _points.Add(_dragOrigin);
                        _points.Add(end);
                    }
                    _lineDragging = false;
                }
                _draggedPoint = -1;
                QueueRedraw();
                AcceptEvent();
            }
            else if (mouse.ButtonIndex == MouseButton.Right && mouse.Pressed && _points.Count > 0)
            {
                _points.RemoveAt(_points.Count - 1);
                QueueRedraw();
                AcceptEvent();
            }
        }
        else if (@event is InputEventMouseMotion motion)
        {
            _cursor = motion.Position;
            if (_draggedPoint >= 0)
                _points[_draggedPoint] = ConstrainFrom(_dragPointOrigin, SnapToGrid(ToSketch(motion.Position)), Input.IsKeyPressed(Key.Shift));
            else if (_shapeDragging)
                UpdateDragShape(motion.Position);
            QueueRedraw();
        }
        else if (@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (key.Keycode == Key.Enter || key.Keycode == Key.KpEnter)
            {
                FinishRequested?.Invoke();
                AcceptEvent();
            }
            else if (key.Keycode == Key.Escape)
            {
                CancelRequested?.Invoke();
                AcceptEvent();
            }
            else if (key.Keycode == Key.Backspace && _points.Count > 0)
            {
                _points.RemoveAt(_points.Count - 1);
                QueueRedraw();
                AcceptEvent();
            }
        }
    }

    private Vector2 SketchPoint(Vector2 screenPosition, bool constrainAxis)
    {
        var point = SnapToGrid(ToSketch(screenPosition));
        return _points.Count > 0
            ? ApplySegmentLength(_points[^1], ConstrainFrom(_points[^1], point, constrainAxis))
            : point;
    }

    private Vector2 GetSegmentEndpoint(Vector2 origin, Vector2 screenPosition, bool constrainAxis)
    {
        var point = SnapToGrid(ToSketch(screenPosition));
        return ApplySegmentLength(origin, ConstrainFrom(origin, point, constrainAxis));
    }

    private Vector2 ApplySegmentLength(Vector2 origin, Vector2 point)
    {
        if (_segmentLength <= 0f) return point;
        var direction = point - origin;
        if (direction.LengthSquared() < 0.0001f) return point;
        return origin + direction.Normalized() * _segmentLength;
    }

    private static Vector2 ConstrainFrom(Vector2 origin, Vector2 point, bool constrainAxis)
    {
        if (!constrainAxis) return point;
        var delta = point - origin;
        return Mathf.Abs(delta.X) >= Mathf.Abs(delta.Y)
            ? new Vector2(point.X, origin.Y)
            : new Vector2(origin.X, point.Y);
    }

    private void UpdateDragShape(Vector2 screenPosition)
    {
        var end = SnapToGrid(ToSketch(screenPosition));
        _points.Clear();
        if (_tool == SketchTool.Rectangle)
        {
            var direction = new Vector2(Mathf.Sign(end.X - _dragOrigin.X), Mathf.Sign(end.Y - _dragOrigin.Y));
            if (direction.X == 0) direction.X = 1;
            if (direction.Y == 0) direction.Y = 1;
            var width = _shapeWidth > 0f ? _shapeWidth : Mathf.Abs(end.X - _dragOrigin.X);
            var height = _shapeHeight > 0f ? _shapeHeight : Mathf.Abs(end.Y - _dragOrigin.Y);
            var corner = _dragOrigin + new Vector2(direction.X * width, direction.Y * height);
            var min = new Vector2(Math.Min(_dragOrigin.X, corner.X), Math.Min(_dragOrigin.Y, corner.Y));
            var max = new Vector2(Math.Max(_dragOrigin.X, corner.X), Math.Max(_dragOrigin.Y, corner.Y));
            if (width < 0.05f || height < 0.05f) return;
            _points.AddRange([min, new Vector2(max.X, min.Y), max, new Vector2(min.X, max.Y)]);
        }
        else if (_tool is SketchTool.Circle or SketchTool.Ellipse)
        {
            var delta = end - _dragOrigin;
            var radiusX = _tool == SketchTool.Circle
                ? (_shapeRadius > 0f ? _shapeRadius : delta.Length())
                : (_shapeWidth > 0f ? _shapeWidth * 0.5f : Mathf.Abs(delta.X));
            var radiusY = _tool == SketchTool.Circle
                ? radiusX
                : (_shapeHeight > 0f ? _shapeHeight * 0.5f : Mathf.Abs(delta.Y));
            if (radiusX < 0.05f || radiusY < 0.05f) return;
            var center = _tool == SketchTool.Circle ? _dragOrigin : (_dragOrigin + end) * 0.5f;
            if (_tool == SketchTool.Ellipse && (_shapeWidth > 0f || _shapeHeight > 0f))
                center = _dragOrigin + new Vector2(
                    Mathf.Sign(delta.X == 0 ? 1 : delta.X) * radiusX,
                    Mathf.Sign(delta.Y == 0 ? 1 : delta.Y) * radiusY);
            const int segments = 64;
            for (var i = 0; i < segments; i++)
            {
                var angle = Mathf.Tau * i / segments;
                var point = center + new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY);
                // Keep the curve smooth: snap its defining drag points, not every generated vertex.
                _points.Add(point);
            }
        }
    }

    public override void _Draw()
    {
        var spacing = PixelsPerMetre;
        var center = Size * 0.5f;
        var verticalCount = Mathf.CeilToInt(Size.X / spacing) + 1;
        var horizontalCount = Mathf.CeilToInt(Size.Y / spacing) + 1;
        for (var i = -verticalCount; i <= verticalCount; i++)
        {
            var x = center.X + i * spacing;
            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), new Color(0.35f, 0.43f, 0.52f, 0.22f));
        }
        for (var i = -horizontalCount; i <= horizontalCount; i++)
        {
            var y = center.Y + i * spacing;
            DrawLine(new Vector2(0, y), new Vector2(Size.X, y), new Color(0.35f, 0.43f, 0.52f, 0.22f));
        }

        DrawLine(new Vector2(center.X, 0), new Vector2(center.X, Size.Y), new Color(0.95f, 0.28f, 0.22f, 0.8f), 2f);
        DrawLine(new Vector2(0, center.Y), new Vector2(Size.X, center.Y), new Color(0.25f, 0.85f, 0.42f, 0.8f), 2f);

        if (_points.Count >= 3)
        {
            var polygon = _points.Select(ToCanvas).ToArray();
            DrawColoredPolygon(polygon, new Color(0.2f, 0.62f, 0.9f, 0.18f));
        }

        for (var i = 0; i < _points.Count; i++)
        {
            var point = ToCanvas(_points[i]);
            if (i > 0) DrawLine(ToCanvas(_points[i - 1]), point, new Color(0.35f, 0.82f, 1f), 2.5f);
            DrawCircle(point, 4f, new Color(1f, 0.72f, 0.25f));
        }

        if (_points.Count >= 3)
            DrawLine(ToCanvas(_points[^1]), ToCanvas(_points[0]), new Color(0.35f, 0.82f, 1f, 0.8f), 1.5f);

        if (_points.Count >= 3 && _tool is SketchTool.Rectangle or SketchTool.Circle or SketchTool.Ellipse)
            DrawShapeDimensions();

        if (_tool == SketchTool.Pen && _points.Count > 0)
        {
            var preview = SketchPoint(_cursor, Input.IsKeyPressed(Key.Shift));
            DrawLine(ToCanvas(_points[^1]), ToCanvas(preview), new Color(0.35f, 0.82f, 1f, 0.75f), 1.5f);
            DrawMeasurement(_points[^1], preview, new Color(0.65f, 0.88f, 1f));
        }
        if (_tool == SketchTool.Line && _lineDragging)
        {
            var preview = GetSegmentEndpoint(_dragOrigin, _cursor, Input.IsKeyPressed(Key.Shift));
            DrawLine(ToCanvas(_dragOrigin), ToCanvas(preview), new Color(1f, 0.78f, 0.28f, 0.9f), 2f);
            DrawMeasurement(_dragOrigin, preview, new Color(1f, 0.84f, 0.48f));
        }

        var toolName = _tool switch
        {
            SketchTool.Pen => "STYLO / POLYLIGNE",
            SketchTool.Line => "LIGNE",
            SketchTool.Rectangle => "RECTANGLE",
            SketchTool.Circle => "CERCLE",
            SketchTool.Ellipse => "ELLIPSE",
            _ => "SÉLECTION / DÉPLACEMENT"
        };
        DrawString(ThemeDB.FallbackFont, new Vector2(18, 30),
            $"ESQUISSE 2D  |  Outil : {toolName}  |  Grille : 0,1 m",
            HorizontalAlignment.Left, -1, 16, Colors.White);
        DrawString(ThemeDB.FallbackFont, new Vector2(18, 54),
            "Ligne : cliquer-glisser  |  Stylo : clics successifs  |  Maj : segment horizontal/vertical  |  Formes : glisser",
            HorizontalAlignment.Left, -1, 14, new Color(0.82f, 0.87f, 0.94f));
        DrawString(ThemeDB.FallbackFont, new Vector2(18, Size.Y - 18),
            $"Sommets : {_points.Count}  |  Entrée : extruder  |  Échap : annuler  |  Clic droit : retirer",
            HorizontalAlignment.Left, -1, 14, Colors.White);
    }


    private void DrawShapeDimensions()
    {
        if (_tool == SketchTool.Circle)
        {
            var center = ToCanvas(_dragOrigin);
            var radius = _dragOrigin.DistanceTo(_points[0]);
            DrawString(ThemeDB.FallbackFont, center + new Vector2(12, -12),
                $"R = {radius:0.00} m  |  Ø = {radius * 2f:0.00} m",
                HorizontalAlignment.Left, -1, 14, new Color(1f, 0.84f, 0.48f));
            return;
        }

        var minX = _points.Min(point => point.X);
        var maxX = _points.Max(point => point.X);
        var minY = _points.Min(point => point.Y);
        var maxY = _points.Max(point => point.Y);
        var width = maxX - minX;
        var height = maxY - minY;
        var topCenter = ToCanvas(new Vector2((minX + maxX) * 0.5f, maxY));
        DrawString(ThemeDB.FallbackFont, topCenter + new Vector2(-30, -12),
            $"L = {width:0.00} m",
            HorizontalAlignment.Left, -1, 14, new Color(1f, 0.84f, 0.48f));
        var rightCenter = ToCanvas(new Vector2(maxX, (minY + maxY) * 0.5f));
        DrawString(ThemeDB.FallbackFont, rightCenter + new Vector2(10, 4),
            $"H = {height:0.00} m",
            HorizontalAlignment.Left, -1, 14, new Color(1f, 0.84f, 0.48f));
    }

    private void DrawMeasurement(Vector2 start, Vector2 end, Color color)
    {
        var length = start.DistanceTo(end);
        var midpoint = (ToCanvas(start) + ToCanvas(end)) * 0.5f;
        DrawString(ThemeDB.FallbackFont, midpoint + new Vector2(10, -10),
            $"{length:0.00} m", HorizontalAlignment.Left, -1, 13, color);
    }

    private int FindPointNear(Vector2 canvasPosition)
    {
        var bestIndex = -1;
        var bestDistance = 14f * 14f;
        for (var i = 0; i < _points.Count; i++)
        {
            var distance = ToCanvas(_points[i]).DistanceSquaredTo(canvasPosition);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    private Vector2 ToSketch(Vector2 canvasPosition)
    {
        var centered = canvasPosition - Size * 0.5f;
        return new Vector2(centered.X / PixelsPerMetre, -centered.Y / PixelsPerMetre);
    }

    private Vector2 ToCanvas(Vector2 sketchPosition) =>
        Size * 0.5f + new Vector2(sketchPosition.X, -sketchPosition.Y) * PixelsPerMetre;

    private static Vector2 SnapToGrid(Vector2 value) =>
        new(Mathf.Round(value.X * 10f) / 10f, Mathf.Round(value.Y * 10f) / 10f);
}
