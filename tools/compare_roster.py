"""Compare roster loops from two trusted revisions. Execute from the root of a clean checkout."""
import subprocess,pathlib,tempfile
p=pathlib.Path("DamageMeter.UI/Windows/MainViewModel.cs")
old=subprocess.check_output(["git","show","2cd7428d:"+str(p.as_posix())]).decode()
new=p.read_text()
def snippet(s):
 a=s.index("                foreach (var damageDealt in statsDamage)")
 b=s.index("                IsEmpty =",a)
 return s[a:b]
src="""
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System;
using System.Linq;
using System.Diagnostics;
using Database.Structures;
namespace Database.Structures {
    record PlayerHealDealt(Actor Source,int Value);
}
class Actor {public string Name; public int Id;}
record Damage(Actor Source,int Value);
class PlayerDamageViewModel {
    public Actor Source;
    public string Name=>Source.Name;
    public int Heal, Amount;
    public PlayerDamageViewModel(Damage d, PlayerHealDealt h,int x,int y,int z,int t)=>Update(d,h,x,y,z,t);
    public void Update(Damage d,PlayerHealDealt h,int x,int y,int z,int t) {
        Source=d.Source; Amount=d.Value; Heal=h?.Value??-1;
    }
}
class Test {

    static void Main(){
        var message=new {StatsSummary=new {EntityInformation=0}, Skills=0, Abnormals=0,TimedEncounter=0};
        var statsDamage=new List<Damage>();
        var statsHeal=new List<PlayerHealDealt>();
        void Before(ObservableCollection<PlayerDamageViewModel> Players) {
"""+snippet(old)+"""
        }
        void After(ObservableCollection<PlayerDamageViewModel> Players){
"""+snippet(new)+"""
        }
        var a=new ObservableCollection<PlayerDamageViewModel>();
        var b=new ObservableCollection<PlayerDamageViewModel>();
        var people=Enumerable.Range(0,40).Select(i=>new Actor{Id=i,Name=(i%36).ToString()}).ToArray();
        var rng=new Random(42);
        for(int i=0;i<2000;i++){
            statsDamage.Clear(); statsHeal.Clear();
            int n=rng.Next(42);
            for(int j=0;j<n;j++){
                statsDamage.Add(new Damage(people[rng.Next(40)],j));
                statsHeal.Add(new PlayerHealDealt(people[rng.Next(40)],j));
            }
            Before(a); After(b);
            if(!a.Select(x=>(x.Source.Id,x.Amount,x.Heal)).SequenceEqual(b.Select(x=>(x.Source.Id,x.Amount,x.Heal))))throw new Exception("Mismatch");
        }
        Console.WriteLine("2000 snapshots equal");
        statsDamage.Clear(); statsHeal.Clear();
        for(int i=0;i<20;i++){ statsDamage.Add(new Damage(people[i],i)); statsHeal.Add(new PlayerHealDealt(people[i],i)); }
        foreach(Action<ObservableCollection<PlayerDamageViewModel>> f in new Action<ObservableCollection<PlayerDamageViewModel>>[]{Before,After}){
            for(int n=0;n<100;n++)f(a);
            var sw=Stopwatch.StartNew();
            var alloc=GC.GetAllocatedBytesForCurrentThread();
            for(int j=0;j<10000;j++)f(a);
            var delta=GC.GetAllocatedBytesForCurrentThread()-alloc;
            Console.WriteLine($"{sw.ElapsedMilliseconds}ms {delta} bytes");
        }
    }
}
"""
tmp=tempfile.TemporaryDirectory()
d=pathlib.Path(tmp.name)
(d/'Program.cs').write_text(src,encoding='utf-8')
(d/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>')
subprocess.run(["dotnet","run","--project",str(d),"-c","Release"],check=True)
