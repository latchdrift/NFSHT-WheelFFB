using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NFSHTWheelFFB
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "latchdrift.nfsht.wheelffb";
        public const string Name = "NFSHT Wheel FFB";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;

        ConfigEntry<bool> cEnabled, cDebug, cInvertLateral, cInvertImpacts;
        ConfigEntry<string> cDevice;
        ConfigEntry<int> cMasterGain, cHitMs, cImpactMs, cLandMs;
        ConfigEntry<float> cMenuSpring, cSpringMin, cSpringMax, cLateralGain;
        ConfigEntry<float> cHitGain, cHitScale, cHitThreshold, cVibGain, cVibScale, cVibFreqOverride;
        ConfigEntry<float> cImpactGain, cImpactRumble, cImpactMin, cImpactMax, cCollMin, cCollMax, cScrapeGain;
        ConfigEntry<float> cLandGain, cLandMin, cLandMax, cAirSpring;

        SdlHaptic hap;
        int openTries;
        float nextOpen, nextApply, nextStats;
        float joltLevel, joltUntil, burstLevel, burstUntil, burstPeriod = 45f, landLevel, landUntil;

        int stImpacts, stLands;
        float stMaxHit, stMaxVib, stMinSide = 999f, stMaxSide = -999f, stMaxSpeed, stMaxDv, stMaxColl, stMaxLand;

        void Awake()
        {
            Log = Logger;
            BindConfig();
            if (!cEnabled.Value) { Log.LogInfo("Disabled in config"); return; }

            var h = new Harmony(Guid);
            Patch(h, typeof(P_SendCarInfo));
            Patch(h, typeof(P_SendForceFactor));
            Patch(h, typeof(P_EnableWheel));
            Patch(h, typeof(P_PhysicsTick));
            Patch(h, typeof(P_CollisionEnter));
            Patch(h, typeof(P_CollisionStay));

            TryOpen();
        }

        void BindConfig()
        {
            cEnabled = Config.Bind("General", "Enabled", true, "Enable force feedback");
            cDevice = Config.Bind("General", "DeviceName", "", "Part of the wheel name to use (e.g. G920, G29, T300). Empty = first force feedback device");
            cMasterGain = Config.Bind("General", "MasterGain", 100, "Overall strength 0-100");
            cDebug = Config.Bind("General", "DebugStats", false, "Write game values to BepInEx/LogOutput.log every 5 s (useful for tuning)");

            cMenuSpring = Config.Bind("Spring", "MenuSpring", 0.20f, "Centering outside a race 0-1");
            cSpringMin = Config.Bind("Spring", "SpringMin", 0.20f, "Centering in a race at standstill 0-1");
            cSpringMax = Config.Bind("Spring", "SpringMax", 0.80f, "Centering in a race at top speed 0-1");

            cLateralGain = Config.Bind("Lateral", "LateralGain", 0.60f, "Cornering weight 0-1");
            cInvertLateral = Config.Bind("Lateral", "InvertLateral", false, "Invert the cornering weight direction");

            cHitGain = Config.Bind("Hits", "HitGain", 1.0f, "Jolt for destructible props reported by the game 0-1");
            cHitScale = Config.Bind("Hits", "HitScale", 22f, "Game value that gives a full-strength prop jolt");
            cHitThreshold = Config.Bind("Hits", "HitThreshold", 0.05f, "Smaller prop hits are ignored");
            cHitMs = Config.Bind("Hits", "HitDurationMs", 200, "Prop jolt duration in ms");

            cVibGain = Config.Bind("Vibration", "VibGain", 0.80f, "Drift / off-road vibration 0-1");
            cVibScale = Config.Bind("Vibration", "VibScale", 0.25f, "Game value that gives full vibration");
            cVibFreqOverride = Config.Bind("Vibration", "FrequencyOverride", 0f, "Vibration frequency in Hz; 0 = the game's value");

            cImpactGain = Config.Bind("Impacts", "ImpactGain", 1.0f, "Wheel jolt on car and wall impacts 0-1");
            cImpactRumble = Config.Bind("Impacts", "ImpactRumble", 0.7f, "Shake that comes with an impact 0-1");
            cImpactMin = Config.Bind("Impacts", "ImpactMinDv", 0.8f, "Velocity change (m/s per physics step) where impacts start to be felt");
            cImpactMax = Config.Bind("Impacts", "ImpactMaxDv", 7f, "Velocity change (m/s per physics step) for a full-strength impact");
            cCollMin = Config.Bind("Impacts", "CollisionMinSpeed", 1.5f, "Collision speed (m/s) where impacts start to be felt");
            cCollMax = Config.Bind("Impacts", "CollisionMaxSpeed", 12f, "Collision speed (m/s) for a full-strength impact");
            cImpactMs = Config.Bind("Impacts", "ImpactDurationMs", 220, "Impact jolt duration in ms");
            cInvertImpacts = Config.Bind("Impacts", "InvertImpacts", false, "Invert the side of the impact jolt");
            cScrapeGain = Config.Bind("Impacts", "ScrapeGain", 0.35f, "Vibration while scraping walls or cars 0-1");

            cLandGain = Config.Bind("Jumps", "LandGain", 1.0f, "Landing thump 0-1");
            cLandMin = Config.Bind("Jumps", "LandMinDv", 1.0f, "Vertical velocity change (m/s) where landings start to be felt");
            cLandMax = Config.Bind("Jumps", "LandMaxDv", 7f, "Vertical velocity change (m/s) for a full-strength landing");
            cLandMs = Config.Bind("Jumps", "LandDurationMs", 250, "Landing thump duration in ms");
            cAirSpring = Config.Bind("Jumps", "AirSpring", 0.3f, "Centering multiplier while airborne (light wheel)");
        }

        static void Patch(Harmony h, Type t)
        {
            try { h.CreateClassProcessor(t).Patch(); Log.LogInfo("Patched: " + t.Name); }
            catch (Exception e) { Log.LogWarning("Patch failed " + t.Name + ": " + e.Message); }
        }

        void TryOpen()
        {
            openTries++;
            var hh = new SdlHaptic();
            if (hh.Open(cDevice.Value))
            {
                hap = hh;
                hap.SetGain(cMasterGain.Value);
                Log.LogInfo("Force feedback ready (attempt " + openTries + ")");
            }
            else
            {
                hap = null;
                nextOpen = Time.realtimeSinceStartup + 3f;
                Log.LogWarning("Wheel not available, retrying in 3 s (attempt " + openTries + ")");
            }
        }

        static float Map(float v, float lo, float hi)
        {
            if (v <= lo) return 0f;
            return Mathf.Clamp01((v - lo) / Mathf.Max(0.001f, hi - lo));
        }

        void Update()
        {
            if (hap == null)
            {
                if (cEnabled.Value && openTries > 0 && openTries < 40 && Time.realtimeSinceStartup > nextOpen) TryOpen();
                return;
            }
            float now = Time.realtimeSinceStartup;
            if (now < nextApply) return;
            nextApply = now + 1f / 60f;

            bool racing = Telemetry.WheelEnabled && (now - Telemetry.LastCarInfo) < 0.5f;
            float spring, lateral = 0f, vib = 0f, period = 33f;

            if (!Telemetry.WheelEnabled) spring = 0f;
            else if (!racing) spring = cMenuSpring.Value;
            else
            {
                spring = Mathf.Lerp(cSpringMin.Value, cSpringMax.Value, Mathf.Clamp01(Telemetry.Speed01)) * Mathf.Clamp01(Telemetry.ForceFactor);
                lateral = Mathf.Clamp(Telemetry.HitSide / 50f, -1f, 1f) * cLateralGain.Value * (cInvertLateral.Value ? -1f : 1f);

                if (Telemetry.HitProps > cHitThreshold.Value)
                {
                    float sign = Telemetry.HitSide >= 0f ? 1f : -1f;
                    joltLevel = Mathf.Clamp01(Telemetry.HitProps / Mathf.Max(0.0001f, cHitScale.Value)) * cHitGain.Value * sign;
                    joltUntil = now + cHitMs.Value / 1000f;
                    Telemetry.HitProps = 0f;
                }
                if (Telemetry.VibEnable != 0 && Telemetry.VibIntensity > 0f)
                {
                    vib = Mathf.Clamp01(Telemetry.VibIntensity / Mathf.Max(0.0001f, cVibScale.Value)) * cVibGain.Value;
                    float f = cVibFreqOverride.Value > 0f ? cVibFreqOverride.Value : (Telemetry.VibFreq > 0f ? Telemetry.VibFreq : 30f);
                    period = Mathf.Clamp(1000f / f, 10f, 500f);
                }

                float imp = Mathf.Max(Map(Telemetry.DvImpact, cImpactMin.Value, cImpactMax.Value), Map(Telemetry.CollSpeed, cCollMin.Value, cCollMax.Value));
                if (imp > 0f)
                {
                    float side = Mathf.Abs(Telemetry.DvSide) > 0.01f ? Mathf.Sign(Telemetry.DvSide) : Telemetry.CollSide;
                    if (cInvertImpacts.Value) side = -side;
                    joltLevel = imp * cImpactGain.Value * side;
                    joltUntil = now + cImpactMs.Value / 1000f;
                    burstLevel = Mathf.Max(now < burstUntil ? burstLevel : 0f, imp * cImpactRumble.Value);
                    burstUntil = now + cImpactMs.Value / 1000f;
                    burstPeriod = 45f;
                    stImpacts++;
                }
                float land = Map(Telemetry.DvLand, cLandMin.Value, cLandMax.Value);
                if (land > 0f)
                {
                    float lv = land * cLandGain.Value;
                    if (lv > burstLevel || now >= burstUntil) { burstLevel = lv; burstPeriod = 70f; }
                    burstUntil = now + cLandMs.Value / 1000f;
                    landUntil = burstUntil; landLevel = lv;
                    stLands++;
                }
                stMaxDv = Mathf.Max(stMaxDv, Telemetry.DvImpact);
                stMaxColl = Mathf.Max(stMaxColl, Telemetry.CollSpeed);
                stMaxLand = Mathf.Max(stMaxLand, Telemetry.DvLand);
                Telemetry.ClearImpulses();

                if (Telemetry.Airborne) { spring *= cAirSpring.Value; lateral = 0f; }
                if (now < landUntil) spring = Mathf.Min(1f, spring + landLevel * 0.5f);

                if (now < burstUntil && burstLevel > vib) { vib = burstLevel; period = burstPeriod; }
                if (now < Telemetry.ScrapeUntil && Telemetry.ScrapeSpeed > 3f)
                {
                    float sc = cScrapeGain.Value * Mathf.Clamp01(Telemetry.ScrapeSpeed / 25f);
                    if (sc > vib) { vib = sc; period = 35f; }
                }
            }

            float constant = lateral + (now < joltUntil ? joltLevel : 0f);
            hap.Apply(spring, Mathf.Clamp(constant, -1f, 1f), vib, period);

            if (cDebug.Value && racing) Stats(now);
        }

        void Stats(float now)
        {
            stMaxHit = Mathf.Max(stMaxHit, Telemetry.HitPropsWindowMax);
            stMaxVib = Mathf.Max(stMaxVib, Telemetry.VibIntensity);
            stMinSide = Mathf.Min(stMinSide, Telemetry.HitSide);
            stMaxSide = Mathf.Max(stMaxSide, Telemetry.HitSide);
            stMaxSpeed = Mathf.Max(stMaxSpeed, Telemetry.Speed01);
            if (now < nextStats) return;
            nextStats = now + 5f;
            Log.LogInfo(string.Format("stats: speed={0:0.00} propHit={1:0.0} side={2:0.0}..{3:0.0} vib={4:0.000} vibHz={5:0} | impacts={6} dv={7:0.0} coll={8:0.0} landings={9} landDv={10:0.0}",
                stMaxSpeed, stMaxHit, stMinSide, stMaxSide, stMaxVib, Telemetry.VibFreq, stImpacts, stMaxDv, stMaxColl, stLands, stMaxLand));
            stMaxHit = stMaxVib = stMaxSpeed = stMaxDv = stMaxColl = stMaxLand = 0f;
            stMinSide = 999f; stMaxSide = -999f; stImpacts = stLands = 0;
            Telemetry.HitPropsWindowMax = 0f;
        }

        void OnApplicationQuit() { Shutdown(); }
        void OnDestroy() { Shutdown(); }
        void Shutdown() { if (hap != null) { hap.Close(); hap = null; } }
    }
}
