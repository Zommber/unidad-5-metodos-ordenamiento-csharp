using System.ComponentModel;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public sealed class GraficaCpu : Panel {
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Resultado[] Datos { get; set; }=Array.Empty<Resultado>();
    static readonly Color[] Colores={Color.FromArgb(0,127,134),Color.FromArgb(82,121,181),Color.FromArgb(194,118,50)};
    public GraficaCpu() { DoubleBuffered=true; BackColor=Color.White; Dock=DockStyle.Fill; }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        using var titulo=new Font("Segoe UI",10,FontStyle.Bold);
        using var letra=new Font("Segoe UI",8);
        using var tinta=new SolidBrush(Color.FromArgb(20,47,70));
        g.DrawString("CPU por ejecución (ms)",titulo,tinta,12,8);
        float legendX=215;
        for(int j=0;j<3;j++) {
            using var b=new SolidBrush(Colores[j]);
            g.FillRectangle(b,legendX,13,11,9);
            g.DrawString(BancoPruebas.Ordenes[j],letra,tinta,legendX+15,9);
            legendX+=84;
        }
        if(Datos.Length==0) {
            g.DrawString("Ejecuta una prueba para ver la gráfica.",Font,tinta,14,44); return;
        }
        float izquierda=132, derecha=Math.Max(izquierda+50,Width-24), arriba=34, abajo=Height-24;
        if(abajo<=arriba) return;
        double max=Math.Max(1,Datos.Max(r=>r.CpuMs)), escala=Math.Log10(1+max);
        using var rejilla=new Pen(Color.FromArgb(219,229,234));
        foreach(double v in new double[]{0,1,10,100,1000,10000,100000}) {
            if(v>max) continue;
            float x=izquierda+(derecha-izquierda)*(float)(Math.Log10(1+v)/escala);
            g.DrawLine(rejilla,x,arriba,x,abajo);
            g.DrawString(v.ToString("0"),letra,tinta,x-8,abajo+2);
        }
        var metodos=BancoPruebas.Metodos.Where(m=>Datos.Any(r=>r.Metodo==m)).ToArray();
        float alto=(abajo-arriba)/metodos.Length, barra=Math.Max(1,Math.Min(9,(alto-3)/3));
        for(int i=0;i<metodos.Length;i++) {
            float y=arriba+i*alto+2;
            g.DrawString(metodos[i],letra,tinta,5,y+Math.Max(0,(alto-15)/2));
            for(int j=0;j<3;j++) {
                var r=Datos.FirstOrDefault(d=>d.Metodo==metodos[i] && d.Orden==BancoPruebas.Ordenes[j]);
                if(r==null) continue;
                float w=(derecha-izquierda)*(float)(Math.Log10(1+r.CpuMs)/escala);
                using var b=new SolidBrush(Colores[j]);
                g.FillRectangle(b,izquierda,y+j*barra,Math.Max(1,w),Math.Max(1,barra-1));
            }
        }
    }
}

public sealed class BarrasDatos : Panel {
    public string Titulo { get; set; }="";
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int[] Valores { get; set; }=Array.Empty<int>();
    public BarrasDatos() { DoubleBuffered=true; BackColor=Color.White; Margin=new Padding(4); }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        using var tinta=new SolidBrush(Color.FromArgb(20,47,70));
        using var barras=new SolidBrush(Color.FromArgb(0,127,134));
        using var f=new Font("Segoe UI",10,FontStyle.Bold);
        g.DrawString(Titulo,f,tinta,12,8);
        if(Valores.Length==0) {
            g.DrawString("Pendiente",Font,tinta,12,36); return;
        }
        float baseY=Height-26, alto=Math.Max(1,baseY-43), paso=(Width-28f)/Valores.Length;
        int max=Math.Max(1,Valores.Max());
        for(int i=0;i<Valores.Length;i++) {
            float h=alto*Valores[i]/max, x=14+i*paso;
            g.FillRectangle(barras,x,baseY-h,Math.Max(1,paso-5),h);
            string valor=Valores[i].ToString();
            var medida=g.MeasureString(valor,Font);
            g.DrawString(valor,Font,tinta,x+(paso-5-medida.Width)/2,baseY+2);
        }
    }
}

