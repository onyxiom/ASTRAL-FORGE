using Godot;
using AstralForge.Domain;
using AstralForge.Editor;

namespace AstralForge.App;

public partial class AppBootstrap : Control
{
    private VBoxContainer _menu = null!;
    public override void _Ready() => BuildMainMenu();
    private void BuildMainMenu()
    {
        var center = new CenterContainer(); center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(center);
        _menu = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0), Alignment = BoxContainer.AlignmentMode.Center }; _menu.AddThemeConstantOverride("separation", 18); center.AddChild(_menu);
        var title = new Label { Text = "ASTRAL FORGE", HorizontalAlignment = HorizontalAlignment.Center }; title.AddThemeFontSizeOverride("font_size", 36); _menu.AddChild(title);
        _menu.AddChild(new Label { Text = "NATIVE SPACECRAFT DESIGN WORKSPACE", HorizontalAlignment = HorizontalAlignment.Center });
        AddMenuButton("Nouveau projet", CreateNewProject); AddMenuButton("Quitter", () => GetTree().Quit());
    }
    private void AddMenuButton(string text, Action callback)
    { var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 48) }; button.Pressed += callback; _menu.AddChild(button); }
    private void CreateNewProject()
    {
        var document = new ProjectDocument { Name = "Nouvelle conception" };
        foreach (Node child in GetChildren()) child.QueueFree();
        AddChild(new EditorWorkspace(document));
    }
}
