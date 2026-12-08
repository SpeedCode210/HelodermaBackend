using System.Diagnostics;
using System.Text.RegularExpressions;
using HelodermaBackend.DataExtractors;
using KTrie;

public class BDPMProvider : DataProvider
{

    public override ProviderInfo GetInfo()
    {
        return new ProviderInfo(
            "Base de Données Publique des Médicaments",
            "Provides suggestions from the French Base de Données Publique des Médicaments",
            status
        );
    }
    private Status status = Status.LOADING;

    public override string[] GetLanguages() => ["fr", "en"];

    private List<string> medicationsList = new();
    private Trie medicationsTrie = new();

    private static Regex regex = new Regex("^[A-Z ]+");
    public BDPMProvider()
    {
        try
        {
            var file = File.ReadAllText("datasources/CIS_bdpm.tsv");
            var lines = file.Split('\n');
            foreach (var line in lines)
            {
                var words = line.Split('\t');
                if (words.Length < 2) continue;

                var medication = words[1];
                medication = regex.Match(medication).Value.Trim();
                medicationsList.Add(medication);
                medicationsTrie.Add(medication);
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
        => medicationsList;


    public override List<string> GetSuggestions(string prefix, int k = 5)
        => medicationsTrie.EnumerateByPrefix(prefix.ToUpper()).Take(k).ToList();


}