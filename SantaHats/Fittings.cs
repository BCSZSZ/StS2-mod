namespace SantaHats;

// Local coordinates in the named Spine bone, measured on the 0.115.0 rigs.
// Width spans 200 drawing units. Rotation includes the bone's setup orientation.
internal readonly record struct Fitting(Cut Cut, string Bone, int X, int Y, int Width, int Degrees, string? Slot = null)
{
    public static Fitting[] For(string rig) => rig switch
    {
        "ironclad" or "ironclad_merchant" => [new(Cut.Ironclad, "head", 82, 22, 169, 102)],
        "silent" or "silent_merchant" => [new(Cut.Silent, "head", 112, 14, 123, 97)],
        "regent" or "regent_merchant" => [
            new(Cut.Regent, "head", 111, -6, 152, 88),
            new(Cut.Knit, "minion_l_cog", 36, -48, 93, 104),
            new(Cut.Knit, "minion_r_cog", 104, 19, -98, 97)
        ],
        "necrobinder" or "necrobinder_merchant" => [new(Cut.Necrobinder, "head", 70, -13, 141, 83)],
        "defect" or "defect_merchant" => [new(Cut.Defect, "head", 346, -19, 354, 93)],
        "fool" or "fool_merchant" => [new(Cut.Fool, "head", 132, 12, 145, 104)],

        "byrdpip" or "byrdpip_evolution" => [new(Cut.Perch, "head", 27, -65, 95, 21, "head")],
        "byrdine" or "byrdine_overlay" => [new(Cut.Perch, "head", 0, -52, 104, -12, "head")],
        "paels_legion" => [
            new(Cut.Pael, "cog", 34, -124, 135, -10, "bod"),
            new(Cut.Knit, "cog_wall", 26, -665, 141, 7, "wall"),
            new(Cut.Pael, "pile_cog", -6, 146, 208, 176, "bod_pile")
        ],
        "wuppy" => [new(Cut.Wuppy, "cog", -32, 130, 305, -178)],
        "osty" => [new(Cut.Osty, "wrist", 134, 1, 267, 124)],

        "dark_orb" => [new(Cut.Orb, "root", 0, -143, 220, -9)],
        "frost_orb" => [new(Cut.Orb, "root", 0, -143, 209, 6)],
        "glass_orb" => [new(Cut.Orb, "root", 0, -132, 212, -12)],
        "lightning_orb" => [new(Cut.Orb, "root", 0, -135, 219, 11)],
        "plasma_orb" => [new(Cut.Orb, "root", 0, -140, 232, -5)],

        "rest_site_ironclad" => [new(Cut.Ironclad, "head", 63, 18, 106, 107)],
        "rest_site_silent" => [new(Cut.Silent, "head", 90, 9, 92, 105)],
        "rest_site_regent" => [new(Cut.Regent, "head", 52, 3, 83, 92)],
        "rest_site_necrobinder" => [new(Cut.Necrobinder, "head", 57, 18, 84, 110)],
        "rest_site_defect" => [new(Cut.Defect, "head", 166, -28, 130, 87)],
        "restsite_fool" => [new(Cut.Fool, "head", 108, -12, 116, 90)],
        "rest_site_osty" => [new(Cut.Osty, "palm", 8, -20, 198, -23)],

        "characterselect_ironclad" => [new(Cut.IroncladPortrait, "bod4", 455, -99, 1080, 99)],
        "characterselect_silent" => [new(Cut.SilentPortrait, "character", -1169, 1285, 680, 168)],
        "characterselect_regent" => [new(Cut.Regent, "head", 606, 16, 366, 87)],
        "characterselect_necrobinder" => [
            new(Cut.Necrobinder, "head", 248, -48, -420, 99),
            new(Cut.Osty, "palm", -930, -1350, 638, -14)
        ],
        "characterselect_defect" => [new(Cut.Defect, "head", 614, -188, 444, 75)],
        "character_select_fool" => [new(Cut.Fool, "head", 679, 10, 700, 84)],
        _ => []
    };
}
