using UnityEngine;

namespace Football3D.Core
{
    public static class Palette
    {
        public static readonly Color PitchDark = Hex("#246A34");
        public static readonly Color PitchLight = Hex("#2E8540");
        public static readonly Color PitchBorder = Hex("#194D25");
        public static readonly Color LineWhite = Hex("#F5F5EE");

        public static readonly Color HomePrimary = Hex("#1976D2");
        public static readonly Color HomeSecondary = Hex("#E3F2FD");
        public static readonly Color AwayPrimary = Hex("#D32F2F");
        public static readonly Color AwaySecondary = Hex("#FFEBEE");
        public static readonly Color KeeperAccent = Hex("#FBC02D");

        public static readonly Color SkinTone = Hex("#F0C090");
        public static readonly Color HairDark = Hex("#262220");
        public static readonly Color BootDark = Hex("#1A1C20");

        public static readonly Color BallWhite = Hex("#FAFAFA");
        public static readonly Color BallDark = Hex("#1E2229");

        public static readonly Color GoalPost = Hex("#ECEFF1");
        public static readonly Color GoalNet = Hex("#B0BEC5");
        public static readonly Color StadiumWall = Hex("#1C2536");
        public static readonly Color AccentGold = Hex("#FFB300");

        public static readonly Color SunWarm = Hex("#FFF2DC");
        public static readonly Color AmbientSky = Hex("#8BB8E8");
        public static readonly Color AmbientEquator = Hex("#4B6B53");
        public static readonly Color AmbientGround = Hex("#1E2820");

        public static readonly Color HudPanel = new Color(0.07f, 0.10f, 0.16f, 0.85f);
        public static readonly Color StaminaGreen = Hex("#4CAF50");
        public static readonly Color PowerRed = Hex("#FF5722");

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }
    }
}
