# Filament, resin and nozzle reference notes

These notes document the offline suggestion lists in `ReferenceCatalog.cs` and
`CatalogData.cs`. The lists are entry aids, not a live price/stock feed or a
guarantee that every product is available in every region. Every brand, type,
color, printer brand, nozzle system, diameter and material field stays editable
so you can record an exact custom name.

Filament and nozzle research was checked **20 December 2026**; SLA/MSLA resin
research was checked **22 December 2026**.

## Filament brands and product lines

### Source baseline

- [Open Filament Database](https://openfilamentdatabase.org/) CSV exports:
  `https://api.openfilamentdatabase.org/csv/brands.csv` and
  `https://api.openfilamentdatabase.org/csv/filaments.csv`. The snapshot used for
  this catalog contained 192 brand rows and 2,314 filament rows (2,301 marked
  active), with 174 brands having active filament entries.
- Existing app brands were merged into that baseline so previously suggested
  names keep working. The result is 175 filament brands plus **Other** (176
  choices) and 2,493 brand-specific product-line entries in `CatalogData.cs`
  (including each brand's **Other** placeholder).
- Vendor stores and material tables were used to check the largest lines and
  selected brand-specific defaults, including Bambu Lab, eSUN, SUNLU, Polymaker,
  Prusament, Creality, Elegoo, Anycubic, QIDI Tech, Flashforge and Raise3D.

### Normalization and cleanup

- Brand aliases were canonicalized: `3D Fuel` -> `3D-Fuel`, `3DXTech` ->
  `3DXTECH`, `Atomic Filament` -> `Atomic`, `ELEGOO` -> `Elegoo`,
  `eSUN 3D` -> `eSUN`, and `FLASHFORGE` -> `Flashforge`.
- Names are trimmed, internal whitespace is collapsed, trademark symbols are
  removed, and curly quotes/dashes are normalized to plain ASCII punctuation.
  Product lines are deduplicated case-insensitively and sorted, with **Other**
  kept last in every brand list.
- Open Filament Database's `PLA-Basic` spelling for eSUN was normalized to
  **PLA Basic**, matching the vendor's current product name. Existing eSUN
  lines such as **PLA+**, **PLA+ HS**, **PLA Matte**, **PLA Silk**, **PETG**,
  **ABS+**, **TPU 95A** and **PVA** are retained.
- Malformed or color-only entries found in the raw baseline were cleaned up.
  For example, truncated parentheses were closed, Cookiecad color suffixes were
  removed from product names, color-only rows under 3DE, Hobby Lobby and
  iBOSS 3D were replaced with their usable product lines, and JAYO's
  `Jayo ABS Red` / `Jayo PLA Wood Filaments` rows became **ABS** and
  **PLA Wood**. NOVTAU's **TPU 72D**, **TPU 75D** and other Shore grades are
  kept because they are actual vendor material grades.
- Brand, product-line, color, printer-brand, nozzle-system, diameter and
  material suggestion fields use editable dark combo boxes: pick a listed
  value or type an exact custom name. Changing a known brand rebuilds its
  dependent suggestions while preserving a matching current value.
- Any brand name can still be typed into the brand field. Dependent suggestion
  lists rebuild when the entered brand is a known catalog brand or **Other**;
  an unlisted custom brand is accepted as free text and the product-line and
  color fields remain freely editable.

### Important brand behavior

- **Bambu Lab** uses the vendor's named lines rather than a generic PLA+ entry:
  PLA Basic, PLA Basic Gradient, PLA Matte, PLA Lite, PLA Pure, PLA Tough+,
  PLA Silk+, PLA Silk Dual Color, PLA Silk Multi-Color, PLA Metal, PLA Sparkle,
  PLA Galaxy, PLA Wood, PLA Marble, PLA Translucent, PLA Glow, PLA Aero, PLA-CF,
  PETG Basic, PETG HF, PETG Matte, PETG Translucent, PETG-CF, ABS, ABS-GF, ASA,
  ASA Aero, ASA-CF, Matte ASA CF, PC, PC FR, PET-CF, PA6-CF, PA6-GF, PA12-CF,
  PAHT-CF, PPA-CF, PPS-CF, TPU 85A/90A/95A HF, TPU for AMS, PVA and support
  materials. Its published color palette starts with Jade White and includes
  named shades such as Bambu Green, Pumpkin Orange and Cobalt Blue.
- **eSUN** defaults to **PLA Basic** for new entries and also offers PLA+,
  PLA+ HS, PLA HS, PLA Matte, PLA Silk variants, PLA Wood, PLA-CF, PETG Basic,
  PETG HS, ABS+, ASA+, PA6, PAHT-CF, TPU and PVA. Its color list includes the
  published eSUN shade names such as Fire Engine Red, Almond Yellow and
  Matcha Green.
- **SUNLU**, **Polymaker**, **Prusament**, **Creality**, **Elegoo**,
  **Anycubic**, **Overture**, **Hatchbox**, **Fiberlogy**, **FormFutura**,
  **Spectrum**, **3DXTECH**, **Raise3D** and the other catalog brands each have
  their own product-line suggestions. Brands without a dedicated color list use
  the common-color starter palette.
- The general fallback list covers modern FDM families: PLA and its variants,
  PETG/PET/PCTG, ABS/ASA, PC blends, PP, TPU/TPE/TPC/PEBA, PA6/PA11/PA12 and
  carbon/glass-filled nylons, PPS/PPSU/PES, PEEK/PEKK/PEI, PVDF, PVA/BVOH,
  HIPS/PVB/CPE, support materials and other composites.

## SLA / MSLA resin brands, types and colors

### How the resin suggestions are organized

- `ReferenceCatalog.ResinBrands` contains **38 choices**: 37 named resin makers
  plus **Other**. A new resin entry defaults to **Other** / **Standard** / **Gray**
  until a brand is chosen.
- Each named brand has its own product-line list in
  `CatalogData.ResinTypesByBrand`: **323 total entries**, of which 38 are the
  **Other** placeholder and **285 are brand-specific resin type or product-line
  choices**. In total **108 distinct resin type names** appear across the brand
  lists.
- A brand not present in the table falls back to
  `ReferenceCatalog.ResinTypes`, a general **30-item** list covering Standard,
  ABS-Like, Water-Washable, High Speed, 8K/4K, High Detail, Tough, Flexible,
  Castable, Jewelry Casting, Dental, Ceramic, Plant-Based, Low Odor, Sculpt,
  Clear/Translucent, Engineering, Rigid, High Temperature, ESD, Bio-Compatible,
  Gaming/Miniature and Other. The **Other** brand uses the same short starter
  list as its brand-specific set.
- `CatalogData.ResinColorsByBrand` has dedicated color palettes for **8 brands**
  (Anycubic, Elegoo, eSUN, Formlabs, Phrozen, Prusament, Siraya Tech and SUNLU)
  with **103 entries** (95 real color names plus one **Other / custom**
  placeholder per brand). Every other brand uses a shared **41-color** palette
  (Black, White, Gray and Light/Dark Gray, Smoky Black, Clear and Clear
  Blue/Green/Red, Translucent shades, primary and pastel colors, metallic tones,
  Beige/Skin Tone and **Other / custom**).
- Brand, resin type and color use editable dark combo boxes. Choosing or typing
  a known brand rebuilds the type and color suggestions for that brand while
  keeping a matching current value; unknown custom brands are accepted as free
  text. Suggested defaults include **Anycubic → Standard V2**, **Phrozen → Aqua
  8K** and **Prusament → Resin Model+**; other brands default to **Standard**
  when available.
- Colors are spelled **Gray** in the catalog (matching most vendor pages), and
  entries also accept any typed custom color.

### Brand coverage and representative product lines

| Resin brand | Product lines represented in the catalog |
| --- | --- |
| **3D Materials** | Standard, ABS-Like, Flexible, High Detail |
| **3D Prima** | Standard, ABS-Like, Water-Washable, Flexible, Castable |
| **3D Systems** | Figure 4 Standard, Tough, Rigid, Flexible, Clear, Jewelry, Dental, High Temp |
| **AmeraLabs** | AMD-101 Standard, AMD-102 High Detail, AMD-103 ABS-Like, AMD-105 Water-Washable, AMD-106 Flexible, AMD-109 Castable, AMD-115 Sculpt |
| **Antinsky** | Standard, Water-Washable, ABS-Like, Tough, Flexible, 8K High Detail, Castable |
| **Anycubic** | Standard V2, ABS-Like 2.0/3.0, Water-Wash, Water-Wash ABS-Like 3.0, Tough 2.0, High Speed 2.0, Plant-Based, High Detail, Flexible, Castable, Basic, UV Sensitive |
| **ApplyLabWork** | Standard, ABS-Like, Tough, Flexible, Castable, Dental |
| **Copymaster3D** | Standard, ABS-Like, Water-Washable, Flexible, Castable, High Detail |
| **Cretbee** | Standard, ABS-Like, Water-Washable, High Detail, Flexible, Castable |
| **Creality** | Standard, ABS-Like, Elastic, High-Temperature, Water-Washable, Standard Rigid, Low Odor |
| **Deeplee** | Standard, ABS-Like, Water-Washable, Tough, Flexible, High Detail, Castable |
| **Elegoo** | Standard, Water-Washable, ABS-Like, Plant-Based, Tough, 8K, ABS-Like V2/V3, Flexible, Castable, High Speed |
| **EPAX** | Standard, ABS-Like, Tough, Water-Washable, Flexible, High Detail, Castable |
| **eSUN** | eResin-PLA Pro, W200/W300 Water-Washable, S200/S300 Standard, A200 ABS-Like, MA100, HS100 High Speed, Hard-Tough, PM200, PA100, HT100 High Temperature, Jewelry Casting, eResin-Flex, Elastomer |
| **Flashforge** | Standard, ABS-Like, Water-Washable, High Detail, Flexible, Castable |
| **FormFutura** | Standard, ABS-Like, Water-Washable, Tough, Flexible, Castable, High Detail |
| **Formlabs** | Standard, Tough 2000/1500, Durable, Flexible 80A/50A, Clear, Gray, Draft, High Temp, Castable Wax, Dental Model, Dental LT Clear, Surgical Guide, BioMed, Ceramic |
| **GratKit** | Standard, ABS-Like, Water-Washable, Tough, Flexible, High Detail |
| **Hatchbox** | Standard, ABS-Like, Water-Washable, Tough, Flexible, Castable |
| **Inslogic** | Standard, ABS-Like, Water-Washable, Tough, Flexible, High Detail, Castable |
| **Jamg He** | Standard, ABS-Like, Water-Washable, Tough, Flexible, High Detail, Castable |
| **Liqcreate** | Standard, ABS-Like, Tough, Flexible, Clear, Castable, Dental, Engineering, High Temp |
| **LOCTITE** | Standard, ABS-Like, Tough, Flexible, High Detail, Castable |
| **MatterHackers** | MH Build Standard, ABS-Like, Water-Washable, Tough, Flexible, Castable |
| **Monoprice** | Standard, ABS-Like, Water-Washable, Tough, Flexible |
| **Monocure** | Standard, ABS-Like, Tough, Flexible, Castable, High Detail |
| **Nova3D** | Standard, ABS-Like, Water-Washable, Tough, Flexible, High Detail |
| **Peopoly** | Standard, ABS-Like, Tough, Flexible, Castable, High Detail |
| **Phrozen** | Aqua 8K, Aqua 4K, Aqua Hyperfine, Aqua Macaroon, Aqua Clear Plus, Aqua Mist Grey, Aqua Oat White, Aqua Xmas, Aqua Neon, Aqua TR250, Sculpt, Flex, Cast, RPG, Wasabi, BJD, Standard |
| **Polymaker** | Standard, ABS-Like, Tough, Flexible, Water-Washable, Castable, High Detail |
| **PrimaCreator** | Standard, ABS-Like, Tough, Flexible, Water-Washable, Castable |
| **Prusament** | Resin Model+, Resin Tough, Resin Flexible, Resin Ceramic, Resin Castable, Resin Dental |
| **QIDI** | Standard, ABS-Like, Water-Washable, Tough, Flexible, High Detail |
| **Resione** | Standard, ABS-Like, Tough, Flexible, Castable, High Detail |
| **Siraya Tech** | Cast, Fast ABS-Like, Build, Simple, Simple V2, Blu Tough, Tenacious, Sculpt, Standard, Flexible |
| **Sunlu** | Standard, ABS-Like, Water-Washable, Tough, Flexible, High Detail, Castable |
| **Voxelab** | Standard, ABS-Like, Water-Washable, Tough, Flexible |

### Resin type families in the catalog

The general list and brand tables cover the common SLA/MSLA material families:

- **General-purpose / detail:** Standard, High Detail, 8K, 4K, High Speed, Low
  Odor, Low Shrinkage, Plant-Based, Basic, UV Sensitive.
- **Toughness / engineering:** ABS-Like, Tough, Rigid, Engineering, High
  Temperature, ESD, Bio-Compatible, Gaming, Miniature, Sculpt.
- **Cleaning / processing:** Water-Washable, Water-Wash ABS-Like, eSUN
  Water-Washable and Standard lines.
- **Specialty:** Flexible / Elastic, Castable and Jewelry / Cast / Wax casting
  lines, Dental / Dental Model / Surgical Guide, Ceramic, Clear, Translucent,
  and vendor-named lines (Formlabs Figure 4 and Form series, AmeraLabs AMD
  series, Phrozen Aqua/Sculpt/RPG/Wasabi/BJD, Siraya Tech Blu/Tenacious/Simple,
  eSUN eResin/W/S/A/MA/HS/PM/PA/HT series, Prusament Resin series).

### Colors and notes

- **Anycubic & Elegoo** share a broad LCD-resin palette: Gray, White, Black,
  Clear, Clear Blue/Green/Red, Translucent shades (including Blue/Green/Red/Yellow
  for Anycubic), Beige/Light Beige, Smoky Black, Mint Green and Maroon; Anycubic
  adds Crimson Clay, HD Gray and Translucent Blue, while Elegoo adds
  Translucent.
- **eSUN & SUNLU** list Black, White, Gray, Clear, Clear or Translucent
  Blue/Green/Red, Beige and Skin Tone; eSUN also includes Translucent.
- **Formlabs** lists Gray, Black, White, Clear and Amber (plus typed custom
  colors for specialty resins).
- **Phrozen** lists Gray, White, Black, Clear, Clear Plus, Mist Gray, Oat White,
  Aqua Blue, Macaroon Pink and Translucent.
- **Prusament** lists its signature resin colors: Ultra Violet, Bright Yellow,
  Bright Magenta, Anthracite Gray, Prusa Orange, Rich Black and Alabaster White.
- **Siraya Tech** lists a wide Blu/Fast/Tenacious palette including Black,
  Obsidian Black, Nylon Black, Lava Black, Smoky Black, Gray, Sonic Gray, Aqua
  Gray, White, Clear, Purple, True Blue, Royal Blue, Emerald Blue, Blue, Green,
  Yellow and Red.
- Colors are generic suggestions; always check the vendor page for the exact
  resin line and bottle size before ordering, because some colors are only
  offered in specific product lines or regions.

## Printer brands and nozzle/hotend systems

### How the nozzle suggestions are organized

`ReferenceCatalog.PrinterBrands` contains the common FDM printer brands plus
**Other**. Each known printer brand has a model-specific `NozzleSystems` list.
When a printer brand is selected in the Add/Edit nozzle or shopping-item dialog,
the **Nozzle system** dropdown is rebuilt for that brand while preserving a
matching current value. Typing a custom printer brand leaves the field free
text. Diameter choices run from 0.15 mm to 1.4 mm and materials include brass,
plated copper, copper alloy/bimetal, stainless steel, hardened steel, tungsten
carbide, ruby/abrasive tip, diamond tip, ceramic and Other.

The catalog also exposes aftermarket nozzle/hotend product lines where they map
to a compatible hotend family. These are suggestions grouped by interface, not
claims that every accessory fits every printer revision.

### Brand and model coverage

| Printer brand | Model families and nozzle/hotend systems in the catalog |
| --- | --- |
| **Bambu Lab** | A1 / A1 mini / A2L (A-Series hotend, 0.2/0.4/0.6/0.8 mm); X1 / X1C / X1E / P1P / P1S (X1/P1 hotend, 0.2/0.4/0.6/0.8 mm); H2D / H2D Pro / H2S / H2C left / P2S / X2D (H2/P2/X2 hotend); H2C Vortek induction right hotend; H3C / P3C in 1.75 mm and 2.85 mm versions. Aftermarket: BIQU Panda Revo for X1/P1 (uses E3D Revo nozzles), E3D High Flow ObXidian for X1/P1 and for A1/A1 mini/A2L. |
| **Creality** | MK8 (Ender-3 / Ender-5 / CR-10 families); Ender-5 Max long MK8; Ender-7 / Ender-5 S1 high-speed MK8; K1 / K1 Max / CR-M4 / CR-10 SE K1 kit; Unicorn (K1C, K1 SE, newer K1/K1 Max, Ender-3 V3 / V3 Plus / V3 KE / V3 SE); K2 / K2 Pro / K2 SE / Hi Unicorn; K2 Plus Unicorn; K3 KliTek four-nozzle system. Aftermarket: E3D High Flow Unicorn and ObXidian High Flow Unicorn. |
| **Prusa** | E3D V6 for MK3S+ / MK3S / MK2.5 / Mini+; Nextruder for MK4 / MK4S / MK3.9 / MK3.9S / XL / CORE One / CORE One L; Nextruder with V6 adapter. Aftermarket: Bondtech CHT for Nextruder and E3D Nextruder brass/hardened/ObXidian. |
| **Anycubic** | Kobra 2 Series (Kobra 2 / Neo / Pro / Plus / Max); Kobra 3 / Kobra 3 V2; Kobra 3 Max; Kobra 3 Max V2; Kobra S1 / Kobra S1 Max; Kobra 4 / Kobra X; Vyper / Kobra Max V6-style; i3 Mega / Chiron MK8-style. Official sizes vary by model (common 0.4 mm brass; selected models 0.25 mm brass or 0.4/0.6/0.8 mm hardened steel). |
| **Elegoo** | Neptune 3 / 3 Pro / 3 Plus / 3 Max; Neptune 4 / 4 Pro Type-C hotend; Neptune 4 Plus / 4 Max (ribbon-cable and Type-C variants); Centauri Carbon / Centauri series; OrangeStorm Giga (multi-size nozzle kit 0.4-1.0 mm). |
| **Flashforge** | Adventurer 3 / 4 / 4 Lite; Adventurer 5M / 5M Pro / AD5X (hardened steel 0.25/0.4/0.6/0.8 mm); Creator 5 / Creator 5 Pro; Creator 4 / Creator 4 Pro; Guider 3 Ultra; Guider 2S / Creator 3. |
| **QIDI** | Q1 Pro / X-Max 3 / X-Plus 3 / X-Smart 3 (19 mm family, 0.2/0.4/0.6/0.8 mm); Plus4; Max4; Q2 / Plus5 / Q2C bimetal and tungsten-carbide family; older X-Max / X-Plus / X-Smart / i-Mate. Keep Plus4/Max4 and Q2/Plus5 families distinct when ordering. |
| **Raise3D** | V3 hardened nozzle for Pro3 / Pro3 Plus / Pro2 / Pro2 Plus / E2 / E2CF / E3; V3H for Pro3 HS / Pro3 Plus HS. |
| **Sovol** | SV06 / SV06 ACE MK8; SV06 Plus / SV07 / SV07 Plus high-flow/Volcano-compatible family; SV08 / SV08 MAX / T300 SV08 hotend kit; SV01 / SV03 / SV04 / SV05 MK8. |
| **Artillery** | Volcano hotend for Sidewinder X1 / X2 / X3 / X4 and Genius / Genius Pro. |
| **Snapmaker** | 2.0 / Artisan / A250 / A350 hotend; J1 / J1s hotend; U1 hotend (0.4 mm stainless standard, hardened options). |
| **Peopoly** | Magneto X / Lancer melt zone system, compatible with E3D V6/Volcano-style M6 nozzles; copper and hardened steel options. |
| **Mingda** | Magician X / X2 / Max / Pro and Rock 3 V6-style hotend family. |
| **MakerGear** | V4 hotend for M2 / M3 / M3-SE / M3-ID uses MakerGear's proprietary female-thread V4 nozzle (not a standard V6/MK8 nozzle); 0.25/0.35/0.5/0.75 mm options. |
| **BCN3D** | Epsilon Hotend Family by E3D (Epsilon / Epsilon 2 / W27 / W50); older Sigma / Sigmax E3D V6-style family. |
| **Voron / custom** | MK8, MK10, E3D V6, Volcano, E3D Revo, Phaetus Dragon/Rapido and Mellow NF-Crazy/NF-Pro suggestions for custom builds. |
| **Other printer brands** | BIQU / BigTreeTech (B1/Hurakan MK8, H2/H2O hotend); Geeetech MK8 and Thunder/Mizar Volcano-style; Kingroon MK8; FLSUN V6 and T1/S1 Volcano-style; Tronxy MK8; Two Trees MK8; Longer MK8; Wanhao MK10; Monoprice Maker Select MP10 MK10 and Voxel/MP Voxel; Voxelab Aquila MK8; AnkerMake M5/M5C hotend; LulzBot E3D V6/Titan Aero; UltiMaker, MakerBot, Zortrax and Dremel model-specific hotends; RatRig and VzBot V6/Volcano/Revo custom families. |

### Aftermarket nozzle and hotend vendors

| Vendor | Product lines and compatibility groups represented |
| --- | --- |
| **E3D** | V6, Volcano, SuperVolcano, Revo Six, Revo Micro, Revo CR, Revo Prusa MK3, Revo Prusa MK4/XL, Revo Voron, Revo High Flow, Nozzle X, ObXidian, High Flow Unicorn and ObXidian High Flow Unicorn for Creality, High Flow ObXidian for Bambu X1/P1 and A1/A1 mini/A2L, Nextruder brass/hardened/ObXidian. |
| **Bondtech** | CHT high-flow nozzles for MK8, V6, Volcano, Revo and Prusa Nextruder, plus Nextruder-compatible options. |
| **Micro Swiss** | MK8, V6 and Volcano replacement nozzles. |
| **Phaetus** | Dragon / Dragonfly and Rapido (V6/UHF) families; Rapido 2 UHF in the Volcano group. |
| **Mellow** | NF-Crazy / NF-Pro (V6/Volcano) and NF-Crazy Volcano options. |
| **Trianglelab** | MK8, V6, CHC/TCHC (V6) and Volcano families. |
| **Slice Engineering** | Mosquito / Magnum V6-compatible hotend/nozzle options. |
| **Olsson Ruby** | Ruby-tip abrasive-resistant nozzles for V6 and Volcano interfaces. |
| **DiamondBack** | Diamond-tip abrasive-resistant nozzles for V6 and Volcano interfaces. |
| **BIQU** | Panda Revo for Bambu Lab X1/P1 (uses E3D Revo nozzles); also listed as a printer brand for BIQU B1/Hurakan and H2/H2O. |

### Practical compatibility rules

- A printer brand is not a nozzle interface. The exact printer model, hotend
  revision and installed assembly determine fit. A Bambu A1 nozzle does not fit
  an X1/P1; a QIDI Plus4 nozzle is not the same part as a Q2/Plus5 nozzle; a
  MakerGear V4 nozzle is not an E3D V6; a Prusa Nextruder printer needs either a
  Nextruder nozzle or the V6 adapter.
- MK8, V6 and Volcano nozzles all commonly use M6 x 1.0 threads, but differ in
  overall/thread length and heater-block fit. Do not mix them without confirming
  the hotend block and melt zone.
- Brass is the general-purpose default. Hardened steel, tungsten carbide,
  ruby/diamond tips or other wear-resistant materials are recommended for
  carbon-fiber, glass-fiber, metal, wood, glow and other abrasive filaments.
- 0.4 mm is the most common everyday orifice. Smaller openings give finer detail
  but clog more easily; larger openings increase flow and are more tolerant of
  filled materials. Available sizes depend on the exact hotend family.
- Many newer printer brands use proprietary quick-swap hotends or nozzle kits.
  Check the vendor wiki/parts listing for your exact model and revision before
  buying or recording a part. Aftermarket options may require a replacement
  hotend or adapter rather than only a nozzle.

## Sources checked

- Open Filament Database, [site](https://openfilamentdatabase.org/) and [CSV API](https://api.openfilamentdatabase.org/csv/filaments.csv)
- Bambu Lab Wiki, [Introduction to Bambu Nozzles](https://wiki.bambulab.com/en/filament-acc/acc/nozzles)
- Bambu Lab, [Filament guide](https://bambulab.com/en/filament/guide), [PLA product lines](https://bambulab.com/en/filament/pla-list) and [PLA Basic](https://us.store.bambulab.com/products/pla-basic-filament)
- eSUN, [PLA+ product page](https://www.esun3d.com/pla-pro-product) and [catalog index](https://esun3d.com/llms.txt)
- SUNLU, [PLA+ product and color list](https://www.sunlu.com/products/pla-plus-filament)
- Prusa Knowledge Base, [Filament Material Guide](https://help.prusa3d.com/filament-material-guide), [Different nozzle types](https://help.prusa3d.com/article/different-nozzle-types_2193), [Nextruder nozzle types](https://help.prusa3d.com/article/prusa-nozzle-types-for-nextruder-printers_928993) and [Nextruder V6 nozzle adapter](https://help.prusa3d.com/article/installing-or-changing-the-nextruder-v6-nozzle-adapter_823792)
- Prusa, [Nozzles category](https://www.prusa3d.com/category/nozzles/)
- E3D, [V6 nozzles](https://e3d-online.com/collections/e3d-v6-nozzles), [MK8 compatibility list](https://e3d-online.zendesk.com/hc/en-us/articles/6001996167197-MK8-Nozzle-compatibility-list) and [Prusa V6 adapter](https://e3d-online.com/products/v6-adaptor-prusa-mk4-xl)
- Creality, [Unicorn Quick-Swap Nozzle Kit for K1C / Ender-3 V3](https://store.creality.com/products/unicorn-quick-swap-nozzle-kit-for-k1c-ender-3-v3), [Unicorn K2 Plus kit](https://store.creality.com/products/unicorn-k2-plus-quick-swap-nozzle-kit), [K3 FAQ](https://wiki.creality.com/en/k3-flagship-series/k3/faq) and [nozzle guide](https://www.creality.com/blog/3d-printer-nozzle-guide-types-sizes)
- Elegoo, [nozzle kits and accessories](https://us.elegoo.com/products/hardened-steel-nozzle-kit-for-neptune-4-4-pro), [Neptune 4 series accessories](https://www.elegoo.com/collections/neptune-4-series-accessories) and [OrangeStorm Giga nozzle kit](https://us.elegoo.com/products/nozzle-kit-for-orangestorm-giga)
- Anycubic and reseller nozzle compatibility listings for Kobra 2, Kobra 3, Kobra 3 Max, Kobra S1 Max, Kobra 4/X and Kobra 3 Max V2 (researched via current store/search listings)
- Flashforge reseller and parts listings for Adventurer 5M/5M Pro/AD5X, Creator 5 and Guider 3 Ultra nozzle assemblies
- QIDI and reseller listings for Q1 Pro / X-Max 3 / X-Plus 3 / X-Smart 3, Plus4, Max4, Q2 / Plus5 / Q2C nozzles
- Raise3D and reseller listings for V3 and V3H hardened nozzles
- Sovol listings for SV06 / SV06 ACE / SV06 Plus / SV07 / SV07 Plus / SV08 / SV08 MAX / T300 nozzles
- Artillery reseller listings for Sidewinder / Genius Volcano nozzles
- Snapmaker, [Hot End for Snapmaker U1](https://us.snapmaker.com/products/hot-end-for-snapmaker-u1), [Hot Ends for J1/J1s](https://us.snapmaker.com/products/hot-end-for-snapmaker-j1-3d-printing-module) and [U1 hot end replacement guide](https://wiki.snapmaker.com/en/snapmaker_u1/troubleshooting/hot_end_replacement_guide)
- Peopoly, [Magneto X](https://peopoly.net/products/magneto-x), [Magneto X FAQ](https://wiki.peopoly.net/en/magneto/magneto-x/magneto-x-faq) and [Lancer melt zones](https://peopoly.net/products/magneto-x-lancer-melt-zone)
- MakerGear, [M3 product page](https://www.makergear.com/products/m3), [V4 hot end assembly](https://partsbuilt.com/v4-hot-end-050mm-brass-nozzle-makergear) and [V4 hot end removal guide](https://makergear.zendesk.com/hc/en-us/articles/115005730183-V4-Hot-End-Removal-and-Installation-)
- BCN3D, [Epsilon maintenance knowledge base](https://support.bcn3d.com/knowledge/epsilon-series/maintenance) and E3D/Bcn3D hotend family listings
- BIQU / BigTreeTech, [Panda Revo X1 hotend wiki](https://neo.bttwiki.com/en/docs/panda-series/hotend/panda-revo/panda-revo-x1/) and product listings for Panda Revo and E3D High Flow ObXidian for Bambu Lab
- 3D-Fuel [brand catalog](https://filamentmap.com/companies/3d-fuel), [FilamentMap brand directory](https://filamentselect.com/brands) and related vendor catalogs
- Elegoo, [official resin collection](https://www.elegoo.com/collections/all/resin) (Standard, Water-Washable, ABS-Like and 8K ABS-Like V3.0, Plant-Based lines and colors)
- Anycubic, [product comparison](https://ca.anycubic.com/pages/3d-printer-compare) and [official resin store collection](https://store.anycubic.com/collections/lootstudios) (Standard, ABS-Like, Water-Wash, Tough, High Speed, Plant-Based, BJD and 14K/DLP lines)
- Phrozen, [Aqua 4K resin](https://us.phrozen3d.com/products/aqua-4k-resin) and resin catalog listings for Aqua 8K/Hyperfine/Macaroon/Clear Plus/Mist Grey/Oat White, Sculpt, Flex, Cast, RPG, Wasabi and BJD
- Siraya Tech, [ABS-Like resin](https://siraya.tech/products/fast-abs-like) and [ABS-Like collection](https://siraya.tech/collections/abs-like-resin) (Fast, Blu, Tenacious, Build, Simple, Sculpt, Cast lines and colors)
- eSUN, [3D resin product introduction PDF](https://www.esun3d.com/uploads/eSUN-3D-Resin-Products-Introduction3.5.pdf) (eResin-PLA Pro, W200/W300, S200/S300, A200, MA100, HS100, Hard-Tough, PM200, PA100, HT100, Jewelry Casting, eResin-Flex, Elastomer)
- SUNLU, [ABS-Like resin](https://www.sunlu.com/products/abs-like-resin) and resin color/specification listings
- Creality, [What types of resin are there for 3D printing?](https://store.creality.com/blogs/all/types-of-resin-for-3d-printing) (Standard Rigid, ABS-Like, Elastic, High-Temperature, Water-Washable)
- Prusament, [Resin Model](https://prusament.com/resin-material/prusament-resin-model) and Resin Tough/Flexible/Ceramic/Castable/Dental product lines
- Formlabs, [materials catalog](https://formlabs.com/materials/) and [Flexible 80A resin](https://formlabs.com/uk/store/materials/flexible-80a-resin) (Standard, Tough, Durable, Flexible, Clear, Gray, Draft, High Temp, Castable Wax, Dental, BioMed and Figure-series lines)
- 3D Systems, [Figure 4 materials portfolio PDF](https://cn.3dsystems.com/sites/default/files/2020-02/3d-systems-figure-4-materials-portfolio-usen-2019-10-18-web.pdf)
- Liqcreate, [resin product/matching database](https://mrresin.es/de/pages/3d-resin-datenbank) and [3DJake resin catalog](https://www.3djake.de/resin/3d-drucker-uv-lcd-resins) for Liqcreate and other resin product families
- AmeraLabs, [How to Choose the Right 3D Printing Resin](https://ameralabs.com/blog/sla-3d-resin-printing-material-choosing-guide) (AMD-101 through AMD-115 line)
- Vendor store and resin catalog listings for 3D Materials, 3D Prima, Antinsky, ApplyLabWork, Copymaster3D, Cretbee, Deeplee, EPAX, Flashforge, FormFutura, GratKit, Hatchbox, Inslogic, Jamg He, LOCTITE, MatterHackers, Monoprice, Monocure, Nova3D, Peopoly, Polymaker, PrimaCreator, QIDI, Resione and Voxelab

**Caveat:** several vendor wikis could not be fetched directly during research,
so current store/parts listings and search snippets were used for some model
revisions. Vendor kits and regional names change; verify the exact hotend or
nozzle part against the printer serial/revision and the current vendor page
before ordering or relying on a compatibility entry.
