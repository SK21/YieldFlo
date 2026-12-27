// Calibration, total mass and calibration run: storage, and what the calibration page and
// the app do to them. The calculations are in YieldCal.h.
//
// Stored apart from the other settings (Preferences, not EEPROM), so StructVersion doesn't
// change and older firmware still finds its settings.

Preferences CalStore;
ModuleCal Cal;
FlowTotals Totals;

struct RunRecord
{
	double Units;
	uint8_t Crop;			// index in Cal.Crop
	bool Active;
	bool Interrupted;		// the module restarted during the run
};
uint8_t RunCrop = 0;
bool RunInterrupted = false;

uint32_t LastAppCalMs = 0;		// last calibration message from the app
bool AppCalSeen = false;

// "Set empty": average of the readings with the elevator running empty
const uint32_t EmptyTimeMs = 10000;
enum EmptyStates { EmptyIdle, EmptyBusy, EmptyDone, EmptyFailed };
uint8_t EmptyState = EmptyIdle;
uint32_t EmptyStartMs = 0, EmptySum = 0, EmptyCount = 0;

const uint32_t TotalSaveMs = 60000;		// a power cut with grain flowing loses this much at most
const uint32_t EmptySaveMs = 5000;		// saved this long after the flow stops, so then it loses nothing
uint32_t LastGrainMs = 0;
uint32_t LastTotalSave = 0;
double SavedTotalKg = 0;

void SaveCal() { CalStore.putBytes("cal", &Cal, sizeof(Cal)); }

void SaveTotals()
{
	LastTotalSave = millis();
	SavedTotalKg = Totals.TotalKg;
	RunRecord r = { Totals.RunUnits, RunCrop, Totals.RunActive, RunInterrupted };
	CalStore.putDouble("total", Totals.TotalKg);
	CalStore.putBytes("run", &r, sizeof(r));
}

void StartCal()
{
	CalStore.begin("yieldcal", false);
	if (CalStore.getBytes("cal", &Cal, sizeof(Cal)) != sizeof(Cal) || !CalValid(Cal))
	{
		Serial.println("No stored calibration.");
		CalDefaults(Cal);
	}

	double kg = CalStore.getDouble("total", 0);
	Totals.TotalKg = kg >= 0 ? kg : 0;		// also when it isn't a number
	SavedTotalKg = Totals.TotalKg;

	RunRecord r;
	if (CalStore.getBytes("run", &r, sizeof(r)) == sizeof(r) && r.Units >= 0 && r.Crop < CalCrops)
	{
		// It goes on. Grain may be missing from it, so the page tells.
		Totals.RunUnits = r.Units;
		RunCrop = r.Crop;
		RunInterrupted = r.Interrupted || r.Active;
		Totals.RunActive = r.Active && RunCrop == Cal.Active;
	}
}

// Called after every ReadFlow()
void UpdateTotals()
{
	Totals.Update(SensorOK, SensorRatio, Cal, millis());

	if (Totals.Flow > 0) LastGrainMs = millis();
	bool emptied = millis() - LastGrainMs > EmptySaveMs && millis() - LastTotalSave > 2 * EmptySaveMs;
	if ((emptied || millis() - LastTotalSave > TotalSaveMs) && Totals.TotalKg != SavedTotalKg) SaveTotals();

	if (EmptyState == EmptyBusy)
	{
		if (!SensorOK) EmptyState = EmptyFailed;
		else
		{
			EmptySum += SensorRatio;
			EmptyCount++;
			if (millis() - EmptyStartMs >= EmptyTimeMs)
			{
				Cal.Baseline = (int32_t)((uint64_t)EmptySum * 1000 / EmptyCount);
				SaveCal();
				EmptyState = EmptyDone;
			}
		}
	}
}

// The app's calibration counts while it is connected. It repeats it every 10 s.
bool AppHasCal() { return AppCalSeen && millis() - LastAppCalMs < 30000; }

void StopRun()
{
	if (!Totals.RunActive) return;
	Totals.RunActive = false;
	SaveTotals();
}

void UseCrop(uint8_t index)
{
	if (index != RunCrop) StopRun();
	CalUse(Cal, index);
}

void ReceiveCal(const uint8_t* msg, int len)
{
	if (!IsCalMsg(msg, len)) return;
	ModuleCal old = Cal;
	int keep = Totals.RunUnits > 0 ? RunCrop : -1;		// the crop of a standing run
	if (!TakeCalMsg(Cal, msg, keep)) return;

	LastAppCalMs = millis();
	AppCalSeen = true;
	if (EmptyState == EmptyBusy) EmptyState = EmptyFailed;
	if (memcmp(&old, &Cal, sizeof(Cal)) == 0) return;
	if (Cal.Active != RunCrop) StopRun();
	SaveCal();
}

// ── Calibration page ─────────────────────────────────────────────────────

// Fields of the page, false when missing or not a number in range
static bool NumberArg(const char* name, double lo, double hi, double& value)
{
	String s = server.arg(name);
	s.trim();
	s.replace(',', '.');
	if (s.length() == 0) return false;
	char* end;
	double v = strtod(s.c_str(), &end);
	if (*end != 0 || !(v >= lo && v <= hi)) return false;
	value = v;
	return true;
}

// Copies as much of a name as fits, without cutting a UTF-8 letter in two
static void CropNameArg(char* name)
{
	String s = server.arg("name");
	s.trim();
	int n = s.length();
	if (n > CalNameLength - 1)
	{
		n = CalNameLength - 1;
		while (n > 0 && ((uint8_t)s[n] & 0xC0) == 0x80) n--;
	}
	memcpy(name, s.c_str(), n);
	name[n] = 0;
}

// After a button the browser is sent back to the plain page, so that reloading it can't
// press the button again. The message waits here for that page.
static String CalMessage;

void HandleCalPage()
{
	NotePortalRequest();
	String message;

	if (server.method() == HTTP_POST)
	{
		String act = server.arg("act");
		double v;
		if (AppHasCal()) message = "The YieldFlo app is connected. Change the calibration there.";
		else if (act == "use")
		{
			int i = server.arg("crop").toInt();
			if (i >= 0 && i < CalCrops && Cal.Crop[i].Name[0] != 0) { UseCrop(i); SaveCal(); }
		}
		else if (act == "add")
		{
			char name[CalNameLength];
			CropNameArg(name);
			if (name[0] != 0)
			{
				UseCrop(CalPlace(Cal, name, Totals.RunUnits > 0 ? RunCrop : -1));
				SaveCal();
			}
		}
		else if (act == "values")
		{
			double b, f, o, d, s;
			if (NumberArg("baseline", 0, 1, b) && NumberArg("factor", 0.00001, 1000, f) && NumberArg("offset", -25, 25, o)
				&& NumberArg("delay", 0, 60, d) && NumberArg("scale", 0.0001, 0.01, s))
			{
				Cal.Baseline = (int32_t)lround(b * 1000000);
				CropCal& a = Cal.Crop[Cal.Active];
				a.Factor = (uint32_t)lround(f * 100000);
				a.MoistScale = (uint32_t)lround(s * 1000000);
				a.MoistOffset = (int16_t)lround(o * 100);
				a.DelaySec = (uint8_t)d;
				SaveCal();
				message = "Saved.";
			}
			else message = "Not saved. Check the numbers.";
		}
		else if (act == "empty" && EmptyState != EmptyBusy)
		{
			EmptyState = EmptyBusy;
			EmptyStartMs = millis();
			EmptySum = EmptyCount = 0;
		}
		else if (act == "start" && !Totals.RunActive)
		{
			Totals.RunUnits = 0;
			Totals.RunActive = true;
			RunCrop = Cal.Active;
			RunInterrupted = false;
			SaveTotals();
		}
		else if (act == "stop") StopRun();
		else if (act == "clear" && !Totals.RunActive)
		{
			Totals.RunUnits = 0;
			RunInterrupted = false;
			SaveTotals();
		}
		else if (act == "weight")
		{
			double kg = NumberArg("weight", 0.1, 10000000, v) ? (server.arg("unit") == "lb" ? v * KgPerLb : v) : 0;
			uint32_t f = FactorFromRun(Totals.RunUnits, kg);
			if (f > 0 && !Totals.RunActive)
			{
				Cal.Crop[RunCrop].Factor = f;
				SaveCal();
				Totals.RunUnits = 0;		// used up
				RunInterrupted = false;
				SaveTotals();
				message = "New factor saved: " + String(f / 100000.0, 3);
			}
			else message = "Not saved. Check the weight.";
		}

		CalMessage = message;
		server.sendHeader("Location", "/cal");
		server.send(303, "text/plain", "");
		return;
	}

	message = CalMessage;
	CalMessage = "";
	server.sendHeader("Cache-Control", "no-store");
	server.send(200, "text/html", GetPageCal(message));
}

// What the page shows apart from the live values. When it changes, an open page reloads itself.
String CalState()
{
	return String((unsigned)CalCheck(Cal)) + (AppHasCal() ? "a" : "") + (Totals.RunActive ? "r" : "");
}

// Live values for the page
void HandleCalData()
{
	const char* empty = EmptyState == EmptyBusy ? "Measuring ..." : EmptyState == EmptyDone ? "Baseline saved."
		: EmptyState == EmptyFailed ? "Not saved: no steady signal. Is the elevator running?" : "";
	String js = "{\"ratio\":" + String(SensorRatio / 1000.0, 3);
	js += ",\"signal\":" + String(Totals.Fault ? "false" : "true");
	js += ",\"flow\":" + String(Totals.Flow, 3);
	js += ",\"moist\":" + String(ADSFresh() ? MoisturePercent(MoistureReading, Cal) : -1.0, 1);
	js += ",\"total\":" + String(Totals.TotalKg, 1);
	js += ",\"run\":" + String(RunKg(Totals.RunUnits, Cal.Crop[RunCrop].Factor), 1);
	js += ",\"state\":\"" + CalState() + "\"";
	js += ",\"empty\":\"" + String(empty) + "\"}";
	server.sendHeader("Cache-Control", "no-store");
	server.send(200, "application/json", js);
}
