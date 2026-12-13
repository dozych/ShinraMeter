using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Tera.Game;

class ResourceTest
{
    [STAThread]
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Main(string[] args)
    {
        if (args[0]=="lazy")
        {
            var data=Data.BasicTeraData.Instance;
            var lazy=(Lazy<IconsDatabase>)typeof(Data.BasicTeraData).GetField("_icons",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(data);
            if(lazy.IsValueCreated) throw new Exception("Eager icon initialization");
            var first=data.Icons;
            const string icon="icon_crest.crestactiveattackspeeddown_tex";
            var image=first.GetImage(icon);
            if(!ReferenceEquals(first,data.Icons) || image.PixelWidth<=1 || first.GetBitmap(icon).Width!=image.PixelWidth)
                throw new Exception("Icon mismatch");
            Console.WriteLine($"Lazy icons OK {image.PixelWidth}x{image.PixelHeight}");
            return;
        }
        var folder = Path.GetFullPath(args[0]);
        if (args.Length>1 && args[1]=="icons")
        {
            long start = GC.GetTotalMemory(true);
            var icons = new IconsDatabase(folder+Path.DirectorySeparatorChar);
            Console.WriteLine(GC.GetTotalMemory(true)-start);
            GC.KeepAlive(icons);
            return;
        }
        foreach(var file in Directory.GetFiles(Path.Combine(folder,"monsters"),"monsters-*.xml").OrderBy(x=>x))
        {
            var lang=Path.GetFileNameWithoutExtension(file).Substring(9);
            if(lang=="override")continue;
            Measure(folder,lang);
        }
    }

    static void Measure(string folder,string lang)
    {
        long initial=GC.GetTotalMemory(true);
        var watch=Stopwatch.StartNew();
        long start=GC.GetAllocatedBytesForCurrentThread();
        var db=new NpcDatabase(folder,lang);
        long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
        watch.Stop();
        long retained=GC.GetTotalMemory(true)-initial;
        var rows=(System.Collections.IDictionary)typeof(NpcDatabase)
            .GetField("_dictionary",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(db);
        using var sha=SHA256.Create();
        using var stream=new CryptoStream(Stream.Null,sha,CryptoStreamMode.Write);
        using var writer=new BinaryWriter(stream,Encoding.UTF8,true);
        foreach(var id in rows.Values.Cast<NpcInfo>().OrderBy(x=>x.HuntingZoneId).ThenBy(x=>x.TemplateId))
        {
            var n=db.GetOrNull(id.HuntingZoneId,id.TemplateId);
            writer.Write(n.HuntingZoneId); writer.Write(n.TemplateId); writer.Write(n.Name);
            writer.Write(n.Area); writer.Write(n.Boss); writer.Write(n.HP); writer.Write(db.GetAreaName(id.HuntingZoneId));
        }
        writer.Flush();stream.FlushFinalBlock();
        Console.WriteLine($"{lang},{rows.Count},{bytes},{retained},{watch.ElapsedMilliseconds},{Convert.ToHexString(sha.Hash)}");
    }
}
