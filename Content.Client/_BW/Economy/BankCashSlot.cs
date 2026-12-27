using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Economy;

public sealed partial class BankCashSlot : BaseButton
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float SlotHeight = 28;
    private const float Mouth = 14;
    private const float NoteWidth = 112;
    private const float NoteHeight = 60;
    private const float Raised = 52;
    private const float Speed = 220;

    private static readonly Color NoteColor = Color.FromHex("#55683C");
    private static readonly Color NoteLight = Color.FromHex("#7E9460");
    private static readonly Color NoteDark = Color.FromHex("#2F3A22");

    private readonly BankSystem _bank;
    private readonly Font _font;
    private readonly StyleBoxTexture _slot;
    private readonly Label _hint;

    private int _shown;
    private float _visible;

    public int Cash { get; private set; }

    public BankCashSlot()
    {
        IoCManager.InjectDependencies(this);

        _bank = _entMan.System<BankSystem>();
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        _slot = new StyleBoxTexture { Texture = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "feed_slot.png") };
        _slot.SetPatchMargin(StyleBox.Margin.Horizontal, 10);

        MouseFilter = MouseFilterMode.Stop;
        MinHeight = SlotHeight - Mouth + NoteHeight + 4;
        ToolTip = Loc.GetString("bank-ui-slot-tooltip");
        AddChild(_hint = new Label
        {
            Text = Loc.GetString("bank-ui-slot-empty"),
            StyleClasses = { DeviceClass.Marking },
            Align = Label.AlignMode.Center,
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(0, 0, 0, SlotHeight),
        });
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        Cash = _bank.GetHeldCash();
        Disabled = Cash <= 0;
        if (Cash > 0)
            _shown = Cash;

        var target = Cash <= 0 ? 0 : IsHovered ? Raised - 6 : Raised;
        if (_config.GetCVar(CCVars.ReducedMotion))
            _visible = target;
        else if (_visible < target)
            _visible = Math.Min(target, _visible + args.DeltaSeconds * Speed);
        else
            _visible = Math.Max(target, _visible - args.DeltaSeconds * Speed);

        _hint.Visible = _visible <= 0;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var top = Height - SlotHeight;
        _slot.Modulate = IsHovered && !Disabled ? new Color(1.12f, 1.12f, 1.12f) : Color.White;
        _slot.Draw(handle, UIBox2.FromDimensions(0, top * UIScale, PixelWidth, SlotHeight * UIScale), UIScale);

        var visible = MathF.Floor(_visible / DevicePen.Cell);
        if (visible <= 0)
            return;

        var pen = new DevicePen(handle, UIScale);
        var width = NoteWidth / DevicePen.Cell;
        var left = MathF.Floor((Width - NoteWidth) / 2 / DevicePen.Cell);
        var bottom = MathF.Floor((top + Mouth) / DevicePen.Cell);
        var y = bottom - visible;

        pen.Rect(left, y, width, visible, DevicePalettes.Outline);
        pen.Rect(left + 1, y + 1, width - 2, visible - 1, NoteColor);
        Clipped(3, 1, NoteLight, 3, width - 6);
        Clipped(4, 18, NoteLight, 3, 1);
        Clipped(4, 18, NoteLight, width - 4, 1);
        Clipped(22, 1, NoteLight, 3, width - 6);
        Clipped(7, 11, NoteDark, 6, width - 12);

        if (visible > 20)
            pen.Text(_font, _shown.ToString(), left + width / 2, y + 12.5f, DevicePalettes.Paper);

        return;

        void Clipped(float offset, float height, Color color, float x, float length)
        {
            pen.Rect(left + x, y + offset, length, Math.Min(height, visible - offset), color);
        }
    }
}
