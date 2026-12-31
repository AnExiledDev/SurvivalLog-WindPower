# Wind Power settings

Settings live in `BepInEx\config\com.dev.survivallog.windpower.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

## SmallTurbine, MediumTurbine and LargeTurbine

Each turbine has its own section, `[SmallTurbine]`, `[MediumTurbine]` and `[LargeTurbine]`, with the same six settings. On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` and `Returns` show as item cards you pick from every item in the game, and the screen says when the turbine cannot use a list.

| Setting | Small default | Medium default | Large default | What it does |
| --- | --- | --- | --- | --- |
| `Enabled` | `false` | `false` | `true` | Whether the turbine can be crafted and bought. The Small and Medium start off because the game now has its own Small and Medium Wind Generators. When off, the turbine's recipe is hidden and the shops stop selling it. Turbines you already placed or packed up keep working. |
| `RatedPower` | `10` | `20` | `40` | The power the turbine makes in full wind (100%, the wind in Severe Cold and Heavy Rain). While `UseGameWind` is on, calmer weather gives a share of it: none on clear days or in Heavy Smog, half when it's cloudy, three quarters in rain. With it off, the `Weather` settings decide the share. The Small and Medium defaults are what the game's Small and Medium Wind Generators make. Any value from `1` to `200`. |
| `Materials` | `20004:3, 20104:1, 20210:1` | `20004:4, 20104:2, 20210:2` | `20004:5, 20104:3, 20210:3, 20373:1` | What crafting the turbine's package takes, written as item id:count pairs split by commas. 20004 is Scrap Metal, 20104 Wire, 20210 Electronic Components and 20373 Stainless Steel Plate. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe, another turbine's included) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. Taking the turbine down gives back a share of these (see `Returns` and `ReturnPercent`). |
| `Returns` | blank | blank | blank | What taking the turbine down gives back, written like `Materials`. Leave it blank to give back the `ReturnPercent` share of its materials, or write `none` to give nothing back. A list gives back exactly those items, and they can be any items in the game. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, or an item that does not exist) gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `ShopPrice` | `50` | `100` | `200` | What the Classic Furniture shop asks for the turbine before the disaster. The game's Small Wind Generator costs 50 there and the Medium 100. Any value from `0` to `9999`. |
| `ShopStock` | `2` | `2` | `2` | How many of the turbine the Classic Furniture shop has for sale before the disaster. `0` takes them off the shelves. A shop that already has more than this is brought down to it, and turbines you already bought stay yours. Any value from `0` to `20`. |

## Wind

| Setting | Default | What it does |
| --- | --- | --- |
| `UseGameWind` | `true` | The turbines feel the same wind as the game's Wind Generators: still on clear days and in Heavy Smog, 50% when it's cloudy, 75% in rain and the milder cold snaps, and 100% in Severe Cold and Heavy Rain. Turn it off to set each weather's wind yourself under `Weather`. |
| `TerraceBonus` | `0` | How much more power a turbine makes when it stands on the 2F terrace, in percent. `0` means the terrace is no different from the yard. Any value from `0` to `100`. |
| `Variation` | `30` | How far the wind rises and falls within one weather, as a percent of that weather's average. Only used while `UseGameWind` is off, since the game's wind stays the same for as long as a weather lasts. The wind picks up and dies down over the hours, the same for every turbine, and over a few days it averages out to that weather's setting under `Weather`. `0` keeps the wind steady. Any value from `0` to `60`. |

## Weather

How hard the wind blows in each weather, as a percent of full wind. These only count while `UseGameWind` is off. The defaults are the wind earlier versions of the mod used. A turbine makes its `RatedPower` times this, and `Variation` moves it up and down over the hours. `100` is full wind and `0` is still air, where the turbines stand still. Weathers that differ only in rain share one setting. Each is any value from `0` to `200`.

| Setting | Default | Weather |
| --- | --- | --- |
| `HeavySmog` | `0` | Heavy Smog. While this is 0, Power Manager's `SmogOutput` setting can give it some wind, as a share of `Clear`. |
| `ColdClear` | `10` | Frosty/Clear, Cold/Clear and Chilly/Clear |
| `Clear` | `12` | Clear |
| `Cloudy` | `20` | Cloudy, and any weather a game update adds |
| `Rainy` | `35` | Rainy |
| `ContinuousRain` | `45` | Continuous Rain |
| `MildCold` | `55` | Mild Cold and Mild Cold Rain |
| `HeavyRain` | `75` | Heavy Rain |
| `ModerateCold` | `80` | Moderate Cold and Moderate Cold Rain |
| `SevereCold` | `100` | Severe Cold and Severe Cold Rain |

## Dismantle

| Setting | Default | What it does |
| --- | --- | --- |
| `ReturnPercent` | `50` | How much of a turbine's materials taking it down gives back, as a percent of its recipe. `50` is about half, like the game's furniture: the Large Mast Turbine gives back 3 Scrap Metal, 2 Wire and 1 Electronic Components. `0` gives nothing back and `100` gives back everything. A turbine whose `Returns` list is filled in gives back that list instead. Any value from `0` to `100`. |

## Upgrades

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Adds an Upgrade button to every wind turbine, the game's Small and Medium Wind Generators too. Turning this off takes the button away. Turbines you already upgraded keep their upgrades. |
| `ChargeControllerPower` | `15` | How much power the first upgrade adds, in percent of what the turbine makes with no upgrades. Any value from `0` to `200`. |
| `TransformerPower` | `15` | The same for the second upgrade. |
| `FlywheelPower` | `15` | The same for the third upgrade. |

## SmallUpgrades, MediumUpgrades and LargeUpgrades

What each upgrade costs, one section for each turbine size. The game's Small Wind Generator uses `[SmallUpgrades]` and its Medium uses `[MediumUpgrades]`.

| Setting | Small default | Medium default | Large default | What it does |
| --- | --- | --- | --- | --- |
| `ChargeControllerMaterials` | `20104:2, 20210:1` | `20004:1, 20104:2, 20210:2` | `20004:2, 20104:3, 20210:3` | What the upgrade costs, written like a turbine's `Materials`. `none` makes it free. |
| `ChargeControllerLevel` | `2` | `2` | `2` | The Production level the upgrade needs, from `0` to `5`. `0` needs none. |
| `TransformerMaterials` | `20004:3, 20104:3, 20210:1` | `20004:4, 20104:4, 20210:2` | `20004:5, 20104:5, 20210:3` | The same for the second upgrade. |
| `TransformerLevel` | `3` | `3` | `3` | The same for the second upgrade. |
| `FlywheelMaterials` | `20004:4, 20103:2, 20373:1` | `20004:5, 20103:2, 20373:2` | `20004:6, 20103:3, 20373:4` | The same for the third upgrade. 20103 is Plastic Sheet. |
| `FlywheelLevel` | `4` | `4` | `4` | The same for the third upgrade. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove the mod, then load your save. Every turbine package in the save, whether it's in a bag, in storage or on the floor, becomes the solar panel package of its size and color, and the shops stop selling turbines. Turbines you have placed, or packed back up where they stood, are already saved as solar panels, so they need nothing. The game's Wind Generators stay, without their upgrades. Save the game, quit, and remove `WindPower.dll`. `BepInEx\LogOutput.log` says what was changed. Turning it off again does not turn the packages back. |
