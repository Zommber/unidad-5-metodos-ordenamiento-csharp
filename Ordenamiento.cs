using System;
using System.IO;
using System.Collections.Generic;

public static class Ordenamiento {
    public static void Burbuja(int[] a) {
        int limite=a.Length;
        while(limite>1) {
            int ultimo=0;
            for(int i=1;i<limite;i++) if(a[i-1]>a[i]) {
                int t=a[i-1]; a[i-1]=a[i]; a[i]=t; ultimo=i;
            }
            limite=ultimo;
        }
    }
    // Pivote central por posición. Recurre sobre la partición menor.
    public static void Quicksort(int[] a) { Quick(a,0,a.Length-1); }
    static void Quick(int[] a,int l,int r) {
        while(l<r) {
            int i=l,j=r,p=a[l+(r-l)/2];
            while(i<=j) {
                while(a[i]<p) i++;
                while(a[j]>p) j--;
                if(i<=j) { int t=a[i]; a[i]=a[j]; a[j]=t; i++; j--; }
            }
            if(j-l<r-i) { if(l<j) Quick(a,l,j); l=i; }
            else { if(i<r) Quick(a,i,r); r=j; }
        }
    }
    // Saltos de Shell: n/2, n/4, ..., 1.
    public static void ShellSort(int[] a) {
        for(int h=a.Length/2;h>0;h/=2)
            for(int i=h;i<a.Length;i++) {
                int v=a[i],j=i;
                while(j>=h && a[j-h]>v) { a[j]=a[j-h]; j-=h; }
                a[j]=v;
            }
    }
    // LSD estable, 4 pasadas de 8 bits. XOR transforma el signo.
    public static void Radix(int[] a) {
        int[] b=new int[a.Length]; int[] count=new int[256];
        for(int s=0;s<32;s+=8) {
            Array.Clear(count,0,256);
            for(int i=0;i<a.Length;i++) count[(int)(((uint)(a[i]^int.MinValue)>>s)&255)]++;
            int total=0;
            for(int k=0;k<256;k++) { int c=count[k]; count[k]=total; total+=c; }
            for(int i=0;i<a.Length;i++) { int v=a[i]; b[count[(int)(((uint)(v^int.MinValue)>>s)&255)]++]=v; }
            int[] tmp=a; a=b; b=tmp;
        }
    }
    static BinaryReader Reader(string p) { return new BinaryReader(new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.Read,65536)); }
    static BinaryWriter Writer(string p) { return new BinaryWriter(new FileStream(p,FileMode.Create,FileAccess.Write,FileShare.None,65536)); }
    static void CopyCount(BinaryReader r,BinaryWriter w,long count) {
        for(long i=0;i<count;i++) w.Write(r.ReadInt32());
    }
    // Mezcla estable de dos series consecutivas de un archivo.
    static void Merge(BinaryReader x,BinaryReader y,BinaryWriter w,long nx,long ny) {
        int a=0,b=0;
        if(nx>0) a=x.ReadInt32();
        if(ny>0) b=y.ReadInt32();
        while(nx>0 && ny>0) {
            if(a<=b) { w.Write(a); nx--; if(nx>0) a=x.ReadInt32(); }
            else { w.Write(b); ny--; if(ny>0) b=y.ReadInt32(); }
        }
        if(nx>0) { w.Write(a); CopyCount(x,w,nx-1); }
        if(ny>0) { w.Write(b); CopyCount(y,w,ny-1); }
    }
    // Cada lector avanza por una serie vecina. La detección natural guarda solo longitudes.
    static List<long> Runs(string path) {
        List<long> runs=new List<long>();
        using(BinaryReader r=Reader(path)) {
            long n=r.BaseStream.Length/4;
            if(n==0) return runs;
            int prev=r.ReadInt32(); long len=1;
            for(long i=1;i<n;i++) { int v=r.ReadInt32(); if(v<prev) { runs.Add(len); len=0; } len++; prev=v; }
            runs.Add(len);
        }
        return runs;
    }
    static void Pass(string src,string dst,List<long> lengths) {
        using(BinaryReader x=Reader(src)) using(BinaryReader y=Reader(src)) using(BinaryWriter w=Writer(dst)) {
            long offset=0;
            for(int i=0;i<lengths.Count;i+=2) {
                long a=lengths[i],b=i+1<lengths.Count?lengths[i+1]:0;
                x.BaseStream.Position=offset*4;
                y.BaseStream.Position=(offset+a)*4;
                Merge(x,y,w,a,b); offset+=a+b;
            }
        }
    }
    static void Pairwise(string input,string output,string dir,bool natural) {
        string a=Path.Combine(dir,"a.bin"),b=Path.Combine(dir,"b.bin");
        File.Copy(input,a,true);
        long n=new FileInfo(a).Length/4;
        if(n==0) { File.Copy(a,output,true); return; }
        if(natural) {
            List<long> lengths=Runs(a);
            while(lengths.Count>1) {
                Pass(a,b,lengths);
                string t=a;a=b;b=t;
                List<long> next=new List<long>();
                for(int i=0;i<lengths.Count;i+=2) next.Add(lengths[i]+(i+1<lengths.Count?lengths[i+1]:0));
                lengths=next;
            }
        } else {
            for(long width=1;width<n;width*=2) {
                List<long> lengths=new List<long>();
                for(long pos=0;pos<n;pos+=width) lengths.Add(Math.Min(width,n-pos));
                Pass(a,b,lengths); string t=a;a=b;b=t;
            }
        }
        File.Copy(a,output,true);
    }
    public static void MezclaDirecta(string input,string output,string dir) { Pairwise(input,output,dir,false); }
    public static void MezclaNatural(string input,string output,string dir) { Pairwise(input,output,dir,true); }
    class Node : IComparable<Node> {
        public int Value,Run;
        public int CompareTo(Node other) { int c=Value.CompareTo(other.Value); return c!=0?c:Run.CompareTo(other.Run); }
    }
    // Intercalación externa de varias vías. Ordena bloques de 8192 enteros y usa una cola ordenada.
    public static void Intercalacion(string input,string output,string dir) {
        List<string> paths=new List<string>();
        try {
            using(BinaryReader r=Reader(input)) {
                while(r.BaseStream.Position<r.BaseStream.Length) {
                    int size=(int)Math.Min(8192,(r.BaseStream.Length-r.BaseStream.Position)/4);
                    int[] block=new int[size];
                    for(int i=0;i<size;i++) block[i]=r.ReadInt32();
                    Array.Sort(block);
                    string p=Path.Combine(dir,"run"+paths.Count+".bin"); paths.Add(p);
                    using(BinaryWriter w=Writer(p)) foreach(int v in block) w.Write(v);
                }
            }
            List<BinaryReader> readers=new List<BinaryReader>();
            try {
                SortedSet<Node> q=new SortedSet<Node>();
                for(int i=0;i<paths.Count;i++) { BinaryReader r=Reader(paths[i]); readers.Add(r); q.Add(new Node {Value=r.ReadInt32(),Run=i}); }
                using(BinaryWriter w=Writer(output)) while(q.Count>0) {
                    Node v=q.Min; q.Remove(v); w.Write(v.Value);
                    BinaryReader r=readers[v.Run];
                    if(r.BaseStream.Position<r.BaseStream.Length) q.Add(new Node {Value=r.ReadInt32(),Run=v.Run});
                }
            } finally { foreach(BinaryReader r in readers) r.Dispose(); }
        } finally { foreach(string p in paths) if(File.Exists(p)) File.Delete(p); }
    }
}
