// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Thief;

/// <summary>
///     Two columns of the same width, whatever is written in them. A grid gives its children more room to measure in than
///     they get in the end, and the text does not wrap.
/// </summary>
public sealed class PocketWall : Container
{
    private const float Gap = 8;

    private float Column(float width) => MathF.Floor((width - Gap) / 2);

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var height = 0f;
        for (var i = 0; i < ChildCount; i += 2)
        {
            height += (i > 0 ? Gap : 0) + MeasureRow(i, Column(availableSize.X));
        }

        return new Vector2(0, height);
    }

    private float MeasureRow(int first, float width)
    {
        var height = 0f;
        for (var i = first; i < Math.Min(first + 2, ChildCount); i++)
        {
            GetChild(i).Measure(new Vector2(width, float.PositiveInfinity));
            height = Math.Max(height, GetChild(i).DesiredSize.Y);
        }

        return height;
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var width = Column(finalSize.X);
        var top = 0f;
        for (var i = 0; i < ChildCount; i += 2)
        {
            var height = MeasureRow(i, width);
            GetChild(i).Arrange(UIBox2.FromDimensions(0, top, width, height));
            if (i + 1 < ChildCount)
                GetChild(i + 1).Arrange(UIBox2.FromDimensions(width + Gap, top, width, height));
            top += height + Gap;
        }

        return finalSize;
    }
}
