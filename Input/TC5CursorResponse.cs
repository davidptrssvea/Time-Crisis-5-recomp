using System;
using System.Globalization;

namespace TC5Input
{
    internal static class TC5CursorResponse
    {
        internal static readonly int Sensitivity = ReadSensitivity();

        private static int ReadSensitivity()
        {
            int sensitivity;
            string value = Environment.GetEnvironmentVariable("TC5_MOUSE_SENSITIVITY");
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out sensitivity)
                && sensitivity >= 50 && sensitivity <= 200 ? sensitivity : 100;
        }

        internal static int MapAxis(int position, int length)
        {
            if (Sensitivity == 100 || length <= 1 || position == 0 || position == length - 1)
                return position;

            // Scale the response around the center while keeping both edges reachable.
            double midpoint = (length - 1) / 2.0;
            double offset = (position - midpoint) / midpoint;
            double gain = Sensitivity / 100.0;
            double mapped = gain * offset / (1.0 + (gain - 1.0) * Math.Abs(offset));
            return (int)Math.Round(midpoint + midpoint * mapped, MidpointRounding.AwayFromZero);
        }
    }
}
