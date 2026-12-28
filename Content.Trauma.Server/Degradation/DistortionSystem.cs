// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Degradation;

/// <summary>
/// Makes text look like it came through a failing transmitter.
/// </summary>
public sealed partial class DistortionSystem : EntitySystem
{
    [Dependency] private IRobustRandom _random = default!;

    /// <param name="amount">0 is slightly noisy, 1 is barely readable.</param>
    public string Distort(string message, float amount)
    {
        var muffleChance = MathHelper.Lerp(0.05f, 0.4f, amount);
        var noiseChance = Math.Clamp(MathHelper.Lerp(-0.1f, 0.5f, amount), 0f, 1f);
        var text = new StringBuilder();
        foreach (var word in message.Split(' '))
        {
            if (text.Length > 0)
                text.Append(' ');

            if (_random.Prob(noiseChance))
                text.Append(Loc.GetString("degradation-noise", ("variant", _random.Next(1, 5)))).Append(' ');

            foreach (var letter in word)
            {
                text.Append(char.IsLetterOrDigit(letter) && _random.Prob(muffleChance) ? '~' : letter);
            }
        }

        return text.ToString();
    }
}
