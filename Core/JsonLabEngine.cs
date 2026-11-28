using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DotNetJsonLab;

public sealed class JsonLabEngine
{
    public const int MaximumJsonLength = 250_000;
    public const int MaximumDifferences = 250;

    public JsonLabResult Evaluate(JsonLabRequest request)
    {
        var comparisons = Enum.GetValues<JsonProfile>()
            .Select(profile => EvaluateProfile(request with { Profile = profile }, BuildOptions(profile, request.CustomSettings)))
            .ToArray();
        return new(comparisons.Single(x => x.Profile == request.Profile), comparisons, JsonCodeGenerator.Generate(request));
    }

    public static JsonSerializerOptions BuildOptions(JsonProfile profile, JsonLabSettings custom)
    {
        if (profile == JsonProfile.General) return new JsonSerializerOptions { WriteIndented = true };
        if (profile == JsonProfile.Web) return new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = custom.PropertyNameCaseInsensitive,
            PropertyNamingPolicy = custom.NamingPolicy switch
            {
                NamingPolicyChoice.CamelCase => JsonNamingPolicy.CamelCase,
                NamingPolicyChoice.SnakeCaseLower => JsonNamingPolicy.SnakeCaseLower,
                NamingPolicyChoice.KebabCaseLower => JsonNamingPolicy.KebabCaseLower,
                _ => null
            },
            ReadCommentHandling = custom.AllowComments ? JsonCommentHandling.Skip : JsonCommentHandling.Disallow,
            AllowTrailingCommas = custom.AllowTrailingCommas,
            NumberHandling = custom.NumberHandling switch
            {
                NumberHandlingChoice.AllowReadingFromString => JsonNumberHandling.AllowReadingFromString,
                NumberHandlingChoice.WriteAsString => JsonNumberHandling.WriteAsString,
                NumberHandlingChoice.AllowNamedFloatingPointLiterals => JsonNumberHandling.AllowNamedFloatingPointLiterals,
                _ => JsonNumberHandling.Strict
            },
            UnmappedMemberHandling = custom.UnmappedMemberHandling,
            DefaultIgnoreCondition = custom.DefaultIgnoreCondition,
            RespectRequiredConstructorParameters = custom.RespectRequiredConstructorParameters,
            WriteIndented = custom.WriteIndented,
            ReferenceHandler = custom.ReferenceHandling switch
            {
                ReferenceHandlingChoice.Preserve => ReferenceHandler.Preserve,
                ReferenceHandlingChoice.IgnoreCycles => ReferenceHandler.IgnoreCycles,
                _ => null
            }
        };
        if (custom.EnumAsString) options.Converters.Add(new JsonStringEnumConverter(options.PropertyNamingPolicy));
        return options;
    }

    private static ProfileResult EvaluateProfile(JsonLabRequest request, JsonSerializerOptions options)
    {
        if (request.Json.Length > MaximumJsonLength)
            return Failure(request.Profile, $"JSON exceeds the {MaximumJsonLength:N0} character browser safety limit.");

        try
        {
            var original = ParseNode(request.Json, options);
            var value = request.Mode == JsonLabMode.Serialize
                ? DeserializeWithGeneral(request.ModelKey, request.Json)
                : Deserialize(request.ModelKey, request.Json, options);

            var output = request.Mode switch
            {
                JsonLabMode.Deserialize => JsonSerializer.Serialize(value, value.GetType(), new JsonSerializerOptions { WriteIndented = true }),
                _ => JsonSerializer.Serialize(value, value.GetType(), options)
            };
            var after = JsonNode.Parse(output);
            var differences = request.Mode == JsonLabMode.Deserialize ? [] : Diff(original, after);
            var explanation = Explain(request, options, differences.Count);
            return new(request.Profile, true, differences.Count == 0 ? "Accepted · stable" : $"Accepted · {differences.Count} structural change{(differences.Count == 1 ? "" : "s")}", explanation, output, null, differences);
        }
        catch (JsonException ex)
        {
            var diagnostic = new JsonDiagnostic(CleanMessage(ex.Message), ex.Path, ex.LineNumber, ex.BytePositionInLine, CharacterPosition(request.Json, ex.LineNumber, ex.BytePositionInLine));
            return new(request.Profile, false, "Rejected", ExplainFailure(request.Profile, ex), null, diagnostic, []);
        }
        catch (NotSupportedException ex)
        {
            return new(request.Profile, false, "Rejected", "The selected model or option combination is not supported by System.Text.Json.", null, new(ex.Message, null, null, null), []);
        }
    }

    private static JsonNode? ParseNode(string json, JsonSerializerOptions options) => JsonNode.Parse(json, new JsonNodeOptions { PropertyNameCaseInsensitive = options.PropertyNameCaseInsensitive }, new JsonDocumentOptions { AllowTrailingCommas = options.AllowTrailingCommas, CommentHandling = options.ReadCommentHandling });

    private static object Deserialize(string key, string json, JsonSerializerOptions options) => key switch
    {
        "person" => JsonSerializer.Deserialize<Person>(json, options) ?? throw new JsonException("The JSON value was null."),
        "order" => JsonSerializer.Deserialize<Order>(json, options) ?? throw new JsonException("The JSON value was null."),
        "feature" => JsonSerializer.Deserialize<FeatureFlag>(json, options) ?? throw new JsonException("The JSON value was null."),
        "graph" => JsonSerializer.Deserialize<GraphNode>(json, options) ?? throw new JsonException("The JSON value was null."),
        _ => throw new JsonException("Choose a supported model template.")
    };

    private static object DeserializeWithGeneral(string key, string json)
    {
        var baseline = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, NumberHandling = JsonNumberHandling.AllowReadingFromString };
        baseline.Converters.Add(new JsonStringEnumConverter());
        return Deserialize(key, json, baseline);
    }

    private static IReadOnlyList<JsonDifference> Diff(JsonNode? before, JsonNode? after)
    {
        var changes = new List<JsonDifference>();
        Compare(before, after, "$", changes);
        return changes.Take(MaximumDifferences).ToArray();
    }

    private static void Compare(JsonNode? before, JsonNode? after, string path, List<JsonDifference> changes)
    {
        if (changes.Count >= MaximumDifferences) return;
        if (before is null && after is null) return;
        if (before is null) { changes.Add(new(path, "Added", null, Preview(after))); return; }
        if (after is null) { changes.Add(new(path, "Removed", Preview(before), null)); return; }
        if (before.GetValueKind() != after.GetValueKind()) { changes.Add(new(path, "Type changed", Preview(before), Preview(after))); return; }

        if (before is JsonObject leftObject && after is JsonObject rightObject)
        {
            foreach (var name in leftObject.Select(x => x.Key).Union(rightObject.Select(x => x.Key)).Order())
                Compare(leftObject[name], rightObject[name], $"{path}.{name}", changes);
            return;
        }
        if (before is JsonArray leftArray && after is JsonArray rightArray)
        {
            for (var index = 0; index < Math.Max(leftArray.Count, rightArray.Count); index++)
                Compare(index < leftArray.Count ? leftArray[index] : null, index < rightArray.Count ? rightArray[index] : null, $"{path}[{index}]", changes);
            return;
        }
        if (before.ToJsonString() != after.ToJsonString()) changes.Add(new(path, "Value changed", Preview(before), Preview(after)));
    }

    private static string? Preview(JsonNode? node)
    {
        if (node is null) return null;
        var value = node.ToJsonString();
        return value.Length <= 140 ? value : value[..137] + "…";
    }

    private static string Explain(JsonLabRequest request, JsonSerializerOptions options, int differenceCount)
    {
        var preset = request.Profile switch { JsonProfile.General => "General uses the CLR-oriented defaults", JsonProfile.Web => "Web enables camelCase output, case-insensitive reads, and quoted-number reads", _ => "Custom applies the controls below" };
        var action = request.Mode switch
        {
            JsonLabMode.Deserialize => "The payload was bound to the selected C# model; output is a neutral model projection.",
            JsonLabMode.Serialize => "The editor values were materialized with a permissive baseline, then serialized with this profile.",
            _ => $"The payload was deserialized and serialized with the same profile; {differenceCount} structural differences were found."
        };
        return $"{preset}. {action}";
    }

    private static string ExplainFailure(JsonProfile profile, JsonException ex)
        => $"{profile} stopped at {ex.Path ?? "$"}. System.Text.Json reports a zero-based line and UTF-8 byte offset; the tester displays them as one-based values.";

    private static long? CharacterPosition(string json, long? lineNumber, long? bytePosition)
    {
        if (lineNumber is null || bytePosition is null || lineNumber < 0 || bytePosition < 0) return null;
        var lines = json.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lineNumber >= lines.LongLength) return null;
        var line = lines[(int)lineNumber.Value];
        var bytes = System.Text.Encoding.UTF8.GetBytes(line);
        var count = (int)Math.Min(bytePosition.Value, bytes.Length);
        try { return new System.Text.UTF8Encoding(false, true).GetString(bytes, 0, count).Length; }
        catch (System.Text.DecoderFallbackException) { return null; }
    }

    private static string CleanMessage(string value)
    {
        var pathIndex = value.IndexOf(" Path: ", StringComparison.Ordinal);
        return pathIndex >= 0 ? value[..pathIndex] : value;
    }

    private static ProfileResult Failure(JsonProfile profile, string message) => new(profile, false, "Rejected", message, null, new(message, "$", null, null), []);
}
