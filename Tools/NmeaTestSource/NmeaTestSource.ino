// Test GPS for YieldFlo's Serial (NMEA) source. Runs on an Uno, D1 mini or ESP32
// connected to the PC by USB: a combine driving up and down a field, turning at each end.
// In YieldFlo: Menu > Comm > GPS, Serial (NMEA), this board's COM port, 19200 baud.
//
// On an Uno a double is only a float and snprintf has no %f, so the position is held in
// whole units of 0.0000001 minute and decimals are printed as whole numbers.

const long Baud = 38400;
const int UpdatesPerSecond = 5;
const double SpeedKmh = 6.0;
const double PassLengthM = 200.0;
const double PassSpacingM = 9.0;	// header width: passes just touch
const int StartLat = 51;			// whole degrees
const int StartLon = -105;

const long UnitsPerMinute = 10000000;
const double UnitsPerMetre = 60.0 * UnitsPerMinute / 111320.0;	// north

long Pass = 0;
double AlongM = 0;		// along this pass and the turn after it
uint32_t LastMs = 0;

void SendSentence(const char* body)
{
	uint8_t sum = 0;
	for (const char* p = body; *p; p++) sum ^= (uint8_t)*p;
	char tail[8];
	snprintf(tail, sizeof(tail), "*%02X\r\n", sum);
	Serial.print('$');
	Serial.print(body);
	Serial.print(tail);
}

// Position in metres north and east of the start, and the heading. Each pass is a
// straight run and then a half circle onto the next one.
void Route(double& north, double& east, double& heading)
{
	const double radius = PassSpacingM / 2;
	bool up = (Pass % 2 == 0);

	if (AlongM < PassLengthM)
	{
		north = up ? AlongM : PassLengthM - AlongM;
		east = Pass * PassSpacingM;
		heading = up ? 0 : 180;
	}
	else
	{
		double angle = (AlongM - PassLengthM) / radius;
		north = up ? PassLengthM + radius * sin(angle) : -radius * sin(angle);
		east = Pass * PassSpacingM + radius * (1 - cos(angle));
		heading = up ? angle * 180 / PI : 180 - angle * 180 / PI;
	}
}

// Degrees and minutes as ddmm.mmmmmmm. Returns true if negative (south or west).
bool AngleText(char* text, size_t size, const char* degreesFormat, int startDegrees, double offsetUnits)
{
	int64_t units = (int64_t)startDegrees * 60 * UnitsPerMinute + (int64_t)offsetUnits;
	bool negative = units < 0;
	if (negative) units = -units;
	int degrees = (int)(units / (60 * UnitsPerMinute));
	long rest = (long)(units % (60 * UnitsPerMinute));

	int n = snprintf(text, size, degreesFormat, degrees);
	snprintf(text + n, size - n, "%02d.%07ld", (int)(rest / UnitsPerMinute), rest % UnitsPerMinute);
	return negative;
}

void SendPosition()
{
	double north, east, heading;
	Route(north, east, heading);

	char latText[16], lonText[16], body[100];
	bool south = AngleText(latText, sizeof(latText), "%02d", StartLat, north * UnitsPerMetre);
	bool west = AngleText(lonText, sizeof(lonText), "%03d", StartLon, east * UnitsPerMetre / cos(StartLat * PI / 180));

	uint32_t ms = millis();
	uint32_t s = ms / 1000;
	char time[12];
	snprintf(time, sizeof(time), "%02d%02d%02d.%02d", (int)(s / 3600 % 24), (int)(s / 60 % 60), (int)(s % 60), (int)(ms % 1000 / 10));

	int course = (int)(heading * 10 + 0.5);			// tenths
	int knots = (int)(SpeedKmh / 1.852 * 100 + 0.5);	// hundredths
	int kmh = (int)(SpeedKmh * 100 + 0.5);
	snprintf(body, sizeof(body), "GNVTG,%d.%d,T,,M,%d.%02d,N,%d.%02d,K,R",
		course / 10, course % 10, knots / 100, knots % 100, kmh / 100, kmh % 100);
	SendSentence(body);
	snprintf(body, sizeof(body), "GNGGA,%s,%s,%c,%s,%c,4,12,0.8,550.0,M,-20.0,M,1.0,0001",
		time, latText, south ? 'S' : 'N', lonText, west ? 'W' : 'E');
	SendSentence(body);
}

void setup()
{
	Serial.begin(Baud);
	LastMs = millis();
}

void loop()
{
	const uint32_t interval = 1000 / UpdatesPerSecond;
	if (millis() - LastMs >= interval)
	{
		LastMs += interval;
		AlongM += SpeedKmh / 3.6 * interval / 1000.0;
		const double passAndTurn = PassLengthM + PI * PassSpacingM / 2;
		if (AlongM >= passAndTurn)
		{
			AlongM -= passAndTurn;
			Pass++;
		}
		SendPosition();
	}
}
