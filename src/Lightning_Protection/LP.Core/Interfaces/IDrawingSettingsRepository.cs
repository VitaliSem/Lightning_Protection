using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Core.Interfaces
{
    /// <summary>Settings that belong to the active drawing, kept in the drawing itself and never in the settings files.</summary>
    public interface IDrawingSettingsRepository
    {
        /// <summary>Returns the annotation scales of the drawing and the current one.</summary>
        OperationResult<DrawingScaleList> GetScales();

        /// <summary>Makes an existing annotation scale of the drawing current; returns its name.</summary>
        OperationResult<string> SetCurrentScale(string name);
    }
}
