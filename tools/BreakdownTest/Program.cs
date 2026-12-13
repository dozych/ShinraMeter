using System;
using System.Collections;
using System.Reflection;
using System.Text.Json;
using DamageMeter.TeraDpsApi;
using Tera.Game;
using Hit = DamageMeter.Database.Structures.Skill;
using Kind = DamageMeter.Database.Database.Type;

static class BreakdownTest
{
    [STAThread]
    public static void Main()
    {
        var profile = Data.DpsServerData.Phoenix(true);
        var server = new DpsServer(profile, false);
        using var client = new System.Net.Http.HttpClient();
        typeof(DpsServer).GetMethod("AddAuthentication",BindingFlags.NonPublic|BindingFlags.Instance)
            .Invoke(server,new object[]{client});
        const string root = "https://api.enragedon.com/v2/tera-phoenix/";
        if (!server.Enabled || profile.Token != null || profile.Username != null ||
            server.UploadUrl.AbsoluteUri != root+"upload" || server.GlyphUrl.AbsoluteUri != root+"glyph" ||
            server.AllowedAreaUrl.AbsoluteUri != root+"whitelist" ||
            client.DefaultRequestHeaders.Contains("X-Auth-Token") || client.DefaultRequestHeaders.Contains("X-Auth-Username"))
            throw new Exception("Phoenix profile mismatch");
        Console.WriteLine("Phoenix endpoints, empty credentials and omitted headers: OK");
        foreach (var url in new[]{"http://api.enragedon.com","https://api.enragedon.com.example.org","https://example.org/enragedon","https://api.enragedon.com:8443"})
            if (SkillBreakdown.Supports(new Uri(url))) throw new Exception(url);
        if (!SkillBreakdown.Supports(new Uri("https://api.enragedon.com/v2/tera-phoenix/upload")))
            throw new Exception("Missing Phoenix profile");
        var flags = BindingFlags.Static|BindingFlags.NonPublic;
        var build = typeof(SkillBreakdown).GetMethod("Build",flags);
        var serialize = typeof(SkillBreakdown).GetMethod("Serialize",flags);
        Hit Event(int id,long ticks) => new Hit(987,Kind.Damage,new Actor(42),null,null,null,id,true,true,ticks,null,default);
        var hits = build.Invoke(null,new object[]{new[]{Event(3,35000),Event(1,15000),Event(2,15000)},5000L,null});
        var logs = (IDictionary)Activator.CreateInstance(serialize.GetParameters()[2].ParameterType);
        var member = new Members();
        logs.Add(member,hits);
        var fight = new EncounterBase{encounterUnixEpoch=5};
        fight.members.Add(member);
        string Encode(object map) => (string)serialize.Invoke(null,new object[]{fight,2L,map});
        var plain=Encode(null);
        using var doc=JsonDocument.Parse(Encode(logs));
        var events=doc.RootElement.GetProperty("members")[0].GetProperty("dealtSkillLog");
        if(events.GetArrayLength()!=3 || events[0].GetProperty("skillId").GetInt32()!=1 ||
            events[1].GetProperty("skillId").GetInt32()!=2 || events[2].GetProperty("time").GetInt32()!=3 ||
            events[0].GetProperty("amount").GetString()!="987" || events[0].GetProperty("target").GetString()!="42" ||
            !events[0].GetProperty("crit").GetBoolean() || !events[0].GetProperty("dot").GetBoolean() ||
            !events[0].TryGetProperty("dir",out _) || plain.Contains("dealtSkillLog") || plain!=Encode(null) ||
            fight.encounterUnixEpoch!=5) throw new Exception("Breakdown mismatch");
        Console.WriteLine("Skill Breakdown: OK");
    }
}
class Actor : Entity { public Actor(ulong id) : base(new EntityId(id)) {} }
