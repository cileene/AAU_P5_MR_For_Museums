using UnityEngine;

namespace selection
{
    /// <summary>
    /// Outline feedback for one selectable. Listens to GazeDwellProgress: a faint static rim while gazed at
    /// (signifier) plus a rim that grows with dwell progress (feedback). PointerSetup adds this to selectables.
    /// </summary>
    [DisallowMultipleComponent]
    public class GazeOutline : MonoBehaviour
    {
        [Tooltip("Outline width at full dwell.")]
        public float maxWidth = 40f;

        [Tooltip("Opacity of the static rim shown as soon as the object is gazed at.")]
        [Range(0f, 1f)] public float staticOpacity = 0.6f;

        Outline staticOutline;
        GrowingOutline growingOutline;

        void Awake()
        {
            // Uses whichever outlines are on the object: a hand-placed GrowingOutline keeps its own colour/mode.
            TryGetComponent(out staticOutline);
            TryGetComponent(out growingOutline);
            Show(0f);
        }

        void OnEnable() => core.EventSystem.GazeDwellProgress += OnDwellProgress;

        void OnDisable()
        {
            core.EventSystem.GazeDwellProgress -= OnDwellProgress;
            Show(0f); // so it doesn't come back lit when the object is re-activated
        }

        void OnDwellProgress(GameObject target, float progress)
        {
            if (target == gameObject) Show(progress);
        }

        void Show(float progress)
        {
            bool on = progress > 0f;
            if (staticOutline != null)
            {
                staticOutline.OutlineWidth = maxWidth;
                staticOutline.OutlineColor = new Color(1f, 1f, 1f, staticOpacity);
                staticOutline.enabled = on;
            }
            if (growingOutline != null)
            {
                growingOutline.OutlineWidth = progress * maxWidth;
                growingOutline.enabled = on;
            }
        }
    }
}
