using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using Tera.Game;
using DamageMeter.Database.Structures;
using Kind = DamageMeter.Database.Database.Type;
using Event = DamageMeter.Database.Structures.Skill;

Totals.Run();
if (args.Contains("--totals")) return;
var target = new Actor(1);
var a = new Actor(2);
var b = new Actor(3);
var rows = new Dictionary<Entity, Dictionary<Entity,List<Event>>> {
    [target] = new() { [a] = new(), [b] = new() }
};
for (int i = 0; i < 1000; i++) {
    var source = i % 2 == 0 ? a : b;
    rows[target][source].Add(new Event(i+1, i%5 == 0 ? Kind.Heal : Kind.Damage,
        target, null, source, null, 1, false, false, i, null, default));
}
Skills Snapshot() => new(null, rows, null, null);
void Check(Entity t, Entity s, bool timed, long sum, int hits) {
    var stats = Snapshot();
    for (int i=0; i<2; i++)
        if (stats.DamageReceived(t,s,timed)!=sum || stats.HitsReceived(t,s,timed)!=hits)
            throw new Exception("Unexpected total");
}
Check(target,a,false,200400,400);
Check(target,b,false,200400,400);
Check(target,null,false,400800,800);
Check(target,a,true,400800,800);
Check(a,b,false,0,0);
Check(target,target,false,0,0);
for(int pass=0;pass<8;pass++) {
    var start = Stopwatch.StartNew();
    long bytes = GC.GetAllocatedBytesForCurrentThread();
    long total = 0;
    for(int i=0;i<10000;i++) {
        var stats = Snapshot();
        total += stats.DamageReceived(target,null,false) + stats.HitsReceived(target,null,false);
    }
    bytes = GC.GetAllocatedBytesForCurrentThread()-bytes;
    start.Stop();
    if(total!=4016000000L) throw new Exception();
    Console.WriteLine($"{start.Elapsed.TotalMilliseconds:F2} ms {bytes} bytes");
}
class Actor : Entity { public Actor(ulong id) : base(new EntityId(id)) {} }
