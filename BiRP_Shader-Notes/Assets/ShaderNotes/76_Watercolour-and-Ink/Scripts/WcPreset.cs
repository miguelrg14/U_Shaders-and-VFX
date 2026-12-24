using UnityEngine;

namespace ShaderStudy
{
    /// <summary> One button of the demo: what of the painting is shown </summary>
    [ExecuteAlways, RequireComponent(typeof(WcStage))]
    public class WcPreset : MonoBehaviour
    {
        public WcStage.View view = WcStage.View.Painting;

        void OnEnable() => GetComponent<WcStage>().view = view;
    }
}
