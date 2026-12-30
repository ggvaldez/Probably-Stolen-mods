# Reusable Seller Boxes

Buy goods in their packaging, empty the box, and keep it for the next batch. **Reusable Seller Boxes** is a standalone local mod for *Probably Stolen* that turns eligible goods on a visiting seller’s counter into reusable boxes, bottles, cartons, and cases.

## How it plays

When a seller arrives, the mod groups eligible goods by the container they fit. If a group rolls successfully, its goods appear inside the matching package on the counter. The package and its contents still belong to the seller before purchase. Once you acquire it, you can take the goods out and refill the container with matching items. **Empty packages stay in your inventory.** Some packages change appearance as their contents change.

The current catalog defines 60 container types. Examples include ammunition boxes, medicine cartons, chemical supply boxes, household goods packaging, food and drink cartons, and cases for eligible equipment.

## Seller boxing settings

| How much of a box the batch fills | Default chance |
| --- | ---: |
| Half full or less | 5% |
| More than half full, but below capacity | 30% |
| At capacity | 100% |

Each chance can be set from 0% to 100% under **Seller Boxing (%)**. When there are enough goods for more than one box, each batch gets its own roll. For example, 60 eligible rounds for a 50-round box are considered as one full box and a separate batch of 10 rounds.

## Compatibility

- The local manifest targets *Probably Stolen* **1.0.2.2** and declares no prerequisites or additional capabilities.
- **Do not enable Reusable Seller Boxes and Junker Expanded together.** Both register some of the same item IDs, including ammo boxes and attachment cases. The game resolves a shared ID to one item factory, so both versions of a box cannot coexist reliably.
- **To use Reusable Seller Boxes instead**, back up your save, disable Junker Expanded, enable Reusable Seller Boxes, and restart. Reusable Seller Boxes runs on its own and supplies the boxes in its own catalog. This switch removes Junker Expanded's other features and may affect items or contents it added to an existing save. Try the switch on a copy before saving over your original.
- **Switching back to Junker Expanded is unverified.** It can register its own factories for shared IDs when Reusable Seller Boxes is disabled, but the game's ID lookup does not guarantee that the other factory can restore the same container layout, contents, or behavior. Keep your pre-switch save if you want a reliable way back.

## Artwork and release status

The local prototype uses packaging sprites from **Junker Expanded** (also known as Material Workshop) by **Stupidboy**. Credit for that artwork belongs to its creator. Reusable Seller Boxes is a separate project by **Mr. Voo**. This page describes the local prototype while I ask for permission to include the artwork in a public Steam Workshop release.

[Junker Expanded on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3855447551)

## Roadmap: optional companion mode

The current release is standalone. A future companion mode could let Reusable Seller Boxes run alongside Junker Expanded while Junker Expanded provides the item IDs, factories, container layouts, and sprites.

- Apply the configurable boxing chances to eligible loose goods after Junker Expanded handles seller stock. Leave its existing packaged offers alone and create any new packages using its factories.
- Look for a supported setting or ask the author for a hook to keep eligible empty cartons.
- Check whether boxes from standalone saves can carry over with their contents and switch to Junker Expanded's sprite references. Verify the switch on copied saves before claiming migration support.
- Verify that removing the companion leaves boxes created in that mode usable in Junker Expanded. Its normal empty-carton rules would resume.
