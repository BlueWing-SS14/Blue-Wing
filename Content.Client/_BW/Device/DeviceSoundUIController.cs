// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.CCVar;
using Robust.Client.Audio;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared;
using Robust.Shared.Audio.Sources;
using Robust.Shared.Configuration;

namespace Content.Client._BW.Device;

public enum DeviceSound : byte
{
    Breaker,
    Guard,
}

/// <summary>
///     Sounds of the parts that are not plain keys. Only the one who presses hears them.
/// </summary>
public sealed partial class DeviceSoundUIController : UIController
{
    [Dependency] private IAudioManager _audio = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private readonly Dictionary<DeviceSound, IAudioSource?> _sources = new();

    public void Play(DeviceSound sound)
    {
        if (!_config.GetCVar(CVars.InterfaceAudio))
            return;

        var (path, gain, pitch) = sound switch
        {
            DeviceSound.Breaker => ("/Audio/Machines/machine_switch.ogg", 0.5f, 0.9f),
            _ => ("/Audio/Machines/lightswitch.ogg", 0.3f, 1.2f),
        };

        if (!_sources.TryGetValue(sound, out var source))
        {
            source = _audio.CreateAudioSource(_cache.GetResource<AudioResource>(path));
            if (source != null)
                source.Global = true;
            _sources[sound] = source;
        }

        if (source == null)
            return;

        source.Gain = gain * _config.GetCVar(CCVars.InterfaceVolume);
        source.Pitch = pitch;
        source.Restart();
    }
}
