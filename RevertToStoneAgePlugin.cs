using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace RevertToStoneAge
{
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public class RevertToStoneAgePlugin : BaseUnityPlugin
    {
        public static RevertToStoneAgePlugin Instance { get; private set; }
        internal static ManualLogSource Log => Instance.Logger;

        // 0. General & Presets
        public static ConfigEntry<ModPreset> ActivePreset;

        // 2. Turret acquisition
        public static ConfigEntry<bool> TurretDelayEnabled;
        public static ConfigEntry<float> GunTargetSwitchDelay;
        public static ConfigEntry<float> MissileTargetSwitchDelay;
        public static ConfigEntry<float> TurretLockTimeMultiplier;

        // 3. Laser thermal budget
        public static ConfigEntry<bool> LaserThermalEnabled;
        public static ConfigEntry<float> LaserMaxFiringTime;
        public static ConfigEntry<float> LaserCooldownTime;
        public static ConfigEntry<float> LaserRestartHeat;

        // 4. Tracking settling (legacy config section retained)
        public static ConfigEntry<bool> TrackingJitterEnabled;
        public static ConfigEntry<float> TrackingConvergenceTime;
        public static ConfigEntry<float> TrackingMemory;

        // 5. Weapon Malfunctions
        public static ConfigEntry<bool> MunitionMalfunctionsEnabled;
        public static ConfigEntry<float> CheapMunitionFailRate;
        public static ConfigEntry<float> StandardMunitionFailRate;
        public static ConfigEntry<float> HighEndMunitionFailRate;
        public static ConfigEntry<bool> UseLegacyPriceTiers;
        public static ConfigEntry<string> MissileFamilyProfiles;
        private static Dictionary<string, float> missileProfiles;

        // 6. Diagnostics
        public static ConfigEntry<bool> VerboseDebugLog;

        // Cached macro values
        public static float CachedLockTimeMult = 1.4f;
        public static float CachedLaserMaxFire = 1.8f;
        public static float CachedLaserCooldown = 3.0f;

        public static ConfigEntry<float> AngularTrackingLimit;
        public static ConfigEntry<float> LaserMinimumOutput;
        public static ConfigEntry<float> FailureOnsetMin;
        public static ConfigEntry<float> FailureOnsetMax;
        public static ConfigEntry<float> IgnitionDelayDuration;
        public static ConfigEntry<float> DegradedThrustMultiplier;
        public static ConfigEntry<float> TurretSlewMultiplier;
        public static ConfigEntry<float> RadarFireControlPlanningMultiplier;
        public static ConfigEntry<float> RadarSalvoIntervalMultiplier;
        public static ConfigEntry<float> RadarMinimumPlanningSeconds;
        public static ConfigEntry<float> RadarMinimumSalvoIntervalSeconds;
        public static ConfigEntry<bool> DefenseRolesEnabled;
        public static ConfigEntry<float> AreaMinimumRange;
        public static ConfigEntry<float> AreaMinimumSpeed;
        public static ConfigEntry<float> FastThreatSpeed;
        public static ConfigEntry<float> GunLeadErrorDegrees;
        public static ConfigEntry<float> AreaReactionSeconds;
        public static ConfigEntry<float> AreaPlanningMultiplier;
        public static ConfigEntry<float> AreaSalvoMultiplier;
        public static ConfigEntry<int> TerminalLaunchLimit;
        public static ConfigEntry<float> TerminalBudgetAltitude;
        private bool applyingPreset;
        private void Awake()
        {
            Instance = this;

            FastReflection.Initialize();

            // 0. General
            ActivePreset = Config.Bind("0. General", "Preset", ModPreset.Realistic,
                "Select difficulty preset:\n" +
                "Realistic - balanced modern air-defense characteristics with moderate acquisition and heat limits;\n" +
                "ArcadeEasy - forgiving gameplay with higher delays, rapid laser overheating, and weaker defensive endurance;\n" +
                "ModernDefense - well-maintained equipment; WornEquipment - degraded readiness;\n" +
                "Custom - uses custom numbers from sections below.");

            // 2. Turret Slew & Reaction Delay
            TurretDelayEnabled = Config.Bind("2. Turret Reaction Delay", "Enabled", true,
                "Enable acquisition delay and native lock-time scaling.");
            GunTargetSwitchDelay = Config.Bind("2. Turret Reaction Delay", "GunTargetSwitchDelaySeconds", 0.25f,
                new ConfigDescription("Engagement slew and fire-control delay for autocannons and CIWS (seconds).", new AcceptableValueRange<float>(0f, 15f)));
            MissileTargetSwitchDelay = Config.Bind("2. Turret Reaction Delay", "MissileTargetSwitchDelaySeconds", 0.7f,
                new ConfigDescription("Engagement preparation delay for SAM and IR missile launchers (seconds).", new AcceptableValueRange<float>(0f, 15f)));
            TurretLockTimeMultiplier = Config.Bind("2. Turret Reaction Delay", "TurretLockTimeMultiplier", 1.15f,
                new ConfigDescription("Multiplier for turret's internal lockTime property.", new AcceptableValueRange<float>(0.1f, 5f)));

            // 3. Laser thermal budget
            LaserThermalEnabled = Config.Bind("3. Laser Thermal Budget", "Enabled", true,
                "Enable laser capacitor and thermal budget mechanics.");
            LaserMaxFiringTime = Config.Bind("3. Laser Thermal Budget", "LaserMaxContinuousFiringSeconds", 6f,
                new ConfigDescription("Maximum continuous firing duration before capacitor depletion / overheat.", new AcceptableValueRange<float>(0.1f, 60f)));
            LaserCooldownTime = Config.Bind("3. Laser Thermal Budget", "LaserCooldownSeconds", 4f,
                new ConfigDescription("Seconds to cool from overheat to the restart threshold.", new AcceptableValueRange<float>(0.1f, 120f)));
            LaserRestartHeat = Config.Bind("3. Laser Thermal Budget", "LaserRestartHeatFraction", 0.25f,
                new ConfigDescription("Maximum fraction of full heat at which an overheated laser can fire again.", new AcceptableValueRange<float>(0f, 0.9f)));

            // 4. CIWS Tracking Jitter
            TrackingJitterEnabled = Config.Bind("4. CIWS Tracking Jitter", "Enabled", true,
                "Enable settling delay based on relative angular motion; native aiming remains intact.");
            TrackingConvergenceTime = Config.Bind("4. CIWS Tracking Jitter", "TrackingConvergenceSeconds", 0.4f,
                new ConfigDescription("Time (seconds) for turret aim to converge and stabilize on target.", new AcceptableValueRange<float>(0.05f, 10f)));
            TrackingMemory = Config.Bind("4. CIWS Tracking Jitter", "TrackingMemorySeconds", 0.25f,
                new ConfigDescription("How long a turret retains partial settling progress on the same target after losing aim. Zero restores immediate settling reset.", new AcceptableValueRange<float>(0f, 3f)));

            // 5. Munition Malfunctions
            MunitionMalfunctionsEnabled = Config.Bind("5. Munition Malfunctions", "Enabled", true,
                "Enable rare motor and control actuator failures on authoritative missiles, including bot SAMs. Seeker lock is untouched.");
            CheapMunitionFailRate = Config.Bind("5. Munition Malfunctions", "CheapMunitionFailRatePercent", 0.5f,
                new ConfigDescription("Failure chance for cheap munitions (cost < 1,000,000) in %.", new AcceptableValueRange<float>(0f, 100f)));
            StandardMunitionFailRate = Config.Bind("5. Munition Malfunctions", "StandardMunitionFailRatePercent", 0.5f,
                new ConfigDescription("Base failure chance in percent, or the middle cost tier when legacy price tiers are enabled.", new AcceptableValueRange<float>(0f, 100f)));
            HighEndMunitionFailRate = Config.Bind("5. Munition Malfunctions", "HighEndMunitionFailRatePercent", 0.5f,
                new ConfigDescription("Failure chance for high-end strategic weapons (cost > 10,000,000) in %.", new AcceptableValueRange<float>(0f, 100f)));
            UseLegacyPriceTiers = Config.Bind("5. Munition Malfunctions", "UseLegacyPriceTiers", ActivePreset.Value == ModPreset.Custom,
                "Use the original cost tiers in Custom. Named presets always use the family profiles.");
            MissileFamilyProfiles = Config.Bind("5. Munition Malfunctions", "MissileFamilyMultipliers", MunitionReliability.DefaultProfiles,
                "Semicolon-separated missile short or full names and failure-rate multipliers (name=multiplier). Unlisted rounds use the base chance.");
            missileProfiles = MunitionReliability.ParseProfiles(MissileFamilyProfiles.Value);

            // 6. Diagnostics
            VerboseDebugLog = Config.Bind("6. Diagnostics", "VerboseLogging", false,
                "Output detailed debug logs for every single malfunction and penalty event.");

            AngularTrackingLimit = Config.Bind("7. Physical Limits", "AngularTrackingLimitDegPerSecond", 30f, new ConfigDescription("Soft tracking limit based on transverse relative velocity / range; no Mach immunity.", new AcceptableValueRange<float>(1f, 180f)));
            LaserMinimumOutput = Config.Bind("7. Physical Limits", "LaserMinimumOutput", 0.65f, new ConfigDescription("Thermal output at the end of a firing burst; scales native damage, not electrical consumption.", new AcceptableValueRange<float>(0.1f, 1f)));
            FailureOnsetMin = Config.Bind("5. Munition Malfunctions", "DelayedFailureEarliestSeconds", 0.8f, new ConfigDescription("Earliest onset for in-flight failures.", new AcceptableValueRange<float>(0.1f, 30f)));
            FailureOnsetMax = Config.Bind("5. Munition Malfunctions", "DelayedFailureLatestSeconds", 3f, new ConfigDescription("Latest onset; automatically sorted against earliest.", new AcceptableValueRange<float>(0.1f, 30f)));
            IgnitionDelayDuration = Config.Bind("5. Munition Malfunctions", "FaultyIgnitionDelaySeconds", 0.6f, new ConfigDescription("Additional ignition delay for a faulty motor, after ejection. Native motor logic resumes afterward.", new AcceptableValueRange<float>(0.1f, 5f)));
            DegradedThrustMultiplier = Config.Bind("5. Munition Malfunctions", "DegradedMotorThrustMultiplier", 0.55f, new ConfigDescription("Remaining thrust for a degraded motor; native fuel use remains unchanged.", new AcceptableValueRange<float>(0.1f, 0.95f)));
            TurretSlewMultiplier = Config.Bind("2. Turret Reaction Delay", "TurretSlewMultiplier", 0.625f, new ConfigDescription("Multiplier for native traverse/elevation speed. Applies to automatic turrets, preserves manual control.", new AcceptableValueRange<float>(0.1f, 1f)));
            RadarFireControlPlanningMultiplier = Config.Bind("9. Radar Fire Control", "PlanningTimeMultiplier", 2.5f, new ConfigDescription("Scale native FireControl salvo planning time, including launchers bypassing turret aiming.", new AcceptableValueRange<float>(1f, 8f)));
            RadarSalvoIntervalMultiplier = Config.Bind("9. Radar Fire Control", "SalvoIntervalMultiplier", 2f, new ConfigDescription("Scale native interval between FireControl launches.", new AcceptableValueRange<float>(1f, 8f)));
            RadarMinimumPlanningSeconds = Config.Bind("9. Radar Fire Control", "MinimumPlanningSecondsPerShot", 1.2f, new ConfigDescription("Minimum planning time per queued shot, even if native planning time is zero.", new AcceptableValueRange<float>(0f, 10f)));
            RadarMinimumSalvoIntervalSeconds = Config.Bind("9. Radar Fire Control", "MinimumSalvoIntervalSeconds", 0.8f, new ConfigDescription("Minimum interval between queued launches, even if native interval is zero.", new AcceptableValueRange<float>(0f, 10f)));
            DefenseRolesEnabled = Config.Bind("10. Defense Roles", "Enabled", true, "Classify weapons by native gun/missile flags, range and interceptor speed; preserve native missile seekers and flight limits.");
            AreaMinimumRange = RoleSetting("AreaMinimumRangeMeters", 25000f, 5000f, 200000f);
            AreaMinimumSpeed = RoleSetting("AreaMinimumInterceptorSpeed", 1100f, 100f, 10000f);
            FastThreatSpeed = RoleSetting("FastMissileThreatSpeed", 700f, 300f, 5000f);
            GunLeadErrorDegrees = RoleSetting("GunHighSpeedLeadErrorDegrees", 2f, 0f, 10f);
            AreaReactionSeconds = RoleSetting("AreaReactionSeconds", 0.5f, 0f, 10f);
            AreaPlanningMultiplier = RoleSetting("AreaPlanningMultiplier", 1.25f, 1f, 8f);
            AreaSalvoMultiplier = RoleSetting("AreaSalvoIntervalMultiplier", 1.25f, 1f, 8f);
            TerminalBudgetAltitude = RoleSetting("TerminalBudgetAltitudeMeters", 12000f, 1000f, 30000f);
            TerminalLaunchLimit = Config.Bind("10. Defense Roles", "MaximumTerminalLaunchesPerTarget", 2, new ConfigDescription("Per battery and target during a fast descending terminal pass. Zero disables the budget. Does not remove missiles already airborne.", new AcceptableValueRange<int>(0, 10)));
            Config.SettingChanged += OnSettingChanged;
            ApplySelectedPreset();


            var harmony = new Harmony(PluginInfo.PLUGIN_GUID);
            harmony.PatchAll();

            Log.LogInfo($"{PluginInfo.PLUGIN_NAME} v{PluginInfo.PLUGIN_VERSION} initialized with operator reaction, equipment limits and munition malfunctions.");
        }

        private ConfigEntry<float> RoleSetting(string key, float value, float min, float max)
            => Config.Bind("10. Defense Roles", key, value, new ConfigDescription("Configurable gameplay envelope; not a specification of a named real-world system.", new AcceptableValueRange<float>(min, max)));

        private void ApplySelectedPreset()
        {
            var values = PresetCatalog.Get(ActivePreset.Value);
            applyingPreset = true;
            bool save = Config.SaveOnConfigSet;
            Config.SaveOnConfigSet = false;
            try
            {
                if (values != null)
                    foreach (var pair in values)
                    {
                        var field = typeof(RevertToStoneAgePlugin).GetField(pair.Key);
                        ((ConfigEntry<float>)field.GetValue(null)).Value = pair.Value;
                    }
                UpdateCachedPresetValues();
            }
            finally { Config.SaveOnConfigSet = save; applyingPreset = false; }
            Config.Save();
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            if (applyingPreset) return;
            if (args.ChangedSetting == MissileFamilyProfiles)
                missileProfiles = MunitionReliability.ParseProfiles(MissileFamilyProfiles.Value);
            if (args.ChangedSetting == ActivePreset) { ApplySelectedPreset(); return; }
            // A numeric adjustment becomes Custom so displayed values always match effective values.
            if ((args.ChangedSetting is ConfigEntry<float> || args.ChangedSetting is ConfigEntry<int>) && ActivePreset.Value != ModPreset.Custom)
            {
                applyingPreset = true;
                try { ActivePreset.Value = ModPreset.Custom; }
                finally { applyingPreset = false; }
            }
            UpdateCachedPresetValues();
        }

        public static void UpdateCachedPresetValues()
        {
            CachedLockTimeMult = TurretLockTimeMultiplier.Value;
            CachedLaserMaxFire = LaserMaxFiringTime.Value;
            CachedLaserCooldown = LaserCooldownTime.Value;
            DefenseIntegration.RefreshRoleThresholds(AreaMinimumRange.Value, AreaMinimumSpeed.Value);
            FireControlLiveTiming.Refresh();
        }
        public static float GetTargetSwitchDelay(bool missile) => missile ? MissileTargetSwitchDelay.Value : GunTargetSwitchDelay.Value;
        public static float GetFailRateForCost(float cost) => cost < 1000000f ? CheapMunitionFailRate.Value : cost < 10000000f ? StandardMunitionFailRate.Value : HighEndMunitionFailRate.Value;
        internal static float GetMissileFailureRate(Missile missile)
        {
            WeaponInfo info = missile.GetWeaponInfo();
            if (ActivePreset.Value == ModPreset.Custom && UseLegacyPriceTiers.Value)
            {
                float cost = info != null ? info.costPerRound : missile.definition != null ? missile.definition.value : 3000000f;
                return GetFailRateForCost(cost);
            }
            return MunitionReliability.Rate(missileProfiles, info != null ? info.shortName : null, info != null ? info.weaponName : null, StandardMunitionFailRate.Value);
        }
    }

    public static class PluginInfo
    {
        public const string PLUGIN_GUID = "com.xbarni.reverttostoneage";
        public const string PLUGIN_NAME = "Revert To Stone Age";
        public const string PLUGIN_VERSION = "1.11.2";
    }

    // Typed cached field delegates avoid FieldInfo.GetValue/SetValue boxing on simulation ticks.
    public static class FastReflection
    {
        internal static readonly AccessTools.FieldRef<Turret, Unit> Owner = AccessTools.FieldRefAccess<Turret, Unit>("attachedUnit");
        internal static readonly AccessTools.FieldRef<Turret, Unit> Target = AccessTools.FieldRefAccess<Turret, Unit>("target");
        internal static readonly AccessTools.FieldRef<Turret, WeaponStation> Station = AccessTools.FieldRefAccess<Turret, WeaponStation>("currentWeaponStation");
        internal static readonly AccessTools.FieldRef<Turret, float> LockTime = AccessTools.FieldRefAccess<Turret, float>("lockTime");
        internal static readonly AccessTools.FieldRef<Laser, bool> FireCommanded = AccessTools.FieldRefAccess<Laser, bool>("fireCommanded");
        internal static readonly AccessTools.FieldRef<Missile, float> Thrust = AccessTools.FieldRefAccess<Missile, float>("engineCurrentThrust");
        internal static readonly AccessTools.FieldRef<Missile, float> Throttle = AccessTools.FieldRefAccess<Missile, float>("throttle");
        internal static readonly AccessTools.FieldRef<Missile, bool> BoosterAttached = AccessTools.FieldRefAccess<Missile, bool>("boosterIsAttached");
        internal static readonly AccessTools.FieldRef<Missile, Vector3> Inputs = AccessTools.FieldRefAccess<Missile, Vector3>("inputs");
        internal static readonly AccessTools.FieldRef<AimSolver, WeaponInfo> AimInfo = AccessTools.FieldRefAccess<AimSolver, WeaponInfo>("weaponInfo");
        internal static readonly AccessTools.FieldRef<AimSolver, Unit> AimTarget = AccessTools.FieldRefAccess<AimSolver, Unit>("currentTarget");
        internal static readonly AccessTools.FieldRef<AimSolver, Transform> AimMuzzle = AccessTools.FieldRefAccess<AimSolver, Transform>("firingTransform");
        internal static readonly AccessTools.FieldRef<FireControl, System.Collections.Generic.List<WeaponStation>> ControlStations = AccessTools.FieldRefAccess<FireControl, System.Collections.Generic.List<WeaponStation>>("subscribedWeaponStations");
        internal static readonly AccessTools.FieldRef<Turret, float> Traverse = AccessTools.FieldRefAccess<Turret, float>("traverseRate");
        internal static readonly AccessTools.FieldRef<Turret, float> Elevation = AccessTools.FieldRefAccess<Turret, float>("elevationRate");
        internal static readonly AccessTools.FieldRef<Turret, bool> Manual = AccessTools.FieldRefAccess<Turret, bool>("manual");
        internal static readonly AccessTools.FieldRef<FireControl, float> Planning = AccessTools.FieldRefAccess<FireControl, float>("planningTimePerFire");
        internal static readonly AccessTools.FieldRef<FireControl, float> Salvo = AccessTools.FieldRefAccess<FireControl, float>("salvoInterval");
        public static void Initialize() { if (Owner == null) throw new InvalidOperationException("Missing game fields"); }
    }

    // Apply acquisition limits after native aiming, before FixedUpdate decides whether to fire.
    [HarmonyPatch(typeof(Turret), "AimTurret", new Type[] { typeof(WeaponStation) })]
    public static class TurretAcquisitionPatch
    {
        private class State
        {
            public Unit Target;
            public float Acquired;
            public float LockMultiplier = 1f;
            public float StableTime;
            public float? LastAligned;
            public bool LostAlignment;
        }
        private static readonly ConditionalWeakTable<Turret, State> States = new ConditionalWeakTable<Turret, State>();
        private static void Prefix(Turret __instance, out Vector2 __state)
        {
            __state = new Vector2(FastReflection.Traverse(__instance), FastReflection.Elevation(__instance));
            if (!RevertToStoneAgePlugin.TurretDelayEnabled.Value || FastReflection.Manual(__instance)) return;
            if (RevertToStoneAgePlugin.DefenseRolesEnabled.Value) return; // Native drives for role-aware air defense.
            FastReflection.Traverse(__instance) *= RevertToStoneAgePlugin.TurretSlewMultiplier.Value;
            FastReflection.Elevation(__instance) *= RevertToStoneAgePlugin.TurretSlewMultiplier.Value;
        }
        private static Exception Finalizer(Turret __instance, Vector2 __state, Exception __exception)
        {
            FastReflection.Traverse(__instance) = __state.x;
            FastReflection.Elevation(__instance) = __state.y;
            return __exception;
        }
        private static void Postfix(Turret __instance, ref bool __result)
        {
            State state = States.GetOrCreateValue(__instance);
            bool manual = FastReflection.Manual(__instance);
            bool delay = RevertToStoneAgePlugin.TurretDelayEnabled.Value;
            bool tracking = RevertToStoneAgePlugin.TrackingJitterEnabled.Value;
            WeaponInfo info = FastReflection.Station(__instance)?.WeaponInfo;
            DefenseRole role = !manual && (delay || tracking) && RevertToStoneAgePlugin.DefenseRolesEnabled.Value
                ? DefenseIntegration.Role(info) : DefenseRole.Other;
            bool quickSettling = role == DefenseRole.Gun || role == DefenseRole.AreaDefense;
            float roleLock = quickSettling ? 1.1f : RevertToStoneAgePlugin.CachedLockTimeMult;
            float mult = delay && !manual ? roleLock : 1f;
            if (mult != state.LockMultiplier)
            {
                FastReflection.LockTime(__instance) = FastReflection.LockTime(__instance) / state.LockMultiplier * mult;
                state.LockMultiplier = mult;
            }
            if (manual)
            {
                state.Target = null;
                state.LastAligned = null;
                return;
            }
            Unit target = FastReflection.Target(__instance);
            float now = Time.time;
            if (target == null)
            {
                state.LostAlignment = true;
                return;
            }
            if (target != state.Target)
            {
                state.Target = target;
                state.Acquired = now;
                state.StableTime = 0f;
                state.LastAligned = null;
                state.LostAlignment = false;
            }
            if (tracking)
                __result = UpdateTracking(__instance, state, target, now, quickSettling, __result);
            else
            {
                state.StableTime = 0f;
                state.LastAligned = null;
            }

            if (!delay || !__result) return;
            float reaction = role == DefenseRole.AreaDefense ? RevertToStoneAgePlugin.AreaReactionSeconds.Value
                : RevertToStoneAgePlugin.GetTargetSwitchDelay(info != null && info.missile);
            if (now - state.Acquired < reaction) __result = false;
        }

        private static bool UpdateTracking(Turret turret, State state, Unit target, float now, bool quickSettling, bool aligned)
        {
            if (!aligned)
            {
                state.LostAlignment = true;
                return false;
            }
            Vector3 offset = target.transform.position - turret.transform.position;
            Vector3 velocity = target.rb != null ? target.rb.linearVelocity : target.transform.forward * target.speed;
            Unit owner = FastReflection.Owner(turret);
            if (owner != null && owner.rb != null) velocity -= owner.rb.linearVelocity;
            float angular = Vector3.Cross(offset, velocity).magnitude / Mathf.Max(1f, offset.sqrMagnitude) * Mathf.Rad2Deg;
            float limit = Mathf.Clamp(RevertToStoneAgePlugin.AngularTrackingLimit.Value, 1f, 180f);
            float settling = RevertToStoneAgePlugin.TrackingConvergenceTime.Value;
            if (quickSettling) { limit = 90f; settling = Mathf.Min(settling, 0.25f); }
            if (angular > limit)
            {
                state.LostAlignment = true;
                return false;
            }

            float step = Time.fixedDeltaTime;
            if (state.LastAligned.HasValue)
            {
                float gap = Mathf.Max(0f, now - state.LastAligned.Value - step);
                if (state.LostAlignment || gap > step * 0.5f)
                {
                    float memory = RevertToStoneAgePlugin.TrackingMemory.Value;
                    state.StableTime = memory > 0f ? BalanceRules.RetainStability(state.StableTime, gap, memory) : 0f;
                    if (memory > 0f && gap >= memory) state.Acquired = now;
                }
            }
            state.LastAligned = now;
            state.LostAlignment = false;
            state.StableTime = BalanceRules.AdvanceStability(state.StableTime, step, angular, limit, settling);
            return state.StableTime >= settling;
        }
    }

    [HarmonyPatch(typeof(Laser), "Fire")]
    public static class LaserThermalFirePatch
    {
        internal static readonly ConditionalWeakTable<Laser, LaserThermalState> States = new ConditionalWeakTable<Laser, LaserThermalState>();

        internal static void CoolTo(LaserThermalState state, double time)
            => state.CoolTo(time, RevertToStoneAgePlugin.CachedLaserCooldown, RevertToStoneAgePlugin.LaserRestartHeat.Value);

        private static bool Prefix(Laser __instance)
        {
            if (!RevertToStoneAgePlugin.LaserThermalEnabled.Value) return true;
            var state = States.GetOrCreateValue(__instance);
            if (state.Overheated) CoolTo(state, Time.fixedTimeAsDouble);
            return !state.Overheated;
        }
    }

    // Native damage uses these fields; restore after each simulation tick, including exceptions.
    [HarmonyPatch(typeof(Laser), "FixedUpdate")]
    public static class LaserOutputPatch
    {
        private static readonly AccessTools.FieldRef<Laser, float> Blast = AccessTools.FieldRefAccess<Laser, float>("blastDamage");
        private static readonly AccessTools.FieldRef<Laser, float> Fire = AccessTools.FieldRefAccess<Laser, float>("fireDamage");
        private static readonly AccessTools.FieldRef<Laser, Renderer> Beam = AccessTools.FieldRefAccess<Laser, Renderer>("beamRenderer");
        private struct Tick
        {
            public LaserThermalState Thermal;
            public Vector2 OriginalDamage;
            public bool ScaledDamage;
        }

        private static void Prefix(Laser __instance, out Tick __state)
        {
            __state = default;
            if (!RevertToStoneAgePlugin.LaserThermalEnabled.Value || !LaserThermalFirePatch.States.TryGetValue(__instance, out var state)) return;
            __state.Thermal = state;
            LaserThermalFirePatch.CoolTo(state, Time.fixedTimeAsDouble - Time.fixedDeltaTime);
            if (state.Overheated) FastReflection.FireCommanded(__instance) = false;
            if (!FastReflection.FireCommanded(__instance) || state.Heat <= 0f) return;

            __state.OriginalDamage = new Vector2(Blast(__instance), Fire(__instance));
            __state.ScaledDamage = true;
            float output = Mathf.Lerp(1f, RevertToStoneAgePlugin.LaserMinimumOutput.Value, state.Heat);
            Blast(__instance) *= output;
            Fire(__instance) *= output;
        }

        private static void Postfix(Laser __instance, Tick __state, bool __runOriginal)
        {
            if (!__runOriginal || __state.Thermal == null) return;
            Renderer beam = Beam(__instance);
            double now = Time.fixedTimeAsDouble;
            if (beam != null && beam.enabled)
                __state.Thermal.Emit(now, Time.fixedDeltaTime, RevertToStoneAgePlugin.CachedLaserMaxFire);
            else
                LaserThermalFirePatch.CoolTo(__state.Thermal, now);
        }

        private static Exception Finalizer(Laser __instance, Tick __state, Exception __exception)
        {
            if (__state.ScaledDamage)
            {
                Blast(__instance) = __state.OriginalDamage.x;
                Fire(__instance) = __state.OriginalDamage.y;
            }
            return __exception;
        }
    }

    [HarmonyPatch(typeof(FireControl), "PlanSalvo")]
    public static class FireControlPlanningPatch
    {
        private static void Prefix(FireControl __instance) { FireControlLiveTiming.Register(__instance); }
    }
    [HarmonyPatch(typeof(FireControl), "LaunchSalvo")]
    public static class FireControlSalvoPatch
    {
        private static void Prefix(FireControl __instance) { FireControlLiveTiming.Register(__instance); }
    }
    // Async state machines read fields after awaits. Keep them scaled while active and refresh on config changes.
    public static class FireControlLiveTiming
    {
        private class State { public float Planning; public float Salvo; public bool Initialized; }
        private static readonly ConditionalWeakTable<FireControl, State> States = new ConditionalWeakTable<FireControl, State>();
        private static readonly System.Collections.Generic.List<WeakReference> Controls = new System.Collections.Generic.List<WeakReference>();
        internal static void Register(FireControl control)
        {
            var state = States.GetOrCreateValue(control);
            if (!state.Initialized)
            {
                state.Planning = FastReflection.Planning(control); state.Salvo = FastReflection.Salvo(control);
                state.Initialized = true; Controls.Add(new WeakReference(control));
            }
            Apply(control, state);
        }
        private static void Apply(FireControl control, State state)
        {
            bool enabled = RevertToStoneAgePlugin.TurretDelayEnabled.Value && control.TryGetRadar(out _);
            bool area = enabled && RevertToStoneAgePlugin.DefenseRolesEnabled.Value
                && FastReflection.ControlStations(control).Exists(station => station != null && DefenseIntegration.Role(station.WeaponInfo) == DefenseRole.AreaDefense);
            float planning = area ? RevertToStoneAgePlugin.AreaPlanningMultiplier.Value : RevertToStoneAgePlugin.RadarFireControlPlanningMultiplier.Value;
            float salvo = area ? RevertToStoneAgePlugin.AreaSalvoMultiplier.Value : RevertToStoneAgePlugin.RadarSalvoIntervalMultiplier.Value;
            float minPlanning = area ? RevertToStoneAgePlugin.AreaReactionSeconds.Value : RevertToStoneAgePlugin.RadarMinimumPlanningSeconds.Value;
            float minSalvo = area ? 0.5f : RevertToStoneAgePlugin.RadarMinimumSalvoIntervalSeconds.Value;
            FastReflection.Planning(control) = enabled ? BalanceRules.ScaleTiming(state.Planning, planning, minPlanning) : state.Planning;
            FastReflection.Salvo(control) = enabled ? BalanceRules.ScaleTiming(state.Salvo, salvo, minSalvo) : state.Salvo;
        }
        internal static void Refresh()
        {
            for (int i = Controls.Count - 1; i >= 0; i--)
            {
                var control = Controls[i].Target as FireControl;
                if (control == null) { Controls.RemoveAt(i); continue; }
                if (States.TryGetValue(control, out var state)) Apply(control, state);
            }
        }
    }

    [HarmonyPatch(typeof(Missile), "StartMissile")]
    public static class MissileMalfunctionInitPatch
    {
        internal class State
        {
            public MissileFailure Failure;
            public float Onset;
            public float IgnitionDelay;
            public float IgnitionDelayEnd = -1f;
            public float JamInput;
            private bool reportedActive;

            internal void ReportActive(Missile missile)
            {
                if (reportedActive) return;
                reportedActive = true;
                if (RevertToStoneAgePlugin.VerboseDebugLog.Value)
                    RevertToStoneAgePlugin.Log.LogInfo($"Missile failure applied: {Failure}; age: {missile.timeSinceSpawn:F2}s; owner: {missile.owner}");
            }
        }
        internal static readonly ConditionalWeakTable<Missile, State> States = new ConditionalWeakTable<Missile, State>();
        internal static bool TryActive(Missile missile, out State state)
        {
            state = null;
            return RevertToStoneAgePlugin.MunitionMalfunctionsEnabled.Value && missile.LocalSim && States.TryGetValue(missile, out state) && missile.timeSinceSpawn >= state.Onset;
        }
        private static void Postfix(Missile __instance)
        {
            States.Remove(__instance);
            if (!__instance.LocalSim || !RevertToStoneAgePlugin.MunitionMalfunctionsEnabled.Value) return;
            float chance = RevertToStoneAgePlugin.GetMissileFailureRate(__instance);
            if (!BalanceRules.RollMalfunction(chance, UnityEngine.Random.value)) return;
            MissileFailure failure = BalanceRules.SelectFailure(UnityEngine.Random.value);
            float min = Mathf.Min(RevertToStoneAgePlugin.FailureOnsetMin.Value, RevertToStoneAgePlugin.FailureOnsetMax.Value);
            float max = Mathf.Max(RevertToStoneAgePlugin.FailureOnsetMin.Value, RevertToStoneAgePlugin.FailureOnsetMax.Value);
            float onset = (failure == MissileFailure.IgnitionFailure || failure == MissileFailure.IgnitionDelay) ? 0f : UnityEngine.Random.Range(min, max);
            States.Add(__instance, new State { Failure = failure, Onset = onset, IgnitionDelay = RevertToStoneAgePlugin.IgnitionDelayDuration.Value, JamInput = UnityEngine.Random.value < 0.5f ? -0.25f : 0.25f });
            if (RevertToStoneAgePlugin.VerboseDebugLog.Value) RevertToStoneAgePlugin.Log.LogInfo($"Missile failure scheduled: {failure}, chance {chance:F2}%, onset {onset:F2}s; owner: {__instance.owner}");
        }
    }

    [HarmonyPatch(typeof(Missile), "MotorThrust")]
    public static class MissileMotorFailurePatch
    {
        private static bool Prefix(Missile __instance, out float? __state)
        {
            __state = null;
            if (!MissileMalfunctionInitPatch.TryActive(__instance, out var state)) return true;
            if (FastReflection.BoosterAttached(__instance)) return true;
            float age = __instance.timeSinceSpawn;
            if (state.Failure == MissileFailure.IgnitionDelay && state.IgnitionDelayEnd < 0f)
                state.IgnitionDelayEnd = age + state.IgnitionDelay;
            if (BalanceRules.IsMotorBlocked(state.Failure, age, state.Onset, state.IgnitionDelayEnd))
            {
                FastReflection.Thrust(__instance) = 0f;
                state.ReportActive(__instance);
                return false;
            }
            if (state.Failure == MissileFailure.ReducedThrust)
            {
                ref float throttle = ref FastReflection.Throttle(__instance);
                __state = throttle;
                throttle *= RevertToStoneAgePlugin.DegradedThrustMultiplier.Value;
                state.ReportActive(__instance);
            }
            return true;
        }

        private static void Finalizer(Missile __instance, float? __state)
        {
            if (__state.HasValue) FastReflection.Throttle(__instance) = __state.Value;
        }
    }

    [HarmonyPatch(typeof(Missile), "Steering")]
    public static class MissileActuatorFailurePatch
    {
        private static void Postfix(Missile __instance)
        {
            if (!MissileMalfunctionInitPatch.TryActive(__instance, out var state)) return;
            // One actuator is stuck; leave native yaw/roll response and aerodynamics intact.
            Vector3 input = FastReflection.Inputs(__instance);
            if (state.Failure == MissileFailure.ActuatorJam) input.x = state.JamInput;
            else if (state.Failure == MissileFailure.ReducedControlAuthority) input *= 0.4f;
            else return;
            FastReflection.Inputs(__instance) = input;
            state.ReportActive(__instance);
        }
    }
}
