namespace Librawian;

/// <summary>Minimal worksheet surface so the write rules are testable without Excel.</summary>
public interface IWorksheet
{
    string Name { get; }
    bool IsMerged(int row, int column);
    bool IsEmpty(int row, int column);
    string Address(int row, int column);
    void WriteText(int row, int column, string text);
}

public sealed class ExcelTarget
{
    public const int MaxRows = 1_048_576;

    private readonly IWorksheet _sheet;
    private readonly int _column;

    public ExcelTarget(IWorksheet sheet, int row, int column)
    {
        _sheet = sheet;
        Row = row;
        _column = column;
    }

    public int Row { get; private set; }

    public string Description => $"{_sheet.Name} / row {Row}, column {_column}";

    public void Write(string number)
    {
        if (Row > MaxRows)
            throw new InvalidOperationException("The end of the worksheet has been reached. Select another cell.");
        if (_sheet.IsMerged(Row, _column))
            throw new InvalidOperationException("Merged cells are not supported. Select an unmerged ISBN cell.");
        if (!_sheet.IsEmpty(Row, _column))
            throw new InvalidOperationException(
                $"{_sheet.Address(Row, _column)} is not empty. Nothing was overwritten; select another cell.");
        _sheet.WriteText(Row, _column, number);
        Row++;
    }
}
