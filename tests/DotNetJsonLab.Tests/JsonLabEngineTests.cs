using System.Text.Json.Serialization;
using DotNetJsonLab;

public sealed class JsonLabEngineTests
{
    private readonly JsonLabEngine engine = new();

    [Fact]
    public void CustomProfileReadsQuotedNumbers()
    {
        var settings = new JsonLabSettings(true, NamingPolicyChoice.CamelCase, NumberHandling: NumberHandlingChoice.AllowReadingFromString);
        var result = engine.Evaluate(new("""{"orderId":"A1","createdAt":"2026-01-01T00:00:00Z","total":"2.5","lines":[]}""", "order", JsonLabMode.RoundTrip, JsonProfile.Custom, settings));
        Assert.True(result.Selected.Success);
        Assert.Contains("2.5", result.Selected.Output);
    }

    [Fact]
    public void StrictUnmappedMemberReportsPath()
    {
        var settings = new JsonLabSettings(true, NamingPolicyChoice.CamelCase, UnmappedMemberHandling: JsonUnmappedMemberHandling.Disallow, EnumAsString: true);
        var result = engine.Evaluate(new("""{"firstName":"Ada","lastName":"Lovelace","status":"Active","extra":1}""", "person", JsonLabMode.Deserialize, JsonProfile.Custom, settings));
        Assert.False(result.Selected.Success);
        Assert.Contains("extra", result.Selected.Diagnostic!.Path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MissingRequiredMemberIsRejected()
    {
        var result = engine.Evaluate(new("""{"FirstName":"Ada"}""", "person", JsonLabMode.Deserialize, JsonProfile.General, new()));
        Assert.False(result.Selected.Success);
        Assert.Contains("required", result.Selected.Diagnostic!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CamelCaseRoundTripClassifiesPropertyChanges()
    {
        var result = engine.Evaluate(new("""{"FirstName":"Ada","LastName":"Lovelace","Status":0}""", "person", JsonLabMode.Serialize, JsonProfile.Custom, new(NamingPolicy: NamingPolicyChoice.CamelCase)));
        Assert.True(result.Selected.Success);
        Assert.Contains(result.Selected.Differences, x => x.Kind == "Removed" && x.Path == "$.FirstName");
        Assert.Contains(result.Selected.Differences, x => x.Kind == "Added" && x.Path == "$.firstName");
    }

    [Fact]
    public void CodeGenerationIncludesSelectedOptionsAndModel()
    {
        var result = engine.Evaluate(new("""{"Name":"flag","Enabled":true}""", "feature", JsonLabMode.Serialize, JsonProfile.Custom, new(EnumAsString: true)));
        Assert.Contains("JsonStringEnumConverter", result.GeneratedCode);
        Assert.Contains("record FeatureFlag", result.GeneratedCode);
        Assert.Contains("JsonSerializer.Serialize", result.GeneratedCode);
    }

    [Fact]
    public void SyntaxFailureReportsUtf8ByteAndCharacterPositions()
    {
        var result = engine.Evaluate(new("{\n  \"FirstName\": \"Ada\",\n  \"Age\": nope\n}", "person", JsonLabMode.Deserialize, JsonProfile.General, new()));
        Assert.False(result.Selected.Success);
        Assert.NotNull(result.Selected.Diagnostic!.LineNumber);
        Assert.NotNull(result.Selected.Diagnostic.BytePositionInLine);
        Assert.NotNull(result.Selected.Diagnostic.CharacterPositionInLine);
    }

    [Fact]
    public void PreserveReferenceRoundTripsCycleMetadata()
    {
        const string json = """{"$id":"1","name":"first","next":{"$id":"2","name":"second","next":{"$ref":"1"}}}""";
        var settings = new JsonLabSettings(true, NamingPolicyChoice.CamelCase, ReferenceHandling: ReferenceHandlingChoice.Preserve);
        var result = engine.Evaluate(new(json, "graph", JsonLabMode.RoundTrip, JsonProfile.Custom, settings));
        Assert.True(result.Selected.Success);
        Assert.Contains("\"$ref\"", result.Selected.Output);
    }
}
