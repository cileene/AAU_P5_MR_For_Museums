using UnityEngine;

namespace selection
{
    /// <summary>
    /// Head-gaze ray source for the Raycaster (dwell-to-select + outline): a ray from the centre of view, straight ahead.
    /// Place on any GameObject in the scene next to a PointerSetup (the Raycaster reads the selectable layer from it).
    /// </summary>
    public class HeadGazeRaycaster : Raycaster
    {
        [Tooltip("Head that the ray comes from. Leave empty to use the main camera (the rig's CenterEyeAnchor).")]
        [SerializeField] Transform head;

        [Tooltip("Skip in the Editor so the mouse (MouseRaycaster) drives testing there.")]
        [SerializeField] bool deviceOnly = true;

        protected override void Update()
        {
            if (deviceOnly && Application.isEditor) return;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            base.Update();
        }

        protected override Ray GetRay() => new(head.position, head.forward);
    }
}
