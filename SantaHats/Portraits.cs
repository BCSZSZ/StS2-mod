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
        void Refresh()
        {
            var key = Path.GetFileNameWithoutExtension(icon.Texture?.ResourcePath);
            // Positions and cuff width as fractions of the displayed portrait, not screen pixels.
            var (cut, x, y, width, tilt) = key switch
            {
                "character_icon_ironclad" => (Cut.Ironclad, .53f, .23f, -.47f, -10),
                "character_icon_silent" => (Cut.Silent, .58f, .31f, -.44f, -14),
                "character_icon_regent" => (Cut.Regent, .47f, .35f, .46f, 4),
                "character_icon_necrobinder" => (Cut.Necrobinder, .54f, .24f, -.46f, -6),
                "character_icon_defect" => (Cut.Defect, .46f, .11f, -.42f, -5),
                "character_icon_fool" => (Cut.Fool, .48f, .21f, -.47f, -8),
                "char_select_ironclad" => (Cut.Ironclad, .49f, .18f, .62f, 3),
                "char_select_silent" => (Cut.Silent, .46f, .18f, .61f, -10),
                "char_select_regent" => (Cut.Regent, .46f, .25f, .58f, 5),
                "char_select_necrobinder" => (Cut.Necrobinder, .51f, .17f, .57f, 8),
                "char_select_defect" => (Cut.Defect, .45f, .09f, .46f, -7),
                "char_select_fool" => (Cut.Fool, .42f, .17f, -.59f, 4),
                _ => (default, 0f, 0f, 0f, 0)
            };
            hat.Visible = width != 0 && icon.Visible;
            if (!hat.Visible)
                return;

            float aspect = selection ? 132f / 195f : 1f;
            var size = new Vector2(aspect, 1) * Math.Min(icon.Size.X / aspect, icon.Size.Y);
            var center = (icon.Size - size) / 2 + size * new Vector2(x, y);
            for (Node node = icon; node != host && node != null; node = node.GetParent())
                if (node is CanvasItem item)
                    center = item.GetTransform() * center;
            art.Fit(hat, cut, center, size.X * width, tilt);
        }

        // Unlock, rotating character and multiplayer lobby updates can swap an existing texture.
        icon.Draw += Refresh;
        icon.Resized += Refresh;
        icon.VisibilityChanged += Refresh;
        Refresh();
    }
}
