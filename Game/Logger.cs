using TShockAPI;

namespace SpleefResurgence.Game
{
    public class Logger
    {
        private static readonly string LogsPath = Path.Combine(TShock.SavePath, "Spleef", "Logs");
        private static readonly string LogsGamePath = Path.Combine(LogsPath, "Games");

        private string LogPath;

        public static void Initialize()
        {
            Directory.CreateDirectory(LogsPath);
            Directory.CreateDirectory(LogsGamePath);
        }

        public Logger()
        {
            LogPath = Path.Combine(LogsGamePath, $"{DateTimeOffset.Now.ToString("yyyy-MM-dd_HH-mm-ss")}.log");
            Log("[INFO] Logger initialized!");
        }
        public void Log(string message)
        {
            string LogTime = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.AppendAllText(LogPath, LogTime + " " + message + "\n");
        }

        public void LogScore(List<Player> Players)
        {
            string gameScore = "[GAMEINFO] Score:\n";
            Players = Players.OrderByDescending(p => p.Score).ToList();
            foreach (var player in Players)
            {
                gameScore += player.Name;
                if (player.Name != player.AccountName)
                    gameScore += $"({player.AccountName})";
                gameScore += $" : {player.Score}\n";
            }
            Log(gameScore);
        }

        public void LogGameInfo(SpleefGame game)
        {
            string gameInfo = "[GAMEINFO]\n";
            if (game.Hosters.Count == 0)
                gameInfo += "Game created aoutomatically\n";
            else
                gameInfo += $"Game created by {game.Hosters[0]}\n";

            gameInfo +=
                $"Arena name: {game.Arena.Name}\n" +
                $"Duel: {game.is1v1}\n" +
                $"Joinable: {game.isJoinable}\n" +
                $"Bettable: {game.isBettable}\n";
            Log(gameInfo);
        }
    }
}
