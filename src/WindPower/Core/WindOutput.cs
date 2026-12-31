using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WindPower.Core;

/// <summary>
/// How much power a wind turbine makes. By default the game works it out as it does for its own wind generators: the
/// weather's wind (Config_Weather.WindValue) times the BasePower in the turbine's power row. The sums here give the same
/// number for that case, and the different one when a setting or another mod changes it. With UseGameWind off the wind
/// comes from the mod's own table (see <see cref="WeatherWinds"/>, each weather's wind a setting).
/// </summary>
public static class WindOutput
{
    /// <summary>The game's strongest wind (Severe Cold and Heavy Rain). The turbines count it as full wind, 100%.</summary>
    public const float GameFullWind = 2f;

    /// <summary>The weather whose wind Heavy Smog borrows a share of (see <see cref="WindBoosts.AddCalm"/>).</summary>
    public const int ClearWeatherId = 1;

    /// <summary>
    /// The share of the rating the game's wind value gives: its full wind of 2 is 100%. A missing or broken value
    /// counts as still air. The game has no upper limit, so there is none here.
    /// </summary>
    public static float GameShare(float windValue) => float.IsNaN(windValue) ? 0f : Math.Max(0f, windValue / GameFullWind);

    /// <summary>What a turbine with this BasePower makes in full wind.</summary>
    public static float Rated(float basePower) => Math.Max(0f, basePower) * GameFullWind;

    /// <summary>The BasePower that makes the game give a turbine its rating in full wind.</summary>
    public static float BasePower(float rated) => Math.Max(0f, rated) / GameFullWind;

    /// <summary>
    /// Whether the game's sum is already the turbine's power: the game's wind, no terrace bonus, and no other mod
    /// changing the turbines (<see cref="WindBoosts"/>).
    /// </summary>
    public static bool IsGamePower(bool useGameWind, int terracePercent, float boost, float calm) =>
        useGameWind && terracePercent <= 0 && boost == 1f && calm <= 0f;

    /// <summary>The share of the rating each weather gives at the default settings, by Config_Weather id.</summary>
    public static float Share(int weatherId) => Share(weatherId, WeatherWinds.Defaults);

    /// <summary>
    /// The share of the rating the weather gives with these settings (percents in the order of
    /// <see cref="WeatherWinds.All"/>). A missing or negative setting counts as still air.
    /// </summary>
    public static float Share(int weatherId, IReadOnlyList<int> percents)
    {
        var index = WeatherWinds.IndexOfWeather(weatherId);

        return index < percents.Count ? Math.Clamp(percents[index], 0, WeatherWinds.MostPercent) / 100f : 0f;
    }

    /// <summary>The weather's share at the default settings, with Heavy Smog given <paramref name="calm"/> of a clear day's wind.</summary>
    public static float Share(int weatherId, float calm) => Share(weatherId, WeatherWinds.Defaults, calm);

    /// <summary>
    /// The weather's share with these settings, and Heavy Smog, while its own setting is 0, given <paramref name="calm"/>
    /// (0 to 1) of a clear day's wind (another mod's smog setting, see <see cref="WindBoosts.AddCalm"/>). Every other
    /// weather keeps its own, 0 included.
    /// </summary>
    public static float Share(int weatherId, IReadOnlyList<int> percents, float calm) => Share(weatherId, id => Share(id, percents), calm);

    /// <summary>
    /// The weather's share from <paramref name="shareOf"/> (the mod's settings or the game's wind), with Heavy Smog,
    /// while it has no wind of its own, given <paramref name="calm"/> (0 to 1) of a clear day's wind.
    /// </summary>
    public static float Share(int weatherId, Func<int, float> shareOf, float calm)
    {
        var share = shareOf(weatherId);

        if (share > 0f || WeatherWinds.IndexOfWeather(weatherId) != WeatherWinds.SmogIndex) return share;

        return float.IsNaN(calm) ? 0f : Math.Clamp(calm, 0f, 1f) * shareOf(ClearWeatherId);
    }

    /// <summary>The most extra a turbine on the 2F terrace can be set to make, in percent.</summary>
    public const int MostTerracePercent = 100;

    /// <param name="terracePercent">How much more a turbine on the 2F terrace makes, in percent (the TerraceBonus setting).</param>
    public static float Power(float rated, float share, bool isOnTerrace, int terracePercent) =>
        Math.Max(0f, rated) * Math.Max(0f, share) * (isOnTerrace ? 1f + Math.Clamp(terracePercent, 0, MostTerracePercent) / 100f : 1f);

    /// <summary>The whole number the game's power panel shows and adds up, rounded the way the game rounds.</summary>
    public static int Shown(float power) => (int)Math.Round(power);

    public static int Percent(float share) => (int)Math.Round(Math.Max(0f, share) * 100f);

    /// <summary>
    /// The word for how hard the wind blows, by its percent of the rating. With the game's wind, clear days and smog
    /// are still air, Cloudy (50%) is moderate, rain and the milder cold snaps (75%) are strong, and Severe Cold and
    /// Heavy Rain (100%) are a gale.
    /// </summary>
    public static readonly IReadOnlyList<(int From, Text Word)> Strengths = new[]
    {
        (0, new Text("WindPower_WindCalm", Texts.Winds.Calm)),
        (1, new Text("WindPower_WindLight", Texts.Winds.Light)),
        (40, new Text("WindPower_WindModerate", Texts.Winds.Moderate)),
        (70, new Text("WindPower_WindStrong", Texts.Winds.Strong)),
        (95, new Text("WindPower_WindGale", Texts.Winds.Gale)),
    };

    /// <summary>The strongest word whose start the percent has reached.</summary>
    public static Text Strength(int percent)
    {
        var word = Strengths[0].Word;

        foreach (var (from, text) in Strengths)
            if (percent >= from) word = text;

        return word;
    }

    /// <summary>The wind as players read it: the word, then its percent of the rating out of the 100% of full wind.</summary>
    public static string Reading(string word, int percent) =>
        word + " (" + Math.Max(0, percent).ToString(CultureInfo.InvariantCulture) + "%/100%)";

    /// <summary>
    /// The line under the turbine's output in the power hover, written the way the game writes it for its wind
    /// generators, such as "Rated 20 x Cloudy 1": the power at a wind of 1, the weather and its wind. The terrace's bonus
    /// follows when the turbine stands there and the bonus is above 0.
    /// </summary>
    public static string Note(string ratedFormat, string terraceFormat, string weatherName, float rated, float share, bool isOnTerrace, int terracePercent)
    {
        var wind = Number(Math.Max(0f, share) * GameFullWind);
        var note = string.Format(CultureInfo.InvariantCulture, ratedFormat, Number(BasePower(rated))) + " \u00d7 " + weatherName + " " + wind;
        var bonus = Math.Clamp(terracePercent, 0, MostTerracePercent);

        return isOnTerrace && bonus > 0 ? note + ", " + string.Format(CultureInfo.InvariantCulture, terraceFormat, bonus) : note;
    }

    /// <summary>A number as the game's hover writes it: two decimals at most.</summary>
    private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>
    /// Rewrites the turbines' rows in the power panel's facility list, for when their power is not what the game worked out.
    /// Each row named in <paramref name="powerById"/> gets its power and the status the game gives a wind generator:
    /// "gen" in any wind, or "idle" with the reason "no_wind" when the air is still
    /// (<paramref name="isStill"/>). Its name and any other field stay. Returns the new list and how much the panel's
    /// total must change.
    /// </summary>
    public static (string Json, int Added) Rewrite(string json, IReadOnlyDictionary<string, int> powerById, bool isStill)
    {
        var added = 0;

        foreach (var pair in powerById)
        {
            var status = isStill ? "\"status\":\"idle\",\"reason\":\"no_wind\"," : "\"status\":\"gen\",";
            var prefix = "{\"id\":\"" + pair.Key + "\",";
            var from = 0;

            while (true)
            {
                var start = json.IndexOf(prefix, from, StringComparison.Ordinal);

                if (start < 0) break;

                var end = ObjectEnd(json, start);

                if (end < 0) break;

                var fields = Fields(json, start, end);
                var raw = fields.Find(field => field.Key == "power").Value;
                var old = raw != null && double.TryParse(raw,NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? (int)value : 0;
                var row = new StringBuilder("{");

                foreach (var field in fields)
                {
                    if (field.Key is "status" or "reason" or "power") continue;

                    row.Append('"').Append(field.Key).Append("\":").Append(field.Value).Append(',');

                    if (field.Key == "name") row.Append(status);
                }

                row.Append("\"power\":").Append(pair.Value.ToString(CultureInfo.InvariantCulture)).Append('}');

                var text = row.ToString();

                json = json.Substring(0, start) + text + json.Substring(end + 1);
                added += pair.Value - old;
                from = start + text.Length;
            }
        }

        return (json, added);
    }

    /// <summary>The index of the brace that closes the object opening at <paramref name="start"/>, or -1.</summary>
    private static int ObjectEnd(string json, int start)
    {
        var depth = 0;
        var inString = false;

        for (var i = start; i < json.Length; i++)
        {
            var c = json[i];

            if (inString)
            {
                if (c == '\\') i++;
                else if (c == '"') inString = false;

                continue;
            }

            if (c == '"') inString = true;
            else if (c == '{' || c == '[') depth++;
            else if (c == '}' || c == ']')
            {
                depth--;

                if (depth == 0) return i;
            }
        }

        return -1;
    }

    /// <summary>The object's top-level fields in order, each value as the raw JSON text it was written with.</summary>
    private static List<KeyValuePair<string, string>> Fields(string json, int start, int end)
    {
        var fields = new List<KeyValuePair<string, string>>();
        var i = start + 1;

        while (i < end)
        {
            var keyStart = json.IndexOf('"', i);

            if (keyStart < 0 || keyStart >= end) break;

            var keyEnd = StringEnd(json, keyStart);
            var key = json.Substring(keyStart + 1, keyEnd - keyStart - 1);
            var colon = json.IndexOf(':', keyEnd);
            var valueStart = colon + 1;
            var valueEnd = ValueEnd(json, valueStart, end);

            fields.Add(new KeyValuePair<string, string>(key, json.Substring(valueStart, valueEnd - valueStart).Trim()));
            i = valueEnd + 1;
        }

        return fields;
    }

    private static int StringEnd(string json, int quote)
    {
        for (var i = quote + 1; i < json.Length; i++)
        {
            if (json[i] == '\\') i++;
            else if (json[i] == '"') return i;
        }

        return json.Length - 1;
    }

    /// <summary>Where the value starting at <paramref name="at"/> stops: the comma after it, or the object's closing brace.</summary>
    private static int ValueEnd(string json, int at, int end)
    {
        var depth = 0;

        for (var i = at; i < end; i++)
        {
            var c = json[i];

            if (c == '"') i = StringEnd(json, i);
            else if (c == '{' || c == '[') depth++;
            else if (c == '}' || c == ']') depth--;
            else if (c == ',' && depth == 0) return i;
        }

        return end;
    }
}
