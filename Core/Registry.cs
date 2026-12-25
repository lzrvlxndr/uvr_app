namespace Uvr;
public class Registry
{
    public List<Activity> Events {get;init;}=[];
    public bool CanEdit(Account u,Activity e)=>u.Role==Role.Owner ||
        u.Role==Role.Staff && (u.Login==e.Manager || e.Helpers.Contains(u.Login));
    public bool CanDelete(Account u,Activity e)=>u.Role==Role.Owner || u.Role==Role.Staff && u.Login==e.Manager;
    Activity Find(Guid id)=>Events.Single(e=>e.Id==id);
    static void Require(bool ok,string message="Недостаточно прав")
    {
        if(!ok) throw new InvalidOperationException(message);
    }
    public void Save(Account u,Activity draft,bool create)
    {
        var old=Events.SingleOrDefault(e=>e.Id==draft.Id);
        Require(create ? old==null && u.Role!=Role.Student : old!=null && CanEdit(u,old));
        if(u.Role!=Role.Owner) Require(draft.Manager==(old?.Manager??u.Login));
        if(old!=null && !CanDelete(u,old)) Require(old.Helpers.SequenceEqual(draft.Helpers));
        Require(Catalog.Staff.Any(a=>a.Login==draft.Manager) &&
            draft.Helpers.All(h=>h!=draft.Manager && Catalog.Staff.Any(a=>a.Login==h)),"Проверьте назначения");
        Require(draft.Title.Trim().Length is >0 and <=120 && draft.Place.Trim().Length is >0 and <=100,
            "Укажите название и площадку");
        Require(Catalog.Areas.Contains(draft.Area) && Catalog.Types.Contains(draft.Kind) &&
            draft.Day.Year is >=1900 and <=2100,"Проверьте дату, тип и направление");
        var saved=draft with {Title=draft.Title.Trim(), Place=draft.Place.Trim(),
            People=old?.People??[], Helpers=draft.Helpers.Distinct().ToList()};
        if(old==null) Events.Add(saved);
        else Events[Events.IndexOf(old)]=saved;
    }
    public void Delete(Account u,Guid id)
    {
        var e=Find(id);
        Require(CanDelete(u,e));
        Events.Remove(e);
    }
    public int Import(Account u, Guid id, IEnumerable<Person> rows)
    {
        var e=Find(id);
        Require(CanEdit(u,e));
        var known=Events.SelectMany(x=>x.People).DistinctBy(p=>p.Id).ToDictionary(p=>p.Id);
        var ids=e.People.Select(p=>p.Id).ToHashSet();
        List<Person> added=[];
        int line=1;
        foreach(var row in rows)
        {
            line++;
            var p=new Person(row.Id.Trim().ToUpperInvariant(),row.Name.Trim(),row.Group.Trim());
            Require(p.Id.Length is >0 and <=40 && p.Name.Length is >0 and <=120 &&
                p.Group.Length is >0 and <=40,$"Запись {line}: проверьте номер, ФИО и группу");
            Require(!known.TryGetValue(p.Id,out var other)||other==p,$"У номера {p.Id} отличаются ФИО или группа. Исправьте файл.");
            known[p.Id]=p;
            if(ids.Add(p.Id)) added.Add(p);
        }
        Require(line>1,"В файле нет участников");
        e.People.AddRange(added);
        return added.Count;
    }
}
