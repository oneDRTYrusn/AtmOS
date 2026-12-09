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
================================================================== */

const string TITLE = "AtmOS";
const string VERSION = "0.12.0";

// ==================================================================
// SHARED CORE: settings, tags, and screens, kept free of AtmOS specifics so other scripts can reuse them
// ==================================================================

// ------------------------------------------------------------------
// SETTINGS ENGINE (each script supplies its own DEFAULTS text)
// ------------------------------------------------------------------
MyIni ini = new MyIni();
string lastCD = null, settingsMsg = "", cdWarn = "";
bool cdChanged;

Dictionary<string, string> def = new Dictionary<string, string>();
MyIni dini = new MyIni();

// reads Custom Data, adds any missing key with its default (so it always lists every setting),
// and returns false if it can't be read. A template section "[Breaker: *]" in the defaults gives
// the defaults for every "[Breaker: ...]" section; its keys are never added to Custom Data
bool ReadSettings(string defaults)
{
	settingsMsg = ""; cdWarn = ""; cdChanged = false;
	ini.Clear();
	MyIniParseResult res;
	bool parsed = ini.TryParse(Me.CustomData, out res);
	if (!parsed)
	{
		settingsMsg = "CUSTOM DATA ERROR, line " + res.LineNo + ": " + res.Error + "\nUsing defaults until it is fixed.";
		ini.Clear();
	}
	MyIniParseResult dr;
	dini.TryParse(defaults, out dr);
	string s = "";
	foreach (string line in defaults.Split('\n'))
	{
		string l = line.Trim();
		if (l.StartsWith("[")) { s = l.Trim('[', ']'); continue; }
		int e = l.IndexOf('=');
		string k = l.Substring(0, e), v = l.Substring(e + 1);
		def[s + "/" + k] = v;
		if (!s.EndsWith("*") && !ini.ContainsKey(s, k)) { ini.Set(s, k, v); cdChanged = true; }
	}
	return parsed;
}

// writes back any keys that were added, and collects the warnings for the info panel
void EndSettings(bool parsed)
{
	if (parsed && cdChanged) Me.CustomData = ini.ToString();
	if (cdWarn != "") settingsMsg += (settingsMsg == "" ? "" : "\n") + "SETTINGS WARNINGS:" + cdWarn;
	Cfg.Version++;
}

static int Ticks(float seconds) { return (int)Math.Round(seconds * 6f); }

// a setting's text, and its default; an unreadable value is reported and the default used
string Raw(string s, string k) { return ini.Get(s, k).ToString("").Trim(); }
string Def(string s, string k) { return def[Tpl(s) + "/" + k]; }
// the defaults' section for s: itself, or its template "[Name: *]"
string Tpl(string s) { int c = s.IndexOf(':'); return dini.ContainsSection(s) || c < 0 ? s : s.Substring(0, c) + ": *"; }
void Bad(string s, string k, string v) { cdWarn += "\n[" + s + "] " + k + ": can't read '" + v + "', using default"; }

bool B(string s, string k)
{
	MyIniValue v = ini.Get(s, k);
	if (ini.ContainsKey(s, k) && v.ToBoolean(true) != v.ToBoolean(false)) Bad(s, k, Raw(s, k));
	return v.ToBoolean(Def(s, k) == "true");
}
float F(string s, string k)
{
	MyIniValue v = ini.Get(s, k);
	if (ini.ContainsKey(s, k) && v.ToSingle(0f) != v.ToSingle(1f)) Bad(s, k, Raw(s, k));
	return v.ToSingle(dini.Get(Tpl(s), k).ToSingle(0f));
}

// another suite script's settings: a key name on any line, any case, spaces around '=' ignored
static bool HasKey(string cd, string key)
{
	foreach (string l in cd.Split('\n'))
	{
		int e = l.IndexOf('=');
		if (e > 0 && l.Substring(0, e).Trim().ToLower() == key) return true;
	}
	return false;
}
float Pct(string s, string k) { return MathHelper.Clamp(F(s, k), 0f, 100f) / 100f; }

static bool ParseColor(string v, out Color col)
{
	col = new Color(0, 0, 0);
	string[] p = v.Split(',');
	int r, g, b;
	if (p.Length >= 3 && int.TryParse(p[0].Trim(), out r) && int.TryParse(p[1].Trim(), out g) && int.TryParse(p[2].Trim(), out b))
	{
		col = new Color(MathHelper.Clamp(r, 0, 255), MathHelper.Clamp(g, 0, 255), MathHelper.Clamp(b, 0, 255));
		return true;
	}
	return false;
}

Color Col(string s, string k)
{
	Color c;
	OptCol(s, k, out c);
	return c;
}

// a color that may be left blank (= off)
bool OptCol(string s, string k, out Color c)
{
	string v = Raw(s, k);
	if (v == "") { ParseColor(Def(s, k), out c); return false; }
	if (ParseColor(v, out c)) return true;
	Bad(s, k, v);
	return ParseColor(Def(s, k), out c);
}

// "interval, length" pairs for light patterns
float[] Pair(string s, string k)
{
	float[] r = PairOf(Raw(s, k));
	if (r == null) { Bad(s, k, Raw(s, k)); r = PairOf(Def(s, k)); }
	return r;
}

static float[] PairOf(string v)
{
	string[] p = v.Split(',');
	float x, y;
	if (p.Length >= 2 && float.TryParse(p[0].Trim(), out x) && float.TryParse(p[1].Trim(), out y) && x > 0f)
		return new float[] { x, MathHelper.Clamp(y, 0f, 100f) };
	return null;
}

string Choice(string s, string k, params string[] options)
{
	string v = Raw(s, k).ToLower();
	foreach (string o in options) if (o == v) return v;
	cdWarn += "\n[" + s + "] " + k + ": '" + v + "' isn't one of " + string.Join(", ", options) + ", using " + options[0];
	return options[0];
}

// ------------------------------------------------------------------
// TAG LINES AND OPTIONS
// ------------------------------------------------------------------
// a tag line "Tag: name (options)": false if the line isn't one
static bool SplitTag(string line, out string tag, out string name, out Opts o)
{
	string l = line.Trim();
	int c = l.IndexOf(':');
	tag = name = "";
	o = null;
	if (c < 0) return false;
	tag = l.Substring(0, c).Trim().ToLower();
	name = l.Substring(c + 1).Trim();
	string os = "";
	int p = name.IndexOf('(');
	if (p >= 0)
	{
		int q = name.IndexOf(')', p);
		os = name.Substring(p + 1, (q > p ? q : name.Length) - p - 1);
		name = name.Substring(0, p).Trim();
	}
	o = new Opts(os);
	return true;
}

static float CloseOpt(string o)
{
	float f;
	return float.TryParse(o.Substring(5).Trim().TrimEnd('s'), out f) ? f : -1f;
}

class Opts
{
	public bool manual, auto, purge, nopurge, simple, full, nolockdown, service, solid, refill, norefill, beam, bad;
	public List<int> scr = new List<int>();
	public List<string> words = new List<string>();   // anything else, for the tag to read (overview sections)
	public int n = -1;
	public int home = 0;
	public float close = -1f, min = -1f;
	public Opts(string s)
	{
		char mode = ' ';
		foreach (string raw in s.Split(','))
		{
			string o = raw.Trim().ToLower();
			if (o == "manual") manual = true;
			else if (o == "auto") auto = true;
			else if (o == "purge") purge = true;
			else if (o == "nopurge") nopurge = true;
			else if (o == "simple") simple = true;
			else if (o == "full") full = true;
			else if (o == "service") service = true;
			else if (o == "solid") solid = true;
			else if (o == "refill") refill = true;
			else if (o == "norefill") norefill = true;
			else if (o == "beam") beam = true;
			else if (o.StartsWith("min ")) { float m; if (float.TryParse(o.Substring(4).TrimEnd('%'), out m)) min = MathHelper.Clamp(m, 0f, 100f) / 100f; }
			else if (o == "nolockdown") nolockdown = true;
			else if (o == "noclose") close = 0f;
			else if (o == "home int") home = 1;
			else if (o == "home ext") home = 2;
			else if (o.StartsWith("close") && CloseOpt(o) > 0f) close = CloseOpt(o);
			else if (o.Length > 0 && (o[0] == '@' || o[0] == '#' || char.IsDigit(o[0])))
			{
				// @N screens, #N chase order; a bare number continues the last marker: (@1, 2)
				foreach (string t in o.Split(' '))
				{
					if (t == "") continue;
					string d = t;
					if (t[0] == '@' || t[0] == '#') { mode = t[0]; d = t.Substring(1); }
					int v;
					if (mode == ' ' || !int.TryParse(d, out v) || v < 0) { bad = true; continue; }
					if (mode == '#') n = v;
					else if (!scr.Contains(v)) scr.Add(v);
				}
			}
			else if (o != "") words.Add(o);
		}
	}
}

// ==================================================================
// ATMOS
// ==================================================================

// ------------------------------------------------------------------
// SETTINGS
// ------------------------------------------------------------------
// every setting with its default, in the order it is written to Custom Data
const string DEFAULTS = @"[Modules]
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

void LoadSettings()
{
	bool parsed = ReadSettings(DEFAULTS);
	string s = "Modules";
	Cfg.AirlocksOn = B(s, "airlocks");
	Cfg.DoorsOn = B(s, "door_autoclose");
	Cfg.RoomsOn = B(s, "breach_sealing");
	Cfg.ScreensOn = B(s, "screens");

	s = "System";
	Cfg.RescanTicks = Math.Max(6, Ticks(F(s, "rescan_seconds")));
	Cfg.PbScreen = B(s, "pb_screen");
	Cfg.Debug = B(s, "debug");

	s = "Airlocks";
	Cfg.AutoOpen = B(s, "auto_open");
	Cfg.TimeoutTicks = Ticks(Math.Max(3f, F(s, "cycle_timeout")));
	Cfg.HoldTicks = Ticks(Math.Max(0f, F(s, "override_minutes")) * 60f);
	Cfg.LockTicks = Math.Max(Cfg.LOCK_TICKS, Ticks(F(s, "lock_delay")));
	Cfg.UnlockTicks = Math.Max(3, Ticks(F(s, "unlock_delay")));

	s = "Doors";
	Cfg.ManageAll = Choice(s, "manage", "all", "tagged") == "all";
	Cfg.CloseAfter = F(s, "door_close");
	Cfg.GateClose = F(s, "gate_close");
	Cfg.HangarClose = F(s, "hangar_close");
	Cfg.AirlockClose = F(s, "airlock_close");

	s = "Refill";
	Cfg.RefillOn = B(s, "enabled");
	Cfg.RefStart = Pct(s, "start_below");
	Cfg.RefStop = Pct(s, "stop_at");
	Cfg.RoomMin = Pct(s, "room_minimum");
	Cfg.Reserve = Pct(s, "main_reserve");
	Cfg.PauseCycling = B(s, "pause_while_cycling");

	s = "Purge";
	string pm = Choice(s, "mode", "auto", "manual", "off");
	Cfg.PurgeMode = pm == "off" ? 0 : pm == "manual" ? 1 : 2;
	Cfg.PurgeAbove = Pct(s, "start_above");
	Cfg.PurgeTo = Pct(s, "stop_at");
	Cfg.PurgeIdleTicks = Ticks(F(s, "idle_seconds"));
	Cfg.DumpOnExit = B(s, "purge_on_exit");
	if (!(Cfg.RefStart < Cfg.RefStop && Cfg.RefStop <= Cfg.PurgeTo && Cfg.PurgeTo < Cfg.PurgeAbove))
		cdWarn += "\n[Refill] / [Purge]: needs refill start_below < refill stop_at <= purge stop_at < purge start_above";

	s = "Network";
	netName = Raw(s, "name").ToLower();
	sendKey = Raw(s, "send_key");
	netOn = false;
	for (int i = 0; i < 3; i++) { netKeys[i] = Raw(s, NETK[i]); netOn |= netKeys[i] != ""; }
	netOn &= netName != "";
	if (netOn && net == null) net = IGC.RegisterBroadcastListener(TITLE);

	s = "Sensors";
	Cfg.ReturnTicks = Ticks(F(s, "return_after"));
	Cfg.CooldownTicks = Ticks(F(s, "cooldown"));

	s = "Rooms";
	Cfg.BreachAuto = Choice(s, "breach_reset", "auto", "command") == "auto";

	s = "Light Colors";
	Cfg.LockC = Col(s, "locked");
	Cfg.UnlockC = Col(s, "unlocked");
	Cfg.PressC = Col(s, "pressurized");
	Cfg.DepressC = Col(s, "depressurized");
	Cfg.WarnC = Col(s, "cycling");
	Cfg.SpaceC = Col(s, "space_open");
	Cfg.FaultC = Col(s, "fault");
	Cfg.BreachC = Col(s, "breach");
	Cfg.ServiceC = Col(s, "service");
	Cfg.PurgeC = Col(s, "purging");
	Cfg.RefillC = Col(s, "refilling");

	s = "Light Patterns";
	Cfg.Sealing = Pair(s, "sealing");
	Cfg.Pumping = Pair(s, "pumping");
	Cfg.SealChase = Pair(s, "sealing_chase");
	Cfg.PumpChase = Pair(s, "pumping_chase");
	Cfg.PurgeP = Pair(s, "purging");
	Cfg.RefillP = Pair(s, "refilling");
	Cfg.Fault = Pair(s, "fault_pulse");
	Cfg.ReadyCount = Math.Max(0, (int)F(s, "ready"));
	Cfg.ReadyFlash = Pair(s, "ready_flash");
	Cfg.SimpleBelow = F(s, "simple_below");

	s = "Screen Colors";
	Cfg.Bg = Col(s, "background");
	Cfg.Track = Col(s, "bar_empty");
	Cfg.Dim = Col(s, "text");
	Cfg.PFull = Col(s, "pressure_full");
	Cfg.PMid = Col(s, "pressure_dropping");
	Cfg.PLow = Col(s, "pressure_empty");
	Cfg.OnBar = Col(s, "text_on_bar");
	Cfg.MarkOn[1] = OptCol(s, "purge_auto", out Cfg.Mark[1]);
	Cfg.MarkOn[2] = OptCol(s, "purge_manual", out Cfg.Mark[2]);
	Cfg.MarkOn[3] = OptCol(s, "purge_off", out Cfg.Mark[3]);
	Cfg.PurgeBorderOn = OptCol(s, "purge_border", out Cfg.PurgeBorder);
	Cfg.RefillBorderOn = OptCol(s, "refill_border", out Cfg.RefillBorder);

	s = "Screens";
	Cfg.FullAt = Pct(s, "green_at");
	Cfg.Bold = F(s, "bold");
	Cfg.TankLow = Pct(s, "tank_low_warning");
	Cfg.FaultFlash = B(s, "fault_flash");
	Cfg.ShowEta = B(s, "show_cycle_time");
	Cfg.DetailedOpen = Choice(s, "open_label", "detailed", "simple") == "detailed";

	EndSettings(parsed);
}

public static class Cfg
{
	public static bool AirlocksOn = true, DoorsOn = true, RoomsOn = true, ScreensOn = true;
	public static bool AutoOpen = true;
	public static float Reserve, MainLevel = -1f;   // main_reserve; the main loop's level, -1 with no main tanks
	public static int TimeoutTicks = 120, HoldTicks = 1800, RescanTicks = 60, LockTicks = 6, UnlockTicks = 3;
	public static Color LockC, UnlockC, PressC, DepressC, WarnC, SpaceC, FaultC, BreachC, ServiceC, PurgeC, RefillC;
	public static float[] Sealing = { 0.5f, 50f }, Pumping = { 1.5f, 50f }, SealChase = { 1f, 25f }, PumpChase = { 3f, 25f }, PurgeP = { 1f, 50f }, RefillP = { 2f, 50f }, Fault = { 1.5f, 50f }, ReadyFlash = { 0.4f, 50f };
	public static int ReadyCount = 3;
	public static float AirlockClose = 10f, GateClose = 0f, HangarClose = 0f;
	public static float SimpleBelow = 5f;
	public static Color Bg, Track, Dim, PFull, PMid, PLow, OnBar, PurgeBorder, RefillBorder;
	public static Color[] Mark = new Color[4];
	public static bool[] MarkOn = new bool[4];
	public static bool PurgeBorderOn = true, RefillBorderOn = true;
	public static float FullAt = 0.95f, Bold = 0.025f, TankLow = 0.15f;
	public static bool FaultFlash = true, ShowEta = true, PbScreen = true, DetailedOpen = true;
	public static bool RefillOn = true, PauseCycling = true, DumpOnExit = true;
	public static float RefStart = 0.35f, RefStop = 0.65f, RoomMin = 0.6f, PurgeAbove = 0.85f, PurgeTo = 0.65f;
	public static int PurgeMode = 2, PurgeIdleTicks = 720;
	public static int ReturnTicks = 30, CooldownTicks = 18;
	public static bool ManageAll = true, Debug = false;
	public static float CloseAfter = 5f;
	public static bool BreachAuto = true;
	public static int Version = 0, Tick = 0;
	public const int COUNTDOWN = 60;
	public const int DEBOUNCE = 3;
	public const int BREACH_TICKS = 6;
	public const int LOCK_TICKS = 6;
	public const float FULL = 0.995f, EMPTY = 0.005f;
}

// ------------------------------------------------------------------
// PROGRAM
// ------------------------------------------------------------------
List<Airlock> airlocks = new List<Airlock>();
Dictionary<string, Airlock> byKey = new Dictionary<string, Airlock>();
List<Intake> intakes = new List<Intake>(), oldIntakes = new List<Intake>();
List<Bridge> bridges = new List<Bridge>();
List<Screen> screens = new List<Screen>();
List<Overview> overviews = new List<Overview>();
List<Sign> signs = new List<Sign>();
Dictionary<string, IMyDoor> doorByName = new Dictionary<string, IMyDoor>();
HashSet<string> dupDoor = new HashSet<string>();
Dictionary<long, Door> doorById = new Dictionary<long, Door>();
List<Door> zdoors = new List<Door>();
Dictionary<string, Room> roomByKey = new Dictionary<string, Room>();
List<Room> rooms = new List<Room>();
Dictionary<string, Zone> zoneByKey = new Dictionary<string, Zone>();
List<Zone> zones = new List<Zone>();
List<IMyGasTank> mainTanks = new List<IMyGasTank>();
List<TankSet> sets = new List<TankSet>();
List<IMyGasTank> allO2 = new List<IMyGasTank>();
List<IMyGasGenerator> gens = new List<IMyGasGenerator>();
List<IMyTerminalBlock> tracked = new List<IMyTerminalBlock>();
Dictionary<long, Airlock> owner = new Dictionary<long, Airlock>();
List<string> warnings = new List<string>();

// ------------------------------------------------------------------
// NETWORK: commands from other ships, off until this ship has a name and at least one key.
// A message is "ship, command, time, stamp". The stamp is a scramble of the sender's key with the
// rest, so the key itself is never sent; the receiver makes the same stamp from each of its keys,
// and the one that matches sets how much the sender may do: limited (int and ext), normal (one
// airlock, room, zone, or door), admin (all ...). A message more than a few seconds old, or one
// already used, is refused, so a recording of one can't be played back. force, override, test,
// rescan and perf are never taken from the network.
// ------------------------------------------------------------------
IMyBroadcastListener net;
bool netOn;
string netName = "", sendKey = "";
string[] netKeys = new string[3];
static readonly string[] NETK = { "limited_key", "normal_key", "admin_key" };
List<string> netUsed = new List<string>();   // stamps taken in the last few seconds
long netUsedAt;
const int NET_AGE = 5;

long Now() { return DateTime.UtcNow.Ticks / 10000000; }

static string Stamp(string key, string ship, string cmd, long time)
{
	string s = key + "\t" + ship.ToLower() + "\t" + cmd + "\t" + time;
	ulong h = 14695981039346656037UL;
	for (int r = 0; r < 3; r++)
		foreach (char c in s) { h ^= c; h *= 1099511628211UL; h ^= h >> 29; }
	return h.ToString();
}

// the level a command needs: 1 limited, 2 normal, 3 admin, 9 never by network
static int Need(string c)
{
	string[] w = c.ToLower().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
	int n = w.Length;
	if (n > 1 && w[n - 1] == "solo") n--;   // the parser drops a trailing 'solo' first
	if (n == 0) return 9;
	string l = w[n - 1], v = n > 1 ? w[n - 2] : "";
	// the command words in the places the parser reads them, so a name like 'Test Bay' still works
	if (" rescan perf send ".Contains(" " + w[0] + " ") || l == "override" || v == "force" && (l == "int" || l == "ext")
		|| v == "test" && (l == "tanks" || l == "lights")) return 9;
	if (w[0] == "all") return 3;
	return w[0] != "door" && w[0] != "room" && w[0] != "zone" && (l == "int" || l == "ext") ? 1 : 2;
}

void Network()
{
	if (net == null) return;
	long now = Now();
	if (now - netUsedAt > NET_AGE) netUsed.Clear();
	// a few a run at most; the rest are dropped, so a flood can't eat the instruction budget
	for (int n = 0; net.HasPendingMessage; n++)
	{
		string[] m = (net.AcceptMessage().Data as string ?? "").Split('\t');
		long t;
		if (n >= 3 || !netOn || m.Length != 4 || m[0].ToLower() != netName || !long.TryParse(m[2], out t)) continue;
		int lv = 0;
		if (Math.Abs(now - t) <= NET_AGE && !netUsed.Contains(m[3]))
			for (int i = 0; i < 3; i++) if (netKeys[i] != "" && Stamp(netKeys[i], netName, m[1], t) == m[3]) lv = i + 1;
		if (lv >= Need(m[1])) { netUsed.Add(m[3]); netUsedAt = now; Command(m[1]); }
		else cmdMsg = "Network: refused '" + m[1] + (lv == 0 ? "' (wrong key, or an old message)." : "' (that key can't do this).");
	}
}
const string MARK = "@N is for screens, #N for lights (T04)", NOSCR = "block has no screen (S02)";
List<string> gapWarnings = new List<string>();
List<Room> blockRooms = new List<Room>();
float blockClose = -1f;
List<Zone> blockZones = new List<Zone>();
int ignoredBlocks = 0, lastGapCheck = -100000;
IMyTerminalBlock rival;
double mainLevel = -1;

Dictionary<string, string[]> savedAirlock = new Dictionary<string, string[]>();
Dictionary<long, int> savedDoor = new Dictionary<long, int>();
HashSet<string> savedBreach = new HashSet<string>(), savedHold = new HashSet<string>(), savedLock = new HashSet<string>();
// save format: 'V' line first (1 = v0.4.5, 2 = v0.5.0 with 'K' for a lockdown); none means v0.4.4 or older
int saveVer;
Dictionary<long, string[]> savedLight = new Dictionary<long, string[]>();   // breach alarm lights' own look, from before a reload

StringBuilder rep = new StringBuilder();
int lastScan = -100000, peak = 0, peakTick = 0;
bool needScan = true, firstRun = true;
string cmdMsg = "";

static readonly HashSet<string> RESERVED = new HashSet<string> { "int", "ext", "toggle", "force", "override", "purge", "once", "autopurge", "on", "off", "lock", "unlock", "maint", "refill", "tanks", "lights", "confirm", "solo" };
const string VALID = "See the AtmOS reference sheet for commands.";

public Program()
{
	Runtime.UpdateFrequency = UpdateFrequency.Update10;
	foreach (string line in Storage.Split('\n'))
	{
		string[] p = line.Split('\t');
		long id; int r;
		if (p[0] == "A" && p.Length >= 7) savedAirlock[p[1]] = p;
		else if (p[0] == "D" && p.Length == 3 && long.TryParse(p[1], out id) && int.TryParse(p[2], out r)) savedDoor[id] = r;
		else if (p[0] == "R" && p.Length == 2) savedBreach.Add(p[1]);
		else if (p[0] == "H" && p.Length == 2) savedHold.Add(p[1]);
		else if (p[0] == "L" && p.Length == 2) savedLock.Add(p[1]);
		else if (p[0] == "S" && p.Length == 7 && long.TryParse(p[1], out id)) savedLight[id] = p;
		else if (p[0] == "V" && p.Length == 2) int.TryParse(p[1], out saveVer);
		else if (p[0] == "K") lockdown = true;
	}
}

public void Save()
{
	var sb = new StringBuilder("V\t2\n");
	foreach (Airlock a in airlocks)
		sb.Append("A\t").Append(a.key).Append('\t').Append(a.side).Append('\t').Append(a.target).Append('\t')
		  .Append(a.lastCycle).Append('\t').Append(a.autoState).Append('\t').Append(a.locked).Append('\t').Append(a.maint ? 1 : 0).Append('\t').Append(a.Owes() ? 1 : 0).Append('\n');
	foreach (Door d in zdoors)
		if (d.lockReason > 0) sb.Append("D\t").Append(d.door.EntityId).Append('\t').Append(d.lockReason).Append('\n');
	if (lockdown) sb.Append("K\n");
	foreach (Room r in rooms)
	{
		if (r.breached) sb.Append("R\t").Append(r.key).Append('\n');
		if (r.maint) sb.Append("H\t").Append(r.key).Append('\n');
		if (r.lk > 0) sb.Append("L\t").Append(r.key).Append('\n');
		if (r.breached) foreach (var kv in r.saved)
		{
			Color c = r.savedC[kv.Key];
			float[] v = kv.Value;
			sb.Append("S\t").Append(kv.Key.EntityId).Append('\t').Append(c.R).Append(',').Append(c.G).Append(',').Append(c.B)
			  .Append('\t').Append(v[0]).Append('\t').Append(v[1]).Append('\t').Append(v[2]).Append('\t').Append(v[3]).Append('\n');
		}
	}
	Storage = sb.ToString();
}

// One unexpected error must not stop the script, and breach sealing with it. Each room, airlock and
// part of the run is guarded on its own, so the rest carry on; the error is shown on the info panel
// until 10 s pass without one, and forces a rescan (a stale block is the usual cause) at most every 10 s
string crash = "";
int crashAt, crashScan = -100;
public void Main(string argument, UpdateType src)
{
	try { Step(argument, src); }
	catch (Exception e) { Crash(e); Echo(TITLE + " v" + VERSION + "\n\nERROR, still running: " + crash); }
}

void Crash(Exception e)
{
	if (crash == "") lastRep = -100;   // show it right away
	crash = e.Message;
	crashAt = Cfg.Tick;
	if (Cfg.Tick - crashScan >= 60) { needScan = true; crashScan = Cfg.Tick; }
}

void Safe(Action a)
{
	try { a(); }
	catch (Exception e) { Crash(e); }
}

void Step(string argument, UpdateType src)
{
	Cfg.Tick++;
	if (Me.CustomData != lastCD)
	{
		LoadSettings();
		lastCD = Me.CustomData;
		needScan = true;
		lastRep = -100;
	}

	string arg = argument.Trim();
	if (arg.ToLower() == "rescan confirm")
	{
		foreach (Airlock a in airlocks) a.known.Clear();
		foreach (Room r in rooms) r.known.Clear();
		arg = "rescan";
	}
	if (arg.ToLower() == "rescan") { needScan = true; arg = ""; cmdMsg = ""; }
	if (arg.ToLower() == "perf") { perfOn = true; perfRuns = perfPeak = 0; perfSum = 0; perfMs = 0; perfFrom = Cfg.Tick; cmdMsg = "perf: measuring from now."; lastRep = -100; arg = ""; }
	bool scanned = scanAt >= 0 || needScan || Cfg.Tick - lastScan >= Cfg.RescanTicks || AnyClosed();
	if (arg != "") heldArg = arg;
	if (scanned)
	{
		lastRep = -100;
		// a scan still going, or one that used most of this run: hold everything until the next
		if (!Scan() || Runtime.CurrentInstructionCount > SCAN_BUDGET * 2 / 3)
		{
			if (scanAt >= 0) Echo(TITLE + " v" + VERSION + "\n\nScanning blocks: " + scanAt + " / " + scanAll.Count);
			else Echo(repS);
			return;
		}
	}
	arg = heldArg ?? "";
	heldArg = null;
	if (rival != null)
	{
		Echo(TITLE + " v" + VERSION + "\n\nStanding down: '" + rival.CustomName + "' already runs AtmOS on this ship.\nOnly one copy may run per ship. Remove one.");
		return;
	}

	Network();
	if (arg != "") Command(arg);


	if (crash != "" && Cfg.Tick - crashAt >= 60) crash = "";
	if (Cfg.RoomsOn) foreach (Room r in rooms) Safe(() => UpdateRoom(r));
	Safe(Claims);
	if (Cfg.AirlocksOn)
	{
		Safe(Valves);
		foreach (Airlock a in airlocks) Safe(() => a.Update(firstRun));
		Safe(() => { UpdateIntakes(); foreach (Bridge b in bridges) b.Keep(); });
		foreach (Airlock a in airlocks) Safe(a.Finish);
	}
	foreach (Door d in zdoors) Safe(d.Update);
	Safe(ReadMain);

	// SCREENS redraw when what they show has changed, while something on them is flashing, and
	// every 5 s regardless; an idle ship draws almost nothing. Those with something to draw take
	// turns, and a run near the instruction limit leaves the rest for the next
	if (Cfg.ScreensOn) Safe(() => Screens(scanned));
	firstRun = false;
	// the info panel is rebuilt once a second, or straight after a command
	if (arg != "" || Cfg.Debug || Cfg.Tick - lastRep >= 6) { Report(); lastRep = Cfg.Tick; }
	Echo(repS);
	Perf();
}


void Screens(bool scanned)
{
	bool all = Cfg.Debug || firstRun || scanned, even = Cfg.Tick % 2 == 0;
	if (all || even) foreach (Sign g in signs) SignState(g);
	for (int i = 0; i < screens.Count; i++)
	{
		Screen sc = screens[i];
		bool d = all || (Cfg.Tick + i) % 30 == 0;
		foreach (Status st in sc.list) d |= st.Changed() || st.Live();
		if (d) sc.pending = true;
	}
	if (overviews.Count > 0 && (all || even))
	{
		List<OvRow> rows = OverviewRows();
		bool d = all || Cfg.Tick % 30 == 0 || rows.Count != ovRows.Count;
		for (int i = 0; !d && i < rows.Count; i++) d = rows[i].left != ovRows[i].left || rows[i].right != ovRows[i].right || rows[i].c != ovRows[i].c;
		ovRows = rows;
		if (d) foreach (Overview o in overviews) o.pending = true;
	}
	int total = screens.Count + overviews.Count;
	for (int k = 0; k < total && Runtime.CurrentInstructionCount < SCAN_BUDGET; k++, scrAt++)
	{
		int i = scrAt % total;
		if (i < screens.Count)
		{
			if (!screens[i].pending) continue;
			screens[i].pending = false;
			Gfx.Draw(screens[i].surface, screens[i].list);
		}
		else
		{
			Overview o = overviews[i - screens.Count];
			if (!o.pending) continue;
			o.pending = false;
			Gfx.DrawOverview(o.surface, ovRows, o.cols);
		}
	}
	if (Cfg.PbScreen && Me.SurfaceCount > 0 && (all || even)) DrawEmblem();
}

// ------------------------------------------------------------------
// PERF
// ------------------------------------------------------------------
string heldArg;   // a command that came in while a scan was running
int scrAt, lastRep = -100;
string repS = "";
List<OvRow> ovRows = new List<OvRow>();   // the overview's rows as last built

// 'perf': average and peak load and run time since the command, for testing on big builds
int perfRuns, perfPeak, perfFrom;
long perfSum;
double perfMs;
bool perfOn;

void Perf()
{
	if (!perfOn) return;
	int n = Runtime.CurrentInstructionCount;
	perfRuns++; perfSum += n; perfMs += Runtime.LastRunTimeMs;
	if (n > perfPeak) perfPeak = n;
}

void ReadMain()
{
	mainLevel = -1;
	double cap = 0, held = 0;
	foreach (IMyGasTank t in mainTanks)
	{
		cap += t.Capacity;
		held += t.Capacity * t.FilledRatio;
	}
	if (cap > 0) mainLevel = held / cap;
	Cfg.MainLevel = (float)mainLevel;
}

void DrawEmblem()
{
	int busy = 0, refill = 0;
	string fault = null;
	if (Cfg.RoomsOn)
		foreach (Room r in rooms) if (r.breached && fault == null) fault = "BREACH: " + r.name;
	if (Cfg.AirlocksOn)
		foreach (Airlock a in airlocks)
		{
			if (a.phase != 0) busy++;
			if (a.refillState == "REFILLING") refill++;
			if (a.st.Fault && fault == null) fault = "FAULT: " + a.name;
		}
	Gfx.DrawPB(Me.GetSurface(0), Cfg.AirlocksOn ? airlocks.Count : 0, busy, refill, fault);
}

// room signs and door cards: a name and one state line, shown as a card on its screen
void SignState(Sign g)
{
	string title, state;
	Color c = Cfg.PFull;
	bool alarm = false;
	if (g.room != null)
	{
		Room r = g.room;
		title = r.name;
		state = r.State();
		if (state == "BREACH") { state = "BREACH - SEALED"; c = Cfg.PLow; alarm = true; }
		else if (state == "LOCKED") c = Cfg.LockC;
		else if (state == "MAINTENANCE") c = Cfg.PMid;
		else
		{
			float p = r.Pressure();
			if (p >= 0f) { state = "AIR " + Pc(p); if (p < Cfg.RoomMin) c = Cfg.PMid; }
		}
	}
	else
	{
		title = g.label;
		state = g.door == null ? "NO DOOR" : DoorState(g.door, out c, out alarm);
	}
	Status st = g.st;
	st.Kind = g.room != null ? 1 : 2; st.Name = title; st.Label = state; st.C = c; st.Alarm = alarm;
}

// a door card's state; airlock doors show the plain door state
string DoorState(IMyDoor d, out Color c, out bool alarm)
{
	alarm = false;
	Door w;
	bool own = owner.ContainsKey(d.EntityId);
	if (doorById.TryGetValue(d.EntityId, out w) && !own)
	{
		c = Cfg.PMid;
		foreach (Room r in w.rooms) if (r.maint) return "MAINTENANCE";
		c = Cfg.LockC;
		if (w.lockReason == 2) { c = Cfg.PLow; alarm = true; return "SEALED - BREACH"; }
		if (w.lockReason == 1) return "LOCKED";
	}
	c = Cfg.PMid;
	if (d.Status == DoorStatus.Opening) return "OPENING";
	if (d.Status == DoorStatus.Closing) return "CLOSING";
	if (d.Status == DoorStatus.Closed) { c = d.Enabled ? Cfg.Dim : Cfg.LockC; return d.Enabled ? "CLOSED" : "LOCKED"; }
	c = Cfg.PFull;
	// the last 10 s of an auto-close count down
	if (w != null && !own && Cfg.DoorsOn)
	{
		int left = (Ticks(w.Limit(Cfg.CloseAfter)) - w.openTicks + 5) / 6;
		if (w.Limit(Cfg.CloseAfter) > 0f && left <= 10) { c = Cfg.PMid; return "CLOSING " + Math.Max(1, left) + "s"; }
	}
	return "OPEN";
}

bool AnyClosed()
{
	for (int i = 0; i < tracked.Count; i++)
		if (tracked[i].Closed) return true;
	return false;
}

// ------------------------------------------------------------------
// COMMANDS
// ------------------------------------------------------------------
// a room remembers its own lock; Claims() works out what that means for its doors and airlocks
// after an unlock: name the rooms left sealed because they still leak
void Leaking(List<Room> list)
{
	string b = "";
	foreach (Room r in list) if (r.breached) b += (b == "" ? "" : ", ") + r.name;
	if (b != "") cmdMsg = "Still breached: " + b + ". Patch it, or use 'maint on' to get in.";
}

void LockRoom(Room r, int reason)
{
	r.lk = reason;
	// an unlock lifts a breach only once the room holds air again ('maint on' is the way in before that)
	if (reason == 0 && r.cTicks > 0) r.breached = false;
}

// DOOR CLAIMS: every run, each door and airlock outside an airlock's own cycle takes the strongest
// claim on it: a breached room seals it (2), a locked room or 'all lock' locks it (1), else it's free.
// Shared doors need no special case: unlocking one room leaves whatever the others still claim
bool lockdown;   // 'all lock': also covers doors and airlocks in no room; (nolockdown) ones are left out

int Claim(List<Room> rs, bool noLockdown)
{
	int k = lockdown && !noLockdown ? 1 : 0;
	foreach (Room r in rs) k = Math.Max(k, r.breached ? 2 : lockdown && noLockdown || r.maint ? 0 : r.lk);
	return k;
}

void Claims()
{
	foreach (Door d in zdoors) d.lockReason = Claim(d.rooms, d.noLockdown);
	// 'override' or 'force' waives the claims standing at that moment, until they clear; a stronger one still locks it
	foreach (Airlock a in airlocks)
	{
		int k = Claim(a.rooms, a.noLockdown);
		if (a.waive) { a.waived = k; a.waive = false; }
		if (k <= a.waived) { if (k == 0) a.waived = 0; k = 0; }
		if (k != a.locked) a.SetLock(k);
	}
}

// 'door <name> open|close|toggle', by the door's own name. A room lock or breach keeps it shut;
// airlock doors go through their airlock instead
string DoorCmd(string n, string c)
{
	string k = n.ToLower();
	IMyDoor d; Door w; Airlock a;
	if (!doorByName.TryGetValue(k, out d)) return "No door named '" + n + "'.";
	if (dupDoor.Contains(k)) return "More than one door is named '" + n + "'. Rename one.";
	if (owner.TryGetValue(d.EntityId, out a)) return n + " belongs to airlock " + a.name + ": use '" + a.name + " int' or '" + a.name + " ext'.";
	bool open = c == "open" || c == "toggle" && (d.Status == DoorStatus.Closed || d.Status == DoorStatus.Closing);
	if (doorById.TryGetValue(d.EntityId, out w))
	{
		string why = null;
		bool held = false;
		foreach (Room r in w.rooms) { held |= r.maint; if (r.breached) why = r.name; }
		if (open && !held && w.lockReason > 0) return n + (why != null ? ": sealed, " + why + " is breached." : ": locked.");
		w.openTicks = 0;
	}
	if (open) { d.Enabled = true; d.OpenDoor(); }
	else d.CloseDoor();
	return null;
}


void Command(string arg)
{
	cmdMsg = "";
	string[] w = arg.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
	if (w.Length == 0) return;
	string first = w[0].ToLower();
	string last = w[w.Length - 1].ToLower();

	if (first == "all" && w.Length >= 2)
	{
		string c = w[1].ToLower();
		if (c == "lock" || c == "unlock")
		{
			lockdown = c == "lock";
			foreach (Room r in rooms) LockRoom(r, lockdown ? 1 : 0);
			Leaking(rooms);
			return;
		}
		if (c == "override") { foreach (Airlock a in airlocks) a.Command("override", true); return; }
		if (c == "purge")
		{
			var r = new StringBuilder("all purge:");
			foreach (Airlock a in airlocks)
			{
				string m = a.InPurge() || a.joinTo != null ? null : a.Command("purge", true);
				Airlock l = a.joinTo ?? a.leader;
				r.Append(' ').Append(a.name).Append(m != null ? " skipped (" + m.Substring(a.name.Length).TrimStart(':', ' ').TrimEnd('.') + ");" : l != null && l != a ? " with " + l.name + ";" : " purging;");
			}
			cmdMsg = r.ToString();
			return;
		}
		if (c == "autopurge" && w.Length == 3 && (last == "on" || last == "off"))
		{
			foreach (Airlock a in airlocks) a.Command("autopurge " + last, true);
			return;
		}
		cmdMsg = "Unknown command '" + arg + "'. " + VALID;
		return;
	}

	// 'send <ship>: <command>' passes a command to another ship's AtmOS
	int colon = arg.IndexOf(':');
	if (first == "send" && colon > 5)
	{
		string ship = arg.Substring(5, colon - 5).Trim(), c = arg.Substring(colon + 1).Trim();
		if (sendKey == "") { cmdMsg = "send: set send_key in [Network] first."; return; }
		if (c == "") { cmdMsg = "send: no command."; return; }
		long t = Now();
		IGC.SendBroadcastMessage(TITLE, ship + "\t" + c + "\t" + t + "\t" + Stamp(sendKey, ship, c, t));
		cmdMsg = "Sent to " + ship + ".";
		return;
	}
	if (first == "door" && w.Length >= 3 && (last == "open" || last == "close" || last == "toggle"))
	{
		cmdMsg = DoorCmd(string.Join(" ", w, 1, w.Length - 2), last) ?? "";
		return;
	}

	// 'maint on' / 'maint off' is two words
	bool mt = w.Length >= 3 && w[w.Length - 2].ToLower() == "maint" && (last == "on" || last == "off");
	if ((first == "room" || first == "zone") && w.Length >= (mt ? 4 : 3) && (last == "lock" || last == "unlock" || mt))
	{
		string nm = string.Join(" ", w, 1, w.Length - (mt ? 3 : 2)), n = nm.ToLower();
		Room r; Zone z;
		List<Room> list = new List<Room>();
		if (first == "room" && roomByKey.TryGetValue(n, out r)) list.Add(r);
		if (first == "zone" && zoneByKey.TryGetValue(n, out z)) list.AddRange(z.rooms);
		foreach (Room x in list)
		{
			if (mt) { x.breached &= last != "on"; x.maint = last == "on"; }   // a lock waits out maintenance
			else LockRoom(x, last == "lock" ? 1 : 0);
		}
		if (last == "unlock") Leaking(list);
		if (list.Count > 0) return;
		cmdMsg = "Unknown " + first + " '" + nm + "'.";
		return;
	}

	string cmd = "toggle", solo = "";
	if (last == "solo" && w.Length >= 3) { solo = " solo"; Array.Resize(ref w, w.Length - 1); last = w[w.Length - 1].ToLower(); }
	int nameWords = w.Length;
	string prev = w.Length >= 2 ? w[w.Length - 2].ToLower() : "";
	if ((last == "int" || last == "ext") && prev == "force") { cmd = "force " + last; nameWords -= 2; }
	else if (last == "once" && prev == "purge") { cmd = "purge once"; nameWords -= 2; }
	else if ((last == "on" || last == "off") && (prev == "autopurge" || prev == "maint")) { cmd = prev + " " + last; nameWords -= 2; }
	else if ((last == "tanks" || last == "lights") && prev == "test") { cmd = "test " + last; nameWords -= 2; }
	else if (w.Length >= 4 && prev == "to" && (w[w.Length - 3].ToLower() == "purge" || w[w.Length - 3].ToLower() == "refill")) { cmd = w[w.Length - 3].ToLower() + " to " + last; nameWords -= 3; }
	else if (last == "int" || last == "ext" || last == "toggle" || last == "override" || last == "purge" || last == "autopurge"
		|| last == "refill") { cmd = last; nameWords -= 1; }

	string name = string.Join(" ", w, 0, Math.Max(0, nameWords));
	Airlock al;
	if (nameWords > 0 && byKey.TryGetValue(name.ToLower(), out al))
	{
		string msg = al.Command(cmd + solo, true);
		if (msg != null) cmdMsg = msg;
	}
	else if (nameWords == 0)
		cmdMsg = "Command '" + arg + "' needs an airlock name. " + VALID;
	else
		cmdMsg = "Unknown airlock or command '" + arg + "'. " + VALID;
}

// ------------------------------------------------------------------
// FINDING BLOCKS
// ------------------------------------------------------------------
// A scan reads every block's tags. On a big build that's more than one run can do, so it works
// through the blocks as far as the instruction budget allows and carries on next run. Until it's
// done the script holds everything as it is (doors stay as they were) and runs nothing else
List<IMyTerminalBlock> scanAll = new List<IMyTerminalBlock>();
int scanAt = -1;   // the next block to read, -1 when no scan is running
const int SCAN_BUDGET = 30000;

bool Scan()
{
	if (scanAt < 0) { ScanStart(); GridTerminalSystem.GetBlocks(scanAll); scanAt = 0; }
	while (scanAt < scanAll.Count)
	{
		if (Runtime.CurrentInstructionCount > SCAN_BUDGET) return false;
		ScanBlock(scanAll[scanAt++]);
	}
	if (Runtime.CurrentInstructionCount > SCAN_BUDGET / 2) return false;   // linking it all up gets a run of its own
	scanAt = -1;
	scanAll.Clear();
	ScanEnd();
	return true;
}

void ScanStart()
{
	foreach (Airlock a in airlocks) a.Clear();
	foreach (Door d in doorById.Values) d.seen = false;
	foreach (Room r in rooms) r.Clear();
	foreach (Zone z in zones) z.Clear();
	oldIntakes.Clear(); oldIntakes.AddRange(intakes);
	intakes.Clear(); bridges.Clear(); screens.Clear(); overviews.Clear(); tracked.Clear(); owner.Clear(); warnings.Clear();
	zdoors.Clear(); allO2.Clear(); mainTanks.Clear(); gens.Clear(); signs.Clear(); doorByName.Clear(); dupDoor.Clear();
	ignoredBlocks = 0;
	rival = null;
}

void ScanBlock(IMyTerminalBlock b)
{
	{
		if (b == Me || b.Closed || !b.IsSameConstructAs(Me)) return;
		string cd = b.CustomData;
		// another AtmOS on this construct: the one with the lowest block id runs, the rest stand down
		if (b is IMyProgrammableBlock)
		{
			if (HasKey(cd, "breach_sealing")) { if (b.EntityId < Me.EntityId && b.IsWorking) rival = b; return; }
		}
		if (cd.IndexOf("airlock", StringComparison.OrdinalIgnoreCase) >= 0
			|| cd.IndexOf("room", StringComparison.OrdinalIgnoreCase) >= 0
			|| cd.IndexOf("zone", StringComparison.OrdinalIgnoreCase) >= 0
			|| cd.IndexOf("atmos", StringComparison.OrdinalIgnoreCase) >= 0
			|| cd.IndexOf("door", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			if (Parse(b, cd)) { ignoredBlocks++; return; }
		}
		IMyGasGenerator g = b as IMyGasGenerator;
		if (g != null) gens.Add(g);
		IMyGasTank t = b as IMyGasTank;
		if (t != null && !t.BlockDefinition.SubtypeId.Contains("Hydrogen")) allO2.Add(t);
		IMyDoor d = b as IMyDoor;
		if (d != null) { string dn = d.CustomName.ToLower(); if (doorByName.ContainsKey(dn)) dupDoor.Add(dn); doorByName[dn] = d; if (Cfg.ManageAll) GetDoor(d); }
	}
}

void ScanEnd()
{
	foreach (Overview ov in overviews)
		for (int i = screens.Count - 1; i >= 0; i--)
			if (screens[i].surface == ov.surface)
			{
				Warn(ov.host, "overview takes the whole screen (S03)");
				screens.RemoveAt(i);
			}
	foreach (Sign g in signs)
		if (g.find != null)
		{
			if (doorByName.TryGetValue(g.find.ToLower(), out g.door)) tracked.Add(g.door);
			else Warn(g.host, "no door named '" + g.find + "' (S06)");
			if (dupDoor.Contains(g.find.ToLower())) Warn(g.host, "two doors named '" + g.find + "' (S07)");
		}

	for (int i = airlocks.Count - 1; i >= 0; i--)
		if (!airlocks[i].seen) { byKey.Remove(airlocks[i].key); airlocks.RemoveAt(i); }
	airlocks.Sort((x, y) => string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase));
	for (int i = rooms.Count - 1; i >= 0; i--)
		if (!rooms[i].seen) { roomByKey.Remove(rooms[i].key); rooms.RemoveAt(i); }
	rooms.Sort((x, y) => string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase));
	for (int i = zones.Count - 1; i >= 0; i--)
		if (!zones[i].seen) { zoneByKey.Remove(zones[i].key); zones.RemoveAt(i); }
	zones.Sort((x, y) => string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase));
	foreach (long id in new List<long>(doorById.Keys))
		if (!doorById[id].seen) doorById.Remove(id);

	foreach (Door d in doorById.Values)
	{
		Airlock a;
		if (owner.TryGetValue(d.door.EntityId, out a))
		{
			foreach (Room r in d.rooms)
			{
				if (!r.airlocks.Contains(a)) r.airlocks.Add(a);
				if (!r.allDoors.Contains(d)) r.allDoors.Add(d);
				if (!a.rooms.Contains(r)) a.rooms.Add(r);
			}
			continue;
		}
		zdoors.Add(d);
		foreach (Room r in d.rooms)
		{
			if (!r.doors.Contains(d)) r.doors.Add(d);
			if (!r.allDoors.Contains(d)) r.allDoors.Add(d);
		}
		int lr;
		if (d.isNew && savedDoor.TryGetValue(d.door.EntityId, out lr) && lr == 1 && d.rooms.Count == 0 && saveVer < 2) lockdown = true;
		d.isNew = false;
	}

	for (int i = intakes.Count - 1; i >= 0; i--)
		if (owner.ContainsKey(intakes[i].vent.EntityId))
		{
			Warn(intakes[i].vent, "chamber vent and intake: intake ignored (T08)");
			foreach (Airlock a in intakes[i].served) a.intakeCount--;
			intakes.RemoveAt(i);
		}
	for (int i = bridges.Count - 1; i >= 0; i--)
	{
		bool bad = owner.ContainsKey(bridges[i].vent.EntityId);
		foreach (Intake ik in intakes) if (ik.vent == bridges[i].vent) bad = true;
		if (bad)
		{
			Warn(bridges[i].vent, "bridge and intake or chamber vent: bridge ignored (T08)");
			foreach (Airlock a in bridges[i].served) a.bridges.Remove(bridges[i]);
			bridges.RemoveAt(i);
		}
	}

	// an intake that isn't in a room can't tell when the room it draws from opens up
	foreach (Intake ik in intakes)
	{
		bool known = false;
		foreach (Room r in rooms) if (r.vents.Contains(ik.vent)) known = true;
		foreach (Airlock a in ik.served) if (a.bridges.Count > 0) known = true;
		if (!known) Warn(ik.vent, "refill source has no room (A08)");
	}

	HashSet<IMyGasTank> airlockTanks = new HashSet<IMyGasTank>();
	foreach (Airlock a in airlocks) foreach (IMyGasTank t in a.tanks) airlockTanks.Add(t);
	foreach (IMyGasTank t in allO2) if (!airlockTanks.Contains(t)) mainTanks.Add(t);

	// (skipped while a valve has an airlock's tanks joined to the main loop on purpose)
	if ((Cfg.Tick - lastGapCheck >= 360 || needScan) && !sets.Exists(t => t.flow))
	{
		lastGapCheck = Cfg.Tick;
		gapWarnings.Clear();
		foreach (IMyGasTank t in airlockTanks)
		{
			if (!t.HasInventory) continue;
			IMyTerminalBlock hit = null;
			foreach (IMyGasGenerator g in gens) if (hit == null && g.HasInventory && t.GetInventory(0).IsConnectedTo(g.GetInventory(0))) hit = g;
			foreach (IMyGasTank m in mainTanks) if (hit == null && m.HasInventory && t.GetInventory(0).IsConnectedTo(m.GetInventory(0))) hit = m;
			if (hit != null) gapWarnings.Add("GAP BROKEN: airlock tank '" + t.CustomName + "' is linked by conveyor to '" + hit.CustomName + "' (A10)");
		}
	}

	foreach (Airlock a in airlocks)
	{
		a.partners.Clear(); a.shares.Clear();
		foreach (Airlock o in airlocks)
			if (o != a)
				foreach (IMyGasTank t in a.tanks)
					if (o.tanks.Contains(t)) { a.shares.Add(o); break; }
	}
	// airlocks linked through shared tanks, however indirectly, form one tank set
	// a rescan rebuilds the sets; one refilling through its valve carries on where it was
	var was = new Dictionary<Airlock, TankSet>();
	foreach (Airlock a in airlocks) { if (a.set != null) was[a] = a.set; a.set = null; }
	foreach (Airlock a in airlocks)
	{
		if (a.set != null) continue;
		TankSet t = new TankSet(), p;
		if (was.TryGetValue(a, out p)) { t.flow = p.flow; t.goal = p.goal; t.best = p.best; t.still = p.still; t.rest = p.rest; t.ready = p.ready; }
		t.members.Add(a); a.set = t;
		for (int i = 0; i < t.members.Count; i++)
			foreach (Airlock o in t.members[i].shares)
				if (o.set == null) { o.set = t; t.members.Add(o); }
	}
	foreach (Airlock a in airlocks) foreach (Airlock o in a.set.members) if (o != a) a.partners.Add(o);
	sets.Clear();
	foreach (Airlock a in airlocks)
	{
		if (!sets.Contains(a.set)) sets.Add(a.set);
		foreach (IMyGasTank k in a.tanks) if (!a.set.tanks.Contains(k)) a.set.tanks.Add(k);
		foreach (IMyShipConnector c in a.valves) if (!a.set.valves.Contains(c)) a.set.valves.Add(c);
	}
	foreach (Airlock a in airlocks)
	{
		a.Check(warnings);
		CheckName(a.name, "Airlock");
		if (a.isNew) { a.Restore(savedAirlock); a.isNew = false; }
	}
	foreach (Room r in rooms)
	{
		CheckName(r.name, "Room");
		if (r.isNew) { if (savedBreach.Contains(r.key)) r.breached = true; if (savedHold.Contains(r.key)) r.maint = true; if (savedLock.Contains(r.key)) r.lk = 1; r.isNew = false; }
		Lost(r.known, warnings, "Room " + r.name, "door", r.allDoors.Count);
		Lost(r.known, warnings, "Room " + r.name, "vent", r.vents.Count);
	}
	// a room reloaded mid-breach: its lights are already red, so take their own look from the save
	foreach (Room r in rooms)
		if (r.breached && !r.alarm)
			foreach (IMyLightingBlock l in r.lights)
			{
				string[] v;
				Color c;
				float a, b, o, e;
				if (!savedLight.TryGetValue(l.EntityId, out v) || !ParseColor(v[2], out c) || !float.TryParse(v[3], out a)
					|| !float.TryParse(v[4], out b) || !float.TryParse(v[5], out o) || !float.TryParse(v[6], out e)) continue;
				r.savedC[l] = c;
				r.saved[l] = new float[] { a, b, o, e };
				r.alarm = true;
			}
	savedLight.Clear();
	foreach (Zone z in zones)
	{
		CheckName(z.name, "Zone");
		z.rooms.Sort((x, y) => string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase));
	}

	lastScan = Cfg.Tick;
	needScan = false;
}

// warn when something that had parts now has fewer (rebuilt blocks lose their Custom Data)
public static void Lost(Dictionary<string, int> known, List<string> w, string who, string what, int n)
{
	int k;
	if (known.TryGetValue(what, out k) && n < k)
		w.Add(who + ": had " + k + " " + what + (k > 1 ? "s" : "") + ", now " + n + "; 'rescan confirm' (A09)");
	else known[what] = n;
}

void CheckName(string name, string what)
{
	string n = name.ToLower();
	string[] w = n.Split(' ');
	if (n == "all" || n == "zone" || n == "room" || RESERVED.Contains(w[w.Length - 1]))
		warnings.Add(what + " '" + name + "': name not allowed (T06)");
}

// setup warnings are a short hint and a code; the guide has the full story for each code
void Warn(IMyTerminalBlock b, string msg) { warnings.Add("'" + b.CustomName + "': " + msg); }
void Fit(IMyTerminalBlock b, string tag) { Warn(b, "'" + tag + "' doesn't fit this block (T02)"); }
void NoOpt(IMyTerminalBlock b, string o) { Warn(b, "(" + o + ") doesn't apply here (T05)"); }

Airlock GetAirlock(string name)
{
	string key = name.ToLower();
	Airlock a;
	if (!byKey.TryGetValue(key, out a)) { a = new Airlock(name, key); byKey[key] = a; airlocks.Add(a); }
	a.seen = true;
	return a;
}

Room GetRoom(string name)
{
	string key = name.ToLower();
	Room r;
	if (!roomByKey.TryGetValue(key, out r)) { r = new Room(name, key); roomByKey[key] = r; rooms.Add(r); }
	r.seen = true;
	return r;
}

Zone GetZone(string name)
{
	string key = name.ToLower();
	Zone z;
	if (!zoneByKey.TryGetValue(key, out z)) { z = new Zone(name, key); zoneByKey[key] = z; zones.Add(z); }
	z.seen = true;
	return z;
}

Door GetDoor(IMyDoor d)
{
	Door z;
	if (!doorById.TryGetValue(d.EntityId, out z)) { z = new Door(d); doorById[d.EntityId] = z; }
	if (!z.seen) { z.seen = true; z.Reset(); }
	return z;
}

bool Parse(IMyTerminalBlock b, string cd)
{
	string[] lines = cd.Split('\n');
	foreach (string raw in lines)
	{
		string l = raw.Trim().ToLower().Replace(" ", "");
		if (l == "atmos:ignore") return true;
	}

	bool used = false;
	blockRooms.Clear(); blockZones.Clear();
	blockClose = -1f;
	string tag, rest;
	Opts o;
	foreach (string raw in lines)
		if (SplitTag(raw, out tag, out rest, out o) && tag == "atmos" && o.close >= 0f) blockClose = o.close;
	foreach (string raw in lines)
	{
		if (!SplitTag(raw, out tag, out rest, out o)) continue;
		string l = raw.Trim();
		int role;
		if (tag == "airlock") role = 0;
		else if (tag == "airlock int") role = 1;
		else if (tag == "airlock ext") role = 2;
		else if (tag == "airlock intake") role = 3;
		else if (tag == "airlock bridge") role = 7;
		else if (tag == "airlock valve") role = 5;
		else if (tag == "room") role = 4;
		else if (tag == "zone") role = 6;
		else if (tag == "atmos") role = 8;
		else if (tag == "door") role = 9;
		else
		{
			// a line that looks like ours but isn't a tag would otherwise be ignored without a word
			string w = tag.Split(' ')[0];
			if (w == "airlock" || w == "airlocks" || w == "room" || w == "zone" || w == "door" || w == "atmos")
				Warn(b, "'" + l.Substring(0, l.IndexOf(':') + 1) + "' isn't an AtmOS tag (T01)");
			continue;
		}

		List<int> scr = o.scr;
		int lightN = o.n;
		if (o.bad) Warn(b, MARK);
		if (rest == "" && role != 8) { Warn(b, "'" + tag + ":' has no name (T03)"); continue; }

		bool ok;
		if (role == 8) ok = AssignAtmos(b, rest.ToLower(), o);
		else if (role == 9) ok = AssignCard(b, l);
		else if (role == 6) { Zone z = GetZone(rest); if (!blockZones.Contains(z)) blockZones.Add(z); ok = true; }
		else if (role == 4) ok = AssignRoom(b, GetRoom(rest), o);
		else ok = Assign(GetAirlock(rest), b, role, o, scr, lightN);
		if (ok) used = true;
	}

	if (blockZones.Count > 0)
	{
		if (!(b is IMyAirVent)) Warn(b, "'Zone:' goes on a room vent (R01)");
		else if (blockRooms.Count == 0) Warn(b, "'Zone:' with no 'Room:' (R02)");
		else
			foreach (Zone z in blockZones)
				foreach (Room r in blockRooms)
					if (!z.rooms.Contains(r)) z.rooms.Add(r);
	}
	if (used && !tracked.Contains(b)) tracked.Add(b);
	return false;
}

// one screen, any mix of airlock, room, and door cards, in the order they're tagged
void Card(IMyTextSurface surf, Status st)
{
	Screen s = null;
	foreach (Screen x in screens) if (x.surface == surf) { s = x; break; }
	if (s == null) { s = new Screen(surf); screens.Add(s); }
	if (!s.list.Contains(st)) s.list.Add(st);
}

List<IMyTextSurface> Surfaces(IMyTerminalBlock b, List<int> scr)
{
	List<IMyTextSurface> res = new List<IMyTextSurface>();
	IMyTextPanel lcd = b as IMyTextPanel;
	IMyTextSurfaceProvider prov = b as IMyTextSurfaceProvider;
	int count = lcd != null ? 1 : (prov != null ? prov.SurfaceCount : 0);
	if (count == 0) return res;
	if (scr.Count == 0) scr.Add(0);
	foreach (int n in scr)
	{
		int idx = n;
		if (idx >= count) { Warn(b, "no screen @" + idx + ", using @0 (S01)"); idx = 0; }
		IMyTextSurface s = lcd != null ? (IMyTextSurface)lcd : prov.GetSurface(idx);
		if (!res.Contains(s)) res.Add(s);
	}
	return res;
}

bool AssignAtmos(IMyTerminalBlock b, string what, Opts o)
{
	List<int> scr = o.scr;
	if (what == "")
	{
		IMyDoor d = b as IMyDoor;
		if (d == null) { Fit(b, "AtmOS: (close)"); return false; }
		Door zd = GetDoor(d);
		if (zd.closeTag < 0f) zd.closeTag = blockClose;
		return true;
	}
	if (what != "overview") { Warn(b, "'AtmOS: " + what + "' isn't known (S08)"); return false; }
	List<IMyTextSurface> list = Surfaces(b, scr);
	if (list.Count == 0) { Warn(b, NOSCR); return false; }
	// (oxygen, airlocks | rooms, zones): the sections in each column, in that order, up to 3 columns.
	// A section may sit in more than one. None listed = every section in one column
	List<List<int>> cols = new List<List<int>>();
	foreach (string part in string.Join(",", o.words).Split('|'))
	{
		List<int> col = new List<int>();
		foreach (string raw in part.Split(','))
		{
			string w = raw.Trim();
			int i = Array.IndexOf(SECTIONS, w);
			if (i >= 0) col.Add(i);
			else if (w != "") Warn(b, "'" + w + "' isn't an overview section (S04)");
		}
		if (col.Count == 0) continue;
		if (cols.Count == 3) { Warn(b, "more than 3 columns (S05)"); break; }
		cols.Add(col);
	}
	if (cols.Count == 0) { cols.Add(new List<int>()); for (int i = 0; i < SECTIONS.Length; i++) cols[0].Add(i); }
	foreach (IMyTextSurface surf in list)
	{
		Overview ov = null;
		foreach (Overview x in overviews) if (x.surface == surf) ov = x;
		if (ov == null) { ov = new Overview(surf); overviews.Add(ov); }
		ov.cols = cols; ov.host = b;
	}
	return true;
}

static readonly string[] SECTIONS = { "oxygen", "airlocks", "bridges", "valves", "rooms", "zones", "security" };

// a screen showing one room (Room: X) or one door (Door: block name | label)
public class Sign
{
	public Room room;
	public IMyDoor door;
	public IMyTerminalBlock host;
	public string find, label;
	public Status st = new Status();
}

// door names often have parentheses, "Sliding Door (Atrium > Operations)", so the line is read whole:
// options go after the label, "| Ops (@1)", or with no label in a last pair of parentheses holding @N
bool AssignCard(IMyTerminalBlock b, string line)
{
	if (b is IMyDoor) { Fit(b, "Door:"); return false; }
	string body = line.Substring(line.IndexOf(':') + 1).Trim(), find, label, os = "";
	int bar = body.IndexOf('|');
	find = (bar < 0 ? body : body.Substring(0, bar)).Trim();
	label = bar < 0 ? "" : body.Substring(bar + 1).Trim();
	string tail = bar < 0 ? find : label;
	int p = tail.LastIndexOf('(');
	if (p >= 0 && (bar >= 0 || tail.IndexOf('@', p) > 0))
	{
		os = tail.Substring(p + 1).TrimEnd(')');
		tail = tail.Substring(0, p).Trim();
		if (bar < 0) find = tail; else label = tail;
	}
	if (label == "") label = find;
	Opts o = new Opts(os);
	List<IMyTextSurface> list = Surfaces(b, o.scr);
	if (list.Count == 0) { Warn(b, NOSCR); return false; }
	foreach (IMyTextSurface s in list) { Sign g = new Sign(); g.find = find; g.label = label == "" ? find : label; g.host = b; signs.Add(g); Card(s, g.st); }
	return true;
}

bool AssignRoom(IMyTerminalBlock b, Room r, Opts o)
{
	if (!blockRooms.Contains(r)) blockRooms.Add(r);
	IMyDoor door = b as IMyDoor;
	if (door != null)
	{
		Door zd = GetDoor(door);
		if (!zd.rooms.Contains(r)) zd.rooms.Add(r);
		zd.tagged = true;
		if (o.close >= 0f) zd.closeTag = o.close;
		else if (zd.closeTag < 0f) zd.closeTag = blockClose;
		if (o.nolockdown) zd.noLockdown = true;
		return true;
	}
	IMyAirVent v = b as IMyAirVent;
	if (v != null) { if (!r.vents.Contains(v)) r.vents.Add(v); return true; }
	IMyLightingBlock l = b as IMyLightingBlock;
	if (l != null) { if (!r.lights.Contains(l)) r.lights.Add(l); return true; }
	IMySoundBlock s = b as IMySoundBlock;
	if (s != null) { if (!r.sounds.Contains(s)) r.sounds.Add(s); return true; }
	List<IMyTextSurface> sl = Surfaces(b, o.scr);
	foreach (IMyTextSurface x in sl) { Sign g = new Sign(); g.room = r; signs.Add(g); Card(x, g.st); }
	if (sl.Count > 0) return true;
	Fit(b, "Room:");
	return false;
}

bool Assign(Airlock a, IMyTerminalBlock b, int role, Opts o, List<int> scr, int lightN)
{
	string[] roleName = { "Airlock:", "Airlock Int:", "Airlock Ext:", "Airlock Intake:", "", "Airlock Valve:", "", "Airlock Bridge:" };
	if (role == 5)
	{
		IMyShipConnector valve = b as IMyShipConnector;
		if (valve == null) { Fit(b, "Airlock Valve:"); return false; }
		if (!a.valves.Contains(valve)) a.valves.Add(valve);
		return true;
	}
	if (o.home > 0) a.home = o.home;
	if (o.nolockdown) a.noLockdown = true;

	IMyDoor door = b as IMyDoor;
	if (door != null)
	{
		if (role != 1 && role != 2) { Warn(b, "is a door: use 'Airlock Int:' or 'Ext:' (T02)"); return false; }
		Own(b, a);
		Door d = GetDoor(door);
		if (o.close >= 0f) d.closeTag = o.close;
		else if (d.closeTag < 0f) d.closeTag = blockClose;
		if (o.purge && role == 1) NoOpt(b, "purge");
		if (o.purge && role == 2) { a.purgeDoors.Add(d); return true; }
		d.mode = o.manual ? 2 : o.auto ? 1 : 0;
		d.noPurge = o.nopurge;
		d.noRefill = o.norefill;
		if (o.norefill && role == 2) NoOpt(b, "norefill");
		(role == 1 ? a.inner : a.outer).Add(d);
		return true;
	}

	IMyAirVent vent = b as IMyAirVent;
	if (vent != null)
	{
		if (role == 0) { Own(b, a); a.vents.Add(vent); }
		else if (role == 1) a.inRef.Add(vent);
		else if (role == 2) a.outRef.Add(vent);
		else if (role == 7)
		{
			if (o.min >= 0f) NoOpt(b, "min N");
			Bridge br = null;
			foreach (Bridge x in bridges) if (x.vent == vent) { br = x; break; }
			if (br == null) { br = new Bridge(vent); bridges.Add(br); }
			if (!br.served.Contains(a)) br.served.Add(a);
			if (!a.bridges.Contains(br)) a.bridges.Add(br);
		}
		else
		{
			Intake ik = null;
			foreach (Intake x in intakes) if (x.vent == vent) { ik = x; break; }
			if (ik == null)
			{
				// keep an intake's state (a pause in progress) across rescans
				foreach (Intake x in oldIntakes) if (x.vent == vent) { ik = x; ik.served.Clear(); break; }
				if (ik == null) ik = new Intake(vent);
				ik.min = -1f;
				intakes.Add(ik);
			}
			if (o.min >= 0f) ik.min = o.min;
			if (!ik.served.Contains(a)) { ik.served.Add(a); a.intakeCount++; }
		}
		return true;
	}
	if (role == 7) { Fit(b, "Airlock Bridge:"); return false; }

	IMyGasTank tank = b as IMyGasTank;
	if (tank != null)
	{
		if (b.BlockDefinition.SubtypeId.Contains("Hydrogen")) { Warn(b, "hydrogen tank, ignored (T09)"); return false; }
		if (role != 0) { Warn(b, "is a tank: use 'Airlock:' (T02)"); return false; }
		if (!a.tanks.Contains(tank)) a.tanks.Add(tank);
		return true;
	}

	IMySensorBlock sensor = b as IMySensorBlock;
	if (sensor != null)
	{
		if (role == 3) { Fit(b, "Airlock Intake:"); return false; }
		if (o.beam && role != 2) { NoOpt(b, "beam"); return false; }
		(o.beam ? a.beams : role == 0 ? a.chSensors : role == 1 ? a.inSensors : a.outSensors).Add(sensor);
		return true;
	}

	IMyLightingBlock light = b as IMyLightingBlock;
	if (light != null)
	{
		if (role == 3) { Fit(b, "Airlock Intake:"); return false; }
		if (scr.Count > 0) Warn(b, MARK);
		LightRef lr = new LightRef(light, lightN, o.simple ? 1 : o.full ? 2 : 0);
		lr.service = o.service; lr.solid = o.solid; lr.purge = o.purge; lr.refill = o.refill;
		(role == 0 ? a.chLights : role == 1 ? a.inLights : a.outLights).Add(lr);
		return true;
	}

	IMySoundBlock snd = b as IMySoundBlock;
	if (snd != null)
	{
		if (role == 3) { Fit(b, "Airlock Intake:"); return false; }
		(role == 0 ? a.chSounds : role == 1 ? a.inSounds : a.outSounds).Add(snd);
		return true;
	}

	List<IMyTextSurface> surfs = Surfaces(b, scr);
	if (surfs.Count > 0)
	{
		if (role != 0) { Warn(b, "is a screen: use 'Airlock:' (T02)"); return false; }
		if (lightN >= 0) Warn(b, MARK);
		foreach (IMyTextSurface surf in surfs)
		{
			Card(surf, a.st);
			a.screenCount++;
		}
		return true;
	}

	Fit(b, "Airlock");
	return false;
}

void Own(IMyTerminalBlock b, Airlock a)
{
	Airlock o;
	if (owner.TryGetValue(b.EntityId, out o) && o != a)
		Warn(b, "shared by " + o.name + " and " + a.name + " (T07)");
	else
		owner[b.EntityId] = a;
}

// ------------------------------------------------------------------
// REFILL (one intake can serve several airlocks)
// ------------------------------------------------------------------
// ------------------------------------------------------------------
// VALVES: a same-grid connector pair between a tank set and the main loop. AtmOS locks it only to
// refill: the set's tanks stockpile, so they pull from the main loop. Unlocked otherwise, and no
// main tank is ever stockpiled. A stockpiling tank gives no air, so the refill steps aside while an
// airlock of the set cycles or purges: valve unlocked first, then stockpile off
// ------------------------------------------------------------------
void Valves()
{
	foreach (TankSet t in sets)
	{
		bool cycling = false, hold = false;
		float goal = -1f;
		foreach (Airlock a in t.members)
		{
			cycling |= !a.Resting();
			hold |= a.maint;
			if (a.refilling && a.Reserve()) goal = Math.Max(goal, a.RefTo());
		}
		// no valve (its tag may have gone mid-refill), or an airlock on hold: end any refill, then hands off
		if (t.valves.Count == 0 || hold)
		{
			if (t.flow) Flow(t, null, false);
			t.ready = false;
			continue;
		}
		IMyShipConnector v = null;
		foreach (IMyShipConnector c in t.valves) if (c.IsFunctional && c.Enabled && c.Status != MyShipConnectorStatus.Unconnected) { v = c; break; }
		t.ready = v != null;
		if (t.rest > 0) t.rest--;
		double lv = t.Level();
		bool can = t.Valve() && Cfg.RefillOn && lv >= 0 && !cycling && goal >= 0f;
		if (!t.flow && can) { t.flow = true; t.goal = goal; t.best = lv; t.still = 0; }
		else if (t.flow)
		{
			if (Math.Abs(lv - t.best) > 0.005) { t.best = lv; t.still = 0; }
			else if (++t.still >= 60) { t.flow = false; t.rest = 1800; }   // 10 s without moving: try again in 5 min
			if (!can || lv >= t.goal - 0.005) t.flow = false;
		}
		Flow(t, v, t.flow);
	}
}

// valve and stockpile together: locked and stockpiling, or (valve first) unlocked and not
void Flow(TankSet t, IMyShipConnector v, bool on)
{
	t.flow = on;
	foreach (IMyShipConnector c in t.valves)
		if (on && c == v) { if (c.Status == MyShipConnectorStatus.Connectable) c.Connect(); }
		else if (c.Status == MyShipConnectorStatus.Connected) c.Disconnect();
	foreach (IMyGasTank k in t.tanks) if (k.Stockpile != on) k.Stockpile = on;
}

void UpdateIntakes()
{
	foreach (Intake ik in intakes)
	{
		if (!Cfg.RefillOn)
		{
			foreach (Airlock a in ik.served) a.SetRefillState("off (Custom Data)");
			continue;
		}
		bool want = false, busy = false, open = false, low = false;
		foreach (Airlock a in ik.served)
		{
			if (a.refilling && !a.Reserve()) low = true;
			if (a.refilling && a.Reserve() && !a.set.Valve()) want = true;
			if (a.phase != 0) busy = true;
			if (a.innerOpen) open = true;
		}
		// a room intake that drops its room below its floor pauses 10 s, then tries again. The floor is
		// (min N) on the intake, else 0 for an air bridge intake (the feed vents keep its void full),
		// else room_minimum. A floor of 0 never pauses
		// a bridge that's a room (vents tagged Room: too) only feeds the intake while every door of
		// that room is shut; with one open the intake would pull from the rooms beyond
		bool bridged = false, roomOpen = false;
		foreach (Airlock a in ik.served)
			foreach (Bridge b in a.bridges)
			{
				bridged = true;
				foreach (Room r in rooms)
					if (r.vents.Contains(b.vent)) foreach (Door d in r.allDoors) if (!d.Shut) roomOpen = true;
			}
		// an intake in a room (tagged Room: too) likewise pauses while that room has a door open
		foreach (Room r in rooms)
			if (r.vents.Contains(ik.vent)) foreach (Door d in r.allDoors) if (!d.Shut) roomOpen = true;
		float lv = ik.vent.CanPressurize ? ik.vent.GetOxygenLevel() : 0f;
		float floor = ik.min >= 0f ? ik.min : bridged ? 0f : Cfg.RoomMin;
		if (floor <= 0f) ik.wait = 0;
		else if (ik.wait > 0) ik.wait--;
		else if (ik.active >= 6 && lv < floor) ik.wait = 60;
		ik.low = ik.wait > 0;
		string pause = null;
		if (want)
		{
			if (Cfg.PauseCycling && busy) pause = "airlock busy";
			else if (open) pause = "interior door open";
			else if (roomOpen) pause = "bridge room open";
			else if (ik.low) pause = "intake room low on air";
		}
		bool on = want && pause == null;
		ik.Set(on, firstRun);
		ik.active = on ? ik.active + 1 : 0;
		string state = on ? "REFILLING" : want ? "paused, " + pause : low ? "paused, main O2 low" : "idle";
		foreach (Airlock a in ik.served) a.SetRefillState(state);
	}
}

public class Intake
{
	public IMyAirVent vent;
	public List<Airlock> served = new List<Airlock>();
	public int active = 0;
	public bool low;
	public int wait;
	public float min = -1f;   // (min N) on the intake line, else -1
	public Intake(IMyAirVent v) { vent = v; }

	public void Set(bool on, bool resync)
	{
		if (resync) { vent.Enabled = !on; vent.Depressurize = !on; }
		if (vent.Depressurize != on) vent.Depressurize = on;
		if (vent.Enabled != on) vent.Enabled = on;
	}
}

public class Bridge
{
	public IMyAirVent vent;
	public List<Airlock> served = new List<Airlock>();
	public Bridge(IMyAirVent v) { vent = v; }
	public void Keep()
	{
		if (!vent.Enabled) vent.Enabled = true;
		if (vent.Depressurize) vent.Depressurize = false;
	}
	public float Level() { return vent.CanPressurize ? vent.GetOxygenLevel() : -1f; }
}

// ------------------------------------------------------------------
// DOORS, ROOMS AND ZONES
// ------------------------------------------------------------------
// every door AtmOS manages, whether it belongs to an airlock, a room, or neither
public class Door
{
	public IMyDoor door;
	public List<Room> rooms = new List<Room>();
	public bool seen, isNew = true, tagged, noLockdown, noPurge, noRefill, big, gate;
	public float closeTag = -1f;
	public int lockReason, mode, openTicks;   // mode: 0 = auto_open setting, 1 = (auto), 2 = (manual)
	bool wasLocked;
	public Door(IMyDoor d) { door = d; }

	public void Reset()
	{
		rooms.Clear();
		tagged = noLockdown = noPurge = noRefill = false;
		closeTag = -1f;
		mode = 0;
		gate = door.BlockDefinition.SubtypeId.Contains("Gate");
		big = gate || door is IMyAirtightHangarDoor;
	}

	public DoorStatus Status { get { return door.Status; } }
	public bool Shut { get { return door.Status == DoorStatus.Closed; } }
	public bool Enabled { get { return door.Enabled; } set { if (door.Enabled != value) door.Enabled = value; } }
	public bool Locked { get { return Shut && !door.Enabled; } }

	public void Open() { Enabled = true; if (Status != DoorStatus.Open && Status != DoorStatus.Opening) door.OpenDoor(); }

	// close, then switch off once shut so it can't be opened by hand
	public void CloseLock()
	{
		if (!Shut) { Enabled = true; if (Status != DoorStatus.Closing) door.CloseDoor(); }
		else Enabled = false;
	}


	// auto-close time in seconds (0 = stays open)
	public float Limit(float def) { return closeTag >= 0f ? closeTag : gate ? Cfg.GateClose : door is IMyAirtightHangarDoor ? Cfg.HangarClose : def; }

	// auto-close by type; returns ticks left before it closes itself, or -1
	public int AutoClose(float def)
	{
		float limit = Limit(def);
		if (limit > 0f && Status == DoorStatus.Open)
		{
			if (++openTicks < Ticks(limit)) return Ticks(limit) - openTicks;
			door.CloseDoor();
		}
		openTicks = 0;
		return -1;
	}

	// doors outside airlocks: room locks and auto-close
	public void Update()
	{
		foreach (Room r in rooms)
			if (r.maint)
			{
				if (wasLocked) { door.Enabled = true; wasLocked = false; }
				return;
			}
		if (lockReason > 0) { wasLocked = true; CloseLock(); return; }
		if (wasLocked) { door.Enabled = true; wasLocked = false; }
		if (Cfg.DoorsOn) AutoClose(Cfg.CloseAfter);
	}
}

public class Room
{
	public string name, key;
	public bool seen, isNew = true, breached, armed, maint;
	public Dictionary<string, int> known = new Dictionary<string, int>();
	public List<Door> doors = new List<Door>();
	public List<Door> allDoors = new List<Door>();
	public List<IMyAirVent> vents = new List<IMyAirVent>();
	public List<IMyLightingBlock> lights = new List<IMyLightingBlock>();
	public List<IMySoundBlock> sounds = new List<IMySoundBlock>();
	public List<Airlock> airlocks = new List<Airlock>();
	public int bTicks = 0, cTicks = 0, grace;
	public HashSet<IMyAirVent> off = new HashSet<IMyAirVent>();
	public bool alarm = false;
	public Dictionary<IMyLightingBlock, float[]> saved = new Dictionary<IMyLightingBlock, float[]>();
	public Dictionary<IMyLightingBlock, Color> savedC = new Dictionary<IMyLightingBlock, Color>();
	public Room(string n, string k) { name = n; key = k; }
	public void Clear()
	{
		seen = false;
		doors.Clear(); allDoors.Clear(); vents.Clear(); lights.Clear(); sounds.Clear(); airlocks.Clear();
	}
	public int lk;   // locked by a command (room, zone, or all lock); its neighbors' locks don't count
	public string State() { return maint ? "MAINTENANCE" : breached ? "BREACH" : lk > 0 ? "LOCKED" : "OK"; }
	// lowest air in the room, -1 with no vent switched on
	public float Pressure()
	{
		float p = -1f;
		foreach (IMyAirVent v in vents) if (v.Enabled) p = Math.Min(p < 0f ? 1f : p, v.CanPressurize ? v.GetOxygenLevel() : 0f);
		return p;
	}
}

public class Zone
{
	public string name, key;
	public bool seen;
	public List<Room> rooms = new List<Room>();
	public Zone(string n, string k) { name = n; key = k; }
	public void Clear() { seen = false; rooms.Clear(); }
	public string State()
	{
		string s = "OK", b = "";
		foreach (Room r in rooms)
		{
			if (r.breached) b += (b == "" ? "BREACH: " : ", ") + r.name;
			if (r.lk > 0) s = "LOCKED";
		}
		return b == "" ? s : b;
	}
}

void UpdateRoom(Room z)
{
	// a vent switched off (by hand, or by a power script) is left out; one switched back on
	// gets 2 s to report before breach checks use it
	bool tight = true;
	float lowest = 1f;
	int on = 0;
	foreach (IMyAirVent v in z.vents)
	{
		if (!v.Enabled) { z.off.Add(v); continue; }
		if (z.off.Remove(v)) z.grace = 12;
		on++;
		if (!v.CanPressurize) tight = false;
		else lowest = Math.Min(lowest, v.GetOxygenLevel());
	}
	if (z.grace > 0) { z.grace--; on = 0; z.bTicks = 0; }
	if (on > 0 && !z.maint)
	{
		bool allClosed = true;
		foreach (Door d in z.allDoors) if (!d.Shut) { allClosed = false; break; }

		if (tight && lowest >= 0.5f) z.armed = true;
		if (!z.breached)
		{
			z.bTicks = (!tight && allClosed && z.armed) ? z.bTicks + 1 : 0;
			if (z.bTicks >= Cfg.BREACH_TICKS)
			{
				z.breached = true;
				z.bTicks = 0; z.cTicks = 0;
				foreach (IMySoundBlock s in z.sounds) s.Play();
			}
		}
		else
		{
			z.cTicks = tight ? z.cTicks + 1 : 0;
			if (z.cTicks >= 18 && Cfg.BreachAuto)
			{
				z.breached = false;
				z.armed = false;
			}
		}
	}

	if (z.breached && !z.alarm)
	{
		z.saved.Clear(); z.savedC.Clear();
		foreach (IMyLightingBlock l in z.lights)
		{
			z.savedC[l] = l.Color;
			z.saved[l] = new float[] { l.BlinkIntervalSeconds, l.BlinkLength, l.BlinkOffset, l.Enabled ? 1f : 0f };
		}
		z.alarm = true;
	}
	if (z.alarm)
	{
		if (z.breached)
			foreach (IMyLightingBlock l in z.lights) Airlock.SetLight(l, Cfg.BreachC, 0.3f, 50f, 0f, true);
		else
		{
			foreach (IMyLightingBlock l in z.lights)
			{
				float[] s;
				if (!z.saved.TryGetValue(l, out s)) continue;
				l.Color = z.savedC[l];
				l.BlinkIntervalSeconds = s[0]; l.BlinkLength = s[1]; l.BlinkOffset = s[2];
				if (s[3] >= 0f) l.Enabled = s[3] > 0f;
			}
			foreach (IMySoundBlock s in z.sounds) s.Stop();
			z.alarm = false;
			z.saved.Clear(); z.savedC.Clear();
		}
	}
}


// ------------------------------------------------------------------
// OVERVIEW SCREEN
// ------------------------------------------------------------------
public class Overview
{
	public IMyTextSurface surface;
	public bool pending = true;
	public IMyTerminalBlock host;
	public List<List<int>> cols;   // the sections in each column, by SECTIONS index
	public Overview(IMyTextSurface s) { surface = s; }
}

public class OvRow
{
	public string left, right;
	public Color c;
	public bool header, list;   // list: names that shorten to fit ("Core, Atrium +2")
	public int sec;
	public OvRow(string l, string r, Color col, bool h) { left = l; right = r; c = col; header = h; }
}

static string Pc(double v) { return v < 0 ? "--" : (v * 100.0).ToString("F0") + "%"; }

List<OvRow> OverviewRows()
{
	List<OvRow> rows = new List<OvRow>();
	Color good = Cfg.PFull, warn = Cfg.PMid, bad = Cfg.PLow, dim = Cfg.Dim;

	rows.Add(new OvRow("OXYGEN", "", dim, true));
	if (mainTanks.Count > 0)
		rows.Add(new OvRow("Main O2 (" + mainTanks.Count + (mainTanks.Count == 1 ? " tank)" : " tanks)"), Pc(mainLevel),
			mainLevel < Cfg.TankLow ? bad : mainLevel < 0.35 ? warn : good, false));
	else
		rows.Add(new OvRow("Main O2", "no tanks", dim, false));

	if (Cfg.AirlocksOn && airlocks.Count > 0)
	{
		rows.Add(new OvRow("AIRLOCKS", "", dim, true));
		foreach (Airlock a in airlocks)
		{
			Color c = a.st.Fault ? bad : a.phase != 0 || a.locked > 0 || a.maint ? warn : good;
			string r = a.st.Label + "  " + Pc(a.p) + (a.tank >= 0 ? "  tanks " + Pc(a.tank) : "");
			rows.Add(new OvRow(a.name, r, c, false));
		}
	}

	if (Cfg.AirlocksOn && bridges.Count > 0)
	{
		rows.Add(new OvRow("AIR BRIDGES", "", dim, true));
		foreach (Airlock a in airlocks)
		{
			if (a.bridges.Count == 0) continue;
			float lv = 1f;
			foreach (Bridge b in a.bridges) lv = Math.Min(lv, b.Level());
			string flow = a.refillState == "REFILLING" ? " >> " : " > ";
			string r = "MAIN " + Pc(mainLevel) + " > " + (lv < 0 ? "LEAK" : Pc(lv)) + flow + Pc(a.tank);
			rows.Add(new OvRow(a.name + " (" + a.bridges.Count + (a.bridges.Count == 1 ? " vent)" : " vents)"), r, lv < 0 ? bad : a.refillState == "REFILLING" ? warn : good, false));
		}
	}

	// one row per tank set with a valve: OPEN while it refills, and the set's tank level
	if (Cfg.AirlocksOn && sets.Exists(t => t.valves.Count > 0))
	{
		rows.Add(new OvRow("VALVES", "", dim, true));
		foreach (TankSet t in sets)
		{
			if (t.valves.Count == 0) continue;
			string n = "";
			foreach (Airlock a in t.members) n += (n == "" ? "" : ", ") + a.name;
			bool hold = t.members.Exists(a => a.maint);
			string r = (t.flow ? "OPEN >> " : hold ? "MAINTENANCE  " : !t.ready ? "OFFLINE  " : t.rest > 0 ? "NO FLOW  " : "CLOSED  ") + Pc(t.Level());
			rows.Add(new OvRow(n, r, t.flow || hold || t.ready && t.rest > 0 ? warn : t.ready ? good : bad, false));
		}
	}

	if (Cfg.RoomsOn && rooms.Count > 0)
	{
		rows.Add(new OvRow("ROOMS", "", dim, true));
		foreach (Room r in rooms)
		{
			string s = r.State();
			rows.Add(new OvRow(r.name, (r.vents.Count > 0 ? Pc(r.Pressure()) + "  " : "") + s,
				s == "BREACH" ? bad : s == "LOCKED" ? warn : good, false));
		}
	}

	// security: breaches first, then faults, doors open to space, locks, doors held open
	string breached = "", faults = "", space = "";
	int locks = 0, held = 0;
	foreach (Room r in rooms) if (r.breached) breached += (breached == "" ? "" : ", ") + r.name;
	foreach (Airlock a in airlocks)
	{
		if (a.st.Fault && a.st.Label != "BREACH") faults += (faults == "" ? "" : ", ") + a.name;
		if (a.st.Out == 3) space += (space == "" ? "" : ", ") + a.name;
		if (a.locked > 0) locks++;
		foreach (Door d in a.inner) if (!d.Shut && d.Limit(Cfg.AirlockClose) <= 0f) held++;
		foreach (Door d in a.outer) if (!d.Shut && d.Limit(Cfg.AirlockClose) <= 0f) held++;
	}
	foreach (Door d in zdoors)
	{
		if (d.lockReason > 0) locks++;
		else if (!d.Shut && d.Limit(Cfg.CloseAfter) <= 0f) held++;
	}
	rows.Add(new OvRow("SECURITY", "", dim, true));
	int li = rows.Count;
	if (Cfg.RoomsOn) rows.Add(new OvRow("Breaches", breached == "" ? "none" : breached, breached == "" ? good : bad, false));
	rows.Add(new OvRow("Faults", faults == "" ? "none" : faults, faults == "" ? good : bad, false));
	rows.Add(new OvRow("Open to space", space == "" ? "none" : space, space == "" ? good : bad, false));
	for (int i = li; i < rows.Count; i++) rows[i].list = true;
	rows.Add(new OvRow("Locked", locks + (lockdown ? " (lockdown)" : ""), locks == 0 ? good : warn, false));
	rows.Add(new OvRow("Held open", held.ToString(), held == 0 ? good : warn, false));

	if (Cfg.RoomsOn && zones.Count > 0)
	{
		rows.Add(new OvRow("ZONES", "", dim, true));
		foreach (Zone z in zones)
		{
			string s = z.State();
			rows.Add(new OvRow(z.name + " (" + z.rooms.Count + ")", s, s.StartsWith("BREACH") ? bad : s == "LOCKED" ? warn : good, false));
			rows[rows.Count - 1].list = true;
		}
	}
	int sec = 0;
	foreach (OvRow r in rows) { if (r.header) sec = Array.IndexOf(HEADS, r.left); r.sec = sec; }
	return rows;
}

static readonly string[] HEADS = { "OXYGEN", "AIRLOCKS", "AIR BRIDGES", "VALVES", "ROOMS", "ZONES", "SECURITY" };

// ------------------------------------------------------------------
// INFO PANEL
// ------------------------------------------------------------------
void Report()
{
	rep.Clear();
	rep.Append(TITLE).Append(" v").Append(VERSION).Append('\n');
	if (settingsMsg != "") rep.Append(settingsMsg).Append('\n');
	if (crash != "") rep.Append("ERROR, still running: ").Append(crash).Append('\n');
	if (cmdMsg != "") rep.Append(cmdMsg).Append('\n');

	if (!Cfg.AirlocksOn) rep.Append("\nAirlocks: switched off in [Modules]\n");
	else if (airlocks.Count == 0) rep.Append("\nNo airlocks found.\n");
	else foreach (Airlock a in airlocks)
	{
		rep.Append('\n').Append(a.name).Append(": ").Append(a.longLabel).Append('\n');
		bool dbg = Cfg.Debug;
		rep.Append("   chamber ").Append(a.p < 0 ? "N/A" : (a.p * 100f).ToString("F0") + "%");
		if (a.tank >= 0) rep.Append(", tanks ").Append((a.tank * 100.0).ToString("F0")).Append('%');
		rep.Append(", ").Append(a.Doors());
		if (dbg && a.lastCycle > 0) rep.Append(", cycle ").Append((a.lastCycle / 6f).ToString("F0")).Append('s');
		rep.Append('\n');
		if (a.refillState != "" && (dbg || a.refillState != "idle")) rep.Append(a.intakeCount == 0 ? "   refill via interior door: " : "   refill: ").Append(a.refillState).Append('\n');
		if (a.bridges.Count > 0)
		{
			float lo = 1f;
			foreach (Bridge b in a.bridges) lo = Math.Min(lo, b.Level());
			rep.Append("   air bridge: ").Append(a.bridges.Count).Append(a.bridges.Count == 1 ? " vent, " : " vents, ").Append(lo < 0 ? "NOT AIRTIGHT" : Pc(lo)).Append('\n');
		}
		rep.Append("   purge: ").Append(a.PurgeInfo()).Append('\n');
		string tdm = a.TandemInfo();
		if (tdm != "") rep.Append("   ").Append(tdm).Append('\n');
		if (dbg && a.rooms.Count > 0)
		{
			rep.Append("   opens into room");
			if (a.rooms.Count > 1) rep.Append('s');
			rep.Append(": ");
			for (int i = 0; i < a.rooms.Count; i++) rep.Append(i > 0 ? ", " : "").Append(a.rooms[i].name);
			rep.Append('\n');
		}
		if (a.testMsg != "") rep.Append("   ").Append(a.testMsg).Append('\n');
		if (dbg) rep.Append(a.Diag());
		if (a.HoldLeft() > 0) rep.Append("   automation paused ").Append((a.HoldLeft() / 6 + 59) / 60).Append(" min (override)\n");
		if (dbg) rep.Append("   ").Append(a.parts).Append('\n');
	}

	int locked = 0, untagged = 0;
	foreach (Door d in zdoors) { if (d.lockReason > 0) locked++; if (!d.tagged) untagged++; }
	if (zdoors.Count > 0 || ignoredBlocks > 0)
	{
		rep.Append("\nOther doors: ").Append(zdoors.Count).Append(" managed");
		if (untagged > 0) rep.Append(" (").Append(untagged).Append(" untagged)");
		if (!Cfg.DoorsOn) rep.Append(", auto-close off");
		if (locked > 0) rep.Append(", ").Append(locked).Append(" locked");
		if (ignoredBlocks > 0) rep.Append(", ").Append(ignoredBlocks).Append(ignoredBlocks == 1 ? " block ignored" : " blocks ignored");
		rep.Append('\n');
	}
	else rep.Append('\n');

	foreach (TankSet t in sets)
		if (t.valves.Count > 0 && !t.members.Exists(a => a.maint) && !t.Valve())
			rep.Append(t.members[0].name).Append(t.ready ? " valve: no air moved last time, trying again soon\n" : " valve: offline (is the other connector there and lined up?)\n");
	if (mainTanks.Count > 0)
		rep.Append("Main O2: ").Append(Pc(mainLevel)).Append(" in ").Append(mainTanks.Count).Append(mainTanks.Count == 1 ? " tank\n" : " tanks\n");

	if (rooms.Count > 0)
	{
		int ok = 0;
		foreach (Room r in rooms) if (r.State() == "OK") ok++;
		rep.Append("\nRooms: ").Append(rooms.Count).Append(!Cfg.RoomsOn ? ", breach sealing off" : ok == rooms.Count ? ", all OK" : "").Append('\n');
		foreach (Room r in rooms)
			if (Cfg.Debug || r.State() != "OK")
				rep.Append("   ").Append(r.name).Append(": ").Append(r.State())
				   .Append(r.vents.Count > 0 ? ", " + Pc(r.Pressure()) : ", no vent").Append(" (").Append(r.allDoors.Count).Append(r.allDoors.Count == 1 ? " door)\n" : " doors)\n");
	}
	if (zones.Count > 0 && Cfg.Debug)
	{
		rep.Append("\nZones:\n");
		foreach (Zone z in zones)
		{
			rep.Append("   ").Append(z.name).Append(": ").Append(z.State()).Append(" (");
			for (int i = 0; i < z.rooms.Count; i++) rep.Append(i > 0 ? ", " : "").Append(z.rooms[i].name);
			rep.Append(")\n");
		}
	}

	bool anyWarn = warnings.Count > 0 || gapWarnings.Count > 0;
	foreach (Bridge b in bridges) if (b.Level() < 0) anyWarn = true;
	if (anyWarn)
	{
		rep.Append("\nSETUP WARNINGS:\n");
		foreach (string w in gapWarnings) rep.Append("- ").Append(w).Append('\n');
		foreach (Bridge b in bridges)
			if (b.Level() < 0) rep.Append("- Air bridge '").Append(b.vent.CustomName).Append("': its void isn't airtight.\n");
		foreach (string w in warnings) rep.Append("- ").Append(w).Append('\n');
	}
	int load = Runtime.CurrentInstructionCount;
	if (load >= peak || Cfg.Tick - peakTick >= 360) { peak = load; peakTick = Cfg.Tick; }
	rep.Append("\nScript load: ").Append(load).Append(" / ").Append(Runtime.MaxInstructionCount).Append(" (peak ").Append(peak).Append(')');
	if (perfOn && perfRuns > 0)
		rep.Append("\nPerf, last ").Append((Cfg.Tick - perfFrom) / 6).Append(" s: ").Append(perfSum / perfRuns).Append(" average, ").Append(perfPeak)
		   .Append(" peak; ").Append((perfMs / perfRuns).ToString("F3")).Append(" ms a run, ").Append((perfMs * 6 / Math.Max(1, Cfg.Tick - perfFrom)).ToString("F3")).Append(" ms a second");
	repS = rep.ToString();
}
// ------------------------------------------------------------------
// SCREENS
// ------------------------------------------------------------------
public class Screen
{
	public IMyTextSurface surface;
	public bool pending = true;
	public List<Status> list = new List<Status>();
	public Screen(IMyTextSurface s) { surface = s; }
}

public class Status
{
	public int Kind;                 // 0 airlock, 1 room, 2 door
	public Color C;                  // room and door cards: the state's color
	public bool Alarm;               // room and door cards: breach
	public string Name = "", Label = "";
	public float Pressure = -1f;
	public float Tank = -1f;
	public int Eta = -1;
	public bool Fault, Breach;
	public int Mark, Purge;
	public int In = -1, Out = -1;    // door markers: -1 none, 0 locked, 1 unlocked, 2 open, 3 open to space, 4 fault
	public float Timer = -1f;        // auto-purge wait 0..1, -1 = none

	// on-change screens: has anything a card shows changed since the last run? Worked out once a
	// run, from the same fields the card is drawn from
	int seen = -1, k1, k2, k3, k4, k5;
	string n0, l0;
	bool changed;
	public bool Changed()
	{
		if (seen == Cfg.Tick) return changed;
		seen = Cfg.Tick;
		int a = (int)(Pressure * 1000f), b = (int)(Tank * 1000f), c = Eta * 8 + Kind,
			d = ((((Mark * 8 + Purge) * 8 + In + 1) * 8 + Out + 1) * 128 + (int)(Timer * 50f) + 51) * 8 + (Fault ? 4 : 0) + (Breach ? 2 : 0) + (Alarm ? 1 : 0),
			e = (C.R * 256 + C.G) * 256 + C.B;
		changed = a != k1 || b != k2 || c != k3 || d != k4 || e != k5 || Name != n0 || Label != l0;
		k1 = a; k2 = b; k3 = c; k4 = d; k5 = e; n0 = Name; l0 = Label;
		return changed;
	}

	// something on the card flashes or pulses with time, so it keeps redrawing
	public bool Live() { return Alarm || Fault || Purge != 0 || In == 4 || Out == 4; }
}

public class LightRef
{
	public IMyLightingBlock l;
	public int order, mode, rank = 0, ringSize = 0;
	public bool service, solid, purge, refill;
	public LightRef(IMyLightingBlock light, int o, int m) { l = light; order = o; mode = m; }
}

// ------------------------------------------------------------------
// AIRLOCK
// ------------------------------------------------------------------
// TANK SETS: airlocks linked through shared tanks, however indirectly. The set knows which of
// them is purging and whose turn it is to fill: one at a time, longest waiting first
public class TankSet
{
	public List<Airlock> members = new List<Airlock>();
	public List<IMyGasTank> tanks = new List<IMyGasTank>();
	public List<IMyShipConnector> valves = new List<IMyShipConnector>();
	// the valve: ready = lined up and working; flow = refilling through it now; still and rest
	// watch for a refill that moves no air
	public bool ready, flow;
	public int still, rest;
	public float goal;
	public double best;

	// the lowest tank, as an airlock's own tank level is: a refill is asked for and ended on the same figure
	public double Level()
	{
		double v = -1;
		foreach (IMyGasTank t in tanks) if (v < 0 || t.FilledRatio < v) v = t.FilledRatio;
		return v;
	}

	// valve locked or tanks stockpiling, and not by a valve refill of ours (that one ends before any
	// purge). A purge now would be fed from the main loop and drain it into space, so none runs
	public bool Open()
	{
		if (flow) return false;
		foreach (IMyShipConnector c in valves) if (c.Status == MyShipConnectorStatus.Connected) return true;
		foreach (IMyGasTank k in tanks) if (k.Stockpile) return true;
		return false;
	}

	// the valve can do the refilling, so intakes and the inner-door refill leave it to it
	public bool Valve() { return ready && rest == 0; }

	public Airlock Running(Airlock except)
	{
		foreach (Airlock a in members) if (a != except && a.InPurge()) return a;
		return null;
	}

	public bool Turn(Airlock me)
	{
		foreach (Airlock o in members)
		{
			if (o == me || o.state != Airlock.P_WAIT && o.state != Airlock.P_FILL) continue;
			if (o.filling) return false;
			if (o.waitSince >= 0 && (o.waitSince < me.waitSince || (o.waitSince == me.waitSince && string.Compare(o.name, me.name) < 0))) return false;
		}
		return true;
	}
}

public class Airlock
{
	public string name, key, parts = "";
	public bool seen, isNew = true, noLockdown, waive;
	public int home = 0, waived;
	public List<IMyAirVent> vents = new List<IMyAirVent>(), inRef = new List<IMyAirVent>(), outRef = new List<IMyAirVent>();
	public List<Door> inner = new List<Door>(), outer = new List<Door>(), purgeDoors = new List<Door>();
	public List<IMyGasTank> tanks = new List<IMyGasTank>();
	public List<LightRef> chLights = new List<LightRef>(), inLights = new List<LightRef>(), outLights = new List<LightRef>();
	public List<IMySoundBlock> chSounds = new List<IMySoundBlock>(), inSounds = new List<IMySoundBlock>(), outSounds = new List<IMySoundBlock>();
	public List<IMySensorBlock> chSensors = new List<IMySensorBlock>(), inSensors = new List<IMySensorBlock>(), outSensors = new List<IMySensorBlock>();
	public List<IMySensorBlock> beams = new List<IMySensorBlock>();   // (beam): something in the doorway, the outer doors stay open
	public List<Room> rooms = new List<Room>();
	public List<Bridge> bridges = new List<Bridge>();
	public int screenCount, intakeCount, hangars;

	public int side = 0, target = 0, locked = 0;
	public int lastCycle = 0, autoState = -1;
	int[] lastWay = new int[2];   // the last cycle's length out [0] and in [1]
	int phaseTicks, okTicks, settle, stallTicks, cycleStart, readyTicks, idleTicks;
	public int purgeStart;
	int holdUntil = -1, cooldown = 0, lockTicks = 0, closeLeft = -1;
	bool purgeOnce, overrideRun, blocked, breach;
	// what the seal -> move air -> unlock path is doing: a plain cycle, a cycle out that dumps
	// the chamber air first, purge rounds, or a purge repressurizing before it hands back the ship side
	public const int CYCLE = 0, DUMP = 1, PURGE = 2, FINISH = 3;
	public int job;
	int breachTicks, intTicks, extTicks, clearTicks;
	bool callInt, callExt, playerIn;
	int ventGrace, testL, doorStill, longest;
	float doorR;
	bool chase, shut, autoP, beamHold;
	public bool owed;          // an automatic purge was interrupted: finish it once idle again
	float refillTo = -1f;      // 'refill to N', else -1 for stop_at
	double progT;
	List<Door> reopen = new List<Door>();
	public bool innerOpen;
	float progP = -1f;
	public string fault = null;
	public float p = -1f;
	public double tank = -1;
	float inP = 1f, outP = 0f;
	bool openAir;   // the air outside is open air (a planet), not another sealed room
	bool press, down;
	float lastP = -1f, rate = 0f;
	public bool refilling = false, maint;
	bool forceRefill;
	public float purgeTarget = -1f;
	float testTarget, testLast;
	double fillFrom = -1, fillCost = 0;
	int test, testStart, testStall, testPurge, testRounds, testRefill;
	public int rounds;
	string testCrew = "";
	public string refillState = "", longLabel = "", testMsg = "";
	public Dictionary<string, int> known = new Dictionary<string, int>();
	public Status st = new Status();
	static List<MyDetectedEntityInfo> seenBuf = new List<MyDetectedEntityInfo>();

	public Airlock(string n, string k) { name = n; key = k; st.Name = n; }

	public void Clear()
	{
		vents.Clear(); inRef.Clear(); outRef.Clear();
		inner.Clear(); outer.Clear(); purgeDoors.Clear();
		tanks.Clear(); valves.Clear();
		chLights.Clear(); inLights.Clear(); outLights.Clear();
		chSounds.Clear(); inSounds.Clear(); outSounds.Clear();
		chSensors.Clear(); inSensors.Clear(); outSensors.Clear(); beams.Clear();
		rooms.Clear(); bridges.Clear();
		screenCount = 0; intakeCount = 0; home = 0; noLockdown = false;
		seen = false;
	}

	public void Restore(Dictionary<string, string[]> saved)
	{
		string[] s;
		int v;
		if (saved.TryGetValue(key, out s))
		{
			if (int.TryParse(s[2], out v) && (v == 1 || v == 2)) side = v;
			if (int.TryParse(s[3], out v) && (v == 1 || v == 2)) target = v;
			if (int.TryParse(s[4], out v)) lastCycle = v;
			if (int.TryParse(s[5], out v)) autoState = v;
			if (int.TryParse(s[6], out v)) locked = v;
			if (s.Length > 7 && int.TryParse(s[7], out v)) maint = v == 1;
			if (s.Length > 8) owed = s[8] == "1";
		}
		if (side == 0) InitSide();
		if (target == 0) target = side;
		if (target != side && locked == 0) StartSeal();
	}

	public void Check(List<string> w)
	{
		if (valves.Count > 0 && tanks.Count == 0) w.Add(name + ": valve but no tanks (A05)");
		if (CanGulp() && rooms.Count == 0)
			w.Add(name + ": refill source has no room (A08)");
		var sb = new StringBuilder();
		Part(sb, vents.Count, "vent");
		Part(sb, tanks.Count, "tank");
		Part(sb, inner.Count, "interior");
		Part(sb, outer.Count, "exterior");
		Part(sb, purgeDoors.Count, "purge door");
		Part(sb, screenCount, "screen");
		Part(sb, chLights.Count + inLights.Count + outLights.Count, "light");
		Part(sb, chSounds.Count + inSounds.Count + outSounds.Count, "sound");
		Part(sb, chSensors.Count + inSensors.Count + outSensors.Count + beams.Count, "sensor");
		Part(sb, intakeCount, "intake");
		Part(sb, bridges.Count, "air bridge");
		int hb;
		hangars = HangarGroups(out hb);
		if (hangars > 0) { sb.Append(", ").Append(hangars).Append(hangars == 1 ? " hangar door (" : " hangar doors (").Append(hb).Append(" blocks)"); }
		parts = sb.Length > 0 ? sb.ToString() : "no parts";
		Lost(known, w, name, "vent", vents.Count);
		Lost(known, w, name, "tank", tanks.Count);
		Lost(known, w, name, "interior door", inner.Count);
		Lost(known, w, name, "exterior door", outer.Count);
		Lost(known, w, name, "purge door", purgeDoors.Count);
		Lost(known, w, name, "screen", screenCount);
		Lost(known, w, name, "light", chLights.Count + inLights.Count + outLights.Count);
		Lost(known, w, name, "sound block", chSounds.Count + inSounds.Count + outSounds.Count);
		Lost(known, w, name, "sensor", chSensors.Count + inSensors.Count + outSensors.Count);
		Lost(known, w, name, "intake", intakeCount);
		Lost(known, w, name, "air bridge", bridges.Count);

		if (inner.Count == 0) w.Add(name + ": no interior door (A01)");
		if (outer.Count == 0 && purgeDoors.Count == 0) w.Add(name + ": no exterior door (A02)");
		if (vents.Count == 0) w.Add(name + ": no chamber vent, interlock only (A03)");
		if (intakeCount > 0 && tanks.Count == 0) w.Add(name + ": intake but no tank (A04)");
		if (home > 0 && inSensors.Count + outSensors.Count == 0) w.Add(name + ": (home) needs sensors (A06)");
		if (bridges.Count > 0 && bridges.Count < 2 * intakeCount)
			w.Add(name + ": use 2 bridge vents per intake (A07)");

		Rank(chLights); Rank(inLights); Rank(outLights);
	}

	// hangar door blocks that touch (share a face) form one hangar door; other doors count singly
	List<IMyDoor> hTmp = new List<IMyDoor>();
	int HangarGroups(out int blocks)
	{
		hTmp.Clear();
		foreach (Door d in inner) if (d.door is IMyAirtightHangarDoor) hTmp.Add(d.door);
		foreach (Door d in outer) if (d.door is IMyAirtightHangarDoor) hTmp.Add(d.door);
		blocks = hTmp.Count;
		int groups = 0;
		while (hTmp.Count > 0)
		{
			groups++;
			List<IMyDoor> q = new List<IMyDoor> { hTmp[hTmp.Count - 1] };
			hTmp.RemoveAt(hTmp.Count - 1);
			for (int i = 0; i < q.Count; i++)
				for (int j = hTmp.Count - 1; j >= 0; j--)
					if (Touch(q[i], hTmp[j])) { q.Add(hTmp[j]); hTmp.RemoveAt(j); }
		}
		return groups;
	}

	static bool Touch(IMyDoor a, IMyDoor b)
	{
		int o = 0, n = 0;
		Ax(a.Min.X, a.Max.X, b.Min.X, b.Max.X, ref o, ref n);
		Ax(a.Min.Y, a.Max.Y, b.Min.Y, b.Max.Y, ref o, ref n);
		Ax(a.Min.Z, a.Max.Z, b.Min.Z, b.Max.Z, ref o, ref n);
		return o == 3 || (o == 2 && n == 1);
	}

	static void Ax(int a0, int a1, int b0, int b1, ref int o, ref int n)
	{
		int lo = Math.Max(a0, b0), hi = Math.Min(a1, b1);
		if (lo <= hi) o++;
		else if (lo - hi == 1) n++;
	}

	public string Doors()
	{
		int normal = 0;
		foreach (Door d in inner) if (!(d.door is IMyAirtightHangarDoor)) normal++;
		foreach (Door d in outer) if (!(d.door is IMyAirtightHangarDoor)) normal++;
		string s = normal > 0 ? normal.ToString() : "";
		if (hangars > 0) s += (s == "" ? "" : " + ") + hangars + " hangar";
		if (purgeDoors.Count > 0) s += (s == "" ? "" : " + ") + purgeDoors.Count + " purge";
		return s == "" ? "no doors" : "doors " + s;
	}

	static void Rank(List<LightRef> L)
	{
		List<LightRef> ring = new List<LightRef>();
		foreach (LightRef r in L) if (r.order >= 0) ring.Add(r);
		ring.Sort((x, y) => x.order.CompareTo(y.order));
		int n = 0;
		for (int i = 0; i < ring.Count; i++) { if (i > 0 && ring[i].order != ring[i - 1].order) n++; ring[i].rank = n; }
		foreach (LightRef r in ring) r.ringSize = n + 1;
	}

	static void Part(StringBuilder sb, int n, string what)
	{
		if (n == 0) return;
		if (sb.Length > 0) sb.Append(", ");
		sb.Append(n).Append(' ').Append(what);
		if (n > 1) sb.Append('s');
	}

	void InitSide()
	{
		Read();
		if (AnyOpen(inner)) side = 1;
		else if (AnyOpen(outer)) side = 2;
		else if (AllOff(outer) && !AllOff(inner)) side = 1;
		else if (AllOff(inner) && !AllOff(outer)) side = 2;
		else side = (p < 0f || p >= 0.5f) ? 1 : 2;
	}

	static bool AnyOpen(List<Door> d) { return !AllClosed(d); }

	static bool AllOff(List<Door> d)
	{
		if (d.Count == 0) return false;
		foreach (Door x in d) if (x.Enabled) return false;
		return true;
	}

	// ---------------- purge helpers ----------------
	List<Door> valveTmp = new List<Door>();
	List<Door> Valve()
	{
		if (purgeDoors.Count > 0) return purgeDoors;
		valveTmp.Clear();
		foreach (Door d in outer) if (!d.noPurge) valveTmp.Add(d);
		return valveTmp;
	}
	bool HasPurgeParts() { return vents.Count > 0 && tanks.Count > 0 && Valve().Count > 0; }
	bool CanPurge() { return Cfg.PurgeMode > 0 && vents.Count > 0 && tanks.Count > 0 && Valve().Count > 0; }
	// no intake vent: top the tanks up through the inner door (chamber air into the tanks, then the
	// inner door opens and the room refills the chamber), unless an Int door has (norefill)
	bool CanGulp()
	{
		if (!Cfg.RefillOn || intakeCount > 0 || tanks.Count == 0 || vents.Count == 0 || inner.Count == 0) return false;
		foreach (Door d in inner) if (d.noRefill) return false;
		return true;
	}

	// the room behind the inner door below room_minimum (its Room: vents, else Airlock Int: vents)
	bool RoomLow()
	{
		float lv = -1f;
		foreach (Door d in inner) foreach (Room r in d.rooms) { float x = r.Pressure(); if (x >= 0f && (lv < 0f || x < lv)) lv = x; }
		if (lv < 0f && inRef.Count > 0) lv = inP;
		return lv >= 0f && lv < Cfg.RoomMin;
	}
	// tanks high enough to want an automatic purge: above start_above, or still above stop_at after one was interrupted
	// owed, or an automatic purge running or about to be joined: saved, so a reload finishes it
	public bool Owes() { return owed || InPurge() && autoP || joinTo != null && joinTo.autoP; }
	bool High() { return tank > Cfg.PurgeAbove || owed && tank > Cfg.PurgeTo + 0.01; }
	// main_reserve: no automatic refill while the main loop is at or below it ('refill' still works)
	public bool Reserve() { return Cfg.MainLevel < 0f || Cfg.MainLevel > Cfg.Reserve || forceRefill; }
	public float RefTo() { return refillTo > 0f ? refillTo : Cfg.RefStop; }
	bool AutoOn() { return Cfg.PurgeMode > 0 && (autoState == -1 ? Cfg.PurgeMode == 2 : autoState == 1); }
	public int HoldLeft() { return holdUntil > Cfg.Tick ? holdUntil - Cfg.Tick : 0; }
	bool Held() { return HoldLeft() > 0; }

	public string PurgeInfo()
	{
		if (Cfg.PurgeMode == 0) return "off (Custom Data)";
		if (!CanPurge())
			return vents.Count == 0 || tanks.Count == 0 ? "needs a chamber vent and tank" : "off (no usable Ext or purge door)";
		return (AutoOn() ? "auto" : "manual") + (purgeDoors.Count > 0 ? ", via purge door" : ", via exterior door");
	}

	// ---------------- tandem purge ----------------
	// airlocks sharing a tank purge it together: one fills at a time, in turn,
	// each fires through its own valve as soon as it is full
	public List<Airlock> partners = new List<Airlock>(), shares = new List<Airlock>();   // the whole linked set; those on its own tanks
	public Airlock leader;
	public TankSet set;
	public List<IMyShipConnector> valves = new List<IMyShipConnector>();
	float stuckAt = -1f;     // an inner-door refill that stalled here isn't retried until the tanks drop further
	public int waitSince = -1;

	// ---------------- the state machine ----------------
	// An airlock is in exactly one state. Resting: IDLE, or counting down to its own purge (PURGE_IN),
	// to join a partner's (JOIN_IN) or to a refill (REFILL_IN). Cycling: SEAL, then PUMP, or DUMP and
	// DUMP_SHUT (the purge doors vent the chamber, then close). Purging: P_WAIT for its turn to fill,
	// P_FILL, P_FIRE (the valve vents it), P_SHUT (the valve closes), round again. REFILL: the inner
	// door open while the tanks draw from the room. Every move goes through Go(), which clears the
	// old state's timers, so no two states' leftovers can mix. 'job' says why a cycle is running
	public const int IDLE = 0, PURGE_IN = 1, JOIN_IN = 2, REFILL_IN = 3, SEAL = 4, PUMP = 5, DUMP_OUT = 6, DUMP_SHUT = 7,
		P_WAIT = 8, P_FILL = 9, P_FIRE = 10, P_SHUT = 11, REFILL = 12;
	public int state;
	int timer;          // the countdown of a *_IN state, in ticks
	Airlock join;       // JOIN_IN: whose purge

	void Go(int s, int t = -1)
	{
		state = s; timer = t;
		phaseTicks = settle = okTicks = stallTicks = lockTicks = 0;
		progP = p;
		waitSince = -1;
	}
	public bool Resting() { return state <= REFILL_IN; }
	bool Purging() { return state >= P_WAIT && state <= P_SHUT; }

	// the old view, for screens, saves and tests: 0 rest, 1 seal, 2 pump, 3 purge, 4 dump, 5 refill
	public int phase { get { return Resting() ? 0 : state == SEAL ? 1 : state == PUMP ? 2 : Purging() ? 3 : state == REFILL ? 5 : 4; } }
	public int countdown { get { return state == PURGE_IN || state == JOIN_IN ? timer : -1; } }
	public int gulp { get { return state == REFILL_IN ? timer : -1; } }
	public Airlock joinTo { get { return state == JOIN_IN ? join : null; } }
	public bool filling { get { return state == P_FILL; } }

	public bool InPurge() { return Purging() || state == SEAL && job == PURGE; }

	Airlock PurgingPartner() { return set.Running(this); }

	bool Eligible(bool auto)
	{
		return phase == 0 && shut && !maint && locked == 0 && !Held() && !playerIn && joinTo == null && test == 0
			&& !set.Open() && HasPurgeParts() && Cfg.PurgeMode > 0 && outP <= 0.01f && (!auto || AutoOn());
	}

	// partners get the 10 s countdown before joining; a button press on one cancels it for that one.
	// Further along a chain, only if its own tanks need it
	void Tandem(bool auto)
	{
		float to = purgeTarget >= 0f ? purgeTarget : Cfg.PurgeTo;
		foreach (Airlock o in partners)
			if (o.Eligible(auto) && (shares.Contains(o) || o.Tank() > to + 0.005)) o.Invite(this);
	}

	public void Invite(Airlock by) { Go(JOIN_IN, Cfg.COUNTDOWN); join = by; }

	// stop before the next fill if the tank is at target, allowing for the final refill of every
	// purging airlock that started on the ship side and for any fill still in progress
	bool ShouldStop()
	{
		double cost = purgeStart == 1 ? fillCost : 0;
		foreach (Airlock o in shares)
			if (o.InPurge() && (o.purgeStart == 1 || o.filling)) cost += o.fillCost > 0 ? o.fillCost : fillCost;
		double to = purgeTarget >= 0f ? purgeTarget : Cfg.PurgeTo, left = tank - cost;
		if (left <= to) return true;
		// this fill would overshoot: a smaller chamber on the same tanks takes the last round instead
		if (left - fillCost < to) foreach (Airlock o in shares) if (o.InPurge() && o.fillCost > 0 && o.fillCost < fillCost) return true;
		return false;
	}

	public string TandemInfo()
	{
		if (joinTo != null) return "joining " + joinTo.name + "'s purge in " + ((countdown + 5) / 6) + " s";
		if (!InPurge()) return "";
		string s = "";
		foreach (Airlock o in partners) if (o.InPurge() && o.leader == leader) s += (s == "" ? "" : ", ") + o.name;
		return s == "" ? "" : "tandem purge with " + s;
	}

	// ---------------- commands ----------------
	public void SetLock(int reason)
	{
		if (reason > 0 && locked == 0) Go(IDLE);
		bool wasLocked = locked > 0;
		locked = reason;
		if (reason == 0 && wasLocked && target != side) StartSeal();
	}

	public string Command(string cmd, bool manual)
	{
		if (cmd == "test lights")
		{
			chase = false;
			foreach (LightRef r in chLights) if (r.order >= 0) chase = true;
			testL = chase ? Ticks(3f * Cfg.PumpChase[0]) : 18;
			return null;
		}
		if (cmd == "maint on")
		{
			maint = true; Go(IDLE); overrideRun = false;
			test = 0; forceRefill = false; testMsg = "";
			return null;
		}
		if (cmd == "maint off")
		{
			if (!maint) return null;
			maint = false; fault = null; blocked = false;
			InitSide();
			// (air outside: a chamber at the outside pressure is resting on the exterior side)
			if (p >= 0f) side = p >= 0.5f && !(outP > 0.01f && Math.Abs(p - outP) < 0.05f) ? 1 : 2;
			target = side;
			if (side == 2 && outP > 0.01f) VentsOff(); else SetVents(side == 1);
			return null;
		}
		if (maint) return name + " is in maintenance. Run '" + name + " maint off' first.";
		if (manual)
		{
			holdUntil = -1;
			testMsg = test > 0 ? "tank test canceled" : "";
			test = 0; forceRefill = false;
		}
		if (InPurge() && autoP || joinTo != null && joinTo.autoP) owed = true;
		tank = Tank();
		idleTicks = 0;
		if (Resting()) Go(IDLE);

		if (cmd == "refill" || cmd.StartsWith("refill to "))
		{
			if (tanks.Count == 0 || (intakeCount == 0 && !CanGulp() && valves.Count == 0)) return name + ": refill needs a tank, and a valve, an intake, or a chamber vent and interior door.";
			refillTo = -1f;
			if (cmd != "refill")
			{
				float to;
				if (!float.TryParse(cmd.Substring(10).TrimEnd('%'), out to)) return name + ": 'refill to' needs a number, e.g. refill to 80.";
				to = MathHelper.Clamp(to, 0f, 100f) / 100f;
				if (to >= Cfg.PurgeAbove) return name + ": " + Pc(to) + " is at or above start_above (" + Pc(Cfg.PurgeAbove) + "), so auto-purge would vent it again.";
				refillTo = to;
			}
			if (tank >= RefTo() - 0.005) { refillTo = -1f; return name + ": tanks already at " + Pc(tank) + "."; }
			forceRefill = true;
			stuckAt = -1f; set.rest = 0;
			return Cfg.MainLevel >= 0f && Cfg.MainLevel <= Cfg.Reserve ? name + ": refilling, though main O2 is at " + Pc(Cfg.MainLevel) + ", below main_reserve." : null;
		}

		if (cmd == "autopurge" || cmd == "autopurge on" || cmd == "autopurge off")
		{
			if (Cfg.PurgeMode == 0) return name + ": purge is off in Custom Data.";
			bool on = cmd == "autopurge" ? !AutoOn() : cmd == "autopurge on";
			autoState = on ? 1 : 0;
			if (!on) { owed = false; if (Purging()) StopPurge(); }
			return null;
		}

		if (cmd == "override")
		{
			locked = 0; waive = true;
			fault = null; blocked = false;
			holdUntil = Cfg.Tick + Cfg.HoldTicks;
			overrideRun = true;
			if (Resting() && side == 1 && !breach) { Open(1, true); overrideRun = false; return null; }
			target = 1;
			StartSeal();
			return null;
		}

		if (cmd == "force int" || cmd == "force ext")
		{
			int t = cmd == "force int" ? 1 : 2;
			locked = 0; waive = true; Go(IDLE); fault = null; blocked = false; overrideRun = false;
			side = target = t;
			Open(t, false);
			return null;
		}

		if (locked > 0) return name + " is locked" + (locked == 2 ? " (room breach)" : "") + ". Unlock it, or use force / override.";

		bool solo = cmd.EndsWith(" solo");
		if (solo) cmd = cmd.Substring(0, cmd.Length - 5);
		if (cmd == "purge" || cmd == "purge once" || cmd.StartsWith("purge to ") || cmd == "test tanks")
		{
			if (!CanPurge()) return name + ": can't purge (" + PurgeInfo() + ").";
			if (set.Open()) return name + ": can't purge while its valve is locked or its tanks are on Stockpile. The purge would drain the main loop.";
			if (playerIn) return name + ": someone is in the chamber.";
			if (outP > 0.01f) return name + ": can't purge, the outside isn't vacuum.";
			if (!Resting()) return name + ": busy, try again when it's idle.";
			Airlock busy = PurgingPartner();
			if (busy != null && (solo || cmd == "test tanks")) return name + ": " + busy.name + " is purging the shared tank.";
			if (busy != null && cmd != "purge once")
			{
				StartPurge(false, busy.purgeTarget);   // join the purge already running
				leader = busy.leader;
				return null;
			}
			float to = -1f;
			if (cmd.StartsWith("purge to "))
			{
				if (!float.TryParse(cmd.Substring(9).TrimEnd('%'), out to)) return name + ": 'purge to' needs a number, e.g. purge to 30.";
				to = MathHelper.Clamp(to, 0f, 100f) / 100f;
			}
			float goal = to >= 0f ? to : Cfg.PurgeTo;
			if (cmd != "purge once" && cmd != "test tanks" && tank <= goal + 0.005)
				return name + ": tanks at " + Pc(tank) + ", already at or below " + Pc(goal) + ". Nothing to purge.";
			if (cmd == "test tanks")
			{
				if (intakeCount == 0) return name + ": the tank test needs an intake ('Airlock Intake: " + name + "').";
				test = 1; testStart = Cfg.Tick;
				testTarget = Math.Max(0f, Cfg.RefStart - 0.02f);
				to = testTarget;
				if (tank <= to) { Go(IDLE); leader = this; return null; }
			}
			StartPurge(cmd == "purge once", to);
			leader = this;
			if (!solo && cmd != "purge once") Tandem(false);
			return null;
		}

		int tg = cmd == "int" ? 1 : cmd == "ext" ? 2 : (target == 1 ? 2 : 1);
		fault = null; overrideRun = false;
		if (Purging()) StopPurge();
		if (state == REFILL) { Go(IDLE); job = CYCLE; SetVents(true); }
		if (Resting() && tg == side && !blocked)
		{
			Open(side, true);
			return null;
		}
		blocked = false;
		target = tg;
		StartSeal();
		return null;
	}

	void StartSeal()
	{
		Go(SEAL);
		cycleStart = Cfg.Tick;
		reopen.Clear();
		// (into vacuum, or the open air of a planet: there the air above the outside pressure goes, which
		// keeps the tanks from creeping up to full. Never into another sealed room)
		job = target == 2 && Cfg.DumpOnExit && CanPurge() && tank > Cfg.PurgeTo && (outP <= 0.01f || openAir) ? DUMP : CYCLE;
	}

	void StartPurge(bool once, float to = -1f)
	{
		purgeOnce = once;
		owed = false;
		purgeTarget = to;
		rounds = 0; fillFrom = -1;
		purgeStart = side;
		autoP = false;
		reopen.Clear();
		foreach (Door d in side == 1 ? inner : outer) if (!d.Shut && d.big) reopen.Add(d);
		Go(SEAL);
		job = PURGE;
	}

	void StopPurge()
	{
		Go(IDLE); job = CYCLE;
		reopen.Clear();
	}

	// ---------------- reading ----------------
	void Read()
	{
		p = -1f;
		foreach (IMyAirVent v in vents)
		{
			float x = v.CanPressurize ? v.GetOxygenLevel() : 0f;
			if (p < 0f || x < p) p = x;
		}
		inP = 1f;
		foreach (IMyAirVent v in inRef) inP = Math.Min(inP, v.CanPressurize ? v.GetOxygenLevel() : 0f);
		outP = 0f;
		// (read even when it isn't in a sealed space: outdoors on a planet it gives the air there, 0 in space)
		openAir = false;
		foreach (IMyAirVent v in outRef)
		{
			float l = v.GetOxygenLevel();
			outP = Math.Max(outP, l);
			openAir |= l > 0.01f && !v.CanPressurize;
		}
		// resting on the exterior side with air outside, the chamber vent is off or unsealed and reads
		// nothing: the chamber is at the outside pressure, so show that
		// (and on the way back in, until the woken vent reads more than that: the chamber starts from the
		// outside pressure, not from empty)
		if (side == 2 && (Resting() ? p <= 0f : target == 1 && p < outP)) p = outP;

		tank = Tank();

		innerOpen = !AllClosed(inner);
		bool allClosed = shut = !innerOpen && AllClosed(outer) && AllClosed(purgeDoors);
		bool leaky = false;
		foreach (IMyAirVent v in vents) if (!v.CanPressurize) leaky = true;
		breachTicks = (allClosed && leaky && vents.Count > 0) ? breachTicks + 1 : 0;
		if (ventGrace > 0) { ventGrace--; breachTicks = 0; }
		if (breachTicks >= Cfg.BREACH_TICKS) breach = true;
		else if (!leaky) breach = false;
	}

	// the lowest tank, read fresh (commands run before the tick's reading)
	double Tank()
	{
		double v = -1;
		foreach (IMyGasTank t in tanks) if (v < 0 || t.FilledRatio < v) v = t.FilledRatio;
		return v;
	}

	static bool AllClosed(List<Door> d)
	{
		foreach (Door x in d) if (!x.Shut) return false;
		return true;
	}

	void Sensors()
	{
		callInt = callExt = playerIn = false;
		bool anyActive = false;
		intTicks = Active(inSensors) ? intTicks + 1 : 0;
		extTicks = Active(outSensors) ? extTicks + 1 : 0;
		if (intTicks > 0 || extTicks > 0) anyActive = true;
		foreach (IMySensorBlock s in chSensors)
		{
			seenBuf.Clear();
			s.DetectedEntities(seenBuf);
			foreach (MyDetectedEntityInfo e in seenBuf)
				if (e.Type == MyDetectedEntityType.CharacterHuman || e.Type == MyDetectedEntityType.CharacterOther) playerIn = true;
		}
		if (playerIn) anyActive = true;
		clearTicks = anyActive ? 0 : clearTicks + 1;
		callInt = intTicks >= Cfg.DEBOUNCE;
		callExt = extTicks >= Cfg.DEBOUNCE;
	}

	static bool Active(List<IMySensorBlock> L)
	{
		foreach (IMySensorBlock s in L) if (s.IsActive) return true;
		return false;
	}

	// ---------------- update ----------------
	public void Update(bool firstRun)
	{
		Read();
		if (side == 0) { InitSide(); target = side; }
		Sensors();
		if (cooldown > 0) cooldown--;
		if (readyTicks > 0) readyTicks--;

		if (tank < 0 || maint) { refilling = false; forceRefill = false; refillTo = -1f; }
		else if (!refilling && (tank <= Cfg.RefStart || forceRefill)) refilling = true;
		else if (refilling && tank >= RefTo()) { refilling = false; forceRefill = false; refillTo = -1f; }
		if (owed && tank <= Cfg.PurgeTo + 0.01) owed = false;
		refillState = "";
		beamHold = false;

		if (maint) return;
		if (locked > 0) { HoldLocked(); return; }

		// a sensor call cancels a purge countdown and stops an automatic purge; manual purges and tests run on
		bool idle = state == IDLE || state == REFILL_IN;
		if ((Resting() || state == REFILL || (autoP && InPurge())) && !Held() && cooldown == 0)
		{
			if (callExt && !callInt && !(playerIn && side == 1))
			{
				if (idle && side == 2) Open(2, true); else Command("ext", false);
			}
			else if (callInt && !callExt)
			{
				if (idle && side == 1) Open(1, true); else Command("int", false);
			}
			else if (idle && home > 0 && side != home && clearTicks >= Cfg.ReturnTicks && (inSensors.Count + outSensors.Count) > 0
					 && !(home == 2 && playerIn))
			{
				clearTicks = 0;
				Command(home == 1 ? "int" : "ext", false);
			}
		}

		if (Resting()) Rest();

		if (Resting()) Hold();
		else if (state == SEAL) Seal();
		else if (state == PUMP) Pump();
		else if (Purging()) Purge();
		else if (state == REFILL) Gulp();
		else Dump();
		if (CanGulp())
			refillState = phase == 5 ? (RoomOpen() ? "paused, room open" : "REFILLING") : refilling && !Reserve() ? "paused, main O2 low" : gulp >= 0 ? "starting" : !refilling ? "idle" : RoomLow() ? "paused, room low on air" : "waits for the airlock to idle";
	}

	// the resting states: auto-purge (and joining one) waits until every door is shut, and opening
	// one cancels the countdown. A refill through the inner door waits for tanks low, the ship side,
	// idle time (or 'refill'), with its own 10 s countdown
	void Rest()
	{
		if (shut) idleTicks++;
		else { idleTicks = 0; if (state == PURGE_IN || state == JOIN_IN) Go(IDLE); }
		if (state == JOIN_IN)
		{
			if (!join.InPurge()) Go(IDLE);
			else if (timer > 0) timer--;
			else { float to = join.purgeTarget; Airlock l = join.leader; bool au = join.autoP; StartPurge(false, to); leader = l; autoP = au; }
			return;
		}
		// a partner that dropped out of an automatic purge, or was busy when it started, joins it once idle
		Airlock run = PurgingPartner();
		float rto = run == null ? 0f : run.purgeTarget >= 0f ? run.purgeTarget : Cfg.PurgeTo;
		if (run != null && run.autoP && Eligible(true) && idleTicks >= Cfg.PurgeIdleTicks && (owed || tank > rto + 0.01 && tank - fillCost >= rto))
		{
			Invite(run);
			return;
		}
		bool want = AutoOn() && CanPurge() && !set.Open() && !Held() && !playerIn && outP <= 0.01f && High() && idleTicks >= Cfg.PurgeIdleTicks && run == null;
		if (state != PURGE_IN && want) Go(PURGE_IN, Cfg.COUNTDOWN);
		else if (state == PURGE_IN && !want) Go(IDLE);
		if (state == PURGE_IN)
		{
			if (timer > 0) { timer--; return; }
			StartPurge(false); leader = this; autoP = true; Tandem(true);
			return;
		}
		if (tank > stuckAt + 0.05f) stuckAt = -1f;   // filled some other way since the stall
		bool gw = CanGulp() && refilling && Reserve() && !set.Valve() && (stuckAt < 0f || tank < stuckAt - 0.05f || forceRefill) && side == 1 && shut && !Held() && !playerIn && test == 0
				  && (idleTicks >= Cfg.PurgeIdleTicks || forceRefill) && run == null && !RoomLow();
		if (state == IDLE && gw) Go(REFILL_IN, Cfg.COUNTDOWN);
		else if (state == REFILL_IN && !gw) Go(IDLE);
		if (state == REFILL_IN)
		{
			if (timer > 0) timer--;
			else { target = 1; Go(REFILL); progT = tank; }
		}
	}

	void Hold()
	{
		List<Door> free = side == 1 ? inner : outer;
		CloseLock(side == 1 ? outer : inner);
		CloseLock(purgeDoors);
		closeLeft = -1;
		if (blocked) CloseLock(free);
		else
			foreach (Door d in free)
			{
				d.Enabled = true;
				if (side == 2 && Beam(free)) d.openTicks = 0;
				int left = Cfg.DoorsOn ? d.AutoClose(Cfg.AirlockClose) : -1;
				if (left >= 0 && (closeLeft < 0 || left < closeLeft)) closeLeft = left;
			}
		IdleVents();
	}

	// chamber vents stay on while idle (a switched-off vent reads 0% and would look like a breach);
	// one switched back on gets 2 s to report again before breach checks resume
	void IdleVents()
	{
		if (side == 2 && outP > 0.01f) { ventGrace = 12; return; }   // resting on purpose (see Pump): its 0% isn't a breach
		foreach (IMyAirVent v in vents)
			if (!v.Enabled) { v.Depressurize = side == 2; v.Enabled = true; ventGrace = 12; }
	}

	void HoldLocked()
	{
		CloseLock(inner); CloseLock(outer); CloseLock(purgeDoors);
		IdleVents();
	}

	static void CloseLock(List<Door> L) { foreach (Door d in L) d.CloseLock(); }

	void Seal()
	{
		if (Beam(outer) | Beam(purgeDoors)) { phaseTicks = 0; return; }
		phaseTicks++;
		bool closed = Close(inner) & Close(outer) & Close(purgeDoors);
		if (!closed)
		{
			settle = 0;
			// stuck = no door has moved for 3 s, so slow doors never trip it
			float r = Ratio(inner) + Ratio(outer) + Ratio(purgeDoors);
			if (phaseTicks == 1 || Math.Abs(r - doorR) > 0.002f) { doorR = r; doorStill = 0; }
			else if (++doorStill >= 18) fault = "DOOR STUCK";
			return;
		}
		if (++settle < 3) { lockTicks = 0; return; }
		Lock(inner); Lock(outer); Lock(purgeDoors);
		if (!Secure(inner) || !Secure(outer) || !Secure(purgeDoors)) { lockTicks = 0; return; }
		if (++lockTicks < Cfg.LockTicks) return;
		if (fault == "DOOR STUCK") fault = null;
		if (job == PURGE) { Go(P_WAIT); return; }
		Play(chSounds);
		Play(target == 1 ? inSounds : outSounds);
		if (job == DUMP && purgeDoors.Count == 0) { Done(false); return; }
		Go(job == DUMP ? DUMP_OUT : PUMP);
	}

	static float Ratio(List<Door> d)
	{
		float r = 0f;
		foreach (Door x in d) r += x.door.OpenRatio;
		return r;
	}

	// start closing every door; true once all are shut
	static bool Close(List<Door> d)
	{
		bool all = true;
		foreach (Door x in d)
		{
			if (x.Shut) continue;
			all = false;
			x.Enabled = true;
			if (x.Status != DoorStatus.Closing) x.door.CloseDoor();
		}
		return all;
	}

	static void Lock(List<Door> d) { foreach (Door x in d) if (x.Shut) x.Enabled = false; }

	static bool Secure(List<Door> d)
	{
		foreach (Door x in d) if (!x.Locked) return false;
		return true;
	}

	bool Guard(List<Door> a, List<Door> b, List<Door> c)
	{
		if ((a == null || Secure(a)) && (b == null || Secure(b)) && (c == null || Secure(c))) return true;
		VentsOff();
		Go(SEAL);
		return false;
	}

	// a vent switched off is set to pressurize first: off and depressurizing, the game can restart it after a load
	void VentsOff() { foreach (IMyAirVent v in vents) { if (v.Depressurize) v.Depressurize = false; if (v.Enabled) v.Enabled = false; } }

	// (beam) sensor sees something in the doorway: open any space-side door that's closing, true while it holds
	bool Beam(List<Door> L)
	{
		if (!Active(beams)) return false;
		bool held = false;
		foreach (Door d in L) if (!d.Shut) { d.Open(); held = true; }
		beamHold |= held;
		return held;
	}

	static void Play(List<IMySoundBlock> s) { foreach (IMySoundBlock x in s) x.Play(); }

	void SetVents(bool pressurize)
	{
		foreach (IMyAirVent v in vents)
		{
			if (!v.Enabled) { v.Enabled = true; ventGrace = 12; }   // it reads 0 for a moment: not a breach
			if (v.Depressurize == pressurize) v.Depressurize = !pressurize;
		}
	}

	bool Stalled()
	{
		if (Math.Abs(p - progP) > 0.005f) { progP = p; stallTicks = 0; }
		else stallTicks++;
		return stallTicks >= Cfg.TimeoutTicks;
	}

	void Pump()
	{
		phaseTicks++;
		Lock(inner); Lock(outer); Lock(purgeDoors);
		if (!Guard(inner, outer, purgeDoors)) return;
		if (vents.Count == 0) { Done(false); return; }

		float goal = target == 1 ? inP : outP;
		// the far side has air, but less than the chamber (a planet, at altitude): pump down to its
		// pressure, so the difference goes to the tanks and not out of the door. Otherwise fill up to it
		if (phaseTicks == 1) down = goal > 0.01f && p > goal + 0.02f;
		press = goal > 0.01f && !down;
		SetVents(press);

		if (press && breach) { fault = "BREACH"; Done(true); return; }

		bool ok = press ? p >= Math.Min(goal, Cfg.FULL) : p < Cfg.EMPTY || p <= goal;
		okTicks = ok ? okTicks + 1 : 0;
		bool stalled = Stalled();
		int total = phaseTicks;
		int was = lastWay[press ? 1 : 0];
		bool tooLong = was > 0 && total >= Math.Max(Cfg.TimeoutTicks, 2 * was);
		// (pumping down to outside air needs no settling time: open as soon as it's reached)
		if (okTicks >= Cfg.UnlockTicks || ok && down)
		{
			Done(false);
		}
		else if (stalled || tooLong)
		{
			fault = TankFault(true) ?? "PRESSURE FAULT";
			Done(true);
		}
	}

	void Dump()
	{
		phaseTicks++;
		Lock(inner); Lock(outer);
		if (!Guard(inner, outer, null)) return;
		if (openAir) VentsOff(); else SetVents(false);   // in open air a vent would pull the outside in
		if (state == DUMP_OUT)
		{
			foreach (Door d in purgeDoors) d.Open();
			okTicks = p < Cfg.EMPTY || openAir && p <= outP + 0.02f ? okTicks + 1 : 0;   // open air: down to the outside pressure
			if (okTicks >= 3) Go(DUMP_SHUT);
			else if (Stalled()) { Go(DUMP_SHUT); job = CYCLE; }
		}
		else
		{
			if (Beam(purgeDoors) || !Close(purgeDoors)) { settle = 0; return; }
			if (++settle < 3) return;
			Lock(purgeDoors);
			if (job == DUMP) Done(false);
			else Go(PUMP);
		}
	}

	void Purge()
	{
		phaseTicks++;
		Lock(inner);
		List<Door> valve = Valve();
		guardTmp.Clear();
		foreach (Door d in outer) if (!valve.Contains(d)) guardTmp.Add(d);
		foreach (Door d in purgeDoors) if (!valve.Contains(d)) guardTmp.Add(d);
		Lock(guardTmp);
		if (!Guard(inner, guardTmp, null)) return;

		if (state == P_WAIT || state == P_FILL)
		{
			CloseLock(valve);
			if (!Secure(valve)) { VentsOff(); return; }
		}
		if (state == P_WAIT)
		{
			if (set.Open() || !purgeOnce && ShouldStop()) { EndPurge(); return; }
			if (p >= Cfg.FULL) { Go(P_FIRE); return; }   // already full: fire
			if (waitSince < 0) waitSince = Cfg.Tick;
			if (!set.Turn(this)) { SetVents(false); stallTicks = 0; progP = p; return; }   // empty chamber: nothing moves
			Go(P_FILL);
			fillFrom = tank;
		}
		if (state == P_FILL)
		{
			SetVents(true);
			okTicks = p >= Cfg.FULL ? okTicks + 1 : 0;
			if (okTicks >= 3)
			{
				// a partner drawing at the same time makes a fill read high: keep the lowest
				double fc = Math.Max(0, fillFrom - tank);
				fillCost = fillCost > 0 ? Math.Min(fillCost, fc) : fc;
				Go(P_FIRE);
			}
			else if (Stalled())
			{
				if (p > 0.3f) Go(P_FIRE);
				else EndPurge();
			}
		}
		else if (state == P_FIRE)
		{
			SetVents(false);
			foreach (Door d in valve) d.Open();
			okTicks = p < Cfg.EMPTY ? okTicks + 1 : 0;
			if (okTicks >= 3) { Go(P_SHUT); rounds++; }
			else if (Stalled()) { fault = "PURGE FAULT"; purgeOnce = true; Go(P_SHUT); }
		}
		else if (state == P_SHUT)
		{
			if (Beam(valve) || !Close(valve)) { settle = 0; return; }
			if (++settle < 3) return;
			Lock(valve);
			if (purgeOnce) EndPurge();
			else Go(P_WAIT);
		}
	}

	List<Door> guardTmp = new List<Door>();

	// the inner door held open and the chamber vents pulling: the room behind it feeds the tanks.
	// Stops at stop_at (or 'refill to'), at the room floor, when the tanks stop gaining (under 1% in
	// 30 s), or on any button or sensor call. Nothing is sealed, so nobody can be shut in
	void Gulp()
	{
		CloseLock(outer); CloseLock(purgeDoors);
		if (!Secure(outer) || !Secure(purgeDoors)) { EndGulp(); return; }
		foreach (Door d in inner) d.Open();
		// its room open to others: stop drawing, or it would pull the rooms beyond down too
		if (RoomOpen()) { VentsOff(); stallTicks = 0; return; }
		SetVents(false);
		if (tank - progT > 0.01) { progT = tank; stallTicks = 0; }
		if (++stallTicks >= 180) stuckAt = (float)tank;   // stalled: don't keep retrying at this level
		if (!refilling || RoomLow() || !Reserve() || stallTicks >= 180) EndGulp();
	}

	// a door of the room it refills from is open (not its own doors)
	bool RoomOpen()
	{
		foreach (Room r in rooms) foreach (Door d in r.allDoors) if (!d.Shut && !inner.Contains(d) && !outer.Contains(d)) return true;
		return false;
	}

	void EndGulp()
	{
		Go(IDLE); job = CYCLE; side = target = 1;
		idleTicks = 0; forceRefill = false;
		SetVents(true);
	}

	void EndPurge()
	{
		idleTicks = 0;
		job = CYCLE;
		if (fault != null) reopen.Clear();
		if (purgeStart == 1)
		{
			target = 1; job = FINISH;
			Go(PUMP);
			cycleStart = Cfg.Tick;
		}
		else
		{
			side = target = 2; Go(IDLE);
			Open(2, false);
			Reopen();
		}
	}

	void Done(bool failed)
	{
		side = target;
		Go(IDLE);
		idleTicks = 0;
		cooldown = Cfg.CooldownTicks;
		overrideRun = false;
		if (!failed)
		{
			if (job != FINISH) { lastCycle = lastWay[press ? 1 : 0] = Cfg.Tick - cycleStart; longest = Math.Max(longest, lastCycle); }
			readyTicks = (int)Math.Ceiling(Cfg.ReadyCount * Cfg.ReadyFlash[0] * 6f);
			// air outside: the chamber vent rests while that side is open, so it can't pull outside air
			// into the tanks, or top a closed chamber back up only to lose it at the next opening
			if (side == 2 && outP > 0.01f) VentsOff();
			Open(side, job != FINISH);
			Reopen();
			job = CYCLE;
			fault = null;
			return;
		}
		reopen.Clear();
		job = CYCLE;
		if (side == 1 && !(p >= 0f && p >= inP - 0.1f)) { blocked = true; return; }
		Open(side, false);
	}

	void Reopen()
	{
		foreach (Door d in reopen) d.Open();
		reopen.Clear();
	}

	void Open(int s, bool allowAuto)
	{
		blocked = false;
		foreach (Door d in s == 1 ? inner : outer)
		{
			d.Enabled = true;
			if (allowAuto && (d.mode == 1 || (d.mode == 0 && Cfg.AutoOpen))) d.Open();
		}
	}

	string TankFault(bool stalled)
	{
		if (tank < 0 || p < 0f || state != PUMP) return null;
		if (!stalled && stallTicks < 12) return null;
		if (!press && p > 0.01f && tank >= 0.99) return "TANKS FULL";
		if (press && p < 0.99f && tank <= 0.01) return "TANKS EMPTY";
		return null;
	}

	public void SetRefillState(string s)
	{
		if (refillState == "" || s == "REFILLING") refillState = s;
	}

	// ---------------- status, screens, lights ----------------
	public void Finish()
	{
		bool flowing = phase == 2 || phase == 3 || phase == 4;
		if (flowing && p >= 0f && lastP >= 0f)
		{
			float d = p - lastP;
			rate = rate * 0.7f + d * 0.3f;
		}
		else rate = 0f;
		lastP = p;

		string tf = TankFault(false);
		int eta = -1;
		if (Cfg.ShowEta && phase == 2 && tf == null && p >= 0f && Math.Abs(rate) > 0.0005f)
		{
			float ticks = ((press ? 1f : 0f) - p) / rate;
			if (ticks > 0f && ticks < 3600f) eta = (int)Math.Ceiling(ticks / 6f);
		}

		bool sideOpen = phase == 0 && AnyOpen(side == 1 ? inner : outer);
		string label, lng;
		bool isFault = false;
		if (maint) { label = lng = "MAINTENANCE"; }
		else if (locked > 0) { label = lng = locked == 2 ? "LOCKED (BREACH)" : "LOCKED"; }
		else if (fault != null) { label = lng = fault; isFault = true; }
		else if (breach && phase != 3 && phase != 4) { label = lng = "BREACH"; isFault = true; }
		else if (tf != null) { label = lng = tf; isFault = true; }
		else if (beamHold) { label = lng = "DOORWAY BLOCKED"; }
		else if (countdown >= 0) { label = lng = "PURGE IN " + Math.Max(1, (countdown + 5) / 6) + "s"; }
		else if (gulp >= 0) { label = lng = "REFILL IN " + Math.Max(1, (gulp + 5) / 6) + "s"; }
		else if (overrideRun) { label = lng = "OVERRIDE"; }
		else if (phase == 3) { label = lng = "PURGING"; }
		else if (phase == 5) { label = lng = "REFILLING (DOOR)"; }
		else if (phase == 4) { label = lng = "DEPRESSURIZING"; }
		else if (phase == 1) { label = lng = "SEALING"; }
		else if (phase == 2) { label = lng = press ? "PRESSURIZING" : "DEPRESSURIZING"; }
		else if (sideOpen)
		{
			lng = side == 1 ? "OPEN - INTERIOR" : "OPEN - EXTERIOR";
			label = Cfg.DetailedOpen ? lng : "OPEN";
		}
		else if (blocked) { label = lng = "LOCKED - CHECK PRESSURE"; }
		else if (set.flow) { label = lng = "REFILLING (VALVE)"; }
		else if (refillState == "REFILLING") { label = lng = "REFILLING (INTAKE)"; }
		else if (Cfg.PurgeMode > 0 && CanPurge() && High() && set.Open()) { label = lng = set.valves.Count > 0 ? "VALVE OPEN - NO PURGE" : "STOCKPILE ON - NO PURGE"; }
		else if (Cfg.PurgeMode > 0 && !AutoOn() && CanPurge() && High()) { label = lng = "TANKS HIGH"; }
		else if (p < 0f) { label = lng = side == 1 ? "INTERIOR" : "EXTERIOR"; }
		else { label = lng = p >= 0.5f ? "PRESSURIZED" : "DEPRESSURIZED"; }

		st.Label = label;
		longLabel = lng;
		st.Fault = isFault;
		st.Pressure = p;
		st.Tank = (float)tank;
		st.Eta = eta;
		st.Mark = !HasPurgeParts() ? 0 : Cfg.PurgeMode == 0 ? 3 : AutoOn() ? 1 : 2;
		st.Purge = isFault || maint ? 0 : countdown >= 0 ? 1 : phase == 3 ? 2 : refillState == "REFILLING" || gulp >= 0 || set.flow ? 3 : 0;
		st.Breach = isFault && label == "BREACH";
		st.In = Marker(1, isFault);
		st.Out = Marker(2, isFault);
		st.Timer = countdown >= 0 ? 1f : phase == 0 && AutoOn() && CanPurge() && !set.Open() && High() && shut && !Held() && !playerIn && outP <= 0.01f
			? Math.Min(1f, (float)idleTicks / Math.Max(1, Cfg.PurgeIdleTicks)) : -1f;

		if (!maint) Lights(isFault, st.Breach, sideOpen && side == 2);
		TestStep();
	}

	// tank test: purge below start_below, then refill to stop_at
	void TestStep()
	{
		if (test == 0) return;
		if (test == 1)
		{
			bool crew = false;
			foreach (Airlock o in partners) if ((o.InPurge() && o.leader == this) || o.joinTo == this || (o.phase == 2 && o.leader == this && o.job == FINISH)) crew = true;
			if (phase != 0 || crew)
			{
				testMsg = "tank test: purging " + Pc(tank) + " -> " + Pc(testTarget) + (phase == 2 ? ", repressurizing chamber" : "");
				return;
			}
			if (tank > testTarget + 0.02)
			{
				test = 0;
				testMsg = "tank test FAILED: purge stopped at " + Pc(tank) + (fault != null ? " (" + fault + ")" : " (too little in the tanks to fill the chamber?)");
				return;
			}
			test = 2; forceRefill = true; testStall = Cfg.Tick; testLast = (float)tank;
			testPurge = Cfg.Tick - testStart; testRefill = Cfg.Tick;
			testRounds = rounds;
			testCrew = "";
			foreach (Airlock o in partners)
				if (o.leader == this && o.rounds > 0) { testRounds += o.rounds; testCrew += ", " + o.name + " " + o.rounds; }
			if (testCrew != "") testCrew = ": " + name + " " + rounds + testCrew;
		}
		if (tank > testLast + 0.005) { testLast = (float)tank; testStall = Cfg.Tick; }
		if (!refilling && tank >= Cfg.RefStop - 0.005)
		{
			test = 0;
			testMsg = "tank test PASSED: purge " + Dur(testPurge) + " (" + testRounds + " rounds" + testCrew + "), refill " + Dur(Cfg.Tick - testRefill) + ", now " + Pc(tank);
			return;
		}
		if (Cfg.Tick - testStall > 360)
		{
			test = 0; forceRefill = false;
			testMsg = "tank test FAILED: refill stalled at " + Pc(tank) + " (" + (refillState == "" ? "no intake running" : refillState) + ")";
			return;
		}
		testMsg = "tank test: refilling " + Pc(tank) + " -> " + Pc(Cfg.RefStop) + " (" + refillState + ")";
	}

	static string Dur(int ticks)
	{
		int sec = ticks / 6;
		return sec >= 60 ? sec / 60 + " min " + sec % 60 + " s" : sec + " s";
	}

	public string Diag()
	{
		return "   [diag] state " + state + ", side " + side + " -> " + target
			+ (maint ? ", maintenance" : "") + (locked > 0 ? ", locked " + locked : "") + (blocked ? ", blocked" : "") + (breach ? ", breach" : "")
			+ "\n   [diag] timers: phase " + phaseTicks / 6 + " s, stall " + stallTicks / 6 + " s, ok " + okTicks + ", lock " + lockTicks + ", idle " + idleTicks / 6 + " s"
			+ (countdown >= 0 ? ", purge countdown " + countdown / 6 + " s" : "") + (HoldLeft() > 0 ? ", override pause" : "")
			+ "\n   [diag] refill " + (refilling ? "wanted" : "not wanted") + (forceRefill ? " (forced)" : "")
			+ ", purge target " + Pc(purgeTarget >= 0f ? purgeTarget : Cfg.PurgeTo) + ", rounds " + rounds
			+ (partners.Count > 0 ? ", shares a tank with " + partners.Count + (InPurge() ? (filling ? ", filling" : waitSince >= 0 ? ", waiting to fill" : ", firing") + (leader != null ? ", led by " + leader.name : "") : "") : "")
			+ "\n   [diag] chamber " + p.ToString("F3") + ", rate " + (rate * 6f).ToString("F3") + "/s, ship side " + inP.ToString("F2")
			+ ", space side " + outP.ToString("F2") + ", last cycle " + (lastCycle / 6f).ToString("F1") + " s, lights " + (Simple() ? "simple" : "full") + "\n";
	}

	// small airlocks blink, big ones chase: judged by the longest cycle seen, so fast exits don't flip it
	// a side's door marker: a fault shows on the side the airlock was heading for, a lock on both
	int Marker(int s, bool isFault)
	{
		List<Door> L = s == 1 ? inner : outer;
		if (L.Count == 0) return -1;
		if (locked > 0 || (isFault && target == s)) return 4;
		if (AnyOpen(L)) return s == 2 ? 3 : 2;
		foreach (Door d in L) if (d.Enabled) return 1;
		return 0;
	}

	bool Simple() { int c = Math.Max(lastCycle, longest); return c < Cfg.SimpleBelow * 6f; }

	void Lights(bool isFault, bool isBreach, bool spaceOpen)
	{
		if (isFault) testL = 0;
		// purge warning lights: lit for the countdown, the purge, and the light test; refill lights:
		// lit while refilling and for the light test. Dark otherwise
		bool pOn = testL > 0 || countdown >= 0 || InPurge(), rOn = testL > 0 || refillState == "REFILLING" || gulp >= 0 || set.flow;
		for (int s = 0; s < 3; s++)
		{
			List<LightRef> L = s == 0 ? chLights : s == 1 ? inLights : outLights;
			PurgeLights(L, pOn, rOn);
			Color c = Cfg.WarnC;
			int k = testL > 0 ? 2 : Look(s, isFault, isBreach, spaceOpen, out c);
			Group(L, c, k, testL > 0 ? !chase : Simple(), s == 0 && spaceOpen && !isFault && testL == 0);
		}
		if (testL > 0) testL--;
	}

	// what a group of lights shows (s: 0 chamber, 1 ship side, 2 space side): its color, and the
	// pattern kind as the return value (see One)
	int Look(int s, bool isFault, bool isBreach, bool spaceOpen, out Color c)
	{
		bool mine = s == 0 || (side == s && !blocked);
		c = s > 0 ? (mine ? Cfg.UnlockC : Cfg.LockC) : (p < 0f ? side == 1 : p >= 0.5f) ? Cfg.PressC : Cfg.DepressC;
		if (isFault) { c = isBreach ? Cfg.BreachC : Cfg.FaultC; return isBreach ? 5 : 4; }
		if (spaceOpen && s != 1) { c = Cfg.SpaceC; return closeLeft < 0 ? 0 : closeLeft <= 12 ? 7 : 6; }
		if (locked > 0) { if (s > 0) c = Cfg.LockC; return 0; }
		int active = phase == 3 ? 8 : phase == 5 ? 9 : phase == 1 || countdown >= 0 || gulp >= 0 ? 1 : phase >= 2 ? 2 : 0;
		if (active == 0) return mine && readyTicks > 0 ? 3 : 0;
		// door lights only blink on the side the air is heading for (purges head for space)
		if (s > 0 && ((phase == 3 || phase == 4 || countdown >= 0) ? s != 2 : target != s)) { c = Cfg.LockC; return 0; }
		c = phase == 3 ? Cfg.PurgeC : phase == 5 ? Cfg.RefillC : Cfg.WarnC;
		return active;
	}

	static void PurgeLights(List<LightRef> L, bool pOn, bool rOn)
	{
		foreach (LightRef r in L)
			if (r.purge && pOn) One(r, Cfg.PurgeC, 8, false);
			else if (r.refill && rOn) One(r, Cfg.RefillC, 9, false);
			else if ((r.purge || r.refill) && r.l.Enabled) r.l.Enabled = false;
	}

	static void Group(List<LightRef> L, Color c, int kind, bool simpleAuto, bool service = false)
	{
		foreach (LightRef r in L)
		{
			if (r.purge || r.refill) continue;
			if (service && r.service) SetLight(r.l, Cfg.ServiceC, 0f, 0f, 0f);
			else One(r, c, kind, simpleAuto);
		}
	}

	// kinds: 1 sealing, 2 pumping, 3 ready, 4 fault, 5 breach, 6/7 closing soon, 8 purging, 9 refilling
	static void One(LightRef r, Color c, int kind, bool simpleAuto)
	{
		float iv = 0f, len = 50f, off = 0f;
		bool simple = r.mode == 1 || (r.mode == 0 && simpleAuto);
		if (kind == 5) iv = 0.3f;
		else if (kind == 4) { iv = Cfg.Fault[0]; len = Cfg.Fault[1]; }
		else if (kind == 6) iv = 1f;
		else if (kind == 7) iv = 0.4f;
		else if (kind == 3) { iv = Cfg.ReadyFlash[0]; len = Cfg.ReadyFlash[1]; }
		else if (kind >= 8)
		{
			float[] pp = kind == 8 ? Cfg.PurgeP : Cfg.RefillP;
			iv = pp[0]; len = pp[1];
			if ((r.purge || r.refill) && r.order >= 0 && r.ringSize > 0) off = 100f * r.rank / r.ringSize;
		}
		else if (kind == 1 || kind == 2)
		{
			if (simple) iv = 1f;
			else if (r.order >= 0 && r.ringSize > 0)
			{
				float[] ch = kind == 1 ? Cfg.SealChase : Cfg.PumpChase;
				iv = ch[0]; len = ch[1];
				off = 100f * r.rank / r.ringSize;
			}
			else
			{
				float[] bl = kind == 1 ? Cfg.Sealing : Cfg.Pumping;
				iv = bl[0]; len = bl[1];
			}
		}
		SetLight(r.l, c, r.solid ? 0f : iv, len, off);
	}

	public static void SetLight(IMyLightingBlock l, Color c, float interval, float length, float offset, bool on = true)
	{
		if (l.Color != c) l.Color = c;
		if (Math.Abs(l.BlinkIntervalSeconds - interval) > 0.01f) l.BlinkIntervalSeconds = interval;
		if (interval > 0f)
		{
			if (Math.Abs(l.BlinkLength - length) > 0.1f) l.BlinkLength = length;
			if (Math.Abs(l.BlinkOffset - offset) > 0.1f) l.BlinkOffset = offset;
		}
		if (on && !l.Enabled) l.Enabled = true;
	}
}

// ------------------------------------------------------------------
// GRAPHICS
// ------------------------------------------------------------------
public static class Gfx
{
	static Color BG { get { return Cfg.Bg; } }
	static Color TRACK { get { return Cfg.Track; } }
	static Color DIM { get { return Cfg.Dim; } }
	static Color GREEN { get { return Cfg.PFull; } }
	static Color YELLOW { get { return Cfg.PMid; } }
	static Color RED { get { return Cfg.PLow; } }
	static Color ON_FILL { get { return Cfg.OnBar; } }
	static readonly StringBuilder sb = new StringBuilder();

	static readonly StringBuilder sig = new StringBuilder();
	static readonly Dictionary<IMyTextSurface, string> lastSig = new Dictionary<IMyTextSurface, string>();
	static readonly Dictionary<IMyTextSurface, int> lastDraw = new Dictionary<IMyTextSurface, int>();
	const int FORCE_REDRAW_TICKS = 30;
	static bool flashOn = true, pulseOn = true;

	const float CARD_ASPECT = 2.4f, STRIP_ASPECT = 6.0f, TALL_ASPECT = 0.55f;
	const float USE_STRIP_ABOVE = 3.6f, USE_TALL_BELOW = 0.75f;
	// slots kept for the 0.4.x screen additions: room at each bar end for the door markers
	// (a share of the bar's width), and a line under the bar for the purge timer
	const float MARK = 0.055f, TIMER = 0.03f;

	static IMyTextSurface cur;

	// skip a redraw when nothing on the screen changed (refresh every 5 s anyway)
	static void SigStart(IMyTextSurface s)
	{
		sig.Clear();
		sig.Append(Cfg.Version).Append('|').Append((int)s.SurfaceSize.X).Append('x').Append((int)s.SurfaceSize.Y);
	}

	static bool Unchanged(IMyTextSurface s)
	{
		string key = sig.ToString(), pk;
		int pt;
		if (lastSig.TryGetValue(s, out pk) && pk == key && lastDraw.TryGetValue(s, out pt) && Cfg.Tick - pt < FORCE_REDRAW_TICKS) return true;
		lastSig[s] = key;
		lastDraw[s] = Cfg.Tick;
		return false;
	}

	public static void Draw(IMyTextSurface s, List<Status> list)
	{
		cur = s;
		flashOn = (Cfg.Tick / 3) % 2 == 0;
		int pt = Math.Max(2, Ticks(Cfg.Fault[0]));
		pulseOn = (Cfg.Tick % pt) < pt * Cfg.Fault[1] / 100f;

		SigStart(s);
		foreach (Status st in list)
		{
			sig.Append('|').Append(st.Kind).Append(st.Name).Append(';').Append(st.Label).Append(st.C.R).Append(st.C.G).Append(st.Alarm && flashOn ? 'A' : '-')
			   .Append(';').Append((int)(st.Pressure * 1000f)).Append(';').Append((int)(st.Tank * 1000f))
			   .Append(';').Append(st.Eta).Append(';').Append(st.Mark)
			   .Append(';').Append(BorderOn(st) ? 'B' : '-')
			   .Append(';').Append(st.In).Append(st.Out).Append(';').Append((int)(st.Timer * 50f))
			   .Append(st.In == 4 || st.Out == 4 ? (pulseOn ? 'P' : 'p') : '-');
		}
		if (Unchanged(s)) return;

		s.ContentType = ContentType.SCRIPT;
		s.Script = "";
		s.ScriptBackgroundColor = BG;

		Vector2 size = s.SurfaceSize;
		Vector2 org = (s.TextureSize - size) / 2f;

		var f = s.DrawFrame();
		if (list.Count == 0)
			FitText(ref f, "NO AIRLOCK DATA", org + size * 0.1f, size * 0.8f, DIM, 0);
		else if (list.Count > 6 || (list.Count >= 3 && size.Y > size.X * 1.3f))
			DrawRows(ref f, list, org, size);
		else
		{
			int n = list.Count, cols = 1;
			double bestErr = double.MaxValue;
			for (int c = 1; c <= n; c++)
			{
				int r = (n + c - 1) / c;
				double a = (size.X / c) / (size.Y / r);
				double err = Math.Abs(Math.Log(a / CARD_ASPECT));
				if (err < bestErr - 0.0001) { bestErr = err; cols = c; }
			}
			int rows = (n + cols - 1) / cols;
			Vector2 cell = new Vector2(size.X / cols, size.Y / rows);
			for (int i = 0; i < n; i++)
				DrawCell(ref f, list[i], org + new Vector2(cell.X * (i % cols), cell.Y * (i / cols)), cell);
		}
		f.Dispose();
	}

	// red for faults (fast blink on a breach, slow pulse otherwise); yellow for purging
	// (fast blink during the auto-purge countdown, slow pulse while purging); cyan slow pulse while refilling
	static bool BorderOn(Status st)
	{
		bool fast = st.Fault ? st.Breach : st.Purge == 1;
		if (st.Fault) return !Cfg.FaultFlash || (fast ? flashOn : pulseOn);
		if (st.Purge == 0 || !(st.Purge == 3 ? Cfg.RefillBorderOn : Cfg.PurgeBorderOn)) return false;
		return !Cfg.FaultFlash || (fast ? flashOn : pulseOn);
	}

	// a security board: a heading, then one row per card: color bar, name, state
	static void DrawRows(ref MySpriteDrawFrame f, List<Status> list, Vector2 o, Vector2 size)
	{
		int k = -1;
		foreach (Status st in list) k = k == -1 || k == st.Kind ? st.Kind : 9;
		string head = k == 0 ? "AIRLOCKS" : k == 1 ? "ROOMS" : k == 2 ? "DOORS" : "STATUS", name = "";
		foreach (Status st in list) if (st.Name.Length > name.Length) name = st.Name;
		// rows stack from the top; a short list on a tall screen doesn't stretch them
		float pad = Math.Min(size.X, size.Y) * 0.05f, W = size.X - 2f * pad, rh = Math.Min((size.Y - 2f * pad) / (list.Count + 1), W * 0.13f);
		o += new Vector2(pad, pad);
		// one size for every row, from the longest name and the widest state, so nothing jumps as states change
		float sc = Measure(name + "    SEALED - BREACH", W * 0.94f, rh * 0.75f);
		DrawAt(ref f, head, o, rh, sc * 1.1f, Cfg.PressC, -1);
		f.Add(Box(o + new Vector2(W / 2f, rh * 0.95f), new Vector2(W, Math.Max(1f, rh * 0.04f)), TRACK));
		for (int i = 0; i < list.Count; i++)
		{
			Status st = list[i];
			bool alarm = st.Kind > 0 ? st.Alarm : st.Fault;
			Color c = st.Kind > 0 ? st.C : LabelC(st);
			if (alarm && !flashOn) c = TRACK;
			Vector2 p = o + new Vector2(0f, rh * (i + 1));
			f.Add(Box(p + new Vector2(rh * 0.12f, rh / 2f), new Vector2(rh * 0.18f, rh * 0.7f), c));
			DrawAt(ref f, st.Name, p + new Vector2(rh * 0.4f, 0f), rh, sc, Color.White, -1);
			string r = st.Kind > 0 ? st.Label : st.Label + "  " + Pct(st);
			DrawAt(ref f, r, p + new Vector2(W, 0f), rh, Math.Min(sc, Measure(r, W * 0.6f, rh * 0.75f)), c, 1);
		}
	}

	// a room or door card: the name, a line, the state; red flashing border on a breach
	static void DrawSignCell(ref MySpriteDrawFrame f, Status st, Vector2 o, Vector2 sz)
	{
		if (st.Alarm && flashOn) Frame(ref f, o, sz, RED, Math.Max(2f, Math.Min(sz.X, sz.Y) * 0.03f));
		float W = sz.X, H = sz.Y;
		FitText(ref f, st.Name.ToUpper(), o + new Vector2(W * 0.08f, H * 0.14f), new Vector2(W * 0.84f, H * 0.42f), Color.White, 0);
		f.Add(Box(o + new Vector2(W / 2f, H * 0.6f), new Vector2(W * 0.6f, Math.Max(1f, H * 0.012f)), TRACK));
		FitText2(ref f, st.Label, st.Label.StartsWith("AIR ") ? "AIR 100%" : st.Label, o + new Vector2(W * 0.12f, H * 0.65f), new Vector2(W * 0.76f, H * 0.22f), st.C, 0);
	}

	static void Frame(ref MySpriteDrawFrame f, Vector2 o, Vector2 sz, Color c, float bt)
	{
		Vector2 mid = o + sz / 2f;
		f.Add(Box(new Vector2(mid.X, o.Y + bt / 2f), new Vector2(sz.X, bt), c));
		f.Add(Box(new Vector2(mid.X, o.Y + sz.Y - bt / 2f), new Vector2(sz.X, bt), c));
		f.Add(Box(new Vector2(o.X + bt / 2f, mid.Y), new Vector2(bt, sz.Y), c));
		f.Add(Box(new Vector2(o.X + sz.X - bt / 2f, mid.Y), new Vector2(bt, sz.Y), c));
	}

	static void DrawCell(ref MySpriteDrawFrame f, Status st, Vector2 o, Vector2 sz)
	{
		if (st.Kind > 0) { DrawSignCell(ref f, st, o, sz); return; }
		if (BorderOn(st))
		{
			Frame(ref f, o, sz, st.Fault ? RED : st.Purge == 3 ? Cfg.RefillBorder : Cfg.PurgeBorder, Math.Max(2f, Math.Min(sz.X, sz.Y) * 0.025f));
		}

		float pad = Math.Min(sz.X, sz.Y) * 0.07f;
		o += new Vector2(pad, pad);
		sz -= new Vector2(pad * 2f, pad * 2f);
		if (sz.X < 4f || sz.Y < 4f) return;

		float aspect = sz.X / sz.Y;
		int mode = aspect >= USE_STRIP_ABOVE ? 2 : aspect <= USE_TALL_BELOW ? 0 : 1;
		float want = mode == 2 ? STRIP_ASPECT : mode == 0 ? TALL_ASPECT : CARD_ASPECT;

		float w = sz.X, h = w / want;
		if (h > sz.Y) { h = sz.Y; w = h * want; }
		Vector2 p = o + new Vector2((sz.X - w) / 2f, (sz.Y - h) / 2f);
		Vector2 box = new Vector2(w, h);

		Color c = LabelC(st);
		if (mode == 2) DrawStrip(ref f, st, c, p, box);
		else if (mode == 0) DrawTall(ref f, st, c, p, box);
		else DrawCard(ref f, st, c, p, box);
	}

	static void DrawCard(ref MySpriteDrawFrame f, Status st, Color c, Vector2 o, Vector2 sz)
	{
		float W = sz.X, H = sz.Y;
		FitText(ref f, st.Name.ToUpper(), o, new Vector2(W * 0.8f, H * 0.24f), DIM, -1);
		Vector2 bp = o + new Vector2(W * MARK, H * 0.31f), bs = new Vector2(W * (1f - 2f * MARK), H * (0.40f - TIMER));
		HBar(ref f, st, c, bp, bs);
		Ends(ref f, st, o.X, o.X + W, bp.Y, bs.Y, W * 0.025f);
		Timer(ref f, st, bp + new Vector2(0f, bs.Y + H * 0.045f), new Vector2(bs.X, H * 0.02f));

		Vector2 rowP = o + new Vector2(0f, H * 0.78f);
		float rowH = H * 0.22f;
		if (st.Tank < 0f)
			FitText2(ref f, LabelText(st), LabelSizer(st), rowP, new Vector2(W * 0.75f, rowH), c, -1);
		else
		{
			float sc = Math.Min(Measure(LabelSizer(st), W * 0.50f, rowH), Measure("O2 100%", W * 0.22f, rowH));
			DrawAt(ref f, LabelText(st), rowP, rowH, sc, c, -1);
			Gauge(ref f, st, new Vector2(o.X + W * 0.54f, rowP.Y), new Vector2(W * 0.46f, rowH), sc);
		}
	}

	static void DrawStrip(ref MySpriteDrawFrame f, Status st, Color c, Vector2 o, Vector2 sz)
	{
		float W = sz.X, H = sz.Y;
		float leftW = W * 0.28f, gap = W * 0.025f;
		float barX = leftW + gap, barW = W - barX;
		barX += barW * 0.04f; barW *= 0.92f;

		FitText(ref f, st.Name.ToUpper(), o, new Vector2(leftW, H * 0.45f), DIM, -1);
		FitText2(ref f, LabelText(st), LabelSizer(st), o + new Vector2(0f, H * 0.52f), new Vector2(leftW, H * 0.45f), c, -1);
		if (st.Tank < 0f)
			HBar(ref f, st, c, o + new Vector2(barX, H * 0.12f), new Vector2(barW, H * 0.76f));
		else
		{
			HBar(ref f, st, c, o + new Vector2(barX, H * 0.04f), new Vector2(barW, H * 0.52f));
			Ends(ref f, st, o.X + leftW + gap, o.X + W, o.Y + H * 0.04f, H * 0.52f, W * 0.008f);
			Timer(ref f, st, o + new Vector2(barX, H * 0.62f), new Vector2(barW, H * 0.025f));
			float sc = Measure(TankString(st), barW, H * 0.34f);
			DrawTank(ref f, st, new Vector2(o.X + barX + barW / 2f, o.Y + H * 0.64f), H * 0.34f, sc, 0);
		}
	}

	static void DrawTall(ref MySpriteDrawFrame f, Status st, Color c, Vector2 o, Vector2 sz)
	{
		float W = sz.X, H = sz.Y;
		FitText(ref f, st.Name.ToUpper(), o, new Vector2(W, H * 0.09f), DIM, 0);

		bool hasTank = st.Tank >= 0f;
		float bw = W * 0.7f, bh = hasTank ? H * 0.64f : H * 0.73f;
		Vector2 bp = o + new Vector2((W - bw) / 2f, H * 0.13f);
		VBar(ref f, st, c, bp, new Vector2(bw, bh));

		if (!hasTank)
			FitText2(ref f, LabelText(st), LabelSizer(st), o + new Vector2(0f, H * 0.90f), new Vector2(W, H * 0.10f), c, 0);
		else
		{
			float sc = Math.Min(Measure(LabelSizer(st), W, H * 0.09f), Measure("O2 100%", W * 0.4f, H * 0.09f));
			DrawAt(ref f, LabelText(st), new Vector2(o.X + W / 2f, o.Y + H * 0.81f), H * 0.09f, sc, c, 0);
			Gauge(ref f, st, new Vector2(o.X, o.Y + H * 0.91f), new Vector2(W, H * 0.09f), sc);
		}
	}

	// door markers left (ship side) and right (space side) of the bar: x0 / x1 = outer edges
	static void Ends(ref MySpriteDrawFrame f, Status st, float x0, float x1, float y, float h, float w)
	{
		Mark(ref f, st.In, x0, y, w, h, true);
		Mark(ref f, st.Out, x1 - w, y, w, h, false);
	}

	static void Mark(ref MySpriteDrawFrame f, int m, float x, float y, float w, float h, bool left)
	{
		if (m < 0) return;
		Color c = m == 0 ? Cfg.LockC : m == 3 ? Cfg.SpaceC : m == 4 ? RED : Cfg.UnlockC;
		if (m == 4 && !pulseOn) c = TRACK;
		Vector2 mid = new Vector2(x + w / 2f, y + h / 2f);
		float t = Math.Max(1f, w * 0.3f);
		if (m == 0 || m == 4) { f.Add(Box(mid, new Vector2(w, h), c)); return; }
		f.Add(Box(new Vector2(mid.X, y + t / 2f), new Vector2(w, t), c));
		f.Add(Box(new Vector2(mid.X, y + h - t / 2f), new Vector2(w, t), c));
		// unlocked = a closed outline; open = a bracket, open toward the bar
		if (m == 1 || left) f.Add(Box(new Vector2(x + t / 2f, mid.Y), new Vector2(t, h), c));
		if (m == 1 || !left) f.Add(Box(new Vector2(x + w - t / 2f, mid.Y), new Vector2(t, h), c));
	}

	// auto-purge wait: a dim line that grows, solid for the countdown
	static void Timer(ref MySpriteDrawFrame f, Status st, Vector2 p, Vector2 sz)
	{
		if (st.Timer < 0f || !Cfg.PurgeBorderOn) return;
		float w = sz.X * st.Timer;
		f.Add(Box(new Vector2(p.X + w / 2f, p.Y + sz.Y / 2f), new Vector2(w, sz.Y), Cfg.PurgeBorder * (st.Timer >= 1f ? 1f : 0.5f)));
	}

	// tank level: "O2 nn%" with a slim bar and ticks at the refill (start_below) and purge (start_above) levels
	static void Gauge(ref MySpriteDrawFrame f, Status st, Vector2 p, Vector2 sz, float sc)
	{
		string v = "O2 " + TankValue(st);
		sb.Clear().Append("O2 100%");
		float tw = cur.MeasureStringInPixels(sb, "White", sc).X;
		Color vc = st.Tank < Cfg.TankLow ? RED : st.Tank >= Cfg.PurgeAbove ? YELLOW : Color.White;
		DrawAt(ref f, v, new Vector2(p.X + sz.X, p.Y), sz.Y, sc, vc, 1);
		float bw = sz.X - tw - sz.Y * 0.4f, bh = sz.Y * 0.3f, cy = p.Y + sz.Y / 2f;
		if (bw < sz.Y) return;
		f.Add(Box(new Vector2(p.X + bw / 2f, cy), new Vector2(bw, bh), TRACK));
		float fw = bw * MathHelper.Clamp(st.Tank, 0f, 1f);
		f.Add(Box(new Vector2(p.X + fw / 2f, cy), new Vector2(fw, bh), vc == Color.White ? DIM : vc));
		float tk = Math.Max(1f, bh * 0.25f);
		f.Add(Box(new Vector2(p.X + bw * Cfg.RefStart, cy), new Vector2(tk, sz.Y * 0.6f), Cfg.RefillBorder));
		f.Add(Box(new Vector2(p.X + bw * Cfg.PurgeAbove, cy), new Vector2(tk, sz.Y * 0.6f), Cfg.PurgeBorder));
	}

	static void Outline(ref MySpriteDrawFrame f, Status st, Vector2 p, Vector2 sz)
	{
		if (st.Mark == 0 || !Cfg.MarkOn[st.Mark]) return;
		Color mc = Cfg.Mark[st.Mark];
		float t = Math.Max(1f, Math.Min(sz.X, sz.Y) * 0.05f);
		float g = t;
		Vector2 mid = p + sz / 2f;
		float W = sz.X + 2f * (g + t), H = sz.Y + 2f * (g + t);
		f.Add(Box(new Vector2(mid.X, p.Y - g - t / 2f), new Vector2(W, t), mc));
		f.Add(Box(new Vector2(mid.X, p.Y + sz.Y + g + t / 2f), new Vector2(W, t), mc));
		f.Add(Box(new Vector2(p.X - g - t / 2f, mid.Y), new Vector2(t, H), mc));
		f.Add(Box(new Vector2(p.X + sz.X + g + t / 2f, mid.Y), new Vector2(t, H), mc));
	}

	static void HBar(ref MySpriteDrawFrame f, Status st, Color c, Vector2 p, Vector2 sz)
	{
		Outline(ref f, st, p, sz);
		Vector2 mid = p + sz / 2f;
		f.Add(Box(mid, sz, TRACK));
		float fill = Fill(st);
		float fw = sz.X * fill;
		if (fill > 0f)
			f.Add(Box(new Vector2(p.X + fw / 2f, mid.Y), new Vector2(fw, sz.Y), c));
		BarText(ref f, Pct(st), p, sz,
			new Rectangle((int)p.X, (int)p.Y, (int)Math.Round(fw), (int)Math.Ceiling(sz.Y)),
			new Rectangle((int)Math.Round(p.X + fw), (int)p.Y, (int)Math.Ceiling(sz.X - fw) + 1, (int)Math.Ceiling(sz.Y)),
			fill);
	}

	static void VBar(ref MySpriteDrawFrame f, Status st, Color c, Vector2 p, Vector2 sz)
	{
		Outline(ref f, st, p, sz);
		Vector2 mid = p + sz / 2f;
		f.Add(Box(mid, sz, TRACK));
		float fill = Fill(st);
		float fh = sz.Y * fill;
		if (fill > 0f)
			f.Add(Box(new Vector2(mid.X, p.Y + sz.Y - fh / 2f), new Vector2(sz.X, fh), c));
		float split = p.Y + sz.Y - fh;
		BarText(ref f, Pct(st), p, sz,
			new Rectangle((int)p.X, (int)Math.Round(split), (int)Math.Ceiling(sz.X), (int)Math.Ceiling(fh) + 1),
			new Rectangle((int)p.X, (int)p.Y, (int)Math.Ceiling(sz.X), (int)Math.Round(split - p.Y)),
			fill);
	}

	static void Bold(ref MySpriteDrawFrame f, string t, Vector2 tp, float sc, Color c, float d)
	{
		var CENTER = TextAlignment.CENTER;
		for (int dx = -1; dx <= 1; dx++)
			for (int dy = -1; dy <= 1; dy++)
				f.Add(Text(t, tp + new Vector2(dx * d, dy * d), sc, c, CENTER));
	}

	static void BarText(ref MySpriteDrawFrame f, string t, Vector2 p, Vector2 sz,
						Rectangle fillRect, Rectangle emptyRect, float fill)
	{
		float sc = Measure("100%", sz.X * 0.80f, sz.Y * 0.80f);
		sb.Clear().Append(t);
		float h = cur.MeasureStringInPixels(sb, "White", sc).Y;
		Vector2 tp = new Vector2(p.X + sz.X / 2f, p.Y + (sz.Y - h) / 2f);
		float d = Math.Max(1f, h * Cfg.Bold);

		if (fill >= 0.999f) { Bold(ref f, t, tp, sc, ON_FILL, d); return; }
		if (fill <= 0.001f) { Bold(ref f, t, tp, sc, Color.White, d); return; }

		f.Add(MySprite.CreateClipRect(fillRect));
		Bold(ref f, t, tp, sc, ON_FILL, d);
		f.Add(MySprite.CreateClipRect(emptyRect));
		Bold(ref f, t, tp, sc, Color.White, d);
		f.Add(MySprite.CreateClearClipRect());
	}

	static Color PressureColor(float p)
	{
		if (p < 0f) return DIM;
		float full = Math.Max(0.01f, Cfg.FullAt);
		if (p >= full) return GREEN;
		return Color.Lerp(RED, YELLOW, MathHelper.Clamp(p / full, 0f, 1f));
	}

	const string TANK_LABEL = "O2 LEVELS: ";
	static string TankValue(Status st) { return (st.Tank * 100f).ToString("F0") + "%"; }
	static string TankString(Status st) { return TANK_LABEL + TankValue(st); }

	static void DrawTank(ref MySpriteDrawFrame f, Status st, Vector2 anchor, float rowH, float sc, int align)
	{
		string v = TankValue(st);
		sb.Clear().Append(TANK_LABEL);
		Vector2 ml = cur.MeasureStringInPixels(sb, "White", sc);
		sb.Clear().Append("100%");
		Vector2 mv = cur.MeasureStringInPixels(sb, "White", sc);
		float total = ml.X + mv.X;
		float x = align < 0 ? anchor.X : align > 0 ? anchor.X - total : anchor.X - total / 2f;
		float y = anchor.Y + (rowH - Math.Max(ml.Y, mv.Y)) / 2f;
		Color vc = st.Tank < Cfg.TankLow ? RED : st.Tank >= Cfg.PurgeAbove ? YELLOW : Color.White;
		f.Add(Text(TANK_LABEL, new Vector2(x, y), sc, DIM, TextAlignment.LEFT));
		f.Add(Text(v, new Vector2(x + ml.X + mv.X, y), sc, vc, TextAlignment.RIGHT));
	}

	static void DrawAt(ref MySpriteDrawFrame f, string t, Vector2 anchor, float rowH, float sc, Color c, int align)
	{
		sb.Clear().Append(t);
		float h = cur.MeasureStringInPixels(sb, "White", sc).Y;
		f.Add(Text(t, new Vector2(anchor.X, anchor.Y + (rowH - h) / 2f), sc, c, Align(align)));
	}

	static float Fill(Status st) { return st.Pressure < 0f ? 0f : MathHelper.Clamp(st.Pressure, 0f, 1f); }
	static string Pct(Status st) { return st.Pressure < 0f ? "N/A" : (st.Pressure * 100f).ToString("F0") + "%"; }

	static float Measure(string t, float maxW, float maxH)
	{
		sb.Clear().Append(t);
		Vector2 m = cur.MeasureStringInPixels(sb, "White", 1f);
		if (m.X < 1f || m.Y < 1f) return 1f;
		return Math.Min(maxW / m.X, maxH / m.Y);
	}

	static TextAlignment Align(int a)
	{
		return a < 0 ? TextAlignment.LEFT
			 : a > 0 ? TextAlignment.RIGHT
			 : TextAlignment.CENTER;
	}

	static Color LabelC(Status st) { return st.Fault ? RED : st.Label == "MAINTENANCE" ? Cfg.PMid : PressureColor(st.Pressure); }
	static string LabelText(Status st) { return st.Eta >= 0 ? st.Label + " " + st.Eta + "s" : st.Label; }
	static string LabelSizer(Status st) { return st.Eta >= 0 ? st.Label + " 00s" : st.Label; }

	static void FitText(ref MySpriteDrawFrame f, string t, Vector2 p, Vector2 box, Color c, int align)
	{
		FitText2(ref f, t, t, p, box, c, align);
	}

	static void FitText2(ref MySpriteDrawFrame f, string t, string sizer, Vector2 p, Vector2 box, Color c, int align)
	{
		float sc = Measure(sizer, box.X, box.Y);
		float x = align < 0 ? p.X : align > 0 ? p.X + box.X : p.X + box.X / 2f;
		sb.Clear().Append(t);
		float h = cur.MeasureStringInPixels(sb, "White", sc).Y;
		f.Add(Text(t, new Vector2(x, p.Y + (box.Y - h) / 2f), sc, c, Align(align)));
	}

	static MySprite Text(string t, Vector2 p, float scale, Color c, TextAlignment a)
	{
		return new MySprite(SpriteType.TEXT, t, p, null, c, "White", a, scale);
	}

	static float animT = 0f;

	public static void DrawPB(IMyTextSurface s, int count, int busy, int refill, string fault)
	{
		cur = s;
		s.ContentType = ContentType.SCRIPT;
		s.Script = "";
		s.ScriptBackgroundColor = BG;

		Vector2 size = s.SurfaceSize;
		Vector2 org = (s.TextureSize - size) / 2f;
		float W = size.X, H = size.Y;
		int pt = Math.Max(2, Ticks(Cfg.Fault[0]));
		bool blink = fault != null && fault.StartsWith("BREACH") ? (Cfg.Tick / 3) % 2 == 0 : (Cfg.Tick % pt) < pt * Cfg.Fault[1] / 100f;
		Color accent = fault != null ? RED : Cfg.PressC;
		animT += (busy > 0 || refill > 0) ? 0.05f : 0.022f;
		if (animT > 1000f) animT -= 1000f;

		var f = s.DrawFrame();
		FitText(ref f, TITLE, org + new Vector2(W * 0.1f, H * 0.04f), new Vector2(W * 0.8f, H * 0.09f), DIM, 0);

		float r = Math.Min(W * 0.32f, H * 0.30f);
		Vector2 c = org + new Vector2(W / 2f, H * 0.49f);
		float th = Math.Max(2f, r * 0.07f);
		f.Add(Circle(c, r * 2f, (fault != null && !blink) ? TRACK : accent));
		f.Add(Circle(c, (r - th) * 2f, BG));

		for (int i = 0; i < 10; i++)
		{
			float sp = 0.8f + (i % 3) * 0.25f;
			float u = (animT * sp + (i * 0.618f) % 1f) % 1f;
			float bs = r * (0.06f + (i % 4) * 0.022f) * (0.75f + 0.5f * u);
			float x = c.X + ((i * 0.37f) % 1f - 0.5f) * r * 1.2f + (float)Math.Sin(animT * 9f * sp + i) * r * 0.05f;
			float y = c.Y + r * 0.8f - u * r * 1.6f;
			float dx = x - c.X, dy = y - c.Y, lim = r - th - bs;
			if (lim <= 0f || dx * dx + dy * dy > lim * lim) continue;
			float a = u < 0.15f ? u / 0.15f : u > 0.8f ? (1f - u) / 0.2f : 1f;
			f.Add(Circle(new Vector2(x, y), bs * 2f, accent * (0.35f * a)));
			f.Add(Circle(new Vector2(x - bs * 0.35f, y - bs * 0.35f), bs * 0.6f, Color.White * (0.75f * a)));
		}

		float sc = Measure("O", r * 0.95f, r * 0.85f);
		sb.Clear().Append("O");
		Vector2 mo = cur.MeasureStringInPixels(sb, "White", sc);
		f.Add(Text("O", new Vector2(c.X - mo.X * 0.15f, c.Y - mo.Y / 2f), sc, accent, TextAlignment.CENTER));
		f.Add(Text("2", new Vector2(c.X + mo.X * 0.37f, c.Y - mo.Y * 0.02f), sc * 0.5f, accent, TextAlignment.LEFT));

		string line;
		Color lc;
		if (fault != null) { line = fault.ToUpper(); lc = blink ? RED : TRACK; }
		else if (busy > 0) { line = "CYCLING"; lc = YELLOW; }
		else if (refill > 0) { line = "REFILLING TANKS"; lc = accent; }
		else if (count == 0) { line = "SYSTEMS NOMINAL"; lc = GREEN; }
		else { line = count + (count == 1 ? " AIRLOCK" : " AIRLOCKS") + " NOMINAL"; lc = GREEN; }
		FitText(ref f, line, org + new Vector2(W * 0.08f, H * 0.85f), new Vector2(W * 0.84f, H * 0.10f), lc, 0);
		f.Dispose();
	}

	static readonly List<OvRow> ovRows = new List<OvRow>();
	static readonly Dictionary<string, float[]> ovLay = new Dictionary<string, float[]>();   // by screen size and rows, shared

	// the width a row's right side is sized for: lists and states get a fixed sizer
	static string Sizer(OvRow r)
	{
		if (r.list) return "BREACH: Operations +2";
		if (r.right.Contains("tanks")) return "DEPRESSURIZING  100%  tanks 100%";
		if (r.right.StartsWith("MAIN")) return "MAIN 100% > 100% >> 100%";
		return r.right.Length > 18 ? r.right : "100%  MAINTENANCE";
	}

	// "A, B, C" too wide for its space: drop names from the end, "A +2"
	static string Shorten(string t, float w, float sc)
	{
		sb.Clear().Append(t);
		if (cur.MeasureStringInPixels(sb, "White", sc).X <= w) return t;
		string[] parts = t.Split(new[] { ", " }, StringSplitOptions.None);
		for (int k = parts.Length - 1; k >= 1; k--)
		{
			string s = string.Join(", ", parts, 0, k) + " +" + (parts.Length - k);
			sb.Clear().Append(s);
			if (cur.MeasureStringInPixels(sb, "White", sc).X <= w) return s;
		}
		return parts[0] + " +" + (parts.Length - 1);
	}
	static readonly List<int> ovBreak = new List<int>();

	// the overview: the builder's columns, each with its sections in the order listed. Columns never
	// change; only the text size follows the tallest one
	public static void DrawOverview(IMyTextSurface s, List<OvRow> all, List<List<int>> cols)
	{
		cur = s;
		ovRows.Clear(); ovBreak.Clear();
		foreach (List<int> cl in cols)
		{
			ovBreak.Add(ovRows.Count);
			foreach (int sec in cl) foreach (OvRow r in all) if (r.sec == sec) ovRows.Add(r);
		}
		SigStart(s);
		foreach (int i in ovBreak) sig.Append(i).Append(',');
		foreach (OvRow r in ovRows) sig.Append('|').Append(r.left).Append(';').Append(r.right).Append(';').Append(r.c.R).Append(',').Append(r.c.G);
		if (Unchanged(s)) return;

		s.ContentType = ContentType.SCRIPT;
		s.Script = "";
		s.ScriptBackgroundColor = BG;
		Vector2 size = s.SurfaceSize;
		Vector2 org = (s.TextureSize - size) / 2f;
		float pad = Math.Min(size.X, size.Y) * 0.05f;
		float W = size.X - 2f * pad, H = size.Y - 2f * pad;
		Vector2 o = org + new Vector2(pad, pad);
		string title = TITLE + " OVERVIEW";
		int n = ovRows.Count;

		// the text size is worked out once for this set of rows, from the labels and fixed-width
		// sizers, so changing states and lists never resize the screen
		sb.Clear();
		foreach (int i in ovBreak) sb.Append(i).Append(',');
		foreach (OvRow r in ovRows) sb.Append(r.left).Append('|');
		string key = (int)W + "x" + (int)H + "|" + sb;
		float[] lay;
		if (!ovLay.TryGetValue(key, out lay))
		{
			int c = ovBreak.Count, longest = 0;
			for (int i = 0; i < c; i++) longest = Math.Max(longest, (i + 1 < c ? ovBreak[i + 1] : n) - ovBreak[i]);
			float gp = W * 0.04f, cw = (W - gp * (c - 1)) / c, rh = H / (longest + 1), t = Measure(title, W, rh * 0.8f);
			foreach (OvRow r in ovRows) t = Math.Min(t, Measure(r.left + "    " + Sizer(r), cw * 0.98f, rh * 0.8f));
			if (ovLay.Count > 20) ovLay.Clear();
			ovLay[key] = lay = new float[] { t, rh, cw, gp };
		}
		float sc = lay[0], rowH = lay[1], colW = lay[2], gap = lay[3];

		var f = s.DrawFrame();
		DrawAt(ref f, title, o, rowH, Math.Min(sc * 1.15f, Measure(title, W, rowH * 0.9f)), Cfg.PressC, -1);
		f.Add(Box(o + new Vector2(W / 2f, rowH * 0.97f), new Vector2(W, Math.Max(1f, rowH * 0.05f)), TRACK));
		int col = 0;
		for (int i = 0; i < n; i++)
		{
			while (col + 1 < ovBreak.Count && i >= ovBreak[col + 1]) col++;
			OvRow r = ovRows[i];
			Vector2 p = o + new Vector2((colW + gap) * col, rowH * (i - ovBreak[col] + 1));
			if (r.header)
			{
				DrawAt(ref f, r.left, p, rowH, sc * 0.85f, DIM, -1);
				continue;
			}
			DrawAt(ref f, r.left, p + new Vector2(colW * 0.02f, 0f), rowH, sc, Color.White, -1);
			sb.Clear().Append(r.left + "    ");
			float room = colW * 0.98f - cur.MeasureStringInPixels(sb, "White", sc).X;
			string right = r.list ? Shorten(r.right, room, sc) : r.right;
			// a rare label wider than its sizer shrinks on its own row only
			DrawAt(ref f, right, p + new Vector2(colW, 0f), rowH, Math.Min(sc, Measure(right, room, rowH * 0.8f)), r.c, 1);
		}
		f.Dispose();
	}

	static MySprite Circle(Vector2 center, float d, Color c)
	{
		return new MySprite(SpriteType.TEXTURE, "Circle", center, new Vector2(d, d), c);
	}

	static MySprite Box(Vector2 center, Vector2 size, Color c)
	{
		return new MySprite(SpriteType.TEXTURE, "SquareSimple", center, size, c);
	}
}
