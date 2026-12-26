<!--
  The mod-page description, kept here so it is version-controlled alongside the code
  it describes. Paste everything below this comment into the listing.

  This is NOT the README. README.md is for anyone reading the repository and goes into
  the reasoning; this is for someone deciding whether to download it. Keep it to what a
  player needs today: no version history, no internals. When a release changes what a
  player sees, change both.

  The Forge shows the word "Tarkov" as "T*****", so say "EFT" instead. The page also
  came through without a table once, so use plain lists.

  One page covers the 4.1 and 5.0 builds; keep this file the same on both branches.

  Before posting: drop a screenshot in where the comment says, and fill the page's
  short-description field with --
    "ULTRAWIDE ONLY. Widens the stash to fill a 21:9 or 32:9 monitor. Does nothing
     on 16:9. Edits your profile -- back it up."
-->

# Ultrawide monitors only

Fills the empty space beside your stash on an ultrawide. Same storage, far less
scrolling: at 3440x1440, a 10x68 stash becomes **19x36**.

<!-- screenshot goes here -->

- **21:9** (2560x1080, 3440x1440): 19 columns
- **32:9** (5120x1440): 39 columns
- **16:9** (1080p, 1440p, 4K): no change, because EFT's menu has no spare width there

> **Back up your profile first.** The mod moves items to fit the new stash shape, which edits your profile. It keeps its own backups in `%LOCALAPPDATA%\UltrawideStash\backups`, but copy `SPT_Runtime/user/profiles` somewhere safe before your first start.

{.is-warning}

## Install

1. Close the game and the server.
2. Download the version that matches your SPT: **5.0**, or **4.1.5 and newer**.
3. Extract the zip into your SPT folder.

It sizes itself to your screen, so there is nothing to set up. To update, do the same and
replace the old files. Your settings are kept.

## Features

- **Wide across the menus:** the character screen, traders, the flea market's add-offer
  window, the scav loot transfer, mail and hideout transfers.
- **Your layout is kept.** Only items that don't fit the new shape are moved.
- **Never in raid.** Your inventory there stays vanilla.
- **Every edition**, including hideout stash upgrades.
- **Fika:** each player's stash fits their own screen, so friends on 16:9 keep the normal
  one. Every player needs the mod's client plugin.

## Settings

In `SPT_Runtime/user/mods/UltrawideStash/ultrawidestash.config.json`. Restart the server
and the game after a change.

- `columns`: `"auto"` fits your screen. Use a number for a narrower stash.
- `compensateRows`: `true` keeps the same storage as vanilla. `false` keeps every row, for
  extra storage.

## Troubleshooting

- **Still 10 columns?** The server log says why. Usually EFT is set to a 16:9 resolution:
  pick your monitor's own in *Settings → Graphics*, then restart the game and the server.
- **Scrolling sideways?** Check that `GearPanelReserve` is **620** in
  `BepInEx/config/com.mybutthasarash.ultrawidestash.cfg`.

## Uninstall

1. Set `"columns": 10` in the config above (the number, not `"auto"`).
2. Start the server once. It packs everything back into a vanilla stash.
3. Delete `SPT_Runtime/user/mods/UltrawideStash` and
   `BepInEx/plugins/UltrawideStash.Probe.dll`.

Already deleted it? Check your sorting table first, since the game moves items there when
they no longer fit. If anything is still missing, reinstall the mod and follow the steps above.

## Works with

- [UI Fixes](https://sp-mod.com/mod/1342/ui-fixes)
- [Advanced Stash Sorting](https://sp-mod.com/mod/2924/advanced-stash-sorting)
- [Loot In Vicinity](https://sp-mod.com/mod/2698/loot-in-vicinity)
- [Server Value Modifier (SVM)](https://sp-mod.com/mod/236/server-value-modifier-svm): your
  extra rows are kept
- [Project Fika](https://sp-mod.com/mod/2326/project-fika)
