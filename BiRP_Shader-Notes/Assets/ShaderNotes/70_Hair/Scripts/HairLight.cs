using UnityEngine;

namespace ShaderStudy
{
    /// <summary> Tells the hair where the head is and where the lamp behind is, its colour, and which part of the light is shown </summary>
    [ExecuteAlways]
    public class HairLight : MonoBehaviour
    {
        public enum View { Full, R, TT, TRT, Solid }

        public View view = View.Full;
        public Color tint = new Color(0.4f, 0.25f, 0.165f);
        public Color lamp = new Color(1f, 0.85f, 0.68f);
        public float strength = 2.6f, turnsPerMinute = 4f, wind = 1f;
        public Transform head;
        public Vector3 middle, radii = Vector3.one;

        private void Update()
        {
            float a = 0.5f + Mathf.Sin((Application.isPlaying ? Time.time : 0f) * turnsPerMinute * Mathf.PI / 30f) * 0.9f;
            Shader.SetGlobalVector("_HairBack", new Vector3(Mathf.Sin(a), 0.42f, -Mathf.Cos(a)).normalized);
            Shader.SetGlobalVector("_HairBackColor", (Vector4)(lamp.linear * strength));
            Shader.SetGlobalVector("_SkinBack", new Vector3(Mathf.Sin(a), 0.42f, -Mathf.Cos(a)).normalized);
            Shader.SetGlobalVector("_SkinBackColor", (Vector4)(lamp.linear * strength));
            Shader.SetGlobalVector("_HairTint", tint);
            Shader.SetGlobalVector("_HairMiddle", middle);
            Shader.SetGlobalVector("_HairRadii", radii);
            Shader.SetGlobalFloat("_HairView", (float)view);
            Shader.SetGlobalFloat("_HairWind", wind);
            if (head == null) return;
            Shader.SetGlobalVector("_HairHead", head.TransformPoint(middle));
            Shader.SetGlobalVector("_HairSize", Vector3.Scale(radii, head.lossyScale));
        }
    }
}
