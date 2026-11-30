using System.Data;
using Tellurian.Trains.Models.Timetables.Xpln.DataSetProviders;

namespace Tellurian.Trains.Models.Timetables.Xpln.Tests;

/// <summary>
/// Reads a spreadsheet with another provider, then gives one train in the Trains worksheet the text of
/// another, so that the file lists that train twice. When <paramref name="newNumber"/> is given, the
/// renamed train's rows get that number too.
/// </summary>
internal sealed class RenamingTrainDataSetProvider(IDataSetProvider provider, string externalId, string newExternalId, string? newNumber = null) : IDataSetProvider
{
    private const string TrainsWorksheet = "Trains";
    private const int NumberColumn = 0;
    private const int ObjectColumn = 7;

    public DataSet? ImportDataSet(Stream stream, DataSetConfiguration configuration)
    {
        var dataSet = provider.ImportDataSet(stream, configuration);
        var trains = dataSet?.Tables[TrainsWorksheet];
        if (trains is null) return dataSet;
        foreach (var row in trains.Rows.Cast<DataRow>().Where(r => externalId.Equals(r[ObjectColumn] as string, StringComparison.Ordinal)))
        {
            row[ObjectColumn] = newExternalId;
            if (newNumber is not null) row[NumberColumn] = newNumber;
        }
        return dataSet;
    }
}
