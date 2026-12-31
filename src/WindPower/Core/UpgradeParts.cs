using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace WindPower.Core;

/// <summary>Where one part stands at a turbine's foot, in metres, and how big and which way round.</summary>
public sealed record PartSpot(float X, float Y, float Z, float Scale = 1f, bool IsTurned = false);

/// <summary>
/// The equipment each upgrade puts at a turbine's foot: a charge controller, a transformer and a flywheel. They are
/// made of plain boxes and drums, so there is no model file.
/// </summary>
public static class UpgradeParts
{
    private const int Sides = 20;

    /// <summary>The materials, in the order <see cref="ModelMesh.Material"/> counts them. The colors are linear.</summary>
    public static readonly IReadOnlyList<ModelMaterial> Materials = new[]
    {
        new ModelMaterial("UpgradePaint", new Vector4(0.17f, 0.23f, 0.21f, 1f), 0.2f, 0.6f, null),
        new ModelMaterial("UpgradeDark", new Vector4(0.025f, 0.028f, 0.03f, 1f), 0.3f, 0.7f, null),
        new ModelMaterial("UpgradeSteel", new Vector4(0.42f, 0.43f, 0.44f, 1f), 0.8f, 0.4f, null),
        new ModelMaterial("UpgradeMark", new Vector4(0.75f, 0.25f, 0.03f, 1f), 0.1f, 0.5f, null),
    };

    private const int Paint = 0;
    private const int Dark = 1;
    private const int Steel = 2;
    private const int Mark = 3;

    /// <summary>The free spots at each turbine's foot, in the order the upgrades are built. Measured on the models.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<PartSpot>> Spots = new Dictionary<string, IReadOnlyList<PartSpot>>
    {
        ["large"] = new PartSpot[] { new(-0.45f, 0.28f, 0f, 1.3f, true), new(0.45f, 0.28f, -0.22f, 1.3f, true), new(0f, 0.28f, -0.46f, 1.3f) },
        ["medium"] = new PartSpot[] { new(-0.3f, 0.29f, -0.36f), new(0.3f, 0.29f, -0.36f), new(-0.3f, 0.29f, 0.36f) },
        ["small"] = new PartSpot[] { new(-0.29f, 0.18f, -0.24f), new(0.29f, 0.18f, -0.24f), new(0.3f, 0.18f, 0f, 0.9f) },
        ["game-medium"] = new PartSpot[] { new(-0.33f, 0f, 0f, 1f, true), new(0.33f, 0f, 0f, 1f, true), new(0f, 0f, -0.34f) },
        ["game-small"] = new PartSpot[] { new(-0.24f, 0f, 0f, 0.75f, true), new(0.24f, 0f, 0f, 0.75f, true), new(0f, 0f, -0.24f, 0.75f) },
    };

    /// <summary>The meshes of one upgrade's part, one for each material it uses, standing where it goes.</summary>
    public static IReadOnlyList<ModelMesh> Meshes(int step, PartSpot spot)
    {
        var shape = new Shape(spot);

        switch (step)
        {
            case 0:
                Controller(shape);
                break;
            case 1:
                Transformer(shape);
                break;
            case 2:
                Flywheel(shape);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(step));
        }

        return shape.Meshes();
    }

    /// <summary>A small box on a post, with a dark screen, a row of lamps and a pipe down to the ground.</summary>
    private static void Controller(Shape shape)
    {
        shape.Box(Dark, new(0f, 0.015f, 0f), new(0.16f, 0.03f, 0.14f));
        shape.Box(Steel, new(0f, 0.12f, 0.02f), new(0.05f, 0.2f, 0.04f));
        shape.Box(Paint, new(0f, 0.32f, 0f), new(0.24f, 0.24f, 0.13f));
        shape.Box(Steel, new(0f, 0.447f, 0f), new(0.26f, 0.014f, 0.16f));
        shape.Box(Dark, new(0f, 0.355f, -0.068f), new(0.17f, 0.09f, 0.01f));

        for (var i = 0; i < 3; i++) shape.Box(Mark, new(-0.05f + i * 0.05f, 0.265f, -0.068f), new(0.022f, 0.022f, 0.012f));

        shape.Drum(Dark, new(0.08f, 0f, 0.03f), 0.014f, 0.21f);
    }

    /// <summary>A cabinet with cooling fins on both sides and three insulators on top.</summary>
    private static void Transformer(Shape shape)
    {
        shape.Box(Dark, new(0f, 0.02f, 0f), new(0.24f, 0.04f, 0.18f));
        shape.Box(Paint, new(0f, 0.17f, 0f), new(0.18f, 0.26f, 0.14f));
        shape.Box(Steel, new(0f, 0.307f, 0f), new(0.21f, 0.014f, 0.17f));

        for (var i = 0; i < 4; i++)
        foreach (var side in new[] { -1, 1 })
            shape.Box(Steel, new(side * 0.108f, 0.17f, -0.051f + i * 0.034f), new(0.036f, 0.2f, 0.012f));

        for (var i = -1; i <= 1; i++)
        {
            shape.Drum(Dark, new(i * 0.06f, 0.314f, 0f), 0.018f, 0.055f);
            shape.Drum(Steel, new(i * 0.06f, 0.369f, 0f), 0.009f, 0.025f);
        }

        shape.Box(Mark, new(0f, 0.2f, -0.071f), new(0.06f, 0.05f, 0.006f));
    }

    /// <summary>A heavy drum with two steel bands and the end of its shaft on top.</summary>
    private static void Flywheel(Shape shape)
    {
        shape.Box(Dark, new(0f, 0.015f, 0f), new(0.21f, 0.03f, 0.21f));
        shape.Drum(Paint, new(0f, 0.03f, 0f), 0.092f, 0.22f);
        shape.Drum(Steel, new(0f, 0.06f, 0f), 0.099f, 0.025f);
        shape.Drum(Steel, new(0f, 0.195f, 0f), 0.099f, 0.025f);
        shape.Drum(Dark, new(0f, 0.25f, 0f), 0.05f, 0.025f);
        shape.Drum(Steel, new(0f, 0.275f, 0f), 0.02f, 0.035f);
        shape.Box(Mark, new(0f, 0.14f, -0.093f), new(0.05f, 0.04f, 0.006f));
    }

    /// <summary>Collects boxes and drums, one list of triangles for each material.</summary>
    private sealed class Shape
    {
        private readonly PartSpot _spot;
        private readonly SortedDictionary<int, (List<Vector3> Positions, List<Vector3> Normals, List<int> Triangles)> _byMaterial = new();

        public Shape(PartSpot spot)
        {
            _spot = spot;
        }

        public void Box(int material, Vector3 centre, Vector3 size)
        {
            var half = size / 2f;

            foreach (var axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
            foreach (var normal in new[] { axis, -axis })
            {
                var up = axis == Vector3.UnitY ? Vector3.UnitZ : Vector3.UnitY;
                var side = Vector3.Cross(up, normal);
                var face = centre + normal * half;

                Quad(material, normal, face - (side + up) * half, face + (up - side) * half, face + (side + up) * half, face + (side - up) * half);
            }
        }

        /// <summary>An upright drum on <paramref name="foot"/>.</summary>
        public void Drum(int material, Vector3 foot, float radius, float height)
        {
            var top = Vector3.UnitY * height;

            for (var i = 0; i < Sides; i++)
            {
                var (from, to) = (Around(i), Around(i + 1));

                Add(material, new[] { foot + from * radius, foot + from * radius + top, foot + to * radius + top, foot + to * radius }, new[] { from, from, to, to }, 0, 1, 2, 0, 2, 3);
                Add(material, new[] { foot + top, foot + top + from * radius, foot + top + to * radius }, Enumerable.Repeat(Vector3.UnitY, 3).ToArray(), 0, 1, 2);
            }
        }

        private static Vector3 Around(int i)
        {
            var angle = MathF.Tau * i / Sides;

            return new Vector3(MathF.Cos(angle), 0f, MathF.Sin(angle));
        }

        private void Quad(int material, Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
            Add(material, new[] { a, b, c, d }, Enumerable.Repeat(normal, 4).ToArray(), 0, 1, 2, 0, 2, 3);

        /// <summary>Adds triangles, each turned so its front faces the way its normal points.</summary>
        private void Add(int material, Vector3[] positions, Vector3[] normals, params int[] triangles)
        {
            if (!_byMaterial.TryGetValue(material, out var made)) _byMaterial[material] = made = (new(), new(), new());

            var first = made.Positions.Count;

            made.Positions.AddRange(positions.Select(position => Turn(position) * _spot.Scale + new Vector3(_spot.X, _spot.Y, _spot.Z)));
            made.Normals.AddRange(normals.Select(Turn));

            for (var i = 0; i < triangles.Length; i += 3)
            {
                var (a, b, c) = (triangles[i], triangles[i + 1], triangles[i + 2]);
                var isFront = Vector3.Dot(Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]), normals[a] + normals[b] + normals[c]) > 0f;

                made.Triangles.AddRange(isFront ? new[] { first + a, first + b, first + c } : new[] { first + a, first + c, first + b });
            }
        }

        /// <summary>A quarter turn, for a part that stands sideways.</summary>
        private Vector3 Turn(Vector3 v) => _spot.IsTurned ? new Vector3(v.Z, v.Y, -v.X) : v;

        public IReadOnlyList<ModelMesh> Meshes() => _byMaterial
            .Select(pair => new ModelMesh(pair.Key, pair.Value.Positions.ToArray(), pair.Value.Normals.ToArray(), new Vector2[pair.Value.Positions.Count], pair.Value.Triangles.ToArray()))
            .ToArray();
    }
}
