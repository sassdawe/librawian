namespace Librawian;

public sealed class ScanSession
{
    public string? LastIsbn { get; set; }

    /// <summary>Writes one unambiguous ISBN; remembers it only after a successful write.</summary>
    public string? Accept(IEnumerable<string> values, Action<string> write)
    {
        var valid = values.Select(Isbn.Parse13).OfType<string>().Distinct().ToList();
        if (valid.Count != 1 || valid[0] == LastIsbn)
            return null;
        write(valid[0]);
        LastIsbn = valid[0];
        return valid[0];
    }
}
