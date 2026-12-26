# Container Storage Test

Local prototype by Mr. Voo. No Workshop package or VDF.

- Backpacks and items tagged LOCKED_CONTAINER_TAG may enter makeshift_storage_bay, storage_bay, storage_bay_large, machine_bay and machine_bay_ext. The tag remains after a keycard case is opened, so sealed and opened cases are both eligible. Opening a case still requires its normal keycard.
- recharger, printer and bottle_printer may additionally enter the three general Storage Bays. Existing Machine Bay behavior for these machines is retained.
- Chemist Storage additionally accepts heating_plate, blender, evaporator and chem_finisher. Its ordinary supplies/products filter is retained for all other items.
- No change to gun/smuggler storage, backpack contents, case contents or other machines.
- The original grid validation still enforces insertion locks, ancestry/cycle safety, ownership, shape and item-side predicates. Actual slot placement and collision checks remain native.
- A Harmony prefix temporarily substitutes the destination admission callback for the allowlisted transfers. A finalizer restores the exact original callback even if validation throws. No callbacks are permanently changed and no item factories or save data are rewritten. Other mods imposing extra destination-admission restrictions on these same transfers may be overridden during this validation.
- Disabling does not move already nested items. This mod does not change whether a machine operates while stored.

Build: `dotnet build projects/ContainerStorageTest/ContainerStorageTest.csproj -c Release`

Install only ContainerStorageTest.dll and manifest.xml from bin/Release/netstandard2.1 into Probably Stolen/Mods/ContainerStorageTest. Enable the mod in the game and restart. Use Developer mode in the game UI for the documented development workflow to avoid repeated rebuild approvals. Activation/trust settings are left to the player.

Validation: policy checks and the local game DLL scanner can run headlessly. Actual dragging, nested save/reload and in-game `mod-scan container_storage_test` still require runtime verification.
