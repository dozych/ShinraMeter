using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DamageMeter.Database.Structures;
using Tera.Game;
using Kind = DamageMeter.Database.Database.Type;
using Event = DamageMeter.Database.Structures.Skill;

static class Totals
{
    public static void Run()
    {
        var a = new Actor(7);
        var b = new Actor(8);
        var events = new List<Event>();
        var subset = new List<Event>();
        var all = new Dictionary<Entity, Dictionary<int,List<Event>>> { [a] = new() { [1] = events } };
        var targets = new Dictionary<Entity, Dictionary<Entity,Dictionary<int,List<Event>>>> {
            [a] = new() { [b] = new() { [1] = subset } }
        };
        Skills Snapshot() => new(null, null, targets, all);
        var rng = new Random(100);
        foreach (int n in new[]{0,1,7,50,1000}) {
            while (events.Count < n) {
                var t = rng.Next(2)==0 ? a : b;
                var e = new Event(rng.Next(100000), (Kind)rng.Next(1,4), t, null, a, null,
                    1, false, rng.Next(3)==0, events.Count, null, default);
                events.Add(e);
                if (t==b) subset.Add(e);
            }
            foreach (var target in new[]{null,b})
            foreach (bool timed in new[]{true,false})
            foreach (Kind kind in Enum.GetValues<Kind>()) {
                var expected = (target==null || timed ? events : subset).Where(e=>e.Type==kind).ToArray();
                var stats = Snapshot();
                for(int i=0;i<2;i++) {
                    if (stats.Amount(a,target,1,timed,null,kind)!=expected.Sum(e=>e.Amount) ||
                        stats.AmountCrit(a,target,1,timed,null,kind)!=expected.Where(e=>e.Critic).Sum(e=>e.Amount) ||
                        stats.AmountWhite(a,target,1,timed,null,kind)!=expected.Where(e=>!e.Critic).Sum(e=>e.Amount))
                        throw new Exception("Total mismatch");
                }
            }
        }
        long expectedSum = events.Where(e=>e.Type==Kind.Damage).Sum(e=>e.Amount);
        for (int pass=0; pass<8; pass++) {
            var watch = Stopwatch.StartNew();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<5000;i++) {
                var s=Snapshot();
                if (s.Amount(a,null,1,false,null,Kind.Damage)!=expectedSum ||
                    s.AmountWhite(a,null,1,false,null,Kind.Damage)+s.AmountCrit(a,null,1,false,null,Kind.Damage)!=expectedSum)
                    throw new Exception("Unexpected total");
            }
            long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
            watch.Stop();
            Console.WriteLine($"Skill totals {watch.Elapsed.TotalMilliseconds:F2} ms {bytes} bytes");
        }
    }
}
