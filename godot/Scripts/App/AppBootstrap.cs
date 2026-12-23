using Godot;
using AstralForge.Domain;

namespace AstralForge.App;

public partial class AppBootstrap : Control
{
    private ProjectDocument? _activeProject;
    private VBoxContainer _menu = null!;

    public override void _Ready()
    {
        BuildMainMenu();
    }

    private void BuildMainMenu()
    {
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        _menu = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(440, 0),
            Alignment = BoxContainer.AlignmentMode.Center
        };
        _menu.AddThemeConstantOverride("separation", 18);
        center.AddChild(_menu);

        var title = new Label
        {
            Text = "ASTRAL FORGE",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 34);
        _menu.AddChild(title);

        var subtitle = new Label
        {
            Text = "NATIVE SPACECRAFT DESIGN WORKSPACE",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        subtitle.AddThemeFontSizeOverride("font_size", 12);
        _menu.AddChild(subtitle);

        AddMenuButton("Nouveau projet", CreateNewProject);
        AddMenuButton("Quitter", () => GetTree().Quit());
    }

    private void AddMenuButton(string text, Action callback)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(0, 48),
            FocusMode = Control.FocusModeEnum.All
        };
        button.Pressed += callback;
        _menu.AddChild(button);
    }

    private void CreateNewProject()
    {
        _activeProject = new ProjectDocument { Name = "Nouvelle conception" };

        foreach (Node child in GetChildren())
            child.QueueFree();

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var content = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(620, 0),
            Alignment = BoxContainer.AlignmentMode.Center
        };
        content.AddThemeConstantOverride("separation", 14);
        center.AddChild(content);

        var title = new Label
        {
            Text = _activeProject.Name,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 28);
        content.AddChild(title);

        var status = new Label
        {
            Text = "Le document est initialisé. Le viewport 3D et les outils de conception arrivent dans les prochaines étapes.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        content.AddChild(status);

        var back = new Button { Text = "Retour au menu", CustomMinimumSize = new Vector2(0, 44) };
        back.Pressed += ReturnToMenu;
        content.AddChild(back);
    }

    private void ReturnToMenu()
    {
        foreach (Node child in GetChildren())
            child.QueueFree();
        BuildMainMenu();
    }
}
