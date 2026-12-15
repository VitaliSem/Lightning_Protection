using LP.Core.Models.Database;
using LP.UI.Localization;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.Settings;

// One row of the database records grid.
public class LightningProtectorRecordItemViewModel(LightningProtectorRecord record)
{
    public LightningProtectorRecord Record { get; } = record ?? throw new ArgumentNullException(nameof(record));

    public Guid Id => Record.Id;

    public string Name => Record.Title ?? "";

    public string TypeText => DisplayTexts.ProtectorType(Record.Type);

    public double HeightM => Record.HeightM;

    public string HeightText => LightningProtectorItemViewModel.FormatMeters(Record.HeightM);

    public string Description => Record.Description ?? "";

    public bool HasDescription => Description.Length > 0;

    public string DescriptionSuffix => HasDescription ? " · " + Description : "";

    public bool IsSuspensionPoint => string.Equals((Record.Type ?? "").Trim(), "Suspension point", StringComparison.OrdinalIgnoreCase);
}
