using System.Diagnostics;

// Hardware
Console.WriteLine("CPU: " + (Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "desconocido"));
Console.WriteLine("Núcleos lógicos: " + Environment.ProcessorCount);

int[] tamanos = { 10_000, 100_000, 1_000_000 };

foreach (int n in tamanos)
{
    Console.WriteLine();
    Console.WriteLine($"=== {n:N0} simulaciones ===");

    // Los datos se generan fuera del cronómetro
    byte[] datos = Simulador.GenerarEscenarios(n);

    // Calentamiento: una ejecución de cada versión sin medir
    Simulador.SimularSecuencial(datos);
    Simulador.SimularParalelo(datos);

    // 5 mediciones de cada versión
    double[] tiemposSec = new double[5];
    double[] tiemposPar = new double[5];
    ResultadoSimulacion resSec = default;
    ResultadoSimulacion resPar = default;