# The Geoland library: fan-made mods for HavenCraft

Four small mods for HavenCraft, the village-building game by Dionic Software. They are unofficial and made by a fan. HavenCraft is the work of Dionic Software, and this project is not affiliated with them. Published with the developer's permission. Not made, endorsed or supported by Dionic Software.

Written for HavenCraft **Alpha 7.0.6**, the Early Access release, on Windows. The library as a whole has a version of its own (see `VERSION` and the Releases page); each mod inside also keeps its own. This is library release 0.3.1. Release 0.3.0 was the first for the released game.

| Mod | What it does |
|---|---|
| **Geoland.Planting** | Plant berry bushes, wild cotton and fiber bushes yourself. A key switches planting mode on; a click plants where you aim, for one of the item. |
| **Geoland.PlotLevels** | An upstairs floor can belong to a different plot than the ground below it, so bedrooms can sit above a shop. |
| **Geoland.RecruitWishes** | Once the game's fixed list of joining prices is used up, each traveler asks for something of their own instead of the same thing every time. |
| **Geoland.Mines** | A Tree Stake placed on a Miner Zone becomes a mine. A rock appears in it for your miners, and a new one some time after it is mined out. A key switches a mine between stone and copper. A mine looks like a hole with a ring of small rocks. |

Each mod is a single file and works on its own. Install only the ones you want.

**The demo, and Geoland.Harvest.** This release is not for the HavenCraft Demo. Library release v0.2.0, on the [Releases page](https://github.com/gbutiri/havencraft-geoland-mods/releases), is the last one for the demo build Alpha 6.0.5. It has five mods and is not being updated. One of them, Geoland.Harvest, is not part of this release: see "Geoland.Harvest" below.

## Before you install

- **Your saves get marked as modded, permanently.** The mods run on [BepInEx](https://github.com/BepInEx/BepInEx), a third-party mod loader. The game detects the mod loader. From then on every save it writes is marked as modded, and that mark cannot be removed, even after the mods and the mod loader are gone. The game's error reports also say that unofficial mods were detected.
- **The mark is caused by the mod loader, not by these mods.** Every world you save while BepInEx is installed gets marked, including worlds in which you never use the mods. Removing only the Geoland DLLs does not stop that. To play unmarked again you must remove BepInEx itself (the files listed under Uninstall). Saves already marked stay marked.
- **Do not send the developer bug reports from a modded game.** If something goes wrong with a mod installed, report it [here](https://github.com/gbutiri/havencraft-geoland-mods/issues) instead. The mods add their own names and versions to the game's list of mods, on purpose, so that anyone looking can see what was installed. This has been seen in a save's description, in the demo. The error report itself has not been looked at.
- **The game is in Early Access and still changing.** A game update can break a mod. For the parts of the game they look up by name, the mods are designed to say so in the BepInEx log and switch the affected part off, so that the game behaves as it does without it. This has not been seen with a real game update. If anything behaves oddly after an update, the safe course is to remove the mod (see Uninstall for what that means for a world first).
- **Back up your saves first.** They are in `%USERPROFILE%\AppData\LocalLow\Dionic Software\HavenCraft\saves`, one folder per world. Copy that folder somewhere safe.
- **To keep a world unmarked, play modded in a copy of it.** Before any of this, keep one more backup of the saves folder somewhere outside it, and outside any cloud-synced folder. Do not rely on the copy inside the saves folder as the backup. Then, with the game closed, copy the world's folder inside the saves folder to a new folder name next to it. The game lists worlds by the name of their folder, so give the copy a clearly different folder name, for example the world's name followed by "Modded", and pick that one in the game's world list. This is how the author's own copy shows up; it has not been tried on other setups. Play modded only in the copy, and do not save the original world while BepInEx is installed. A caution: Steam Cloud may sync the saves folder.
- **To keep the Steam install free of the mod loader, a copy of the game can be used.** Seen on the author's machine only: a copy of the whole game folder, made outside Steam's folder, started and ran with the mod loader in it. The Steam install itself then has no mod loader. Both copies use the same saves folder, so everything above about marked saves still applies.

## Install

1. Close the game and back up your saves (see above).
2. Download **BepInEx 5**, the Windows x64 build, from <https://github.com/BepInEx/BepInEx/releases>. These mods were made with 5.4.23.6. BepInEx 6 is a different thing and is not what you want.
3. Unzip BepInEx into the game's folder, so that `winhttp.dll` and the `BepInEx` folder sit next to `HavenCraft.exe`. On Steam, right-click the game, then Manage, then Browse local files; the game's folder is `steamapps\common\HavenCraft`. The demo's folder is `HavenCraft Demo`, and this release is not for it.
4. Start the game once, wait for the main menu, and quit. BepInEx has now created its folders, `BepInEx\plugins` among them.
5. Download the Geoland library zip from the [Releases page](https://github.com/gbutiri/havencraft-geoland-mods/releases) and unzip it anywhere.
6. Put the mods in, one of two ways:
   - **By hand:** copy the `Geoland.*.dll` files you want from the zip's `BepInEx\plugins` folder into the game's `BepInEx\plugins` folder. That is all an install is.
   - **With the installer, if you prefer (optional, Windows only):** double-click `install.cmd` in the unzipped folder. It finds the game through Steam, checks that the game is closed and that BepInEx is there, and copies the four mods into `BepInEx\plugins`. It changes nothing else. It is a plain PowerShell script, `install.ps1`, that you can read before running.
7. Start the game. `BepInEx\LogOutput.log` in the game folder has a line for each mod that loaded, a line containing for example `Geoland.Planting 0.8.4 loaded, 4 patches applied, 0 failed`.

You never need the installer; it only saves the copying. More about it, run from a command prompt in the unzipped folder.

If the game is not found, or found twice, name its folder. Do not end the folder path with a backslash.

```
install.cmd -GameDir "C:\path\to\the game folder"
```

To show what would be copied, and copy nothing:

```
install.cmd -DryRun
```

To remove the four Geoland mods again:

```
install.cmd -Uninstall
```

The installer does not install BepInEx, and it never deletes or overwrites anything except the Geoland DLLs. With `-Uninstall` that includes a `Geoland.Harvest.dll` left over from the demo release, if one is there.

To update, install the new version the same way. The old files are replaced.

## Using the mods

Each mod writes a settings file into `BepInEx\config` the first time it runs. They are plain text; edit them with the game closed.

### Geoland.Planting

Plant things yourself. The item selected in your hotbar decides what gets planted:

| Selected item | Plants | Cost |
|---|---|---|
| Berries | Berry bush | 1 berry |
| Cotton | Wild cotton | 1 cotton |
| Fiber | Fiber bush (the small plain bush) | 1 fiber |

- Press **V** to switch planting mode on and off. The key is ignored while you are typing in a text field or have a menu open. It is also ignored while Ctrl is held, because Ctrl+V is the game's paste for blueprints.
- With the mode on and one of those items selected, a ghost of the plant shows the spot you are aiming at. Its outline shows whether the spot is good or refused.
- Click to plant. One of the item is used up. With the mode off, or any other item selected, clicks do what they always do.
- A new plant starts empty. It grows its first crop after the plant's normal refill time, like something you build.
- Limits: within 12 cells of your character, not too close to water, and not on or beside the spot where another object stands (a large object is checked by its position, not its whole footprint).
- From reading the game's code (not seen by the author): the released game has its own way to grow two of these, sapling items for a bush and a berry bush. This mod plants the bush at once, for one of the item, and it also plants wild cotton.

Settings, in `geoland.havencraft.planting.cfg`: `ToggleKey` (default `V`). Set it to `None` to switch the key off.

The key was G until version 0.8.3. In the released game G throws the held item. A settings file from an earlier install still says `ToggleKey = G`, and the key stays G until you edit the file. Change it to `V`, with the game closed.

### Geoland.Harvest

Geoland.Harvest is not part of this release. It was written for the demo, Alpha 6.0.5, to have villagers harvest. From reading the game's code, the released game does this itself now: its Farm has work orders of its own for berries, for fiber with wood, and for honey with wax. Geoland.Harvest cannot be built for the released game and has not been tried there. Do not copy its DLL into it.

For the demo, Geoland.Harvest is in library release v0.2.0 on the [Releases page](https://github.com/gbutiri/havencraft-geoland-mods/releases). Its source stays in this repository for reference.

### Geoland.PlotLevels

In the game, every floor of a building belongs to the plot painted on the ground under it. This mod lets an upstairs floor belong to a different plot, so the bedrooms of a home can sit above a shop. It works through the game's own plot painter, and only while the painter is the selected item.

**The idea in three lines**

1. Plots live on the ground. You make them with the painter, as you always did.
2. **K** picks a plot. Think of it as picking a colour.
3. A click on an upstairs floor gives that floor to the picked plot. That is the brush.

**Controls**, with the plot painter selected:

| Input | What it does |
|---|---|
| **K** | Pick the plot you are aiming at, on the ground or upstairs. A notice names the plot and its number. The key is ignored while you are typing in a text field or have a menu open |
| Click on an upstairs floor | Give that floor to the picked plot. Hold and drag to cover more. If the brush starts on a section already painted on that floor, the stroke extends that section instead |
| Aim at an upstairs floor, then hold the painter's erase button | Hand that floor back to the plot on the ground beneath it |

A stroke that begins on the ground floor or the terrain paints the ground as it always did.

While the painter is selected, every upstairs cell that has been given to a plot shows an outlined tile in that plot's colour. A paler patch shows the brush. The patch has the picked plot's colour, or plain white when no plot is picked. Select another item and the tiles are hidden. They are not gone.

**A home above a shop, step by step**

You start with a building of two floors. The ground under it is painted as the shop's plot, and the second floor is empty. So far the second floor belongs to the shop too.

1. Select the plot painter.
2. Paint a Home plot on the ground, with the painter as usual. One cell is enough, for example the foot of the stairs. The home must have this base on the ground, or it cannot exist.
3. Aim at that ground cell and press **K**. A notice names the plot you picked. Check that it is the home.
4. Go upstairs. Aim at the bare floor, not at a wall or a piece of furniture. The brush patch now lies on the floor you are standing on.
5. Click, or hold and drag across the room. A notice says how many cells now belong to the home, and outlined tiles appear on them.
6. Place a bed on the painted floor. It counts for the home, not for the shop. A bed that already stood there moves over to the home when you paint under it.
7. Assign a villager to the home as you would for any home. The bed upstairs is one of the home's beds.

**Rules worth knowing**

- **A plot needs a base on the ground.** An upstairs floor can only be given to a plot that has at least one cell on the ground somewhere. You cannot create a new plot upstairs.
- **Lose the base, lose the upstairs.** If a plot is deleted, or its last ground cell is erased, its upstairs floors go with it. They go back to whatever is beneath them, and beds and other objects up there count for that plot from then on.
- **A stroke stays on the kind of floor it began on.** A stroke begun upstairs does nothing on a wall, past the floor's edge or on the ground. A stroke begun on the ground does nothing on an upstairs floor. To switch, release the button and press again.
- **Where the stroke begins decides everything.** If you press the button while aiming at a wall or at the ground, it is a ground stroke, even when you are standing upstairs. Look where the brush patch lies before you press.
- **To erase upstairs, aim first.** Aim at the upstairs floor, then hold the painter's erase button. Each cell you erase goes back to the plot on the ground beneath it.
- **Painting a cell with the plot it already has changes nothing and says nothing.** This includes a floor directly above the plot's own ground cells. It belongs to that plot already, so no tile appears there.
- **A stroke that starts on a painted section extends that section.** It uses that section's plot, not the picked one, and that plot becomes the picked one. To paint over a section with another plot, pick the other plot and start the stroke on unpainted floor, then drag in.
- **With no plot picked, a click on bare upstairs floor paints nothing.** A notice tells you to pick one first.
- **Colours can mislead.** The tiles use the game's own plot colours, and two plots can have very similar ones. The notice from **K** is the reliable way to tell which plot a cell belongs to.
- A level runs from its floor upward until the next painted level above it. A third floor belongs to whatever the second floor was given, until you paint or erase the third floor itself.
- Aim at bare floor. The height is taken from the surface under the crosshair, so aiming at a table top gives the table's height.
- A floor less than 2 blocks above the terrain counts as the ground floor. The painter paints the ground there, as usual. The number is a setting, see below.

**If something looks wrong**

- **Nothing happens when I click upstairs.** Either no plot is picked (the brush patch is white, and a notice says to pick one), or the floor already belongs to the picked plot, or the stroke began on a wall or on the ground. Aim at the plot's ground cells and press **K**, aim at bare floor, then press the button again.
- **The upstairs tiles vanished.** If the painter is not the selected item, select it and they are back. If they are still missing, the plot lost its last ground cell or was deleted, and its upstairs floors went with it. Paint the plot on the ground again, press **K** on it, and paint the upstairs floor again.
- **I painted the ground by accident.** The stroke began with the brush on the ground: you aimed at a wall, through a gap, or at a floor too low to count as upstairs. Repair the ground with the painter as usual. Then aim at the upstairs floor, check that the brush patch lies on it, and press again.
- **I cannot tell two colours apart.** Aim at the cell and press **K**. The notice names the plot and gives its number. This also makes that plot the picked one, so pick the plot you want to paint with again before you go on.

**Limits**

- Known rough edge: the painter's own feedback text still describes the ground plot while you aim upstairs.
- Not tested in multiplayer and not expected to work there: the levels are not sent to other players. If you try it anyway, do it on a copy of a world you do not mind losing.
- Levels are stored inside the save file. If you remove the mod, the game ignores them. This comes from reading the game's code; it has not been tried. Two things follow. Without the mod, upstairs objects such as beds count for the plot on the ground again. And the first save made without the mod no longer contains the levels, so they are gone for good.

Settings, in `geoland.havencraft.plotlevels.cfg`: `PickPlot` (the pick key, default `K`; set it to `None` to switch the key off) and `MinHeightAboveGround` (default `2`): an upper level must start at least this many blocks above the terrain, and anything lower counts as the ground floor. Lowering or raising it only affects what can be painted from then on; levels already painted are kept.

### Geoland.RecruitWishes

A traveler joins the village when you bring what they ask for. The game has a fixed list of joining prices and uses each once, in order. When the list is used up, every traveler asks for the last one. This mod changes only that repeat:

- Before the game's own list is used up, nothing changes.
- After that, each traveler has a wish of their own: one kind of good a village makes, in an amount a person could carry. Food and farm goods, workshop products, furniture and decoration. No stone or wood.
- A traveler's wish is worked out from that traveler's ID number, so it does not change while you gather it. Nothing is stored in the save.

Settings, in `geoland.havencraft.recruitwishes.cfg`: `Enabled` (default `true`) and `Pool`, the list of goods and amounts, written as `item:min-max` separated by commas. Item names are the game's internal names. Names the game does not know are skipped and listed in the log.

### Geoland.Mines

In the game, an ordinary rock that has been mined out is gone for good. This mod makes a mine out of two things the game already has: the Tree Stake, the craftable stake that woodcutters sow trees in, and the Miner Zone. A Tree Stake placed on a Miner Zone is a mine. One of the game's own rocks appears in the middle of it for your miners to mine, and some time after it is mined out the next one appears.

A mine is a stone mine or a copper mine. Every mine is a stone mine at first. A key switches it to copper and back. A copper mine gets one of the game's own copper rocks instead of a stone rock.

From reading the game's code (not seen by the author): the released game also has rock and copper outcrops of its own that never run out. They are placed when a world is made. Ordinary rocks do not come back. A mine can stand where you want it.

**This makes stone and copper unlimited, which changes the game's balance.** How long a mine waits and which rock it gets are settings, see below.

**A stone mine, step by step**

You need what the game itself asks for: the techs that unlock the Tree Stake and the Miner Zone's "Mine Rocks" order.

1. Paint a Miner Zone, or use one you have.
2. Craft a Tree Stake and place it on the Miner Zone. About a second later the stake takes the look of a mine: a dark hole on the ground with a ring of small rocks around it.
3. Wait. With the default settings the first rock appears after three and a half minutes of play.
4. Assign a worker to the Miner Zone and switch its "Mine Rocks" order on, as you would for any rocks on the plot.
5. When the rock is mined out, the stake is empty again and the wait starts again. Then the next rock appears.

When you load a world that has a Miner Zone, a notice says that the mod is active.

**A copper mine, step by step**

Copper is mined with the Miner Zone's "Mine Copper" order, which needs the game's copper research.

1. Stand close to a mine and aim at it: at the middle of the hole, where the stake is, or at the rock standing in it.
2. Press **N**. A notice says which kind the mine is now.
3. A rock already standing in the mine disappears at once and drops nothing. The wait for the new kind starts.
4. Switch the Miner Zone's "Mine Copper" order on. After the wait a copper rock appears, and your miners mine it.
5. To make it a stone mine again, aim at it and press **N** again.

**Rules worth knowing**

- **Only Tree Stakes on a Miner Zone are mines.** A Tree Stake on any other kind of plot is never touched, so woodcutters' stakes work as they always did. If you press **N** at such a stake, a notice says it is not a mine.
- **One rock per stake.** A mine that holds a rock gets no second one.
- **Each kind has its own order.** Stone is mined with "Mine Rocks", copper with "Mine Copper".
- **A switch throws away the rock that is standing.** It drops nothing, so whatever was still in it is lost.
- **The wait starts when the mine is empty.** That is when the mod first sees an empty stake, again each time a rock is gone, and again after a switch. It makes no difference who broke the rock, a villager or you.
- **The wait only runs while the game runs.** It is counted in the game's own ticks, which stop while the game is paused.
- **The wait is not kept in the save.** After loading, an empty mine waits the whole time again. A mine that held a rock when you saved is expected to hold it still, because the game itself saves which stake holds what. This comes from reading the game's code; it has not been seen.
- **The kind is kept in the save.** Each copper mine is remembered in a small file of the mod's own inside the save. Stone mines need no note, so a world with no copper mine gets no such file. A stake that is gone, or no longer on a Miner Zone, is dropped from the file. Seen on Alpha 7.0.6: the mines keep their kind after a save and a load.
- **You can still sow a sapling by hand in an empty mine.** The mine then waits until the sapling or the tree is gone, and after that for the usual time. A switch leaves a sapling or a tree alone; the new kind starts once it is gone. No villager sows a mine. This comes from reading the game's code; it has not been seen.
- **A mine has a look of its own.** The Tree Stake is hidden, and a dark, round hole lies where it stood, with a ring of twelve small rocks around it: stone ones for a stone mine, copper ones for a copper mine. The rock your miners mine appears in the middle. From the code, not yet seen: the ring rocks are only looks, so they cannot be mined and do not block the way; when a mine is switched, its ring changes with it; a stake that stops being a mine looks like a plain Tree Stake again; and the look is not saved, so without the mod every stake looks plain.
- **The rocks are ordinary rocks.** The mod brings none of its own. It asks the game to place one of the rocks or copper rocks the game already has.
- **The key is ignored while you are typing in a text field or have a menu open.**
- If you repaint the plot as something else, or take the stake away from the Miner Zone, it is no longer a mine. The mod does not remove a rock that is already there.
- If you remove the mod, the game ignores the mod's file in the save, and the file is gone at the next save. Rocks and copper rocks already standing stay as ordinary rocks. This comes from reading the game's code; it has not been tried.

**If something looks wrong**

- **N does nothing.** Stand closer and aim at the middle of the mine, where the hidden stake is, or at the rock in it. The key reaches about as far as your hands do. Aimed at anything that is not a mine or a Tree Stake, it does nothing and says nothing.
- **N does nothing at any mine.** Check that `SwitchKey` in the settings file is not `None`. If a game update stops the mod from keeping the kinds in the save, every mine stays stone and the key is switched off. The BepInEx log says so.
- **A copper rock stands in the mine and nobody mines it.** Check that the Miner Zone has a worker and that its "Mine Copper" order is on.

**Limits**

- The copper rocks `copperOreB` and `copperOreC`, the larger stone rocks `rockA` and `rockB`, and the `random` setting have not been tried in the released game. See "What is tested and what is not".
- `rockA` and `rockB` are two cells wide. According to the game's data a Tree Stake covers three by three cells, so they should lie inside it, a little off centre. They have not been tried in a stake.
- From the code, not yet seen: the ring rocks do not turn white in winter.
- In tall grass the hole can be hard to see.
- Not tested in multiplayer. From the code: the mines are kept by the host of a game, and for a guest in someone else's game the key switches nothing.
- The BepInEx log has a line for each rock placed, for each rock found gone and for each switch, with the stake's position and the plot's number.

Settings, in `geoland.havencraft.mines.cfg`, section `Mines`:

- `Enabled` (default `true`). Set it to `false` and no rocks are placed.
- `Rock` (default `rockC`): which of the game's rocks appears in a stone mine, by the game's internal name, or `random`. `rockC` is the medium rock and gives 45 stone. `rockD` and `rockE` are small and give 21 each. `random` picks afresh each time, a medium or a small rock with an even chance. `rockA` and `rockB` are two cells wide and give 65; they have not been tried in a stake and are never picked by `random`. Anything else is treated as `rockC`, with a line in the log. If a game update removes the rock you named, the mod uses whichever of the one-cell rocks the game still has.
- `WaitTicks` (default `21000`): how long an empty stone mine waits for its next rock, in game ticks. The game counts 100 ticks a second while it is not paused. The default is three and a half minutes of play, a little under three and a half hours on the game's clock at its usual day length. Values below 100 are treated as 100.
- `CopperRock` (default `copperOreA`): which of the game's copper rocks appears in a copper mine, by the game's internal name. `copperOreA` and `copperOreB` are three by three cells, `copperOreC` is two by two. Each gives 171 ore. Anything else is treated as `copperOreA`, with a line in the log. The game's copper outcrops are not offered: from the game's code they never run out, so the mine's wait would never start again.
- `CopperWaitTicks` (default `21000`): how long an empty copper mine waits for its next copper rock, in game ticks. Values below 100 are treated as 100.
- `SwitchKey` (default `N`): the key that switches the mine you aim at between stone and copper. Set it to `None` to switch the key off.

## What is tested and what is not

Tested here means: seen working in the game by the author. Each list says in which version of the game, and of the mod, a thing was seen.

All four mods, in their current versions, load cleanly on Alpha 7.0.6. This was seen in the log on 2026-12-10, and for Geoland.Mines 0.2.1 on 2026-12-18.

**On the released game, Alpha 7.0.6.** Geoland.Mines, Geoland.Planting and Geoland.PlotLevels have been played there. For Geoland.RecruitWishes, nothing beyond loading has been seen yet.

| Mod | Seen working | Not yet seen |
|---|---|---|
| **Geoland.Mines** 0.2.1 | The look of a mine (0.2.1, on 2026-12-18): a hole with a ring of small rocks in place of the Tree Stake. In a new world (0.2.0): a Tree Stake on a Miner Zone getting its stone rock after the wait. Eight stakes on one Miner Zone. Mines switched between stone and copper with **N**, back and forth, with the notice. Copper rocks appearing after the wait. Villagers mining in the mines. One stone rock and three copper rocks mined out and the wait starting again. A standing copper rock taken away by a switch, once. Seen later, also on Alpha 7.0.6: the kinds still there after saving and loading (0.2.0) | A stake getting its plain look back. The ring changing at a switch. Ring rocks in winter. A world loaded with the mod removed. `copperOreB`, `copperOreC`, `rockA`, `rockB` and `random`. A sapling sown by hand in an empty mine. Multiplayer |
| **Geoland.Planting** 0.8.4 | Planting a berry bush and a fiber bush with **V**, on 2026-12-18 | Wild cotton. A new plant growing its first crop. A refused spot. The key ignored while Ctrl is held, while typing or with a menu open. The key switched off with `None` |
| **Geoland.PlotLevels** 0.5.3 | A bedroom above a bakery, on 2026-12-18: an upstairs floor painted for a home, and the beds upstairs counting for that home, as its sign on the ground floor showed | Erasing upstairs. A plot losing its upstairs floors with its last ground cell. Levels kept across saving and loading. The key switched off with `None` |
| **Geoland.RecruitWishes** 0.2.2 | Loading | A traveler's wish. In the author's world the game's own list of joining prices was not yet used up when the mods were tested, so no wish could come up |

**In the demo, Alpha 6.0.5.** Everything in the next table was seen in the demo, in the versions named, and not in the released game. The versions for the released game differ from those only in this: Geoland.Planting has a new default key, which is ignored while Ctrl is held; Geoland.PlotLevels and Geoland.RecruitWishes were rebuilt for the released game, with no change in what they do.

The demo versions were tidied up after much of that testing, without meaning to change what they do, so the list says which version each thing was seen with. Geoland.Planting 0.8.2 and Geoland.PlotLevels 0.5.2 then got fixes from a code review. The author played those two versions briefly. The list says what was seen in them; the rest was seen in the versions before, and the fixes not yet seen are in the last column.

| Mod | Seen working | Not yet seen |
|---|---|---|
| **Geoland.Planting** 0.8.2 | Planting a berry bush, a fiber bush and wild cotton, each starting empty, growing its first crop and then harvested (0.8.2). A wild cotton farm set up from planted cotton and worked by villagers, with Geoland.Harvest (0.8.1). The planting key ignored while a menu is open (0.8.1) | The key switched off with `None`. The planting key while typing in a text field |
| **Geoland.PlotLevels** 0.5.2 | A home above a shop, and a home above a tavern, built from nothing: picking the plot, painting the upstairs floor, repainting and removing paint, villagers assigned to work downstairs and to live upstairs (0.5.1). Tiles showing while the painter is out (0.5.1). Painting and erasing upstairs, and a stroke staying on the kind of floor it began on (0.5.2). A plot erased down to nothing on the ground losing its upstairs floor with it, and a bed on that floor counting for the home again as soon as the floor was repainted (0.5.2). Levels loaded from a save (0.5.2). A building with a different plot on each of three floors, painted from nothing (0.5.2). Erasing on a third floor, the cell going back to the plot on the ground (0.5.2) | No levels made on the ground floor of a slope; the tiles redrawn after an erase that changes no owner; the key switched off with `None` |
| **Geoland.RecruitWishes** 0.2.1 | Travelers recruited through varied wishes; wishes staying the same across saving and loading, as far as the author has tried | |
| **Geoland.Mines** 0.1.0 | With the rocks broken by the player by hand: a Tree Stake placed on a Miner Zone. The rock appearing after the wait. A new rock appearing after the last was broken, six times in a row at one stake | Versions 0.1.1 and 0.1.2 loaded in the demo, but no mine was run in them |

Geoland.Harvest is not in these tables. What was seen of it in the demo is in the README of library release v0.2.0.

Also not yet seen: the mods' names appearing in the game's error report.

Nothing here has been tested in multiplayer. Geoland.PlotLevels is not tested in multiplayer and not expected to work there: the levels are not sent to other players. If you try it anyway, do it on a copy of a world you do not mind losing.

## Uninstall

**Back up your saves first** (see "Before you install"), and read what removing a mod means for a world that used it:

- **Geoland.PlotLevels:** the game ignores the levels. This too comes from reading the game's code and has not been tried. Upstairs objects such as beds count for the plot on the ground again. The first save made without the mod no longer contains the levels, so they are gone for good.
- **Geoland.Planting:** plants you planted are ordinary objects of the game and are expected to stay. This has not been tried.
- **Geoland.RecruitWishes:** travelers go back to asking for the game's last joining price, including any traveler who was waiting with a wish. This is expected from how the mod works; it has not been tried.
- **Geoland.Mines:** a world with a copper mine has a small file of the mod's in its saves. The game ignores it, and the first save made without the mod no longer contains it. A rock or copper rock already standing in a stake is an ordinary rock and is expected to stay; no new ones appear. The Tree Stakes stay where they are. This comes from reading the game's code; it has not been tried.

To remove the mods:

1. Close the game.
2. Delete the four `Geoland.*.dll` files from the game's `BepInEx\plugins` folder, or run `install.cmd -Uninstall`. A `Geoland.Harvest.dll` from the demo release does not belong in the released game; if one is there, delete it too.

That removes the mods. Either way, the mods' settings files in `BepInEx\config` are left in place; you can delete them by hand. It does not stop the game marking saves: the mod loader causes the mark, and it is still installed.

**Removing BepInEx is a separate step, and it is required if you want new saves to be unmarked:**

1. Close the game.
2. The `BepInEx` folder also holds any other mods you have installed, their settings and the logs. Deleting it deletes those too. Copy anything you need out of it first.
3. Delete these from the game folder: the `BepInEx` folder, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and `changelog.txt`.

Saves written while the mod loader was installed stay marked as modded.

## Troubleshooting

- **The log:** the mods write to `BepInEx\LogOutput.log` in the game folder; the same lines also appear in the game's own `Player.log`. `LogOutput.log` is rewritten each time the game starts. Look there first.
- **There is no `BepInEx\LogOutput.log` at all, or it has no lines from this run:** the mod loader is not running. Check that `winhttp.dll` is next to `HavenCraft.exe` and that you took the x64 build of BepInEx 5.
- **The log is there but has no Geoland lines:** the mod files are not in `BepInEx\plugins`, or they failed to load. If they failed to load, the log has an error naming the file.
- **A line containing `The game has changed:`** means a game update removed or renamed something a mod relied on. The line names what is missing and which part of the mod has been switched off. If anything behaves oddly, remove the mod. Look for a newer version of the mod.
- **A warning that a mod `was built for HavenCraft ... and this is ...`** means your game is a different version from the one the mod was written for. It may still work. If it does not, look for a newer version of the mod.
- **A setting seems to be ignored:** edit settings files with the game closed, and check the file name matches the mod (`geoland.havencraft.<mod>.cfg`).
- **Anything else:** open an issue [here](https://github.com/gbutiri/havencraft-geoland-mods/issues) and attach `LogOutput.log`. The log can contain folder paths that include your Windows user name, so look through it and remove anything personal before posting it publicly. Please do not take it to the developer.

## Building from source

You need the .NET SDK, a HavenCraft game folder and BepInEx 5, because the mods compile against the game's own files and the mod loader's. The game's files are read from its `HavenCraft_Data\Managed` folder. Set the `HAVENCRAFT_GAME_DIR` environment variable to the game folder, the one that holds `HavenCraft.exe`, then build the solution, `Geoland.sln`:

```
dotnet build Geoland.sln -c Release
```

That builds the four mods. Each mod's file is written to its own `build` folder. BepInEx is looked for in the game folder, in `BepInEx\core`. If your game folder has no BepInEx, set `HAVENCRAFT_BEPINEX_DIR` to a folder that holds `BepInEx.dll` and `0Harmony.dll`. If the game folder is not set, the build stops with one line saying so. `Common.props` lists the other ways to name the folder.

`install.ps1` then installs what was built, and `package.ps1` makes the release zip in `dist\`.

The source of Geoland.Harvest stays in the repository for reference. It does not build against the released game, and the solution does not build it.

Every source file opens with what it is for and how it relates to the game. In each mod's folder, start with `Plugin.cs`. `GameAccess.cs` holds every place where the mod reaches into the game by name, and `CHANGELOG.md` has its history. `Shared/` is compiled into each mod. In the release zip the changelogs are named `CHANGELOG-<mod>.md`, and the source, `Geoland.sln` and `Common.props` are in the repository, not in the zip. Nothing from the game is included in this repository: no code, no data, no assets.

[docs/How-It-Works.md](docs/How-It-Works.md) describes what was learned about how the game is put together, as far as a mod needs it, and how each of these mods hooks in. It may help anyone writing their own.

## How these were made

The ideas, the design decisions and all the testing are the author's (`gbutiri`), from playing the game. The code was written with Claude, Anthropic's AI assistant.

## Licence

MIT. See `LICENSE`.
