using HelodermaBackend.DataExtractors;
using KTrie;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

public class CIM10Provider : DataProvider
{
    public override ProviderInfo GetInfo()
    {
        return new ProviderInfo(
            "CIM10",
            "Provides suggestions from the Canadian version of CIM 10",
            status
        );
    }
    private Status status = Status.LOADING;
    public override string[] GetLanguages() => ["fr"];

    private List<string> diseasesList = new();
    private Trie diseasesTrie = new();

    private static Regex regex = new Regex("^[A-Z ]+");
    public CIM10Provider()
    {
        try
        {
            var file = File.ReadAllText("datasources/CIM10.tsv");
            var lines = file.Split('\n');
            foreach (var line in lines)
            {
                var words = line.Split('\t');
                var disease = words[0];
                if(string.IsNullOrEmpty(disease)) continue;
                disease = disease.Trim().ToUpper();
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
        => diseasesTrie.EnumerateByPrefix(prefix.ToUpper()).Take(k).ToList();


}