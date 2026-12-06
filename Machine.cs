using fc_automation.api;

namespace fc_automation
{
    internal sealed class Machine
    {
        private readonly IControlSystem _controlSystem;
        private readonly int _fillSeconds;
        private int? _runningTimerId;

        public Machine(IControlSystem controlSystem, int fillSeconds)
        {
            _controlSystem = controlSystem;
            _fillSeconds = fillSeconds;
        }

        public void StartFilling(Action<Machine> onFinished)
        {
            _runningTimerId = _controlSystem.StartTimer(_fillSeconds, () =>
            {
                _runningTimerId = null;
                onFinished(this);
            });
        }

        public void Stop()
        {
            if (_runningTimerId is int id)
            {
                _controlSystem.KillTimer(id);
                _runningTimerId = null;
            }
        }
    }
}
