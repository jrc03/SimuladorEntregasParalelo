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
    public struct AcumuladorLocal
    {
        public long Suma;
        public int Min;
        public int Max;
        public int Hasta30;
        public int MasDe45;
    }

    // Genera tres valores de tráfico consecutivos por entrega, uno por tramo.
    // Usar la misma semilla permite reproducir la secuencia.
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

    // El tráfico de este tramo determina si su tiempo base en segundos
    // se mantiene, aumenta un 50 % o se duplica.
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

    // La entrega i empieza en indice = i * 3. Sus valores de tráfico están en indice, indice + 1 e indice + 2.
    // Calcula los segundos de cada tramo y suma los tres tiempos para obtener la duración de la entrega.
    public static int CalcularTiempoEntrega(byte[] aleatorios, int i)
    {
        int indice = i * 3;

        return CalcularTiempoTramo(Tramo1Segundos, aleatorios[indice])
             + CalcularTiempoTramo(Tramo2Segundos, aleatorios[indice + 1])
             + CalcularTiempoTramo(Tramo3Segundos, aleatorios[indice + 2]);
    }

    // Cada vuelta calcula una entrega completa y usa su duración para actualizar
    // la suma, el mínimo, el máximo y los conteos de entregas según los límites de tiempo.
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

    // Procesa entregas independientes en paralelo y combina sus estadísticas al final.
    public static ResultadoSimulacion SimularParalelo(byte[] aleatorios)
    {
        int cantidad = aleatorios.Length / 3;

        long suma = 0;
        int min = int.MaxValue;
        int max = int.MinValue;
        int hasta30 = 0;
        int mas45 = 0;

        object candado = new object();

        Parallel.For(0, cantidad,
            // Cada trabajador empieza con su propio acumulador.
            () => new AcumuladorLocal { Min = int.MaxValue, Max = int.MinValue },
            (i, estado, local) =>
            {
                // i identifica una entrega completa. Sus tres tramos empiezan en i * 3.
                int tiempo = CalcularTiempoEntrega(aleatorios, i);
                local.Suma += tiempo;
                local.Min = Math.Min(local.Min, tiempo);
                local.Max = Math.Max(local.Max, tiempo);

                if (tiempo > LimiteTardioSegundos) local.MasDe45++;
                if (tiempo <= LimiteRapidoSegundos) local.Hasta30++;

                // El bucle conserva este resumen para la siguiente vuelta del trabajador.
                return local;
            },
            local =>
            {
                // Cada acumulador entra una vez al lock para actualizar los totales compartidos.
                lock (candado)
                {
                    suma += local.Suma;
                    min = Math.Min(min, local.Min);
                    max = Math.Max(max, local.Max);
                    hasta30 += local.Hasta30;
                    mas45 += local.MasDe45;
                }
            });

        return new ResultadoSimulacion(cantidad, suma, min, max, hasta30, mas45);
    }
}
