namespace CivilizationReset
{
    // Initial request plus at most three automatic retries; manual retry resets the budget.
    public sealed class LobbyReconnect
    {
        public int Attempts {get;private set;}
        private double next=double.PositiveInfinity;
        public void Reset(){Attempts=0;next=double.PositiveInfinity;}
        public void Failed(double now){if(Attempts<3){next=now+(1<<Attempts);Attempts++;}else next=double.PositiveInfinity;}
        public bool Take(double now,bool foreground,bool busy){if(!foreground||busy||now<next)return false;next=double.PositiveInfinity;return true;}
    }
}
