# Probably Stolen Mods

Source code for mods authored by **Mr. Voo** for *Probably Stolen*.

## Mods

| Mod | Folder | Version | Description |
| --- | --- | --- | --- |
| **Mod Menu Fixes and Translation** (`readable_mod_menu`) | [`ReadableModMenu/`](ReadableModMenu/) | 1.4.5 | Improves mod menu readability with Chinese font fallback, Steam Workshop + manifest title display, optional Google translation, and optional mod-source labels on tooltips, scenarios, perks, difficulties, and network upgrades. |
| **Beer Bottle Conversion** (`beer_bottle_conversion`) | [`BeerBottleConversion/`](BeerBottleConversion/) | 1.1.2 | Adds context-menu conversion between owned Empty Beer Bottles and empty Wine Bottles. |
| **Reusable Commissary Cards** (`reusable_commissary_cards`) | [`ReusableCommissaryCards/`](ReusableCommissaryCards/) | 0.2.3 | Redeeming genuine or fake commissary cards leaves a writable Redeemed Card that can be rewritten in the Crypto. |
| **Allow trade without available money (Store Credit)** (`counter_store_credit`) | [`CounterStoreCredit/`](CounterStoreCredit/) | 1.0.1 | Unpaid value from selling to a low-budget counter customer becomes temporary Store Credit for that same visit, spent before cash when buying from them; unspent credit awards the deferred free-item reputation bonus when they leave. |
| **Container Storage Test** (`container_storage_test`) | [`ContainerStorageTest/`](ContainerStorageTest/) | 0.1.3 | Local test mod expanding storage bay eligibility for owned backpacks, locked-container items, and select machines while preserving native ownership and fit checks. |

## Building

All mods target `netstandard2.1` and reference the game's installed `Managed/` assemblies with `Private=false`.

1. Update `<GameManagedPath>` in the mod's `.csproj` if your Steam library is in a different location.
2. Build a mod in Release mode:
   ```bash
   dotnet build <ModFolder>/<ModFolder>.csproj -c Release
   ```
3. Copy the compiled `<ModFolder>.dll` and `manifest.xml` into `<GameDir>/Mods/<ModFolder>/`.

See the official modding guide at [dragonpan2/probably-stolen-modding](https://github.com/dragonpan2/probably-stolen-modding) for installation, Developer mode, and `mod-scan` details.

## Reference Extraction Scripts

[`scripts/`](scripts/) contains helper scripts (`refresh.py`, `extract.py`, `inventory.py`) to inventory and decompile installed game and Workshop DLLs locally into `extracted/` (gitignored) using `ilspycmd`:

```bash
python3 scripts/refresh.py --global-tool
```

Paths are auto-detected from your Steam library (`libraryfolders.vdf`), or can be overridden via `PROBABLY_STOLEN_GAME_DIR` and `PROBABLY_STOLEN_WORKSHOP_DIR`.
