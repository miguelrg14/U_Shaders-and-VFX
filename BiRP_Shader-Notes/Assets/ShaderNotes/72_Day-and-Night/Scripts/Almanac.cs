using UnityEngine;

namespace ShaderStudy
{
    /// <summary> Where the sun, the moon and the stars are. Angles in radians. Local axes: x east, y up, z north </summary>
    public static class Almanac
    {
        public const double Month = 29.530589;
        const double Tilt = 23.439 * System.Math.PI / 180;
        const double Jan2026 = 9496.5, NewMoon = 9514.33; // days since noon of 1 January 2000

        public static double Days(int dayOfYear, double hour) => Jan2026 + dayOfYear - 1 + hour / 24;

        static double Turn(double degrees) => (degrees % 360 + 360) % 360 * System.Math.PI / 180;

        /// <summary> Longitude of the sun along the ecliptic, with the two first terms of its uneven speed </summary>
        public static double SunLongitude(double days)
        {
            double g = Turn(357.529 + 0.98560028 * days);
            return Turn(280.459 + 0.98564736 * days) + (1.915 * System.Math.Sin(g) + 0.020 * System.Math.Sin(2 * g)) * System.Math.PI / 180;
        }

        /// <summary> Right ascension and declination of a point of the ecliptic </summary>
        public static void Equatorial(double longitude, out double ascension, out double declination)
        {
            ascension = System.Math.Atan2(System.Math.Cos(Tilt) * System.Math.Sin(longitude), System.Math.Cos(longitude));
            declination = System.Math.Asin(System.Math.Sin(Tilt) * System.Math.Sin(longitude));
        }

        /// <summary> Days since the last new moon </summary>
        public static double MoonAge(double days) => ((days - NewMoon) % Month + Month) % Month;

        public static Vector3 Local(double latitude, double hourAngle, double declination)
        {
            double cd = System.Math.Cos(declination), sd = System.Math.Sin(declination), cl = System.Math.Cos(latitude), sl = System.Math.Sin(latitude), ch = System.Math.Cos(hourAngle);
            return new Vector3((float)(-cd * System.Math.Sin(hourAngle)), (float)(sd * sl + cd * cl * ch), (float)(sd * cl - cd * ch * sl));
        }

        public struct Heavens
        {
            public Vector3 sun, moon;
            /// <summary> Turns a local direction into the sky that turns with the stars </summary>
            public Matrix4x4 stars;
            public double declination, moonAge;
        }

        /// <param name="hour"> Time by the sundial: at 12 the sun is at its highest </param>
        public static Heavens At(int dayOfYear, double hour, double latitudeDegrees)
        {
            double days = Days(dayOfYear, hour), latitude = latitudeDegrees * System.Math.PI / 180, angle = (hour - 12) * System.Math.PI / 12;
            var h = new Heavens { moonAge = MoonAge(days) };
            double longitude = SunLongitude(days);
            Equatorial(longitude, out double ra, out h.declination);
            double sidereal = angle + ra;
            h.sun = Local(latitude, angle, h.declination);
            Equatorial(longitude + h.moonAge / Month * 2 * System.Math.PI, out double moonRa, out double moonDec);
            h.moon = Local(latitude, sidereal - moonRa, moonDec);
            h.stars = Matrix4x4.identity;
            h.stars.SetRow(0, Local(latitude, sidereal, 0));
            h.stars.SetRow(1, Local(latitude, sidereal - System.Math.PI / 2, 0));
            h.stars.SetRow(2, Local(latitude, 0, System.Math.PI / 2));
            return h;
        }

        /// <summary> Hour of the evening (or morning) when the centre of the sun is at this height </summary>
        public static double HourAtHeight(int dayOfYear, double latitudeDegrees, double heightDegrees, bool evening)
        {
            double latitude = latitudeDegrees * System.Math.PI / 180;
            Equatorial(SunLongitude(Days(dayOfYear, evening ? 18 : 6)), out _, out double dec);
            double c = (System.Math.Sin(heightDegrees * System.Math.PI / 180) - System.Math.Sin(latitude) * System.Math.Sin(dec)) / (System.Math.Cos(latitude) * System.Math.Cos(dec));
            double h = System.Math.Acos(System.Math.Max(-1, System.Math.Min(1, c))) * 12 / System.Math.PI;
            return evening ? 12 + h : 12 - h;
        }

        /// <summary> Hours with the sun above the given height, counted minute by minute as the demo moves it </summary>
        public static double HoursOfLight(int dayOfYear, double latitudeDegrees, double heightDegrees = -0.833)
        {
            int up = 0; float limit = Mathf.Sin((float)heightDegrees * Mathf.Deg2Rad);
            for (int m = 0; m < 1440; m++) if (At(dayOfYear, (m + 0.5) / 60, latitudeDegrees).sun.y > limit) up++;
            return up / 60.0;
        }
    }
}
