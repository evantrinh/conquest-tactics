using UnityEngine.UIElements;

namespace ContourUI
{
    // Small entrance animations. A "from-" class in Theme.uss holds the starting look and has no
    // transition, so adding it snaps there and removing it eases back to the element's normal style.
    // USS transitions and the scheduler run on real time, so these also play while the game is paused.
    public static class UiFx
    {
        const long StyleDelay = 30;   // lets the starting look apply before it is removed

        public static void Enter(this VisualElement element, string from, long delayMs = 0)
        {
            element.Prepare(from);
            element.schedule.Execute(() => element.RemoveFromClassList(from)).StartingIn(StyleDelay + delayMs);
        }

        // Puts the element in its starting look. The caller removes the class when it should play.
        public static void Prepare(this VisualElement element, string from)
        {
            element.AddToClassList("fx");
            element.AddToClassList(from);
        }

        // A quick swell to draw the eye to a value that changed
        public static void Bump(this VisualElement element) => element.Enter("from-bump");
    }
}
