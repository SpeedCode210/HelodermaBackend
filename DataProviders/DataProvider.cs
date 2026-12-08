using System.Text.Json.Serialization;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Status
{
    LOADING,
    READY,
    FAILED
}


public readonly struct ProviderInfo
{
    public string Name { get; }
    public string Description { get; }
    public Status Status { get; }

    [JsonConstructor]
    public ProviderInfo(string name, string description, Status status)
    {
        Name = name;
        Description = description;
        Status = status;
    }
}
public abstract class DataProvider
{

    public abstract ProviderInfo GetInfo();
    public abstract string[] GetLanguages();
    public abstract IEnumerable<string> GetElements();
    public abstract IEnumerable<string> GetSuggestions(string prefix, int k = 5);

}