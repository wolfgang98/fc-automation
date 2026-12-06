using fc_automation.api;

namespace fc_automation
{
    /// <summary>
    /// Leitsystem für Tests
    /// </summary>
    internal sealed class MockControlSystem : IControlSystem
    {
        private readonly SortedDictionary<int, Action> _timers = new();
        private bool _emptyPlaceOccupied;
        private bool _fullPlaceOccupied;
        private int _nextTimerId;

        public IControlSystemObserver? Observer { get; set; }

        public int RunningTimers => _timers.Count;

        public void SetEmptyPlaceSensor(bool value)
        {
            if (_emptyPlaceOccupied == value) return;
            _emptyPlaceOccupied = value;
            Observer?.OnEmptyPlaceSensorChanged();
        }

        public bool GetEmptyPlaceSensor() => _emptyPlaceOccupied;

        public void SetFullPlaceSensor(bool value)
        {
            if (_fullPlaceOccupied == value) return;
            _fullPlaceOccupied = value;
            Observer?.OnFullPlaceSensorChanged();
        }

        public bool GetFullPlaceSensor() => _fullPlaceOccupied;

        public int StartTimer(int seconds, Action callback)
        {
            _timers.Add(++_nextTimerId, callback);
            return _nextTimerId;
        }

        public void KillTimer(int id)
        {
            if (!_timers.Remove(id))
            {
                throw new InvalidOperationException($"Timer {id} läuft nicht.");
            }
        }

        public void DeliverEmpty() => SetEmptyPlaceSensor(true);

        public void CollectFull() => SetFullPlaceSensor(false);

        public void ExpireOldestTimer()
        {
            var (id, callback) = _timers.First();
            _timers.Remove(id);
            callback();
        }
    }
}
