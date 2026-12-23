namespace Horizon.EditorTools
{
    /// <summary>Everything about playing together that can be asked without a second device, in one go.</summary>
    public static class NetChecks
    {
        public static void Run()
        {
            WireFormatCheck.Validate();
            LanTransportCheck.Validate();
            RaceRoomCheck.Validate();
        }
    }
}
