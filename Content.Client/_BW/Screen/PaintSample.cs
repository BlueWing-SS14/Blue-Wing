// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Content.Shared.Doors.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._BW.Screen;

/// <summary>
///     A page of a catalogue of paints: a large sample of what is chosen, its name and, where the paint is a plain
///     colour, a strip of it. A door is shown closed and open.
/// </summary>
public sealed partial class PaintSample : PanelContainer
{
    [Dependency] private IEntityManager _ent = default!;

    private readonly EntityPrototypeView _view;
    private readonly TextureRect _picture;
    private readonly Label _name;
    private readonly PanelContainer _colour;
    private readonly BoxContainer _doors;
    private readonly ScreenKey _closed;
    private readonly ScreenKey _open;
    private EntityUid? _shown;

    public PaintSample()
    {
        IoCManager.InjectDependencies(this);
        AddStyleClass(DeviceClass.Screen);
        SetWidth = 230;
        AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 8,
            Margin = new Thickness(8),
            Children =
            {
                new Label { Text = Loc.GetString("bw-device-painter-sample"), StyleClasses = { DeviceClass.Marking } },
                new Control
                {
                    SetHeight = 200,
                    Children =
                    {
                        (_view = new EntityPrototypeView
                        {
                            Scale = new Vector2(5, 5),
                            OverrideDirection = Direction.South,
                            HorizontalAlignment = HAlignment.Center,
                            VerticalAlignment = VAlignment.Center,
                        }),
                        (_picture = new TextureRect
                        {
                            SetSize = new Vector2(160, 160),
                            Stretch = TextureRect.StretchMode.KeepAspectCentered,
                            HorizontalAlignment = HAlignment.Center,
                            VerticalAlignment = VAlignment.Center,
                        }),
                    },
                },
                (_name = new Label { StyleClasses = { DeviceClass.ReadoutGreen }, ClipText = true, Align = Label.AlignMode.Center, MouseFilter = MouseFilterMode.Pass }),
                (_colour = new PanelContainer { SetHeight = 14, Visible = false }),
                (_doors = new BoxContainer
                {
                    SeparationOverride = 6,
                    Visible = false,
                    Children =
                    {
                        (_closed = new ScreenKey { Text = Loc.GetString("bw-device-painter-closed"), HorizontalExpand = true, Active = true }),
                        (_open = new ScreenKey { Text = Loc.GetString("bw-device-painter-open"), HorizontalExpand = true }),
                    },
                }),
            },
        });
        _closed.OnPressed += _ => ShowDoor(false);
        _open.OnPressed += _ => ShowDoor(true);
    }

    public void ShowThing(EntProtoId prototype, string name)
    {
        SetName(name);
        _view.SetPrototype(prototype);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        // The sample is only made while it is on the screen, and made again for another paint.
        if (_view.Entity?.Owner == _shown)
            return;

        _shown = _view.Entity?.Owner;
        _doors.Visible = _ent.HasComponent<DoorComponent>(_shown);
        ShowDoor(_open.Active);
    }

    public void ShowPicture(Texture? texture, string name, Color? colour)
    {
        SetName(name);
        _picture.Texture = texture;
        _picture.Modulate = colour ?? Color.White;
        _colour.Visible = colour != null;
        if (colour is { } paint)
            _colour.PanelOverride = new StyleBoxFlat(paint) { BorderColor = DevicePalettes.PhosphorDim, BorderThickness = new Thickness(2) };
    }

    private void SetName(string name)
    {
        _name.Text = name;
        _name.ToolTip = name;
    }

    private void ShowDoor(bool open)
    {
        _closed.Active = !open;
        _open.Active = open;
        if (_view.Entity is not { } shown ||
            !_ent.TryGetComponent<DoorComponent>(shown.Owner, out var door) ||
            !_ent.TryGetComponent<SpriteComponent>(shown.Owner, out var sprite))
            return;

        var sprites = _ent.System<SpriteSystem>();
        foreach (var (layer, state) in open ? door.OpenSpriteStates : door.ClosedSpriteStates)
        {
            if (sprites.LayerMapTryGet((shown.Owner, sprite), layer, out var index, false))
                sprites.LayerSetRsiState((shown.Owner, sprite), index, state);
        }
    }
}
