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

  for (int k = 0; k < 5; k++)
    {
        Stopwatch sw = Stopwatch.StartNew();
        resSec = Simulador.SimularSecuencial(datos);
        sw.Stop();
        tiemposSec[k] = sw.Elapsed.TotalMilliseconds;

        sw = Stopwatch.StartNew();
        resPar = Simulador.SimularParalelo(datos);
        sw.Stop();
        tiemposPar[k] = sw.Elapsed.TotalMilliseconds;
    }

    Array.Sort(tiemposSec);
    Array.Sort(tiemposPar);
    double medianaSec = tiemposSec[2];
    double medianaPar = tiemposPar[2];
    double speedup = medianaSec / medianaPar;

    Console.WriteLine($"Mediana secuencial: {medianaSec:F2} ms");
    Console.WriteLine($"Mediana paralela:   {medianaPar:F2} ms");
    Console.WriteLine($"Speedup: {speedup:F2}x");

    bool coinciden = resSec == resPar;
    Console.WriteLine("Validación: " + (coinciden ? "Coinciden" : "NO coinciden"));

    double promedioMin = (double)resSec.SumaSegundos / resSec.CantidadEntregas / 60.0;
    double pct30 = 100.0 * resSec.EntregasHasta30Min / resSec.CantidadEntregas;
    double pct45 = 100.0 * resSec.EntregasMasDe45Min / resSec.CantidadEntregas;

    Console.WriteLine($"Promedio: {promedioMin:F2} min");
    Console.WriteLine($"Hasta 30 min: {pct30:F2}%");
    Console.WriteLine($"Más de 45 min: {pct45:F2}%");
}