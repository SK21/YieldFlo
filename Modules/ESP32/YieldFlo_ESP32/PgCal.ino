// Calibration page: crop, baseline, factor, moisture, calibration run. See Cal.ino.
// Every button is its own small form, so nothing is saved that wasn't asked for.

static String CalForm(const char* act)
{
    return String("<form method=post action='/cal'><input type=hidden name=act value='") + act + "'>";
}

static String CalButton(const char* text)
{
    return String("<p><input class='button-72' type='submit' value='") + text + "'></p>";
}

static String CalRow(const char* label, const String& cell)
{
    return String("<tr><td class='label-col'>") + label + "</td><td class='input-col'><div class='control-width'>" + cell + "</div></td></tr>";
}

static String CalInput(const char* name, const String& value)
{
    return String("<input class='InputCell' name='") + name + "' inputmode='decimal' value='" + value + "'>";
}

String GetPageCal(const String& message)
{
    const CropCal& a = Cal.Crop[Cal.Active];
    const char* table = "<table class='center'>";

    String st = "<HTML><head><META content='text/html; charset=utf-8' http-equiv=Content-Type>";
    st += "<meta name='viewport' content='width=device-width, initial-scale=1.0'>";
    st += "<title>YieldFlo Calibration</title>";
    st += GetPageStyle();
    st += "</head><BODY><h1>Calibration</h1>";
    // Stays at the top of the screen, because the page can be scrolled down
    st += "<style>.bar{position:fixed;top:0;left:0;right:0;text-align:center;font-size:24px;font-weight:bold;color:#fff;background:#391f5b}"
          ".bar div{padding:14px 10px}.bar div:empty{padding:0}</style>";
    st += "<div class=bar><div id=msg>" + HtmlEscape(message) + "</div><div id=changed></div></div>";
    if (AppHasCal()) st += "<p class='status'>The YieldFlo app is connected and sets the calibration. Change it there.</p>";

    st += table;
    st += CalRow("Flow", "<span id=flow></span>");
    st += CalRow("Moisture", "<span id=moist></span>");
    st += CalRow("Total", "<span id=total></span>");
    st += "</table><hr>";

    // Crop
    st += "<h1 class='subhead'>Crop</h1>";
    st += CalForm("use") + table;
    String list = "<select class='InputCell' name='crop'>";
    for (uint8_t i = 0; i < CalCrops; i++)
    {
        if (Cal.Crop[i].Name[0] == 0) continue;
        list += "<option value='" + String(i) + "'" + (i == Cal.Active ? " selected" : "") + ">" + HtmlEscape(Cal.Crop[i].Name) + "</option>";
    }
    st += CalRow("Crop", list + "</select>") + "</table>" + CalButton("Use") + "</form>";
    st += CalForm("add") + table + CalRow("New crop", "<input class='InputCell' name='name' maxlength='31'>") + "</table>" + CalButton("Add") + "</form><hr>";

    // Values
    st += "<h1 class='subhead'>" + HtmlEscape(a.Name) + "</h1>";
    st += CalForm("values") + table;
    st += CalRow("Yield factor", CalInput("factor", String(a.Factor / 100000.0, 5)));
    st += CalRow("Moisture offset, %", CalInput("offset", String(a.MoistOffset / 100.0, 2)));
    st += CalRow("Moisture scale", CalInput("scale", String(a.MoistScale / 1000000.0, 6)));
    st += CalRow("Delay, s", CalInput("delay", String(a.DelaySec)));
    st += "<tr><td colspan='2'><div class='hint'>For all crops:</div></td></tr>";
    st += CalRow("Baseline", CalInput("baseline", String(Cal.Baseline / 1000000.0, 4)));
    st += "</table>" + CalButton("Save") + "</form>";

    // Baseline
    st += "<p class='status'>Beam blocked now: <span id=ratio></span></p>";
    st += "<div class='hint'>Run the elevator empty at harvest speed, then press Set Empty. It takes 10 seconds.</div>";
    st += CalForm("empty") + CalButton("Set Empty") + "</form><p class='status' id=empty></p><hr>";

    // Calibration run
    st += "<h1 class='subhead'>Calibration Run</h1>";
    st += "<p class='status'>" + HtmlEscape(Cal.Crop[RunCrop].Name) + ": <span id=run></span></p>";
    if (RunInterrupted && !AppHasCal())
    {
        st += "<p class='status'><b>The module restarted during this run. If grain was flowing then, some is missing: start a new run.</b></p>";
        if (!Totals.RunActive) st += CalForm("clear") + CalButton("Clear Run") + "</form>";
    }
    if (Totals.RunActive) st += CalForm("stop") + CalButton("Stop Run") + "</form>";
    else
    {
        st += CalForm("start") + CalButton("Start Run") + "</form>";
        if (Totals.RunUnits > 0)
        {
            st += CalForm("weight") + table;
            st += CalRow("Scale weight", CalInput("weight", ""));
            st += CalRow("Unit", "<select class='InputCell' name='unit'><option>kg</option><option>lb</option></select>");
            st += "</table>" + CalButton("Save New Factor") + "</form>";
        }
    }

    st += "<p><a href='/'>Back</a></p>";
    st += "<script>var S='" + CalState() + "';"
          "function busy(){var a=document.activeElement;return (a&&(a.tagName=='SELECT'||a.inputMode=='decimal'||a.name=='name'))||"
          "[...document.querySelectorAll('input')].some(e=>e.value!=e.defaultValue)||"
          "[...document.querySelectorAll('option')].some(o=>o.selected!=o.defaultSelected&&o.parentNode.name=='crop');}"
          // Back to where the user was after a button or a reload
          "try{scrollTo(0,sessionStorage.calY||0);sessionStorage.removeItem('calY');}catch(e){}"
          "function keep(){try{sessionStorage.calY=scrollY;}catch(e){}}"
          "document.addEventListener('submit',keep);"
          "setTimeout(()=>{document.getElementById('msg').textContent='';},8000);"
          "function g(){fetch('/caldata').then(r=>r.json()).then(d=>{"
          "function t(i,s){document.getElementById(i).textContent=s;}"
          "function w(k){return k.toFixed(1)+' kg ('+(k/0.453592).toFixed(0)+' lb)';}"
          "t('flow',d.signal?d.flow.toFixed(2)+' kg/s ('+(d.flow/0.453592).toFixed(2)+' lb/s)':'No signal');"
          "t('moist',d.moist<0?'-':d.moist.toFixed(1)+' %');t('total',w(d.total));t('run',w(d.run));"
          "t('ratio',d.ratio.toFixed(3)+' ('+(d.ratio*100).toFixed(1)+' %)');t('empty',d.empty);"
          // Not while something is being typed
          "if(d.state!=S){if(!busy()){keep();location.replace('/cal');return;}t('changed','The calibration has changed. Reload the page to see it.');}"
          "else t('changed','');"
          "}).catch(()=>{}).then(()=>setTimeout(g,1000));}g();</script>";
    st += "</BODY></HTML>";
    return st;
}
