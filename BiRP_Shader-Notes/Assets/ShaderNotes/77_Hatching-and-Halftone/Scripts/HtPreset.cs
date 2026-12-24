using UnityEngine;

namespace ShaderStudy
{
    /// <summary> One button of the demo: how the scene is printed </summary>
    [ExecuteAlways, RequireComponent(typeof(HtStage))]
    public class HtPreset : MonoBehaviour
    {
        public HtStage.Look look = HtStage.Look.Hatching;

        void OnEnable() => GetComponent<HtStage>().look = look;
    }
}
