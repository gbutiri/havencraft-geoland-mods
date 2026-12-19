# Geoland.Mines: changelog

> **About this file:** what changed in each version of Geoland.Mines, newest first. Part of the Geoland library, unofficial mods for HavenCraft. Written with Claude, Anthropic's AI assistant, as the rest of the library was.

## 0.2.1

- 2026-12-18: A mine looks different from a plain Tree Stake. The stake is hidden, and in its place is a dark, round hole on the ground with a ring of twelve small rocks around it. A stone mine's ring is small copies of the game's smallest stone rock; a copper mine's ring is small copies of the copper rock it gets (`CopperRock`). The rock your miners mine still appears in the middle, as before.
- A Tree Stake placed on a Miner Zone takes the look about a second later, when the mod first finds it. A stake that is no longer a mine, because the plot was repainted or the stake moved off the Miner Zone, gets its plain look back. Switching a mine with N changes the ring to the new kind's rocks.
- The look is made in memory while the game runs, from the game's own models, on that one stake only. Nothing is saved: without the mod every stake looks plain again. From the code: the ring rocks are only looks; they cannot be mined or walked into, and the stake can still be aimed at, so N works as before.
- From the code, not yet seen: the ring rocks do not turn white in winter.
- The log says "Mine look applied to stake <id> (stone)" (or "(copper)") once per world, the first time a mine gets its look.
- Seen by the author on 2026-12-18, on Alpha 7.0.6: mines shown as a hole with a ring of small rocks, with the ring rocks at the size and number of this version. Not yet seen: a stake getting its plain look back, and the ring changing at a switch.
- Internal: a new part, `MineLook`, and the mod listens to the game's "model loaded" event to give a stake its look when its model is made. No new patches and no new settings.

## 0.2.0

- 2026-12-10: Copper mines. Each mine now has a kind, stone (as before, and the kind of every mine at first) or copper. Aim at a mine, the Tree Stake or the rock in it, and press N (`SwitchKey` in the `Mines` section; `None` switches the key off; it is ignored while you type or have a menu open). The mine switches kind and a notice says which it is now.
- A copper mine keeps one of the game's copper ore objects in its stake instead of a rock, with its own wait (`CopperWaitTicks`, 21000 ticks by default) and its own choice of ore (`CopperRock`: `copperOreA`, the default, `copperOreB` or `copperOreC`; anything else is treated as `copperOreA`, with a line in the log). The Miner Zone needs the "Mine Copper" order for its miners to work it. The two outcrops are not offered: from the game's code they grow back by themselves and never run out, so a mine's wait would never start again.
- When a mine is switched, a rock or ore standing in it is taken away at once and drops nothing, and the wait for the new kind starts from zero. Something you sowed in the stake by hand is left alone.
- Each mine remembers its kind in the save: a small file of the plugin's own inside the save, `geolandMines.json`, listing only the mines that are not stone, with the stake's id and position. A save made with the plugin loads without it, and without the plugin the file is ignored. A stake that is gone, or no longer on a Miner Zone, is dropped from the list without a word. If a game update stops the plugin from keeping the kinds in the save, every mine stays stone, the switch key is off, and the log says so.
- A save made while no mine is of another kind than stone holds no file of the plugin's at all.
- The switch key is on only when the plugin's save part is really in place (all three patches applied and the part added to the world's save); otherwise every mine is stone, the key is off and the log says so once.
- Aiming the key at a Tree Stake the plugin does not know says "not on a Miner Zone" only once the mines have been looked at; as a guest in someone else's game it says that the host keeps the mines.
- Each switch is a line in the log, with the stake's position, the plot's number and the new kind.
- The note on the `Rock` setting no longer says that `rockA` and `rockB` may not fit in the stake. A Tree Stake covers three by three cells in the game's data, so they should lie inside it, a little off centre. This has not been seen in the game. `random` still chooses only among the rocks it chose before.
- The plugin now has patches of its own, three, for the save (the same ones Geoland.PlotLevels uses for its levels).
- Seen working by the author on 2026-12-10, on Alpha 7.0.6, in a new world: stone rocks appearing in stakes after the wait. Mines switched between stone and copper with N, with the notice. Copper rocks appearing after the wait. Villagers mining in the mines. One stone rock and three copper rocks mined out and the wait starting again. A standing copper rock taken away by a switch, once.
- Seen by the author since, on Alpha 7.0.6: the kinds kept across saving and loading.
- Not yet seen: the other copper objects and the large rocks. The mod removed from a world with copper mines.

## 0.1.3

- 2026-12-10: Rebuilt for the released game (Alpha 7.0.6). No change in the code. Not yet run in the game.

## 0.1.2

- The default rock is the medium one (`rockC`, 45 stone). `random` stays as an option of the `Rock` setting. In 0.1.1 random was the default. Neither 0.1.0 nor 0.1.1 was released; 0.1.2 is the first version published.
- A `Rock` setting the plugin does not know is replaced by the medium rock.

## 0.1.1

- The rocks are random by default: each new rock in a mine is a medium rock (45 stone) or a small one (21 stone), with an even chance. Before, every rock was the smallest.
- The `Rock` setting takes `random` or one rock's name. A settings file written by 0.1.0 still says `rockE`; change it to `random` to get the new default.
- 0.1.0 was seen working in the game by the author: a Tree Stake on a Miner Zone got its rock after the wait, and the next one after that was mined out. Villagers mining the rock has not yet been seen.
- One mine that cannot be kept no longer stops the others.

## 0.1.0

- First version. It builds, but it has not yet been run in the game: everything below is what the code is written to do, from reading the game's code.
- A Tree Stake placed on a Miner Zone is a mine. One of the game's own rocks appears in it, and the villagers of the Miner Zone mine it with the game's "Mine Rocks" order. Some time after the rock is mined out, a new one appears.
- A Tree Stake on any other plot is left alone, so woodcutters' stakes work as they always did. A mine that holds a sapling or a tree, sown by hand, is left alone too until it is empty again.
- Nothing is stored in the save. The rocks are ordinary rocks, and the game itself remembers which stake holds which. A save made with the plugin loads without it. The wait is not saved: after loading, an empty mine waits the whole time again.
- Which rock appears, how long an empty mine waits, and an on/off switch are in the settings file, `geoland.havencraft.mines.cfg`. The defaults are the small rock `rockE` (21 stone) and 21000 ticks, the time a berry bush takes to refill.
- The log has one line for each rock placed and one for each rock found gone, with the stake's position and the plot's number.
