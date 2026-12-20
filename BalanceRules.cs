using System;

namespace RevertToStoneAge
{
    public enum MissileFailure { IgnitionFailure, IgnitionDelay, MotorCutout, ReducedThrust, ActuatorJam, ReducedControlAuthority }

    // Pure decisions shared by runtime hooks and the boundary tests.
    public static class BalanceRules
    {
        public static float ScaleTiming(float native, float multiplier, float minimum) => Math.Max(native * multiplier, minimum);
        public static float AdvanceStability(float stable, float delta, float angular, float limit, float settling)
        {
            return Math.Min(settling, stable + Math.Max(0f, delta) / (1f + angular / Math.Max(0.1f, limit)));
        }

        public static float RetainStability(float stable, float gap, float memory)
        {
            if (gap <= 0f) return stable;
            if (gap >= memory) return 0f;
            return stable * (1f - gap / memory);
        }

        public static bool RollMalfunction(float ratePercent, float roll)
            => ratePercent >= 100f || roll * 100f < ratePercent;

        public static MissileFailure SelectFailure(float roll)
        {
            if (roll < 0.10f) return MissileFailure.IgnitionFailure;
            if (roll < 0.25f) return MissileFailure.IgnitionDelay;
            if (roll < 0.45f) return MissileFailure.MotorCutout;
            if (roll < 0.65f) return MissileFailure.ReducedThrust;
            if (roll < 0.80f) return MissileFailure.ActuatorJam;
            return MissileFailure.ReducedControlAuthority;
        }
        public static bool IsMotorBlocked(MissileFailure failure, float age, float onset, float ignitionDelayEnd)
        {
            return age >= onset && (failure == MissileFailure.IgnitionFailure || failure == MissileFailure.MotorCutout || (failure == MissileFailure.IgnitionDelay && age < ignitionDelayEnd));
        }
    }

    internal sealed class LaserThermalState
    {
        private double heat;
        private double lastUpdate = double.NegativeInfinity;

        internal float Heat => (float)heat;
        internal bool Overheated { get; private set; }

        internal void CoolTo(double time, float cooldown, float restartHeat)
        {
            if (time <= lastUpdate) return;
            heat = Math.Max(0d, heat - (time - lastUpdate) * (1d - restartHeat) / cooldown);
            lastUpdate = time;
            if (Overheated && heat <= restartHeat + 0.000001d) Overheated = false;
        }

        internal void Emit(double time, double step, float capacity)
        {
            lastUpdate = time;
            heat = Math.Min(1d, heat + step / capacity);
            Overheated = heat >= 0.999999d;
        }
    }
}
