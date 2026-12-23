# UltrawideStash -- working notes for Claude

Makes the EFT stash wider than 10 columns so it fills the horizontal room an ultrawide
has. Three parts now: an SPT server mod that changes the stash item template, a BepInEx
plugin that **widens the stash panel itself** so there is room to draw the wider grid,
and the measurement the plugin writes for the server to read.

**This has now run in the game.** On 2026-09-21 it went from never-launched to working
end to end on a 3440x1440 machine: 19 columns, 36 rows, capacity held at vanilla, no
scrollbar and no dead space. Notes below describing untested arithmetic are history;
the section marked *Verified in game* is not.

**But that machine runs UIScale.Reloaded, which stretches the inventory screen -- and
until 1.0.5 the mod only worked because of it.** On vanilla EFT the screen is a fixed
16:9 frame and 1.0.4 and earlier widened nothing. See the last section, *It only ever
worked under UIScale.Reloaded (1.0.5)*, before trusting any "verified" below.

## SPT 5.0 port (branch spt-5.0, worktree H:\SPTMods\_spt5\UltrawideStash)

State 2026-12-16: 2.0.0, installed in H:\SPT5.X, loads without errors on BepInEx be.86 / Il2CppInterop 1.6.25 / SPTushonka 40f94a9 (EFT
1.3.5, IL2CPP). RELEASED on GitHub 2026-12-19 as v2.0.0 ("(SPT 5.0)", not marked Latest: the 4.1 release stays Latest), branch spt-5.0 pushed; installed in H:\SPT5.X = the release zip. Fixes asked for on 5.0 stay on this branch: don't edit the 4.1 source for them without asking Joel.

**2.0.1, 2026-12-22:** the character screen juttered for one frame on every open. The installed UIScale port rewrites LeftSide and the stash panel
from a coroutine three frames after `InventoryScreen.Show`; coroutines resume after every Update, and `StashWiden.Watch` ran from Update, so one
frame drew UIScale's narrow layout. `Watch` now runs from `PluginLateUpdate`, before `ScreenWiden.Guard`. Confirmed fixed in game in H:\5PT. The 4.1
source (main) still calls `Watch` from Update: same flaw under UIScale.Reloaded, left alone.

**2.0.2, 2026-12-23 (Forge issue #6). RELEASED on GitHub as v2.0.2 (not Latest), installed in H:\5PT = release:** at 3440x1440 the character screen was back at 16:9 after a raid. 1.3.5 dropped `inRaid` from
`SimpleStashPanel.Show`, so `RaidWorldPresent` guesses from the game world; the likely cause is a world that outlives the raid (inferred, not observed: the
reporter's log is five lines, and `widened:` is only logged once per launch so its absence proves nothing). `OwnStash.IsShown` now overrides the guess: every menu
route passes the controller's own `Inventory.Stash`, a raid passes a crate (read from the 4.1 assembly). Confirmed cause = the log line `still has a raid world
loaded`. The 4.1 line gets the real flag and is not affected.

Checked 2026-12-23: build, 291 tests, 19 database checks, jitcheck and SPT's analyzer clean. One raid in H:\5PT: wide before, vanilla in raid, wide after,
no errors. But the `still has a raid world loaded` line never appeared, so the bug did not occur in that run and the cause is **still unconfirmed**. For it:
MrReckr says entering the hideout brought the width back, which fits a hideout world replacing the leftover one. Keep the issue open until they confirm.
If they still see 16:9 on 2.0.2, ask for the whole `LogOutput.log`. To reproduce, open the character screen after a raid before entering the hideout.
The 291 logic tests pass with `-p:SPTPath=C:\SPT`; they need only `SPT_Runtime`, so they run on the work machine, whose 5.0 worktree is `CODE\UltrawideStash-spt5`.

- **Every patch goes through SPT's `ModulePatch`** (`UltrawideStashPatch.cs`): SPT will disable 5.0 client mods that patch with `[HarmonyPatch]`, `PatchAll` or
  `harmony.Patch` (analyzer SPT0014; not enforced as of 2026-12-16). One small class per target, next to the method it forwards to.
  All share the mod's Harmony id, so `UnpatchSelf` on it still takes them off. Where notes below say "Harmony hooks", on 5.0 read this.
- Build: `dotnet build <client csproj> -c Release -p:SPTPath=H:/SPT5.X -p:DeployToSPT=false`. Then SPT's analyzer
  (`SPTushonka.Analyzers.IL2CPP`) and SPTStudy's `tools/jitcheck`. IL2CPP traps and the ModulePatch recipe: H:\SPTMods\SPTStudy (trap 43, docs/12).
- Server half: `StashSizePatch` and `ServeStashPatch` derive from the server's `SPTarkov.Reflection` `AbstractPatch` (2026-12-16). Same Harmony id, so
  "if one fails, take both off" still works. Seen working: the client got its 19 columns from the server.
- The client DLL is still named `UltrawideStash.Probe.dll`. Server output: `bin\Release\net10.0`.


## The box this was built on, and the box it runs on

| | development | live |
| --- | --- | --- |
| SPT install | `C:\HUH` -- never launched | `H:\SPT4.1.X` |
| Screen | n/a | 3440x1440, canvas 2580x1080 |
| SPT version | 4.1.5 | 4.1.6 |
| EFT client | `0.16.9.5.40743` | same |
| Server runtime | .NET 10, `SPTarkov.Server.Core` 4.1.2 | same |

`C:\HUH` does not exist on the live machine and `H:` does not exist on the development
one. Do not assume paths carry between them; pass `-SPTPath` explicitly.

```
scripts\pack.ps1 -SPTPath H:\SPT4.1.X            # build both halves, test, zip
scripts\pack.ps1 -SPTPath H:\SPT4.1.X -Install
scripts\test-database.ps1 -SPTPath H:\SPT4.1.X   # the five stash ids against real items.json
scripts\repair-stash.ps1 -SPTPath H:\SPT4.1.X    # standalone repair; -Apply to write
dotnet test tests\UltrawideStash.Server.Tests
```

**Run those through PowerShell, not Bash** -- the `C:HUH` mangling trap, same as
LoadingRaid, CamoPatch and SPT-Casino.

## The finding the whole mod rests on

`UICanvasScalerController.RunResolutionObserver` sets the canvas scale factor to
`Math.Min(width / 1920f, height / 1080f)`, and `Utils.SetCanvasRestriction` applies it
with `uiScaleMode = ConstantPixelSize`. So **the height alone sets the scale** and any
width past 16:9 is extra canvas:

- 3440x1440 -> scale 1.333 -> canvas **2580 x 1080** logical units
- 1920x1080 -> scale 1.000 -> canvas 1920 x 1080

660 extra logical pixels on the user's monitor. That is the empty space they asked
about, and it is real.

Note there is a second, unused method on that class: `ReferenceScaleFactor` computes
`Mathf.Lerp(log2(w/1920), log2(h/1080), 1)` -- and `t = 1` means it returns the height
term outright, so it agrees with the live path. Do not mistake it for a different rule.

## Why the width is a server change and nothing more

`EFT.UI.DragAndDrop.GridView.OnGridResized(int, int)` sets `LayoutElement.minWidth` and
`_rectTransform.sizeDelta` from `ItemViewFactory.GetCellPixelSize`, whose IL is exactly
`X * 63 + 1, Y * 63 + 1`. **Nothing in the client hard-codes 10.** The width lives in
the item template, the client is served it over `/client/items`, so the server owns it.

The five player stashes, all `cellsH: 10`, verified against `items.json` by
`scripts\test-database.ps1`:

| Id | Edition | Vanilla |
| --- | --- | --- |
| `566abbc34bdc2d92178b4576` | Standard | 10x30 |
| `5811ce572459770cba1a34ea` | Left Behind | 10x40 |
| `5811ce662459770f6f490f32` | Prepare for Escape | 10x50 |
| `5811ce772459770e9e5f9532` | Edge of Darkness | 10x68 |
| `6602bcf19cc643f44a04274b` | The Unheard Edition | 10x72 |

Deliberately excluded: `5c0a596086f7747bef5731c2` (dev stash 10x300), the 8-wide
containers (they would trip the narrowing guard anyway), and every hideout/scav stash.

## "The probe" is the client half

Until 1.1.4 the BepInEx plugin was called the probe, because at 0.1.0 it only measured.
It now does the widening, so after 1.1.4 the name was retired from everything a player
reads and from the code: project `src/UltrawideStash.Client`, namespace
`UltrawideStash.Client`, `ClientPlugin`, display name "Ultrawide Stash". Two names stay,
because changing them breaks installs:

- **The DLL is still `UltrawideStash.Probe.dll`** (`<AssemblyName>`), so an update
  unzipped over an old install replaces it instead of leaving a second copy.
- **The JSON field `probeVersion`** in the measurement file, the player records and the
  hello/measured requests. Mixed versions read it from each other. The C# property is
  `ClientVersion`.

The history below says "probe" wherever that was the name at the time.

Prefab layout (anchoring, whether a panel stretches) is **serialized data** that no
amount of Cecil can read, so the client measures it off the live hierarchy. **Read the
measurement block's `CHECK` line before writing any UI patch.**

## Capacity, the guard, and the bug that guard had

The user chose "wider and shorter, same capacity". Shortening a played stash is the one
thing here that can move a player's belongings, so it is guarded. **0.2.0's guard did not
work at all**, and the way it failed is worth keeping.

### The load-order bug (fixed in 0.3.0)

> **Corrected 2026-09-22: the IL reading below is wrong, and everything built on it
> was.** `SaveCallbacks` is **not** a bare `[Injectable]`. Decompiled from both the
> 4.1.2 package and the live 4.1.6 `SPTarkov.Server.Core.dll`, it is
> `[Injectable(InjectionType.Transient, int.MaxValue, TypePriority = 600000)]` -- the
> `int.MaxValue` is a different positional argument, and the named `TypePriority` is
> `OnLoadOrder.SaveCallbacks` (600,000). So **profiles are loaded before `PostLoad`**,
> on every version this mod has targeted. Whatever emptied 0.2.0's guard, it was not
> load order. The consequence for 0.4.0-1.0.0 is under *What 0.4.0 does instead*.

0.2.0 asked `SaveServer.GetProfiles()` from its `IOnLoad` at `OnLoadOrder.PostLoad`. From
the IL:

- SPT orders `IOnLoad` with `Enumerable.OrderBy` on `Injectable.TypePriority` --
  **ascending** (`DependencyInjectionHandler.InjectAll`).
- The default `TypePriority` is **`int.MaxValue`** (2147483647), both as the ctor default
  and as `DependencyInjectionExtensions.GetTypePriority`'s fallback.
- `SaveCallbacks` -- whose `OnLoadAsync` calls `SaveServer.LoadAsync()` and is what fills
  that dictionary -- carries a **bare `[Injectable]`**, so it sits at that default.
- `OnLoadOrder.PostLoad` is **1,000,000**.

One million sorts before two billion, so the mod ran first and the dictionary was empty.
`deepestOccupiedRow` was always 0 and rows were always cut to the capacity target. On an
Edge of Darkness profile at 16 columns that is 68 rows down to 43, with nothing stopping
it. **A guard that reads an empty collection looks exactly like a guard that passed.**

`ProfileStore` reads `user/profiles/*.json` off disk instead, which takes the ordering
question off the table. It fails safe: anything it cannot parse returns `Confident = false`,
and `StashWidener` then passes the **vanilla row count** as the occupancy floor, so
`StashLayout` clamps rows to vanilla and nothing shortens.

The profile path comes from `SaveServer`'s private `profileFilepath` where it can be
reflected, falling back to `AppContext.BaseDirectory` + `user/profiles` -- the literal
`SaveServer.RemoveProfile` itself uses.

### The game's rescue DOES fire -- observed 2026-09-22, against three prior readings

**The user deleted the mod, started the game, and the out-of-bounds items were on the
Sorting Table.** That is direct observation and it outranks everything below, which was
all read off the assembly.

The history is worth keeping because the claim has now flipped four times: 0.3.0 said
the rescue works; the first correction said the Sorting Table "has a 0x0 grid" as though
it were incapable; the third pass said the grid is growable but unsized at rescue time,
so the rescue loses the race. That third reading is below, and it is still the best
explanation of the *mechanism* -- but its conclusion was wrong in practice:

- `MainMenuShowOperation.MoveBrokenItemsToSortingTable` gathers `OverlappingItems` +
  `OutOfBoundsItems` and calls `Grid.FindFreeSpace` on the Sorting Table.
- The Sorting Table item (`602543c13fee350cd564d032`) declares `cellsH: 0, cellsV: 0`.
- **`GridSerializer.Deserialize` turns those zeroes into the stretch flags**: it passes
  `cellsH == 0` and `cellsV == 0` into `Grid..ctor`'s two stretch parameters. So a zero
  dimension means *growable*, and the Sorting Table's grid is stretchable in both axes.
  It is not incapable -- do not write that again.
- It is, however, **unsized**. `Grid.GetFreeLocation` is a pure search: two loops bounded
  by `firstDimensionSize`/`secondDimensionSize`, no growth anywhere. At `0 x 0` neither
  loop runs and it returns null.
- The only thing that sizes it is `SortingTableWindow.ShowGrid` -> `SortingTable.ClampSize`
  -> `Grid.ClampSize(w, h, force: false)`. `ClampSize` *can* widen (it inserts columns and
  calls `set_GridWidth` at IL_0230, gated on `CanStretchHorizontally` at IL_010d, which is
  true here) -- but it only runs when the player opens that window, which is after the
  main-menu rescue.

That analysis predicts a failure and the game delivers a rescue, so something sizes the
grid before `FindFreeSpace` runs. The likeliest candidate is the escape hatch the third
pass already noted and then dismissed: **`MainMenuShowOperation` runs on every return to
the menu, not only at launch**, so once `SortingTableWindow.ShowGrid` has sized the grid
to 7x7 in that session, every later main-menu load has a sized table to place into. Any
profile whose owner has ever opened the Sorting Table would then be rescued. **Not
confirmed** -- confirming it wants the client log (a successful move vs `Cannot find free
space on sorting table for a bad item`) and a cold launch on a profile that has never
opened the window.

What to write down for players: **the rescue works**, check the Sorting Table first, and
the clean uninstall is still worth doing because it packs items back into the *stash*
rather than dumping a stash's worth onto a 7-wide table.

The old lesson here was "a method named for what it intends is not evidence it succeeds".
The new one is its mirror: **an IL trace that predicts failure is not evidence of failure
either.** Both readings were confident, both went into the mod page, and the only thing
that ever settled it was starting the game.

### What 0.4.0 does instead

`StashRepack` + `ProfileStore` relocate out-of-bounds items **in the profile file** on
every start, against the grid's final dimensions.

~~The file is edited before the server ever reads it.~~ **It never was** -- see the
correction above. From 0.4.0 through 1.0.0 the relocation edited the file *after* SPT
had loaded it, so SPT served the client the unmoved copy and its next save wrote that
back over the edit. Observed on the live install 2026-09-22: "Moved 19 back inside"
for the same profile on every start for two days, a `.bak` per start, and SPT's
`InventoryHelper` logging `[OOB] ... extends outside the containers bounds` for every
stranded item whenever anything (a casino payout, say) was added to that stash.

**Fixed in 1.0.1:** a profile the server has loaded is read from its loaded
copy (serialised by SPT's `JsonUtil` and fed to the same `ProfileStore.Parse`), moved in
place by `ProfileStore.ApplyToItems`, and saved with `SaveServer.SaveProfileAsync`. The
file path (`ApplyChanges`) stays only for a profile SPT has not loaded or has marked
invalid. Verified live: SCOOP's 19 moved once, the file kept them, the next start moved
nothing and wrote no `.bak`, zero `[OOB]` lines, and no two items share a cell.

Watch for: `Item.Location` is a raw `JsonElement` on a freshly loaded profile and an
`ItemLocation` once anything parses it. Editing a parsed copy without assigning it back
changes nothing -- `ApplyToItems` always assigns, and a test pins the `JsonElement` case.

Rules worth keeping:

- **Driven by final size, not by whether this run changed anything.** Dropping `columns`
  16 -> 10 alters no template (it is already 10) but the profile is full of x >= 10.
  Missing this would make the uninstall path do nothing.
- **Items that fit are never moved.** Reshuffling a stash someone arranged is its own
  kind of damage.
- **Overflow goes to the Sorting Table.** `StashRepack.IntoSortingTable` places what the
  stash cannot hold at 7 columns (`SortingTableWindow.ShowGrid` -> `ClampSize(7, 7)`,
  hardcoded), growing downward. Transfers re-parent the item (`parentId` to the sorting
  table, `slotId` "hideout" -- the sorting table's grid is named "hideout" too). The mod
  never touches the Sorting Table's template, so anything parked there survives removal.
- **All-or-nothing per stash.** Every profile is planned before any is written; an item
  that fits neither the stash nor the table aborts the whole stash, template change
  included.
- **Backup, temp file, then replace.** `ProfileStore.ApplyChanges` copies to a timestamped
  `.bak`, writes a `.tmp`, and only then overwrites. The loaded-profile path takes the
  same `.bak` (`ProfileStore.Backup`) before touching memory, and lets SPT write the file.
- Biggest-first placement, because singles placed first fragment the grid and a large
  case then fails on space that existed.

### The occupancy arithmetic

`StashRepack.Placement.EffectiveHeight` (and `ProfileStore.StashContents.TemplateRowsNeeded`,
which sums `Y` with it) applies rotation, because `StashRepack.Vertical = 1` swaps the
template's width and height. Getting that backwards under-reports depth, which is the
direction that loses items. `ProfileStore` reads an unrecognised rotation value **as
rotated** for the same reason. `StashDepthTests` pins it.

There used to be a separate `StashOccupancy` doing the same arithmetic, which by 1.1.4
only its own tests called -- tests of code the mod no longer ran. Removed after 1.1.4,
its tests moved onto the real path.

Only the stash's direct children count. An item inside a backpack has a `y` belonging to
the backpack's grid, and reading it as a stash row invents depth that is not there.

## Compatibility, and how it was established

Asked for at 0.2.0: auto-sort, Tyfon's UI Fixes and Advanced Stash Sorting. All three
were settled by **reading code** -- the game's from the patched assembly, the two mods
from their MIT sources -- not by running anything. Clones were made under the session
scratchpad; re-clone rather than trusting this summary if anything looks off.

- **UI Fixes** -- https://github.com/tyfon7/UIFixes, GUID `com.tyfon.uifixes`
- **Advanced Stash Sorting** -- https://github.com/slpf/AdvancedStashSorting, GUID
  **`com.slpf.advstashsorting`** (note: NOT `advancedstashsorting`, which is what the
  name suggests and what was guessed wrong first). Listed on sp-mod.com as a server
  mod; it is a **client plugin**.
- **Stash Management Helper** -- GUID `com.markosz.stashmanagementhelper`, read only
  for its GUID.

### Auto-sort is width-agnostic by construction

`ItemManipulator.Sort(CompoundItem, InventoryController, bool)` -- from the IL, not a
guess:

```
for each grid: check every item passes the filter        -> AutomaticSortNonFilteredItemError
InventoryController.IsAllowedToSort                      -> CannotSortItemError
remove every item from every grid (ItemAddress.Remove)
ItemSorter.Sort(items)                                   <- ordering ONLY, by type
retry budget = 5 (ldc.i4.5)
for each item: Grid.AddAnywhere(item, EErrorHandlingType) <- placement
  on failure: roll back the last GridAddResult, decrement the budget
```

`ItemSorter` only orders. `Grid.AddAnywhere` -> `FindFreeSpace` -> `FindFreeSpaceInGrid`
does the placing, and the Grid methods that read `GridWidth`/`GridHeight` are exactly:
`get/set_GridWidth`, `get/set_GridHeight`, both ctors, `RaiseResizeEvent`, `AddInternal`,
`Resize`, `CheckLayout`, `SetLayout`, `LiesWithinGrid`, `HasFreeSpaceForItems`,
`FindFreeSpaceInGrid`, `FillSpaceBuffer`, `ClampSize`. No literal width anywhere.

Note `Grid.Resize(Item, IntVec2, IntVec2, bool)` resizes an **item within** the grid
(a folding stock changing footprint), not the grid itself. Easy to misread.

### The two mods

Neither hard-codes a stash width. Verified by grep over both trees for a literal 10 near
grid/stash/column/cell words: UI Fixes' only hits are two
`AcceptableValueRange<int>(1, 10)` for **mousewheel scroll speed**; ASS has none.

- **ASS reimplements placement.** `OrderedStashLayoutPlanner` reads `grid.GridWidth` /
  `grid.GridHeight` (lines 21-22) into an `OrderedLayoutRequest`, and
  `OrderedLayoutEngine` bounds everything on `request.Width`/`request.Height`.
  `BeamWidth = 48` is a search beam, not a grid width.
- **ASS asserts an invariant worth remembering.** `CopyLayout` throws
  `"Grid layout dimensions are inconsistent"` unless
  `grid.Layout.Count == GridWidth * GridHeight`. The probe now prints this, because it
  is the precise explanation for that mod refusing to sort.
- **UI Fixes' server half** reads `grid.Properties.CellsH.Value` in
  `PutToolsBackAddItemsPatch`, live per request, well after our `PostLoad` edit. Its
  client half has no width assumption.
- ASS already ships a `UIFixesCompatPatch` prefixing
  `UIFixes.SortPatches+StackFirstPatch`, so those two coordinate between themselves and
  neither needs anything from us.

### The hideout stash bonus is a TEMPLATE SWAP, not added rows

This was recorded wrongly until 0.6.0 and it hid a real item-stranding bug. Read out of
`SPT_Runtime\SPT_Data\database\hideout\areas.json`, area **type 3**, `_id`
`5d484fc0654e76006657e0ab`:

```
stage 1 -> StashSize templateId 566abbc34bdc2d92178b4576  value 0.0   Standard    10x30
stage 2 -> StashSize templateId 5811ce572459770cba1a34ea  value 0.0   Left Behind 10x40
stage 3 -> StashSize templateId 5811ce662459770f6f490f32  value 0.0   Prepare     10x50
stage 4 -> StashSize templateId 5811ce772459770e9e5f9532  value 0.0   EoD         10x68
```

The bonus carries a **`templateId`** and its **`value` is `0.0`**. So upgrading the
hideout Stash area does not add rows -- it moves the player onto a different one of the
five templates this mod edits. A Standard-edition player climbs Standard -> Left Behind
-> Prepare -> Edge of Darkness as they build it. **Not everybody is EoD or Unheard, and
nobody stays on the template their edition started them on.**

`InventoryHelper.GetPlayerStashSize(PmcData)` does still read `CellsH`/`CellsV` off the
template (falling back to 10 and 66 when the value is 0) and then **adds the value of the
profile's first `StashRows` bonus** to the rows (a different bonus type from `StashSize`;
checked by decompiling live 4.1.6). So an additive bonus composes with our edit.

**That bonus is real on live profiles, and ignoring it was a bug until 1.0.2.** SCOOP
carries `{"type": "StashRows", "value": 2}`, so the grid is 19x36 by template plus 2 = 38
rows. The repack planned against 36, so a 5x7 Pilgrim the player put at row 31 was
"moved back inside" on every start (`Moved 1` in the log, a `.bak` each time); the
player dragged it back and pinned/locked it, and it moved again. Reported as "pinned or
locked items reset position after a server restart" -- pinning was incidental.
`ProfileStore.StashContents.BonusRows` now carries the bonus (first only, cast to int, as
SPT does it); the repack and the dry run plan against `RowsFor(templateRows)`, and the
template depth floor uses `TemplateRowsNeeded()` so one player's bonus rows do not deepen
the template for everyone. `BonusRowsTests` pins the reported case. Verified live
2026-09-23: 1.0.2 moved nothing and wrote no `.bak`. A bonus row is worth `columns` cells so
it is worth more when wider; `compensateRows` holds the **base** at vanilla and a profile
carrying one ends up above vanilla overall. Left alone deliberately -- scaling it would
mean patching `GetPlayerStashSize`, which is where every other stash mod also lives.

**`StashLadder.cs` owns the ordering**, and `test-database.ps1` asserts it against the
real `areas.json` rather than trusting this note.

### Why compensation rounds UP (changed in 0.2.0)

0.1.0 floored, on the reasoning that capacity should never exceed vanilla. That was
wrong, and the compatibility read is what found it: **both** sorters fail outright when
the result will not fit -- ASS with its own `InsufficientSortSpaceError` -- and flooring
loses up to `columns - 1` cells. A nearly-full stash that sorted before the mod could
refuse to sort after it, a visible regression bought for a 1% number.

Ceiling now, so the grid is never smaller than vanilla.
`CompensatingNeverDecreasesCapacity` and `CompensatingStaysWithinOneRowOfVanilla` hold
both ends.

## How this is put together

```
src/UltrawideStash.Server/            .NET 10, SPTarkov.Server.Core
  ModMetadata.cs      the one IModMetadata; SPT throws on a second in a folder
  StashSettings.cs    ultrawidestash.config.json; "columns" is "auto" or an int
  SavedScreen.cs      EFT's saved resolution, from the registry
  ClientSettings.cs   the client's BepInEx config, read so the prediction matches it
  StashFit.cs         canvas arithmetic, and WidenedColumns: the prediction from a screen
  Measurement.cs      reads ultrawidestash.measured.json, the client's measurement
  ColumnChoice.cs     config + measurement + screen -> one width, with a reason for the log
  StashLadder.cs      the hideout upgrade order, and the row floor it forces
  StashLayout.cs      the shape decision -- pure ints, no SPT type
  StashShapes.cs      ShallowestThatFits, and one player's own five shapes
  StashRepack.cs      relocation into the stash, overflow into the sorting table, rotation
  ProfileStore.cs     a profile's stash, parsed; writes moves back, with backup
  BackupStore.cs      where backups go (local AppData) and how many are kept
  PlayerRecord.cs     players/<profileId>.json: one player's screen, settings, measurement
  PlayerRouter.cs     /ultrawidestash/hello and /measured
  PlayerStashes.cs    per-player widths: choose, repack, serve, size
  PlayerPatches.cs    ServeStashPatch and StashSizePatch, the Harmony side of that
  StashWidener.cs     IOnLoad at PostLoad: the startup run

src/UltrawideStash.Client/            net472, BepInEx; builds UltrawideStash.Probe.dll
  ClientPlugin.cs     BepInPlugin; patches SimpleStashPanel.Show, ItemsPanel.Show (inRaid
                      gated), TraderDealScreen.Show, AddOfferWindow.Show
  GameTypes.cs        every game member, resolved by patched name, in one place
  ServerLink.cs       the hello at Awake, and sending the measurement
  ClientTemplates.cs  applies the hello's stash sizes to the game's own templates
  StashWiden.cs       character screen: stretch the frame, narrow LeftSide, grow Stash
                      Panel, put it all back in raid
  StashPlan.cs        the character-screen widening arithmetic -- pure, linked into the tests
  StashMeasure.cs     the walk up the RectTransform chain, the report and the CHECK line
  MeasurementFile.cs  the measurement: to the server, and into the server mod's folder
  Companions.cs       which stash-touching plugins are loaded, for the report
  ScreenLayout.cs     transfer/trader-screen planner -- pure, linked into the tests
  ScreenWiden.cs      scav/mail/hideout transfer screens and the trader screen: identify,
                      map, grow, check, and hold the layout (Guard, from LateUpdate)
  OfferWindowWiden.cs the flea market's add-offer window: asks its layout for more width

tests/UltrawideStash.Server.Tests/    xunit, 291 tests; one file per server type, plus
                                      ScreenLayout.cs and StashPlan.cs linked from the client

scripts/
  pack.ps1            build both halves, test, check references, stage, zip, install
  test-database.ps1   the five stash ids against a real items.json
  repair-stash.ps1    standalone recovery; needs only PowerShell, ships in the zip
```

The pure files -- `StashLayout`, `StashShapes`, `StashRepack`, `ColumnChoice`,
`StashFit` and the parsing half of `ProfileStore` -- carry the logic worth testing and
touch no SPT type. `StashWidener`, `PlayerStashes` and `PlayerPatches` are where SPT is
touched.

### Why the client references no game assembly

Same reason as LoadingRaid, and worth not relearning: the `Assembly-CSharp.dll` in
`Managed` is **not** the one the game runs. The Launcher applies
`SPT_Runtime\SPT_Data\Launcher\Patches\SPT-core\...\Assembly-CSharp.dll.delta`
(HDiffPatch, zstd) at startup and that delta **renames obfuscated types**. An install
that has never been launched still holds the unpatched original -- `C:\HUH` is one.

`pack.ps1` asserts the built DLL carries no `Assembly-CSharp` and no `spt-*` reference.
As of 0.5.0 it references only `mscorlib`, `System.Core`, `BepInEx`, `0Harmony`,
`UnityEngine.CoreModule` and `UnityEngine.UIModule`.

`UnityEngine.dll` (the facade) **is** referenced at compile time -- BepInEx's
`BaseUnityPlugin` derives from `MonoBehaviour` as typed against it -- but it type-forwards
and does not survive into the output's reference list. Do not remove it; the build fails
with CS0012 without it.

### Regenerating the patched assembly

`hpatchz.exe` survives in older session scratchpads; the delta is in the install. Output
must be **16,233,472** bytes from a 15,994,432-byte input.

```
hpatchz.exe <SPT>\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll
            <SPT>\SPT_Runtime\SPT_Data\Launcher\Patches\SPT-core\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll.delta
            <out>\Assembly-CSharp.dll
```

`Mono.Cecil.dll` is in `SPT_Runtime\`. **Keep a copy outside the scratchpad** -- the
LoadingRaid notes record losing it twice, and it is the difference between reading the
game and guessing at it.

## Traps hit while building this

- **`Path` is ambiguous in the server project.** `SPTarkov.Server.Core.Models.Eft.Common.Tables.Path`
  collides with `System.IO.Path` under `ImplicitUsings`. Qualify it.
- **An XML comment cannot contain `--`.** The prose style of these repos uses `--` for
  an em dash constantly, and it is a hard MSBuild parse error (MSB4025) in a `.csproj`.
  Fine in C# `///` comments, fatal in project files.
- **A too-long bash heredoc silently truncated** and failed with "unexpected EOF looking
  for matching `'`". Use the Write tool for files over ~150 lines.
- **A confident wrong number in a doc comment, caught only by its own test.** The cap was
  documented as "40 columns is 2521px -- already past the whole canvas". 2521 is *less*
  than 2580; 40 columns fits a 3440x1440 canvas exactly and 41 does not. The test
  asserting the claim failed, which is the only reason it was found. Write the assertion
  even when the claim feels obvious.
- **Four passes on the Sorting Table, three of them confident and wrong, and the one
  that settled it was starting the game.** "The rescue works", then "the grid is 0x0 so
  it cannot hold anything", then "the zeroes are stretch flags so it is growable but
  unsized at rescue time, therefore it fails" -- and then the user deleted the mod,
  launched, and found the items on the Sorting Table. The stretch-flag reading is still
  right and worth keeping (a magic-looking constant is worth chasing to its
  deserializer); the conclusion drawn from it was not. **Three rounds of IL was less
  evidence than one launch.**
- **A method named for what it intends is not evidence it succeeds.**
  `MoveBrokenItemsToSortingTable` was read as proof that stranded items get rescued,
  and that went into the README and into an answer to the user. Reading the rest of
  it -- the Sorting Table's 0-wide template, stash grids having no horizontal stretch,
  `FindFreeSpaceInGrid` not growing anything -- says it will usually log an error and
  skip. Follow the call through to whether its precondition can actually hold before
  quoting it as a guarantee, especially when someone is about to rely on it.
- **A guard that reads an empty collection looks like a guard that passed.** 0.2.0's
  occupancy guard called `SaveServer.GetProfiles()` before SPT had loaded any, got an
  empty dictionary, and reported "nothing is stored" every time -- so it never once
  stopped a row being cut. It had tests, and they passed, because they tested
  `StashLayout` with a number the real caller could never produce. **Test the wiring
  that produces the number, not just the function that consumes it.**
- **Default `TypePriority` in SPT's DI is `int.MaxValue`, and ordering is ascending.**
  So a bare `[Injectable]` runs *last*, and anything with an explicit `OnLoadOrder`
  runs *before* it. `PostLoad` is not last; it is 1,000,000 out of 2,147,483,647.
- **SPT 4.x server mods live under `SPT_Runtime\user\mods\`, not a root-level `user\`.**
  There is no `<SPT>\user\` at all. 0.2.0's zip staged the server DLL at `user\mods\`,
  so unzipping over the SPT root would have created a dead folder and the mod would
  never have loaded -- **silently**, because a server mod in the wrong place is simply
  not found. `pack.ps1 -Install` had the path right all along, so the two install routes
  disagreed and only the zip was wrong. `pack.ps1` now asserts the staged layout against
  an explicit expected list before it zips. The sibling LoadingRaid notes already
  recorded this trap for profiles (`SPT_Runtime\user\`, not `C:\HUH\user\`); it is the
  same trap and it was walked into anyway.
- **`ConvertFrom-Json` cannot read the big SPT tables** (keys differing only by case,
  case-insensitive parser). `test-database.ps1` walks lines instead, which is also far
  quicker on 18 MB. Inherited from the LoadingRaid notes and still true. `areas.json` is
  small and well-behaved, so the ladder check does parse it -- with
  `JavaScriptSerializer`, not `ConvertFrom-Json`.
- **A constant derived from the development machine, documented as though it were
  universal.** `MaxColumns = 40` was written up as "the real ceiling" with the arithmetic
  to prove it -- and the arithmetic was right, for one 3440x1440 monitor. On the 1920-wide
  canvas every 16:9 screen gets, it was 601px past the edge of the screen. The test that
  guarded it asserted the cap against *that same monitor*, so it passed. **When a number
  comes from the box you are sitting at, the test has to feed it a box you are not.**
  `StashFitTests` now runs ten screen shapes.
- **"Bonus" in a database field name does not mean it adds anything.** The hideout's
  `StashSize` bonus carries a `templateId` and a `value` of `0.0`; it swaps the stash
  template rather than adding rows. Reading the name and the summary of
  `GetPlayerStashSize` gave a confident wrong answer that sat in these notes and the
  README through four releases, and it concealed a stranding bug. Same family as
  `MoveBrokenItemsToSortingTable` above: **follow the field to its data before writing
  down what it does.**
- **A per-entity guard is not a guard when entities migrate.** The row clamp was correct
  for each template in isolation and wrong for a player, because players move between
  templates. Ask what can change identity under a rule before trusting the rule.

## What has and has not run in game

README.md's *Status* section is the one list; keep it current rather than a copy here.
Still open there: the sorting-table overflow (re-parenting written from the JSON shape,
never watched), `repair-stash.ps1` on a real profile (it sizes every item 1x1), the
hideout area transfer screen, and per-player widths under a real Fika session.

## The residual risk, and why it stops there

Deleting the mod without first setting `columns` to 10 cannot be prevented -- after the
DLLs are gone nothing of ours runs. That is a hard constraint, not a gap to close, but it
is a far smaller one than these notes assumed: **the game's own rescue does fire** and
puts the stranded items on the Sorting Table (see above). The clean uninstall is still
the better path, because it packs items back into the *stash* instead of leaving a
stash's worth on a 7-wide table. Beyond that, the reversal is made to outlive the mod:

- Nothing is ever deleted. The SPT server has no out-of-bounds concept and never prunes.
- Reinstalling at the same `columns` restores everything exactly.
- **`scripts/repair-stash.ps1`** repacks a profile with nothing but PowerShell -- no mod,
  no matching SPT version, no build. It mirrors `StashRepack` plus the Sorting Table
  overflow, and reports unless given `-Apply`. Verified against a synthesised 16-wide
  profile: 64 items, 24 stranded, all recovered, no overlaps, no BOM, backup taken.
- `HOW-TO-UNINSTALL.txt` is rewritten into the mod folder on every start, which is where
  somebody about to delete it is looking.

It treats items as 1x1 because it has no database to size them from. That under-reports
footprints, which only makes the packing more conservative -- never less.

## Publishing

- Remote **https://github.com/JoelHauser/UltrawideStash.git**, on `main`.
- GUID `com.mybutthasarash.ultrawidestash`, shared by both halves, following the prefix
  the sibling repos are registered under.
- Version lives in each csproj `<Version>`, in `ModMetadata.Version` and in
  `ClientPlugin.PluginVersion`. `pack.ps1` refuses to pack if any of them disagree.
- Commit as `Joel Hauser <jhauser@bostonlightsource.com>` -- **not** the gmail address.
  Set in this repo's **local** git config. The global identity on this machine is the
  gmail address (it was unset when these notes were first written), so a clone without
  the local setting commits as gmail. Check `git config user.email` in a fresh clone;
  on 2026-11-17 the local identity was missing and had to be set again.
- Commit bodies are prose and end with a `Co-Authored-By:` trailer.
- **Write commit messages to a file and use `git commit -F <file>`** with
  `UTF8Encoding($false)`. Piping a here-string adds a BOM in Windows PowerShell 5.1, and
  passing it as an argument makes git treat it as a pathspec. LoadingRaid's 1.0.0 shipped
  a BOM in its subject this way and had to be force-pushed.
- **The Forge forbids mods substantially written by AI agents.** The user has
  acknowledged this for their other repos and said "we're all good" -- do not re-raise it.

## Where this was left off

2026-09-21: **0.1.0**, the first cut. Server mod sets the width with a capacity-holding
default and an occupancy guard; probe measures and logs.

**0.2.0**, compatibility. Auto-sort, UI Fixes and Advanced Stash Sorting all read the
grid's own width -- see the Compatibility section for the evidence. Two changes came out
of that read: compensation rounds **up** rather than down, so sorting can never fail for
want of the cells flooring threw away; and the probe now reports the `Grid.Layout`
invariant ASS asserts, plus a census of which companion plugins are loaded. Built clean,
75 logic tests and 16 database checks pass.

**0.3.0**, item safety, prompted by the user asking what happens to a player's items on
install, on update and on uninstall. Answering it properly found that 0.2.0's occupancy
guard never worked -- see the load-order bug above -- and that the game rescues
out-of-bounds items to the Sorting Table by itself, which is why that failure would have
been survivable. A disk-reading scan (now `ProfileStore`) replaced the guard and fails
safe. 64 logic tests at the time.

**0.4.0**, because "we cannot have this be the case at all" -- correct response to being
told an uninstall could leave items invisible. The mod now relocates out-of-bounds items
in the profile itself rather than hoping the game will. Uninstalling is a documented,
tested procedure: set columns to 10, start once, delete. 68 logic tests at the time.

**0.5.0** overflows into the sorting table rather than refusing when a stash is too full
to narrow, which removes the "too full to uninstall" dead end. The sorting table's
`cellsH: 0, cellsV: 0` are stretch flags, not a size, and `ShowGrid` clamps it to 7 wide.
Also ships `scripts/repair-stash.ps1`, a standalone PowerShell recovery that needs neither
the mod nor a matching SPT, so the fix for a botched uninstall outlives the thing that
caused it. 75 logic tests.

**0.6.0** came from the user asking two questions about other people's machines: will a
1920x1080 player have their UI squished, and should they be trusted with a free-form
column count? Both answers were worse than expected, and a third problem fell out of the
hideout question they asked alongside.

### The squish question has a clean answer: it cannot squish

`ConstantPixelSize` means a cell is always 63 logical px. Nothing scales to fit. An
over-wide grid **overflows and is clipped**, it does not compress -- and
`GridView.OnGridResized` writes `LayoutElement.minWidth`, which pushes outward. So the
failure mode is invisible columns that look exactly like lost items, which is the worst
possible shape for a support request and nothing to do with squishing.

### Resolution is irrelevant; aspect ratio is everything

`min(w/1920, h/1080)` means **1920x1080, 2560x1440 and 3840x2160 all get a 1920-wide
canvas**. A 4K player has the same width budget as a 1080p one: zero. 16:10 gains height,
not width. Only wider-than-16:9 gains anything, and it is `1080 * aspect - 1920` px.

Two things were therefore sized to one monitor and shipped to everybody:

- **`MaxColumns = 40`** was derived from the 2580-wide 3440x1440 canvas. On a 1920 canvas
  40 columns is 2521px -- 601px wider than the entire screen. The cap constrained nobody
  who needed constraining. It is now `StashFit.AbsoluteMaxColumns = 100`, a typo guard
  only, and the real ceiling is per screen.
- **`columns: 16` as the default** is 1009px against vanilla's 631, on a canvas with no
  spare width. The default is now `"auto"`.

`StashFit.ConservativeColumns` (superseded in 0.9.3 by `WidenedColumns`, deleted after
1.1.4) was the no-measurement fallback and was deliberately pessimistic: `10 + floor((canvasWidth - 1920) / 63)`. It grants only canvas width that
exists beyond 16:9 and assumes the panel has zero slack of its own, because the slack is
the one thing the server cannot see. On any 16:9 screen that is vanilla 10 -- **an
unmeasured 16:9 install changes nothing at all**, which is the correct default.

### The measurement handshake

The probe already computed `ColumnsThatFit(widestStretch)` and only logged it.
`MeasurementFile` now writes `ultrawidestash.measured.json` into the server mod's folder
(`<SPT>\BepInEx\plugins` -> up two -> `SPT_Runtime\user\mods\UltrawideStash`), and
`Measurement` + `ColumnChoice` read it back. Same discipline as `ScreenFit` in
LoadingRaid, including that **a measurement only affects the next server start**.

`ColumnChoice` is where the whole safety argument lives, and it is pure. Order of
authority: measurement, then the declared-screen estimate, then `ignoreMeasurement` for
someone who wants to override both. An explicit number is clamped to the ceiling and the
log says so; the reason string is always populated, because the failure being guarded is
silent.

### The hideout ladder -- a real stranding bug, found by the user's question

The notes said the `StashSize` hideout bonus **adds rows**. It does not. From
`areas.json`, area type 3 `5d484fc0654e76006657e0ab`: the bonus carries a **`templateId`**
and its **`value` is `0.0`**. Upgrading the Stash area *swaps the player onto a different
one of the five templates this mod edits* -- Standard, Left Behind, Prepare, Edge of
Darkness, in that order.

Row compensation clamps up to the deepest occupied row, and that clamp was computed per
template from the profiles currently on it. So a Standard player with items at row 28 got
Standard at 16x**28**, while Left Behind -- which nobody was on -- was planned at
16x**25**. Upgrading the hideout shortened their stash by three rows and stranded
everything on rows 25-27, mid-session, with no repack until the next start.

`StashLadder.RowFloors` carries the floor **up** the ladder as a running maximum, since a
profile can only ever move up. Deliberately not a global maximum: on a shared install one
player's deep EoD stash must not hand another player rows they never earned on a rung
they cannot reach.

`test-database.ps1` now asserts the ladder against the real `areas.json` -- the order, that
every stage points at a template the mod widens, and that capacity rises -- so a future SPT
change fails the suite rather than the player.

**The regression was proved before the fix was believed.**
`TheOldPerTemplateClampGenuinelyDidStrandItems` reproduces the old per-template clamp and
asserts 28 -> 25, because this repo's notes already record a fix and test pair that were
both reverted when the test turned out to pass against the unfixed code.

### Row drift between restarts -- characterised, and it is smaller than it first looked

`StashWidener` recomputes rows on every start: `rows = max(compensatedTarget,
deepestOccupiedRow)`, and the clamp reads the profile as it is *now*. So the row count
follows the deepest item. `RowDriftTests` pins the shape, and the shape is the answer:

- **It only ever goes down.** The clamp can raise rows above the target but nothing
  lowers them below it.
- **It converges, and then it is a fixed point.** Once rows reach the target the stash
  *is* that tall, so nothing can be stored below it, so the clamp can never bind again.
  It cannot oscillate. Checked by emptying a stash one row at a time from 68 to 0.
- **It never crosses an item.** Verified over 7 widths x 5 stash heights x every depth:
  rows >= deepest, always. So the repack has nothing to relocate and the log reads
  `0 item(s) relocated` throughout.
- **`compensateRows: false` has no drift at all** -- the clamp never binds.

So it is a one-time settling after install (or after raising `columns`), not an ongoing
wobble, and it cannot lose anything. What it *can* do is read as "I tidied my stash and
it got smaller", with the cause a restart away from the effect. A Standard stash feels it
most: target `ceil(300/16) = 19` against a vanilla 30 they may have been filling.

Still not fixed, and the trade is clearer now: persisting the applied shape per profile
would hold the high-water mark, but that is a state file this mod does not otherwise
need, and holding it means permanently granting capacity the compensation exists to
avoid. **Left as is deliberately.** Flagged to the user.

### 1.0.0, released 2026-09-22

Tagged `v1.0.0` and published to GitHub Releases with `UltrawideStash_V1.0.0.zip`. No
code change from 0.9.3 -- the version bump is the release. What earned it was the run on
a live 4.1.6 install at 3440x1440 and the documentation catching up with it: the mod page
now leads with ultrawide-only, says plainly that a profile rewrite can lose items, and
records that the game's Sorting Table rescue does fire.

Packed clean at 0 warnings, 162 logic tests, 19 database checks, references still clean.

**Re-released the same day with the in-raid fix.** The user reported the widening
breaking Loot In Vicinity in raid (see *Never in raid*) and asked for 1.0.0 to be
overwritten rather than a 1.0.1 cut. So the fix went in at version 1.0.0, the `v1.0.0` tag
was moved to the new commit and force-pushed, and the release zip and notes were replaced
in place. Anyone who downloaded 1.0.0 before that has the build that widens in raid, and
both zips say 1.0.0 -- the BepInEx log tells them apart: only the re-release ever prints
`in raid: inventory screen put back to vanilla`.

### 1.0.1, released 2026-09-22 -- the relocation never stuck

Found from the casino side: 9,400 `[OOB]` errors during a slots stress test turned out
to be PITTEST items this mod had "moved" at startup and SPT had not. Root cause is the
misread `SaveCallbacks` priority (see *What 0.4.0 does instead*). The fix moves loaded
profiles in memory and saves through `SaveServer`; 168 tests (6 new in
`LoadedProfileTests`). Verified on the live 4.1.6 install over two restarts. Released as
**1.0.1** rather than another in-place overwrite -- the user's choice, because this one
changes what happens to saved profiles and people on 1.0.0 need to be able to tell.
Tagged `v1.0.1`, `UltrawideStash_V1.0.1.zip`, DLLs stamped `1.0.1+12fa4d6`.

### 1.0.2, released 2026-09-23 -- items in bonus rows were moved on every start

Reported as pinned or locked items resetting position after a server restart. The cause
was the profile's `StashRows` bonus, which the repack ignored; see *The hideout stash
bonus is a TEMPLATE SWAP*. 174 tests (6 new in `BonusRowsTests`). Verified with one
server start on the live 4.1.6 install. First published tagged at `a38c323`, DLLs
stamped `1.0.2+24762c4`.

**Re-released the same evening, in place, at the user's request** -- with the backup
changes (see *Backups accumulate without limit*): backups moved to local AppData, three
per profile, and the ones older versions left in `user/profiles` moved and trimmed on
start. The `v1.0.2` tag was moved to the re-release commit and force-pushed, and the
release zip and notes were replaced. DLLs now stamped `1.0.2+44eb77b`. Anyone who
downloaded the first 1.0.2 has the StashRows fix but not the backup changes; the server
log tells them apart -- only the re-release ever says `Moved N profile backup(s) out of
the profiles folder`, or names `AppData\Local\UltrawideStash` in a `Moved ... back
inside` line.


### 1.0.3, released 2026-09-24 -- the stash is wide on the transfer screens too

The scav loot transfer, the mail transfer and the hideout area transfer now widen their
stash panels, clear of their buttons; and only the character screen measures for the
server. See *The transfer screens (1.0.3)*. A new version rather than an in-place
re-release, at the user's request. Tagged `v1.0.3`, `UltrawideStash_V1.0.3.zip`, DLLs
stamped `1.0.3+be86eb4`. 196 logic tests, 19 database checks. Verified in game on the
mail screen only; the scav and hideout screens had not run when it shipped.

### 1.0.4, released 2026-09-28 -- the panel stops at the grid, and the server says why

From Forge issue #1 (a 5120x1440 player stuck at 10 columns, no logs). The character
screen's panel stops at the grid's width; the measurement records the room there is plus
`canWiden`/`whyNot`; the server warns with the reason and points at EFT's resolution on a
16:9 menu. See *32:9, the grid cap, and saying why (1.0.4)*. Tagged `v1.0.4`,
`UltrawideStash_V1.0.4.zip`, DLLs stamped `1.0.4+92e252d`. 226 logic tests, 19 database
checks. **32:9 was simulated on a 3440x1440 display, not run on a 32:9 monitor**, and
the release notes say so -- a physical-monitor run is still owed.
**It also only widened anything on installs running UIScale.Reloaded**, like every
version before it -- found the next day; see 1.0.5.

### 1.0.5, 2026-09-29 -- it works without UIScale.Reloaded

From Forge issue #2 and AsianMuppet's clean 5120x1440 log: vanilla EFT's inventory
screen is a fixed 16:9 frame, and the mod had only ever worked under UIScale.Reloaded's
stretch. The probe now stretches the frame itself; the report and measurement read the
root canvas; the server ignores pre-1.0.5 measurements. See *It only ever worked under
UIScale.Reloaded (1.0.5)*. Published as a GitHub **pre-release** at the user's request,
so 1.0.4 stays "latest" until players confirm it. Tagged `v1.0.5`,
`UltrawideStash_V1.0.5.zip`, DLLs stamped `1.0.5+e3f3c73`. 240 logic tests, 19 database
checks.

**Re-released in place and promoted to latest, the same day**, at the user's request,
once a player had it working on a physical 5120x1440 monitor. The re-release adds the
server reading `GearPanelReserve` (see *A physical 32:9 monitor, and the reserve the
server now reads*) and replaces the "32:9 only simulated" caveat. The `v1.0.5` tag moved
to the re-release commit and was force-pushed, and the zip and notes were replaced. DLLs
now stamped `1.0.5+c3f521f`; 265 logic tests, 19 database checks.
Anyone with the pre-release zip has the stretch but not the reserve check. The server
log tells them apart: only the re-release's `Width:` line names the probe config.

### 1.1.0, released 2026-09-30 -- traders and the flea market

The stash is wide on the trader screen and in the flea market's add-offer window. Both
had kept the 10-column panel since 1.0.0: the trader screen was on `OtherScreens`
deliberately, and the add-offer window has no stash panel, so nothing ever saw it. A
minor version rather than 1.0.6 because it is new behaviour on two screens, not a fix.
See *Traders and the flea add-offer window (1.1.0)*. Tagged `v1.1.0`,
`UltrawideStash_V1.1.0.zip` (sha256 `9b5b4dc8735c818f...`), DLLs stamped `1.1.0+e6a2730`.
270 logic tests, 19 database checks. Verified in game at
3440x1440 only; 32:9 is arithmetic and a planner test.

### 1.1.1, released 2026-10-01 -- the trader screen at 32:9

A fix release for Forge issue #3: at 5120x1440 the trader screen is a 1920 px frame and
1.1.0 gave the stash 11 of 39 columns there. See *The trader screen at 32:9 (Forge issue
#3)*. Only the client plugin changed; the server is the same but for its version.
Tagged `v1.1.1`, `UltrawideStash_V1.1.1.zip` (sha256 `2afd2e72a2b838ca...`), DLLs
stamped `1.1.1+d2521b5`. 277 logic tests, 19 database checks. **Not run in game** at any
resolution -- the change is a no-op wherever the trader screen already spans the canvas,
which is every case verified so far.

### 1.1.2, released 2026-10-02 -- the scav loot transfer

Up to 1.1.1 the scav screen gave 15 of 19 columns at 3440x1440. See *The scav loot
transfer, first live run (after 1.1.1)*. Only the client plugin changed; the server is
the same but for its version. Tagged `v1.1.2`, `UltrawideStash_V1.1.2.zip` (sha256
`1fc412a913d00e1a...`), DLLs stamped `1.1.2+0ae02dd`. 284 logic tests, 19 database
checks. **Verified in game** at 3440x1440 before release: 680 -> 1250 px, 19 columns,
`fits, 4.0 px spare`. The hideout area transfer still has not been played through.

### 1.1.5, released 2026-11-17 -- the probe name retired, dead code out

No behaviour change meant; only text, names and dead code, checked line by line against
the diff of `src/` before release. See *"The probe" is the
client half* for the renames and the two names kept. Also: `StashOccupancy` and
`StashFit.ConservativeColumns` deleted (their tests moved to `StashDepthTests` or dropped;
291 tests); comments and the uninstall note now say the game's Sorting Table rescue
works; the server's "NOT WIDENED YET -- open your stash and restart" warnings, wrong
since 0.9.3's prediction, replaced by one "No change was made" line that names the
16:9 or unknown-screen cause. **Not run in game**: the client's changed log lines and
BepInEx display name have only been compiled.

Tagged `v1.1.5` on the zip commit `e33bfac` (code in `c120d04`),
`UltrawideStash_V1.1.5.zip` (86,870 bytes, sha256 `764ed424453e6d79...`), DLLs stamped
`1.1.5+c120d04`, published as Latest. Installed on `H:\SPT4.1.X` the same day.
`pack.ps1` always rewrites `releases\UltrawideStash_V<version>.zip`, so a local
`-Install` of unreleased changes at an already-released version overwrites the
published zip in the working tree -- set it aside first, or bump the version.

## Verified in game, 2026-09-21

Everything here came off a live 3440x1440 install, not from the assembly.

### The screen's real shape

`Stash Panel` is a child of `Items Panel`, pinned right (`ax 1.00-1.00`) at a fixed
680 px. **It is what clips the grid -- not the canvas.** Beside it is a single child,
`LeftSide`, 1866 px and stretching, carrying a `HorizontalLayoutGroup` over two panels:
`Left Panel` (character doll, whose `Gear Panel` is a fixed 494 px) and
`Containers Panel` (rig, pockets, belt, backpack). The group splits its width evenly.

At 16:9 `LeftSide` is ~1206 px and each panel gets ~600, which is the layout the game
ships. On a 2580 px canvas it stretches to 1866 and each gets 930 -- the same contents
with ~330 px of air. **That air is the empty space an ultrawide player sees, and it is
inside those panels, not between them.**

So widening is: narrow `LeftSide`, grow `Stash Panel` by *less* than LeftSide gave up
(the difference is the gap), and let the layout group re-flow its children. Two
RectTransforms. See `StashWiden`.

### Four traps, each of which cost a release

1. **The gap cannot be added to the panel.** LeftSide and Stash Panel are neighbours,
   so growing one by exactly what the other loses leaves the 10 px between them at
   10 px forever -- the "gap" just becomes dead space inside the panel. Grow by less
   than you shrink.

2. **Take only what turns into columns.** A grid is a whole number of 63 px cells. A
   panel sized to the last available pixel ends in a strip too narrow for a column:
   width taken off the gear side and spent on nothing, against the side whose special
   slots sit at its edge.

3. **Chrome cannot be measured during `Show`.** The nodes inside the panel are not laid
   out yet; their rects hold whatever the prefab left. Three attempts read three
   different nodes and got 600, 38 and 10 -- each looked like a node-selection bug and
   none was. Chrome is a remembered number (`StashMeasure.Chrome`, default 48), learned
   by `Build` off a properly laid-out screen and carried to the next `Show`.

4. **The panel map is taken mid-flight.** `offsetMax` and `sizeDelta` apply at once;
   `HorizontalLayoutGroup` does not move its children until the next layout rebuild. A
   report built in the same frame shows a 1240 px parent holding two 930 px children,
   one apparently overflowing into the stash. `SettleFrames` exists for this.

### The CHECK line

Every measurement block ends with the outcome measured directly off the screen:

```
CHECK: viewport 1202.0 px vs grid 1198.0 px -- fits, 4.0 px spare
CHECK: viewport 1188.0 px vs grid 1198.0 px -- OVERFLOW by 10.0 px
CHECK: viewport 1227.0 px vs grid 1135.0 px -- DEAD SPACE 92.0 px -- 1 unusable column(s)
```

Three fixes in a row were argued from panel arithmetic and three were wrong. This line
answers the question instead of reasoning toward it. **Read it first.**

### Order of operations

The client caches the stash template when it loads the profile. **Server first, then
game.** Restarting the server under a running game leaves the old grid in place and
looks exactly like a mod that does not work -- one `CHECK` line reading `grid 631.0 px`
ended a debug that had gone four rounds.

### Row compensation had the wrong input

`compensateRows` holds capacity by shortening the stash as it widens. It was handed the
deepest *currently* occupied row as a hard floor, computed **before** the repack ran, so
a 10x68 stash with something at row 64 planned as 19x64 -- 1216 cells against vanilla's
680. `StashRepack` leaves items that fit and moves only those that do not, so widening
pulls deep items up by itself. `ShallowestThatFits` now dry-runs the repack from the
compact size upward and takes the first size that holds everything. Edge of Darkness:
**10x68 -> 19x36, 684 cells.**

### Known broken: non-ultrawide resolutions

The server's column count is global, but the panel can only widen where there is slack.
At a 1920 logical canvas `LeftSide` is ~1206 px against a 1240 px reserve, so nothing
widens while the grid is still 19 wide:

```
screen 1920x1080 -- CHECK: viewport 632.0 px vs grid 1198.0 px -- OVERFLOW by 566.0 px
```

Self-healing on the next server start, because the probe rewrites the measurement for
the new resolution -- but broken in between. **Narrowed since:** 1.0.4 puts the panel
back and says why rather than half-widening it, and from 1.1.3 the game reports its
screen at every start, so a player whose width changed is re-planned then. The grid
still scrolls sideways until that next game start.

### The grid is global; the widening is one screen

**`SimpleStashPanel` is on six screens, and only the character screen gets widened.**
The stash is one item, its width lives in the template, so it is `columns` wide
*everywhere it is drawn*. The panel fix is per-screen. Nobody had looked at the other
five until the user asked, 2026-09-22.

Read off the patched assembly -- every type carrying a `SimpleStashPanel` field:

| Screen | Panel widened? |
| --- | --- |
| `EFT.UI.ItemsPanel` (`InventoryScreen`) -- the character screen | **yes** |
| `EFT.UI.TraderDealScreen` | **yes, from 1.1.0** |
| `EFT.UI.TransferItemsScreen` | **yes, from 1.0.3** |
| `EFT.UI.ScavengerInventoryScreen` | **yes, from 1.0.3** |
| `UI.Hideout.BaseHideoutAreaTransferItemsScreen<,>` | **yes, from 1.0.3** |
| `EFT.UI.PrestigeTransferItemsState` | no |
| `EFT.UI.Ragfair.AddOfferWindow` -- no stash panel, its own `GridView` | **yes, from 1.1.0** (`OfferWindowWiden`) |

The three 1.0.3 rows are `ScreenWiden`, not `StashWiden` -- see *The transfer screens*.
Everything below this table up to that section describes 1.0.2 and earlier.

To re-derive it, walk `MainModule.GetTypes()` and print every `FieldDefinition` whose
`FieldType.FullName` matches `SimpleStashPanel`. The instruction-operand sweep for the
same string adds only the compiler-generated closures of those same types.

`AfterStashShow` has **no screen filter** -- the postfix is on `SimpleStashPanel.Show`,
so it runs on all six. What stops it doing damage on the other five is `StashWiden`'s
own precondition: it needs a stretching sibling called `LeftSide` under the panel's
parent, which is the character screen's layout, and returns `cannot widen: no 'LeftSide'
beside the stash panel` otherwise. **That is a guard by accident, not by design.** It
holds because the name is specific, but a screen that happens to have a `LeftSide` would
be rearranged without anyone having decided it should be.

What the other five actually look like with a 19-wide grid is **not verified**. The panel
has a `ScrollRect`, so a horizontal scrollbar is likelier than a clip -- but whether that
ScrollRect permits horizontal scrolling is serialized prefab data, which is the whole
reason `StashMeasure` exists. Do not write down an answer read off the assembly here;
open a trader and look. The client log will carry the `cannot widen` line, which is the
cheap confirmation that the postfix fires there at all.

Worth doing one day, and the shape is known: the same two RectTransforms against whatever
each screen calls its left half. `StashWiden` already takes the panel and finds its
neighbour by name, so it wants a per-screen neighbour name rather than the constant
`LeftSideName`, plus a `CHECK` line per screen so the outcome is measured rather than
argued. **Not built.**

The items question that came with it has a cleaner answer: **nothing outside the stash
grid is touched on any screen.** The server iterates the five ids in `StashLadder.Rungs`
and no other template; `ProfileStore` only reads nodes whose `parentId` is the stash or
the sorting table, so a backpack's contents carry their own parent and are never read,
never counted and never moved.


## Uninstall is the weak point -- verified the hard way, 2026-09-21

Removing the mod by deleting its files **strands every item sitting in columns 10+**.
The documented path is: set `columns` to 10, start the server once so the repack runs,
*then* delete. Delete first and that step never happens.

This was not theoretical. The author uninstalled his own mod by deleting the folder and
left 2 items at columns 12-13 on a live profile.

Three facts that decide the design:

- **Nothing of ours runs after the files are gone.** No shutdown hook, no uninstall
  event. Whatever has to happen on removal happens *before* deletion or not at all.
- **The *server* does not heal it, but the *client* does.** `ProfileFixerService` handles
  circular parent references, orphaned insurance and dangling counters -- there is
  nothing for out-of-bounds grid positions, and items sat at x=12 across several server
  starts untouched. That was read as "nothing rescues them", which was wrong: the rescue
  is client-side, at the main menu, and on 2026-09-22 it was observed working. See
  the rescue section above.
- **Nothing is lost.** SPT has no out-of-bounds concept and never prunes, so the items
  are still in the profile at their old coordinates. Reinstalling brings them back;
  `repair-stash.ps1` packs them home without the mod.

"Never strand anything" is not reachable while capacity is held: a 19x36 grid's first
ten columns are 360 cells against 680 of content, so a stash over half full *must* use
the wide columns. Compacting leftward on every start would fix it and reshuffle a
layout the player arranged on purpose, every session -- worse than the problem.

So the target is **one action that cannot be done in the wrong order**: a generated
`UNINSTALL.ps1`, written into the mod folder on every server start so it always matches
the installed version, which sets columns to 10, packs every profile, verifies, and only
then deletes the mod's own files. **Not built yet.**

## Backups accumulate without limit

`ProfileStore` writes `<profile>.json.ultrawidestash-<utc>.bak` every time it relocates
an item, and never prunes. The unique timestamp is deliberate -- a fixed name means the
second run overwrites the copy taken before the first, destroying the only pristine
state -- but unbounded growth is a bug. **17 relocation events in one debugging session**,
each a full 380-730 KB profile copy.

Worth keeping: one `-original.bak` that is never overwritten, plus the two most recent.

**Built 2026-09-23 and folded into a re-release of 1.0.2** (11 files, 5.5 MB on the live
install by then), and at the user's request the backups **left the profiles folder** for
local AppData.
`BackupStore` owns all of it:

- **Where:** `%LOCALAPPDATA%\UltrawideStash\backups\<install>` (`~/.local/share/...` on
  Linux). `<install>` is the install's folder name plus a 10-hex hash of the full profile
  path, e.g. `SPT4.1.X-1a2b3c4d5e`, with a `where-from.txt` naming the profiles folder.
  One folder per install because **copied SPT folders share profile ids** -- a shared
  folder would let a copy find the other install's `-original.bak` and never take its
  own. No AppData (empty path) -> the profiles folder, pruned the same way.
- **What:** a profile's first backup becomes `<profile>.json.ultrawidestash-original.bak`,
  never overwritten; timestamped copies are pruned to `RecentKept` (2) after each new one.
- **Migration:** `BackupStore.TidyAll` runs on every start, from `StashWidener`, calling
  `Tidy` for every profile that has backups anywhere -- **including deleted profiles**,
  whose backups nothing else would ever look for. Profiles themselves are never touched. It moves `-original.bak` and `yyyyMMdd-HHmmss.bak` files out of the
  profiles folder (a same-named file already in the store wins, and the old one stays),
  renames the oldest timestamped copy to the original if there is none, then deletes all
  but the newest two. `repair-stash.ps1`'s `-repair-` copies are the player's and stay.
- **Tests must pass `backupDirectory`** to `ProfileStore.ApplyChanges`: the default is the
  real AppData, and a test run would litter it. `BackupRetentionTests` pins the rest.
- The uninstall note names the folder, because deleting the mod leaves it behind.

Not ours to cap: SPT's own `user/profiles/backups` (97 MB here) is bounded by
`maxBackups: 15` in `SPT_Data/configs/backup.json`.

## The mod was hiding a vanilla layout bug

At 3440x1440 the currency readout is anchored to the canvas top-right and vanilla parks
the stash panel in the right 680 px directly beneath it, so `SORT TABLE` is overlapped by
the rouble figure. Visible in the player's screenshots *before* anything was installed.

Widening pulls the panel ~550 px left, out from under the readout, and the header becomes
readable. Uninstalling brings the overlap back and looks like the mod broke something.
Not yet confirmed whether the cause is vanilla or one of UIScale.Reloaded, Tyfon.UIFixes,
MoxoPixel.MenuOverhaul or tarkin.hideoutuirevamp, all of which touch this screen.


## Working out of the box, 0.9.3

Before this, the first server start after an install had no measurement and produced a
vanilla stash. The player then had to launch the game, open the stash, quit and restart
the server before anything happened -- a first run indistinguishable from a broken mod,
and not something to ship to other people.

The probe was never needed to know the answer. The client's widening is deterministic,
and the canvas width follows from the screen resolution, which the server can read
without the game running: **Unity saves it to
`HKCU\Software\Battlestate Games\EscapeFromTarkov`** as `Screenmanager Resolution
Width_h<hash>` / `Height_h<hash>`. Value names are found by prefix, since the hash is
not something to hard-code. See `SavedScreen` (`ScreenProbe` until 1.1.4).

So the server now predicts what the client will do, in `StashFit.WidenedColumns`. The
layout, measured off a live client, is:

```
12 | LeftSide | 10 | Stash Panel 680 | 12        (sums to the canvas width)
```

so `LeftSide = canvas - 714` -- 1866 at canvas 2580, 1206 at 1920, both confirmed in
the logs. Narrow it to the 1240 reserve, keep 24 px of the slack as clearance, give the
rest to the panel, then take off 48 px of chrome and 4 px of scroll slack.

**The constants are duplicated from the probe and have to move together.** The halves
are separate assemblies on different frameworks, so they cannot share them. A drift is
self-correcting rather than fatal -- a real measurement supersedes the prediction -- but
`WidenedColumnsTests` pins the measured 3440x1440 case at 19 so drift fails a test
rather than shipping.

Two things follow:

- `ConservativeColumns` was now only history (deleted after 1.1.4). It assumed the panel was pinned and granted
  every pixel past 16:9, answering **20** on a 2580 canvas -- one more column than the
  widened panel can show, which is a horizontal scrollbar.
- A measurement whose `screen` does not match the detected resolution is **discarded**.
  It describes a panel that no longer exists, and if the old monitor was wider it would
  overflow the new one.

Non-Windows, a dedicated server, or an account that has never run EFT all fall back to
the declared size in the config, which is 1920x1080 and yields vanilla -- the safe answer
when the screen is genuinely unknown.


## Never in raid (in 1.0.0 as re-released)

Built as 0.9.4, then folded into 1.0.0 rather than shipped separately -- see the 1.0.0
entry under *Where this was left off*.

Reported 2026-09-22: the widening showed up in raid and broke **Loot In Vicinity**
(Softwyx, `Softwyx-LootInVicinity.dll`, 3.0.0), whose Nearby Items column is the
right-hand panel of the in-raid inventory.

Read out of its decompiled source (ilspycmd), not guessed: it builds a fake stash with a
fixed `10 x 12`, horizontally non-stretching `VicinityStashGrid` and shows it with
`simpleStashPanel.Show(stash, ..., inRaid: true, ...)`. **The server's template edit plays
no part** -- its grid never reads a stash template. The client plugin was the whole cause:

- The postfix on `SimpleStashPanel.Show` widened on *every* call. Vanilla also calls it
  with `inRaid: true` for a looted crate, so this was never LIV-specific.
- The inventory screen is built once and kept. A panel widened at the hideout stash is
  the same RectTransforms that come up on Tab in raid, crate or no crate.
- The report could run on a raid screen and write its grid into
  `ultrawidestash.measured.json` as though it were the stash.

The fix uses the game's own flag rather than guessing from the grid:

- `SimpleStashPanel.Show` and `ItemsPanel.Show` both take `bool inRaid`. `GameTypes`
  finds it **by name and type**, and an argument that cannot be read counts as in raid.
  `SimpleStashPanel`'s is required (the probe turns off without it); `ItemsPanel`'s is
  optional and only covers the no-crate case.
- In raid: no widening, no measurement, and `StashWiden.Restore()` puts `LeftSide.offsetMax`
  and `Stash Panel.sizeDelta` back to the values `Remember` captured before the first
  widening. Remembered once per widening, never over the top of a widened panel -- a
  resolution change can widen twice, and recording then would lose vanilla.
- Back in the menu the next stash open widens again: `Apply` finds the slack back.

### What the first raid showed

Ran once, 2026-09-22, on the live install with LIV loaded. The log has the widening at
the hideout stash (`'LeftSide' 1866.0 -> 1272.0 px, stash panel 680.0 -> 1250.0 px`),
then `in raid: inventory screen put back to vanilla, stash panel 680.0 px` on the first
Tab in raid, and no `widened:` line after it. **The restore fires.**

The user still read the Nearby Items screenshot as affected. Measured off it: panel
~905 screen px = 680 canvas px at scale 1.333, grid 10 x 84 = 841 px. Both vanilla. What
does look odd is the empty band under the grid, and that is LIV's own `10 x 12` grid
stopping short of the panel's height -- it grows downward only as items are added. The
user was asked which part looked wrong and offered an A/B (`WidenStashPanel = false`,
same panel, compare). **Open until they answer**; do not write another fix without it.

LIV 3.0.0 also fails two of its own patches at startup on 4.1.6
(`VicinityItemUiQuickFindPatch`, `VicinityItemUiListedQuickFindPatch`: `IL Compile Error`,
`OperationResult` vs `OperationResult<IItemOperationResult>` on
`ItemUiContext.QuickFindAppropriatePlace`). Nothing to do with this mod, but it is the
first thing to suspect for quick-move trouble from that panel.


## The transfer screens (1.0.3)

Asked for 2026-09-24 off a screenshot of the scav loot transfer: a 19-wide grid in the
vanilla 680 px panel, with a horizontal scrollbar, and the explicit instruction to mind
the Next / Back / Sell All buttons. Mail and the hideout area transfer followed.

### Why each screen was vanilla

- **Scav loot transfer.** `ScavengerInventoryScreen.Show` calls
  `_itemsPanel.Show(..., inRaid: true, ...)`, and `ItemsPanel.Show` hands that to
  `SimpleStashPanel.Show`. The in-raid guard read it as a crate. The screen only ever
  appears back in the menu after a raid. It shares no objects with the character screen:
  it has its own `ItemsPanel`, with its own `LeftSide`.
- **Mail.** `TransferItemsScreen.Show` passes `inRaid: false`, so the old path ran and
  `StashWiden.Apply` said `cannot widen: no 'LeftSide'`.
- **Hideout area transfer.** Also `inRaid: false`, also no `LeftSide`.

### The measurement leak it exposed

`Report` ran on **every** non-raid stash panel and wrote the first one it met at a
resolution into `ultrawidestash.measured.json`. Open mail (or a trader) before the
character screen in a session and the server was handed a 680 px panel -- 10 columns.
`ScreenWiden.Identify` now routes by screen: the three transfer screens go to
`ScreenWiden`, traders / prestige / the in-raid transit screen do nothing at all, and
only the character screen (or an unrecognised screen, as before) measures.

### How it works

These screens sit in a 16:9 frame in the middle of the canvas with ~330 px empty either
side at 3440x1440, and their button positions are prefab data. So there is no recipe;
`ScreenWiden.Arrange` maps the live screen and `ScreenLayout.Plan` grows into free space:

- **Obstacles** are found by walking the screen root: a node that holds the panel or
  already overlaps it is recursed into (a frame or background); a node that overlaps
  nothing and draws something (`UnityEngine.UI.Graphic` in its subtree, checked by type
  name -- the probe does not reference UnityEngine.UI) is an obstacle whole.
- **Grow right first**, to the canvas edge less 12 px, then left, snapped to whole
  columns (`chrome + ScrollSlack` on top of the grid).
- **The nearest obstacle on the left may slide left**, keeping its size, into its own
  margin -- only if it is a plain sibling on the panel's ancestor chain, not a button,
  not layout-driven, and the slide puts no already-overlapping obstacle (Next over the
  containers column) over an inner graphic it was clear of.
- **Buttons are never moved or covered.** A button whose top is within 96 px of the
  panel's bottom is cleared by raising the panel's bottom edge (`offsetMin.y`); anything
  taller blocks. `NoButtonPositionEverEndsUnderThePanel` sweeps it.
- Every open restores vanilla first, then plans, so it is idempotent. Offsets are
  applied through `offsetMin`/`offsetMax` (anchor-agnostic) and the result is measured
  back; a mismatch over 2 px restores vanilla.
- Planned once at `Show` (after `Canvas.ForceUpdateCanvases`) so the first frame is wide,
  again after 3 frames with the grid's measured chrome, then a CHECK; one overflow gets
  one corrective re-plan.
- **Hideout only:** a tab change swaps the area grid (`UpdateAreaStashView` destroys and
  recreates the `ContainedGridsView` under `_parent`) without re-showing the stash, and
  the filter window (`_handoverItemsWindow`) opens beside it. While the screen is open a
  signature of both is taken every 15 frames and a change re-plans. Tabs are re-parented
  on that screen, so obstacles keep direct `RectTransform` refs, not paths.
- Config `WidenTransferScreens` (default true) turns all of it off.

### Verified, and not

- **Mail: verified in game 2026-09-24** on 3440x1440: `684 -> 1250 px (19 columns),
  bottom edge up 57 px to clear the buttons`, `CHECK ... fits, 4.0 px spare`,
  `buttons clear of the panel: AcceptButton, ReceiveAllButton`. ReceiveAllButton sits at
  x -150..150 (canvas centred on 0), top -349, just under the panel's bottom-left.
  `Left Person` (the transfer grid) was marked may-slide and did not need to.
- **Scav loot transfer and hideout area transfer: not yet run in game** at release. The
  tests use scav geometry read off the user's screenshot (LeftSide slides ~252 px, bottom
  up ~38 px for Next); the real block is `===== scav loot transfer: stash panel =====`.
- The screen's dark 16:9 backdrop is not widened, so on the scav screen the panels can
  extend past it. Cosmetic; not changed.

### Traps from this one

- **Folding the scroll slack into "columns shown now" called the vanilla 680 px panel 9
  columns**, so a 10-wide grid would have been "widened". Caught by
  `APanelThatAlreadyShowsTheGridIsLeftAlone` before it shipped. Slack applies to the
  grown size only; the vanilla panel is 632 px of viewport round a 631 px grid.
- **A `sed 's/ -- / — /g'` over README.md** to match its dash style also rewrote two
  quoted log lines. Edit the new text, not the file.


## 32:9, the grid cap, and saying why (1.0.4)

Prompted by Forge issue #1 (sp-mod.com/mod/3053/ultrawide-stash/issues/1), 2026-09-28:
a 5120x1440 player whose panel never widened, whose probe measured 10 columns, and
whose forced `columns` (with `ignoreMeasurement`) gave a wide grid in a 10-column panel
with a sideways scrollbar. No logs came with it.

### 32:9 works -- verified by faking the canvas

Read off the patched assembly first: `UICanvasScalerController` has no aspect cap
(`_scaleFactor = min(w/1920, h/1080)`, applied by `Utils.SetCanvasRestriction`, which
only sets `ConstantPixelSize` and the factor), and EFT lists 32:9 in
`EFTAspectHelper._landscapeAspectRatios`. So a 5120x1440 game gets a 3840 canvas.

Then run on the 3440x1440 box with a throwaway BepInEx plugin (kept in the session
scratchpad, never shipped):

- **A 32:9 window does not work.** `Screen.SetResolution(3440, 967, Windowed)` held for
  about a second and EFT put it back to 3424x1361 -- the work area minus borders --
  every time, six attempts in a row. EFT's windowed resolution list
  (`EFTDisplayHelper.SelectWindowModeResolutions`) is built from the display's own modes.
- **Faking the scale does.** Set the public static `EFT.UI.UICanvasScalerController._scaleFactor`
  to `Screen.width / 3840` and invoke its `ResolutionChangedHandler()`: every registered
  CanvasScaler takes it and `OnResolutionChanged` fires. The canvas is 3840 x 1607 --
  taller than a real 32:9's 1080, which does not matter to the horizontal layout.

Result, from the BepInEx log: `'LeftSide' 3126.0 -> 1272.0 px, stash panel 680.0 ->
2510.0 px`, 39 columns -- exactly `StashFit.WidenedColumnsForScreen(5120, 1440)`. **The
reported case is not a 32:9 layout bug.** The likeliest cause is EFT itself running at a
16:9 resolution on that monitor, which the new server diagnosis names; unconfirmed until
the reporter sends a log.

**Hazard of that test method:** the probe measures with
`Screen.width x Screen.height`, which a faked canvas does not change. So it writes a
39-column (or 10-column) measurement stamped with the real screen size, and the server
trusts it -- a restart would widen (or narrow and repack) real profiles. Back up
`ultrawidestash.measured.json` before a faked run and put it back (or let one open at
the real canvas rewrite it) before the server starts again. The probe also logs and
reports once per screen size, so a harness has to call `StashMeasure.Forget()` and
clear `_widenSaid` for a fake to be logged at all.

### The panel stops at the grid

Seen in the same session at a 3424x1361 window (canvas 2717): room for 21 columns,
grid 19, and the panel took all 21 -- `DEAD SPACE 130.0 px`. It happens whenever the
grid is narrower than the room: a resolution change before the server restarts, or
`columns` set below what fits.

`StashPlan` (pure, linked into the tests) now plans the widening:

- **`Potential`** -- columns the fully widened panel could show. This is what the
  measurement file carries, so the server still grows into the room at its next start.
  Writing the panel's *actual* width would have pinned the server at the grid's width
  for ever.
- **`Columns`** -- what the panel is widened to: the grid's width when narrower. The
  grid width comes off the stash item `SimpleStashPanel.Show` is handed
  (`GameTypes.FirstGridWidth`, as the transfer screens already did), or off the GridView
  in the Update-time fallback.
- **Always from vanilla.** `StashWiden.Apply` recovers the untouched widths (remembered
  offsets, or the current ones before any widening) and applies the plan as offsets from
  them. It used to plan from the current state, so a resolution change widened on top of
  a widening. A plan with nothing to widen on a panel this mod had widened puts it back.
- `StashPlanTests.ThePotentialIsWhatTheServerPredicts` holds the plan to
  `StashFit.WidenedColumns` across eleven canvases -- the duplicated constants now fail a
  test when they drift, instead of only the 3440 case.

Verified in game 2026-09-28 with the faked canvas: 2580 -> 19 columns, `fits, 4.0 px
spare` (unchanged); 1920 -> put back to 680 px, `nothing to widen: ... 1206 px wide and
keeps 1240 px ...`, horizontal scrollbar, measurement `canWiden: false`; back to 2580 ->
widened again. 3840 with the 19-wide grid, faked before the first open:
`'LeftSide' 3126.0 -> 2532.0 px, stash panel 680.0 -> 1250.0 px ... the panel shows 19
columns, the width of the grid. There is room for 39`, and the measurement said 39.

**End to end at 32:9, same night**, on profile HUH only: SCOOP and PITTEST were parked
outside `user/profiles` so the server never loaded them (all three share the Edge of
Darkness template, and the width is per template, never per profile), profiles backed
up, `compensateRows: false` so the stash only grew (39x68, nothing relocated), the
39-column measurement restored. Server: `5 stash template(s) at 39 columns (2458px),
rows kept`. Client at the faked 3840 canvas: grid `39x68`, panel `680.0 -> 2510.0 px`,
`CHECK: viewport 2462.0 px vs grid 2458.0 px -- fits, 4.0 px spare`, out-of-bounds none;
the screenshot fills to the right edge. Back at 2580 the 39 grid scrolled sideways, as it
should. Everything restored afterwards and hash-checked against the backup.
**This is a simulation on a 3440x1440 display, not a 32:9 monitor.** What it cannot
cover: the server reading 5120x1440 from the registry (`SavedScreen`) on a real first
start, and anything about a real 32:9 display the faked canvas scale does not reproduce
(the canvas was also 1607 tall, not 1080). It still needs a run on a physical monitor,
and every release note has to say so. **Superseded 2026-09-29:** a player ran 1.0.5 on
a physical 5120x1440 monitor (see the end of *It only ever worked under
UIScale.Reloaded*), and the user asked for the caveat to be replaced.
That run also showed the overflow message's advice ("set columns to auto") was wrong
when columns already was auto and the grid was merely sized for a wider screen; it now
names both causes.

### The server says why

The measurement file gains `canWiden` (bool) and, when false, `whyNot` -- the plan's
reason, or `WidenStashPanel is false`. `Measurement.Diagnosis()` turns it into one
server-log warning after the `Width:` line, and adds the EFT-resolution advice when the
canvas is 1920 or narrower. Older files lack both fields and produce nothing. The old
"No change was made, and on a 16:9 screen that is the correct default" info line is
skipped when the diagnosis fires. The server's reading of the new fields is unit-tested
only; exercising it live means a server start that would narrow the real stash to 10.

### SVM, for the record

Asked in the same issue. SVM (svm-csharp, GhostFenixx) sets `CellsV` on all five stash
templates to absolute values from its config, in an `IOnLoad` at
`OnLoadOrder.Preload + 5` (100,005) -- long before this mod's `PostLoad`. So SVM's rows
are the baseline: capacity is held at SVM's, and the uninstall path returns to SVM's
rows. Nothing to change.


## It only ever worked under UIScale.Reloaded (1.0.5)

**Read this before trusting anything above that says "verified in game".** Every live
run from 0.9.x to 1.0.4 was on an install with **UIScale.Reloaded** (vonbraunz,
`com.vonbraunz.uiscale.reloaded`) loaded at its defaults. Its `InventoryStretchPatch`
postfixes the 10-argument `InventoryScreen.Show` and, three frames later from a
coroutine, stretches the inventory screen to the canvas: root anchors 0..1 with zero
offsets; `LeftSide` (under Items Panel) anchors 0..1, offsets (12, 130) / (-702, -48);
`Stash Panel` anchors (1,0)-(1,1), offsets (-692, 132) / (-12, -75). That is the layout
the measured "12 | LeftSide | 10 | Stash Panel 680 | 12" came from, and so the server's
`ScreenFurniturePixels = 714`. At Scale Percent 100 its canvas-scaler patch changes
nothing, so the canvas widths recorded above are still the game's own.

**Vanilla EFT is different.** Read off a clean 5120x1440 install (AsianMuppet, 6 plugins:
Configuration Manager, this probe, SPT's four) sent with Forge issue #2, 2026-09-29:

```
[7] Items Panel | 1920.0x1080.0 | ax 0.00-1.00 STRETCH | ItemsPanel
[8] InventoryScreen | 1920.0x1080.0 | ax 0.50-0.50 fixed | InventoryScreen,CanvasGroup,Canvas,GraphicRaycaster
LeftSide | x 11.6 to 1224.9 | w 1213.3 | ax 0.48-0.79 STRETCH
Stash Panel | x 1228.0 to 1908.0 | w 680.0 | ax 1.00-1.00 fixed
```

The inventory screen is a fixed 1920 px frame centred in the canvas at every aspect,
so there is no slack in it at all, and 1.0.4 said `nothing to widen`. Issue #2 had the
same from 5120x1440 (Zek), 3440x1440 and 2560x1080 (fbc7), and GuyNumber7 at 3440x1440.
**It worked for nobody but the developer.** Found by grepping the live install's plugins
for the UTF-16 strings `LeftSide` / `Items Panel` / `Stash Panel`: UIScale.Reloaded,
MoxoPixel.MenuOverhaul (only copies Overall-tab prefabs), Tyfon.UIFixes (only adds
`DrawMultiSelect` to Items Panel), Trenchfoot-BeltSlot and spt-singleplayer. Decompiling
the first showed the stretch.

It did damage on the way. The server's first-start prediction (19 or 39) assumed the
stretched layout, so the grid widened and `compensateRows` repacked deep items into the
wide columns; the probe then measured 10, and the next start narrowed and repacked again
-- GuyNumber7's log: `Moved 202 back inside ... 280 item(s) relocated`. Nothing lost, but
players' layouts were reshuffled twice. And 1.0.4's new diagnosis made it worse: it read
the canvas width off `GetComponentInParent<Canvas>()`, which is the InventoryScreen's
nested 1920 canvas, so it told 21:9 and 32:9 players they were running a 16:9 resolution.

### The fix

- **The probe stretches the frame itself** (`StashWiden.Stretch`) when the screen's
  root (the ancestor carrying the `InventoryScreen` component) is narrower than what
  holds it, and the stash panel is anchored right. Horizontal only: root x anchors 0..1,
  x offsets 0; LeftSide x anchors 0..1, `StashPlan.StretchedLeftMargin` (12) and
  `StretchedLeftSideRightOffset(680, 12)` (-702). Vertical is left as the game (or
  another mod) set it. The numbers are UIScale's, so every install gets the layout the
  arithmetic and the server's 714 were calibrated on; `StashPlanTests` ties them.
- **Every open puts back, then plans.** `StashWiden` now remembers the root's x state,
  LeftSide's four vectors and the panel's size the first time it touches them, restores
  them at the start of every `Apply`, then stretches and widens. In raid, `Restore` puts
  all of it back, the stretch included.
- **A 30-frame watch** after each widening (`StashWiden.Watch`, from the plugin's
  `Update`): if something rewrites LeftSide or the panel -- UIScale's coroutine can land
  after the stash panel is shown -- the rewritten transform is adopted as the new
  baseline and the widening applied again, at most three times per open.
- **The report and the measurement read `canvas.rootCanvas`**, so `canvasWidth` is the
  real canvas and the 16:9 advice only fires on a 16:9 screen.
- **The server ignores measurements from probes before 1.0.5**
  (`Measurement.PredatesTheStretch`, `FirstTrustedProbe`): on every non-UIScale install
  they say 10. The prediction is used until 1.0.5 measures.

Verified in game 2026-09-29 on the dev install at 3440x1440, **with UIScale.Reloaded
switched off** (`Enabled = false`): `stretched: the inventory screen was a 1920.0 px
frame in a 2580.0 px canvas`, then `'LeftSide' 1866.0 -> 1272.0 px, stash panel 680.0 ->
1250.0 px`, 19 columns, `CHECK ... fits, 4.0 px spare`; in raid `inventory screen put
back as it was, stash panel 680.0 px`. And with UIScale back on: no stretch line, the
same widening, fits, no rewrite needed on either of two opens. 240 logic tests.

**Test with UIScale off from now on**, or on a second install without it. The config
switch is `[General] Enabled` in `BepInEx/config/com.vonbraunz.uiscale.reloaded.cfg`.

### A physical 32:9 monitor, and the reserve the server now reads

Same day, a player's 1.0.5 run on a real 5120x1440 monitor, forwarded as screenshots
(no log). The stretch worked -- the inventory filled the width. But the stash panel sat
well right of the containers column and a 39-wide grid scrolled sideways. The panel
measured off the screenshot was ~912 of 2000 display px at 2.56 screen px each, /1.333,
so 1754 canvas px. That is exactly `WidenedColumns` with `GearPanelReserve` 1000 (27
columns + 52 chrome + 1), against the default's 39. The same player's 1.0.4 log had said
"keeps 2000 px", left over from trying settings. Set back to 620, it filled the screen.

The server had predicted 39 from the resolution, not knowing the reserve; the probe then
drew 27, so the first start scrolled and the next would have narrowed and repacked. So
the server now reads the probe's own config (`ClientSettings`, from
`<SPT>/BepInEx/config/com.mybutthasarash.ultrawidestash.cfg`, four levels up from the
mod folder; the defaults when there is no file, as on a dedicated server). It predicts
with that reserve (`StashFit.WidenedColumns(canvas, reserve)`, raised to 520 like the
probe), predicts vanilla when `WidenStashPanel` is false, and warns when either is off
default (`StashWidener.ClientSettingsWarning`), naming the columns it costs. A
measurement still wins, since it is what the probe actually drew. `ClientSettingsTests`
pins the tester's 27, and `StashPlanTests` holds plan and prediction together at six
reserves. 265 logic tests.

Still not run: a physical 21:9 other than 3440x1440, a clean install, and in a live log
both the server's ignore-old-measurement line and its reserve warning.


## Traders and the flea add-offer window (1.1.0)

Asked for 2026-09-30 off a screenshot of Prapor's screen: a 19-wide grid in the 684 px
panel with a horizontal scrollbar. Then, once that worked, the flea market's add-offer
window cutting the stash off. Built over six game runs in one evening; each finding
below came off a log block, not a guess.

### The trader screen's real shape

Read off the live dump (`trader screen, as laid out`, 3440x1440, canvas 2580, centred on
0). Every child of `TraderDealScreen` is laid out by hand -- no layout groups at this
level:

```
Left Person   x -1282..-640   ax 0.00   the trader's goods (showcase)
TradeControll x  -253..253    ax 0.50   tabs (Buy/Sell), Deal button, border
Barter Scheme Panel x -253..253, y -465..231   ax 0.50   a SIBLING of TradeControll
Right Person  x   598..1282   ax 1.00   the stash panel's cap, 684 px
  SimpleStashPanel / Mask x 598..1272 (674)   / Filter Panel x 562..1282
```

So the trader screen already fills the canvas (it is not a 16:9 frame like the transfer
screens, and UIScale.Reloaded has no code for it), the stash is pinned to the right edge,
and the room is the ~310 px either side of the centred deal column. Routing it through
`ScreenWiden`/`ScreenLayout.Plan` (new `StashScreen.Trader`) needed three changes to the
planner, each from a failed run:

- **Riders.** The buy panel is a separate sibling stacked exactly over `TradeControll`,
  and reads as a button (so not `Movable`). The first build slid `TradeControll` and
  treated the buy panel as a wall behind it: "no room on the left", 11 columns. Now any
  `CanRide` obstacle inside the nearest's box (2 px tolerance) slides with it, and is
  excluded from `behind` and `NewlyCovered`.
- **Left overhang.** The filter strip (`Filter Panel`) hangs 36-38 px left of the cap.
  `ScreenLayout.Plan` takes `leftOverhang` and keeps it clear like the panel itself.
  `LeftOverhang` walks the cap with **`activeSelf` and `enabled`**, not
  `activeInHierarchy`: the early layout (below) runs while the stash panel is hidden, and
  an active-only walk found no strip there and found it at the stash's Show -- a 38 px
  jiggle on every trader's first load. The widest seen per screen kind is kept.
- **Chrome against the mask.** The grid chain's first pinned node on this screen is a
  ~1206 px holder sized to the grid, so `chain.Chrome` came out 259 px instead of the 10
  px scrollbar. `SteadyChrome` = cap width - the panel's first `Mask` (BFS, >= 200 px)
  width; it needs no grid, so the plan at `Show` equals the plan three frames later. When
  they differed (48 guessed, 10 measured) every open sized the panel twice and the deal
  column jumped 38 px per trader click. `Check` reads the viewport off the same mask.

### Laid out before the first frame, and held there

- **A postfix on `TraderDealScreen.Show`** (7 params) runs `ScreenWiden.Begin` at once,
  with the stash's width from `stashController.Inventory.Stash` (`Inventory` read as a
  property or field by plain reflection -- `AccessTools` logs a warning on every miss).
  On a first visit the stash panel is only shown after the assortment loads, so widening
  from `SimpleStashPanel.Show` alone let the player watch it happen. The stash's own Show
  re-plans in the same frame. A trader that never shows its grid times out silently.
- **Something resets `Right Person`** to its own width when the trader screen is shown
  again (coming back from the character screen), leaving `TradeControll` slid. Not UI
  Fixes (decompiled), not `SimpleStashPanel`; most likely the screen's open animation --
  **unconfirmed**. It also explains the cap reading 642 px at `TraderDealScreen.Show` and
  684 later. `ScreenWiden.Guard`, from the plugin's `LateUpdate` (after animations, before
  the frame is drawn), compares each applied rect's offsets with what was set and
  re-arranges at once; it logs `something else moved 'Right Person'` once per open and
  gives up after 120 re-layouts per open. On the live install that line appears on every
  return to a trader -- expected, not a fault.
- **The retry boost was the black strip.** Phase 1's CHECK saw the reset panel overflow
  by ~524 px and added it to the chrome; the plan fell back to 12 "columns" of that,
  1296 px, leaving an 84 px dead strip beside a 19-wide grid (the `88.0 px spare` CHECK
  lines). The retry now re-plans without a boost when the cap is not at its planned width.
- **Buy / Sell** swaps `_barterSchemePanel` for `_tradingTable` without re-showing the
  stash; the phase-2 watch signs both by visibility and size only (not children -- they
  are rebuilt on every item clicked).
- `re-plan moved things on screen: ...` is logged whenever a re-plan leaves the panel or
  anything slid somewhere else than it was while showing -- the tool that found the
  first-load jiggle. Silence there means no visible movement from this code.

### The add-offer window

`EFT.UI.Ragfair.AddOfferWindow` (`Window<DialogWindowContext>`) draws the stash in its
own `_gridView`, a plain `GridView` -- no `SimpleStashPanel`, so the probe never fired
there. Read off a one-off diagnostic dump (since removed):

```
Inner 1200 px, ax 0.5, VerticalLayoutGroup -- the WindowTransform, draggable
  Contents       HorizontalLayoutGroup
    Left Part    676   VerticalLayoutGroup
      StashPart  676   LayoutElement      <- the width that matters
        Possessions Grid > Scroll Area (Mask) 632 = 676 - 44 > GridView 1198
    Right Part   524
```

Everything inside `Inner` is layout-driven, so moving rects would be undone.
`OfferWindowWiden.Apply` (postfix on the 7-arg `Show`; the stash is `lootItems[0]`) finds
the mask and the first `LayoutElement` above it **by structure**, records vanilla per
window instance, restores it, then raises the element's `preferredWidth`/`minWidth` by
`cols*63+1+4+chrome - 676` (capped to canvas - 24) and widens `Inner` about its pivot.
The layout does the rest. It then calls the game's own `CorrectPosition` (on
`UIInputNode`, optional `MarginsRect`), which `Show` had run at the old width -- the
window's position is saved in PlayerPrefs (`AddOfferWindowPosition`) and a dragged one
was seen clamped to the edge (`x -480..1290`). A CHECK line 5 frames later.

**Hitch:** the first build ran `Canvas.ForceUpdateCanvases()` before `CorrectPosition`
(a full-UI layout pass) plus the 50-line dump; the user felt a hitch on opening. Both are
gone: `Inner` is not layout-driven, so its rect has the new width immediately. **Whether
that cured the hitch was not confirmed before release.** `ScreenWiden.Arrange` still
forces a canvas update on every arrange, including each Guard re-layout.

### Verified, and not

- **3440x1440, in game, 2026-09-30:** trader -- 19 columns, `fits, 4.0 px spare`, steady
  on first loads, trader clicks, Buy / Sell and returning from the character screen;
  mail re-checked with the shared code (684 -> 1250, fits). Add offer -- 1200 -> 1770,
  19 columns, fits, reopen stays 1770, dragged window kept on screen.
- **5120x1440: run by a player, and the trader assumption was wrong** -- see *The trader
  screen at 32:9 (Forge issue #3)* below. The add-offer window was fine there:
  `1200 -> 3030 px ... (39 columns)`, `fits, 4.0 px spare`.
- Scav and hideout transfers now use `SteadyChrome` too; neither has been re-run.

### Traps from this one

- **`ilspycmd` is at `~/.dotnet/tools/ilspycmd`** and the patched assembly survives in an
  older session scratchpad (`.../45187b93-.../scratchpad/asm/Assembly-CSharp.dll`,
  16,233,472 bytes). `-t <type>` for one type; `-p -o` on a plugin DLL to read another
  mod's patches (how UI Fixes was cleared).
- **A Bash heredoc with C# in it can fail to parse** (an unmatched-quote error at EOF)
  even with a quoted delimiter. Write the edit script to a file and run it.
- **Do not copy the probe DLL while EFT is running** -- check `tasklist` first.

## The trader screen at 32:9 (Forge issue #3)

sp-mod.com/mod/3053/ultrawide-stash/issues/3, 2026-10-01: Островський, physical
5120x1440, 1.1.0, UI Fixes and MoxoPixel-MenuOverhaul loaded, no UIScale. The log came
as a PrivateBin paste on codepaste.sp-mod.com -- WebFetch sees an empty page; fetch
`?<id>` with `X-Requested-With: JSONHttpRequest` and decrypt locally (base58 key from
the fragment, PBKDF2-SHA256, AES-256-GCM with the JSON-encoded `adata` as AAD, raw
inflate). Imgur albums are blocked to WebFetch; curl the album page for `i.imgur.com`
links.

**At 32:9 the trader screen is a 1920 px frame**, centred in the 3840 canvas
(`Overlay Layer` x -960..960, `Left Person` -952..-310, `Right Person` 310..952). At
21:9 it spans the canvas (-1282..1282). What caps it was not found: the unpatched
assembly has no aspect type, and the patched one is not on the development box any more.
`TheTraderScreenAt32By9GetsAllThirtyNineColumns` had assumed the 21:9 shape, so it
passed while the game gave **11 of 39 columns** and a sideways scrollbar. That is the
`MaxColumns = 40` trap again: a test fed the shape of the box it was written on.

Two faults, both fixed on `main` after 1.1.0 (not yet released; 277 logic tests):

- **`ScreenWiden.StretchScreen`** -- trader only. When the screen is narrower than the
  root canvas and the stash panel is its direct child pinned right, its offsets are
  pushed out to the canvas edges (anchor-agnostic, horizontal only). It is remembered, so
  `Restore` undoes it, held by `Guard`, and undone again when the plan widens nothing.
  The showcase rides to the left edge and the stash to the right: the 21:9 shape, which
  `ScreenLayout.Plan` turns into 39 columns. Nothing clips past the frame -- the
  reporter's screenshot shows the stash drawn to the monitor's edge.
- **The corrective retry boosted on a room-limited overflow.** Phase 1's CHECK overflow
  (878 px, because the plan *chose* 25 columns) was added to the chrome, giving 889 px
  of "chrome". `Begin` plans with the steady 10 and phase 0 with the boosted 889, so
  every open flipped `Right Person` between 1897 and 1900 (`re-plan moved things on
  screen`, in pairs). The retry now boosts by `ScreenLayout.ShortOfPlan` -- how far the
  viewport falls short of the columns the plan made room for -- and not at all when it
  does not.

**Not run in game.** The owed check is a 32:9 trader log showing `stretched: the trader
screen was a 1920 px frame in a 3840 px canvas`, `room for 39`, `CHECK ... fits`, and no
`re-plan moved` pairs on later opens.

## The scav loot transfer, first live run (after 1.1.1)

2026-10-02, 3440x1440, 1.1.1: after a scav raid the stash was not wide. The block said
`plan: room for 15 of 19 columns: '...Containers Panel' has only 0 px to move into`,
`widened: 680 -> 998 px (15 columns)`, `CHECK ... OVERFLOW by 248.0 px`. The real screen
is not the screenshot shape the 1.0.3 tests used (one `LeftSide` 10 px from the stash):

```
Items Panel/Left Panel        x -937..-313   may slide   the scav's gear
Items Panel/Containers Panel  x -309..261    may slide   4 px right of it
Stash Panel                   x  268..948                7 px right of that
ButtonsPanel                  x -125..125, y -490..-364  Next / Back; NOT a button
SellAllButton                 x  125..375, y -490..-434  button
Left Glow                     x -960..-315, y 152..540   may slide, over the gear column
```

Two faults, both fixed and released in 1.1.2:

- **One neighbour only.** The containers column has no margin of its own; the room is
  ~350 px left of the gear column. `ScreenLayout.Plan` now tries **trains**, shortest
  first: the nearest alone (all the trader and mail screens use), then it plus the
  movable panel that stopped it, up to 4. All slide by one shift, keeping the game's
  spacing. Riders are `CanRide` obstacles inside **or mostly over** (more than half their
  area) any member -- that is what carries `Left Glow`. `LayoutPlan.Pushed` lists the
  extra members; `ScreenWiden` slides them and logs `pushing '...'`.
- **`ButtonsPanel` was a wall.** `IsButton` looks at the node only, and this bar holds
  the buttons. `Low` no longer needs `IsButton`: anything whose top is within `MaxLift`
  of the panel's bottom is cleared by lifting the bottom edge. For this screen: 46 px.

Expected next block: `room for all 19 columns`, `'Containers Panel' slid 257 px left,
pushing 'Left Panel' with 'Left Glow'`, `bottom edge up 46 px`, `CHECK ... fits`. If it
says `would put 'ButtonsPanel' over something in it`, a slot at the bottom right of the
containers column would land under Next -- the refusal is by design.

**Second run, same day: 16 columns.** The train worked but slid only 68 px. Two fixes:
`why` named a shorter train that failed inside the *successful* iteration ("has only 0
px" while the column slid); it now reports why the longest train failed in the column
count above. And `InnerBoxes` returns every Graphic, invisible lines and masked scroll
content included. A full-height line at the containers column's right edge (~x 255, seen
in the screenshot) would meet the bottom of ButtonsPanel's box after ~130 px. That is the
suspected cause, **not confirmed**. `ScreenLayout.Piece` now clips each piece to its
panel and skips slivers (< 16 px wide or < 4 px tall). A refusal names the piece:
`would put 'ButtonsPanel' over '<path>' (x .., y ..) in it`.

## Per-player width, for Fika (1.1.3)

Forge issue #4 (FlachkopfLarry, 1.1.1, Fika, no logs): a 21:9 host's 16:9 friends got
the host's width and a sideways scrollbar. Up to 1.1.2 the width was `cellsH` on the five
shared stash templates, chosen from the host's own screen; a friend's probe wrote its
measurement into the server folder on the friend's PC, which nobody read.

- **Probe -> server, per session** (`ServerLink`, SPT's `RequestHandler` by reflection):
  `/ultrawidestash/hello` from Awake (screen = `Screen.width x height`, WidenStashPanel,
  GearPanelReserve, version), and `/ultrawidestash/measured` (fire and forget) whenever
  `MeasurementFile.Write` runs. The local measured.json is still written.
- **Server**: one `players/<profileId>.json` (`PlayerRecord`) per player. `PlayerRecord.ChoiceFor`
  = `ColumnChoice.For` with that player's screen, settings and measurement (only if taken on
  the same screen and by probe >= 1.0.5). Config `columns`/`ignoreMeasurement` apply to all.
- A player whose width equals the server-wide one **shares the database plan** (unchanged
  behaviour, and the DB floors are computed only over these players). A player whose width
  differs gets **own shapes** (`StashShapes.For`, from their own stash: their rung compensated
  + ShallowestThatFits, rungs above no shallower, rungs below from nothing), served by
  `ServeStashPatch` (prefix on `DataCallbacks.GetTemplateItems`, cloned templates) and sized
  by `StashSizePatch` (postfix on `InventoryHelper.GetPlayerStashSize`, keeps SPT's bonus rows).
  Both patches go on before anything is repacked to an own width; if either fails, nobody
  gets one.
- **When it changes**: at the hello (game start), repacked in the loaded profile then
  (`PlayerStashes.Replan`), or at server start from the record. A profile with no record
  keeps the server-wide width, so updating changes nothing until each game starts once.
- `GetTemplateItems` returns `ValueTask<string>` in the 4.1.2 package and
  `ValueTask<StreamedJsonBody>` in 4.1.6 (no such type in 4.1.2): the prefix builds the
  running server's type by reflection and returns it via `ref object __result` (verified
  that HarmonyX boxes value-type results).

**Repack sizing bug, found in the live test and fixed:** `ProfileStore.Parse` sized items by
template only, so a modded MP5 (6 wide with attachments) was moved to x 5 of a 10-wide
stash and SPT logged `[OOB]`. Loaded profiles are now sized with SPT's own
`InventoryHelper.GetItemSize` (`PlayerStashes.Contents`). Affects every earlier version's
repacks of modded weapons. Overlaps an older repack may already have left inside the grid
are not detected or repaired (the repack only checks bounds).

**Verified live 2026-10-20 (server only, no game):** PITTEST as a fake 16:9 friend via a
hand-sent hello: served 10x30/40/50/68/72 while SCOOP stayed 19x16..19x38; repacked 94
items into 10x68; a Prapor purchase landed at x 0 y 42; back to 3440x1440 -> 19x36, 56
moved, purchase at x 17; zero `[OOB]`; a restart kept PITTEST at its own 10. PITTEST and its
record were restored from backup afterwards (hashes match). **Not yet run with the game:**
whether the hello from Awake really arrives before `/client/items` (the server logs
"serving their own stash" on the items request, after the hello line), and the
measurement POST. No real Fika session tried. 302 tests.

## The game applies its own stash sizes (1.1.4)

Forge issue #5 (alfaz62; friend GlipTheGlopMan, also player Gorst; 4K 16:9 host, 3440x1440
friend, SVM). The host's server logged `serving their own stash, 19 columns (19x16, 19x22,
19x27, 19x36, 19x152)` on the friend's `/client/items`, in the right order after the hello,
yet the friend's probe measured `stash grid 10x288` -- the host's unmodified Unheard (SVM
gave it 288 rows). Something on that server replaced the items response after
`ServeStashPatch` built it (prefixes all run, so a later one can overwrite `__result`).
Not found: no server mod here hooks the route, Fika's server code never touches it, and EFT
and SPT never cache it (EFT only reuses its copy on a 304, which SPT never sends).

The same path works in a real game on this server (HUH set to 10 own while the server was
19: grid 10x68). So rather than chase the other mod:

- `PlayerStashes.ShapesFor` puts the player's five shapes (`WxH` by template id, own or the
  database's) in the hello reply (`PlayerReply.Shapes`).
- `ClientTemplates` (probe) postfixes every `EFT.ItemFactory` constructor -- it is handed
  the built `ItemTemplates`, and the game makes it before the profile's stash, which
  `new Stash(id, template)` copies from `template.Grids[0]` -- and sets those grids'
  `GridWidth`/`GridHeight`. Silent when they already match; otherwise logs
  `the game's item list did not have this player's stash sizes, so the server's were
  applied: ... Something on the server replaced the item list after Ultrawide Stash built it.`
- `MongoID.ToString()` returns `_stringID`, which every constructor sets, so keys match.

**Verified in game 2026-10-22** with a test server build (`-p:DefineConstants=SIMULATE_REPLACED_ITEMS`
makes `ServeStashPatch` serve the database untouched; never in a release): server-wide 19,
HUH own 10, probe log `5811ce 19x36 -> 10x68 ...`, stash grid 10x68, no scrollbar.

**Test trap:** with `WidenStashPanel = false` the host's probe writes a 10-column
`ultrawidestash.measured.json`, and the next server start makes the server-wide width 10
(and repacks every profile that shares it). Rewrite it to 19 before each such run.
