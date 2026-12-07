using System.Diagnostics.CodeAnalysis;

namespace HeroesDataParser.Core.Models;

public class LoadedConfiguration
{
    public CASCStorageConfig? CascStorageConfig { get; set; }

    public ModsInfoFile? ModsInfoFile { get; set; }

    [MemberNotNullWhen(true, nameof(CascStorageConfig))]
    public bool HasCascStorageConfig => CascStorageConfig is not null;

    [MemberNotNullWhen(true, nameof(ModsInfoFile))]
    public bool HasModsInfoFile => ModsInfoFile is not null;
}
