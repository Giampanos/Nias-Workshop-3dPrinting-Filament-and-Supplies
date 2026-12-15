namespace NiasWorkshop;

internal static class ReferenceCatalog
{
    public static readonly string[] FilamentBrands =
    [
        "3D-Fuel", "3DXTECH", "Anycubic", "Atomic", "AzureFilm", "Bambu Lab", "Creality",
        "Elegoo", "eSUN", "Fiberlogy", "Flashforge", "FormFutura", "Hatchbox", "Inland",
        "MatterHackers", "NinjaTek", "Overture", "Polymaker", "Prusament", "Raise3D",
        "Spectrum", "SUNLU", "colorFabb", "Other"
    ];

    public static readonly string[] FilamentTypes =
    [
        "PLA", "PLA+", "PLA High Speed", "PLA Matte", "PLA Silk", "PLA Tough", "PLA-CF",
        "PLA-GF", "PLA Wood", "PLA Marble", "PLA Glow", "PLA Metal-filled", "PLA Lightweight",
        "PETG", "PETG-CF", "PETG-GF", "PETG-ESD", "PCTG", "PET", "PET-CF", "ABS", "ABS+",
        "ABS-CF", "ABS-GF", "ASA", "ASA-CF", "ASA-GF", "TPU", "TPE", "TPC", "PEBA",
        "PA6 / Nylon", "PA11", "PA12", "PA-CF", "PA-GF", "PAHT-CF", "PC", "PC-ABS",
        "PP", "PVA", "BVOH", "HIPS", "PVB", "CPE", "PPS", "PPS-CF", "PEEK", "PEKK",
        "PEI / ULTEM", "PVDF", "Support material", "Other"
    ];

    private static readonly string[] BambuTypes =
    [
        "PLA Basic", "PLA Matte", "PLA Lite", "PLA Pure", "PLA Tough+", "PLA Silk+",
        "PLA Silk Dual Color", "PLA Metal", "PLA Sparkle", "PLA Galaxy", "PLA Wood",
        "PLA Marble", "PLA Translucent", "PLA Glow", "PLA Aero", "PLA Basic Gradient",
        "PLA-CF", "PETG Basic", "PETG HF", "PETG Matte", "PETG Translucent", "PETG-CF",
        "ABS", "ABS-GF", "ASA", "ASA-CF", "PC", "PC-FR", "TPU 95A HF", "TPU 90A",
        "TPU 85A", "PA6-CF", "PA6-GF", "PAHT-CF", "PPA-CF", "PPS-CF", "PVA",
        "Support for PLA", "Support for PLA/PETG", "Support for ABS", "Other"
    ];

    private static readonly string[] CommonColors =
    [
        "Black", "White", "Gray", "Silver", "Red", "Orange", "Yellow", "Green", "Blue",
        "Navy", "Purple", "Pink", "Brown", "Beige", "Clear", "Natural", "Gold", "Copper",
        "Rainbow", "Other / custom"
    ];

    private static readonly string[] BambuColors =
    [
        "Jade White", "Beige", "Light Gray", "Silver", "Gray", "Dark Gray", "Black",
        "Magenta", "Pink", "Hot Pink", "Orange", "Pumpkin Orange", "Gold",
        "Sunflower Yellow", "Yellow", "Bronze", "Bright Green", "Bambu Green",
        "Mistletoe Green", "Turquoise", "Cyan", "Blue", "Cobalt Blue", "Blue Grey",
        "Purple", "Indigo Purple", "Cocoa Brown", "Brown", "Maroon Red", "Red",
        "Baby Blue", "Avocado Green", "Lime", "Other / custom"
    ];

    private static readonly string[] SunluColors =
    [
        "Grey", "White", "Black", "Red", "Yellow", "Green", "Cyan", "Beige", "Ceramic",
        "Bone White", "Oak", "Vivid Yellow", "Coffee Brown", "Magenta", "Roasted Chestnut",
        "Olive Green", "Sunny Orange", "Midnight", "Klein Blue", "Lavender Purple", "Other / custom"
    ];

    private static readonly string[] EsunColors =
    [
        "Almond Yellow", "Apricot", "Aqua", "Baby Blue", "Baby Pink", "Beige", "Black",
        "Blue", "Bone White", "Brown", "Cold White", "Coral Orange", "Cyan", "Dark Blue",
        "Fire Engine Red", "Gold", "Grass Green", "Green", "Grey", "Haze Blue",
        "Holly Green", "Jade Green", "Light Beige", "Light Blue", "Light Brown",
        "Light Khaki", "Lilac", "Magenta", "Matcha Green", "Milky White", "Mint Green",
        "Mustard Green", "Olive Green", "Orange", "Peach Pink", "Peak Green", "Pine Green",
        "Pink", "Purple", "Red", "RGB Blue", "RGB Green", "RGB Red", "Silver",
        "Soft Blue", "Soft Pink", "Space Blue", "Very Peri", "White", "Yellow", "Other / custom"
    ];

    public static string[] TypesForBrand(string brand) =>
        brand.Equals("Bambu Lab", System.StringComparison.OrdinalIgnoreCase) ? BambuTypes : FilamentTypes;

    public static string DefaultTypeForBrand(string brand) =>
        brand.Equals("Bambu Lab", System.StringComparison.OrdinalIgnoreCase) ? "PLA Basic" : "PLA";

    public static string[] ColorsForBrand(string brand) => brand.ToLowerInvariant() switch
    {
        "bambu lab" => BambuColors,
        "sunlu" => SunluColors,
        "esun" => EsunColors,
        "polymaker" => ["Black", "White", "Gray", "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Teal", "Brown", "Army Beige", "Army Green", "Other / custom"],
        _ => CommonColors
    };

    public static readonly string[] NozzleSystems =
    [
        "MK8", "MK10", "E3D V6", "Volcano", "E3D Revo", "Prusa Nextruder",
        "Bambu Lab X1/P1", "Bambu Lab A1", "Bambu Lab H2/P2/X2", "Bambu Lab H3/P3",
        "Creality Unicorn", "Creality K1", "Other / custom"
    ];

    public static readonly string[] NozzleDiameters =
        ["0.15 mm", "0.2 mm", "0.25 mm", "0.3 mm", "0.4 mm", "0.5 mm", "0.6 mm", "0.8 mm", "1.0 mm", "1.2 mm", "1.4 mm"];

    public static readonly string[] NozzleMaterials =
        ["Brass", "Plated copper", "Stainless steel", "Hardened steel", "Tungsten carbide", "Ruby / abrasive tip", "Other"];
}
