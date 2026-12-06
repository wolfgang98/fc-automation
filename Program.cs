using fc_automation;

// Bewusst ohne Testframework, damit keine externen Pakete nötig sind
var failures = 0;
void Run(string name, Action test)
{
    try
    {
        test();
        Console.WriteLine($"OK    {name}");
    }
    catch (Exception exception)
    {
        failures++;
        Console.WriteLine($"FAIL  {name}: {exception.Message}");
    }
}

static Simulator Create(MockControlSystem system)
{
    var simulator = new Simulator(system, fillSeconds: 180);
    system.Observer = simulator;
    simulator.Start();
    return simulator;
}

static void DeliverEmpties(MockControlSystem system, int count)
{
    for (var i = 0; i < count; i++) system.DeliverEmpty();
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

#region Tests

Run("Leergut, das beim Start da ist, wird sofort übernommen", () =>
{
    var system = new MockControlSystem();
    system.DeliverEmpty();
    Create(system);

    Check(!system.GetEmptyPlaceSensor(), "Leergutplatz muss frei sein");
    Check(system.RunningTimers == 1, "eine Maschine muss befüllen");
});

Run("Ohne Leergut passiert nichts", () =>
{
    var system = new MockControlSystem();
    Create(system);

    Check(system.RunningTimers == 0, "kein Timer darf laufen");
    Check(!system.GetFullPlaceSensor(), "Vollgutplatz muss frei sein");
});

Run("Es arbeiten höchstens drei Maschinen", () =>
{
    var system = new MockControlSystem();
    Create(system);
    DeliverEmpties(system, 3);
    system.DeliverEmpty();

    Check(system.RunningTimers == 3, "drei Timer müssen laufen");
    Check(system.GetEmptyPlaceSensor(), "viertes Leergut muss liegen bleiben");
});

Run("Beim Start belegter Vollgutplatz blockiert die fertige Maschine", () =>
{
    var system = new MockControlSystem();
    system.SetFullPlaceSensor(true);
    Create(system);
    DeliverEmpties(system, 1);
    system.ExpireOldestTimer();

    system.CollectFull();

    Check(system.GetFullPlaceSensor(), "wartendes Vollgut muss sofort abgestellt werden");
});

Run("Mehrere fertige Maschinen stellen einzeln nacheinander ab", () =>
{
    var system = new MockControlSystem();
    Create(system);
    DeliverEmpties(system, 3);
    for (var i = 0; i < 3; i++) system.ExpireOldestTimer();

    for (var i = 0; i < 2; i++)
    {
        Check(system.GetFullPlaceSensor(), "Vollgutplatz muss belegt sein");
        system.CollectFull();
    }

    Check(system.GetFullPlaceSensor(), "drittes Vollgut muss abgestellt sein");
    system.CollectFull();
    Check(!system.GetFullPlaceSensor(), "es darf kein viertes Vollgut geben");
});

Run("Blockierte Maschinen nehmen kein neues Leergut", () =>
{
    var system = new MockControlSystem();
    system.SetFullPlaceSensor(true);
    Create(system);
    DeliverEmpties(system, 3);
    for (var i = 0; i < 3; i++) system.ExpireOldestTimer();

    system.DeliverEmpty();

    Check(system.GetEmptyPlaceSensor(), "Leergut muss liegen bleiben");
    Check(system.RunningTimers == 0, "keine Maschine darf befüllen");
});

Run("Eine entladene Maschine übernimmt sofort wartendes Leergut", () =>
{
    var system = new MockControlSystem();
    system.SetFullPlaceSensor(true);
    Create(system);
    DeliverEmpties(system, 3);
    for (var i = 0; i < 3; i++) system.ExpireOldestTimer();
    system.DeliverEmpty();

    system.CollectFull();

    Check(system.GetFullPlaceSensor(), "Vollgutplatz muss belegt sein");
    Check(!system.GetEmptyPlaceSensor(), "Leergutplatz muss frei sein");
    Check(system.RunningTimers == 1, "eine Maschine muss befüllen");
});

Run("Dauerbetrieb läuft ohne Stillstand", () =>
{
    var system = new MockControlSystem();
    Create(system);

    for (var i = 0; i < 100; i++)
    {
        system.DeliverEmpty();
        Check(system.RunningTimers == 1, "eine Maschine muss befüllen");
        system.ExpireOldestTimer();
        Check(system.GetFullPlaceSensor(), "Vollgut muss abgestellt sein");
        system.CollectFull();
    }
});

Run("Dispose bricht laufende Timer ab und ignoriert spätere Ereignisse", () =>
{
    var system = new MockControlSystem();
    var simulator = Create(system);
    DeliverEmpties(system, 2);

    simulator.Dispose();
    system.DeliverEmpty();

    Check(system.RunningTimers == 0, "kein Timer darf laufen");
    Check(system.GetEmptyPlaceSensor(), "Leergut muss liegen bleiben");
});

#endregion

Console.WriteLine(failures == 0 ? "Alle Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;