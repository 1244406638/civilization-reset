using System;
using System.Linq;
using CivilizationReset.Protocol;
using UnityEditor;
using UnityEngine;

public static class RulesBaselineChecks
{
    public static void Run()
    {
        if (!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))
            throw new Exception("Use the isolated QA project");
        if (RulesGenerated.Seats != 50 || RulesGenerated.MinimumReadyHumans != 1 ||
            RulesGenerated.MatchCollectionSeconds != 5 || RulesGenerated.HumanLoadSeconds != 20 ||
            RulesGenerated.InitialHealth != 3 || RulesGenerated.DurationSeconds != 300 || RulesGenerated.TickRate != 20)
            throw new Exception("FD00 constants differ");
        var changes = RulesGenerated.Events.Where(e => e.Kind == "role.changed").Select(e => e.Second).ToArray();
        var warnings = RulesGenerated.Events.Where(e => e.Kind == "role.warning").Select(e => e.Second).ToArray();
        if (!changes.SequenceEqual(new[] {20,80,140,200,240}) ||
            !warnings.SequenceEqual(changes.Select(t => t - 15)))
            throw new Exception("FD00 identity timeline differs");
        if (RulesGenerated.Events.Last().Kind != "round.frozen" || RulesGenerated.Events.Last().Second != 300)
            throw new Exception("FD00 freeze missing");
        if (RulesGenerated.MemoryTrackingIntervalMs != 12000 || CivilizationReset.RoomGameplay.Rule("R004") != "记忆追踪（Demo）")
            throw new Exception("R004 timing or client label differs");
        Debug.Log("FD00 RULES PASS: generated C# compiles, 50 seats, 300 seconds, identity warnings and freeze align");
    }
}
