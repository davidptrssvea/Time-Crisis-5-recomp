using System;
using System.Runtime.InteropServices;

namespace TC5LocalCoop
{
    [Flags]
    public enum PadButton
    {
        None = 0, DPadUp = 0x0001, DPadDown = 0x0002, DPadLeft = 0x0004, DPadRight = 0x0008,
        Menu = 0x0010, View = 0x0020, LeftStick = 0x0040, RightStick = 0x0080,
        LeftShoulder = 0x0100, RightShoulder = 0x0200, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000,
        LeftTrigger = 0x10000, RightTrigger = 0x20000, BothTriggers = LeftTrigger | RightTrigger
    }

    public static class Gamepad
    {
        public const int Slots = 4;
        private const string Prefix = "XInput:";

        [StructLayout(LayoutKind.Sequential)]
        internal struct State
        {
            internal uint Packet;
            internal ushort DigitalButtons;
            internal byte LeftTrigger, RightTrigger;
            internal short LeftX, LeftY, RightX, RightY;

            internal PadButton Buttons
            {
                get
                {
                    var buttons = (PadButton)DigitalButtons;
                    if (LeftTrigger > 30) buttons |= PadButton.LeftTrigger;
                    if (RightTrigger > 30) buttons |= PadButton.RightTrigger;
                    return buttons;
                }
            }

            internal void Aim(bool leftStick, out double x, out double y)
            {
                double stickX = leftStick ? LeftX : RightX;
                double stickY = leftStick ? LeftY : RightY;
                double magnitude = Math.Sqrt(stickX * stickX + stickY * stickY);
                int deadZone = leftStick ? 7849 : 8689;
                x = y = 0;
                if (magnitude <= deadZone) return;
                double range = (Math.Min(magnitude, 32767) - deadZone) / (32767 - deadZone);
                double speed = range * (0.25 + 0.75 * range);
                x = stickX / magnitude * speed;
                y = -stickY / magnitude * speed;
            }

            internal void Aim(string stick, out double x, out double y)
            {
                Aim(stick == "Left", out x, out y);
                if (stick == "Left" || stick == "Right") return;
                double leftX, leftY;
                Aim(true, out leftX, out leftY);
                if (leftX * leftX + leftY * leftY > x * x + y * y)
                {
                    x = leftX;
                    y = leftY;
                }
            }
        }

        [DllImport("xinput1_4.dll")]
        private static extern uint XInputGetState(int slot, out State state);

        internal static bool Read(int slot, out State state)
        {
            return XInputGetState(slot, out state) == 0;
        }

        public static PadButton ReadButtons(int slot)
        {
            State state;
            return slot >= 0 && slot < Slots && Read(slot, out state) ? state.Buttons : PadButton.None;
        }

        public static PadButton ReadMenuButtons(int slot)
        {
            State state;
            if (slot < 0 || slot >= Slots || !Read(slot, out state)) return PadButton.None;
            var buttons = state.Buttons;
            const int directionThreshold = 16000;
            if (Math.Abs((int)state.LeftX) > Math.Abs((int)state.LeftY))
            {
                if (state.LeftX > directionThreshold) buttons |= PadButton.DPadRight;
                if (state.LeftX < -directionThreshold) buttons |= PadButton.DPadLeft;
            }
            else
            {
                if (state.LeftY > directionThreshold) buttons |= PadButton.DPadUp;
                if (state.LeftY < -directionThreshold) buttons |= PadButton.DPadDown;
            }
            return buttons;
        }

        public static bool IsConnected(int slot)
        {
            State state;
            return slot >= 0 && slot < Slots && Read(slot, out state);
        }

        public static string Path(int slot) { return Prefix + slot; }

        public static int Slot(string path)
        {
            return path != null && path.Length == Prefix.Length + 1 &&
                path.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) && path[Prefix.Length] >= '0' && path[Prefix.Length] < '0' + Slots
                ? path[Prefix.Length] - '0' : -1;
        }
    }
}
