# Reusable Commissary Cards

Separate prototype by Mr. Voo, version 0.2.2.

- Activating an owned genuine commissary card awards its STAMP_AMOUNT in commissary credits, then leaves one Redeemed Card.
- Activating an owned counterfeit awards zero credits and leaves the same Redeemed Card, even if the fake was already exposed.
- Description: `A Redeemed Food Stamp Card. It can still be used as a blank card on the <machine name>`. The machine name comes from the game's `item_desequencer_name` localization key.
- Uses the native food-stamp sprite with a faded tint, including while dragging. The blank-card inventory footprint is preserved. Previously redeemed cards receive the new appearance on loading.
- Added to `junkTable` with weight 30, matching each non-junk vanilla entry. Ordinary junk is reduced from weight 850 to 820, keeping the total at 1000: 82% ordinary junk and 3% each for the six alternatives, before other mods change the weights. This is roughly 1.95% of ordinary dumping-ground loot rolls before modifiers. A loot-only registered alias is normalized to native `blank_keycard` when spawned, preserving card-case and save compatibility.
- Fake commissary cards gain ACCESS_CARD, allowing direct use as Crypto input. Genuine unredeemed commissary cards are not enabled for direct writing, avoiding accidental loss of their credit value.
- A Redeemed Card is a native blank_keycard with a persistent custom marker. The Crypto and the installed Keycard Card Pack already accept that exact ID; the case uses an ID allowlist, so tags alone would not suffice. Raw unredeemed commissary cards remain food_stamp and do not gain case acceptance.
- Native Crypto power, modules, progress time, item locking and output behavior are retained. Writing consumes the input and produces the module's normal access card.
- Load callbacks and the normal game-loaded hook restore the custom name, description and counterfeit writing eligibility. Used markers survive stack splits. A narrow stacking check prevents used blanks mixing with ordinary blanks, including when the card-case mod assigns its own stack predicate.
- Redeem individual cards. Stacked commissary cards are deliberately left unchanged because the native split implementation recreates the item without copying denomination/authenticity state.
- Redemption checks ownership, display-only state, item locks, pins, trading locks and native activation/removal permissions. Credit overflow is refused. The original card is removed temporarily; failed replacement placement restores it without awarding credits. Stolen heat is copied to the replacement.
- No save-file edits, external files, network calls, scanner bypasses, game assets or game assemblies are distributed. Item markers use the game's ordinary save serialization. Disabling removes only the fake-card access type added by this mod; stored used cards remain usable native blanks even without the mod, though their custom name returns to the native blank name after loading.

Build:

```bash
dotnet build projects/ReusableCommissaryCards/ReusableCommissaryCards.csproj -c Release
```

Install only ReusableCommissaryCards.dll and manifest.xml from bin/Release/netstandard2.1 in Mods/ReusableCommissaryCards, then enable and restart. Enable Developer mode in the game's UI during development to avoid repeated rebuild approvals. Activation and trust settings remain under player control.

The loot alias uses the documented item-directory hook and loot API. No existing item directory override is required: native factories are patched only to attach the reversible activation behavior and load callbacks. There is no documented hook for these factory/stack operations. OnGameLoadedNormal is subscribed/unsubscribed through IMod lifecycle, and logging uses ModLog. Capabilities are empty.

Validation: headless credit/stack rules and the local game DLL scanner. In-game verification is still required for genuine/fake redemption, exposed fakes, direct counterfeit Crypto input, power/progress handling, no-space rollback, case acceptance and splitting, save/reload, disabling, and `mod-scan reusable_commissary_cards`.
