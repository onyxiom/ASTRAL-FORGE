using Godot;

namespace AstralForge.Editor;

/// <summary>
/// First-run guided lesson for creating the three basic solid primitives.
/// The lesson uses the same creation commands as the editor toolbar.
/// </summary>
public partial class GuidedTutorial : Control
{
    private readonly Action<string, string> _createPrimitive;
    private readonly bool[] _created = new bool[3];
    private readonly string[] _ids = ["primitive.box", "primitive.cone", "primitive.sphere"];
    private readonly string[] _names = ["Bloc", "Cône", "Sphère"];
    private readonly string[] _titles = ["1 / 3 — Créer un bloc", "2 / 3 — Créer un cône", "3 / 3 — Créer une sphère"];
    private readonly string[] _instructions =
    [
        "Le bloc est la forme de base pour construire une coque ou une structure.\n\nClique sur « Créer le bloc ». La pièce sera ajoutée au centre de la scène et sélectionnée automatiquement. Ensuite, regarde l’inspecteur à droite : tu peux régler sa largeur X, sa hauteur Y et sa profondeur Z.",
        "Le cône est utile pour apprendre à manipuler une forme avec un rayon et une hauteur.\n\nClique sur « Créer le cône ». Dans l’inspecteur, modifie le rayon et la hauteur pour voir la forme se reconstruire. Tu peux aussi faire tourner la vue avec le clic droit maintenu.",
        "La sphère permet de créer des éléments arrondis.\n\nClique sur « Créer la sphère ». Dans l’inspecteur, change son rayon. Tu peux sélectionner les pièces dans la liste « Structure du vaisseau » à gauche."
    ];

    private int _step;
    private Label _progress = null!;
    private Label _heading = null!;
    private Label _body = null!;
    private Label _status = null!;
    private Button _createButton = null!;
    private Button _previousButton = null!;
    private Button _nextButton = null!;

    public GuidedTutorial(Action<string, string> createPrimitive) => _createPrimitive = createPrimitive;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var backdrop = new ColorRect
        {
            Color = new Color(0.015f, 0.025f, 0.045f, 0.88f),
            MouseFilter = MouseFilterEnum.Stop
        };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(620, 390) };
        center.AddChild(panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        panel.AddChild(content);

        _progress = new Label();
        _progress.AddThemeColorOverride("font_color", new Color(0.35f, 0.75f, 1f));
        content.AddChild(_progress);

        _heading = new Label();
        _heading.AddThemeFontSizeOverride("font_size", 25);
        content.AddChild(_heading);

        _body = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(570, 170)
        };
        content.AddChild(_body);

        _status = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _status.AddThemeColorOverride("font_color", new Color(0.55f, 0.85f, 0.65f));
        content.AddChild(_status);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 10);
        content.AddChild(actions);

        _previousButton = new Button { Text = "Précédent" };
        _previousButton.Pressed += () => { _step = Math.Max(0, _step - 1); Refresh(); };
        actions.AddChild(_previousButton);

        _createButton = new Button { Text = "Créer la pièce", CustomMinimumSize = new Vector2(170, 42) };
        _createButton.Pressed += CreateCurrent;
        actions.AddChild(_createButton);

        _nextButton = new Button { Text = "Suivant", CustomMinimumSize = new Vector2(120, 42) };
        _nextButton.Pressed += Next;
        actions.AddChild(_nextButton);

        var close = new Button { Text = "Fermer le tutoriel" };
        close.Pressed += QueueFree;
        actions.AddChild(close);

        Refresh();
    }

    private void CreateCurrent()
    {
        if (_step >= 3) return;
        _createPrimitive(_ids[_step], _names[_step]);
        _created[_step] = true;
        Refresh();
    }

    private void Next()
    {
        if (_step < 3 && !_created[_step]) return;
        if (_step == 3)
        {
            QueueFree();
            return;
        }
        _step++;
        Refresh();
    }

    private void Refresh()
    {
        if (_step == 3)
        {
            _progress.Text = "TUTORIEL TERMINÉ";
            _heading.Text = "Tu connais les trois primitives de base";
            _body.Text = "Tu sais maintenant ajouter un bloc, un cône et une sphère, puis modifier leurs dimensions dans l’inspecteur.\n\nPour continuer : sélectionne une pièce, essaie Déplacer / Tourner / Échelle, puis utilise l’esquisse 2D pour créer un profil et l’extruder.";
            _status.Text = "Les pièces créées pendant le tutoriel restent dans ton projet.";
            _createButton.Visible = false;
            _previousButton.Visible = true;
            _nextButton.Text = "Terminer";
            _nextButton.Disabled = false;
            _previousButton.Disabled = false;
            return;
        }

        _progress.Text = $"PRISE EN MAIN — ÉTAPE {_step + 1} SUR 3";
        _heading.Text = _titles[_step];
        _body.Text = _instructions[_step];
        _status.Text = _created[_step] ? "✓ Pièce créée. Tu peux passer à l’étape suivante." : "Aucune pièce créée à cette étape.";
        _createButton.Visible = true;
        _createButton.Text = _created[_step] ? "Créer une autre pièce" : (_step == 2 ? "Créer la sphère" : "Créer le " + _names[_step].ToLowerInvariant());
        _previousButton.Disabled = _step == 0;
        _nextButton.Disabled = !_created[_step];
        _nextButton.Text = "Suivant";
    }
}
