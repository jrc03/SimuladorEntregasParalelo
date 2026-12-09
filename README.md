# Simulador de tiempos de entrega

Proyecto final de Programación Paralela I en C#. El simulador estima cuánto tarda una entrega de tres tramos con distintas condiciones de tráfico. Las versiones secuencial y paralela reciben los mismos escenarios para comparar sus resultados y sus tiempos de ejecución.

## Compilación y ejecución

Requiere el SDK de .NET 10. Ejecuta estos comandos desde la carpeta que contiene `SimuladorEntregasParalelo.csproj`.

```sh
dotnet build -c Release
dotnet run -c Release
dotnet run -c Release -- --test
```

El segundo comando muestra los núcleos lógicos. Después, para 10 000, 100 000 y 1 000 000 de entregas, imprime las estadísticas de la simulación, la validación, los cinco tiempos de cada versión, las medianas y el *speedup*. El tercero ejecuta las pruebas de correctitud de [Pruebas.cs](Pruebas.cs).

## Modelo y archivos

- Cada entrega tiene tres tramos de 8, 12 y 5 minutos de base. El generador guarda tres valores de tráfico consecutivos por entrega. La semilla predeterminada es 42.
- El modelo de la consigna usa tráfico de 0 a 59 para mantener el tiempo base, de 60 a 89 para aumentarlo un 50 % y de 90 a 99 para duplicarlo.
- [Simulador.cs](Simulador.cs) contiene el generador, el cálculo de las duraciones en segundos y las dos versiones de la simulación. El resultado reúne la cantidad, la suma, el mínimo, el máximo y los conteos de entregas de hasta 30 minutos y de más de 45 minutos.
- [Program.cs](Program.cs) es el punto de entrada. Ejecuta la prueba de rendimiento y valida que las dos versiones den el mismo resultado.

`SimularParalelo` distribuye los índices de las entregas con `Parallel.For`. Cada iteración lee los tres tramos correspondientes y actualiza un acumulador local. Al finalizar cada acumulador, un `lock` protege la actualización de los totales compartidos.

## Comprobación rápida

Para el arreglo `[0, 0, 0, 99, 99, 99]`, ambas versiones devuelven 2 entregas, una suma de 4 500 s, un mínimo de 1 500 s, un máximo de 3 000 s, una entrega de hasta 30 minutos y una de más de 45.

## Prueba de rendimiento

Se mide con 10 000, 100 000 y 1 000 000 de entregas. Para cada tamaño se genera un solo arreglo antes de medir. Cada versión usa ese arreglo para un calentamiento y cinco mediciones con `Stopwatch`. El *speedup* se obtiene dividiendo la mediana secuencial entre la paralela. La validación compara los dos resultados completos y debe mostrar `Coinciden` en los tres tamaños.
