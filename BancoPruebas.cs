using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

public sealed record Resultado(string Metodo, int Tamano, string Orden, int Repeticiones, double CpuMs, double TiempoMs);
public sealed record Avance(int Completados, int Total, string Estado, Resultado Resultado = null);

public static class BancoPruebas {
    public static readonly string[] Metodos = { "Burbuja", "Quicksort", "ShellSort", "Radix", "Intercalación", "Mezcla directa", "Mezcla natural" };
    public static readonly string[] Ordenes = { "Aleatorio", "Ordenado", "Inverso" };
    static readonly Action<int[]>[] Internos = { Ordenamiento.Burbuja, Ordenamiento.Quicksort, Ordenamiento.ShellSort, Ordenamiento.Radix };
    static readonly Action<string,string,string>[] Externos = { Ordenamiento.Intercalacion, Ordenamiento.MezclaDirecta, Ordenamiento.MezclaNatural };

    static void Guardar(string ruta, int[] datos) {
        using var w = new BinaryWriter(File.Create(ruta));
        foreach (int v in datos) w.Write(v);
    }
    static int[] Leer(string ruta) {
        using var r = new BinaryReader(File.OpenRead(ruta));
        int[] datos = new int[checked((int)(r.BaseStream.Length / 4))];
        for (int i=0;i<datos.Length;i++) datos[i]=r.ReadInt32();
        return datos;
    }
    static void Verificar(int[] datos, int[] esperado) {
        if (!datos.SequenceEqual(esperado)) throw new InvalidOperationException("El resultado no coincide con el orden esperado.");
    }
    static string CrearCarpeta() {
        string ruta=Path.Combine(Path.GetTempPath(),"BancoOrdenamiento_"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(ruta);
        return ruta;
    }
    public static int[] Ordenar(int metodo, int[] origen) {
        if (metodo<0 || metodo>=Metodos.Length) throw new ArgumentOutOfRangeException(nameof(metodo));
        if (metodo<Internos.Length) {
            int[] copia=(int[])origen.Clone();
            Internos[metodo](copia);
            return copia;
        }
        string carpeta=CrearCarpeta();
        try {
            string entrada=Path.Combine(carpeta,"entrada.bin"), salida=Path.Combine(carpeta,"salida.bin");
            Guardar(entrada,origen);
            Externos[metodo-Internos.Length](entrada,salida,carpeta);
            return Leer(salida);
        } finally { Directory.Delete(carpeta,true); }
    }
    public static List<Resultado> Ejecutar(int[] tamanos, int[] ordenes, int[] metodos,
        IProgress<Avance> progreso, CancellationToken cancelacion, double minimoMs=300, int maxRepeticiones=5000) {
        int total=checked(tamanos.Length*ordenes.Length*metodos.Length), hechos=0;
        var resultados=new List<Resultado>();
        string carpeta=CrearCarpeta();
        string entrada=Path.Combine(carpeta,"entrada.bin"), salida=Path.Combine(carpeta,"salida.bin");
        try {
            using var proceso=Process.GetCurrentProcess();
            TimeSpan Cpu() { proceso.Refresh(); return proceso.TotalProcessorTime; }
            foreach (int n in tamanos) {
                var rng=new Random(20261218+n);
                int[] aleatorio=new int[n];
                for(int i=0;i<n;i++) aleatorio[i]=rng.Next(-1000000,1000001);
                int[] ordenado=(int[])aleatorio.Clone(); Array.Sort(ordenado);
                int[] inverso=(int[])ordenado.Clone(); Array.Reverse(inverso);
                int[][] conjuntos={aleatorio,ordenado,inverso};
                foreach (int o in ordenes) {
                    cancelacion.ThrowIfCancellationRequested();
                    int[] origen=conjuntos[o];
                    Guardar(entrada,origen);
                    foreach (int m in metodos) {
                        cancelacion.ThrowIfCancellationRequested();
                        progreso?.Report(new Avance(hechos,total,$"{Metodos[m]} · {n:N0} · {Ordenes[o]}"));
                        double cpu=0, tiempo=0;
                        int rep=0;
                        do {
                            cancelacion.ThrowIfCancellationRequested();
                            int[] copia=m<Internos.Length?(int[])origen.Clone():null;
                            TimeSpan inicio=Cpu();
                            var reloj=Stopwatch.StartNew();
                            if(m<Internos.Length) Internos[m](copia);
                            else Externos[m-Internos.Length](entrada,salida,carpeta);
                            reloj.Stop();
                            cpu+=(Cpu()-inicio).TotalMilliseconds;
                            tiempo+=reloj.Elapsed.TotalMilliseconds;
                            rep++;
                            Verificar(m<Internos.Length?copia:Leer(salida),ordenado);
                        } while(tiempo<minimoMs && rep<maxRepeticiones);
                        var resultado=new Resultado(Metodos[m],n,Ordenes[o],rep,cpu/rep,tiempo/rep);
                        resultados.Add(resultado);
                        progreso?.Report(new Avance(++hechos,total,"Prueba completada",resultado));
                    }
                }
            }
            return resultados;
        } finally { Directory.Delete(carpeta,true); }
    }
    public static void Exportar(string ruta, IEnumerable<Resultado> resultados) {
        using var w=new StreamWriter(ruta,false,new UTF8Encoding(true));
        w.WriteLine("metodo,tamano,orden,repeticiones,cpu_ms,tiempo_ms");
        foreach(var r in resultados) {
            w.WriteLine(string.Join(",",r.Metodo,r.Tamano.ToString(CultureInfo.InvariantCulture),r.Orden,
                r.Repeticiones.ToString(CultureInfo.InvariantCulture),r.CpuMs.ToString("F4",CultureInfo.InvariantCulture),
                r.TiempoMs.ToString("F4",CultureInfo.InvariantCulture)));
        }
    }
    public static List<Resultado> Importar(string ruta) {
        string[] lineas=File.ReadAllLines(ruta,Encoding.UTF8);
        if(lineas.Length<2) throw new FormatException("El archivo no contiene resultados.");
        string cabecera=lineas[0].TrimStart('\uFEFF').Trim();
        bool anterior=cabecera=="algoritmo,n,orden,repeticiones,cpu_ms,pared_ms";
        if(!anterior && cabecera!="metodo,tamano,orden,repeticiones,cpu_ms,tiempo_ms")
            throw new FormatException("El encabezado del CSV no es compatible.");
        var lista=new List<Resultado>();
        foreach(string linea in lineas.Skip(1).Where(l=>!string.IsNullOrWhiteSpace(l))) {
            string[] c=linea.Split(',');
            if(c.Length!=6) throw new FormatException("Una fila del CSV tiene un formato incorrecto.");
            string nombre=c[0] switch {
                "Intercalacion"=>"Intercalación", "MezclaDirecta"=>"Mezcla directa",
                "MezclaNatural"=>"Mezcla natural", _=>c[0]
            };
            string orden=char.ToUpperInvariant(c[2][0])+c[2].Substring(1);
            if(!Metodos.Contains(nombre) || !Ordenes.Contains(orden))
                throw new FormatException("El CSV contiene un método u orden desconocido.");
            int n=int.Parse(c[1],CultureInfo.InvariantCulture), rep=int.Parse(c[3],CultureInfo.InvariantCulture);
            double cpu=double.Parse(c[4],CultureInfo.InvariantCulture), tiempo=double.Parse(c[5],CultureInfo.InvariantCulture);
            if(n<=0 || rep<=0 || !double.IsFinite(cpu) || !double.IsFinite(tiempo) || cpu<0 || tiempo<0)
                throw new FormatException("El CSV contiene valores incorrectos.");
            lista.Add(new Resultado(nombre,n,orden,rep,cpu,tiempo));
        }
        return lista;
    }
}
