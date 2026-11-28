namespace DotNetJsonLab.Data;

public sealed record JsonExperiment(string Key, string Label, string Description, string ModelKey, JsonLabMode Mode, JsonProfile Profile, JsonLabSettings Settings, string Json);

public static class JsonExperiments
{
    public static readonly IReadOnlyList<JsonExperiment> All =
    [
        new("web-casing", "Web camelCase + enum", "See how the Web defaults accept case-insensitive camelCase while enum strings still need a converter.", "person", JsonLabMode.RoundTrip, JsonProfile.Custom,
            new(PropertyNameCaseInsensitive: true, NamingPolicy: NamingPolicyChoice.CamelCase, EnumAsString: true, WriteIndented: true),
            """{"firstName":"Ada","lastName":"Lovelace","age":36,"nickname":null,"status":"Active","address":{"city":"London","postalCode":null}}"""),
        new("strict-unmapped", "Reject unknown members", "Turn unmapped-member handling into a schema guard and inspect JsonException.Path.", "person", JsonLabMode.Deserialize, JsonProfile.Custom,
            new(PropertyNameCaseInsensitive: true, NamingPolicy: NamingPolicyChoice.CamelCase, UnmappedMemberHandling: System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow, EnumAsString: true),
            """{"firstName":"Grace","lastName":"Hopper","age":85,"status":"Active","rank":"Rear Admiral"}"""),
        new("numbers-as-text", "Numbers in strings", "Compare strict number handling with AllowReadingFromString.", "order", JsonLabMode.RoundTrip, JsonProfile.Custom,
            new(PropertyNameCaseInsensitive: true, NamingPolicy: NamingPolicyChoice.CamelCase, NumberHandling: NumberHandlingChoice.AllowReadingFromString),
            """{"orderId":"A-1042","createdAt":"2026-11-26T09:30:00Z","total":"19.98","lines":[{"sku":"DOTNET-11","quantity":"2","unitPrice":"9.99"}]}"""),
        new("comments-trailing", "Comments + trailing commas", "Exercise ReadCommentHandling.Skip and AllowTrailingCommas—both are off by default.", "feature", JsonLabMode.Deserialize, JsonProfile.Custom,
            new(PropertyNameCaseInsensitive: true, NamingPolicy: NamingPolicyChoice.CamelCase, AllowComments: true, AllowTrailingCommas: true),
            """
            {
              // staged rollout
              "name": "new-checkout",
              "enabled": true,
              "rolloutPercentage": 25,
            }
            """),
        new("missing-required", "Missing required member", "Required properties produce a JsonException after the object is read.", "person", JsonLabMode.Deserialize, JsonProfile.General, new(),
            """{"FirstName":"Margaret","Age":32,"Status":0}"""),
        new("ignore-defaults", "Omit nulls and defaults", "Serialize a model while omitting null, false, zero, and other default values.", "feature", JsonLabMode.Serialize, JsonProfile.Custom,
            new(NamingPolicy: NamingPolicyChoice.CamelCase, DefaultIgnoreCondition: System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault),
            """{"Name":"dark-launch","Enabled":false,"RolloutPercentage":null}"""),
        new("invalid-syntax", "Find a syntax error", "See the exact JSON path, line, UTF-8 byte, and character position reported for malformed input.", "person", JsonLabMode.Deserialize, JsonProfile.General, new(),
            """
            {
              "FirstName": "Ada",
              "LastName": "Lovelace",
              "Age": 36,
            }
            """),
        new("enum-converter", "Enum string needs a converter", "A string enum is rejected by the defaults and accepted when JsonStringEnumConverter is enabled.", "person", JsonLabMode.Deserialize, JsonProfile.Custom,
            new(PropertyNameCaseInsensitive: true, NamingPolicy: NamingPolicyChoice.CamelCase, EnumAsString: false),
            """{"firstName":"Ada","lastName":"Lovelace","status":"Active"}"""),
        new("reference-cycle", "$id/$ref object cycle", "ReferenceHandler.Preserve reconstructs and writes an object cycle using metadata properties.", "graph", JsonLabMode.RoundTrip, JsonProfile.Custom,
            new(PropertyNameCaseInsensitive: true, NamingPolicy: NamingPolicyChoice.CamelCase, ReferenceHandling: ReferenceHandlingChoice.Preserve),
            """{"$id":"1","name":"first","next":{"$id":"2","name":"second","next":{"$ref":"1"}}}""")
    ];
}

public static class ModelTemplates
{
    public static readonly IReadOnlyList<ModelTemplate> All =
    [
        new("person", "Person + Address", "Required strings, nullable members, nested object, and an enum.", JsonExperiments.All[0].Json,
            """
            public sealed record Person
            {
                public required string FirstName { get; init; }
                public required string LastName { get; init; }
                public int Age { get; init; }
                public string? Nickname { get; init; }
                public AccountStatus Status { get; init; }
                public Address? Address { get; init; }
            }
            """),
        new("order", "Order + line items", "DateTimeOffset, decimal values, and a typed collection.", JsonExperiments.All[2].Json,
            """
            public sealed record Order
            {
                public required string OrderId { get; init; }
                public DateTimeOffset CreatedAt { get; init; }
                public decimal Total { get; init; }
                public List<OrderLine> Lines { get; init; } = [];
            }
            """),
        new("feature", "Feature flag", "Required name, Boolean default, and a nullable integer.", JsonExperiments.All[3].Json,
            """
            public sealed record FeatureFlag
            {
                public required string Name { get; init; }
                public bool Enabled { get; init; }
                public int? RolloutPercentage { get; init; }
            }
            """),
        new("graph", "Linked graph", "A recursive model that demonstrates $id/$ref preservation and reference cycles.", JsonExperiments.All.Single(x => x.Key == "reference-cycle").Json,
            """
            public sealed record GraphNode
            {
                public required string Name { get; init; }
                public GraphNode? Next { get; init; }
            }
            """)
    ];
}
