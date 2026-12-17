using RankingUp.Domain.Matches;

namespace RankingUp.Domain.Sessions
{
    public sealed class SessionStandingsService
    {
        private readonly List<Match> _games;
        private readonly List<SessionParticipant> _teams;

        public SessionStandingsService(List<Match> games, List<SessionParticipant> teams)
        {
            _games = games;
            _teams = teams;
        }


        public List<SessionStanding> GetRankingTeams()
        {
            var rankingTeams = _teams.Select(t => { return new SessionStanding(t); }).ToList();

            foreach (var game in _games.Where(g => g.IsFinished))
            {
                var winner = rankingTeams.FirstOrDefault(r => r.TeamId == game.Winner!.TeamId);
                var loser = rankingTeams.FirstOrDefault(r => r.TeamId == game.Loser!.TeamId);
                if (winner is null || loser is null) continue;

                winner.AddWin(game.WinnerPoints);
                loser.AddLose(game.LoserPoints);
            }
            return rankingTeams.OrderByDescending(r => r.Wins).ToList();
        }


    }
}
