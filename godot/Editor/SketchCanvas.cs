using Godot;

namespace AstralForge.Editor;

/// <summary>
/// Transparent 2D drawing surface for laying out a simple closed polygon sketch.
/// Coordinates are measured in metres around the canvas origin.
/// </summary>
public partial class SketchCanvas : Control
{
    private const float PixelsPerMetre = 70f;
    private readonly List<Vector2> _points = [];
    private Vector2 _cursor;
    private int _draggedPoint = -1;

    public event Action? FinishRequested;
    public event Action? CancelRequested;
    public IReadOnlyList<Vector2> Points => _points;

    public SketchCanvas()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        FocusMode = FocusModeEnum.All;
        Visible = false;
    }

    public void Begin(IEnumerable<Vector2>? initialPoints = null)
    {
        _points.Clear();
        if (initialPoints is not null) _points.AddRange(initialPoints);
        _draggedPoint = -1;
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
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouse && mouse.Pressed)
        {
            if (mouse.ButtonIndex == MouseButton.Left)
            {
                _draggedPoint = FindPointNear(mouse.Position);
                if (_draggedPoint < 0)
                    _points.Add(SnapToGrid(ToSketch(mouse.Position)));
                _cursor = mouse.Position;
                QueueRedraw();
                AcceptEvent();
            }
            else if (mouse.ButtonIndex == MouseButton.Right && _points.Count > 0)
            {
                _points.RemoveAt(_points.Count - 1);
                QueueRedraw();
                AcceptEvent();
            }
        }
        else if (@event is InputEventMouseButton released && !released.Pressed && released.ButtonIndex == MouseButton.Left)
        {
            _draggedPoint = -1;
            AcceptEvent();
        }
        else if (@event is InputEventMouseMotion motion)
        {
            _cursor = motion.Position;
            if (_draggedPoint >= 0)
                _points[_draggedPoint] = SnapToGrid(ToSketch(motion.Position));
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
            DrawCircle(point, 5f, new Color(1f, 0.72f, 0.25f));
            DrawString(ThemeDB.FallbackFont, point + new Vector2(8, -8), (i + 1).ToString(), HorizontalAlignment.Left, -1, 14, Colors.White);
        }

        if (_points.Count >= 3)
            DrawLine(ToCanvas(_points[^1]), ToCanvas(_points[0]), new Color(0.35f, 0.82f, 1f, 0.8f), 2f);
        if (_points.Count > 0)
            DrawLine(ToCanvas(_points[^1]), _cursor, new Color(0.35f, 0.82f, 1f, 0.65f), 1.5f);

        DrawString(ThemeDB.FallbackFont, new Vector2(18, 30),
            "ESQUISSE 2D  |  Clic gauche : ajouter un point  |  Clic droit / Retour arrière : retirer",
            HorizontalAlignment.Left, -1, 16, Colors.White);
        DrawString(ThemeDB.FallbackFont, new Vector2(18, 54),
            "Entrée : créer le volume  |  Échap : annuler  |  Origine au centre  |  Repère : 1 m / pas : 0,1 m",
            HorizontalAlignment.Left, -1, 14, new Color(0.82f, 0.87f, 0.94f));
        DrawString(ThemeDB.FallbackFont, new Vector2(18, Size.Y - 18),
            $"Points : {_points.Count}  |  Coordonnées en mètres",
            HorizontalAlignment.Left, -1, 14, Colors.White);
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
