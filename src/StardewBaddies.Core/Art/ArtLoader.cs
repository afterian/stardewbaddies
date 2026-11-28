using System.Text.Json;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;

namespace StardewBaddies.Core.Art;

/// <summary>Reads and checks boss art files.</summary>
public static class ArtLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static ArtDef Parse(string json)
    {
        var art = JsonSerializer.Deserialize<ArtDef>(json, Options) ?? throw new InvalidDataException("Empty art file.");
        // System.Text.Json fills the dictionaries itself, dropping the case-insensitive comparers; put them back.
        art.Strips = new(art.Strips, StringComparer.OrdinalIgnoreCase);
        art.States = new(art.States, StringComparer.OrdinalIgnoreCase);
        art.Attacks = new(art.Attacks, StringComparer.OrdinalIgnoreCase);
        foreach (var p in art.Parts)
            p.States = new(p.States, StringComparer.OrdinalIgnoreCase);
        foreach (var a in art.Attacks.Values)
        {
            a.Beats = new(a.Beats, StringComparer.OrdinalIgnoreCase);
            a.BrokenBeats = new(a.BrokenBeats, StringComparer.OrdinalIgnoreCase);
        }
        return art;
    }

    /// <summary>Problems with an art file. Empty = good. Pass the boss to also check attack ids and beat names.</summary>
    public static List<string> Validate(ArtDef art, BossDef? boss = null)
    {
        var problems = new List<string>();
        foreach (var (name, s) in art.Strips)
        {
            if (string.IsNullOrWhiteSpace(s.File)) problems.Add($"strip {name}: no File.");
            if (s.Frames == 0) problems.Add($"strip {name}: no FrameMs.");
            if (s.FrameMs.Any(ms => ms <= 0)) problems.Add($"strip {name}: frame times must be above 0.");
            if (s.FrameWidth <= 0 || s.FrameHeight <= 0) problems.Add($"strip {name}: bad frame size.");
            if (s.Head != null && (s.Head.Length != s.Frames || s.Head.Any(h => h.Length != 3 || h[2] is < 0 or > 3)))
                problems.Add($"strip {name}: Head needs one [x, y, pose 0-3] per frame.");
            if (s.Sockets != null)
                foreach (var (socket, cels) in s.Sockets)
                    if (cels.Length != s.Frames)
                        problems.Add($"strip {name}: socket {socket} needs one entry per frame.");
        }
        var members = boss?.Members.Select(m => m.Id).ToList() ?? new List<string>();
        foreach (string name in art.ReferencedStrips().Distinct())
            if (!art.Strips.ContainsKey(name) && (members.Count == 0 || !members.All(m => art.Strips.ContainsKey(name + "-" + m))))
                problems.Add($"refers to strip '{name}', which isn't listed under Strips.");
        foreach (string state in art.States.Keys)
            if (state != "Moving" && !Enum.TryParse<BossState>(state, out _))
                problems.Add($"unknown state '{state}'.");
        foreach (var (phase, states) in art.PhaseStates)
        {
            if (!int.TryParse(phase, out int n) || n < 1) problems.Add($"PhaseStates key '{phase}' must be a phase number (1, 2 ...).");
            foreach (string state in states.Keys)
                if (state != "Moving" && !Enum.TryParse<BossState>(state, out _))
                    problems.Add($"PhaseStates {phase}: unknown state '{state}'.");
        }
        foreach (var (id, a) in art.Attacks)
            foreach (string beat in a.Beats.Keys.Concat(a.BrokenBeats.Keys))
                if (!Enum.TryParse<Beat>(beat, out var b) || b == Beat.Done)
                    problems.Add($"{id}: unknown beat '{beat}'.");
        if (boss != null)
        {
            var ids = boss.Attacks.Select(a => a.Id).Concat(boss.Phases.Select(p => p.Roar.Id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (string id in art.Attacks.Keys)
                if (!ids.Contains(id))
                    problems.Add($"art for attack '{id}', which {boss.Id} doesn't have.");
            foreach (string id in ids)
                if (!art.Attacks.ContainsKey(id))
                    problems.Add($"no art for {boss.Id}'s attack '{id}'.");
            foreach (var p in art.Parts.Where(p => p.Socket != null))
                foreach (var (name, strip) in art.Strips.Where(st => st.Value.Head != null && st.Value.Sockets == null))
                    problems.Add($"strip {name}: has a head point but no sockets, and part {p.Id} needs socket {p.Socket}.");
            foreach (var p in art.Parts.Where(p => !p.Prop))
                if (!boss.Parts.Any(bp => bp.Id == p.Id))
                    problems.Add($"art for part '{p.Id}', which {boss.Id} doesn't have.");
            foreach (var bp in boss.Parts)
                if (!art.Parts.Any(p => p.Id == bp.Id))
                    problems.Add($"no art for {boss.Id}'s part '{bp.Id}'.");
        }
        return problems;
    }
}
