using UnityEngine;
using UnityEngine.EventSystems;

namespace PirateGame.UI
{
    public sealed class TutorialReplayChoice : MonoBehaviour
    {
        [SerializeField] private MenuKitButton playTutorial, skipTutorial;
        public MenuKitButton PlayTutorial => playTutorial;
        public MenuKitButton SkipTutorial => skipTutorial;

        public void PresentFocus(bool playSelected)
        {
            var data = new BaseEventData(EventSystem.current);
            (playSelected ? skipTutorial : playTutorial).OnDeselect(data);
            (playSelected ? playTutorial : skipTutorial).OnSelect(data);
        }
    }
}
