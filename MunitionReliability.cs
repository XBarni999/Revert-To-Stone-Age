using System;
using System.Collections.Generic;
using System.Globalization;

namespace RevertToStoneAge
{
    internal static class MunitionReliability
    {
        internal const string DefaultProfiles = "AAM-29=0.85;AAM-36=0.85;NL-98=0.85;MMR-S3=0.9;IRM-S1=0.9;IRM-S2=0.9;ARAD-116=1.1;ARAD-45=1.1";

        internal static Dictionary<string, float> ParseProfiles(string profiles)
        {
            var result = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            foreach (string profile in profiles.Split(';'))
            {
                int separator = profile.IndexOf('=');
                if (separator <= 0) continue;
                string name = profile.Substring(0, separator).Trim();
                if (name.Length == 0) continue;
                if (float.TryParse(profile.Substring(separator + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float multiplier)
                    && multiplier >= 0f && multiplier <= 10f)
                    result[name] = multiplier;
            }
            return result;
        }

        internal static float Rate(Dictionary<string, float> profiles, string shortName, string fullName, float baseRate)
        {
            if (baseRate >= 100f) return 100f;
            if ((shortName != null && profiles.TryGetValue(shortName, out float multiplier))
                || (fullName != null && profiles.TryGetValue(fullName, out multiplier)))
                return Math.Min(100f, baseRate * multiplier);
            return baseRate;
        }
    }
}
