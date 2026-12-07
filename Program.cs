using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

const int Semilla = 42;
const int Mediciones = 5;
int[] tamanos = { 10_000, 100_000, 1_000_000 };

ImprimirHardware();

bool todoCoincide = true;
var filasResumen = new List<(int N, double SecMs, double ParMs, double Speedup, bool Ok)>();

foreach (int n in tamanos)
{
    Console.WriteLine();
    Console.WriteLine($"=== Experimento con {n:N0} simulaciones ===");


    byte[] aleatorios = Simulador.GenerarEscenarios(n, Semilla);


    ResultadoSimulacion resSec = Simulador.SimularSecuencial(aleatorios);
    ResultadoSimulacion resPar = Simulador.SimularParalelo(aleatorios);

    double[] tiemposSec = Medir(() => resSec = Simulador.SimularSecuencial(aleatorios));
    double[] tiemposPar = Medir(() => resPar = Simulador.SimularParalelo(aleatorios));

    double medianaSec = Mediana(tiemposSec);
    double medianaPar = Mediana(tiemposPar);
    double speedup = medianaSec / medianaPar;

    bool coincide = Validar(resSec, resPar);
    todoCoincide &= coincide;

    ImprimirTiempos("Secuencial", tiemposSec, medianaSec);
    ImprimirTiempos("Paralelo  ", tiemposPar, medianaPar);
    Console.WriteLine($"Speedup = {medianaSec:F2} ms / {medianaPar:F2} ms = {speedup:F2}x");
    Console.WriteLine($"Validación: {(coincide ? "Coinciden" : "NO coinciden")}");

    ImprimirEstadisticas("Secuencial", resSec);
    ImprimirEstadisticas("Paralelo  ", resPar);

    filasResumen.Add((n, medianaSec, medianaPar, speedup, coincide));
}

Console.WriteLine();
Console.WriteLine("=== Resumen (medianas de 5 mediciones) ===");
Console.WriteLine($"{"N",12} | {"Sec (ms)",10} | {"Par (ms)",10} | {"Speedup",8} | Validación");
foreach (var f in filasResumen)
{
    Console.WriteLine($"{f.N,12:N0} | {f.SecMs,10:F2} | {f.ParMs,10:F2} | {f.Speedup,7:F2}x | {(f.Ok ? "Coinciden" : "NO coinciden")}");
}

Console.WriteLine();
Console.WriteLine(todoCoincide
    ? "Resultado global: las dos versiones coinciden en los 3 tamaños."
    : "Resultado global: HAY diferencias entre las versiones.");


static double[] Medir(Action accion)
{
    var tiempos = new double[Mediciones];
    for (int k = 0; k < Mediciones; k++)
    {
        var sw = Stopwatch.StartNew();
        accion();
        sw.Stop();
        tiempos[k] = sw.Elapsed.TotalMilliseconds;
    }
    return tiempos;
}

static double Mediana(double[] valores)
{
    var copia = (double[])valores.Clone();
    Array.Sort(copia);
    return copia[copia.Length / 2]; 
}

static bool Validar(ResultadoSimulacion a, ResultadoSimulacion b)
{
    bool ok = true;
    void Comparar(string campo, long x, long y)
    {
        if (x != y)
        {
            ok = false;
            Console.WriteLine($"  Diferencia en {campo}: secuencial={x}, paralelo={y}");
        }
    }

    Comparar("CantidadEntregas", a.CantidadEntregas, b.CantidadEntregas);
    Comparar("SumaSegundos", a.SumaSegundos, b.SumaSegundos);
    Comparar("MinSegundos", a.MinSegundos, b.MinSegundos);
    Comparar("MaxSegundos", a.MaxSegundos, b.MaxSegundos);
    Comparar("EntregasHasta30Min", a.EntregasHasta30Min, b.EntregasHasta30Min);
    Comparar("EntregasMasDe45Min", a.EntregasMasDe45Min, b.EntregasMasDe45Min);
    return ok;
}

static void ImprimirTiempos(string etiqueta, double[] tiempos, double mediana)
{
    var ordenados = (double[])tiempos.Clone();
    Array.Sort(ordenados);
    Console.WriteLine($"{etiqueta}: [{string.Join(", ", ordenados.Select(t => t.ToString("F2")))}] ms -> mediana {mediana:F2} ms");
}

static void ImprimirEstadisticas(string etiqueta, ResultadoSimulacion r)
{
    double promedioMin = (double)r.SumaSegundos / r.CantidadEntregas / 60.0;
    double pct30 = 100.0 * r.EntregasHasta30Min / r.CantidadEntregas;
    double pct45 = 100.0 * r.EntregasMasDe45Min / r.CantidadEntregas;

    Console.WriteLine($"  {etiqueta}: promedio {promedioMin:F2} min | mín {r.MinSegundos / 60.0:F2} min | máx {r.MaxSegundos / 60.0:F2} min | "
        + $"hasta 30 min: {r.EntregasHasta30Min:N0} ({pct30:F2}%) | más de 45 min: {r.EntregasMasDe45Min:N0} ({pct45:F2}%)");
}

static void ImprimirHardware()
{
    Console.WriteLine("=== Información del hardware ===");
    Console.WriteLine($"CPU: {ObtenerModeloCpu()}");
    Console.WriteLine($"Núcleos lógicos (Environment.ProcessorCount): {Environment.ProcessorCount}");
    Console.WriteLine($"Sistema: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
    Console.WriteLine($".NET: {RuntimeInformation.FrameworkDescription}");
#if DEBUG
    Console.WriteLine("ADVERTENCIA: compilado en Debug. Para las pruebas oficiales usa: dotnet run -c Release");
#endif
}

static string ObtenerModeloCpu()
{
    try
    {
        if (OperatingSystem.IsWindows())
        {
            using var clave = Microsoft.Win32.Registry.LocalMachine
                .OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            if (clave?.GetValue("ProcessorNameString") is string nombre)
                return nombre.Trim();
        }
        else if (OperatingSystem.IsLinux() && File.Exists("/proc/cpuinfo"))
        {
            var linea = File.ReadLines("/proc/cpuinfo")
                .FirstOrDefault(l => l.StartsWith("model name", StringComparison.OrdinalIgnoreCase));
            if (linea != null)
                return linea.Split(':', 2)[1].Trim();
        }
        else if (OperatingSystem.IsMacOS())
        {
            var psi = new ProcessStartInfo("sysctl", "-n machdep.cpu.brand_string")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false
            };
            using var p = Process.Start(psi);
            string? salida = p?.StandardOutput.ReadToEnd().Trim();
            if (!string.IsNullOrEmpty(salida))
                return salida;
        }
    }
    catch
    {
       
    }

    return Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")
           ?? RuntimeInformation.ProcessArchitecture.ToString();
}