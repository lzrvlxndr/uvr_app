using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
namespace Uvr;
public static class Excel
{
    const string S="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    const string R="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    const string P="http://schemas.openxmlformats.org/package/2006/relationships";
    static readonly XNamespace ns=S;
    static readonly string[] Header=["Номер","ФИО","Группа"];
    public static List<Person> Read(byte[] data)
    {
        using var zip=new ZipArchive(new MemoryStream(data));
        XDocument Load(string path)
        {
            var entry=zip.GetEntry(path)??throw new InvalidDataException("Нет листа с данными");
            using var stream=entry.Open();
            using var reader=XmlReader.Create(stream,new XmlReaderSettings { MaxCharactersInDocument=4000000,DtdProcessing=DtdProcessing.Prohibit });
            return XDocument.Load(reader);
        }
        string Text(XElement cell)=>string.Concat(cell.Descendants(ns+"t").Select(t=>t.Value));
        var strings=zip.GetEntry("xl/sharedStrings.xml")==null?[]:
            Load("xl/sharedStrings.xml").Descendants(ns+"si").Select(Text).ToArray();
        var id=(string?)Load("xl/workbook.xml").Descendants(ns+"sheet").First().Attribute(XName.Get("id",R));
        var target=(string)Load("xl/_rels/workbook.xml.rels").Root!.Elements().First(x=>(string?)x.Attribute("Id")==id).Attribute("Target")!;
        var sheet=Load(target.StartsWith('/')?target[1..]:"xl/"+target);
        List<Person> result=[];
        bool header=false;
        foreach(var row in sheet.Descendants(ns+"row"))
        {
            string[] cells=["","",""];
            foreach(var c in row.Elements(ns+"c"))
            {
                var address=(string?)c.Attribute("r")??"";
                if(address.Length<2||!char.IsDigit(address[1])||address[0] is <'A' or >'C') continue;
                if(c.Element(ns+"f")!=null) throw new InvalidDataException("Замените формулы значениями");
                var v=c.Element(ns+"v")?.Value??"";
                cells[address[0]-'A']=((string?)c.Attribute("t") switch
                    {"s"=>strings[int.Parse(v)],"inlineStr"=>Text(c),_=>v}).Trim();
            }
            if(cells.All(string.IsNullOrEmpty)) continue;
            if(!header)
            {
                if(!Header.SequenceEqual(cells,StringComparer.OrdinalIgnoreCase))
                    throw new InvalidDataException("Первая строка должна содержать Номер, ФИО, Группа");
                header=true;
            }
            else result.Add(new(cells[0],cells[1],cells[2]));
            if(result.Count>3000) throw new InvalidDataException("Лимит 3000 строк");
        }
        return result;
    }
    public static byte[] Template()=>Write(("Участники", [Header,["T001","Алиса Тестова","ИС-25"],["T002","Пётр Примеров","ИС-25"]]));
    public static byte[] Report(List<Activity> items)
    {
        var t=Totals.Count(items);
        List<object[]> summary=[["Показатель","Значение"],["Мероприятия",t.Events],["Посещения",t.Visits],["Уникальные участники",t.Reach]];
        List<object[]> events=[["Дата","Мероприятие","Площадка","Направление","Тип","Формат","Администратор","Посещения"]];
        List<object[]> people=[["Номер","ФИО","Группа","Посещения"]];
        foreach(var e in items) events.Add([e.Day.ToString("dd.MM.yyyy"),e.Title,e.Place,e.Area,e.Kind,e.External?"Внешнее":"Внутреннее",e.Manager,e.People.Count]);
        foreach(var g in items.SelectMany(x=>x.People).GroupBy(p=>p.Id)) people.Add([g.Key,g.First().Name,g.First().Group,g.Count()]);
        return Write(("Итоги",summary),("Мероприятия",events),("Участники",people));
    }
    static byte[] Write(params (string Name,List<object[]> Rows)[] sheets)
    {
        using var file=new MemoryStream();
        using(var z=new ZipArchive(file,ZipArchiveMode.Create,true))
        {
            void Put(string name,XElement xml)
            {
                using var output=z.CreateEntry(name).Open();
                xml.Save(output);
            }
            XNamespace ct="http://schemas.openxmlformats.org/package/2006/content-types",r=P;
            XElement Link(int n,string kind,string path)=>new(r+"Relationship",new XAttribute("Id","r"+n),new XAttribute("Type",R+"/"+kind),new XAttribute("Target",path));
            var types=new XElement(ct+"Types",new XElement(ct+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")));
            void Declare(string path,string type)=>types.Add(new XElement(ct+"Override",new XAttribute("PartName","/xl/"+path),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml."+type+"+xml")));
            Declare("workbook.xml","sheet.main");
            Put("_rels/.rels",new XElement(r+"Relationships",Link(1,"officeDocument","xl/workbook.xml")));
            var links=new XElement(r+"Relationships");
            var list=new XElement(ns+"sheets");
            int n=0;
            foreach(var (name,rows) in sheets)
            {
                string path=$"worksheets/sheet{++n}.xml";
                Declare(path,"worksheet");
                links.Add(Link(n,"worksheet",path));
                list.Add(new XElement(ns+"sheet",new XAttribute("name",name),new XAttribute("sheetId",n),new XAttribute(XName.Get("id",R),"r"+n)));
                var body=new XElement(ns+"sheetData");
                int i=0;
                foreach(var row in rows)
                {
                    var line=new XElement(ns+"row",new XAttribute("r",++i));
                    for(int j=0;j<row.Length;j++)
                    {
                        var c=new XElement(ns+"c",new XAttribute("r",$"{(char)('A'+j)}{i}"));
                        if(row[j] is int) c.Add(new XElement(ns+"v",row[j]));
                        else c.Add(new XAttribute("t","inlineStr"),new XElement(ns+"is",new XElement(ns+"t",row[j])));
                        line.Add(c);
                    }
                    body.Add(line);
                }
                var cols=new XElement(ns+"cols",Enumerable.Range(1,rows[0].Length).Select(j=>
                    new XElement(ns+"col",new XAttribute("min",j),new XAttribute("max",j),new XAttribute("width",j==2?44:25),new XAttribute("customWidth",1))));
                Put("xl/"+path,new XElement(ns+"worksheet",cols,body));
            }
            Put("[Content_Types].xml",types);
            Put("xl/workbook.xml",new XElement(ns+"workbook",new XAttribute(XNamespace.Xmlns+"r",R),list));
            Put("xl/_rels/workbook.xml.rels",links);
        }
        return file.ToArray();
    }
}
