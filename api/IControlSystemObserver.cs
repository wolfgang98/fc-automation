namespace fc_automation.api
{
    /// <summary>
    /// Events, die das Leitsteuerungssystem aufruft
    /// </summary>
    internal interface IControlSystemObserver
    {
        void OnEmptyPlaceSensorChanged();
        void OnFullPlaceSensorChanged();
    }
}
