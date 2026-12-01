using UnityEngine;

namespace selection
{
    /// <summary>
    /// Selector sounds. Plays a hover sound when the gaze lands on a selectable (with a short cooldown)
    /// and a select sound when the dwell completes. Listens to GazeDwellProgress and GazeSelected only.
    /// Put on its own GameObject in the persistent scene, next to an AudioSource.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GazeSounds : MonoBehaviour
    {
        [SerializeField] AudioClip hoverClip;
        [SerializeField, Range(0f, 1f)] float hoverVolume = 0.5f;

        [Tooltip("Minimum seconds between hover sounds, so sweeping across options doesn't rattle.")]
        [SerializeField] float hoverCooldown = 0.15f;

        [SerializeField] AudioClip selectClip;
        [SerializeField, Range(0f, 1f)] float selectVolume = 1f;

        [Tooltip("Move the sound to the gazed object, so it comes from the option (set the AudioSource's Spatial Blend to 3D).")]
        [SerializeField] bool playAtTarget = true;

        AudioSource source;
        GameObject gazed;
        float lastHoverTime = float.NegativeInfinity;

        void Awake() => source = GetComponent<AudioSource>();

        void OnEnable()
        {
            core.EventSystem.GazeDwellProgress += OnDwellProgress;
            core.EventSystem.GazeSelected += OnSelected;
        }

        void OnDisable()
        {
            core.EventSystem.GazeDwellProgress -= OnDwellProgress;
            core.EventSystem.GazeSelected -= OnSelected;
            gazed = null;
        }

        void OnDwellProgress(GameObject target, float progress)
        {
            if (progress <= 0f)
            {
                if (target == gazed) gazed = null; // gaze left
                return;
            }
            if (target == gazed) return; // still on the same object

            gazed = target;
            if (Time.time - lastHoverTime < hoverCooldown) return;
            lastHoverTime = Time.time;
            Play(hoverClip, hoverVolume, target);
        }

        void OnSelected(GameObject target) => Play(selectClip, selectVolume, target);

        void Play(AudioClip clip, float volume, GameObject target)
        {
            if (clip == null) return;
            if (playAtTarget && target != null) transform.position = target.transform.position;
            source.PlayOneShot(clip, volume);
        }
    }
}
