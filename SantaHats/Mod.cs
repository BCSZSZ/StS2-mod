using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace SantaHats;

[ModInitializer(nameof(Initialize))]
public sealed class Mod
{
    private readonly Hat _art = new();
    private readonly StringName _spineClass = new("SpineSprite");

    public static void Initialize()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        tree.NodeAdded += new Mod().OnNodeAdded;
        GD.Print("[SantaHats] Ready.");
    }

    private void OnNodeAdded(Node node)
    {
        // Wait until the scene has finished entering the tree before adding children.
        if (node is Node2D sprite && sprite.IsClass(_spineClass))
            Callable.From(() => DressSpine(sprite)).CallDeferred();
        else if (node is Control control && Portraits.IsTarget(control))
            Callable.From(() => Portraits.Attach(control, _art)).CallDeferred();
        else if (node is Sprite2D minion && minion.Name == "vfx_minion_dive_bomb_minion")
            Callable.From(() => DressDivingMinion(minion)).CallDeferred();
    }

    private void DressSpine(Node2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite) || !sprite.IsInsideTree())
            return;

        var entity = (sprite.GetParent().GetParent() as NCreature)?.Entity;
        if (entity != null && !entity.IsPlayer && !entity.IsPet)
            return;

        using var data = sprite.Get("skeleton_data_res");
        var path = data.As<Resource>()?.ResourcePath;
        const string suffix = "_skel_data.tres";
        if (path == null || !path.EndsWith(suffix, StringComparison.Ordinal))
            return;
        var rig = Path.GetFileName(path)[..^suffix.Length];
        var fittings = Fitting.For(rig);
        if (fittings.Length == 0)
            return;

        var spine = new MegaSprite(sprite);
        sprite.RunWhenSpineReady(spine, state =>
        {
            if (!sprite.IsInsideTree())
                return;

            var skeleton = spine.GetSkeleton()!;
            foreach (var fit in fittings)
            {
                var name = "SantaHat_" + fit.Bone;
                if (sprite.HasNode(name))
                    continue;
                using var bone = skeleton.FindBone(fit.Bone)?.BoundObject;
                var slot = fit.Slot == null ? null : skeleton.FindSlot(fit.Slot)?.BoundObject;
                if (bone == null || (fit.Slot != null && slot == null))
                {
                    GD.PushWarning($"[SantaHats] Missing bone or slot for {rig}/{fit.Bone}, skipping.");
                    continue;
                }
                // Native Follow mode tracks the final animated pose, including flips and squash.
                var anchor = ClassDB.Instantiate("SpineBoneNode").As<Node2D>();
                anchor.Name = name;
                sprite.AddChild(anchor);
                anchor.Set("bone_name", fit.Bone);
                var hat = _art.Add(anchor);
                _art.Fit(hat, fit.Cut, new(fit.X, fit.Y), fit.Width, fit.Degrees);
                spine.ConnectWorldTransformsChanged(Hat.Motion(hat, fit.Cut));
                if (slot != null)
                {
                    // Birds and Pael swap attachments mid-animation. Hiding the anchor
                    // stops native tracking and leaves the first returning frame stale.
                    void Refresh(Node2D _) => hat.Visible = HasAttachment(slot);
                    Refresh(sprite);
                    spine.ConnectWorldTransformsChanged(Callable.From<Node2D>(Refresh));
                }
                else if (spine.HasAnimation("die"))
                {
                    // This also covers game-over visuals without a combat entity.
                    void Refresh() => hat.Visible = state.GetCurrentAnimationName() is not ("die" or "dead_loop");
                    Refresh();
                    spine.ConnectAnimationStarted(Callable.From<Node2D, GodotObject, GodotObject>(
                        (_, _, _) => Refresh()));
                }
            }
        });
    }

    private static bool HasAttachment(GodotObject slot)
    {
        using var value = slot.Call("get_attachment");
        using var attachment = value.AsGodotObject();
        return attachment != null;
    }

    private void DressDivingMinion(Sprite2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite) || !sprite.IsInsideTree() || sprite.HasNode("SantaHat"))
            return;

        var hat = _art.Add(sprite);
        void FitFrame()
        {
            var (x, y, width, angle) = Path.GetFileNameWithoutExtension(sprite.Texture?.ResourcePath) switch
            {
                "minion_divebomb_flop" => (25, -70, 83, 6),
                "minion_divebomb_roll" => (7, -50, 86, -14),
                "minion_divebomb_dive" => (32, -53, 76, 15),
                _ => (0, 0, 0, 0)
            };
            _art.Fit(hat, Cut.Knit, new(x, y), width, angle);
        }

        // The minion hides via SelfModulate while its impact particles keep playing.
        var tree = sprite.GetTree();
        void SyncVisibility() => hat.Visible = sprite.SelfModulate.A > 0;
        sprite.TextureChanged += FitFrame;
        tree.ProcessFrame += SyncVisibility;
        sprite.TreeExiting += () => tree.ProcessFrame -= SyncVisibility;
        FitFrame();
        SyncVisibility();
    }
}
