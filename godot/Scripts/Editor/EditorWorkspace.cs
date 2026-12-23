using Godot;
using AstralForge.Domain;

namespace AstralForge.Editor;

public partial class EditorWorkspace : Control
{
    private readonly ProjectDocument _document;
    private SubViewport _viewport = null!;
    private Node3D _modelRoot = null!;
    private Camera3D _camera = null!;
    private Label _selectionLabel = null!;
    private Node3D? _selected;
    private float _yaw = 0.65f, _pitch = -0.42f, _distance = 13f;
    private bool _orbiting;
    private Vector2 _lastMouse;

    public EditorWorkspace(ProjectDocument document) => _document = document;

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); BuildLayout(); CreateSceneWorld(); AddPrimitiveBox(); }

    private void BuildLayout()
    {
        var root = new VBoxContainer(); root.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); root.AddThemeConstantOverride("separation", 0); AddChild(root);
        var toolbar = new HBoxContainer { CustomMinimumSize = new Vector2(0, 46) }; toolbar.AddThemeConstantOverride("separation", 8); root.AddChild(toolbar);
        AddToolButton(toolbar, "Ajouter une pièce", AddPrimitiveBox); AddToolButton(toolbar, "Supprimer", DeleteSelected); AddToolButton(toolbar, "Vue initiale", ResetCamera);
        _selectionLabel = new Label { Text = "Aucune pièce sélectionnée", VerticalAlignment = VerticalAlignment.Center }; toolbar.AddChild(_selectionLabel);
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 0); root.AddChild(body);
        var library = new VBoxContainer { CustomMinimumSize = new Vector2(190, 0) }; library.AddThemeConstantOverride("separation", 10); body.AddChild(library);
        library.AddChild(new Label { Text = "BIBLIOTHÈQUE" }); library.AddChild(new Label { Text = "PRIMITIVES" }); AddToolButton(library, "Bloc", AddPrimitiveBox);
        library.AddChild(new Label { Text = "PROCHAINEMENT" }); library.AddChild(new Label { Text = "Cylindre · Sphère\nCône · Forme libre" });
        var viewportContainer = new SubViewportContainer { Stretch = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill }; body.AddChild(viewportContainer);
        _viewport = new SubViewport { Size = new Vector2I(1000, 700), HandleInputLocally = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; viewportContainer.AddChild(_viewport); viewportContainer.GuiInput += OnViewportInput;
        var inspector = new VBoxContainer { CustomMinimumSize = new Vector2(220, 0) }; inspector.AddThemeConstantOverride("separation", 10); body.AddChild(inspector);
        inspector.AddChild(new Label { Text = "PROPRIÉTÉS" }); inspector.AddChild(new Label { Text = "Sélectionnez une pièce\npour afficher ses propriétés." });
    }

    private static void AddToolButton(Container parent, string text, Action action)
    { var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 38) }; button.Pressed += action; parent.AddChild(button); }

    private void CreateSceneWorld()
    {
        var world = new Node3D(); _viewport.AddChild(world); _modelRoot = new Node3D { Name = "ModelRoot" }; world.AddChild(_modelRoot);
        var pivot = new Node3D { Name = "CameraPivot" }; world.AddChild(pivot); _camera = new Camera3D { Current = true }; pivot.AddChild(_camera); UpdateCamera();
        world.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48, -32, 0), ShadowEnabled = true });
        var environment = new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.055f, 0.07f, 0.095f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.55f, 0.62f, 0.75f), AmbientLightEnergy = 0.7f } }; world.AddChild(environment);
        var grid = new MeshInstance3D { Name = "ConstructionGrid", Mesh = BuildGridMesh() }; world.AddChild(grid);
    }

    private static ArrayMesh BuildGridMesh()
    {
        var immediate = new ImmediateMesh(); immediate.SurfaceBegin(Mesh.PrimitiveType.Lines);
        const int extent = 20;
        for (var i = -extent; i <= extent; i++)
        {
            immediate.SurfaceSetColor(i == 0 ? new Color(0.28f, 0.48f, 0.62f) : new Color(0.16f, 0.21f, 0.27f));
            immediate.SurfaceAddVertex(new Vector3(i, 0, -extent)); immediate.SurfaceAddVertex(new Vector3(i, 0, extent));
            immediate.SurfaceAddVertex(new Vector3(-extent, 0, i)); immediate.SurfaceAddVertex(new Vector3(extent, 0, i));
        }
        immediate.SurfaceEnd(); var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, immediate.SurfaceGetArrays(0)); return mesh;
    }

    private void AddPrimitiveBox()
    {
        var part = new PartInstance { DisplayName = $"Bloc {_document.Parts.Count + 1}", Position = new Vector3Data(_document.Parts.Count * 2.2, 0.6, 0) }; _document.Parts.Add(part);
        var body = new StaticBody3D { Name = part.DisplayName }; body.SetMeta("part_id", part.Id.ToString()); body.Position = new Vector3((float)part.Position.X, (float)part.Position.Y, (float)part.Position.Z);
        var material = new StandardMaterial3D { AlbedoColor = new Color(0.23f, 0.52f, 0.72f), Metallic = 0.35f, Roughness = 0.42f };
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.5f, 1.2f, 1.5f) }, MaterialOverride = material });
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.5f, 1.2f, 1.5f) } }); _modelRoot.AddChild(body); Select(body);
    }

    private void OnViewportInput(InputEvent input)
    {
        if (input is InputEventMouseButton button)
        {
            if (button.ButtonIndex == MouseButton.Right) { _orbiting = button.Pressed; _lastMouse = button.Position; }
            else if (button.Pressed && button.ButtonIndex == MouseButton.Left) Pick(button.Position);
            else if (button.Pressed && button.ButtonIndex == MouseButton.WheelUp) _distance = Mathf.Max(3f, _distance * 0.88f);
            else if (button.Pressed && button.ButtonIndex == MouseButton.WheelDown) _distance = Mathf.Min(60f, _distance * 1.12f);
            UpdateCamera();
        }
        else if (input is InputEventMouseMotion motion && _orbiting)
        { var delta = motion.Position - _lastMouse; _lastMouse = motion.Position; _yaw -= delta.X * 0.008f; _pitch = Mathf.Clamp(_pitch - delta.Y * 0.008f, -1.35f, 0.15f); UpdateCamera(); }
    }

    private void Pick(Vector2 position)
    {
        var from = _camera.ProjectRayOrigin(position); var to = from + _camera.ProjectRayNormal(position) * 200f;
        var hit = _viewport.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to));
        Select(hit.TryGetValue("collider", out var collider) ? collider.AsGodotObject() as Node3D : null);
    }

    private void Select(Node3D? node)
    {
        if (_selected?.GetChild(0) is MeshInstance3D oldMesh) oldMesh.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.23f, 0.52f, 0.72f), Metallic = 0.35f, Roughness = 0.42f };
        _selected = node;
        if (_selected?.GetChild(0) is MeshInstance3D mesh) mesh.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.62f, 0.2f), Metallic = 0.25f, Roughness = 0.4f };
        _selectionLabel.Text = node is null ? "Aucune pièce sélectionnée" : $"Sélection : {node.Name}";
    }

    private void DeleteSelected()
    {
        if (_selected is null) return; var id = _selected.GetMeta("part_id", "").AsString(); _document.Parts.RemoveAll(p => p.Id.ToString() == id); _selected.QueueFree(); Select(null);
    }

    private void ResetCamera() { _yaw = 0.65f; _pitch = -0.42f; _distance = 13f; UpdateCamera(); }
    private void UpdateCamera()
    {
        if (_camera is null) return; var pivot = _camera.GetParent<Node3D>(); pivot.Rotation = new Vector3(_pitch, _yaw, 0); _camera.Position = new Vector3(0, 0, _distance); _camera.LookAtFromPosition(_camera.GlobalPosition, Vector3.Zero, Vector3.Up);
    }
}
