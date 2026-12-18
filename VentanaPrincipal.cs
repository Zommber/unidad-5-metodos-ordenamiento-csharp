using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public sealed class VentanaPrincipal : Form {
    static readonly Color Oscuro=Color.FromArgb(20,47,70);
    static readonly Color Verde=Color.FromArgb(0,127,134);
    static readonly Color Fondo=Color.FromArgb(242,246,248);
    readonly ComboBox tamano=Lista(), orden=Lista(), metodo=Lista(), tamGrafica=Lista(), metodoDemo=Lista();
    readonly Button ejecutar=Boton("Ejecutar pruebas"), cancelar=Boton("Cancelar"), exportar=Boton("Exportar CSV"), importar=Boton("Abrir CSV");
    readonly Button generar=Boton("Generar datos"), ordenar=Boton("Ordenar");
    readonly DataGridView tabla=new();
    readonly GraficaCpu grafica=new();
    readonly BarrasDatos antes=new(), despues=new();
    readonly Label estado=new();
    readonly ProgressBar progreso=new();
    readonly TabControl pestañas=new() { Dock=DockStyle.Fill, Padding=new Point(15,6), Margin=new Padding(10) };
    readonly List<Resultado> resultados=new();
    CancellationTokenSource cancelacion;
    int[] muestra=Array.Empty<int>();
    bool cerrarAlTerminar;

    static ComboBox Lista() => new() { DropDownStyle=ComboBoxStyle.DropDownList, Width=165, Margin=new Padding(5,3,15,3) };
    static Button Boton(string texto) => new() { Text=texto, AutoSize=true, Height=36, Padding=new Padding(9,0,9,0), Margin=new Padding(4,3,8,3), FlatStyle=FlatStyle.Flat };
    static Label Etiqueta(string texto) => new() { Text=texto, AutoSize=true, ForeColor=Oscuro, Margin=new Padding(4,10,3,0) };
    static void Opciones(ComboBox c, params string[] items) { c.Items.AddRange(items); c.SelectedIndex=0; }
    public VentanaPrincipal() {
        Text="Unidad 5 · Banco de ordenamiento";
        StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(1120,780); MinimumSize=new Size(960,680);
        BackColor=Fondo; Font=new Font("Segoe UI",10);
        var raiz=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=3, Padding=Padding.Empty };
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute,83));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
        var cabecera=new Panel { Dock=DockStyle.Fill, BackColor=Oscuro, Padding=new Padding(20,8,10,8) };
        cabecera.Controls.Add(new Label { Text="Banco de ordenamiento", ForeColor=Color.White, Font=new Font("Segoe UI",22,FontStyle.Bold), Location=new Point(20,4), Height=43, Width=750 });
        cabecera.Controls.Add(new Label { Text="Unidad 5   ·   Métodos internos y externos", ForeColor=Color.LightCyan, Location=new Point(22,50), Height=23, Width=650 });
        raiz.Controls.Add(cabecera,0,0);
        raiz.Controls.Add(pestañas,0,1);
        var pruebas=new TabPage("Banco de pruebas") { BackColor=Fondo, Padding=new Padding(10) };
        var demo=new TabPage("Demostración") { BackColor=Fondo, Padding=new Padding(12) };
        pestañas.TabPages.Add(pruebas); pestañas.TabPages.Add(demo);
        Opciones(tamano,"Todos","10 000","50 000","100 000");
        Opciones(orden,new[]{"Todos"}.Concat(BancoPruebas.Ordenes).ToArray());
        Opciones(metodo,new[]{"Todos"}.Concat(BancoPruebas.Metodos).ToArray());
        metodo.Width=145;
        var controles=new FlowLayoutPanel { Dock=DockStyle.Fill, WrapContents=true, AutoScroll=true };
        controles.Controls.AddRange(new Control[]{Etiqueta("Tamaño"),tamano,Etiqueta("Orden"),orden,Etiqueta("Método"),metodo});
        var acciones=new FlowLayoutPanel { Dock=DockStyle.Fill, WrapContents=false };
        ejecutar.BackColor=Verde; ejecutar.ForeColor=Color.White;
        cancelar.Enabled=false; exportar.Enabled=false;
        acciones.Controls.AddRange(new Control[]{ejecutar,cancelar,importar,exportar});
        var panelPruebas=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=4 };
        panelPruebas.RowStyles.Add(new RowStyle(SizeType.Absolute,46));
        panelPruebas.RowStyles.Add(new RowStyle(SizeType.Absolute,43));
        panelPruebas.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
        panelPruebas.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        panelPruebas.Controls.Add(controles,0,0); panelPruebas.Controls.Add(acciones,0,1);
        var filtro=new FlowLayoutPanel { Dock=DockStyle.Fill };
        filtro.Controls.Add(Etiqueta("Gráfica por tamaño"));
        tamGrafica.Width=120; Opciones(tamGrafica,"10 000","50 000","100 000");
        tamGrafica.Margin=new Padding(4,1,4,0); filtro.Controls.Add(tamGrafica);
        panelPruebas.Controls.Add(filtro,0,2);
        ConfigurarTabla();
        var division=new SplitContainer { Dock=DockStyle.Fill, Orientation=Orientation.Horizontal, SplitterWidth=6 };
        division.Panel1.Controls.Add(tabla); division.Panel2.Controls.Add(grafica);
        panelPruebas.Controls.Add(division,0,3); pruebas.Controls.Add(panelPruebas);
        Shown+=(s,e)=> { if(division.Height>300) division.SplitterDistance=Math.Min(215,division.Height/2); };
        var panelDemo=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=3 };
        panelDemo.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
        panelDemo.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
        panelDemo.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var controlesDemo=new FlowLayoutPanel { Dock=DockStyle.Fill, WrapContents=false };
        Opciones(metodoDemo,BancoPruebas.Metodos); metodoDemo.Width=175;
        controlesDemo.Controls.AddRange(new Control[]{Etiqueta("Método"),metodoDemo,generar,ordenar});
        panelDemo.Controls.Add(controlesDemo,0,0);
        panelDemo.Controls.Add(new Label { Text="Observa la secuencia antes y después de aplicar el método seleccionado.", Dock=DockStyle.Fill, ForeColor=Oscuro, TextAlign=ContentAlignment.MiddleLeft },0,1);
        var visual=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=2 };
        visual.RowStyles.Add(new RowStyle(SizeType.Percent,50)); visual.RowStyles.Add(new RowStyle(SizeType.Percent,50));
        antes.Titulo="Datos de entrada"; despues.Titulo="Resultado ordenado";
        antes.Dock=DockStyle.Fill; despues.Dock=DockStyle.Fill;
        visual.Controls.Add(antes,0,0); visual.Controls.Add(despues,0,1);
        panelDemo.Controls.Add(visual,0,2); demo.Controls.Add(panelDemo);
        var pie=new Panel { Dock=DockStyle.Fill, Padding=new Padding(12,5,12,5) };
        estado.Text="Listo para ejecutar"; estado.ForeColor=Oscuro; estado.Dock=DockStyle.Fill;
        estado.TextAlign=ContentAlignment.MiddleLeft;
        progreso.Dock=DockStyle.Right; progreso.Width=210; pie.Controls.Add(estado); pie.Controls.Add(progreso);
        raiz.Controls.Add(pie,0,2); Controls.Add(raiz);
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
