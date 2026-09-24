using System;
using CivilizationReset;
public static class LocalRoundTests
{
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static void Main(){
        var r=new LocalRound();r.Tick(299);Check(!r.Finished&&r.Remaining==1,"early finish");
        Check(r.Collect(0)&&!r.Collect(0),"duplicate collection");Check(!r.Collect(-1)&&!r.Collect(3),"bounds");
        r.Tick(float.NaN);Check(r.Remaining==1,"nan time");r.Tick(2);Check(r.Finished&&r.Remaining==0,"duration boundary");Check(!r.Collect(1),"late collection");
        var a=new LocalRound();a.Abandon();a.Tick(10);Check(a.Abandoned&&a.Remaining==300,"abandon freeze");
        var n=new LocalRound();Check(n.Collected==0&&!n.Finished,"new round reset");Console.WriteLine("PASS: timer boundary, duplicate collection, bounds, invalid time, end freeze, abandon, restart");
    }
}
