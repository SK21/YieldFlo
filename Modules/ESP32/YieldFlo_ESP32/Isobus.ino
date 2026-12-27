// ISOBUS: the module as a task controller (TC) client.
//
// Claims an address, uploads a device description and answers the TC's value requests with
// the calibrated values from Cal.ino. WiFi keeps running next to it, for the web page and
// the app. See "ISOBUS design notes.md".

static std::shared_ptr<isobus::TWAIPlugin> IsoCan;
static std::shared_ptr<isobus::InternalControlFunction> IsoModule;
static std::shared_ptr<isobus::PartneredControlFunction> IsoTC;
static std::shared_ptr<isobus::DiagnosticProtocol> IsoDiagnostics;
static std::shared_ptr<isobus::TaskControllerClient> IsoClient;
static std::shared_ptr<isobus::DeviceDescriptorObjectPool> IsoPool;

const uint16_t IsoElementYield = 1;

const uint16_t DdiMassFlow = 87;	// mg/s
const uint16_t DdiTotalMass = 90;	// kg
const uint16_t DdiMoisture = 99;	// ppm
const uint16_t DdiWorkState = 141;	// 0 off, 1 on. Only with a work switch
const uint16_t DdiDelay = 143;		// ms, negative: the crop was cut that long ago

uint32_t IsoAskedMs = 0;			// the TC last asked for the mass flow
bool IsoAsked = false;

// The library sends a value "on change" from 0 on, so "off" would never be told. It is sent
// once by hand when the TC first asks for changes.
bool IsoWorkAsked = false;
bool IsoWorkTold = false;

// Average flow since the last value sent, so that the values add up to the total mass
double IsoFlowKg = 0;
uint32_t IsoFlowMs = 0;

static double IsoFlow()
{
	double kg = Totals.TotalKg - IsoFlowKg;
	uint32_t ms = Totals.TotalMs - IsoFlowMs;
	IsoFlowKg = Totals.TotalKg;
	IsoFlowMs = Totals.TotalMs;
	return ms > 0 && ms <= 3000 && kg >= 0 ? kg * 1000.0 / ms : Totals.Flow;
}

// False = nothing is sent. Task data has no value for "fault", so the gap is the message.
// The total mass doesn't count up in a fault, so it can always be sent.
static bool IsoValue(uint16_t element, uint16_t ddi, int32_t& value, void*)
{
	if (element != IsoElementYield) return false;
	switch (ddi)
	{
	case DdiMassFlow:
	{
		IsoAskedMs = millis();
		IsoAsked = true;
		double flow = IsoFlow();
		if (Totals.Fault) return false;
		value = (int32_t)lround(flow * 1000000.0);
		return true;
	}
	case DdiMoisture:
		if (Totals.Fault || !ADSFresh()) return false;
		value = (int32_t)lround(MoisturePercent(MoistureReading, Cal) * 10000.0);
		return true;
	case DdiTotalMass:
		value = (int32_t)Totals.TotalKg;
		return true;
	case DdiDelay:
		value = -1000 * (int32_t)Cal.Crop[Cal.Active].DelaySec;
		return true;
	case DdiWorkState:
		IsoWorkAsked = true;
		value = WorkSwitchOn ? 1 : 0;
		return MDL.UseWorkSwitch;
	}
	return false;
}

// What a TC gets when it asks for "the default set"
static bool IsoDefaults(uint16_t element, uint16_t ddi, isobus::TaskControllerClient::DefaultProcessDataSettings& settings, void*)
{
	if (element != IsoElementYield) return false;
	if (ddi == DdiDelay || ddi == DdiWorkState)
	{
		settings.enableChangeThresholdTrigger = true;
		settings.changeThreshold = 1;
	}
	else
	{
		settings.enableTimeTrigger = true;
		settings.timeTriggerInterval_ms = 1000;
	}
	return true;
}

static void ConfigureIsoClient()
{
	IsoPool->set_task_controller_compatibility_level(4);	// the newest. The client lowers it for an older TC
	IsoClient->configure(IsoPool, 1, 0, 0, true, false, false, false, false);
}

void StartIsobus()
{
	// the plugin keeps pointers to these
	static twai_general_config_t General = TWAI_GENERAL_CONFIG_DEFAULT(
		(gpio_num_t)MDL.CanTxPin, (gpio_num_t)MDL.CanRxPin, TWAI_MODE_NORMAL);
	static twai_timing_config_t Timing = TWAI_TIMING_CONFIG_250KBITS();
	static twai_filter_config_t Filter = TWAI_FILTER_CONFIG_ACCEPT_ALL();
	General.rx_queue_len = 64;
	General.tx_queue_len = 32;

	// no waiting: loop() also runs the web server and the sensor
	IsoCan = std::make_shared<isobus::TWAIPlugin>(&General, &Timing, &Filter, 0, 0);
	isobus::CANHardwareInterface::set_number_of_can_channels(1);
	isobus::CANHardwareInterface::assign_can_channel_frame_handler(0, IsoCan);
	isobus::CANHardwareInterface::start();

	uint64_t Mac = ESP.getEfuseMac();		// byte 0 is the maker's first byte
	uint32_t Identity = ((uint32_t)((Mac >> 24) & 0x1F) << 16)
		| ((uint32_t)((Mac >> 32) & 0xFF) << 8) | (uint32_t)((Mac >> 40) & 0xFF);

	isobus::NAME Name(0);
	Name.set_arbitrary_address_capable(true);
	Name.set_industry_group(2);			// agriculture
	Name.set_device_class(7);			// harvester
	Name.set_function_code(255);		// not settled
	Name.set_identity_number(Identity);
	Name.set_manufacturer_code(1407);	// Open-Agriculture
	IsoModule = isobus::CANNetworkManager::CANNetwork.create_internal_control_function(Name, 0);

	IsoDiagnostics = std::make_shared<isobus::DiagnosticProtocol>(IsoModule);
	IsoDiagnostics->initialize();
	IsoDiagnostics->set_product_identification_brand("YieldFlo");
	IsoDiagnostics->set_product_identification_model(InoDescription);
	IsoDiagnostics->set_software_id_field(0, String(InoID).c_str());

	const isobus::NAMEFilter IsTC(isobus::NAME::NAMEParameters::FunctionCode,
		static_cast<std::uint8_t>(isobus::NAME::Function::TaskController));
	IsoTC = isobus::CANNetworkManager::CANNetwork.create_partnered_control_function(0, { IsTC });

	// One device with one yield element and no sections. The device element has to be number 0.
	// Give it another structure label ("YF2") whenever it changes: a TC keeps the old one by it.
	using namespace isobus::task_controller_object;
	const uint8_t Measured = static_cast<uint8_t>(DeviceProcessDataObject::PropertiesBit::MemberOfDefaultSet);
	const uint8_t ByTime = static_cast<uint8_t>(DeviceProcessDataObject::AvailableTriggerMethods::TimeInterval);
	const uint8_t OnChange = static_cast<uint8_t>(DeviceProcessDataObject::AvailableTriggerMethods::OnChange);
	const uint8_t Total = static_cast<uint8_t>(DeviceProcessDataObject::AvailableTriggerMethods::Total);

	IsoPool = std::make_shared<isobus::DeviceDescriptorObjectPool>();
	IsoPool->add_device(InoDescription, String(InoID).c_str(), String(Identity).c_str(), MDL.UseWorkSwitch ? "YF2W" : "YF2",
		{ 'e', 'n', 0x50, 0x00, 0x55, 0x55, 0xFF }, {}, IsoModule->get_NAME().get_full_name());
	IsoPool->add_device_element("YieldFlo", 0, 0, DeviceElementObject::Type::Device, 100);
	IsoPool->add_device_element("Yield", IsoElementYield, 100, DeviceElementObject::Type::Function, 110);
	IsoPool->add_device_process_data("Mass flow", DdiMassFlow, isobus::NULL_OBJECT_ID, Measured, ByTime, 101);
	IsoPool->add_device_process_data("Moisture", DdiMoisture, isobus::NULL_OBJECT_ID, Measured, ByTime, 102);
	IsoPool->add_device_process_data("Total mass", DdiTotalMass, isobus::NULL_OBJECT_ID, Measured, ByTime | Total, 103);
	IsoPool->add_device_process_data("Delay", DdiDelay, isobus::NULL_OBJECT_ID, Measured, OnChange, 104);
	// not settable: AOG-TC would take that as section control
	if (MDL.UseWorkSwitch) IsoPool->add_device_process_data("Work state", DdiWorkState, isobus::NULL_OBJECT_ID, Measured, OnChange, 105);
	auto Yield = std::static_pointer_cast<DeviceElementObject>(IsoPool->get_object_by_id(110));
	for (uint16_t id = 101; id <= (MDL.UseWorkSwitch ? 105 : 104); id++) Yield->add_reference_to_child_object(id);

	IsoClient = std::make_shared<isobus::TaskControllerClient>(IsoTC, IsoModule, nullptr);
	IsoClient->add_request_value_callback(IsoValue, nullptr);
	IsoClient->add_default_process_data_requested_callback(IsoDefaults, nullptr);
	ConfigureIsoClient();
	IsoClient->initialize(false);

	Serial.println("ISOBUS started.");
}

// The library doesn't bring the controller back after Bus Off (wires shorted, wrong speed)
static void CheckIsoBus()
{
	static uint32_t Last = 0;
	if (millis() - Last < 1000) return;
	Last = millis();

	twai_status_info_t st;
	if (twai_get_status_info(&st) != ESP_OK) return;
	if (st.state == TWAI_STATE_BUS_OFF) twai_initiate_recovery();
	else if (st.state == TWAI_STATE_STOPPED) twai_start();
}

// Comp enabled but not wired: nothing is measured. The only sensor fault that can be told
// apart from an elevator that stands still, so the only one reported as a trouble code.
static void ReportIsoFault()
{
	static const isobus::DiagnosticProtocol::DiagnosticTroubleCode NoComp(520192,	// first number free for makers
		isobus::DiagnosticProtocol::FailureModeIdentifier::DataErratic, isobus::DiagnosticProtocol::LampStatus::AmberWarningLampSolid);
	static bool Reported = false;
	static uint32_t SeenMs = 0;

	if (CompFault) SeenMs = millis();
	bool Active = CompFault || (Reported && millis() - SeenMs < 5000);		// CompFault can flicker
	if (Active == Reported) return;
	Reported = Active;
	IsoDiagnostics->set_diagnostic_trouble_code_active(NoComp, Active);
	if (!Active)
	{
		// the library only falls silent then: tell once that no code is active (DM1)
		const uint8_t None[8] = { 0xFF, 0xFF, 0, 0, 0, 0, 0xFF, 0xFF };
		isobus::CANNetworkManager::CANNetwork.send_can_message(0xFECA, None, 8, IsoModule, nullptr);
	}
}

// The library stays with the last TC until that one has missed two requests for its address. A new
// TC sends its own so close together that they count as one, and was ignored until a restart.
static void FindIsoTC()
{
	static uint32_t Last = 0;
	if (millis() - Last < 10000 || !IsoModule->get_address_valid()) return;
	Last = millis();
	// from "no address" (0xFE), or the library takes it for another device on our own address
	isobus::CANMessageFrame Request = {};
	Request.channel = 0;
	Request.identifier = 0x18EAFFFE;
	Request.isExtendedFrame = true;
	Request.dataLength = 3;
	Request.data[0] = 0x00;		// PGN 0xEE00, address claimed
	Request.data[1] = 0xEE;
	Request.data[2] = 0x00;
	isobus::CANHardwareInterface::transmit_can_frame(Request);
}

// The library makes the description once, for the version of the first TC, and sends the same one to
// the next TC, which can't read it if its version differs. Start clean with each TC.
static void CheckIsoTC()
{
	static bool WasConnected = false;
	static uint64_t LastTC = 0;
	bool Connected = IsoClient->get_is_connected();
	uint64_t TC = IsoTC->get_NAME().get_full_name();
	if (!Connected && (WasConnected || (LastTC != 0 && TC != LastTC)))
	{
		IsoClient->restart();
		ConfigureIsoClient();
	}
	WasConnected = Connected;
	LastTC = TC;
}

void ServiceIsobus()
{
	CheckIsoBus();
	ReportIsoFault();
	isobus::CANHardwareInterface::update();
	IsoDiagnostics->update();
	IsoClient->update();
	CheckIsoTC();

	if (!IsoClient->get_is_connected())
	{
		IsoWorkAsked = IsoWorkTold = false;
		FindIsoTC();
	}
	else if (IsoWorkAsked && !IsoWorkTold)
	{
		IsoWorkTold = true;
		IsoClient->on_value_changed_trigger(IsoElementYield, DdiWorkState);
	}
}

// For the web page
// The CAN controller's own account, for when nothing connects:
//   waiting grows, no errors = the bus is always busy, or RX is stuck
//   send errors at 128       = messages go out and nobody answers
//   bus errors climb         = wiring or bit rate
String IsobusBusStatus()
{
	twai_status_info_t st;
	if (twai_get_status_info(&st) != ESP_OK) return "CAN: not started";
	String s = "CAN: ";
	s += st.state == TWAI_STATE_RUNNING ? "running" : st.state == TWAI_STATE_BUS_OFF ? "bus off" : "stopped";
	s += ", waiting " + String((uint32_t)st.msgs_to_tx);
	s += ", send errors " + String((uint32_t)st.tx_error_counter);
	s += ", receive errors " + String((uint32_t)st.rx_error_counter);
	s += ", bus errors " + String((uint32_t)st.bus_error_count);
	return s;
}

String IsobusStatus()
{
	if (!IsoClient) return "ISOBUS not started";
	if (!IsoClient->get_is_connected()) return "No task controller connected";
	if (IsoAsked && millis() - IsoAskedMs < 5000) return "Task controller connected, reads the yield";
	return "Task controller connected, doesn't ask for the yield";
}
