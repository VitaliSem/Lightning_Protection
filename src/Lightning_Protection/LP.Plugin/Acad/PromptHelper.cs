using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Services;
using LP.Plugin.Models;

namespace LP.Plugin.Acad;

public static class PromptHelper
{
    public const string ClearTextInput = ".";

    /// <summary>Prompts for a point and returns it in world coordinates.</summary>
    public static bool TryGetPoint(Editor ed, string message, out Point3d point)
    {
        PromptPointResult res = ed.GetPoint(new PromptPointOptions(message));
        point = res.Status == PromptStatus.OK ? res.Value.TransformBy(ed.CurrentUserCoordinateSystem) : Point3d.Origin;

        return res.Status == PromptStatus.OK;
    }

    /// <summary>
    /// Prompts for optional text, repeating the prompt until the input is valid.
    /// When the prompt has a default value, an empty input keeps it and the clear input empties it.
    /// </summary>
    public static bool TryGetString(Editor ed, TextPromptDto prompt, out string value)
    {
        var pso = new PromptStringOptions(prompt.Message) { AllowSpaces = true };

        if (!string.IsNullOrEmpty(prompt.DefaultValue))
        {
            pso.DefaultValue = prompt.DefaultValue;
            pso.UseDefaultValue = true;
        }

        while (true)
        {
            PromptResult res = ed.GetString(pso);

            if (res.Status != PromptStatus.OK)
            {
                value = "";
                return false;
            }

            value = res.StringResult ?? "";

            if (prompt.DefaultValue is not null && value.Trim() == ClearTextInput)
                value = "";

            string? error = LightningProtectorBlockService.ValidateTextLength(value, prompt.MaxLength, prompt.FieldName);

            if (error is null)
                return true;

            ed.WriteMessage("\n" + error);
        }
    }

    public static bool TryGetOptionalDouble(Editor ed, string message, out double? value)
    {
        var pdo = new PromptDoubleOptions(message)
        {
            AllowNone = true,
            AllowZero = true,
            AllowNegative = true,
        };

        PromptDoubleResult res = ed.GetDouble(pdo);
        value = res.Status == PromptStatus.OK ? res.Value : null;

        return res.Status is PromptStatus.OK or PromptStatus.None;
    }

    /// <summary>
    /// Prompts for an optional number, repeating the prompt until the input is valid.
    /// An empty input keeps the default value and the clear input removes the value, as for optional text.
    /// </summary>
    public static bool TryGetClearableDouble(Editor ed, NumberPromptDto prompt, out double? value)
    {
        var pso = new PromptStringOptions(prompt.Message) { AllowSpaces = false };

        if (prompt.DefaultValue.HasValue)
        {
            pso.DefaultValue = prompt.DefaultValue.Value.ToString(CultureInfo.InvariantCulture);
            pso.UseDefaultValue = true;
        }

        while (true)
        {
            PromptResult res = ed.GetString(pso);

            if (res.Status != PromptStatus.OK)
            {
                value = null;
                return false;
            }

            string input = (res.StringResult ?? "").Trim();

            if (input.Length == 0)
            {
                value = prompt.DefaultValue;
                return true;
            }

            if (input == ClearTextInput)
            {
                value = null;
                return true;
            }

            if (double.TryParse(input.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
                && !double.IsNaN(parsed) && !double.IsInfinity(parsed))
            {
                value = parsed;
                return true;
            }

            ed.WriteMessage($"\n{prompt.FieldName} must be a number, or {ClearTextInput} to clear.");
        }
    }

    /// <summary>Prompts to select a block reference; other entities are rejected and the prompt repeats.</summary>
    public static bool TryGetBlockReference(Editor ed, string message, string rejectMessage, out ObjectId id)
    {
        var peo = new PromptEntityOptions(message);
        peo.SetRejectMessage(rejectMessage);
        peo.AddAllowedClass(typeof(BlockReference), true);

        PromptEntityResult res = ed.GetEntity(peo);
        id = res.Status == PromptStatus.OK ? res.ObjectId : ObjectId.Null;

        return res.Status == PromptStatus.OK;
    }

    /// <summary>Prompts to select block references; other entities are rejected and the prompt repeats.</summary>
    public static bool TryGetBlockReferences(Editor ed, string message, out List<ObjectId> ids)
    {
        var pso = new PromptSelectionOptions { MessageForAdding = message };
        var filter = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, "INSERT") });

        PromptSelectionResult res = ed.GetSelection(pso, filter);
        ids = res.Status == PromptStatus.OK ? res.Value.GetObjectIds().ToList() : [];

        return res.Status == PromptStatus.OK;
    }

    public static bool TryGetPositiveInt(Editor ed, string message, out int value)
    {
        var pio = new PromptIntegerOptions(message)
        {
            AllowNone = false,
            AllowZero = false,
            AllowNegative = false,
        };

        PromptIntegerResult res = ed.GetInteger(pio);
        value = res.Status == PromptStatus.OK ? res.Value : 0;

        return res.Status == PromptStatus.OK;
    }

    /// <summary>
    /// Prompts for one of the keywords, which the message lists itself; an empty input chooses the default keyword,
    /// or none when the prompt has no default.
    /// </summary>
    public static bool TryGetKeyword(Editor ed, KeywordPromptDto prompt, out string? keyword)
    {
        var pko = new PromptKeywordOptions(prompt.Message) { AllowNone = true, AppendKeywordsToMessage = false };

        foreach (string kw in prompt.Keywords)
            pko.Keywords.Add(kw);

        if (prompt.DefaultKeyword is not null)
            pko.Keywords.Default = prompt.DefaultKeyword;

        PromptResult res = ed.GetKeywords(pko);
        keyword = res.Status == PromptStatus.OK && !string.IsNullOrEmpty(res.StringResult) ? res.StringResult : prompt.DefaultKeyword;

        return res.Status is PromptStatus.OK or PromptStatus.None;
    }

    /// <summary>
    /// Prompts for a required positive number, or zero when the prompt allows it,
    /// repeating the prompt until the value is within the limit.
    /// </summary>
    public static bool TryGetDouble(Editor ed, NumberPromptDto prompt, out double value)
    {
        var pdo = new PromptDoubleOptions(prompt.Message)
        {
            AllowNone = false,
            AllowZero = prompt.AllowZero,
            AllowNegative = false,
        };

        if (prompt.DefaultValue.HasValue)
        {
            pdo.DefaultValue = prompt.DefaultValue.Value;
            pdo.UseDefaultValue = true;
        }

        while (true)
        {
            PromptDoubleResult res = ed.GetDouble(pdo);

            if (res.Status != PromptStatus.OK)
            {
                value = 0.0;
                return false;
            }

            value = res.Value;

            if (value <= prompt.MaxValue)
                return true;

            string unit = string.IsNullOrEmpty(prompt.Unit) ? "" : " " + prompt.Unit;

            ed.WriteMessage(string.Format(CultureInfo.InvariantCulture, "\n{0} must not exceed {1}{2}.",
                prompt.FieldName, prompt.MaxValue, unit));
        }
    }
}
