using System.Collections;
using alignment;
using UnityEngine;

namespace stories
{
    /// <summary>
    /// The story choices at a station. Visible once the station is aligned (StationContent activates this object),
    /// hidden while a story plays, back a moment after it ends. Keep this object active; it toggles 'visuals'.
    /// </summary>
    
    public class StoryMenu : MonoBehaviour
    {
        [Tooltip("Child holding the option frames.")]
        [SerializeField] GameObject visuals;

        [Tooltip("Seconds between a story ending and the menu returning, so attention goes back to the artwork first.")]
        [SerializeField] float returnDelay = 3f;

        string artworkId;
        bool playing;

        void Awake()
        {
            var station = GetComponentInParent<StationContent>();
            if (station != null) artworkId = station.artworkId;
            else Debug.LogError($"[Stories] '{name}' is not under a StationContent", this);
        }

        void OnEnable()
        {
            core.EventSystem.StoryRequested += OnStoryRequested;
            core.EventSystem.StoryFinished += OnStoryFinished;
            visuals.SetActive(!playing);
        }

        void OnDisable()
        {
            core.EventSystem.StoryRequested -= OnStoryRequested;
            core.EventSystem.StoryFinished -= OnStoryFinished;
        }

        void OnStoryRequested(string requestedArtworkId, string storyId)
        {
            if (requestedArtworkId != artworkId) return;
            playing = true;
            StopAllCoroutines();
            visuals.SetActive(false);
        }

        void OnStoryFinished(string finishedArtworkId, string storyId)
        {
            if (finishedArtworkId != artworkId) return;
            playing = false;
            StopAllCoroutines();
            StartCoroutine(ShowAfterDelay());
        }

        IEnumerator ShowAfterDelay()
        {
            yield return new WaitForSeconds(returnDelay);
            visuals.SetActive(true);
        }
    }
}