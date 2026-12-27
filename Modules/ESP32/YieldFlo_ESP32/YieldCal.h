#pragma once
// Calibration, mass flow and total mass, and the two messages that carry them.
// No hardware or Arduino code here, so it can be compiled and tested on a PC.
//
// The formula is the app's (clsYieldCalculator): kg/s = (ratio - baseline) x factor x kg
// per lb, and nothing at 1% or less. The two have to stay the same.

#include <stdint.h>
#include <string.h>

const uint8_t CalCrops = 12;
const uint8_t CalNameLength = 32;	// UTF-8, with the terminator
const uint8_t CalVersion = 2;		// layout of ModuleCal as stored
const double KgPerLb = 0.453592;		// as in the app (Props.KgPerLb)
const uint32_t FlowHoldMs = 2000;	// a dropout this short is bridged with the last reading

// Kept as the whole numbers that travel in the message, so that the app and the module
// get the same check number from the same calibration.
struct CropCal
{
	char Name[CalNameLength];	// empty = not used
	uint32_t Factor;			// x 100000
	uint32_t MoistScale;		// % per ADS1115 count, x 1000000. Crops respond differently
	int16_t MoistOffset;		// % x 100
	uint8_t DelaySec;
	uint8_t Spare;
	uint32_t Used;				// counts up; the lowest is the longest unused
};

struct ModuleCal
{
	uint8_t Version;
	uint8_t Active;				// index in Crop
	uint16_t Spare;
	int32_t Baseline;			// ratio x 1000000. One for the sensor, not per crop
	CropCal Crop[CalCrops];
};

inline void CalDefaults(ModuleCal& c)
{
	memset(&c, 0, sizeof(c));
	c.Version = CalVersion;
	strcpy(c.Crop[0].Name, "Crop 1");
	c.Crop[0].Factor = 100000;	// 1.0
	c.Crop[0].MoistScale = 1000;	// 0.001
	c.Crop[0].DelaySec = 10;
}

inline bool CalValid(const ModuleCal& c)
{
	if (c.Version != CalVersion || c.Active >= CalCrops) return false;
	if (c.Baseline < 0 || c.Baseline > 1000000) return false;
	for (uint8_t i = 0; i < CalCrops; i++)
		if (memchr(c.Crop[i].Name, 0, CalNameLength) == nullptr) return false;
	return c.Crop[c.Active].Name[0] != 0;
}

inline int CalFind(const ModuleCal& c, const char* name)
{
	for (uint8_t i = 0; i < CalCrops; i++)
		if (c.Crop[i].Name[0] != 0 && strcmp(c.Crop[i].Name, name) == 0) return i;
	return -1;
}

inline void CalUse(ModuleCal& c, uint8_t index)
{
	uint32_t top = 0;
	for (uint8_t i = 0; i < CalCrops; i++) if (c.Crop[i].Used > top) top = c.Crop[i].Used;
	if (c.Active != index || c.Crop[index].Used != top) c.Crop[index].Used = top + 1;
	c.Active = index;
}

// The crop with this name, a free place for it, or the place of the one longest unused.
// keep is never given up (-1 = none).
inline uint8_t CalPlace(ModuleCal& c, const char* name, int keep = -1)
{
	int at = CalFind(c, name);
	if (at >= 0) return (uint8_t)at;
	for (uint8_t i = 0; i < CalCrops; i++)
	{
		if (c.Crop[i].Name[0] == 0) { at = i; break; }
		if (i != c.Active && i != keep && (at < 0 || c.Crop[i].Used < c.Crop[at].Used)) at = i;
	}
	CropCal& n = c.Crop[at];
	memset(&n, 0, sizeof(n));
	strncpy(n.Name, name, CalNameLength - 1);
	n.Factor = 100000;
	n.MoistScale = c.Crop[c.Active].MoistScale;
	n.DelaySec = 10;
	return (uint8_t)at;
}

// ── Mass flow ────────────────────────────────────────────────────────────

// The reading above the baseline, 0 when the elevator counts as empty.
inline double NetRatio(uint16_t ratio1000, int32_t baseline)
{
	double r = ratio1000 / 1000.0 - baseline / 1000000.0;
	if (r > 1.0) r = 1.0;
	return r > 0.01 ? r : 0.0;
}

inline double KgPerSec(double netRatio, uint32_t factor)
{
	return netRatio * (factor / 100000.0) * KgPerLb;
}

// Call with every reading. Bridges a short dropout, and adds up the total and the
// calibration run. The run is kept without the factor, so the factor can change during it.
struct FlowTotals
{
	double TotalKg = 0;
	double RunUnits = 0;		// net ratio x seconds
	bool RunActive = false;

	double Flow = 0;			// kg/s, latest
	bool Held = false;			// bridging a dropout
	bool Fault = true;			// no signal for longer than that

	double SumKg = 0;			// since the last TakeAverage()
	uint32_t SumMs = 0;

	void Update(bool ok, uint16_t ratio1000, const ModuleCal& c, uint32_t nowMs)
	{
		uint32_t dt = started ? nowMs - lastMs : 0;
		lastMs = nowMs;
		if (!started) { started = true; lastGoodMs = lastFlowMs = nowMs - FlowHoldMs; }
		if (dt > 1000) dt = 1000;

		// Just after a dropout there can be a good 0, before a whole paddle has been timed.
		// That is still the dropout: a running elevator never reads 0.
		if (ok) lastGoodMs = nowMs;
		if (ok && ratio1000 > 0) { lastFlowMs = nowMs; reading = ratio1000; }
		else if (nowMs - lastFlowMs >= FlowHoldMs) reading = 0;

		Fault = !ok && nowMs - lastGoodMs >= FlowHoldMs;
		Held = !Fault && reading > 0 && !(ok && ratio1000 > 0);

		double net = NetRatio(reading, c.Baseline);
		Flow = KgPerSec(net, c.Crop[c.Active].Factor);
		double kg = Flow * dt / 1000.0;
		TotalKg += kg;
		SumKg += kg;
		SumMs += dt;
		if (RunActive) RunUnits += net * dt / 1000.0;
	}

	double TakeAverage()
	{
		double avg = SumMs > 0 ? SumKg * 1000.0 / SumMs : Flow;
		SumKg = 0;
		SumMs = 0;
		return avg;
	}

private:
	bool started = false;
	uint16_t reading = 0;
	uint32_t lastMs = 0, lastGoodMs = 0, lastFlowMs = 0;
};

inline double RunKg(double runUnits, uint32_t factor) { return KgPerSec(runUnits, factor); }

// The factor that makes the run equal the scale weight. 0 = it can't be worked out.
inline uint32_t FactorFromRun(double runUnits, double scaleKg)
{
	if (runUnits <= 0 || scaleKg <= 0) return 0;
	double f = scaleKg / KgPerLb / runUnits * 100000.0 + 0.5;
	return f < 1 || f > 100000000.0 ? 0 : (uint32_t)f;	// 1000 at most
}

inline double MoisturePercent(int16_t counts, const ModuleCal& c)
{
	if (counts <= 0) return 0;
	double m = counts * (c.Crop[c.Active].MoistScale / 1000000.0) + c.Crop[c.Active].MoistOffset / 100.0;
	return m < 0 ? 0 : m > 100 ? 100 : m;
}

// ── Messages ─────────────────────────────────────────────────────────────
// Little-endian. The last byte is the sum of all before it, as in the other messages.

inline void Put16(uint8_t* p, uint16_t v) { p[0] = v & 0xFF; p[1] = v >> 8; }
inline void Put32(uint8_t* p, uint32_t v) { Put16(p, v & 0xFFFF); Put16(p + 2, v >> 16); }
inline uint16_t Get16(const uint8_t* p) { return p[0] | (uint16_t)p[1] << 8; }
inline uint32_t Get32(const uint8_t* p) { return Get16(p) | (uint32_t)Get16(p + 2) << 16; }

inline uint8_t ByteSum(const uint8_t* p, int n)
{
	uint8_t s = 0;
	while (n-- > 0) s += *p++;
	return s;
}

inline uint16_t Crc16(const uint8_t* p, int n)	// CCITT, starting at FFFF
{
	uint16_t crc = 0xFFFF;
	while (n-- > 0)
	{
		crc ^= (uint16_t)*p++ << 8;
		for (uint8_t i = 0; i < 8; i++) crc = crc & 0x8000 ? crc << 1 ^ 0x1021 : crc << 1;
	}
	return crc;
}

// PGN 40006, app to module: the calibration to use, for the crop with this name.
//   [0-1] 0x46 0x9C  [2-3] 'Y' 'F'  [4] format version, 1
//   [5-8]   baseline int32, ratio x 1000000
//   [9-12]  moisture scale uint32, x 1000000
//   [13-16] yield factor uint32, x 100000
//   [17-18] moisture offset int16, % x 100
//   [19]    processing delay, s
//   [20]    length of the name, n
//   [21 +]  name, UTF-8
//   [last]  byte sum
// The check number is Crc16 of [5] to the end of the name.
const int CalMsgMax = 21 + CalNameLength;

inline int BuildCalMsg(const ModuleCal& c, uint8_t* m)
{
	const CropCal& a = c.Crop[c.Active];
	int n = (int)strlen(a.Name);
	m[0] = 0x46; m[1] = 0x9C; m[2] = 'Y'; m[3] = 'F'; m[4] = 1;
	Put32(m + 5, (uint32_t)c.Baseline);
	Put32(m + 9, a.MoistScale);
	Put32(m + 13, a.Factor);
	Put16(m + 17, (uint16_t)a.MoistOffset);
	m[19] = a.DelaySec;
	m[20] = (uint8_t)n;
	memcpy(m + 21, a.Name, n);
	m[21 + n] = ByteSum(m, 21 + n);
	return 22 + n;
}

inline uint16_t CalCheck(const ModuleCal& c)
{
	uint8_t m[CalMsgMax + 1];
	int len = BuildCalMsg(c, m);
	return Crc16(m + 5, len - 6);
}

inline bool IsCalMsg(const uint8_t* m, int len)
{
	return len >= 23 && m[0] == 0x46 && m[1] == 0x9C && m[2] == 'Y' && m[3] == 'F' && m[4] == 1
		&& m[20] > 0 && m[20] < CalNameLength && len == 22 + m[20] && m[len - 1] == ByteSum(m, len - 1);
}

// PGN 40007, app to module, every 10 s when it has no crop and so no calibration to send:
// only says that the app is there.
//   [0-1] 0x47 0x9C  [2-3] 'Y' 'F'  [4] format version, 1  [5] sum of the bytes before it
inline bool IsHereMsg(const uint8_t* m, int len)
{
	return len >= 6 && m[0] == 0x47 && m[1] == 0x9C && m[2] == 'Y' && m[3] == 'F' && m[len - 1] == ByteSum(m, len - 1);
}

// Takes over the calibration in a message that passed IsCalMsg(). False if its values are
// impossible. keep: see CalPlace().
inline bool TakeCalMsg(ModuleCal& c, const uint8_t* m, int keep = -1)
{
	int32_t baseline = (int32_t)Get32(m + 5);
	uint32_t scale = Get32(m + 9), factor = Get32(m + 13);
	if (baseline < 0 || baseline > 1000000 || factor == 0 || scale == 0) return false;

	char name[CalNameLength];
	memcpy(name, m + 21, m[20]);
	name[m[20]] = 0;
	if (strlen(name) != m[20]) return false;

	uint8_t at = CalPlace(c, name, keep);
	c.Baseline = baseline;
	c.Crop[at].MoistScale = scale;
	c.Crop[at].Factor = factor;
	c.Crop[at].MoistOffset = (int16_t)Get16(m + 17);
	c.Crop[at].DelaySec = m[19];
	CalUse(c, at);
	return true;
}

// PGN 40005, module to app, once a second: calibrated values, and why the sensor drops out.
//   [0-1] 0x45 0x9C  [2-3] 'Y' 'F'  [4] format version, 1
//   [5]     flags: bit 0 no signal, bit 1 bridging a dropout, bit 2 moisture OK,
//           bit 3 calibration run on, bit 4 beam blocked now,
//           bit 5 / bit 6 a dropout began this second with the beam blocked / clear
//   [6-9]   mass flow uint32, mg/s, average of the last second
//   [10-11] moisture uint16, % x 100
//   [12-15] total mass uint32, kg x 100. Goes back to 0 past 42,949 t
//   [16-19] calibration run uint32, kg x 100
//   [20-21] check number of the calibration in use
//   [22-23] longest time blocked this second, ms
//   [24-25] shortest clear gap this second, ms. 65535 = none
//   [26]    byte sum
const int StatusMsgLen = 27;

struct ModuleStatus
{
	uint8_t Flags;
	double FlowKgs, Moisture, TotalKg, RunKg;
	uint16_t Check, LongestBlockedMs, ShortestGapMs;
};

inline uint32_t Hundredths(double kg)
{
	return (uint32_t)(uint64_t)(kg * 100.0 + 0.5);
}

inline void BuildStatusMsg(const ModuleStatus& s, uint8_t* m)
{
	m[0] = 0x45; m[1] = 0x9C; m[2] = 'Y'; m[3] = 'F'; m[4] = 1;
	m[5] = s.Flags;
	Put32(m + 6, (uint32_t)(s.FlowKgs * 1000000.0 + 0.5));
	Put16(m + 10, (uint16_t)(s.Moisture * 100.0 + 0.5));
	Put32(m + 12, Hundredths(s.TotalKg));
	Put32(m + 16, Hundredths(s.RunKg));
	Put16(m + 20, s.Check);
	Put16(m + 22, s.LongestBlockedMs);
	Put16(m + 24, s.ShortestGapMs);
	m[26] = ByteSum(m, 26);
}
