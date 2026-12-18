# Unidad 5. Métodos de ordenamiento

Proyecto de práctica en C#. Implementa Burbuja, Quicksort, ShellSort, Radix LSD y tres métodos externos que trabajan con archivos binarios.

## Ejecutar

Con el SDK de .NET 8, desde esta carpeta:

```text
dotnet run -c Release -- resultados
```

También se puede compilar en Windows con el compilador de .NET Framework desde esta carpeta:

```text
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /optimize+ /out:Banco.exe Ordenamiento.cs Programa.cs
.\Banco.exe resultados
```

El programa escribe `resultados/mediciones.csv` y reemplaza ese archivo si ya existe. Puede tardar varios minutos por Burbuja y las mezclas en disco. Los archivos de trabajo se crean en una carpeta temporal única dentro de la ruta indicada y se eliminan al finalizar correctamente.

## Archivos

- `Ordenamiento.cs` contiene los algoritmos.
- `Programa.cs` genera datos, mide CPU y tiempo transcurrido, y verifica cada resultado.
- `mediciones.csv` conserva las mediciones originales del reporte. Guárdelo en otra carpeta antes de volver a ejecutar si desea conservarlo.
- `guiones-video.md` contiene dos guiones para preparar las grabaciones.

## Diseño de la prueba

Se prueban 10 000, 50 000 y 100 000 enteros con semilla 20261218 + n. Los órdenes ascendente y descendente se derivan del mismo conjunto aleatorio. Cada combinación se repite hasta acumular 300 ms de tiempo transcurrido o llegar a 5 000 repeticiones. CPU y tiempo transcurrido se promedian por ejecución. La preparación de datos y la verificación quedan fuera del intervalo. En métodos externos se incluye el trabajo con archivos temporales.

La CPU se mide con `Process.TotalProcessorTime` y puede tener resolución limitada. La caché del sistema y la carga del equipo influyen en los resultados. Las pruebas originales se ejecutaron en Windows con un AMD Ryzen 5 4600H y el compilador de .NET Framework en modo optimizado. Las nuevas mediciones pueden variar según el runtime y el equipo.

## Variantes

- Burbuja limita el recorrido al último intercambio.
- Quicksort usa pivote central por posición y recurre sobre la partición menor.
- ShellSort usa saltos por mitades.
- Radix procesa cuatro bytes y admite enteros de 32 bits con signo.
- Intercalación ordena bloques de 8192 enteros con Array.Sort y combina cabeceras de varios archivos. Array.Sort no garantiza estabilidad.
- Mezcla directa duplica la longitud de las series en cada pasada.
- Mezcla natural detecta series ascendentes y mezcla pares. Los dos métodos de mezcla guardan longitudes de series en RAM y favorecen la serie izquierda en empates.

Los archivos contienen enteros de 32 bits en formato binario de .NET. El programa verifica resultados contra Array.Sort, incluyendo una muestra inicial con valores negativos, repetidos y extremos.
