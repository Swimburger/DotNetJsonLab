using System.Text;
using System.Text.Json.Serialization;
using DotNetJsonLab.Data;

namespace DotNetJsonLab;

public static class JsonCodeGenerator
{
    public static string Generate(JsonLabRequest request)
    {
        var model = ModelTemplates.All.Single(x => x.Key == request.ModelKey);
        var typeName = request.ModelKey switch { "person" => "Person", "order" => "Order", "graph" => "GraphNode", _ => "FeatureFlag" };
        var builder = new StringBuilder("using System.Text.Json;\nusing System.Text.Json.Serialization;\n\n");
        builder.AppendLine(BuildOptions(request));
        builder.AppendLine();
        builder.AppendLine(request.Mode switch
        {
            JsonLabMode.Serialize => $"var value = JsonSerializer.Deserialize<{typeName}>(json, new JsonSerializerOptions {{ PropertyNameCaseInsensitive = true }})!;\nvar output = JsonSerializer.Serialize(value, options);",
            JsonLabMode.Deserialize => $"var value = JsonSerializer.Deserialize<{typeName}>(json, options)!;",
            _ => $"var value = JsonSerializer.Deserialize<{typeName}>(json, options)!;\nvar output = JsonSerializer.Serialize(value, options);"
        });
        builder.AppendLine();
        builder.AppendLine(model.Source);
        if (request.ModelKey == "person") builder.AppendLine("\npublic enum AccountStatus { Active, Suspended, Invited }\npublic sealed record Address { public required string City { get; init; } public string? PostalCode { get; init; } }");
        if (request.ModelKey == "order") builder.AppendLine("\npublic sealed record OrderLine { public required string Sku { get; init; } public int Quantity { get; init; } public decimal UnitPrice { get; init; } }");
        return builder.ToString();
    }

    private static string BuildOptions(JsonLabRequest request)
    {
        if (request.Profile == JsonProfile.General) return "var options = new JsonSerializerOptions { WriteIndented = true };";
        if (request.Profile == JsonProfile.Web) return "var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };";
        var s = request.CustomSettings;
        var policy = s.NamingPolicy switch { NamingPolicyChoice.CamelCase => "JsonNamingPolicy.CamelCase", NamingPolicyChoice.SnakeCaseLower => "JsonNamingPolicy.SnakeCaseLower", NamingPolicyChoice.KebabCaseLower => "JsonNamingPolicy.KebabCaseLower", _ => "null" };
        var number = s.NumberHandling switch { NumberHandlingChoice.AllowReadingFromString => "JsonNumberHandling.AllowReadingFromString", NumberHandlingChoice.WriteAsString => "JsonNumberHandling.WriteAsString", NumberHandlingChoice.AllowNamedFloatingPointLiterals => "JsonNumberHandling.AllowNamedFloatingPointLiterals", _ => "JsonNumberHandling.Strict" };
        var code = $$"""
var options = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = {{s.PropertyNameCaseInsensitive.ToString().ToLowerInvariant()}},
    PropertyNamingPolicy = {{policy}},
    ReadCommentHandling = JsonCommentHandling.{{(s.AllowComments ? "Skip" : "Disallow")}},
    AllowTrailingCommas = {{s.AllowTrailingCommas.ToString().ToLowerInvariant()}},
    NumberHandling = {{number}},
    UnmappedMemberHandling = JsonUnmappedMemberHandling.{{s.UnmappedMemberHandling}},
    DefaultIgnoreCondition = JsonIgnoreCondition.{{s.DefaultIgnoreCondition}},
    RespectRequiredConstructorParameters = {{s.RespectRequiredConstructorParameters.ToString().ToLowerInvariant()}},
    WriteIndented = {{s.WriteIndented.ToString().ToLowerInvariant()}},
    ReferenceHandler = {{s.ReferenceHandling switch { ReferenceHandlingChoice.Preserve => "ReferenceHandler.Preserve", ReferenceHandlingChoice.IgnoreCycles => "ReferenceHandler.IgnoreCycles", _ => "null" }}}
};
""";
        if (s.EnumAsString) code += "options.Converters.Add(new JsonStringEnumConverter(options.PropertyNamingPolicy));\n";
        return code.TrimEnd();
    }
}
