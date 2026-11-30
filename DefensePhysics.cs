using System;
namespace RevertToStoneAge
{
    public enum DefenseRole { Other, Gun, PointDefense, AreaDefense }
    public static class DefensePhysics
    {
        public static bool HasLaunchBudget(int shots, int limit) => limit == 0 || shots < limit;
        public static int CountConsumedRounds(int shots, int before, int after) => shots + Math.Max(0, before - after);
        public static DefenseRole Classify(bool gun, bool missile, float range, float speed, float areaRange, float areaSpeed)
        {
            if (gun) return DefenseRole.Gun;
            if (!missile) return DefenseRole.Other;
            return range >= areaRange && speed >= areaSpeed ? DefenseRole.AreaDefense : DefenseRole.PointDefense;
        }
        public static float GunLeadError(float speed, float flightTime, float transverseFraction, float onsetSpeed, float maximumDegrees)
        {
            float stress = Math.Max(0f, Math.Min(1f, (speed - onsetSpeed) / Math.Max(1f, 1700f - onsetSpeed)));
            return maximumDegrees * stress * flightTime / (flightTime + 1f) * (0.2f + 0.8f * transverseFraction);
        }
    }
}
