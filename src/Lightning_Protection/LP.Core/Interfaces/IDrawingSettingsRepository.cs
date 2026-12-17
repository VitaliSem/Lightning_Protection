using System.Collections.Generic;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Core.Interfaces
{
    /// <summary>Settings that belong to the active drawing, kept in the drawing itself and never in the settings files.</summary>
    public interface IDrawingSettingsRepository
    {
        /// <summary>Returns the file name of the drawing.</summary>
        OperationResult<string> GetDrawingName();

        /// <summary>Returns the annotation scales of the drawing and the current one.</summary>
        OperationResult<DrawingScaleList> GetScales();

        /// <summary>Makes an existing annotation scale of the drawing current; returns its name.</summary>
        OperationResult<string> SetCurrentScale(string name);

        /// <summary>Returns the units of the drawing and whether they are one of the supported units.</summary>
        OperationResult<DrawingUnits> GetUnits();

        /// <summary>Sets a supported unit as the units of the drawing; returns its code.</summary>
        OperationResult<string> SetUnits(string code);

        /// <summary>Returns the decimal places of the drawing's linear units, also when they are out of the supported range.</summary>
        OperationResult<int> GetPrecision();

        /// <summary>Sets supported decimal places as the precision of the drawing's linear units; returns them.</summary>
        OperationResult<int> SetPrecision(int precision);

        /// <summary>Returns the text styles of the drawing and the current one, which the application's texts use.</summary>
        OperationResult<DrawingTextStyleList> GetTextStyles();

        /// <summary>Makes a text style of the drawing current and gives it to every text of the application in the drawing; returns its name.</summary>
        OperationResult<string> SetTextStyle(string name);

        /// <summary>
        /// Renames the drawing layers that hold lightning protectors or protection areas of the given kinds, all or none;
        /// a layer without such objects is left as it is. Returns the renames made, so they can be undone.
        /// </summary>
        OperationResult<IReadOnlyList<LayerRename>> RenameLayers(IReadOnlyList<LayerRename> renames);

        /// <summary>Returns the block definitions of another drawing that can become the protector block, read without opening it in the editor.</summary>
        OperationResult<IReadOnlyList<BlockDefinitionInfo>> GetBlockDefinitions(string drawingPath);

        /// <summary>Renames the drawing's protector block and replaces its look, all or none, keeping every protector.</summary>
        OperationResult<bool> ChangeProtectorBlock(ProtectorBlockChange change);
    }
}
