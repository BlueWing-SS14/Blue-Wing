// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.CCVar;
using Robust.Client.Audio;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared;
using Robust.Shared.Audio.Sources;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Terminal;

/// <summary>
///     The hum of old hardware while a console is open. It winds up together with the flash of the screen and runs down
///     when the console is closed. Several open consoles share one hum. Follows the interface volume.
/// </summary>
public sealed partial class TerminalHumUIController : UIController
{
    [Dependency] private IAudioManager _audio = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const string Sound = "/Audio/_BW/UserInterface/terminal_hum.ogg";

    /// <summary>Loudness next to a click of a key, which is at 0.25. The hum never stops, so it has to stay behind.</summary>
    private const float MaxGain = 0.3f;

    private const float WindUpTime = 0.6f;
    private const float RunDownTime = 0.3f;

    /// <summary>Pitch at standstill, full speed is 1.</summary>
    private const float LowPitch = 0.6f;

    private IAudioSource? _source;
    private int _screens;
    private float _power;

    public void Start()
    {
        _screens++;
    }

    public void Stop()
    {
        _screens--;
    }

    public override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var on = _screens > 0 && _config.GetCVar(CVars.InterfaceAudio);
        if (!on && _power <= 0)
            return;

        _power = Math.Clamp(_power + (on ? args.DeltaSeconds / WindUpTime : -args.DeltaSeconds / RunDownTime), 0, 1);

        if (_power <= 0)
        {
            _source?.StopPlaying();
            return;
        }

        _source ??= CreateSource();
        if (_source == null)
            return;

        _source.Gain = MaxGain * _power * _config.GetCVar(CCVars.InterfaceVolume);
        _source.Pitch = MathHelper.Lerp(LowPitch, 1, _power);

        if (!_source.Playing)
            _source.StartPlaying();
    }

    private IAudioSource? CreateSource()
    {
        var source = _audio.CreateAudioSource(_cache.GetResource<AudioResource>(Sound));
        if (source == null)
            return null;

        source.Global = true;
        source.Looping = true;
        return source;
    }
}
