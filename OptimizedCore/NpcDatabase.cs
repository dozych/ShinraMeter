// Adapted from TeraCommon/Game/Services/NpcDatabase.cs (TeraCore 8dec8c19).
// Original project: TERA-Europe-Classic/TeraCore.
﻿using System;
using System.Collections.Generic;
using System.IO;

using System.Xml;

namespace Tera.Game
{
    public class NpcDatabase
    {
        private readonly Dictionary<(ushort, uint), NpcInfo> _dictionary;
        private readonly Func<Tuple<ushort, uint>, NpcInfo> _getPlaceholder;
        private readonly Dictionary<ushort, string> _zoneNames;
        private readonly List<Tuple<ushort, uint>> _trackedBossEntities;
        public bool DetectBosses;

        public NpcDatabase(string directory, string reg_lang, bool detectBosses = false)
        {
            DetectBosses = detectBosses;
            _trackedBossEntities = new List<Tuple<ushort, uint>>();
            _dictionary = new Dictionary<(ushort, uint), NpcInfo>();
            _zoneNames = new Dictionary<ushort, string>();
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            Load(Path.Combine(directory, $"monsters/monsters-{reg_lang}.xml"), false, names);
            Load(Path.Combine(directory, "monsters/monsters-override.xml"), true, names);
            _getPlaceholder =
                Helpers.Memoize<Tuple<ushort, uint>, NpcInfo>(
                    x => new NpcInfo(x.Item1, x.Item2, false, 0, $"Npc {x.Item1} {x.Item2}", GetAreaName(x.Item1)));
        }

        // Keep only the current zone. The temporary pool is released after loading.
        private void Load(string file, bool overrides, Dictionary<string, string> names)
        {
            using var reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            ushort zone = 0;
            string area = null;
            bool inZone = false;
            while (reader.Read())
            {
                if (reader.Depth == 1)
                {
                    inZone = reader.NodeType == XmlNodeType.Element && reader.Name == "Zone";
                    if (inZone)
                    {
                        zone = ushort.Parse(reader.GetAttribute("id"));
                        area = overrides ? GetAreaName(zone) : reader.GetAttribute("name");
                    }
                    continue;
                }
                if (!inZone || reader.Depth != 2 || reader.NodeType != XmlNodeType.Element || reader.Name != "Monster")
                    continue;

                uint id = uint.Parse(reader.GetAttribute("id"));
                var key = (zone, id);
                NpcInfo old = null;
                if (overrides) _dictionary.TryGetValue(key, out old);
                var boss = reader.GetAttribute("isBoss");
                var hp = reader.GetAttribute("hp");
                var name = reader.GetAttribute("name");
                if (!overrides && (area == null || name == null || boss == null || hp == null))
                    throw new InvalidDataException("Incomplete monster record in " + file);
                name ??= old?.Name ?? $"Npc {zone} {id}";
                if (!names.TryGetValue(name, out var shared)) names.Add(name, shared = name);
                var npc = new NpcInfo(zone, id, boss == null ? old?.Boss ?? false : bool.Parse(boss),
                    hp == null ? old?.HP ?? 0 : long.Parse(hp), shared, old?.Area ?? area);
                if (overrides) _dictionary[key] = npc;
                else
                {
                    _dictionary.Add(key, npc);
                    if (!_zoneNames.ContainsKey(zone)) _zoneNames.Add(zone, area);
                }
            }
        }

        public NpcInfo GetOrNull(ushort huntingZoneId, uint templateId)
        {
            NpcInfo result;
            _dictionary.TryGetValue((huntingZoneId, templateId), out result);
            return result;
        }

        public string GetAreaName(ushort huntingZoneId)
        {
            string result;
            return _zoneNames.TryGetValue(huntingZoneId, out result) ? result : huntingZoneId.ToString();
        }


        public NpcInfo GetOrPlaceholder(ushort huntingZoneId, uint templateId)
        {
            var lookup = Tuple.Create(huntingZoneId, templateId);
            var result = GetOrNull(huntingZoneId, templateId) ??
                         _getPlaceholder(lookup);

            //if we're automatically detecting bosses and it hasn't been tracked yet, reset its status
            if (DetectBosses && !_trackedBossEntities.Contains(lookup)) result.Boss = false;
            return result;
        }

        public void AddDetectedBoss(ushort huntingZoneId, uint templateId)
        {
            var lookup = Tuple.Create(huntingZoneId, templateId);
            if (!_trackedBossEntities.Contains(lookup))
                _trackedBossEntities.Add(lookup);
        }
    }
}
