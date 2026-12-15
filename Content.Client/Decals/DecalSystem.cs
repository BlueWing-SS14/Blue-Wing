using Content.Client.Decals.Overlays;
using Content.Shared.CCVar;
using Content.Shared.Decals;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.GameStates;
using Robust.Shared.Utility;
using static Content.Shared.Decals.DecalGridComponent;

namespace Content.Client.Decals;

// Trauma - completely rewrote decals to be entity based
public sealed partial class DecalSystem : SharedDecalSystem
{
    [Dependency] private IConfigurationManager _cfg = default!; // BW: graphics.decals CVar
    [Dependency] private IOverlayManager _overlayManager = default!;
    [Dependency] private SpriteSystem _sprites = default!;

    private DecalOverlay? _overlay;

    public override void Initialize()
    {
        base.Initialize();

        _overlay = new DecalOverlay(_sprites, EntityManager, ProtoMan);
        Subs.CVar(_cfg, BWCVars.GraphicsDecals, SetOverlayEnabled, true); // BW: toggle decals via CVar
    }

    // BW start: decal CVar overlay toggle
    private void SetOverlayEnabled(bool enabled)
    {
        if (_overlay == null)
            return;

        if (enabled)
        {
            if (!_overlayManager.HasOverlay<DecalOverlay>())
                _overlayManager.AddOverlay(_overlay);
        }
        else
        {
            if (_overlayManager.HasOverlay<DecalOverlay>())
                _overlayManager.RemoveOverlay(_overlay);
        }
    }
    // BW end

    public void ToggleOverlay()
    {
        if (_overlay == null)
            return;

        SetOverlayEnabled(!_overlayManager.HasOverlay<DecalOverlay>()); // BW: toggle via shared helper
    }

    public override void Shutdown()
    {
        base.Shutdown();

        if (_overlay == null)
            return;

        _overlayManager.RemoveOverlay(_overlay);
    }
}
