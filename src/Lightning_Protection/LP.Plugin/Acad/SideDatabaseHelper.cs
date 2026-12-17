using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using AcException = Autodesk.AutoCAD.Runtime.Exception;

namespace LP.Plugin.Acad;

/// <summary>Reads another drawing file into a side database, without opening it in the editor.</summary>
public static class SideDatabaseHelper
{
    /// <summary>Opens a drawing file read-only, shared with other readers; the caller disposes the database.</summary>
    public static OperationResult<Database> Open(string path)
    {
        if (!System.IO.File.Exists(path))
            return OperationResult<Database>.Fail($"The drawing \"{path}\" does not exist.");

        Database db = new(false, true);

        try
        {
            db.ReadDwgFile(path, FileOpenMode.OpenForReadAndAllShare, true, "");
            db.CloseInput(true);

            return OperationResult<Database>.Ok(db);
        }
        catch (AcException ex)
        {
            db.Dispose();

            return OperationResult<Database>.Fail($"The drawing \"{path}\" could not be read: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            db.Dispose();

            return OperationResult<Database>.Fail($"The drawing \"{path}\" could not be read: {ex.Message}", ex);
        }
    }
}
