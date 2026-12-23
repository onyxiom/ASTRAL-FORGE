using Godot;
using AstralForge.Domain;
using AstralForge.Editor;

namespace AstralForge;

public partial class AppBootstrap : Control
{
    public override void _Ready()
    {
        BuildMenu();
    }

    private void BuildMenu()
    {
        var background = new ColorRect
        {
            Color = new Color(0.035f, 0.045f, 0.065f),
            AnchorRight = 1,
            AnchorBottom = 1
        };
        AddChild(background);

        var center = new CenterContainer
        {
            AnchorRight = 1,
            AnchorBottom = 1
        };
        AddChild(center);

        var panel = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(420, 300),
            Alignment = BoxContainer.AlignmentMode.Center
        };
        panel.AddThemeConstantOverride("separation", 18);
        center.AddChild(panel);

        panel.AddChild(new Label
        {
            Text = "ASTRAL FORGE",
            HorizontalAlignment = HorizontalAlignment.Center,
            AddThemeFontSizeOverride = { ["font_size"] = 34 }
        });
        panel.AddChild(new Label
        {
            Text = "Conception et assemblage de vaisseaux spatiaux",
            HorizontalAlignment = HorizontalAlignment.Center
        });

        var create = new Button
        {
            Text = "Nouveau projet",
            CustomMinimumSize = new Vector2(0, 52)
        };
        create.Pressed += OpenEditor;
        panel.AddChild(create);

        var quit = new Button
        {
            Text = "Quitter",
            CustomMinimumSize = new Vector2(0, 42)
        };
        quit.Pressed += () => GetTree().Quit();
        panel.AddChild(quit);
    }

    private void OpenEditor()
    {
        var document = new ProjectDocument { Name = "Nouveau vaisseau" };
        var editor = new EditorWorkspace(document);
        RemoveAllChildren();
        AddChild(editor);
    }

    private void RemoveAllChildren()
    {
        foreach (var child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }
    }
}
