using HelodermaBackend.DataExtractors;
using KTrie;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

public class ICD11ArabicProvider : DataProvider
{
    public override ProviderInfo GetInfo()
    {
        return new ProviderInfo(
            "ICD11",
            "Provides suggestions from the WHO arabic version of the ICD11 dataset",
            status
        );
    }
    private Status status = Status.LOADING;
    public override string[] GetLanguages() => ["ar"];

    private List<string> diseasesList = new();
    private Trie diseasesTrie = new();

    private static Regex regex = new Regex("^[A-Z ]+");
    public ICD11ArabicProvider()
    {
        try
        {
            var file = File.ReadAllText("datasources/SimpleTabulation-ICD-11-MMS-ar.tsv");
            var lines = file.Split('\n');
            for(int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                var words = line.Split('\t');
                if(words.Length < 6 || string.IsNullOrEmpty(words[5])) continue;
                var disease = words[5].Replace("-", "").Trim();
                diseasesList.Add(disease);
                diseasesTrie.Add(disease);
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
        => diseasesTrie.EnumerateByPrefix(prefix).Take(k).ToList();


}