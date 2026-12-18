using System;
using System.IO;
using System.Windows.Forms;

internal static class Programa {
    [STAThread]
    static int Main(string[] args) {
        ApplicationConfiguration.Initialize();
        if(args.Length==3 && args[0]=="--captura") {
            using var ventana=new VentanaPrincipal();
            ventana.CargarArchivo(args[1]);
            using var temporizador=new System.Windows.Forms.Timer { Interval=1200 };
            int paso=0;
            temporizador.Tick+=(s,e)=> {
                if(paso==0) {
                    Capturar(ventana,Path.Combine(args[2],"banco.png"));
                    ventana.PrepararDemostracion(); paso++;
                } else {
                    temporizador.Stop();
                    Capturar(ventana,Path.Combine(args[2],"demostracion.png"));
                    ventana.Close();
                }
            };
            ventana.Shown+=(s,e)=>temporizador.Start();
            Application.Run(ventana);
            return 0;
        }
        if (args.Length==2 && args[0]=="--verificar") {
            try {
                using var ventana=new VentanaPrincipal();
                var resultados=BancoPruebas.Ejecutar(new[]{80},new[]{0,1,2},
                    new[]{0,1,2,3,4,5,6},null,System.Threading.CancellationToken.None,0,1);
                foreach(int i in new[]{0,1,2,3,4,5,6}) {
                    int[] a=BancoPruebas.Ordenar(i,new[]{8,-3,8,0,1});
                    if (!System.Linq.Enumerable.SequenceEqual(a,new[]{-3,0,1,8,8}))
                        throw new Exception("Demostración incorrecta.");
                }
                if(resultados.Count!=21) throw new Exception("Cantidad de resultados incorrecta.");
                BancoPruebas.Exportar(args[1],resultados);
                return 0;
            } catch(Exception ex) {
                File.WriteAllText(args[1]+".error",ex.ToString());
                return 1;
            }
        }
        Application.Run(new VentanaPrincipal());
        return 0;
    }
    static void Capturar(Form ventana,string ruta) {
        ventana.Activate(); ventana.Refresh(); Application.DoEvents();
        using var imagen=new System.Drawing.Bitmap(ventana.Width,ventana.Height);
        using(var g=System.Drawing.Graphics.FromImage(imagen))
            g.CopyFromScreen(ventana.Bounds.Location,System.Drawing.Point.Empty,imagen.Size);
        imagen.Save(ruta,System.Drawing.Imaging.ImageFormat.Png);
    }
}
