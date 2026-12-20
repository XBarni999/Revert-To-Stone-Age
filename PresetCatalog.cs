using System.Collections.Generic;

namespace RevertToStoneAge
{
    public enum ModPreset { Custom, Realistic, ArcadeEasy, ModernDefense, WornEquipment }

    public static class PresetCatalog
    {
        public static Dictionary<string, float> Get(ModPreset preset)
        {
            if (preset == ModPreset.Custom) return null;
            float severity = preset == ModPreset.ModernDefense ? 0.65f : preset == ModPreset.WornEquipment ? 1.4f : preset == ModPreset.ArcadeEasy ? 1.8f : 1f;
            float baseFailureRate = preset == ModPreset.WornEquipment ? 8f : severity;
            return new Dictionary<string, float>
            {
                {"GunTargetSwitchDelay", 0.3f * severity}, {"MissileTargetSwitchDelay", 1.8f * severity},
                {"TurretLockTimeMultiplier", 1f + 0.8f * severity},
                {"TurretSlewMultiplier", 1f},
                {"TrackingConvergenceTime", 0.8f * severity}, {"AngularTrackingLimit", 18f / severity},
                {"RadarFireControlPlanningMultiplier", 1f + 1.5f * severity},
                {"RadarSalvoIntervalMultiplier", 1f + severity},
                {"RadarMinimumPlanningSeconds", 1.2f * severity}, {"RadarMinimumSalvoIntervalSeconds", 0.8f * severity},
                {"LaserMaxFiringTime", 4f / severity}, {"LaserCooldownTime", 5f * severity},
                {"LaserMinimumOutput", 0.55f},
                {"CheapMunitionFailRate", 1.5f * baseFailureRate}, {"StandardMunitionFailRate", baseFailureRate}, {"HighEndMunitionFailRate", 0.5f * baseFailureRate},
                {"FailureOnsetMin", 0.8f}, {"FailureOnsetMax", 3f},
                {"AreaMinimumRange", 25000f}, {"AreaMinimumSpeed", 1100f}, {"FastThreatSpeed", 700f},
                {"GunLeadErrorDegrees", 2f * severity}, {"AreaReactionSeconds", 0.5f * severity},
                {"AreaPlanningMultiplier", 1f + 0.25f * severity}, {"AreaSalvoMultiplier", 1f + 0.25f * severity},
                {"TerminalBudgetAltitude", 12000f},
                {"IgnitionDelayDuration", 0.6f}, {"DegradedThrustMultiplier", 0.55f}
            };
        }
    }
}
