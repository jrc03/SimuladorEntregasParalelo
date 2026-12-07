using System.Diagnostics;

Console.WriteLine("CPU: " + (Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "desconocido"));
Console.WriteLine("Núcleos lógicos: " + Environment.ProcessorCount);

int[] tamanos = { 10_000, 100_000, 1_000_000 };

foreach (int n in tamanos)
{
    Console.WriteLine();
    Console.WriteLine($"=== {n:N0} simulaciones ===");

    byte[] datos = Simulador.GenerarEscenarios(n);

    Simulador.SimularSecuencial(datos);
    Simulador.SimularParalelo(datos);

    double[] tiemposSec = new double[5];
    double[] tiemposPar = new double[5];
    ResultadoSimulacion resSec = default;
    ResultadoSimulacion resPar = default;