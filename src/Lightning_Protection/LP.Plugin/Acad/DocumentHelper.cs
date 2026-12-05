using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;

namespace LP.Plugin.Acad;

/// <summary>Access to a document from outside a command (the modeless UI window): every access takes the document lock.</summary>
public static class DocumentHelper
{
    /// <summary>Reads the drawing in one transaction under the document lock.</summary>
    public static T ReadDrawing<T>(Document doc, Func<Transaction, T> read)
    {
        using (doc.LockDocument())
        using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
        {
            var result = read(tr);
            tr.Commit();

            return result;
        }
    }

    /// <summary>
    /// Applies a change to the drawing in one transaction under the document lock, committing it on success.
    /// The window is modeless, so AutoCAD does not redraw on its own: a committed change is flushed to the screen.
    /// </summary>
    public static OperationResult<T> ChangeDrawing<T>(Document doc, Func<Transaction, OperationResult<T>> change)
    {
        using (doc.LockDocument())
        {
            OperationResult<T> result;

            using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
            {
                result = change(tr);

                if (result.IsSuccess)
                    tr.Commit();
            }

            if (result.IsSuccess)
            {
                doc.TransactionManager.QueueForGraphicsFlush();
                doc.TransactionManager.FlushGraphics();
                doc.Editor.UpdateScreen();
            }

            return result;
        }
    }
}
