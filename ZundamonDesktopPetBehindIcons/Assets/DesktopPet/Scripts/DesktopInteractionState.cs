namespace ZundamonDesktopPet
{
    /// <summary>
    /// Windows desktop layer routing state shared by the input/shield controller and pet behaviour.
    /// It is updated early every frame by DesktopPetWindow.
    /// </summary>
    public static class DesktopInteractionState
    {
        public static bool PointerOverPet { get; internal set; }
        public static bool PointerOverDesktopIcon { get; internal set; }
        public static bool DirectInteractionEnabled { get; internal set; } = true;

        public static bool CanStartPetInteraction =>
            DirectInteractionEnabled && PointerOverPet && !PointerOverDesktopIcon;

        internal static void Reset()
        {
            PointerOverPet = false;
            PointerOverDesktopIcon = false;
            DirectInteractionEnabled = true;
        }
    }
}
