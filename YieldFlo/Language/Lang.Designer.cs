// Strongly-typed resource accessor — matches the RC pattern exactly.
// ResourceManager.GetString("key", null) uses Thread.CurrentThread.CurrentUICulture,
// which is set at startup from the saved language setting.  MSBuild compiles each
// Lang.{culture}.resx into a satellite assembly ({culture}\YieldFlo.resources.dll)
// that ResourceManager finds automatically; missing keys fall back to English.
namespace YieldFlo.Language
{
    internal static class Lang
    {
        private static global::System.Resources.ResourceManager resourceMan;

        internal static global::System.Resources.ResourceManager ResourceManager
        {
            get
            {
                if (global::System.Object.ReferenceEquals(resourceMan, null))
                    resourceMan = new global::System.Resources.ResourceManager(
                        "YieldFlo.Language.Lang", typeof(Lang).Assembly);
                return resourceMan;
            }
        }

        private static string Get(string key) =>
            ResourceManager.GetString(key, null);

        // ── Common ───────────────────────────────────────────────────────────
        internal static string lgClose          => Get("lgClose");
        internal static string lgNew            => Get("lgNew");
        internal static string lgImport         => Get("lgImport");
        internal static string lgSelectAll      => Get("lgSelectAll");
        internal static string lgNoFieldsFound  => Get("lgNoFieldsFound");
        internal static string lgFieldsImported => Get("lgFieldsImported");
        internal static string lgAlreadyAdded   => Get("lgAlreadyAdded");
        internal static string lgSave           => Get("lgSave");
        internal static string lgDelete         => Get("lgDelete");
        internal static string lgLoad           => Get("lgLoad");
        internal static string lgResume         => Get("lgResume");
        internal static string lgYes            => Get("lgYes");
        internal static string lgNo             => Get("lgNo");
        internal static string lgOn             => Get("lgOn");
        internal static string lgOff            => Get("lgOff");
        internal static string lgRefresh        => Get("lgRefresh");
        internal static string lgNone           => Get("lgNone");
        internal static string lgName           => Get("lgName");
        internal static string lgCrop           => Get("lgCrop");
        internal static string lgHeader         => Get("lgHeader");
        internal static string lgProfile        => Get("lgProfile");
        internal static string lgField          => Get("lgField");
        internal static string lgOffset         => Get("lgOffset");
        internal static string lgScale          => Get("lgScale");
        internal static string lgAppReads       => Get("lgAppReads");
        internal static string lgMeter          => Get("lgMeter");
        internal static string lgCalculate      => Get("lgCalculate");
        internal static string lgLanguage       => Get("lgLanguage");
        internal static string lgRestart        => Get("lgRestart");
        internal static string lgLangNote       => Get("lgLangNote");

        // ── Form titles ──────────────────────────────────────────────────────
        internal static string lgTitleMenu        => Get("lgTitleMenu");
        internal static string lgTitleSettings    => Get("lgTitleSettings");
        internal static string lgTitleJobs        => Get("lgTitleJobs");
        internal static string lgTitleCrops       => Get("lgTitleCrops");
        internal static string lgTitleHeaders     => Get("lgTitleHeaders");
        internal static string lgTitleProfiles    => Get("lgTitleProfiles");
        internal static string lgTitleFields      => Get("lgTitleFields");
        internal static string lgTitleImportFields => Get("lgTitleImportFields");
        internal static string lgTitleYieldCal    => Get("lgTitleYieldCal");
        internal static string lgTitleMoistureCal => Get("lgTitleMoistureCal");
        internal static string lgTitleJobReport   => Get("lgTitleJobReport");
        internal static string lgTitleYieldMap    => Get("lgTitleYieldMap");
        internal static string lgTitleLanguage    => Get("lgTitleLanguage");

        // ── Main form ────────────────────────────────────────────────────────
        internal static string lgYield         => Get("lgYield");
        internal static string lgMoisture      => Get("lgMoisture");
        internal static string lgSpeed         => Get("lgSpeed");
        internal static string lgSensors       => Get("lgSensors");
        internal static string lgElevFlow      => Get("lgElevFlow");
        internal static string lgMoistureLabel => Get("lgMoistureLabel");
        internal static string lgGPS           => Get("lgGPS");
        internal static string lgModule        => Get("lgModule");
        internal static string lgNoActiveJob   => Get("lgNoActiveJob");
        internal static string lgJobStatusOn   => Get("lgJobStatusOn");
        internal static string lgJobStatusOff  => Get("lgJobStatusOff");
        internal static string lgJobSectionsOff => Get("lgJobSectionsOff");
        internal static string lgWorkSwitchOff => Get("lgWorkSwitchOff");
        internal static string lgDataWriteError => Get("lgDataWriteError");
        internal static string lgNoSensor       => Get("lgNoSensor");
        internal static string lgNoComp         => Get("lgNoComp");
        internal static string lgBaselineHigh       => Get("lgBaselineHigh");
        internal static string lgBaselineHighPrompt => Get("lgBaselineHighPrompt");
        internal static string lgSensorFault    => Get("lgSensorFault");
        internal static string lgCompFault      => Get("lgCompFault");
        internal static string lgSensorRestored => Get("lgSensorRestored");
        internal static string lgStopJobPrompt => Get("lgStopJobPrompt");
        internal static string lgStopJob       => Get("lgStopJob");
        internal static string lgMenu          => Get("lgMenu");
        internal static string lgStart         => Get("lgStart");
        internal static string lgPause         => Get("lgPause");
        internal static string lgStop          => Get("lgStop");
        internal static string lgExit          => Get("lgExit");

        // ── Menu form ────────────────────────────────────────────────────────
        internal static string lgReports => Get("lgReports");

        // ── Settings form ────────────────────────────────────────────────────
        internal static string lgUnits         => Get("lgUnits");
        internal static string lgImperial      => Get("lgImperial");
        internal static string lgMetric        => Get("lgMetric");
        internal static string lgTheme         => Get("lgTheme");
        internal static string lgDark          => Get("lgDark");
        internal static string lgLight         => Get("lgLight");
        internal static string lgModuleComm    => Get("lgModuleComm");
        internal static string lgWiFi          => Get("lgWiFi");
        internal static string lgWifiInfo      => Get("lgWifiInfo");
        internal static string lgCanDriver     => Get("lgCanDriver");
        internal static string lgComPort       => Get("lgComPort");
        internal static string lgResumeOnStart => Get("lgResumeOnStart");
        internal static string lgSettingsSaved => Get("lgSettingsSaved");

        // ── Yield Cal form ───────────────────────────────────────────────────
        internal static string lgProcessingDelay    => Get("lgProcessingDelay");
        internal static string lgSeconds            => Get("lgSeconds");
        internal static string lgSensorBaseline     => Get("lgSensorBaseline");
        internal static string lgBaselineNote       => Get("lgBaselineNote");
        internal static string lgSetBaseline        => Get("lgSetBaseline");
        internal static string lgBaselineNoModule   => Get("lgBaselineNoModule");
        internal static string lgNoise              => Get("lgNoise");
        internal static string lgPaddles            => Get("lgPaddles");
        internal static string lgBaselineSaved          => Get("lgBaselineSaved");
        internal static string lgYieldFactor        => Get("lgYieldFactor");
        internal static string lgFactorNote         => Get("lgFactorNote");
        internal static string lgCalibrationRun     => Get("lgCalibrationRun");
        internal static string lgStartRun           => Get("lgStartRun");
        internal static string lgStopRun            => Get("lgStopRun");
        internal static string lgMeasuredBlank      => Get("lgMeasuredBlank");
        internal static string lgActualWeight       => Get("lgActualWeight");
        internal static string lgCalibrationTip     => Get("lgCalibrationTip");
        internal static string lgCalSaved           => Get("lgCalSaved");
        internal static string lgPendingSave        => Get("lgPendingSave");
        internal static string lgEnterWeighedAmt    => Get("lgEnterWeighedAmt");
        internal static string lgNoMeasuredData     => Get("lgNoMeasuredData");
        internal static string lgNewFactorResult    => Get("lgNewFactorResult");
        internal static string lgFactorUpdated      => Get("lgFactorUpdated");
        internal static string lgSetBaselineConfirm => Get("lgSetBaselineConfirm");
        internal static string lgMeasuredMetric     => Get("lgMeasuredMetric");
        internal static string lgMeasuredImperial   => Get("lgMeasuredImperial");
        internal static string lgCalRunAt           => Get("lgCalRunAt");
        internal static string lgCalRunSince        => Get("lgCalRunSince");
        internal static string lgCalRunInterrupted  => Get("lgCalRunInterrupted");
        internal static string lgCalRunDiscard      => Get("lgCalRunDiscard");
        internal static string lgCalRunDiscardPrompt     => Get("lgCalRunDiscardPrompt");
        internal static string lgCalRunWrongCrop    => Get("lgCalRunWrongCrop");
        internal static string lgCalRunInterruptedTitle  => Get("lgCalRunInterruptedTitle");
        internal static string lgCalRunInterruptedPrompt => Get("lgCalRunInterruptedPrompt");

        // ── Whole Field Calibration tab ──────────────────────────────────────
        internal static string lgTabCalRun          => Get("lgTabCalRun");
        internal static string lgTabFieldCal        => Get("lgTabFieldCal");
        internal static string lgFieldWeightLabel   => Get("lgFieldWeightLabel");
        internal static string lgFieldJob           => Get("lgFieldJob");
        internal static string lgFieldCropMismatch  => Get("lgFieldCropMismatch");
        internal static string lgFieldNoJob         => Get("lgFieldNoJob");
        internal static string lgFieldRecordedImperial => Get("lgFieldRecordedImperial");
        internal static string lgFieldRecordedMetric   => Get("lgFieldRecordedMetric");
        internal static string lgFieldImplied       => Get("lgFieldImplied");
        internal static string lgFieldNoData        => Get("lgFieldNoData");
        internal static string lgFieldWrongCrop     => Get("lgFieldWrongCrop");
        internal static string lgFieldRecalcTitle   => Get("lgFieldRecalcTitle");
        internal static string lgFieldRecalcPrompt  => Get("lgFieldRecalcPrompt");
        internal static string lgFieldRecalcDone    => Get("lgFieldRecalcDone");

        // ── Moisture Cal form ────────────────────────────────────────────────
        internal static string lgMoistureSection    => Get("lgMoistureSection");
        internal static string lgPercentSavedToCrop => Get("lgPercentSavedToCrop");
        internal static string lgPercentPerCount    => Get("lgPercentPerCount");
        internal static string lgTemperatureSection => Get("lgTemperatureSection");
        internal static string lgDegCSavedToProfile => Get("lgDegCSavedToProfile");
        internal static string lgDegCPerCount       => Get("lgDegCPerCount");
        internal static string lgNoLiveMoistReading => Get("lgNoLiveMoistReading");
        internal static string lgNoLiveTempReading  => Get("lgNoLiveTempReading");
        internal static string lgSaved              => Get("lgSaved");

        // ── Jobs form ────────────────────────────────────────────────────────
        internal static string lgJobName           => Get("lgJobName");
        internal static string lgNotes             => Get("lgNotes");
        internal static string lgColJobName        => Get("lgColJobName");
        internal static string lgColStatus         => Get("lgColStatus");
        internal static string lgColDate           => Get("lgColDate");
        internal static string lgColAcres          => Get("lgColAcres");
        internal static string lgColField          => Get("lgColField");
        internal static string lgSelectCropFirst   => Get("lgSelectCropFirst");
        internal static string lgSelectHeaderFirst => Get("lgSelectHeaderFirst");
        internal static string lgSelectJobFirst    => Get("lgSelectJobFirst");
        internal static string lgEnterJobName      => Get("lgEnterJobName");
        internal static string lgMustHaveOneJob    => Get("lgMustHaveOneJob");
        internal static string lgDeleteJobPrompt   => Get("lgDeleteJobPrompt");
        internal static string lgSwitchJobPrompt   => Get("lgSwitchJobPrompt");
        internal static string lgCannotDeleteActiveJob => Get("lgCannotDeleteActiveJob");
        internal static string lgItemInUseByJob    => Get("lgItemInUseByJob");

        // ── Crops form ───────────────────────────────────────────────────────
        internal static string lgCategoryLabel    => Get("lgCategoryLabel");
        internal static string lgTestWeight       => Get("lgTestWeight");
        internal static string lgBushelWeight     => Get("lgBushelWeight");
        internal static string lgMktMoisture      => Get("lgMktMoisture");
        internal static string lgEnterCropName    => Get("lgEnterCropName");
        internal static string lgTestWeightRequired => Get("lgTestWeightRequired");
        internal static string lgMustHaveOneCrop  => Get("lgMustHaveOneCrop");
        internal static string lgDeleteCropPrompt => Get("lgDeleteCropPrompt");

        // ── Headers form ─────────────────────────────────────────────────────
        internal static string lgType               => Get("lgType");
        internal static string lgWidth              => Get("lgWidth");
        internal static string lgHeaderOffset       => Get("lgHeaderOffset");
        internal static string lgEnterHeaderName    => Get("lgEnterHeaderName");
        internal static string lgMustHaveOneHeader  => Get("lgMustHaveOneHeader");
        internal static string lgDeleteHeaderPrompt => Get("lgDeleteHeaderPrompt");

        // ── Profiles form ────────────────────────────────────────────────────
        internal static string lgCombineId           => Get("lgCombineId");
        internal static string lgEnterProfileName    => Get("lgEnterProfileName");
        internal static string lgMustHaveOneProfile  => Get("lgMustHaveOneProfile");
        internal static string lgDeleteProfilePrompt => Get("lgDeleteProfilePrompt");

        // ── Fields form ──────────────────────────────────────────────────────
        internal static string lgEnterFieldName    => Get("lgEnterFieldName");
        internal static string lgDeleteFieldPrompt => Get("lgDeleteFieldPrompt");

        // ── Job Report form ──────────────────────────────────────────────────
        internal static string lgJobReport    => Get("lgJobReport");
        internal static string lgPrint        => Get("lgPrint");
        internal static string lgRecalcMap       => Get("lgRecalcMap");
        internal static string lgRecalcMapPrompt => Get("lgRecalcMapPrompt");
        internal static string lgFieldColon   => Get("lgFieldColon");
        internal static string lgAreaColon    => Get("lgAreaColon");
        internal static string lgTotalColon   => Get("lgTotalColon");
        internal static string lgAvgYield     => Get("lgAvgYield");
        internal static string lgAvgMoisture  => Get("lgAvgMoisture");
        internal static string lgDataPoints   => Get("lgDataPoints");
        internal static string lgExportCsv    => Get("lgExportCsv");
        internal static string lgExportFailed => Get("lgExportFailed");
        internal static string lgExported     => Get("lgExported");

        // ── Yield Map ────────────────────────────────────────────────────────
        internal static string lgLow    => Get("lgLow");
        internal static string lgHigh   => Get("lgHigh");
        internal static string lgNoJobs => Get("lgNoJobs");

        // ── Added in Bulgarian branch (previously hard-coded texts) ─────────────
        internal static string lgConfirm                => Get("lgConfirm");
        internal static string lgInfo                   => Get("lgInfo");
        internal static string lgEnterValue             => Get("lgEnterValue");
        internal static string lgEnterText              => Get("lgEnterText");
        internal static string lgMinMax                 => Get("lgMinMax");
        internal static string lgCsvFilter              => Get("lgCsvFilter");
        internal static string lgPngFilter              => Get("lgPngFilter");
        internal static string lgPdfFilter              => Get("lgPdfFilter");
        internal static string lgXpsFilter              => Get("lgXpsFilter");
        internal static string lgPerHour                => Get("lgPerHour");
        internal static string lgPerSecond              => Get("lgPerSecond");

        // ── Metric unit symbols ──────────────────────────────────────────────
        internal static string lgUnitHa                 => Get("lgUnitHa");
        internal static string lgUnitT                  => Get("lgUnitT");
        internal static string lgUnitTHa                => Get("lgUnitTHa");
        internal static string lgUnitKmh                => Get("lgUnitKmh");
        internal static string lgUnitKgHl               => Get("lgUnitKgHl");
        internal static string lgUnitKg                 => Get("lgUnitKg");
        internal static string lgUnitM                  => Get("lgUnitM");
        internal static string lgModuleUdpFailed        => Get("lgModuleUdpFailed");
        internal static string lgAogUdpFailed           => Get("lgAogUdpFailed");
        internal static string lgCouldNotStart          => Get("lgCouldNotStart");
        internal static string lgFatalError             => Get("lgFatalError");
        internal static string lgConfirmExit            => Get("lgConfirmExit");
        internal static string lgCanFailed              => Get("lgCanFailed");
        internal static string lgDefaultProfile         => Get("lgDefaultProfile");
        internal static string lgDefaultCombine         => Get("lgDefaultCombine");
        internal static string lgDefaultHeader          => Get("lgDefaultHeader");
        internal static string lgCropWheat              => Get("lgCropWheat");
        internal static string lgCropCanola             => Get("lgCropCanola");
        internal static string lgCropCorn               => Get("lgCropCorn");
        internal static string lgCropBarley             => Get("lgCropBarley");
        internal static string lgCropFlax             => Get("lgCropFlax");
        internal static string lgCropLentils             => Get("lgCropLentils");
        internal static string lgCropOats             => Get("lgCropOats");
        internal static string lgCropPeas             => Get("lgCropPeas");
        internal static string lgCropSorghum             => Get("lgCropSorghum");
        internal static string lgCropSoybeans             => Get("lgCropSoybeans");
        internal static string lgCatCereal              => Get("lgCatCereal");
        internal static string lgCatOilSeed             => Get("lgCatOilSeed");
        internal static string lgCatCorn                => Get("lgCatCorn");
        internal static string lgCatPulse               => Get("lgCatPulse");
        internal static string lgCatOther               => Get("lgCatOther");
        internal static string lgHdrDraper              => Get("lgHdrDraper");
        internal static string lgHdrAuger               => Get("lgHdrAuger");
        internal static string lgHdrCorn                => Get("lgHdrCorn");
        internal static string lgStatusNew              => Get("lgStatusNew");
        internal static string lgStatusActive           => Get("lgStatusActive");
        internal static string lgStatusComplete         => Get("lgStatusComplete");
        internal static string lgActiveJob              => Get("lgActiveJob");
        internal static string lgAdapterColon           => Get("lgAdapterColon");
        internal static string lgFirmwareColon          => Get("lgFirmwareColon");
        internal static string lgConnected              => Get("lgConnected");
        internal static string lgNotConnected           => Get("lgNotConnected");
        internal static string lgCommChangedRestart     => Get("lgCommChangedRestart");
        internal static string lgRestartRequired        => Get("lgRestartRequired");
        internal static string lgCalibrationHint        => Get("lgCalibrationHint");
        internal static string lgCalibrationRunShort    => Get("lgCalibrationRunShort");
        internal static string lgNumProcessingDelay     => Get("lgNumProcessingDelay");
        internal static string lgNumSensorBaseline      => Get("lgNumSensorBaseline");
        internal static string lgNumYieldFactor         => Get("lgNumYieldFactor");
        internal static string lgNumActualWeight        => Get("lgNumActualWeight");
        internal static string lgNumMeterReading        => Get("lgNumMeterReading");
        internal static string lgNumMoistOffset         => Get("lgNumMoistOffset");
        internal static string lgNumMoistScale          => Get("lgNumMoistScale");
        internal static string lgNumMeterTemp           => Get("lgNumMeterTemp");
        internal static string lgNumTempOffset          => Get("lgNumTempOffset");
        internal static string lgNumTempScale           => Get("lgNumTempScale");
        internal static string lgKbCropName             => Get("lgKbCropName");
        internal static string lgNumTestWeight          => Get("lgNumTestWeight");
        internal static string lgNumMarketMoisture      => Get("lgNumMarketMoisture");
        internal static string lgKbFieldName            => Get("lgKbFieldName");
        internal static string lgKbHeaderName           => Get("lgKbHeaderName");
        internal static string lgNumHeaderWidth         => Get("lgNumHeaderWidth");
        internal static string lgNumAheadOfPivot        => Get("lgNumAheadOfPivot");
        internal static string lgKbJobName              => Get("lgKbJobName");
        internal static string lgKbNotes                => Get("lgKbNotes");
        internal static string lgJobNamePrefix          => Get("lgJobNamePrefix");
        internal static string lgKbProfileName          => Get("lgKbProfileName");
        internal static string lgKbCombineId            => Get("lgKbCombineId");
        internal static string lgJobColon               => Get("lgJobColon");
        internal static string lgDateColon              => Get("lgDateColon");
        internal static string lgGpsSource              => Get("lgGpsSource");
        internal static string lgGpsSerial              => Get("lgGpsSerial");
        internal static string lgBaudRate               => Get("lgBaudRate");
        internal static string lgGpsNoData              => Get("lgGpsNoData");
        internal static string lgGpsNoFix               => Get("lgGpsNoFix");
        internal static string lgGpsNoSpeed             => Get("lgGpsNoSpeed");
        internal static string lgGpsPortInUse           => Get("lgGpsPortInUse");
        internal static string lgMetricConvertFailed    => Get("lgMetricConvertFailed");
        internal static string lgPressStart             => Get("lgPressStart");
        internal static string lgOtherField             => Get("lgOtherField");
        internal static string lgSensorBlocked          => Get("lgSensorBlocked");
        internal static string lgSensorWarning          => Get("lgSensorWarning");
        internal static string lgTitleImportJobs        => Get("lgTitleImportJobs");
        internal static string lgImportPickFile         => Get("lgImportPickFile");
        internal static string lgImportSameFile         => Get("lgImportSameFile");
        internal static string lgImportNotYieldFlo      => Get("lgImportNotYieldFlo");
        internal static string lgImportFailed           => Get("lgImportFailed");
        internal static string lgImportedNoLoad         => Get("lgImportedNoLoad");
        internal static string lgImportFrom             => Get("lgImportFrom");
        internal static string lgAllYears               => Get("lgAllYears");
        internal static string lgSelectNone             => Get("lgSelectNone");
        internal static string lgColCrop                => Get("lgColCrop");
        internal static string lgImportChanged          => Get("lgImportChanged");
        internal static string lgImportImported         => Get("lgImportImported");
        internal static string lgImportExisting         => Get("lgImportExisting");
        internal static string lgImportRejected         => Get("lgImportRejected");
        internal static string lgImportNoData           => Get("lgImportNoData");
        internal static string lgImportNoneTicked       => Get("lgImportNoneTicked");
        internal static string lgImportPrompt           => Get("lgImportPrompt");
        internal static string lgImportReplaceWarning   => Get("lgImportReplaceWarning");
        internal static string lgImportDone             => Get("lgImportDone");
        internal static string lgScaleWeights           => Get("lgScaleWeights");
        internal static string lgColRecorded            => Get("lgColRecorded");
        internal static string lgColScale               => Get("lgColScale");
        internal static string lgColFactor              => Get("lgColFactor");
        internal static string lgScaleCorrected         => Get("lgScaleCorrected");
        internal static string lgScaleHint              => Get("lgScaleHint");
        internal static string lgScaleHintUnits         => Get("lgScaleHintUnits");
        internal static string lgScaleFactor            => Get("lgScaleFactor");
        internal static string lgScaleApplyPrompt       => Get("lgScaleApplyPrompt");
        internal static string lgScaleNoneTicked        => Get("lgScaleNoneTicked");
        internal static string lgScaleNoFactor          => Get("lgScaleNoFactor");
        internal static string lgScaleNoReadings        => Get("lgScaleNoReadings");
        internal static string lgScaleRestorePrompt     => Get("lgScaleRestorePrompt");
        internal static string lgScaleDone              => Get("lgScaleDone");
        internal static string lgSplitJob               => Get("lgSplitJob");
        internal static string lgSplit                  => Get("lgSplit");
        internal static string lgJoinBack               => Get("lgJoinBack");
        internal static string lgColTime                => Get("lgColTime");
        internal static string lgSplitNewJob            => Get("lgSplitNewJob");
        internal static string lgSplitSeparate          => Get("lgSplitSeparate");
        internal static string lgSplitHint              => Get("lgSplitHint");
        internal static string lgSplitMapAll           => Get("lgSplitMapAll");
        internal static string lgSplitOnePart           => Get("lgSplitOnePart");
        internal static string lgSplitMoves             => Get("lgSplitMoves");
        internal static string lgSplitActive            => Get("lgSplitActive");
        internal static string lgSplitPrompt            => Get("lgSplitPrompt");
        internal static string lgSplitScaleGone         => Get("lgSplitScaleGone");
        internal static string lgSplitRecalc            => Get("lgSplitRecalc");
        internal static string lgJoinPrompt             => Get("lgJoinPrompt");
        internal static string lgSplitImportWarning     => Get("lgSplitImportWarning");
        internal static string lgNoCalPrompt            => Get("lgNoCalPrompt");
        internal static string lgNoCalActive            => Get("lgNoCalActive");
        internal static string lgGroupJobs              => Get("lgGroupJobs");
        internal static string lgGroup                  => Get("lgGroup");
        internal static string lgUngroup                => Get("lgUngroup");
        internal static string lgColGroup               => Get("lgColGroup");
        internal static string lgColJobs                => Get("lgColJobs");
        internal static string lgColCombine             => Get("lgColCombine");
        internal static string lgGroupName              => Get("lgGroupName");
        internal static string lgGroupNew               => Get("lgGroupNew");
        internal static string lgGroupGrouped           => Get("lgGroupGrouped");
        internal static string lgGroupSuggested         => Get("lgGroupSuggested");
        internal static string lgGroupHint              => Get("lgGroupHint");
        internal static string lgGroupTicked            => Get("lgGroupTicked");
        internal static string lgGroupCount             => Get("lgGroupCount");
        internal static string lgGroupTwice              => Get("lgGroupTwice");
        internal static string lgGroupFar               => Get("lgGroupFar");
        internal static string lgGroupFarAsk            => Get("lgGroupFarAsk");
        internal static string lgApply                  => Get("lgApply");
    }
}
