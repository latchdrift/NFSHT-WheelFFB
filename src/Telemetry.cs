namespace NFSHTWheelFFB
{
    internal static class Telemetry
    {
        // SteeringManager.SendCarInfo
        public static float Speed01, HitProps, HitSide, VibFreq, VibIntensity;
        public static int Offroad, VibEnable;
        public static float LastCarInfo = -100f;
        public static float HitPropsWindowMax;

        // SteeringManager.SendForceFactor / EnableWheel
        public static float ForceFactor = 1f;
        public static bool WheelEnabled = true;

        // Car physics (Rigidbody / collisions)
        public static float DvImpact, DvSide, DvLand, CollSpeed, CollSide = 1f;
        public static float ScrapeUntil, ScrapeSpeed;
        public static bool Airborne;

        public static void ClearImpulses()
        {
            DvImpact = 0f; DvSide = 0f; DvLand = 0f; CollSpeed = 0f;
        }
    }
}
