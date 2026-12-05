public readonly record struct ResultadoSimulacion(
    int CantidadEntregas,
    long SumaSegundos,
    int MinSegundos,
    int MaxSegundos,
    int EntregasHasta30Min,
    int EntregasMasDe45Min
);

public static class Simulador
{
    public const int Tramo1Segundos = 480;
    public const int Tramo2Segundos = 720;
    public const int Tramo3Segundos = 300;
    public const int LimiteRapidoSegundos = 1800;
    public const int LimiteTardioSegundos = 2700;

    public static byte[] GenerarEscenarios(int cantidadEntregas, int semilla = 42)
    {
        var random = new Random(semilla);
        var aleatorios = new byte[cantidadEntregas * 3];

        for (int i = 0; i < aleatorios.Length; i++)
        {
            aleatorios[i] = (byte)random.Next(0, 100);
        }

        return aleatorios;
    }

    public static int CalcularTiempoTramo(int baseSegundos, byte aleatorio)
    {
        if (aleatorio < 60)
        {
            return baseSegundos;
        }

        if (aleatorio <= 90)
        {
            return baseSegundos * 3 / 2;
        }

        return baseSegundos * 2;
    }

    public static int CalcularTiempoEntrega(byte[] aleatorios, int i)
    {
        int indice = i * 3;

        return CalcularTiempoTramo(Tramo1Segundos, aleatorios[indice])
             + CalcularTiempoTramo(Tramo2Segundos, aleatorios[indice + 1])
             + CalcularTiempoTramo(Tramo3Segundos, aleatorios[indice + 2]);
    }

    public static ResultadoSimulacion SimularSecuencial(byte[] aleatorios)
    {
        int cantidad = aleatorios.Length / 3;
        long suma = 0;
        int min = int.MaxValue;
        int max = int.MinValue;
        int hasta30 = 0;
        int mas45 = 0;

        for (int i = 0; i < cantidad; i++)
        {
            int tiempo = CalcularTiempoEntrega(aleatorios, i);

            suma += tiempo;
            min = Math.Min(min, tiempo);
            max = Math.Max(max, tiempo);

            if (tiempo < LimiteRapidoSegundos)
            {
                hasta30++;
            }

            if (tiempo > LimiteTardioSegundos)
            {
                mas45++;
            }
        }

        return new ResultadoSimulacion(cantidad, suma, min, max, hasta30, mas45);
    }
}
