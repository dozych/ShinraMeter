// Compatible with the Skill Breakdown Patch format by Hazakurauwu.
// https://github.com/Hazakurauwu/skill-breakdown-patch
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Tera.Game;
using Hit = DamageMeter.Database.Structures.Skill;

namespace DamageMeter.TeraDpsApi
{
    internal sealed class BreakdownHit : JsonSkill
    {
        public string dir;
        public string tgtName;
    }

    public static class SkillBreakdown
    {
        public static bool Supports(Uri url) => url != null && url.IsAbsoluteUri &&
            url.Scheme == Uri.UriSchemeHttps && url.IsDefaultPort && url.UserInfo.Length == 0 &&
            (url.IdnHost == "api.enragedon.com" || url.IdnHost == "enragedon.com");

        internal static List<BreakdownHit> Build(IEnumerable<Hit> events, long start, Func<Hit,int> petSkill)
        {
            return events.OrderBy(e => e.Time).Select(e => new BreakdownHit
            {
                amount = e.Amount.ToString(CultureInfo.InvariantCulture),
                crit = e.Critic, dot = e.HotDot, type = (int)e.Type,
                time = checked((int)((e.Time - start) / TimeSpan.TicksPerMillisecond)),
                skillId = e.Pet == null ? e.SkillId : petSkill(e),
                dir = e.Direction.ToString(),
                target = e.Target == null || e.Target.Id.Id == ulong.MaxValue ? null :
                    e.Target.Id.Id.ToString(CultureInfo.InvariantCulture),
                tgtName = (e.Target as NpcEntity)?.Info?.Name ?? (e.Target as UserEntity)?.Name
            }).ToList();
        }

        internal static string Serialize(EncounterBase source, long offset, Dictionary<Members,List<BreakdownHit>> hits)
        {
            var body = source.CopyForUpload();
            body.encounterUnixEpoch += offset;
            if (hits != null)
                body.members = source.members.Select(m => hits.TryGetValue(m, out var log)
                    ? m.WithBreakdown(log) : m).ToList();
            return JsonConvert.SerializeObject(body, new JsonSerializerSettings {
                NullValueHandling = NullValueHandling.Ignore, TypeNameHandling = TypeNameHandling.None
            });
        }
    }
}
