using System.Diagnostics;
using HelodermaBackend.DataExtractors;
using KTrie;

public class NNPPProvider : DataProvider
{
    public override ProviderInfo GetInfo()
    {
        return new ProviderInfo(
            "NOMENCLATURE NATIONALE DES PRODUITS PHARMACEUTIQUES",
            "Provides suggestions from the Algerian NOMENCLATURE NATIONALE DES PRODUITS PHARMACEUTIQUES",
            status
        );
    }
    private Status status = Status.LOADING;
    public override string[] GetLanguages() => ["fr", "en"];

    private List<string> medicationsList = new();
    private Trie medicationsTrie = new();
    private const string pdfPath = "datasources/dza-ch-43-01-emd-2018-fra-list-essential-medicines.pdf";

    public NNPPProvider()
    {
        try
        {
            var extractor = new EssentialMedicinesPdfExtractor();

            var result = extractor.Extract(pdfPath);

            foreach (var row in result.Nomenclature)
            {
                medicationsList.Add(row.DenominationCommuneInternationale.ToUpper());
                medicationsTrie.Add(row.DenominationCommuneInternationale.ToUpper());
                medicationsList.Add(row.NomDeMarque.ToUpper());
                medicationsTrie.Add(row.NomDeMarque.ToUpper());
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