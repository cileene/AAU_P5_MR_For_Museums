using alignment;
using UnityEngine;
using UnityEngine.Playables;

namespace stories
{
    /// <summary>
    /// Plays the station's intro once, the first time the station appears.
    /// It asks for the intro the same way a visitor asks for a story, 
    /// so the StoryMenu hides while it plays and comes back afterwards without having to know the intro exists. 
    /// Untick this component to skip the intro, the menu then shows right away.
    /// </summary>
    public class IntroStarter : MonoBehaviour
    {
        [Tooltip("The storyId of the intro's StoryPlayer.")]
        [SerializeField] string introStoryId = "intro";

        PlayableDirector director;
        string artworkId;

        void Awake()
        {
            director = GetComponent<PlayableDirector>();
            var station = GetComponentInParent<StationContent>();
            if (station != null) artworkId = station.artworkId;
            else Debug.LogError($"[Stories] '{name}' is not under a StationContent", this);
        }

        // When the station is aligned, StationContent switches the menu and the intro's player on one after the other, 
        // and each starts listening as it comes on. Start waits until they're all on, so the
        // request can't go out before anyone is listening. 
        // It also only ever runs once, so scanning the code again later doesn't replay the intro.
        void Start()
        {
            if (artworkId == null) return;

            // Without a Timeline the intro would never finish, and the menu would stay hidden waiting for it.
            if (director == null || director.playableAsset == null)
            {
                Debug.LogWarning($"[Stories] '{name}' has no intro Timeline, so the intro is skipped", this);
                return;
            }
            core.EventSystem.RaiseStoryRequested(artworkId, introStoryId);
        }
    }
}
