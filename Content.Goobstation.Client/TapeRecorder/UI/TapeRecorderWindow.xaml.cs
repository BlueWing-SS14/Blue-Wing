// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device; // BW
using Content.Client.UserInterface.Controls;
using Content.Goobstation.Shared.TapeRecorder;
using Robust.Shared.Timing;

namespace Content.Goobstation.Client.TapeRecorder.UI;

[GenerateTypedNameReferences]
public sealed partial class TapeRecorderWindow : FancyWindow
{
    [Dependency] private IEntityManager _entMan = default!;

    public EntityUid Owner;
    private bool _onCooldown;
    private bool _hasCasette;
    private TapeRecorderMode _mode = TapeRecorderMode.Stopped;

    // BW start: keys, a cassette and a counter instead of a slider
    private readonly Dictionary<TapeRecorderMode, DevicePictureKey> _keys = new();
    private float _time;
    private float _maxTime;
    // BW end

    public Action<TapeRecorderMode>? OnModeChanged;
    public Action? OnPrintTranscript;

    public TapeRecorderWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        // BW start
        foreach (var mode in Enum.GetValues<TapeRecorderMode>())
        {
            var name = mode.ToString().ToLower();
            var key = new DevicePictureKey
            {
                Picture = mode switch
                {
                    TapeRecorderMode.Recording => DevicePictureKey.Sign.Record,
                    TapeRecorderMode.Playing => DevicePictureKey.Sign.Play,
                    TapeRecorderMode.Rewinding => DevicePictureKey.Sign.Rewind,
                    _ => DevicePictureKey.Sign.Stop,
                },
                Text = Loc.GetString($"bw-device-tape-{name}"),
                HorizontalExpand = true,
                MinWidth = 104,
            };
            key.OnPressed += _ =>
            {
                Press(mode);
                OnModeChanged?.Invoke(mode);
            };
            _keys[mode] = key;
            Buttons.AddChild(key);
        }

        Press(_mode);
        // BW end

        PrintButton.OnPressed += _ => OnPrintTranscript?.Invoke();

        SetEnabled(TapeRecorderMode.Recording, false);
        SetEnabled(TapeRecorderMode.Playing, false);
        SetEnabled(TapeRecorderMode.Rewinding, false);
    }

    // BW start: only one key is down, the others jump out
    private void Press(TapeRecorderMode mode)
    {
        foreach (var (other, key) in _keys)
        {
            key.Pressed = other == mode;
        }
    }

    private void SetTime(float time)
    {
        _time = Math.Clamp(time, 0, _maxTime);
        Counter.Value = MathF.Floor(_time);
        Bay.Progress = _maxTime > 0 ? _time / _maxTime : 0;
    }
    // BW end

    public void UpdatePrint(bool disabled)
    {
        PrintButton.Disabled = disabled;
        _onCooldown = disabled;
    }

    public void UpdateState(TapeRecorderState state)
    {
        if (!_entMan.TryGetComponent<TapeRecorderComponent>(Owner, out var comp))
            return;

        _mode = comp.Mode; // TODO: update UI on handling state instead of adding UpdateUI to everything
        _hasCasette = state.HasCasette;

        // BW start
        Bay.Loaded = _hasCasette;
        Bay.Title = state.CassetteName;
        CassetteSign.State = _hasCasette ? DeviceLampState.Green : DeviceLampState.Off;
        _maxTime = _hasCasette ? state.MaxTime : 0;
        TapeLength.Text = Loc.GetString("bw-device-tape-length", ("time", (int) _maxTime));
        SetTime(state.CurrentTime);
        Press(_mode);
        // BW end

        // When tape is ejected or a button can't be used, disable it
        // Server will change to paused once a tape is inactive
        var tapeLeft = state.CurrentTime < state.MaxTime;
        SetEnabled(TapeRecorderMode.Recording, tapeLeft);
        SetEnabled(TapeRecorderMode.Playing, tapeLeft);
        SetEnabled(TapeRecorderMode.Rewinding, state.CurrentTime > float.Epsilon);

    }

    private void SetEnabled(TapeRecorderMode mode, bool condition)
    {
        _keys[mode].Disabled = !(_hasCasette && condition); // BW
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        Bay.Speed = 0; // BW

        if (!_entMan.HasComponent<ActiveTapeRecorderComponent>(Owner))
            return;

        if (!_entMan.TryGetComponent<TapeRecorderComponent>(Owner, out var comp))
            return;

        if (_mode != comp.Mode)
        {
            _mode = comp.Mode;
            Press(_mode); // BW
        }

        var speed = _mode == TapeRecorderMode.Rewinding
            ? -comp.RewindSpeed
            : 1f;
        // BW start
        if (!_hasCasette || _mode == TapeRecorderMode.Stopped)
            return;

        Bay.Speed = speed * 0.5f;
        SetTime(_time + args.DeltaSeconds * speed);
        // BW end
    }
}
