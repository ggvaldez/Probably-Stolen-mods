# Beer Bottle Conversion

Right-click an owned **Empty Beer Bottle** and choose **Convert to Wine Bottle**. The action consumes one empty beer bottle and replaces it with the game's standard empty wine bottle. Right-click an empty Wine Bottle and choose **Convert to Empty Beer Bottle** to reverse it. For a stack, it converts one at a time. Close the bottle window before converting. Wine bottles must have no liquid or ingredients and must not be fermenting or contain finished wine; finished wine keeps its normal Drink/Empty action.

The output has the normal wine-bottle capacity, ingredient window, fermentation, aging, and liquid handling. This is an item conversion, not a wine-functionality modification to beer bottles. Conversion is free and can be reversed while the wine bottle is empty; the resulting item has the normal wine-bottle value. Conversion persists when saved. Disable the mod at any time: converted wine bottles remain ordinary vanilla items.

The action is disabled for unowned, pinned, locked, or otherwise non-removable bottles and during trade locks. The new bottle must fit in the original inventory; failed placement restores the original bottle. Stolen status and heat are retained. Other mod-specific metadata on the beer bottle is not copied to the new native item.

## Build and install

```bash
dotnet build projects/BeerBottleConversion/BeerBottleConversion.csproj -c Release
```

The package is `artifacts/BeerBottleConversion/`, containing only `BeerBottleConversion.dll` and `manifest.xml`. Copy this folder into the game's `Mods/`, enable **Beer Bottle Conversion** in the Mods menu, then restart. Builds do not install automatically. No capabilities or dependencies are declared.

## Implementation and verification

There is no documented item context-menu extension hook in the current guide. Three Harmony patches on `ItemContextHandler` reuse its Activate row for empty beer bottles and idle wine bottles, relabel it, and dispatch conversion. The emptiness guard checks graph nodes, inventory membership, and hidden rendered inventories, and rejects open or missing wine windows. Successful conversion closes and detaches the retired item's window. No persistent mod tags or custom item IDs are introduced; `DirectoryMaster.Item("wine_bottle")` supplies the standard item. Other item menus are unchanged.

The project builds against the installed game with zero warnings/errors. Run the focused conversion checks with:

```bash
dotnet run --project tests/BeerBottleConversion/BeerBottleConversion.Tests.csproj -c Release
```

Twenty-four checks use lightweight game stand-ins to verify item accounting, rollback, ownership, locks, stacks, stolen status, and disabled behavior. They do not run Unity or the actual inventory implementation.

Pending in-game verification: `mod-scan beer_bottle_conversion`, menu label/hover/disabled state, bottle placement in both free and full inventories, filling/fermenting the converted bottle, and save/load persistence. Installed game and Workshop references were refreshed before implementation.

Version 1.1.1 hardens the reverse-conversion guard after a reported ingredient-loss bug. Added regression fixtures for a grape in a nested ingredient inventory, an unlinked rendered inventory, open windows, window detachment, and missing wine inventory. These are model tests, not an in-game reproduction. Existing lost contents are not automatically recovered; the mod does not edit saves.
