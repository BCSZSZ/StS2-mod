using Godot;

public partial class TestHost : Node
{
    public override void _Ready()
    {
        SantaHats.Mod.Initialize();
        const string path = "res://SantaHats/mod_image.png";
        var cache = new MegaCrit.Sts2.Core.Assets.AssetCache();
        if (!ResourceLoader.Exists(path) || cache.GetAsset<Texture2D>(path) is not AtlasTexture cover
            || cover.Atlas.GetSize().Aspect() != 1 || Mathf.Abs(cover.GetSize().Aspect() - 603f / 380f) > 0.005f)
            throw new System.InvalidOperationException("Missing or distorted mod cover.");

        cache.UnloadMissedCacheAssets();
        if (cache.GetAsset<Texture2D>(path) != cover)
            throw new System.InvalidOperationException("Mod cover lost when reopening the menu.");
    }
}
