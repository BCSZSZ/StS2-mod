using Godot;

namespace SantaHats;

internal static class Portraits
{
    private const string SelectButton = "res://scenes/screens/char_select/char_select_button.tscn";

    public static bool IsTarget(Control control)
    {
        var path = control.SceneFilePath;
        return path is SelectButton or "res://scenes/ui/multiplayer_player_state.tscn"
            or "res://scenes/ui/remote_lobby_player.tscn"
            || path.StartsWith("res://scenes/ui/character_icons/", StringComparison.Ordinal);
    }

    public static void Attach(Control host, Hat art)
    {
        if (!GodotObject.IsInstanceValid(host) || !host.IsInsideTree() || host.HasNode("SantaHat"))
            return;

        bool selection = host.SceneFilePath == SelectButton;
        var icon = host as TextureRect ?? host.GetNodeOrNull<TextureRect>(selection ? "%Icon" : "%CharacterIcon");
        if (icon == null)
            return;

        // Keep the hat outside the selection button's clipping mask. Sprite2D takes no input.
        var hat = art.Add(host);
        Sprite2D? points = null, horns = null;
        void Refresh()
        {
            var key = Path.GetFileNameWithoutExtension(icon.Texture?.ResourcePath);
            bool jester = key is "character_icon_fool" or "char_select_fool";
            bool hunter = key is "character_icon_silent" or "char_select_silent";
            if (points != null)
                points.Visible = jester && icon.Visible;
            if (horns != null)
                horns.Visible = hunter && icon.Visible;
            // Positions and cuff width as fractions of the displayed portrait, not screen pixels.
            var (cut, x, y, width, tilt) = key switch
            {
                "character_icon_ironclad" => (Cut.Ironclad, .53f, .23f, -.47f, -10),
                "character_icon_regent" => (Cut.Regent, .47f, .35f, .46f, 4),
                "character_icon_necrobinder" => (Cut.Necrobinder, .54f, .24f, -.46f, -6),
                "character_icon_defect" => (Cut.Defect, .46f, .11f, -.42f, -5),
                "char_select_ironclad" => (Cut.Ironclad, .49f, .18f, .62f, 3),
                "char_select_regent" => (Cut.Regent, .46f, .25f, .58f, 5),
                "char_select_necrobinder" => (Cut.Necrobinder, .51f, .17f, .57f, 8),
                "char_select_defect" => (Cut.Defect, .45f, .09f, .46f, -7),
                _ => (default, .5f, .5f, 0f, 0)
            };
            hat.Visible = width != 0 && icon.Visible;
            if (!icon.Visible || (!hat.Visible && !hunter && !jester))
                return;

            float aspect = selection ? 132f / 195f : 1f;
            var size = new Vector2(aspect, 1) * Math.Min(icon.Size.X / aspect, icon.Size.Y);
            var center = (icon.Size - size) / 2 + size * new Vector2(x, y);
            for (Node node = icon; node != host && node != null; node = node.GetParent())
                if (node is CanvasItem item)
                    center = item.GetTransform() * center;
            if (jester || hunter)
            {
                var badge = jester ? (points ??= Badge(host, art, selection, false))
                    : (horns ??= Badge(host, art, selection, true));
                badge.Position = center;
                badge.Scale = size / badge.RegionRect.Size;
            }
            else
                art.Fit(hat, cut, center, size.X * width, tilt);
        }

        // Unlock, rotating character and multiplayer lobby updates can swap an existing texture.
        icon.Draw += Refresh;
        icon.Resized += Refresh;
        icon.VisibilityChanged += Refresh;
        Refresh();
    }

    private static Sprite2D Badge(Control host, Hat art, bool selection, bool hunter)
    {
        var badge = new Sprite2D
        {
            Name = hunter ? "SantaHorns" : "SantaHatPoints", Texture = art.Badges, RegionEnabled = true,
            RegionRect = selection ? new(hunter ? 650 : 184, 4, 264, 390) : new(hunter ? 458 : 4, 4, 170, 170),
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
        };
        host.AddChild(badge);
        void Add(Texture2D texture, float x, float y, float width, float rotation = 0)
        {
            badge.AddChild(new Sprite2D { Texture = texture, Position = new(x, y),
                Scale = Vector2.One * (width / texture.GetWidth()), RotationDegrees = rotation });
        }
        if (hunter)
        {
            if (selection) Add(art.Pom, 106, -98, 54);
            else Add(art.Pom, -65, -25, 35);
        }
        else if (selection)
        {
            Add(art.Fur, -86, -103, 113, -70);
            Add(art.Fur, 63, -76, 151, 76);
        }
        else
        {
            Add(art.Fur, -44, -37, 55, -58);
            Add(art.Fur, 23, -42, 61, 72);
            Add(art.Pom, -70, 14, 29);
            Add(art.Pom, 62, 12, 29);
        }
        return badge;
    }
}
