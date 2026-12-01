using UnityEngine;

/// <summary>
/// Dwell-to-select. Casts a ray each frame and only raises events: GazeDwellProgress (0..1, 0 when the gaze leaves)
/// and GazeSelected once the dwell completes. Visual feedback (outline) listens to those events.
/// </summary>
public abstract class Raycaster : MonoBehaviour
{
    [Tooltip("Layers that can be gazed at and selected.")]
    public LayerMask selectableLayer;

    [Tooltip("Seconds of dwell before the object is selected.")]
    [SerializeField] float timeToSelect = 2f;

    GameObject target;
    float timer;

    protected abstract Ray GetRay();

    void Start()
    {
        if (selectableLayer == 0) Debug.LogWarning($"[Selection] '{name}' has no Selectable Layer set, nothing can be selected", this);
    }

    protected virtual void Update()
    {
        var hitObject = Physics.Raycast(GetRay(), out var hit, Mathf.Infinity, selectableLayer) ? hit.transform.gameObject : null;

        if (hitObject != target)
        {
            if (target != null) core.EventSystem.RaiseGazeDwellProgress(target, 0f);
            target = hitObject;
            timer = 0f;
        }
        if (target == null) return;

        timer += Time.deltaTime;
        core.EventSystem.RaiseGazeDwellProgress(target, Mathf.Clamp01(timer / timeToSelect));

        if (timer >= timeToSelect)
        {
            core.EventSystem.RaiseGazeSelected(target);
            timer = 0f;
        }
    }

    void OnDisable()
    {
        if (target != null) core.EventSystem.RaiseGazeDwellProgress(target, 0f);
        target = null;
        timer = 0f;
    }
}
