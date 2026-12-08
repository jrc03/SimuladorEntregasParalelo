public static class Pruebas
{
    public static void Ejecutar()
    {
        Console.WriteLine("=== Pruebas de correctitud y regresión ===");

        // 6.1: Dos entregas de 25 min (1,500 s) y 50 min (3,000 s)
        VerificarSimulacion(
            "2 entregas (25 y 50 min)",
            new byte[] { 0, 0, 0, 99, 99, 99 },
            new ResultadoSimulacion(2, 4_500, 1_500, 3_000, 1, 1));

        // 6.1 y 6.3: Límites exactos de 30 min (1,800 s, <=) y 45 min (2,700 s, >)
        VerificarSimulacion(
            "Límites exactos (30 y 45 min)",
            new byte[] { 0, 0, 99, 99, 99, 0 },
            new ResultadoSimulacion(2, 4_500, 1_800, 2_700, 1, 0));

        // 6.3: Regresión de umbrales de tráfico (59 normal, 60 y 89 moderado, 90 congestionado)
        VerificarUmbralesTrafico();
        VerificarSimulacion(
            "Ejemplo de recorrido con bordes [59, 89, 90] (36 min)",
            new byte[] { 59, 89, 90 },
            new ResultadoSimulacion(1, 2_160, 2_160, 2_160, 0, 0));

        // 6.1: Prueba de desbordamiento de int (3,000,000,000 s > int.MaxValue)
        byte[] desbordamiento = new byte[1_000_000 * 3];
        Array.Fill(desbordamiento, (byte)99);
        VerificarSimulacion(
            "1,000,000 entregas (50 min)",
            desbordamiento,
            new ResultadoSimulacion(1_000_000, 3_000_000_000L, 3_000, 3_000, 0, 1_000_000));
    }

    private static void VerificarUmbralesTrafico()
    {
        bool ok = Simulador.CalcularTiempoTramo(480, 59) == 480
               && Simulador.CalcularTiempoTramo(480, 60) == 720
               && Simulador.CalcularTiempoTramo(480, 89) == 720
               && Simulador.CalcularTiempoTramo(480, 90) == 960;

        Console.WriteLine($"Umbrales de tráfico (59/60/89/90): {(ok ? "OK" : "FALLÓ")}");

        if (!ok)
        {
            throw new InvalidOperationException("Falló la validación de umbrales en CalcularTiempoTramo.");
        }
    }

    private static void VerificarSimulacion(string nombre, byte[] datos, ResultadoSimulacion esperado)
    {
        ResultadoSimulacion resSec = Simulador.SimularSecuencial(datos);
        ResultadoSimulacion resPar = Simulador.SimularParalelo(datos);
        bool ok = resSec == esperado && resPar == esperado;

        Console.WriteLine($"{nombre}: {(ok ? "OK" : "FALLÓ")}");

        if (!ok)
        {
            throw new InvalidOperationException(
                $"Falló '{nombre}'. Esperado: {esperado}, Sec: {resSec}, Par: {resPar}");
        }
    }
}