using fc_automation.api;

namespace fc_automation
{
    /// <summary>
    /// Simuliert die Fertigungsstation
    /// Wartet auf Leergut -> befüllt (Timer läuft) -> wartet auf freien Vollgutplatz
    /// Wartende Maschinen werden in Reihenfolge bedient
    /// </summary>
    internal sealed class Simulator : IControlSystemObserver, IDisposable
    {
        private const int MachineCount = 3;

        private readonly IControlSystem _controlSystem;
        private readonly List<Machine> _machines = new();
        private readonly Queue<Machine> _waitingForEmpty = new();
        private readonly Queue<Machine> _waitingForUnload = new();

        public Simulator(IControlSystem controlSystem, int fillSeconds)
        {
            _controlSystem = controlSystem;

            for (var i = 0; i < MachineCount; i++)
            {
                var machine = new Machine(controlSystem, fillSeconds);
                _machines.Add(machine);
                _waitingForEmpty.Enqueue(machine);
            }
        }

        private void UnloadIfPossible()
        {
            if (_waitingForUnload.Count == 0 || _controlSystem.GetFullPlaceSensor())
            {
                return;
            }

            _waitingForEmpty.Enqueue(_waitingForUnload.Dequeue());
            _controlSystem.SetFullPlaceSensor(true);
        }

        private void LoadIfPossible()
        {
            if (_waitingForEmpty.Count == 0 || !_controlSystem.GetEmptyPlaceSensor())
            {
                return;
            }

            _waitingForEmpty.Dequeue().StartFilling(OnFillingFinished);
            _controlSystem.SetEmptyPlaceSensor(false);
        }

        // Die Setter können den Observer sofort aufrufen und damit Update() verschachtelt ausführen
        // Deshalb muss der interne Zustand vor jedem Setter-Aufruf vollständig aktualisiert sein
        private void Update()
        {
            // Zuerst entladen, die frei gewordene Maschine kann dann sofort neues Leergut übernehmen
            UnloadIfPossible();
            LoadIfPossible();
        }

        private void OnFillingFinished(Machine machine)
        {
            _waitingForUnload.Enqueue(machine);
            Update();
        }

        /// <summary>
        /// Verarbeitet den Zustand beim Start, für den es kein Sensorereignis gibt
        /// Aufzurufen, nachdem der Simulator als Observer registriert wurde
        /// </summary>
        public void Start() => Update();

        public void OnEmptyPlaceSensorChanged() => Update();

        public void OnFullPlaceSensorChanged() => Update();

        public void Dispose()
        {
            _machines.ForEach(machine => machine.Stop());
            _waitingForEmpty.Clear();
            _waitingForUnload.Clear();
        }
    }
}
