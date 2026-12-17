using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Settings;

namespace LP.Plugin.Drawing.LightningProtectors.Helpers;

/// <summary>Locates lightning protector block references in a drawing.</summary>
public static class LightningProtectorFinder
{
    private const string NotFoundMessage = "Lightning protector #{0} not found.";
    private const string DuplicateNumberMessage = "Several lightning protectors have number #{0}; fix the numbering first.";
    private const string NotAProtectorMessage = "The selected block is not a lightning protector.";
    private const string NoNumberMessage = "The selected lightning protector has no valid number.";

    /// <summary>
    /// Returns all references of the lightning protector block named in the settings, in model space and layouts, with their
    /// attribute values, insertion points and, for references in paper space, the name of their layout.
    /// </summary>
    public static List<LightningProtectorReferenceDto> FindAll(Transaction tr, Database db)
    {
        var protectors = new List<LightningProtectorReferenceDto>();
        ObjectId modelSpaceId = SymbolUtilityServices.GetBlockModelSpaceId(db);

        foreach (ObjectId refId in BlockHelper.FindBlockReferences(tr, db, PluginSettings.Load().ProtectorBlockName))
        {
            var br = (BlockReference)tr.GetObject(refId, OpenMode.ForRead);

            protectors.Add(new LightningProtectorReferenceDto
            {
                Id = refId,
                AttributeValues = BlockAttributeHelper.GetAttributeValues(tr, br),
                Position = br.Position,
                LayoutName = br.OwnerId == modelSpaceId ? null : ViewHelper.GetLayoutName(tr, br.OwnerId),
            });
        }

        return protectors;
    }

    public static List<string> GetExistingNumbers(Transaction tr, Database db) =>
        FindAll(tr, db)
            .Where(p => p.AttributeValues.ContainsKey(LightningProtectorAttributes.Number))
            .Select(p => p.AttributeValues[LightningProtectorAttributes.Number])
            .ToList();

    /// <summary>Finds the single lightning protector with the given number; fails when there is none or more than one.</summary>
    public static OperationResult<LightningProtectorReferenceDto> FindByNumber(Transaction tr, Database db, int number)
    {
        var matches = FindAll(tr, db)
            .Where(p => HasNumber(p, number))
            .ToList();

        return matches.Count switch
        {
            1 => OperationResult<LightningProtectorReferenceDto>.Ok(matches[0]),
            0 => OperationResult<LightningProtectorReferenceDto>.Fail(
                string.Format(CultureInfo.InvariantCulture, NotFoundMessage, number)),
            _ => OperationResult<LightningProtectorReferenceDto>.Fail(
                string.Format(CultureInfo.InvariantCulture, DuplicateNumberMessage, number)),
        };
    }

    /// <summary>Returns the number of the lightning protector with the given block reference; fails for another block or an invalid number.</summary>
    public static OperationResult<int> GetNumber(Transaction tr, Database db, ObjectId id)
    {
        var protector = FindAll(tr, db).FirstOrDefault(p => p.Id == id);

        if (protector is null)
            return OperationResult<int>.Fail(NotAProtectorMessage);

        return protector.AttributeValues.TryGetValue(LightningProtectorAttributes.Number, out var value)
               && AttributeValueHelper.TryParseNumber(value, out var number)
            ? OperationResult<int>.Ok(number)
            : OperationResult<int>.Fail(NoNumberMessage);
    }

    /// <summary>Returns the numbers of the objects that are numbered lightning protectors, ordered and without repeats.</summary>
    public static List<int> GetNumbers(Transaction tr, Database db, IEnumerable<ObjectId> ids)
    {
        var idSet = new HashSet<ObjectId>(ids);
        var numbers = new SortedSet<int>();

        foreach (var protector in FindAll(tr, db).Where(p => idSet.Contains(p.Id)))
        {
            if (protector.AttributeValues.TryGetValue(LightningProtectorAttributes.Number, out var value)
                && AttributeValueHelper.TryParseNumber(value, out var number))
                numbers.Add(number);
        }

        return numbers.ToList();
    }

    /// <summary>Returns the names of all lightning protectors keyed by the handle of their block reference.</summary>
    public static Dictionary<string, string> GetNames(Transaction tr, Database db) =>
        FindAll(tr, db).ToDictionary(
            p => p.Id.Handle.ToString(),
            p => AttributeValueHelper.GetValue(p.AttributeValues, LightningProtectorAttributes.Name));

    /// <summary>
    /// Finds the lightning protector with the given number to build a protection area for: it must be in model space, have valid
    /// attributes and be active. Returns the reference with its block data.
    /// </summary>
    public static OperationResult<LightningProtectorDto> FindToBuildArea(Transaction tr, Database db, int number)
    {
        var found = FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<LightningProtectorDto>.Fail(found.Message);

        var reference = found.Result;

        if (reference.LayoutName is not null)
            return OperationResult<LightningProtectorDto>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is on layout '{1}'; protection areas are built in model space only.",
                number, reference.LayoutName));

        var data = LightningProtectorBlockService.FromAttributeValues(reference.AttributeValues);

        if (!data.IsSuccess)
            return OperationResult<LightningProtectorDto>.Fail(data.Message);

        if (!data.Result.IsActive)
            return OperationResult<LightningProtectorDto>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is inactive; activate it to build its protection area.", number));

        return OperationResult<LightningProtectorDto>.Ok(new LightningProtectorDto { Reference = reference, Data = data.Result });
    }

    private static bool HasNumber(LightningProtectorReferenceDto protector, int number) =>
        protector.AttributeValues.TryGetValue(LightningProtectorAttributes.Number, out string? value)
        && AttributeValueHelper.TryParseNumber(value, out int found)
        && found == number;
}
