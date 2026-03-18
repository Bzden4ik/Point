using UnityEngine;

namespace PointEditor
{
    /// <summary>
    /// World-space text label that always faces Camera.main.
    /// Use BillboardLabel.Create() to instantiate.
    /// </summary>
    public class BillboardLabel : MonoBehaviour
    {
        private TextMesh _textMesh;

        public bool Visible
        {
            get => gameObject.activeSelf;
            set => gameObject.SetActive(value);
        }

        void Awake()
        {
            _textMesh = GetComponent<TextMesh>();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.forward = cam.transform.forward;
        }

        public void SetText(string text)
        {
            if (_textMesh != null)
                _textMesh.text = text;
        }

        /// <summary>
        /// Creates a child GameObject with TextMesh and BillboardLabel attached.
        /// Positioned at Vector3.up * 0.6f relative to parent (above the sphere).
        /// </summary>
        public static BillboardLabel Create(Vector3 pos, Transform parent)
        {
            var go = new GameObject("BillboardLabel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.6f;

            var tm = go.AddComponent<TextMesh>();
            tm.fontSize      = 60;
            tm.characterSize = 0.015f;
            tm.anchor        = TextAnchor.LowerCenter;
            tm.alignment     = TextAlignment.Center;
            tm.color         = Color.white;
            tm.offsetZ       = 0f;

            var label = go.AddComponent<BillboardLabel>();
            return label;
        }
    }
}
