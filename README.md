# Wind Power

Adds a Large Mast Turbine to Survival Log, bigger than the game's wind generators, plus a Small and a Medium you can turn on. They can make power after dark, and the stronger the wind, the more they make. With no wind, as on clear days and in Heavy Smog, they make none. They only go outdoors: the Small in the yard, the Medium and Large in the yard or on the 2F terrace.

- **Small Pole Turbine**: It has three blades and a tail vane on a pole. Its head turns to face the wind. It fits a small furniture spot.
- **Medium Drum Turbine**: an upright rotor of two half drums that catches the wind from any side. It fits a medium furniture spot.
- **Large Mast Turbine**: It has three blades on a mast. Every so often a gust comes through, and the whole top swings round to meet it. It fits a large furniture spot.

Survival Log 1.2 added Small and Medium Wind Generators, so the Small Pole and Medium Drum Turbines are off at first. Turn on `Enabled` in their section if you want them too. The Large Mast Turbine is on, since the game has no wind generator that big. By default the turbines work exactly like the game's generators, with the same wind and the same power for their size: the Small matches the game's Small, the Medium matches its Medium, and the Large makes twice the Medium. What the mod adds is the Large size, the gusts that swing its top round, and a setting for every number.

Each turbine has its own model and icon, and can be dyed like the game's furniture: the olive paint takes the color, and the orange stripes and blades stay as they are. You can also craft one already colored, by picking a dye on its recipe card at the workbench. The rotors speed up and slow down smoothly when the wind changes. On clear days and in Heavy Smog there's no wind at the default settings, so they stand still, the same as the game's generators. Hover over a turbine to see, at its base, what it makes now and how strong the wind is. The weather box on the screen gets a Turbine Wind line too, such as Moderate (50%/100%). The word tells you how strong the wind is, and the percent is how hard it blows compared to full wind. What each word means is under Power below.

All three turbines have a Christmas look. It works like the Christmas looks in the game: pick it in the Renovation tab of Planning Mode. You need the game's free Christmas DLC, Survival Log: Christmas at World's End, and to claim its Christmas Furniture Skins in your save.

The mod comes in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The turbines' names and descriptions follow the game's language pack. The game has no French pack, so French covers only the mod's settings, once you pick it in the Toolkit's `Language` setting.

## Getting them

- Once turned on, the Small Pole and Medium Drum Turbines' recipes show up with the Medium Solar Panel's, when [Main Quest] Assemble Solar Panels begins. By default the Small Pole Turbine Package takes 3 Scrap Metal, 1 Wire and 1 Electronic Components, and the Medium takes 4 Scrap Metal, 2 Wire and 2 Electronic Components.
- The Large Mast Turbine's recipe shows up with the Lead-Acid Battery Pack's, when [Main Quest] Store the Electricity begins. By default its package takes 5 Scrap Metal, 3 Wire, 3 Electronic Components and 1 Stainless Steel Plate.
- A save that is already past those quests gets the recipes when it loads.
- Before the disaster, the Classic Furniture shop sells the turbines too. By default it has 2 Large Mast Turbines for 200, and once turned on, 2 Small Pole Turbines for 50 and 2 Medium for 100. Those are the prices of the game's Small and Medium Wind Generators.
- Turning a turbine off hides its recipe and takes it out of the shops. Turbines you already placed or packed up keep working.
- Taking a turbine down gives back about half of what its package took. The `ReturnPercent` setting changes how much, and each turbine's `Returns` setting can name exactly what it gives back instead.
- On the Mod Manager's Mods screen (0.14.0 or newer), each turbine's materials and what it gives back show as item cards you pick from every item in the game. The screen shows what the recipe is worth, warns when taking the turbine down would give back more than that, and says when the turbine cannot use a list, such as one with exactly the same materials as another recipe.
- **Test buttons**: with Cheat Menu installed, its Mod tests tab shows the wind now and what each turbine makes, the wind for the next 12 hours, and what each turbine takes and gives back. It can also show all the recipes right away, and put one of each turbine package, the materials for each, or one of each dye in your bag. Finish all upgrades gives every placed turbine its three upgrades for free.

## Power

By default a turbine makes the same power as the game's wind generator of its size, and the Large makes twice the Medium. You set each turbine's power, materials, shop price and shop stock yourself (see Settings). At the default power of 10, 20 and 40, a turbine makes:

| Weather | Wind | Small | Medium | Large |
| --- | --- | --- | --- | --- |
| Clear, Frosty/Clear, Cold/Clear, Chilly/Clear and Heavy Smog | 0% | 0 | 0 | 0 |
| Cloudy | 50% | 5 | 10 | 20 |
| Rainy, Continuous Rain, Mild Cold, Moderate Cold and the cold rains | 75% | 7.5 | 15 | 30 |
| Severe Cold and Heavy Rain | 100% | 10 | 20 | 40 |

These are the game's winds. Turn `UseGameWind` off to set each weather's wind yourself under `Weather` instead. Those settings start at the wind earlier versions of the mod used, where clear days still have a light breeze.

The 2F terrace is no different from the yard by default. The `TerraceBonus` setting makes a turbine there make more, such as 20 for 20% more. The terrace has no small spots.

A turbine's `RatedPower` is what it makes in full wind, the wind in Severe Cold and Heavy Rain. The Turbine Wind line in the weather box shows how hard the wind blows compared to that, such as Moderate (50%/100%). A turbine makes its `RatedPower` times that percent, so a Large set to 40 makes 20 at 50%. Here's what each word means:

- **Calm** (0%): clear days and Heavy Smog. The turbines stand still.
- **Light** (1-39%): only with your own `Weather` settings, since the game has no wind this light.
- **Moderate** (40-69%): Cloudy.
- **Strong** (70-94%): rain and the milder cold snaps.
- **Gale** (95% and up): Severe Cold and Heavy Rain.

The wind stays the same for as long as a weather lasts, like it does for the game's generators. With `UseGameWind` off, it rises and falls over the hours around the `Weather` settings, and the `Variation` setting controls how much.

The game shows a wind generator's power at a normal wind of 1, and full wind is 2. So the furniture details and the hover show 20 for a Large turbine set to 40, and the hover then multiplies it by the wind.

With [Power Manager](https://www.nexusmods.com/survivallog/mods/126) 0.4.0 or newer, its `WindMultiplier` setting makes every turbine stronger or weaker, like its `SolarMultiplier` setting does for the solar panels. Hovering over a turbine then shows its Rated number with that setting included, and the wind reading stays as it is. With Power Manager 0.5.0 or newer, its `SmogOutput` setting can also give Heavy Smog some wind, as a share of a Clear day's. A Clear day has no wind while `UseGameWind` is on, so this only does something with it off.

## Upgrades

Click a placed turbine and pick Upgrade. Each turbine has three upgrades, bought one after the other. Each adds 15% of what the turbine makes with no upgrades, so all three make it 45% stronger. The game's Small and Medium Wind Generators can be upgraded too.

| Upgrade | Production level | Small | Medium | Large |
| --- | --- | --- | --- | --- |
| Charge Controller | 2 | 2 Wire, 1 Electronic Components | 1 Scrap Metal, 2 Wire, 2 Electronic Components | 2 Scrap Metal, 3 Wire, 3 Electronic Components |
| Transformer | 3 | 3 Scrap Metal, 3 Wire, 1 Electronic Components | 4 Scrap Metal, 4 Wire, 2 Electronic Components | 5 Scrap Metal, 5 Wire, 3 Electronic Components |
| Flywheel | 4 | 4 Scrap Metal, 2 Plastic Sheet, 1 Stainless Steel Plate | 5 Scrap Metal, 2 Plastic Sheet, 2 Stainless Steel Plate | 6 Scrap Metal, 3 Plastic Sheet, 4 Stainless Steel Plate |

Each upgrade you buy stands at the foot of the turbine. The game's generators cost the same as the mod's turbine of their size. Taking a turbine down gives back a share of what its upgrades cost, set by `ReturnPercent`. Packing or moving a turbine keeps its upgrades.

## Settings

Settings live in `BepInEx\config\com.dev.survivallog.windpower.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. See [CONFIG.md](CONFIG.md) for every setting. Every setting takes effect at once, without restarting the game.

## Save safety

The game saves each turbine as the solar panel of its size, and the mod turns it back into a turbine when the save loads. The game's Wind Generators are saved without their upgrades, and the mod puts those back too. Without the mod, your turbines become solar panels, the game's generators lose their upgrades, and the save still loads.

## Uninstall

A turbine package in a bag or in storage would be lost without the mod, so do this first:

1. Turn on `UninstallPrep` (on the Mods screen, or in the config file while the game is closed).
2. Load your save. Every turbine package, wherever it is, becomes the solar panel package of its size and color, and the shops stop selling turbines. `BepInEx\LogOutput.log` says what was changed.
3. Save the game. Do steps 2 and 3 for each save you want to keep, then quit.

Then delete `WindPower.dll` from the `BepInEx\plugins` folder. To remove its settings too, delete `com.dev.survivallog.windpower.cfg` from `BepInEx\config`.

## Requirements

- Survival Log 1.3.26018.
- BepInEx for Survival Log.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.55.0 or newer. Wind Power does not load without it. It lets settings changed on the Mod Manager's Mods screen take effect without restarting the game.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file. Each turbine's materials and what it gives back when taken down show as item cards with the item's picture and name: pick an item from a list and set how many, with no item ids to look up.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit 0.55.0 or newer. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `WindPower-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-WindPower/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/136).
4. Extract the zip into the game folder. It holds a `BepInEx` folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
   `C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\WindPower.dll`

## Known issues

- Uninstall prep works on the save you load while it is on, so each save you want to keep needs its own load and save before you remove the mod.

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). You can also post in the Posts tab of the mod's Nexus Mods page. When reporting a bug, attach `BepInEx\LogOutput.log`.

To reach me directly, message `exiled.dev` on Discord, you can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

Check out my [Survival Log wiki](https://sldb.core-directive.com/en/) for items, crafting, maps and more.

## License

MIT. Copyright (c) 2026 AnExiledDev. See [LICENSE](LICENSE).
