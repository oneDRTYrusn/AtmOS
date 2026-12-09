/* ==================================================================
   AtmOS  v0.12.0  by oneDRTYrusn
   Airlocks, tank refill and purge, door auto-close, rooms with breach
   sealing, and live screens.
   Guide:  https://steamcommunity.com/sharedfiles/filedetails/?id=3839240337
   Source: https://github.com/oneDRTYrusn/atmos
   ==================================================================
 Settings: this block's Custom Data (fills in on first run).
 Tag blocks in their Custom Data, one line each. Options go in one
 pair of parentheses after the name, commas between: (refill, solid)
   Airlock: <name>          chamber vents, tanks, screens, lights
   Airlock Int: / Ext: <name>   doors, side lights, sensors
   Airlock Intake: <name>   refill vent     Airlock Bridge: <name> feed vent
   Airlock Valve: <name>    connector pair to the main loop, for refills
   Room: <name>  (doors, vents, alarm lights, sounds, and room signs)
   Zone: <name> (room vents)   Door: <door name> | <label>  (door card, on a screen)
   AtmOS: ignore / overview (oxygen, airlocks, bridges, valves, rooms,
   zones, security; | starts a new column, up to 3) / (close N)
 Options: #N chase step, @N screen, purge, refill, service, solid,
   simple, full, manual, auto, close N, noclose, nolockdown,
   min N (intake lines), nopurge, norefill, home int|ext, beam
 Commands (run with argument): <airlock> int | ext | toggle | purge |
   purge to N | refill | refill to N | override | force int | force ext |
   maint on | maint off | test tanks | test lights;
   room/zone <name> lock | unlock; all lock | unlock | purge; rescan;
   door <door name> open | close | toggle; perf;
   send <ship>: <command>  (to another ship's AtmOS; see [Network])
   Also: <airlock> purge once | purge solo | autopurge on|off;
   room/zone <name> maint on|off; all override | autopurge on|off
 Setup warnings end in a code, e.g. (T02): the guide explains each.
 Sensors are always optional. Everything works with buttons alone.
 Compacted build: same code as the readable source, without comments
 and indentation, with short names. Edit the readable source, not this.
================================================================== */
const string eE="AtmOS";
const string ge="0.12.0";
MyIni fE=new MyIni();
string kT=null,bW="",eU="";
bool f0;
Dictionary<string,string>jQ=new Dictionary<string,string>();
MyIni lK=new MyIni();
bool je(string iE)
{
bW="";eU="";f0=false;
fE.Clear();
MyIniParseResult hQ;
bool e0=fE.TryParse(Me.CustomData,out hQ);
if(!e0)
{
bW="CUSTOM DATA ERROR, line "+hQ.LineNo+": "+hQ.Error+"\nUsing defaults until it is fixed.";
fE.Clear();
}
MyIniParseResult dr;
lK.TryParse(iE,out dr);
string s="";
foreach(string cv in iE.Split('\n'))
{
string l=cv.Trim();
if(l.StartsWith("[")){s=l.Trim('[',']');continue;}
int e=l.IndexOf('=');
string k=l.Substring(0,e),v=l.Substring(e+1);
jQ[s+"/"+k]=v;
if(!s.EndsWith("*")&&!fE.ContainsKey(s,k)){fE.Set(s,k,v);f0=true;}
}
return e0;
}
void jy(bool e0)
{
if(e0&&f0)Me.CustomData=fE.ToString();
if(eU!="")bW+=(bW==""?"":"\n")+"SETTINGS WARNINGS:"+eU;
I.jO++;
}
static int Ticks(float mz){return(int)Math.Round(mz*6f);}
string g6(string s,string k){return fE.Get(s,k).ToString("").Trim();}
string lZ(string s,string k){return jQ[nC(s)+"/"+k];}
string nC(string s){int c=s.IndexOf(':');return lK.ContainsSection(s)||c<0?s:s.Substring(0,c)+": *";}
void l8(string s,string k,string v){eU+="\n["+s+"] "+k+": can't read '"+v+"', using default";}
bool B(string s,string k)
{
MyIniValue v=fE.Get(s,k);
if(fE.ContainsKey(s,k)&&v.ToBoolean(true)!=v.ToBoolean(false))l8(s,k,g6(s,k));
return v.ToBoolean(lZ(s,k)=="true");
}
float F(string s,string k)
{
MyIniValue v=fE.Get(s,k);
if(fE.ContainsKey(s,k)&&v.ToSingle(0f)!=v.ToSingle(1f))l8(s,k,g6(s,k));
return v.ToSingle(lK.Get(nC(s),k).ToSingle(0f));
}
static bool mT(string cd,string aT)
{
foreach(string l in cd.Split('\n'))
{
int e=l.IndexOf('=');
if(e>0&&l.Substring(0,e).Trim().ToLower()==aT)return true;
}
return false;
}
float fA(string s,string k){return MathHelper.Clamp(F(s,k),0f,100f)/100f;}
static bool dO(string v,out Color ew)
{
ew=new Color(0,0,0);
string[]p=v.Split(',');
int r,g,b;
if(p.Length>=3&&int.TryParse(p[0].Trim(),out r)&&int.TryParse(p[1].Trim(),out g)&&int.TryParse(p[2].Trim(),out b))
{
ew=new Color(MathHelper.Clamp(r,0,255),MathHelper.Clamp(g,0,255),MathHelper.Clamp(b,0,255));
return true;
}
return false;
}
Color cV(string s,string k)
{
Color c;
eR(s,k,out c);
return c;
}
bool eR(string s,string k,out Color c)
{
string v=g6(s,k);
if(v==""){dO(lZ(s,k),out c);return false;}
if(dO(v,out c))return true;
l8(s,k,v);
return dO(lZ(s,k),out c);
}
float[]fL(string s,string k)
{
float[]r=kX(g6(s,k));
if(r==null){l8(s,k,g6(s,k));r=kX(lZ(s,k));}
return r;
}
static float[]kX(string v)
{
string[]p=v.Split(',');
float x,y;
if(p.Length>=2&&float.TryParse(p[0].Trim(),out x)&&float.TryParse(p[1].Trim(),out y)&&x>0f)
return new float[]{x,MathHelper.Clamp(y,0f,100f)};
return null;
}
string g9(string s,string k,params string[]gm)
{
string v=g6(s,k).ToLower();
foreach(string o in gm)if(o==v)return v;
eU+="\n["+s+"] "+k+": '"+v+"' isn't one of "+string.Join(", ",gm)+", using "+gm[0];
return gm[0];
}
static bool iN(string cv,out string tag,out string K,out e8 o)
{
string l=cv.Trim();
int c=l.IndexOf(':');
tag=K="";
o=null;
if(c<0)return false;
tag=l.Substring(0,c).Trim().ToLower();
K=l.Substring(c+1).Trim();
string os="";
int p=K.IndexOf('(');
if(p>=0)
{
int q=K.IndexOf(')',p);
os=K.Substring(p+1,(q>p?q:K.Length)-p-1);
K=K.Substring(0,p).Trim();
}
o=new e8(os);
return true;
}
static float iT(string o)
{
float f;
return float.TryParse(o.Substring(5).Trim().TrimEnd('s'),out f)?f:-1f;
}
class e8
{
public bool hn,hv,di,jK,gT,jf,fi,c6,g3,bx,gH,lq,bad;
public List<int>dD=new List<int>();
public List<string>lV=new List<string>();
public int n=-1;
public int dL=0;
public float eG=-1f,hq=-1f;
public e8(string s)
{
char ca=' ';
foreach(string raw in s.Split(','))
{
string o=raw.Trim().ToLower();
if(o=="manual")hn=true;
else if(o=="auto")hv=true;
else if(o=="purge")di=true;
else if(o=="nopurge")jK=true;
else if(o=="simple")gT=true;
else if(o=="full")jf=true;
else if(o=="service")c6=true;
else if(o=="solid")g3=true;
else if(o=="refill")bx=true;
else if(o=="norefill")gH=true;
else if(o=="beam")lq=true;
else if(o.StartsWith("min ")){float m;if(float.TryParse(o.Substring(4).TrimEnd('%'),out m))hq=MathHelper.Clamp(m,0f,100f)/100f;}
else if(o=="nolockdown")fi=true;
else if(o=="noclose")eG=0f;
else if(o=="home int")dL=1;
else if(o=="home ext")dL=2;
else if(o.StartsWith("close")&&iT(o)>0f)eG=iT(o);
else if(o.Length>0&&(o[0]=='@'||o[0]=='#'||char.IsDigit(o[0])))
{
foreach(string t in o.Split(' '))
{
if(t=="")continue;
string d=t;
if(t[0]=='@'||t[0]=='#'){ca=t[0];d=t.Substring(1);}
int v;
if(ca==' '||!int.TryParse(d,out v)||v<0){bad=true;continue;}
if(ca=='#')n=v;
else if(!dD.Contains(v))dD.Add(v);
}
}
else if(o!="")lV.Add(o);
}
}
}
const string lp=@"[Modules]
airlocks=true
door_autoclose=true
breach_sealing=true
screens=true
[System]
rescan_seconds=10
pb_screen=true
debug=false
[Airlocks]
auto_open=true
cycle_timeout=20
override_minutes=5
lock_delay=1
unlock_delay=1
[Doors]
manage=all
door_close=5
gate_close=0
hangar_close=0
airlock_close=10
[Refill]
enabled=true
start_below=35
stop_at=65
room_minimum=60
main_reserve=25
pause_while_cycling=true
[Purge]
mode=auto
start_above=85
stop_at=65
idle_seconds=120
purge_on_exit=true
[Sensors]
return_after=5
cooldown=3
[Rooms]
breach_reset=auto
[Light Colors]
locked=255, 102, 0
unlocked=255, 255, 255
pressurized=255, 255, 255
depressurized=255, 102, 0
cycling=255, 128, 0
space_open=255, 40, 30
fault=255, 40, 30
breach=255, 40, 30
service=255, 255, 255
purging=255, 210, 0
refilling=255, 210, 0
[Light Patterns]
sealing=0.5, 50
pumping=1.5, 50
sealing_chase=1, 25
pumping_chase=3, 25
purging=1, 50
refilling=2, 50
fault_pulse=1.5, 50
ready=3
ready_flash=0.4, 50
simple_below=5
[Screen Colors]
background=6, 10, 14
bar_empty=28, 38, 48
text=150, 165, 175
pressure_full=40, 220, 90
pressure_dropping=255, 210, 0
pressure_empty=255, 40, 30
text_on_bar=0, 0, 0
purge_auto=255, 80, 200
purge_manual=90, 150, 200
purge_off=
purge_border=255, 210, 0
refill_border=0, 200, 255
[Screens]
green_at=95
bold=0.025
tank_low_warning=15
fault_flash=true
show_cycle_time=true
open_label=detailed
[Network]
name=
limited_key=
normal_key=
admin_key=
send_key=";
void jg()
{
bool e0=je(lp);
string s="Modules";
I.bz=B(s,"airlocks");
I.eW=B(s,"door_autoclose");
I.c7=B(s,"breach_sealing");
I.ih=B(s,"screens");
s="System";
I.gr=Math.Max(6,Ticks(F(s,"rescan_seconds")));
I.iI=B(s,"pb_screen");
I.gn=B(s,"debug");
s="Airlocks";
I.jb=B(s,"auto_open");
I.em=Ticks(Math.Max(3f,F(s,"cycle_timeout")));
I.ic=Ticks(Math.Max(0f,F(s,"override_minutes"))*60f);
I.hY=Math.Max(I.kf,Ticks(F(s,"lock_delay")));
I.gx=Math.Max(3,Ticks(F(s,"unlock_delay")));
s="Doors";
I.hU=g9(s,"manage","all","tagged")=="all";
I.cR=F(s,"door_close");
I.hS=F(s,"gate_close");
I.gv=F(s,"hangar_close");
I.cJ=F(s,"airlock_close");
s="Refill";
I.fe=B(s,"enabled");
I.ei=fA(s,"start_below");
I.d5=fA(s,"stop_at");
I.gf=fA(s,"room_minimum");
I.bZ=fA(s,"main_reserve");
I.fI=B(s,"pause_while_cycling");
s="Purge";
string pm=g9(s,"mode","auto","manual","off");
I.bb=pm=="off"?0:pm=="manual"?1:2;
I.bq=fA(s,"start_above");
I.bG=fA(s,"stop_at");
I.bF=Ticks(F(s,"idle_seconds"));
I.g2=B(s,"purge_on_exit");
if(!(I.ei<I.d5&&I.d5<=I.bG&&I.bG<I.bq))
eU+="\n[Refill] / [Purge]: needs refill start_below < refill stop_at <= purge stop_at < purge start_above";
s="Network";
f7=g6(s,"name").ToLower();
hC=g6(s,"send_key");
gW=false;
for(int i=0;i<3;i++){gi[i]=g6(s,of[i]);gW|=gi[i]!="";}
gW&=f7!="";
if(gW&&kP==null)kP=IGC.RegisterBroadcastListener(eE);
s="Sensors";
I.go=Ticks(F(s,"return_after"));
I.fC=Ticks(F(s,"cooldown"));
s="Rooms";
I.hm=g9(s,"breach_reset","auto","command")=="auto";
s="Light Colors";
I.eC=cV(s,"locked");
I.hJ=cV(s,"unlocked");
I.fQ=cV(s,"pressurized");
I.jl=cV(s,"depressurized");
I.ko=cV(s,"cycling");
I.iW=cV(s,"space_open");
I.kI=cV(s,"fault");
I.hN=cV(s,"breach");
I.iK=cV(s,"service");
I.iS=cV(s,"purging");
I.hy=cV(s,"refilling");
s="Light Patterns";
I.jN=fL(s,"sealing");
I.j0=fL(s,"pumping");
I.h1=fL(s,"sealing_chase");
I.fK=fL(s,"pumping_chase");
I.kQ=fL(s,"purging");
I.jE=fL(s,"refilling");
I.a_=fL(s,"fault_pulse");
I.hg=Math.Max(0,(int)F(s,"ready"));
I.dU=fL(s,"ready_flash");
I.gt=F(s,"simple_below");
s="Screen Colors";
I.Bg=cV(s,"background");
I.l3=cV(s,"bar_empty");
I.lX=cV(s,"text");
I.g7=cV(s,"pressure_full");
I.e9=cV(s,"pressure_dropping");
I.jm=cV(s,"pressure_empty");
I.l_=cV(s,"text_on_bar");
I.hj[1]=eR(s,"purge_auto",out I.cT[1]);
I.hj[2]=eR(s,"purge_manual",out I.cT[2]);
I.hj[3]=eR(s,"purge_off",out I.cT[3]);
I.dJ=eR(s,"purge_border",out I.dj);
I.eS=eR(s,"refill_border",out I.ed);
s="Screens";
I.k9=fA(s,"green_at");
I.gA=F(s,"bold");
I.gh=fA(s,"tank_low_warning");
I.e7=B(s,"fault_flash");
I.jU=B(s,"show_cycle_time");
I.fZ=g9(s,"open_label","detailed","simple")=="detailed";
jy(e0);
}
public static class I
{
public static bool bz=true,eW=true,c7=true,ih=true;
public static bool jb=true;
public static float bZ,cC=-1f;
public static int em=120,ic=1800,gr=60,hY=6,gx=3;
public static Color eC,hJ,fQ,jl,ko,iW,kI,hN,iK,iS,hy;
public static float[]jN={0.5f,50f},j0={1.5f,50f},h1={1f,25f},fK={3f,25f},kQ={1f,50f},jE={2f,50f},a_={1.5f,50f},dU={0.4f,50f};
public static int hg=3;
public static float cJ=10f,hS=0f,gv=0f;
public static float gt=5f;
public static Color Bg,l3,lX,g7,e9,jm,l_,dj,ed;
public static Color[]cT=new Color[4];
public static bool[]hj=new bool[4];
public static bool dJ=true,eS=true;
public static float k9=0.95f,gA=0.025f,gh=0.15f;
public static bool e7=true,jU=true,iI=true,fZ=true;
public static bool fe=true,fI=true,g2=true;
public static float ei=0.35f,d5=0.65f,gf=0.6f,bq=0.85f,bG=0.65f;
public static int bb=2,bF=720;
public static int go=30,fC=18;
public static bool hU=true,gn=false;
public static float cR=5f;
public static bool hm=true;
public static int jO=0,Tick=0;
public const int f2=60;
public const int iV=3;
public const int fR=6;
public const int kf=6;
public const float lm=0.995f,kq=0.005f;
}
List<J>ad=new List<J>();
Dictionary<string,J>iq=new Dictionary<string,J>();
List<cf>bk=new List<cf>(),fk=new List<cf>();
List<bn>af=new List<bn>();
List<eo>aW=new List<eo>();
List<bS>bK=new List<bS>();
List<ft>hl=new List<ft>();
Dictionary<string,IMyDoor>cL=new Dictionary<string,IMyDoor>();
HashSet<string>gc=new HashSet<string>();
Dictionary<long,aa>bQ=new Dictionary<long,aa>();
List<aa>cS=new List<aa>();
Dictionary<string,ag>er=new Dictionary<string,ag>();
List<ag>ab=new List<ag>();
Dictionary<string,ce>eu=new Dictionary<string,ce>();
List<ce>ct=new List<ce>();
List<IMyGasTank>bc=new List<IMyGasTank>();
List<bX>fU=new List<bX>();
List<IMyGasTank>kr=new List<IMyGasTank>();
List<IMyGasGenerator>lI=new List<IMyGasGenerator>();
List<IMyTerminalBlock>d7=new List<IMyTerminalBlock>();
Dictionary<long,J>eK=new Dictionary<long,J>();
List<string>b7=new List<string>();
IMyBroadcastListener kP;
bool gW;
string f7="",hC="";
string[]gi=new string[3];
static readonly string[]of={"limited_key","normal_key","admin_key"};
List<string>hH=new List<string>();
long hR;
const int jJ=5;
long nK(){return DateTime.UtcNow.Ticks/10000000;}
static string lS(string aT,string ji,string aK,long nV)
{
string s=aT+"\t"+ji.ToLower()+"\t"+aK+"\t"+nV;
ulong h=14695981039346656037UL;
for(int r=0;r<3;r++)
foreach(char c in s){h ^=c;h*=1099511628211UL;h ^=h>>29;}
return h.ToString();
}
static int nU(string c)
{
string[]w=c.ToLower().Split(new char[]{' '},StringSplitOptions.RemoveEmptyEntries);
int n=w.Length;
if(n>1&&w[n-1]=="solo")n--;
if(n==0)return 9;
string l=w[n-1],v=n>1?w[n-2]:"";
if(" rescan perf send ".Contains(" "+w[0]+" ")||l=="override"||v=="force"&&(l=="int"||l=="ext")
||v=="test"&&(l=="tanks"||l=="lights"))return 9;
if(w[0]=="all")return 3;
return w[0]!="door"&&w[0]!="room"&&w[0]!="zone"&&(l=="int"||l=="ext")?1:2;
}
void mE()
{
if(kP==null)return;
long m9=nK();
if(m9-hR>jJ)hH.Clear();
for(int n=0;kP.HasPendingMessage;n++)
{
string[]m=(kP.AcceptMessage().Data as string??"").Split('\t');
long t;
if(n>=3||!gW||m.Length!=4||m[0].ToLower()!=f7||!long.TryParse(m[2],out t))continue;
int lv=0;
if(Math.Abs(m9-t)<=jJ&&!hH.Contains(m[3]))
for(int i=0;i<3;i++)if(gi[i]!=""&&lS(gi[i],f7,m[1],t)==m[3])lv=i+1;
if(lv>=nU(m[1])){hH.Add(m[3]);hR=m9;bU(m[1]);}
else aZ="Network: refused '"+m[1]+(lv==0?"' (wrong key, or an old message).":"' (that key can't do this).");
}
}
const string hz="@N is for screens, #N for lights (T04)",lT="block has no screen (S02)";
List<string>dk=new List<string>();
List<ag>cO=new List<ag>();
float cI=-1f;
List<ce>cN=new List<ce>();
int bm=0,f3=-100000;
IMyTerminalBlock iw;
double bJ=-1;
Dictionary<string,string[]>fN=new Dictionary<string,string[]>();
Dictionary<long,int>hX=new Dictionary<long,int>();
HashSet<string>gu=new HashSet<string>(),h7=new HashSet<string>(),hZ=new HashSet<string>();
int jX;
Dictionary<long,string[]>fd=new Dictionary<long,string[]>();
StringBuilder aG=new StringBuilder();
int i2=-100000,lu=0,jn=0;
bool cY=true,el=true;
string aZ="";
static readonly HashSet<string>lC=new HashSet<string>{"int","ext","toggle","force","override","purge","once","autopurge","on","off","lock","unlock","maint","refill","tanks","lights","confirm","solo"};
const string kg="See the AtmOS reference sheet for commands.";
public Program()
{
Runtime.UpdateFrequency=UpdateFrequency.Update10;
foreach(string cv in Storage.Split('\n'))
{
string[]p=cv.Split('\t');
long id;int r;
if(p[0]=="A"&&p.Length>=7)fN[p[1]]=p;
else if(p[0]=="D"&&p.Length==3&&long.TryParse(p[1],out id)&&int.TryParse(p[2],out r))hX[id]=r;
else if(p[0]=="R"&&p.Length==2)gu.Add(p[1]);
else if(p[0]=="H"&&p.Length==2)h7.Add(p[1]);
else if(p[0]=="L"&&p.Length==2)hZ.Add(p[1]);
else if(p[0]=="S"&&p.Length==7&&long.TryParse(p[1],out id))fd[id]=p;
else if(p[0]=="V"&&p.Length==2)int.TryParse(p[1],out jX);
else if(p[0]=="K")cb=true;
}
}
public void Save()
{
var sb=new StringBuilder("V\t2\n");
foreach(J a in ad)
sb.Append("A\t").Append(a.aT).Append('\t').Append(a.aj).Append('\t').Append(a.aD).Append('\t')
.Append(a.bH).Append('\t').Append(a.dB).Append('\t').Append(a.ay).Append('\t').Append(a.aJ?1:0).Append('\t').Append(a.n9()?1:0).Append('\n');
foreach(aa d in cS)
if(d.a9>0)sb.Append("D\t").Append(d.aB.EntityId).Append('\t').Append(d.a9).Append('\n');
if(cb)sb.Append("K\n");
foreach(ag r in ab)
{
if(r.ah)sb.Append("R\t").Append(r.aT).Append('\n');
if(r.aJ)sb.Append("H\t").Append(r.aT).Append('\n');
if(r.lk>0)sb.Append("L\t").Append(r.aT).Append('\n');
if(r.ah)foreach(var kv in r.eL)
{
Color c=r.e5[kv.Key];
float[]v=kv.Value;
sb.Append("S\t").Append(kv.Key.EntityId).Append('\t').Append(c.R).Append(',').Append(c.G).Append(',').Append(c.B)
.Append('\t').Append(v[0]).Append('\t').Append(v[1]).Append('\t').Append(v[2]).Append('\t').Append(v[3]).Append('\n');
}
}
Storage=sb.ToString();
}
string fq="";
int jL,h0=-100;
public void Main(string gO,UpdateType nJ)
{
try{Step(gO,nJ);}
catch(Exception e){l5(e);Echo(eE+" v"+ge+"\n\nERROR, still running: "+fq);}
}
void l5(Exception e)
{
if(fq=="")d8=-100;
fq=e.Message;
jL=I.Tick;
if(I.Tick-h0>=60){cY=true;h0=I.Tick;}
}
void fu(Action a)
{
try{a();}
catch(Exception e){l5(e);}
}
void Step(string gO,UpdateType nJ)
{
I.Tick++;
if(Me.CustomData!=kT)
{
jg();
kT=Me.CustomData;
cY=true;
d8=-100;
}
string cF=gO.Trim();
if(cF.ToLower()=="rescan confirm")
{
foreach(J a in ad)a.aQ.Clear();
foreach(ag r in ab)r.aQ.Clear();
cF="rescan";
}
if(cF.ToLower()=="rescan"){cY=true;cF="";aZ="";}
if(cF.ToLower()=="perf"){jp=true;en=fn=0;hA=0;g5=0;gI=I.Tick;aZ="perf: measuring from now.";d8=-100;cF="";}
bool gd=dz>=0||cY||I.Tick-i2>=I.gr||kE();
if(cF!="")hK=cF;
if(gd)
{
d8=-100;
if(!n5()||Runtime.CurrentInstructionCount>dm*2/3)
{
if(dz>=0)Echo(eE+" v"+ge+"\n\nScanning blocks: "+dz+" / "+eY.Count);
else Echo(lB);
return;
}
}
cF=hK??"";
hK=null;
if(iw!=null)
{
Echo(eE+" v"+ge+"\n\nStanding down: '"+iw.CustomName+"' already runs AtmOS on this ship.\nOnly one copy may run per ship. Remove one.");
return;
}
mE();
if(cF!="")bU(cF);
if(fq!=""&&I.Tick-jL>=60)fq="";
if(I.c7)foreach(ag r in ab)fu(()=>km(r));
fu(mI);
if(I.bz)
{
fu(m1);
foreach(J a in ad)fu(()=>a.iZ(el));
fu(()=>{im();foreach(bn b in af)b.oa();});
foreach(J a in ad)fu(a.mR);
}
foreach(aa d in cS)fu(d.iZ);
fu(le);
if(I.ih)fu(()=>mq(gd));
el=false;
if(cF!=""||I.gn||I.Tick-d8>=6){ne();d8=I.Tick;}
Echo(lB);
nN();
}
void mq(bool gd)
{
bool gs=I.gn||el||gd,lt=I.Tick%2==0;
if(gs||lt)foreach(ft g in hl)kY(g);
for(int i=0;i<aW.Count;i++)
{
eo sc=aW[i];
bool d=gs||(I.Tick+i)%30==0;
foreach(Status O in sc.aC)d|=O.mw()||O.n8();
if(d)sc.c_=true;
}
if(bK.Count>0&&(gs||lt))
{
List<am>aI=iR();
bool d=gs||I.Tick%30==0||aI.Count!=be.Count;
for(int i=0;!d&&i<aI.Count;i++)d=aI[i].bi!=be[i].bi||aI[i].ci!=be[i].ci||aI[i].c!=be[i].c;
be=aI;
if(d)foreach(bS o in bK)o.c_=true;
}
int fl=aW.Count+bK.Count;
for(int k=0;k<fl&&Runtime.CurrentInstructionCount<dm;k++,l2++)
{
int i=l2%fl;
if(i<aW.Count)
{
if(!aW[i].c_)continue;
aW[i].c_=false;
mY.n3(aW[i].ck,aW[i].aC);
}
else
{
bS o=bK[i-aW.Count];
if(!o.c_)continue;
o.c_=false;
mY.iP(o.ck,be,o.b4);
}
}
if(I.iI&&Me.SurfaceCount>0&&(gs||lt))kn();
}
string hK;
int l2,d8=-100;
string lB="";
List<am>be=new List<am>();
int en,fn,gI;
long hA;
double g5;
bool jp;
void nN()
{
if(!jp)return;
int n=Runtime.CurrentInstructionCount;
en++;hA+=n;g5+=Runtime.LastRunTimeMs;
if(n>fn)fn=n;
}
void le()
{
bJ=-1;
double mX=0,cz=0;
foreach(IMyGasTank t in bc)
{
mX+=t.Capacity;
cz+=t.Capacity*t.FilledRatio;
}
if(mX>0)bJ=cz/mX;
I.cC=(float)bJ;
}
void kn()
{
int cM=0,bx=0;
string aE=null;
if(I.c7)
foreach(ag r in ab)if(r.ah&&aE==null)aE="BREACH: "+r.K;
if(I.bz)
foreach(J a in ad)
{
if(a.az!=0)cM++;
if(a.ak=="REFILLING")bx++;
if(a.O.a_&&aE==null)aE="FAULT: "+a.K;
}
mY.mS(Me.GetSurface(0),I.bz?ad.Count:0,cM,bx,aE);
}
void kY(ft g)
{
string fp,ae;
Color c=I.g7;
bool bP=false;
if(g.gy!=null)
{
ag r=g.gy;
fp=r.K;
ae=r.eF();
if(ae=="BREACH"){ae="BREACH - SEALED";c=I.jm;bP=true;}
else if(ae=="LOCKED")c=I.eC;
else if(ae=="MAINTENANCE")c=I.e9;
else
{
float p=r.aV();
if(p>=0f){ae="AIR "+Pc(p);if(p<I.gf)c=I.e9;}
}
}
else
{
fp=g.an;
ae=g.aB==null?"NO DOOR":kC(g.aB,out c,out bP);
}
Status O=g.O;
O.fg=g.gy!=null?1:2;O.Name=fp;O.bo=ae;O.C=c;O.f9=bP;
}
string kC(IMyDoor d,out Color c,out bool bP)
{
bP=false;
aa w;
bool own=eK.ContainsKey(d.EntityId);
if(bQ.TryGetValue(d.EntityId,out w)&&!own)
{
c=I.e9;
foreach(ag r in w.ab)if(r.aJ)return "MAINTENANCE";
c=I.eC;
if(w.a9==2){c=I.jm;bP=true;return "SEALED - BREACH";}
if(w.a9==1)return "LOCKED";
}
c=I.e9;
if(d.Status==DoorStatus.Opening)return "OPENING";
if(d.Status==DoorStatus.Closing)return "CLOSING";
if(d.Status==DoorStatus.Closed){c=d.Enabled?I.lX:I.eC;return d.Enabled?"CLOSED":"LOCKED";}
c=I.g7;
if(w!=null&&!own&&I.eW)
{
int bi=(Ticks(w.gk(I.cR))-w.cE+5)/6;
if(w.gk(I.cR)>0f&&bi<=10){c=I.e9;return "CLOSING "+Math.Max(1,bi)+"s";}
}
return "OPEN";
}
bool kE()
{
for(int i=0;i<d7.Count;i++)
if(d7[i].Closed)return true;
return false;
}
void jB(List<ag>aC)
{
string b="";
foreach(ag r in aC)if(r.ah)b+=(b==""?"":", ")+r.K;
if(b!="")aZ="Still breached: "+b+". Patch it, or use 'maint on' to get in.";
}
void jc(ag r,int eV)
{
r.lk=eV;
if(eV==0&&r.f4>0)r.ah=false;
}
bool cb;
int md(List<ag>rs,bool aY)
{
int k=cb&&!aY?1:0;
foreach(ag r in rs)k=Math.Max(k,r.ah?2:cb&&aY||r.aJ?0:r.lk);
return k;
}
void mI()
{
foreach(aa d in cS)d.a9=md(d.ab,d.aY);
foreach(J a in ad)
{
int k=md(a.ab,a.aY);
if(a.iu){a.iY=k;a.iu=false;}
if(k<=a.iY){if(k==0)a.iY=0;k=0;}
if(k!=a.ay)a.my(k);
}
}
string mi(string n,string c)
{
string k=n.ToLower();
IMyDoor d;aa w;J a;
if(!cL.TryGetValue(k,out d))return "No door named '"+n+"'.";
if(gc.Contains(k))return "More than one door is named '"+n+"'. Rename one.";
if(eK.TryGetValue(d.EntityId,out a))return n+" belongs to airlock "+a.K+": use '"+a.K+" int' or '"+a.K+" ext'.";
bool jj=c=="open"||c=="toggle"&&(d.Status==DoorStatus.Closed||d.Status==DoorStatus.Closing);
if(bQ.TryGetValue(d.EntityId,out w))
{
string mW=null;
bool cz=false;
foreach(ag r in w.ab){cz|=r.aJ;if(r.ah)mW=r.K;}
if(jj&&!cz&&w.a9>0)return n+(mW!=null?": sealed, "+mW+" is breached.":": locked.");
w.cE=0;
}
if(jj){d.Enabled=true;d.OpenDoor();}
else d.CloseDoor();
return null;
}
void bU(string cF)
{
aZ="";
string[]w=cF.Split(new char[]{' '},StringSplitOptions.RemoveEmptyEntries);
if(w.Length==0)return;
string eM=w[0].ToLower();
string aF=w[w.Length-1].ToLower();
if(eM=="all"&&w.Length>=2)
{
string c=w[1].ToLower();
if(c=="lock"||c=="unlock")
{
cb=c=="lock";
foreach(ag r in ab)jc(r,cb?1:0);
jB(ab);
return;
}
if(c=="override"){foreach(J a in ad)a.bU("override",true);return;}
if(c=="purge")
{
var r=new StringBuilder("all purge:");
foreach(J a in ad)
{
string m=a.bd()||a.cp!=null?null:a.bU("purge",true);
J l=a.cp??a.bg;
r.Append(' ').Append(a.K).Append(m!=null?" skipped ("+m.Substring(a.K.Length).TrimStart(':',' ').TrimEnd('.')+");":l!=null&&l!=a?" with "+l.K+";":" purging;");
}
aZ=r.ToString();
return;
}
if(c=="autopurge"&&w.Length==3&&(aF=="on"||aF=="off"))
{
foreach(J a in ad)a.bU("autopurge "+aF,true);
return;
}
aZ="Unknown command '"+cF+"'. "+kg;
return;
}
int j5=cF.IndexOf(':');
if(eM=="send"&&j5>5)
{
string ji=cF.Substring(5,j5-5).Trim(),c=cF.Substring(j5+1).Trim();
if(hC==""){aZ="send: set send_key in [Network] first.";return;}
if(c==""){aZ="send: no command.";return;}
long t=nK();
IGC.SendBroadcastMessage(eE,ji+"\t"+c+"\t"+t+"\t"+lS(hC,ji,c,t));
aZ="Sent to "+ji+".";
return;
}
if(eM=="door"&&w.Length>=3&&(aF=="open"||aF=="close"||aF=="toggle"))
{
aZ=mi(string.Join(" ",w,1,w.Length-2),aF)??"";
return;
}
bool mt=w.Length>=3&&w[w.Length-2].ToLower()=="maint"&&(aF=="on"||aF=="off");
if((eM=="room"||eM=="zone")&&w.Length>=(mt?4:3)&&(aF=="lock"||aF=="unlock"||mt))
{
string nm=string.Join(" ",w,1,w.Length-(mt?3:2)),n=nm.ToLower();
ag r;ce z;
List<ag>aC=new List<ag>();
if(eM=="room"&&er.TryGetValue(n,out r))aC.Add(r);
if(eM=="zone"&&eu.TryGetValue(n,out z))aC.AddRange(z.ab);
foreach(ag x in aC)
{
if(mt){x.ah&=aF!="on";x.aJ=aF=="on";}
else jc(x,aF=="lock"?1:0);
}
if(aF=="unlock")jB(aC);
if(aC.Count>0)return;
aZ="Unknown "+eM+" '"+nm+"'.";
return;
}
string aK="toggle",hL="";
if(aF=="solo"&&w.Length>=3){hL=" solo";Array.Resize(ref w,w.Length-1);aF=w[w.Length-1].ToLower();}
int bu=w.Length;
string gN=w.Length>=2?w[w.Length-2].ToLower():"";
if((aF=="int"||aF=="ext")&&gN=="force"){aK="force "+aF;bu-=2;}
else if(aF=="once"&&gN=="purge"){aK="purge once";bu-=2;}
else if((aF=="on"||aF=="off")&&(gN=="autopurge"||gN=="maint")){aK=gN+" "+aF;bu-=2;}
else if((aF=="tanks"||aF=="lights")&&gN=="test"){aK="test "+aF;bu-=2;}
else if(w.Length>=4&&gN=="to"&&(w[w.Length-3].ToLower()=="purge"||w[w.Length-3].ToLower()=="refill")){aK=w[w.Length-3].ToLower()+" to "+aF;bu-=3;}
else if(aF=="int"||aF=="ext"||aF=="toggle"||aF=="override"||aF=="purge"||aF=="autopurge"
||aF=="refill"){aK=aF;bu-=1;}
string K=string.Join(" ",w,0,Math.Max(0,bu));
J al;
if(bu>0&&iq.TryGetValue(K.ToLower(),out al))
{
string lR=al.bU(aK+hL,true);
if(lR!=null)aZ=lR;
}
else if(bu==0)
aZ="Command '"+cF+"' needs an airlock name. "+kg;
else
aZ="Unknown airlock or command '"+cF+"'. "+kg;
}
List<IMyTerminalBlock>eY=new List<IMyTerminalBlock>();
int dz=-1;
const int dm=30000;
bool n5()
{
if(dz<0){kZ();GridTerminalSystem.GetBlocks(eY);dz=0;}
while(dz<eY.Count)
{
if(Runtime.CurrentInstructionCount>dm)return false;
kN(eY[dz++]);
}
if(Runtime.CurrentInstructionCount>dm/2)return false;
dz=-1;
eY.Clear();
mA();
return true;
}
void kZ()
{
foreach(J a in ad)a.Clear();
foreach(aa d in bQ.Values)d.bR=false;
foreach(ag r in ab)r.Clear();
foreach(ce z in ct)z.Clear();
fk.Clear();fk.AddRange(bk);
bk.Clear();af.Clear();aW.Clear();bK.Clear();d7.Clear();eK.Clear();b7.Clear();
cS.Clear();kr.Clear();bc.Clear();lI.Clear();hl.Clear();cL.Clear();gc.Clear();
bm=0;
iw=null;
}
void kN(IMyTerminalBlock b)
{
{
if(b==Me||b.Closed||!b.IsSameConstructAs(Me))return;
string cd=b.CustomData;
if(b is IMyProgrammableBlock)
{
if(mT(cd,"breach_sealing")){if(b.EntityId<Me.EntityId&&b.IsWorking)iw=b;return;}
}
if(cd.IndexOf("airlock",StringComparison.OrdinalIgnoreCase)>=0
||cd.IndexOf("room",StringComparison.OrdinalIgnoreCase)>=0
||cd.IndexOf("zone",StringComparison.OrdinalIgnoreCase)>=0
||cd.IndexOf("atmos",StringComparison.OrdinalIgnoreCase)>=0
||cd.IndexOf("door",StringComparison.OrdinalIgnoreCase)>=0)
{
if(Parse(b,cd)){bm++;return;}
}
IMyGasGenerator g=b as IMyGasGenerator;
if(g!=null)lI.Add(g);
IMyGasTank t=b as IMyGasTank;
if(t!=null&&!t.BlockDefinition.SubtypeId.Contains("Hydrogen"))kr.Add(t);
IMyDoor d=b as IMyDoor;
if(d!=null){string dn=d.CustomName.ToLower();if(cL.ContainsKey(dn))gc.Add(dn);cL[dn]=d;if(I.hU)f_(d);}
}
}
void mA()
{
foreach(bS ov in bK)
for(int i=aW.Count-1;i>=0;i--)
if(aW[i].ck==ov.ck)
{
a2(ov.hM,"overview takes the whole screen (S03)");
aW.RemoveAt(i);
}
foreach(ft g in hl)
if(g.da!=null)
{
if(cL.TryGetValue(g.da.ToLower(),out g.aB))d7.Add(g.aB);
else a2(g.hM,"no door named '"+g.da+"' (S06)");
if(gc.Contains(g.da.ToLower()))a2(g.hM,"two doors named '"+g.da+"' (S07)");
}
for(int i=ad.Count-1;i>=0;i--)
if(!ad[i].bR){iq.Remove(ad[i].aT);ad.RemoveAt(i);}
ad.Sort((x,y)=>string.Compare(x.K,y.K,StringComparison.OrdinalIgnoreCase));
for(int i=ab.Count-1;i>=0;i--)
if(!ab[i].bR){er.Remove(ab[i].aT);ab.RemoveAt(i);}
ab.Sort((x,y)=>string.Compare(x.K,y.K,StringComparison.OrdinalIgnoreCase));
for(int i=ct.Count-1;i>=0;i--)
if(!ct[i].bR){eu.Remove(ct[i].aT);ct.RemoveAt(i);}
ct.Sort((x,y)=>string.Compare(x.K,y.K,StringComparison.OrdinalIgnoreCase));
foreach(long id in new List<long>(bQ.Keys))
if(!bQ[id].bR)bQ.Remove(id);
foreach(aa d in bQ.Values)
{
J a;
if(eK.TryGetValue(d.aB.EntityId,out a))
{
foreach(ag r in d.ab)
{
if(!r.ad.Contains(a))r.ad.Add(a);
if(!r.a8.Contains(d))r.a8.Add(d);
if(!a.ab.Contains(r))a.ab.Add(r);
}
continue;
}
cS.Add(d);
foreach(ag r in d.ab)
{
if(!r.ke.Contains(d))r.ke.Add(d);
if(!r.a8.Contains(d))r.a8.Add(d);
}
int lr;
if(d.ez&&hX.TryGetValue(d.aB.EntityId,out lr)&&lr==1&&d.ab.Count==0&&jX<2)cb=true;
d.ez=false;
}
for(int i=bk.Count-1;i>=0;i--)
if(eK.ContainsKey(bk[i].ar.EntityId))
{
a2(bk[i].ar,"chamber vent and intake: intake ignored (T08)");
foreach(J a in bk[i].bE)a.aM--;
bk.RemoveAt(i);
}
for(int i=af.Count-1;i>=0;i--)
{
bool bad=eK.ContainsKey(af[i].ar.EntityId);
foreach(cf ik in bk)if(ik.ar==af[i].ar)bad=true;
if(bad)
{
a2(af[i].ar,"bridge and intake or chamber vent: bridge ignored (T08)");
foreach(J a in af[i].bE)a.af.Remove(af[i]);
af.RemoveAt(i);
}
}
foreach(cf ik in bk)
{
bool aQ=false;
foreach(ag r in ab)if(r.aH.Contains(ik.ar))aQ=true;
foreach(J a in ik.bE)if(a.af.Count>0)aQ=true;
if(!aQ)a2(ik.ar,"refill source has no room (A08)");
}
HashSet<IMyGasTank>ee=new HashSet<IMyGasTank>();
foreach(J a in ad)foreach(IMyGasTank t in a.aP)ee.Add(t);
foreach(IMyGasTank t in kr)if(!ee.Contains(t))bc.Add(t);
if((I.Tick-f3>=360||cY)&&!fU.Exists(t=>t.bM))
{
f3=I.Tick;
dk.Clear();
foreach(IMyGasTank t in ee)
{
if(!t.HasInventory)continue;
IMyTerminalBlock jZ=null;
foreach(IMyGasGenerator g in lI)if(jZ==null&&g.HasInventory&&t.GetInventory(0).IsConnectedTo(g.GetInventory(0)))jZ=g;
foreach(IMyGasTank m in bc)if(jZ==null&&m.HasInventory&&t.GetInventory(0).IsConnectedTo(m.GetInventory(0)))jZ=m;
if(jZ!=null)dk.Add("GAP BROKEN: airlock tank '"+t.CustomName+"' is linked by conveyor to '"+jZ.CustomName+"' (A10)");
}
}
foreach(J a in ad)
{
a.b9.Clear();a.e2.Clear();
foreach(J o in ad)
if(o!=a)
foreach(IMyGasTank t in a.aP)
if(o.aP.Contains(t)){a.e2.Add(o);break;}
}
var k_=new Dictionary<J,bX>();
foreach(J a in ad){if(a.set!=null)k_[a]=a.set;a.set=null;}
foreach(J a in ad)
{
if(a.set!=null)continue;
bX t=new bX(),p;
if(k_.TryGetValue(a,out p)){t.bM=p.bM;t.b5=p.b5;t.jh=p.jh;t.gY=p.gY;t.b8=p.b8;t.dQ=p.dQ;}
t.bj.Add(a);a.set=t;
for(int i=0;i<t.bj.Count;i++)
foreach(J o in t.bj[i].e2)
if(o.set==null){o.set=t;t.bj.Add(o);}
}
foreach(J a in ad)foreach(J o in a.set.bj)if(o!=a)a.b9.Add(o);
fU.Clear();
foreach(J a in ad)
{
if(!fU.Contains(a.set))fU.Add(a.set);
foreach(IMyGasTank k in a.aP)if(!a.set.aP.Contains(k))a.set.aP.Add(k);
foreach(IMyShipConnector c in a.a4)if(!a.set.a4.Contains(c))a.set.a4.Add(c);
}
foreach(J a in ad)
{
a.ny(b7);
fJ(a.K,"Airlock");
if(a.ez){a.mu(fN);a.ez=false;}
}
foreach(ag r in ab)
{
fJ(r.K,"Room");
if(r.ez){if(gu.Contains(r.aT))r.ah=true;if(h7.Contains(r.aT))r.aJ=true;if(hZ.Contains(r.aT))r.lk=1;r.ez=false;}
de(r.aQ,b7,"Room "+r.K,"door",r.a8.Count);
de(r.aQ,b7,"Room "+r.K,"vent",r.aH.Count);
}
foreach(ag r in ab)
if(r.ah&&!r.bP)
foreach(IMyLightingBlock l in r.ea)
{
string[]v;
Color c;
float a,b,o,e;
if(!fd.TryGetValue(l.EntityId,out v)||!dO(v[2],out c)||!float.TryParse(v[3],out a)
||!float.TryParse(v[4],out b)||!float.TryParse(v[5],out o)||!float.TryParse(v[6],out e))continue;
r.e5[l]=c;
r.eL[l]=new float[]{a,b,o,e};
r.bP=true;
}
fd.Clear();
foreach(ce z in ct)
{
fJ(z.K,"Zone");
z.ab.Sort((x,y)=>string.Compare(x.K,y.K,StringComparison.OrdinalIgnoreCase));
}
i2=I.Tick;
cY=false;
}
public static void de(Dictionary<string,int>aQ,List<string>w,string ot,string eq,int n)
{
int k;
if(aQ.TryGetValue(eq,out k)&&n<k)
w.Add(ot+": had "+k+" "+eq+(k>1?"s":"")+", now "+n+"; 'rescan confirm' (A09)");
else aQ[eq]=n;
}
void fJ(string K,string eq)
{
string n=K.ToLower();
string[]w=n.Split(' ');
if(n=="all"||n=="zone"||n=="room"||lC.Contains(w[w.Length-1]))
b7.Add(eq+" '"+K+"': name not allowed (T06)");
}
void a2(IMyTerminalBlock b,string lR){b7.Add("'"+b.CustomName+"': "+lR);}
void gV(IMyTerminalBlock b,string tag){a2(b,"'"+tag+"' doesn't fit this block (T02)");}
void ip(IMyTerminalBlock b,string o){a2(b,"("+o+") doesn't apply here (T05)");}
J ka(string K)
{
string aT=K.ToLower();
J a;
if(!iq.TryGetValue(aT,out a)){a=new J(K,aT);iq[aT]=a;ad.Add(a);}
a.bR=true;
return a;
}
ag mj(string K)
{
string aT=K.ToLower();
ag r;
if(!er.TryGetValue(aT,out r)){r=new ag(K,aT);er[aT]=r;ab.Add(r);}
r.bR=true;
return r;
}
ce mm(string K)
{
string aT=K.ToLower();
ce z;
if(!eu.TryGetValue(aT,out z)){z=new ce(K,aT);eu[aT]=z;ct.Add(z);}
z.bR=true;
return z;
}
aa f_(IMyDoor d)
{
aa z;
if(!bQ.TryGetValue(d.EntityId,out z)){z=new aa(d);bQ[d.EntityId]=z;}
if(!z.bR){z.bR=true;z.ns();}
return z;
}
bool Parse(IMyTerminalBlock b,string cd)
{
string[]kz=cd.Split('\n');
foreach(string raw in kz)
{
string l=raw.Trim().ToLower().Replace(" ","");
if(l=="atmos:ignore")return true;
}
bool m_=false;
cO.Clear();cN.Clear();
cI=-1f;
string tag,b8;
e8 o;
foreach(string raw in kz)
if(iN(raw,out tag,out b8,out o)&&tag=="atmos"&&o.eG>=0f)cI=o.eG;
foreach(string raw in kz)
{
if(!iN(raw,out tag,out b8,out o))continue;
string l=raw.Trim();
int aw;
if(tag=="airlock")aw=0;
else if(tag=="airlock int")aw=1;
else if(tag=="airlock ext")aw=2;
else if(tag=="airlock intake")aw=3;
else if(tag=="airlock bridge")aw=7;
else if(tag=="airlock valve")aw=5;
else if(tag=="room")aw=4;
else if(tag=="zone")aw=6;
else if(tag=="atmos")aw=8;
else if(tag=="door")aw=9;
else
{
string w=tag.Split(' ')[0];
if(w=="airlock"||w=="airlocks"||w=="room"||w=="zone"||w=="door"||w=="atmos")
a2(b,"'"+l.Substring(0,l.IndexOf(':')+1)+"' isn't an AtmOS tag (T01)");
continue;
}
List<int>dD=o.dD;
int hp=o.n;
if(o.bad)a2(b,hz);
if(b8==""&&aw!=8){a2(b,"'"+tag+":' has no name (T03)");continue;}
bool ok;
if(aw==8)ok=jx(b,b8.ToLower(),o);
else if(aw==9)ok=kw(b,l);
else if(aw==6){ce z=mm(b8);if(!cN.Contains(z))cN.Add(z);ok=true;}
else if(aw==4)ok=j4(b,mj(b8),o);
else ok=nf(ka(b8),b,aw,o,dD,hp);
if(ok)m_=true;
}
if(cN.Count>0)
{
if(!(b is IMyAirVent))a2(b,"'Zone:' goes on a room vent (R01)");
else if(cO.Count==0)a2(b,"'Zone:' with no 'Room:' (R02)");
else
foreach(ce z in cN)
foreach(ag r in cO)
if(!z.ab.Contains(r))z.ab.Add(r);
}
if(m_&&!d7.Contains(b))d7.Add(b);
return false;
}
void lf(IMyTextSurface gC,Status O)
{
eo s=null;
foreach(eo x in aW)if(x.ck==gC){s=x;break;}
if(s==null){s=new eo(gC);aW.Add(s);}
if(!s.aC.Contains(O))s.aC.Add(O);
}
List<IMyTextSurface>fy(IMyTerminalBlock b,List<int>dD)
{
List<IMyTextSurface>hQ=new List<IMyTextSurface>();
IMyTextPanel nd=b as IMyTextPanel;
IMyTextSurfaceProvider lG=b as IMyTextSurfaceProvider;
int ga=nd!=null?1:(lG!=null?lG.SurfaceCount:0);
if(ga==0)return hQ;
if(dD.Count==0)dD.Add(0);
foreach(int n in dD)
{
int lW=n;
if(lW>=ga){a2(b,"no screen @"+lW+", using @0 (S01)");lW=0;}
IMyTextSurface s=nd!=null?(IMyTextSurface)nd:lG.GetSurface(lW);
if(!hQ.Contains(s))hQ.Add(s);
}
return hQ;
}
bool jx(IMyTerminalBlock b,string eq,e8 o)
{
List<int>dD=o.dD;
if(eq=="")
{
IMyDoor d=b as IMyDoor;
if(d==null){gV(b,"AtmOS: (close)");return false;}
aa zd=f_(d);
if(zd.bf<0f)zd.bf=cI;
return true;
}
if(eq!="overview"){a2(b,"'AtmOS: "+eq+"' isn't known (S08)");return false;}
List<IMyTextSurface>aC=fy(b,dD);
if(aC.Count==0){a2(b,lT);return false;}
List<List<int>>b4=new List<List<int>>();
foreach(string part in string.Join(",",o.lV).Split('|'))
{
List<int>ew=new List<int>();
foreach(string raw in part.Split(','))
{
string w=raw.Trim();
int i=Array.IndexOf(iM,w);
if(i>=0)ew.Add(i);
else if(w!="")a2(b,"'"+w+"' isn't an overview section (S04)");
}
if(ew.Count==0)continue;
if(b4.Count==3){a2(b,"more than 3 columns (S05)");break;}
b4.Add(ew);
}
if(b4.Count==0){b4.Add(new List<int>());for(int i=0;i<iM.Length;i++)b4[0].Add(i);}
foreach(IMyTextSurface gC in aC)
{
bS ov=null;
foreach(bS x in bK)if(x.ck==gC)ov=x;
if(ov==null){ov=new bS(gC);bK.Add(ov);}
ov.b4=b4;ov.hM=b;
}
return true;
}
static readonly string[]iM={"oxygen","airlocks","bridges","valves","rooms","zones","security"};
public class ft
{
public ag gy;
public IMyDoor aB;
public IMyTerminalBlock hM;
public string da,an;
public Status O=new Status();
}
bool kw(IMyTerminalBlock b,string cv)
{
if(b is IMyDoor){gV(b,"Door:");return false;}
string j3=cv.Substring(cv.IndexOf(':')+1).Trim(),da,an,os="";
int iO=j3.IndexOf('|');
da=(iO<0?j3:j3.Substring(0,iO)).Trim();
an=iO<0?"":j3.Substring(iO+1).Trim();
string gL=iO<0?da:an;
int p=gL.LastIndexOf('(');
if(p>=0&&(iO>=0||gL.IndexOf('@',p)>0))
{
os=gL.Substring(p+1).TrimEnd(')');
gL=gL.Substring(0,p).Trim();
if(iO<0)da=gL;else an=gL;
}
if(an=="")an=da;
e8 o=new e8(os);
List<IMyTextSurface>aC=fy(b,o.dD);
if(aC.Count==0){a2(b,lT);return false;}
foreach(IMyTextSurface s in aC){ft g=new ft();g.da=da;g.an=an==""?da:an;g.hM=b;hl.Add(g);lf(s,g.O);}
return true;
}
bool j4(IMyTerminalBlock b,ag r,e8 o)
{
if(!cO.Contains(r))cO.Add(r);
IMyDoor aB=b as IMyDoor;
if(aB!=null)
{
aa zd=f_(aB);
if(!zd.ab.Contains(r))zd.ab.Add(r);
zd.iU=true;
if(o.eG>=0f)zd.bf=o.eG;
else if(zd.bf<0f)zd.bf=cI;
if(o.fi)zd.aY=true;
return true;
}
IMyAirVent v=b as IMyAirVent;
if(v!=null){if(!r.aH.Contains(v))r.aH.Add(v);return true;}
IMyLightingBlock l=b as IMyLightingBlock;
if(l!=null){if(!r.ea.Contains(l))r.ea.Add(l);return true;}
IMySoundBlock s=b as IMySoundBlock;
if(s!=null){if(!r.fP.Contains(s))r.fP.Add(s);return true;}
List<IMyTextSurface>sl=fy(b,o.dD);
foreach(IMyTextSurface x in sl){ft g=new ft();g.gy=r;hl.Add(g);lf(x,g.O);}
if(sl.Count>0)return true;
gV(b,"Room:");
return false;
}
bool nf(J a,IMyTerminalBlock b,int aw,e8 o,List<int>dD,int hp)
{
string[]nW={"Airlock:","Airlock Int:","Airlock Ext:","Airlock Intake:","","Airlock Valve:","","Airlock Bridge:"};
if(aw==5)
{
IMyShipConnector cu=b as IMyShipConnector;
if(cu==null){gV(b,"Airlock Valve:");return false;}
if(!a.a4.Contains(cu))a.a4.Add(cu);
return true;
}
if(o.dL>0)a.dL=o.dL;
if(o.fi)a.aY=true;
IMyDoor aB=b as IMyDoor;
if(aB!=null)
{
if(aw!=1&&aw!=2){a2(b,"is a door: use 'Airlock Int:' or 'Ext:' (T02)");return false;}
nE(b,a);
aa d=f_(aB);
if(o.eG>=0f)d.bf=o.eG;
else if(d.bf<0f)d.bf=cI;
if(o.di&&aw==1)ip(b,"purge");
if(o.di&&aw==2){a.ac.Add(d);return true;}
d.ca=o.hn?2:o.hv?1:0;
d.ht=o.jK;
d.gJ=o.gH;
if(o.gH&&aw==2)ip(b,"norefill");
(aw==1?a.ap:a.aq).Add(d);
return true;
}
IMyAirVent ar=b as IMyAirVent;
if(ar!=null)
{
if(aw==0){nE(b,a);a.aH.Add(ar);}
else if(aw==1)a.iB.Add(ar);
else if(aw==2)a.i4.Add(ar);
else if(aw==7)
{
if(o.hq>=0f)ip(b,"min N");
bn br=null;
foreach(bn x in af)if(x.ar==ar){br=x;break;}
if(br==null){br=new bn(ar);af.Add(br);}
if(!br.bE.Contains(a))br.bE.Add(a);
if(!a.af.Contains(br))a.af.Add(br);
}
else
{
cf ik=null;
foreach(cf x in bk)if(x.ar==ar){ik=x;break;}
if(ik==null)
{
foreach(cf x in fk)if(x.ar==ar){ik=x;ik.bE.Clear();break;}
if(ik==null)ik=new cf(ar);
ik.hq=-1f;
bk.Add(ik);
}
if(o.hq>=0f)ik.hq=o.hq;
if(!ik.bE.Contains(a)){ik.bE.Add(a);a.aM++;}
}
return true;
}
if(aw==7){gV(b,"Airlock Bridge:");return false;}
IMyGasTank ai=b as IMyGasTank;
if(ai!=null)
{
if(b.BlockDefinition.SubtypeId.Contains("Hydrogen")){a2(b,"hydrogen tank, ignored (T09)");return false;}
if(aw!=0){a2(b,"is a tank: use 'Airlock:' (T02)");return false;}
if(!a.aP.Contains(ai))a.aP.Add(ai);
return true;
}
IMySensorBlock k6=b as IMySensorBlock;
if(k6!=null)
{
if(aw==3){gV(b,"Airlock Intake:");return false;}
if(o.lq&&aw!=2){ip(b,"beam");return false;}
(o.lq?a.io:aw==0?a.dG:aw==1?a.cg:a.bO).Add(k6);
return true;
}
IMyLightingBlock ir=b as IMyLightingBlock;
if(ir!=null)
{
if(aw==3){gV(b,"Airlock Intake:");return false;}
if(dD.Count>0)a2(b,hz);
ax lr=new ax(ir,hp,o.gT?1:o.jf?2:0);
lr.c6=o.c6;lr.g3=o.g3;lr.di=o.di;lr.bx=o.bx;
(aw==0?a.cx:aw==1?a.c9:a.cH).Add(lr);
return true;
}
IMySoundBlock nA=b as IMySoundBlock;
if(nA!=null)
{
if(aw==3){gV(b,"Airlock Intake:");return false;}
(aw==0?a.eb:aw==1?a.d9:a.dF).Add(nA);
return true;
}
List<IMyTextSurface>mf=fy(b,dD);
if(mf.Count>0)
{
if(aw!=0){a2(b,"is a screen: use 'Airlock:' (T02)");return false;}
if(hp>=0)a2(b,hz);
foreach(IMyTextSurface gC in mf)
{
lf(gC,a.O);
a.dl++;
}
return true;
}
gV(b,"Airlock");
return false;
}
void nE(IMyTerminalBlock b,J a)
{
J o;
if(eK.TryGetValue(b.EntityId,out o)&&o!=a)
a2(b,"shared by "+o.K+" and "+a.K+" (T07)");
else
eK[b.EntityId]=a;
}
void m1()
{
foreach(bX t in fU)
{
bool jA=false,iL=false;
float b5=-1f;
foreach(J a in t.bj)
{
jA|=!a.b2();
iL|=a.aJ;
if(a.aL&&a.bZ())b5=Math.Max(b5,a.kc());
}
if(t.a4.Count==0||iL)
{
if(t.bM)mO(t,null,false);
t.dQ=false;
continue;
}
IMyShipConnector v=null;
foreach(IMyShipConnector c in t.a4)if(c.IsFunctional&&c.Enabled&&c.Status!=MyShipConnectorStatus.Unconnected){v=c;break;}
t.dQ=v!=null;
if(t.b8>0)t.b8--;
double lv=t.Level();
bool nD=t.ev()&&I.fe&&lv>=0&&!jA&&b5>=0f;
if(!t.bM&&nD){t.bM=true;t.b5=b5;t.jh=lv;t.gY=0;}
else if(t.bM)
{
if(Math.Abs(lv-t.jh)>0.005){t.jh=lv;t.gY=0;}
else if(++t.gY>=60){t.bM=false;t.b8=1800;}
if(!nD||lv>=t.b5-0.005)t.bM=false;
}
mO(t,v,t.bM);
}
}
void mO(bX t,IMyShipConnector v,bool on)
{
t.bM=on;
foreach(IMyShipConnector c in t.a4)
if(on&&c==v){if(c.Status==MyShipConnectorStatus.Connectable)c.Connect();}
else if(c.Status==MyShipConnectorStatus.Connected)c.Disconnect();
foreach(IMyGasTank k in t.aP)if(k.Stockpile!=on)k.Stockpile=on;
}
void im()
{
foreach(cf ik in bk)
{
if(!I.fe)
{
foreach(J a in ik.bE)a.e6("off (Custom Data)");
continue;
}
bool eN=false,cM=false,jj=false,kM=false;
foreach(J a in ik.bE)
{
if(a.aL&&!a.bZ())kM=true;
if(a.aL&&a.bZ()&&!a.set.ev())eN=true;
if(a.az!=0)cM=true;
if(a.fX)jj=true;
}
bool jz=false,roomOpen=false;
foreach(J a in ik.bE)
foreach(bn b in a.af)
{
jz=true;
foreach(ag r in ab)
if(r.aH.Contains(b.ar))foreach(aa d in r.a8)if(!d.cP)roomOpen=true;
}
foreach(ag r in ab)
if(r.aH.Contains(ik.ar))foreach(aa d in r.a8)if(!d.cP)roomOpen=true;
float lv=ik.ar.CanPressurize?ik.ar.GetOxygenLevel():0f;
float mb=ik.hq>=0f?ik.hq:jz?0f:I.gf;
if(mb<=0f)ik.jq=0;
else if(ik.jq>0)ik.jq--;
else if(ik.e3>=6&&lv<mb)ik.jq=60;
ik.kM=ik.jq>0;
string gj=null;
if(eN)
{
if(I.fI&&cM)gj="airlock busy";
else if(jj)gj="interior door open";
else if(roomOpen)gj="bridge room open";
else if(ik.kM)gj="intake room low on air";
}
bool on=eN&&gj==null;
ik.Set(on,el);
ik.e3=on?ik.e3+1:0;
string ae=on?"REFILLING":eN?"paused, "+gj:kM?"paused, main O2 low":"idle";
foreach(J a in ik.bE)a.e6(ae);
}
}
public class cf
{
public IMyAirVent ar;
public List<J>bE=new List<J>();
public int e3=0;
public bool kM;
public int jq;
public float hq=-1f;
public cf(IMyAirVent v){ar=v;}
public void Set(bool on,bool m3)
{
if(m3){ar.Enabled=!on;ar.Depressurize=!on;}
if(ar.Depressurize!=on)ar.Depressurize=on;
if(ar.Enabled!=on)ar.Enabled=on;
}
}
public class bn
{
public IMyAirVent ar;
public List<J>bE=new List<J>();
public bn(IMyAirVent v){ar=v;}
public void oa()
{
if(!ar.Enabled)ar.Enabled=true;
if(ar.Depressurize)ar.Depressurize=false;
}
public float Level(){return ar.CanPressurize?ar.GetOxygenLevel():-1f;}
}
public class aa
{
public IMyDoor aB;
public List<ag>ab=new List<ag>();
public bool bR,ez=true,iU,aY,ht,gJ,nF,lJ;
public float bf=-1f;
public int a9,ca,cE;
bool b_;
public aa(IMyDoor d){aB=d;}
public void ns()
{
ab.Clear();
iU=aY=ht=gJ=false;
bf=-1f;
ca=0;
lJ=aB.BlockDefinition.SubtypeId.Contains("Gate");
nF=lJ||aB is IMyAirtightHangarDoor;
}
public DoorStatus Status{get{return aB.Status;}}
public bool cP{get{return aB.Status==DoorStatus.Closed;}}
public bool Enabled{get{return aB.Enabled;}set{if(aB.Enabled!=value)aB.Enabled=value;}}
public bool mQ{get{return cP&&!aB.Enabled;}}
public void Open(){Enabled=true;if(Status!=DoorStatus.Open&&Status!=DoorStatus.Opening)aB.OpenDoor();}
public void aS()
{
if(!cP){Enabled=true;if(Status!=DoorStatus.Closing)aB.CloseDoor();}
else Enabled=false;
}
public float gk(float jQ){return bf>=0f?bf:lJ?I.hS:aB is IMyAirtightHangarDoor?I.gv:jQ;}
public int ig(float jQ)
{
float kd=gk(jQ);
if(kd>0f&&Status==DoorStatus.Open)
{
if(++cE<Ticks(kd))return Ticks(kd)-cE;
aB.CloseDoor();
}
cE=0;
return-1;
}
public void iZ()
{
foreach(ag r in ab)
if(r.aJ)
{
if(b_){aB.Enabled=true;b_=false;}
return;
}
if(a9>0){b_=true;aS();return;}
if(b_){aB.Enabled=true;b_=false;}
if(I.eW)ig(I.cR);
}
}
public class ag
{
public string K,aT;
public bool bR,ez=true,ah,j_,aJ;
public Dictionary<string,int>aQ=new Dictionary<string,int>();
public List<aa>ke=new List<aa>();
public List<aa>a8=new List<aa>();
public List<IMyAirVent>aH=new List<IMyAirVent>();
public List<IMyLightingBlock>ea=new List<IMyLightingBlock>();
public List<IMySoundBlock>fP=new List<IMySoundBlock>();
public List<J>ad=new List<J>();
public int fO=0,f4=0,j6;
public HashSet<IMyAirVent>jY=new HashSet<IMyAirVent>();
public bool bP=false;
public Dictionary<IMyLightingBlock,float[]>eL=new Dictionary<IMyLightingBlock,float[]>();
public Dictionary<IMyLightingBlock,Color>e5=new Dictionary<IMyLightingBlock,Color>();
public ag(string n,string k){K=n;aT=k;}
public void Clear()
{
bR=false;
ke.Clear();a8.Clear();aH.Clear();ea.Clear();fP.Clear();ad.Clear();
}
public int lk;
public string eF(){return aJ?"MAINTENANCE":ah?"BREACH":lk>0?"LOCKED":"OK";}
public float aV()
{
float p=-1f;
foreach(IMyAirVent v in aH)if(v.Enabled)p=Math.Min(p<0f?1f:p,v.CanPressurize?v.GetOxygenLevel():0f);
return p;
}
}
public class ce
{
public string K,aT;
public bool bR;
public List<ag>ab=new List<ag>();
public ce(string n,string k){K=n;aT=k;}
public void Clear(){bR=false;ab.Clear();}
public string eF()
{
string s="OK",b="";
foreach(ag r in ab)
{
if(r.ah)b+=(b==""?"BREACH: ":", ")+r.K;
if(r.lk>0)s="LOCKED";
}
return b==""?s:b;
}
}
void km(ag z)
{
bool iD=true;
float ja=1f;
int on=0;
foreach(IMyAirVent v in z.aH)
{
if(!v.Enabled){z.jY.Add(v);continue;}
if(z.jY.Remove(v))z.j6=12;
on++;
if(!v.CanPressurize)iD=false;
else ja=Math.Min(ja,v.GetOxygenLevel());
}
if(z.j6>0){z.j6--;on=0;z.fO=0;}
if(on>0&&!z.aJ)
{
bool eB=true;
foreach(aa d in z.a8)if(!d.cP){eB=false;break;}
if(iD&&ja>=0.5f)z.j_=true;
if(!z.ah)
{
z.fO=(!iD&&eB&&z.j_)?z.fO+1:0;
if(z.fO>=I.fR)
{
z.ah=true;
z.fO=0;z.f4=0;
foreach(IMySoundBlock s in z.fP)s.Play();
}
}
else
{
z.f4=iD?z.f4+1:0;
if(z.f4>=18&&I.hm)
{
z.ah=false;
z.j_=false;
}
}
}
if(z.ah&&!z.bP)
{
z.eL.Clear();z.e5.Clear();
foreach(IMyLightingBlock l in z.ea)
{
z.e5[l]=l.Color;
z.eL[l]=new float[]{l.BlinkIntervalSeconds,l.BlinkLength,l.BlinkOffset,l.Enabled?1f:0f};
}
z.bP=true;
}
if(z.bP)
{
if(z.ah)
foreach(IMyLightingBlock l in z.ea)J.gF(l,I.hN,0.3f,50f,0f,true);
else
{
foreach(IMyLightingBlock l in z.ea)
{
float[]s;
if(!z.eL.TryGetValue(l,out s))continue;
l.Color=z.e5[l];
l.BlinkIntervalSeconds=s[0];l.BlinkLength=s[1];l.BlinkOffset=s[2];
if(s[3]>=0f)l.Enabled=s[3]>0f;
}
foreach(IMySoundBlock s in z.fP)s.Stop();
z.bP=false;
z.eL.Clear();z.e5.Clear();
}
}
}
public class bS
{
public IMyTextSurface ck;
public bool c_=true;
public IMyTerminalBlock hM;
public List<List<int>>b4;
public bS(IMyTextSurface s){ck=s;}
}
public class am
{
public string bi,ci;
public Color c;
public bool iF,aC;
public int sec;
public am(string l,string r,Color ew,bool h){bi=l;ci=r;c=ew;iF=h;}
}
static string Pc(double v){return v<0?"--":(v*100.0).ToString("F0")+"%";}
List<am>iR()
{
List<am>aI=new List<am>();
Color eg=I.g7,f1=I.e9,bad=I.jm,h6=I.lX;
aI.Add(new am("OXYGEN","",h6,true));
if(bc.Count>0)
aI.Add(new am("Main O2 ("+bc.Count+(bc.Count==1?" tank)":" tanks)"),Pc(bJ),
bJ<I.gh?bad:bJ<0.35?f1:eg,false));
else
aI.Add(new am("Main O2","no tanks",h6,false));
if(I.bz&&ad.Count>0)
{
aI.Add(new am("AIRLOCKS","",h6,true));
foreach(J a in ad)
{
Color c=a.O.a_?bad:a.az!=0||a.ay>0||a.aJ?f1:eg;
string r=a.O.bo+"  "+Pc(a.p)+(a.ai>=0?"  tanks "+Pc(a.ai):"");
aI.Add(new am(a.K,r,c,false));
}
}
if(I.bz&&af.Count>0)
{
aI.Add(new am("AIR BRIDGES","",h6,true));
foreach(J a in ad)
{
if(a.af.Count==0)continue;
float lv=1f;
foreach(bn b in a.af)lv=Math.Min(lv,b.Level());
string bM=a.ak=="REFILLING"?" >> ":" > ";
string r="MAIN "+Pc(bJ)+" > "+(lv<0?"LEAK":Pc(lv))+bM+Pc(a.ai);
aI.Add(new am(a.K+" ("+a.af.Count+(a.af.Count==1?" vent)":" vents)"),r,lv<0?bad:a.ak=="REFILLING"?f1:eg,false));
}
}
if(I.bz&&fU.Exists(t=>t.a4.Count>0))
{
aI.Add(new am("VALVES","",h6,true));
foreach(bX t in fU)
{
if(t.a4.Count==0)continue;
string n="";
foreach(J a in t.bj)n+=(n==""?"":", ")+a.K;
bool iL=t.bj.Exists(a=>a.aJ);
string r=(t.bM?"OPEN >> ":iL?"MAINTENANCE  ":!t.dQ?"OFFLINE  ":t.b8>0?"NO FLOW  ":"CLOSED  ")+Pc(t.Level());
aI.Add(new am(n,r,t.bM||iL||t.dQ&&t.b8>0?f1:t.dQ?eg:bad,false));
}
}
if(I.c7&&ab.Count>0)
{
aI.Add(new am("ROOMS","",h6,true));
foreach(ag r in ab)
{
string s=r.eF();
aI.Add(new am(r.K,(r.aH.Count>0?Pc(r.aV())+"  ":"")+s,
s=="BREACH"?bad:s=="LOCKED"?f1:eg,false));
}
}
string ah="",faults="",space="";
int iz=0,cz=0;
foreach(ag r in ab)if(r.ah)ah+=(ah==""?"":", ")+r.K;
foreach(J a in ad)
{
if(a.O.a_&&a.O.bo!="BREACH")faults+=(faults==""?"":", ")+a.K;
if(a.O.Out==3)space+=(space==""?"":", ")+a.K;
if(a.ay>0)iz++;
foreach(aa d in a.ap)if(!d.cP&&d.gk(I.cJ)<=0f)cz++;
foreach(aa d in a.aq)if(!d.cP&&d.gk(I.cJ)<=0f)cz++;
}
foreach(aa d in cS)
{
if(d.a9>0)iz++;
else if(!d.cP&&d.gk(I.cR)<=0f)cz++;
}
aI.Add(new am("SECURITY","",h6,true));
int li=aI.Count;
if(I.c7)aI.Add(new am("Breaches",ah==""?"none":ah,ah==""?eg:bad,false));
aI.Add(new am("Faults",faults==""?"none":faults,faults==""?eg:bad,false));
aI.Add(new am("Open to space",space==""?"none":space,space==""?eg:bad,false));
for(int i=li;i<aI.Count;i++)aI[i].aC=true;
aI.Add(new am("Locked",iz+(cb?" (lockdown)":""),iz==0?eg:f1,false));
aI.Add(new am("Held open",cz.ToString(),cz==0?eg:f1,false));
if(I.c7&&ct.Count>0)
{
aI.Add(new am("ZONES","",h6,true));
foreach(ce z in ct)
{
string s=z.eF();
aI.Add(new am(z.K+" ("+z.ab.Count+")",s,s.StartsWith("BREACH")?bad:s=="LOCKED"?f1:eg,false));
aI[aI.Count-1].aC=true;
}
}
int sec=0;
foreach(am r in aI){if(r.iF)sec=Array.IndexOf(nh,r.bi);r.sec=sec;}
return aI;
}
static readonly string[]nh={"OXYGEN","AIRLOCKS","AIR BRIDGES","VALVES","ROOMS","ZONES","SECURITY"};
void ne()
{
aG.Clear();
aG.Append(eE).Append(" v").Append(ge).Append('\n');
if(bW!="")aG.Append(bW).Append('\n');
if(fq!="")aG.Append("ERROR, still running: ").Append(fq).Append('\n');
if(aZ!="")aG.Append(aZ).Append('\n');
if(!I.bz)aG.Append("\nAirlocks: switched off in [Modules]\n");
else if(ad.Count==0)aG.Append("\nNo airlocks found.\n");
else foreach(J a in ad)
{
aG.Append('\n').Append(a.K).Append(": ").Append(a.hT).Append('\n');
bool kH=I.gn;
aG.Append("   chamber ").Append(a.p<0?"N/A":(a.p*100f).ToString("F0")+"%");
if(a.ai>=0)aG.Append(", tanks ").Append((a.ai*100.0).ToString("F0")).Append('%');
aG.Append(", ").Append(a.nu());
if(kH&&a.bH>0)aG.Append(", cycle ").Append((a.bH/6f).ToString("F0")).Append('s');
aG.Append('\n');
if(a.ak!=""&&(kH||a.ak!="idle"))aG.Append(a.aM==0?"   refill via interior door: ":"   refill: ").Append(a.ak).Append('\n');
if(a.af.Count>0)
{
float lo=1f;
foreach(bn b in a.af)lo=Math.Min(lo,b.Level());
aG.Append("   air bridge: ").Append(a.af.Count).Append(a.af.Count==1?" vent, ":" vents, ").Append(lo<0?"NOT AIRTIGHT":Pc(lo)).Append('\n');
}
aG.Append("   purge: ").Append(a.ii()).Append('\n');
string nG=a.ki();
if(nG!="")aG.Append("   ").Append(nG).Append('\n');
if(kH&&a.ab.Count>0)
{
aG.Append("   opens into room");
if(a.ab.Count>1)aG.Append('s');
aG.Append(": ");
for(int i=0;i<a.ab.Count;i++)aG.Append(i>0?", ":"").Append(a.ab[i].K);
aG.Append('\n');
}
if(a.cm!="")aG.Append("   ").Append(a.cm).Append('\n');
if(kH)aG.Append(a.og());
if(a.fz()>0)aG.Append("   automation paused ").Append((a.fz()/6+59)/60).Append(" min (override)\n");
if(kH)aG.Append("   ").Append(a.eH).Append('\n');
}
int ay=0,untagged=0;
foreach(aa d in cS){if(d.a9>0)ay++;if(!d.iU)untagged++;}
if(cS.Count>0||bm>0)
{
aG.Append("\nOther doors: ").Append(cS.Count).Append(" managed");
if(untagged>0)aG.Append(" (").Append(untagged).Append(" untagged)");
if(!I.eW)aG.Append(", auto-close off");
if(ay>0)aG.Append(", ").Append(ay).Append(" locked");
if(bm>0)aG.Append(", ").Append(bm).Append(bm==1?" block ignored":" blocks ignored");
aG.Append('\n');
}
else aG.Append('\n');
foreach(bX t in fU)
if(t.a4.Count>0&&!t.bj.Exists(a=>a.aJ)&&!t.ev())
aG.Append(t.bj[0].K).Append(t.dQ?" valve: no air moved last time, trying again soon\n":" valve: offline (is the other connector there and lined up?)\n");
if(bc.Count>0)
aG.Append("Main O2: ").Append(Pc(bJ)).Append(" in ").Append(bc.Count).Append(bc.Count==1?" tank\n":" tanks\n");
if(ab.Count>0)
{
int ok=0;
foreach(ag r in ab)if(r.eF()=="OK")ok++;
aG.Append("\nRooms: ").Append(ab.Count).Append(!I.c7?", breach sealing off":ok==ab.Count?", all OK":"").Append('\n');
foreach(ag r in ab)
if(I.gn||r.eF()!="OK")
aG.Append("   ").Append(r.K).Append(": ").Append(r.eF())
.Append(r.aH.Count>0?", "+Pc(r.aV()):", no vent").Append(" (").Append(r.a8.Count).Append(r.a8.Count==1?" door)\n":" doors)\n");
}
if(ct.Count>0&&I.gn)
{
aG.Append("\nZones:\n");
foreach(ce z in ct)
{
aG.Append("   ").Append(z.K).Append(": ").Append(z.eF()).Append(" (");
for(int i=0;i<z.ab.Count;i++)aG.Append(i>0?", ":"").Append(z.ab[i].K);
aG.Append(")\n");
}
}
bool jS=b7.Count>0||dk.Count>0;
foreach(bn b in af)if(b.Level()<0)jS=true;
if(jS)
{
aG.Append("\nSETUP WARNINGS:\n");
foreach(string w in dk)aG.Append("- ").Append(w).Append('\n');
foreach(bn b in af)
if(b.Level()<0)aG.Append("- Air bridge '").Append(b.ar.CustomName).Append("': its void isn't airtight.\n");
foreach(string w in b7)aG.Append("- ").Append(w).Append('\n');
}
int lM=Runtime.CurrentInstructionCount;
if(lM>=lu||I.Tick-jn>=360){lu=lM;jn=I.Tick;}
aG.Append("\nScript load: ").Append(lM).Append(" / ").Append(Runtime.MaxInstructionCount).Append(" (peak ").Append(lu).Append(')');
if(jp&&en>0)
aG.Append("\nPerf, last ").Append((I.Tick-gI)/6).Append(" s: ").Append(hA/en).Append(" average, ").Append(fn)
.Append(" peak; ").Append((g5/en).ToString("F3")).Append(" ms a run, ").Append((g5*6/Math.Max(1,I.Tick-gI)).ToString("F3")).Append(" ms a second");
lB=aG.ToString();
}
public class eo
{
public IMyTextSurface ck;
public bool c_=true;
public List<Status>aC=new List<Status>();
public eo(IMyTextSurface s){ck=s;}
}
public class Status
{
public int fg;
public Color C;
public bool f9;
public string Name="",bo="";
public float aV=-1f;
public float co=-1f;
public int jG=-1;
public bool a_,hf;
public int cT,dN;
public int In=-1,Out=-1;
public float dT=-1f;
int bR=-1,k1,k2,k3,k4,k5;
string n0,l0;
bool hF;
public bool mw()
{
if(bR==I.Tick)return hF;
bR=I.Tick;
int a=(int)(aV*1000f),b=(int)(co*1000f),c=jG*8+fg,
d=((((cT*8+dN)*8+In+1)*8+Out+1)*128+(int)(dT*50f)+51)*8+(a_?4:0)+(hf?2:0)+(f9?1:0),
e=(C.R*256+C.G)*256+C.B;
hF=a!=k1||b!=k2||c!=k3||d!=k4||e!=k5||Name!=n0||bo!=l0;
k1=a;k2=b;k3=c;k4=d;k5=e;n0=Name;l0=bo;
return hF;
}
public bool n8(){return f9||a_||dN!=0||In==4||Out==4;}
}
public class ax
{
public IMyLightingBlock l;
public int order,ca,ly=0,ef=0;
public bool c6,g3,di,bx;
public ax(IMyLightingBlock ir,int o,int m){l=ir;order=o;ca=m;}
}
public class bX
{
public List<J>bj=new List<J>();
public List<IMyGasTank>aP=new List<IMyGasTank>();
public List<IMyShipConnector>a4=new List<IMyShipConnector>();
public bool dQ,bM;
public int gY,b8;
public float b5;
public double jh;
public double Level()
{
double v=-1;
foreach(IMyGasTank t in aP)if(v<0||t.FilledRatio<v)v=t.FilledRatio;
return v;
}
public bool Open()
{
if(bM)return false;
foreach(IMyShipConnector c in a4)if(c.Status==MyShipConnectorStatus.Connected)return true;
foreach(IMyGasTank k in aP)if(k.Stockpile)return true;
return false;
}
public bool ev(){return dQ&&b8==0;}
public J mg(J mL)
{
foreach(J a in bj)if(a!=mL&&a.bd())return a;
return null;
}
public bool oe(J me)
{
foreach(J o in bj)
{
if(o==me||o.ae!=J.e4&&o.ae!=J.fH)continue;
if(o.hB)return false;
if(o.bA>=0&&(o.bA<me.bA||(o.bA==me.bA&&string.Compare(o.K,me.K)<0)))return false;
}
return true;
}
}
public class J
{
public string K,aT,eH="";
public bool bR,ez=true,aY,iu;
public int dL=0,iY;
public List<IMyAirVent>aH=new List<IMyAirVent>(),iB=new List<IMyAirVent>(),i4=new List<IMyAirVent>();
public List<aa>ap=new List<aa>(),aq=new List<aa>(),ac=new List<aa>();
public List<IMyGasTank>aP=new List<IMyGasTank>();
public List<ax>cx=new List<ax>(),c9=new List<ax>(),cH=new List<ax>();
public List<IMySoundBlock>eb=new List<IMySoundBlock>(),d9=new List<IMySoundBlock>(),dF=new List<IMySoundBlock>();
public List<IMySensorBlock>dG=new List<IMySensorBlock>(),cg=new List<IMySensorBlock>(),bO=new List<IMySensorBlock>();
public List<IMySensorBlock>io=new List<IMySensorBlock>();
public List<ag>ab=new List<ag>();
public List<bn>af=new List<bn>();
public int dl,aM,d3;
public int aj=0,aD=0,ay=0;
public int bH=0,dB=-1;
int[]jC=new int[2];
int aX,a5,ek,aR,e_,dV,a3;
public int dP;
int es=-1,fr=0,dt=0,cD=-1;
bool eJ,bC,bD,eX;
public const int eI=0,kp=1,j9=2,gU=3;
public int cW;
int ds,fj,fv,dS;
bool f8,gb,bB;
int dH,dR,h2,db;
float l7;
bool iC,i6,dg,gB;
public bool fo;
float cA=-1f;
double ks;
List<aa>du=new List<aa>();
public bool fX;
float iy=-1f;
public string aE=null;
public float p=-1f;
public double ai=-1;
float i5=1f,b3=0f;
bool eQ;
bool dh,lz;
float ku=-1f,hr=0f;
public bool aL=false,aJ;
bool aA;
public float aN=-1f;
float dW,gz;
double gM=-1,a7=0;
int dI,h8,fG,h4,fx,hk;
public int dA;
string cX="";
public string ak="",hT="",cm="";
public Dictionary<string,int>aQ=new Dictionary<string,int>();
public Status O=new Status();
static List<MyDetectedEntityInfo>hE=new List<MyDetectedEntityInfo>();
public J(string n,string k){K=n;aT=k;O.Name=n;}
public void Clear()
{
aH.Clear();iB.Clear();i4.Clear();
ap.Clear();aq.Clear();ac.Clear();
aP.Clear();a4.Clear();
cx.Clear();c9.Clear();cH.Clear();
eb.Clear();d9.Clear();dF.Clear();
dG.Clear();cg.Clear();bO.Clear();io.Clear();
ab.Clear();af.Clear();
dl=0;aM=0;dL=0;aY=false;
bR=false;
}
public void mu(Dictionary<string,string[]>eL)
{
string[]s;
int v;
if(eL.TryGetValue(aT,out s))
{
if(int.TryParse(s[2],out v)&&(v==1||v==2))aj=v;
if(int.TryParse(s[3],out v)&&(v==1||v==2))aD=v;
if(int.TryParse(s[4],out v))bH=v;
if(int.TryParse(s[5],out v))dB=v;
if(int.TryParse(s[6],out v))ay=v;
if(s.Length>7&&int.TryParse(s[7],out v))aJ=v==1;
if(s.Length>8)fo=s[8]=="1";
}
if(aj==0)gE();
if(aD==0)aD=aj;
if(aD!=aj&&ay==0)ex();
}
public void ny(List<string>w)
{
if(a4.Count>0&&aP.Count==0)w.Add(K+": valve but no tanks (A05)");
if(f5()&&ab.Count==0)
w.Add(K+": refill source has no room (A08)");
var sb=new StringBuilder();
eh(sb,aH.Count,"vent");
eh(sb,aP.Count,"tank");
eh(sb,ap.Count,"interior");
eh(sb,aq.Count,"exterior");
eh(sb,ac.Count,"purge door");
eh(sb,dl,"screen");
eh(sb,cx.Count+c9.Count+cH.Count,"light");
eh(sb,eb.Count+d9.Count+dF.Count,"sound");
eh(sb,dG.Count+cg.Count+bO.Count+io.Count,"sensor");
eh(sb,aM,"intake");
eh(sb,af.Count,"air bridge");
int hb;
d3=jo(out hb);
if(d3>0){sb.Append(", ").Append(d3).Append(d3==1?" hangar door (":" hangar doors (").Append(hb).Append(" blocks)");}
eH=sb.Length>0?sb.ToString():"no parts";
de(aQ,w,K,"vent",aH.Count);
de(aQ,w,K,"tank",aP.Count);
de(aQ,w,K,"interior door",ap.Count);
de(aQ,w,K,"exterior door",aq.Count);
de(aQ,w,K,"purge door",ac.Count);
de(aQ,w,K,"screen",dl);
de(aQ,w,K,"light",cx.Count+c9.Count+cH.Count);
de(aQ,w,K,"sound block",eb.Count+d9.Count+dF.Count);
de(aQ,w,K,"sensor",dG.Count+cg.Count+bO.Count);
de(aQ,w,K,"intake",aM);
de(aQ,w,K,"air bridge",af.Count);
if(ap.Count==0)w.Add(K+": no interior door (A01)");
if(aq.Count==0&&ac.Count==0)w.Add(K+": no exterior door (A02)");
if(aH.Count==0)w.Add(K+": no chamber vent, interlock only (A03)");
if(aM>0&&aP.Count==0)w.Add(K+": intake but no tank (A04)");
if(dL>0&&cg.Count+bO.Count==0)w.Add(K+": (home) needs sensors (A06)");
if(af.Count>0&&af.Count<2*aM)
w.Add(K+": use 2 bridge vents per intake (A07)");
lj(cx);lj(c9);lj(cH);
}
List<IMyDoor>dc=new List<IMyDoor>();
int jo(out int mV)
{
dc.Clear();
foreach(aa d in ap)if(d.aB is IMyAirtightHangarDoor)dc.Add(d.aB);
foreach(aa d in aq)if(d.aB is IMyAirtightHangarDoor)dc.Add(d.aB);
mV=dc.Count;
int kD=0;
while(dc.Count>0)
{
kD++;
List<IMyDoor>q=new List<IMyDoor>{dc[dc.Count-1]};
dc.RemoveAt(dc.Count-1);
for(int i=0;i<q.Count;i++)
for(int j=dc.Count-1;j>=0;j--)
if(nj(q[i],dc[j])){q.Add(dc[j]);dc.RemoveAt(j);}
}
return kD;
}
static bool nj(IMyDoor a,IMyDoor b)
{
int o=0,n=0;
Ax(a.Min.X,a.Max.X,b.Min.X,b.Max.X,ref o,ref n);
Ax(a.Min.Y,a.Max.Y,b.Min.Y,b.Max.Y,ref o,ref n);
Ax(a.Min.Z,a.Max.Z,b.Min.Z,b.Max.Z,ref o,ref n);
return o==3||(o==2&&n==1);
}
static void Ax(int a0,int a1,int b0,int b1,ref int o,ref int n)
{
int lo=Math.Max(a0,b0),hi=Math.Min(a1,b1);
if(lo<=hi)o++;
else if(lo-hi==1)n++;
}
public string nu()
{
int gS=0;
foreach(aa d in ap)if(!(d.aB is IMyAirtightHangarDoor))gS++;
foreach(aa d in aq)if(!(d.aB is IMyAirtightHangarDoor))gS++;
string s=gS>0?gS.ToString():"";
if(d3>0)s+=(s==""?"":" + ")+d3+" hangar";
if(ac.Count>0)s+=(s==""?"":" + ")+ac.Count+" purge";
return s==""?"no doors":"doors "+s;
}
static void lj(List<ax>L)
{
List<ax>gP=new List<ax>();
foreach(ax r in L)if(r.order>=0)gP.Add(r);
gP.Sort((x,y)=>x.order.CompareTo(y.order));
int n=0;
for(int i=0;i<gP.Count;i++){if(i>0&&gP[i].order!=gP[i-1].order)n++;gP[i].ly=n;}
foreach(ax r in gP)r.ef=n+1;
}
static void eh(StringBuilder sb,int n,string eq)
{
if(n==0)return;
if(sb.Length>0)sb.Append(", ");
sb.Append(n).Append(' ').Append(eq);
if(n>1)sb.Append('s');
}
void gE()
{
mP();
if(gg(ap))aj=1;
else if(gg(aq))aj=2;
else if(he(aq)&&!he(ap))aj=1;
else if(he(ap)&&!he(aq))aj=2;
else aj=(p<0f||p>=0.5f)?1:2;
}
static bool gg(List<aa>d){return!eD(d);}
static bool he(List<aa>d)
{
if(d.Count==0)return false;
foreach(aa x in d)if(x.Enabled)return false;
return true;
}
List<aa>gG=new List<aa>();
List<aa>ev()
{
if(ac.Count>0)return ac;
gG.Clear();
foreach(aa d in aq)if(!d.ht)gG.Add(d);
return gG;
}
bool fB(){return aH.Count>0&&aP.Count>0&&ev().Count>0;}
bool cB(){return I.bb>0&&aH.Count>0&&aP.Count>0&&ev().Count>0;}
bool f5()
{
if(!I.fe||aM>0||aP.Count==0||aH.Count==0||ap.Count==0)return false;
foreach(aa d in ap)if(d.gJ)return false;
return true;
}
bool hP()
{
float lv=-1f;
foreach(aa d in ap)foreach(ag r in d.ab){float x=r.aV();if(x>=0f&&(lv<0f||x<lv))lv=x;}
if(lv<0f&&iB.Count>0)lv=i5;
return lv>=0f&&lv<I.gf;
}
public bool n9(){return fo||bd()&&dg||cp!=null&&cp.dg;}
bool kj(){return ai>I.bq||fo&&ai>I.bG+0.01;}
public bool bZ(){return I.cC<0f||I.cC>I.bZ||aA;}
public float kc(){return cA>0f?cA:I.d5;}
bool ep(){return I.bb>0&&(dB==-1?I.bb==2:dB==1);}
public int fz(){return es>I.Tick?es-I.Tick:0;}
bool jr(){return fz()>0;}
public string ii()
{
if(I.bb==0)return "off (Custom Data)";
if(!cB())
return aH.Count==0||aP.Count==0?"needs a chamber vent and tank":"off (no usable Ext or purge door)";
return(ep()?"auto":"manual")+(ac.Count>0?", via purge door":", via exterior door");
}
public List<J>b9=new List<J>(),e2=new List<J>();
public J bg;
public bX set;
public List<IMyShipConnector>a4=new List<IMyShipConnector>();
float d4=-1f;
public int bA=-1;
public const int cn=0,cZ=1,eT=2,cG=3,hG=4,hs=5,iQ=6,hW=7,
e4=8,fH=9,g_=10,g8=11,fF=12;
public int ae;
int dX;
J join;
void Go(int s,int t=-1)
{
ae=s;dX=t;
aX=ek=a5=aR=dt=0;
iy=p;
bA=-1;
}
public bool b2(){return ae<=cG;}
bool eP(){return ae>=e4&&ae<=g8;}
public int az{get{return b2()?0:ae==hG?1:ae==hs?2:eP()?3:ae==fF?5:4;}}
public int ba{get{return ae==cZ||ae==eT?dX:-1;}}
public int hw{get{return ae==cG?dX:-1;}}
public J cp{get{return ae==eT?join:null;}}
public bool hB{get{return ae==fH;}}
public bool bd(){return eP()||ae==hG&&cW==j9;}
J eZ(){return set.mg(this);}
bool iH(bool hv)
{
return az==0&&i6&&!aJ&&ay==0&&!jr()&&!bB&&cp==null&&dI==0
&&!set.Open()&&fB()&&I.bb>0&&b3<=0.01f&&(!hv||ep());
}
void kO(bool hv)
{
float to=aN>=0f?aN:I.bG;
foreach(J o in b9)
if(o.iH(hv)&&(e2.Contains(o)||o.co()>to+0.005))o.kV(this);
}
public void kV(J by){Go(eT,I.f2);join=by;}
bool ky()
{
double mU=dP==1?a7:0;
foreach(J o in e2)
if(o.bd()&&(o.dP==1||o.hB))mU+=o.a7>0?o.a7:a7;
double to=aN>=0f?aN:I.bG,bi=ai-mU;
if(bi<=to)return true;
if(bi-a7<to)foreach(J o in e2)if(o.bd()&&o.a7>0&&o.a7<a7)return true;
return false;
}
public string ki()
{
if(cp!=null)return "joining "+cp.K+"'s purge in "+((ba+5)/6)+" s";
if(!bd())return "";
string s="";
foreach(J o in b9)if(o.bd()&&o.bg==bg)s+=(s==""?"":", ")+o.K;
return s==""?"":"tandem purge with "+s;
}
public void my(int eV)
{
if(eV>0&&ay==0)Go(cn);
bool b_=ay>0;
ay=eV;
if(eV==0&&b_&&aD!=aj)ex();
}
public string bU(string aK,bool hn)
{
if(aK=="test lights")
{
iC=false;
foreach(ax r in cx)if(r.order>=0)iC=true;
dR=iC?Ticks(3f*I.fK[0]):18;
return null;
}
if(aK=="maint on")
{
aJ=true;Go(cn);bC=false;
dI=0;aA=false;cm="";
return null;
}
if(aK=="maint off")
{
if(!aJ)return null;
aJ=false;aE=null;bD=false;
gE();
if(p>=0f)aj=p>=0.5f&&!(b3>0.01f&&Math.Abs(p-b3)<0.05f)?1:2;
aD=aj;
if(aj==2&&b3>0.01f)df();else bL(aj==1);
return null;
}
if(aJ)return K+" is in maintenance. Run '"+K+" maint off' first.";
if(hn)
{
es=-1;
cm=dI>0?"tank test canceled":"";
dI=0;aA=false;
}
if(bd()&&dg||cp!=null&&cp.dg)fo=true;
ai=co();
a3=0;
if(b2())Go(cn);
if(aK=="refill"||aK.StartsWith("refill to "))
{
if(aP.Count==0||(aM==0&&!f5()&&a4.Count==0))return K+": refill needs a tank, and a valve, an intake, or a chamber vent and interior door.";
cA=-1f;
if(aK!="refill")
{
float to;
if(!float.TryParse(aK.Substring(10).TrimEnd('%'),out to))return K+": 'refill to' needs a number, e.g. refill to 80.";
to=MathHelper.Clamp(to,0f,100f)/100f;
if(to>=I.bq)return K+": "+Pc(to)+" is at or above start_above ("+Pc(I.bq)+"), so auto-purge would vent it again.";
cA=to;
}
if(ai>=kc()-0.005){cA=-1f;return K+": tanks already at "+Pc(ai)+".";}
aA=true;
d4=-1f;set.b8=0;
return I.cC>=0f&&I.cC<=I.bZ?K+": refilling, though main O2 is at "+Pc(I.cC)+", below main_reserve.":null;
}
if(aK=="autopurge"||aK=="autopurge on"||aK=="autopurge off")
{
if(I.bb==0)return K+": purge is off in Custom Data.";
bool on=aK=="autopurge"?!ep():aK=="autopurge on";
dB=on?1:0;
if(!on){fo=false;if(eP())h9();}
return null;
}
if(aK=="override")
{
ay=0;iu=true;
aE=null;bD=false;
es=I.Tick+I.ic;
bC=true;
if(b2()&&aj==1&&!eX){Open(1,true);bC=false;return null;}
aD=1;
ex();
return null;
}
if(aK=="force int"||aK=="force ext")
{
int t=aK=="force int"?1:2;
ay=0;iu=true;Go(cn);aE=null;bD=false;bC=false;
aj=aD=t;
Open(t,false);
return null;
}
if(ay>0)return K+" is locked"+(ay==2?" (room breach)":"")+". Unlock it, or use force / override.";
bool hL=aK.EndsWith(" solo");
if(hL)aK=aK.Substring(0,aK.Length-5);
if(aK=="purge"||aK=="purge once"||aK.StartsWith("purge to ")||aK=="test tanks")
{
if(!cB())return K+": can't purge ("+ii()+").";
if(set.Open())return K+": can't purge while its valve is locked or its tanks are on Stockpile. The purge would drain the main loop.";
if(bB)return K+": someone is in the chamber.";
if(b3>0.01f)return K+": can't purge, the outside isn't vacuum.";
if(!b2())return K+": busy, try again when it's idle.";
J cM=eZ();
if(cM!=null&&(hL||aK=="test tanks"))return K+": "+cM.K+" is purging the shared tank.";
if(cM!=null&&aK!="purge once")
{
dY(false,cM.aN);
bg=cM.bg;
return null;
}
float to=-1f;
if(aK.StartsWith("purge to "))
{
if(!float.TryParse(aK.Substring(9).TrimEnd('%'),out to))return K+": 'purge to' needs a number, e.g. purge to 30.";
to=MathHelper.Clamp(to,0f,100f)/100f;
}
float b5=to>=0f?to:I.bG;
if(aK!="purge once"&&aK!="test tanks"&&ai<=b5+0.005)
return K+": tanks at "+Pc(ai)+", already at or below "+Pc(b5)+". Nothing to purge.";
if(aK=="test tanks")
{
if(aM==0)return K+": the tank test needs an intake ('Airlock Intake: "+K+"').";
dI=1;h8=I.Tick;
dW=Math.Max(0f,I.ei-0.02f);
to=dW;
if(ai<=to){Go(cn);bg=this;return null;}
}
dY(aK=="purge once",to);
bg=this;
if(!hL&&aK!="purge once")kO(false);
return null;
}
int tg=aK=="int"?1:aK=="ext"?2:(aD==1?2:1);
aE=null;bC=false;
if(eP())h9();
if(ae==fF){Go(cn);cW=eI;bL(true);}
if(b2()&&tg==aj&&!bD)
{
Open(aj,true);
return null;
}
bD=false;
aD=tg;
ex();
return null;
}
void ex()
{
Go(hG);
e_=I.Tick;
du.Clear();
cW=aD==2&&I.g2&&cB()&&ai>I.bG&&(b3<=0.01f||eQ)?kp:eI;
}
void dY(bool nZ,float to=-1f)
{
eJ=nZ;
fo=false;
aN=to;
dA=0;gM=-1;
dP=aj;
dg=false;
du.Clear();
foreach(aa d in aj==1?ap:aq)if(!d.cP&&d.nF)du.Add(d);
Go(hG);
cW=j9;
}
void h9()
{
Go(cn);cW=eI;
du.Clear();
}
void mP()
{
p=-1f;
foreach(IMyAirVent v in aH)
{
float x=v.CanPressurize?v.GetOxygenLevel():0f;
if(p<0f||x<p)p=x;
}
i5=1f;
foreach(IMyAirVent v in iB)i5=Math.Min(i5,v.CanPressurize?v.GetOxygenLevel():0f);
b3=0f;
eQ=false;
foreach(IMyAirVent v in i4)
{
float l=v.GetOxygenLevel();
b3=Math.Max(b3,l);
eQ|=l>0.01f&&!v.CanPressurize;
}
if(aj==2&&(b2()?p<=0f:aD==1&&p<b3))p=b3;
ai=co();
fX=!eD(ap);
bool eB=i6=!fX&&eD(aq)&&eD(ac);
bool j1=false;
foreach(IMyAirVent v in aH)if(!v.CanPressurize)j1=true;
ds=(eB&&j1&&aH.Count>0)?ds+1:0;
if(dH>0){dH--;ds=0;}
if(ds>=I.fR)eX=true;
else if(!j1)eX=false;
}
double co()
{
double v=-1;
foreach(IMyGasTank t in aP)if(v<0||t.FilledRatio<v)v=t.FilledRatio;
return v;
}
static bool eD(List<aa>d)
{
foreach(aa x in d)if(!x.cP)return false;
return true;
}
void mB()
{
f8=gb=bB=false;
bool fY=false;
fj=iG(cg)?fj+1:0;
fv=iG(bO)?fv+1:0;
if(fj>0||fv>0)fY=true;
foreach(IMySensorBlock s in dG)
{
hE.Clear();
s.DetectedEntities(hE);
foreach(MyDetectedEntityInfo e in hE)
if(e.Type==MyDetectedEntityType.CharacterHuman||e.Type==MyDetectedEntityType.CharacterOther)bB=true;
}
if(bB)fY=true;
dS=fY?0:dS+1;
f8=fj>=I.iV;
gb=fv>=I.iV;
}
static bool iG(List<IMySensorBlock>L)
{
foreach(IMySensorBlock s in L)if(s.IsActive)return true;
return false;
}
public void iZ(bool el)
{
mP();
if(aj==0){gE();aD=aj;}
mB();
if(fr>0)fr--;
if(dV>0)dV--;
if(ai<0||aJ){aL=false;aA=false;cA=-1f;}
else if(!aL&&(ai<=I.ei||aA))aL=true;
else if(aL&&ai>=kc()){aL=false;aA=false;cA=-1f;}
if(fo&&ai<=I.bG+0.01)fo=false;
ak="";
gB=false;
if(aJ)return;
if(ay>0){j7();return;}
bool lw=ae==cn||ae==cG;
if((b2()||ae==fF||(dg&&bd()))&&!jr()&&fr==0)
{
if(gb&&!f8&&!(bB&&aj==1))
{
if(lw&&aj==2)Open(2,true);else bU("ext",false);
}
else if(f8&&!gb)
{
if(lw&&aj==1)Open(1,true);else bU("int",false);
}
else if(lw&&dL>0&&aj!=dL&&dS>=I.go&&(cg.Count+bO.Count)>0
&&!(dL==2&&bB))
{
dS=0;
bU(dL==1?"int":"ext",false);
}
}
if(b2())n_();
if(b2())nQ();
else if(ae==hG)nM();
else if(ae==hs)nY();
else if(eP())dN();
else if(ae==fF)n4();
else n1();
if(f5())
ak=az==5?(i8()?"paused, room open":"REFILLING"):aL&&!bZ()?"paused, main O2 low":hw>=0?"starting":!aL?"idle":hP()?"paused, room low on air":"waits for the airlock to idle";
}
void n_()
{
if(i6)a3++;
else{a3=0;if(ae==cZ||ae==eT)Go(cn);}
if(ae==eT)
{
if(!join.bd())Go(cn);
else if(dX>0)dX--;
else{float to=join.aN;J l=join.bg;bool au=join.dg;dY(false,to);bg=l;dg=au;}
return;
}
J ie=eZ();
float nI=ie==null?0f:ie.aN>=0f?ie.aN:I.bG;
if(ie!=null&&ie.dg&&iH(true)&&a3>=I.bF&&(fo||ai>nI+0.01&&ai-a7>=nI))
{
kV(ie);
return;
}
bool eN=ep()&&cB()&&!set.Open()&&!jr()&&!bB&&b3<=0.01f&&kj()&&a3>=I.bF&&ie==null;
if(ae!=cZ&&eN)Go(cZ,I.f2);
else if(ae==cZ&&!eN)Go(cn);
if(ae==cZ)
{
if(dX>0){dX--;return;}
dY(false);bg=this;dg=true;kO(true);
return;
}
if(ai>d4+0.05f)d4=-1f;
bool gw=f5()&&aL&&bZ()&&!set.ev()&&(d4<0f||ai<d4-0.05f||aA)&&aj==1&&i6&&!jr()&&!bB&&dI==0
&&(a3>=I.bF||aA)&&ie==null&&!hP();
if(ae==cn&&gw)Go(cG,I.f2);
else if(ae==cG&&!gw)Go(cn);
if(ae==cG)
{
if(dX>0)dX--;
else{aD=1;Go(fF);ks=ai;}
}
}
void nQ()
{
List<aa>lD=aj==1?ap:aq;
aS(aj==1?aq:ap);
aS(ac);
cD=-1;
if(bD)aS(lD);
else
foreach(aa d in lD)
{
d.Enabled=true;
if(aj==2&&iX(lD))d.cE=0;
int bi=I.eW?d.ig(I.cJ):-1;
if(bi>=0&&(cD<0||bi<cD))cD=bi;
}
h3();
}
void h3()
{
if(aj==2&&b3>0.01f){dH=12;return;}
foreach(IMyAirVent v in aH)
if(!v.Enabled){v.Depressurize=aj==2;v.Enabled=true;dH=12;}
}
void j7()
{
aS(ap);aS(aq);aS(ac);
h3();
}
static void aS(List<aa>L){foreach(aa d in L)d.aS();}
void nM()
{
if(iX(aq)|iX(ac)){aX=0;return;}
aX++;
bool na=g1(ap)&g1(aq)&g1(ac);
if(!na)
{
ek=0;
float r=j8(ap)+j8(aq)+j8(ac);
if(aX==1||Math.Abs(r-l7)>0.002f){l7=r;h2=0;}
else if(++h2>=18)aE="DOOR STUCK";
return;
}
if(++ek<3){dt=0;return;}
dM(ap);dM(aq);dM(ac);
if(!cQ(ap)||!cQ(aq)||!cQ(ac)){dt=0;return;}
if(++dt<I.hY)return;
if(aE=="DOOR STUCK")aE=null;
if(cW==j9){Go(e4);return;}
Play(eb);
Play(aD==1?d9:dF);
if(cW==kp&&ac.Count==0){hI(false);return;}
Go(cW==kp?iQ:hs);
}
static float j8(List<aa>d)
{
float r=0f;
foreach(aa x in d)r+=x.aB.OpenRatio;
return r;
}
static bool g1(List<aa>d)
{
bool gs=true;
foreach(aa x in d)
{
if(x.cP)continue;
gs=false;
x.Enabled=true;
if(x.Status!=DoorStatus.Closing)x.aB.CloseDoor();
}
return gs;
}
static void dM(List<aa>d){foreach(aa x in d)if(x.cP)x.Enabled=false;}
static bool cQ(List<aa>d)
{
foreach(aa x in d)if(!x.mQ)return false;
return true;
}
bool j2(List<aa>a,List<aa>b,List<aa>c)
{
if((a==null||cQ(a))&&(b==null||cQ(b))&&(c==null||cQ(c)))return true;
df();
Go(hG);
return false;
}
void df(){foreach(IMyAirVent v in aH){if(v.Depressurize)v.Depressurize=false;if(v.Enabled)v.Enabled=false;}}
bool iX(List<aa>L)
{
if(!iG(io))return false;
bool cz=false;
foreach(aa d in L)if(!d.cP){d.Open();cz=true;}
gB|=cz;
return cz;
}
static void Play(List<IMySoundBlock>s){foreach(IMySoundBlock x in s)x.Play();}
void bL(bool gR)
{
foreach(IMyAirVent v in aH)
{
if(!v.Enabled){v.Enabled=true;dH=12;}
if(v.Depressurize==gR)v.Depressurize=!gR;
}
}
bool f6()
{
if(Math.Abs(p-iy)>0.005f){iy=p;aR=0;}
else aR++;
return aR>=I.em;
}
void nY()
{
aX++;
dM(ap);dM(aq);dM(ac);
if(!j2(ap,aq,ac))return;
if(aH.Count==0){hI(false);return;}
float b5=aD==1?i5:b3;
if(aX==1)lz=b5>0.01f&&p>b5+0.02f;
dh=b5>0.01f&&!lz;
bL(dh);
if(dh&&eX){aE="BREACH";hI(true);return;}
bool ok=dh?p>=Math.Min(b5,I.lm):p<I.kq||p<=b5;
a5=ok?a5+1:0;
bool hx=f6();
int fl=aX;
int k_=jC[dh?1:0];
bool mx=k_>0&&fl>=Math.Max(I.em,2*k_);
if(a5>=I.gx||ok&&lz)
{
hI(false);
}
else if(hx||mx)
{
aE=h_(true)??"PRESSURE FAULT";
hI(true);
}
}
void n1()
{
aX++;
dM(ap);dM(aq);
if(!j2(ap,aq,null))return;
if(eQ)df();else bL(false);
if(ae==iQ)
{
foreach(aa d in ac)d.Open();
a5=p<I.kq||eQ&&p<=b3+0.02f?a5+1:0;
if(a5>=3)Go(hW);
else if(f6()){Go(hW);cW=eI;}
}
else
{
if(iX(ac)||!g1(ac)){ek=0;return;}
if(++ek<3)return;
dM(ac);
if(cW==kp)hI(false);
else Go(hs);
}
}
void dN()
{
aX++;
dM(ap);
List<aa>cu=ev();
ec.Clear();
foreach(aa d in aq)if(!cu.Contains(d))ec.Add(d);
foreach(aa d in ac)if(!cu.Contains(d))ec.Add(d);
dM(ec);
if(!j2(ap,ec,null))return;
if(ae==e4||ae==fH)
{
aS(cu);
if(!cQ(cu)){df();return;}
}
if(ae==e4)
{
if(set.Open()||!eJ&&ky()){gQ();return;}
if(p>=I.lm){Go(g_);return;}
if(bA<0)bA=I.Tick;
if(!set.oe(this)){bL(false);aR=0;iy=p;return;}
Go(fH);
gM=ai;
}
if(ae==fH)
{
bL(true);
a5=p>=I.lm?a5+1:0;
if(a5>=3)
{
double fc=Math.Max(0,gM-ai);
a7=a7>0?Math.Min(a7,fc):fc;
Go(g_);
}
else if(f6())
{
if(p>0.3f)Go(g_);
else gQ();
}
}
else if(ae==g_)
{
bL(false);
foreach(aa d in cu)d.Open();
a5=p<I.kq?a5+1:0;
if(a5>=3){Go(g8);dA++;}
else if(f6()){aE="PURGE FAULT";eJ=true;Go(g8);}
}
else if(ae==g8)
{
if(iX(cu)||!g1(cu)){ek=0;return;}
if(++ek<3)return;
dM(cu);
if(eJ)gQ();
else Go(e4);
}
}
List<aa>ec=new List<aa>();
void n4()
{
aS(aq);aS(ac);
if(!cQ(aq)||!cQ(ac)){jI();return;}
foreach(aa d in ap)d.Open();
if(i8()){df();aR=0;return;}
bL(false);
if(ai-ks>0.01){ks=ai;aR=0;}
if(++aR>=180)d4=(float)ai;
if(!aL||hP()||!bZ()||aR>=180)jI();
}
bool i8()
{
foreach(ag r in ab)foreach(aa d in r.a8)if(!d.cP&&!ap.Contains(d)&&!aq.Contains(d))return true;
return false;
}
void jI()
{
Go(cn);cW=eI;aj=aD=1;
a3=0;aA=false;
bL(true);
}
void gQ()
{
a3=0;
cW=eI;
if(aE!=null)du.Clear();
if(dP==1)
{
aD=1;cW=gU;
Go(hs);
e_=I.Tick;
}
else
{
aj=aD=2;Go(cn);
Open(2,false);
kR();
}
}
void hI(bool mK)
{
aj=aD;
Go(cn);
a3=0;
fr=I.fC;
bC=false;
if(!mK)
{
if(cW!=gU){bH=jC[dh?1:0]=I.Tick-e_;db=Math.Max(db,bH);}
dV=(int)Math.Ceiling(I.hg*I.dU[0]*6f);
if(aj==2&&b3>0.01f)df();
Open(aj,cW!=gU);
kR();
cW=eI;
aE=null;
return;
}
du.Clear();
cW=eI;
if(aj==1&&!(p>=0f&&p>=i5-0.1f)){bD=true;return;}
Open(aj,false);
}
void kR()
{
foreach(aa d in du)d.Open();
du.Clear();
}
void Open(int s,bool k8)
{
bD=false;
foreach(aa d in s==1?ap:aq)
{
d.Enabled=true;
if(k8&&(d.ca==1||(d.ca==0&&I.jb)))d.Open();
}
}
string h_(bool hx)
{
if(ai<0||p<0f||ae!=hs)return null;
if(!hx&&aR<12)return null;
if(!dh&&p>0.01f&&ai>=0.99)return "TANKS FULL";
if(dh&&p<0.99f&&ai<=0.01)return "TANKS EMPTY";
return null;
}
public void e6(string s)
{
if(ak==""||s=="REFILLING")ak=s;
}
public void mR()
{
bool mh=az==2||az==3||az==4;
if(mh&&p>=0f&&ku>=0f)
{
float d=p-ku;
hr=hr*0.7f+d*0.3f;
}
else hr=0f;
ku=p;
string tf=h_(false);
int nL=-1;
if(I.jU&&az==2&&tf==null&&p>=0f&&Math.Abs(hr)>0.0005f)
{
float hc=((dh?1f:0f)-p)/hr;
if(hc>0f&&hc<3600f)nL=(int)Math.Ceiling(hc/6f);
}
bool i_=az==0&&gg(aj==1?ap:aq);
string an,b6;
bool aO=false;
if(aJ){an=b6="MAINTENANCE";}
else if(ay>0){an=b6=ay==2?"LOCKED (BREACH)":"LOCKED";}
else if(aE!=null){an=b6=aE;aO=true;}
else if(eX&&az!=3&&az!=4){an=b6="BREACH";aO=true;}
else if(tf!=null){an=b6=tf;aO=true;}
else if(gB){an=b6="DOORWAY BLOCKED";}
else if(ba>=0){an=b6="PURGE IN "+Math.Max(1,(ba+5)/6)+"s";}
else if(hw>=0){an=b6="REFILL IN "+Math.Max(1,(hw+5)/6)+"s";}
else if(bC){an=b6="OVERRIDE";}
else if(az==3){an=b6="PURGING";}
else if(az==5){an=b6="REFILLING (DOOR)";}
else if(az==4){an=b6="DEPRESSURIZING";}
else if(az==1){an=b6="SEALING";}
else if(az==2){an=b6=dh?"PRESSURIZING":"DEPRESSURIZING";}
else if(i_)
{
b6=aj==1?"OPEN - INTERIOR":"OPEN - EXTERIOR";
an=I.fZ?b6:"OPEN";
}
else if(bD){an=b6="LOCKED - CHECK PRESSURE";}
else if(set.bM){an=b6="REFILLING (VALVE)";}
else if(ak=="REFILLING"){an=b6="REFILLING (INTAKE)";}
else if(I.bb>0&&cB()&&kj()&&set.Open()){an=b6=set.a4.Count>0?"VALVE OPEN - NO PURGE":"STOCKPILE ON - NO PURGE";}
else if(I.bb>0&&!ep()&&cB()&&kj()){an=b6="TANKS HIGH";}
else if(p<0f){an=b6=aj==1?"INTERIOR":"EXTERIOR";}
else{an=b6=p>=0.5f?"PRESSURIZED":"DEPRESSURIZED";}
O.bo=an;
hT=b6;
O.a_=aO;
O.aV=p;
O.co=(float)ai;
O.jG=nL;
O.cT=!fB()?0:I.bb==0?3:ep()?1:2;
O.dN=aO||aJ?0:ba>=0?1:az==3?2:ak=="REFILLING"||hw>=0||set.bM?3:0;
O.hf=aO&&an=="BREACH";
O.In=kU(1,aO);
O.Out=kU(2,aO);
O.dT=ba>=0?1f:az==0&&ep()&&cB()&&!set.Open()&&kj()&&i6&&!jr()&&!bB&&b3<=0.01f
?Math.Min(1f,(float)a3/Math.Max(1,I.bF)):-1f;
if(!aJ)m6(aO,O.hf,i_&&aj==2);
lL();
}
void lL()
{
if(dI==0)return;
if(dI==1)
{
bool mN=false;
foreach(J o in b9)if((o.bd()&&o.bg==this)||o.cp==this||(o.az==2&&o.bg==this&&o.cW==gU))mN=true;
if(az!=0||mN)
{
cm="tank test: purging "+Pc(ai)+" -> "+Pc(dW)+(az==2?", repressurizing chamber":"");
return;
}
if(ai>dW+0.02)
{
dI=0;
cm="tank test FAILED: purge stopped at "+Pc(ai)+(aE!=null?" ("+aE+")":" (too little in the tanks to fill the chamber?)");
return;
}
dI=2;aA=true;fG=I.Tick;gz=(float)ai;
h4=I.Tick-h8;hk=I.Tick;
fx=dA;
cX="";
foreach(J o in b9)
if(o.bg==this&&o.dA>0){fx+=o.dA;cX+=", "+o.K+" "+o.dA;}
if(cX!="")cX=": "+K+" "+dA+cX;
}
if(ai>gz+0.005){gz=(float)ai;fG=I.Tick;}
if(!aL&&ai>=I.d5-0.005)
{
dI=0;
cm="tank test PASSED: purge "+nB(h4)+" ("+fx+" rounds"+cX+"), refill "+nB(I.Tick-hk)+", now "+Pc(ai);
return;
}
if(I.Tick-fG>360)
{
dI=0;aA=false;
cm="tank test FAILED: refill stalled at "+Pc(ai)+" ("+(ak==""?"no intake running":ak)+")";
return;
}
cm="tank test: refilling "+Pc(ai)+" -> "+Pc(I.d5)+" ("+ak+")";
}
static string nB(int hc)
{
int sec=hc/6;
return sec>=60?sec/60+" min "+sec%60+" s":sec+" s";
}
public string og()
{
return "   [diag] state "+ae+", side "+aj+" -> "+aD
+(aJ?", maintenance":"")+(ay>0?", locked "+ay:"")+(bD?", blocked":"")+(eX?", breach":"")
+"\n   [diag] timers: phase "+aX/6+" s, stall "+aR/6+" s, ok "+a5+", lock "+dt+", idle "+a3/6+" s"
+(ba>=0?", purge countdown "+ba/6+" s":"")+(fz()>0?", override pause":"")
+"\n   [diag] refill "+(aL?"wanted":"not wanted")+(aA?" (forced)":"")
+", purge target "+Pc(aN>=0f?aN:I.bG)+", rounds "+dA
+(b9.Count>0?", shares a tank with "+b9.Count+(bd()?(hB?", filling":bA>=0?", waiting to fill":", firing")+(bg!=null?", led by "+bg.K:""):""):"")
+"\n   [diag] chamber "+p.ToString("F3")+", rate "+(hr*6f).ToString("F3")+"/s, ship side "+i5.ToString("F2")
+", space side "+b3.ToString("F2")+", last cycle "+(bH/6f).ToString("F1")+" s, lights "+(kF()?"simple":"full")+"\n";
}
int kU(int s,bool aO)
{
List<aa>L=s==1?ap:aq;
if(L.Count==0)return-1;
if(ay>0||(aO&&aD==s))return 4;
if(gg(L))return s==2?3:2;
foreach(aa d in L)if(d.Enabled)return 1;
return 0;
}
bool kF(){int c=Math.Max(bH,db);return c<I.gt*6f;}
void m6(bool aO,bool fs,bool et)
{
if(aO)dR=0;
bool nc=dR>0||ba>=0||bd(),m8=dR>0||ak=="REFILLING"||hw>=0||set.bM;
for(int s=0;s<3;s++)
{
List<ax>L=s==0?cx:s==1?c9:cH;
jv(L,nc,m8);
Color c=I.ko;
int k=dR>0?2:nP(s,aO,fs,et,out c);
no(L,c,k,dR>0?!iC:kF(),s==0&&et&&!aO&&dR==0);
}
if(dR>0)dR--;
}
int nP(int s,bool aO,bool fs,bool et,out Color c)
{
bool mH=s==0||(aj==s&&!bD);
c=s>0?(mH?I.hJ:I.eC):(p<0f?aj==1:p>=0.5f)?I.fQ:I.jl;
if(aO){c=fs?I.hN:I.kI;return fs?5:4;}
if(et&&s!=1){c=I.iW;return cD<0?0:cD<=12?7:6;}
if(ay>0){if(s>0)c=I.eC;return 0;}
int e3=az==3?8:az==5?9:az==1||ba>=0||hw>=0?1:az>=2?2:0;
if(e3==0)return mH&&dV>0?3:0;
if(s>0&&((az==3||az==4||ba>=0)?s!=2:aD!=s)){c=I.eC;return 0;}
c=az==3?I.iS:az==5?I.hy:I.ko;
return e3;
}
static void jv(List<ax>L,bool nc,bool m8)
{
foreach(ax r in L)
if(r.di&&nc)mM(r,I.iS,8,false);
else if(r.bx&&m8)mM(r,I.hy,9,false);
else if((r.di||r.bx)&&r.l.Enabled)r.l.Enabled=false;
}
static void no(List<ax>L,Color c,int c8,bool fm,bool c6=false)
{
foreach(ax r in L)
{
if(r.di||r.bx)continue;
if(c6&&r.c6)gF(r.l,I.iK,0f,0f,0f);
else mM(r,c,c8,fm);
}
}
static void mM(ax r,Color c,int c8,bool fm)
{
float iv=0f,jF=50f,jY=0f;
bool gT=r.ca==1||(r.ca==0&&fm);
if(c8==5)iv=0.3f;
else if(c8==4){iv=I.a_[0];jF=I.a_[1];}
else if(c8==6)iv=1f;
else if(c8==7)iv=0.4f;
else if(c8==3){iv=I.dU[0];jF=I.dU[1];}
else if(c8>=8)
{
float[]pp=c8==8?I.kQ:I.jE;
iv=pp[0];jF=pp[1];
if((r.di||r.bx)&&r.order>=0&&r.ef>0)jY=100f*r.ly/r.ef;
}
else if(c8==1||c8==2)
{
if(gT)iv=1f;
else if(r.order>=0&&r.ef>0)
{
float[]ch=c8==1?I.h1:I.fK;
iv=ch[0];jF=ch[1];
jY=100f*r.ly/r.ef;
}
else
{
float[]bl=c8==1?I.jN:I.j0;
iv=bl[0];jF=bl[1];
}
}
gF(r.l,c,r.g3?0f:iv,jF,jY);
}
public static void gF(IMyLightingBlock l,Color c,float gD,float kS,float kJ,bool on=true)
{
if(l.Color!=c)l.Color=c;
if(Math.Abs(l.BlinkIntervalSeconds-gD)>0.01f)l.BlinkIntervalSeconds=gD;
if(gD>0f)
{
if(Math.Abs(l.BlinkLength-kS)>0.1f)l.BlinkLength=kS;
if(Math.Abs(l.BlinkOffset-kJ)>0.1f)l.BlinkOffset=kJ;
}
if(on&&!l.Enabled)l.Enabled=true;
}
}
public static class mY
{
static Color BG{get{return I.Bg;}}
static Color dp{get{return I.l3;}}
static Color g4{get{return I.lX;}}
static Color kb{get{return I.g7;}}
static Color ho{get{return I.e9;}}
static Color gX{get{return I.jm;}}
static Color jW{get{return I.l_;}}
static readonly StringBuilder sb=new StringBuilder();
static readonly StringBuilder jT=new StringBuilder();
static readonly Dictionary<IMyTextSurface,string>jM=new Dictionary<IMyTextSurface,string>();
static readonly Dictionary<IMyTextSurface,int>i7=new Dictionary<IMyTextSurface,int>();
const int fT=30;
static bool d6=true,e1=true;
const float gq=2.4f,jd=6.0f,jw=0.55f;
const float gZ=3.6f,hO=0.75f;
const float hz=0.055f,nk=0.03f;
static IMyTextSurface ey;
static void iJ(IMyTextSurface s)
{
jT.Clear();
jT.Append(I.jO).Append('|').Append((int)s.SurfaceSize.X).Append('x').Append((int)s.SurfaceSize.Y);
}
static bool h5(IMyTextSurface s)
{
string aT=jT.ToString(),pk;
int pt;
if(jM.TryGetValue(s,out pk)&&pk==aT&&i7.TryGetValue(s,out pt)&&I.Tick-pt<fT)return true;
jM[s]=aT;
i7[s]=I.Tick;
return false;
}
public static void n3(IMyTextSurface s,List<Status>aC)
{
ey=s;
d6=(I.Tick/3)%2==0;
int pt=Math.Max(2,Ticks(I.a_[0]));
e1=(I.Tick%pt)<pt*I.a_[1]/100f;
iJ(s);
foreach(Status O in aC)
{
jT.Append('|').Append(O.fg).Append(O.Name).Append(';').Append(O.bo).Append(O.C.R).Append(O.C.G).Append(O.f9&&d6?'A':'-')
.Append(';').Append((int)(O.aV*1000f)).Append(';').Append((int)(O.co*1000f))
.Append(';').Append(O.jG).Append(';').Append(O.cT)
.Append(';').Append(i9(O)?'B':'-')
.Append(';').Append(O.In).Append(O.Out).Append(';').Append((int)(O.dT*50f))
.Append(O.In==4||O.Out==4?(e1?'P':'p'):'-');
}
if(h5(s))return;
s.ContentType=ContentType.SCRIPT;
s.Script="";
s.ScriptBackgroundColor=BG;
Vector2 aU=s.SurfaceSize;
Vector2 hh=(s.TextureSize-aU)/2f;
var f=s.DrawFrame();
if(aC.Count==0)
c0(ref f,"NO AIRLOCK DATA",hh+aU*0.1f,aU*0.8f,g4,0);
else if(aC.Count>6||(aC.Count>=3&&aU.Y>aU.X*1.3f))
lN(ref f,aC,hh,aU);
else
{
int n=aC.Count,b4=1;
double jP=double.MaxValue;
for(int c=1;c<=n;c++)
{
int r=(n+c-1)/c;
double a=(aU.X/c)/(aU.Y/r);
double nz=Math.Abs(Math.Log(a/gq));
if(nz<jP-0.0001){jP=nz;b4=c;}
}
int aI=(n+b4-1)/b4;
Vector2 lO=new Vector2(aU.X/b4,aU.Y/aI);
for(int i=0;i<n;i++)
lg(ref f,aC[i],hh+new Vector2(lO.X*(i%b4),lO.Y*(i/b4)),lO);
}
f.Dispose();
}
static bool i9(Status O)
{
bool m2=O.a_?O.hf:O.dN==1;
if(O.a_)return!I.e7||(m2?d6:e1);
if(O.dN==0||!(O.dN==3?I.eS:I.dJ))return false;
return!I.e7||(m2?d6:e1);
}
static void lN(ref MySpriteDrawFrame f,List<Status>aC,Vector2 o,Vector2 aU)
{
int k=-1;
foreach(Status O in aC)k=k==-1||k==O.fg?O.fg:9;
string nR=k==0?"AIRLOCKS":k==1?"ROOMS":k==2?"DOORS":"STATUS",K="";
foreach(Status O in aC)if(O.Name.Length>K.Length)K=O.Name;
float eA=Math.Min(aU.X,aU.Y)*0.05f,W=aU.X-2f*eA,rh=Math.Min((aU.Y-2f*eA)/(aC.Count+1),W*0.13f);
o+=new Vector2(eA,eA);
float sc=a6(K+"    SEALED - BREACH",W*0.94f,rh*0.75f);
cr(ref f,nR,o,rh,sc*1.1f,I.fQ,-1);
f.Add(bI(o+new Vector2(W/2f,rh*0.95f),new Vector2(W,Math.Max(1f,rh*0.04f)),dp));
for(int i=0;i<aC.Count;i++)
{
Status O=aC[i];
bool bP=O.fg>0?O.f9:O.a_;
Color c=O.fg>0?O.C:k0(O);
if(bP&&!d6)c=dp;
Vector2 p=o+new Vector2(0f,rh*(i+1));
f.Add(bI(p+new Vector2(rh*0.12f,rh/2f),new Vector2(rh*0.18f,rh*0.7f),c));
cr(ref f,O.Name,p+new Vector2(rh*0.4f,0f),rh,sc,Color.White,-1);
string r=O.fg>0?O.bo:O.bo+"  "+fA(O);
cr(ref f,r,p+new Vector2(W,0f),rh,Math.Min(sc,a6(r,W*0.6f,rh*0.75f)),c,1);
}
}
static void jk(ref MySpriteDrawFrame f,Status O,Vector2 o,Vector2 sz)
{
if(O.f9&&d6)l9(ref f,o,sz,gX,Math.Max(2f,Math.Min(sz.X,sz.Y)*0.03f));
float W=sz.X,H=sz.Y;
c0(ref f,O.Name.ToUpper(),o+new Vector2(W*0.08f,H*0.14f),new Vector2(W*0.84f,H*0.42f),Color.White,0);
f.Add(bI(o+new Vector2(W/2f,H*0.6f),new Vector2(W*0.6f,Math.Max(1f,H*0.012f)),dp));
d_(ref f,O.bo,O.bo.StartsWith("AIR ")?"AIR 100%":O.bo,o+new Vector2(W*0.12f,H*0.65f),new Vector2(W*0.76f,H*0.22f),O.C,0);
}
static void l9(ref MySpriteDrawFrame f,Vector2 o,Vector2 sz,Color c,float bt)
{
Vector2 cq=o+sz/2f;
f.Add(bI(new Vector2(cq.X,o.Y+bt/2f),new Vector2(sz.X,bt),c));
f.Add(bI(new Vector2(cq.X,o.Y+sz.Y-bt/2f),new Vector2(sz.X,bt),c));
f.Add(bI(new Vector2(o.X+bt/2f,cq.Y),new Vector2(bt,sz.Y),c));
f.Add(bI(new Vector2(o.X+sz.X-bt/2f,cq.Y),new Vector2(bt,sz.Y),c));
}
static void lg(ref MySpriteDrawFrame f,Status O,Vector2 o,Vector2 sz)
{
if(O.fg>0){jk(ref f,O,o,sz);return;}
if(i9(O))
{
l9(ref f,o,sz,O.a_?gX:O.dN==3?I.ed:I.dj,Math.Max(2f,Math.Min(sz.X,sz.Y)*0.025f));
}
float eA=Math.Min(sz.X,sz.Y)*0.07f;
o+=new Vector2(eA,eA);
sz-=new Vector2(eA*2f,eA*2f);
if(sz.X<4f||sz.Y<4f)return;
float la=sz.X/sz.Y;
int ca=la>=gZ?2:la<=hO?0:1;
float eN=ca==2?jd:ca==0?jw:gq;
float w=sz.X,h=w/eN;
if(h>sz.Y){h=sz.Y;w=h*eN;}
Vector2 p=o+new Vector2((sz.X-w)/2f,(sz.Y-h)/2f);
Vector2 fV=new Vector2(w,h);
Color c=k0(O);
if(ca==2)kG(ref f,O,c,p,fV);
else if(ca==0)lQ(ref f,O,c,p,fV);
else lH(ref f,O,c,p,fV);
}
static void lH(ref MySpriteDrawFrame f,Status O,Color c,Vector2 o,Vector2 sz)
{
float W=sz.X,H=sz.Y;
c0(ref f,O.Name.ToUpper(),o,new Vector2(W*0.8f,H*0.24f),g4,-1);
Vector2 bp=o+new Vector2(W*hz,H*0.31f),bs=new Vector2(W*(1f-2f*hz),H*(0.40f-nk));
ll(ref f,O,c,bp,bs);
m4(ref f,O,o.X,o.X+W,bp.Y,bs.Y,W*0.025f);
dT(ref f,O,bp+new Vector2(0f,bs.Y+H*0.045f),new Vector2(bs.X,H*0.02f));
Vector2 lE=o+new Vector2(0f,H*0.78f);
float bN=H*0.22f;
if(O.co<0f)
d_(ref f,dC(O),cK(O),lE,new Vector2(W*0.75f,bN),c,-1);
else
{
float sc=Math.Min(a6(cK(O),W*0.50f,bN),a6("O2 100%",W*0.22f,bN));
cr(ref f,dC(O),lE,bN,sc,c,-1);
lY(ref f,O,new Vector2(o.X+W*0.54f,lE.Y),new Vector2(W*0.46f,bN),sc);
}
}
static void kG(ref MySpriteDrawFrame f,Status O,Color c,Vector2 o,Vector2 sz)
{
float W=sz.X,H=sz.Y;
float ix=W*0.28f,lU=W*0.025f;
float hu=ix+lU,gK=W-hu;
hu+=gK*0.04f;gK*=0.92f;
c0(ref f,O.Name.ToUpper(),o,new Vector2(ix,H*0.45f),g4,-1);
d_(ref f,dC(O),cK(O),o+new Vector2(0f,H*0.52f),new Vector2(ix,H*0.45f),c,-1);
if(O.co<0f)
ll(ref f,O,c,o+new Vector2(hu,H*0.12f),new Vector2(gK,H*0.76f));
else
{
ll(ref f,O,c,o+new Vector2(hu,H*0.04f),new Vector2(gK,H*0.52f));
m4(ref f,O,o.X+ix+lU,o.X+W,o.Y+H*0.04f,H*0.52f,W*0.008f);
dT(ref f,O,o+new Vector2(hu,H*0.62f),new Vector2(gK,H*0.025f));
float sc=a6(kt(O),gK,H*0.34f);
lP(ref f,O,new Vector2(o.X+hu+gK/2f,o.Y+H*0.64f),H*0.34f,sc,0);
}
}
static void lQ(ref MySpriteDrawFrame f,Status O,Color c,Vector2 o,Vector2 sz)
{
float W=sz.X,H=sz.Y;
c0(ref f,O.Name.ToUpper(),o,new Vector2(W,H*0.09f),g4,0);
bool jR=O.co>=0f;
float bw=W*0.7f,bh=jR?H*0.64f:H*0.73f;
Vector2 bp=o+new Vector2((W-bw)/2f,H*0.13f);
ob(ref f,O,c,bp,new Vector2(bw,bh));
if(!jR)
d_(ref f,dC(O),cK(O),o+new Vector2(0f,H*0.90f),new Vector2(W,H*0.10f),c,0);
else
{
float sc=Math.Min(a6(cK(O),W,H*0.09f),a6("O2 100%",W*0.4f,H*0.09f));
cr(ref f,dC(O),new Vector2(o.X+W/2f,o.Y+H*0.81f),H*0.09f,sc,c,0);
lY(ref f,O,new Vector2(o.X,o.Y+H*0.91f),new Vector2(W,H*0.09f),sc);
}
}
static void m4(ref MySpriteDrawFrame f,Status O,float x0,float x1,float y,float h,float w)
{
cT(ref f,O.In,x0,y,w,h,true);
cT(ref f,O.Out,x1-w,y,w,h,false);
}
static void cT(ref MySpriteDrawFrame f,int m,float x,float y,float w,float h,bool bi)
{
if(m<0)return;
Color c=m==0?I.eC:m==3?I.iW:m==4?gX:I.hJ;
if(m==4&&!e1)c=dp;
Vector2 cq=new Vector2(x+w/2f,y+h/2f);
float t=Math.Max(1f,w*0.3f);
if(m==0||m==4){f.Add(bI(cq,new Vector2(w,h),c));return;}
f.Add(bI(new Vector2(cq.X,y+t/2f),new Vector2(w,t),c));
f.Add(bI(new Vector2(cq.X,y+h-t/2f),new Vector2(w,t),c));
if(m==1||bi)f.Add(bI(new Vector2(x+t/2f,cq.Y),new Vector2(t,h),c));
if(m==1||!bi)f.Add(bI(new Vector2(x+w-t/2f,cq.Y),new Vector2(t,h),c));
}
static void dT(ref MySpriteDrawFrame f,Status O,Vector2 p,Vector2 sz)
{
if(O.dT<0f||!I.dJ)return;
float w=sz.X*O.dT;
f.Add(bI(new Vector2(p.X+w/2f,p.Y+sz.Y/2f),new Vector2(w,sz.Y),I.dj*(O.dT>=1f?1f:0.5f)));
}
static void lY(ref MySpriteDrawFrame f,Status O,Vector2 p,Vector2 sz,float sc)
{
string v="O2 "+fS(O);
sb.Clear().Append("O2 100%");
float tw=ey.MeasureStringInPixels(sb,"White",sc).X;
Color vc=O.co<I.gh?gX:O.co>=I.bq?ho:Color.White;
cr(ref f,v,new Vector2(p.X+sz.X,p.Y),sz.Y,sc,vc,1);
float bw=sz.X-tw-sz.Y*0.4f,bh=sz.Y*0.3f,cy=p.Y+sz.Y/2f;
if(bw<sz.Y)return;
f.Add(bI(new Vector2(p.X+bw/2f,cy),new Vector2(bw,bh),dp));
float fw=bw*MathHelper.Clamp(O.co,0f,1f);
f.Add(bI(new Vector2(p.X+fw/2f,cy),new Vector2(fw,bh),vc==Color.White?g4:vc));
float tk=Math.Max(1f,bh*0.25f);
f.Add(bI(new Vector2(p.X+bw*I.ei,cy),new Vector2(tk,sz.Y*0.6f),I.ed));
f.Add(bI(new Vector2(p.X+bw*I.bq,cy),new Vector2(tk,sz.Y*0.6f),I.dj));
}
static void jH(ref MySpriteDrawFrame f,Status O,Vector2 p,Vector2 sz)
{
if(O.cT==0||!I.hj[O.cT])return;
Color mc=I.cT[O.cT];
float t=Math.Max(1f,Math.Min(sz.X,sz.Y)*0.05f);
float g=t;
Vector2 cq=p+sz/2f;
float W=sz.X+2f*(g+t),H=sz.Y+2f*(g+t);
f.Add(bI(new Vector2(cq.X,p.Y-g-t/2f),new Vector2(W,t),mc));
f.Add(bI(new Vector2(cq.X,p.Y+sz.Y+g+t/2f),new Vector2(W,t),mc));
f.Add(bI(new Vector2(p.X-g-t/2f,cq.Y),new Vector2(t,H),mc));
f.Add(bI(new Vector2(p.X+sz.X+g+t/2f,cq.Y),new Vector2(t,H),mc));
}
static void ll(ref MySpriteDrawFrame f,Status O,Color c,Vector2 p,Vector2 sz)
{
jH(ref f,O,p,sz);
Vector2 cq=p+sz/2f;
f.Add(bI(cq,sz,dp));
float eO=mZ(O);
float fw=sz.X*eO;
if(eO>0f)
f.Add(bI(new Vector2(p.X+fw/2f,cq.Y),new Vector2(fw,sz.Y),c));
jD(ref f,fA(O),p,sz,
new Rectangle((int)p.X,(int)p.Y,(int)Math.Round(fw),(int)Math.Ceiling(sz.Y)),
new Rectangle((int)Math.Round(p.X+fw),(int)p.Y,(int)Math.Ceiling(sz.X-fw)+1,(int)Math.Ceiling(sz.Y)),
eO);
}
static void ob(ref MySpriteDrawFrame f,Status O,Color c,Vector2 p,Vector2 sz)
{
jH(ref f,O,p,sz);
Vector2 cq=p+sz/2f;
f.Add(bI(cq,sz,dp));
float eO=mZ(O);
float fh=sz.Y*eO;
if(eO>0f)
f.Add(bI(new Vector2(cq.X,p.Y+sz.Y-fh/2f),new Vector2(sz.X,fh),c));
float ma=p.Y+sz.Y-fh;
jD(ref f,fA(O),p,sz,
new Rectangle((int)p.X,(int)Math.Round(ma),(int)Math.Ceiling(sz.X),(int)Math.Ceiling(fh)+1),
new Rectangle((int)p.X,(int)p.Y,(int)Math.Ceiling(sz.X),(int)Math.Round(ma-p.Y)),
eO);
}
static void gA(ref MySpriteDrawFrame f,string t,Vector2 tp,float sc,Color c,float d)
{
var CENTER=TextAlignment.CENTER;
for(int dx=-1;dx<=1;dx++)
for(int dy=-1;dy<=1;dy++)
f.Add(Text(t,tp+new Vector2(dx*d,dy*d),sc,c,CENTER));
}
static void jD(ref MySpriteDrawFrame f,string t,Vector2 p,Vector2 sz,
Rectangle lF,Rectangle kK,float eO)
{
float sc=a6("100%",sz.X*0.80f,sz.Y*0.80f);
sb.Clear().Append(t);
float h=ey.MeasureStringInPixels(sb,"White",sc).Y;
Vector2 tp=new Vector2(p.X+sz.X/2f,p.Y+(sz.Y-h)/2f);
float d=Math.Max(1f,h*I.gA);
if(eO>=0.999f){gA(ref f,t,tp,sc,jW,d);return;}
if(eO<=0.001f){gA(ref f,t,tp,sc,Color.White,d);return;}
f.Add(MySprite.CreateClipRect(lF));
gA(ref f,t,tp,sc,jW,d);
f.Add(MySprite.CreateClipRect(kK));
gA(ref f,t,tp,sc,Color.White,d);
f.Add(MySprite.CreateClearClipRect());
}
static Color il(float p)
{
if(p<0f)return g4;
float jf=Math.Max(0.01f,I.k9);
if(p>=jf)return kb;
return Color.Lerp(gX,ho,MathHelper.Clamp(p/jf,0f,1f));
}
const string ff="O2 LEVELS: ";
static string fS(Status O){return(O.co*100f).ToString("F0")+"%";}
static string kt(Status O){return ff+fS(O);}
static void lP(ref MySpriteDrawFrame f,Status O,Vector2 ej,float bN,float sc,int dq)
{
string v=fS(O);
sb.Clear().Append(ff);
Vector2 ml=ey.MeasureStringInPixels(sb,"White",sc);
sb.Clear().Append("100%");
Vector2 mv=ey.MeasureStringInPixels(sb,"White",sc);
float fl=ml.X+mv.X;
float x=dq<0?ej.X:dq>0?ej.X-fl:ej.X-fl/2f;
float y=ej.Y+(bN-Math.Max(ml.Y,mv.Y))/2f;
Color vc=O.co<I.gh?gX:O.co>=I.bq?ho:Color.White;
f.Add(Text(ff,new Vector2(x,y),sc,g4,TextAlignment.LEFT));
f.Add(Text(v,new Vector2(x+ml.X+mv.X,y),sc,vc,TextAlignment.RIGHT));
}
static void cr(ref MySpriteDrawFrame f,string t,Vector2 ej,float bN,float sc,Color c,int dq)
{
sb.Clear().Append(t);
float h=ey.MeasureStringInPixels(sb,"White",sc).Y;
f.Add(Text(t,new Vector2(ej.X,ej.Y+(bN-h)/2f),sc,c,l4(dq)));
}
static float mZ(Status O){return O.aV<0f?0f:MathHelper.Clamp(O.aV,0f,1f);}
static string fA(Status O){return O.aV<0f?"N/A":(O.aV*100f).ToString("F0")+"%";}
static float a6(string t,float n6,float n7)
{
sb.Clear().Append(t);
Vector2 m=ey.MeasureStringInPixels(sb,"White",1f);
if(m.X<1f||m.Y<1f)return 1f;
return Math.Min(n6/m.X,n7/m.Y);
}
static TextAlignment l4(int a)
{
return a<0?TextAlignment.LEFT
:a>0?TextAlignment.RIGHT
:TextAlignment.CENTER;
}
static Color k0(Status O){return O.a_?gX:O.bo=="MAINTENANCE"?I.e9:il(O.aV);}
static string dC(Status O){return O.jG>=0?O.bo+" "+O.jG+"s":O.bo;}
static string cK(Status O){return O.jG>=0?O.bo+" 00s":O.bo;}
static void c0(ref MySpriteDrawFrame f,string t,Vector2 p,Vector2 fV,Color c,int dq)
{
d_(ref f,t,t,p,fV,c,dq);
}
static void d_(ref MySpriteDrawFrame f,string t,string nv,Vector2 p,Vector2 fV,Color c,int dq)
{
float sc=a6(nv,fV.X,fV.Y);
float x=dq<0?p.X:dq>0?p.X+fV.X:p.X+fV.X/2f;
sb.Clear().Append(t);
float h=ey.MeasureStringInPixels(sb,"White",sc).Y;
f.Add(Text(t,new Vector2(x,p.Y+(fV.Y-h)/2f),sc,c,l4(dq)));
}
static MySprite Text(string t,Vector2 p,float scale,Color c,TextAlignment a)
{
return new MySprite(SpriteType.TEXT,t,p,null,c,"White",a,scale);
}
static float g0=0f;
public static void mS(IMyTextSurface s,int ga,int cM,int bx,string aE)
{
ey=s;
s.ContentType=ContentType.SCRIPT;
s.Script="";
s.ScriptBackgroundColor=BG;
Vector2 aU=s.SurfaceSize;
Vector2 hh=(s.TextureSize-aU)/2f;
float W=aU.X,H=aU.Y;
int pt=Math.Max(2,Ticks(I.a_[0]));
bool l6=aE!=null&&aE.StartsWith("BREACH")?(I.Tick/3)%2==0:(I.Tick%pt)<pt*I.a_[1]/100f;
Color fM=aE!=null?gX:I.fQ;
g0+=(cM>0||bx>0)?0.05f:0.022f;
if(g0>1000f)g0-=1000f;
var f=s.DrawFrame();
c0(ref f,eE,hh+new Vector2(W*0.1f,H*0.04f),new Vector2(W*0.8f,H*0.09f),g4,0);
float r=Math.Min(W*0.32f,H*0.30f);
Vector2 c=hh+new Vector2(W/2f,H*0.49f);
float th=Math.Max(2f,r*0.07f);
f.Add(ha(c,r*2f,(aE!=null&&!l6)?dp:fM));
f.Add(ha(c,(r-th)*2f,BG));
for(int i=0;i<10;i++)
{
float sp=0.8f+(i%3)*0.25f;
float u=(g0*sp+(i*0.618f)%1f)%1f;
float bs=r*(0.06f+(i%4)*0.022f)*(0.75f+0.5f*u);
float x=c.X+((i*0.37f)%1f-0.5f)*r*1.2f+(float)Math.Sin(g0*9f*sp+i)*r*0.05f;
float y=c.Y+r*0.8f-u*r*1.6f;
float dx=x-c.X,dy=y-c.Y,mJ=r-th-bs;
if(mJ<=0f||dx*dx+dy*dy>mJ*mJ)continue;
float a=u<0.15f?u/0.15f:u>0.8f?(1f-u)/0.2f:1f;
f.Add(ha(new Vector2(x,y),bs*2f,fM*(0.35f*a)));
f.Add(ha(new Vector2(x-bs*0.35f,y-bs*0.35f),bs*0.6f,Color.White*(0.75f*a)));
}
float sc=a6("O",r*0.95f,r*0.85f);
sb.Clear().Append("O");
Vector2 mo=ey.MeasureStringInPixels(sb,"White",sc);
f.Add(Text("O",new Vector2(c.X-mo.X*0.15f,c.Y-mo.Y/2f),sc,fM,TextAlignment.CENTER));
f.Add(Text("2",new Vector2(c.X+mo.X*0.37f,c.Y-mo.Y*0.02f),sc*0.5f,fM,TextAlignment.LEFT));
string cv;
Color lc;
if(aE!=null){cv=aE.ToUpper();lc=l6?gX:dp;}
else if(cM>0){cv="CYCLING";lc=ho;}
else if(bx>0){cv="REFILLING TANKS";lc=fM;}
else if(ga==0){cv="SYSTEMS NOMINAL";lc=kb;}
else{cv=ga+(ga==1?" AIRLOCK":" AIRLOCKS")+" NOMINAL";lc=kb;}
c0(ref f,cv,hh+new Vector2(W*0.08f,H*0.85f),new Vector2(W*0.84f,H*0.10f),lc,0);
f.Dispose();
}
static readonly List<am>be=new List<am>();
static readonly Dictionary<string,float[]>iA=new Dictionary<string,float[]>();
static string nq(am r)
{
if(r.aC)return "BREACH: Operations +2";
if(r.ci.Contains("tanks"))return "DEPRESSURIZING  100%  tanks 100%";
if(r.ci.StartsWith("MAIN"))return "MAIN 100% > 100% >> 100%";
return r.ci.Length>18?r.ci:"100%  MAINTENANCE";
}
static string mC(string t,float w,float sc)
{
sb.Clear().Append(t);
if(ey.MeasureStringInPixels(sb,"White",sc).X<=w)return t;
string[]eH=t.Split(new[]{", "},StringSplitOptions.None);
for(int k=eH.Length-1;k>=1;k--)
{
string s=string.Join(", ",eH,0,k)+" +"+(eH.Length-k);
sb.Clear().Append(s);
if(ey.MeasureStringInPixels(sb,"White",sc).X<=w)return s;
}
return eH[0]+" +"+(eH.Length-1);
}
static readonly List<int>bY=new List<int>();
public static void iP(IMyTextSurface s,List<am>gs,List<List<int>>b4)
{
ey=s;
be.Clear();bY.Clear();
foreach(List<int>cl in b4)
{
bY.Add(be.Count);
foreach(int sec in cl)foreach(am r in gs)if(r.sec==sec)be.Add(r);
}
iJ(s);
foreach(int i in bY)jT.Append(i).Append(',');
foreach(am r in be)jT.Append('|').Append(r.bi).Append(';').Append(r.ci).Append(';').Append(r.c.R).Append(',').Append(r.c.G);
if(h5(s))return;
s.ContentType=ContentType.SCRIPT;
s.Script="";
s.ScriptBackgroundColor=BG;
Vector2 aU=s.SurfaceSize;
Vector2 hh=(s.TextureSize-aU)/2f;
float eA=Math.Min(aU.X,aU.Y)*0.05f;
float W=aU.X-2f*eA,H=aU.Y-2f*eA;
Vector2 o=hh+new Vector2(eA,eA);
string fp=eE+" OVERVIEW";
int n=be.Count;
sb.Clear();
foreach(int i in bY)sb.Append(i).Append(',');
foreach(am r in be)sb.Append(r.bi).Append('|');
string aT=(int)W+"x"+(int)H+"|"+sb;
float[]jV;
if(!iA.TryGetValue(aT,out jV))
{
int c=bY.Count,db=0;
for(int i=0;i<c;i++)db=Math.Max(db,(i+1<c?bY[i+1]:n)-bY[i]);
float gp=W*0.04f,cw=(W-gp*(c-1))/c,rh=H/(db+1),t=a6(fp,W,rh*0.8f);
foreach(am r in be)t=Math.Min(t,a6(r.bi+"    "+nq(r),cw*0.98f,rh*0.8f));
if(iA.Count>20)iA.Clear();
iA[aT]=jV=new float[]{t,rh,cw,gp};
}
float sc=jV[0],bN=jV[1],kl=jV[2],lU=jV[3];
var f=s.DrawFrame();
cr(ref f,fp,o,bN,Math.Min(sc*1.15f,a6(fp,W,bN*0.9f)),I.fQ,-1);
f.Add(bI(o+new Vector2(W/2f,bN*0.97f),new Vector2(W,Math.Max(1f,bN*0.05f)),dp));
int ew=0;
for(int i=0;i<n;i++)
{
while(ew+1<bY.Count&&i>=bY[ew+1])ew++;
am r=be[i];
Vector2 p=o+new Vector2((kl+lU)*ew,bN*(i-bY[ew]+1));
if(r.iF)
{
cr(ref f,r.bi,p,bN,sc*0.85f,g4,-1);
continue;
}
cr(ref f,r.bi,p+new Vector2(kl*0.02f,0f),bN,sc,Color.White,-1);
sb.Clear().Append(r.bi+"    ");
float gy=kl*0.98f-ey.MeasureStringInPixels(sb,"White",sc).X;
string ci=r.aC?mC(r.ci,gy,sc):r.ci;
cr(ref f,ci,p+new Vector2(kl,0f),bN,Math.Min(sc,a6(ci,gy,bN*0.8f)),r.c,1);
}
f.Dispose();
}
static MySprite ha(Vector2 i3,float d,Color c)
{
return new MySprite(SpriteType.TEXTURE,"Circle",i3,new Vector2(d,d),c);
}
static MySprite bI(Vector2 i3,Vector2 aU,Color c)
{
return new MySprite(SpriteType.TEXTURE,"SquareSimple",i3,aU,c);
}
}
