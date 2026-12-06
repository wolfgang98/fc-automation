using fc_automation;
using System.Reflection.PortableExecutable;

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

// Problem: API Sensoren Observer melden nur bei Änderungen, Leergutplatz kann somit zu Beginn schon befüllt sein
Run("Leergut das beim Start schon vorhanden ist muss verarbeitet werden", () =>
{
    var system = new MockControlSystem();
    system.DeliverEmpty();
    Create(system);

    Check(!system.GetEmptyPlaceSensor(), "Leergutplatz muss frei sein");
    Check(system.RunningTimers == 1, "Eine Maschine muss befüllen");
});

// Problem: Maschinen dürfen von allein weder befüllen noch Vollgut melden
Run("Ohne Leergut passiert nichts", () =>
{
    var system = new MockControlSystem();
    Create(system);

    Check(system.RunningTimers == 0, "Kein Timer darf laufen");
    Check(!system.GetFullPlaceSensor(), "Vollgutplatz muss frei sein");
});

// Problem: Es gibt nur drei Maschinen
// Ein viertes Leergut darf somit nicht verbraucht werden und muss liegen bleiben
Run("Es arbeiten höchstens drei Maschinen", () =>
{
    var system = new MockControlSystem();
    Create(system);
    DeliverEmpties(system, 3);
    system.DeliverEmpty();

    Check(system.RunningTimers == 3, "Drei Timer müssen laufen");
    Check(system.GetEmptyPlaceSensor(), "Viertes Leergut muss liegen bleiben");
});

// Problem: Eine fertige Maschine muss warten, bis der Vollgutplatz frei ist
// Sobald er frei wird, muss sie sofort abstellen, ohne dass etwas Weiteres passiert
Run("Beim Start belegter Vollgutplatz blockiert die fertige Maschine", () =>
{
    var system = new MockControlSystem();
    system.SetFullPlaceSensor(true);
    Create(system);
    DeliverEmpties(system, 1);
    system.ExpireOldestTimer();

    system.CollectFull();

    Check(system.GetFullPlaceSensor(), "Wartendes Vollgut muss sofort abgestellt werden");
});

// Problem: Es gibt einen Vollgutplatz, aber mehrere fertige Maschinen
// Pro freiem Platz darf nur eine abstellen, und keine darf vergessen werden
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

    Check(system.GetFullPlaceSensor(), "Drittes Vollgut muss abgestellt sein");
    system.CollectFull();
    Check(!system.GetFullPlaceSensor(), "Es darf kein viertes Vollgut geben");
});

// Problem: Eine Maschine mit fertigem Vollgut ist erst frei, wenn sie es abgestellt hat
// Vorher darf sie kein neues Leergut nehmen
Run("Blockierte Maschinen nehmen kein neues Leergut", () =>
{
    var system = new MockControlSystem();
    system.SetFullPlaceSensor(true);
    Create(system);
    DeliverEmpties(system, 3);
    for (var i = 0; i < 3; i++) system.ExpireOldestTimer();

    system.DeliverEmpty();

    Check(system.GetEmptyPlaceSensor(), "Leergut muss liegen bleiben");
    Check(system.RunningTimers == 0, "Keine Maschine darf befüllen");
});

// Problem: Wird eine Maschine frei und liegt schon Leergut bereit, gibt es dafür kein weiteres Ereignis
// Die Reihenfolge „erst entladen, dann beladen“ in einem Durchlauf muss das abfangen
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
    Check(system.RunningTimers == 1, "Eine Maschine muss befüllen");
});

// Problem: Fehler im Zustand zeigen sich oft erst nach vielen Durchläufen, etwa als Verklemmung oder falscher Zähler
Run("Dauerbetrieb läuft ohne Stillstand", () =>
{
    var system = new MockControlSystem();
    Create(system);

    for (var i = 0; i < 100; i++)
    {
        system.DeliverEmpty();
        Check(system.RunningTimers == 1, "Eine Maschine muss befüllen");
        system.ExpireOldestTimer();
        Check(system.GetFullPlaceSensor(), "Vollgut muss abgestellt sein");
        system.CollectFull();
    }
});

// Problem: Ein Timer-Callback darf nicht mehr auf einen beendeten Simulator zugreifen,
// und späteres Leergut darf keine neue Befüllung starten
Run("Dispose bricht laufende Timer ab und ignoriert spätere Ereignisse", () =>
{
    var system = new MockControlSystem();
    var simulator = Create(system);
    DeliverEmpties(system, 2);

    simulator.Dispose();
    system.DeliverEmpty();

    Check(system.RunningTimers == 0, "Kein Timer darf laufen");
    Check(system.GetEmptyPlaceSensor(), "Leergut muss liegen bleiben");
});

#endregion

Console.WriteLine(failures == 0 ? "Alle Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;