using System;
using System.Collections.Generic;
using System.Linq;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppInterop.Runtime.InteropTypes;
using ExiledToolkit;
using ExiledToolkit.Game;
using WindPower.Core;
using Il2CppDictionary = Il2CppSystem.Collections.Generic;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;

namespace WindPower.Adapters;

/// <summary>
/// Writes the turbines' rows and text into the game's tables once they are loaded, then rebuilds the game's lookups
/// that were made from them, and brings the turbines into a run: the quest rewards that show the solar panels and
/// batteries show the turbines too, the two quests say so, and the shops before the disaster sell them. It writes again
/// when the game loads a table afresh or a setting changes, over its own rows where they already are. When the game
/// shows a recipe or loads a save, it also shows a turbine's recipe to a player who was already shown the recipe it
/// comes with (see <see cref="RecipeWakes"/>). Each write is
/// reported to Exiled's Toolkit, so Mod Manager can tell which mod changed what.
/// </summary>
internal sealed partial class TurbineTables
{
    private const float CheckSeconds = 1f;
    private const double RevealPollSeconds = 5;

    /// <summary>Every row of our turbines, with upgrades and without. The game's generators can't be dyed.</summary>
    private static readonly int[] DyeableIds = TurbineUpgrades.All.Where(target => target.Kind != null).SelectMany(target => target.UpgradedRows.Prepend(target.Furniture)).ToArray();

    // The six row tables, the reward sets, the quests, the shop lists, and the English, Chinese and pack text.
    private const int Watched = 12;

    private readonly Action<string> _log;
    private readonly IntPtr[] _seen = new IntPtr[Watched];
    private readonly IntPtr[] _applied = new IntPtr[Watched];
    private readonly List<Reveal> _reveals = new();
    private readonly RevealGate _revealGate = new(RevealPollSeconds);
    private HashSet<IntPtr> _ours = new();

    /// <summary>
    /// The turbines whose rows the last write added. A save only turns back into these: a turbine whose rows were
    /// skipped would have an id the game cannot create, so it stays the solar panel it was saved as and keeps its
    /// marker until a later load can add it.
    /// </summary>
    public static IReadOnlyList<TurbineKind> Written { get; private set; } = Array.Empty<TurbineKind>();
    private IReadOnlyList<TurbineSettings>? _appliedSettings;
    private float _nextCheckAt;

    public TurbineTables(Action<string> log)
    {
        _log = log;
    }

    public void Tick(float now)
    {
        if (_revealGate.IsDue(now, RecipeWakes.Count, RecipeWakes.IsPolling)) ShowRecipes();

        if (now < _nextCheckAt) return;

        _nextCheckAt = now + CheckSeconds;

        var config = GameSingleton.Existing<ConfigManager>();
        var text = GameText.Of(config);

        if (config == null || text == null) return;

        KeepDyeable(config);

        var tables = new Tables(config);

        if (!tables.HasRows) return;

        tables.Pointers(_seen, text);

        var settings = WindSettings.Current;
        var upgrades = WindSettings.Upgrades;

        if (ReferenceEquals(settings, _appliedSettings) && ReferenceEquals(upgrades, _appliedUpgrades) && _seen.AsSpan().SequenceEqual(_applied)) return;

        // Marked as applied only once the write is through, so one that fails partway is tried again at the next check.
        Write(config, tables, text, settings, upgrades);
        _seen.CopyTo(_applied, 0);
        _appliedSettings = settings;
        _appliedUpgrades = upgrades;
    }

    private void Write(ConfigManager config, Tables tables, GameText text, IReadOnlyList<TurbineSettings> settings, UpgradeSettings upgrades)
    {
        var views = ViewsOf(tables);

        // Our rows from the last write, where they still are: a table loaded afresh has none of them.
        var before = _ours;

        _ours = new HashSet<IntPtr>();

        foreach (var kind in TurbineRows.All)
        foreach (var ids in Dyes.All.Select(dye => Dyes.Ids(kind.Ids, dye)).Prepend(kind.Ids))
        foreach (var (table, id) in RowsOf(ids))
            views[table].Keep(id, before, _ours);

        foreach (var id in TurbineUpgrades.All.SelectMany(target => target.UpgradedRows))
        {
            views[Table.Furniture].Keep(id, before, _ours);
            views[Table.Electrical].Keep(id, before, _ours);
        }

        WriteLines(text, TurbineRows.SharedLines);

        var written = new List<(TurbineKind Kind, TurbineSettings Settings, int[] Materials)>();
        var items = tables.Items!;
        var recipes = tables.Recipes!;
        var choices = TurbineChoices.Of(settings, items.ContainsKey, list => RecipeUsing(recipes, list, recipe => _ours.Contains(recipe.Pointer)));

        for (var i = 0; i < TurbineRows.All.Count; i++)
        {
            var kind = TurbineRows.All[i];
            var wanted = settings[i];
            var (_, materials, problem, back, returnsProblem, _, _) = choices[i];

            if (problem != null) _log($"{kind.Name}: {problem.Log}, so it takes its default materials");

            if (returnsProblem != null) _log($"{kind.Name}: {returnsProblem.Log}, so taking it down gives back {wanted.ReturnPercent}% of its materials");

            var plan = TurbineRows.Plan(kind, materials, wanted.ShopPrice, back, wanted.Enabled, wanted.RatedPower);
            var problems = TurbineRows.Problems(plan, (table, id) => views[table].SlotAt(id, _ours), list => RecipeUsing(recipes, list, recipe => _ours.Contains(recipe.Pointer)));

            if (problems.Count > 0)
            {
                foreach (var reason in problems) _log($"cannot add the {kind.Name}: {reason}");

                continue;
            }

            WriteLines(text, plan.Lines);

            var refused = new List<string>();

            foreach (var row in plan.Rows) refused.AddRange(views[row.Table].Write(row, _ours));

            foreach (var reason in refused) _log($"{kind.Name} field not set: {reason}");

            WriteDyed(kind, materials, wanted.Enabled, views, recipes, text);
            written.Add((kind, wanted, materials));
        }

        Written = written.Select(done => done.Kind).ToList();

        // The game's generators take upgrades too, so this runs even when none of ours could be added.
        Step("upgrades", () => WriteUpgrades(config, tables, views, settings, upgrades));

        if (written.Count == 0) return;

        // The recipe lookup is built once from the recipe table, and the "where to get it" lookups rebuild themselves
        // when this one is empty.
        config.InitProductionListMap();
        config._furnitureToPackageItems = null;
        // The colored recipe lookups rebuild themselves when this is empty.
        config._dyedRecipeToBase = null;

        // A turned-off turbine keeps its rows, so ones already placed or packed still work, but the game hides its
        // recipe (IsUseable), and it drops out of the quest rewards, the quest text and the shops.
        var kinds = written.Select(done => done.Kind).ToList();
        var enabled = written.Where(done => done.Settings.Enabled).Select(done => done.Kind).ToList();

        Step("quest rewards", () => AddToRewards(tables.RewardSets, kinds, enabled));
        Step("quest text", () => AddToQuests(tables.Events, kinds, enabled, text));
        Step("shop lists", () => AddToShops(tables.Shops, written.Select(done => (done.Kind.Ids.Furniture, done.Settings.Enabled ? done.Settings.ShopStock : 0)).ToList()));
        ShopStock.Restock();
        KeepReveals(recipes, enabled);

        foreach (var (kind, wanted, materials) in written)
        {
            var ids = kind.Ids;

            _log($"{kind.Name} added: item {ids.Item}, furniture {ids.Furniture}, recipe {ids.Recipe}, power row {ids.Electrical}; rated {wanted.RatedPower}, materials {MaterialText(materials)}, price {wanted.ShopPrice}, stock {wanted.ShopStock}{(wanted.Enabled ? "" : "; turned off, so it can't be crafted or bought")}");
        }
    }

    /// <summary>
    /// Writes a turbine's colored packages, one for each dye whose solar panel rows are there to copy. A dye that
    /// cannot be written is left out and the others still are: the plain turbine works without them.
    /// </summary>
    private void WriteDyed(TurbineKind kind, int[] materials, bool isCraftable, Dictionary<Table, ITableView> views, Il2CppDictionary.Dictionary<int, Config_ProductionList> recipes, GameText text)
    {
        var skipped = new List<string>();

        foreach (var dye in Dyes.All)
        {
            var plan = new TurbinePlan(Dyes.Rows(kind, dye, materials, isCraftable), Dyes.Lines(kind, dye));
            var problems = TurbineRows.Problems(plan, (table, id) => views[table].SlotAt(id, _ours), list => RecipeUsing(recipes, list, recipe => _ours.Contains(recipe.Pointer)));

            if (problems.Count > 0)
            {
                skipped.Add($"{dye.Name.En} ({string.Join("; ", problems)})");

                continue;
            }

            WriteLines(text, plan.Lines);

            foreach (var row in plan.Rows)
            foreach (var reason in views[row.Table].Write(row, _ours))
                _log($"{dye.Name.En} {kind.Name} field not set: {reason}");
        }

        if (skipped.Count > 0) _log($"the {kind.Name} cannot be crafted in these colors: {string.Join(", ", skipped)}");
    }

    /// <summary>
    /// Puts the turbines' prefab names on the game's list of furniture that can be dyed, which it loads once a run
    /// starts, and makes the game rebuild its lookup from it. A dozen lookups a second while they are there.
    /// </summary>
    private void KeepDyeable(ConfigManager config)
    {
        var names = config._dyeableResNames;

        if (names == null) return;

        var stale = false;

        foreach (var kind in TurbineRows.All)
            if (!names.Contains(kind.ResName)) stale |= names.Add(kind.ResName);

        // A lookup built before our rows were written lacks them too.
        var ids = config._dyeableFurnitureIds;
        var furniture = config._Config_Furniture_Dict;

        if (ids != null && furniture != null && config._dyeableSourceDict?.Pointer == furniture.Pointer)
            foreach (var id in DyeableIds)
                if (furniture.ContainsKey(id) && !ids.Contains(id)) stale = true;

        if (!stale) return;

        // The game rebuilds its list of dyeable ids when this no longer points at the furniture table.
        config._dyeableSourceDict = null;
        _log("the turbines can be dyed");
    }

    /// <summary>
    /// Adds each turned-on turbine's recipe to the quest rewards that show its solar panel or battery, and takes a
    /// turned-off one's back out.
    /// </summary>
    private void AddToRewards(Il2CppDictionary.Dictionary<int, Config_RewardSet>? sets, IReadOnlyList<TurbineKind> kinds, IReadOnlyList<TurbineKind> enabled)
    {
        if (sets == null || sets.Count == 0) return;

        foreach (var setId in kinds.SelectMany(kind => kind.RewardSets).Distinct())
        {
            if (!sets.ContainsKey(setId))
            {
                _log($"reward set {setId} is missing, so it does not show a turbine's recipe");

                continue;
            }

            var set = sets[setId];
            var ours = kinds.Where(kind => kind.RewardSets.Contains(setId)).Select(kind => kind.Ids.Recipe).ToList();
            var recipes = enabled.Where(kind => kind.RewardSets.Contains(setId)).Select(kind => kind.Ids.Recipe).ToList();
            var next = Unlocks.Recipes(ToArray(set.ShowProductionList), ours, recipes);

            if (next != null) set.ShowProductionList = RowFields.ToList(next);

            Claims.AddedTo(Plugin.Guid, nameof(Config_RewardSet), setId, nameof(Config_RewardSet.ShowProductionList), recipes);
        }
    }

    /// <summary>
    /// Adds each turned-on turbine's line at the end of its quest's text, in every text table and in the quest row
    /// itself, and takes a turned-off one's line back out.
    /// </summary>
    private void AddToQuests(Il2CppDictionary.Dictionary<int, Config_Event>? events, IReadOnlyList<TurbineKind> kinds, IReadOnlyList<TurbineKind> enabled, GameText text)
    {
        if (events == null || events.Count == 0) return;

        var done = new List<TurbineKind>();

        foreach (var kind in kinds)
        {
            if (!events.ContainsKey(kind.Quest))
            {
                _log($"quest {kind.Quest} is missing, so its text does not mention the {kind.Name}");

                continue;
            }

            var quest = events[kind.Quest];
            var key = string.IsNullOrEmpty(quest.EventDes) ? kind.QuestKey : quest.EventDes;

            Func<string?, string, string, string?> change = enabled.Contains(kind) ? Unlocks.WithLine : Unlocks.WithoutLine;

            text.Change(key, kind.QuestLine, (line, part) => change(line, part, "\n"));

            if (change(quest.EventDes_Local, kind.QuestLine.Zh, "\\n") is { } local) quest.EventDes_Local = local;

            done.Add(kind);
        }

        foreach (var (quest, lines) in Unlocks.QuestLines(done, enabled.Contains))
            Claims.AddedTo(Plugin.Guid, nameof(Config_Event), quest, nameof(Config_Event.EventDes_Local), lines);
    }

    /// <summary>Lists each turbine in the shops before the disaster with its stock, or takes it off when its stock is 0.</summary>
    private void AddToShops(Il2CppDictionary.Dictionary<int, Config_ShopFurniture>? shops, IReadOnlyList<(int Furniture, int Stock)> wanted)
    {
        if (shops == null || shops.Count == 0) return;

        var ours = TurbineRows.All.Select(kind => kind.Ids.Furniture).ToArray();

        foreach (var id in TurbineRows.Shops)
        {
            if (!shops.ContainsKey(id))
            {
                _log($"shop {id} is missing, so it does not sell the turbines");

                continue;
            }

            var shop = shops[id];

            if (Unlocks.Shop(ToArray(shop.ItemIdList), ToArray(shop.ItemCountList), ours, wanted) is { } lists)
            {
                shop.ItemIdList = RowFields.ToList(lists.Ids);
                shop.ItemCountList = RowFields.ToList(lists.Counts);
            }

            // A turbine with no stock is not listed. An empty list here takes back what was reported before.
            var stocked = Unlocks.Stocked(wanted);

            Claims.AddedTo(Plugin.Guid, nameof(Config_ShopFurniture), id, nameof(Config_ShopFurniture.ItemIdList), stocked.Select(turbine => turbine.Id));
            Claims.AddedTo(Plugin.Guid, nameof(Config_ShopFurniture), id, nameof(Config_ShopFurniture.ItemCountList), stocked.Select(turbine => turbine.Count));
        }
    }

    private void KeepReveals(Il2CppDictionary.Dictionary<int, Config_ProductionList> recipes, IReadOnlyList<TurbineKind> kinds)
    {
        _reveals.Clear();
        _revealGate.Again();

        foreach (var kind in kinds)
            if (recipes.ContainsKey(kind.Ids.Recipe) && recipes.ContainsKey(kind.RevealedWith)) _reveals.Add(new Reveal(kind, recipes[kind.Ids.Recipe], recipes[kind.RevealedWith]));
    }

    /// <summary>
    /// Shows a turbine's recipe to a player who has the recipe it comes with: a run that was past the quest's start
    /// before the mod was added or updated, or a run whose materials setting changed, since the game remembers a
    /// recipe by its materials.
    /// </summary>
    private void ShowRecipes()
    {
        if (_reveals.Count == 0) return;

        try
        {
            var tool = GameSingleton.Existing<BattleLogicWorld>()?._ToolTableManager;

            if (tool == null) return;

            foreach (var reveal in _reveals)
            {
                if (tool.IsProductionRevealedByRecord(reveal.Ours) || !tool.IsProductionRevealedByRecord(reveal.ComesWith)) continue;

                var ids = new Il2CppInts();

                ids.Add(reveal.Kind.Ids.Recipe);
                tool.AddProductionRecords(ids);
                _log($"{reveal.Kind.Name} recipe shown, since recipe {reveal.Kind.RevealedWith} already is");
            }
        }
        catch (Exception ex)
        {
            _reveals.Clear();
            _log($"cannot show the turbines' recipes in a run you already started, so they wait for the quest: {ex}");
        }
    }

    private void Step(string what, Action step)
    {
        try
        {
            step();
        }
        catch (Exception ex)
        {
            _log($"the turbines' {what} could not be changed: {ex}");
        }
    }

    /// <summary>The id of a recipe other than ours made of these materials in any order, or null.</summary>
    internal static int? RecipeUsing(Il2CppDictionary.Dictionary<int, Config_ProductionList> recipes, IReadOnlyList<int> materials, Func<Config_ProductionList, bool> isOurs)
    {
        var key = TurbineRows.MaterialKey(materials);

        foreach (var pair in recipes)
        {
            var recipe = pair.Value;

            if (recipe == null || isOurs(recipe) || recipe.MaterialList == null || recipe.MaterialList.Count != materials.Count) continue;

            if (TurbineRows.MaterialKey(ToArray(recipe.MaterialList)) == key) return pair.Key;
        }

        return null;
    }

    private static void WriteLines(GameText text, IEnumerable<Text> lines)
    {
        foreach (var line in lines) text.Write(line.Key, line.Line);
    }

    private static string MaterialText(IEnumerable<int> materials) => string.Join(", ", materials.GroupBy(id => id).Select(group => $"{group.Key}:{group.Count()}"));

    private static (Table Table, int Id)[] RowsOf(RowIds ids) => new[]
    {
        (Table.Item, ids.Item),
        (Table.Furniture, ids.Furniture),
        (Table.Electrical, ids.Electrical),
        (Table.Recipe, ids.Recipe),
        (Table.Action, ids.Action),
        (Table.Effect, ids.Effect),
    };

    private static int[] ToArray(Il2CppInts? list)
    {
        if (list == null) return Array.Empty<int>();

        var values = new int[list.Count];

        for (var i = 0; i < values.Length; i++) values[i] = list[i];

        return values;
    }

    private static Dictionary<Table, ITableView> ViewsOf(Tables tables) => new()
    {
        [Table.Item] = new TableView<Config_Item>(tables.Items!, () => new Config_Item()),
        [Table.Furniture] = new TableView<Config_Furniture>(tables.Furniture!, () => new Config_Furniture()),
        [Table.Electrical] = new TableView<Config_FurnitureElectrical>(tables.Electrical!, () => new Config_FurnitureElectrical()),
        [Table.Recipe] = new TableView<Config_ProductionList>(tables.Recipes!, () => new Config_ProductionList()),
        [Table.Action] = new TableView<Config_Action>(tables.Actions!, () => new Config_Action()),
        [Table.Effect] = new TableView<Config_Effect>(tables.Effects!, () => new Config_Effect()),
    };

    private sealed record Reveal(TurbineKind Kind, Config_ProductionList Ours, Config_ProductionList ComesWith);

    /// <summary>The tables the mod writes, read from the game once a check.</summary>
    private sealed class Tables
    {
        public Tables(ConfigManager config)
        {
            Items = config._Config_Item_Dict;
            Furniture = config._Config_Furniture_Dict;
            Electrical = config._Config_FurnitureElectrical_Dict;
            Recipes = config._Config_ProductionList_Dict;
            Actions = config._Config_Action_Dict;
            Effects = config._Config_Effect_Dict;
            RewardSets = config._Config_RewardSet_Dict;
            Events = config._Config_Event_Dict;
            Shops = config._Config_ShopFurniture_Dict;
        }

        public Il2CppDictionary.Dictionary<int, Config_Item>? Items { get; }
        public Il2CppDictionary.Dictionary<int, Config_Furniture>? Furniture { get; }
        public Il2CppDictionary.Dictionary<int, Config_FurnitureElectrical>? Electrical { get; }
        public Il2CppDictionary.Dictionary<int, Config_ProductionList>? Recipes { get; }
        public Il2CppDictionary.Dictionary<int, Config_Action>? Actions { get; }
        public Il2CppDictionary.Dictionary<int, Config_Effect>? Effects { get; }
        public Il2CppDictionary.Dictionary<int, Config_RewardSet>? RewardSets { get; }
        public Il2CppDictionary.Dictionary<int, Config_Event>? Events { get; }
        public Il2CppDictionary.Dictionary<int, Config_ShopFurniture>? Shops { get; }

        /// <summary>Whether all six row tables are loaded. The others are optional: without one, its step is skipped.</summary>
        public bool HasRows => IsLoaded(Items) && IsLoaded(Furniture) && IsLoaded(Electrical) && IsLoaded(Recipes) && IsLoaded(Actions) && IsLoaded(Effects);

        public void Pointers(IntPtr[] into, GameText text)
        {
            var (english, chinese, pack) = text.Pointers;

            into[0] = Pointer(Items);
            into[1] = Pointer(Furniture);
            into[2] = Pointer(Electrical);
            into[3] = Pointer(Recipes);
            into[4] = Pointer(Actions);
            into[5] = Pointer(Effects);
            into[6] = Pointer(RewardSets);
            into[7] = Pointer(Events);
            into[8] = Pointer(Shops);
            into[9] = english;
            into[10] = chinese;
            into[11] = pack;
        }

        private static bool IsLoaded<T>(Il2CppDictionary.Dictionary<int, T>? table) => table != null && table.Count > 0;

        private static IntPtr Pointer(Il2CppObjectBase? table) => table?.Pointer ?? IntPtr.Zero;
    }

    private interface ITableView
    {
        Slot SlotAt(int id, HashSet<IntPtr> ours);

        /// <summary>Carries the row at <paramref name="id"/> into <paramref name="next"/> when it was one of ours.</summary>
        void Keep(int id, HashSet<IntPtr> before, HashSet<IntPtr> next);

        /// <summary>Writes the row, over our own row at its id when there is one, and returns the fields that could not be set.</summary>
        List<string> Write(RowPlan plan, HashSet<IntPtr> ours);
    }

    private sealed class TableView<T> : ITableView where T : Il2CppObjectBase
    {
        private readonly Il2CppDictionary.Dictionary<int, T> _table;
        private readonly Func<T> _make;

        public TableView(Il2CppDictionary.Dictionary<int, T> table, Func<T> make)
        {
            _table = table;
            _make = make;
        }

        public Slot SlotAt(int id, HashSet<IntPtr> ours)
        {
            if (!_table.ContainsKey(id)) return Slot.Empty;

            return ours.Contains(_table[id].Pointer) ? Slot.Ours : Slot.Stock;
        }

        public void Keep(int id, HashSet<IntPtr> before, HashSet<IntPtr> next)
        {
            if (_table.ContainsKey(id) && _table[id] is { } row && before.Contains(row.Pointer)) next.Add(row.Pointer);
        }

        public List<string> Write(RowPlan plan, HashSet<IntPtr> ours)
        {
            // Writing over our own row keeps every reference the game already holds to it up to date.
            var row = SlotAt(plan.Id, ours) == Slot.Ours ? _table[plan.Id] : _make();

            RowFields.CopyAll(_table[plan.CopyFrom], row);

            var refused = plan.Fields.Select(field => RowFields.Set(row, field.Name, field.Value)).OfType<string>().ToList();

            _table[plan.Id] = row;
            ours.Add(row.Pointer);
            Claims.AddedRows(Plugin.Guid, typeof(T).Name, new[] { plan.Id });

            return refused;
        }
    }
}
