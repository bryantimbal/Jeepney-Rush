namespace JeepneyRush.Logic
{
    /// <summary>
    /// Look of the on-screen steering wheel (Settings ▸ Controls ▸ Wheel style). Look only: the
    /// wheel steers exactly the same in every style. 0 Classic (the original wheel, the default),
    /// 1 Arrow pods, 2 Jeepney, 3 Sport. The new styles light the lamp on the side you turn toward.
    /// </summary>
    public static class WheelStyles
    {
        public const int Classic = 0, Pods = 1, Jeepney = 2, Sport = 3, Count = 4;
        public static readonly string[] Names = { "Classic", "Pods", "Jeepney", "Sport" };
        private static readonly string[] Bases = { "ui_wheel", "ui_wheel_pods", "ui_wheel_jeepney", "ui_wheel_sport" };

        /// <summary>Degrees of wheel turn before the turn lamp lights.</summary>
        public const float LampAngle = 8f;

        public static int Clamp(int style) => style < 0 || style >= Count ? Classic : style;

        /// <summary>-1 turning left, 1 turning right, 0 about straight (UI rotation: negative = left).</summary>
        public static int Turn(float angle) => angle <= -LampAngle ? -1 : angle >= LampAngle ? 1 : 0;

        /// <summary>Texture for the style and turn (Classic has no lamps: always ui_wheel).</summary>
        public static string Texture(int style, int turn)
        {
            style = Clamp(style);
            if (style == Classic || turn == 0) return Bases[style];
            return Bases[style] + (turn < 0 ? "_l" : "_r");
        }
    }
}
