using Godot;
using System.Text.Json;
using System.IO;
using AstralForge.Commands;
using AstralForge.Domain;
using AstralForge.Exchange;
using AstralForge.Validation;
using AstralForge.Geometry;

namespace AstralForge.Editor;

public partial class EditorWorkspace : Control
{
    private readonly ProjectDocument _document;
    private readonly CommandHistory _history = new();
    private string _currentFilePath = string.Empty;
    private string _savedDocumentJson = string.Empty;
    private SubViewport _viewport = null!;
    private Node3D _modelRoot = null!;
    private Camera3D _camera = null!;
    private Label _selectionLabel = null!;
    private VBoxContainer _inspector = null!;
    private ItemList _partList = null!;
    private SketchCanvas _sketchCanvas = null!;
    private Guid? _editingSketchId;
    private Guid? _editingProfileId;
    private Node3D? _selected;
    private Node3D? _gizmoRoot;
    private float _yaw = 0.65f, _pitch = -0.42f, _distance = 13f;
    private bool _orbiting, _syncingInspector, _snapEnabled = true;
    private enum TransformMode { Move, Rotate, Scale }
    private TransformMode _transformMode = TransformMode.Move;
    private int _draggingAxis = -1;
    private Vector2 _lastMouse, _dragStartMouse, _dragScreenDirection;
    private Vector3 _dragStartPosition, _dragStartRotation, _dragStartScale, _dragWorldAxis;
    private string _dragBeforeJson = string.Empty;
    private float _dragWorldPerPixel;
    private const double SnapStep = 0.5;

    public EditorWorkspace(ProjectDocument document) => _document = document;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        BuildLayout();
        CreateSceneWorld();
        AddPrimitiveBox();
        _savedDocumentJson = SerializeDocument();
    }

    private string SerializeDocument() => JsonSerializer.Serialize(_document);

    private bool HasUnsavedChanges() => !string.IsNullOrEmpty(_savedDocumentJson) && SerializeDocument() != _savedDocumentJson;

    private void ConfirmDiscardChanges(Action continueAction)
    {
        if (!HasUnsavedChanges())
        {
            continueAction();
            return;
        }

        var dialog = new ConfirmationDialog
        {
            Title = "Modifications non enregistrées",
            DialogText = "Ce projet contient des modifications non enregistrées. Les abandonner ?",
            OkButtonText = "Abandonner les modifications",
            CancelButtonText = "Continuer l’édition"
        };
        dialog.Confirmed += continueAction;
        AddChild(dialog);
        dialog.PopupCentered(new Vector2I(480, 190));
    }

    private void BuildLayout()
    {
        var root = new VBoxContainer();
        root.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddThemeConstantOverride("separation", 0);
        AddChild(root);

        var toolbar = new HBoxContainer { CustomMinimumSize = new Vector2(0, 46) };
        toolbar.AddThemeConstantOverride("separation", 8);
        root.AddChild(toolbar);
        AddToolButton(toolbar, "Nouveau", () => ConfirmDiscardChanges(NewProject));
        AddToolButton(toolbar, "Ouvrir", () => ConfirmDiscardChanges(ShowOpenDialog));
        AddToolButton(toolbar, "Enregistrer", SaveProject);
        AddToolButton(toolbar, "Exporter pour le jeu", ShowExportDialog);
        AddToolButton(toolbar, "Ajouter une pièce", AddPrimitiveBox);
        AddToolButton(toolbar, "Extrusion rectangle", AddSampleExtrusion);
        AddToolButton(toolbar, "Annuler", () => { _history.Undo(); RefreshAfterHistory(); });
        AddToolButton(toolbar, "Rétablir", () => { _history.Redo(); RefreshAfterHistory(); });
        AddToolButton(toolbar, "Dupliquer", DuplicateSelected);
        AddToolButton(toolbar, "Supprimer", DeleteSelected);
        AddToolButton(toolbar, "Vue initiale", ResetCamera);
        AddToolButton(toolbar, "Aide / Touches", ShowHelp);
        AddToolButton(toolbar, "Tutoriel guidé", ShowGuidedTutorial);
        var snapButton = new CheckButton { Text = "Accrochage 0,5", ButtonPressed = _snapEnabled };
        snapButton.Toggled += value => _snapEnabled = value;
        toolbar.AddChild(snapButton);
        _selectionLabel = new Label { Text = "Aucune pièce sélectionnée", VerticalAlignment = VerticalAlignment.Center };
        toolbar.AddChild(_selectionLabel);

        var sketchTools = new HBoxContainer { CustomMinimumSize = new Vector2(0, 42) };
        sketchTools.AddThemeConstantOverride("separation", 6);
        root.AddChild(sketchTools);
        sketchTools.AddChild(new Label { Text = "ESQUISSE 2D", VerticalAlignment = VerticalAlignment.Center });
        AddToolButton(sketchTools, "Sélection", () => ActivateSketchTool(SketchCanvas.SketchTool.Select));
        AddToolButton(sketchTools, "Stylo", () => ActivateSketchTool(SketchCanvas.SketchTool.Pen));
        AddToolButton(sketchTools, "Ligne", () => ActivateSketchTool(SketchCanvas.SketchTool.Line));

        var sketchDimensions = new HBoxContainer { CustomMinimumSize = new Vector2(0, 34) };
        sketchDimensions.AddThemeConstantOverride("separation", 8);
        root.AddChild(sketchDimensions);
        sketchDimensions.AddChild(new Label { Text = "DIMENSIONS DE TRACÉ", VerticalAlignment = VerticalAlignment.Center });
        sketchDimensions.AddChild(new Label { Text = "Longueur segment (m)", VerticalAlignment = VerticalAlignment.Center });
        var segmentLength = new SpinBox
        {
            MinValue = 0,
            MaxValue = 100000,
            Step = 0.1,
            Value = 0,
            CustomMinimumSize = new Vector2(105, 0),
            TooltipText = "0 = longueur libre ; une valeur positive impose la longueur du prochain segment."
        };
        segmentLength.ValueChanged += value => _sketchCanvas?.SetSegmentLength((float)value);
        sketchDimensions.AddChild(segmentLength);

        sketchDimensions.AddChild(new Label { Text = "Largeur (m)", VerticalAlignment = VerticalAlignment.Center });
        var shapeWidth = new SpinBox
        {
            MinValue = 0, MaxValue = 100000, Step = 0.1, Value = 0,
            CustomMinimumSize = new Vector2(82, 0),
            TooltipText = "Largeur exacte du rectangle ou de l’ellipse ; 0 = libre."
        };
        sketchDimensions.AddChild(shapeWidth);
        sketchDimensions.AddChild(new Label { Text = "Hauteur (m)", VerticalAlignment = VerticalAlignment.Center });
        var shapeHeight = new SpinBox
        {
            MinValue = 0, MaxValue = 100000, Step = 0.1, Value = 0,
            CustomMinimumSize = new Vector2(82, 0),
            TooltipText = "Hauteur exacte du rectangle ou de l’ellipse ; 0 = libre."
        };
        sketchDimensions.AddChild(shapeHeight);
        sketchDimensions.AddChild(new Label { Text = "Rayon (m)", VerticalAlignment = VerticalAlignment.Center });
        var shapeRadius = new SpinBox
        {
            MinValue = 0, MaxValue = 100000, Step = 0.1, Value = 0,
            CustomMinimumSize = new Vector2(82, 0),
            TooltipText = "Rayon exact du cercle ; 0 = libre."
        };
        void UpdateShapeDimensions()
        {
            _sketchCanvas?.SetShapeDimensions((float)shapeWidth.Value, (float)shapeHeight.Value, (float)shapeRadius.Value);
        }
        shapeWidth.ValueChanged += _ => UpdateShapeDimensions();
        shapeHeight.ValueChanged += _ => UpdateShapeDimensions();
        shapeRadius.ValueChanged += _ => UpdateShapeDimensions();
        sketchDimensions.AddChild(shapeRadius);

        AddToolButton(sketchTools, "Rectangle", () => ActivateSketchTool(SketchCanvas.SketchTool.Rectangle));
        AddToolButton(sketchTools, "Cercle", () => ActivateSketchTool(SketchCanvas.SketchTool.Circle));
        AddToolButton(sketchTools, "Ellipse", () => ActivateSketchTool(SketchCanvas.SketchTool.Ellipse));
        AddToolButton(sketchTools, "Créer le volume", FinishSketchMode);
        AddToolButton(sketchTools, "Annuler", CancelSketchMode);

        var modelTools = new HBoxContainer { CustomMinimumSize = new Vector2(0, 42) };
        modelTools.AddThemeConstantOverride("separation", 6);
        root.AddChild(modelTools);
        modelTools.AddChild(new Label { Text = "MODÉLISATION 3D", VerticalAlignment = VerticalAlignment.Center });
        AddToolButton(modelTools, "Bloc", () => AddPrimitive("primitive.box", "Bloc"));
        AddToolButton(modelTools, "Cylindre", () => AddPrimitive("primitive.cylinder", "Cylindre"));
        AddToolButton(modelTools, "Sphère", () => AddPrimitive("primitive.sphere", "Sphère"));
        AddToolButton(modelTools, "Cône", () => AddPrimitive("primitive.cone", "Cône"));
        AddToolButton(modelTools, "Extrusion", AddSampleExtrusion);
        AddToolButton(modelTools, "Déplacer", () => SetTransformMode(TransformMode.Move));
        AddToolButton(modelTools, "Tourner", () => SetTransformMode(TransformMode.Rotate));
        AddToolButton(modelTools, "Échelle", () => SetTransformMode(TransformMode.Scale));
        AddToolButton(modelTools, "Dupliquer", DuplicateSelected);
        AddToolButton(modelTools, "Supprimer", DeleteSelected);

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 0);
        root.AddChild(body);

        var library = new VBoxContainer { CustomMinimumSize = new Vector2(190, 0) };
        library.AddThemeConstantOverride("separation", 10);
        body.AddChild(library);
        library.AddChild(new Label { Text = "BIBLIOTHÈQUE" });
        library.AddChild(new Label { Text = "PRIMITIVES" });
        AddToolButton(library, "Bloc", () => AddPrimitive("primitive.box", "Bloc"));
        AddToolButton(library, "Cylindre", () => AddPrimitive("primitive.cylinder", "Cylindre"));
        AddToolButton(library, "Sphère", () => AddPrimitive("primitive.sphere", "Sphère"));
        AddToolButton(library, "Cône", () => AddPrimitive("primitive.cone", "Cône"));
        library.AddChild(new Label { Text = "FORMES PARAMÉTRIQUES" });
        library.AddChild(new Label { Text = "Dimensions modifiables dans l’inspecteur." });
        AddToolButton(library, "Dessiner une esquisse 2D", () => StartSketchMode(SketchCanvas.SketchTool.Pen));
        AddToolButton(library, "Terminer et extruder", FinishSketchMode);
        AddToolButton(library, "Annuler l’esquisse", CancelSketchMode);
        library.AddChild(new HSeparator());
        library.AddChild(new Label { Text = "STRUCTURE DU VAISSEAU" });
        _partList = new ItemList
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(180, 180),
            SelectMode = ItemList.SelectModeEnum.Single
        };
        _partList.ItemSelected += index =>
        {
            var id = _partList.GetItemMetadata((int)index).AsString();
            var node = _modelRoot.GetChildren().OfType<Node3D>()
                .FirstOrDefault(part => part.GetMeta("part_id", "").AsString() == id);
            Select(node);
        };
        library.AddChild(_partList);

        var viewportContainer = new SubViewportContainer
        {
            Stretch = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        body.AddChild(viewportContainer);
        _viewport = new SubViewport
        {
            Size = new Vector2I(1000, 700),
            HandleInputLocally = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        viewportContainer.AddChild(_viewport);
        _sketchCanvas = new SketchCanvas
        {
            Name = "SketchCanvas",
            ZIndex = 20,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _sketchCanvas.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _sketchCanvas.FinishRequested += FinishSketchMode;
        _sketchCanvas.CancelRequested += CancelSketchMode;
        viewportContainer.AddChild(_sketchCanvas);
        viewportContainer.GuiInput += OnViewportInput;

        _inspector = new VBoxContainer { CustomMinimumSize = new Vector2(270, 0) };
        _inspector.AddThemeConstantOverride("separation", 8);
        body.AddChild(_inspector);
        BuildEmptyInspector();
    }

    private void NewProject()
    {
        _document.Name = "Nouveau vaisseau";
        _document.Parts.Clear();
        _document.Sketches.Clear();
        _document.Extrusions.Clear();
        _document.ModifiedUtc = DateTime.UtcNow;
        _currentFilePath = string.Empty;
        foreach (var child in _modelRoot.GetChildren())
        {
            _modelRoot.RemoveChild(child);
            child.QueueFree();
        }
        Select(null);
        AddPrimitiveBox();
        _history.Clear();
    }

    private void SaveProject()
    {
        if (string.IsNullOrWhiteSpace(_currentFilePath))
        {
            ShowSaveDialog();
            return;
        }
        SaveToPath(_currentFilePath);
    }

    private void ShowExportDialog()
    {
        var dialog = new FileDialog
        {
            Title = "Exporter un vaisseau pour ASTRAL GAME",
            FileMode = FileDialog.FileModeEnum.SaveFile,
            Access = FileDialog.AccessEnum.Filesystem,
            CurrentFile = "MonVaisseau.astralship.json"
        };
        dialog.AddFilter("*.astralship.json", "Vaisseau ASTRAL — format d’échange");
        dialog.FileSelected += ExportToPath;
        AddChild(dialog);
        dialog.PopupCentered(new Vector2I(850, 560));
    }

    private void ExportToPath(string path)
    {
        try
        {
            var exportPath = path.EndsWith(".astralship.json", StringComparison.OrdinalIgnoreCase)
                ? path
                : path + ".astralship.json";
            ShipExchangeExporter.ExportJson(_document, exportPath);
            _selectionLabel.Text = "Export jeu créé : " + Path.GetFileName(exportPath);
        }
        catch (Exception exception)
        {
            ShowMessage("Impossible d’exporter le vaisseau", exception.Message);
        }
    }

    private void ShowSaveDialog()
    {
        var dialog = new FileDialog
        {
            Title = "Enregistrer le projet ASTRAL FORGE",
            FileMode = FileDialog.FileModeEnum.SaveFile,
            Access = FileDialog.AccessEnum.Filesystem,
            CurrentFile = "MonVaisseau.astral.json"
        };
        dialog.AddFilter("*.astral.json", "Projet ASTRAL FORGE");
        dialog.FileSelected += SaveToPath;
        AddChild(dialog);
        dialog.PopupCentered(new Vector2I(850, 560));
    }

    private void ShowOpenDialog()
    {
        var dialog = new FileDialog
        {
            Title = "Ouvrir un projet ASTRAL FORGE",
            FileMode = FileDialog.FileModeEnum.OpenFile,
            Access = FileDialog.AccessEnum.Filesystem
        };
        dialog.AddFilter("*.astral.json", "Projet ASTRAL FORGE");
        dialog.FileSelected += LoadFromPath;
        AddChild(dialog);
        dialog.PopupCentered(new Vector2I(850, 560));
    }

    private void SaveToPath(string path)
    {
        try
        {
            ProjectDocumentValidator.Validate(_document);
            _document.ModifiedUtc = DateTime.UtcNow;
            var json = JsonSerializer.Serialize(_document, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
            _savedDocumentJson = SerializeDocument();
            _currentFilePath = path;
            _selectionLabel.Text = "Projet enregistré : " + Path.GetFileName(path);
        }
        catch (Exception exception)
        {
            ShowMessage("Impossible d’enregistrer le projet", exception.Message);
        }
    }

    private void LoadFromPath(string path)
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<ProjectDocument>(File.ReadAllText(path));
            if (loaded is null)
                throw new InvalidDataException("Le fichier ne contient aucun projet.");

            ProjectDocumentValidator.Validate(loaded);

            _document.Name = loaded.Name;
            _document.CreatedUtc = loaded.CreatedUtc;
            _document.ModifiedUtc = loaded.ModifiedUtc;
            _document.Parts = loaded.Parts ?? [];
            _document.Sketches = loaded.Sketches ?? [];
            _document.Extrusions = loaded.Extrusions ?? [];
            _currentFilePath = path;
            _history.Clear();
            RestoreDocument(JsonSerializer.Serialize(_document));
            _savedDocumentJson = SerializeDocument();
            _selectionLabel.Text = "Projet ouvert : " + Path.GetFileName(path);
        }
        catch (Exception exception)
        {
            ShowMessage("Impossible d’ouvrir le projet", exception.Message);
        }
    }

    private void ShowMessage(string title, string message)
    {
        var dialog = new AcceptDialog { Title = title, DialogText = message };
        AddChild(dialog);
        dialog.PopupCentered(new Vector2I(520, 220));
    }

    private void ShowGuidedTutorial()
    {
        var tutorial = new GuidedTutorial((definitionId, displayName) =>
            AddPrimitive(definitionId, displayName));
        AddChild(tutorial);
        tutorial.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        tutorial.ZIndex = 100;
    }

    private void ShowHelp()
    {
        var dialog = new AcceptDialog
        {
            Title = "Guide rapide — ASTRAL FORGE",
            DialogText =
                "COMMANDES DE LA VUE 3D\\n" +
                "• Clic gauche sur une pièce : la sélectionner.\\n" +
                "• Clic droit maintenu + déplacer la souris : tourner autour du modèle.\\n" +
                "• Molette : zoom avant / arrière.\\n" +
                "• Vue initiale : remettre la caméra à sa position de départ.\\n\\n" +
                "DÉPLACER UNE PIÈCE\\n" +
                "• Sélectionnez une pièce : le gizmo à trois axes apparaît.\\n" +
                "• Modes 3D : Déplacer, Tourner et Échelle dans la barre de modélisation.\\n" +
                "• Faites glisser une flèche colorée pour agir sur l’axe correspondant.\\n" +
                "• En mode Tourner : déplacement de la souris = rotation ; accrochage = pas de 15°.\\n" +
                "• En mode Échelle : déplacement de la souris = changement d’échelle ; accrochage = pas de 0,1.\\n" +
                "• Rouge = X, vert = Y, bleu = Z.\\n" +
                "• Accrochage 0,5 : arrondit les déplacements par pas de 0,5. Désactivez-le pour un déplacement libre.\\n\\n" +
                "FICHIERS\\n" +
                "• Nouveau : démarrer un modèle vide.\\n" +
                "• Ouvrir : charger un fichier .astral.json (Ctrl+O).\\n" +
                "• Enregistrer : sauvegarder le projet source (Ctrl+S).\\n" +
                "• Exporter pour le jeu : créer un fichier .astralship.json séparé pour le futur ASTRAL GAME.\\n\\n" +
                "CRÉER ET MODIFIER\\n" +
                "• Bibliothèque à gauche : cliquez sur Bloc, Cylindre, Sphère ou Cône pour ajouter une pièce.\\n" +
                "• Structure à gauche : sélectionnez directement une pièce de la liste.\\n" +
                "• Inspecteur à droite : renommez les pièces et modifiez position, rotation, échelle et dimensions.\\n" +
                "• Dessiner une esquisse 2D : cliquez dans la vue pour placer les points du contour.\\n" +
                "• Longueur segment : 0 = libre ; une valeur positive impose la longueur des segments du Stylo et de la Ligne.\\n" +
                "• Modifier l’esquisse : sélectionnez une extrusion, puis utilisez le bouton dans l’inspecteur. Faites glisser les sommets pour les déplacer.\\n" +
                "• Clic droit ou Retour arrière : retirer le dernier point ; Entrée : fermer et extruder ; Échap : annuler.\\n" +
                "• Pour une extrusion : modifiez sa longueur ou inversez son sens dans la section Fonction.\\n" +
                "• Dupliquer : crée une copie de la pièce sélectionnée.\\n" +
                "• Supprimer : retire la pièce sélectionnée.\\n" +
                "• Annuler / Rétablir : revenir sur les ajouts, copies et suppressions.\\n\\n" +
                "RACCOURCIS CLAVIER\n" +
                "• F1 : ouvrir ce guide.\n" +
                "• Ctrl + D : dupliquer la pièce sélectionnée.\n" +
                "• Ctrl + Z : annuler.\n" +
                "• Ctrl + Y : rétablir.\n" +
                "• Suppr : supprimer la pièce sélectionnée.\n" +
                "• Début (Home) : réinitialiser la caméra.\n\n" +
                "ASTUCE : commencez par ajouter un bloc, sélectionnez-le, déplacez-le avec une flèche, puis changez sa largeur dans l’inspecteur."
        };
        AddChild(dialog);
        dialog.PopupCentered(new Vector2I(620, 560));
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (input is not InputEventKey key || !key.Pressed || key.Echo) return;

        if (key.Keycode == Key.F1)
        {
            ShowHelp();
            GetViewport().SetInputAsHandled();
            return;
        }

        // Laisser les champs de l’inspecteur recevoir les frappes pendant la saisie.
        var focusOwner = GetViewport().GuiGetFocusOwner();
        if (focusOwner is LineEdit or TextEdit or SpinBox) return;

        if (key.CtrlPressed && key.Keycode == Key.S)
            SaveProject();
        else if (key.CtrlPressed && key.Keycode == Key.O)
            ConfirmDiscardChanges(ShowOpenDialog);
        else if (key.CtrlPressed && key.Keycode == Key.D)
            DuplicateSelected();
        else if (key.CtrlPressed && key.Keycode == Key.Z)
        {
            _history.Undo();
            RefreshAfterHistory();
        }
        else if (key.CtrlPressed && key.Keycode == Key.Y)
        {
            _history.Redo();
            RefreshAfterHistory();
        }
        else if (key.Keycode == Key.Delete)
            DeleteSelected();
        else if (key.Keycode == Key.Home)
            ResetCamera();
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    private static void AddToolButton(Container parent, string text, Action action)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 38) };
        button.Pressed += action;
        parent.AddChild(button);
    }

    private void CreateSceneWorld()
    {
        var world = new Node3D();
        _viewport.AddChild(world);
        _modelRoot = new Node3D { Name = "ModelRoot" };
        world.AddChild(_modelRoot);
        var pivot = new Node3D { Name = "CameraPivot" };
        world.AddChild(pivot);
        _camera = new Camera3D { Current = true };
        pivot.AddChild(_camera);
        UpdateCamera();

        world.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -32, 0),
            ShadowEnabled = true
        });
        var environment = new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.055f, 0.07f, 0.095f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.55f, 0.62f, 0.75f),
                AmbientLightEnergy = 0.7f
            }
        };
        world.AddChild(environment);
        world.AddChild(new MeshInstance3D { Name = "ConstructionGrid", Mesh = BuildGridMesh() });
        _gizmoRoot = new Node3D { Name = "MoveGizmo" };
        world.AddChild(_gizmoRoot);
        BuildAxisGizmo();
        _gizmoRoot.Visible = false;
    }

    private static ArrayMesh BuildGridMesh()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Lines);
        const int extent = 20;
        for (var i = -extent; i <= extent; i++)
        {
            surface.SetColor(i == 0 ? new Color(0.28f, 0.48f, 0.62f) : new Color(0.16f, 0.21f, 0.27f));
            surface.AddVertex(new Vector3(i, 0, -extent));
            surface.AddVertex(new Vector3(i, 0, extent));
            surface.AddVertex(new Vector3(-extent, 0, i));
            surface.AddVertex(new Vector3(extent, 0, i));
        }
        return surface.Commit();
    }

    private void SetTransformMode(TransformMode mode)
    {
        _transformMode = mode;
        if (_selected is not null)
        {
            var label = mode switch
            {
                TransformMode.Move => "Déplacer",
                TransformMode.Rotate => "Tourner",
                _ => "Échelle"
            };
            _selectionLabel.Text = $"Sélection : {_selected.Name} — mode {label}";
        }
    }

    private void AddPrimitiveBox() => AddPrimitive("primitive.box", "Bloc");

    private void ActivateSketchTool(SketchCanvas.SketchTool tool)
    {
        if (!_sketchCanvas.Visible)
            StartSketchMode(tool);
        else
            _sketchCanvas.SetTool(tool);
        _selectionLabel.Text = "Esquisse active — outil : " + tool;
    }

    private void StartSketchMode(SketchCanvas.SketchTool tool)
    {
        if (_sketchCanvas.Visible)
        {
            _sketchCanvas.SetTool(tool);
            return;
        }
        Select(null);
        _editingSketchId = null;
        _editingProfileId = null;
        _sketchCanvas.Begin(tool: tool);
        _selectionLabel.Text = "Esquisse active — outil : " + tool;
    }

    private void StartSketchEdit(Sketch2D sketch, SketchProfile profile)
    {
        if (_sketchCanvas.Visible) return;
        _editingSketchId = sketch.Id;
        _editingProfileId = profile.Id;
        _sketchCanvas.Begin(profile.Points.Select(point => new Vector2((float)point.X, (float)point.Y)), SketchCanvas.SketchTool.Select);
        _selectionLabel.Text = "Modification d’esquisse — déplace les sommets, ajoute ou retire des points";
    }

    private void CancelSketchMode()
    {
        if (_sketchCanvas is null || !_sketchCanvas.Visible) return;
        _sketchCanvas.End();
        _editingSketchId = null;
        _editingProfileId = null;
        _selectionLabel.Text = "Esquisse annulée";
    }

    private void FinishSketchMode()
    {
        if (_sketchCanvas is null || !_sketchCanvas.Visible) return;
        if (_sketchCanvas.Points.Count < 3)
        {
            ShowMessage("Contour incomplet", "Place au moins trois points pour créer un profil fermé.");
            return;
        }

        var points = _sketchCanvas.Points.Select(point => new Vector2Data(point.X, point.Y)).ToList();

        if (_editingSketchId is Guid editingSketchId && _editingProfileId is Guid editingProfileId)
        {
            var existingSketch = _document.Sketches.FirstOrDefault(item => item.Id == editingSketchId);
            var existingProfile = existingSketch?.Profiles.FirstOrDefault(item => item.Id == editingProfileId);
            if (existingSketch is null || existingProfile is null)
            {
                ShowMessage("Esquisse introuvable", "Cette esquisse n’existe plus dans le projet.");
                CancelSketchMode();
                return;
            }

            try
            {
                var candidate = JsonSerializer.Deserialize<ProjectDocument>(SerializeDocument())
                    ?? throw new InvalidDataException("Impossible de préparer le projet.");
                var candidateProfile = candidate.Sketches.First(item => item.Id == editingSketchId)
                    .Profiles.First(item => item.Id == editingProfileId);
                candidateProfile.Points = points;
                ProjectDocumentValidator.Validate(candidate);
                var candidateFeature = candidate.Extrusions.First(item => item.SketchId == editingSketchId);
                _ = SketchExtrusionMeshBuilder.Build(candidate.Sketches.First(item => item.Id == editingSketchId), candidateProfile, candidateFeature);

                _sketchCanvas.End();
                _editingSketchId = null;
                _editingProfileId = null;
                RecordInspectorEdit(() =>
                {
                    existingProfile.Points = points;
                    RebuildSelectedGeometry();
                }, "Modifier une esquisse");
                _selectionLabel.Text = "Esquisse modifiée";
            }
            catch (Exception exception)
            {
                ShowMessage("Esquisse non valide", exception.Message);
            }
            return;
        }

        var sketch = new Sketch2D
        {
            Name = "Esquisse personnalisée",
            PlaneOrigin = new Vector3Data(0, 0, 0),
            AxisU = new Vector3Data(1, 0, 0),
            AxisV = new Vector3Data(0, 0, -1),
            Profiles = [new SketchProfile { Name = "Profil 1", Points = points }]
        };
        var feature = new ExtrusionFeature
        {
            Name = "Extrusion personnalisée",
            SketchId = sketch.Id,
            Distance = 1.8
        };
        var width = points.Max(point => point.X) - points.Min(point => point.X);
        var depth = points.Max(point => point.Y) - points.Min(point => point.Y);
        var part = new PartInstance
        {
            DefinitionId = "feature.extrusion",
            FeatureId = feature.Id,
            DisplayName = "Extrusion personnalisée",
            Position = new Vector3Data(0, 0, 0),
            GeometrySize = new Vector3Data(Math.Max(0.05, width), feature.Distance, Math.Max(0.05, depth))
        };

        try
        {
            var candidate = JsonSerializer.Deserialize<ProjectDocument>(SerializeDocument())
                ?? throw new InvalidDataException("Impossible de préparer le projet.");
            candidate.Sketches.Add(sketch);
            candidate.Extrusions.Add(feature);
            candidate.Parts.Add(part);
            ProjectDocumentValidator.Validate(candidate);
            _ = SketchExtrusionMeshBuilder.Build(sketch, sketch.Profiles[0], feature);

            _sketchCanvas.End();
            ExecuteEdit(() =>
            {
                _document.Sketches.Add(sketch);
                _document.Extrusions.Add(feature);
                _document.Parts.Add(part);
                var node = CreatePrimitiveNode(part);
                _modelRoot.AddChild(node);
                Select(node);
            }, "Créer une extrusion depuis une esquisse");
        }
        catch (Exception exception)
        {
            ShowMessage("Esquisse non valide", exception.Message);
        }
    }

    private void AddSampleExtrusion() => ExecuteEdit(() =>
    {
        var sketch = new Sketch2D
        {
            Name = "Esquisse rectangle",
            PlaneOrigin = new Vector3Data(-1.25, 0, 0.75),
            AxisU = new Vector3Data(1, 0, 0),
            AxisV = new Vector3Data(0, 0, -1),
            Profiles =
            [
                new SketchProfile
                {
                    Name = "Profil rectangulaire",
                    Points = [new Vector2Data(0, 0), new Vector2Data(2.5, 0), new Vector2Data(2.5, 1.5), new Vector2Data(0, 1.5)]
                }
            ]
        };
        var feature = new ExtrusionFeature { Name = "Extrusion 1", SketchId = sketch.Id, Distance = 1.8 };
        var part = new PartInstance
        {
            DefinitionId = "feature.extrusion", FeatureId = feature.Id,
            DisplayName = "Extrusion rectangulaire",
            Position = new Vector3Data(0, 0, 0),
            GeometrySize = new Vector3Data(2.5, 1.8, 1.5)
        };
        _document.Sketches.Add(sketch);
        _document.Extrusions.Add(feature);
        _document.Parts.Add(part);
        var node = CreatePrimitiveNode(part);
        _modelRoot.AddChild(node);
        Select(node);
    }, "Créer une extrusion");
    private void AddPrimitive(string definitionId, string label) => ExecuteEdit(() => AddPrimitiveCore(definitionId, label), "Ajouter une pièce");

    private void AddPrimitiveCore(string definitionId, string label)
    {
        var part = new PartInstance
        {
            DefinitionId = definitionId,
            DisplayName = label + " " + (_document.Parts.Count + 1),
            Position = new Vector3Data(_document.Parts.Count * 2.2, 0.6, 0),
            GeometrySize = definitionId switch
            {
                "primitive.cylinder" => new Vector3Data(0.75, 1.5, 0.75),
                "primitive.sphere" => new Vector3Data(0.8, 1.6, 0.8),
                "primitive.cone" => new Vector3Data(0.8, 1.6, 0.8),
                _ => new Vector3Data(1.5, 1.2, 1.5)
            }
        };
        _document.Parts.Add(part);
        var body = CreatePrimitiveNode(part);
        _modelRoot.AddChild(body);
        Select(body);
    }

    private StaticBody3D CreatePrimitiveNode(PartInstance part)
    {
        var body = new StaticBody3D { Name = part.DisplayName };
        body.SetMeta("part_id", part.Id.ToString());
        body.Position = ToVector3(part.Position);
        body.RotationDegrees = ToVector3(part.RotationDegrees);
        body.Scale = ToVector3(part.Scale);
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.23f, 0.52f, 0.72f),
            Metallic = 0.35f,
            Roughness = 0.42f
        };

        var geometry = BuildGeometry(part);
        body.AddChild(new MeshInstance3D { Mesh = geometry.Mesh, MaterialOverride = material });
        body.AddChild(new CollisionShape3D { Shape = geometry.Collision });
        return body;
    }

    private (Mesh Mesh, Shape3D Collision) BuildGeometry(PartInstance part)
    {
        if (part.FeatureId is Guid featureId)
        {
            var feature = _document.Extrusions.FirstOrDefault(item => item.Id == featureId)
                ?? throw new InvalidDataException("The part references a missing extrusion feature.");
            var sketch = _document.Sketches.FirstOrDefault(item => item.Id == feature.SketchId)
                ?? throw new InvalidDataException("The extrusion references a missing sketch.");
            if (sketch.Profiles.Count != 1)
                throw new NotSupportedException("The current preview supports exactly one profile per extrusion.");
            var mesh = SketchExtrusionMeshBuilder.Build(sketch, sketch.Profiles[0], feature);
            return (mesh, new ConcavePolygonShape3D { Data = mesh.GetFaces() });
        }

        var size = ToVector3(part.GeometrySize);
        var x = Mathf.Max(0.05f, size.X);
        var y = Mathf.Max(0.05f, size.Y);
        var z = Mathf.Max(0.05f, size.Z);
        return part.DefinitionId switch
        {
            "primitive.cylinder" => (new CylinderMesh { TopRadius = x, BottomRadius = x, Height = y }, new CylinderShape3D { Radius = x, Height = y }),
            "primitive.sphere" => (new SphereMesh { Radius = x, Height = x * 2f }, new SphereShape3D { Radius = x }),
            "primitive.cone" => BuildConeGeometry(x, y),
            _ => (new BoxMesh { Size = new Vector3(x, y, z) }, new BoxShape3D { Size = new Vector3(x, y, z) })
        };
    }

    private static (Mesh Mesh, Shape3D Collision) BuildConeGeometry(float radius, float height)
    {
        var mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = radius, Height = height, RadialSegments = 32 };
        var collision = new ConvexPolygonShape3D { Points = mesh.GetFaces() };
        return (mesh, collision);
    }

    private void RebuildSelectedGeometry()
    {
        if (_selected is null) return;
        var id = _selected.GetMeta("part_id", "").AsString();
        var part = _document.Parts.Find(p => p.Id.ToString() == id);
        if (part is null) return;
        foreach (var child in _selected.GetChildren())
        {
            _selected.RemoveChild(child);
            child.QueueFree();
        }
        var geometry = BuildGeometry(part);
        _selected.AddChild(new MeshInstance3D { Mesh = geometry.Mesh, MaterialOverride = CreatePartMaterial(true) });
        _selected.AddChild(new CollisionShape3D { Shape = geometry.Collision });
        _document.ModifiedUtc = DateTime.UtcNow;
    }

    private void OnViewportInput(InputEvent input)
    {
        if (input is InputEventMouseButton button)
        {
            if (button.ButtonIndex == MouseButton.Right)
            {
                _orbiting = button.Pressed;
                _lastMouse = button.Position;
            }
            else if (button.ButtonIndex == MouseButton.Left && button.Pressed)
            {
                if (!TryBeginAxisDrag(button.Position)) Pick(button.Position);
            }
            else if (button.ButtonIndex == MouseButton.Left && !button.Pressed)
                FinishAxisDrag();
            else if (button.Pressed && button.ButtonIndex == MouseButton.WheelUp)
                _distance = Mathf.Max(3f, _distance * 0.88f);
            else if (button.Pressed && button.ButtonIndex == MouseButton.WheelDown)
                _distance = Mathf.Min(60f, _distance * 1.12f);
            UpdateCamera();
        }
        else if (input is InputEventMouseMotion motion)
        {
            if (_draggingAxis >= 0) UpdateAxisDrag(motion.Position);
            else if (_orbiting)
            {
                var delta = motion.Position - _lastMouse;
                _lastMouse = motion.Position;
                _yaw -= delta.X * 0.008f;
                _pitch = Mathf.Clamp(_pitch - delta.Y * 0.008f, -1.35f, 0.15f);
                UpdateCamera();
            }
        }
    }


    private bool TryBeginAxisDrag(Vector2 mousePosition)
    {
        if (_selected is null || _gizmoRoot is null || !_gizmoRoot.Visible) return false;

        var origin = _selected.GlobalPosition;
        var axes = new[] { Vector3.Right, Vector3.Up, Vector3.Back };
        var bestDistance = 13f;
        var bestAxis = -1;
        var bestDirection = Vector2.Zero;
        float bestWorldPerPixel = 0f;

        for (var i = 0; i < axes.Length; i++)
        {
            var start = _camera.UnprojectPosition(origin);
            var end = _camera.UnprojectPosition(origin + axes[i] * 2.5f);
            var screenAxis = end - start;
            var length = screenAxis.Length();
            if (length < 8f) continue;
            var direction = screenAxis / length;
            var along = Mathf.Clamp((mousePosition - start).Dot(direction), 0f, length);
            var closest = start + direction * along;
            var distance = mousePosition.DistanceTo(closest);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestAxis = i;
                bestDirection = direction;
                bestWorldPerPixel = 2.5f / length;
            }
        }

        if (bestAxis < 0) return false;
        _draggingAxis = bestAxis;
        _dragStartMouse = mousePosition;
        _dragStartPosition = _selected.Position;
        _dragStartRotation = _selected.RotationDegrees;
        _dragStartScale = _selected.Scale;
        _dragBeforeJson = SerializeDocument();
        _dragWorldAxis = axes[bestAxis];
        _dragScreenDirection = bestDirection;
        _dragWorldPerPixel = bestWorldPerPixel;
        _orbiting = false;
        return true;
    }

    private void FinishAxisDrag()
    {
        if (_draggingAxis < 0) return;
        _draggingAxis = -1;
        if (!string.IsNullOrEmpty(_dragBeforeJson))
        {
            var description = _transformMode switch
            {
                TransformMode.Move => "Déplacer une pièce",
                TransformMode.Rotate => "Tourner une pièce",
                _ => "Modifier l’échelle d’une pièce"
            };
            RecordSnapshotChange(_dragBeforeJson, description);
        }
        _dragBeforeJson = string.Empty;
    }

    private void RecordInspectorEdit(Action mutation, string description)
    {
        var before = SerializeDocument();
        mutation();
        RecordSnapshotChange(before, description);
    }

    private void RecordSnapshotChange(string before, string description)
    {
        var after = SerializeDocument();
        if (before == after) return;
        _history.RecordExecuted(new SnapshotCommand(description, () => RestoreDocument(after), () => RestoreDocument(before)));
    }

    private void UpdateAxisDrag(Vector2 mousePosition)
    {
        if (_selected is null) { _draggingAxis = -1; return; }
        var pixels = (mousePosition - _dragStartMouse).Dot(_dragScreenDirection);
        var distance = pixels * _dragWorldPerPixel;

        if (_transformMode == TransformMode.Move)
        {
            var position = _dragStartPosition + _dragWorldAxis * distance;
            if (_snapEnabled)
            {
                position.X = (float)Snap(position.X);
                position.Y = (float)Snap(position.Y);
                position.Z = (float)Snap(position.Z);
            }
            _selected.Position = position;
        }
        else if (_transformMode == TransformMode.Rotate)
        {
            var rotation = _dragStartRotation;
            var angle = pixels * 0.7f;
            if (_snapEnabled) angle = Mathf.Round(angle / 15f) * 15f;
            if (_draggingAxis == 0) rotation.X += angle;
            else if (_draggingAxis == 1) rotation.Y += angle;
            else rotation.Z += angle;
            _selected.RotationDegrees = rotation;
        }
        else
        {
            var scale = _dragStartScale;
            var amount = pixels * 0.01f;
            if (_snapEnabled) amount = Mathf.Round(amount / 0.1f) * 0.1f;
            if (_draggingAxis == 0) scale.X = Mathf.Max(0.01f, scale.X + amount);
            else if (_draggingAxis == 1) scale.Y = Mathf.Max(0.01f, scale.Y + amount);
            else scale.Z = Mathf.Max(0.01f, scale.Z + amount);
            _selected.Scale = scale;
        }

        UpdateDomainTransform();
        BuildInspector();
    }

    private void Pick(Vector2 position)
    {
        var from = _camera.ProjectRayOrigin(position);
        var to = from + _camera.ProjectRayNormal(position) * 200f;
        var hit = _viewport.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to));
        Select(hit.TryGetValue("collider", out var collider) ? collider.AsGodotObject() as Node3D : null);
    }

    private void Select(Node3D? node)
    {
        if (_selected?.GetChild(0) is MeshInstance3D oldMesh)
            oldMesh.MaterialOverride = CreatePartMaterial(false);
        _selected = node;
        if (_selected?.GetChild(0) is MeshInstance3D mesh)
            mesh.MaterialOverride = CreatePartMaterial(true);

        _selectionLabel.Text = node is null ? "Aucune pièce sélectionnée" : $"Sélection : {node.Name}";
        RefreshPartList();
        if (_gizmoRoot is not null) { _gizmoRoot.Visible = node is not null; if (node is not null) _gizmoRoot.GlobalPosition = node.GlobalPosition; }
        BuildInspector();
    }

    private static StandardMaterial3D CreatePartMaterial(bool selected) => new()
    {
        AlbedoColor = selected ? new Color(0.95f, 0.62f, 0.2f) : new Color(0.23f, 0.52f, 0.72f),
        Metallic = selected ? 0.25f : 0.35f,
        Roughness = selected ? 0.4f : 0.42f
    };

    private void RefreshPartList()
    {
        if (_partList is null) return;
        _partList.Clear();
        var selectedId = _selected?.GetMeta("part_id", "").AsString() ?? string.Empty;
        var selectedIndex = -1;
        for (var i = 0; i < _document.Parts.Count; i++)
        {
            var part = _document.Parts[i];
            var index = _partList.AddItem(part.DisplayName);
            _partList.SetItemMetadata(index, part.Id.ToString());
            if (part.Id.ToString() == selectedId) selectedIndex = index;
        }
        if (selectedIndex >= 0) _partList.Select(selectedIndex);
    }

    private void RenameSelected(string newName)
    {
        if (_selected is null) return;
        var cleanName = newName.Trim();
        if (string.IsNullOrWhiteSpace(cleanName)) return;
        var id = _selected.GetMeta("part_id", "").AsString();
        var part = _document.Parts.Find(p => p.Id.ToString() == id);
        if (part is null || part.DisplayName == cleanName) return;
        RecordInspectorEdit(() =>
        {
            part.DisplayName = cleanName;
            _selected.Name = cleanName;
            _document.ModifiedUtc = DateTime.UtcNow;
            _selectionLabel.Text = "Sélection : " + cleanName;
            RefreshPartList();
        }, "Renommer une pièce");
    }

    private void BuildEmptyInspector()
    {
        ClearInspector();
        _inspector.AddChild(new Label { Text = "PROPRIÉTÉS" });
        _inspector.AddChild(new Label { Text = "Sélectionnez une pièce pour modifier ses paramètres." });
    }

    private void BuildInspector()
    {
        ClearInspector();
        _inspector.AddChild(new Label { Text = "PROPRIÉTÉS" });
        if (_selected is null)
        {
            _inspector.AddChild(new Label { Text = "Aucune pièce sélectionnée." });
            return;
        }

        _inspector.AddChild(new Label { Text = "NOM DE LA PIÈCE" });
        var nameField = new LineEdit { Text = _selected.Name, PlaceholderText = "Nom de la pièce" };
        nameField.TextSubmitted += RenameSelected;
        _inspector.AddChild(nameField);
        AddVectorEditor("Position", _selected.Position, (axis, value) =>
        {
            var v = FromVector3(_selected!.Position);
            SetComponent(ref v, axis, Snap(value));
            _selected.Position = ToVector3(v);
            UpdateDomainTransform();
        });
        AddVectorEditor("Rotation °", _selected.RotationDegrees, (axis, value) =>
        {
            var v = FromVector3(_selected!.RotationDegrees);
            SetComponent(ref v, axis, value);
            _selected.RotationDegrees = ToVector3(v);
            UpdateDomainTransform();
        });
        AddVectorEditor("Échelle", _selected.Scale, (axis, value) =>
        {
            var v = FromVector3(_selected!.Scale);
            SetComponent(ref v, axis, Math.Max(0.01, value));
            _selected.Scale = ToVector3(v);
            UpdateDomainTransform();
        });
        var partId = _selected.GetMeta("part_id", "").AsString();
        var selectedPart = _document.Parts.Find(p => p.Id.ToString() == partId);
        if (selectedPart?.FeatureId is Guid featureId)
        {
            var feature = _document.Extrusions.FirstOrDefault(item => item.Id == featureId);
            if (feature is not null)
            {
                _inspector.AddChild(new Label { Text = "FONCTION — EXTRUSION" });
                _inspector.AddChild(new Label { Text = "Longueur (m)" });
                var distance = new SpinBox
                {
                    MinValue = 0.01,
                    MaxValue = 100000,
                    Step = 0.1,
                    Value = feature.Distance,
                    SizeFlagsHorizontal = SizeFlags.ExpandFill
                };
                distance.ValueChanged += value =>
                {
                    if (_syncingInspector) return;
                    RecordInspectorEdit(() =>
                    {
                        feature.Distance = Math.Max(0.01, value);
                        RebuildSelectedGeometry();
                    }, "Modifier la longueur d’extrusion");
                };
                _inspector.AddChild(distance);

                var reverse = new CheckButton
                {
                    Text = "Inverser le sens",
                    ButtonPressed = feature.ReverseDirection
                };
                reverse.Toggled += value =>
                {
                    if (_syncingInspector) return;
                    RecordInspectorEdit(() =>
                    {
                        feature.ReverseDirection = value;
                        RebuildSelectedGeometry();
                    }, "Inverser l’extrusion");
                };
                _inspector.AddChild(reverse);
                var featureSketch = _document.Sketches.FirstOrDefault(item => item.Id == feature.SketchId);
                var featureProfile = featureSketch?.Profiles.FirstOrDefault();
                _inspector.AddChild(new Label { Text = "Profil : " + (featureProfile?.Name ?? "Introuvable") });
                if (featureSketch is not null && featureProfile is not null)
                {
                    var editSketchButton = new Button { Text = "Modifier l’esquisse" };
                    editSketchButton.Pressed += () => StartSketchEdit(featureSketch, featureProfile);
                    _inspector.AddChild(editSketchButton);
                }
            }
        }

        if (selectedPart is not null && selectedPart.FeatureId is null)
        {
            _inspector.AddChild(new Label { Text = "GÉOMÉTRIE — dimensions" });
            var labels = selectedPart.DefinitionId switch
            {
                "primitive.sphere" => new[] { "Rayon" },
                "primitive.cylinder" or "primitive.cone" => new[] { "Rayon", "Hauteur" },
                _ => new[] { "Largeur X", "Hauteur Y", "Profondeur Z" }
            };
            var size = ToVector3(selectedPart.GeometrySize);
            AddGeometryEditor(labels, size, (axis, value) =>
            {
                var current = selectedPart.GeometrySize;
                SetComponent(ref current, axis, Math.Max(0.05, value));
                selectedPart.GeometrySize = current;
                RebuildSelectedGeometry();
            });
        }
        _inspector.AddChild(new Label { Text = "Les valeurs sont synchronisées avec le modèle." });
    }

    private void AddVectorEditor(string title, Vector3 initial, Action<int, double> changed)
    {
        _inspector.AddChild(new Label { Text = title });
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        _inspector.AddChild(row);
        var values = new[] { (double)initial.X, initial.Y, initial.Z };
        for (var axis = 0; axis < 3; axis++)
        {
            var index = axis;
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddChild(column);
            column.AddChild(new Label { Text = new[] { "X", "Y", "Z" }[axis] });
            var spin = new SpinBox
            {
                MinValue = title == "Échelle" ? 0.01 : -100000,
                MaxValue = 100000,
                Step = title == "Rotation °" ? 1 : 0.1,
                Value = values[axis],
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(78, 0)
            };
            spin.ValueChanged += value =>
            {
                if (!_syncingInspector) RecordInspectorEdit(() => changed(index, value), "Modifier " + title);
            };
            column.AddChild(spin);
        }
    }

    private void AddGeometryEditor(string[] labels, Vector3 initial, Action<int, double> changed)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        _inspector.AddChild(row);
        var values = new[] { (double)initial.X, initial.Y, initial.Z };
        for (var axis = 0; axis < labels.Length; axis++)
        {
            var index = axis;
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddChild(column);
            column.AddChild(new Label { Text = labels[axis] });
            var spin = new SpinBox
            {
                MinValue = 0.05,
                MaxValue = 100000,
                Step = 0.1,
                Value = values[axis],
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(78, 0)
            };
            spin.ValueChanged += value => { if (!_syncingInspector) RecordInspectorEdit(() => changed(index, value), "Modifier les dimensions"); };
            column.AddChild(spin);
        }
    }

    private void ClearInspector()
    {
        foreach (var child in _inspector.GetChildren())
        {
            _inspector.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void BuildAxisGizmo()
    {
        if (_gizmoRoot is null) return;
        AddAxis(_gizmoRoot, Vector3.Right, new Color(0.95f, 0.2f, 0.18f));
        AddAxis(_gizmoRoot, Vector3.Up, new Color(0.2f, 0.9f, 0.3f));
        AddAxis(_gizmoRoot, Vector3.Back, new Color(0.2f, 0.5f, 1f));
    }

    private static void AddAxis(Node3D parent, Vector3 direction, Color color)
    {
        var shaft = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 2.2f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } };
        shaft.Position = direction * 1.1f;
        shaft.LookAt(direction * 2.2f, Vector3.Up);
        shaft.RotateObjectLocal(Vector3.Right, Mathf.Pi / 2f);
        parent.AddChild(shaft);
        var tip = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.12f, Height = 0.35f, RadialSegments = 20 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } };
        tip.Position = direction * 2.35f;
        tip.LookAt(direction * 3f, Vector3.Up);
        tip.RotateObjectLocal(Vector3.Right, Mathf.Pi / 2f);
        parent.AddChild(tip);
    }

    private void UpdateDomainTransform()
    {
        if (_selected is null) return;
        var id = _selected.GetMeta("part_id", "").AsString();
        var part = _document.Parts.Find(p => p.Id.ToString() == id);
        if (part is null) return;
        part.Position = FromVector3(_selected.Position);
        part.RotationDegrees = FromVector3(_selected.RotationDegrees);
        part.Scale = FromVector3(_selected.Scale);
        _document.ModifiedUtc = DateTime.UtcNow;
        if (_gizmoRoot is not null) _gizmoRoot.GlobalPosition = _selected.GlobalPosition;
    }

    private void DuplicateSelected() => ExecuteEdit(DuplicateSelectedCore, "Dupliquer une pièce");

    private void DuplicateSelectedCore()
    {
        if (_selected is null) return;
        var id = _selected.GetMeta("part_id", "").AsString();
        var source = _document.Parts.Find(p => p.Id.ToString() == id);
        if (source is null) return;
        Guid? copiedFeatureId = null;
        if (source.FeatureId is Guid sourceFeatureId)
        {
            var sourceFeature = _document.Extrusions.FirstOrDefault(item => item.Id == sourceFeatureId)
                ?? throw new InvalidDataException("Impossible de dupliquer : fonction d’extrusion introuvable.");
            var sourceSketch = _document.Sketches.FirstOrDefault(item => item.Id == sourceFeature.SketchId)
                ?? throw new InvalidDataException("Impossible de dupliquer : esquisse introuvable.");

            var copiedSketch = new Sketch2D
            {
                Name = sourceSketch.Name + " - copie",
                PlaneOrigin = sourceSketch.PlaneOrigin,
                AxisU = sourceSketch.AxisU,
                AxisV = sourceSketch.AxisV,
                Profiles = sourceSketch.Profiles.Select(profile => new SketchProfile
                {
                    Name = profile.Name,
                    Points = profile.Points.ToList()
                }).ToList()
            };
            var copiedFeature = new ExtrusionFeature
            {
                Name = sourceFeature.Name + " - copie",
                SketchId = copiedSketch.Id,
                Distance = sourceFeature.Distance,
                ReverseDirection = sourceFeature.ReverseDirection
            };
            _document.Sketches.Add(copiedSketch);
            _document.Extrusions.Add(copiedFeature);
            copiedFeatureId = copiedFeature.Id;
        }

        var copy = new PartInstance
        {
            DefinitionId = source.DefinitionId,
            DisplayName = $"{source.DisplayName} - copie",
            Position = new Vector3Data(source.Position.X + 2, source.Position.Y, source.Position.Z),
            RotationDegrees = source.RotationDegrees,
            Scale = source.Scale,
            GeometrySize = source.GeometrySize,
            FeatureId = copiedFeatureId
        };
        _document.Parts.Add(copy);
        var node = CreatePrimitiveNode(copy);
        _modelRoot.AddChild(node);
        Select(node);
    }

    private void DeleteSelected() => ExecuteEdit(DeleteSelectedCore, "Supprimer une pièce");

    private void DeleteSelectedCore()
    {
        if (_selected is null) return;
        var id = _selected.GetMeta("part_id", "").AsString();
        var removedPart = _document.Parts.FirstOrDefault(p => p.Id.ToString() == id);
        var removedFeatureId = removedPart?.FeatureId;
        _document.Parts.RemoveAll(p => p.Id.ToString() == id);
        if (removedFeatureId is Guid featureId && !_document.Parts.Any(p => p.FeatureId == featureId))
        {
            var feature = _document.Extrusions.FirstOrDefault(item => item.Id == featureId);
            if (feature is not null)
            {
                _document.Extrusions.Remove(feature);
                if (!_document.Extrusions.Any(item => item.SketchId == feature.SketchId))
                    _document.Sketches.RemoveAll(item => item.Id == feature.SketchId);
            }
        }
        _selected.QueueFree();
        Select(null);
        _document.ModifiedUtc = DateTime.UtcNow;
    }


    private void ExecuteEdit(Action mutation, string description)
    {
        var before = JsonSerializer.Serialize(_document);
        mutation();
        var after = JsonSerializer.Serialize(_document);
        if (before == after) return;
        _history.RecordExecuted(new SnapshotCommand(
            description,
            () => RestoreDocument(after),
            () => RestoreDocument(before)));
    }

    private void RestoreDocument(string json)
    {
        var restored = JsonSerializer.Deserialize<ProjectDocument>(json);
        if (restored is null) return;
        _document.Parts = restored.Parts;
        _document.Sketches = restored.Sketches ?? [];
        _document.Extrusions = restored.Extrusions ?? [];
        _document.ModifiedUtc = DateTime.UtcNow;
        foreach (var child in _modelRoot.GetChildren())
        {
            _modelRoot.RemoveChild(child);
            child.QueueFree();
        }
        foreach (var part in _document.Parts)
            _modelRoot.AddChild(CreatePrimitiveNode(part));
        Select(null);
    }

    private void RefreshAfterHistory()
    {
        _selectionLabel.Text = "Historique modifié — sélectionnez une pièce";
    }

    private sealed class SnapshotCommand(string description, Action execute, Action undo) : IEditorCommand
    {
        public string Description => description;
        public void Execute() => execute();
        public void Undo() => undo();
    }

    private double Snap(double value) => _snapEnabled ? Math.Round(value / SnapStep) * SnapStep : value;

    private static void SetComponent(ref Vector3Data vector, int axis, double value)
    {
        vector = axis switch
        {
            0 => vector with { X = value },
            1 => vector with { Y = value },
            _ => vector with { Z = value }
        };
    }

    private static Vector3 ToVector3(Vector3Data value) => new((float)value.X, (float)value.Y, (float)value.Z);
    private static Vector3Data FromVector3(Vector3 value) => new(value.X, value.Y, value.Z);

    private void ResetCamera()
    {
        _yaw = 0.65f;
        _pitch = -0.42f;
        _distance = 13f;
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        if (_camera is null) return;
        var pivot = _camera.GetParent<Node3D>();
        pivot.Rotation = new Vector3(_pitch, _yaw, 0);
        _camera.Position = new Vector3(0, 0, _distance);
        _camera.LookAtFromPosition(_camera.GlobalPosition, Vector3.Zero, Vector3.Up);
    }
}
