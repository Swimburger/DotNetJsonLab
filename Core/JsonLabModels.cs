using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotNetJsonLab;

public enum JsonLabMode { Deserialize, Serialize, RoundTrip }
public enum JsonProfile { General, Web, Custom }
public enum NamingPolicyChoice { Unchanged, CamelCase, SnakeCaseLower, KebabCaseLower }
public enum NumberHandlingChoice { Strict, AllowReadingFromString, WriteAsString, AllowNamedFloatingPointLiterals }
public enum ReferenceHandlingChoice { Default, Preserve, IgnoreCycles }

public sealed record JsonLabSettings(
    bool PropertyNameCaseInsensitive = false,
    NamingPolicyChoice NamingPolicy = NamingPolicyChoice.Unchanged,
    bool AllowComments = false,
    bool AllowTrailingCommas = false,
    NumberHandlingChoice NumberHandling = NumberHandlingChoice.Strict,
    JsonUnmappedMemberHandling UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    JsonIgnoreCondition DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    bool RespectRequiredConstructorParameters = false,
    bool EnumAsString = false,
    bool WriteIndented = true,
    ReferenceHandlingChoice ReferenceHandling = ReferenceHandlingChoice.Default);

public sealed record JsonLabRequest(string Json, string ModelKey, JsonLabMode Mode, JsonProfile Profile, JsonLabSettings CustomSettings);

public sealed record JsonDiagnostic(string Message, string? Path, long? LineNumber, long? BytePositionInLine, long? CharacterPositionInLine = null);
public sealed record JsonDifference(string Path, string Kind, string? Before, string? After);
public sealed record ProfileResult(JsonProfile Profile, bool Success, string Classification, string Explanation, string? Output, JsonDiagnostic? Diagnostic, IReadOnlyList<JsonDifference> Differences);
public sealed record JsonLabResult(ProfileResult Selected, IReadOnlyList<ProfileResult> Comparisons, string GeneratedCode);

public enum AccountStatus { Active, Suspended, Invited }

public sealed record Person
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public int Age { get; init; }
    public string? Nickname { get; init; }
    public AccountStatus Status { get; init; }
    public Address? Address { get; init; }
}

public sealed record Address
{
    public required string City { get; init; }
    public string? PostalCode { get; init; }
}

public sealed record Order
{
    public required string OrderId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public decimal Total { get; init; }
    public List<OrderLine> Lines { get; init; } = [];
}

public sealed record OrderLine
{
    public required string Sku { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}

public sealed record FeatureFlag
{
    public required string Name { get; init; }
    public bool Enabled { get; init; }
    public int? RolloutPercentage { get; init; }
}

public sealed record GraphNode
{
    public required string Name { get; init; }
    public GraphNode? Next { get; init; }
}

public sealed record ModelTemplate(string Key, string Label, string Description, string Json, string Source);
