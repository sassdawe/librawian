using System.Runtime.InteropServices;

namespace Librawian;

/// <summary>Late-bound COM access to the running desktop Excel; never touches files on disk.</summary>
internal static class ExcelInterop
{
    [DllImport("ole32.dll")]
    private static extern int CLSIDFromProgID([MarshalAs(UnmanagedType.LPWStr)] string progId, out Guid clsid);

    [DllImport("oleaut32.dll")]
    private static extern int GetActiveObject(ref Guid rclsid, IntPtr reserved,
        [MarshalAs(UnmanagedType.IUnknown)] out object? obj);

    public static ExcelTarget Connect()
    {
        object? app = null;
        if (CLSIDFromProgID("Excel.Application", out var clsid) == 0)
            GetActiveObject(ref clsid, IntPtr.Zero, out app);
        if (app is null)
            throw new InvalidOperationException("Open your existing workbook in desktop Excel first.");

        try
        {
            dynamic excel = app;
            if (excel.ActiveWorkbook is null)
                throw new InvalidOperationException("Open your existing workbook in desktop Excel first.");
            object? raw = excel.Selection;
            dynamic selection = raw!;
            if (raw is null || !IsRange(selection) || (long)selection.Count != 1)
                throw new InvalidOperationException("Select exactly one ISBN cell in Excel, then connect again.");
            dynamic sheet = selection.Worksheet;
            string name = $"{sheet.Parent.Name} / {sheet.Name}";
            return new ExcelTarget(new ComWorksheet(sheet, name), (int)selection.Row, (int)selection.Column);
        }
        catch (COMException ex)
        {
            throw new InvalidOperationException(
                $"Excel is busy or unavailable ({ex.Message.Trim()}). Finish any cell edit and try again.", ex);
        }
    }

    private static bool IsRange(dynamic selection)
    {
        try { _ = selection.Count; _ = selection.Row; return true; }
        catch (Exception) { return false; }
    }

    private sealed class ComWorksheet(dynamic sheet, string name) : IWorksheet
    {
        public string Name => name;

        private dynamic Cell(int row, int column) => sheet.Cells[row, column];

        public bool IsMerged(int row, int column)
        {
            object? merged = Cell(row, column).MergeCells;
            return merged is not bool b || b;
        }

        public bool IsEmpty(int row, int column)
        {
            dynamic cell = Cell(row, column);
            object? value = cell.Value2;
            string? formula = cell.Formula as string;
            return value is null && string.IsNullOrEmpty(formula);
        }

        public string Address(int row, int column) => (string)Cell(row, column).Address(false, false);

        public void WriteText(int row, int column, string text)
        {
            dynamic cell = Cell(row, column);
            cell.NumberFormat = "@";
            cell.Value2 = text;
        }
    }
}
