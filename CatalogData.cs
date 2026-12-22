using System;
using System.Collections.Generic;

namespace NiasWorkshop;

// Offline snapshot of common filament brands and product lines, including the
// Open Filament Database catalog (openfilamentdatabase.org) and vendor pages.
// Names are normalized for inventory entry; the lists are suggestions, not a
// guarantee of current availability in every region.
internal static class CatalogData
{
    public static readonly string[] FilamentBrands =
    [
        "123-3D",
        "22 Network",
        "3D Fila",
        "3D Prima Basic",
        "3D Printing Canada",
        "3DE",
        "3DEA",
        "3DFOX",
        "3D-Fuel",
        "3DHoJor",
        "3DJAKE",
        "3DO",
        "3DPower",
        "3DXTECH",
        "4D-Lab",
        "Aceaddity",
        "ACESAY",
        "Add-North",
        "Alzament",
        "AmazonBasics",
        "Ambrosia",
        "AmeLeis",
        "American Filament",
        "Amolen",
        "Anycubic",
        "Arianeplast",
        "Artillery",
        "ATARAXIA ART",
        "Atomic",
        "AURAPOL",
        "AzureFilm",
        "Bambu Lab",
        "Bavaria Filaments",
        "BIQU",
        "Buddy3D",
        "Cai Lab",
        "CC3D",
        "CHCKX",
        "Cliever",
        "COEX 3D",
        "colorFabb",
        "Cookiecad",
        "Copymaster",
        "Creality",
        "Dancyn 3D Prints",
        "Das Filament",
        "DeepLee",
        "Devil Design",
        "Dremel",
        "DuramiC 3D",
        "EasyPrint",
        "EconoFil",
        "Elegoo",
        "Eolas Prints",
        "EPAX",
        "Eryone",
        "eSUN",
        "EUMAKERS",
        "extrudr",
        "Fiberlogy",
        "Fiberon",
        "FiberThree",
        "Filacraft",
        "FilaCube",
        "Filamentive",
        "FilamentPM",
        "Filamentree",
        "Filamentworld",
        "Filatech",
        "Filkemp",
        "Fillamentum",
        "Flashforge",
        "FormFutura",
        "Francofil",
        "Fremover",
        "Geeetech",
        "GIANTARM",
        "Gizmo Dorks",
        "GST3D",
        "Hatchbox",
        "Hobby Lobby",
        "iBOSS 3D",
        "IC3D",
        "IEMAI",
        "IIID MAX",
        "Inland",
        "Insignia",
        "Inslogic",
        "iSangHu",
        "iSANMATE",
        "JAYO",
        "Jessie",
        "kexcelled",
        "Kimya",
        "Kingroon",
        "KiwiFil",
        "L3D",
        "Landu",
        "LayerWorks Solutions",
        "LDO",
        "LineBoss Filament",
        "LOCYFENS",
        "LOVOON",
        "Make Market",
        "MarsWork",
        "Matter3D Inc",
        "MatterHackers",
        "Mika3D",
        "Mosaic",
        "Nebula",
        "Nexaforge",
        "NinjaTek",
        "Nobufil",
        "NOVTAU",
        "Numakers",
        "Overture",
        "OVV3D",
        "OWL Filament",
        "Panchroma",
        "Paramount 3D",
        "Patron EG",
        "Phrozen",
        "Plast Spaw",
        "Polar Filament",
        "PolyFlex",
        "PolyLite",
        "Polymaker",
        "PolyMide",
        "PolySonic",
        "Precision 3D Filament",
        "PrimaCreator",
        "PrimaSelect",
        "PrimaValue",
        "Print With Smile",
        "PrintedSolid",
        "Professional LAB",
        "Prografen",
        "Proteor Print",
        "Protopasta",
        "Prusament",
        "Push Plastic",
        "QIDI Tech",
        "Raise3D",
        "Recreus",
        "RecyclingFabrik",
        "Renkforce",
        "ROSA3D Filaments",
        "RS PRO",
        "SainSmart",
        "Sakata 3D",
        "Siddament",
        "Siraya Tech",
        "Slic3D",
        "SMART MATERIALS 3D",
        "SmartPrint",
        "Snapmaker",
        "SOVB 3D",
        "Spectrum",
        "StrongHero3D",
        "SUNLU",
        "TECBEARS",
        "Tectonic 3D",
        "TEQStone",
        "The Filament",
        "TINMORRY",
        "UniTak3D",
        "Verbatim",
        "Voxel PLA",
        "Voxelab",
        "Winkle",
        "XZN",
        "YooPai",
        "YXPOLYER",
        "ZIRO 3D",
        "Zyltech",
        "Other",
    ];

    public static readonly Dictionary<string, string[]> FilamentTypesByBrand = new(StringComparer.OrdinalIgnoreCase)
    {
        ["123-3D"] = [
            "123-3D Filament PLA", "Other",
        ],
        ["22 Network"] = [
            "Glow PLA", "Matte PLA", "PLA", "Silk PLA", "Other",
        ],
        ["3D Fila"] = [
            "PLA", "Other",
        ],
        ["3D Prima Basic"] = [
            "Recycle PLA", "Other",
        ],
        ["3D Printing Canada"] = [
            "Budget PETG", "Budget PLA", "Other",
        ],
        ["3DE"] = [
            "Premium", "Premium Silk", "Other",
        ],
        ["3DEA"] = [
            "ABS", "ASA", "PA6-CF", "PC-CF", "PCTG-CF", "PETG", "PETG Translucent", "PLA Basic", "PLA Marble",
            "PLA Matte", "PLA Silk", "PLA Translucent", "PLA Wood", "PLA+", "PMMA", "POM", "PP", "TPE 80A", "TPE 85A",
            "TPE 92A", "TPU 95A", "TPU 95A CF", "TPU 98A", "Other",
        ],
        ["3DFOX"] = [
            "PLA REFILL", "Other",
        ],
        ["3D-Fuel"] = [
            "Dual-Color Silk PLA+", "Pro PCTG", "Pro PETG", "Silk PLA+", "Standard PLA+", "Tough Pro PLA+", "Other",
        ],
        ["3DHoJor"] = [
            "PETG Basic", "PLA", "PLA Matte", "Silk", "Other",
        ],
        ["3DJAKE"] = [
            "ABS", "ASA", "Easy Matte PETG", "easy PETG", "eco Glow PLA", "eco Matte PLA", "eco PLA", "eco Silk PLA",
            "Glow PETG", "Glow PLA", "magic PLA", "Matte PLA", "mystery PLA", "PCTG", "PETG", "PLA", "Silk PLA", "TPU",
            "TPU A95", "Other",
        ],
        ["3DO"] = [
            "ASA", "PETG", "PLA", "Other",
        ],
        ["3DPower"] = [
            "ABS", "ASA", "Basic PETG", "Basic PLA", "Dual Color Silk PLA", "Elasti 90A TPU", "HT 150 PLA", "Hyper PA6",
            "Hyper Speed PETG", "Hyper Speed PLA", "Marble PLA", "Matte PLA", "PA6", "Pastel PLA", "PETG", "PLA",
            "Select PETG", "Select PLA", "Other",
        ],
        ["3DXTECH"] = [
            "ABS", "ABS 3DXMax", "ABS 3DXStat ESD", "ABS 3DXTech", "ABS CF", "ABS GF", "ASA", "ASA 3DXMax", "ASA CF",
            "Carbonx CF PC", "EcoMax PLA", "Economy PLA", "Glow PLA", "HIPS", "HIPS 3DXMax", "Max G PCTG", "PA12",
            "PA12 3DXStat ESD", "PA12 CF", "PA12 GF", "PA6", "PA6 CF", "PA6 GF", "PC", "PC 3DXMax", "PC 3DXStat ESD",
            "PEEK", "PEEK CF", "PEEK GF", "PEI 3DXStat ESD", "PEI CF", "PEI GF", "PEKK", "PEKK 3DXStat ESD", "PEKK CF",
            "PES", "PETG", "PETG 3DXStat EMI", "PETG 3DXStat ESD", "PETG CF", "PLA", "PLA 3DXStat ESD", "PLA CF", "PP",
            "PP CF", "PP GF", "PPA GF", "PPE", "PPS", "PPSU", "PVA", "PVDF", "Thermax PEI", "Thermax Psu", "TPI", "TPU",
            "TPU 3DXFlex", "TPU 3DXFlex GF30", "TPU 3DXStat ESD", "TPU GF", "Wearx Wear Resistant Nylon Filament PA6",
            "Other",
        ],
        ["4D-Lab"] = [
            "PLA+ Plus", "Other",
        ],
        ["Aceaddity"] = [
            "Flash PLA+ (High Speed 600mm/s)", "Marble PLA", "Matte PLA", "PLA+", "Silk Magic PLA", "Wood PLA", "Other",
        ],
        ["ACESAY"] = [
            "TPU 95A", "Other",
        ],
        ["Add-North"] = [
            "ABS", "E PLA", "ESD PETG", "Glow PLA", "High Speed PLA", "HT-PLA Pro Matte", "Matte High Speed PLA",
            "Matte PETG", "Matte PLA", "Matte TPU", "PA12 Addbor N25", "PA12 Addlantis", "PA12 Adura", "PA12 Adura FDA",
            "PA12 Adura X", "PA6", "PC Blend HT LCF", "PC CF", "PETG", "PETG Economy", "PETG Flame Retardant V0",
            "PETG Koltron G1", "PETG PRO Matte", "PETG Rigid X", "PLA", "PLA CF", "PLA Economy", "PLA Matte Textura",
            "PLA Premium Silk", "PLA Textura Flare", "PLA Wood", "PVDF", "PVDF Adamant S1", "rABS", "rPETG Matte",
            "rPLA RE-ADD", "Silk PLA", "TPU EasyFlex", "TPU Pro Matte 85A", "TPU Pro Matte 95A", "X-PLA",
            "X-PLA High Speed", "Other",
        ],
        ["Alzament"] = [
            "ABS", "ASA", "Hyper PLA+", "PETG", "PETG Hyper", "PETG-CF", "PLA Basic", "PLA Chameleon", "PLA Matte",
            "PLA Silk", "PLA+", "PLA-CF", "TPU 95A", "Other",
        ],
        ["AmazonBasics"] = [
            "Silk PLA", "Other",
        ],
        ["Ambrosia"] = [
            "ABS Matte", "ASA", "ASA Dolos Color Shifting", "ASA Galactic", "ASA-CF", "ASA-GF", "PC-ABS", "PC-CF",
            "PETG", "PHA", "PLA", "PLA Dolos Color Shifting", "PLA Galactic", "PLA Silk", "TPU", "Uber ABS", "Other",
        ],
        ["AmeLeis"] = [
            "PLA", "Other",
        ],
        ["American Filament"] = [
            "Matte PLA", "PCTG", "PLA", "Silk PLA", "Tough Pro", "Tough Pro PLA+", "Other",
        ],
        ["Amolen"] = [
            "90A Flexible PEBA", "Basic Matte PLA", "Basic Silk PLA", "Conductive PLA", "Crystal Transparent PLA",
            "Dual Color Matte PLA", "Dual Color Silk PLA", "Galaxy Sparkle Shiny Galaxy Silk PLA", "Glow PLA",
            "Glow TPU", "High Speed PLA", "Marble PLA", "Matte PLA", "PEBA", "PETG", "PLA", "PLA CF", "PLA Metal",
            "Quad Color Silk PLA", "Rainbow Silk PLA", "Shiny Glitter Silk PLA", "Shiny Gradient Silk PLA",
            "Silk GF PLA", "Silk PLA", "S-Series Silk PLA", "Temperature Color Change PLA", "TPU", "Transparent PLA",
            "Triple Color Matte PLA", "Triple Color Silk PLA", "UV Color Change PLA", "Wood PLA", "Other",
        ],
        ["Anycubic"] = [
            "ABS", "ASA", "High-Speed PLA", "PETG", "PLA Basic", "PLA Galaxy", "PLA Marble", "PLA Matte", "PLA Metal",
            "PLA Plus", "PLA Silk", "PLA Silk Dual-Tricolor", "PLA Special", "TPU", "Translucent PETG", "Other",
        ],
        ["Arianeplast"] = [
            "Glow PLA", "PLA", "PLA CF", "Silk PLA", "Other",
        ],
        ["Artillery"] = [
            "Artillery Basic PLA", "Other",
        ],
        ["ATARAXIA ART"] = [
            "Flexible 89A PLA", "High Speed PLA", "Matte PLA", "PETG", "PLA", "Silk PLA", "Other",
        ],
        ["Atomic"] = [
            "ABS", "ABS CF", "ASA", "ASA CF", "PETG", "PETG CF", "PLA", "PLA CF", "Silk PLA", "Other",
        ],
        ["AURAPOL"] = [
            "ABS", "ARMY PETG", "ASA", "L-EGO PLA", "Metallic PLA", "PETG", "PLA", "PLA HT110", "Wood PLA", "Other",
        ],
        ["AzureFilm"] = [
            "ABS Plus", "ABS Prime", "ASA Original", "ASA Prime", "Carbonfiber PET", "Glitter PLA", "Matte HS PLA",
            "PA6 Carbonfiber nylon", "PC-ABS", "PCTG", "PETG", "PLA", "PLA Original", "PLA Prime", "Silk PLA", "TPU 85A",
            "TPU/TPE", "Wood PLA", "Other",
        ],
        ["Bambu Lab"] = [
            "ABS", "ABS-GF", "ASA", "ASA Aero", "ASA-CF", "Matte ASA CF", "PA12-CF", "PA6-CF", "PA6-GF", "PAHT-CF", "PC",
            "PC FR", "PET-CF", "PETG Basic", "PETG HF", "PETG Matte", "PETG Translucent", "PETG-CF", "PLA Aero",
            "PLA Basic", "PLA Basic Gradient", "PLA Galaxy", "PLA Glow", "PLA Lite", "PLA Marble", "PLA Matte",
            "PLA Metal", "PLA Pure", "PLA Silk Dual Color", "PLA Silk Multi-Color", "PLA Silk+", "PLA Sparkle",
            "PLA Tough+", "PLA Translucent", "PLA Wood", "PLA-CF", "PPA-CF", "PPS-CF", "PVA", "Support for ABS",
            "Support for PA/PET", "Support for PLA", "Support for PLA/PETG", "TPU 85A", "TPU 90A", "TPU 95A HF",
            "TPU for AMS", "Other",
        ],
        ["Bavaria Filaments"] = [
            "ASA Metallic", "ASA Neon", "ASA Repro", "ASA Standard", "Olefin", "PETG CF", "PET-G Glow in the Dark",
            "PETG LS", "PETG Neon", "PETG Repro", "PETG Seidenmatt", "PETG Standard", "PET-G Transparent",
            "PLA CMYK Lithophane", "PLA Marmor/Sandstein", "PLA Metallic", "PLA Neon", "PLA Pastell", "PLA Repro",
            "PLA Seidenmatt", "PLA Standard", "PSflex", "Stutzmaterial PSflex", "TPU 65 Shore D", "TPU 75 Shore D",
            "TPU 80 Shore A", "TPU 95 Shore A", "TPU 98 Shore A", "TPU 98 Shore A Ether", "TPU Easy Print 92 Shore A",
            "TPU Super Soft 65 Shore A", "Other",
        ],
        ["BIQU"] = [
            "PLA GO", "Other",
        ],
        ["Buddy3D"] = [
            "ABS", "ASA", "Glow PLA", "Matte ABS", "PETG", "PLA", "Silk PLA", "Other",
        ],
        ["Cai Lab"] = [
            "PETG", "PETG-CF", "PLA Silk", "PLA+Bio", "Other",
        ],
        ["CC3D"] = [
            "ABS", "Dual Color Matte PLA", "Glow PETG", "Matte HIPS", "PC", "PCTG", "PETG", "PETG CF", "PLA", "PLA Max",
            "Silk PLA", "Silk TPU", "TPE", "Other",
        ],
        ["CHCKX"] = [
            "PETG", "Other",
        ],
        ["Cliever"] = [
            "ABS Premium", "PETG", "PLA Premium", "PLA Silk", "Other",
        ],
        ["COEX 3D"] = [
            "ABS", "ASA", "Coexflex 30D TPE", "Coexflex 40D TPE", "Coexflex 60D TPE", "Glow PLA", "Hytrel 3D4000FL TPU",
            "PLA", "PLA VO3D High Impact", "Silk ASA", "Silk PLA", "TPE", "TPU", "Other",
        ],
        ["colorFabb"] = [
            "ASA", "CPE", "Economy PLA", "Glow PHA", "High Speed PLA", "LW-HT PLA", "Matte PLA", "PETG", "PHA",
            "PHA PLA", "PLA", "r-Semi PLA", "Semi PLA", "Silk PLA", "StoneFill PLA", "TPU", "Other",
        ],
        ["Cookiecad"] = [
            "ABS", "ASA", "PETG", "PLA", "PLA Mermaid", "PLA Mermaid Fast Change",
            "PLA Unicorn Fast Change", "Silk PLA", "TPU", "Other",
        ],
        ["Copymaster"] = [
            "PLA", "Other",
        ],
        ["Creality"] = [
            "95A TPU", "ABS", "CR-PETG", "CR-PLA Carbon", "Ender Fast PLA", "Ender PLA+", "EN-PETG", "HP ASA", "HP-TPU",
            "Hyper ABS", "Hyper Luminous PLA", "Hyper PA6-CF", "Hyper PC", "Hyper PETG", "Hyper PLA", "Hyper PLA-CF",
            "Hyper Rainbow PLA", "PETG", "PLA", "PLA CF", "PLA CR-Wood", "PPA-CF", "Silk PLA", "Soleyin Basic PETG",
            "Soleyin Ultra PLA", "Stardust Hyper PLA", "Other",
        ],
        ["Dancyn 3D Prints"] = [
            "Marble PLA", "PETG HF", "PLA Basic", "PLA Metal Series", "PLA Silk", "PLA Sparkle", "PLA+ High Speed",
            "Other",
        ],
        ["Das Filament"] = [
            "Glow PLA", "Matte PLA", "PETG", "PLA", "PLA Toms3D", "TPU", "TPU V2 Flexibel", "Other",
        ],
        ["DeepLee"] = [
            "Luminous PLA", "Matte PLA", "PLA", "PLA+ 2.0", "Other",
        ],
        ["Devil Design"] = [
            "ABS", "ASA", "Galaxy PETG", "Glow PLA", "HIPS", "PA12", "PETG", "PLA", "Silk PLA", "TPU", "Other",
        ],
        ["Dremel"] = [
            "Df PLA", "Digilab Eco PLA", "Digilab PETG", "Digilab PLA", "Matte PLA", "PETG", "PLA", "Silk PLA", "TPU",
            "Other",
        ],
        ["DuramiC 3D"] = [
            "PLA", "Other",
        ],
        ["EasyPrint"] = [
            "Flex 95A TPU", "PETG", "PLA", "PVB", "Other",
        ],
        ["EconoFil"] = [
            "Glow PLA", "Matte PLA", "PETG", "PETG CF", "PLA", "Standard PLA", "Standard Silk PLA", "Other",
        ],
        ["Elegoo"] = [
            "ABS", "ASA", "Galaxy PLA", "PAHT-CF", "PC", "PC-FR", "PET-CF", "PETG", "PETG PRO", "PETG Translucent",
            "PETG-CF", "PETG-GF", "PLA", "PLA Basic", "PLA Glow", "PLA Marble", "PLA MATTE", "PLA Metallic", "PLA Plus",
            "PLA PRO", "PLA Sparkle", "PLA Wood", "PLA-CF", "RAPID PETG", "RAPID PLA Plus", "Rapid TPU 95A", "Silk PLA",
            "TPU 95A", "Other",
        ],
        ["Eolas Prints"] = [
            "ABS", "ASA", "Flex 93A TPU", "Flex D53 TPU", "Flex D60 UV Resistant TPU", "High Speed PLA", "Ingeo 850 PLA",
            "Ingeo 870 PLA", "Matte PLA", "PETG", "PLA", "Silk PLA", "TPU", "Other",
        ],
        ["EPAX"] = [
            "95A TPU", "ASA", "High Speed PETG", "High Speed PLA", "Luminous High Speed Glow PLA",
            "Matte High Speed PLA", "Silk PLA", "Other",
        ],
        ["Eryone"] = [
            "ABS", "ABS High-Speed", "ABS+", "ABS-CF", "ABS-GF", "ABS-PC", "ASA", "ASA High-Speed", "ASA Light-Weight",
            "ASA-CF", "ASA-GF", "PA12 Nylon", "PA12-CF", "PA12-GF", "PA6-CF", "PA6-GF", "PETG", "PETG-CF", "PLA",
            "PLA Burnt Titanium", "PLA Burnt Titanium Dual-Color", "PLA Burnt Titanium Rainbow",
            "PLA Burnt Titanium Triple Color", "PLA Galaxy", "PLA High-Speed", "PLA Light Weight", "PLA Luminous",
            "PLA Marble", "PLA Matte", "PLA Matte Dual-Color", "PLA Matte Gradient", "PLA Matte High Speed",
            "PLA Matte High Speed Gradient Multi-Color", "PLA Matte High Speed Rock Rainbow",
            "PLA Matte High Speed Triple-Color", "PLA Matte Rainbow", "PLA Metallic", "PLA Rainbow", "PLA Silk",
            "PLA Silk High-Speed Dual-Color", "PLA Silk High-Speed Quadruple", "PLA Silk High-Speed Triple-Color",
            "PLA Silk Rainbow", "PLA Ultra Silk", "PLA Wood", "PLA+", "PLA+ High-Speed", "PLA-CF", "PP", "PP-CF", "TPU",
            "TPU 90A", "TPU High-Speed", "TPU Rainbow", "Other",
        ],
        ["eSUN"] = [
            "ABS+", "ABS+ CF", "ABS+ HS", "ASA+", "PA12-CF", "PA6", "PA6-CF", "PAHT-CF", "Peak PLA", "PET", "PETG",
            "PETG Basic", "PETG HS", "PETG Matte", "PETG+ CF", "PETG+ HS", "PLA Basic", "PLA Chameleon", "PLA CMYK",
            "PLA HS", "PLA Lite", "PLA Luminous", "PLA Luminous Rainbow", "PLA LW", "PLA Marble", "PLA Matte",
            "PLA Metal", "PLA Silk", "PLA Silk Candy", "PLA Silk Magic", "PLA Silk Metal", "PLA Silk Rainbow", "PLA ST",
            "PLA Stars", "PLA UV Color Change", "PLA Wood", "PLA+", "PLA+ HS", "PLA-CF", "PVA", "Silk PETG", "TPE 83A",
            "TPU 95A", "TPU-LW", "Other",
        ],
        ["EUMAKERS"] = [
            "Fluorescent PLA", "Iridescent PLA", "Matte PLA", "Metallic PLA", "Pearl PLA", "PLA", "Silk PLA",
            "Silver Glitter PLA", "UV Reactive Glow PLA", "Other",
        ],
        ["extrudr"] = [
            "Basic PLA", "BioFusion PLA", "BioFusion Silk PLA", "DuraPro ABS", "DuraPro ASA", "DuraPro ASA GF",
            "DuraPro CF PA12", "DuraPro Matte ASA", "DuraPro PA12", "DuraPro PBT PC", "Flax PLA", "FLEX Hard CF TPU",
            "FLEX Hard TPU", "FLEX Medium TPU", "FLEX Semisoft TPU", "Glow PETG", "GreenTEC PLA", "GreenTEC Pro", "PCTG",
            "Pearl PLA", "PETG", "PLA NX2 Matt", "Wood PLA", "Other",
        ],
        ["Fiberlogy"] = [
            "9085 PEI", "ABS", "ABS ESD", "ABS PLUS", "ASA", "BVOH", "CPE", "CPE HT", "EASY ABS", "Easy PETG",
            "Easy PET-G", "Easy PLA", "Fibersilk Metallic Silk PLA", "Fibersmooth PVB", "Gf10 GF PCTG", "HD PLA", "HIPS",
            "HS Clear High Speed PLA", "Impact PLA", "Matt PET G Matte PETG", "Matte ASA", "Matte HIPS",
            "Mattflex 40D Matte TPU", "Nylon Gf15 GF PA12", "Nylon PA12", "Nylon PA12+CF15", "Nylon PA12+CF5",
            "Nylon PA12+GF15", "PA12", "PA12 CF", "PA6 R NYLON", "PC", "PCTG", "PCTG CF", "PETG", "PET-G", "PETG CF",
            "PET-G ESD", "PET-G V0 PETG", "PLA", "PLA FiberSatin", "PLA FiberSilk", "PLA FiberWood", "PLA Mineral", "PP",
            "R ABS", "R PLA", "R PP", "Refill ABS", "Refill Easy PET-G", "Refill Easy PLA", "Refill PCTG",
            "Refill R ABS", "Refill R PLA", "TPU", "TPU CF", "TPU FiberFlex 30D", "TPU FiberFlex 40D",
            "TPU MattFlex 40D", "Other",
        ],
        ["Fiberon"] = [
            "Fiberon ASA-CF 08", "PA12-CF10", "PA612-CF15", "PA612-ESD", "PA6-CF20", "PA6-GF25", "PET-CF17", "PETG-ESD",
            "PET-GF15", "PETG-rCF08", "PPS-CF10", "PPS-GF20", "Other",
        ],
        ["FiberThree"] = [
            "F3 CF 150", "F3 GF", "F3 GF 25", "F3 PA CF", "F3 PA CF Lite", "F3 PA ESD", "F3 PA GF", "F3 PA Ortho",
            "F3 PA Pure", "F3 PA Pure Lite", "F3 PA-GF30", "PA12", "PA12 CF", "PA6", "PA6 CF", "PA6 GF", "PC CF",
            "PLA GF", "PP GF", "TPU", "TPU F3 80A", "TPU F3 98A", "Other",
        ],
        ["Filacraft"] = [
            "PETG", "PETG Matte", "PLA", "PLA Wood", "Other",
        ],
        ["FilaCube"] = [
            "PLA", "PLA Greenery", "Other",
        ],
        ["Filamentive"] = [
            "ASA", "PLA", "rPETg", "Other",
        ],
        ["FilamentPM"] = [
            "ABS", "Army Edition PLA", "ASA", "ASA CF", "CPE CF", "Crystal Clear PLA", "ESD PETG", "Extrafill HIPS",
            "Extrafill PLA", "Flexfill 90A Peba", "Flexfill TPE", "Flexfill TPU", "Glow PLA", "Hg100 Cpe",
            "MarbleJet PLA", "Matte HIPS", "Matte PLA", "PA12", "PA12 CF", "PA6", "PA6 CF", "Pastel Edition PLA", "PC",
            "Pearl PLA", "PEI", "PETG", "PETG CF", "PLA", "PP", "Silk PETG", "Silk PLA", "Skin Edition PLA",
            "Timberfill PLA", "TPE 32 Rubberjet Flex", "TPE 88 Rubberjet Flex", "TPU 96", "Vinyl 303 Pvc", "Other",
        ],
        ["Filamentree"] = [
            "Blaster PLA", "PETG", "PETG CF", "PLA", "PLA CF", "Plus PLA", "Other",
        ],
        ["Filamentworld"] = [
            "ABS", "Matte PLA", "Metallic Silk PETG", "PETG", "PLA", "Silk PLA", "Other",
        ],
        ["Filatech"] = [
            "ABS", "PLA", "Other",
        ],
        ["Filkemp"] = [
            "PETG", "PLA", "Other",
        ],
        ["Fillamentum"] = [
            "ABS Extrafill", "ASA Extrafill", "CPE HG100", "HIPS Extrafill", "PLA Crystal Clear", "PLA Extrafill",
            "Other",
        ],
        ["Flashforge"] = [
            "ABS", "ASA", "ASA Basic", "Chameleon PETG", "D Series ABS", "Gradient Rapid Chameleon PLA",
            "High Speed PETG", "High Speed PLA", "Matte PLA", "Metallic Rapid Silk PETG", "PETG", "PETG CF", "PLA",
            "PLA CF", "Rapid Chameleon PLA", "Rapid Glow PLA", "Rapid PETG", "Rapid PLA", "Silk PETG", "Silk PLA",
            "Other",
        ],
        ["FormFutura"] = [
            "ABSpro", "ABSpro Flame Retardant", "ASA ApolloX", "ASA ApolloX CF10", "ASA ApolloX Flame Retardant",
            "ASA ApolloX Foaming", "ASA ApolloX Kevlar", "ASA ReForm - rApollo", "AthenaX", "AthenaX CF10",
            "AthenaX GF10", "BioFil - PCL", "BioFil - Wood", "Bulk PETG", "Bulk PLA", "BVOH", "CarbonFil",
            "CarbonFil CF03", "EasyFil ABS", "EasyFil ABS - Glow in the Dark", "EasyFil ePETG", "EasyFil ePLA",
            "EasyFil HIPS", "EasyFil PLA - Glow in the Dark", "EasyWood", "Flexifil Tpc", "Galaxy PLA", "Hdglass",
            "High Gloss PLA", "High Precision PLA", "Kratos PC", "Kratos PC CF10", "LUVOCOM 3F PAHT 9825",
            "LUVOCOM 3F PAHT 9936", "LUVOCOM 3F PAHT CF 9742", "LUVOCOM 3F PAHT CF 9891", "LUVOCOM 3F PAHT KK 50056 FR",
            "LUVOCOM 3F PEEK 9581", "LUVOCOM 3F PEEK CF 9676", "LUVOCOM 3F PEI 50236", "LUVOCOM 3F PEKK 50082",
            "Matte PLA", "MetalFil PLA", "PA6 CF", "PC CF", "PCTG CF", "PEI ULTEM 1010", "PEI ULTEM 9085",
            "PETG CarbonFil", "PETG Hdglass", "PP CF", "PPS CF", "PPSU", "Premium ABS Medical",
            "Premium PETG Flame Retardant", "Premium PLA", "PVA", "Python Flex TPU", "Python Flex TPU 90A",
            "ReFill PETG", "ReForm - rPET", "ReForm - rTitan", "ReForm r PLA", "StoneFil PLA", "STYX PA6",
            "STYX PA6-CF15", "Styx PA6-GF30", "TitanX", "Volcano Matte PLA", "Other",
        ],
        ["Francofil"] = [
            "88A TPE", "95A TPU", "98A TPU", "ABS", "ASA", "Glow PLA", "PETG", "PETG CF", "PLA", "TPU", "Other",
        ],
        ["Fremover"] = [
            "PLA+ High Speed", "Other",
        ],
        ["Geeetech"] = [
            "ABS+", "Luminous Glow PLA", "Matte PLA", "PETG", "PLA", "PLA CF", "PLA Marble", "PLA Wood", "Silk PLA",
            "TPU", "Upgrade ABS", "Other",
        ],
        ["GIANTARM"] = [
            "Glow in the Dark PLA", "PLA Silk", "Other",
        ],
        ["Gizmo Dorks"] = [
            "ABS", "ABS CF", "Acetal POM", "Color Change ABS", "Color Change PLA", "Fluorescent ABS", "Fluorescent PLA",
            "Glitter Sparkle PLA", "Glow ABS", "Glow HIPS", "Glow PLA", "HIPS", "Low Odor ABS", "PC", "PETG", "PLA",
            "PVA", "Silk PLA", "Thermochromic ABS", "Thermochromic PLA", "TPU", "Other",
        ],
        ["GST3D"] = [
            "ABS", "ASA 900Grs", "Bright Pla+ Space", "PETG", "PETG translucent", "PETG-CF", "PLA+", "PLA+ Military",
            "PLA+ SILK", "PLA+ Special", "TPU", "Other",
        ],
        ["Hatchbox"] = [
            "ABS", "Glow ABS", "Glow PLA", "Metallic Finish PLA", "PETG", "PLA", "PLA Basic", "PLA CF", "PLA Matte",
            "PLA Max", "PLA Metal", "PLA Pro", "Silk PLA", "TPU", "Transparent PLA", "UV Color Changing PLA", "Wood PLA",
            "Other",
        ],
        ["Hobby Lobby"] = [
            "Luminous PLA", "Matte PLA", "PLA", "PLA Silk", "PLA+", "Sparkling PLA",
            "TPU", "Other",
        ],
        ["iBOSS 3D"] = [
            "PLA+", "PLA Pro", "PLA Silk", "Other",
        ],
        ["IC3D"] = [
            "ABS", "Matte PLA", "PETG", "PETG CF", "PLA", "Recycled Matte PETG", "Other",
        ],
        ["IEMAI"] = [
            "ABS", "ASA", "CF-ABS", "CF-ASA", "CF-PA12", "CF-PA6", "CF-PC", "CF-PETG", "CF-PLA", "CF-PPS", "ESD-ABS",
            "GF-PA12", "PA12", "PC", "PEEK", "PEI 1010", "PEI 9085", "PEKK", "PETG", "PLA", "PP", "PPSU", "TPU", "Other",
        ],
        ["IIID MAX"] = [
            "PLA", "Other",
        ],
        ["Inland"] = [
            "ABS", "Carbon Fiber Nylon", "Galaxy PLA", "Glow ABS", "High Speed PLA+", "PETG Regular", "PETG+", "PLA",
            "PLA Basic", "PLA Chameleon", "Pla Glitter Rainbow", "PLA Matte", "Pla Silk Rainbow", "PLA+", "Silk PLA",
            "TPU", "Other",
        ],
        ["Insignia"] = [
            "PETG", "PLA", "Silk_PLA", "Other",
        ],
        ["Inslogic"] = [
            "ABS FR V0", "ABS GF10", "ASA", "High Speed Marble PLA", "High Speed PLA Pro", "Matte PLA",
            "Multicolor Silk PLA", "Nylon PA6/66", "PA12-CF", "PA6-CF", "PA6-GF25", "PC-ABS", "PEEK", "PETG CF10",
            "PETG Pro", "PLA CF15", "PLA Pro", "PP", "TPU 90A", "TPU 95A", "WoodFill PLA", "Other",
        ],
        ["iSangHu"] = [
            "Gradiant ASA", "High Speed Translucent PETG", "Other",
        ],
        ["iSANMATE"] = [
            "ASA", "Matte PLA", "PETG Clear Glitter", "Other",
        ],
        ["JAYO"] = [
            "ABS", "High Speed Matte PETG", "High Speed Matte PLA", "Matte PLA",
            "PETG", "PLA", "PLA Wood", "PLA+", "PLA+ 2.0", "Silk PLA", "TPU", "Other",
        ],
        ["Jessie"] = [
            "PLA Premium Elixir", "Premium PLA", "Premium PLA Glitter", "Other",
        ],
        ["kexcelled"] = [
            "The K5 ABS T", "The K8 TPU 64D", "Other",
        ],
        ["Kimya"] = [
            "PETG", "Other",
        ],
        ["Kingroon"] = [
            "ABS", "Glow PLA", "High Speed PETG", "High Speed PLA", "Matte PLA", "PETG", "PETG CF", "PLA", "PLA Basic",
            "PLA CF", "Silk PLA", "TPU", "Other",
        ],
        ["KiwiFil"] = [
            "PETG", "PETG Rainbow", "PLA", "PLA Rainbow", "PLA Rustic Rainbow",
            "Silk PLA", "Other",
        ],
        ["L3D"] = [
            "PETG", "PLA Basic", "PLA Silk", "Other",
        ],
        ["Landu"] = [
            "PLA Metal", "PLA Silk", "Other",
        ],
        ["LayerWorks Solutions"] = [
            "LayerWorks WORKS series", "Other",
        ],
        ["LDO"] = [
            "ABS", "ASA", "ASA-CF", "Other",
        ],
        ["LineBoss Filament"] = [
            "ABS", "ASA", "Carbon Fiber PLA", "Luminous PLA", "Matte PLA", "PETG", "PETG-CF", "PLA+", "Silk PLA",
            "Standard PLA", "TPU 95A", "Other",
        ],
        ["LOCYFENS"] = [
            "Silk PLA", "Other",
        ],
        ["LOVOON"] = [
            "Silk Magic Color", "Other",
        ],
        ["Make Market"] = [
            "Basic PLA", "Glitter PLA", "Marble PLA", "Matte PLA", "Silk PLA", "Other",
        ],
        ["MarsWork"] = [
            "PLA Basic", "PLA Matte", "Other",
        ],
        ["Matter3D Inc"] = [
            "Glitter Silk PLA", "Matte PETG", "Matte PLA", "Performance PLA", "PETG", "PETG CF", "PLA", "Other",
        ],
        ["MatterHackers"] = [
            "ABS", "CPE", "Glow PLA", "Mh Build Series Flexible TPU", "PA12 CF", "PA12 GF", "PA6", "PETG", "PLA",
            "Silk PLA", "TPU", "Other",
        ],
        ["Mika3D"] = [
            "Silk", "Other",
        ],
        ["Mosaic"] = [
            "ABS", "ASA", "PLA", "Other",
        ],
        ["Nebula"] = [
            "ABS Art Glowing", "ABS Art Marble Gray", "ABS Art Thermo", "ABS Tech 702", "ASA Tech 301", "HIPS Tech 404",
            "PETG Art Chameleon", "PETG Premium", "PLA Art Glitter", "PLA Art Glowing", "PLA Art Marble",
            "PLA Art Mystic Green", "PLA Art Thermo", "PLA Colorfil", "PLA Premium", "PLA Premium Silk", "PLA Tech 607",
            "PLA Tech 609 HD", "Other",
        ],
        ["Nexaforge"] = [
            "PLA Basic", "Other",
        ],
        ["NinjaTek"] = [
            "Cheetah TPU", "Chinchilla TPU", "Edge TPU", "Glow TPU", "NinjaFlex TPU", "TPU", "Other",
        ],
        ["Nobufil"] = [
            "ABS", "ASA", "Glow ABS", "Glow PETG", "Matte PETG", "PCTG", "PCTG CF", "PETG", "PETG CF", "PLA CF",
            "X Astro ABS", "X Candy ABS", "X CF CF ASA", "X Industrial ABS", "X Matt Matte ABS", "X Neon ABS", "Other",
        ],
        ["NOVTAU"] = [
            "ABS", "ABS ESD", "ABS FR", "ABS-CF", "ABS-GF", "ASA", "ASA-CF", "ASA-GF", "HIPS", "PA6", "PA6-CF", "PC",
            "PC-ABS", "PEBA", "PET-CF", "PETG Basic", "PETG Chameleon", "PETG Glow", "PETG HT", "PETG Marble",
            "PETG Matte", "PETG Metallic", "PETG Multi-Color", "PETG Sparkle", "PETG Translucent", "PETG-CF",
            "PLA Basic", "PLA Basic Gradient", "PLA Chameleon", "PLA Glow", "PLA High-Speed", "PLA Lite", "PLA Marble",
            "PLA Matte", "PLA Matte Multi-Color", "PLA Metallic", "PLA Pearl", "PLA Photochromic",
            "PLA Silk Multi-Color", "PLA Silk+", "PLA Sparkle", "PLA Thermochromic", "PLA Tough+", "PLA Translucent",
            "PLA Wood", "PLA-CF", "POM", "Sign Letter", "TPU 72D", "TPU 75A", "TPU 75D", "TPU 80A", "TPU 85A", "TPU 90A",
            "TPU 98A", "TPU Antibacterial", "TPU Flexible", "TPU Glow", "TPU Multi-Color", "TPU Silk",
            "TPU-95A High-Flow", "Other",
        ],
        ["Numakers"] = [
            "Glow PLA", "PETG HS", "PLA Marble", "PLA Wood", "PLA+", "PLA-CF", "Silk PLA", "Other",
        ],
        ["Overture"] = [
            "ABS", "ABS Basic", "ASA", "ASA Basic", "Easy Nylon", "Glow ABS", "Glow PLA", "High Speed TPU",
            "Luminous High Speed Glow TPU", "Matte PLA", "PC", "PC Professional", "PETG", "PETG Basic", "PETG Refill",
            "PLA", "PLA Air", "PLA CF", "PLA Cream", "PLA Easy", "PLA Easy Glow", "PLA Plus", "PLA Professional",
            "PLA Refill", "PLA Rock", "PLA Super", "PLA Turbo Rapid", "Shimmer PLA", "Silk PLA", "TPU", "Other",
        ],
        ["OVV3D"] = [
            "Matte PLA", "PLA", "Silk PLA", "Other",
        ],
        ["OWL Filament"] = [
            "PETG", "PLA", "Other",
        ],
        ["Panchroma"] = [
            "Basic PLA", "Celestial PLA", "Dual Matte PLA", "Dual Silk PLA", "Dual Special PLA", "Galaxy PLA",
            "Glow PLA", "Gradient Galaxy", "Gradient Matte PLA", "Gradient Satin PLA", "Gradient Translucent PLA",
            "Luminous PLA", "Marble PLA", "Matte PLA", "Metallic PLA", "Neon PLA", "PET CoPE", "PLA Silk", "Satin PLA",
            "Starlight PLA", "Temp Shift PLA", "Translucent PLA", "UV Shift PLA", "Other",
        ],
        ["Paramount 3D"] = [
            "ABS", "ABS CF", "ASA", "Matte PLA", "PA6 CF", "PETG", "PETG CF", "PLA", "PLA Flex", "PVA", "Silk PLA",
            "TPU", "Other",
        ],
        ["Patron EG"] = [
            "Marble PLA", "Matte PLA", "PETG HS", "PLA+", "Other",
        ],
        ["Phrozen"] = [
            "PLA", "Other",
        ],
        ["Plast Spaw"] = [
            "PLA+", "Other",
        ],
        ["Polar Filament"] = [
            "ASA", "Biodegradable Flexible 95A Soft TPU", "Biodegradable Pha", "PA12", "PETG", "PLA", "TPU", "Other",
        ],
        ["PolyFlex"] = [
            "TPU90", "TPU95", "TPU95-HF", "Other",
        ],
        ["PolyLite"] = [
            "ABS", "ASA", "CosPLA Version A", "CosPLA Version B", "Galaxy ABS", "Galaxy ASA", "LW-PLA", "Metallic ABS",
            "Metallic PLA Pro", "Neon ABS", "PC", "PETG", "PLA", "PLA Pro", "PLA-CF", "Translucent PETG", "Other",
        ],
        ["Polymaker"] = [
            "ABS", "ASA", "CPE", "Creator Special Edition PLA", "Draft PLA", "Dual Panchroma Matte PLA",
            "For Production Matte PLA", "Glow PLA", "Gradient Panchroma PLA", "HT PLA PRO", "HT-PLA", "HT-PLA-GF",
            "LW PolyLite PLA", "Metallic PolyLite PLA", "Metallic Polylite Silk ABS", "Metallic Polylite Silk PLA",
            "Muted Panchroma Matte PLA", "Neon Panchroma PLA", "PA12 CF", "PA6 CF", "PA6 GF", "Panchroma Glow PLA",
            "Panchroma PLA", "Panchroma Silk PLA", "PC", "PC-ABS", "PC-PBT", "PET CF", "PETG", "PETG CF", "PLA",
            "PLA CF", "PLA PolyCast", "Polylite ABS", "Polylite ASA", "Polylite PC", "Polylite PETG", "Polylite PLA",
            "Polylite PLA CF", "Polymaker PLA Pro", "Polymax PC", "PolyMax PC-FR", "Polymax PETG", "PolyMax PLA",
            "Polymide Copa PA6", "PolySmooth", "Polysonic PLA", "PolySupport for PLA", "PPS CF", "PVA",
            "PVA PolyDissolve S1", "PVA PolySupport for PA12", "PVB", "Satin Panchroma PLA", "Silk ABS", "Silk PLA",
            "Wood PLA", "Other",
        ],
        ["PolyMide"] = [
            "PA6 CoPa", "Other",
        ],
        ["PolySonic"] = [
            "PLA", "PLA Pro", "Other",
        ],
        ["Precision 3D Filament"] = [
            "Glow PLA", "PLA", "Other",
        ],
        ["PrimaCreator"] = [
            "ABS", "ASA", "BVOH", "Easyprint Matte PLA", "Easyprint PETG", "Easyprint PLA",
            "Flame Retardant PrimaSelect PLA", "Glow ABS", "Gradient PrimaSelect PLA", "High Speed PLA",
            "Marble PrimaSelect PLA", "Matte PLA", "Metal Shine PrimaSelect PLA", "Metal Shine Primaselect Silk PLA",
            "Nylonpower Glass Primaselect GF PA12", "Nylonpower PA Primaselect PA6", "PA12 CF", "PA12 GF", "PA6",
            "PA6 CF", "Pastel PrimaSelect PLA", "PC", "PC CF", "PEEK", "PEEK CF", "PEI", "PEKK", "PETG", "PLA", "PLA CF",
            "PPSU", "Primaselect ABS", "Primaselect BVOH", "Primaselect Glow ABS", "Primaselect Matte PLA",
            "Primaselect PA12 CF", "Primaselect PA6 CF", "Primaselect PC", "Primaselect PC CF", "Primaselect PEEK",
            "Primaselect PEEK CF", "Primaselect PEKK", "Primaselect PETG", "Primaselect PLA", "Primaselect PLA CF",
            "Primaselect PPSU", "Primaselect PVA", "Primaselect TPU", "Primavalue ABS", "Primavalue High Speed PLA",
            "Primavalue Matte PLA", "Primavalue PETG", "Primavalue PLA", "PVA", "Satin PrimaSelect PLA", "Silk PLA",
            "Sparkle PrimaSelect PLA", "TPU", "Ultem Primaselect PEI", "Other",
        ],
        ["PrimaSelect"] = [
            "ABS", "ASA+", "PA6 NylonPower", "PA6 NylonPower Glass Fibre", "PETG CARBON", "PLA", "PLA Glossy",
            "PLA Matt", "PLA METAL", "PLA PRO", "PLA Satin", "PLA Wood", "PP", "PVA+", "Solid PETG", "Tough PLA",
            "TPU Flex", "Other",
        ],
        ["PrimaValue"] = [
            "ABS", "PLA", "PLA+", "Other",
        ],
        ["Print With Smile"] = [
            "ABS", "ASA", "Bicolor Metallic PETG", "PA12 CF", "PETG", "PETG CF", "PLA", "PLA CF", "RE PETG", "Silk PLA",
            "Other",
        ],
        ["PrintedSolid"] = [
            "ABS CF", "Bicolor Magic Silk PLA", "Elixir Jessie Premium Silk PLA", "Elixir Jessie Premium Silk TPU",
            "Glow PLA", "Gradient Silk PLA", "Jessie Premium PETG", "Jessie Premium PLA", "Matte PLA", "PETG", "PETG CF",
            "PLA", "PLA CF", "Rainbow Silk PLA", "Shiny Gradient Silk PLA", "Silk PLA", "Silk TPU", "TPU PS Imports",
            "TriColor Magic Silk PLA", "Other",
        ],
        ["Professional LAB"] = [
            "ABS", "ASA", "HS-PLA", "PA12-CF15", "PETG", "PETG Matte", "PETG Transparent", "PETG-CF", "PLA",
            "PLA Galaxy", "PLA Glow", "PLA Marble", "PLA Matte", "PLA Meta", "PLA Pastel", "PLA Silk", "PLA Silk Dual",
            "PLA Silk Tri", "PLA Wood", "PLA+", "PLA-CF", "TPU", "Other",
        ],
        ["Prografen"] = [
            "PETG Graphene Light", "PETG Graphene Strong", "PLA Graphene Light", "PLA Graphene Strong", "Other",
        ],
        ["Proteor Print"] = [
            "CPX-KyronMax", "CPX-PP", "EVA+", "EVA-FORM", "PETG", "PETG-CF", "Other",
        ],
        ["Protopasta"] = [
            "Basic PLA", "Conductive PLA", "Fiber HT Matte PLA", "Fluorescent PLA", "Glitter PETG", "Glitter PLA",
            "Glow PLA", "High Speed PLA", "Iron Metal Composite PLA", "Marble PLA", "Matte PLA", "Metal Composite PLA",
            "Metallic PETG", "Metallic PLA", "Multicolor PLA", "Nebula PLA", "Opaque PLA", "Pearl PLA", "PETG",
            "PETG CF", "PLA", "PLA CF", "PLA Green Glow-in-the-Dark", "Recycled PETG", "Recycled PLA", "Satin PLA",
            "Silk PETG", "Silk PLA", "Simply PETG", "Stainless Steel Metal Composite PLA",
            "Static Dissipative Carbon Fiber PLA", "Static Dissipative PETG", "Static Dissipative PLA",
            "Steel Metal Composite PLA", "Still Colorful Recycled PLA", "Thermochromic PLA", "TPE", "TPU",
            "Translucent PETG", "Translucent PLA", "Other",
        ],
        ["Prusament"] = [
            "ASA", "Blend Silk PLA", "Matte PETG", "Mystic Premium PLA", "PA11-CF", "PC", "PC Blend", "PC-CF", "PEI",
            "PEI 1010", "PETG", "PETG CF", "PETG Magnetite", "PETG Tungsten", "PETG V0", "PLA", "PLA Recycled",
            "PLA Woodfill", "PP-CF", "PP-GF", "PVB", "rPLA", "TPU 95A", "Other",
        ],
        ["Push Plastic"] = [
            "ABS", "ASA", "CF ABS", "High Heat PLA", "HIPS", "Matte ABS", "PC", "PC CF", "PC PBT", "PCTG", "PEI",
            "PEI 1010", "PETG", "PETG CF", "PMMA", "TPU", "Other",
        ],
        ["QIDI Tech"] = [
            "ABS Metal Rapido", "ABS Rapido", "ABS-GF25", "ASA", "ASA-Aero", "ASA-CF20 Core", "Odorless ABS Rapido",
            "PA12 S-White Support", "PA12-CF", "PAHT-CF", "PAHT-GF", "PC/ABS-FR", "PEBA 95A", "PET-CF", "PETG Basic",
            "PETG Rapido", "PETG Translucent", "PETG-CF", "PET-GF", "PETG-GF", "PETG-Tough", "PLA Basic",
            "PLA Matte Basic", "PLA Matte Rapido", "PLA Metal Rapido", "PLA Rapido", "PLA Silk Rapido", "PLA Wood",
            "PLA-CF", "PPS-CF", "PPS-GF20", "TPU 95A HF", "TPU-Aero", "UltraPA", "UltraPA-CF25", "Other",
        ],
        ["Raise3D"] = [
            "ABS", "ASA", "PA12-CF", "PA6-CF", "PAHT-CF", "PC", "PETG", "PLA", "PLA+", "Premium ABS", "Premium PETG",
            "Premium PLA", "PVA", "Support material", "TPU 95A", "Other",
        ],
        ["Recreus"] = [
            "Balena Filaflex TPU", "Conductive Filaflex TPU", "Filaflex TPU", "PET G Hf High Speed PETG", "PETG",
            "PETG CF", "PLA", "PP", "PP 3D", "PP GF", "Sebs Filaflex TPE", "TPE", "TPU", "TPU FilaFlex 60A",
            "TPU FilaFlex 70A Ultra Soft", "TPU FilaFlex 82A", "TPU FilaFlex 95 Foamy", "TPU FilaFlex 95A Medium Flex",
            "Other",
        ],
        ["RecyclingFabrik"] = [
            "Matte PLA", "PETG", "PLA", "Silk PLA", "Other",
        ],
        ["Renkforce"] = [
            "PETG", "Other",
        ],
        ["ROSA3D Filaments"] = [
            "10Gf GF PCTG", "ABS", "ABS V0 FR", "ASA", "ASA 5Kevlar", "ASA CF", "ASA GF", "Galaxy PLA", "Glow PLA",
            "Glow TPU", "High Speed Glow PETG", "High Speed PETG",
            "Impact Abrasive Uv H2O Microbe Resistant ROSA TPU HardTech+ 83D", "LW AERO PLA", "Magic PLA",
            "Magic Silk PLA", "Matte ABS", "Matte PC CF", "Matte PETG CF", "Matte PLA CF", "Multicolour Silk PLA",
            "PA12 CF", "Pastel PLA", "PBT 15Gf HT UV Impact GF PC", "PC", "PCTG", "PCTG CF", "Pet G Galaxy Hs PETG",
            "Pet G Hs PETG", "Pet G Structure Hs PETG", "PETG", "PETG CF", "PET-G MDT",
            "PET-G Standard Neon Green Glow in the Dark", "PLA", "PLA CF", "PLA Starter Neon Green Glow in the Dark",
            "Plus ProSpeed Impact PLA", "PVA", "PVA 2", "Rainbow Silk PLA", "ReFill PLA", "ReFill Silk PLA",
            "Rosa Flex Glow TPU", "Rosa Flex TPU", "Rosa Tpu Automotive 15 Glass Fiber", "ROSA TPU HardTech+ 83D",
            "Silk PLA", "Speed Matt Matte PLA", "Starter PLA", "TPU", "Other",
        ],
        ["RS PRO"] = [
            "ABS", "Other",
        ],
        ["SainSmart"] = [
            "ABS", "ASA", "ASA CF", "Flexible 87A TPU", "Flexible 95A Gt 3 TPU", "Flexible 95A Matte TPU",
            "Flexible Tpu", "Glossy Gt 3 Silk High Speed PETG", "Glossy Gt 3 Silk High Speed PLA", "Glow PETG",
            "Gt 3 ASA", "Gt 3 High Speed TPU", "Gt 3 Matte PLA", "Gt 3 TPU", "High Flowability Flexible Gt 3 PLA",
            "High Speed PLA", "High Speed TPU", "Lite Gt 3 High Speed PLA", "Matte PLA", "Matte TPU",
            "Neon Cyberpunk Color TPU", "PA12 CF", "PA6", "PA6 CF", "Pastel 92A Flexible TPU", "PETG", "PETG CF", "PLA",
            "PVA", "Silk PETG", "Silk PLA", "Small Spool Flexible TPU", "Temperature Sensitive Flexible 95A TPU",
            "TPU Liquid Luster", "TPU Luminous Glow In The Dark", "TPU Mango Mojito", "Other",
        ],
        ["Sakata 3D"] = [
            "ABS", "ASA", "Go&Print PLA", "High Speed PLA", "HIPS", "HR-870 PLA", "Matte PLA", "PETG", "PETG CF", "PLA",
            "PLA 700", "PLA 850", "PLA Silk 850", "Sakata 3D FleX-920", "Silk PLA", "Wood PLA", "Other",
        ],
        ["Siddament"] = [
            "ABS V2", "ASA CF N3D", "ASA V2", "Matte PETG", "Matte PETG V2", "Matte PLA", "Matte PLA V2", "PCTG V2",
            "PETG", "PETG HF V2", "PETG V2", "PLA", "PLA CF", "PLA+ V2", "Silk PLA", "Silk PLA V2", "TPU 64D V2",
            "TPU 70D V2", "TPU 75D V2", "TPU 85A V2", "TPU 90A V2", "TPU 95A HF V2", "TPU 95A V2", "TPU 98A V2",
            "Translucent PETG", "Translucent PETG V2", "Translucent PLA V2", "Wood PLA", "Other",
        ],
        ["Siraya Tech"] = [
            "Fibreheart ABS HT HF", "Fibreheart ABS-CF Core", "Fibreheart ABS-GF", "Fibreheart ASA-GF",
            "Fibreheart PET-CF", "Fibreheart PETG-CF Pro", "Fibreheart PET-GF", "Fibreheart PPA", "Fibreheart PPA-CF",
            "Fibreheart PPA-CF Core", "Fibreheart TPU-GF", "Flex TPU 64D", "Flex TPU 85A", "Flex TPU Air 85A",
            "Rebound PEBA 85A", "Rebound PEBA 95A", "Rebound PEBA Air 95A", "Roamr TPU Air HR 80A",
            "Roamr TPU Air HR 85A", "Other",
        ],
        ["Slic3D"] = [
            "PETG Basic", "PLA Basic", "Other",
        ],
        ["SMART MATERIALS 3D"] = [
            "ABS", "ASA", "ASA GF", "Crystal PLA", "Glow PLA", "Glow TPU", "HIPS", "Matte PP CF", "Neon PLA", "PA6",
            "Pastel PLA", "PEEK", "PEI", "PET", "PETG", "PETG CF", "PLA", "PLA 3D850", "PLA 3D870", "PLA EP Easy Print",
            "PLA Iris", "PP", "PP GF", "PVA", "PVB", "PVDF", "Recycled PLA", "Silk PLA", "TPU", "TPU CF", "Wood PLA",
            "Other",
        ],
        ["SmartPrint"] = [
            "ABS", "ASA", "HS-PLA", "PA12-CF15", "PETG", "PETG Transparent", "PLA", "PLA Galaxy", "PLA Glow",
            "PLA Marble", "PLA Matte", "PLA Meta", "PLA Silk", "PLA Silk Dual", "PLA Silk Tri", "PLA Wood", "PLA+",
            "PLA-CF", "TPU", "Other",
        ],
        ["Snapmaker"] = [
            "ABS", "Basic PLA", "Breakaway Support for PLA", "Glow-in-the-dark PLA", "High Flow TPU95", "Matte PLA",
            "Nylon", "PETG", "PETG HF", "PETG Translucent", "PLA Full Spectrum", "PLA-CF", "PVA", "Silk Dual-Color PLA",
            "Silk PLA", "SnapSpeed PLA", "TPU", "TPU 90A", "TPU 95A HF", "Wood PLA", "Other",
        ],
        ["SOVB 3D"] = [
            "Fil ABS", "Fil PLA", "Glow ABS", "Other",
        ],
        ["Spectrum"] = [
            "ABS", "ABS FR V0", "ABS GP450", "ABS Kevlar", "ABS Medical", "ASA", "ASA 275", "ASA CF", "ASA Kevlar",
            "ASA-X CF10", "ASA-X GF10", "Crystal Silk PLA", "FlameGuard PLA", "FlameGuard Silk PLA", "Fr V0 PC",
            "Glitter Silk PLA", "Glow PETG", "Glow PLA", "High Speed PLA", "HIPS", "HIPS-X", "Huracan PLA",
            "Huracan Silk PLA", "LW-PLA UltraFoam", "Matte PLA", "Metal Silk PLA", "PA12 CF15", "PA6 CF15",
            "PA6 CS20 FR V0", "PA6 GK10", "PA6 Low Warp", "PA6 Low Warp CF15S", "PA6 Low Warp GF30", "PA6 Neat BK",
            "Pa6 Neat Nt", "Pastello PLA", "PC 275", "PCTG CF", "PCTG CF10", "PCTG GF", "PCTG GF10", "PCTG Premium",
            "PET CF15", "PET G Matt Matte PETG", "PETG", "PETG Carbon", "PETG CF", "PETG FR V0", "PET-G FR V0 PETG",
            "PETG FX120", "PETG Glitter", "PET-G Glitter PETG", "PETG Glow in the Dark", "PETG HT100", "PETG MATT",
            "PETG Premium", "PETG Premium High Speed", "PET-G Premium PETG", "PLA", "PLA AquaPrint", "PLA Carbon",
            "PLA CF", "PLA Crystal", "PLA Electrically Conductive", "PLA Glitter", "PLA Glow in the Dark",
            "PLA GreenyHT", "PLA GreenyPro", "PLA Magic SILK", "PLA MATT", "PLA Metal", "PLA Nature", "PLA Premium",
            "PLA Premium HighSpeed", "PLA SILK", "PLA SILK Rainbow", "PLA Thermoactive", "PLA Tough", "PLA WOOD", "PP",
            "PPS AM230", "PTFE", "R PETG", "R PLA", "SafeGuard PLA", "smart ABS", "Stone Age PLA", "ThermaTech PA",
            "TPU S-Flex 85A", "TPU S-Flex 90A", "TPU S-Flex 98A", "TPU S-Flex Carbon", "X Gf10 GF ASA", "Other",
        ],
        ["StrongHero3D"] = [
            "N2 N3 Multi Color", "Other",
        ],
        ["SUNLU"] = [
            "95A High Speed TPU", "ABS", "ABS-FR", "APLA", "ASA", "Fluorescent PLA", "Glow PETG", "Glow PLA",
            "High Speed ABS", "High Speed Matte PETG", "High Speed Matte PLA", "High Speed PETG", "High Speed PLA",
            "High Speed PLA Marble", "High Speed PLA+", "Luminous Glow In The Dark PETG", "Matte PETG CF", "PA12-CF",
            "PA6 Easy PA", "PA6-CF", "PA6-GF", "PC", "PC-ABS", "PCL", "PEEK", "PETG", "PETG 2.0", "PETG Carbon Fiber",
            "PETG Glow In The Dark Filament", "PLA", "PLA Carbon Fiber", "PLA CF", "PLA Classic", "PLA Galaxy",
            "PLA Glow In The Dark", "PLA Matte", "PLA Matte Dual-Color", "PLA Rainbow", "PLA Silk",
            "PLA Transparent Rainbow", "PLA Twinkling", "PLA Wood", "PLA+", "PLA+ 2.0", "PLA-Meta", "PP", "PVA", "PVB",
            "Real Wood Fiber PLA", "Silk 2.0", "Silk PLA+", "Silk PLA+ Dual-Color", "Silk PLA+ Four-Color",
            "Silk PLA+ Rainbow", "Silk PLA+ Tri-Color", "Temperature Color Change PLA", "TPU", "TPU Silk", "TPU90A",
            "TPU95A", "Transparent Clear PLA", "Upgrade PLA", "Other",
        ],
        ["TECBEARS"] = [
            "95A TPU", "Glow PETG", "Glow PLA", "PETG", "PLA", "Plus High Speed PLA", "Silk PLA", "Other",
        ],
        ["Tectonic 3D"] = [
            "Anasa Tpc", "Atar FST1 PPE", "Aura ABS", "Aura ASA", "Aura Co Polyester Cpe", "Aura PETG", "Aura PLA",
            "PA11 CF", "PA6 CF", "PC", "PEEK CF", "PEI", "PEKK", "PET CF", "PP CF", "PPE", "PPSU", "PVA", "TPI",
            "Vulcan 1010 PEI", "Vulcan 9085 PEI", "Vulcan A PEKK", "Vulcan Pi TPI", "Vulcan PPSU", "Vulcan SC PEKK",
            "Zephyr CF MC CF PA11", "Other",
        ],
        ["TEQStone"] = [
            "ABS", "ASA", "Glow PLA", "Marble PLA", "PETG", "PLA", "PLA CF", "Silk PLA", "TPU 95A", "Other",
        ],
        ["The Filament"] = [
            "ASA", "ASA CF", "HT-PLA", "PETG", "PETG CF", "PETG Lite", "PLA", "PLA CF", "PLA HS", "PLA Lite",
            "PLA Matte", "TPU-82A", "TPU-87A", "TPU-95A", "Other",
        ],
        ["TINMORRY"] = [
            "95A TPU", "ABS Pro", "ASA", "Frosted GF PETG", "Galaxy PETG", "Glow PETG", "Glow PLA", "Marble PETG",
            "Matte PET CF", "Matte PLA", "Matte PP CF", "Metallic PETG", "PA6 CF", "PC GF", "PET GF", "PETG", "PETG CF",
            "PLA", "PLA CF", "Rapid-Eco PETG", "Silk PLA", "TPU GF", "Other",
        ],
        ["UniTak3D"] = [
            "PLA Matte", "Other",
        ],
        ["Verbatim"] = [
            "ABS", "BVOH", "PETG", "PLA", "PP", "Tefabloc TPE", "Other",
        ],
        ["Voxel PLA"] = [
            "PETG+ (Pro)", "PETG+ High Speed (Pro)", "PLA", "PLA+ High Speed (Pro)", "Other",
        ],
        ["Voxelab"] = [
            "ASA-CF", "Other",
        ],
        ["Winkle"] = [
            "ABS", "ASA", "Glow PLA", "HD PLA", "High Speed PLA", "Matte PLA", "PETG", "PETG CF", "PLA", "PLA UL94 V0",
            "PP", "Silk PLA", "Other",
        ],
        ["XZN"] = [
            "Glow PLA", "Gradient PLA", "Marble PLA", "PETG", "PLA", "PLA CF", "Silk PLA", "TPU 95A", "Transparent PLA",
            "Other",
        ],
        ["YooPai"] = [
            "Matte PLA+", "SILK PLA", "Other",
        ],
        ["YXPOLYER"] = [
            "ABS", "ABS Flame-Retardant", "ASA", "Breakaway-80", "Flexible PLA", "PC-CF", "PETG-CF", "PLA+", "PPS",
            "Other",
        ],
        ["ZIRO 3D"] = [
            "Fluorescence PLA", "Glitter Diamond PLA", "Gradiant Matte PLA", "Gradient Color PLA Silk",
            "Gradient Twinkling PLA", "Other",
        ],
        ["Zyltech"] = [
            "ASA", "Glow PLA", "Matte ASA", "Matte PLA", "PETG", "PLA", "PLA CF", "Silk PLA",
            "Texas Twister Series Multi Color Matte PLA", "Texas Twister Series Multi Color PLA",
            "Texas Twister Series Multi Color Silk PLA", "TPU", "Other",
        ],
        ["Other"] = [
            "PLA", "PETG", "ABS", "ASA", "TPU", "PA6 / Nylon", "PA12", "PC", "PVA", "Support material", "Other",
        ],
    };

    // SLA / MSLA resin vendor snapshot. Product-line and color names are taken
    // from vendor product pages and resin catalog directories; they are offline
    // suggestions and can be overridden by typing any custom value.
    public static readonly string[] ResinBrands =
    [
        "3D Materials",
        "3D Prima",
        "3D Systems",
        "AmeraLabs",
        "Antinsky",
        "Anycubic",
        "ApplyLabWork",
        "Copymaster3D",
        "Cretbee",
        "Creality",
        "Deeplee",
        "Elegoo",
        "EPAX",
        "eSUN",
        "Flashforge",
        "FormFutura",
        "Formlabs",
        "GratKit",
        "Hatchbox",
        "Inslogic",
        "Jamg He",
        "Liqcreate",
        "LOCTITE",
        "MatterHackers",
        "Monoprice",
        "Monocure",
        "Nova3D",
        "Peopoly",
        "Phrozen",
        "Polymaker",
        "PrimaCreator",
        "Prusament",
        "QIDI",
        "Resione",
        "Siraya Tech",
        "Sunlu",
        "Voxelab",
        "Other"
    ];

    public static readonly Dictionary<string, string[]> ResinTypesByBrand = new(StringComparer.OrdinalIgnoreCase)
    {
        ["3D Materials"] = [
            "Standard", "ABS-Like", "Flexible", "High Detail", "Other",
        ],
        ["3D Prima"] = [
            "Standard", "ABS-Like", "Water-Washable", "Flexible", "Castable", "Other",
        ],
        ["3D Systems"] = [
            "Figure 4 Standard", "Figure 4 Tough", "Figure 4 Rigid", "Figure 4 Flexible", "Figure 4 Clear",
            "Figure 4 Jewelry", "Figure 4 Dental", "Figure 4 High Temp", "Other",
        ],
        ["AmeraLabs"] = [
            "AMD-101 Standard", "AMD-102 High Detail", "AMD-103 ABS-Like", "AMD-105 Water-Washable",
            "AMD-106 Flexible", "AMD-109 Castable", "AMD-115 Sculpt", "Other",
        ],
        ["Antinsky"] = [
            "Standard", "Water-Washable", "ABS-Like", "Tough", "Flexible", "8K High Detail", "Castable", "Other",
        ],
        ["Anycubic"] = [
            "Standard V2", "ABS-Like 2.0", "ABS-Like 3.0", "Water-Wash", "Water-Wash ABS-Like 3.0",
            "Tough 2.0", "High Speed 2.0", "Plant-Based", "High Detail", "Flexible", "Castable", "Basic",
            "UV Sensitive", "Other",
        ],
        ["ApplyLabWork"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "Castable", "Dental", "Other",
        ],
        ["Copymaster3D"] = [
            "Standard", "ABS-Like", "Water-Washable", "Flexible", "Castable", "High Detail", "Other",
        ],
        ["Cretbee"] = [
            "Standard", "ABS-Like", "Water-Washable", "High Detail", "Flexible", "Castable", "Other",
        ],
        ["Creality"] = [
            "Standard", "ABS-Like", "Elastic", "High-Temperature", "Water-Washable", "Standard Rigid",
            "Low Odor", "Other",
        ],
        ["Deeplee"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "High Detail", "Castable", "Other",
        ],
        ["Elegoo"] = [
            "Standard", "Water-Washable", "ABS-Like", "Plant-Based", "Tough", "8K", "ABS-Like V2",
            "ABS-Like V3", "Flexible", "Castable", "High Speed", "Other",
        ],
        ["EPAX"] = [
            "Standard", "ABS-Like", "Tough", "Water-Washable", "Flexible", "High Detail", "Castable", "Other",
        ],
        ["eSUN"] = [
            "eResin-PLA Pro", "W200 Water-Washable", "W300 Water-Washable", "S200 Standard", "S300 Standard",
            "A200 ABS-Like", "MA100", "HS100 High Speed", "Hard-Tough", "PM200", "PA100",
            "HT100 High Temperature", "Jewelry Casting", "eResin-Flex", "Elastomer", "Other",
        ],
        ["Flashforge"] = [
            "Standard", "ABS-Like", "Water-Washable", "High Detail", "Flexible", "Castable", "Other",
        ],
        ["FormFutura"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "Castable", "High Detail", "Other",
        ],
        ["Formlabs"] = [
            "Standard", "Tough 2000", "Tough 1500", "Durable", "Flexible 80A", "Flexible 50A", "Clear",
            "Gray", "Draft", "High Temp", "Castable Wax", "Dental Model", "Dental LT Clear",
            "Surgical Guide", "BioMed", "Ceramic", "Other",
        ],
        ["GratKit"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "High Detail", "Other",
        ],
        ["Hatchbox"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "Castable", "Other",
        ],
        ["Inslogic"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "High Detail", "Castable", "Other",
        ],
        ["Jamg He"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "High Detail", "Castable", "Other",
        ],
        ["Liqcreate"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "Clear", "Castable", "Dental", "Engineering",
            "High Temp", "Other",
        ],
        ["LOCTITE"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "High Detail", "Castable", "Other",
        ],
        ["MatterHackers"] = [
            "MH Build Standard", "MH Build ABS-Like", "MH Build Water-Washable", "MH Build Tough",
            "MH Build Flexible", "MH Build Castable", "Other",
        ],
        ["Monoprice"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "Other",
        ],
        ["Monocure"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "Castable", "High Detail", "Other",
        ],
        ["Nova3D"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "High Detail", "Other",
        ],
        ["Peopoly"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "Castable", "High Detail", "Other",
        ],
        ["Phrozen"] = [
            "Aqua 8K", "Aqua 4K", "Aqua Hyperfine", "Aqua Macaroon", "Aqua Clear Plus", "Aqua Mist Grey",
            "Aqua Oat White", "Aqua Xmas", "Aqua Neon", "Aqua TR250", "Sculpt", "Flex", "Cast", "RPG",
            "Wasabi", "BJD", "Standard", "Other",
        ],
        ["Polymaker"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "Water-Washable", "Castable", "High Detail", "Other",
        ],
        ["PrimaCreator"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "Water-Washable", "Castable", "Other",
        ],
        ["Prusament"] = [
            "Resin Model+", "Resin Tough", "Resin Flexible", "Resin Ceramic", "Resin Castable",
            "Resin Dental", "Other",
        ],
        ["QIDI"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "High Detail", "Other",
        ],
        ["Resione"] = [
            "Standard", "ABS-Like", "Tough", "Flexible", "Castable", "High Detail", "Other",
        ],
        ["Siraya Tech"] = [
            "Cast", "Fast ABS-Like", "Build", "Simple", "Simple V2", "Blu Tough", "Tenacious", "Sculpt",
            "Standard", "Flexible", "Other",
        ],
        ["Sunlu"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "High Detail", "Castable", "Other",
        ],
        ["Voxelab"] = [
            "Standard", "ABS-Like", "Water-Washable", "Tough", "Flexible", "Other",
        ],
        ["Other"] = [
            "Standard", "ABS-Like", "Water-Washable", "High Detail", "Tough", "Flexible", "Castable", "Other",
        ],
    };

    public static readonly Dictionary<string, string[]> ResinColorsByBrand = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Anycubic"] = [
            "Gray", "White", "Black", "Clear", "Clear Blue", "Clear Green", "Clear Red", "Translucent Blue",
            "Translucent Red", "Translucent Green", "Translucent Yellow", "Light Beige", "Beige", "Smoky Black",
            "Crimson Clay", "Mint Green", "Maroon", "HD Gray", "Other / custom",
        ],
        ["Elegoo"] = [
            "Gray", "Black", "White", "Clear", "Clear Blue", "Clear Green", "Clear Red", "Translucent",
            "Translucent Blue", "Translucent Green", "Translucent Red", "Translucent Yellow", "Beige",
            "Light Beige", "Maroon", "Mint Green", "Smoky Black", "Other / custom",
        ],
        ["eSUN"] = [
            "Black", "White", "Gray", "Clear", "Clear Blue", "Clear Green", "Clear Red", "Translucent",
            "Translucent Blue", "Beige", "Skin Tone", "Other / custom",
        ],
        ["Formlabs"] = [
            "Gray", "Black", "White", "Clear", "Amber", "Other / custom",
        ],
        ["Phrozen"] = [
            "Gray", "White", "Black", "Clear", "Clear Plus", "Mist Gray", "Oat White", "Aqua Blue",
            "Macaroon Pink", "Translucent", "Other / custom",
        ],
        ["Prusament"] = [
            "Ultra Violet", "Bright Yellow", "Bright Magenta", "Anthracite Gray", "Prusa Orange",
            "Rich Black", "Alabaster White", "Other / custom",
        ],
        ["Siraya Tech"] = [
            "Black", "Obsidian Black", "Nylon Black", "Lava Black", "Smoky Black", "Gray", "Sonic Gray",
            "Aqua Gray", "White", "Clear", "Purple", "True Blue", "Royal Blue", "Emerald Blue", "Blue",
            "Green", "Yellow", "Red", "Other / custom",
        ],
        ["Sunlu"] = [
            "Black", "White", "Gray", "Clear", "Translucent Blue", "Translucent Green", "Translucent Red",
            "Beige", "Skin Tone", "Other / custom",
        ],
    };
}
