using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MangalRam;

public sealed class FirebaseException(string message) : Exception(message) { }
public sealed record Session(string Uid, string Token, string RefreshToken, DateTimeOffset Expires);
public sealed record Doc(string Id, JsonElement Fields)
{
    private JsonElement Value(string key, string type) =>
        Fields.TryGetProperty(key, out var v) && v.TryGetProperty(type, out var p) ? p : default;
    public string Str(string key) { var v = Value(key,"stringValue"); return v.ValueKind == JsonValueKind.String ? v.GetString()! : ""; }
    public long Num(string key) { var v = Value(key,"integerValue"); return v.ValueKind != JsonValueKind.Undefined && long.TryParse(v.ToString(), out var n) ? n : 0; }
    public bool Bool(string key) => Value(key,"booleanValue").ValueKind == JsonValueKind.True;
    public string Stamp(string key) { var v = Value(key,"timestampValue"); return v.ValueKind == JsonValueKind.String ? v.GetString()! : ""; }
    public static Doc Parse(JsonElement data) => new(data.GetProperty("name").GetString()!.Split('/').Last(), data.GetProperty("fields").Clone());
}
public sealed class Firebase
{
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(35) };
    private readonly SemaphoreSlim refreshLock = new(1,1);
    private string project = "", key = "";
    public Session? Current { get; private set; }
    public string Uid => Current?.Uid ?? throw new FirebaseException("Sign in first.");
    private string Root => $"projects/{project}/databases/(default)/documents";
    private string Base => $"https://firestore.googleapis.com/v1/{Root}";
    public async Task Initialize()
    {
        using var stream = await FileSystem.OpenAppPackageFileAsync("firebase-config.json");
        using var config = await JsonDocument.ParseAsync(stream);
        project = config.RootElement.GetProperty("projectId").GetString()!.Trim();
        key = config.RootElement.GetProperty("apiKey").GetString()!.Trim();
        if (!Regex.IsMatch(project, "^[a-z][a-z0-9-]{4,50}$") || !key.StartsWith("AIza"))
            throw new FirebaseException("Firebase is not configured. Set projectId and apiKey in firebase-config.json and rebuild.");
    }
    public static string Phone(string input)
    {
        var cleaned = Regex.Replace(input.Trim(), @"[\s-]+", "");
        if (cleaned.StartsWith("+91")) cleaned = cleaned[3..];
        if (!Regex.IsMatch(cleaned, "^[6-9][0-9]{9}$")) throw new FirebaseException("Enter a valid 10-digit Indian mobile number.");
        return cleaned;
    }
    private static string Email(string phone) => Phone(phone) + "@mangalram.example";
    private static string ReadString(JsonElement obj, string k) => obj.GetProperty(k).GetString()!;
    private static async Task<JsonElement> Read(HttpResponseMessage res)
    {
        var raw = await res.Content.ReadAsStringAsync();
        JsonElement data;
        try { using var json = JsonDocument.Parse(raw); data = json.RootElement.Clone(); }
        catch (JsonException) { throw new FirebaseException($"Unexpected server response ({(int)res.StatusCode})."); }
        if (!res.IsSuccessStatusCode)
        {
            var msg = data.TryGetProperty("error",out var err) && err.ValueKind == JsonValueKind.Object && err.TryGetProperty("message",out var m)
                ? m.ToString() : res.StatusCode.ToString();
            throw new FirebaseException(msg);
        }
        return data;
    }
    private async Task<JsonElement> Auth(string action, object body)
    {
        using var res = await http.PostAsync($"https://identitytoolkit.googleapis.com/v1/accounts:{action}?key={Uri.EscapeDataString(key)}",
            JsonBody(body));
        return await Read(res);
    }
    private static Session ParseSession(JsonElement j) => new(ReadString(j,"localId"), ReadString(j,"idToken"),
        ReadString(j,"refreshToken"), DateTimeOffset.UtcNow.AddSeconds(int.Parse(ReadString(j,"expiresIn"),CultureInfo.InvariantCulture)-90));
    public async Task SignIn(string phone, string password)
    {
        Current = null;
        Current = ParseSession(await Auth("signInWithPassword",new { email=Email(phone),password,returnSecureToken=true }));
    }
    public async Task<string> CreateAuthUser(string phone, string password)
    {
        if (password.Length < 8) throw new FirebaseException("Use a password of at least 8 characters.");
        // Secondary sign-up REST request; never replaces the current administrator's session.
        var j = await Auth("signUp",new { email=Email(phone),password,returnSecureToken=true });
        return ReadString(j,"localId");
    }
    public async Task ChangePassword(string oldPassword, string newPassword, string phone)
    {
        if (newPassword.Length < 8) throw new FirebaseException("Use a password of at least 8 characters.");
        var fresh = ParseSession(await Auth("signInWithPassword",new { email=Email(phone),password=oldPassword,returnSecureToken=true }));
        if (fresh.Uid != Uid) throw new FirebaseException("Account mismatch.");
        Current = ParseSession(await Auth("update",new { idToken=fresh.Token,password=newPassword,returnSecureToken=true }));
    }
    public void SignOut() => Current = null;
    private async Task<string> Token()
    {
        await refreshLock.WaitAsync();
        try
        {
            var s = Current ?? throw new FirebaseException("Sign in first.");
            if (s.Expires > DateTimeOffset.UtcNow) return s.Token;
            using var res = await http.PostAsync($"https://securetoken.googleapis.com/v1/token?key={Uri.EscapeDataString(key)}",
                new FormUrlEncodedContent(new Dictionary<string,string>{{"grant_type","refresh_token"},{"refresh_token",s.RefreshToken}}));
            var j = await Read(res);
            Current = new Session(ReadString(j,"user_id"),ReadString(j,"id_token"),ReadString(j,"refresh_token"),
                DateTimeOffset.UtcNow.AddSeconds(int.Parse(ReadString(j,"expires_in"),CultureInfo.InvariantCulture)-90));
            return Current.Token;
        }
        finally { refreshLock.Release(); }
    }
    private static StringContent JsonBody(object body) => new(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json");
    private async Task<JsonElement?> Call(HttpMethod method,string url,object? body=null,bool missingOk=false)
    {
        using var req = new HttpRequestMessage(method,url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer",await Token());
        if (body != null) req.Content = JsonBody(body);
        using var res = await http.SendAsync(req);
        if (missingOk && res.StatusCode == HttpStatusCode.NotFound) return null;
        return await Read(res);
    }
    private static string Valid(string id)
    {
        if (!Regex.IsMatch(id,"^[a-zA-Z0-9_-]{1,180}$")) throw new FirebaseException("Invalid document ID.");
        return id;
    }
    private string Name(string collection,string id) => $"{Root}/{Valid(collection)}/{Valid(id)}";
    public async Task<Doc?> Get(string collection,string id)
    {
        var data = await Call(HttpMethod.Get,$"{Base}/{Valid(collection)}/{Valid(id)}",missingOk:true);
        return data is null ? null : Doc.Parse(data.Value);
    }
    public async Task<List<Doc>> List(string collection,string? filter=null,string? value=null)
    {
        var query = new Dictionary<string,object> { ["from"] = new[] { new { collectionId=Valid(collection) } } };
        if (filter != null) query["where"] = new { fieldFilter = new { field = new { fieldPath=filter },op="EQUAL",value=new { stringValue=value } } };
        var result = await Call(HttpMethod.Post,Base+":runQuery",new { structuredQuery=query });
        return result!.Value.EnumerateArray().Where(x=>x.TryGetProperty("document",out _)).Select(x=>Doc.Parse(x.GetProperty("document"))).ToList();
    }
    private static object Val(object value) => value switch
    {
        string s => new { stringValue=s },
        bool b => new { booleanValue=b },
        long n => new { integerValue=n.ToString(CultureInfo.InvariantCulture) },
        int n => new { integerValue=n.ToString(CultureInfo.InvariantCulture) },
        _ => throw new ArgumentException("Unsupported Firestore field")
    };
    private static Dictionary<string,object> Fields(Dictionary<string,object> fields) => fields.ToDictionary(k=>k.Key,v=>Val(v.Value));
    public object Create(string collection,string id,Dictionary<string,object> fields) => new
    {
        update=new { name=Name(collection,id),fields=Fields(fields) },
        currentDocument=new { exists=false },
        updateTransforms=new[] { new { fieldPath="createdAt",setToServerValue="REQUEST_TIME" } }
    };
    public object Update(string collection,string id,Dictionary<string,object> fields) => new
    {
        update=new { name=Name(collection,id),fields=Fields(fields) },
        updateMask=new { fieldPaths=fields.Keys.ToArray() },
        currentDocument=new { exists=true }
    };
    public object[] IncrementSummary(string month,string kind,string id,Dictionary<string,long> increments)
    {
        string eventId=Guid.NewGuid().ToString("N");
        return [
            new {
                update=new { name=Name("summaries",month),fields=Fields(new(){["month"]=month,["lastEvent"]=eventId}) },
                updateMask=new { fieldPaths=new[]{"month","lastEvent"} },
                updateTransforms=increments.Select(k=>new { fieldPath=k.Key,increment=Val(k.Value) }).ToArray()
            },
            new {
                update=new { name=Name("summaryLinks",month),fields=Fields(new(){["event"]=eventId,["kind"]=kind,["entryId"]=id}) }
            }
        ];
    }
    public async Task Commit(params object[] writes) => _ = await Call(HttpMethod.Post,Base+":commit",new { writes });
}
