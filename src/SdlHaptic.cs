using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace NFSHTWheelFFB
{
    // Minimal SDL2 haptic wrapper: one spring, one constant force and one sine effect.
    // Game-independent; reusable for other titles.
    internal sealed class SdlHaptic
    {
        const string D = "SDL2";
        const uint INIT_JOYSTICK = 0x200, INIT_HAPTIC = 0x1000;
        const ushort T_CONSTANT = 1, T_SINE = 2, T_SPRING = 128;

        // Effects are finite and re-triggered while the game runs, so the wheel goes quiet
        // on its own if the process is killed without a clean shutdown.
        const int EFFECT_MS = 300, REFRESH_MS = 100;

        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_SetHint(string name, string value);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_Init(uint flags);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern void SDL_QuitSubSystem(uint flags);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr SDL_GetError();
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern void SDL_GetVersion(byte[] v);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_NumJoysticks();
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr SDL_JoystickNameForIndex(int i);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr SDL_JoystickOpen(int i);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern void SDL_JoystickClose(IntPtr j);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_JoystickIsHaptic(IntPtr j);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr SDL_HapticOpenFromJoystick(IntPtr j);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern void SDL_HapticClose(IntPtr h);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern uint SDL_HapticQuery(IntPtr h);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticNumEffects(IntPtr h);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticNewEffect(IntPtr h, IntPtr e);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticUpdateEffect(IntPtr h, int id, IntPtr e);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticRunEffect(IntPtr h, int id, uint iterations);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticStopEffect(IntPtr h, int id);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticStopAll(IntPtr h);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticSetGain(IntPtr h, int gain);
        [DllImport(D, CallingConvention = CallingConvention.Cdecl)] static extern int SDL_HapticSetAutocenter(IntPtr h, int autocenter);

        IntPtr joy = IntPtr.Zero, dev = IntPtr.Zero, buf = IntPtr.Zero;
        int idSpring = -1, idConst = -1, idSine = -1, errCount, lastRefresh;
        bool sineOn;
        short lastSpring = -1, lastConst = short.MinValue, lastSine = -1;
        ushort lastPeriod;

        public string DeviceName { get; private set; }

        static string Err() { return Marshal.PtrToStringAnsi(SDL_GetError()); }

        static string Version()
        {
            byte[] v = new byte[3];
            SDL_GetVersion(v);
            return v[0] + "." + v[1] + "." + v[2];
        }

        // filter: part of the device name ("G920", "G29", "T300"...). Empty = first FFB-capable device.
        public bool Open(string filter)
        {
            try
            {
                SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
                SDL_SetHint("SDL_JOYSTICK_HIDAPI", "0");
                if (SDL_Init(INIT_JOYSTICK | INIT_HAPTIC) != 0) { Plugin.Log.LogError("SDL_Init: " + Err()); return false; }
                Plugin.Log.LogInfo("SDL " + Version());

                int n = SDL_NumJoysticks();
                for (int pass = 0; pass < 2 && dev == IntPtr.Zero; pass++)
                {
                    for (int i = 0; i < n && dev == IntPtr.Zero; i++)
                    {
                        string name = Marshal.PtrToStringAnsi(SDL_JoystickNameForIndex(i)) ?? "";
                        if (pass == 0) Plugin.Log.LogInfo("Joystick " + i + ": " + name);
                        bool match = string.IsNullOrEmpty(filter) || name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                        if (pass == 0 ? !match : match) continue;
                        TryOpen(i, name);
                    }
                    if (string.IsNullOrEmpty(filter)) break;
                }
                if (dev == IntPtr.Zero) { SDL_QuitSubSystem(INIT_JOYSTICK | INIT_HAPTIC); return false; }

                uint caps = SDL_HapticQuery(dev);
                Plugin.Log.LogInfo("Opened: " + DeviceName + " caps=0x" + caps.ToString("X") + " effects=" + SDL_HapticNumEffects(dev));
                SDL_HapticSetAutocenter(dev, 0);
                buf = Marshal.AllocHGlobal(96);

                if ((caps & T_SPRING) != 0) { BuildSpring(0); idSpring = New("spring"); if (idSpring >= 0) Chk(SDL_HapticRunEffect(dev, idSpring, 1), "spring run"); }
                if ((caps & T_CONSTANT) != 0) { BuildConstant(0); idConst = New("constant"); if (idConst >= 0) Chk(SDL_HapticRunEffect(dev, idConst, 1), "constant run"); }
                if ((caps & T_SINE) != 0) { BuildSine(0, 33); idSine = New("sine"); }
                return true;
            }
            catch (Exception e) { Plugin.Log.LogError("SDL2.dll / wheel: " + e.Message); return false; }
        }

        void TryOpen(int i, string name)
        {
            IntPtr js = SDL_JoystickOpen(i);
            if (js == IntPtr.Zero) { Plugin.Log.LogWarning("JoystickOpen(" + i + "): " + Err()); return; }
            if (SDL_JoystickIsHaptic(js) != 1) { SDL_JoystickClose(js); return; }
            IntPtr h = SDL_HapticOpenFromJoystick(js);
            if (h == IntPtr.Zero) { Plugin.Log.LogWarning("HapticOpenFromJoystick(" + i + "): " + Err()); SDL_JoystickClose(js); return; }
            joy = js; dev = h; DeviceName = name;
        }

        void Chk(int r, string what)
        {
            if (r < 0 && errCount < 20) { errCount++; Plugin.Log.LogWarning(what + ": " + Err()); }
        }

        int New(string what)
        {
            int id = SDL_HapticNewEffect(dev, buf);
            if (id < 0) Plugin.Log.LogWarning("Could not create " + what + " effect: " + Err());
            return id;
        }

        public void SetGain(int g) { if (dev != IntPtr.Zero) SDL_HapticSetGain(dev, Mathf.Clamp(g, 0, 100)); }

        // SDL_HapticEffect layout (SDL 2.x, x64):
        // type @0 | direction.type @4 | direction.dir[3] @8 | length @20 | delay @24 | button @26 | interval @28
        // constant.level @30 | periodic.period @30, magnitude @32
        // condition.right_sat[3] @30, left_sat[3] @36, right_coeff[3] @42, left_coeff[3] @48
        void Header(ushort type)
        {
            for (int i = 0; i < 96; i++) Marshal.WriteByte(buf, i, 0);
            Marshal.WriteInt16(buf, 0, (short)type);
            Marshal.WriteByte(buf, 4, 1);
            Marshal.WriteInt32(buf, 8, 1);
            Marshal.WriteInt32(buf, 20, EFFECT_MS);
        }

        void BuildSpring(short coeff)
        {
            Header(T_SPRING);
            for (int a = 0; a < 3; a++)
            {
                Marshal.WriteInt16(buf, 30 + a * 2, unchecked((short)0xFFFF));
                Marshal.WriteInt16(buf, 36 + a * 2, unchecked((short)0xFFFF));
                Marshal.WriteInt16(buf, 42 + a * 2, coeff);
                Marshal.WriteInt16(buf, 48 + a * 2, coeff);
            }
        }

        void BuildConstant(short level)
        {
            Header(T_CONSTANT);
            Marshal.WriteInt16(buf, 30, level);
        }

        void BuildSine(short magnitude, ushort periodMs)
        {
            Header(T_SINE);
            Marshal.WriteInt16(buf, 30, (short)periodMs);
            Marshal.WriteInt16(buf, 32, magnitude);
        }

        // spring 0..1, constant -1..1, vibration 0..1, vibration period in ms
        public void Apply(float spring, float constant, float vib, float periodMs)
        {
            if (dev == IntPtr.Zero) return;
            short s = (short)(Mathf.Clamp01(spring) * 32767f);
            short c = (short)(Mathf.Clamp(constant, -1f, 1f) * 32767f);
            short v = (short)(Mathf.Clamp01(vib) * 32767f);
            ushort p = (ushort)Mathf.Clamp(periodMs, 5f, 1000f);

            int tick = Environment.TickCount;
            if (tick - lastRefresh >= REFRESH_MS)
            {
                lastRefresh = tick;
                if (idSpring >= 0) Chk(SDL_HapticRunEffect(dev, idSpring, 1), "spring run");
                if (idConst >= 0) Chk(SDL_HapticRunEffect(dev, idConst, 1), "constant run");
                if (idSine >= 0 && sineOn) Chk(SDL_HapticRunEffect(dev, idSine, 1), "sine run");
            }
            if (idSpring >= 0 && Math.Abs(s - lastSpring) > 300) { BuildSpring(s); Chk(SDL_HapticUpdateEffect(dev, idSpring, buf), "spring update"); lastSpring = s; }
            if (idConst >= 0 && Math.Abs(c - lastConst) > 300) { BuildConstant(c); Chk(SDL_HapticUpdateEffect(dev, idConst, buf), "constant update"); lastConst = c; }
            if (idSine >= 0)
            {
                if (v > 300)
                {
                    if (Math.Abs(v - lastSine) > 300 || p != lastPeriod) { BuildSine(v, p); Chk(SDL_HapticUpdateEffect(dev, idSine, buf), "sine update"); lastSine = v; lastPeriod = p; }
                    if (!sineOn) { Chk(SDL_HapticRunEffect(dev, idSine, 1), "sine run"); sineOn = true; }
                }
                else if (sineOn) { SDL_HapticStopEffect(dev, idSine); sineOn = false; lastSine = -1; }
            }
        }

        public void Close()
        {
            try
            {
                if (dev != IntPtr.Zero) { SDL_HapticStopAll(dev); SDL_HapticClose(dev); dev = IntPtr.Zero; }
                if (joy != IntPtr.Zero) { SDL_JoystickClose(joy); joy = IntPtr.Zero; }
                if (buf != IntPtr.Zero) { Marshal.FreeHGlobal(buf); buf = IntPtr.Zero; }
                SDL_QuitSubSystem(INIT_JOYSTICK | INIT_HAPTIC);
            }
            catch { }
        }
    }
}
