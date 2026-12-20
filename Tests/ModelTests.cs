using System;
using System.Runtime.CompilerServices;
using RevertToStoneAge;

internal static class ModelTests
{
    private static void Main()
    {
        CheckTrackingMemory();
        CheckLaserRecovery();
        CheckReliabilityProfiles();
        float wornRate = PresetCatalog.Get(ModPreset.WornEquipment)["StandardMunitionFailRate"];
        Equal(8f, wornRate, "worn equipment base rate");
        Equal(1f, PresetCatalog.Get(ModPreset.Realistic)["StandardMunitionFailRate"], "realistic base rate");
        var profiles = MunitionReliability.ParseProfiles(MunitionReliability.DefaultProfiles);
        float aamRate = MunitionReliability.Rate(profiles, "AAM-29", null, wornRate);
        Check(BalanceRules.RollMalfunction(aamRate, 0.06f), "worn profile schedules a failure at 6 percent");
        Check(!BalanceRules.RollMalfunction(aamRate, 0.07f), "worn profile stays below 7 percent for AAM-29");
        Console.WriteLine("PASS: tracking memory, laser heat and missile reliability");
    }

    private static void CheckTrackingMemory()
    {
        Equal(0.2f, BalanceRules.RetainStability(0.2f, 0f, 0.25f), "continuous alignment");
        Equal(0.12f, BalanceRules.RetainStability(0.2f, 0.1f, 0.25f), "brief loss retains partial settling");
        Equal(0f, BalanceRules.RetainStability(0.2f, 0.25f, 0.25f), "memory expires at the limit");
        Equal(0f, BalanceRules.RetainStability(0.2f, 0.02f, 0f), "zero memory clears settling");
        Equal(0.21f, BalanceRules.AdvanceStability(0.2f, 0.02f, 90f, 90f, 0.25f), "tracking at the angular limit");
    }

    private static void CheckLaserRecovery()
    {
        var states = new ConditionalWeakTable<object, LaserThermalState>();
        var thermal = states.GetOrCreateValue(new object());
        thermal.CoolTo(0d, 5f, 0.25f);
        Equal(0f, thermal.Heat, "new laser is cold");

        for (int tick = 1; tick <= 199; tick++)
            thermal.Emit(tick * 0.02d, 0.02d, 4f);
        Check(!thermal.Overheated, "just below heat capacity");
        thermal.Emit(4d, 0.02d, 4f);
        Check(thermal.Overheated, "continuous burst reaches capacity");

        thermal.CoolTo(8.99d, 5f, 0.25f);
        Check(thermal.Overheated, "laser remains locked before the threshold");
        thermal.CoolTo(9d, 5f, 0.25f);
        Check(!thermal.Overheated, "laser unlocks at the threshold");
        Equal(0.25f, thermal.Heat, "laser retains heat after unlocking");
        thermal.Emit(9.02d, 0.02d, 4f);
        Equal(0.255f, thermal.Heat, "new burst starts from residual heat");
        thermal.CoolTo(12d, 5f, 0.25f);
        Equal(0f, thermal.Heat, "long pause cools the laser completely");
    }

    private static void CheckReliabilityProfiles()
    {
        var profiles = MunitionReliability.ParseProfiles("AAM-29=0.85;Mod Missile=1.25;invalid;Broken=-1;NaN=NaN");
        Check(profiles.Count == 2, "invalid profiles are ignored");
        Equal(0.85f, MunitionReliability.Rate(profiles, "aam-29", null, 1f), "case-insensitive short name");
        Equal(1.25f, MunitionReliability.Rate(profiles, "unlisted", "Mod Missile", 1f), "full name override");
        Equal(1.4f, MunitionReliability.Rate(profiles, null, null, 1.4f), "unlisted round uses preset base");
        Equal(1.19f, MunitionReliability.Rate(profiles, "AAM-29", null, 1.4f), "wear applies to profiled rounds");
        Equal(100f, MunitionReliability.Rate(profiles, "AAM-29", null, 100f), "100 percent forces a malfunction");
        Check(BalanceRules.RollMalfunction(100f, 1f), "inclusive random endpoint at 100 percent");
        Check(!BalanceRules.RollMalfunction(0f, 0f), "inclusive random endpoint at zero percent");
    }

    private static void Equal(float expected, float actual, string label)
        => Check(Math.Abs(expected - actual) < 0.00001f, $"{label}, expected {expected}, got {actual}");

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }
}
