using UnityEngine;

namespace ShaderStudy
{
    /// <summary> One button of the demo: what of the painting is shown </summary>
    [ExecuteAlways, RequireComponent(typeof(OilStage))]
    public class OilPreset : MonoBehaviour
    {
        public OilStage.View view = OilStage.View.Painting;
        public bool bigOnly, reliefOnly, directions, blueHour;
        public int rate;

        void OnEnable()
        {
            var s = GetComponent<OilStage>();
            s.view = view; s.bigOnly = bigOnly; s.reliefOnly = reliefOnly; s.directions = directions; s.blueHour = blueHour; s.rate = rate;
        }
    }
}
