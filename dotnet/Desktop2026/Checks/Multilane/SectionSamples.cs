using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

internal static class SectionSamples
{
    internal static SectionRow[] Multilane() =>
    [
        new() { [Route]="국도 가호선",[Segment]="가교차로~나교차로",[Road]="일반국도",[Area]="지방",[Lanes]="4",[Flow]="연속류",[Design]="80",[Daily]="28000",[Middle]="8" },
        new() { [Segment]="나교차로~다IC",[Daily]="34500",[Phf]="0.92",[Middle]="9" },
        new() { [Segment]="다IC~라교차로",[Lanes]="6",[Daily]="41200",[Middle]="9",[Slope]="3",[SlopeLength]="800" },
        new() { [Segment]="라교차로~마교차로",[Lanes]="4",[Flow]="단속류",[Cycle]="150",[Green]="105",[Length]="7.2",[Signals]="2",[Daily]="24600",[Middle]="7" },
        new() { [Segment]="마교차로~바시 경계",[Design]="70",[Cycle]="140",[Green]="80",[Length]="6.4",[Signals]="2",[Daily]="21800",[Middle]="7" },
        new() { [Route]="지방도 나호선",[Segment]="사교차로~아삼거리",[Road]="지방도",[Area]="지방",[Lanes]="4",[Flow]="단속류",[Design]="70",[Cycle]="120",[Green]="78",[Length]="3.8",[Signals]="1",[Daily]="17300",[Middle]="10" },
        new() { [Segment]="아삼거리~자IC",[Flow]="연속류",[Design]="80",[Hour]="1420",[Middle]="11" },
        new() { [Segment]="자IC~차교차로",[Daily]="52800",[Middle]="8" },
        new() { [Route]="우회 다호선",[Segment]="카IC~타IC",[Road]="일반국도",[Area]="도시",[Lanes]="4",[Flow]="연속류",[Design]="100",[Daily]="39400",[Middle]="6",[Tunnel]="1200" },
        new() { [Segment]="타IC~파교차로",[Lanes]="6",[Daily]="45700",[K]="0.09",[D]="0.55",[Middle]="6" },
        new() { [Segment]="파교차로~하교차로",[Flow]="단속류",[Design]="80",[Daily]="38200",[Middle]="6" }
    ];

    internal static SectionRow[] Highway() =>
    [
        new() { [Route]="가고속도로",[Segment]="가IC~나IC",[Area]="지방",[Lanes]="4",[Design]="100",[Daily]="38000",[Middle]="12" },
        new() { [Segment]="나IC~다JC",[Daily]="46000",[Middle]="12" },
        new() { [Segment]="다JC~라IC",[Lanes]="6",[Daily]="61000",[K]="0.12",[Middle]="14",[Slope]="3",[SlopeLength]="1200" },
        new() { [Segment]="라IC~마IC",[Design]="120",[Daily]="52000",[Phf]="0.92",[Middle]="13" },
        new() { [Route]="나고속도로",[Segment]="바IC~사IC",[Area]="도시",[Lanes]="8",[Design]="110",[Daily]="98000",[Middle]="9" },
        new() { [Segment]="사IC~아JC",[Design]="90",[Hour]="3900",[Middle]="10",[Tunnel]="1500" },
        new() { [Segment]="아JC~자IC",[Design]="70",[Daily]="60000",[Middle]="9" }
    ];
}
