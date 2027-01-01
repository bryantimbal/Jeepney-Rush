using System;

namespace JeepneyRush.Logic
{
    /// <summary>Settings ▸ Screen. Stored in the save – append only.</summary>
    public enum OrientationMode { Portrait = 0, Landscape = 1, Auto = 2 }

    /// <summary>
    /// Portrait / landscape rules (engine-free, tested):
    /// • UI: the layouts are designed for 1080×1920 portrait. In landscape the whole UI is scaled
    ///   uniformly to fit the screen HEIGHT (nothing stretches; the extra width stays free), with a
    ///   larger scale while driving so the pedals stay thumb-sized.
    /// • Camera: a wide screen would turn the "keep 3 lanes in view" rule into a fish-eye; the
    ///   field of view is capped in landscape.
    /// • Tilt: the accelerometer reports in the phone's own axes, so "sideways" depends on how the
    ///   phone is turned.
    /// </summary>
    public static class ScreenLayout
    {
        /// <summary>
        /// Vertical field of view for a terminal-intro shot framed at <paramref name="fov"/> on a 9:16 phone:
        /// narrower phones keep the same width of view (nothing important is cut off at the sides), wide
        /// screens and tablets keep most of the height (within 70–125 % of the framed value).
        /// </summary>
        public static float IntroFov(float fov, float aspect)
        {
            const float framed = 9f / 16f;
            aspect = Math.Max(0.3f, aspect);
            double half = Math.Tan(fov * Math.PI / 360.0) * framed;      // tan(horizontal / 2) as framed
            float keepWidth = (float)(Math.Atan(half / aspect) * 360.0 / Math.PI);
            return Math.Max(fov * 0.7f, Math.Min(fov * 1.25f, keepWidth));
        }

        public const int RefShort = 1080, RefLong = 1920;
        /// <summary>
        /// Landscape reference heights: the menus are drawn as if the screen were 1300 units tall
        /// (≈1.5× bigger than fitting the whole 1920-unit portrait column), the driving HUD as if
        /// 1150 tall (big thumb controls). Cards taller than the screen shrink to fit (never cut).
        /// </summary>
        public const int LandscapeMenuHeight = 1300, LandscapeHudHeight = 1150;

        public static bool IsLandscape(int w, int h) => w > h;

        /// <summary>UI reference resolution and match (0 = width, 1 = height) for the screen and state.</summary>
        public static (int refW, int refH, float match) Panel(int screenW, int screenH, bool driving) =>
            !IsLandscape(screenW, screenH) ? (RefShort, RefLong, 0f) : (RefShort, driving ? LandscapeHudHeight : LandscapeMenuHeight, 1f);

        /// <summary>
        /// The HUD width (UI units) to fit the controls to: the laid-out width when it belongs to this
        /// screen (same orientation, about the expected width; a notch or cut-out may take a little off),
        /// otherwise the expected width. Right after the phone turns the HUD still has the old screen's
        /// size for a frame, which squeezed the controls.
        /// </summary>
        public static float UsableHudWidth(float laidW, float laidH, bool landscape, float expected)
        {
            if (float.IsNaN(laidW) || float.IsNaN(laidH) || laidW <= 0 || laidH <= 0) return expected;
            if ((laidW > laidH) != landscape) return expected;
            if (laidW > expected + 2f || laidW < expected * 0.8f) return expected;
            return laidW;
        }

        /// <summary>Scale for a card of <paramref name="cardHeight"/> units so it fits <paramref name="available"/> (never enlarges).</summary>
        public static float FitScale(float cardHeight, float available) =>
            cardHeight <= 0 || available <= 0 ? 1f : Math.Min(1f, available / cardHeight);

        /// <summary>UI scale (screen pixels per reference unit).</summary>
        public static float UiScale(int screenW, int screenH, bool driving)
        {
            var (rw, rh, m) = Panel(screenW, screenH, driving);
            return m < 0.5f ? screenW / (float)rw : screenH / (float)rh;
        }

        /// <summary>Vertical FOV (degrees) that shows <paramref name="horizontalFov"/> across at this aspect.</summary>
        public static float VerticalFov(float horizontalFov, float aspect) =>
            (float)(2 * Math.Atan(Math.Tan(horizontalFov * 0.5 * Math.PI / 180) / Math.Max(0.3f, aspect)) * 180 / Math.PI);

        public static float HorizontalFov(float verticalFov, float aspect) =>
            (float)(2 * Math.Atan(Math.Tan(verticalFov * 0.5 * Math.PI / 180) * aspect) * 180 / Math.PI);

        /// <summary>
        /// Chase-camera vertical FOV: portrait keeps <paramref name="horizontalFov"/> across (3 lanes
        /// visible on any phone); landscape shows ~80° across at most, never a fish-eye.
        /// </summary>
        /// <summary>The home-screen jeepney's half length / half width (body + bumper, ornaments, mirrors).</summary>
        public const float MenuJeepHalfLength = 3.35f, MenuJeepHalfWidth = 1.15f, MenuOrbitMinRadius = 8.6f, MenuOrbitMaxRadius = 17f;
        /// <summary>The home camera's swing: from just off the nose (−0.2 rad) toward a side view (at most 1.3 rad).</summary>
        public const float MenuSwingFrom = -0.2f, MenuSwingTo = 1.3f;
        /// <summary>How far the camera may sit to the side of the jeepney (beyond that is sidewalk, then buildings).</summary>
        public const float MenuMaxSideways = 7.1f;
        private const float MenuSideOffset = -1.2f; // the orbit's sideways shift (CameraController.Orbit)

        /// <summary>Sideways offset of the orbiting camera from the jeepney at this angle and radius.</summary>
        public static float MenuOrbitSideways(float angleRad, float radius) => (float)Math.Sin(angleRad) * radius + MenuSideOffset;

        /// <summary>
        /// The widest swing angle at which the camera still fits the whole jeepney on screen WITHOUT going
        /// further sideways than <see cref="MenuMaxSideways"/> (it would back into the roadside buildings).
        /// On narrow portrait phones the camera therefore swings front → three-quarter and stays on the road;
        /// on wide screens it keeps the full swing to the side view.
        /// </summary>
        public static float MenuSwingMax(float verticalFovDeg, float aspect)
        {
            float best = MenuSwingFrom;
            for (float a = MenuSwingFrom; a <= MenuSwingTo + 1e-4f; a += 0.01f)
            {
                if (MenuOrbitSideways(a, MenuOrbitRadius(verticalFovDeg, aspect, a)) > MenuMaxSideways) break;
                best = a;
            }
            return Math.Min(best, MenuSwingTo);
        }

        /// <summary>
        /// How far the home-screen camera must orbit so the WHOLE jeepney fits across the screen at
        /// this view angle (angle 0 = looking along the jeepney, π/2 = side view). Portrait phones
        /// are narrow: at the old fixed 8.6 m the front or back ran off the screen edge in side views.
        /// </summary>
        public static float MenuOrbitRadius(float verticalFovDeg, float aspect, float angleRad)
        {
            double tanH = Math.Tan(verticalFovDeg * Math.PI / 360.0) * Math.Max(0.1f, aspect); // tan of half the horizontal FOV
            double s = Math.Abs(Math.Sin(angleRad)), c = Math.Abs(Math.Cos(angleRad));
            double across = MenuJeepHalfLength * s + MenuJeepHalfWidth * c;   // half the width it covers on screen
            double toward = MenuJeepHalfLength * c + MenuJeepHalfWidth * s;   // its nearest point is this much closer
            double r = across * 1.15 / tanH + toward;                         // 15 % margin on each side
            return (float)Math.Max(MenuOrbitMinRadius, Math.Min(MenuOrbitMaxRadius, r));
        }

        public static float ChaseFov(float horizontalFov, float aspect) =>
            aspect <= 1f ? Clamp(VerticalFov(horizontalFov, aspect), 50f, 78f)
                         : Clamp(VerticalFov(80f, aspect), 34f, 50f);

        /// <summary>Driver's-seat vertical FOV (landscape: ~100° across at most).</summary>
        public static float DriverFov(float horizontalFov, float aspect, float maxVertical) =>
            aspect <= 1f ? Clamp(VerticalFov(horizontalFov, aspect), 60f, maxVertical)
                         : Clamp(VerticalFov(100f, aspect), 42f, maxVertical);

        public enum Rotation { Portrait, PortraitUpsideDown, LandscapeLeft, LandscapeRight }

        /// <summary>
        /// Sideways gravity on the SCREEN (g, + = tilted right) from accelerometer values in the
        /// phone's own axes (x across the portrait screen, y up it).
        /// </summary>
        public static float ScreenTiltX(float ax, float ay, Rotation r) => ToScreen(ax, ay, r, false).sx;

        /// <summary>
        /// Gravity in SCREEN axes. <paramref name="compensated"/>: the readings are already rotated to
        /// the screen (the Input System does this by default) – otherwise they are in the phone's own
        /// portrait axes and get rotated here.
        /// </summary>
        public static (float sx, float sy) ToScreen(float ax, float ay, Rotation r, bool compensated)
        {
            if (compensated) return (ax, ay);
            switch (r)
            {
                case Rotation.LandscapeLeft: return (-ay, ax);   // top of the phone to the left
                case Rotation.LandscapeRight: return (ay, -ax);  // top of the phone to the right
                case Rotation.PortraitUpsideDown: return (-ax, -ay);
                default: return (ax, ay);
            }
        }

        /// <summary>
        /// Are these readings already in screen axes? Held normally (screen facing you, upright),
        /// gravity points DOWN the screen: in landscape that is along the phone's x axis if the
        /// readings are raw, along y if they were rotated to the screen.
        /// </summary>
        public static bool DetectCompensated(float ax, float ay, Rotation r)
        {
            if (r == Rotation.LandscapeLeft || r == Rotation.LandscapeRight) return Math.Abs(ay) >= Math.Abs(ax);
            if (r == Rotation.PortraitUpsideDown) return ay < 0f;
            return true; // portrait: both are the same
        }

        /// <summary>
        /// Steering-wheel roll of the phone (degrees, + = turned clockwise / right side down),
        /// independent of how far the phone is leaned back. NaN when the phone lies too flat to tell.
        /// </summary>
        public static float RollDegrees(float ax, float ay, Rotation r, bool compensated)
        {
            var (sx, sy) = ToScreen(ax, ay, r, compensated);
            if (sx * sx + sy * sy < 0.09f) return float.NaN;
            return (float)(Math.Atan2(sx, -sy) * 180.0 / Math.PI);
        }

        /// <summary>
        /// Steering angle of the phone (degrees, + = right side down) from the full 3-axis gravity
        /// reading, in any orientation and any lean. Held upright it is exactly the steering-wheel
        /// angle; leaned back it compensates for the lean (the same wrist turn gives the same angle);
        /// held nearly flat it switches smoothly to the left/right tilt of the phone, so it never
        /// blows up or drops out. NaN only without a usable reading (free fall).
        /// </summary>
        public static float TiltAngleDeg(float ax, float ay, float az, Rotation r, bool compensated)
        {
            var (sx, sy) = ToScreen(ax, ay, r, compensated);
            float g = (float)Math.Sqrt(sx * sx + sy * sy + az * az);
            if (!(g > 0.3f)) return float.NaN;
            float inPlane = (float)Math.Sqrt(sx * sx + sy * sy) / g;      // 1 upright .. 0 flat
            float s = sx / (g * Math.Max(TiltFlatFloor, inPlane));
            return (float)(Math.Asin(Math.Max(-1f, Math.Min(1f, s))) * 180.0 / Math.PI);
        }

        /// <summary>Below this share of gravity in the screen plane the phone counts as flat (noise is amplified at most 1 / this).</summary>
        public const float TiltFlatFloor = 0.5f;

        private static float Clamp(float v, float lo, float hi) => Math.Max(lo, Math.Min(hi, v));
    }
}
