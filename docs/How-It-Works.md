# How it works: HavenCraft from a modder's side, and how the Geoland mods hook in

> **About this document:** unofficial notes on how HavenCraft is put together as far as a modder needs to know, and on how the Geoland mods hook into it: the four for the released game, and Geoland.Harvest, which was made for the demo. HavenCraft is the work of Dionic Software; nothing of the game (no code, no data, no assets) is included here, only descriptions in our own words and the names of things. Most of it was written for the demo, Alpha 6.0.5. For library release 0.3.0 the parts of the game the four current mods rely on were compared, in the code, with the released game, Alpha 7.0.6 (Early Access). What is known to have changed is corrected here and marked with the version. Everything else describes Alpha 6.0.5 and may be out of date, as all of it may be after any game update. Published with the developer's permission. Not made, endorsed or supported by Dionic Software. It was written with Claude, Anthropic's AI assistant.

**How to read the certainty marks.** "Seen working" means the author saw it behave that way in the running game. "From the code" means it was only read in the game's code or data and has not been tested. Anything without a mark is from the code. "Seen working" without a version was seen in the demo, Alpha 6.0.5. What was seen in the released game says Alpha 7.0.6.

## Contents

1. The game build and the mod loader
2. Mod detection
3. The official mod interface, and how a plugin registers with it
4. Reaching the game's modules and private members
5. Data files: object definitions and recipes
6. World objects: spawning, heights, ghosts
7. Player: inventory, keys, clicks, notifications
8. Work orders, villager tasks and the planner's rules
9. Harvestable objects
10. Plots and the one lookup function
11. The plot painter
12. Travelers and joining prices
13. Saving and save parts
14. Aiming and layers
15. Seasons
16. How each mod hooks in
17. Pitfalls
18. Checklist for a new plugin
19. Assemblies worth reading

---

## 1. The game build and the mod loader

- HavenCraft is a Unity 6 game running on Mono, in the demo (Alpha 6.0.5) and, from the code, in the released game (Alpha 7.0.6) alike. Its managed assemblies are ordinary .NET files in the game's `Managed` folder. The game's own are named `Haven.*`, `Dionic.*` and `Assembly-CSharp`. Almost all game types are in the global namespace.
- The Geoland mods are BepInEx 5 plugins (Windows x64). The mods write to `BepInEx\LogOutput.log` in the game folder; the same lines also appear in the game's own `Player.log`.
- The plugins target `netstandard2.1` and reference the game's assemblies from a local install. Those assemblies are only referenced, never copied into the build output or the repository.
- The source in `Shared/` is compiled into every plugin, so each plugin is a single file that works on its own. There is no separate framework plugin.
- The game's version, as it writes it into saves and its log, comes from the public `Versions.GetVersion()`. The plugins log it at start-up and use it for their version check.

## 2. Mod detection

- The game detects third-party mod loaders. When it does, it marks every save written afterwards as modded, permanently, and says so in its error reports. The game is not blocked.
- Seen working: saves written by a game with BepInEx installed carry the mark; saves written by an unmodded install do not.
- The game also has a list of the mods in use (`ModModule.GetMods()`), which goes into error reports and into each save's description.
- The Geoland plugins add their own name and version to that list with a patch that runs after `GetMods` (`Shared/AnnounceModPatch.cs`), so that it is visible what was installed. This is the author's own choice, made so that anyone reading an error report or a save's description can see which mods were in use. Seen working for the save's description: a save written with the four plugins of that time loaded lists each by name and version. The error report itself has not been looked at. From the code: the list and the detection are still there in Alpha 7.0.6.
- These plugins do nothing to prevent, hide or undo the detection or the mark, and must not. Please keep it that way in anything built on this.

## 3. The official mod interface, and how a plugin registers with it

- The game has an official mod interface that is planned for later and does not yet cover what these mods need. Its `IMod` has one call when a world has loaded (`OnGameLoaded`) and one every frame (`UpdateFrame`). Both receive a `Game` object.
- Of that `Game` object, these mods use the call that shows a notification.
- The game creates a mod loader module (`DionicModLoaderModule`) with every world. It calls each mod in its list when the world has loaded and every frame.
- **How we register** (`Shared/RegisterModPatch.cs`): the plugins add themselves to that list so that they run on the game's own schedule. A patch that runs just before the module's "world loaded" call (`WorldInitAfterSaveLoad`) adds the plugin's `IMod`. The plugin is then told about every world, including a reload. Seen working. Several plugins can each add their own.
- The main menu also loads a world, with no player in it. Check that there is a main player before showing notifications.

## 4. Reaching the game's modules and private members

- A world is a `WorldOrchestrator` holding modules that implement `IWorldModule`. Its `GetModule<T>()` is public.
- The official mod interface does not yet hand the orchestrator out, so `Shared/GameHook.cs` finds it through the `GameOrchestrator` (two private members, read by name) and wraps the lookup as `GameHook.Module<T>()`.
- Modules are constructed in a fixed order. Items and recipes come early, the world object module after them, the villager work and harvest modules later, and the mod loader module last. This matters when you patch constructors or data loading.
- `InputModule` is not a world module. The plugins take it from a module that holds it privately (`PlayerActionModule`).
- **Private members are looked up once, at start-up.** Each plugin has a `GameAccess.cs` that finds every private field, method, constructor and non-public class it needs through `Shared/GameMembers.cs`. When one is missing, the log says which, and the feature that needed it stays off instead of failing in the middle of play.
- **Patches are applied one class at a time**, each inside its own error handling (`GameHook.ApplyPatches`), so one patch that no longer fits the game cannot take the others down. A patch whose target is missing skips itself.
- Several game classes we patch are not public. Such a patch names its target at run time and receives the instance as a plain `object`.

## 5. Data files: object definitions and recipes

- **Object definitions** are several JSON text files loaded by `WorldObjectModule` from the game's resources. Each top-level key is an object's internal name. A definition gives the object's size, colliders, the named spots where a villager stands to work on it, a construction mode (natural objects have their own), the keys under which plots keep track of it, and a set of components such as `resourceHarvest`, `resourceNode`, `farmPlant` or `workplace`.
- **Recipes** are one JSON text file loaded by `RecipeModule`. A recipe has input and output items, a work duration, how it is unlocked, and optionally a villager task: a tracking key naming the kind of object to go to, and the name of the standing spot to use. An output amount can be left open to mean "whatever the object yields".
- **Both are parsed with Json.NET's `JObject.Parse`.** A patch that runs after the two-argument overload sees every parsed file and can add to it before the game turns it into its own objects. Recognise the recipes file by the presence of a couple of recipes you know; recognise a definitions file by the object name you are looking for. Guard against re-entry when you parse JSON of your own. Seen working. Nothing is changed on disk.
- **Order:** recipes are parsed before object definitions, because the recipe module is built first. A plugin that needs to know the object types when it adds recipes must read the definition files itself at that earlier moment.
- **Recipe numbering:** recipes get a number in alphabetical order of their internal names. Names that sort last leave every existing recipe with the number it has without the plugin; Geoland.Harvest's began with `zz` for that reason.
- **Titles:** a work order is shown under the text the language table (`Loca`) has for `recipe_` plus the recipe's internal name, falling back to the name of the first output item. The table is read through four functions, two that ask whether a text exists and two that fetch it; patches that run before them can supply titles. The icon is the first output item's.
- **Saves refer to recipes by name** (from the code, and from looking inside a save):
  - Each plot's work orders are saved as recipe name, amount and mode. On load, an order whose recipe is unknown is skipped. If the remaining orders no longer match the plot type's list, all of that plot's work orders are rebuilt with defaults. So a save loads without the plugin, but a farm that used its work orders loses its settings.
  - Each villager's progress on an order is saved by recipe name too. An unknown name is skipped; only a little progress is lost.
  - Task names and tracking keys are not saved. They exist only in what is built at start-up.

## 6. World objects: spawning, heights, ghosts

- `WorldObjectModule` has public calls to spawn and destroy an object, look up a definition by name, list all objects, and create and destroy a ghost.
- A `WorldObject` is a small handle: its definition, its ID, its `GridTransform`, and access to its components.
- A `GridTransform` holds a grid cell, one of four rotations, and a packed sub-cell offset and scale.
- **Heights.** Terrain is regenerated from the world's seed, not stored. The game does not snap objects to the ground on load; the stored height is used as it is (seen in the game). To place something on the ground, ask the game: `HeightAndBiomeModule.SampleHeight` gives the terrain height, and `WorldObjectUtil` has a function that turns a world position into the right `GridTransform` for a given object. This is what the game's own wild-plant spawner does. Seen working.
- **Ghosts.** A ghost from `SpawnWorldObjectGhost` can be moved, shown, hidden and given the game's building or demolishing outline. The game puts ghosts on their own Unity layer. Seen working.
- Spawned natural objects start full and get their components (harvest, resource node) automatically. From the code: an object the player builds starts empty instead, with its refill timer running. Geoland.Planting empties what it plants in the same way (section 16).
- **Fields.** From the code: a Tree Stake is a field (`FieldWOComponent`). A field remembers the one object that grows in it, and answers with nothing once that object no longer exists. The game uses this for a sapling and then for the tree it becomes. Asking a field what it holds and handing it an object are both public calls. The game writes that link to the save itself. The game places what grows in a field at the field's own position moved by an offset from the field's definition, which for the Tree Stake is its middle cell; the definition is held privately. According to the game's data a Tree Stake covers three by three cells. A field does not check what it is handed: seen working in Alpha 7.0.6 with rocks and copper rocks.
- From the code: an ordinary rock that has been mined out is gone for good. The game's data defines five rocks that the "Mine Rocks" order works on, `rockA` to `rockE`. The first two cover two by two cells, the others one.
- From the code, Alpha 7.0.6: the "Mine Copper" order works on copper ore objects. `copperOreA` and `copperOreB` cover three by three cells, `copperOreC` two by two. The released game also has rock and copper outcrops that are refilled instead of destroyed when mined out. World generation places them; nothing in the game lets a player place one.
- Spawning by name checks only that the name exists and that the position is inside the world (from the code). It does not look at what already stands there. Destroying an object with the module's destroy call drops no items, also from the code. A copper rock removed this way was seen in Alpha 7.0.6, once.

## 7. Player: inventory, keys, clicks, notifications

- `PlayerCharacterModule` gives the main player's position and rotation. The height is the surface stood on, a few hundredths above the grid height.
- `PlayerInventoryModule` gives the main player's inventory, and from it the selected hotbar item with its internal item name. Items can be counted in and removed from the inventory's container. Seen working.
- **Keys.** The Geoland mods use three keys by default: V (planting mode), K (pick a plot, in plot levels) and N (switch a mine between stone and copper). From the code: none of the three, pressed on its own, is in the game's default bindings in Alpha 7.0.6. Ctrl+V is: it pastes a blueprint, so Geoland.Planting ignores its key while Ctrl is held. All three can be changed in each plugin's settings. Check before you choose a key, and check again after a game update: the game binds many letters and most function keys. Planting's key was G in the demo, where G was unbound; in the released game G throws the held item.
- **Reading a key** directly through Unity's input system works, but the game does not block it while the player types. Ask the input module first whether a text field is active or a menu is open. In Alpha 7.0.6 the text field question is a static call; in the demo it was asked of the module itself. From the code: asking the keyboard about the key `None` throws, so treat `None` in a setting as "key off" before asking.
- **Clicks.** `PlayerActionModule` funnels "use item" and "interact" through three private handlers: the click itself, the button going down, and the button coming up. A patch that runs before them and tells the game the click was dealt with takes it away from the selected item. Leave clicks on the interface alone; the input module can say whether the interface was used this frame.
- **What the player aims at.** `WorldObjectModule` has a public call that fills a list with the objects the crosshair ray passes through, each with its distance. From the code, the game's own hand actions use it. Sort the list by distance yourself. An object that stands inside another, such as a rock in a Tree Stake, is not always the nearest, so go through the list. Seen working in Alpha 7.0.6: Geoland.Mines finds the mine aimed at this way.
- **Tools** are player actions registered with `PlayerActionModule` and active for the items they claim. The plot painter is one.
- **Notifications:** the `Game` object from the mod interface shows a line of text.

## 8. Work orders, villager tasks and the planner's rules

Most of this section was learned in the demo, Alpha 6.0.5, while writing Geoland.Harvest. What is known to differ in the released game is in the bullet marked Alpha 7.0.6.

- **A work order is a recipe attached to a kind of plot.** Which recipes each kind of plot offers is a fixed list in the game's code (`WorkPlotUtil`). A patch that runs after the function that fills the list can append to it.
- **Villager-task recipes** send a worker to a world object inside the plot. The plot's tracker supplies objects whose definition lists the recipe's tracking key; the worker stands at one of the object's spots with the recipe's interaction name. All recipes that share a tracking key must use the same interaction name.
- **Each workable object needs an adapter** implementing the game's `IVillagerTaskWO`, registered with the villager work module's task object manager. The planner knows nothing about particular objects. It asks the adapter whether a named task can be done, what the work yields, how it is going, and what to do when it is finished.
- **Only one adapter per object.** Trees, rocks, bushes, berry bushes and wild cotton all carry a resource node, and every such object gets the game's adapter for choppable objects. Fields and crops have their own. Beehives have none, which is why no villager ever worked one.
- **The yield question carries no task name.** The planner asks "can you do this task?" and then "what does it yield?" without repeating the name. When the answer depends on the task, remember the last name asked.
- **Tell the planner when an object's state changes** (the task object manager has a call for it), but only after the world has finished loading.
- **Rules of the planner** (found by running into them):
  - A work order's production mode is judged on its **first output item only**. "Keep N in storage" counts that item in the worker's inventory and the plot's chests. Other outputs do not count.
  - A worker must have **carrying room for every item** the job yields, and the recipe must list every yielded item, or the job is not planned.
  - A worker holding a **full stack of any output item** goes to clear inventory first; with no chest space she waits and retries.
  - So: one recipe per item.
- A work order has a mode, such as keep an amount in storage.
- **Alpha 7.0.6, from the code.** The Farm has work orders of its own for berries, for fiber with wood, and for honey with wax. A harvestable object that the game's data marks as collectible by villagers registers for that work itself, beehives included. A resource node gets the game's adapter for choppable objects only when one of its tracking keys belongs to an order that mines or chops; bushes and wild cotton no longer get one. So what this section says about bushes, wild cotton and beehives holds for the demo only.
- From the code: a rock spawned on a Miner Zone is filed under that plot and offered to its "Mine Rocks" order without being asked, and a copper ore object to its "Mine Copper" order. Seen in Alpha 7.0.6: copper rocks that Geoland.Mines had spawned in stakes on a Miner Zone, and villagers mining in the mines. The log cannot say who mined which rock. A Miner Zone has no "Plant Trees at Stakes" order.

## 9. Harvestable objects

This section describes the demo, Alpha 6.0.5. From the code: in Alpha 7.0.6 the component's harvest call has another name and other arguments, and the component can register for villager work itself (section 8).

- An object is harvestable when its definition has a `resourceHarvest` component, which lists the items it yields and how long it takes to refill.
- Several kinds of object are harvestable. Each has its own yield and refill time; a beehive, for example, yields more than one item.
- To the game a harvestable object is either full or empty. Its component (`ResourceHarvestWOComponent`) can say whether it is full, and its harvest call takes everything and drops the items on the ground. What it yields, its refill time and the call that empties it without dropping anything are private.
- Every change between full and empty goes through one method of that component, which makes it a good place to notice both.
- From the code: refill does not depend on the season.

## 10. Plots and the one lookup function

- **Storage:** `PlotModule` keeps one flat grid with a plot number for every ground cell. Zero means wilderness. There is no height: a plot covers its cells from the ground through every floor above.
- **Lookup:** every question in play of the kind "which plot is this in?" ends in `PlotModule.GetPlot`, which takes a full world position, drops the height and reads the grid. "Which plot is this object in?" passes the object's centre. Only the plot module's own internals (saving, the overlay, borders, multiplayer chunks) and the painter read the grid directly. One patch that runs after `GetPlot` therefore changes the answer everywhere. Seen working.
- **Object tracking:** the plot module's tracker files objects that have tracking keys under their plot, on creation and at load. It re-files them when the module raises its "plot shapes changed" event. If you change which plot a place belongs to, raise that event for both the plot that lost space and the one that gained it. Plot signs, chests and the work planner listen to it too. From the code: a plot that loses its last ground cell is announced through this event first and destroyed only afterwards.
- The tracker hands out its lists per plot and per tracking key, so the objects of one kind on one plot can be found without searching the world. Seen working for Tree Stakes on a Miner Zone. From the code: in a multiplayer game the tracker gives a guest no lists.
- A plot has an ID, a name, bounds and a configuration that says what kind it is (a home, a farm, a workshop and so on). The game derives a default colour from the plot's ID.
- **Homes:** a bed counts for a home when it is indoors and filed under a Home plot. Assigning a villager through the home's panel gives the first free bed on the plot, on any floor. Seen working with plot levels: beds on an upstairs floor given to a Home plot, above a shop, count for that home. Also seen in Alpha 7.0.6, above a bakery.
- Villagers' pathfinding does not look at plots (from the code).

## 11. The plot painter

- The painter is a player action in `Haven.Features.PlotPaint`. Its class is not public.
- It keeps a square brush of 1 to 5 cells a side, the point aimed at, and the cell at the brush's corner. Each frame it works out the brush position; on a click, or while a stroke is dragged, it applies the brush to the flat grid.
- From the code: a stroke chooses its plot at the press, as the plot under most of the brush. That plot is then extended; if the brush is over no plot, a new one is created. The brush is applied again only in frames where it has moved to a new cell. Erasing sets cells back to no plot.
- **The painter aims only at the terrain** (see section 14). Upstairs, its brush lands on the ground below the building.
- From the code: the brush marker's colour and the side panel's text are worked out from the flat grid, so upstairs they still describe the ground underneath. Geoland.PlotLevels does not change that feedback.

## 12. Travelers and joining prices

- `TravelerModule` holds a fixed list of joining prices, used in order, each once.
- `GetNPCsToConvince` is the one function the game asks for what each waiting traveler wants. It pairs travelers with the prices not yet used. When the list is used up, every traveler asks for the last one. Which prices are used is saved with the world.
- The join panel shows the price, checks the player has the goods, takes them, and calls `ConvinceNPC`, which makes the traveler a villager and records the price as used by finding the same list object in the module's list. From the code: the multiplayer path uses the same two functions.
- **Prices are compared by reference**, not by content. Always hand the panel the same list object for the same traveler.
- `ItemModule.TryGetItem` returns nothing for an unknown item name, which is how a plugin can check names from its settings.

## 13. Saving and save parts

- A save is a zip of named files, most of them JSON. Each registered save part (the game's `ISavable`) writes one file and is handed that file again on loading. Parts are added to and removed from `SaveModule`; remove yours before the world is destroyed, or the game logs an error. From the code: the game does not catch what a part throws while saving, so an error in one part stops the whole save. Catch your own.
- **Loading** walks the registered parts in the order they were added and looks each one's file up in the zip. A file that no part asks for is never opened, so a save holding a mod's file loads normally without the mod.
- A registered part whose file is missing logs an error. To stay quiet on saves made without your plugin, tell the game the part has no file to load and read the zip yourself when the load starts.
- **Order matters.** Add your part ahead of a part it must precede. Geoland.PlotLevels adds its part in a patch that runs before the `PlotModule` constructor, so levels are in force before the plots are loaded and objects are filed under them. Seen working: levels saved, reloaded, and in force at load. Geoland.Mines adds its part at the same moment, for the same save module, though nothing in it needs the data that early.
- A part can tell the game that it writes nothing this time. From the code: the save then holds no file for it. Geoland.Mines does this while no mine is a copper mine.
- The path of the save being loaded is kept nowhere a plugin can reach. Both plugins note it with a patch on the hidden loading manager's load call, which receives it.
- From the code: a save part's members, the save module's calls to add and remove one, and the way a missing file is handled are the same in Alpha 7.0.6 as in the demo.
- The zip's file name is the save's name and its folder is the world's name; nothing inside repeats either.

## 14. Aiming and layers

- The game uses separate Unity layers for the terrain, for click colliders (the boxes building pieces are clicked by), for move colliders, for ghosts, and for characters.
- `RaycastCollisionModule` has a screen-centre raycaster that returns the hits along the crosshair ray in order of distance. It sees the terrain, click colliders and character click colliders.
- The plot painter accepts only the first hit on the terrain or a move collider within a short range, which in practice is the terrain. Click colliders are passed over. To aim at a floor, take the first hit on the terrain or a click collider and require a surface that faces up. Seen working upstairs.
- A floor piece's click collider top sits slightly above its grid height; allow a small margin when turning a hit into a height level.
- The game has its own collision system for world objects besides Unity physics.
- **Drawing your own geometry:** a mesh handed to Unity to draw each frame, with a material on Unity's built-in shader `Hidden/Internal-Colored`, needs no objects in the world. Seen working.

## 15. Seasons

All from the code of the demo, Alpha 6.0.5. This section was not compared with the released game.

- `SeasonsModule` gives the current season (four of them).
- When winter starts, the crop module destroys every crop, and fields refuse sowing until winter ends.
- The wild plants the forage module spawns daily depend on season and biome, with none in winter.
- Harvest refill timers ignore the season.

## 16. How each mod hooks in

All of them start the same way. BepInEx creates the plugin's `Plugin` class, which reads the settings, checks through `GameAccess` that the parts of the game it relies on are still there, and applies its patches. `RegisterModPatch` then puts the plugin's mod in the game's own list for every world.

### Geoland.Planting

- **What it does:** a key (V by default) switches planting mode on. With a plantable item selected (berries, cotton or fiber), a ghost previews the spot aimed at and a click plants the matching wild plant there for one of the item.
- **Where it hooks in:** the three private click handlers of `PlayerActionModule`. `PlantClickPatch` takes the "use item" click while planting mode is on and a plantable item is selected, so the item is not also used the normal way. `SwallowClickPatch` skips the held and released halves of that click. Every other click is passed on untouched.
- **Why there:** it is the one place every world click goes through, before the selected item's action sees it.
- **Aiming:** the aim point is found by walking along the view ray and asking the height module for the terrain under each step. It is therefore always on the ground, never on a building in the line of sight.
- **Placing:** the plant is spawned through `WorldObjectModule` with the same two calls the game's wild-plant spawner uses, and paid for through the player's inventory. A planted object is an ordinary one: it can be harvested, grows back and is saved with the world. Since 0.8.2 a new plant is emptied and its refill timer started, as the game does for an object the player builds; left full, it would hand back at once more than the one item it cost. Seen working in the demo (0.8.2): each plant started empty and grew its first crop.
- **Preview:** the game's own ghost, with the building outline where the plant may go and the demolishing outline where it may not.
- The table of which item plants what is in code on purpose: each pair was checked against the game's object definitions.
- **The key** (`PlantingMod`): read straight from the keyboard, and ignored while a text field is active, a menu is open or Ctrl is held (since 0.8.4).
- **Alpha 7.0.6:** versions 0.8.3 and 0.8.4 were made for the released game. They load there cleanly. Seen working in Alpha 7.0.6 (0.8.4): a berry bush and a fiber bush planted with the key. Not yet seen there: wild cotton, a new plant's first crop, a refused spot. From the code: the released game has sapling items of its own that grow into a bush and a berry bush. This plugin does not use them.

### Geoland.Harvest (for the demo only)

- **Not part of library release 0.3.0.** Geoland.Harvest was written for the demo, Alpha 6.0.5, and everything below describes it there. From the code: the released game has Farm work orders of its own for berries, fiber and honey (section 8). This plugin cannot be built for the released game and has not been tried there. Its source stays in the repository for reference, and library release v0.2.0 holds the last build.
- **What it does:** adds work orders to the Farm plot, one per item (Gather Berries, Collect Honey, Collect Wax, Gather Fiber, Gather Bush Wood, Gather Wild Cotton). A farm worker harvests the objects that stand inside the farm.
- **Data** (`GameDataPatch`, `HarvestCatalog`): as the game parses its data, the plugin adds one villager-task recipe per item, and gives each harvestable definition a tracking key and standing spots for each item it yields. Trees and crops have both in the game's data; bushes and hives have neither. The catalog reads the game's own definition files, so nothing about particular bushes or hives is hard-coded, and it reads them early because recipes are parsed first. The wild bee nest and the giant berry bush are left to the player.
- **The Farm's list** (`FarmWorkOrdersPatch`): the orders are appended to the Farm's fixed list. The Farm was chosen because harvesting plants is what its workers already do.
- **Titles** (`WorkOrderTitlePatches`): patches in front of the language table's four functions answer for the plugin's own work orders only.
- **Adapters:** an object with no adapter, such as a beehive, gets the plugin's own (`HarvestTaskAdapter`) when it is created and loses it when it is destroyed (`HarvestableLifecyclePatches`). Bushes and wild cotton already carry the game's adapter for choppable objects, and only one is allowed, so that adapter's five methods are patched to answer for harvest tasks too (`ChoppableAdapterPatches`). For anything else, every tree and rock included, the game's own answer stands. Since 0.9.1 each of these patches catches its own errors, because the planner asks about every tree and rock and an error must not reach it.
- **Timing** (`WorldStartedPatch`): adapters must be registered as objects are created, which is before the "world loaded" call. The plugin therefore also listens for the villager work module being built.
- **One order per item** (`HarvestWork`): because of the planner's rules in section 8, each order's recipe lists one item, and the order is judged by that item alone. The plugin keeps its own note of which items were taken from an object the game still calls full. When the last item is taken, the object is emptied and refills the game's own way. Whenever the game itself empties or refills an object, the note is dropped. The notes are in memory only; after loading, a full object offers all its items again. Since 0.9.1 the villager's room is checked before the hand-over, because the game's hand-over puts in what fits and the rest is lost: an item is taken whole or stays on the object whole. From the code; not yet seen working.
- **One visit takes everything that fits** (`HarvestWork`, since 0.9.0; a setting, off by default): when the order's own item has been handed to the villager the game's way, the object's other items are put straight into the villager's inventory, each only if all of it fits. What does not fit stays on the object for a later visit. Why straight into the inventory: the game's hand-over of work output accepts only the items the work order's recipe lists and discards anything else. And listing them in the recipe would make the planner demand carrying room for all of them before sending anyone, which is the rule that led to one recipe per item. Items taken along do not count against their own order's target, so a store can go over it. The setting `TakeEverythingThatFits` switches this on. Seen working in 0.9.0: a worker clearing a whole bush in one visit.
- **Picking by hand** (`HandHarvestPatch`, since 0.9.0): the game's harvest call gives everything the kind of object yields, so an object a villager had partly collected would give the taken items a second time. The list of what is yielded belongs to the kind of object, not to the one object. A patch around the harvest call swaps in a list of only what is left for that one harvest and puts the full list back afterwards, whether the harvest succeeded or not. Seen working in 0.9.0.
- **Old saves** (`SavedNamesPatch`): the plugin's recipes had other internal names in earlier versions. A patch in front of the order book module's load translates them so a farm keeps its settings. Seen working: a save with thirty work orders under the old names loaded with every order's mode and amount unchanged, and the next save held the new names.

### Geoland.PlotLevels

- **What it does:** lets an upstairs floor belong to a different plot than the ground below, so the bedrooms of a Home can sit above a shop. With the plot painter out: K picks the plot aimed at, a click on an upstairs floor gives it to that plot from that height up, and the erase button hands the floor back to the ground plot.
- **Data** (`LevelMap`, `PlotLevel`): the game's flat grid is left exactly as it is and means "ground level". The plugin adds, per cell, a short list of upper levels. A position belongs to the highest level at or below it, and to the ground plot when there is none. Whenever a level changes, the plugin raises the game's "plot shapes changed" event for the plots that gained or lost space. Since 0.5.2 a patch that runs just before that announcement (`PlotEmptiedPatch`) removes the levels of any plot in it that has no ground cells left, so objects upstairs are filed under the plot that is there now and not under one about to be destroyed. Seen working in the demo (0.5.2).
- **The one lookup hook** (`PlotLookupPatch`): a patch after `PlotModule.GetPlot` answers with the level's plot when a level covers the position. Nothing else in the game is told about levels.
- **Saving** (`LevelSavePart`, `SaveRegistrationPatches`): the levels are one more save part, added just before the plot module adds its own, and read from the zip by the plugin itself so saves without the file load quietly. Since 0.5.2 the part catches its own errors while saving and writes the levels of the last good save instead.
- **Painter** (`PainterAim`, `PainterBrush`, `PainterPatches`): after the painter has worked out its brush, the plugin looks along the same ray, accepts the top of a building piece, and puts the brush on that floor using the painter's own brush. The "apply the brush" step is taken over for a stroke that began upstairs. A stroke that began on the ground floor or the terrain runs as the game made it. Since 0.5.2 a stroke stays on the kind of floor it began on, because the game chooses a stroke's plot once, at the press: a stroke begun upstairs does nothing while the brush is off the upstairs floors, and a stroke begun on the ground does nothing on one. Seen working in the demo (0.5.2).
- **Strokes** (`PlotLevelsMod`): a stroke that starts on a section already painted on that floor extends it. On bare floor the picked plot is used, because a new plot cannot be created upstairs: a plot needs ground cells to exist.
- **Overlay** (`LevelOverlay`): outlined tiles in the plot's colour on every cell with an upper level, and a paler preview of the brush. Plain geometry drawn each frame; nothing is added to the world.
- **Limits:** the plot must already exist on the ground. Single-player only. Nothing less than a set height above the terrain ever becomes an upper level. Loaded without the plugin, a save ignores the levels and upstairs objects fall back to the ground plot.
- **Alpha 7.0.6:** version 0.5.3 was rebuilt for the released game, with one call changed to match it (section 7). It loads there cleanly. Seen working in Alpha 7.0.6 (0.5.3): a bedroom above a bakery, its upstairs floor painted for a home, and the beds up there counting for that home. Not yet seen there: erasing upstairs, and levels kept across saving and loading. From the code: the plot lookup and the save parts are unchanged, and the other hooks this plugin uses are still there.
- If the painter's private parts change, levels already in a save are still honoured but cannot be edited. If the save hooks are missing, the plugin switches itself off completely: levels that cannot be saved must not be made.

### Geoland.RecruitWishes

- **What it does:** once the game's fixed list of joining prices is used up, each traveler asks for a wish of their own instead of the repeated last price.
- **Where it hooks in:** `WishedPricePatch` runs after `GetNPCsToConvince` and swaps the last price for the traveler's wish, only where that last price has already been paid once. `WishPaidPatch` runs before `ConvinceNPC` and swaps a paid wish back for the game's last price, so the game's record of used prices stays exactly as it would be without the plugin.
- **Why there:** those two functions are the only way in and out of the join panel.
- A wish is worked out from the traveler's ID number and nothing else, so it should stay the same across saving and loading. Seen staying the same as far as the author has tried. Nothing is written to the save. Each traveler's wish is made once and the same list object handed out every time, because the game compares prices by reference.
- The pool of wishes is read from the settings when a world has loaded, since item names can only be checked against a loaded world.
- **Alpha 7.0.6:** version 0.2.2 was rebuilt for the released game with no change in the code. It loads there cleanly; nothing else of this plugin has been seen in the released game yet, because in the author's world the game's own list of prices was not yet used up when the mods were tested. From the code: nothing about joining prices changed in the game's traveler code.

### Geoland.Mines

- **What it does:** a Tree Stake that stands on a Miner Zone is a mine. The plugin keeps one of the game's own rocks standing in it, and places a new one some time after the last was mined out. Since 0.2.0 a mine is of a kind, stone or copper. A copper mine gets one of the game's copper ore objects instead. The Miner Zone's villagers mine a stone mine with the game's own "Mine Rocks" order and a copper mine with its "Mine Copper" order. A Tree Stake on any other plot is left alone.
- **Where it runs** (`MinesMod`): almost everything runs from the game's "world loaded" and "every frame" calls. The frame call compares the clock, and about once a second lets `MineKeeper` look at the mines. It also asks whether the switch key went down.
- **Its own patches** (`SaveRegistrationPatches`, since 0.2.0): three, all for the save part, and the same three hooks Geoland.PlotLevels uses. One on the plot module's constructor adds the part to the world's save module. One on the plot module's destroy call takes it out. One on the start of loading notes which save file is being loaded. Until 0.2.0 the plugin had no patches beyond the shared ones.
- **How a mine is recognised** (`MineKeeper`): the plot module's tracker files every Tree Stake under the plot it stands on. The plugin asks the tracker for each Miner Zone's list of stakes. The world's objects are never searched. The plugin acts only for the host of a multiplayer game, because the tracker gives a guest no lists.
- **How "empty" is decided:** by the stake's own answer to "what grows in you". If the stake holds anything, a rock, a copper rock, a sapling or a tree, it is left alone. If it holds nothing, the wait for the mine's kind starts. The plugin keeps no list of rocks.
- **Placing** (`MineKeeper`, `GameAccess`, `CopperChoice`): when the wait is over, the object is spawned with the world object module's own spawn call and handed to the stake with the same public call the game uses for a sapling. When it is mined out the stake answers with nothing again. A rock goes where the game would put the stake's sapling; the offset to that place is read from a private part of the game. A copper ore object is larger, so it is placed with its centre on the stake's centre, worked out from the two sizes: the three by three object on the stake's own corner cell, the two by two object one cell in with a fine offset of half a cell, which the game's position type allows.
- **The kind** (`MineKind`): the plugin's own note per mine, kept by the stake's object ID. Every mine is stone until it is switched.
- **The switch key** (`MinesMod`, `MineKeeper`): N by default. The plugin asks the world object module which objects the crosshair ray passes through, with the reach the game's hand actions have, and takes the nearest that is a mine's stake or the object a mine's stake holds. The rock or copper rock standing in the mine is removed with the world object module's destroy call, which drops nothing, and the wait for the new kind starts. A sapling or a tree in the stake is left alone. The key is read as the other plugins read theirs, and is ignored while a text field is active or a menu is open.
- **Saving** (`MineSavePart`, `MineSaveData`): the kinds are one more save part, a file that lists only the mines that are not stone, each with the stake's object ID, its position and the kind. While there is none, the part tells the game it writes nothing, and the save holds no file of the plugin's. The file is read from the zip by the plugin itself, so saves without it load quietly. After loading, an entry counts only if a stake with that ID still stands at that position on a Miner Zone; the others are dropped. The game saves the link between a stake and what it holds itself. Only the wait is not saved: a stake found empty after loading waits the whole time again.
- **Without the plugin:** the game ignores the file, and the first save made without the plugin no longer contains it. What stands in the stakes stays, as ordinary objects of the game.
- **If the save hooks are missing** after a game update, or the part is not in place for a world, every mine stays stone and the switch key is off. A kind that would be forgotten at the next load must not be made.
- **Which rock** (`RockChoice`): a setting names one of the game's five rocks, or `random`, which draws a one-cell rock afresh each time. **Which copper** (`CopperChoice`): a setting names one of three copper ore objects. The outcrops are left out on purpose: one never empties, so the mine's wait would never start again. Every name is checked against the running game's list of objects when a world has loaded, and against the tracking key the order looks for.
- **The wait** is counted in the simulation's ticks, so it stops while the game is paused. Stone and copper each have their own.
- **The look** (`MineLook`, since 0.2.1): a mine's Tree Stake is shown as a hole with a ring of small rocks. Everything is done in memory on the clone of the stake's model that belongs to that one stake, never on the prefab, and nothing is saved. The part of the model that draws the stake is hidden; the stake's click box is made by the game apart from the model, so it can still be aimed at. The hole is a decal projector of the plugin's own, using the game's round shadow decal material, found by name among the loaded materials. The ring is twelve small copies of a rock's model, loaded the way the game loads a model: the smallest stone rock for a stone mine, the chosen copper rock for a copper mine. Every collider of a copy is removed, so the copies are only looks, and their renderers get the same light-layer fix the game gives every model it copies. A stake's model is made late and by distance, so the look is put on when the world object module's "model loaded" event names a mine's stake, when the plugin first records a stake as a mine, and when a mine is switched. When a stake stops being a mine the look is taken away and the stake shown again. From the code: the copies do not turn white in winter, because the game's season look acts on world objects only. The listening stops when the next world loads, since the game has no "world ended" call for a mod. No patch is needed for any of this.
- **Errors:** one mine that cannot be kept is left alone for the rest of that world's session and the others go on. If the whole look fails, the plugin stops for that world. A switch that fails is written to the log and the player is told; the key stays on. An error while the key itself is being read switches the key off for that world, and the mines go on.
- **Seen working in Alpha 7.0.6** (0.2.0, in a new world): a Tree Stake on a Miner Zone getting its stone rock after the wait. Eight stakes on one Miner Zone. Mines switched between stone and copper with the key, back and forth, with the notice. Copper rocks appearing after the wait. Villagers mining in the mines. One stone rock and three copper rocks mined out and the wait starting again. A standing copper rock taken away by a switch, once. The copper setting was the default, `copperOreA`. Seen later, also on Alpha 7.0.6: the kinds still there after saving and loading. Seen on 2026-12-18 (0.2.1): mines shown as a hole with a ring of small rocks.
- **Seen working in the demo** (0.1.0, with the rocks broken by the player by hand): stakes on a Miner Zone found through the tracker, the rock placed after the wait, the stake answering "empty" once its rock was broken, and the next rock placed, six times in a row at one stake.
- **From the code, not yet seen in play:** the rock still linked to its stake after saving and loading. A world loaded with the plugin removed. `copperOreB` and `copperOreC`, and with the second the fine offset. The `random` choice. A two-cell rock, `rockA` or `rockB`, in a stake: according to the game's data it lies inside the stake's three by three cells, half a cell off centre. A sapling sown by hand in a mine. A guest in a multiplayer game. A stake getting its plain look back, and the ring changing at a switch (0.2.1).

## 17. Pitfalls

- **Assuming a key is free, or stays free.** Check the game's bindings first, and again after a game update. G was unbound in the demo and throws the held item in the released game.
- **Expecting a multi-output recipe to be worked for its second output.** The planner judges only the first.
- **Assuming the plot painter aims at what the crosshair is on.** It aims at the terrain.
- **Letting a tool act where the game already has an answer.** The ground floor belongs to the game's flat grid and its painter; plot levels never makes an upper level there.
- **"The level in force at this height" is not "the level that starts at this floor".** Erasing must act on the floor aimed at.
- **Raising game events or notifying the planner before the world has finished loading.**
- **Registering a second adapter on an object that already has one.**
- **Showing notifications from the main menu's world,** where there is no player.
- **Relying on a patch of a very small function.** A function of a few instructions may be inlined into its callers by the runtime, which bypasses the patch. The recipe lookup by name is that small; we patch an earlier, larger step instead.
- **A save part whose file is missing from older saves** logs an error on every load unless the part reads the zip itself.
- **Comparing or rebuilding joining prices by content.** The game finds them by reference.

## 18. Checklist for a new plugin

1. A new folder beside the others, with a project file that imports `Common.props` and so gets the shared source.
2. A `Plugin` class (a BepInEx `BaseUnityPlugin`) that sets up logging through `GameHook`, binds its settings, tells `GameHook` how to create its mod, and calls `GameHook.ApplyPatches`.
3. A `GameAccess` class that looks up every private member by name once, through `GameMembers`, and switches the feature off when one is missing.
4. An `IMod` that resolves the modules it needs when a world has loaded and does its per-frame work in the frame call, both inside error handling.
5. Open every source file with what it is for and how it relates to the game.
6. Log every player action with its position and its result. The log is how problems are diagnosed afterwards.
7. Include no code, data or assets from the game, and leave the game's mod detection alone.
8. Test in a separate copy of the game and a separate world. Every save written with a mod loader present is marked as modded for good.

## 19. Assemblies worth reading

| Assembly | What is in it |
|---|---|
| `Assembly-CSharp` | The game and world orchestrators, the module list |
| `Haven.ModAPI_1.0`, `Haven.Extensions.DionicModLoader`, `Dionic.Game.Mod` | The mod interface, the loader module, mod detection |
| `Dionic.Core` | Grid transforms, layers, utilities |
| `Dionic.Game.Save` | Save parts, the save module, loading, the save description |
| `Dionic.Game.Input`, `Dionic.Game.Keybindings` | Input actions and default bindings |
| `Dionic.Game.RaycastCollision` | The screen-centre raycaster, collision |
| `Dionic.Game.Navigation` | Pathfinding settings |
| `Dionic.Game.Localization` | The language table |
| `Haven.Core.WorldObject` | Objects, definitions, ghosts, placement utilities |
| `Haven.Core.WorldGen.HeightAndBiomes` | Terrain height |
| `Haven.Core.PlayerCharacter`, `Haven.Core.PlayerInventory`, `Haven.Core.PlayerAction` | Player position, inventory, clicks and tools |
| `Haven.Core.Item`, `Haven.Core.Recipe` | Items, containers, recipes |
| `Haven.Systems.VillagerWork`, `Haven.Systems.VillagerWorkBehaviourTree`, `Haven.Systems.OrderBook` | Work plots, adapters, the planner, work orders |
| `Haven.Systems.ResourceHarvest`, `Haven.Systems.ResourceNode`, `Haven.Features.FarmPlant`, `Haven.Features.Forage` | Harvest, chopping, crops, wild plants |
| `Haven.Systems.Plot`, `Haven.Features.PlotPaint`, `Haven.Features.PlotSignAndUI`, `Haven.Systems.PlotStats` | Plots, the painter, signs, stats |
| `Haven.Features.VillagerHome`, `Haven.Features.Sleep` | Homes and beds |
| `Haven.Features.Traveler` | Travelers and joining prices |

The names are those of the demo, Alpha 6.0.5. From the code: in Alpha 7.0.6 some of these assemblies were renamed. The ones for villager work, its behaviour tree and resource harvest now begin with `Haven.Features.` instead of `Haven.Systems.`. If a name in the table is missing, look for it under the other prefix.
