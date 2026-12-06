# Simulador de tiempos de entrega

Proyecto final de Programación Paralela I en C#. El simulador estima cuánto tarda una entrega de tres tramos con distintas condiciones de tráfico. Las versiones secuencial y paralela reciben los mismos escenarios para comparar sus resultados y, una vez integradas las mediciones, sus tiempos de ejecución.

## Compilación y ejecución

Requiere el SDK de .NET 10. Ejecuta estos comandos desde la carpeta que contiene `SimuladorEntregasParalelo.csproj`.

```sh
dotnet build -c Release
dotnet run -c Release
```

En la versión actual, la consola imprime `Hello, World!`. Los dos métodos de simulación ya están disponibles en `Simulador.cs`. La llamada desde la consola y las mediciones de rendimiento quedan pendientes.

## Modelo y archivos

- Cada entrega tiene tres tramos de 8, 12 y 5 minutos de base. El generador guarda tres valores de tráfico consecutivos por entrega. La semilla predeterminada es 42.
- El modelo de la consigna usa tráfico de 0 a 59 para mantener el tiempo base, de 60 a 89 para aumentarlo un 50 % y de 90 a 99 para duplicarlo.
- [Simulador.cs](Simulador.cs) contiene el generador, el cálculo de las duraciones en segundos y las dos versiones de la simulación. El resultado reúne la cantidad, la suma, el mínimo, el máximo y los conteos de entregas de hasta 30 minutos y de más de 45 minutos.
- [Program.cs](Program.cs) es el punto de entrada de la aplicación.

`SimularParalelo` distribuye los índices de las entregas con `Parallel.For`. Cada iteración lee los tres tramos correspondientes y actualiza un acumulador local. Al finalizar cada acumulador, un `lock` protege la actualización de los totales compartidos.

## Comprobación rápida

Para el arreglo `[0, 0, 0, 99, 99, 99]`, ambas versiones devuelven 2 entregas, una suma de 4 500 s, un mínimo de 1 500 s, un máximo de 3 000 s, una entrega de hasta 30 minutos y una de más de 45.

## Pendientes de integración

- El cálculo compartido debe tratar el valor de tráfico 90 como congestionado. Actualmente lo incluye en el rango de aumento del 50 %.
- El secuencial debe incluir las entregas de exactamente 30 minutos en el conteo de hasta 30 minutos.
- La prueba de rendimiento debe validar los resultados con 10 000, 100 000 y 1 000 000 de entregas. Para cada tamaño se genera un solo arreglo antes de medir. Cada versión usa ese arreglo para un calentamiento y cinco mediciones con `Stopwatch`. El *speedup* se obtiene dividiendo la mediana secuencial entre la paralela.
