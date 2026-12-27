# Heroes Data Parser
[![Build](https://github.com/HeroesToolChest/HeroesDataParser/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/HeroesToolChest/HeroesDataParser/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/release/HeroesToolChest/HeroesDataParser.svg)](https://github.com/HeroesToolChest/HeroesDataParser/releases/latest)
[![NuGet](https://img.shields.io/nuget/v/HeroesDataParser.svg)](https://www.nuget.org/packages/HeroesDataParser/)

Heroes Data Parser (HDP) is a .NET command line tool that extracts the game data of Heroes of the Storm, such as heroes, talents, skins, and maps, into JSON files. It can also extract the images and the text in every language of the game. The data can come from an installed game, a direct download from Blizzard, or already extracted files.

Extracts the following:
 - Announcer Packs (includes images)
 - Banners
 - Boosts
 - Bundles (includes images)
 - Emoticons (includes images)
 - Emoticon Packs
 - Heroes (includes images)
 - Loot Chests
 - Match Awards (includes images)
 - Mounts
 - Portrait Packs
 - Reward License IDs
 - Reward Portraits (images involve manual extraction, read [wiki](https://github.com/HeroesToolChest/HeroesDataParser/wiki/Reward-Portrait-Extraction))
 - Skins
 - Sprays (includes images)
 - Type Description data (includes images)
 - Units (includes images)  
 - Veterancy data
 - Voice Lines (includes images)
 - Ability Links
 - Maps (includes images)

See the [wiki](https://github.com/HeroesToolChest/HeroesDataParser/wiki) for what is in each of the created files, and for how to use the data, such as parsing the gamestrings and working out values at any hero level.

### Other Helpful Repositories
- [Heroes Data](https://github.com/HeroesToolChest/heroes-data2) contains the data and gamestrings JSON files extracted with HDP for each game version, along with their JSON schema files
- [Heroes Images](https://github.com/HeroesToolChest/heroes-images) contains the image files extracted with HDP
- [Heroes Element](https://github.com/HeroesToolChest/Heroes.Element) is a .NET library to read the JSON files from HDP, with support for multiple locales
- [Heroes Locale Text](https://github.com/HeroesToolChest/Heroes.LocaleText) is a .NET library that turns the gamestrings into readable text, as plain text or with the color and style tags kept
- [Heroes Storm Data](https://github.com/HeroesToolChest/Heroes.StormData) is a .NET library that loads the game data from a local installation, online, or extracted files, and is what HDP uses to read it

## Installation
### Dotnet Global Tool (Recommended)
Download and install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

Once installed, run the following command:
```
dotnet tool install --global HeroesDataParser
```

To update to a newer version, run the following command:
```
dotnet tool update --global HeroesDataParser
```

### Zip File Download - Framework-Dependent Deployment (fdd)
Portable to any operating system.

Download and install the [.NET 10 Runtime or SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

Download and extract the latest `HeroesDataParser.*-fdd-any` archive file from the [releases](https://github.com/HeroesToolChest/HeroesDataParser/releases) page.

### Zip File Download - Framework-Dependent Executable (fde)
Runs only on a selected operating system and architecture.

Download and install the [.NET 10 Runtime or SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

Download and extract the latest `HeroesDataParser.*-fde-<OS>-<ARCH>` archive file from the [releases](https://github.com/HeroesToolChest/HeroesDataParser/releases) page for a selected operating system and architecture.

### Zip File Download - Self-Contained Deployment (scd)
Runs only on a selected operating system and architecture. No runtime or SDK is required.

Download and extract the latest `HeroesDataParser.*-scd-<OS>-<ARCH>` archive file from the [releases](https://github.com/HeroesToolChest/HeroesDataParser/releases) page for a selected operating system and architecture.

This archive file contains everything that is needed to run the dotnet app without .NET being installed, so the archive file is larger.

## Usage
If installed as a Dotnet Global Tool, the app can be run with one of the following commands:
```
dotnet heroes-data-parser -h
dotnet-heroes-data-parser -h
```

If installed as a Framework-Dependent Deployment (fdd), run the following command from the extracted directory:
```
dotnet HeroesDataParser.dll -h
```

If installed as a Framework-Dependent Executable (fde) or Self-Contained Deployment (scd), run one of the following commands from the extracted directory:
```
# Windows (cmd):
HeroesDataParser -h

# Windows (powershell):
.\HeroesDataParser -h 

# macOS or Linux:
./HeroesDataParser -h
```

Output of the `-h` option
```
USAGE:
    heroesdataparser <storage-type> [OPTIONS] [COMMAND]

ARGUMENTS:
    <storage-type>    Storage type to load from (mods, game, or online)

OPTIONS:
                                              DEFAULT
    -h, --help                                           Prints help information
    -v, --version                                        Prints version information
    -s, --storage-path <PATH>                            Path to the Heroes of the Storm directory or an already extracted mods directory
        --download-ptr                                   Download from the PTR server instead of live (online storage-type only)
        --heroes-version                                 Display the Heroes of the Storm version
    -e, --extractor <EXTRACTOR>               Hero       Extractors to enable, add :i or :images to enable image extraction (can be specified multiple times)
    -l, --localization <LOCALE>               enUS       Locales for gamestrings to process (can be specified multiple times)
    -o, --output-path <PATH>                             Output directory for created files (defaults to current directory)
        --no-indent                                      Disable indentation in output JSON files
    -g, --gamestring-text <FORMAT>            RawText    Format of the gamestrings
        --gs-replace-constant-vars                       Replace constant variables in gamestrings with color hex values
        --gs-replace-style-vars                          Replace font style variables in gamestrings with color hex values
        --gs-preserve-constant-vars                      Preserve constant variables in gamestrings
        --gs-preserve-style-vars                         Preserve style variables in gamestrings
        --gs-remove-level-expressions                    Remove level expressions in gamestrings, leaving only their values
        --localized-text <OPTION>             None       Action for gamestring property extraction
        --no-map-specific                                Disable map-specific JSON file creation when map extractor is specified
        --map-specific-json-output <TYPE>     Patch      Action to handle map-specific JSON file creation
        --map-specific-empty-patch                       Allow map-specific patch files without item changes to be created
        --map-specific-empty-directories                 Allow empty map-specific directories to be created
        --map-details                                    Display every step of each map instead of one line per map
        --set-heroes-version <VERSION>                   Manually set the Heroes of the Storm version as major.minor.revision.build[_ptr] (e.g. 1.2.3.4 or 1.2.3.4_ptr)
        --custom-configs                                 Display loaded custom config files
    -t, --threads <NUMBER>                    -1         Number of threads for data parsing and image writing (defaults to max processors)
        --http-timeout <SECONDS>              15         Timeout in seconds for each try of an HTTP request, 0 for infinite timeout
        --no-cdn-cache                                   Disable keeping downloaded files in the cdn-cache directory, so every file is downloaded again (online storage-type only)
        --cdn-cache-max-size <SIZE>                      Most MiB (1024 x 1024 bytes) the cdn-cache directory keeps, deleting the least recently used files, 0 for no limit (online storage-type only)
        --cdn-cache-max-unused-days <DAYS>               Days a file in the cdn-cache directory can go unused before it is deleted, 0 for no limit (online storage-type only)

COMMANDS:
    casc-extract <storage-type>    Extract data files from a Heroes of the Storm directory or from online
    mpq-extract <file-path>        Extract the files from an MPQ file (.s2ma or .StormReplay)
    cdn-cache                      CDN cache operations
    json-patch                     JSON patching operations
    gamestring-text                Gamestring text formatting and conversion operations
    localized-text                 Localized text operations
    schema                         JSON schema operations
    portrait                       Reward portrait data operations
```

Example command (as a Dotnet Global Tool) to extract the `hero` data from the `Heroes of the Storm` directory. Since no `-o|--output-path` option is set, it defaults to the current directory.
```
dotnet-heroes-data-parser game --storage-path "D:\Heroes of the Storm" -e hero
```

## Arguments
### Storage Type
Specifies where to load the game data from.

| Type | Loads from | [`--storage-path`](#-s---storage-path) |
| --- | --- | --- |
| `game` | An installed Heroes of the Storm | Required, the Heroes of the Storm directory |
| `mods` | Game data that was already extracted with the [`casc-extract`](#casc-extract) command | Required, the extracted `mods` directory |
| `online` | Blizzard's servers, live by default or PTR with [`--download-ptr`](#--download-ptr) | Not allowed |

If the game is installed, `game` is the simplest to use. With `online`, the downloaded files are kept for later runs (see [Logs and CDN Cache](#logs-and-cdn-cache)).

For `mods`, the image files (`.dds`) must also be extracted, even if only the data is needed. Otherwise, the image file names will be missing from the data JSON files.

## Options
### -s, --storage-path
The path of the main Heroes of the Storm directory (the one with the `.build.info` file) for the `game` storage type, or of an extracted `mods` directory for the `mods` storage type. It is required for both, and cannot be used with the `online` storage type.

A `mods` directory must be extracted with the [`casc-extract`](#casc-extract) command, since it needs the `hdp.info` file that the command creates.

Example for each storage type:
```
game -s "D:\Heroes of the Storm"
mods -s "D:\extracted\mods"
```

***

### --download-ptr
Downloads the game data from the PTR server instead of the live server. It can only be used with the `online` storage type.

The PTR data can be older than the live data if there is no active PTR. To check the PTR version without extracting anything, add the `--heroes-version` option:
```
online --download-ptr --heroes-version
```

For an installed PTR client, use the `game` storage type with the path of the PTR directory instead (see [`--storage-path`](#-s---storage-path)).

***

### -e, --extractor
The extractors to enable for data and image extraction. Can be specified multiple times to enable multiple extractors. Default is `hero`.

| Extractor | Data | Images |
| --- | --- | --- |
| `all` | All of the below, including `map` | All of the below |
| `announcerpack` | Announcer packs | Yes |
| `banner` | Banners | No |
| `boost` | Boosts | No |
| `bundle` | Bundles | Yes |
| `emoticon` | Emoticons | Yes, some animated |
| `emoticonpack` | Emoticon packs | No |
| `hero` | Heroes | Portraits, ability icons, and talent icons |
| `lootchest` | Loot chests | No |
| `matchaward` | Match awards | Yes |
| `mount` | Mounts | No |
| `portraitpack` | Portrait packs | No |
| `rewardlicense` | Reward license IDs | No |
| `rewardportrait` | Reward portraits | No, use the [`portrait`](#portrait-extract-auto) commands |
| `skin` | Hero skins | No |
| `spray` | Sprays | Yes, some animated |
| `typedescription` | Type description data | Yes |
| `unit` | Units | Portraits and ability icons |
| `veterancy` | Veterancy data | No |
| `voiceline` | Voice lines | Yes |
| `abillink` | Ability links | No |
| `map` | Maps | Replay previews, loading screens, objective icons, and minimaps |

The data JSON files are created in the `data` subdirectory of the output directory.

#### Images
To also extract the images of an extractor, add `:i` or `:images` to its name (e.g. `hero:i` or `hero:images`). Use `all:i` to extract all of the data and images. For an extractor that has no images, it does nothing, except for `abillink`, where it is an error.

The image files are created in the `images` subdirectory of the output directory:
- Static images are `.png` files
- Animated images are `.apng` files by default (can be changed to `.gif`, see [Additional Settings](#additional-settings))

Example selecting multiple extractors along with the spray images:
```
-e hero -e spray:i -e emoticon
```
The output directory structure:
```
output-directory/
├── data/
│   ├── emoticondata_20000_enus.json
│   ├── herodata_20000_enus.json
│   └── spraydata_20000_enus.json
└── images/
    └── sprays/
        ├── image1.png
        ├── image2.apng
        ├── ...
```

#### Maps
Enabling the `map` extractor also runs all the other enabled extractors for each map, unless the [`--no-map-specific`](#--no-map-specific) option is enabled.

The map-specific JSON files are created in the `maps` subdirectory of the `data` subdirectory, with a directory for each map. By default, these are JSON patch files, which contain only the differences between the map's data and the base data. If a data type is the same on a map, no patch file is created for it, and if all of the data types are the same, no directory is created for that map. To create the full JSON files instead, see the [`--map-specific-json-output`](#--map-specific-json-output) option.

Example of the `map` extractor along with two other extractors:
```
-e hero -e announcerpack -e map
```
The output directory structure, where Lost Cavern has no differences in its announcer packs:
```
output-directory/
└── data/
    ├── maps/
    │   ├── blackhearts_revenge/
    │   │   ├── announcerpackdata_20000_enus.patch.json
    │   │   └── herodata_20000_enus.patch.json
    │   ├── lost_cavern/
    │   │   └── herodata_20000_enus.patch.json
    │   ├── ...
    ├── announcerpackdata_20000_enus.json
    ├── herodata_20000_enus.json
    └── mapdata_20000_enus.json
```

***

### -l, --localization
Specifies the localization of the gamestrings to extract. Default is `enUS`. To select multiple localizations, specify the option multiple times.

| Localization | Language |
| --- | --- |
| `all` | All of the localizations |
| `enUS` | English |
| `deDE` | German |
| `esES` | Spanish (Spain) |
| `esMX` | Spanish (Latin America) |
| `frFR` | French |
| `itIT` | Italian |
| `koKR` | Korean |
| `plPL` | Polish |
| `ptBR` | Portuguese (Brazil) |
| `ruRU` | Russian |
| `zhCN` | Chinese (Simplified) |
| `zhTW` | Chinese (Traditional) |

The localizations are not case-sensitive.

Example selecting multiple localizations:
```
-l enus -l dede -l kokr
```

All enabled extractors run for each localization, and the localization is in the names of the created JSON files (e.g. `herodata_20000_dede.json`). If [`--localized-text`](#--localized-text) is set to `Extract`, the data JSON files are only created once and have no localization in their names.

The `abillink` extractor is an exception. The ability links have no text and are the same in every localization, so they are only extracted once and the file name has no localization (e.g. `abillinkdata_20000.json`). If `abillink` is the only enabled extractor, the specified localizations are ignored and the default is used.

***

### -g, --gamestring-text
Specifies the format of the gamestrings in the created JSON files, by its name or number. Default is `RawText`.

| Number | Format | XML tags | Newlines | Scaling info |
| :---: | --- | :---: | --- | --- |
| `0` | `RawText` | Yes | `<n/>` | `~~0.04~~` |
| `1` | `PlainText` | No | Space | No |
| `2` | `PlainTextWithNewlines` | No | `<n/>` | No |
| `3` | `PlainTextWithScaling` | No | Space | `(+4% per level)` |
| `4` | `PlainTextWithScalingWithNewlines` | No | `<n/>` | `(+4% per level)` |
| `5` | `ColoredText` | Yes | `<n/>` | No |
| `6` | `ColoredTextWithScaling` | Yes | `<n/>` | `(+4% per level)` |

In `RawText` and `ColoredTextWithScaling`, the scaling info is in a custom constant tag, `<c val="#ColorGray">`, that is added to the gamestring and is not in the game's own text.

Which format to use:
- `RawText` is recommended, as it keeps everything that the other formats remove. It can be converted to any of them later with the [`gamestring-text format`](#gamestring-text-format) command, or with a custom parser.
- `ColoredText` is also recommended, as it is the ingame format. With the tags parsed and each level expression (see below) replaced by its value, it is what appears ingame for text and tooltips.

The XML tags, such as `<c>` for colors and `<s>` for styles, need to be parsed to display the text. See [Parsing GameStrings](https://github.com/HeroesToolChest/HeroesDataParser/wiki/Parsing-GameStrings) for tips.

#### Level expressions
In all of the formats, a value that changes with the hero's level is written as a level expression, `{{value:formula:precision}}`:
- `value` - the value that the tooltip shows at level 0
- `formula` - how to work out the value at any level
- `precision` - the number of decimal places to round the result of the formula to

See [Scaled Values at a Level](https://github.com/HeroesToolChest/HeroesDataParser/wiki/Scaled-Values-at-a-Level) for how to use them. If the formula is not known, only the value is written. To always write only the value, use [`--gs-remove-level-expressions`](#--gs-remove-level-expressions).

#### Format examples
The same gamestring in each format:

`RawText`
```
Fires a laser that deals <c val="#TooltipNumbers">{{200:scaled(40,0.0400390625)*5:0}}</c><c val="#ColorGray">~~0.04~~</c> damage.<n/>Does not affect minions.
```

`PlainText`
```
Fires a laser that deals {{200:scaled(40,0.0400390625)*5:0}} damage. Does not affect minions.
```

`PlainTextWithNewlines`
```
Fires a laser that deals {{200:scaled(40,0.0400390625)*5:0}} damage.<n/>Does not affect minions.
```

`PlainTextWithScaling`
```
Fires a laser that deals {{200:scaled(40,0.0400390625)*5:0}} (+4% per level) damage. Does not affect minions.
```

`PlainTextWithScalingWithNewlines`
```
Fires a laser that deals {{200:scaled(40,0.0400390625)*5:0}} (+4% per level) damage.<n/>Does not affect minions.
```

`ColoredText`
```
Fires a laser that deals <c val="#TooltipNumbers">{{200:scaled(40,0.0400390625)*5:0}}</c> damage.<n/>Does not affect minions.
```

`ColoredTextWithScaling`
```
Fires a laser that deals <c val="#TooltipNumbers">{{200:scaled(40,0.0400390625)*5:0}}</c><c val="#ColorGray"> (+4% per level)</c> damage.<n/>Does not affect minions.
```

***

### --gs-replace-constant-vars, --gs-replace-style-vars,  --gs-preserve-constant-vars, --gs-preserve-style-vars
In the gamestrings, the colors of the constant tags `<c>` and the style tags `<s>` are the names of variables from the game. The replace options change these names to their hex color values, so the colors do not have to be looked up. The preserve options also keep the names, in a custom `hlt-name` attribute.

| Options | Constant tag `<c>` | Style tag `<s>` |
| --- | --- | --- |
| None | `<c val="#TooltipNumbers">200</c>` | `<s val="StandardTooltipDetails">Mana: 50</s>` |
| Replace | `<c val="bfd4fd">200</c>` | `<s val="bfd4fd">Mana: 50</s>` |
| Replace and preserve | `<c val="bfd4fd" hlt-name="#TooltipNumbers">200</c>` | `<s val="bfd4fd" hlt-name="StandardTooltipDetails">Mana: 50</s>` |

The constant and style options can be used separately, but each preserve option requires its replace option.

- The options have no effect on the plain text formats, since they have no tags (see [`-g, --gamestring-text`](#-g---gamestring-text)).
- The hex values do not start with a `#`.
- A value can be a gradient, which is two hex values separated by a `-` (e.g. `ef6e28-ad231e`).
- Without the preserve options, the names cannot be restored. With them, the [`gamestring-text format`](#gamestring-text-format) command can restore the names or remove the `hlt-name` attributes.

Example of replacing and preserving both:
```
--gs-replace-constant-vars --gs-replace-style-vars --gs-preserve-constant-vars --gs-preserve-style-vars
```

***

### --gs-remove-level-expressions
Replaces each [level expression](#level-expressions) in the gamestrings with just its value at level 0. For example, `{{200:scaled(40,0.0400390625)*5:0}}` is changed to `200`. Any scaling info, such as `~~0.04~~` or `(+4% per level)`, is kept.

Use this option if the values at other levels are not needed. It cannot be undone, since the formulas are removed. The level expressions can also be removed later with the [`gamestring-text format`](#gamestring-text-format) command.

***

### --localized-text
Specifies where the gamestrings are saved. Default is `None`.

| Option | In the data JSON files | In a gamestrings JSON file | Data file name |
| --- | :---: | :---: | --- |
| `None` | Yes | No | `herodata_20000_enus.json` |
| `Extract` | No | Yes | `herodata_20000.json` |
| `Copy` | Yes | Yes | `herodata_20000_enus.json` |

`Extract` is useful for multiple localizations. Without the gamestrings, the data is the same in every localization, so the data JSON files are only created once and have no locale in their names.

The gamestrings JSON files are created in the `gamestrings` subdirectory of the output directory. There is one file for each localization, which has the gamestrings of all the enabled extractors, except for `map`. This file is not created if only `abillink`, `map`, or both are enabled, since the ability links have no text and the map data has its own file.

Example of extracting the gamestrings of two localizations:
```
-e hero -e announcerpack -l enus -l dede --localized-text extract
```
The output directory structure:
```
output-directory/
├── data/
│   ├── announcerpackdata_20000.json
│   └── herodata_20000.json
└── gamestrings/
    ├── gamestrings_20000_dede.json
    └── gamestrings_20000_enus.json
```

If the `map` extractor is enabled, these are also created for each localization:
- `gamestrings_mapdata_20000_enus.json` - the gamestrings of the map data itself, such as the map names
- `maps/<map>/gamestrings_20000_enus.patch.json` - the gamestrings of the other enabled extractors that are different on that map. To create the full JSON files instead, see the [`--map-specific-json-output`](#--map-specific-json-output) option. To not create them, see the [`--no-map-specific`](#--no-map-specific) option.

To move the gamestrings of existing files, see the [`localized-text import`](#localized-text-import) and [`localized-text export`](#localized-text-export) commands.

***

### --no-map-specific
Use this option to create only the map data file (e.g. `mapdata_20000_enus.json`) from the `map` extractor, without the map-specific JSON files.

By default, enabling the `map` extractor also runs all the other enabled extractors for each map, to create the map-specific JSON files (see [Maps](#maps)). This option disables that. The base JSON files of the other extractors are still created.

However, images that are only used in the map-specific data, such as the portraits of map-specific units, are not extracted.

***

### --map-specific-json-output
Specifies which map-specific JSON files are created when the `map` extractor is enabled. Default is `Patch`.

| Type | Files created for each map | Example file name |
| --- | --- | --- |
| `Normal` | The full JSON files | `herodata_20000_enus.json` |
| `Patch` | JSON patch files, only for the data types that are different on the map | `herodata_20000_enus.patch.json` |
| `All` | Both of the above | |

The patch files contain the differences from the base files, which are the JSON files in the `data` and `gamestrings` subdirectories. To recreate a full JSON file, apply the patch file to the base file of the same name with the [`json-patch apply`](#json-patch-apply) command.

If a map has no patch file for a data type, its items are the same as in the base file. To always create the patch files, use the `--map-specific-empty-patch` option. A patch file with no item changes only adds the map name to the `meta` property.

To create a directory for every map, even if it would be empty, use the `--map-specific-empty-directories` option.

***

### --set-heroes-version
Sets the version to use instead of the version of the loaded storage. Its main purpose is to choose which of the app's custom configuration files (in `config-files/custom`) are used for parsing. The format is `major.minor.revision.build`, with `_ptr` added to the end for a PTR version (e.g. `1.2.3.4` or `1.2.3.4_ptr`).

A custom configuration file can have a build number in its name, such as `Deathwing_96216.xml`. For each set of files with the same name, one is selected by the build number of the version:
- The file with the same build number, otherwise the one with the closest lower build number.
- If the build number is lower than all of the files, the one with the lowest build number.
- If the build number is higher than all of the files, the one without a build number, such as `Deathwing.xml`.

This does not change which game data is loaded, so the results may be incorrect if the selected files do not match the game data. The version is also saved in the created JSON files, and its build number is used in the file names.

Example of using the custom configuration files for build 96216, with `--custom-configs` to display which files were loaded:
```
game -s "E:\Games\Heroes of the Storm" -e hero --set-heroes-version 2.55.15.96216_ptr --custom-configs
```

***

### --no-cdn-cache, --cdn-cache-max-size, --cdn-cache-max-unused-days
These options can only be used with the `online` storage type (for the [`casc-extract`](#casc-extract) command, also with `game`, since it downloads the [missing files](#missing-files)). The downloaded files are kept in the `cdn-cache` directory (see [Logs and CDN Cache](#logs-and-cdn-cache)), so later runs only download the files that are not already there.

| Option | Description | Default |
| --- | --- | :---: |
| `--cdn-cache-max-size <SIZE>` | After each run, deletes the least recently used files until the cache is under this many MiB (1024 x 1024 bytes). `0` for no limit. | `1024` |
| `--cdn-cache-max-unused-days <DAYS>` | After each run, deletes the files that have not been used for this many days. `0` for no limit. | `30` |
| `--no-cdn-cache` | Downloads every file again and keeps nothing. The existing cache is not used or changed. Cannot be used with the other two options. | |

If a run uses more files than the maximum size, some of them are deleted and have to be downloaded again in the next run. Extracting all of the data and images uses about 600 MiB, which is under the default. The [`casc-extract`](#casc-extract) command uses the same cache and can need well over 5 GiB with a broad `-i, --include-filter` (such as `**/*` or `**/*.dds`), so increase the maximum size or set it to `0` to keep those files.

To see the size of the cache, use the [`cdn-cache info`](#cdn-cache-info) command. To clear it, use the [`cdn-cache delete`](#cdn-cache-delete) command.

Example of keeping the cache under 2 GiB:
```
online -e hero --cdn-cache-max-size 2048
```

#### Environment variables
To use the same settings for every run, set these environment variables instead of the options. They are also used by the [`casc-extract`](#casc-extract) command.

| Environment variable | Same as | Value |
| --- | --- | --- |
| `HEROESDATAPARSER_CDN_CACHE_MAX_SIZE` | `--cdn-cache-max-size` | `0` or a positive integer |
| `HEROESDATAPARSER_CDN_CACHE_MAX_UNUSED_DAYS` | `--cdn-cache-max-unused-days` | `0` or a positive integer |
| `HEROESDATAPARSER_NO_CDN_CACHE` | `--no-cdn-cache` | `true` or `1` to turn off the cache, `false` or `0` to keep it on |

For example, in PowerShell:
```
$env:HEROESDATAPARSER_CDN_CACHE_MAX_SIZE = "2048"
```

- An option on the command line is used over its environment variable.
- `HEROESDATAPARSER_NO_CDN_CACHE` is used over the other two environment variables, but is ignored if `--cdn-cache-max-size` or `--cdn-cache-max-unused-days` is on the command line.
- They are ignored if the run does not download files, such as with the `game` storage type, so they can always be set.
- A value that is not valid is an error.

## Commands
### casc-extract
```
DESCRIPTION:
Extract data files from a Heroes of the Storm directory or from online

USAGE:
    heroesdataparser casc-extract <storage-type> [OPTIONS]

ARGUMENTS:
    <storage-type>    Storage type to load from (game or online)

OPTIONS:
                                              DEFAULT
    -h, --help                                           Prints help information
    -s, --storage-path <PATH>                            Path to the Heroes of the Storm directory
        --download-ptr                                   Download from the PTR server instead of live (online storage-type only)
        --no-download-missing                            Skip the files that are missing from the Heroes of the Storm directory instead of downloading them (game storage-type only)
    -i, --include-filter <PATTERN>            **/*       Glob pattern to include file paths for extraction (can be specified multiple times)
    -e, --exclude-filter <PATTERN>                       Glob pattern to exclude file paths from extraction (can be specified multiple times)
    -o, --output-path <PATH>                             Output directory for extracted files (defaults to current directory)
        --flatten                                        Extract all files into a single directory instead of preserving the directory structure
        --duplicates <MODE>                              How to handle duplicate file names (--flatten option only, defaults to error)
    -c, --concurrency <NUMBER>                -1         Number of files extracted at a time (defaults to max processors, or 16 for online)
        --http-timeout <SECONDS>              15         Timeout in seconds for each try of an HTTP request, 0 for infinite timeout
        --no-cdn-cache                                   Disable keeping downloaded files in the cdn-cache directory, so every file is downloaded again
        --cdn-cache-max-size <SIZE>                      Most MiB (1024 x 1024 bytes) the cdn-cache directory keeps, deleting the least recently used files, 0 for no limit
        --cdn-cache-max-unused-days <DAYS>               Days a file in the cdn-cache directory can go unused before it is deleted, 0 for no limit
```
Extracts the game files as they are. The extracted files can be used by the root command with the `mods` [storage type](#storage-type), or viewed on their own.

The [`--storage-path`](#-s---storage-path), [`--download-ptr`](#--download-ptr), and [CDN cache](#--no-cdn-cache---cdn-cache-max-size---cdn-cache-max-unused-days) options work the same as for the root command, except that the CDN cache options can also be used with the `game` storage type. The `mods` storage type cannot be used.

Example that extracts all the files needed by the root command, then uses them:
```
casc-extract game -s "E:\Games\Heroes of the Storm" -i ":hdp:" -i "**/*.dds" -o "D:\extracted"
mods -s "D:\extracted\mods" -e all
```

#### Filters
By default, all files are extracted. Use `-i, --include-filter` to select which files to extract and `-e, --exclude-filter` to leave files out. Both can be specified multiple times, and a file that matches both is left out.

The filters are [glob patterns](https://learn.microsoft.com/en-us/dotnet/core/extensions/file-globbing#pattern-formats) that are matched against the whole file path, which starts with `mods/` (e.g. `mods/core.stormmod/base.stormdata/gamedata.xml`). They are case-insensitive.

For the files needed by the root command, use both of these include filters:

| Filter | Files | Size |
| --- | --- | :---: |
| `:hdp:` | The data files | About 440 MiB |
| `**/*.dds` | The image files. Without them, the image file names will be missing from the data JSON files. | About 18 GiB |

`:hdp:` must be in lowercase and is a shorthand for the following patterns:
```
**/gamestrings.txt
**/buildid.txt
**/assets.txt
**/*.xml
**/*.s2mv
**/*.s2ma
**/*.stormstyle
**/*.stormlayout
**/documentinfo
```

Example that downloads the English gamestrings:
```
casc-extract online -i "**/enus.stormdata/**/gamestrings.txt"
```

#### Missing files
The game only installs some files, such as voices and some of the images, for its speech language. With the `game` storage type, the selected files that are not installed are downloaded from Blizzard's servers and kept in the [CDN cache](#logs-and-cdn-cache). The Heroes of the Storm directory is not changed.

For the filters `:hdp:` and `**/*.dds`, this is about 180 MiB. Without any filters, the voices of all the other languages are also downloaded, which is more than 20 GiB and can take a very long time.

Use `--no-download-missing` to not download anything and skip the missing files. The root command does not need the missing images, so the extracted files can still be used.

Without this option, a missing file that could not be downloaded, such as when there is no connection, is reported as failed and the exit code is `1`. All the installed files are still extracted.

Example that extracts only the installed files:
```
casc-extract game -s "E:\Games\Heroes of the Storm" -i ":hdp:" -i "**/*.dds" --no-download-missing
```

#### Output
The files are extracted to a `mods` directory, which is created in the directory of `-o, --output-path`, or in the current directory if it is not specified. The directory structure is the same as in the game's storage, with all names in lowercase.

A `hdp.info` file with the game version is also created in the `mods` directory. The root command needs it to use the extracted files.

Existing files are overwritten, but files from an earlier extraction are not removed. Use a new or empty directory for each game version, so that the files of different versions are not mixed.

#### Flatten
Use `--flatten` to extract all files directly into the output directory, without any subdirectories or the `hdp.info` file. The files cannot be used by the root command.

Files from different directories can have the same name. Use `--duplicates` to choose what to do with them. The first and last are by the order of the file paths.

| Mode | Description |
| --- | --- |
| `error` | Shows an error and extracts nothing (default) |
| `ignore` | Extracts only the first file |
| `overwrite` | Extracts only the last file |
| `append` | Extracts all of them, adding a number to the names after the first (e.g. `file.txt`, `file (1).txt`, `file (2).txt`) |

This is only for the files being extracted. Files that are already in the output directory are always overwritten.

Example that extracts the spray images into a single directory:
```
casc-extract game -s "E:\Games\Heroes of the Storm" -i "**/storm_lootspray_*.dds" -o "D:\sprays" --flatten
```

***

### mpq-extract
```
DESCRIPTION:
Extract the files from an MPQ file (.s2ma or .StormReplay)

USAGE:
    heroesdataparser mpq-extract <file-path> [OPTIONS]

ARGUMENTS:
    <file-path>    Path to the MPQ file (.s2ma or .StormReplay)

OPTIONS:
                                      DEFAULT
    -h, --help                                   Prints help information
    -i, --include-filter <PATTERN>    **/*       Glob pattern to include file paths for extraction (can be specified multiple times)
    -e, --exclude-filter <PATTERN>               Glob pattern to exclude file paths from extraction (can be specified multiple times)
    -o, --output-path <PATH>                     Output directory for extracted files (defaults to a directory with the name of the MPQ file in the current directory)
        --flatten                                Extract all files into a single directory instead of preserving the directory structure
        --duplicates <MODE>                      How to handle duplicate file names (--flatten option only, defaults to error)
```
Extracts the files inside a map (`.s2ma`) or a replay (`.StormReplay`).

The files keep their directory structure and names, and files that already exist in the output directory are overwritten.

The filter and flatten options work the same as in the `casc-extract` command (see [Filters](#filters) and [Flatten](#flatten)), except that there is no `:hdp:` shorthand.

A file with no known name is extracted as `unknown_` followed by its number (e.g. `unknown_0012`). Encrypted files are not supported and are reported as failed. Both are rare.

Example that extracts a replay to a `my replay` directory in the current directory:
```
mpq-extract "path\to\my replay.StormReplay"
```

#### Map files
The `.s2ma` files are part of the game data, so they have to be extracted first. The names of the files are hashes and do not show which map they are for.

Example that extracts all the `.s2ma` files, then the gamestrings of one of them:
```
casc-extract game -s "E:\Games\Heroes of the Storm" -i "**/*.s2ma" -o "D:\maps" --flatten
mpq-extract "D:\maps\<name>.s2ma" -i "**/gamestrings.txt" -o "D:\map"
```

> [!NOTE]
> Some of the `.s2ma` files are not maps and only have a line of text, such as `Standard Data: Core.StormMod`. For those, the command shows an error that the MPQ file could not be opened.

***

### cdn-cache info
```
DESCRIPTION:
Display the location and size of the cdn-cache directory

USAGE:
    heroesdataparser cdn-cache info [OPTIONS]

OPTIONS:
    -h, --help    Prints help information
```
Shows where the `cdn-cache` directory is (see [Logs and CDN Cache](#logs-and-cdn-cache)), the number of files in it, and their total size. Nothing is changed.

***

### cdn-cache delete
```
DESCRIPTION:
Delete the cdn-cache directory, which has the files downloaded from Blizzard's servers

USAGE:
    heroesdataparser cdn-cache delete [OPTIONS]

OPTIONS:
    -h, --help    Prints help information
    -y, --yes     Delete the directory without asking for confirmation
```
Deletes the `cdn-cache` directory (see [Logs and CDN Cache](#logs-and-cdn-cache) for where it is) and shows how much was deleted. The next run that downloads files creates it again.

It shows the size of the cache and asks for confirmation first. Use `-y, --yes` to delete it without being asked, which is required when the console does not allow input, such as in a script:
```
cdn-cache delete --yes
```

Do not use this while another instance of HDP is running. The exit code is `1` if it was not confirmed, or if some of the files cannot be deleted, such as when they are in use.

***

### json-patch apply
```
DESCRIPTION:
Patch a JSON file with a JSON patch file

USAGE:
    heroesdataparser json-patch apply <file-path> <patch-file-path> [OPTIONS]

ARGUMENTS:
    <file-path>          Path to the original JSON file
    <patch-file-path>    Path to the JSON patch file

OPTIONS:
    -h, --help                  Prints help information
    -o, --output-path <PATH>    Output directory for the created file (defaults to the patch file's directory)
        --overwrite             Allow the created file to overwrite an existing file
        --delete-patch-file     Delete the patch file after applying it
        --no-indent             Disable indentation in output JSON files
```
Creates a full JSON file from a JSON file and a patch file. It is mainly for the patch files of the maps, see [`--map-specific-json-output`](#--map-specific-json-output). Only the data and gamestring files that HDP creates are supported.

Example that creates the full `herodata` file of a map:
```
json-patch apply "output\data\herodata_20000_enus.json" "output\data\maps\lost_cavern\herodata_20000_enus.patch.json"
```

The created file has the same name as the patch file, but without `.patch`, and is created in the directory of the patch file. If the file already exists, use `--overwrite` to replace it, or `-o, --output-path` to create it in another directory.

> [!IMPORTANT]
> Use the JSON file that the patch file was created from, which has the same version, locale, and options. With a different file, the command shows an error or creates a file with incorrect data.

***

### json-patch create
```
DESCRIPTION:
Create a JSON patch file from two JSON files

USAGE:
    heroesdataparser json-patch create <old-file-path> <new-file-path> [OPTIONS]

ARGUMENTS:
    <old-file-path>    Path to the original JSON file
    <new-file-path>    Path to the updated JSON file

OPTIONS:
    -h, --help                  Prints help information
    -o, --output-path <PATH>    Output directory for the created patch file (defaults to the new file path directory)
        --overwrite             Allow the created patch file to overwrite an existing file
        --no-indent             Disable indentation in output JSON files
```
Creates a patch file with only the differences between two JSON files, such as the data files of two game versions. The patch files of the maps are already created by the `map` extractor, see [`--map-specific-json-output`](#--map-specific-json-output).

Example that creates a patch file from the `herodata` files of two versions:
```
json-patch create "path\to\old\herodata_20000_enus.json" "path\to\new\herodata_20001_enus.json"
```
To get the new file back, apply the patch file to the old file with the [`json-patch apply`](#json-patch-apply) command.

The patch file has the same name as the new file, but with `.patch` before the file extension (`herodata_20001_enus.patch.json` in the example), and is created in the directory of the new file. If the file already exists, use `--overwrite` to replace it, or `-o, --output-path` to create it in another directory.

If there are no differences, no patch file is created. The files of two versions always have a difference, since the version is in the `meta` property.

Any JSON files can be used, but the `json-patch apply` command only supports the data and gamestring files that HDP creates.

***

### gamestring-text format
```
DESCRIPTION:
Format gamestring text in a data or gamestring file

USAGE:
    heroesdataparser gamestring-text format <file-path> <type> [OPTIONS]

ARGUMENTS:
    <file-path>    Path to the data or gamestring file
    <type>         Target format for the gamestrings

OPTIONS:
                                      DEFAULT
    -h, --help                                   Prints help information
        --hlt-constant-mode <MODE>    None       Mode for removing hlt-name attributes from constant tags
        --hlt-style-mode <MODE>       None       Mode for removing hlt-name attributes from style tags
        --remove-level-expressions               Remove level expressions, leaving only their values
    -o, --output-path <PATH>                     Output directory for the created file (defaults to the input file's directory)
        --overwrite                              Allow the created file to overwrite an existing file
        --no-indent                              Disable indentation in output JSON files
```
Converts the gamestrings of a data or gamestring file to another format. The `<type>` is the name or number of a format, the same as in the [`-g, --gamestring-text`](#-g---gamestring-text) option.

The created file has the same name as the original file, so one of these options is required:
- `--overwrite` - replaces the original file
- `-o, --output-path` - creates the file in another directory

> [!NOTE]
> Convert from a file in the `RawText` format, since it has everything that the other formats need. With other formats, the result may not be as expected:
> - Anything that a format does not have, such as the XML tags or the scaling info, cannot be added back.
> - The scaling info of `ColoredTextWithScaling` and the `PlainTextWithScaling` formats, such as `(+4% per level)`, is not removed.

These files have no gamestrings that can be converted:
- JSON patch files, such as the ones for the maps. Create the full JSON file first with the [`json-patch apply`](#json-patch-apply) command.
- Data files that were created with [`--localized-text extract`](#--localized-text). Convert the gamestrings file instead.

The `--remove-level-expressions` option works the same as the [`--gs-remove-level-expressions`](#--gs-remove-level-expressions) option.

Example that converts a gamestrings file to `PlainText`:
```
gamestring-text format "path\to\gamestrings_20000_enus.json" PlainText -o "path\to\output"
```

#### hlt-name attributes
The `--hlt-constant-mode` and `--hlt-style-mode` options are for files that were created with the [preserve options](#--gs-replace-constant-vars---gs-replace-style-vars----gs-preserve-constant-vars---gs-preserve-style-vars), which have the original names in the `hlt-name` attributes. They have no effect on other files.

| Number | Mode | Description | Result |
| :---: | --- | --- | --- |
| `0` | `None` | No changes | `<c val="bfd4fd" hlt-name="#TooltipNumbers">200</c>` |
| `1` | `Remove` | Removes the names | `<c val="bfd4fd">200</c>` |
| `2` | `RemoveAndUndo` | Restores the names | `<c val="#TooltipNumbers">200</c>` |

Example that restores the names and keeps the `RawText` format:
```
gamestring-text format "path\to\gamestrings_20000_enus.json" RawText --hlt-constant-mode RemoveAndUndo --hlt-style-mode RemoveAndUndo --overwrite
```

***

### schema export data
```
DESCRIPTION:
Export JSON schema for data files

USAGE:
    heroesdataparser schema export data [OPTIONS]

OPTIONS:
    -h, --help                     Prints help information
    -e, --extractor <EXTRACTOR>    Extractor types for the JSON schema export (can be specified multiple times)
    -o, --output-path <PATH>       Output directory for the created files (defaults to a schema directory in the current directory)
        --overwrite                Allow created files to overwrite existing files
        --no-indent                Disable indentation in output JSON files
```
Creates the JSON schema files for the data files, which can be used to validate the data files or to generate classes for them. There is one schema for each extractor, which is the same for all the localizations and gamestring options.

The schema files are also in the [Heroes Data](https://github.com/HeroesToolChest/heroes-data2) repository, along with the data files of each game version.

At least one extractor is required. The extractors are the same as in the [`-e, --extractor`](#-e---extractor) option of the root command.

The file names have the version of HDP, not of the game, such as `herodata_6.0.0.schema.json`. Files that already exist are not replaced and are shown as an error, unless `--overwrite` is used. The other files are still created.

Example that creates the schemas for the hero and announcer pack data in a `schema` directory in the current directory:
```
schema export data -e hero -e announcerpack
```

Example that creates all of the data schemas in another directory:
```
schema export data -e all -o "path\to\output"
```

***

### schema export gamestrings
```
DESCRIPTION:
Export JSON schema for the gamestrings file

USAGE:
    heroesdataparser schema export gamestrings [OPTIONS]

OPTIONS:
    -h, --help                  Prints help information
    -o, --output-path <PATH>    Output directory for the created file (defaults to a schema directory in the current directory)
        --overwrite             Allow the created file to overwrite an existing file
        --no-indent             Disable indentation in output JSON files
```
Creates the JSON schema file for the gamestrings files, which has the same uses as the [data schemas](#schema-export-data). One schema is for all of the gamestrings files, including the ones for the map data and for each map, but not for the JSON patch files.

The file name has the version of HDP, such as `gamestrings_6.0.0.schema.json`. If the file already exists, use `--overwrite` to replace it.

Example that creates the schema in a `schema` directory in the current directory:
```
schema export gamestrings
```

***

### localized-text import
```
DESCRIPTION:
Copy over gamestrings from a gamestrings file to a data file

USAGE:
    heroesdataparser localized-text import <data-file-path> <gamestrings-file-path> [OPTIONS]

ARGUMENTS:
    <data-file-path>           Path to the data file
    <gamestrings-file-path>    Path to the gamestrings file

OPTIONS:
    -h, --help                  Prints help information
    -o, --output-path <PATH>    Output directory for the created file (defaults to the input data file's directory)
        --overwrite             Allow the created file to overwrite an existing file
        --no-indent             Disable indentation in output JSON files
```
Creates a data file with the text of a gamestrings file. It is mainly for the data files that were created with [`--localized-text extract`](#--localized-text), which have no text. If the data file already has text, it is replaced, such as with the text of another localization.

Example that adds the text to a data file:
```
localized-text import "path\to\herodata_20000.json" "path\to\gamestrings_20000_enus.json" -o "path\to\output"
```

The created file has the same name as the data file, so one of these options is required:
- `--overwrite` - replaces the data file
- `-o, --output-path` - creates the file in another directory

The locale in the file name is not added or changed. To import several localizations into the same data file, use a different output directory for each.

#### Matching files
The two files must be from the same version of the game and HDP. The gamestrings file must also be the one for the data file:

| Data file | Gamestrings file |
| --- | --- |
| `mapdata_20000.json` | `gamestrings_mapdata_20000_enus.json` |
| In a map's directory | In the directory of the same map |
| Any other | `gamestrings_20000_enus.json` |

JSON patch files cannot be used. Create the full JSON files first with the [`json-patch apply`](#json-patch-apply) command.

The `abillinkdata` file has no text for any localization, so no file is created for it.

***

### localized-text export
```
DESCRIPTION:
Copy over or extract gamestrings from a data file to a gamestrings file

USAGE:
    heroesdataparser localized-text export <data-file-path> <extract-type> [OPTIONS]

ARGUMENTS:
    <data-file-path>    Path to the data file
    <extract-type>      Action to perform on gamestring properties

OPTIONS:
    -h, --help                            Prints help information
    -g, --gamestrings-file-path <PATH>    Path to the gamestrings file
    -o, --output-path <PATH>              Output directory for the created files (defaults to the input data file's directory)
        --overwrite                       Allow the created files to overwrite existing files
        --no-indent                       Disable indentation in output JSON files
```
Copies or moves the text of a data file to a gamestrings file. This is for existing data files that have text, and is the opposite of [`localized-text import`](#localized-text-import).

The `<extract-type>` is one of these names or numbers:

| Number | Type | Data file | Gamestrings file |
| :---: | --- | --- | --- |
| `0` | `Copy` | Not changed | Created |
| `1` | `Extract` | Created without the text | Created |
| `2` | `Remove` | Created without the text | Not created |

Example that moves the text of a data file to a gamestrings file:
```
localized-text export "path\to\herodata_20000_enus.json" extract -o "path\to\output"
```

The created data file has the same name as the original file, including the locale. The gamestrings file is named `gamestrings_20000_enus.json`, or `gamestrings_mapdata_20000_enus.json` for the map data. If a file already exists, use `--overwrite` to replace it, or `-o, --output-path` to create the files in another directory.

JSON patch files cannot be used. No files are created if there is no text to export, which is for the `abillinkdata` file and for data files that already have their text extracted.

#### Adding to a gamestrings file
Use `-g, --gamestrings-file-path` to have the text of several data files in one gamestrings file. The text is added to the text of the specified file.

Example that exports a data file, then adds the text of a second one to the same gamestrings file:
```
localized-text export "path\to\herodata_20000_enus.json" extract -o "path\to\output"
localized-text export "path\to\unitdata_20000_enus.json" extract -g "path\to\output\gamestrings_20000_enus.json" -o "path\to\output" --overwrite
```

> [!IMPORTANT]
> With `--overwrite` but without `-g`, an existing gamestrings file is replaced, so the text of the other data files is lost.

The resulting file is created in the output directory with the same name. To update the specified file itself, as in the example, the output directory must be the directory that it is in.

The data file and the gamestrings file must have the same game version, HDP version, map, locale, and gamestring options. The gamestrings file cannot already have the text of the same type of data file.

***

### portrait info
```
DESCRIPTION:
Display information about a reward portraits data file

USAGE:
    heroesdataparser portrait info <rewardportrait-file-path> [OPTIONS]

ARGUMENTS:
    <rewardportrait-file-path>    Path to the rewardportrait data JSON file

OPTIONS:
    -h, --help                           Prints help information
    -t, --texture-sheets                 Display all reward portrait texture sheet file names
    -s, --icon-slot <SLOT>               Display all icon slot names along with the texture sheet image file name for the given slot
    -i, --texture-sheet-image <IMAGE>    Display all reward portrait names and their icon slots for the specified texture sheet image
```
Shows which texture sheets the reward portraits are in. A texture sheet is an image that has the portraits in numbered slots, starting at `0`.

The texture sheets in the Battle.net cache do not have their original file names. This command helps with finding the name of a texture sheet, which is needed for the [`portrait extract`](#portrait-extract) command.

At least one of these options is required, and they can be used together:

| Option | Shows |
| --- | --- |
| `-t` | The file names of all texture sheets |
| `-s <SLOT>` | The portrait in the slot of every texture sheet, and the texture sheets that do not have the slot |
| `-i <IMAGE>` | All portraits in a texture sheet, with their slots |

Example that shows the first portrait of every texture sheet, which can be compared with the images from the Battle.net cache:
```
portrait info "path\to\rewardportraitdata_20000_enus.json" -s 0
```
Some texture sheets do not have a portrait in slot `0`. Use `-s 1` for these.

Example that shows all portraits in a texture sheet. The file name must be the same as shown by `-t`, including the letter case and the file extension:
```
portrait info "path\to\rewardportraitdata_20000_enus.json" -i "ui_heroes_portraits_sheet5.png"
```

If the data file was created with [`--localized-text extract`](#--localized-text), the names of the portraits are not shown, only their ids. Use the [`localized-text import`](#localized-text-import) command to add the names back.

***

### portrait battlenet-cache
```
DESCRIPTION:
Copy .wafl files from the Battle.net cache directory or a custom directory to the output directory

USAGE:
    heroesdataparser portrait battlenet-cache [OPTIONS]

OPTIONS:
    -h, --help                      Prints help information
    -c, --battlenet-cache <PATH>    Path to the Battle.net cache directory
    -o, --output-path <PATH>        Output directory for copied texture sheets (defaults to battle.net-cache in the current directory)
```
Copies the `.wafl` files, which are images, from the Battle.net cache and gives them the correct file extension, such as `.dds` or `.png`. The reward portrait texture sheets are among these files.

The copied images can be opened and compared with the portraits shown by the [`portrait info`](#portrait-info) command, then used with the [`portrait extract`](#portrait-extract) command. The [`portrait extract-auto`](#portrait-extract-auto) command does not need them, since it reads the cache directly.

The texture sheets are downloaded by the game while it is running, so they may not all be in the cache. Read the [wiki](https://github.com/HeroesToolChest/HeroesDataParser/wiki/Reward-Portrait-Extraction) for how to download them.

Example that copies the images from the default cache directory on Windows:
```
portrait battlenet-cache -o "path\to\texture-sheets"
```

The cache directory is only found automatically on Windows, at `C:\ProgramData\Blizzard Entertainment\Battle.net\Cache`. For any other location or operating system, use `-c, --battlenet-cache`:
```
portrait battlenet-cache -c "path/to/battle.net/cache" -o "path/to/texture-sheets"
```

Existing files in the output directory with the same name are replaced. If a `.wafl` file is not an image or cannot be copied, it is skipped and the others are still copied, but the exit code is `1`.

> [!NOTE]
> All `.wafl` files are copied, so there may also be images that are not reward portraits or that are from other games, such as StarCraft II.

***

### portrait extract
```
DESCRIPTION:
Extract reward portraits from texture sheets

USAGE:
    heroesdataparser portrait extract <rewardportrait-file-path> [OPTIONS]

ARGUMENTS:
    <rewardportrait-file-path>    Path to the rewardportrait data JSON file

OPTIONS:
    -h, --help                                    Prints help information
    -i, --texture-sheet-image <IMAGE>             Texture sheet image name from the rewardportrait data JSON file
    -c, --cache-texture-sheet-image <FILEPATH>    Path to the texture sheet image file to extract portraits from
        --delete-texture-sheet                    Delete texture sheet after extracting portraits
    -o, --output-path <PATH>                      Output directory for extracted portraits (defaults to images/portraitrewards in the current directory)
```
Saves each reward portrait in a texture sheet as its own image. Try the [`portrait extract-auto`](#portrait-extract-auto) command first, then use this command for the texture sheets that it could not extract.

This requires finding the image that matches the texture sheet by eye. In short:
1. Copy the images from the Battle.net cache with the [`portrait battlenet-cache`](#portrait-battlenet-cache) command.
2. Run this command and enter the name of a texture sheet. To see all the names, use [`portrait info`](#portrait-info) with `-t`.
3. Compare the portraits that are listed with the copied images, then enter the path of the matching image.

Read the [wiki](https://github.com/HeroesToolChest/HeroesDataParser/wiki/Reward-Portrait-Extraction) for the full steps.

Example that asks for the texture sheet and the image:
```
portrait extract "path\to\rewardportraitdata_20000_enus.json"
```

Example with both specified, which is required if it is run from a script:
```
portrait extract "path\to\rewardportraitdata_20000_enus.json" -i "ui_heroes_portraits_sheet5.png" -c "path\to\texture-sheets\cd5096f2fbaf2a93498f8195870068317fa783b1448f3c214b0b3161e6bfb05e.dds"
```

> [!IMPORTANT]
> Check that the image matches the texture sheet. If it is another texture sheet, the portraits are still extracted, but they have the wrong file names.

The images are named `storm_portrait_<id>.png`, the same as the `image` property in the data file. Existing images with the same name are replaced.

`--delete-texture-sheet` deletes the file that was specified for the image, even if it is the original file in the Battle.net cache. It is not deleted if no portraits were extracted.

***

### portrait extract-auto
```
DESCRIPTION:
Automatically extract reward portraits from texture sheets

USAGE:
    heroesdataparser portrait extract-auto <rewardportrait-file-path> [OPTIONS]

ARGUMENTS:
    <rewardportrait-file-path>    Path to the rewardportrait data JSON file

OPTIONS:
    -h, --help                      Prints help information
    -c, --battlenet-cache <PATH>    Path to the Battle.net cache directory
    -x, --xml-config <FILEPATH>     XML config file used for auto extraction
        --delete-texture-sheet      Delete texture sheet after extracting portraits
    -o, --output-path <PATH>        Output directory for extracted portraits (defaults to images/portraitrewards in the current directory)
```
Saves each reward portrait as its own image, from all texture sheets that are found in the Battle.net cache.

Start the game first, since it downloads the texture sheets while it is running. Read the [wiki](https://github.com/HeroesToolChest/HeroesDataParser/wiki/Reward-Portrait-Extraction) for the full steps.

Example that uses the default cache directory on Windows:
```
portrait extract-auto "path\to\rewardportraitdata_20000_enus.json"
```

For any other location or operating system, use `-c, --battlenet-cache`. This can also be the output directory of the [`portrait battlenet-cache`](#portrait-battlenet-cache) command:
```
portrait extract-auto "path\to\rewardportraitdata_20000_enus.json" -c "path/to/battle.net/cache"
```

The images are named `storm_portrait_<id>.png`, the same as the `image` property in the data file. Existing images with the same name are replaced.

> [!WARNING]
> `--delete-texture-sheet` deletes the original files in the Battle.net cache, unless `-c` is another directory.

#### Missing texture sheets
The texture sheets are found by their file names in the cache, which are listed in an XML file. The file names may change when the game is updated, and may be different for each region.

The summary at the end shows the texture sheets that are missing from the cache or from the XML file. Use the [`portrait extract`](#portrait-extract) command for these. The exit code is `0` if at least one portrait was extracted, even if there are missing texture sheets.

By default, the XML file is `config-files/portrait-extract.xml` in the directory of HDP. Use `-x, --xml-config` for another file, which has an element for each texture sheet:
```xml
<Portraits>
  <TextureSheet>
    <Image>ui_heroes_portraits_sheet5.png</Image>
    <Zero>TreasureGoblinPortrait</Zero>
    <File>cd5096f2fbaf2a93498f8195870068317fa783b1448f3c214b0b3161e6bfb05e</File>
  </TextureSheet>
</Portraits>
```
- `Image` - the name of the texture sheet in the data file
- `Zero` - optional, the id of the portrait in slot `0`, or use `One` for slot `1`. These are only shown if the texture sheet is not found, to help with finding it
- `File` - the file name in the cache, without the file extension

## Exit Codes
| Code | Description |
| ---- | ----------- |
| `0`  | Successful, or there was nothing to do |
| `1`  | Failed or cancelled, or the help was shown because no storage type or command was specified |
| `2`  | Data extraction only (no command): finished and the output is usable, but some data items or images are missing |
| `-1` | Invalid arguments or options (`255` on macOS and Linux) |

With `1`, some of the files may still have been created. For example, if [`casc-extract`](#casc-extract) fails to extract one file, the other files are still extracted.

With `0`, some commands may still have left something out. For example, [`portrait extract-auto`](#portrait-extract-auto) only needs to extract one portrait. This is described in the sections of these commands.

A data extraction returns `1` instead of `2` if any of these happened:
- A data or gamestrings file could not be written
- None of the items of a data type could be parsed
- A map could not be parsed
- None of the images could be written

The result summary at the end of a data extraction shows what is missing.

## Additional Settings
This section is for advanced users. The `appsettings.json` file has a few settings that are not available through the command line. Most users do not need to change them.

| Setting | Description | Default |
| ------- | ----------- | ------- |
| `Serilog:MinimumLevel:Default` | The log level: `Verbose`, `Debug`, `Information`, `Warning`, `Error`, or `Fatal` | `Warning` |
| `RootOptions:Hidden:AnimatedImageType` | The format of the animated images: `apng` or `gif`. The image file names in the JSON files also use it. | `apng` |
| `RootOptions:Hidden:AllowHeroHiddenAbilities` | Adds the hidden abilities to the hero data | `false` |
| `RootOptions:Hidden:AllowHeroSpecialAbilities` | Adds the Taunt, Dance, Spray, and Voice abilities to the hero data | `false` |

The other settings in `RootOptions:Hidden` choose which images are extracted for heroes, units, and maps when their [images](#images) are enabled. They are described by the comments in the file.

Do not modify `appsettings.json` itself. Instead, create a file named `appsettings.release.json` in the same directory, with only the settings to change. For example, to create `.gif` files for the animated images:
```json
{
  "RootOptions": {
    "Hidden": {
      "AnimatedImageType": "gif"
    }
  }
}
```

> [!NOTE]
> For a .NET tool installation, `appsettings.json` is in a subdirectory of `.dotnet/tools/.store/heroesdataparser/<version>` in the user's home directory. It is specific to the installed version, so `appsettings.release.json` has to be copied over after updating the tool.

## Logs and CDN Cache
The logs and the files downloaded from Blizzard's servers are kept in a directory that depends on the type of installation:

| Installation | Directory |
| ------------ | --------- |
| .NET tool on Windows | `%LOCALAPPDATA%\HeroesDataParser` |
| .NET tool on macOS | `~/Library/Application Support/HeroesDataParser` |
| .NET tool on Linux | `~/.local/share/HeroesDataParser` |
| Zip file | The directory of the HDP files |

It has two subdirectories, which can be deleted at any time when HDP is not running:
- `logs` - Each run creates a new log file, and only the latest 7 are kept. The `tactlib.log` file is about reading the game data, and only has the last run that used the `game` or `online` storage type.
- `cdn-cache` - The downloaded files, so that later runs do not download them again. See the [CDN cache options](#--no-cdn-cache---cdn-cache-max-size---cdn-cache-max-unused-days) to limit its size or to turn it off, or use the [`cdn-cache info`](#cdn-cache-info) and [`cdn-cache delete`](#cdn-cache-delete) commands to see its size or delete it.

To use a different directory, set the `HEROESDATAPARSER_DATA_DIR` environment variable to its full path. The directory is created if it does not exist. For example, in PowerShell:
```
$env:HEROESDATAPARSER_DATA_DIR = "D:\hdp"
```

This is also useful for a zip file installation, since a new version in another directory would otherwise start with an empty cache.

## Developing
To build and compile the code, it is recommended to use the latest version of [Visual Studio 2026 or Visual Studio Code](https://visualstudio.microsoft.com/downloads/).

Another option is to use the dotnet CLI tools from the latest [.NET SDK](https://dotnet.microsoft.com/download).

This repository uses [ImageSharp](https://github.com/SixLabors/ImageSharp). In accordance with its licensing terms, a [SixLabors License](https://licensing.sixlabors.com/) is required to build the code.

Place the license file, named `sixlabors.lic`, in the root directory of the repository.

## License
[MIT license](https://github.com/HeroesToolChest/HeroesDataParser/blob/main/LICENSE)
