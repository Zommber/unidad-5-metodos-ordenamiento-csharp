using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;

public static class Programa {
    static readonly Process Proc=Process.GetCurrentProcess();
    static TimeSpan Cpu() { Proc.Refresh(); return Proc.TotalProcessorTime; }
    static void Save(string p,int[] a) { using(BinaryWriter w=new BinaryWriter(File.Create(p))) foreach(int v in a) w.Write(v); }
    static int[] Load(string p) {
        using(BinaryReader r=new BinaryReader(File.OpenRead(p))) {
            int[] a=new int[r.BaseStream.Length/4];
            for(int i=0;i<a.Length;i++) a[i]=r.ReadInt32(); return a;
        }
    }
    static void Check(int[] a,int[] expected) {
        if(a.Length!=expected.Length) throw new Exception("Longitud incorrecta");
        for(int i=0;i<a.Length;i++) if(a[i]!=expected[i]) throw new Exception("Orden incorrecto en "+i);
    }
    public static void Main(string[] args) {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string root=Path.GetFullPath(args.Length>0?args[0]:"resultados");
        Directory.CreateDirectory(root);
        string temp=Path.Combine(root,"temporales_"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(temp);
        string input=Path.Combine(temp,"entrada.bin"),output=Path.Combine(temp,"salida.bin");
        string[] names={"Burbuja","Quicksort","ShellSort","Radix","Intercalacion","MezclaDirecta","MezclaNatural"};
        Action<int[]>[] internalSort={Ordenamiento.Burbuja,Ordenamiento.Quicksort,Ordenamiento.ShellSort,Ordenamiento.Radix};
        Action<string,string,string>[] externalSort={Ordenamiento.Intercalacion,Ordenamiento.MezclaDirecta,Ordenamiento.MezclaNatural};
        // Calentamiento de JIT y prueba con duplicados, negativos y extremos.
        int[] sample={int.MaxValue,0,-2,4,4,int.MinValue,1}; int[] reference=(int[])sample.Clone(); Array.Sort(reference);
        foreach(Action<int[]> f in internalSort) { int[] a=(int[])sample.Clone(); f(a); Check(a,reference); }
        foreach(Action<string,string,string> f in externalSort) { Save(input,sample); f(input,output,temp); Check(Load(output),reference); }
        using(StreamWriter csv=new StreamWriter(Path.Combine(root,"mediciones.csv"),false,new System.Text.UTF8Encoding(false))) {
            csv.WriteLine("algoritmo,n,orden,repeticiones,cpu_ms,pared_ms");
            foreach(int n in new int[]{10000,50000,100000}) {
                Random rng=new Random(20261218+n); int[] random=new int[n];
                for(int i=0;i<n;i++) random[i]=rng.Next(-1000000,1000001);
                int[] sorted=(int[])random.Clone(); Array.Sort(sorted);
                int[] reverse=(int[])sorted.Clone(); Array.Reverse(reverse);
                int[][] sets={random,sorted,reverse}; string[] orders={"aleatorio","ordenado","inverso"};
                for(int s=0;s<3;s++) {
                    Save(input,sets[s]);
                    for(int k=0;k<names.Length;k++) {
                        double cpu=0,wall=0; int repetitions=0;
                        do {
                            int[] a=k<4?(int[])sets[s].Clone():null;
                            TimeSpan c0=Cpu(); Stopwatch sw=Stopwatch.StartNew();
                            if(k<4) internalSort[k](a); else externalSort[k-4](input,output,temp);
                            sw.Stop(); TimeSpan c1=Cpu();
                            cpu+=(c1-c0).TotalMilliseconds; wall+=sw.Elapsed.TotalMilliseconds; repetitions++;
                            Check(k<4?a:Load(output),sorted);
                        } while(wall<300 && repetitions<5000);
                        csv.WriteLine("{0},{1},{2},{3},{4:F4},{5:F4}",names[k],n,orders[s],repetitions,cpu/repetitions,wall/repetitions); csv.Flush();
                        Console.WriteLine("{0} {1} {2} CPU {3:F1} ms",names[k],n,orders[s],cpu/repetitions);
                    }
                }
            }
        }
        foreach(string p in Directory.GetFiles(temp)) File.Delete(p);
        Directory.Delete(temp);
    }
}
