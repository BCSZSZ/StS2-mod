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
    private readonly AtlasTexture _cover = new();

    public static void Initialize()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var mod = new Mod();
        mod.RegisterCover();
        tree.NodeAdded += mod.OnNodeAdded;
        GD.Print("[SantaHats] Ready.");
    }

    private void RegisterCover()
    {
        using var stream = typeof(Mod).Assembly.GetManifestResourceStream("SantaHats.mod_image.png");
        if (stream == null)
        {
            GD.PushWarning("[SantaHats] Missing embedded cover.");
            return;
        }
        var bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        using var image = new Image();
        var error = image.LoadPngFromBuffer(bytes);
        if (error != Error.Ok)
        {
            GD.PushWarning($"[SantaHats] Cannot decode cover: {error}");
            return;
        }

        // Center the square preview in the mod menu's left-aligned 603 x 380 area.
        // Keep the atlas alive across menu cache clears, without a separate PCK.
        image.GenerateMipmaps();
        _cover.Atlas = ImageTexture.CreateFromImage(image);
        _cover.Region = new Rect2(0, 0, image.GetWidth(), image.GetHeight());
        var padding = image.GetHeight() * (603f / 380f) - image.GetWidth();
        _cover.Margin = new Rect2(padding / 2, 0, padding, 0);
        _cover.TakeOverPath("res://SantaHats/mod_image.png");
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
        bool jester = rig is "fool" or "fool_merchant" or "restsite_fool" or "character_select_fool";
        if (fittings.Length == 0 && !jester)
            return;

        var spine = new MegaSprite(sprite);
        sprite.RunWhenSpineReady(spine, state =>
        {
            if (!sprite.IsInsideTree())
                return;

            if (jester)
            {
                _art.Jester.Attach(sprite, spine, rig);
                return;
            }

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
                Node2D anchor;
                if (fit.Cut == Cut.Silent)
                {
                    if (skeleton.FindSlot("hood top") == null || skeleton.FindSlot("top horn") == null ||
                        skeleton.FindBone("head_twist") == null)
                    {
                        GD.PushWarning($"[SantaHats] Missing hood or antler for {rig}, skipping.");
                        continue;
                    }
                    // The near horn moves independently. Draw the crown between the hood
                    // and horn. Spine reorders these slots after each pose, counting the
                    // old node position if it was earlier in the previous draw order.
                    anchor = MegaSlotNode.Create(sprite, "hood top");
                    spine.ConnectWorldTransformsChanged(Callable.From<Node2D>(s => s.MoveChild(anchor, -1)));
                }
                else
                {
                    anchor = ClassDB.Instantiate("SpineBoneNode").As<Node2D>();
                    sprite.AddChild(anchor);
                    anchor.Set("bone_name", fit.Bone);
                }
                anchor.Name = name;
                var hat = _art.Add(anchor);
                _art.Fit(hat, fit.Cut, new(fit.X, fit.Y), fit.Width, fit.Degrees);
                if (fit.Cut == Cut.Silent)
                    AttachHornBinding(sprite, spine, hat);
                if (rig.StartsWith("rest_site_", StringComparison.Ordinal))
                {
                    // Atlas export scales in the rest-site rigs.
                    float density = fit.Cut switch
                    {
                        Cut.Necrobinder => .569f, Cut.Defect => .480f, Cut.Osty => .410f, _ => .505f
                    };
                    var pom = hat.GetNode<Sprite2D>("Cloth/Pom");
                    _art.MatchRestAtlas(hat, density * hat.Scale.X);
                    hat.GetNode<Sprite2D>("Cloth").UseParentMaterial = true;
                    _art.MatchRestAtlas(pom, density * hat.Scale.X * pom.Scale.X);
                }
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

    private void AttachHornBinding(Node2D sprite, MegaSprite spine, Sprite2D hat)
    {
        // The horn moves as much as 46 artwork pixels relative to the hood on a hit.
        // Express the lip in head_twist space measured in the idle pose.
        var horn = ClassDB.Instantiate("SpineBoneNode").As<Node2D>();
        horn.Name = "SantaHornBinding";
        sprite.AddChild(horn);
        horn.Set("bone_name", "head_twist");
        var binding = new Sprite2D
        {
            Texture = hat.Texture, RegionEnabled = true, RegionRect = new(800, 0, 400, 320),
            TextureFilter = hat.TextureFilter, Centered = false, Offset = hat.Offset,
            Position = new(-5.77f, -40.66f), RotationDegrees = 55.72f, Scale = hat.Scale
        };
        horn.AddChild(binding);
        hat.VisibilityChanged += () => binding.Visible = hat.Visible;
        var seam = _art.HornSeam();
        hat.Material = seam;
        // Pull the nearby wool along with the opening. Keep the brow and tail hinge fixed.
        var root = new Vector2(-43, -13);
        spine.ConnectWorldTransformsChanged(Callable.From<Node2D>(_ =>
        {
            if (!hat.Visible || Math.Abs(hat.GlobalTransform.Determinant()) < 1e-8f)
                return;
            var offset = hat.ToLocal(binding.ToGlobal(root)) - root;
            seam.SetShaderParameter("pull", offset);
        }));
    }

    internal static bool HasAttachment(GodotObject slot)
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
