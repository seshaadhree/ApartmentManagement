namespace MangalRam;

public sealed class ApartmentService(Firebase db)
{
    public Dictionary<string,object> Created(Dictionary<string,object> fields)
    { fields["createdBy"]=db.Uid; return fields; }
    public async Task<Doc> Profile()
    {
        var p=await db.Get("users",db.Uid);
        if (p==null || !p.Bool("active")) throw new FirebaseException("This account has not been authorized or is inactive. Contact the administrator.");
        return p;
    }
    public async Task GenerateDues()
    {
        var flats=await db.List("flats");
        var existing=(await db.List("dues")).Select(x=>x.Id).ToHashSet();
        var current=Ledger.ParseMonth(Ledger.Month(Ledger.Today));
        foreach (var flat in flats.Where(f=>f.Bool("active")))
        {
            var start=Ledger.ParseMonth(flat.Str("startMonth"));
            for (var m=start;m<=current;m=m.AddMonths(1))
            {
                var month=Ledger.Month(m);
                var id=flat.Id+"_"+month;
                if (existing.Contains(id)) continue;
                try
                {
                    await db.Commit(db.Create("dues",id,Created(new(){["flatId"]=flat.Id,["month"]=month,["amount"]=flat.Num("maintenance")})));
                }
                catch (FirebaseException)
                {
                    // Another authorized client may have generated the same due concurrently.
                    if (await db.Get("dues",id)==null) throw;
                }
            }
        }
    }
    private static string PaymentId(string method,string reference) => method=="UPI"?"upi-"+Ledger.Reference(reference):Ledger.NewId();
    private static Dictionary<string,long> Increments(string category,string method,long amount,bool expense=false) =>
        new() { [category]=amount,[method=="Cash"?(expense?"cashOut":"cashIn"):(expense?"bankOut":"bankIn")]=amount };
    public async Task RecordPayment(string flat,long amount,string date,string method,string reference,string note,Doc? request=null)
    {
        var id=PaymentId(method,reference);
        var payment=db.Create("payments",id,Created(new(){{"flatId",flat},{"amount",amount},{"date",date},{"month",date[..7]},{"method",method},
            {"reference",method=="UPI"?Ledger.Reference(reference):reference},{"note",note},{"requestId",request?.Id??""}}));
        var summary=db.IncrementSummary(date[..7],"payments",id,Increments("maintenance",method,amount));
        if(request==null) await db.Commit([payment,..summary]);
        else await db.Commit([payment,..summary,db.Update("upiRequests",request.Id,new(){{"status","Approved"},{"paymentId",id},{"reviewedBy",db.Uid}})]);
    }
    public async Task RecordCashFlow(bool expense,long amount,string date,string method,string category,string payee,string note,string reference)
    {
        var fields=Created(new(){{"amount",amount},{"date",date},{"month",date[..7]},{"method",method},{"category",category},{"note",note},{"reference",reference}});
        if(expense) fields["payee"]=payee;
        var bucket=expense?"expenses":category=="Opening balance"?"opening":"otherIncome";
        string collection=expense?"expenses":"income",id=Ledger.NewId();
        if(!expense && category=="Opening balance")
        {
            if(method!="Cash" && method!="Bank")throw new FirebaseException("Opening balance must use Cash or Bank.");
            id=method=="Cash"?"opening-cash":"opening-bank";
        }
        await db.Commit([db.Create(collection,id,fields),
            ..db.IncrementSummary(date[..7],collection,id,Increments(bucket,method,amount,expense))]);
    }
    public async Task SubmitUpi(string flat,long amount,string date,string reference)
    {
        await db.Commit(db.Create("upiRequests",Ledger.NewId(),Created(new(){{"flatId",flat},{"amount",amount},{"date",date},
            {"reference",Ledger.Reference(reference)},{"status","Pending"},{"paymentId",""},{"reviewedBy",""}})));
    }
}
