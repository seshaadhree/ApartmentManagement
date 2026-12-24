namespace MangalRam;
public static class Ledger
{
    public const long MaxPaise = 100_000_000_00L;
    public static DateTime Today => DateTime.UtcNow.AddHours(5.5).Date;
    public static string Month(DateTime d) => d.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    public static string Date(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Money(long paise) => "₹" + (paise/100m).ToString("N2",CultureInfo.GetCultureInfo("en-IN"));
    public static long Paise(string? input)
    {
        if (!decimal.TryParse(input,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n) || n <= 0 || n*100 != decimal.Truncate(n*100) || n*100 > MaxPaise)
            throw new FirebaseException("Enter a positive amount with at most two decimals (no commas).");
        return (long)(n*100);
    }
    public static DateTime ParseMonth(string s)
    {
        if (!DateTime.TryParseExact(s+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d) || d.Year < 2000)
            throw new FirebaseException("Enter a valid month in YYYY-MM format.");
        return d;
    }
    public static string Reference(string? s)
    {
        var result=(s??"").Trim().ToUpperInvariant();
        if (!Regex.IsMatch(result,"^[A-Z0-9]{6,40}$")) throw new FirebaseException("Enter a valid bank/UPI transaction reference (6–40 letters or digits).");
        return result;
    }
    public static string NewId() => Guid.NewGuid().ToString("N");
    public static string FlatId(string? id)
    {
        var value=(id??"").Trim().ToUpperInvariant();
        if (!Regex.IsMatch(value,"^[A-Z0-9-]{1,20}$")) throw new FirebaseException("Flat number must contain only letters, digits or hyphens.");
        return value;
    }
    public static IReadOnlyList<DueRow> Allocate(IEnumerable<Doc> dues, IEnumerable<Doc> payments)
    {
        long pool=payments.Sum(p=>p.Num("amount"));
        return dues.OrderBy(d=>d.Str("month"),StringComparer.Ordinal).Select(d=>{
            long charge=d.Num("amount"), applied=Math.Min(pool,charge);
            pool-=applied;
            return new DueRow(d.Str("month"),charge,applied);
        }).ToList();
    }
    public static long Advance(IEnumerable<Doc> dues, IEnumerable<Doc> payments) => Math.Max(0,payments.Sum(x=>x.Num("amount"))-dues.Sum(x=>x.Num("amount")));
    public static string Csv(string text) => "\"" + (text.Length>0 && "=+-@\t\r".Contains(text[0]) ? "'" : "") + text.Replace("\"","\"\"") + "\"";
}
public record DueRow(string Month,long Charge,long Applied) { public long Pending => Charge-Applied; }
