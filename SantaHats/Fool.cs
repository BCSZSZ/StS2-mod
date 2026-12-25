using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;

namespace SantaHats;

// Paint the existing two deforming points. The source mesh supplies the outline,
// lighting and animation. Independent cuffs extend past the mesh silhouette.
internal sealed class Fool(Hat art)
{
    private readonly ImageTexture _pattern = Hat.LoadLayer("Fool");
    private ImageTexture? _cuff, _restCuffs;
    private Shader? _roll;
    private Shader? _shader;

    private const string Roll = """
        shader_type canvas_item;
        uniform float pinch;
        varying vec4 tint;
        void vertex() { tint = COLOR; }
        void fragment() {
            // Shorten the pile inside the bend and let it fan out on the far side.
            float side = 2.0 * UV.x - 0.5;
            float y = (UV.y - 0.5) / (1.0 - pinch * side);
            COLOR = texture(TEXTURE, vec2(UV.x, clamp(y + 0.5, 0.0, 1.0))) * tint;
        }
        """;

    private const string Dye = """
        shader_type canvas_item;
        uniform sampler2D wool : source_color, filter_linear_mipmap, repeat_disable;
        uniform float paint_lod;
        uniform vec4 region;
        uniform bool rotated;
        uniform vec4 patch;
        uniform vec3 seam = vec3(0.0, 0.0, 1.0);
        uniform vec3 across;
        varying vec4 tint;
        varying vec2 fold;
        void vertex() {
            tint = COLOR;
            vec3 pos = vec3(VERTEX, 1.0);
            fold = vec2(dot(pos, across), dot(pos, seam));
        }
        void fragment() {
            vec2 p = (UV / TEXTURE_PIXEL_SIZE - region.xy) / region.zw;
            if (rotated) { p = vec2(1.0 - p.y, p.x); }
            float edge = fold.y + 16.0 - 0.004 * min(fold.x * fold.x, 8100.0);
            if (edge >= 0.0 && all(greaterThanEqual(p, vec2(0.0))) && all(lessThanEqual(p, vec2(1.0)))) {
                vec4 paint = textureLod(wool, (patch.xy + p * patch.zw) / vec2(textureSize(wool, 0)), paint_lod);
                vec3 dye = paint.rgb * (0.4 + 0.7 * texture(TEXTURE, UV).r);
                COLOR.rgb = mix(COLOR.rgb, dye * tint.rgb, paint.a);
            }
        }
        """;

    private Node2D Dress(Node2D sprite, string slot, Vector4 region, bool rotated, Vector4 patch, float paintLod = 0)
    {
        var material = new ShaderMaterial { Shader = _shader ??= new Shader { Code = Dye } };
        material.SetShaderParameter("wool", _pattern);
        material.SetShaderParameter("region", region);
        material.SetShaderParameter("rotated", rotated);
        material.SetShaderParameter("patch", patch);
        material.SetShaderParameter("paint_lod", paintLod);
        var anchor = MegaSlotNode.Create(sprite, slot);
        anchor.Call("set_normal_material", material);
        return anchor;
    }

    public void Attach(Node2D sprite, MegaSprite spine, string rig)
    {
        if (sprite.HasNode("SantaHat_bell_1"))
            return;

        var skeleton = spine.GetSkeleton()!;
        string[] points = rig switch
        {
            "fool" or "fool_merchant" => ["top_ear", "bottom_ear"],
            "restsite_fool" => ["head", "head_ear_overlap"],
            _ => ["head"]
        };
        if (skeleton.FindSlot("bell_1") == null || skeleton.FindSlot("bell_2") == null ||
            points.Any(name => skeleton.FindSlot(name) == null))
        {
            GD.PushWarning($"[SantaHats] Missing jester slots for {rig}, skipping.");
            return;
        }

        // Rectangles in the four v0.115.0 Spine atlases, including rotated packing.
        var first = new Vector2(12, .5f);
        var second = new Vector2(9.5f, 0);
        float diameter = 41;
        void Trim(Node2D parent, string slot, Vector2 center, float angle, float width)
        {
            bool moving = slot is "top_ear" or "bottom_ear";
            var fur = new Sprite2D
            {
                Name = parent.HasNode("Fur") ? "FurRight" : "Fur",
                Texture = moving ? (_cuff ??= Hat.LoadLayer("FoolCuff")) : art.Fur,
                Position = center, RotationDegrees = angle,
                Scale = Vector2.One * (width / 236), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
            };
            parent.AddChild(fur);
            Track(fur, slot);
            if (moving)
                FitRoll(spine, parent, fur, slot == "top_ear");
        }
        void RestTrim(Node2D parent, bool near)
        {
            // Each point meets the hood on its own foreshortened arc. The
            // original shadow still falls on the cloth underneath the pile.
            var fur = new Sprite2D
            {
                Name = near ? "Fur" : "FurRight", Texture = _restCuffs ??= Hat.LoadLayer("FoolRest"),
                RegionEnabled = true, RegionRect = new(near ? 0 : 224, 0, 224, 224),
                Position = near ? new(97.3f, -41) : new(96, 34), RotationDegrees = 90,
                Scale = Vector2.One * (63.3f / 224), ZIndex = 1,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
            };
            parent.AddChild(fur);
            art.MatchRestAtlas(fur, .581f * fur.Scale.X);
            Track(fur, "head");
        }
        void Track(Sprite2D piece, string name)
        {
            var slot = skeleton.FindSlot(name)!.BoundObject;
            void Follow(Node2D _)
            {
                using var color = slot.Call("get_color");
                piece.Modulate = color.AsColor();
                piece.Visible = Mod.HasAttachment(slot);
            }
            Follow(sprite);
            spine.ConnectWorldTransformsChanged(Callable.From<Node2D>(Follow));
        }
        Node2D head;
        switch (rig)
        {
            case "fool":
            case "fool_merchant":
                bool shop = rig == "fool_merchant";
                var front = Dress(sprite, "top_ear", shop ? new(1583, 387, 75, 70) : new(510, 217, 58, 62),
                    !shop, new(0, 0, 256, 256));
                var back = Dress(sprite, "bottom_ear", shop ? new(1583, 228, 67, 65) : new(850, 2, 54, 56),
                    shop, new(272, 0, 256, 256));
                Trim(front, "top_ear", new(-8, 8), 108, 72);
                Trim(back, "bottom_ear", new(21, 13), -51, 72);
                break;
            case "character_select_fool":
                head = Dress(sprite, "head", new(4567, 800, 619, 884), true, new(0, 266, 884, 619));
                Trim(head, "head", new(551, -325), 16, 496);
                Trim(head, "head", new(540, 334), 162, 501);
                first = new(18.5f, 12);
                second = new(22, -15.5f);
                diameter = 161;
                break;
            case "restsite_fool":
                // The dyed area is four times the native 113 x 84 head region.
                Dress(sprite, "head", new(535, 154, 84, 113), true, new(0, 896, 452, 336), paintLod: 2);
                head = Dress(sprite, "head_ear_overlap", new(535, 154, 84, 113), true, new(0, 896, 452, 336), paintLod: 2);
                RestTrim(head, true);
                RestTrim(head, false);
                first = new(5.5f, 1.5f);
                second = new(5, 1);
                diameter = 34;
                break;
        }

        void Cover(string name, Vector2 offset)
        {
            var anchor = MegaSlotNode.Create(sprite, name);
            anchor.Name = "SantaHat_" + name;
            var ball = new Sprite2D { Name = "Pom", Texture = art.Pom, Position = offset,
                Scale = Vector2.One * (diameter / 72), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps };
            anchor.AddChild(ball);
            if (rig == "restsite_fool")
                art.MatchRestAtlas(ball, .581f * ball.Scale.X);
            Track(ball, name);
        }
        Cover("bell_1", first);
        Cover("bell_2", second);
    }

    private void FitRoll(MegaSprite spine, Node2D parent, Sprite2D fur, bool front)
    {
        var roll = new ShaderMaterial { Shader = _roll ??= new Shader { Code = Roll } };
        fur.Material = roll;
        fur.RegionEnabled = true;
        fur.RegionRect = new(0, 0, 256, 224);
        if (front)
            fur.AddChild(new Sprite2D
            {
                Name = "HoodFold", Texture = fur.Texture, ShowBehindParent = true,
                RegionEnabled = true, RegionRect = new(256, 0, 256, 224)
            });
        using var value = parent.Call("get_normal_material");
        var dye = value.As<ShaderMaterial>();
        var rest = fur.Transform;
        var axis = Vector2.FromAngle(Mathf.DegToRad(front ? -145 : 39));
        void Fit(Node2D _)
        {
            if (Math.Abs(parent.GlobalTransform.Determinant()) < 1e-8f)
                return;
            if (spine.GetGlobalBoneTransform(front ? "ear_l1" : "ear_r1") is not { } first ||
                spine.GetGlobalBoneTransform(front ? "ear_l2" : "ear_r2") is not { } next)
                return;
            var local = parent.GlobalTransform.AffineInverse();
            var tangent = local.BasisXform(first.X);
            float tilt = axis.AngleTo(tangent);
            float bend = tangent.AngleTo(local.BasisXform(next.X));
            // The near seam is sewn to the face of the hood. The far one
            // projects behind it and follows more of the point's swing.
            float swing = Math.Clamp(tilt, -1.9f, 1.9f) * (front ? .24f : .8f);
            fur.Transform = rest.Rotated(swing);
            roll.SetShaderParameter("pinch", Math.Clamp(-.62f * bend - .35f * tilt, -.82f, .82f));

            // Convert the deformed mesh vertices to the cuff's artwork space.
            var inv = (parent.Transform * fur.Transform).AffineInverse();
            dye.SetShaderParameter("across", new Vector3(inv.X.X, inv.Y.X, inv.Origin.X));
            dye.SetShaderParameter("seam", new Vector3(inv.X.Y, inv.Y.Y, inv.Origin.Y));
        }
        Fit(parent);
        spine.ConnectWorldTransformsChanged(Callable.From<Node2D>(Fit));
    }
}
