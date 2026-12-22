using System;
using System.Collections.Generic;
using System.Linq;

namespace NiasWorkshop;

internal static class ReferenceCatalog
{
    // Brand-specific product lines are embedded in CatalogData.cs (offline snapshot
    // of vendor catalogs and the Open Filament Database). Brands not in that table
    // fall back to the general material list below.
    public static readonly string[] FilamentBrands = CatalogData.FilamentBrands;

    public static readonly string[] FilamentTypes =
    [
        "PLA", "PLA Basic", "PLA+", "PLA High Speed", "PLA Matte", "PLA Silk", "PLA Tough",
        "PLA Tough+", "PLA Pro", "PLA Max", "PLA Lite", "PLA Pure", "PLA Aero", "PLA Wood",
        "PLA Marble", "PLA Glow", "PLA Metal-filled", "PLA Lightweight", "PLA-CF", "PLA-GF",
        "PLA Translucent", "PLA Chameleon", "PLA Gradient", "PLA Rainbow",
        "PETG", "PETG Basic", "PETG HF", "PETG Matte", "PETG Translucent", "PETG-CF", "PETG-GF",
        "PETG-ESD", "PETG FR", "PCTG", "PCTG-CF", "PET", "PET-CF", "PET-GF", "PEBA",
        "ABS", "ABS+", "ABS Basic", "ABS-CF", "ABS-GF", "ABS FR", "ABS ESD", "ASA", "ASA+",
        "ASA Aero", "ASA-CF", "ASA-GF", "ASA FR", "PC", "PC-ABS", "PC-CF", "PC-GF", "PC FR",
        "PC-PBT", "PC-ASA", "PP", "PP-CF", "PP-GF", "PMMA", "POM", "PBT", "PCL",
        "TPU", "TPU 85A", "TPU 90A", "TPU 95A", "TPU 98A", "TPU-CF", "TPU-GF", "TPE", "TPE 85A",
        "TPE 95A", "TPC", "TPC-ET", "TPI", "HIPS", "HIPS FR", "PVB", "CPE", "CPE HT", "PVA",
        "BVOH", "PHA", "PHA / PLA blend", "PA6 / Nylon", "PA11", "PA12", "PA-CF", "PA-GF",
        "PA6-CF", "PA6-GF", "PA12-CF", "PA12-GF", "PAHT-CF", "PPA", "PPA-CF", "PPA-GF",
        "PPS", "PPS-CF", "PPS-GF", "PPSU", "PES", "PEEK", "PEEK-CF", "PEKK", "PEI / ULTEM",
        "PEI-CF", "PVDF", "EVA", "EVA-FORM", "Support material", "Other"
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

    public static string[] TypesForBrand(string brand)
    {
        if (!string.IsNullOrWhiteSpace(brand) &&
            CatalogData.FilamentTypesByBrand.TryGetValue(brand.Trim(), out var brandTypes))
            return brandTypes;
        return FilamentTypes;
    }

    public static string DefaultTypeForBrand(string brand)
    {
        var normalized = (brand ?? "").Trim();
        var types = TypesForBrand(normalized);
        var isBambuOrEsun = normalized.Equals("Bambu Lab", StringComparison.OrdinalIgnoreCase) ||
                            normalized.Equals("eSUN", StringComparison.OrdinalIgnoreCase);
        if (isBambuOrEsun && types.Contains("PLA Basic", StringComparer.OrdinalIgnoreCase)) return "PLA Basic";
        if (normalized.Equals("Other", StringComparison.OrdinalIgnoreCase)) return "PLA";
        foreach (var candidate in new[] { "PLA", "PLA Basic", "PLA+", "PETG", "ABS", "TPU" })
        {
            if (types.Contains(candidate, StringComparer.OrdinalIgnoreCase)) return candidate;
        }
        return types.FirstOrDefault(type => !type.Equals("Other", StringComparison.OrdinalIgnoreCase)) ?? "PLA";
    }

    public static string[] ColorsForBrand(string brand) => (brand ?? "").Trim().ToLowerInvariant() switch
    {
        "bambu lab" => BambuColors,
        "sunlu" => SunluColors,
        "esun" => EsunColors,
        "polymaker" => ["Black", "White", "Gray", "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Teal", "Brown", "Army Beige", "Army Green", "Other / custom"],
        _ => CommonColors
    };

    public static readonly string[] ResinBrands = CatalogData.ResinBrands;

    public static readonly string[] ResinTypes =
    [
        "Standard", "ABS-Like", "Water-Washable", "Water-Wash ABS-Like", "High Speed", "8K", "4K",
        "High Detail", "Tough", "Flexible", "Castable", "Jewelry Casting", "Dental", "Dental Model",
        "Dental Surgical Guide", "Ceramic", "Plant-Based", "Low Odor", "Low Shrinkage", "Sculpt",
        "Clear", "Translucent", "Engineering", "Rigid", "High Temperature", "ESD", "Bio-Compatible",
        "Gaming", "Miniature", "Other"
    ];

    private static readonly string[] CommonResinColors =
    [
        "Black", "White", "Gray", "Light Gray", "Dark Gray", "Smoky Black", "Translucent", "Clear",
        "Clear Blue", "Clear Green", "Clear Red", "Blue", "Translucent Blue", "Light Blue", "Sky Blue",
        "Navy Blue", "Green", "Translucent Green", "Olive Green", "Yellow", "Translucent Yellow", "Orange",
        "Red", "Translucent Red", "Crimson", "Maroon", "Burgundy", "Pink", "Purple", "Lilac", "Beige",
        "Skin Tone", "Light Beige", "Tan", "Brown", "Bronze", "Gold", "Silver", "Metallic Gray",
        "Other / custom"
    ];

    public static string[] TypesForResinBrand(string brand)
    {
        if (!string.IsNullOrWhiteSpace(brand) &&
            CatalogData.ResinTypesByBrand.TryGetValue(brand.Trim(), out var brandTypes))
            return brandTypes;
        return ResinTypes;
    }

    public static string DefaultResinTypeForBrand(string brand)
    {
        var normalized = (brand ?? "").Trim();
        var types = TypesForResinBrand(normalized);
        var preferred = normalized.ToLowerInvariant() switch
        {
            "anycubic" => "Standard V2",
            "phrozen" => "Aqua 8K",
            "prusament" => "Resin Model+",
            _ => "Standard"
        };
        if (types.Contains(preferred, StringComparer.OrdinalIgnoreCase)) return preferred;
        if (types.Contains("Standard", StringComparer.OrdinalIgnoreCase)) return "Standard";
        return types.FirstOrDefault(type => !type.Equals("Other", StringComparison.OrdinalIgnoreCase)) ?? "Standard";
    }

    public static string[] ResinColorsForBrand(string brand)
    {
        var key = (brand ?? "").Trim();
        return CatalogData.ResinColorsByBrand.TryGetValue(key, out var colors) ? colors : CommonResinColors;
    }

    public static readonly string[] PrinterBrands =
    [
        "Bambu Lab", "Creality", "Prusa", "Anycubic", "Elegoo", "Flashforge", "QIDI", "Raise3D",
        "Sovol", "Artillery", "Snapmaker", "Peopoly", "Mingda", "MakerGear", "BCN3D",
        "Voron / custom", "BIQU / BigTreeTech", "Geeetech", "Kingroon", "FLSUN", "Tronxy",
        "Two Trees", "Longer", "Wanhao", "Monoprice", "Voxelab", "AnkerMake / eufyMake",
        "LulzBot", "UltiMaker", "MakerBot", "Zortrax", "Dremel", "RatRig", "VzBot", "Other"
    ];

    // Printer-model hotend / nozzle families. Model names mirror current vendor
    // wikis and parts lists; aliases are grouped where the vendor confirms the
    // same nozzle assembly fits each model listed.
    private static readonly Dictionary<string, string[]> BrandNozzleSystems = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Bambu Lab"] =
        [
            "Bambu Lab A1 (A1 / A1 mini / A2L)",
            "Bambu Lab X1/P1 (X1C / X1E / P1P / P1S)",
            "Bambu Lab H2/P2/X2 (H2D / H2D Pro / H2S / H2C left / P2S / X2D)",
            "Bambu Lab H2C Vortek Induction (right hotend)",
            "Bambu Lab H3/P3 (H3C / P3C 1.75 mm)",
            "Bambu Lab H3/P3 (H3C / P3C 2.85 mm)"
        ],
        ["Creality"] =
        [
            "Creality MK8 (Ender-3 series / Ender-5 series / CR-10 series)",
            "Creality Ender-5 Max (long MK8)",
            "Creality Ender-7 / Ender-5 S1 (high-speed MK8)",
            "Creality K1 (K1 / K1 Max / CR-M4 / CR-10 SE)",
            "Creality Unicorn (K1C / K1 SE / K1 2024 / K1 Max 2024)",
            "Creality Unicorn (Ender-3 V3 / V3 Plus / V3 KE / V3 SE)",
            "Creality K2 / K2 Pro / K2 SE / Hi (Unicorn)",
            "Creality K2 Plus (Unicorn)",
            "Creality K3 (KliTek 4-nozzle)"
        ],
        ["Prusa"] =
        [
            "Prusa V6 (MK3S+ / MK3S / MK2.5 / Mini+)",
            "Prusa Nextruder (MK4 / MK4S / MK3.9 / MK3.9S / XL / CORE One / CORE One L)",
            "Prusa Nextruder + V6 adapter (MK4 / MK4S / MK3.9 / MK3.9S / XL / CORE One)"
        ],
        ["Anycubic"] =
        [
            "Anycubic Kobra 2 Series (Kobra 2 / Neo / Pro / Plus / Max)",
            "Anycubic Kobra 3 / Kobra 3 V2",
            "Anycubic Kobra 3 Max",
            "Anycubic Kobra 3 Max V2",
            "Anycubic Kobra S1 / Kobra S1 Max",
            "Anycubic Kobra 4 / Kobra X",
            "Anycubic Vyper / Kobra Max (V6-style)",
            "Anycubic i3 Mega / Chiron (MK8-style)"
        ],
        ["Elegoo"] =
        [
            "Elegoo Neptune 3 / 3 Pro / 3 Plus / 3 Max",
            "Elegoo Neptune 4 / 4 Pro (Type-C hotend)",
            "Elegoo Neptune 4 Plus / 4 Max (Ribbon-Cable / Type-C)",
            "Elegoo Centauri Carbon / Centauri Series",
            "Elegoo OrangeStorm Giga"
        ],
        ["Flashforge"] =
        [
            "Flashforge Adventurer 3 / 4 / 4 Lite",
            "Flashforge Adventurer 5M / 5M Pro / AD5X",
            "Flashforge Creator 5 / Creator 5 Pro",
            "Flashforge Creator 4 / Creator 4 Pro",
            "Flashforge Guider 3 Ultra",
            "Flashforge Guider 2S / Creator 3"
        ],
        ["QIDI"] =
        [
            "QIDI Q1 Pro / X-Max 3 / X-Plus 3 / X-Smart 3 (19 mm)",
            "QIDI Plus4",
            "QIDI Max4",
            "QIDI Q2 / Plus5 / Q2C",
            "QIDI X-Max / X-Plus / X-Smart / i-Mate (older)"
        ],
        ["Raise3D"] =
        [
            "Raise3D V3 (Pro3 / Pro3 Plus / Pro2 / Pro2 Plus / E2 / E2CF / E3)",
            "Raise3D V3H (Pro3 HS / Pro3 Plus HS)"
        ],
        ["Sovol"] =
        [
            "Sovol SV06 / SV06 ACE (MK8)",
            "Sovol SV06 Plus / SV07 / SV07 Plus (Volcano-compatible)",
            "Sovol SV08 / SV08 MAX / T300 (SV08 hotend)",
            "Sovol SV01 / SV03 / SV04 / SV05 (MK8)"
        ],
        ["Artillery"] =
        [
            "Artillery Volcano (Sidewinder X1 / X2 / X3 / X4 / Genius / Genius Pro)"
        ],
        ["Snapmaker"] =
        [
            "Snapmaker 2.0 / Artisan / A250 / A350 hotend",
            "Snapmaker J1 / J1s hotend",
            "Snapmaker U1 hotend"
        ],
        ["Peopoly"] =
        [
            "Peopoly Magneto X / Lancer melt zone (E3D V6 Volcano-compatible)"
        ],
        ["Mingda"] =
        [
            "Mingda Magician X / X2 / Max / Pro / Rock 3 (E3D V6-style)"
        ],
        ["MakerGear"] =
        [
            "MakerGear V4 (M2 / M3 / M3-SE / M3-ID; proprietary V4 nozzle)"
        ],
        ["BCN3D"] =
        [
            "BCN3D Epsilon Hotend Family by E3D (Epsilon / Epsilon 2 / W27 / W50)",
            "BCN3D Sigma / Sigmax (E3D V6-style)"
        ],
        ["Voron / custom"] =
        [
            "MK8", "MK10", "E3D V6", "Volcano", "E3D Revo",
            "Phaetus Dragon / Rapido (Voron)",
            "Mellow NF-Crazy / NF-Pro (Voron)"
        ],
        ["BIQU / BigTreeTech"] =
        [
            "BIQU B1 / Hurakan (MK8)",
            "BIQU H2 / H2O hotend"
        ],
        ["Geeetech"] =
        [
            "Geeetech MK8 (A10 / A20 / A30)",
            "Geeetech Thunder / Mizar (Volcano-style)"
        ],
        ["Kingroon"] =
        [
            "Kingroon MK8 (KP3S / KP5L / KP7)"
        ],
        ["FLSUN"] =
        [
            "FLSUN V6 (QQ-S Pro / Super Racer)",
            "FLSUN T1 / S1 (Volcano-style)"
        ],
        ["Tronxy"] =
        [
            "Tronxy MK8 (X5SA / X5SA Pro / XY-2)"
        ],
        ["Two Trees"] =
        [
            "Two Trees MK8 (BLU / Sapphire Pro)"
        ],
        ["Longer"] =
        [
            "Longer MK8 (LK4 / LK4 Pro / Orange 4K)"
        ],
        ["Wanhao"] =
        [
            "Wanhao MK10 (Duplicator i3 / i3 Mini / D6)"
        ],
        ["Monoprice"] =
        [
            "Monoprice Maker Select / MP10 (MK10)",
            "Monoprice Voxel / MP Voxel (Flashforge Adventurer 3-style)"
        ],
        ["Voxelab"] =
        [
            "Voxelab Aquila (MK8)"
        ],
        ["AnkerMake / eufyMake"] =
        [
            "AnkerMake M5 / M5C hotend"
        ],
        ["LulzBot"] =
        [
            "LulzBot E3D V6 / Titan Aero"
        ],
        ["UltiMaker"] =
        [
            "UltiMaker S3 / S5 / S7 / Method series hotend"
        ],
        ["MakerBot"] =
        [
            "MakerBot Replicator / Method / Sketch series hotend"
        ],
        ["Zortrax"] =
        [
            "Zortrax M200 / M300 / M200 Plus hotend"
        ],
        ["Dremel"] =
        [
            "Dremel DigiLab 3D40 / 3D45 hotend"
        ],
        ["RatRig"] =
        [
            "RatRig V-Core (E3D V6 / Volcano / Revo)"
        ],
        ["VzBot"] =
        [
            "VzBot (E3D V6 / Volcano / Revo)"
        ]
    };

    // Aftermarket nozzle makers and their product lines, grouped by hotend
    // interface. These are added to the matching printer-brand lists so the
    // "Nozzle system" dropdown also suggests common upgrades and replacements.
    private static readonly string[] Mk8VendorSystems =
    [
        "Bondtech CHT (MK8)",
        "Micro Swiss (MK8)",
        "Trianglelab MK8"
    ];

    private static readonly string[] V6VendorSystems =
    [
        "E3D Nozzle X (V6 / Volcano)",
        "Bondtech CHT (V6)",
        "Micro Swiss (V6)",
        "Phaetus Dragon / Dragonfly (V6)",
        "Phaetus Rapido (V6 / UHF)",
        "Mellow NF-Crazy / NF-Pro (V6 / Volcano)",
        "Trianglelab V6",
        "Trianglelab CHC / TCHC (V6)",
        "Slice Engineering Mosquito / Magnum (V6)",
        "Olsson Ruby (V6)",
        "DiamondBack (V6)"
    ];

    private static readonly string[] VolcanoVendorSystems =
    [
        "E3D SuperVolcano",
        "Bondtech CHT (Volcano)",
        "Micro Swiss (Volcano)",
        "Phaetus Rapido 2 UHF (Volcano)",
        "Mellow NF-Crazy (Volcano)",
        "Trianglelab Volcano",
        "Olsson Ruby (Volcano)",
        "DiamondBack (Volcano)"
    ];

    private static readonly string[] RevoVendorSystems =
    [
        "E3D Revo Six",
        "E3D Revo Micro",
        "E3D Revo CR",
        "E3D Revo Prusa MK3",
        "E3D Revo Prusa MK4 / XL",
        "E3D Revo Voron",
        "E3D Revo High Flow",
        "Bondtech CHT (Revo)"
    ];

    private static readonly string[] NextruderVendorSystems =
    [
        "Bondtech CHT (Nextruder)",
        "E3D Nextruder (brass / hardened / ObXidian)"
    ];

    private static readonly string[] UnicornVendorSystems =
    [
        "E3D High Flow Unicorn (Creality)",
        "E3D ObXidian High Flow Unicorn (Creality)"
    ];

    private static readonly string[] BambuVendorSystems =
    [
        "BIQU Panda Revo (X1/P1; E3D Revo nozzle)",
        "E3D High Flow ObXidian (X1/P1)",
        "E3D High Flow ObXidian (A1 / A1 mini / A2L)"
    ];

    private static readonly string[] AftermarketNozzleVendors =
    [
        "E3D", "Bondtech", "Micro Swiss", "Phaetus", "Mellow", "Trianglelab",
        "Slice Engineering", "Olsson Ruby", "DiamondBack"
    ];

    public static readonly string[] NozzleVendors = BuildNozzleVendors();

    public static readonly string[] NozzleSystems = BuildAllNozzleSystems();

    private static readonly Dictionary<string, string[]> NozzleSystemsByBrand = BuildNozzleSystemsByBrand();

    public static string[] NozzleSystemsForBrand(string printerBrand)
    {
        var key = (printerBrand ?? "").Trim();
        if (key.Length == 0 || key.Equals("Other", StringComparison.OrdinalIgnoreCase))
            return NozzleSystems;
        return NozzleSystemsByBrand.TryGetValue(key, out var systems) ? systems : NozzleSystems;
    }

    public static string DefaultNozzleSystemForBrand(string printerBrand)
    {
        var key = (printerBrand ?? "").Trim();
        if (key.Length > 0 && !key.Equals("Other", StringComparison.OrdinalIgnoreCase) &&
            NozzleSystemsByBrand.TryGetValue(key, out var systems))
        {
            return systems.FirstOrDefault(system => !system.Equals("Other / custom", StringComparison.OrdinalIgnoreCase))
                ?? "MK8";
        }
        return "MK8";
    }

    private static string[] BuildNozzleVendors()
    {
        var vendors = new List<string>();
        foreach (var brand in PrinterBrands)
        {
            if (brand.Equals("Other", StringComparison.OrdinalIgnoreCase) ||
                brand.Equals("Voron / custom", StringComparison.OrdinalIgnoreCase)) continue;
            AddUnique(vendors, brand);
        }
        foreach (var vendor in AftermarketNozzleVendors) AddUnique(vendors, vendor);
        AddUnique(vendors, "Other");
        return vendors.ToArray();
    }

    private static Dictionary<string, string[]> BuildNozzleSystemsByBrand()
    {
        var result = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var brand in PrinterBrands)
        {
            if (brand == "Other") continue;
            result[brand] = BuildNozzleSystemsForBrand(brand);
        }
        return result;
    }

    private static string[] BuildNozzleSystemsForBrand(string brand)
    {
        var systems = new List<string>();
        if (!BrandNozzleSystems.TryGetValue(brand, out var specific))
            return NozzleSystems;

        foreach (var system in specific) AddUnique(systems, system);

        if (specific.Any(s => s.IndexOf("MK8", StringComparison.OrdinalIgnoreCase) >= 0))
            foreach (var system in Mk8VendorSystems) AddUnique(systems, system);
        if (specific.Any(s => s.IndexOf("V6", StringComparison.OrdinalIgnoreCase) >= 0))
            foreach (var system in V6VendorSystems) AddUnique(systems, system);
        if (specific.Any(s => s.IndexOf("Volcano", StringComparison.OrdinalIgnoreCase) >= 0))
            foreach (var system in VolcanoVendorSystems) AddUnique(systems, system);
        if (specific.Any(s => s.IndexOf("Revo", StringComparison.OrdinalIgnoreCase) >= 0))
            foreach (var system in RevoVendorSystems) AddUnique(systems, system);
        if (specific.Any(s => s.IndexOf("Nextruder", StringComparison.OrdinalIgnoreCase) >= 0))
            foreach (var system in NextruderVendorSystems) AddUnique(systems, system);
        if (specific.Any(s => s.IndexOf("Unicorn", StringComparison.OrdinalIgnoreCase) >= 0))
            foreach (var system in UnicornVendorSystems) AddUnique(systems, system);
        if (brand.Equals("Bambu Lab", StringComparison.OrdinalIgnoreCase))
            foreach (var system in BambuVendorSystems) AddUnique(systems, system);

        AddUnique(systems, "Other / custom");
        return systems.ToArray();
    }

    private static string[] BuildAllNozzleSystems()
    {
        var systems = new List<string>();
        foreach (var brand in PrinterBrands)
        {
            if (brand == "Other") continue;
            foreach (var system in BuildNozzleSystemsForBrand(brand))
            {
                if (system.Equals("Other / custom", StringComparison.OrdinalIgnoreCase)) continue;
                AddUnique(systems, system);
            }
        }
        AddUnique(systems, "Other / custom");
        return systems.ToArray();
    }

    private static void AddUnique(List<string> list, string value)
    {
        if (list.Any(existing => string.Equals(existing, value, StringComparison.OrdinalIgnoreCase))) return;
        list.Add(value);
    }

    public static readonly string[] NozzleDiameters =
        ["0.15 mm", "0.2 mm", "0.25 mm", "0.3 mm", "0.4 mm", "0.5 mm", "0.6 mm", "0.8 mm", "1.0 mm", "1.2 mm", "1.4 mm"];

    public static readonly string[] NozzleMaterials =
        ["Brass", "Plated copper", "Copper alloy / bimetal", "Stainless steel", "Hardened steel", "Tungsten carbide", "Ruby / abrasive tip", "Diamond tip", "Ceramic", "Other"];
}
