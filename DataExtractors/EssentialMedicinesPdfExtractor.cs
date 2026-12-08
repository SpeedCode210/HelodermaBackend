using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace HelodermaBackend.DataExtractors;

public sealed class EssentialMedicinesPdfExtractor
{
    private const int HeaderRowCount = 3;

    private static readonly IReadOnlyList<StripSpec> NomenclatureStrips =
    [
        new StripSpec(1, 242, 7),
        new StripSpec(243, 484, 7),
        new StripSpec(485, 726, 5)
    ];

    private static readonly IReadOnlyList<StripSpec> WithdrawnProductStrips =
    [
        new StripSpec(727, 875, 7),
        new StripSpec(876, 1024, 7),
        new StripSpec(1025, 1173, 4)
    ];

    private static readonly string[] NomenclatureHeaders =
    [
        "numero",
        "numero_enregistrement",
        "code",
        "denomination_commune_internationale",
        "nom_de_marque",
        "forme",
        "dosage",
        "conditionnement",
        "liste",
        "p1",
        "p2",
        "obs",
        "laboratoire_detenteur_decision",
        "pays_laboratoire_detenteur",
        "date_enregistrement_initial",
        "date_enregistrement_final",
        "type",
        "statut",
        "duree_de_stabilite"
    ];

    private static readonly string[] WithdrawnProductHeaders =
    [
        "numero",
        "numero_enregistrement",
        "code",
        "denomination_commune_internationale",
        "nom_de_marque",
        "forme",
        "dosage",
        "conditionnement",
        "liste",
        "p1",
        "p2",
        "laboratoire_detenteur_decision",
        "pays_laboratoire_detenteur",
        "date_enregistrement_initial",
        "type",
        "statut",
        "date_de_retrait",
        "motif_de_retrait"
    ];

    public EssentialMedicinesExtraction Extract(string pdfPath)
    {
        using var document = PdfDocument.Open(pdfPath);

        var nomenclatureRows = ExtractWideTable(document, NomenclatureStrips, 4611, "nomenclature");
        var withdrawnRows = ExtractWideTable(document, WithdrawnProductStrips, 2370, "withdrawn products");

        return new EssentialMedicinesExtraction(
            nomenclatureRows.Select(MapNomenclatureRow).ToArray(),
            withdrawnRows.Select(MapWithdrawnProductRow).ToArray());
    }

    public void ExtractToCsv(string pdfPath, string outputDirectory)
    {
        var extraction = Extract(pdfPath);
        Directory.CreateDirectory(outputDirectory);

        WriteCsv(
            Path.Combine(outputDirectory, "nomenclature.csv"),
            NomenclatureHeaders,
            extraction.Nomenclature.Select(row => new[]
            {
                row.Numero,
                row.NumeroEnregistrement,
                row.Code,
                row.DenominationCommuneInternationale,
                row.NomDeMarque,
                row.Forme,
                row.Dosage,
                row.Conditionnement,
                row.Liste,
                row.P1,
                row.P2,
                row.Obs,
                row.LaboratoireDetenteurDecision,
                row.PaysLaboratoireDetenteur,
                row.DateEnregistrementInitial,
                row.DateEnregistrementFinal,
                row.TypeProduit,
                row.Statut,
                row.DureeDeStabilite
            }));

        WriteCsv(
            Path.Combine(outputDirectory, "produits_retrait.csv"),
            WithdrawnProductHeaders,
            extraction.WithdrawnProducts.Select(row => new[]
            {
                row.Numero,
                row.NumeroEnregistrement,
                row.Code,
                row.DenominationCommuneInternationale,
                row.NomDeMarque,
                row.Forme,
                row.Dosage,
                row.Conditionnement,
                row.Liste,
                row.P1,
                row.P2,
                row.LaboratoireDetenteurDecision,
                row.PaysLaboratoireDetenteur,
                row.DateEnregistrementInitial,
                row.TypeProduit,
                row.Statut,
                row.DateRetrait,
                row.MotifRetrait
            }));
    }

    private static IReadOnlyList<IReadOnlyList<string>> ExtractWideTable(
        PdfDocument document,
        IReadOnlyList<StripSpec> stripSpecs,
        int expectedRowCount,
        string tableName)
    {
        var strips = stripSpecs.Select(spec => ExtractStrip(document, spec)).ToArray();
        var pageCount = strips[0].Count;

        if (strips.Any(strip => strip.Count != pageCount))
        {
            throw new InvalidDataException($"The {tableName} column strips do not contain the same number of pages.");
        }

        var rows = new List<IReadOnlyList<string>>(expectedRowCount);

        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            var rowCount = strips[0][pageIndex].Count;

            for (var stripIndex = 1; stripIndex < strips.Length; stripIndex++)
            {
                var actualCount = strips[stripIndex][pageIndex].Count;
                if (actualCount != rowCount)
                {
                    throw new InvalidDataException(
                        $"Row count mismatch in {tableName}, page offset {pageIndex + 1}: " +
                        $"first strip has {rowCount}, strip {stripIndex + 1} has {actualCount}.");
                }
            }

            for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                var combinedRow = new List<string>();

                for (var stripIndex = 0; stripIndex < strips.Length; stripIndex++)
                {
                    var row = strips[stripIndex][pageIndex][rowIndex];
                    var expectedColumns = stripSpecs[stripIndex].ColumnCount;

                    if (row.Count != expectedColumns)
                    {
                        throw new InvalidDataException(
                            $"Column count mismatch in {tableName}, page offset {pageIndex + 1}, row {rowIndex + 1}, " +
                            $"strip {stripIndex + 1}: expected {expectedColumns}, got {row.Count}.");
                    }

                    combinedRow.AddRange(row);
                }

                rows.Add(combinedRow);
            }
        }

        ValidateRows(rows, expectedRowCount, tableName);
        return rows;
    }

    private static List<List<List<string>>> ExtractStrip(PdfDocument document, StripSpec spec)
    {
        var pages = new List<List<List<string>>>(spec.EndPage - spec.StartPage + 1);

        for (var pageNumber = spec.StartPage; pageNumber <= spec.EndPage; pageNumber++)
        {
            var rows = ExtractLatticeRows(document.GetPage(pageNumber));

            if (pageNumber == spec.StartPage)
            {
                if (rows.Count < HeaderRowCount)
                {
                    throw new InvalidDataException($"Page {pageNumber} does not contain the expected table header rows.");
                }

                rows = rows.Skip(HeaderRowCount).ToList();
            }

            pages.Add(rows);
        }

        return pages;
    }

    private static List<List<string>> ExtractLatticeRows(Page page)
    {
        var rectangles = GetDrawnRectangles(page).ToArray();
        var verticalCenters = ClusterPositions(rectangles
            .Where(rectangle => rectangle.Width <= 2 && rectangle.Height >= 100)
            .Select(CenterX))
            .OrderBy(position => position)
            .ToArray();

        if (verticalCenters.Length < 2)
        {
            return [];
        }

        var horizontalCenters = ExtractHorizontalCenters(
                rectangles,
                verticalCenters[0],
                verticalCenters[^1])
            .OrderByDescending(position => position)
            .ToArray();

        if (horizontalCenters.Length < 2)
        {
            return [];
        }

        var rowCount = horizontalCenters.Length - 1;
        var columnCount = verticalCenters.Length - 1;
        var cellWords = new List<Word>[rowCount, columnCount];

        foreach (var word in page.GetWords())
        {
            var centerX = CenterX(word.BoundingBox);
            var centerY = CenterY(word.BoundingBox);
            var columnIndex = FindColumn(verticalCenters, centerX);
            var rowIndex = FindRow(horizontalCenters, centerY);

            if (columnIndex < 0 || rowIndex < 0)
            {
                continue;
            }

            cellWords[rowIndex, columnIndex] ??= [];
            cellWords[rowIndex, columnIndex]!.Add(word);
        }

        var rows = new List<List<string>>(rowCount);

        for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
        {
            var row = new List<string>(columnCount);

            for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                row.Add(CombineWords(cellWords[rowIndex, columnIndex]));
            }

            rows.Add(row);
        }

        return rows;
    }

    private static IEnumerable<PdfRectangle> GetDrawnRectangles(Page page)
    {
        foreach (var path in page.Paths)
        {
            foreach (var subpath in path)
            {
                if (subpath.GetDrawnRectangle() is { } rectangle)
                {
                    yield return rectangle;
                }
            }
        }
    }

    private static IReadOnlyList<double> ExtractHorizontalCenters(
        IReadOnlyCollection<PdfRectangle> rectangles,
        double tableLeft,
        double tableRight)
    {
        var tableWidth = tableRight - tableLeft;
        var groups = new List<HorizontalLineAccumulator>();

        foreach (var rectangle in rectangles.Where(rectangle => rectangle.Height <= 2 && rectangle.Width >= 2))
        {
            var start = Math.Max(rectangle.Left, tableLeft);
            var end = Math.Min(rectangle.Right, tableRight);

            if (end <= start)
            {
                continue;
            }

            var centerY = CenterY(rectangle);
            var group = groups.LastOrDefault(candidate => Math.Abs(candidate.CenterY - centerY) <= 1);

            if (group is null)
            {
                group = new HorizontalLineAccumulator(centerY);
                groups.Add(group);
            }

            group.Intervals.Add((start, end));
        }

        return groups
            .Where(group => UnionLength(group.Intervals) >= tableWidth * 0.6)
            .Select(group => group.CenterY)
            .ToArray();
    }

    private static double UnionLength(IReadOnlyList<(double Start, double End)> intervals)
    {
        double total = 0;
        double? currentStart = null;
        double? currentEnd = null;

        foreach (var interval in intervals.OrderBy(interval => interval.Start))
        {
            if (currentStart is null)
            {
                currentStart = interval.Start;
                currentEnd = interval.End;
                continue;
            }

            if (interval.Start <= currentEnd!.Value + 1)
            {
                currentEnd = Math.Max(currentEnd.Value, interval.End);
            }
            else
            {
                total += currentEnd.Value - currentStart.Value;
                currentStart = interval.Start;
                currentEnd = interval.End;
            }
        }

        if (currentStart is not null)
        {
            total += currentEnd!.Value - currentStart.Value;
        }

        return total;
    }

    private static IReadOnlyList<double> ClusterPositions(IEnumerable<double> positions)
    {
        var clusters = new List<List<double>>();

        foreach (var position in positions.OrderBy(value => value))
        {
            var cluster = clusters.LastOrDefault();

            if (cluster is null || position - cluster.Average() > 1)
            {
                cluster = [];
                clusters.Add(cluster);
            }

            cluster.Add(position);
        }

        return clusters.Select(cluster => cluster.Average()).ToArray();
    }

    private static int FindColumn(IReadOnlyList<double> boundaries, double x)
    {
        if (x < boundaries[0] - 1 || x > boundaries[^1] + 1)
        {
            return -1;
        }

        for (var index = 0; index < boundaries.Count - 1; index++)
        {
            if (x >= boundaries[index] - 1 && x <= boundaries[index + 1] + 1)
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindRow(IReadOnlyList<double> descendingBoundaries, double y)
    {
        if (y > descendingBoundaries[0] + 1 || y < descendingBoundaries[^1] - 1)
        {
            return -1;
        }

        for (var index = 0; index < descendingBoundaries.Count - 1; index++)
        {
            if (y <= descendingBoundaries[index] + 1 && y >= descendingBoundaries[index + 1] - 1)
            {
                return index;
            }
        }

        return -1;
    }

    private static string CombineWords(List<Word>? words)
    {
        if (words is null || words.Count == 0)
        {
            return string.Empty;
        }

        var lines = new List<LineAccumulator>();

        foreach (var word in words
            .OrderByDescending(word => word.BoundingBox.Top)
            .ThenBy(word => word.BoundingBox.Left))
        {
            var line = lines.LastOrDefault();

            if (line is null || Math.Abs(line.Top - word.BoundingBox.Top) > 2)
            {
                line = new LineAccumulator(word.BoundingBox.Top);
                lines.Add(line);
            }

            line.Words.Add(word);
        }

        var text = string.Join(' ', lines.Select(line =>
            string.Join(' ', line.Words.OrderBy(word => word.BoundingBox.Left).Select(word => word.Text))));

        return NormalizeWhitespace(text);
    }

    private static string NormalizeWhitespace(string value)
    {
        return string.Join(' ', value.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
    }

    private static double CenterX(PdfRectangle rectangle) => (rectangle.Left + rectangle.Right) / 2;

    private static double CenterY(PdfRectangle rectangle) => (rectangle.Top + rectangle.Bottom) / 2;

    private static void ValidateRows(IReadOnlyList<IReadOnlyList<string>> rows, int expectedRowCount, string tableName)
    {
        if (rows.Count != expectedRowCount)
        {
            throw new InvalidDataException($"Expected {expectedRowCount} rows in {tableName}, extracted {rows.Count}.");
        }

        for (var index = 0; index < rows.Count; index++)
        {
            if (!int.TryParse(rows[index][0], out var rowNumber) || rowNumber != index + 1)
            {
                throw new InvalidDataException(
                    $"Invalid row numbering in {tableName} at extracted row {index + 1}: expected {index + 1}, got '{rows[index][0]}'.");
            }
        }
    }

    private static NomenclatureEntry MapNomenclatureRow(IReadOnlyList<string> row)
    {
        return new NomenclatureEntry(
            row[0], row[1], row[2], row[3], row[4], row[5], row[6],
            row[7], row[8], row[9], row[10], row[11], row[12], row[13],
            row[14], row[15], row[16], row[17], row[18]);
    }

    private static WithdrawnProductEntry MapWithdrawnProductRow(IReadOnlyList<string> row)
    {
        return new WithdrawnProductEntry(
            row[0], row[1], row[2], row[3], row[4], row[5], row[6],
            row[7], row[8], row[9], row[10], row[11], row[12], row[13],
            row[14], row[15], row[16], row[17]);
    }

    private static void WriteCsv(string path, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        using var writer = new StreamWriter(path, false, Encoding.UTF8);
        writer.WriteLine(string.Join(',', headers.Select(EscapeCsv)));

        foreach (var row in rows)
        {
            writer.WriteLine(string.Join(',', row.Select(EscapeCsv)));
        }
    }

    private static string EscapeCsv(string value)
    {
        if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\r') && !value.Contains('\n'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private sealed record StripSpec(int StartPage, int EndPage, int ColumnCount);

    private sealed class HorizontalLineAccumulator(double centerY)
    {
        public double CenterY { get; } = centerY;

        public List<(double Start, double End)> Intervals { get; } = [];
    }

    private sealed class LineAccumulator(double top)
    {
        public double Top { get; } = top;

        public List<Word> Words { get; } = [];
    }
}

public sealed record EssentialMedicinesExtraction(
    IReadOnlyList<NomenclatureEntry> Nomenclature,
    IReadOnlyList<WithdrawnProductEntry> WithdrawnProducts);

public sealed record NomenclatureEntry(
    string Numero,
    string NumeroEnregistrement,
    string Code,
    string DenominationCommuneInternationale,
    string NomDeMarque,
    string Forme,
    string Dosage,
    string Conditionnement,
    string Liste,
    string P1,
    string P2,
    string Obs,
    string LaboratoireDetenteurDecision,
    string PaysLaboratoireDetenteur,
    string DateEnregistrementInitial,
    string DateEnregistrementFinal,
    string TypeProduit,
    string Statut,
    string DureeDeStabilite);

public sealed record WithdrawnProductEntry(
    string Numero,
    string NumeroEnregistrement,
    string Code,
    string DenominationCommuneInternationale,
    string NomDeMarque,
    string Forme,
    string Dosage,
    string Conditionnement,
    string Liste,
    string P1,
    string P2,
    string LaboratoireDetenteurDecision,
    string PaysLaboratoireDetenteur,
    string DateEnregistrementInitial,
    string TypeProduit,
    string Statut,
    string DateRetrait,
    string MotifRetrait);
