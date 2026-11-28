using System.Text.Json;
using System.Text.Json.Serialization;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;

namespace StardewBaddies.Core.Data;

/// <summary>Reads and checks boss JSON files.</summary>
public static class BossLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static BossDef Parse(string json)
        => JsonSerializer.Deserialize<BossDef>(json, Options) ?? throw new InvalidDataException("Empty boss file.");

    /// <summary>Problems that would make the boss broken or unfair, at every difficulty. Empty = good.</summary>
    public static List<string> Validate(BossDef boss)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(boss.Id)) problems.Add("Boss has no Id.");
        if (string.IsNullOrWhiteSpace(boss.Name)) problems.Add($"{boss.Id}: no Name.");
        if (boss.Health <= 0) problems.Add($"{boss.Id}: Health must be above 0.");
        if (boss.Attacks.Count == 0) problems.Add($"{boss.Id}: no attacks.");
        foreach (var a in boss.Attacks.Concat(boss.Phases.Select(p => p.Roar)))
        {
            if (string.IsNullOrWhiteSpace(a.Id)) problems.Add($"{boss.Id}: an attack has no Id.");
            if (a.WindupMs < 0 || a.TrackMs < 0 || a.HoldMs < 0 || a.StrikeMs < 0 || a.RecoveryMs < 0)
                problems.Add($"{boss.Id}/{a.Id}: negative time.");
            if (a.Zone.Count < 1) problems.Add($"{boss.Id}/{a.Id}: Zone.Count must be at least 1.");
            if (a.Zone.Tracks && a.TrackMs <= 0) problems.Add($"{boss.Id}/{a.Id}: a tracking zone needs TrackMs.");
            // The data must be fair at Normal; harder difficulties are clamped to the rule at runtime.
            if (!FairnessRule.IsFair(a, Difficulty.Normal.HoldScale))
                problems.Add($"{boss.Id}/{a.Id}: unfair at Normal: gives {FairnessRule.GivenMs(a)} ms, needs {FairnessRule.RequiredMs(a.Zone.EscapeTiles)} ms.");
        }
        var attackIds = boss.Attacks.Select(a => a.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var part in boss.Parts)
        {
            if (string.IsNullOrWhiteSpace(part.Id)) problems.Add($"{boss.Id}: a part has no Id.");
            if (part.ExposedDuring.Count == 0) problems.Add($"{boss.Id}/{part.Id}: never exposed (ExposedDuring is empty).");
            foreach (string id in part.ExposedDuring.Where(id => !attackIds.Contains(id) && !Bosses.Holds.All.Contains(id)))
                problems.Add($"{boss.Id}/{part.Id}: exposed during unknown attack '{id}'.");
        }
        foreach (var a in boss.Attacks)
        {
            if (a.WeakenedWithout != null && !boss.Parts.Any(p => string.Equals(p.Group, a.WeakenedWithout, StringComparison.OrdinalIgnoreCase)))
                problems.Add($"{boss.Id}/{a.Id}: WeakenedWithout names unknown part group '{a.WeakenedWithout}'.");
            if (a.SummonNeedsPart != null && !boss.Parts.Any(p => string.Equals(p.Id, a.SummonNeedsPart, StringComparison.OrdinalIgnoreCase)))
                problems.Add($"{boss.Id}/{a.Id}: SummonNeedsPart names unknown part '{a.SummonNeedsPart}'.");
            if (a.FollowUp != null && !attackIds.Contains(a.FollowUp))
                problems.Add($"{boss.Id}/{a.Id}: FollowUp names unknown attack '{a.FollowUp}'.");
            if (a.NeedsPart != null && !boss.Parts.Any(p => string.Equals(p.Group, a.NeedsPart, StringComparison.OrdinalIgnoreCase)))
                problems.Add($"{boss.Id}/{a.Id}: NeedsPart names unknown part group '{a.NeedsPart}'.");
            foreach (var (what, group) in new[] { ("NeedsBroken", a.NeedsBroken), ("FewerWith", a.FewerWith) })
                if (group != null && !boss.Parts.Any(p => string.Equals(p.Group, group, StringComparison.OrdinalIgnoreCase)))
                    problems.Add($"{boss.Id}/{a.Id}: {what} names unknown part group '{group}'.");
            foreach (string when in (a.When ?? "").Split('+', StringSplitOptions.RemoveEmptyEntries))
            {
                bool tideWord = when is "low-tide" or "high-tide";
                bool weatherWord = boss.Weather?.Order.Contains(when, StringComparer.OrdinalIgnoreCase) == true;
                bool partnerWord = boss.Partner != null && (when is "engine" or "engine-down" or "partner" or "partner-down");
                if (!tideWord && !weatherWord && !partnerWord)
                    problems.Add($"{boss.Id}/{a.Id}: unknown When '{when}' (low-tide, high-tide, a weather, or engine/partner with a Partner).");
                if (tideWord && boss.Tide == null)
                    problems.Add($"{boss.Id}/{a.Id}: When needs a Tide.");
            }
            if (a.FromPhase > a.UntilPhase)
                problems.Add($"{boss.Id}/{a.Id}: FromPhase is after UntilPhase.");
            bool partnerLead = a.Lead != null && boss.Partner != null && string.Equals(a.Lead, boss.Partner.Id, StringComparison.OrdinalIgnoreCase);
            if (a.Lead != null && !partnerLead && !string.Equals(a.Lead, "random", StringComparison.OrdinalIgnoreCase) && !boss.Members.Any(m => string.Equals(m.Id, a.Lead, StringComparison.OrdinalIgnoreCase)))
                problems.Add($"{boss.Id}/{a.Id}: Lead names unknown member '{a.Lead}'.");
            if (a.Lead != null && !partnerLead && boss.Members.Count == 0)
                problems.Add($"{boss.Id}/{a.Id}: Lead needs Members.");
            if (a.Axis != null && a.Axis is not ("Vertical" or "Horizontal"))
                problems.Add($"{boss.Id}/{a.Id}: Axis must be Vertical or Horizontal.");
            if (a.Dash && a.Zone.Shape != Zones.ZoneShape.Line)
                problems.Add($"{boss.Id}/{a.Id}: a dash needs a Line zone.");
        }
        if (boss.Meter is { } meter)
        {
            if (meter.Max <= 0) problems.Add($"{boss.Id}: Meter.Max must be above 0.");
            if (meter.Sections < 1) problems.Add($"{boss.Id}: Meter.Sections must be at least 1.");
            if (meter.FullAttack != null && !attackIds.Contains(meter.FullAttack))
                problems.Add($"{boss.Id}: Meter.FullAttack names unknown attack '{meter.FullAttack}'.");
        }
        if (boss.Partner is { } partner && (partner.Health <= 0 || string.IsNullOrWhiteSpace(partner.Id)))
            problems.Add($"{boss.Id}: Partner needs an Id and Health above 0.");
        if (boss.Weather is { Order.Count: 0 })
            problems.Add($"{boss.Id}: Weather needs at least one weather in Order.");
        foreach (var a in boss.Attacks.Where(a => a.HideBushes > 0 && (a.LeapAttack == null || !attackIds.Contains(a.LeapAttack))))
            problems.Add($"{boss.Id}/{a.Id}: hiding needs a LeapAttack that exists.");
        if (boss.NapWakeAttack != null && !attackIds.Contains(boss.NapWakeAttack))
            problems.Add($"{boss.Id}: NapWakeAttack names unknown attack '{boss.NapWakeAttack}'.");
        foreach (var a in boss.Attacks.Where(a => a.Fells && boss.Meter == null))
            problems.Add($"{boss.Id}/{a.Id}: Fells needs a Meter to smash.");
        foreach (var a in boss.Attacks.Where(a => a.RestNeedsPart != null && !boss.Parts.Any(p => string.Equals(p.Group, a.RestNeedsPart, StringComparison.OrdinalIgnoreCase))))
            problems.Add($"{boss.Id}/{a.Id}: RestNeedsPart names unknown part group '{a.RestNeedsPart}'.");
        for (int phase = 0; phase <= boss.Phases.Count; phase++)
            if (!boss.Attacks.Any(a => !a.FollowUpOnly && a.ForceAtHealth <= 0 && phase >= a.FromPhase && phase <= a.UntilPhase))
                problems.Add($"{boss.Id}: no attacks to pick from in phase {phase}.");
        if (boss.World != null && boss.MineLevel > 0)
            problems.Add($"{boss.Id}: a boss is either a mine boss or a world boss, not both.");
        foreach (var p in boss.Phases)
            if (p.AtHealth <= 0 || p.AtHealth >= 1)
                problems.Add($"{boss.Id}: phase AtHealth {p.AtHealth} must be between 0 and 1.");
        return problems;
    }
}
