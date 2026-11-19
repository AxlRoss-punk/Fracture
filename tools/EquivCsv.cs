using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

// Lector del comparador, sin dependencias de Unity. No conserva frames ni poses de Centinela.
// Valida cada fila ANTES de descartarla; los criterios siguen en Compare-Equiv.ps1.
namespace Fracture.EquivTool
{
    public sealed class Row
    {
        public string schema, run, scenario, peer, role, scene, seq, epoch, t, tick, dt,
            type, @event, actor, target, value, x, y, z, detail;
        public Row(string[] c)
        {
            schema=c[0]; run=c[1]; scenario=c[2]; peer=c[3]; role=c[4]; scene=c[5];
            seq=c[6]; epoch=c[7]; t=c[8]; tick=c[9]; dt=c[10]; type=c[11]; @event=c[12];
            actor=c[13]; target=c[14]; value=c[15]; x=c[16]; y=c[17]; z=c[18]; detail=c[19];
        }
    }
    public sealed class FrameStats
    {
        public int Count, Focused;
        public double First, Last, Sum, Maximum, P95;
    }
    public sealed class Data
    {
        public string Validation="", Role;
        public Row First, Last;
        public readonly List<Row> Events=new List<Row>();
        public Row[] Evidence;
        public readonly Dictionary<string,List<Row>> Poses=new Dictionary<string,List<Row>>(StringComparer.OrdinalIgnoreCase);
        public readonly FrameStats Frames=new FrameStats();
    }
    public static class Csv
    {
        static readonly CultureInfo Culture=CultureInfo.InvariantCulture;
        static readonly string[] Columns="schema,run,scenario,peer,role,scene,seq,epoch,t,tick,dt,type,event,actor,target,value,x,y,z,detail".Split(',');
        static readonly Regex Run=new Regex(@"^[\p{L}\p{Nd}_-]{1,80}$",RegexOptions.Compiled);
        static readonly Regex Boolean=new Regex(@"^(initial_)?(objective|victory|neutralized|downed|gravity)$",RegexOptions.Compiled|RegexOptions.IgnoreCase);
        static readonly Regex Input=new Regex(@";fire=[01];jump=[01];E=[01];R=[01](;button_fire=[01];ability_sequence=[0-9]+)?$",RegexOptions.Compiled|RegexOptions.IgnoreCase);
        static readonly Regex Duration=new Regex(@"duration=([0-9.Ee+-]+)",RegexOptions.Compiled|RegexOptions.IgnoreCase);
        static readonly Regex Focus=new Regex(@"(^|;)focus=1(;|$)",RegexOptions.Compiled|RegexOptions.IgnoreCase);
        static readonly Dictionary<string,double> Durations=new Dictionary<string,double> {
            {"T1",51},{"T2",59},{"T3",73.5},{"T4",43},{"T5",36},{"T6",19.3},
            {"T10",45.2},{"T12a",60},{"T12b",60},{"T12c",60},{"Quieto",120}};
        static bool Eq(string a,string b) { return string.Equals(a,b,StringComparison.OrdinalIgnoreCase); }
        static bool In(string s,params string[] choices) { foreach(string c in choices) if(Eq(s,c)) return true; return false; }
        static double Number(string s)
        {
            double n;
            if(!double.TryParse(s,NumberStyles.Float,Culture,out n) || double.IsNaN(n) || double.IsInfinity(n))
                throw new FormatException("Numero invalido: "+s);
            return n;
        }
        // CSV entrecomillado, comillas escapadas, coma y saltos de línea dentro de una celda.
        // Se reutiliza el vector de columnas y se crea Row solo para evidencia que se compara.
        static string[] Record(StreamReader reader)
        {
            var fields=new List<string>(20); var cell=new StringBuilder();
            bool quoted=false, start=true, any=false;
            for(;;)
            {
                int code=reader.Read();
                if(code<0)
                {
                    if(quoted) throw new FormatException("CSV: comillas sin cierre");
                    if(!any) return null;
                    fields.Add(cell.ToString()); return fields.ToArray();
                }
                char ch=(char)code;
                if(quoted)
                {
                    if(ch=='"')
                    {
                        if(reader.Peek()=='"') { cell.Append('"'); reader.Read(); }
                        else quoted=false;
                    }
                    else cell.Append(ch);
                }
                else if(ch=='\r' || ch=='\n')
                {
                    if(ch=='\r' && reader.Peek()=='\n') reader.Read();
                    if(!any) continue; // Import-Csv ignora líneas vacías entre registros.
                    fields.Add(cell.ToString()); return fields.ToArray();
                }
                else if(ch==',' ) { fields.Add(cell.ToString()); cell.Length=0; start=true; }
                else if(ch=='"' && start) { quoted=true; start=false; }
                else { cell.Append(ch); start=false; }
                any=true;
            }
        }
        public static Data Read(string path,string role)
        {
            var d=new Data {Role=role};
            if(string.IsNullOrEmpty(path) || !File.Exists(path)) { d.Validation="CSV ausente/vacio"; return d; }
            try { ReadAll(path,d); }
            catch(Exception e) { d.Validation=e is FormatException ? e.Message : "CSV ilegible: "+e.Message; }
            return d;
        }
        static void ReadAll(string path,Data d)
        {
            using(var reader=new StreamReader(path,Encoding.UTF8,true,65536))
            {
                var header=Record(reader);
                if(header==null) { d.Validation="CSV ausente/vacio"; return; }
                var headers=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(string column in header)
                    if(!headers.Add(column)) { d.Validation="CSV ilegible: columna duplicada "+column; return; }
                int[] order=new int[Columns.Length];
                for(int i=0;i<order.Length;++i)
                {
                    order[i]=Array.FindIndex(header,h=>Eq(h,Columns[i]));
                    if(order[i]<0) { d.Validation="Falta columna "+Columns[i]; return; }
                }
                var counts=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
                var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var catalog=new Dictionary<string,Row>(StringComparer.OrdinalIgnoreCase);
                var frames=new List<double>();
                string abort=null; Row start=null;
                double sequence=0,time=-1,epoch=-1;
                string[] raw,c=new string[Columns.Length];
                while((raw=Record(reader))!=null)
                {
                    for(int i=0;i<c.Length;++i) c[i]=order[i]<raw.Length ? raw[order[i]] : "";
                    string name=c[12];
                    if(d.First==null) d.First=new Row(c);
                    if(c[0]!="1" || c[4]!=d.Role || c[5]!="N1_Experimento" || c[1]!=d.First.run || c[2]!=d.First.scenario || c[3]!=d.First.peer ||
                        !Durations.ContainsKey(c[2]) || !Durations.ContainsKey(c[3])) { d.Validation="Cabecera/rol/escena/guion incoherente"; return; }
                    if(!Run.IsMatch(c[1])) { d.Validation="Identificador de corrida invalido"; return; }
                    double q=Number(c[6]),t=Number(c[8]),e=Number(c[7]),tick=Number(c[9]),dt=Number(c[10]);
                    Number(c[16]); Number(c[17]); Number(c[18]);
                    if(In(name,"capsule_height","capsule_radius") && Number(c[15])<=0) { d.Validation="Capsula invalida"; return; }
                    if(Boolean.IsMatch(name) && !In(c[15],"0","1")) { d.Validation="Estado booleano invalido"; return; }
                    if(Eq(name,"ability_used") && !In(c[15],"Push","Gravity")) { d.Validation="Habilidad desconocida"; return; }
                    if(Eq(name,"ability_result") && !In(c[15],"Invalid","Accepted","NoTarget","Blocked","OutOfRange","MissingCapability","Cooldown","DuplicateOrObsolete","ExcessiveMass","Downed","UnavailableBody")) { d.Validation="Resultado desconocido"; return; }
                    if(Eq(name,"neutralized_cause") && !In(c[15],"Impact","Fall")) { d.Validation="Causa de neutralizacion desconocida"; return; }
                    if(Eq(name,"downed_cause") && !In(c[15],"Sentinel","Fall")) { d.Validation="Causa de derribo desconocida"; return; }
                    if(q!=sequence+1 || t<time-1e-6 || t<0 || e<epoch || e!=Math.Floor(e) || tick<0 || tick!=Math.Floor(tick) || dt<=0) { d.Validation="Secuencia/reloj/dt invalido o duplicado"; return; }
                    if(c[11]!="frame" && c[11]!="event" && c[11]!="pose") { d.Validation="Tipo CSV desconocido"; return; }
                    if(Eq(c[11],"frame"))
                    {
                        double fps=Number(c[15]);
                        if(fps<=0 || Math.Abs(fps*dt-1)>1e-5) { d.Validation="FPS/dt incoherente"; return; }
                        if(frames.Count==0) d.Frames.First=t;
                        d.Frames.Last=t; frames.Add(dt);
                        if(Focus.IsMatch(c[19])) ++d.Frames.Focused;
                    }
                    int count; counts.TryGetValue(name,out count); counts[name]=count+1;
                    if(In(name,"input_consumed","input_submitted"))
                    {
                        if(!seen.Add(e.ToString(Culture)+"/"+tick.ToString(Culture)+"/"+name+"/"+c[13])) { d.Validation="Entrada duplicada por tick/actor"; return; }
                        if(!In(c[15],"Push","Gravity") || !Input.IsMatch(c[19])) { d.Validation="Entrada incompleta"; return; }
                    }
                    // Filtrado temprano: ninguna conversión a objetos PowerShell por frame/pose descartada.
                    bool keepEvent=Eq(c[11],"event") || !In(name,"frame","body_pose","player_pose","sentinel_pose");
                    bool keepPose=In(name,"body_pose","player_pose");
                    Row row=keepEvent || keepPose || Eq(name,"run_end") ? new Row(c) : null;
                    if(keepEvent) d.Events.Add(row);
                    if(keepPose)
                    {
                        string key=name+"/"+c[14]+"/"+c[13]; List<Row> poses;
                        if(!d.Poses.TryGetValue(key,out poses)) d.Poses[key]=poses=new List<Row>();
                        poses.Add(row);
                        if(Eq(name,"body_pose") && Eq(c[7],"0")) catalog[c[14]]=row;
                    }
                    if(Eq(name,"run_start")) start=row;
                    if(Eq(name,"abort") && abort==null) abort=c[19];
                    d.Last=row; // Solo se usa si la última fila es run_end, validado abajo.
                    sequence=q; time=t; epoch=e;
                }
                if(d.First==null) { d.Validation="CSV ausente/vacio"; return; }
                Func<string,int> n=s=>counts.ContainsKey(s) ? counts[s] : 0;
                if(n("relay_incomplete")>0) { d.Validation="Rele causal incompleto"; return; }
                if(n("abort")>0) { d.Validation="Corrida abortada: "+abort; return; }
                if(n("run_start")!=1 || n("run_end")!=1 || d.Last==null || !Eq(d.Last.@event,"run_end")) { d.Validation="Corrida incompleta: falta cierre unico run_start/run_end"; return; }
                if(d.Last.value!="1") { d.Validation="Fin no confirmado"; return; }
                if(frames.Count<2 || n("input_submitted")<2) { d.Validation="Sin frames o entrada efectiva"; return; }
                if(d.Role!="Cliente" && n("input_consumed")<2) { d.Validation="Sin entrada consumida por autoridad"; return; }
                Match duration=Duration.Match(start.detail);
                if(!duration.Success) { d.Validation="Sin duracion declarada"; return; }
                double seconds=Number(duration.Groups[1].Value);
                double expected=d.First.scenario=="Quieto" ? Durations[d.First.peer]+1 : Durations[d.First.scenario];
                if(Math.Abs(seconds-expected)>.0001) { d.Validation="Duracion no corresponde al catalogo"; return; }
                if(Number(d.Last.t)<seconds-.1) { d.Validation="Fin prematuro"; return; }
                var evidence=new List<Row>(d.Events); evidence.AddRange(catalog.Values); d.Evidence=evidence.ToArray();
                frames.Sort(); d.Frames.Count=frames.Count;
                // Mismo orden de suma que Sort-Object | Measure-Object -Sum del comparador original.
                foreach(double dt in frames) d.Frames.Sum+=dt;
                d.Frames.Maximum=frames[frames.Count-1]; d.Frames.P95=frames[(int)Math.Ceiling(.95*frames.Count)-1];
            }
        }
    }
}
