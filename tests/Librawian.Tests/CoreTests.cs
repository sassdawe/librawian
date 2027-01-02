using Librawian;
using Xunit;

public class IsbnTests
{
    [Theory]
    [InlineData("9780306406157")]
    [InlineData("9791090636071")]
    public void AcceptsValidBookland(string value) => Assert.Equal(value, Isbn.Parse13(value));

    [Theory]
    [InlineData("9780306406158")] // bad checksum
    [InlineData("9790060115615")] // music
    [InlineData("4006381333931")] // retail
    [InlineData("0306406152")]    // ISBN-10
    [InlineData("97803064061５7")] // non-ASCII digit
    [InlineData(null)]
    public void RejectsInvalid(string? value) => Assert.Null(Isbn.Parse13(value));
}

public class ScanSessionTests
{
    [Fact]
    public void IgnoresRepeatsAndAmbiguousFrames()
    {
        var session = new ScanSession();
        var written = new List<string>();
        Assert.Equal("9780306406157", session.Accept(["9780306406157", "junk"], written.Add));
        Assert.Null(session.Accept(["9780306406157"], written.Add));
        Assert.Null(session.Accept(["9791090636071", "9780306406157"], written.Add));
        Assert.Single(written);
    }

    [Fact]
    public void FailedWriteIsNotRemembered()
    {
        var session = new ScanSession();
        Assert.Throws<InvalidOperationException>(() =>
            session.Accept(["9780306406157"], _ => throw new InvalidOperationException()));
        Assert.Equal("9780306406157", session.Accept(["9780306406157"], _ => { }));
    }
}

public class ExcelTargetTests
{
    private sealed class FakeSheet : IWorksheet
    {
        public Dictionary<int, string> Cells { get; } = [];
        public HashSet<int> Merged { get; } = [];
        public string Name => "Book / Sheet1";
        public bool IsMerged(int row, int column) => Merged.Contains(row);
        public bool IsEmpty(int row, int column) => !Cells.ContainsKey(row);
        public string Address(int row, int column) => $"A{row}";
        public void WriteText(int row, int column, string text) => Cells[row] = text;
    }

    [Fact]
    public void WritesAndAdvancesOnlyOnSuccess()
    {
        var sheet = new FakeSheet();
        var target = new ExcelTarget(sheet, 2, 1);
        target.Write("9780306406157");
        Assert.Equal(3, target.Row);
        sheet.Cells[3] = "existing";
        Assert.Throws<InvalidOperationException>(() => target.Write("9791090636071"));
        Assert.Equal(3, target.Row);
        Assert.Equal("existing", sheet.Cells[3]);
    }

    [Fact]
    public void RejectsMergedCellsAndWorksheetEnd()
    {
        var sheet = new FakeSheet();
        sheet.Merged.Add(2);
        Assert.Throws<InvalidOperationException>(() => new ExcelTarget(sheet, 2, 1).Write("x"));
        Assert.Throws<InvalidOperationException>(() =>
            new ExcelTarget(sheet, ExcelTarget.MaxRows + 1, 1).Write("x"));
    }
}
