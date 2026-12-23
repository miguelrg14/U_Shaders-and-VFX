using UnityEngine;

namespace ShaderStudy
{
    /// <summary> One button of the demo: which parts of the snow are on </summary>
    [ExecuteAlways, RequireComponent(typeof(DeepSnow))]
    public class SnowPreset : MonoBehaviour
    {
        public bool rim = true, slide = true, light = true, heightMap, heavy, decal;

        void OnEnable()
        {
            var d = GetComponent<DeepSnow>();
            d.rim = rim; d.slide = slide; d.inner = light; d.heightMap = heightMap; d.heavy = heavy; d.decal = decal;
        }
    }
}
