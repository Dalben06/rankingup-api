namespace RankingUp.Domain.Sessions
{
    public sealed class SessionStanding
    {
        public int TeamId { get; private set; }
        public int Wins { get; private set; }
        public int Loses { get; private set; }
        public int Games { get; private set; }
        public int BalancePoints { get; private set; }
        public SessionParticipant Team { get; private set; }
        public SessionStanding(SessionParticipant team)
        {
            TeamId = team.TeamId;
            Team = team;
            Wins = 0;
            Loses = 0;
            Games = 0;
            BalancePoints = 0;
        }

        public void AddWin(int points)
        {
            this.Wins++;
            this.BalancePoints += points;
            this.Games++;
        }

        public void AddLose(int points)
        {
            this.Loses++;
            this.BalancePoints -= points;
            this.Games++;
        }


    }
}
