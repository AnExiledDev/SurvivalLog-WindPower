using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace WindPower.Tests;

/// <summary>A game method's argument. The type is written short, the way C# source writes it, such as List&lt;Furniture&gt;.</summary>
internal sealed record GameParameter(string Name, string Type, bool IsByRef);

/// <summary>A game method. Callers is how many places in the game call it directly, as counted when the interop DLLs were made.</summary>
internal sealed record GameMethod(string Name, bool IsVirtual, int Callers, string Returns, IReadOnlyList<GameParameter> Parameters);

/// <summary>The game's classes, read from game-ref's HotUpdate.dll as metadata, so nothing from the game loads.</summary>
internal static class GameTypes
{
    private static readonly Lazy<ILookup<string, GameMethod>> Index = new(Read);

    /// <summary>The methods of every game class with this short name, by "Class.Method".</summary>
    public static IEnumerable<GameMethod> Methods(string type, string method) => Index.Value[type + "." + method];

    private static ILookup<string, GameMethod> Read()
    {
        using var pe = new PEReader(File.OpenRead(Repo.Above("game-ref", "BepInEx", "interop", "HotUpdate.dll")));

        var md = pe.GetMetadataReader();
        var found = new List<(string Key, GameMethod Method)>();

        foreach (var handle in md.TypeDefinitions)
        {
            var type = md.GetTypeDefinition(handle);

            foreach (var methodHandle in type.GetMethods())
            {
                var method = Describe(md, md.GetMethodDefinition(methodHandle));

                found.Add((md.GetString(type.Name) + "." + method.Name, method));
            }
        }

        return found.ToLookup(pair => pair.Key, pair => pair.Method);
    }

    private static GameMethod Describe(MetadataReader md, MethodDefinition method)
    {
        var signature = method.DecodeSignature(new ShortNames(), null);
        var names = method.GetParameters().Select(md.GetParameter).Where(parameter => parameter.SequenceNumber > 0).ToDictionary(parameter => parameter.SequenceNumber - 1, parameter => md.GetString(parameter.Name));
        var parameters = signature.ParameterTypes.Select((type, i) => new GameParameter(names.GetValueOrDefault(i, ""), type.TrimEnd('&'), type.EndsWith('&'))).ToList();

        return new GameMethod(md.GetString(method.Name), method.Attributes.HasFlag(MethodAttributes.Virtual), Callers(md, method), signature.ReturnType, parameters);
    }

    /// <summary>The number in the method's [CallerCount], which Il2CppInterop writes on every game method.</summary>
    private static int Callers(MetadataReader md, MethodDefinition method)
    {
        foreach (var handle in method.GetCustomAttributes())
        {
            var attribute = md.GetCustomAttribute(handle);

            if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;

            var parent = md.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;

            if (parent.Kind != HandleKind.TypeReference || md.GetString(md.GetTypeReference((TypeReferenceHandle)parent).Name) != "CallerCountAttribute") continue;

            var value = md.GetBlobReader(attribute.Value);

            value.ReadUInt16();

            return value.ReadInt32();
        }

        return 0;
    }

    /// <summary>Writes a signature's types without namespaces.</summary>
    private sealed class ShortNames : ISignatureTypeProvider<string, object?>
    {
        public string GetPrimitiveType(PrimitiveTypeCode code) => code switch
        {
            PrimitiveTypeCode.Boolean => "bool",
            PrimitiveTypeCode.Int32 => "int",
            PrimitiveTypeCode.Int64 => "long",
            PrimitiveTypeCode.Single => "float",
            PrimitiveTypeCode.Double => "double",
            PrimitiveTypeCode.String => "string",
            PrimitiveTypeCode.Object => "object",
            PrimitiveTypeCode.Void => "void",
            _ => code.ToString(),
        };

        public string GetTypeFromDefinition(MetadataReader md, TypeDefinitionHandle handle, byte kind) => Plain(md.GetString(md.GetTypeDefinition(handle).Name));
        public string GetTypeFromReference(MetadataReader md, TypeReferenceHandle handle, byte kind) => Plain(md.GetString(md.GetTypeReference(handle).Name));
        public string GetTypeFromSpecification(MetadataReader md, object? context, TypeSpecificationHandle handle, byte kind) => md.GetTypeSpecification(handle).DecodeSignature(this, context);
        public string GetGenericInstantiation(string type, ImmutableArray<string> arguments) => type + "<" + string.Join(",", arguments) + ">";
        public string GetByReferenceType(string type) => type + "&";
        public string GetSZArrayType(string type) => type + "[]";
        public string GetArrayType(string type, ArrayShape shape) => type + "[,]";
        public string GetPointerType(string type) => type + "*";
        public string GetPinnedType(string type) => type;
        public string GetModifiedType(string modifier, string type, bool isRequired) => type;
        public string GetFunctionPointerType(MethodSignature<string> signature) => "delegate*";
        public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
        public string GetGenericTypeParameter(object? context, int index) => "!" + index;

        private static string Plain(string name) => name.Split('`')[0];
    }
}
