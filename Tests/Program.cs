using Uvr;
using static Uvr.Catalog;
int passed=0;
void Check(bool ok,string title){
    if(!ok)throw new Exception(title);
    Console.WriteLine($"OK {++passed} · {title}");
}
void Reject(Action act,string title){
    try{act();}catch(InvalidOperationException){Check(true,title);return;}
    throw new Exception(title);
}
var owner=Users[0];var anna=Users[1];var oleg=Users[2];var student=Users[3];
var db=new Registry();
var a=new Activity {Title="Школа",Day=new(2026,1,1),Place="Аудитория",Manager="anna"};
var b=new Activity {Title="Форум",Day=new(2026,2,1),Place="Центр",Manager="oleg",External=true};
db.Save(anna,a,true);
db.Save(owner,b,true);
Check(db.Events.Count==2,"Создание");
Reject(()=>db.Save(student,new Activity {Title="А",Place="Б",Manager="student"},true),"Роль студента");
Reject(()=>db.Save(oleg,a with {Manager="oleg"},false),"Подмена администратора");
Reject(()=>db.Save(anna,a with {Title=" "},false),"Пустое название");
db.Save(anna,a with {Helpers=["oleg"]},false);
db.Save(oleg,db.Events[0] with {Title="Школа волонтёров"},false);
Check(db.Events[0].Title.EndsWith("волонтёров"),"Редактирование соисполнителем");
Reject(()=>db.Delete(oleg,a.Id),"Удаление соисполнителем");
Reject(()=>db.Import(anna,b.Id,[]),"Чужой импорт");
var rows=Excel.Read(Excel.Template());
Check(rows.Count==2,"Чтение шаблона");
Check(db.Import(anna,a.Id,rows)==2 && db.Import(oleg,a.Id,rows)==0,"Повторный импорт");
Check(db.Import(owner,b.Id,[rows[0] with {Id=" t001 "},new("T003",rows[0].Name,"ИС-25")])==2,"Нормализация и однофамильцы");
Check(Totals.Count(db.Events)==new Totals(2,4,3),"Охват по двум событиям");
Reject(()=>db.Import(anna,a.Id,[new("T004","Котов","Б"),new("T001","Другой","Б")]),"Конфликт данных");
Check(db.Events[0].People.Count==2,"Атомарный импорт");
var f=new Filter{From=a.Day,Until=a.Day,Search="ШКОЛА",Kind=a.Kind,Area=a.Area,Scope="Внутреннее"};
Check(Totals.Count(db.Events.Where(f.Matches))==new Totals(1,2,2),"Границы периода и фильтры");
f.From=b.Day;
Check(!f.Valid&&!db.Events.Any(f.Matches),"Обратный интервал");
Check(Totals.Count([])==new Totals(0,0,0),"Пустая выборка");
var report=Excel.Report(db.Events);
Check(report.Length>1000,"Запись отчёта");
if(args.Length>0){File.WriteAllBytes(Path.Combine(args[0],"UVR-template.xlsx"),Excel.Template());File.WriteAllBytes(Path.Combine(args[0],"control.xlsx"),report);}
db.Delete(anna,a.Id);
Check(Totals.Count(db.Events)==new Totals(1,2,2),"Удаление и пересчёт");
