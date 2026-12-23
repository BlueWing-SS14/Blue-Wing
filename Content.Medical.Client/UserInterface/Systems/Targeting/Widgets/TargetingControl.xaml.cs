// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Medical.Common.Targeting;
using Robust.Client.ResourceManagement;

namespace Content.Medical.Client.UserInterface.Systems.Targeting.Widgets;

[GenerateTypedNameReferences]
public sealed partial class TargetingControl : UIWidget
{
    private readonly Dictionary<TargetBodyPart, TextureButton> _bodyPartControls;
    private readonly DollOverlay _overlay; // BW: doll overlay

    public event Action<TargetBodyPart>? OnSetTarget;

    public TargetingControl()
    {
        RobustXamlLoader.Load(this);

        _bodyPartControls = new Dictionary<TargetBodyPart, TextureButton>
        {
            // TODO: ADD EYE AND MOUTH TARGETING
            { TargetBodyPart.Head, HeadButton },
            { TargetBodyPart.Chest, ChestButton },
            // { TargetBodyPart.Groin, GroinButton }, inkymed
            { TargetBodyPart.LeftArm, LeftArmButton },
            // { TargetBodyPart.LeftHand, LeftHandButton }, inkymed
            { TargetBodyPart.RightArm, RightArmButton },
            // { TargetBodyPart.RightHand, RightHandButton }, inkymed
            { TargetBodyPart.LeftLeg, LeftLegButton },
            // { TargetBodyPart.LeftFoot, LeftFootButton }, inkymed
            { TargetBodyPart.RightLeg, RightLegButton },
            // { TargetBodyPart.RightFoot, RightFootButton }, inkymed
        };

        // BW start
        var resCache = IoCManager.Resolve<IResourceCache>();
        _overlay = new DollOverlay(_bodyPartControls, resCache);
        TargetDoll.AddChild(_overlay);
        TargetDoll.Texture = Theme.ResolveTexture("target_doll");

        foreach (var bodyPartButton in _bodyPartControls)
        {
            bodyPartButton.Value.MouseFilter = MouseFilterMode.Stop;
            bodyPartButton.Value.OnPressed += _ => OnSetTarget?.Invoke(bodyPartButton.Key);
        }
        // BW end
    }

    public void SetBodyPartsVisible(TargetBodyPart bodyPart)
    {
        _overlay.ActivePart = bodyPart; // BW: active body part
    }

    protected override void OnThemeUpdated() => TargetDoll.Texture = Theme.ResolveTexture("target_doll");

    public void SetTargetDollVisible(bool visible) => Visible = visible;

    // BW start
    private sealed class DollOverlay : Control
    {
        private const string DollPath = "/Textures/_Shitmed/Interface/Targeting/Doll/";
        private const float ReferenceDollSize = 32f;

        private readonly Dictionary<TargetBodyPart, TextureButton> _buttons;
        private readonly Dictionary<TargetBodyPart, PartRenderInfo> _parts;

        public TargetBodyPart ActivePart { get; set; }

        public DollOverlay(
            Dictionary<TargetBodyPart, TextureButton> buttons,
            IResourceCache resCache)
        {
            _buttons = buttons;
            MouseFilter = MouseFilterMode.Ignore;

            _parts = new Dictionary<TargetBodyPart, PartRenderInfo>
            {
                { TargetBodyPart.Head, LoadPart(resCache, "head", new UIBox2(11, 3, 20, 10), new UIBox2(10, 2, 21, 11)) },
                { TargetBodyPart.Chest, LoadPart(resCache, "torso", new UIBox2(11, 10, 20, 24), new UIBox2(10, 9, 21, 25)) },
                { TargetBodyPart.RightArm, LoadPart(resCache, "rightarm", new UIBox2(7, 11, 11, 23), new UIBox2(6, 10, 12, 23)) },
                { TargetBodyPart.LeftArm, LoadPart(resCache, "leftarm", new UIBox2(20, 11, 24, 23), new UIBox2(19, 10, 25, 23)) },
                { TargetBodyPart.RightLeg, LoadPart(resCache, "rightleg", new UIBox2(9, 20, 15, 32), new UIBox2(8, 19, 16, 32)) },
                { TargetBodyPart.LeftLeg, LoadPart(resCache, "leftleg", new UIBox2(16, 20, 22, 32), new UIBox2(15, 19, 23, 32)) },
            };
        }

        private static PartRenderInfo LoadPart(IResourceCache resCache, string name, UIBox2 activeRect, UIBox2 hoverRect)
        {
            return new PartRenderInfo(
                resCache.GetResource<TextureResource>($"{DollPath}{name}.png").Texture,
                resCache.GetResource<TextureResource>($"{DollPath}{name}_hover.png").Texture,
                activeRect,
                hoverRect);
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            var scaleX = PixelSize.X / ReferenceDollSize;
            var scaleY = PixelSize.Y / ReferenceDollSize;

            if (_parts.TryGetValue(ActivePart, out var active))
                DrawTexelRect(handle, active.ActiveTexture, active.ActiveRect, scaleX, scaleY);

            foreach (var (part, button) in _buttons)
            {
                if (!button.IsHovered || !_parts.TryGetValue(part, out var hovered))
                    continue;

                DrawTexelRect(handle, hovered.HoverTexture, hovered.HoverRect, scaleX, scaleY);
                break;
            }
        }

        private static void DrawTexelRect(
            DrawingHandleScreen handle,
            Texture texture,
            UIBox2 texelRect,
            float scaleX,
            float scaleY)
        {
            handle.DrawTextureRect(texture, new UIBox2(
                texelRect.Left * scaleX,
                texelRect.Top * scaleY,
                texelRect.Right * scaleX,
                texelRect.Bottom * scaleY));
        }

        private readonly record struct PartRenderInfo(
            Texture ActiveTexture,
            Texture HoverTexture,
            UIBox2 ActiveRect,
            UIBox2 HoverRect);
    }
    // BW end
}
