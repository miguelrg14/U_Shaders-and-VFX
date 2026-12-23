using UnityEngine;

namespace ShaderStudy
{
    /// <summary> One button of the demo: which of the ideas of pixel art are on </summary>
    [ExecuteAlways, RequireComponent(typeof(PixelStage))]
    public class PixelPreset : MonoBehaviour
    {
        public bool before, smooth, stable = true, outlines = true, dusk, split, showLines;
        public PixelColours colours = PixelColours.Original;
        public PixelStage.Dithering dithering = PixelStage.Dithering.Bayer4;
        public int rate = 10;

        void OnEnable()
        {
            var s = GetComponent<PixelStage>();
            s.before = before; s.smooth = smooth; s.stable = stable; s.outlines = outlines; s.dusk = dusk; s.split = split; s.showLines = showLines;
            s.colours = colours; s.dithering = dithering; s.rate = rate;
        }
    }
}
