using UnityEngine;

namespace ShaderStudy
{
    /// <summary> One button of the demo: sets the clock and where to look, or only changes how the sky is worked out </summary>
    [ExecuteAlways, RequireComponent(typeof(DayNight))]
    public class DayPreset : MonoBehaviour
    {
        [Tooltip("Keep the time, the place and the view")] public bool keep;
        public bool running = true, manyBounces = true, gradients;
        public int day = 120;
        public float latitude = 43, yaw = 295, pitch = 9;
        [Tooltip("Hour of the day, unless a height of the sun is given")] public float hour = 17.3f;
        public bool byHeight;
        public float sunHeight;

        void OnEnable()
        {
            var d = GetComponent<DayNight>();
            d.manyBounces = manyBounces; d.gradients = gradients;
            if (keep) return;
            d.running = running; d.day = day; d.latitude = latitude; d.yaw = yaw; d.pitch = pitch;
            d.hour = byHeight ? (float)Almanac.HourAtHeight(day, latitude, sunHeight, true) : hour;
        }
    }
}
