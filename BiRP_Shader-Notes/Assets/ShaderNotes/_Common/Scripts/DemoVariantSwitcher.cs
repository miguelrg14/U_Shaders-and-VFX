using System;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Switches between several variants of a demo (image-effect components and/or GameObjects).
    /// Keys: Tab = next variant, 1..9 = pick a variant, 0 = disable all (when allowed).
    /// </summary>
    public class DemoVariantSwitcher : MonoBehaviour
    {
        [Serializable]
        public class Variant
        {
            public string label = "Variant";
            public Behaviour[] behaviours = new Behaviour[0];
            public GameObject[] objects = new GameObject[0];
        }

        public Variant[] variants = new Variant[0];
        public int current = 0;
        public bool allowNone = true;

        /// <summary>Where the panel of variants is drawn, in the units of DemoUI.BeginScaled.</summary>
        public Rect PanelRect { get; private set; }

        private void Start()
        {
            Apply();
        }

        private void Update()
        {
            if (variants.Length == 0) return;
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                current = (current + 1) % (variants.Length + (allowNone ? 1 : 0));
                Apply();
            }
            for (int i = 0; i < Mathf.Min(9, variants.Length); i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { current = i; Apply(); }
            }
            if (allowNone && Input.GetKeyDown(KeyCode.Alpha0)) { current = variants.Length; Apply(); }
        }

        public void Apply()
        {
            // Disable everything first so variants can share components/objects.
            foreach (Variant v in variants)
            {
                foreach (Behaviour b in v.behaviours) if (b != null) b.enabled = false;
                foreach (GameObject g in v.objects) if (g != null) g.SetActive(false);
            }
            if (current >= 0 && current < variants.Length)
            {
                foreach (Behaviour b in variants[current].behaviours) if (b != null) b.enabled = true;
                foreach (GameObject g in variants[current].objects) if (g != null) g.SetActive(true);
            }
        }

        private void OnGUI()
        {
            if (variants.Length == 0) return;
            Vector2 screen = DemoUI.BeginScaled();

            // Chips for every variant (+ "Off"), flowing into rows, bottom left next to the navigation bar
            int total = variants.Length + (allowNone ? 1 : 0);
            var labels = new GUIContent[total];
            for (int i = 0; i < total; i++)
            {
                string key = i < variants.Length ? (i < 9 ? (i + 1).ToString() : "") : "0";
                string name = i < variants.Length ? variants[i].label : "Off";
                labels[i] = new GUIContent(key.Length > 0 ? "<color=" + DemoUI.MutedHex + ">" + key + "</color>  " + name : name);
            }

            const float margin = 14f, gap = 6f, chipH = 30f;
            var pad = DemoUI.PanelStyle.padding;
            float maxInner = Mathf.Max(200f, screen.x - 344f - margin * 3f - pad.horizontal);
            var widths = new float[total];
            float rowW = 0f, innerW = 0f;
            int rows = 1;
            for (int i = 0; i < total; i++)
            {
                // Measured with the bold "on" style so a chip keeps its size when selected
                widths[i] = DemoUI.ChipOnStyle.CalcSize(labels[i]).x;
                if (rowW > 0f && rowW + gap + widths[i] > maxInner) { rows++; rowW = 0f; }
                rowW += (rowW > 0f ? gap : 0f) + widths[i];
                innerW = Mathf.Max(innerW, rowW);
            }

            const string hint = "Tab next variant";
            innerW = Mathf.Max(innerW, 230f);
            float height = pad.vertical + 20f + rows * (chipH + gap) - gap;
            Rect panel = new Rect(margin, screen.y - height - margin, innerW + pad.horizontal, height);
            DemoInfo.BottomLeftReserved = height + margin;
            PanelRect = panel;
            GUI.Box(panel, GUIContent.none, DemoUI.PanelStyle);
            GUI.Label(new Rect(panel.x + pad.left, panel.y + pad.top - 2f, 120f, 16f), "EFFECT VARIANT", DemoUI.Caption);
            GUI.Label(new Rect(panel.x + pad.left, panel.y + pad.top - 2f, innerW, 16f), hint, new GUIStyle(DemoUI.Small) { alignment = TextAnchor.UpperRight });

            float x = 0f, y = panel.y + pad.top + 20f;
            for (int i = 0; i < total; i++)
            {
                if (x > 0f && x + widths[i] > innerW + 0.5f) { x = 0f; y += chipH + gap; }
                bool on = i == current;
                if (GUI.Button(new Rect(panel.x + pad.left + x, y, widths[i], chipH), labels[i], on ? DemoUI.ChipOnStyle : DemoUI.ChipStyle) && !on)
                {
                    current = i;
                    Apply();
                }
                x += widths[i] + gap;
            }
        }

    }
}
