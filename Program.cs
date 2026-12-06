using fc_automation;

// Bewusst ohne Testframework, damit keine externen Pakete nötig sind
var failures = 0;

Run("Dummy", () =>
{
    var system = new MockControlSystem();
    system.DeliverEmpty();
    Create(system);

    Check(true == true, "test case -- shouldn't log a failure");
    Check(true != true, "test case -- failure count should increase by 1");
});


Console.WriteLine(failures == 0 ? "Alle Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;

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

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
