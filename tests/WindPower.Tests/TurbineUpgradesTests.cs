using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExiledToolkit.Upgrades;
using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

public class TurbineUpgradesTests
{
    private static readonly int[] Fifteen = { 15, 15, 15 };

    private static UpgradeTarget Target(string id) => TurbineUpgrades.All.Single(target => target.Id == id);

    private static object Field(RowPlan row, string name) => row.Fields.Single(field => field.Name == name).Value;

    [Theory]
    [InlineData(0, 1f)]
    [InlineData(1, 1.15f)]
    [InlineData(2, 1.3f)]
    [InlineData(3, 1.45f)]
    public void Each_upgrade_adds_a_share_of_the_plain_turbines_power(int steps, float factor) =>
        Assert.Equal(factor, TurbineUpgrades.Factor(steps, Fifteen), 4);

    [Fact]
    public void Each_upgrade_can_add_a_different_share() => Assert.Equal(1.3f, TurbineUpgrades.Factor(2, new[] { 10, 20, 40 }), 4);

    [Fact]
    public void The_games_two_generators_take_upgrades_and_keep_their_own_rows()
    {
        Assert.Equal((40003, 20, 40003), (Target("game-medium").Furniture, Target("game-medium").Electrical, Target("game-medium").SavedAs));
        Assert.Equal((40004, 21, 40004), (Target("game-small").Furniture, Target("game-small").Electrical, Target("game-small").SavedAs));
    }

    [Fact]
    public void An_upgraded_turbine_of_ours_is_saved_as_the_solar_panel_of_its_size()
    {
        foreach (var kind in TurbineRows.All) Assert.Equal(kind.Stock.Furniture, TurbineUpgrades.All.Single(target => target.Kind == kind).SavedAs);
    }

    /// <summary>These numbers and names are in players' saves.</summary>
    [Fact]
    public void Saved_names_and_rows_stay_the_same() => Assert.Equal(
        new[] { ("large", 910110), ("medium", 910120), ("small", 910130), ("game-medium", 910140), ("game-small", 910150) },
        TurbineUpgrades.All.Select(target => (target.Id, target.FirstRow)));

    [Fact]
    public void No_two_turbines_share_an_upgraded_row()
    {
        var used = TurbineRows.All.SelectMany(kind => new[] { kind.Ids.Furniture, kind.Ids.Electrical }).Concat(TurbineUpgrades.All.SelectMany(target => target.UpgradedRows)).ToArray();

        Assert.Equal(used.Length, used.Distinct().Count());
        Assert.Equal(TurbineRows.All.Count * 2 + 15, used.Length);
    }

    [Fact]
    public void Our_turbines_are_known_by_every_row_they_can_have()
    {
        Assert.Equal((TurbineRows.Large, 0), TurbineUpgrades.OursAt(TurbineRows.Large.Ids.Furniture));
        Assert.Equal((TurbineRows.Large, 3), TurbineUpgrades.OursAt(910113));
        Assert.Equal((TurbineRows.Small, 1), TurbineUpgrades.OursAt(910131));
        Assert.Equal((TurbineRows.Medium, 0), TurbineUpgrades.OursByPower(TurbineRows.Medium.Ids.Electrical));
        Assert.Equal((TurbineRows.Medium, 2), TurbineUpgrades.OursByPower(910122));
    }

    /// <summary>The game counts its generators itself, so ours would be added on top.</summary>
    [Theory]
    [InlineData(40003)]
    [InlineData(910141)]
    [InlineData(910153)]
    [InlineData(910110)]
    [InlineData(910114)]
    public void Any_other_furniture_is_not_one_of_our_turbines(int furniture) => Assert.Null(TurbineUpgrades.OursAt(furniture));

    [Fact]
    public void An_upgraded_generator_of_the_game_has_a_power_row_with_more_power()
    {
        var rows = TurbineUpgrades.Rows(Target("game-medium"), 3, Fifteen, 10f, new[] { 20103, 20104 }, new[] { 990001 });

        Assert.Equal(new[] { Table.Electrical, Table.Furniture }, rows.Select(row => row.Table));
        Assert.Equal(new[] { 20, 40003 }, rows.Select(row => row.CopyFrom));
        Assert.All(rows, row => Assert.Equal(910143, row.Id));
        Assert.Equal(14.5f, (float)Field(rows[0], "BasePower"), 3);
        Assert.Equal(910143, Field(rows[1], "ElectricalFurnitureID"));
        Assert.Equal(new[] { 20103, 20104 }, Field(rows[1], "RemoveGet"));
        Assert.Equal(new[] { 990001 }, Field(rows[1], "FurnitureFunc"));
    }

    [Fact]
    public void The_button_goes_in_once_and_comes_out_again()
    {
        Assert.Equal(new[] { 5, 990001 }, TurbineUpgrades.Buttons(new[] { 5 }, 990001, true));
        Assert.Equal(new[] { 5, 990001 }, TurbineUpgrades.Buttons(new[] { 990001, 5 }, 990001, true));
        Assert.Equal(new[] { 5 }, TurbineUpgrades.Buttons(new[] { 5, 990001 }, 990001, false));
    }

    [Fact]
    public void The_screen_shows_power_in_full_wind_and_the_boost()
    {
        var stats = TurbineUpgrades.Stats(2, 20f, Fifteen);

        Assert.Equal(new[] { 26d, 30d }, stats.Select(stat => Math.Round(stat.Worth, 3)));
    }

    [Theory]
    [InlineData("Small")]
    [InlineData("Medium")]
    [InlineData("Large")]
    public void Every_default_cost_can_be_read(string size)
    {
        var costs = new UpgradeCosts(TurbineUpgrades.Options(size), TurbineUpgrades.Costs(UpgradeSettings.Defaults, size), _ => true);

        Assert.Empty(costs.Problems);
        Assert.Equal(TurbineUpgrades.StepCount, costs.Steps(TurbineUpgrades.Track).Count);
        Assert.All(costs.Steps(TurbineUpgrades.Track), step => Assert.NotEmpty(step.Materials));
    }

    [Fact]
    public void Every_part_has_a_spot_and_stands_on_it()
    {
        foreach (var target in TurbineUpgrades.All)
        {
            var spots = UpgradeParts.Spots[target.Id];

            Assert.Equal(TurbineUpgrades.StepCount, spots.Count);

            for (var step = 0; step < spots.Count; step++)
                Assert.Equal(spots[step].Y, UpgradeParts.Meshes(step, spots[step]).SelectMany(mesh => mesh.Positions).Min(position => position.Y), 3);
        }
    }

    [Fact]
    public void Parts_at_one_turbine_do_not_touch_each_other()
    {
        foreach (var target in TurbineUpgrades.All)
        {
            var boxes = UpgradeParts.Spots[target.Id].Select((spot, step) => UpgradeParts.Meshes(step, spot).SelectMany(mesh => mesh.Positions).ToArray()).ToArray();

            for (var a = 0; a < boxes.Length; a++)
            for (var b = a + 1; b < boxes.Length; b++)
                Assert.False(Overlap(boxes[a], boxes[b]), $"{target.Id}: parts {a} and {b} overlap");
        }
    }

    private static bool Overlap(Vector3[] a, Vector3[] b) =>
        a.Min(p => p.X) < b.Max(p => p.X) && b.Min(p => p.X) < a.Max(p => p.X) && a.Min(p => p.Z) < b.Max(p => p.Z) && b.Min(p => p.Z) < a.Max(p => p.Z);

    /// <summary>A triangle that faces the wrong way is a hole in the game.</summary>
    [Fact]
    public void Every_triangle_faces_the_way_its_normals_point()
    {
        foreach (var isTurned in new[] { false, true })
        for (var step = 0; step < TurbineUpgrades.StepCount; step++)
        foreach (var mesh in UpgradeParts.Meshes(step, new PartSpot(0f, 0f, 0f, 1f, isTurned)))
        for (var i = 0; i < mesh.Triangles.Length; i += 3)
        {
            var (a, b, c) = (mesh.Triangles[i], mesh.Triangles[i + 1], mesh.Triangles[i + 2]);
            var facing = Vector3.Cross(mesh.Positions[b] - mesh.Positions[a], mesh.Positions[c] - mesh.Positions[a]);

            Assert.True(Vector3.Dot(facing, mesh.Normals[a]) > 0f);
        }
    }
}
