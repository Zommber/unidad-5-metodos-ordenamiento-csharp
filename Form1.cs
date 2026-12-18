using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public partial class Form1 : Form {
    static readonly Color Oscuro=Color.FromArgb(20,47,70);
    readonly List<Resultado> resultados=new();
    CancellationTokenSource cancelacion;
    int[] muestra=Array.Empty<int>();
    bool cerrarAlTerminar;

    static void Opciones(ComboBox c, params string[] items) { c.Items.AddRange(items); c.SelectedIndex=0; }

    public Form1() {
        InitializeComponent();
        Opciones(tamano,"Todos","10 000","50 000","100 000");
        Opciones(orden,new[]{"Todos"}.Concat(BancoPruebas.Ordenes).ToArray());
        Opciones(metodo,new[]{"Todos"}.Concat(BancoPruebas.Metodos).ToArray());
        Opciones(tamGrafica,"10 000","50 000","100 000");
        Opciones(metodoDemo,BancoPruebas.Metodos);
        ConfigurarTabla();
        ejecutar.Click+=Ejecutar;
        cancelar.Click+=(s,e)=> { cancelacion?.Cancel(); estado.Text="Cancelando al terminar la ejecución actual…"; };
        exportar.Click+=Exportar;
        importar.Click+=(s,e)=> {
            using var d=new OpenFileDialog { Filter="Archivo CSV (*.csv)|*.csv" };
            if(d.ShowDialog(this)==DialogResult.OK) {
                try { CargarArchivo(d.FileName); }
                catch(Exception ex) { MessageBox.Show(this,ex.Message,"Error al abrir"); }
            }
        };
        tamGrafica.SelectedIndexChanged+=(s,e)=>ActualizarGrafica();
        generar.Click+=(s,e)=>NuevaMuestra();
        ordenar.Click+=OrdenarMuestra;

        Shown+=(s,e)=> { if(division.Height>300) division.SplitterDistance=Math.Min(215,division.Height/2); };
        NuevaMuestra();
        FormClosing+=(s,e)=> {
            if(cancelacion!=null) { e.Cancel=true; cerrarAlTerminar=true; cancelacion.Cancel(); }
        };
    }
    void ConfigurarTabla() {
        tabla.Dock=DockStyle.Fill; tabla.ReadOnly=true; tabla.AllowUserToAddRows=false;
        tabla.AllowUserToDeleteRows=false; tabla.AutoGenerateColumns=false;
        tabla.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        tabla.RowHeadersVisible=false; tabla.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        tabla.BackgroundColor=Color.White; tabla.BorderStyle=BorderStyle.None;
        foreach(var par in new[]{("Metodo","Método"),("Tamano","Registros"),("Orden","Orden"),("Repeticiones","Repeticiones"),("CpuMs","CPU (ms)"),("TiempoMs","Tiempo (ms)")}) {
            var c=new DataGridViewTextBoxColumn { Name=par.Item1, HeaderText=par.Item2, DataPropertyName=par.Item1, SortMode=DataGridViewColumnSortMode.NotSortable };
            if(par.Item1.EndsWith("Ms")) c.DefaultCellStyle.Format="F3";
            tabla.Columns.Add(c);
        }
    }
    void CambiarEstado(bool activo) {
        ejecutar.Enabled=!activo; cancelar.Enabled=activo; importar.Enabled=!activo; exportar.Enabled=!activo && resultados.Count>0;
        tamano.Enabled=orden.Enabled=metodo.Enabled=!activo;
    }
    static int[] Seleccion(ComboBox c,int cantidad) => c.SelectedIndex==0?Enumerable.Range(0,cantidad).ToArray():new[]{c.SelectedIndex-1};
    async void Ejecutar(object sender,EventArgs e) {
        if(cancelacion!=null) return;
        resultados.Clear(); tabla.DataSource=null; grafica.Datos=Array.Empty<Resultado>(); grafica.Invalidate();
        int[] tamanos=Seleccion(tamano,3).Select(i=>new[]{10000,50000,100000}[i]).ToArray();
        int[] ordenes=Seleccion(orden,3), metodos=Seleccion(metodo,7);
        progreso.Maximum=tamanos.Length*ordenes.Length*metodos.Length; progreso.Value=0;
        cancelacion=new CancellationTokenSource(); var token=cancelacion.Token;
        CambiarEstado(true);
        var aviso=new Progress<Avance>(a=> {
            if(cancelacion==null || cancelacion.Token!=token) return;
            progreso.Value=Math.Min(progreso.Maximum,a.Completados);
            if(!token.IsCancellationRequested) estado.Text=a.Estado;
            if(a.Resultado!=null) { resultados.Add(a.Resultado); ActualizarTabla(); }
        });
        try {
            var final=await Task.Run(()=>BancoPruebas.Ejecutar(tamanos,ordenes,metodos,aviso,token));
            resultados.Clear(); resultados.AddRange(final); ActualizarTabla();
            estado.Text=$"Pruebas completadas · {resultados.Count} resultados";
        } catch(OperationCanceledException) {
            estado.Text="Pruebas canceladas. Se conservan los resultados completados.";
        } catch(Exception ex) {
            estado.Text="No se pudo completar la prueba.";
            MessageBox.Show(this,ex.Message,"Error",MessageBoxButtons.OK,MessageBoxIcon.Error);
        } finally {
            cancelacion.Dispose(); cancelacion=null; CambiarEstado(false);
            if(cerrarAlTerminar) Close();
        }
    }
    void ActualizarTabla() {
        tabla.DataSource=null; tabla.DataSource=resultados.ToList();
        if(resultados.Count>0 && !resultados.Any(r=>r.Tamano==new[]{10000,50000,100000}[tamGrafica.SelectedIndex])) {
            int i=Array.IndexOf(new[]{10000,50000,100000},resultados[0].Tamano);
            if(i>=0) tamGrafica.SelectedIndex=i;
        }
        ActualizarGrafica();
    }
    void ActualizarGrafica() {
        int n=new[]{10000,50000,100000}[Math.Max(0,tamGrafica.SelectedIndex)];
        grafica.Datos=resultados.Where(r=>r.Tamano==n).ToArray(); grafica.Invalidate();
    }
    public void CargarArchivo(string ruta) {
        var cargados=BancoPruebas.Importar(ruta);
        resultados.Clear(); resultados.AddRange(cargados); ActualizarTabla(); CambiarEstado(false);
        estado.Text=$"Resultados importados · {resultados.Count} filas";
    }
    public void PrepararDemostracion() {
        pestañas.SelectedIndex=1;
        despues.Valores=BancoPruebas.Ordenar(metodoDemo.SelectedIndex,muestra);
        despues.Invalidate();
    }
    void Exportar(object sender,EventArgs e) {
        using var d=new SaveFileDialog { Filter="Archivo CSV (*.csv)|*.csv", FileName="mediciones.csv", OverwritePrompt=true };
        if(d.ShowDialog(this)!=DialogResult.OK) return;
        try { BancoPruebas.Exportar(d.FileName,resultados); estado.Text="CSV guardado"; }
        catch(Exception ex) { MessageBox.Show(this,ex.Message,"Error al guardar"); }
    }
    void NuevaMuestra() {
        var r=new Random(); muestra=Enumerable.Range(0,20).Select(_=>r.Next(10,100)).ToArray();
        antes.Valores=muestra; despues.Valores=Array.Empty<int>();
        antes.Invalidate(); despues.Invalidate();
    }
    async void OrdenarMuestra(object sender,EventArgs e) {
        int m=metodoDemo.SelectedIndex; int[] copia=(int[])muestra.Clone();
        ordenar.Enabled=generar.Enabled=metodoDemo.Enabled=false;
        try { despues.Valores=await Task.Run(()=>BancoPruebas.Ordenar(m,copia)); despues.Invalidate(); }
        catch(Exception ex) { MessageBox.Show(this,ex.Message,"Error"); }
        finally { ordenar.Enabled=generar.Enabled=metodoDemo.Enabled=true; }
    }
}

