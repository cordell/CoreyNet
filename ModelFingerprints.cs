using System.Text.RegularExpressions;
namespace CoreyNet;

public static class ModelFingerprints {
    // Context is required for ambiguous model tokens. InferModel is enabled
    // only for recognizable hardware families, never generic role names.
    public sealed record Rule(string Pattern, string Type, bool InferModel=false, string Context="") {
        public Regex Regex {get;} = new(Pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50));
        public string[] Tokens(string value) {
            try { return Regex.Matches(value).Select(m=>m.Value).Distinct(StringComparer.OrdinalIgnoreCase).Take(16).ToArray(); }
            catch(RegexMatchTimeoutException) {return Array.Empty<string>();}
        }
    }
    public static IReadOnlyList<Rule> Rules {get;}=new Rule[]{
        new(@"\bmxa[- ]?(?:910|920|925|710|310)\b","Microphone",true),
        new(@"\bp300\b","Audio DSP",true),
        new(@"\b(?:core[- ]?(?:nano|24f|110f|8[- ]?flex|510i|610))\b","Audio DSP",true),
        new(@"\bnv[- ]?(?:32[- ]?h|21[- ]?hu)\b","AV-over-IP endpoint",true),
        new(@"\bnc[- ]?\d+x\d+\b","Camera",true),
        new(@"\bptz[- ]?ip\b","Camera",true),
        new(@"\bqio[- ]?[a-z]+\d+[a-z0-9]*\b","Q-SYS I/O expander",true),
        new(@"\bqio\b","Q-SYS I/O expander"),
        new(@"\bi[- /]?o[- ]?8[- ]?flex\b","Audio I/O",true),
        new(@"\b(?:dmp[- ]?(?:64|128)(?:[- ]?plus)?)\b","Audio DSP",true),
        new(@"\btesira[- ]?(?:fort[eé](?:[- ]?x[- ]?(?:400|800|1600))?|x[- ]?(?:400|800|1600)|server(?:[- ]?io)?)\b","Audio DSP",true),
        new(@"\bserver[- ]?io\b","Audio DSP",true,@"\b(?:biamp|tesira)\b"),
        new(@"\bex[- ]?(?:io|in|out|aec|ubt|mod)\b","Audio I/O",true,@"\b(?:biamp|tesira)\b"),
        new(@"\btesira\b","Tesira audio device"), // family is not proof of a DSP
        new(@"\b(?:parl[eé][- ]?(?:tcm|ttm|bcm)[- ]?[a-z0-9]+)\b","Microphone",true),
        new(@"\b(?:ipcp(?:[- ]pro)?(?:[- ]\d+[a-z]*)?|rmc4|cp4n?|dmps(?:[- ]?\d+[a-z]*)?|mc4-r)\b","AV control processor",true),
        new(@"\btlp[- ]?pro(?:[- ]?\d+[a-z]*)?\b","AV touch panel",true),
        new(@"\b(?:m4250|m4300|m4350|catalyst|c1300)\b","Network switch",true),
        new(@"\b(?:nav[- ]e[- ]?\d+[a-z]*|mxnet[- ]enc(?:oder)?|enc[- ]\d+)\b","Encoder",true),
        new(@"\b(?:nav[- ]sd(?:[- ]?\d+[a-z]*)?|mxnet[- ]dec(?:oder)?|dec[- ]\d+)\b","Decoder",true),
        new(@"\bnavigator\b","AV-over-IP manager",false,@"\bextron\b"),
        new(@"\b(?:nvidia[- ]shield|shield[- ]?(?:android[- ]?)?tv)\b","Media player",true),
        new(@"\b(?:aquos|bravia|roku[- ]tv|smart[- ]tv)\b","TV"),
        new(@"\b(?:easyip(?:[- ]?\d+)?|onvif|network[- ]camera|ip[- ]camera|ptz[- ]camera)\b","Camera"),
        new(@"\bdoorbell\b","Doorbell"),
        new(@"\bthermostat\b","Thermostat"),
        new(@"\b(?:rs300|r7000|readyshare|router)\b","Router"),
        new(@"\b(?:room[- ]bar(?:[- ]pro)?|room[- ]kit|rally[- ]bar|poly[- ]studio|studio[- ]x(?:30|50|52|70|72))\b","AV conferencing",true),
        new(@"\bcodec[- ]?(?:pro|eq|plus)\b","AV conferencing",true),
        new(@"\broom[- ]navigator\b","AV touch panel",true),
        new(@"\b(?:tsc[- ]?(?:50|70|80|101|116)\w*|tsw[- ]?\d+)\b","AV touch panel",true),
        new(@"\b(?:cx[- ]q(?:[- ]?\d+[a-z0-9]*)?|mpa[- ]4x500)\b","Audio amplifier",true),
        new(@"\b(?:ulx[- ]?d[124]?[dq]?|slx[- ]?d[124]?[dq]?|qlx[- ]?d[124]?[dq]?|glx[- ]?d[124]?[r]?|mxwapt\d*|mxcwapt)\b","Wireless microphone system",true),
        new(@"\bani(?:usb[- ]matrix|4in|4out|22)\b","Audio I/O",true),
        new(@"\bmxn5w[- ]?c\b","Network speaker",true),
        new(@"\b(?:ucx|dcx|mmx2)[- ]?\d+x\d+(?:[- ][a-z0-9]+)?\b","AV switcher",true,@"\blightware\b"),
        new(@"\b(?:radius|prism|edge)[- ]?\d*(?:x\d+)?\b","Audio DSP",true,@"\bsymetrix\b"),
        new(@"\bclickshare(?:[- ]?(?:cx|c)[- ]?\d+)?\b","Wireless presentation",true),
        new(@"\b(?:sq[- ]?[567]|gx[- ]?4816)\b","Digital audio device",true,@"\ballen\s*(?:&|and)\s*heath\b"),
    };
}
