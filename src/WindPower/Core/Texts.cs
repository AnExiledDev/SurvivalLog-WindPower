using ExiledToolkit.Kit;

namespace WindPower.Core;

/// <summary>Every line the mod shows a player, in English and Chinese.</summary>
public static class Texts
{
    // The unpack lines of every package, plain or colored. {0} is the package's name.
    public static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    public static readonly Phrase Unpacking = new("Unpacking {0}...", "拆封 {0}中…");

    public static class Medium
    {
        public static readonly Phrase Package = new("Medium Drum Turbine Package", "中型筒式风机包裹");
        public static readonly Phrase Name = new("Medium Drum Turbine", "中型筒式风机");

        public static readonly Phrase Description = new(
            "Medium drum turbine. Its two half drums catch wind from any side, day or night, and it makes more power the stronger the wind blows. It stops when there's no wind, usually on clear days and in Heavy Smog. It can only be installed outdoors: in the yard outside or on the 2F terrace.",
            "中型筒式风机，两片半圆筒四面来风都能接住，不分昼夜，风越大发电越多。没有风就会停，晴天和「大雾霾天」通常无风。只能装在户外：屋外空地或二楼露台。");

        /// <summary>{0} is the dye's color.</summary>
        public static readonly Phrase DyedPackage = new("{0} Medium Drum Turbine Package", "{0}中型筒式风机包裹");

        public static readonly Phrase QuestLine = new(
            "The Scrap Metal could catch the wind as well: bent into two half drums and set on a shaft, it would turn day or night, whenever the wind blows. Clear days and Heavy Smog usually have none. A Medium Drum Turbine might be worth building too.",
            "铁皮也能用来接风：弯成两个半圆筒装在转轴上，不管白天晚上，有风就能转。晴天和「大雾霾天」通常无风。做一台中型筒式风机，应该也值得。");
    }

    public static class Large
    {
        public static readonly Phrase Package = new("Large Mast Turbine Package", "大型桅杆风机包裹");
        public static readonly Phrase Name = new("Large Mast Turbine", "大型桅杆风机");

        public static readonly Phrase Description = new(
            "Large mast turbine. It turns day or night when there's wind, and makes more power the stronger the wind blows. It stops when there's no wind, usually on clear days and in Heavy Smog. It can only be installed outdoors: in the yard outside or on the 2F terrace.",
            "大型桅杆风机，不分昼夜，有风就转，风越大发电越多。没有风就会停，晴天和「大雾霾天」通常无风。只能装在户外：屋外空地或二楼露台。");

        /// <summary>{0} is the dye's color.</summary>
        public static readonly Phrase DyedPackage = new("{0} Large Mast Turbine Package", "{0}大型桅杆风机包裹");

        public static readonly Phrase QuestLine = new(
            "And the wind can blow after dark, when the panels go quiet. A Large Mast Turbine would catch it. Clear days and Heavy Smog usually have no wind, so it's worth storing the power for those.",
            "天黑后太阳能板歇了，风却还会吹。再造一台大型桅杆风机，就能把风接住。晴天和「大雾霾天」通常无风，得先把电存起来。");
    }

    public static class Small
    {
        public static readonly Phrase Package = new("Small Pole Turbine Package", "小型立杆风机包裹");
        public static readonly Phrase Name = new("Small Pole Turbine", "小型立杆风机");

        public static readonly Phrase Description = new(
            "Small pole turbine. Its tail keeps it facing the wind, day or night, and it makes more power the stronger the wind blows. It stops when there's no wind, usually on clear days and in Heavy Smog. It can only be installed in a small spot in the yard outside.",
            "小型立杆风机，尾翼让它不分昼夜始终迎着风，风越大发电越多。没有风就会停，晴天和「大雾霾天」通常无风。只能装在屋外空地的小型位置上。");

        /// <summary>{0} is the dye's color.</summary>
        public static readonly Phrase DyedPackage = new("{0} Small Pole Turbine Package", "{0}小型立杆风机包裹");

        public static readonly Phrase QuestLine = new(
            "A smaller one would do for the yard's small spots: three blades and a tail on a pole, a Small Pole Turbine.",
            "屋外空地的小位置也能用上：杆子上装三片叶片和一个尾翼，就是一台小型立杆风机。");
    }

    /// <summary>The game's eight dye colors, as its colored packages name them.</summary>
    public static class DyeColors
    {
        public static readonly Phrase SageGreen = new("Sage Green", "鼠尾草绿");
        public static readonly Phrase Terracotta = new("Terracotta", "陶土橙");
        public static readonly Phrase CreamYellow = new("Cream Yellow", "奶油黄");
        public static readonly Phrase DuskBlue = new("Dusk Blue", "暮蓝");
        public static readonly Phrase CherryBlossom = new("Cherry Blossom", "樱花粉");
        public static readonly Phrase OatWhite = new("Oat White", "燕麦白");
        public static readonly Phrase MistPurple = new("Mist Purple", "雾紫");
        public static readonly Phrase OchreRed = new("Ochre Red", "赭红");
    }

    // The power hover's note and the weather tooltip's wind row.
    public static readonly Phrase TerraceNote = new("2F terrace +{0}%", "二楼露台 +{0}%");
    public static readonly Phrase WindLabel = new("Turbine Wind", "风机风力");

    /// <summary>How hard the wind blows, weakest first.</summary>
    public static class Winds
    {
        public static readonly Phrase Calm = new("Calm", "无风");
        public static readonly Phrase Light = new("Light", "微风");
        public static readonly Phrase Moderate = new("Moderate", "和风");
        public static readonly Phrase Strong = new("Strong", "强风");
        public static readonly Phrase Gale = new("Gale", "大风");
    }

    /// <summary>Why a Materials or Returns list cannot be read. Each fills the {0} of a line below.</summary>
    public static class ListProblems
    {
        public static readonly Phrase Empty = new("it lists no materials", "清单里没有材料");

        /// <summary>{0} is the pair as written.</summary>
        public static readonly Phrase NotAPair = new("'{0}' is not written as item id:count", "「{0}」没有写成「物品编号:数量」");

        /// <summary>{0} is the pair as written, {1} the most of one material.</summary>
        public static readonly Phrase OutOfRange = new("'{0}' needs an item id above 0 and a count from 1 to {1}", "「{0}」的物品编号要大于 0，数量要在 1 到 {1} 之间");

        /// <summary>{0} is the item id, {1} how many the list has in all, {2} the most of one material.</summary>
        public static readonly Phrase TooManyOfOne = new("item {0} is listed {1} times, more than {2}", "物品 {0} 一共列了 {1} 个，超过了 {2} 个");

        /// <summary>{0} is how many different materials the list has, {1} the most a recipe can show.</summary>
        public static readonly Phrase TooManyKinds = new("it lists {0} different materials, more than the {1} a recipe can show", "清单里有 {0} 种材料，超过了配方能显示的 {1} 种");
    }

    /// <summary>Mod Manager's notes on a turbine's Materials setting when the turbine can't use the list.</summary>
    public static class MaterialsNotes
    {
        public static readonly Phrase Empty = new("The list is empty, so the turbine keeps its default materials.", "材料清单是空的，风机会改用默认材料。");

        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so the turbine keeps its default materials.", "这份清单无法读取（{0}），风机会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so the turbine keeps its default materials.", "游戏里没有物品 {0}，风机会改用默认材料。");

        public static readonly Phrase Dye = new(
            "A dye cannot be one of the materials: picking a color adds one when crafting, so the turbine keeps its default materials.",
            "染料不能作为材料：制作时选颜色会自动加上一份。风机会改用默认材料。");

        /// <summary>{0} is what the game's recipe makes.</summary>
        public static readonly Phrase GameRecipe = new(
            "The game's {0} recipe takes exactly these materials. Two recipes cannot take the same materials, so this turbine keeps its default materials.",
            "游戏里{0}的配方用的正是这些材料。两个配方不能用完全相同的材料，这台风机会改用默认材料。");

        public static readonly Phrase SomeGameRecipe = new(
            "A recipe the game already has takes exactly these materials. Two recipes cannot take the same materials, so this turbine keeps its default materials.",
            "游戏里已有配方用的正是这些材料。两个配方不能用完全相同的材料，这台风机会改用默认材料。");

        /// <summary>{0} is the other turbine.</summary>
        public static readonly Phrase OthersDefault = new(
            "These are the {0}'s default materials, which it keeps in case its own list cannot be used. Two recipes cannot take the same materials, so this turbine keeps its default materials.",
            "这是{0}的默认材料，要留给它备用。两个配方不能用完全相同的材料，这台风机会改用默认材料。");

        /// <summary>{0} is the other turbine.</summary>
        public static readonly Phrase OtherUses = new(
            "The {0} already takes exactly these materials. Two recipes cannot take the same materials, so this turbine keeps its default materials.",
            "{0}已经用了完全相同的材料。两个配方不能用完全相同的材料，这台风机会改用默认材料。");
    }

    public static class Upgrades
    {
        public static readonly Phrase GameMedium = new("Medium Wind Generator", "中型风力发电机");
        public static readonly Phrase GameSmall = new("Small Wind Generator", "小型风力发电机");

        public static readonly Phrase Power = new("Power", "发电");
        public static readonly Phrase Level = new("Production level {0}", "生产等级 {0}");
        public static readonly Phrase Yours = new("Yours", "你的风机");
        public static readonly Phrase FullWind = new("Power in full wind", "满风发电");
        public static readonly Phrase Boost = new("Extra power", "额外发电");
        public static readonly Phrase Number = new("{0}", "{0}");
        public static readonly Phrase Percent = new("+{0}%", "+{0}%");

        public static readonly Phrase Controller = new("Charge Controller", "充电控制器");
        public static readonly Phrase ControllerText = new("Keeps the turbine at its best speed, so it makes more power.", "让风机保持在最合适的转速，发电更多。");
        public static readonly Phrase Transformer = new("Transformer", "变压器");
        public static readonly Phrase TransformerText = new("Less power gets lost in the wires.", "减少线路上的电力损耗。");
        public static readonly Phrase Flywheel = new("Flywheel", "飞轮");
        public static readonly Phrase FlywheelText = new("Stores each gust and gives it back when the wind drops.", "把阵风的能量存起来，风小时再放出来。");
    }

    /// <summary>Mod Manager's notes on a turbine's Returns setting.</summary>
    public static class ReturnsNotes
    {
        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so taking the turbine down gives back its Return percent share.", "这份清单无法读取（{0}），拆除时改按「Return percent」返还。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so taking the turbine down gives back its Return percent share.", "游戏里没有物品 {0}，拆除时改按「Return percent」返还。");

        /// <summary>Under a blank Returns. {0} is the Return percent.</summary>
        public static readonly Phrase Blank = new("Follows Return percent: {0}% of the materials.", "按「Return percent」返还材料的 {0}%。");
    }
}
