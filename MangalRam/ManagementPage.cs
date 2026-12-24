using System.Text;
using System.Text.Json;
namespace MangalRam;
public sealed partial class MainPage
{
    private readonly (string En,string Ta)[] defaultCategories = [
        ("Maid salary","பணிப்பெண் சம்பளம்"),("Security salary","பாதுகாவலர் சம்பளம்"),("Staff salary","பணியாளர் சம்பளம்"),
        ("Common EB","பொது மின் கட்டணம்"),("Water charges","தண்ணீர் கட்டணம்"),("Lift maintenance","மின்தூக்கி பராமரிப்பு"),
        ("Motor and pump","மோட்டார் மற்றும் பம்ப்"),("Plumbing","குழாய் வேலை"),("Electrical","மின்சார வேலை"),
        ("Cleaning materials","துப்புரவு பொருட்கள்"),("Building repairs","கட்டிடப் பழுது"),("Other expense","பிற செலவு")];
    private string Category(string key)
    {
        var pair=defaultCategories.FirstOrDefault(x=>x.En==key);
        return pair.En!=null?T(pair.En,pair.Ta):key switch{"Other income"=>T("Other income","பிற வரவு"),"Opening balance"=>T("Opening balance","தொடக்க இருப்பு"),_=>key};
    }
    private Task Menu()
    {
        Nav(T("More","மேலும்"),Menu);
        Add(Heading(T("Manage apartment","குடியிருப்பு நிர்வாகம்")),Card(Label(me!.Str("name"),19,Dark,true),Caption(Role(me.Str("role"))+"  •  "+me.Str("phone"))),
            Button(T("Apartment accounts","குடியிருப்பு கணக்குகள்"),Accounts,false));
        if(Finance)
        {
            Add(Button(T("Expenses and salaries","செலவுகள் மற்றும் சம்பளம்"),Expenses,false),
                Button(T("Other income / opening balance","பிற வரவு / தொடக்க இருப்பு"),OtherIncome,false),
                Button(T("Employee management","பணியாளர் நிர்வாகம்"),Employees,false),
                Button(T("UPI approvals","UPI ஒப்புதல்கள்"),Approvals,false),
                Button(T("Reports & export","அறிக்கைகள் மற்றும் ஏற்றுமதி"),Reports,false));
        }
        else Add(Button(T("My payment history","என் வரவுகள்"),MyPaymentHistory,false));
        if(Admin) Add(Button(T("Flat management","வீட்டு நிர்வாகம்"),Flats,false),
            Button(T("User management","பயனர் நிர்வாகம்"),Users,false),
            Button(T("Expense categories","செலவு வகைகள்"),Categories,false),
            Button(T("UPI settings","UPI அமைப்புகள்"),Settings,false));
        Add(Button(T("Change password","கடவுச்சொல் மாற்று"),ChangePassword,false),
            Button(T("Sign out","வெளியேறு"),async()=>{if(await Confirm(T("Sign out?","வெளியேறவா?")))ShowLogin();},false));
        return Task.CompletedTask;
    }
    private async Task Accounts()
    {
        var summaries=(await db.List("summaries")).OrderByDescending(s=>s.Id).ToList();
        long cash=summaries.Sum(s=>s.Num("cashIn")-s.Num("cashOut")),bank=summaries.Sum(s=>s.Num("bankIn")-s.Num("bankOut"));
        Nav(T("Apartment accounts","குடியிருப்பு கணக்குகள்"),Accounts);
        Add(Heading(T("Account summary","கணக்கு சுருக்கம்")),Hero(T("Available balance","இருப்புத் தொகை"),Money(cash+bank),T("All recorded transactions","பதிவுசெய்யப்பட்ட அனைத்து பரிவர்த்தனைகளும்")),
            Grid2(Metric(T("Cash balance","ரொக்க இருப்பு"),Money(cash)),Metric(T("Bank balance","வங்கி இருப்பு"),Money(bank))),
            Section(T("Monthly statement","மாதாந்திர அறிக்கை")));
        if(summaries.Count==0)Empty(T("No transactions yet.","பரிவர்த்தனைகள் இல்லை."));
        foreach(var s in summaries)
        {
            long income=s.Num("maintenance")+s.Num("otherIncome");
            Add(Card(Label(s.Id,18,Dark,true),
                Grid2(Metric(T("Income","வரவு"),Money(income)),Metric(T("Expenses","செலவு"),Money(s.Num("expenses")),Red)),
                Label(T("Maintenance: ","பராமரிப்பு: ")+Money(s.Num("maintenance"))),
                Label(T("Other income: ","பிற வரவு: ")+Money(s.Num("otherIncome"))),
                Label(T("Opening balance entered: ","தொடக்க இருப்பு: ")+Money(s.Num("opening"))),
                Label(T("Net movement: ","நிகர மாற்றம்: ")+Money(income+s.Num("opening")-s.Num("expenses")),15,Teal,true)));
        }
        if(Finance)Add(Button(T("Reports & export","அறிக்கைகள் ஏற்றுமதி"),Reports,false));
    }
    private async Task Expenses()
    {
        var entries=await db.List("expenses");
        var custom=(await db.List("categories")).GroupBy(x=>x.Str("name")).ToDictionary(g=>g.Key,g=>g.First().Str("tamil"));
        Nav(T("Expenses","செலவுகள்"),Expenses);
        Add(Heading(T("Expense ledger","செலவு கணக்கு")),Button(T("Add expense","செலவு பதிவு"),()=>CashFlowForm(true)));
        if(entries.Count==0)Empty(T("No expenses recorded.","செலவுகள் பதிவு செய்யப்படவில்லை."));
        foreach(var e in entries.OrderByDescending(x=>x.Str("date")).ThenByDescending(x=>x.Stamp("createdAt")))
            Add(Card(Label(tamil && custom.TryGetValue(e.Str("category"),out var translated)?translated:Category(e.Str("category")),17,Dark,true),Label(Money(e.Num("amount")),20,Red,true),
                Caption(e.Str("date")+" · "+Method(e.Str("method"))),Label(e.Str("payee")),Caption(e.Str("note")),Caption(e.Str("reference"))));
    }
    private async Task OtherIncome()
    {
        var entries=await db.List("income");
        Nav(T("Other income","பிற வரவு"),OtherIncome);
        Add(Heading(T("Other income & opening balance","பிற வரவு மற்றும் தொடக்க இருப்பு")),Button(T("Add income","வரவு பதிவு"),()=>CashFlowForm(false)),
            Caption(T("Enter opening balances only once for each cash or bank account before starting routine entries.","வழக்கமான பதிவுகளுக்கு முன் ஒவ்வொரு ரொக்க/வங்கி கணக்கிற்கும் தொடக்க இருப்பை ஒருமுறை மட்டும் பதிவு செய்யவும்.")));
        if(entries.Count==0)Empty(T("No other income recorded.","பிற வரவு பதிவு இல்லை."));
        foreach(var e in entries.OrderByDescending(x=>x.Str("date")))Add(Card(Label(Category(e.Str("category")),17,Dark,true),
            Label(Money(e.Num("amount")),19,Teal,true),Caption(e.Str("date")+" · "+Method(e.Str("method"))),Caption(e.Str("note")),Caption(e.Str("reference"))));
    }
    private async Task CashFlowForm(bool expense,Doc? employee=null)
    {
        var choices=expense?defaultCategories.Select(c=>new Choice(c.En,T(c.En,c.Ta))).ToList():new List<Choice>{new("Other income",T("Other income","பிற வரவு")),new("Opening balance",T("Opening balance","தொடக்க இருப்பு"))};
        if(expense)
        {
            var custom=await db.List("categories");
            foreach(var c in custom.OrderBy(x=>x.Str("name")))if(!choices.Any(x=>x.Value==c.Str("name")))choices.Add(new(c.Str("name"),T(c.Str("name"),c.Str("tamil"))));
        }
        var category=Picker(choices,employee==null?"":(employee.Str("type") switch {"Maid"=>"Maid salary","Security"=>"Security salary",_=>"Staff salary"}));
        var amount=Entry("1500",employee==null?"":(employee.Num("salary")/100m).ToString("0.00",CultureInfo.InvariantCulture),keyboard:Keyboard.Numeric);
        var method=Methods();var date=DateInput();
        var payee=Entry(T("Person / vendor","நபர் / விற்பனையாளர்"),employee?.Str("name")??"");
        var note=Entry(T("Description","விவரம்"),max:300);var reference=Entry(T("Bill / reference number","ரசீது / பரிவர்த்தனை எண்"),max:40);
        Nav(expense?T("Add expense","செலவு பதிவு"):T("Add income","வரவு பதிவு"),()=>CashFlowForm(expense,employee));
        Add(Heading(expense?T("Record expense","செலவு பதிவு"):T("Record other income","பிற வரவு பதிவு")),
            Card(Field(T("Category","வகை"),category),Field(T("Amount (₹)","தொகை (₹)"),amount),Field(T("Date","தேதி"),date),
            Field(T("Method","முறை"),method)));
        if(expense)Add(Card(Field(T("Paid to","பெற்றவர்"),payee)));
        Add(Card(Field(T("Description / salary month","விவரம் / சம்பள மாதம்"),note),Field(T("Bill / reference number","ரசீது / பரிவர்த்தனை எண்"),reference),
            Button(T("Save transaction","பரிவர்த்தனையை சேமி"),async()=>{
                long a=Ledger.Paise(amount.Text);var cat=Selected(category);var m=Selected(method);
                if(!await Confirm(T("Save ","சேமிக்கவும்: ")+Category(cat)+" · "+Money(a)+"?"))return;
                await service.RecordCashFlow(expense,a,PickedDate(date),m,cat,payee.Text?.Trim()??"",note.Text?.Trim()??"",reference.Text?.Trim()??"");
                if(expense)await Expenses();else await OtherIncome();
            })));
    }
    private async Task Flats()
    {
        var flats=await db.List("flats");
        Nav(T("Flats","வீடுகள்"),Flats);
        Add(Heading(T("Manage flats","வீடுகளை நிர்வகி")),Caption(T("Enter the actual 10 flat numbers and each flat's monthly maintenance.","உண்மையான 10 வீட்டு எண்கள் மற்றும் மாதாந்திர கட்டணத்தை சேர்க்கவும்.")),Button(T("Add flat","வீடு சேர்க்க"),()=>FlatForm()));
        if(flats.Count==0)Empty(T("No flats registered.","வீடுகள் பதிவு செய்யப்படவில்லை."));
        foreach(var f in flats.OrderBy(x=>x.Id))Add(Card(Label(f.Id+"  ·  "+f.Str("label"),19,Dark,true),Label(Money(f.Num("maintenance"))+" / "+T("month","மாதம்"),16,Teal),Caption(T("From ","தொடக்கம் ")+f.Str("startMonth")+" · "+(f.Bool("active")?T("Active","செயலில்"):T("Inactive","செயலற்றது"))),
            Button(T("Edit","திருத்து"),()=>FlatForm(f),false)));
    }
    private Task FlatForm(Doc? f=null)
    {
        var number=Entry("A101",f?.Id??"",max:20);number.IsEnabled=f==null;
        var label=Entry("A101",f?.Str("label")??"",max:50);
        var fee=Entry("1500",f==null?"":(f.Num("maintenance")/100m).ToString("0.00",CultureInfo.InvariantCulture),keyboard:Keyboard.Numeric);
        var start=Entry("YYYY-MM",f?.Str("startMonth")??Ledger.Month(Ledger.Today),max:7);start.IsEnabled=f==null;
        var active=new Switch{IsToggled=f?.Bool("active")??true,OnColor=Teal};
        Nav(T("Flat details","வீட்டு விவரம்"),()=>FlatForm(f));
        Add(Heading(f==null?T("Add flat","வீடு சேர்க்க"):T("Edit flat","வீட்டை திருத்து")),
            Card(Field(T("Flat number (unique)","வீட்டு எண் (தனித்துவம்)"),number),Field(T("Display name","காட்சி பெயர்"),label),
            Field(T("Monthly maintenance (₹)","மாதாந்திர பராமரிப்பு (₹)"),fee),Field(T("First charge month","முதல் கட்டண மாதம்"),start),
            Field(T("Active","செயலில்"),active),Caption(T("Changes to monthly maintenance apply only to dues not yet generated. Existing dues remain unchanged.","மாதக் கட்டண மாற்றம் உருவாக்கப்படாத கட்டணங்களுக்கு மட்டுமே பொருந்தும். பழைய கட்டணங்கள் மாறாது.")),
            Button(T("Save flat","வீட்டை சேமி"),async()=>{
                string id=Ledger.FlatId(number.Text),name=Required(label);long amount=Ledger.Paise(fee.Text);
                string month=Required(start);var first=Ledger.ParseMonth(month);
                if(first>Ledger.ParseMonth(Ledger.Month(Ledger.Today)))throw new FirebaseException(T("Start month cannot be in the future.","தொடக்க மாதம் எதிர்காலத்தில் இருக்க முடியாது."));
                // Avoid accidental large backfills. Intentional multi-year imports can be done on the trusted admin computer.
                if(f==null&&first<Ledger.Today.AddYears(-2).AddDays(1-Ledger.Today.Day))throw new FirebaseException(T("Start month must be within the last two years.","தொடக்க மாதம் கடந்த இரண்டு ஆண்டுகளுக்குள் இருக்க வேண்டும்."));
                var data=new Dictionary<string,object>{{"label",name},{"maintenance",amount},{"active",active.IsToggled}};
                if(f==null){data["startMonth"]=month;await db.Commit(db.Create("flats",id,service.Created(data)));}
                else{await service.GenerateDues();await db.Commit(db.Update("flats",id,data));}
                await service.GenerateDues();await Flats();
            })));
        return Task.CompletedTask;
    }
    private async Task Users()
    {
        var users=await db.List("users");Nav(T("Users","பயனர்கள்"),Users);
        Add(Heading(T("Manage users","பயனர் நிர்வாகம்")),Button(T("Create user","பயனர் உருவாக்கு"),()=>UserForm()),
            Caption(T("Only Admin can authorize apartment access. Password resets are handled through the trusted Firebase admin tool.","நிர்வாகி மட்டுமே குடியிருப்பு அணுகலை வழங்குவார். கடவுச்சொல் மீட்டமைப்பு பாதுகாப்பான Firebase கருவி மூலம் செய்யப்படும்.")));
        foreach(var u in users.OrderBy(x=>x.Str("name")))
            Add(Card(Label(u.Str("name"),19,Dark,true),Label(u.Str("phone")+" · "+Role(u.Str("role"))),
                Caption((u.Str("flatId")==""?"—":u.Str("flatId"))+" · "+(u.Bool("active")?T("Active","செயலில்"):T("Inactive","செயலற்றது"))),
                Button(T("Edit user","பயனரை திருத்து"),()=>UserForm(u),false)));
    }
    private async Task UserForm(Doc? u=null)
    {
        var flats=await db.List("flats");
        var name=Entry(T("Full name","முழுப் பெயர்"),u?.Str("name")??"");
        var phone=Entry("9876543210",u?.Str("phone")??"",keyboard:Keyboard.Telephone,max:18);phone.IsEnabled=u==null;
        var password=Entry(T("Temporary password","தற்காலிக கடவுச்சொல்"),secret:true,max:128);
        var role=Picker(new[]{"Resident","Treasurer","Admin"}.Select(r=>new Choice(r,Role(r))),u?.Str("role")??"Resident");
        var flatChoices=new List<Choice>{new("",T("No flat","வீடு இல்லை"))};
        flatChoices.AddRange(flats.OrderBy(x=>x.Id).Select(x=>new Choice(x.Id,x.Id+" — "+x.Str("label"))));
        var flat=Picker(flatChoices,u?.Str("flatId")??"");
        var active=new Switch{IsToggled=u?.Bool("active")??true,OnColor=Teal};
        if(u?.Id==db.Uid){role.IsEnabled=false;active.IsEnabled=false;}
        Nav(T("User details","பயனர் விவரம்"),()=>UserForm(u));
        Add(Heading(u==null?T("Create user","பயனர் உருவாக்கு"):T("Edit user","பயனரை திருத்து")),Card(Field(T("Name","பெயர்"),name),Field(T("Mobile number","கைபேசி எண்"),phone),
            Field(T("Role","பங்கு"),role),Field(T("Flat","வீடு"),flat),Field(T("Active","செயலில்"),active)));
        if(u==null)Add(Card(Field(T("Temporary password (8+ characters)","தற்காலிக கடவுச்சொல் (8+ எழுத்துகள்)"),password),Caption(T("Share the password privately. Ask the user to change it on first login.","கடவுச்சொல்லை தனிப்பட்ட முறையில் பகிரவும். முதல் உள்நுழைவில் மாற்றச் சொல்லவும்."))));
        Add(Button(T("Save user","பயனரை சேமி"),async()=>{
            var f=Selected(flat);var r=Selected(role);string n=Required(name),p=Firebase.Phone(Required(phone));
            if(r=="Resident"&&f=="")throw new FirebaseException(T("Assign a flat to every resident.","ஒவ்வொரு குடியிருப்பாளருக்கும் வீடு ஒதுக்கவும்."));
            var fields=new Dictionary<string,object>{{"name",n},{"role",r},{"flatId",f},{"active",active.IsToggled}};
            if(u==null)
            {
                var pw=Required(password);if(pw.Length<8)throw new FirebaseException(T("Password needs at least 8 characters.","கடவுச்சொல்லுக்கு குறைந்தது 8 எழுத்துகள் தேவை."));
                if(!initialized)throw new FirebaseException("Firebase is not initialized.");
                var uid=await db.CreateAuthUser(p,pw);fields["phone"]=p;
                try{await db.Commit(db.Create("users",uid,service.Created(fields)));}
                catch{await Notice(T("Authentication account may have been created, but authorization was not confirmed. Do not retry registration blindly. Ask the Firebase administrator to link the user using the setup tool. UID: ","அங்கீகாரம் உறுதியாகவில்லை. Firebase நிர்வாகியை அணுகவும். UID: ")+uid);throw;}
                password.Text="";
            }
            else await db.Commit(db.Update("users",u.Id,fields));
            await Users();
        }));
    }
    private async Task Employees()
    {
        var employees=await db.List("employees");
        Nav(T("Employees","பணியாளர்கள்"),Employees);
        Add(Heading(T("Employee management","பணியாளர் நிர்வாகம்")),Button(T("Add employee","பணியாளர் சேர்க்க"),()=>EmployeeForm()));
        if(employees.Count==0)Empty(T("Add maid, security or other staff and their monthly salary.","பணிப்பெண், பாதுகாவலர் அல்லது பிற பணியாளர்களையும் சம்பளத்தையும் சேர்க்கவும்."));
        foreach(var e in employees.OrderBy(x=>x.Str("name")))Add(Card(Label(e.Str("name"),19,Dark,true),Caption(EmployeeType(e.Str("type"))+" · "+(e.Bool("active")?T("Active","செயலில்"):T("Inactive","செயலற்றது"))),
            Label(Money(e.Num("salary"))+" / "+T("month","மாதம்"),16,Teal),Grid2(Button(T("Record salary","சம்பளம் பதிவு"),()=>CashFlowForm(true,e)),Button(T("Edit","திருத்து"),()=>EmployeeForm(e),false))));
    }
    private string EmployeeType(string s)=>s switch {"Maid"=>T("Maid","பணிப்பெண்"),"Security"=>T("Security","பாதுகாவலர்"),_=>T("Other staff","பிற பணியாளர்")};
    private Task EmployeeForm(Doc? e=null)
    {
        var name=Entry(T("Employee name","பணியாளர் பெயர்"),e?.Str("name")??"");
        var type=Picker(new[]{"Maid","Security","Other"}.Select(x=>new Choice(x,EmployeeType(x))),e?.Str("type")??"Maid");
        var salary=Entry("3000",e==null?"":(e.Num("salary")/100m).ToString("0.00",CultureInfo.InvariantCulture),keyboard:Keyboard.Numeric);
        var active=new Switch{IsToggled=e?.Bool("active")??true,OnColor=Teal};
        Nav(T("Employee details","பணியாளர் விவரம்"),()=>EmployeeForm(e));
        Add(Heading(T("Employee details","பணியாளர் விவரம்")),Card(Field(T("Name","பெயர்"),name),Field(T("Type","வகை"),type),Field(T("Monthly salary (₹)","மாத சம்பளம் (₹)"),salary),Field(T("Active","செயலில்"),active),
            Button(T("Save employee","பணியாளரை சேமி"),async()=>{
                var data=new Dictionary<string,object>{{"name",Required(name)},{"type",Selected(type)},{"salary",Ledger.Paise(salary.Text)},{"active",active.IsToggled}};
                if(e==null)await db.Commit(db.Create("employees",Ledger.NewId(),service.Created(data)));
                else await db.Commit(db.Update("employees",e.Id,data));
                await Employees();
            })));return Task.CompletedTask;
    }
    private async Task Categories()
    {
        var custom=await db.List("categories");
        Nav(T("Expense categories","செலவு வகைகள்"),Categories);
        Add(Heading(T("Expense categories","செலவு வகைகள்")),Button(T("Add category","வகை சேர்க்க"),()=>CategoryForm()),
            Card(Label(T("Default categories","இயல்புநிலை வகைகள்"),17,Dark,true),Caption(string.Join(" · ",defaultCategories.Select(c=>T(c.En,c.Ta))))));
        foreach(var c in custom.OrderBy(x=>x.Str("name")))Add(Card(Label(T(c.Str("name"),c.Str("tamil")),17,Dark,true),Caption(c.Str("name")+" / "+c.Str("tamil"))));
    }
    private Task CategoryForm()
    {
        var en=Entry("Painting");var ta=Entry("வண்ணம் பூசுதல்");
        Nav(T("Add category","வகை சேர்க்க"),CategoryForm);
        Add(Heading(T("Add expense category","செலவு வகை சேர்க்க")),Card(Field("English",en),Field("தமிழ்",ta),
            Button(T("Save category","வகையை சேமி"),async()=>{
                string name=Required(en),translation=Required(ta);
                if(defaultCategories.Any(x=>x.En.Equals(name,StringComparison.OrdinalIgnoreCase))||(await db.List("categories")).Any(x=>x.Str("name").Equals(name,StringComparison.OrdinalIgnoreCase)))throw new FirebaseException(T("Category already exists.","வகை ஏற்கனவே உள்ளது."));
                await db.Commit(db.Create("categories",Ledger.NewId(),service.Created(new(){{"name",name},{"tamil",translation}})));
                await Categories();
            })));return Task.CompletedTask;
    }
    private async Task Settings()
    {
        var existing=await db.Get("settings","general");
        var upi=Entry("apartment@bank",existing?.Str("upiId")??"");var payee=Entry("MangalRam",existing?.Str("payee")??"MangalRam");
        Nav(T("UPI settings","UPI அமைப்புகள்"),Settings);
        Add(Heading(T("Apartment payment details","குடியிருப்பு கட்டண விவரம்")),Card(Field(T("Apartment UPI ID","குடியிருப்பு UPI முகவரி"),upi),Field(T("Account holder name","கணக்கு உரிமையாளர் பெயர்"),payee),
            Caption(T("Use the correct apartment bank account. Residents will send payments to this UPI ID.","சரியான குடியிருப்பு வங்கி கணக்கைப் பயன்படுத்தவும். குடியிருப்பாளர்கள் இந்த UPI முகவரிக்கு பணம் அனுப்புவர்.")),
            Button(T("Save settings","அமைப்புகளை சேமி"),async()=>{
                string id=Required(upi);
                if(!Regex.IsMatch(id,@"^[A-Za-z0-9._-]+@[A-Za-z0-9.-]+$"))throw new FirebaseException(T("Invalid UPI ID.","தவறான UPI முகவரி."));
                string n=Required(payee);
                if(!await Confirm(T("Confirm new apartment payment destination: ","புதிய கட்டண முகவரியை உறுதிசெய்க: ")+id))return;
                var fields=new Dictionary<string,object>{{"upiId",id},{"payee",n}};
                if(existing==null)await db.Commit(db.Create("settings","general",service.Created(fields)));else await db.Commit(db.Update("settings","general",fields));
                await Notice(T("Settings saved.","அமைப்புகள் சேமிக்கப்பட்டன."));await Menu();
            })));
    }
    private Task ChangePassword()
    {
        var old=Entry(secret:true,max:128);var newer=Entry(secret:true,max:128);var repeat=Entry(secret:true,max:128);
        Nav(T("Change password","கடவுச்சொல் மாற்று"),ChangePassword);
        Add(Heading(T("Change password","கடவுச்சொல்லை மாற்று")),Card(Field(T("Current password","தற்போதைய கடவுச்சொல்"),old),
            Field(T("New password (8+ characters)","புதிய கடவுச்சொல் (8+ எழுத்துகள்)"),newer),Field(T("Confirm new password","புதிய கடவுச்சொல்லை உறுதிப்படுத்து"),repeat),
            Button(T("Update password","கடவுச்சொல்லை புதுப்பி"),async()=>{
                if(newer.Text!=repeat.Text)throw new FirebaseException(T("Passwords do not match.","கடவுச்சொற்கள் பொருந்தவில்லை."));
                await db.ChangePassword(Required(old),Required(newer),me!.Str("phone"));await Notice(T("Password changed.","கடவுச்சொல் மாற்றப்பட்டது."));await Menu();
            })));return Task.CompletedTask;
    }
    private async Task ShareFile(string name,string text,string mime)
    {
        string dir=Path.Combine(FileSystem.CacheDirectory,"exports");Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,name);
        await File.WriteAllTextAsync(path,text,new UTF8Encoding(true));
        await Share.Default.RequestAsync(new ShareFileRequest { Title=name, File=new Microsoft.Maui.ApplicationModel.DataTransfer.ShareFile(path,mime) });
    }
    private Task Reports()
    {
        Nav(T("Reports","அறிக்கைகள்"),Reports);
        Add(Heading(T("Reports and backup","அறிக்கைகள் மற்றும் காப்பு")),
            Card(Label(T("Flat-wise maintenance","வீடு வாரியாக பராமரிப்பு"),18,Dark,true),Caption(T("All recorded dues, applied payments, pending and advance. Opens in Excel or Google Sheets.","கட்டணம், செலுத்திய தொகை, நிலுவை, முன்பணம். Excel அல்லது Google Sheets-ல் திறக்கலாம்.")),
                Button(T("Export maintenance CSV","பராமரிப்பு CSV ஏற்றுமதி"),ExportMaintenance)),
            Card(Label(T("Financial transactions","நிதிப் பரிவர்த்தனைகள்"),18,Dark,true),Caption(T("Maintenance, other income, opening balances and expenses with dates and references.","பராமரிப்பு, பிற வரவு, தொடக்க இருப்பு, செலவுகள் மற்றும் தேதிகள்.")),
                Button(T("Export transaction CSV","பரிவர்த்தனை CSV ஏற்றுமதி"),ExportTransactions)),
            Card(Label(T("Monthly account totals","மாதாந்திர கணக்கு"),18,Dark,true),Button(T("Export monthly CSV","மாதாந்திர CSV ஏற்றுமதி"),ExportMonthly)));
        if(Admin)Add(Card(Label(T("Database data export","தரவுத்தள ஏற்றுமதி"),18,Dark,true),Caption(T("Private JSON export of application data; excludes authentication passwords. Store it securely.","தனிப்பட்ட JSON காப்பு; கடவுச்சொற்கள் இதில் இல்லை. பாதுகாப்பாக சேமிக்கவும்.")),Button(T("Export data JSON","JSON தரவு ஏற்றுமதி"),ExportBackup,false)));
        return Task.CompletedTask;
    }
    private static string Rupees(long paise)=>(paise/100m).ToString("0.00",CultureInfo.InvariantCulture);
    private static string Row(params string[] fields)=>string.Join(",",fields.Select(Ledger.Csv))+"\r\n";
    private async Task ExportMaintenance()
    {
        var flats=await db.List("flats");var dues=await db.List("dues");var payments=await db.List("payments");
        var csv=new StringBuilder(Row("Flat","Month","Charge INR","Applied INR","Outstanding INR","Advance INR"));
        foreach(var f in flats.OrderBy(x=>x.Id))
        {
            var ds=dues.Where(x=>x.Str("flatId")==f.Id).ToList();var ps=payments.Where(x=>x.Str("flatId")==f.Id).ToList();
            foreach(var r in Ledger.Allocate(ds,ps))csv.Append(Row(f.Id,r.Month,Rupees(r.Charge),Rupees(r.Applied),Rupees(r.Pending),""));
            csv.Append(Row(f.Id,"ADVANCE","","","",Rupees(Ledger.Advance(ds,ps))));
        }
        await ShareFile("maintenance-"+Ledger.Date(Ledger.Today)+".csv",csv.ToString(),"text/csv");
    }
    private async Task ExportTransactions()
    {
        var entries=new List<(string Type,Doc Data)>();
        foreach(var col in new[]{"payments","income","expenses"})entries.AddRange((await db.List(col)).Select(x=>(col,x)));
        var csv=new StringBuilder(Row("ID","Date","Type","Flat","Category","Payee","Income INR","Expense INR","Method","Reference","Note","Created by","Created UTC"));
        foreach(var (type,d) in entries.OrderBy(x=>x.Data.Str("date")).ThenBy(x=>x.Data.Stamp("createdAt")))
            csv.Append(Row(d.Id,d.Str("date"),type,d.Str("flatId"),type=="payments"?"Maintenance":d.Str("category"),d.Str("payee"),
                type!="expenses"?Rupees(d.Num("amount")):"",type=="expenses"?Rupees(d.Num("amount")):"",d.Str("method"),d.Str("reference"),d.Str("note"),d.Str("createdBy"),d.Stamp("createdAt")));
        await ShareFile("transactions-"+Ledger.Date(Ledger.Today)+".csv",csv.ToString(),"text/csv");
    }
    private async Task ExportMonthly()
    {
        var summaries=await db.List("summaries");var csv=new StringBuilder(Row("Month","Maintenance INR","Other income INR","Opening INR","Expense INR","Cash in INR","Cash out INR","Bank in INR","Bank out INR"));
        foreach(var s in summaries.OrderBy(x=>x.Id))csv.Append(Row(s.Id,Rupees(s.Num("maintenance")),Rupees(s.Num("otherIncome")),Rupees(s.Num("opening")),Rupees(s.Num("expenses")),Rupees(s.Num("cashIn")),Rupees(s.Num("cashOut")),Rupees(s.Num("bankIn")),Rupees(s.Num("bankOut"))));
        await ShareFile("monthly-"+Ledger.Date(Ledger.Today)+".csv",csv.ToString(),"text/csv");
    }
    private async Task ExportBackup()
    {
        var data=new Dictionary<string,object>();
        foreach(var collection in new[]{"users","flats","dues","payments","expenses","income","upiRequests","summaries","summaryLinks","categories","employees","settings"})
            data[collection]=(await db.List(collection)).ToDictionary(x=>x.Id,x=>x.Fields);
        await ShareFile("mangalram-data-"+Ledger.Date(Ledger.Today)+".json",JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true}),"application/json");
    }
}
