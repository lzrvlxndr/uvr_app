namespace Uvr;
public enum Role { Owner, Staff, Student }
public record Account(string Login, string Name, Role Role, string Hash);
public record Person(string Id, string Name, string Group);
public static class Catalog
{
    public static readonly Account[] Users = [
        new("admin","Мария Лебедева",Role.Owner,"yYfDHk2NUb8kIpllvQ8awkGfoaBBkTb7wut0bfjeIWI="),
        new("anna","Анна Белова",Role.Staff,"E/y9coNd1lRc+wHXySKnScOPwblI4BAf3405+t25XQM="),
        new("oleg","Олег Серов",Role.Staff,"mcvI9fBAEJonQSp/7i+Gv8R5/vLHJNhAiBnmDgx5FX8="),
        new("student","Дарья Орлова",Role.Student,"XmxoZH1M61aDE0i57pDq8wMxdvPom1Oghom7BrTf5MA=")
    ];
    public static IEnumerable<Account> Staff => Users.Where(u=>u.Role!=Role.Student);
    public static readonly string[] Areas = ["Культурно-массовое","Спортивное","Научное","Общественное","Патриотическое"];
    public static readonly string[] Types = ["Встреча","Турнир","Лекция","Фестиваль","Акция","Мастер-класс"];
    public static string Label(Role r)=> r switch { Role.Owner=>"Владелец", Role.Staff=>"Сотрудник", _=>"Студент" };
}
public record Activity
{
    public Guid Id {get;init;} = Guid.NewGuid();
    public string Title {get;set;} = "";
    public DateOnly Day {get;set;} = DateOnly.FromDateTime(DateTime.Today);
    public string Place {get;set;} = "";
    public string Area {get;set;} = Catalog.Areas[0];
    public string Kind {get;set;} = Catalog.Types[0];
    public bool External {get;set;}
    public string Manager {get;set;} = "admin";
    public List<string> Helpers {get;set;} = [];
    public List<Person> People {get;set;} = [];
}
public class Filter
{
    public DateOnly? From {get;set;}
    public DateOnly? Until {get;set;}
    public string Search {get;set;}="";
    public string Area {get;set;}="";
    public string Kind {get;set;}="";
    public string Scope {get;set;}="";
    public bool Valid => From is null || Until is null || From<=Until;
    public bool Matches(Activity e)=>Valid && (From is null || e.Day>=From) && (Until is null || e.Day<=Until)
        && (Area=="" || Area==e.Area) && (Kind=="" || Kind==e.Kind)
        && (Scope=="" || Scope==(e.External?"Внешнее":"Внутреннее"))
        && (e.Title+" "+e.Place).Contains(Search.Trim(),StringComparison.OrdinalIgnoreCase);
}
public record Totals(int Events,int Visits,int Reach)
{
    public static Totals Count(IEnumerable<Activity> events)
    {
        var list=events.ToList();
        return new(list.Count,list.Sum(e=>e.People.Count),
            list.SelectMany(e=>e.People).DistinctBy(p=>p.Id).Count());
    }
}
