using alignment;
using UnityEngine;

namespace stories
{
    //One choice in a station's story menu. When the gaze/head selects it, play its story.
    
    public class StoryOption : MonoBehaviour
    {
        [Tooltip("Matches the storyId of the StoryPlayer it starts, (function, context, social)")]
        [SerializeField] string storyId;

        string artworkId;

        void Awake()
        {
            var station = GetComponentInParent<StationContent>();
            if (station != null) artworkId = station.artworkId;
            else Debug.LogError($"[Stories] '{name}' is not under a StationContent", this);
        }

        void OnEnable() => core.EventSystem.GazeSelected += OnGazeSelected;
        void OnDisable() => core.EventSystem.GazeSelected -= OnGazeSelected;

        void OnGazeSelected(GameObject target)
        {
            if (artworkId == null || target == null || !target.transform.IsChildOf(transform)) return;
            core.EventSystem.RaiseStoryRequested(artworkId, storyId);
        }
    }
}