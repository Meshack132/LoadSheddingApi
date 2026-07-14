using LoadSheddingApi.Models;

namespace LoadSheddingApi.Services;

/// <summary>
/// Illustrative area-to-group mapping. Real Eskom/municipal group assignments are
/// published per-municipality and don't follow a simple formula — this is a
/// representative sample, not an authoritative lookup.
/// </summary>
public static class AreaData
{
    public static readonly IReadOnlyList<LoadSheddingArea> Areas = new List<LoadSheddingArea>
    {
        new(1,  "Sandton",       "City of Johannesburg"),
        new(2,  "Randburg",      "City of Johannesburg"),
        new(3,  "Soweto",        "City of Johannesburg"),
        new(4,  "Midrand",       "City of Johannesburg"),
        new(5,  "Sea Point",     "City of Cape Town"),
        new(6,  "Bellville",     "City of Cape Town"),
        new(7,  "Khayelitsha",   "City of Cape Town"),
        new(8,  "Stellenbosch",  "Cape Winelands"),
        new(9,  "Umhlanga",      "eThekwini"),
        new(10, "Pinetown",      "eThekwini"),
        new(11, "Chatsworth",    "eThekwini"),
        new(12, "Centurion",     "City of Tshwane"),
        new(13, "Hatfield",      "City of Tshwane"),
        new(14, "Mamelodi",      "City of Tshwane"),
        new(15, "Summerstrand",  "Nelson Mandela Bay"),
        new(16, "Walmer",        "Nelson Mandela Bay"),
    };

    public static LoadSheddingArea? FindByGroup(int groupNumber) =>
        Areas.FirstOrDefault(a => a.GroupNumber == groupNumber);

    public static LoadSheddingArea? FindByName(string name) =>
        Areas.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}
