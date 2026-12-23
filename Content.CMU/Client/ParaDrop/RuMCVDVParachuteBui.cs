using System.Globalization;
using System.Numerics;
using Content.Shared.CMU14.ParaDrop;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Maths;

namespace Content.Client.CMU14.ParaDrop;

public sealed class RuMCVDVParachuteBui(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    protected override void Open()
    {
        base.Open();
        var window = this.CreateWindow<RuMCVDVParachuteWindow>();
        if (EntMan.TryGetComponent(Owner, out RuMCVDVParachuteComponent? pack) && pack.Target is { } target)
        {
            window.XField.Text = target.X.ToString(CultureInfo.InvariantCulture);
            window.YField.Text = target.Y.ToString(CultureInfo.InvariantCulture);
        }

        window.Submit += (point, jump) => SendMessage(new RuMCVDVParachuteMessage(point, jump));
    }
}

public sealed class RuMCVDVParachuteWindow : DefaultWindow
{
    public readonly LineEdit XField = new() { HorizontalExpand = true };
    public readonly LineEdit YField = new() { HorizontalExpand = true };
    public event Action<Vector2i, bool>? Submit;

    public RuMCVDVParachuteWindow()
    {
        Title = Loc.GetString("rumc-vdv-drop-title");
        MinSize = new Vector2(370, 175);
        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 8 };
        AddChild(root);
        root.AddChild(new Label { Text = Loc.GetString("rumc-vdv-drop-hint") });
        var row = new BoxContainer { SeparationOverride = 8 };
        root.AddChild(row);
        row.AddChild(new Label { Text = "X" });
        row.AddChild(XField);
        row.AddChild(new Label { Text = "Y" });
        row.AddChild(YField);
        var buttons = new BoxContainer { SeparationOverride = 8 };
        root.AddChild(buttons);
        var save = new Button { Text = Loc.GetString("rumc-vdv-drop-save"), HorizontalExpand = true };
        var jump = new Button { Text = Loc.GetString("rumc-vdv-drop-jump"), HorizontalExpand = true };
        buttons.AddChild(save);
        buttons.AddChild(jump);
        var error = new Label { Text = Loc.GetString("rumc-vdv-drop-invalid"), Visible = false };
        root.AddChild(error);
        save.OnPressed += _ => Send(false);
        jump.OnPressed += _ => Send(true);

        void Send(bool now)
        {
            if (!Read(XField, out var x) || !Read(YField, out var y))
            {
                error.Visible = true;
                return;
            }
            error.Visible = false;
            Submit?.Invoke(new Vector2i(x, y), now);
        }
    }

    private static bool Read(LineEdit field, out int value) =>
        int.TryParse(field.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) &&
        value is >= -RuMCVDVParachuteComponent.Limit and <= RuMCVDVParachuteComponent.Limit;
}
