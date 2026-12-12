using LP.Core.Interfaces;
using LP.Core.Models.Base;

namespace LP.UI.Tests.Fakes;

// Opens the same in-memory records for every file, unless a failure is set.
internal class FakeLightningProtectorRecordRepositoryFactory : ILightningProtectorRecordRepositoryFactory
{
    public FakeLightningProtectorRecordRepository Repository { get; } = new();

    public string? Failure { get; set; }

    public List<string> Opened { get; } = [];

    public OperationResult<ILightningProtectorRecordRepository> Open(string path)
    {
        Opened.Add(path);

        return Failure is null
            ? OperationResult<ILightningProtectorRecordRepository>.Ok(Repository)
            : OperationResult<ILightningProtectorRecordRepository>.Fail(Failure);
    }
}
