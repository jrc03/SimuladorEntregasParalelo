
// Estructura de datos para luego comparar entre version secuencial y paralela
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
    // Define el tiempo base de los 3 tramos.

    public const int Tramo1Segundos = 480;
    public const int Tramo2Segundos = 720;
    public const int Tramo3Segundos = 300;

    // Define las escalas de tiempo de cuando se considera entrega rapida y entrega tardia
    public const int LimiteRapidoSegundos = 1800;
    public const int LimiteTardioSegundos = 2700;
    
    // Define las variables que son acumuladores para iterar en los bucles.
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

    
    // La funcion recibe el tiempo base de cada tramo y su numero aleatorio y calcula el "congestionamiento" de cada tramo
    public static int CalcularTiempoTramo(int baseSegundos, byte aleatorio)
    {
        if (aleatorio < 60)
        {
            return baseSegundos;
        }

        if (aleatorio < 90)
        {
            return baseSegundos * 3 / 2;
        }

        return baseSegundos * 2;
    }


    // Esta funcion recibe el array completo de los numeros aleatorios y el numero de la entrega q se va a calcular
    // indice calcula los numeros aleatorios que le corresponden a esa entrega para calcular el congestionamiento de cada tramo
    // Al llamar la funcion, se le mandan el tiempo base y luego los numeros aleatorios q le corresponden a esa entrega.   
    public static int CalcularTiempoEntrega(byte[] aleatorios, int i)
    {
        int indice = i * 3;

        return CalcularTiempoTramo(Tramo1Segundos, aleatorios[indice]) 
             + CalcularTiempoTramo(Tramo2Segundos, aleatorios[indice + 1])
             + CalcularTiempoTramo(Tramo3Segundos, aleatorios[indice + 2]);
    }

    // Esta funcion recibe el array de numeros aleatorios y simula todas las entregas de manera secuencial.
    public static ResultadoSimulacion SimularSecuencial(byte[] aleatorios)
    {
        // Setteo de valores predeterminados
        int cantidad = aleatorios.Length / 3; 
        long suma = 0;
        int min = int.MaxValue; // Al minimo se le pone el numero mayor de int posible para que se pueda actualizar al un numero menor en la ejecucion del bucle.
        int max = int.MinValue; // Al minimo se le pone el numero menor de int posible para que se pueda actualizar al un numero mayor en la ejecucion del bucle.
        int hasta30 = 0;
        int mas45 = 0;

        for (int i = 0; i < cantidad; i++)
        {
            int tiempo = CalcularTiempoEntrega(aleatorios, i); // Obtiene el total de segundos de una entrega.

            suma += tiempo; 

            min = Math.Min(min, tiempo);
            max = Math.Max(max, tiempo);

            if (tiempo <= LimiteRapidoSegundos)
            {
                hasta30++;
            }

            if (tiempo > LimiteTardioSegundos)
            {
                mas45++;
            }
        }

        return new ResultadoSimulacion(cantidad, suma, min, max, hasta30, mas45); // Retorna el record con los datos de todas las entregas de manera secuencial
    }

    // Esta funcion recibe el array de numeros aleatorios y simula todas las entregas de manera paralela   .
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
            // Cada hilo empieza con su propio acumulador
            () =>  new AcumuladorLocal { Min = int.MaxValue, Max = int.MinValue },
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
