# Unidad 5. Métodos de ordenamiento

Aplicación de Windows Forms en C# para visualizar el ordenamiento y comparar el rendimiento de siete métodos.

## Iniciar

En Windows, instala el SDK de .NET 8. Desde la carpeta del proyecto ejecuta

    dotnet run -c Release

## Abrir el diseñador visual

Abre Unidad5.sln en Visual Studio 2022 con la carga de trabajo Desarrollo de escritorio de .NET. En el Explorador de soluciones, haz clic derecho en Form1.cs y selecciona Ver diseñador. También puedes pulsar Shift+F7.

Form1.Designer.cs contiene la disposición de los controles. Form1.cs gestiona las acciones de la ventana.

## Usar la ventana

1. En **Banco de pruebas**, selecciona el tamaño, el orden y el método. **Todos** incluye todas las alternativas.
2. Pulsa **Ejecutar pruebas**. La tabla muestra CPU, tiempo transcurrido y repeticiones. La gráfica compara los órdenes por tamaño.
3. Usa **Cancelar** para detener el banco al terminar la ejecución actual. Los resultados completados permanecen disponibles.
4. Usa **Exportar CSV** para guardar resultados. **Abrir CSV** carga mediciones guardadas, incluidas las originales.
5. En **Demostración**, genera una muestra, selecciona un método y pulsa **Ordenar** para comparar la entrada con el resultado.

## Medición

El banco usa 10 000, 50 000 y 100 000 enteros en orden aleatorio, ascendente y descendente. Cada combinación se repite hasta acumular 300 ms de tiempo transcurrido o alcanzar 5 000 repeticiones. La preparación y la verificación quedan fuera del intervalo medido. Los métodos externos trabajan con archivos temporales.

La CPU del proceso tiene resolución limitada y puede incluir actividad de la interfaz. El tiempo transcurrido refleja también las esperas de disco. Las mediciones dependen del equipo y de la caché.

mediciones.csv conserva las pruebas originales realizadas con .NET Framework. Windows Forms usa .NET 8 y puede producir tiempos diferentes.

## Material de la unidad

- presentaciones/ contiene los PowerPoint de las tareas 5.1 y 5.2.
- guiones-video.md contiene los guiones para explicar el funcionamiento en pantalla.
- capturas/ contiene vistas de la aplicación.

