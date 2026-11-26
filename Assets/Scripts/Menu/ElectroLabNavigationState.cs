namespace ElectroLab.Menu
{
    /// <summary>
    /// Supported laboratory navigation destinations for direct entry and workstation targeting.
    /// </summary>
    public enum LabDestination
    {
        MainFoyer,
        DiodeStation,
        RLCStation
    }

    /// <summary>
    /// Thread-safe and persistent navigation state passed from the VR Opening Menu to the Laboratory scene.
    /// Preserves player intent across asynchronous scene loading.
    /// </summary>
    public static class ElectroLabNavigationState
    {
        public static LabDestination TargetDestination = LabDestination.MainFoyer;
        public static string StatusMessage = string.Empty;
    }
}
