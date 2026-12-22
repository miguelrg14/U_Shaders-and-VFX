using UnityEngine;

namespace ShaderStudy
{
    /// <summary> Turns, and sways if asked: something that moves by itself, apart from the camera. </summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(0f, 0f, 60f);
        public Vector3 sway;
        public float swaysPerSecond = 0.25f;

        private Vector3 start;

        private void Start()
        {
            start = transform.localPosition;
        }

        private void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
            transform.localPosition = start + sway * Mathf.Sin(Time.time * swaysPerSecond * Mathf.PI * 2f);
        }
    }
}
