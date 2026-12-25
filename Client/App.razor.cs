using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Text.Json;
using Uvr;
using static Uvr.Catalog;
namespace Client;
public partial class App
{
    [Inject] public IJSRuntime JS {get;set;}=default!;
    const string Key="uvr.db.1";
    Registry db=new();
    Account? user;
    string login="", password="", error="", notice="", personSearch="";
    bool dark, ready, busy, filters, editing, creating, confirm;
    int page;
    int fileVersion;
    readonly string[] pages=["Обзор","Мероприятия","Календарь","Участники","Отчёты","Настройки"];
    static readonly string[] Months=["Январь","Февраль","Март","Апрель","Май","Июнь","Июль","Август","Сентябрь","Октябрь","Ноябрь","Декабрь"];
    internal static readonly string[] Colors=["#6657e9","#23b99c","#f6ae45","#ef7593","#59a3ef"];
    static DateOnly Today=>DateOnly.FromDateTime(DateTime.Today);
    DateOnly month=new(Today.Year,Today.Month,1);
    DateOnly? picked;
    Filter filter=new();
    Activity? card;
    List<Activity> Selection=>db.Events.Where(filter.Matches).OrderByDescending(e=>e.Day).ToList();
    bool Student=>user?.Role==Role.Student;
    static string Short(DateOnly d)=>d.ToString("dd.MM.yyyy");
    static string Color(string area)=>Colors[Array.IndexOf(Areas,area)];
    static string Name(string login)=>Users.First(u=>u.Login==login).Name;
    protected override async Task OnInitializedAsync()
    {
        try {
            dark=await JS.InvokeAsync<string>("localStorage.getItem","uvr.theme")=="dark";
            var data=await JS.InvokeAsync<string?>("localStorage.getItem",Key);
            db=data==null?Demo.Create(Today):JsonSerializer.Deserialize<Registry>(data)??throw new InvalidDataException();
            if(data==null) await Store();
            ready=true;
        } catch {error="Не удалось открыть локальную базу. Проверьте доступ к хранилищу.";}
    }
    async Task SignIn()
    {
        if(busy||!ready)return;
        busy=true;
        try {
            string id=login.Trim().ToLowerInvariant();
            var hash=await JS.InvokeAsync<string>("uvr.hash",id,password);
            user=Users.SingleOrDefault(u=>u.Login==id&&u.Hash==hash);
            error=user==null?"Проверьте логин и пароль":"";
        }catch {error="Обновите системный WebView для работы с Web Crypto.";}
        finally {password="";busy=false;}
    }
    void Logout(){Go(0);Reset();login="";user=null;}
    void Reset(){filter=new();picked=null;personSearch="";month=new(Today.Year,Today.Month,1);}
    async Task Theme()
    {
        dark=!dark;
        try{await JS.InvokeVoidAsync("localStorage.setItem","uvr.theme",dark?"dark":"light");}
        catch{error="Тему не удалось сохранить";}
    }
    void Go(int i)
    {
        Close();page=i;notice="";picked=null;filters=false;
        _=JS.InvokeVoidAsync("uvr.top");
    }
    void Close(){card=null;editing=confirm=creating=false;error="";notice="";}
    void Open(Activity e){Close();card=e;}
    void Edit(Activity? e=null)
    {
        Close();editing=true;creating=e==null;
        card=e==null?new Activity{Manager=user!.Login,Day=picked??Today}:e with {Helpers=[..e.Helpers]};
    }
    ValueTask Store()=>JS.InvokeVoidAsync("localStorage.setItem",Key,JsonSerializer.Serialize(db));
    async Task Commit(Func<string> action,bool stay=false)
    {
        if(busy)return;
        busy=true;notice=error="";
        var snapshot=JsonSerializer.Serialize(db);
        try {
            string message=action();
            await Store();
            if(!stay) Close();
            notice=message;
        }
        catch(Exception ex){
            db=JsonSerializer.Deserialize<Registry>(snapshot)!;
            if(!editing && card!=null) card=db.Events.Single(x=>x.Id==card.Id);
            error=ex is InvalidOperationException?ex.Message:"Сохранить не удалось. Проверьте свободное место.";
        }finally{busy=false;}
    }
    Task Save()=>Commit(()=>{db.Save(user!,card!,creating);return filter.Matches(card!)?"Мероприятие сохранено":"Сохранено. Сбросьте фильтры для просмотра.";});
    Task Delete()=>Commit(()=>{db.Delete(user!,card!.Id);return "Мероприятие удалено";});
    async Task Import(InputFileChangeEventArgs args)
    {
        var current=card;
        notice=error="";
        try{
            var f=args.File;
            if(f.Size>2097152 || !f.Name.EndsWith(".xlsx",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Выберите XLSX до 2 МБ");
            using var buffer=new MemoryStream();
            await using var stream=f.OpenReadStream(2097152);
            await stream.CopyToAsync(buffer);
            if(card!=current||current==null)return;
            var rows=Excel.Read(buffer.ToArray());
            await Commit(()=>{
                int n=db.Import(user!,current.Id,rows);
                return $"Добавлено {n} · повторов {rows.Count-n}";
            },true);
        }catch(InvalidDataException ex){error=ex.Message;}
        catch{error="Не удалось прочитать файл. Заполните шаблон и повторите импорт.";}
        finally{fileVersion++;}
    }
    async Task Download(bool template)
    {
        try{
            if(Student || user==null)return;
            await JS.InvokeVoidAsync("uvr.save",template?"UVR-template.xlsx":"UVR-report.xlsx",template?Excel.Template():Excel.Report(Selection));
        }catch{error="Ошибка выгрузки XLSX";}
    }
}
