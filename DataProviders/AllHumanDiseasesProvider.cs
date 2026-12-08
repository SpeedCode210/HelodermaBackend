using HelodermaBackend.DataExtractors;
using KTrie;
using System.Diagnostics;
using System.Net.Http.Headers;

public class AllHumanDiseasesProvider : DataProvider
{
    public override ProviderInfo GetInfo()
    {
        return new ProviderInfo(
            "all-human-diseases",
            "Provides suggestions from https://huggingface.co/datasets/nisten/all-human-diseases",
            status
        );
    }
    private Status status = Status.LOADING;
    public override string[] GetLanguages() => ["en"];

    private List<string> diseasesList = new();
    private Trie diseasesTrie = new();

    public AllHumanDiseasesProvider()
    {
        GetData();
    }

    private async void GetData()
    {
        try
        {
            const string repoId = "nisten/all-human-diseases";
            const string filePath = "draft_list_of_all_human_diseases_and_conditions_august_2024.csv";
            string downloadUrl = $"https://huggingface.co/datasets/{repoId}/resolve/main/{filePath}";

            using var http = new HttpClient();
            string? token = Environment.GetEnvironmentVariable("HUGGING_FACE_TOKEN");
            if (!string.IsNullOrWhiteSpace(token))
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            string csvContent = await http.GetStringAsync(downloadUrl);

            using var reader = new StringReader(csvContent);
            string? header = await reader.ReadLineAsync();

            while (await reader.ReadLineAsync() is { } line)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    foreach (string disease in line.Split('|'))
                    {
                        diseasesList.Add(disease.Trim().ToUpper());
                        diseasesTrie.Add(disease.Trim().ToUpper());
                    }
                }
            }

            status = Status.READY;
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            status = Status.FAILED;
        }
    }

    public override List<string> GetElements()
        => diseasesList;


    public override List<string> GetSuggestions(string prefix, int k = 5)
        => diseasesTrie.EnumerateByPrefix(prefix.ToUpper()).Take(k).ToList();


}