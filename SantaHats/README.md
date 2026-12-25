# A Santa Hat for Everyone

[![The Defect wearing a Santa hat](workshop/icon.png)](https://steamcommunity.com/sharedfiles/filedetails/?id=3863002934)

[View on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3863002934)

A standalone cosmetic mod for Slay the Spire 2, fitted to the original v0.115.0 characters. It leaves combat and saves alone and requires neither BaseLib nor CardValueOverlay.

## Installation

Extract `SantaHats.dll` and `SantaHats.json` into `mods/SantaHats/` in the game directory. Enable **A Santa Hat for Everyone** in the mod manager. The DLL includes the hats and menu cover. Disable other character skins first. Replacing a skeleton, head shape or portrait can hide a hat or move it out of place.

## Who gets a hat?

- The Ironclad wears his low over the visor. The Regent's pointed head pushes up a narrow crown and pulls the brim down in the middle.
- The Silent's hat folds between her horns. In profile, the near horn pokes through the cloth while the crown hides the base of the far horn.
- The Fool keeps the yellow hood. Both points turn red, with fur at each base and a pom-pom bobbing over each bell.
- The Necrobinder's brim follows the slope of her skull. The Defect's wide brim clears both lenses.
- Look for tiny hats on Byrdpip, Byrdine, Wuppy, Pael's Legion, Osty, the Regent's throne bearers and diving minion, and all five orb types.

Hats appear in combat, at rest sites and shops, on the character select screen and its portraits, in the multiplayer lobby and on teammate portraits.

## Local development

Use .NET 9 and an installed copy of the game. On Windows, set `STS2_MOD_PROFILE` to the name of a user environment variable containing the profile JSON with `sts2Path`, `modsPath` and `godotPath` (Godot 4.5.1 .NET). Run these commands from the repository root.

```powershell
.\SantaHats\scripts\test.ps1
.\SantaHats\scripts\publish-local.ps1
.\SantaHats\scripts\package-workshop.ps1
```

- The offline test loads local game resources and the Spine extension in headless Godot. It checks the menu cover, bone tracking, flips, form changes, hat motion, portrait changes and duplicate attachments. Check character select cropping, attacks and multiplayer portraits in game.
- Close the game before local installation. The script stages the two runtime files separately and verifies each copy with SHA-256.
- Workshop packaging prepares the ZIP, content folder, preview, icon, description and a public Workshop VDF in `dist/workshop/SantaHats/`. It runs offline and leaves the CardValueOverlay listing alone.
- To publish a release, run `.\SantaHats\scripts\publish-workshop.ps1`. Pass `-AllowLocalMod` only when the publisher has a local copy and is not subscribed. The script stages a fresh build and uses the item ID in `workshop/publishedfileid.txt`.

## Adjusting the fit

The first two panels of a standard SVG in `Art/` hold the moving crown and fixed brim. Each panel is 400 × 320 with the head anchor at (200, 230). The Silent's combat pattern adds a third panel around the near horn. Pom-poms use separate layers. `Fittings.cs` defines the bone, offset, width and angle for each scene. `Portraits.cs` fits hats to the displayed portrait size.

`Hat.cs` anchors each brim to a bone and uses damped springs for the crown and pom-pom. The Regent's pointed head supports the crown, so it bends and stretches less.

`Fool.cs` recolors the original points with `Fool.svg`. In combat and shops, the angle between the first two bones of each point compresses the inner edge of `FoolCuff.svg`. The two arcs in `FoolRest.svg` follow the different folds on the near and far sides of the resting hood. The rest-site sprites sample the hats at the texel density of the corresponding Spine atlas. Character select and portraits use `Fur.svg`. Recheck the four sets of v0.115.0 atlas coordinates if an update or a skin rearranges the textures.
