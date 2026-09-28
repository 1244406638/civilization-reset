namespace CivilizationReset
{
    // Uses a monotonic clock during a session; persisted age is only read once on restore.
    public sealed class TrainingSaveRetry
    {
        private double deadline,nextQuery;
        private bool started;
        public void Begin(double now,double restoredAge=0)
        {
            started=true;deadline=now+System.Math.Max(0,30-System.Math.Max(0,restoredAge));nextQuery=now+2;
        }
        public bool Expired(double now){return started&&now>=deadline;}
        public bool ShouldQuery(double now,bool busy,bool foreground,bool authExpired)
        {return started&&!busy&&foreground&&!authExpired&&!Expired(now)&&now>=nextQuery;}
        public void QueryFinished(double now){nextQuery=now+2;}
        public static bool MayResubmit(string status){return status=="not_received";}
    }
}
