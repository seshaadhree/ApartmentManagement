using Microsoft.Maui.Controls.Shapes;
using System.Text;
using System.Text.Json;
namespace MangalRam;

public sealed partial class MainPage : ContentPage
{
    private readonly Firebase db = new();
    private readonly ApartmentService service;
    private Doc? me;
    private bool tamil = Preferences.Default.Get("tamil",false), busy, initialized;
    private Func<Task>? current;
    private VerticalStackLayout content = new();
    private static readonly Color Teal=Color.FromArgb("#0F766E"), Dark=Color.FromArgb("#122F36"),
        Muted=Color.FromArgb("#526A71"), PageBackground=Color.FromArgb("#F1F6F5"), Line=Color.FromArgb("#DCE8E6"),
        Red=Color.FromArgb("#B42318"), White=Colors.White;
    private bool Admin => me?.Str("role")=="Admin";
    private bool Finance => me?.Str("role") is "Admin" or "Treasurer";
    private string MyFlat=>me?.Str("flatId")??"";
    private string T(string en,string ta)=>tamil?ta:en;
    private string Role(string role)=>role switch {"Admin"=>T("Admin","நிர்வாகி"),"Treasurer"=>T("Treasurer","பொருளாளர்"),"Resident"=>T("Resident","குடியிருப்பாளர்"),_=>role};
    private string Status(string s)=>s switch {"Pending"=>T("Pending","நிலுவை"),"Approved"=>T("Approved","அங்கீகரிக்கப்பட்டது"),"Rejected"=>T("Rejected","நிராகரிக்கப்பட்டது"),_=>s};
    private string Method(string s)=>s switch {"Cash"=>T("Cash","ரொக்கம்"),"Bank"=>T("Bank transfer","வங்கி பரிமாற்றம்"),"UPI"=>"UPI",_=>s};
    private string Money(long amount)=>Ledger.Money(amount);
    public MainPage()
    {
        service=new(db);
        BackgroundColor=PageBackground;
        ShowLogin();
    }
    private Label Label(string text,double size=14,Color? color=null,bool bold=false)=>new()
    {
        Text=text,FontSize=size,TextColor=color??Dark,FontAttributes=bold?FontAttributes.Bold:FontAttributes.None,
        LineBreakMode=LineBreakMode.WordWrap
    };
    private Button Button(string text,Func<Task> action,bool primary=true)=>MakeButton(text,async()=>await Run(action),primary);
    private Button MakeButton(string text,Func<Task> action,bool primary=true)
    {
        var b=new Button { Text=text,BackgroundColor=primary?Teal:White,TextColor=primary?White:Teal,
            BorderColor=primary?Teal:Line,BorderWidth=primary?0:1,CornerRadius=12,FontSize=14,FontAttributes=FontAttributes.Bold,
            Padding=new Thickness(12,11),MinimumHeightRequest=46 };
        b.Clicked+=async (_,_)=>await action();
        return b;
    }
    private async Task Run(Func<Task> task)
    {
        if(busy)return;
        busy=true; var old=Content; if(old!=null)old.IsEnabled=false;
        try { await task(); }
        catch(Exception ex)
        {
            string msg=ex.Message;
            if(ex is HttpRequestException or TaskCanceledException) msg=T("Connection failed or timed out. Refresh and check if the entry was saved before retrying.","இணைப்பு தோல்வி. மீண்டும் முயலும் முன் பதிவு சேமிக்கப்பட்டதா என சரிபார்க்கவும்.");
            else if(msg.Contains("PERMISSION_DENIED")||msg.Contains("Missing or insufficient permissions"))
                msg=T("Access denied. Check your role, account status and Firestore rules.","அணுகல் மறுக்கப்பட்டது. உங்கள் பங்கு மற்றும் பாதுகாப்பு விதிகளை சரிபார்க்கவும்.");
            else if(msg.Contains("INVALID_LOGIN_CREDENTIALS")||msg.Contains("INVALID_PASSWORD")||msg.Contains("EMAIL_NOT_FOUND"))
                msg=T("Incorrect mobile number or password.","தவறான கைபேசி எண் அல்லது கடவுச்சொல்.");
            else if(msg.Contains("EMAIL_EXISTS")) msg=T("An authentication account already exists for this number. Ask the Firebase administrator to recover or link it.","இந்த எண்ணுக்கு ஏற்கனவே கணக்கு உள்ளது. நிர்வாகியை அணுகவும்.");
            await DisplayAlertAsync(T("Unable to complete","முடிக்க முடியவில்லை"),msg,T("OK","சரி"));
        }
        finally { if(old!=null)old.IsEnabled=true; if(Content!=null)Content.IsEnabled=true; busy=false; }
    }
    private void Nav(string title,Func<Task> screen,bool back=true)
    {
        current=screen;
        var header=new Grid { ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(12,10),BackgroundColor=White,ColumnSpacing=8 };
        if(back&&me!=null)header.Add(Button("‹",Home,false),0);
        var brand=new VerticalStackLayout{Spacing=1,VerticalOptions=LayoutOptions.Center};
        brand.Add(Label("MangalRam",20,Teal,true));brand.Add(Label(title,12,Muted));header.Add(brand,1);
        header.Add(Button(tamil?"EN":"தமிழ்",async()=>{tamil=!tamil;Preferences.Default.Set("tamil",tamil);if(current!=null)await current();},false),2);
        content=new VerticalStackLayout{Padding=new Thickness(16,16,16,24),Spacing=13};
        var scroll=new ScrollView{Content=content};
        var root=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},BackgroundColor=PageBackground};
        root.Add(header,0,0);root.Add(scroll,0,1);
        if(me!=null)
        {
            var menu=new Grid{Padding=new Thickness(8,8),ColumnSpacing=5,BackgroundColor=White,
                ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)}};
            menu.Add(Button(T("Home","முகப்பு"),Home,false),0);
            menu.Add(Button(T("Maintenance","பராமரிப்பு"),Maintenance,false),1);
            menu.Add(Button(T("More","மேலும்"),Menu,false),2);
            root.Add(menu,0,2);
        }
        Content=root;
    }
    private Border Card(params View[] children)
    {
        var stack=new VerticalStackLayout { Spacing=8 };
        foreach(var child in children)stack.Add(child);
        return new Border{BackgroundColor=White,Stroke=new SolidColorBrush(Line),StrokeThickness=1,
            StrokeShape=new RoundRectangle{CornerRadius=new CornerRadius(16)},Padding=new Thickness(15),Content=stack};
    }
    private void Add(params View[] views){foreach(var v in views)content.Add(v);}
    private Label Heading(string title)=>Label(title,23,Dark,true);
    private Label Caption(string text)=>Label(text,13,Muted);
    private void Empty(string text)=>Add(Card(Caption(text)));
    private Label Section(string text)=>Label(text,17,Dark,true);
    private Grid Grid2(View left,View right)
    {
        var g=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=9};
        g.Add(left,0);g.Add(right,1);return g;
    }
    private Border Metric(string title,string value,Color? color=null)=>Card(Caption(title),Label(value,21,color??Teal,true));
    private View Hero(string title,string value,string sub)
    {
        var s=new VerticalStackLayout{Spacing=8};
        s.Add(Label(title,14,Color.FromArgb("#BCE9E2")));s.Add(Label(value,31,White,true));s.Add(Label(sub,13,White));
        return new Border { BackgroundColor=Teal,StrokeThickness=0,StrokeShape=new RoundRectangle{CornerRadius=new CornerRadius(19)},Padding=new Thickness(20),Content=s };
    }
    private Entry Entry(string placeholder="",string value="",bool secret=false,Keyboard? keyboard=null,int max=100)=>new()
    { Placeholder=placeholder,Text=value,IsPassword=secret,Keyboard=keyboard??Keyboard.Default,TextColor=Dark,
        PlaceholderColor=Muted,BackgroundColor=White,FontSize=16,MaxLength=max,MinimumHeightRequest=48 };
    private View Field(string label,View input)
    {
        var s=new VerticalStackLayout{Spacing=3};s.Add(Label(label,13,Muted,true));s.Add(input);return s;
    }
    private sealed record Choice(string Value,string Text);
    private Picker Picker(IEnumerable<Choice> options,string selected="")
    {
        var items=options.ToList();
        var p=new Picker{ItemsSource=items,ItemDisplayBinding=new Binding(nameof(Choice.Text)),TextColor=Dark,BackgroundColor=White,FontSize=16};
        var index=items.FindIndex(x=>x.Value==selected);
        p.SelectedIndex=items.Count==0?-1:index<0?0:index; return p;
    }
    private static string Selected(Picker p)=>p.SelectedItem is Choice item?item.Value:throw new FirebaseException("Select an option.");
    private Picker Methods()=>Picker(new[]{"Cash","UPI","Bank"}.Select(x=>new Choice(x,Method(x))));
    private DatePicker DateInput()=>new(){Date=Ledger.Today,MaximumDate=Ledger.Today,MinimumDate=new DateTime(2000,1,1),Format="dd MMM yyyy",TextColor=Dark,BackgroundColor=White};
    private static string PickedDate(DatePicker p)=>Ledger.Date(p.Date??Ledger.Today);
    private string Required(Entry e)=>string.IsNullOrWhiteSpace(e.Text)?throw new FirebaseException(T("Fill all required fields.","தேவையான விவரங்களை நிரப்பவும்.")):e.Text.Trim();
    private Task Notice(string text)=>DisplayAlertAsync(T("MangalRam","MangalRam"),text,T("OK","சரி"));
    private Task<bool> Confirm(string text)=>DisplayAlertAsync(T("Confirm","உறுதிப்படுத்தவும்"),text,T("Continue","தொடரவும்"),T("Cancel","ரத்து"));
    private Task ShowLoginAsync(){ShowLogin();return Task.CompletedTask;}
    private void ShowLogin()
    {
        me=null; db.SignOut();Nav(T("Apartment management","அடுக்குமாடி குடியிருப்பு நிர்வாகம்"),ShowLoginAsync,false);
        var phone=Entry("9876543210",keyboard:Keyboard.Telephone,max:18);
        var password=Entry(T("Password","கடவுச்சொல்"),secret:true,max:128);
        Add(Hero(T("Your apartment, together","நம் குடியிருப்பு, ஒன்றாக"),"MangalRam",T("Maintenance • Accounts • Residents","பராமரிப்பு • கணக்குகள் • குடியிருப்பாளர்கள்")),
            Heading(T("Welcome back","நல்வரவு")),
            Card(Field(T("Mobile number","கைபேசி எண்"),phone),Field(T("Password","கடவுச்சொல்"),password),
                Button(T("Sign in","உள்நுழைக"),async()=>{
                    if(!initialized){await db.Initialize();initialized=true;}
                    await db.SignIn(Required(phone),Required(password));
                    try{me=await service.Profile();}catch{db.SignOut();throw;}
                    password.Text="";
                    if(Finance)
                    {
                        try{await service.GenerateDues();}
                        catch(Exception){await Notice(T("Automatic dues generation did not finish. Open Maintenance and tap Generate dues before recording collections.","கட்டண உருவாக்கம் முடியவில்லை. பராமரிப்பு பகுதியில் மீண்டும் முயலவும்."));}
                    }
                    await Home();
                })),
            Caption(T("Accounts are created by your apartment administrator. For password recovery, contact the administrator.","கணக்குகளை நிர்வாகி உருவாக்குவார். கடவுச்சொல் மறந்தால் நிர்வாகியை அணுகவும்.")));
    }
    private async Task Home()
    {
        me=await service.Profile();
        var month=Ledger.Month(Ledger.Today);
        var summaries=await db.List("summaries");
        var currentMonth=summaries.FirstOrDefault(s=>s.Id==month);
        long cash=summaries.Sum(s=>s.Num("cashIn")-s.Num("cashOut")),bank=summaries.Sum(s=>s.Num("bankIn")-s.Num("bankOut"));
        Nav(T("Dashboard","முகப்புப் பலகை"),Home,false);
        Add(Heading(T("Hello, ","வணக்கம், ")+me.Str("name")),Caption(Role(me.Str("role"))+"  •  "+month));
        if(Finance)
        {
            var flats=await db.List("flats");var dues=await db.List("dues");var payments=await db.List("payments");
            long pending=0,advance=0;
            foreach(var f in flats)
            {
                var ds=dues.Where(x=>x.Str("flatId")==f.Id);
                var ps=payments.Where(x=>x.Str("flatId")==f.Id);
                pending+=Ledger.Allocate(ds,ps).Sum(x=>x.Pending);advance+=Ledger.Advance(ds,ps);
            }
            Add(Hero(T("Available balance","இருப்புத் தொகை"),Money(cash+bank),T("Cash","ரொக்கம்")+" "+Money(cash)+"  ·  "+T("Bank","வங்கி")+" "+Money(bank)),
                Grid2(Metric(T("Collected this month","இம்மாத வசூல்"),Money(currentMonth?.Num("maintenance")??0)),
                      Metric(T("Total outstanding","மொத்த நிலுவை"),Money(pending),pending>0?Red:Teal)),
                Grid2(Metric(T("Expenses this month","இம்மாத செலவு"),Money(currentMonth?.Num("expenses")??0)),
                      Metric(T("Advance available","முன்பண இருப்பு"),Money(advance))),
                Section(T("Quick actions","விரைவு செயல்கள்")),
                Grid2(Button(T("Record payment","வரவு பதிவு"),()=>PaymentForm()),Button(T("Add expense","செலவு பதிவு"),()=>CashFlowForm(true))),
                Grid2(Button(T("UPI approvals","UPI ஒப்புதல்"),Approvals,false),Button(T("Accounts","கணக்குகள்"),Accounts,false)),
                Caption(T("Registered flats: ","பதிவுசெய்த வீடுகள்: ")+flats.Count+" / 10"));
        }
        else
        {
            var dues=await db.List("dues","flatId",MyFlat);var payments=await db.List("payments","flatId",MyFlat);
            long pending=Ledger.Allocate(dues,payments).Sum(x=>x.Pending);
            Add(Hero(T("Your outstanding maintenance","உங்கள் பராமரிப்பு நிலுவை"),Money(pending),T("Flat ","வீடு ")+MyFlat),
                Grid2(Metric(T("Advance credit","முன்பண இருப்பு"),Money(Ledger.Advance(dues,payments))),
                    Metric(T("Apartment balance","குடியிருப்பு இருப்பு"),Money(cash+bank))),
                Button(T("Pay via UPI","UPI மூலம் செலுத்துக"),()=>UpiPay(pending)),
                Button(T("Payment history","பணம் செலுத்திய விவரம்"),MyPaymentHistory,false),
                Button(T("Apartment accounts","குடியிருப்பு கணக்குகள்"),Accounts,false));
            if(!dues.Any(d=>d.Str("month")==month)) Add(Caption(T("This month’s charge has not been generated yet. Contact the Treasurer to generate it.","இம்மாத கட்டணம் இன்னும் உருவாக்கப்படவில்லை. பொருளாளரை அணுகவும்.")));
        }
        Add(Button(T("Refresh","புதுப்பிக்க"),Home,false));
    }
    private async Task Maintenance()
    {
        var dues=Finance?await db.List("dues"):await db.List("dues","flatId",MyFlat);
        var payments=Finance?await db.List("payments"):await db.List("payments","flatId",MyFlat);
        Nav(T("Maintenance","பராமரிப்பு"),Maintenance);
        Add(Heading(T("Maintenance & advance","பராமரிப்பு மற்றும் முன்பணம்")));
        if(Finance)
        {
            var flats=await db.List("flats");
            Add(Grid2(Button(T("Generate dues","கட்டணம் உருவாக்கு"),async()=>{await service.GenerateDues();await Maintenance();}),
                Button(T("Record payment","வரவு பதிவு"),()=>PaymentForm(),false)),
                Caption(T("Payments are applied to the oldest unpaid dues first. Extra amounts become future advance credit.","பணம் பழைய நிலுவைக்கு முதலில் கழிக்கப்படும். மீதம் முன்பணமாக இருக்கும்.")));
            if(flats.Count==0)Empty(T("No flats yet. Add actual flat numbers in More → Flats.","வீடுகள் இல்லை. மேலும் → வீடுகள் பகுதியில் சேர்க்கவும்."));
            foreach(var f in flats.OrderBy(x=>x.Id))
            {
                var ds=dues.Where(x=>x.Str("flatId")==f.Id).ToList();var ps=payments.Where(x=>x.Str("flatId")==f.Id).ToList();
                var pending=Ledger.Allocate(ds,ps).Sum(x=>x.Pending);
                Add(Card(Label(f.Str("label")+"  ·  "+f.Id,17,Dark,true),
                    Grid2(Label(T("Due: ","நிலுவை: ")+Money(pending),14,pending>0?Red:Teal),Label(T("Advance: ","முன்பணம்: ")+Money(Ledger.Advance(ds,ps)),14,Teal)),
                    Grid2(Button(T("Details","விவரம்"),()=>FlatHistory(f.Id),false),Button(T("Collect","வசூல்"),()=>PaymentForm(f.Id)))));
            }
        }
        else
        {
            AddDueRows(dues,payments);
            long pending=Ledger.Allocate(dues,payments).Sum(x=>x.Pending);
            Add(Button(T("Pay via UPI","UPI மூலம் செலுத்துக"),()=>UpiPay(pending)),Button(T("Payment history","பணம் செலுத்திய விவரம்"),MyPaymentHistory,false));
        }
    }
    private void AddDueRows(List<Doc> dues,List<Doc> payments)
    {
        var rows=Ledger.Allocate(dues,payments);
        Add(Grid2(Metric(T("Outstanding","நிலுவை"),Money(rows.Sum(x=>x.Pending)),rows.Any(x=>x.Pending>0)?Red:Teal),
            Metric(T("Advance","முன்பணம்"),Money(Ledger.Advance(dues,payments)))));
        if(rows.Count==0)Empty(T("No monthly dues generated yet.","மாதாந்திர கட்டணம் இன்னும் உருவாக்கப்படவில்லை."));
        foreach(var d in rows.Reverse())
        {
            var status=d.Pending==0?T("Paid","செலுத்தப்பட்டது"):d.Applied>0?T("Partial","பகுதி"):T("Pending","நிலுவை");
            Add(Card(Label(d.Month+"  ·  "+status,17,d.Pending==0?Teal:Red,true),
                Label(T("Charge","கட்டணம்")+": "+Money(d.Charge)+"  •  "+T("Paid","செலுத்தியது")+": "+Money(d.Applied)),
                Label(T("Remaining","மீதம்")+": "+Money(d.Pending),14,Muted)));
        }
    }
    private async Task FlatHistory(string flat)
    {
        var ds=await db.List("dues","flatId",flat);var ps=await db.List("payments","flatId",flat);
        Nav(T("Flat ledger","வீட்டு கணக்கு"),()=>FlatHistory(flat));
        Add(Heading(T("Flat ","வீடு ")+flat));AddDueRows(ds,ps);Add(Section(T("Payments","செலுத்திய தொகைகள்")));
        AddPayments(ps);
    }
    private void AddPayments(List<Doc> payments)
    {
        if(payments.Count==0)Empty(T("No confirmed payments.","உறுதியான வரவுகள் இல்லை."));
        foreach(var p in payments.OrderByDescending(x=>x.Str("date")).ThenByDescending(x=>x.Stamp("createdAt")))
            Add(Card(Label(Money(p.Num("amount")),19,Teal,true),Caption(p.Str("date")+"  ·  "+Method(p.Str("method"))),
                Label(p.Str("reference").Length>0?T("Reference: ","பரிவர்த்தனை எண்: ")+p.Str("reference"):T("Confirmed payment","உறுதியான வரவு")),
                Caption(p.Str("note")),Button(T("Share receipt","ரசீது பகிர்"),()=>ShareReceipt(p),false)));
    }
    private Task ShareReceipt(Doc p)=>Share.Default.RequestAsync(new ShareTextRequest
    {
        Title=T("Payment receipt","கட்டண ரசீது"),Text=$"MangalRam – {T("Maintenance receipt","பராமரிப்பு ரசீது")}\n{T("Receipt ID","ரசீது எண்")}: {p.Id}\n{T("Flat","வீடு")}: {p.Str("flatId")}\n{T("Date","தேதி")}: {p.Str("date")}\n{T("Amount","தொகை")}: {Money(p.Num("amount"))}\n{T("Method","முறை")}: {Method(p.Str("method"))}\n{T("Reference","பரிவர்த்தனை எண்")}: {p.Str("reference")}\n{T("Confirmed","உறுதி செய்யப்பட்டது")}"
    });
    private async Task MyPaymentHistory()
    {
        if(string.IsNullOrEmpty(MyFlat))throw new FirebaseException(T("No flat is assigned.","வீடு ஒதுக்கப்படவில்லை."));
        var payments=await db.List("payments","flatId",MyFlat);
        var requests=await db.List("upiRequests","createdBy",db.Uid);
        Nav(T("My payments","என் வரவுகள்"),MyPaymentHistory);Add(Heading(T("Confirmed payments","உறுதியான வரவுகள்")));AddPayments(payments);
        Add(Section(T("UPI submissions","UPI சமர்ப்பிப்புகள்")));
        if(requests.Count==0)Empty(T("No UPI submissions yet.","UPI சமர்ப்பிப்புகள் இல்லை."));
        foreach(var r in requests.OrderByDescending(x=>x.Stamp("createdAt")))Add(Card(Label(Money(r.Num("amount"))+"  ·  "+Status(r.Str("status")),17,Dark,true),Caption(r.Str("date")+"  ·  "+r.Str("reference"))));
    }
    private async Task PaymentForm(string flat="")
    {
        var flats=await db.List("flats");
        if(flats.Count==0)throw new FirebaseException(T("Add at least one flat before recording payment.","வரவு பதிவு செய்ய முன் வீடு சேர்க்கவும்."));
        var fp=Picker(flats.OrderBy(x=>x.Id).Select(f=>new Choice(f.Id,f.Id+" — "+f.Str("label"))),flat);
        var amount=Entry("1500",keyboard:Keyboard.Numeric);
        var refNo=Entry(T("Transaction reference","பரிவர்த்தனை எண்"),max:40);
        var note=Entry(T("Optional note","குறிப்பு"),max:300);
        var method=Methods();var date=DateInput();
        Nav(T("Record payment","வரவு பதிவு"),()=>PaymentForm(flat));
        Add(Heading(T("Collect maintenance","பராமரிப்புக் கட்டணம் வசூல்")),
            Card(Field(T("Flat","வீடு"),fp),Field(T("Amount (₹)","தொகை (₹)"),amount),Field(T("Received date","பெற்ற தேதி"),date),
            Field(T("Method","முறை"),method),Field(T("Reference (required for UPI)","பரிவர்த்தனை எண் (UPI-க்கு அவசியம்)"),refNo),
            Field(T("Note","குறிப்பு"),note),
            Button(T("Save confirmed payment","உறுதியான வரவை சேமி"),async()=>{
                string selected=Selected(fp),m=Selected(method),r=refNo.Text?.Trim()??"";long value=Ledger.Paise(amount.Text);
                if(m=="UPI")r=Ledger.Reference(r);
                if(!await Confirm(T("Confirm money was received: ","பணம் பெறப்பட்டதை உறுதிப்படுத்தவும்: ")+Money(value)+" · "+selected))return;
                await service.GenerateDues();
                await service.RecordPayment(selected,value,PickedDate(date),m,r,note.Text?.Trim()??"");
                await Notice(T("Payment saved. Extra funds stay as advance credit.","வரவு சேமிக்கப்பட்டது. மீதம் முன்பணமாக இருக்கும்."));await FlatHistory(selected);
            })));
    }
    private async Task UpiPay(long due)
    {
        var settings=await db.Get("settings","general");string upi=settings?.Str("upiId")??"",payee=settings?.Str("payee")??"MangalRam";
        if(string.IsNullOrEmpty(upi))throw new FirebaseException(T("The administrator must configure the apartment UPI ID first.","நிர்வாகி குடியிருப்பின் UPI எண்ணை அமைக்க வேண்டும்."));
        var amount=Entry("1500",due>0?(due/100m).ToString("0.00",CultureInfo.InvariantCulture):"",keyboard:Keyboard.Numeric);
        var reference=Entry(T("UPI transaction reference","UPI பரிவர்த்தனை எண்"),max:40);var date=DateInput();
        Nav(T("Pay maintenance","கட்டணம் செலுத்துக"),()=>UpiPay(due));
        Add(Heading(T("Direct UPI payment","நேரடி UPI கட்டணம்")),Card(Label(payee,20,Dark,true),Caption(upi),Field(T("Payment amount (₹)","தொகை (₹)"),amount),
            Button(T("Open UPI app","UPI செயலியை திறக்கவும்"),async()=>{
                long a=Ledger.Paise(amount.Text);
                var url="upi://pay?pa="+Uri.EscapeDataString(upi)+"&pn="+Uri.EscapeDataString(payee)+"&am="+(a/100m).ToString("0.00",CultureInfo.InvariantCulture)+"&cu=INR&tn="+Uri.EscapeDataString("MangalRam "+MyFlat);
                if(!await Launcher.Default.TryOpenAsync(new Uri(url)))await Notice(T("No compatible UPI app found. Pay to the displayed UPI ID manually.","UPI செயலி இல்லை. காட்டப்பட்டுள்ள UPI முகவரிக்கு நேரடியாக செலுத்தவும்."));
            }),Button(T("Copy UPI ID","UPI முகவரியை நகலெடு"),async()=>{await Clipboard.Default.SetTextAsync(upi);await Notice(T("Copied","நகலெடுக்கப்பட்டது"));},false)),
            Card(Label(T("After paying","செலுத்திய பிறகு"),17,Dark,true),Caption(T("Return here and submit the exact amount, bank credit date and transaction reference. Only a verified bank credit is marked paid.","செலுத்திய பிறகு சரியான தொகை, வங்கி வரவு தேதி, பரிவர்த்தனை எண்ணை சமர்ப்பிக்கவும். வங்கி உறுதிக்குப் பிறகே வரவு பதிவு செய்யப்படும்.")),
            Field(T("Transaction date","பரிவர்த்தனை தேதி"),date),Field(T("Transaction reference","பரிவர்த்தனை எண்"),reference),
            Button(T("Submit for approval","ஒப்புதலுக்கு அனுப்பு"),async()=>{
                long a=Ledger.Paise(amount.Text);string r=Ledger.Reference(reference.Text);
                if(!await Confirm(T("Submit payment claim of ","பணம் செலுத்திய கோரிக்கை: ")+Money(a)+" · "+r+"?"))return;
                await service.SubmitUpi(MyFlat,a,PickedDate(date),r);await Notice(T("Submitted. Awaiting bank verification.","சமர்ப்பிக்கப்பட்டது. வங்கி உறுதிக்காக காத்திருக்கவும்."));await MyPaymentHistory();
            })));
    }
    private async Task Approvals()
    {
        var requests=await db.List("upiRequests");
        Nav(T("UPI approvals","UPI ஒப்புதல்கள்"),Approvals);
        Add(Heading(T("Verify bank credits","வங்கி வரவுகளை சரிபார்க்கவும்")),Caption(T("Do not approve based only on a screenshot or transaction reference. Check actual bank credit and exact date/amount.","திரைப்பிடிப்பு அல்லது பரிவர்த்தனை எண்ணை மட்டும் நம்ப வேண்டாம். வங்கி வரவு, தேதி, தொகையை சரிபார்க்கவும்.")));
        if(requests.Count==0)Empty(T("No submissions.","சமர்ப்பிப்புகள் இல்லை."));
        foreach(var r in requests.OrderBy(x=>x.Str("status")=="Pending"?0:1).ThenByDescending(x=>x.Stamp("createdAt")))
        {
            var list=new List<View>{Label(Money(r.Num("amount"))+"  ·  "+Status(r.Str("status")),18,Dark,true),
                Label(T("Flat ","வீடு ")+r.Str("flatId")+" · "+r.Str("date")),Caption(r.Str("reference"))};
            if(r.Str("status")=="Pending")
            {
                var date=DateInput();
                if(DateTime.TryParseExact(r.Str("date"),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d)&&d<=Ledger.Today)date.Date=d;
                list.Add(Field(T("Verified bank credit date","உறுதியான வங்கி வரவு தேதி"),date));
                list.Add(Grid2(Button(T("Approve","அங்கீகரி"),async()=>{
                    if(!await Confirm(T("Confirm this exact bank credit was received and has not already been recorded.","இந்த வங்கி வரவு பெறப்பட்டது மற்றும் ஏற்கனவே பதிவு செய்யப்படவில்லை என்பதை உறுதிப்படுத்தவும்.")))return;
                    await service.GenerateDues();
                    await service.RecordPayment(r.Str("flatId"),r.Num("amount"),PickedDate(date),"UPI",r.Str("reference"),"",r);
                    await Approvals();
                }),Button(T("Reject","நிராகரி"),async()=>{
                    if(!await Confirm(T("Reject this unverified claim?","இந்த கோரிக்கையை நிராகரிக்கவா?")))return;
                    await db.Commit(db.Update("upiRequests",r.Id,new(){{"status","Rejected"},{"paymentId",""},{"reviewedBy",db.Uid}}));await Approvals();
                },false)));
            }
            Add(Card(list.ToArray()));
        }
    }
}
