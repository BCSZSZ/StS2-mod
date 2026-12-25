using Godot;

namespace SantaHats;

internal enum Cut
{
    Ironclad, Silent, Regent, Necrobinder, Defect, Perch, Osty, Pael, Wuppy, Knit, Orb,
    IroncladPortrait, SilentPortrait, SilentRest
}

internal sealed class Hat
{
    // Moving and fitted panels share the same (200, 230) origin. The Silent
    // also has a third panel for the near horn's independently moving seam.
    private readonly Dictionary<Cut, ImageTexture> _patterns = new();
    public ImageTexture Pom { get; } = LoadLayer("Pom");
    private Fool? _fool;
    public Fool Jester => _fool ??= new Fool(this);
    private ImageTexture? _badges, _fur;
    public ImageTexture Badges => _badges ??= LoadLayer("Badges");
    public ImageTexture Fur => _fur ??= LoadLayer("Fur");
    private Shader? _hornShader, _restShader;

    // Keep the same texel density as the Spine atlas when the camp is magnified.
    // At smaller sizes the normal screen-space mip level can still take over.
    public void MatchRestAtlas(Sprite2D part, float texelsPerPixel)
    {
        _restShader ??= new Shader { Code = """
            shader_type canvas_item;
            uniform float min_lod;
            varying vec4 tint;
            void vertex() { tint = COLOR; }
            void fragment() {
                vec2 p = UV / TEXTURE_PIXEL_SIZE;
                float footprint = max(length(dFdx(p)), length(dFdy(p)));
                COLOR = textureLod(TEXTURE, UV, max(min_lod, log2(footprint))) * tint;
            }
            """ };
        var material = new ShaderMaterial { Shader = _restShader };
        material.SetShaderParameter("min_lod", -Mathf.Log(texelsPerPixel) / Mathf.Log(2));
        part.Material = material;
    }

    public ShaderMaterial HornSeam() => new()
    {
        Shader = _hornShader ??= new Shader { Code = """
            shader_type canvas_item;
            uniform vec2 pull;
            varying vec4 tint;
            void vertex() { tint = COLOR; }
            void fragment() {
                vec2 p = UV / TEXTURE_PIXEL_SIZE - vec2(400.0, 0.0);
                float radius = length(p - vec2(157.0, 217.0) - pull);
                float weight = 1.0 - smoothstep(24.0, 138.0, radius);
                weight *= 1.0 - smoothstep(290.0, 330.0, p.y);
                COLOR = texture(TEXTURE, UV - pull * weight * TEXTURE_PIXEL_SIZE) * tint;
            }
            """ }
    };

    internal static ImageTexture LoadLayer(string name)
    {
        using var stream = typeof(Hat).Assembly.GetManifestResourceStream($"SantaHats.Art.{name}.svg")
            ?? throw new InvalidDataException($"Missing SantaHats artwork: {name}");
        using var reader = new StreamReader(stream);
        using var image = new Image();
        // The selection screen can draw a single cuff over 600 pixels wide.
        int resolution = name is nameof(Cut.IroncladPortrait) or nameof(Cut.SilentPortrait) ? 3 : 1;
        var result = image.LoadSvgFromString(reader.ReadToEnd(), resolution);
        if (result != Error.Ok)
            throw new InvalidDataException($"Cannot render {name}.svg: {result}");
        // Bake a little pigment variation into the large portraits. Mipmaps
        // average it away at combat scale. No game RNG or per-frame noise.
        var pixels = image.GetData();
        var grain = new Random(1225);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] == 0)
                continue;
            int shade = grain.Next(-14, 15);
            for (int c = i; c < i + 3; c++)
                pixels[c] = (byte)Math.Clamp(pixels[c] + shade, 0, 255);
        }
        image.SetData(image.GetWidth(), image.GetHeight(), false, image.GetFormat(), pixels);
        image.GenerateMipmaps();
        var texture = ImageTexture.CreateFromImage(image);
        if (resolution > 1)
            texture.SetSizeOverride(image.GetSize() / resolution);
        return texture;
    }

    public Sprite2D Add(Node parent)
    {
        var cuff = new Sprite2D
        {
            Name = "SantaHat", Centered = false, Offset = new(-200, -230),
            RegionEnabled = true, RegionRect = new(400, 0, 400, 320),
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
        };
        parent.AddChild(cuff);
        var cloth = new Sprite2D
        {
            Name = "Cloth", Centered = false, Offset = cuff.Offset, ShowBehindParent = true,
            RegionEnabled = true, RegionRect = new(0, 0, 400, 320)
        };
        cuff.AddChild(cloth);
        cloth.AddChild(new Sprite2D { Name = "Pom", Texture = Pom });
        return cuff;
    }

    public void Fit(Sprite2D cuff, Cut cut, Vector2 center, float width, float degrees)
    {
        // Negative widths face left in portraits. Preserve the vertical axis.
        var rotation = new Transform2D(Mathf.DegToRad(degrees), center);
        cuff.Transform = new Transform2D(rotation.X * (width / 200), rotation.Y * (Math.Abs(width) / 200), center);
        if (!_patterns.TryGetValue(cut, out var texture))
            _patterns[cut] = texture = LoadLayer(cut.ToString());
        if (cuff.Texture == texture)
            return;

        var cloth = cuff.GetNode<Sprite2D>("Cloth");
        cuff.Texture = cloth.Texture = texture;
        var (x, y, diameter) = cut switch
        {
            Cut.Ironclad => (66, 195, 65),
            Cut.Silent => (282, 161, 52),
            Cut.SilentRest => (296, 163, 52),
            Cut.IroncladPortrait => (315, 224, 42),
            Cut.SilentPortrait => (59, 251, 51),
            Cut.Regent => (83, 155, 57),
            Cut.Necrobinder => (57, 235, 67),
            Cut.Defect => (345, 214, 73),
            Cut.Perch => (54, 207, 64),
            Cut.Pael => (48, 214, 61),
            Cut.Wuppy => (343, 205, 60),
            Cut.Osty => (72, 179, 65),
            Cut.Knit => (73, 199, 64),
            Cut.Orb => (70, 183, 64),
            _ => throw new ArgumentOutOfRangeException(nameof(cut))
        };
        // Horn openings and the entire fitted crown are on the stationary panel.
        // Only the loose end pivots, with its hinge buried inside the fold.
        cloth.Position = cut switch
        {
            Cut.Silent => new(-45, -151),
            Cut.SilentRest => new(-20, -149),
            Cut.SilentPortrait => new(31, -73),
            _ => Vector2.Zero
        };
        cloth.Offset = cuff.Offset - cloth.Position;
        var pom = cloth.GetNode<Sprite2D>("Pom");
        pom.Position = new Vector2(x - 200, y - 230) - cloth.Position;
        pom.Scale = Vector2.One * (diameter / 72f);
    }

    public static Callable Motion(Sprite2D cuff, Cut cut)
    {
        var cloth = cuff.GetNode<Sprite2D>("Cloth");
        var pom = cloth.GetNode<Sprite2D>("Pom");
        var tip = pom.Position;
        var previous = cuff.GlobalTransform;
        var bend = Vector2.Zero;
        var velocity = Vector2.Zero;
        // The Regent's point supports the crown nearly to the fold.
        float give = cut == Cut.Regent ? .24f : 1f;
        return Callable.From<Node2D>(sprite =>
        {
            var pose = cuff.GlobalTransform;
            float dt = Math.Clamp((float)sprite.GetProcessDeltaTime(), .001f, .033f);
            var delta = pose.Origin - previous.Origin;
            previous = pose;
            if (!cuff.IsVisibleInTree() || Math.Abs(pose.Determinant()) < 1e-8f)
                return;

            // Head velocity in local hat widths per second. A damped spring drags
            // the wool behind a lunge or jump without displacing the fitted cuff.
            var speed = pose.AffineInverse().BasisXform(delta) / (200 * dt);
            var pull = new Vector2(-pose.X.Normalized().Y * .12f - speed.X * .017f, speed.Y * .012f);
            pull = pull.Clamp(new Vector2(-.14f, -.07f), new Vector2(.14f, .07f));
            velocity += ((pull - bend) * 230 - velocity * 21) * dt;
            bend += velocity * dt;
            if (cloth.Position != Vector2.Zero)
            {
                cloth.Rotation = .55f * bend.X + .35f * bend.Y;
                pom.Position = tip + new Vector2(bend.X * 28, -bend.Y * 40);
            }
            else
            {
                cloth.Skew = bend.X * give;
                cloth.Scale = new(1, 1 + bend.Y * give);
                pom.Position = tip + new Vector2(bend.X * 70, -bend.Y * 80);
            }
        });
    }
}
