global using System.Globalization;
global using System.Text.RegularExpressions;
using MangalRam;
static void Check(bool ok,string label){if(!ok)throw new Exception("FAILED: "+label);Console.WriteLine("PASS: "+label);}
var dues=new[]{new Doc("2026-01",150000),new Doc("2026-02",150000),new Doc("2026-03",120000)};
var paid=new[]{new Doc("",450000)};
var r=Ledger.Allocate(dues,paid);
Check(r.All(x=>x.Pending==0),"Advance applied to dues");
Check(Ledger.Advance(dues,paid)==30000,"Remaining advance ₹300");
r=Ledger.Allocate(dues,new[]{new Doc("",200000)});
Check(r[0].Pending==0&&r[1].Pending==100000&&r[2].Pending==120000,"Partial payment allocated oldest-first");
Check(Ledger.Paise("1500.25")==150025,"Exact integer paise");
try { Ledger.Paise("1.999"); throw new Exception("FAILED: fractions of paise"); } catch(FirebaseException){Console.WriteLine("PASS: fractions of paise rejected");}
try { Ledger.Paise("-15"); throw new Exception("FAILED: negative money"); } catch(FirebaseException){Console.WriteLine("PASS: negative money rejected");}
Check(Ledger.Reference("abc12345")=="ABC12345","Normalize UPI reference");
Check(Ledger.Csv("=1+1")=="\"'=1+1\"","Protect CSV formulas");
namespace MangalRam {
    public sealed class FirebaseException(string message):Exception(message){}
    public sealed record Doc(string Month,long Amount) {
        public string Str(string key)=>Month;
        public long Num(string key)=>Amount;
    }
}
