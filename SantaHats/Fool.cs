using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;

namespace SantaHats;

// Paint the existing two deforming points. The source mesh supplies the outline,
// lighting and animation. Independent cuffs extend past the mesh silhouette.
internal sealed class Fool(Hat art)
{
    private readonly ImageTexture _pattern = Hat.LoadLayer("Fool");
    private Shader? _shader;

    private const string Dye = """
        shader_type canvas_item;
        uniform sampler2D wool : source_color, filter_linear, repeat_disable;
        uniform vec4 region;
        uniform bool rotated;
        uniform vec4 patch;
        uniform vec3 seam = vec3(0.0, 0.0, 1.0);
        varying vec4 tint;
        varying float distance_to_seam;
        void vertex() {
            tint = COLOR;
            distance_to_seam = dot(vec3(VERTEX, 1.0), seam);
        }
        void fragment() {
            vec2 p = (UV / TEXTURE_PIXEL_SIZE - region.xy) / region.zw;
            if (rotated) { p = vec2(1.0 - p.y, p.x); }
            if (distance_to_seam >= 0.0 && all(greaterThanEqual(p, vec2(0.0))) && all(lessThanEqual(p, vec2(1.0)))) {
                vec4 paint = texture(wool, (patch.xy + p * patch.zw) / vec2(textureSize(wool, 0)));
                vec3 dye = paint.rgb * (0.4 + 0.7 * texture(TEXTURE, UV).r);
                COLOR.rgb = mix(COLOR.rgb, dye * tint.rgb, paint.a);
            }
        }
        """;

    private Node2D Dress(Node2D sprite, string slot, Vector4 region, bool rotated, Vector4 patch)
    {
        var material = new ShaderMaterial { Shader = _shader ??= new Shader { Code = Dye } };
        material.SetShaderParameter("wool", _pattern);
        material.SetShaderParameter("region", region);
        material.SetShaderParameter("rotated", rotated);
        material.SetShaderParameter("patch", patch);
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
            var fur = new Sprite2D
            {
                Name = parent.HasNode("Fur") ? "FurRight" : "Fur", Texture = art.Fur, Position = center, RotationDegrees = angle,
                Scale = Vector2.One * (width / 236), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
            };
            parent.AddChild(fur);
            Track(fur, slot);
            if (slot is "top_ear" or "bottom_ear")
            {
                // Only dye the tip side of the cuff. The ears can flip and
                // stretch independently, so calculate the dividing line in mesh space.
                using var value = parent.Call("get_normal_material");
                var dye = value.As<ShaderMaterial>();
                void FitSeam(Node2D _)
                {
                    var fold = parent.Transform * fur.Transform;
                    var outward = fold.Y.Normalized();
                    dye.SetShaderParameter("seam", new Vector3(outward.X, outward.Y, -outward.Dot(fold.Origin)));
                }
                FitSeam(sprite);
                spine.ConnectWorldTransformsChanged(Callable.From<Node2D>(FitSeam));
            }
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
                Trim(front, "top_ear", new(-4, 9), 69, 88);
                Trim(back, "bottom_ear", new(23, 9), -51, 78);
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
                Dress(sprite, "head", new(535, 154, 84, 113), true, new(0, 896, 452, 336));
                head = Dress(sprite, "head_ear_overlap", new(535, 154, 84, 113), true, new(0, 896, 452, 336));
                Trim(head, "head", new(97, -48), 34, 76);
                Trim(head, "head", new(90, 36), 171, 73);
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
            Track(ball, name);
        }
        Cover("bell_1", first);
        Cover("bell_2", second);
    }
}
