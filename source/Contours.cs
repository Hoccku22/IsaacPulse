using System.Collections.Generic;
namespace IsaacPulse {
static class Contours {
    // Relative strength in 25 ms windows, one hexadecimal nibble per window.
    public static readonly Dictionary<string,string> Data=new Dictionary<string,string>{
        {"laugh","023222243637aacfa39efbb844ced9429ffc525cfe7227bec5207aeb620028acf700000699addbaccbeecbdcb9babb99b99888776555534443"},
        {"echo","002222245756ceeec57dfd8833adb8527fcc623cfd62268cb420588b720009bed80000057999caaa99ebcba9aa887887986675554444444322"},
        {"call","bfbbd9764336ab952002222"},
        {"muffle","cfbab9775448ccb630002332"},
        {"satan","24556530008cfefeeefeda777889ffffefdeffffefedca9aba99a888977877555543433333322202"},
        {"pound","eefededcdcccb69ba9ba88656866455655654544344333322322022"},
        {"stomp","035addeeceffeffefeedeccbba8b8cbd9cdcceddddcbb8a9758a8857555554554543333232332322202"},
        {"gurgle","03527842234579b8778cfdffbcdac73366533354677544233320032"}
    };
}
}
