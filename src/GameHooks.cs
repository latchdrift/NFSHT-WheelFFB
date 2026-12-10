using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NFSHTWheelFFB
{
    // Everything that is specific to Need for Speed Heat Takedown lives in this file.
    internal static class GameHooks
    {
        public const string SteeringManagerType = "SBK.SteeringSystem.SteeringManager";
        public const string CarControllerType = "CarController";

        static FieldInfo fSpeed, fHitProps, fHitSide, fVibFreq, fVibInt, fOffroad, fVibEnable;
        static PropertyInfo pRigidBody, pIsJumping;
        static int layWall = -1, layCar = -1, layAI = -1, layTakedown = -1, layBumper = -1;

        static object localCar, lastCar;
        static Vector3 lastVel;
        static float lastT = -1f;

        public static void OnCarInfo(object ci)
        {
            if (ci == null) return;
            if (fSpeed == null)
            {
                Type t = ci.GetType();
                const BindingFlags b = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                fSpeed = t.GetField("fSpeed", b);
                fHitProps = t.GetField("fHitProps", b);
                fHitSide = t.GetField("fHitSide", b);
                fVibFreq = t.GetField("VibrationFrequence", b);
                fVibInt = t.GetField("VibrationIntencity", b);
                fOffroad = t.GetField("iOffroad", b);
                fVibEnable = t.GetField("EnableVibration", b);
            }
            Telemetry.Speed01 = (float)fSpeed.GetValue(ci);
            float hp = (float)fHitProps.GetValue(ci);
            if (hp > Telemetry.HitProps) Telemetry.HitProps = hp;
            if (hp > Telemetry.HitPropsWindowMax) Telemetry.HitPropsWindowMax = hp;
            Telemetry.HitSide = (float)fHitSide.GetValue(ci);
            Telemetry.VibFreq = (float)fVibFreq.GetValue(ci);
            Telemetry.VibIntensity = (float)fVibInt.GetValue(ci);
            Telemetry.Offroad = Convert.ToInt32(fOffroad.GetValue(ci));
            Telemetry.VibEnable = Convert.ToInt32(fVibEnable.GetValue(ci));
            Telemetry.LastCarInfo = Time.realtimeSinceStartup;
        }

        static void Init(Type carType)
        {
            if (pRigidBody != null) return;
            pRigidBody = AccessTools.Property(carType, "RigidBody");
            pIsJumping = AccessTools.Property(carType, "IsJumping");
            Type u = AccessTools.TypeByName("NFSUtils");
            if (u == null) return;
            layWall = Layer(u, "WALL_LAYER");
            layCar = Layer(u, "CAR_LAYER");
            layAI = Layer(u, "AI_LAYER");
            layTakedown = Layer(u, "TAKEDOWN_LAYER");
            layBumper = Layer(u, "CARBUMPER_LAYER");
        }

        static int Layer(Type u, string name)
        {
            FieldInfo f = AccessTools.Field(u, name);
            return f == null ? -1 : (int)f.GetValue(null);
        }

        static bool IsHitLayer(int l)
        {
            return l == layWall || l == layCar || l == layAI || l == layTakedown || l == layBumper;
        }

        // Called on every physics step for the car that owns the steering (the local player).
        public static void OnPhysicsTick(object car)
        {
            Init(car.GetType());
            localCar = car;
            Rigidbody rb = pRigidBody.GetValue(car, null) as Rigidbody;
            if (rb == null) return;
            Telemetry.Airborne = pIsJumping != null && (bool)pIsJumping.GetValue(car, null);

            Vector3 v = rb.velocity;
            float t = Time.fixedTime;
            if (car == lastCar && lastT >= 0f && t > lastT && t - lastT < 0.1f && !rb.isKinematic)
            {
                Vector3 dv = rb.transform.InverseTransformDirection(v - lastVel);
                float back = Mathf.Min(dv.z, 0f);
                float mag = Mathf.Sqrt(dv.x * dv.x + back * back);
                if (mag < 40f && mag > Telemetry.DvImpact)
                {
                    Telemetry.DvImpact = mag;
                    Telemetry.DvSide = Mathf.Abs(dv.x) > 0.3f * mag ? dv.x : 0f;
                }
                if (dv.y > Telemetry.DvLand && dv.y < 40f) Telemetry.DvLand = dv.y;
            }
            lastVel = v; lastT = t; lastCar = car;
        }

        public static void OnCollision(object car, Collision c, bool stay)
        {
            if (c == null || localCar == null || !ReferenceEquals(car, localCar)) return;
            if (!IsHitLayer(c.gameObject.layer)) return;
            Component comp = (Component)car;
            if (stay)
            {
                Telemetry.ScrapeUntil = Time.realtimeSinceStartup + 0.12f;
                Rigidbody rb = pRigidBody.GetValue(car, null) as Rigidbody;
                Telemetry.ScrapeSpeed = rb != null ? rb.velocity.magnitude : 0f;
                return;
            }
            Vector3 rv = c.relativeVelocity;
            float sp = rv.magnitude;
            if (c.contactCount > 0)
            {
                ContactPoint cp = c.GetContact(0);
                sp = Mathf.Abs(Vector3.Dot(rv, cp.normal));
                float d = Vector3.Dot(comp.transform.right, cp.point - comp.transform.position);
                Telemetry.CollSide = d >= 0f ? -1f : 1f;
            }
            if (sp > Telemetry.CollSpeed) Telemetry.CollSpeed = sp;
        }

        public static MethodBase Find(string type, string method)
        {
            Type t = AccessTools.TypeByName(type);
            return t == null ? null : AccessTools.Method(t, method);
        }
    }

    [HarmonyPatch]
    static class P_SendCarInfo
    {
        static MethodBase TargetMethod() { return GameHooks.Find(GameHooks.SteeringManagerType, "SendCarInfo"); }
        static void Postfix(object[] __args) { try { GameHooks.OnCarInfo(__args[0]); } catch { } }
    }

    [HarmonyPatch]
    static class P_SendForceFactor
    {
        static MethodBase TargetMethod() { return GameHooks.Find(GameHooks.SteeringManagerType, "SendForceFactor"); }
        static void Postfix(object[] __args)
        {
            try
            {
                Telemetry.ForceFactor = (float)__args[0];
                Plugin.Log.LogInfo(string.Format("SendForceFactor force={0} outOfTrack={1} hit={2} diff={3}", __args[0], __args[1], __args[2], __args[3]));
            }
            catch { }
        }
    }

    [HarmonyPatch]
    static class P_EnableWheel
    {
        static MethodBase TargetMethod() { return GameHooks.Find(GameHooks.SteeringManagerType, "EnableWheel"); }
        static void Postfix(object[] __args) { try { Telemetry.WheelEnabled = (bool)__args[0]; } catch { } }
    }

    [HarmonyPatch]
    static class P_PhysicsTick
    {
        static MethodBase TargetMethod() { return GameHooks.Find(GameHooks.CarControllerType, "SendPhysicToSteering"); }
        static void Postfix(object __instance) { try { GameHooks.OnPhysicsTick(__instance); } catch { } }
    }

    [HarmonyPatch]
    static class P_CollisionEnter
    {
        static MethodBase TargetMethod() { return GameHooks.Find(GameHooks.CarControllerType, "OnCollisionEnter"); }
        static void Postfix(object __instance, object[] __args) { try { GameHooks.OnCollision(__instance, __args[0] as Collision, false); } catch { } }
    }

    [HarmonyPatch]
    static class P_CollisionStay
    {
        static MethodBase TargetMethod() { return GameHooks.Find(GameHooks.CarControllerType, "OnCollisionStay"); }
        static void Postfix(object __instance, object[] __args) { try { GameHooks.OnCollision(__instance, __args[0] as Collision, true); } catch { } }
    }
}
