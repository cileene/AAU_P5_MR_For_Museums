using alignment;
using UnityEngine;
using UnityEngine.Playables;

namespace stories
{

    /// <summary>
    ///Plays this story's Timeline when it is requested at its station and reports when it ends.
    /// PlayableDirector: Play On Awake OFF, Wrap Mode None. Keep this object active; the Timeline's Activation Track shows and hides the Stage
    /// </summary>

    [RequireComponent(typeof(PlayableDirector))]
    public class StoryPlayer : MonoBehaviour
    {
        [Tooltip("Matches the storyId of the StoryOption that starts it, (function, context, social)")]
        [SerializeField] string storyId;

        PlayableDirector director;
        string artworkId;

        void Awake()
        {
            director = GetComponent<PlayableDirector>();
            var station = GetComponentInParent<StationContent>();
            if (station != null) artworkId = station.artworkId;
            else Debug.LogError($"[Stories] '{name}' is not under a StationContent", this);
        }

        void OnEnable()
        {
            core.EventSystem.StoryRequested += OnStoryRequested;
            director.stopped += OnDirectorStopped;
        }

        void OnDisable()
        {
            core.EventSystem.StoryRequested -= OnStoryRequested;
            director.stopped -= OnDirectorStopped;
        }

        void OnStoryRequested(string requestedArtworkId, string requestedStoryId)
        {
            if (requestedArtworkId != artworkId || requestedStoryId != storyId) return;
            director.time = 0;
            director.Play();
        }

        void OnDirectorStopped(PlayableDirector _) => core.EventSystem.RaiseStoryFinished(artworkId, storyId);
    }
}
