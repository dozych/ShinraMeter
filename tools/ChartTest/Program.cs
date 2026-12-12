using System;
using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Runtime.Loader;
using System.Runtime.InteropServices;

class ChartTest
{
    [STAThread]
    static void Main(string[] args)
    {
        var path = Path.GetFullPath(args[0]);
        var loader = AssemblyLoadContext.Default;
        loader.Resolving += (_, name) => {
            var file = Path.Combine(path,name.Name+".dll");
            return File.Exists(file) ? loader.LoadFromAssemblyPath(file) : null;
        };
        loader.ResolvingUnmanagedDll += (_, name) => {
            var file = Path.Combine(path,Path.ChangeExtension(name,"dll"));
            return File.Exists(file) ? NativeLibrary.Load(file) : IntPtr.Zero;
        };
        var type = loader.LoadFromAssemblyPath(Path.Combine(path,"ShinraMeter.dll"))
            .GetType("DamageMeter.UI.RealtimeChartViewModel",true);
        var chart = Activator.CreateInstance(type);
        var reset = type.GetMethod("Reset").CreateDelegate<Action>(chart);
        var changes=0;
        foreach (var name in new[]{"EnrageSections","DpsSeries"})
        {
            var list=(IList)type.GetProperty(name).GetValue(chart);
            ((INotifyCollectionChanged)list).CollectionChanged+=(_,e)=>changes++;
            list.Add(null);
            var prior=changes;
            reset();
            if(list.Count!=0 || changes<=prior) throw new Exception("Reset did not clear "+name);
        }
        for(int pass=0;pass<8;pass++)
        {
            changes=0;
            var watch=Stopwatch.StartNew();
            var before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<100000;i++) reset();
            var bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            watch.Stop();
            Console.WriteLine(FormattableString.Invariant($"{watch.Elapsed.TotalMilliseconds:F3} ms, {changes} notifications, {bytes} bytes"));
            if(args.Length>1 && args[1]=="--verify" && changes!=0) throw new Exception("Redundant refresh");
        }
    }
}
