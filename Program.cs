using System.Diagnostics;

if (args.Contains("--test"))
{
    try
    {
        Pruebas.Ejecutar();
        Console.WriteLine("Todas las pruebas pasaron.");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine("PRUEBA FALLIDA: " + ex.Message);
        Environment.ExitCode = 1;
    }
    return;
}

Console.WriteLine("Núcleos lógicos: " + Environment.ProcessorCount);

int[] tamanos = { 10_000, 100_000, 1_000_000 };
Stopwatch sw = new();

foreach (int n in tamanos)
{
    Console.WriteLine();
    Console.WriteLine($"=== {n:N0} simulaciones ===");

    byte[] datos = Simulador.GenerarEscenarios(n); // Generar los escenarios a partir de la semilla
    
    // Calentamiento
    Simulador.SimularSecuencial(datos);
    Simulador.SimularParalelo(datos);


    // Se declaran los arrays para almacenar 5 mediciones y sacar la mediana
    double[] tiemposSec = new double[5];
    double[] tiemposPar = new double[5];

    // Se declaran las variables de tipo ResultadoSimulacion para almacenar los resultados de las simulaciones
    ResultadoSimulacion resSec = default;
    ResultadoSimulacion resPar = default;
    ResultadoSimulacion esperado = default;
    bool coinciden = true;


    // Itera 5 veces la ejecucion de las simulaciones secuencial y paralela y guarda sus mediciones de StopWatch y compara las mediciones
    for (int k = 0; k < 5; k++)
    {
        sw.Restart();
        resSec = Simulador.SimularSecuencial(datos);
        sw.Stop();
        tiemposSec[k] = sw.Elapsed.TotalMilliseconds;

        sw.Restart();
        resPar = Simulador.SimularParalelo(datos);
        sw.Stop();
        tiemposPar[k] = sw.Elapsed.TotalMilliseconds;

        if (k == 0) esperado = resSec;
        if (resSec != resPar || resPar != esperado) coinciden = false;
    }

    Array.Sort(tiemposSec);
    Array.Sort(tiemposPar);
    double medianaSec = tiemposSec[2];
    double medianaPar = tiemposPar[2];
    double speedup = medianaSec / medianaPar;

    double promedioMin = (double)resSec.SumaSegundos / resSec.CantidadEntregas / 60.0;
    double pct30 = 100.0 * resSec.EntregasHasta30Min / resSec.CantidadEntregas;
    double pct45 = 100.0 * resSec.EntregasMasDe45Min / resSec.CantidadEntregas;

    Console.WriteLine($"Suma total: {resSec.SumaSegundos:N0} s");
    Console.WriteLine($"Promedio: {promedioMin:F2} min");
    Console.WriteLine($"Mín / Máx: {resSec.MinSegundos:N0} / {resSec.MaxSegundos:N0} s ({resSec.MinSegundos / 60} / {resSec.MaxSegundos / 60} min)");
    Console.WriteLine($"Hasta 30 min: {resSec.EntregasHasta30Min:N0} ({pct30:F2}%)");
    Console.WriteLine($"Más de 45 min: {resSec.EntregasMasDe45Min:N0} ({pct45:F2}%)");
    Console.WriteLine("Validación (5/5 corridas): " + (coinciden ? "Coinciden" : "NO coinciden"));
    // los 5 tiempos ya estan ordenados de menor a mayor, el del medio es la mediana
    Console.WriteLine("Tiempos secuenciales (ms): " + string.Join(" | ", tiemposSec.Select(t => t.ToString("F4"))));
    Console.WriteLine("Tiempos paralelos (ms):    " + string.Join(" | ", tiemposPar.Select(t => t.ToString("F4"))));
    Console.WriteLine($"Mediana secuencial: {medianaSec:F4} ms");
    Console.WriteLine($"Mediana paralela:   {medianaPar:F4} ms");
    Console.WriteLine($"Speedup: {speedup:F2}x");
}

