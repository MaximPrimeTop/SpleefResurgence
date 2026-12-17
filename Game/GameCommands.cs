using Microsoft.Xna.Framework;
using TShockAPI;
using static SpleefResurgence.Game.GameConfig;
using static SpleefResurgence.Game.SpleefGame;
namespace SpleefResurgence.Game
{
    public class GameCommands
    {
        public static List<SpleefGame> Games = new();

        public static Dictionary<string, int> HosterCurrentGameIds = new();
        
        public static void GameCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("erm no");
                return;
            }
            var player = args.Player;
            string username = player.Account.Name;
            
            switch (args.Parameters[0]) // subcommands not requiring a game active
            {
                case "help":
                    SendHelp(args.Player);
                    return;
                case "list":
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendErrorMessage("you need to specify what you want to list!");
                        args.Player.SendInfoMessage("Usage: /game list (gimmick, template, map <templatename>)");
                        return;
                    }
                    ListStuff(args);
                    return;
                case "template":
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendErrorMessage("Usage: /game template <templatename> [-join] [-nojoin] [-bet] [-nobet]");
                        return;
                    }
                    GameTemplate(args);
                    return;
                case "switch":
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendErrorMessage("Usage: /game switch <gameId>");
                        return;
                    }

                    if (!int.TryParse(args.Parameters[1], out int gameId) || gameId < 0 || gameId >= Games.Count)
                    {
                        args.Player.SendErrorMessage("Invalid game id");
                        return;
                    }

                    HosterCurrentGameIds[username] = gameId;
                    player.SendSuccessMessage($"You're now hosting the game with id {gameId}!");
                    return;
                default:
                    break;
            }

            SpleefGame game = FindGame(username);

            if (game == null)
            {
                args.Player.SendErrorMessage("Couldn't find a game that you can host.");
                return;
            }

            switch (args.Parameters[0]) // subcommands that interact with the game
            {
                case "start":
                    if (args.Parameters.Count < 3)
                    {
                        args.Player.SendErrorMessage("Usage: /game start <map> <gimmick1> [gimmick2] [gimmick3] ... [gimmickn]");
                        return;
                    }
                    GameStart(game, args);
                    break;
                case "stop":
                case "end":
                    GameStop(game, args);
                    break;
                case "add":
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendInfoMessage("Usage: /game add <playername>");
                        return;
                    }
                    GameAddPlayer(game, args);
                    break;
                case "remove":
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendInfoMessage("Usage: /game remove <playername>");
                        return;
                    }
                    GameRemovePlayer(game, args);
                    break;
                case "score":
                    TShock.Utils.Broadcast(game.ShowScore(), Color.White);
                    break;
                case "edit":
                    if (args.Parameters.Count < 4)
                    {
                        args.Player.SendInfoMessage("Usage: /game edit score/payout <playername> <amount>");
                        return;
                    }
                    GameEditPlayer(game, args);
                    break;
                case "bet":
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendInfoMessage("Usage: /game bet open|close|off|pay");
                        return;
                    }
                    GameEditBets(game, args);
                    break;
                case "host":
                    //this one's for game specific perms if there's actually demand for that
                    break;
                default:
                    break;
            }
        }

        private static void GameEditBets(SpleefGame game, CommandArgs args)
        {
            switch (args.Parameters[1])
            {
                case "open":
                    game.isBettable = true;
                    game.betsLocked = false;
                    TSPlayer.All.SendMessage("The bets have been opened! Start placing your bets with /bet!", Color.SeaShell);
                    return;
                case "close":
                    game.betsLocked = true;
                    TSPlayer.All.SendMessage("The bets are closed now!", Color.SeaShell);
                    return;
                case "off":
                    game.isBettable = false;
                    game.betsLocked = true;
                    game.Bets.Clear();
                    TSPlayer.All.SendMessage("The bets have been opened! Start placing your bets with /bet!", Color.SeaShell);
                    return;
                case "pay":
                    game.PayoutBets();
                    return;
                default:
                    args.Player.SendErrorMessage("/game bet open|close|off|pay");
                    return;
            }
        }

        private static void GameEditPlayer(SpleefGame game, CommandArgs args)
        {
            string playerNameToEdit = args.Parameters[2];
            Player playerToEdit = game.FindPlayer(playerNameToEdit);

            if (playerToEdit == null)
            {
                args.Player.SendErrorMessage("this player isn't in the game!");
                return;
            }
            if (!int.TryParse(args.Parameters[3], out int amount))
            {
                args.Player.SendErrorMessage("invalid amount specified!");
                return;
            }
            switch (args.Parameters[1])
            {
                case "score":
                    game.EditPlayerScore(playerToEdit.Name, playerToEdit.AccountName, amount);
                    break;
                case "payout":
                    break;
                default:
                    args.Player.SendErrorMessage("invalid edit type specified! Use score or payout.");
                    break;
            }
        }

        private static void GameRemovePlayer(SpleefGame game, CommandArgs args)
        {
            string playerNameToRemove = string.Join(" ", args.Parameters.Skip(1));

            if (!isPlayerOnline(playerNameToRemove, out TSPlayer playerToRemove))
            {
                if (game.Players.Exists(p => p.Name == playerNameToRemove))
                {
                    Player player = game.Players.Find(p => p.Name == playerNameToRemove);
                    game.RemovePlayer(playerNameToRemove, player.AccountName);
                    return;
                }
                args.Player.SendErrorMessage("this player isn't online");
                return;
            }

            if (game.Players.Exists(p => p.Name == playerToRemove.Name && p.isIngame))
            {
                game.RemovePlayer(playerToRemove.Name, playerToRemove.Account.Name);
                return;
            }

            if (game.Players.Exists(p => p.Name == playerToRemove.Name && !p.isIngame))
            {
                game.RemovePlayerCompletely(playerToRemove.Name, playerToRemove.Account.Name);
                return;
            }
        }

        private static void GameAddPlayer(SpleefGame game, CommandArgs args)
        {
            string playerNameToAdd = string.Join(" ", args.Parameters.Skip(1));

            if (!isPlayerOnline(playerNameToAdd, out TSPlayer playerToAdd))
            {
                args.Player.SendErrorMessage("this player isn't online");
                return;
            }

            if (game.Players.Exists(p => p.Name == playerToAdd.Name && p.isIngame))
            {
                args.Player.SendErrorMessage("this player is already in the game!");
                return;
            }
            game.AddPlayer(playerToAdd.Name, playerToAdd.Account.Name);
        }

        private static void GameStop(SpleefGame game, CommandArgs args)
        {
            if (game.isRound)
            {
                TShock.Utils.Broadcast("The round has been forcefully ended by a hoster!", Color.BlueViolet);
                game.ForceStopRound();
            }
            else
            {
                TShock.Utils.Broadcast("The game has been forcefully ended by a hoster!", Color.BlueViolet);
                game.EndGame();
                Games.Remove(game);
            }
        }

        private static SpleefGame FindGame(string username)
        {
            if (Games.Count == 0)
                return null;
            if (Games.Count == 1)
                return Games[0];
            if (HosterCurrentGameIds.TryGetValue(username, out int id))
                return Games[id];
            return null;
        }

        private static void GameTemplate(CommandArgs args)
        {
            string templateName = args.Parameters[1];
            Arena arena = ArenaJson.LoadArena(templateName);
            if (arena == null)
            {
                args.Player.SendErrorMessage("invalid template name");
                return;
            }

            bool isJoinable = true;
            bool isBettable = false;
            if (args.Parameters.Contains("-join"))
                isJoinable = true;
            else if (args.Parameters.Contains("-nojoin"))
                isJoinable = false;
            if (args.Parameters.Contains("-bet"))
                isBettable = true;
            else if (args.Parameters.Contains("-nobet"))
                isBettable = false;

            SpleefGame game = new SpleefGame(arena, args.Player.Account.Name, isJoinable, isBettable);
            Games.Add(game);
            int gameID = Games.Count - 1;
            HosterCurrentGameIds[args.Player.Account.Name] = gameID;
            args.Player.SendSuccessMessage($"created a new game with the template name {templateName}! It has the id {gameID}");

            if (isJoinable)
            {
                if (Games.Count > 1)
                    TShock.Utils.Broadcast($"Game started! Join with /j {gameID}", Color.SeaShell);
                else
                    TShock.Utils.Broadcast($"Game started! Join with /j", Color.SeaShell);
            }
            else
                TShock.Utils.Broadcast("Game started!", Color.SeaShell);
            if (isBettable)
                TShock.Utils.Broadcast("Start placing your bets! Bet with /bet add username amount", Color.SeaShell);
        }

        private static void GameStart(SpleefGame game, CommandArgs args)
        {
            if (Games.Count == 0)
            {
                args.Player.SendErrorMessage("there's no game going on");
                return;
            }

            if (game.isRound)
            {
                args.Player.SendErrorMessage("there's already a round going on!");
                return;
            }

            if (game.Players.Count < 2)
            {
                args.Player.SendErrorMessage("there needs to be at least 2 players in the game to start a round!");
                return;
            }

            string mapName = args.Parameters[1];
            int mapID;
            if (int.TryParse(mapName, out mapID))
            {
                if (mapID < 0 || mapID >= game.Arena.Maps.Count)
                {
                    args.Player.SendErrorMessage("invalid map id!");
                    return;
                }
                mapName = game.Arena.MapNames[mapID];
            }
            List<Gimmick> gimmicks = new List<Gimmick>();
            for (int i = 2; i < args.Parameters.Count; i++)
            {
                string gimmickName = args.Parameters[i];
                Gimmick gimmick;
                if (int.TryParse(gimmickName, out int gimmickID))
                {
                    if (gimmickID < 0 || gimmickID >= game.Gimmicks.Count)
                    {
                        args.Player.SendErrorMessage("invalid gimmick id!");
                        return;
                    }
                    gimmick = game.Gimmicks.ToList()[gimmickID].Value;
                }
                else
                    gimmick = game.Gimmicks[gimmickName];
                if (gimmick == null)
                {
                    args.Player.SendErrorMessage($"Gimmick {gimmickName} not found!");
                    return;
                }
                gimmicks.Add(gimmick);
            }
            game.StartRound(gimmicks, mapName);
        }

        private static void ListStuff(CommandArgs args)
        {
            switch (args.Parameters[1])
            {
                case "gimmick":
                    List<string> gimmicksList = GameConfig.GimmickJson.ListGimmickNames();
                    args.Player.SendMessage("Gimmicks:", Color.OrangeRed);
                    args.Player.SendInfoMessage(string.Join(", ", gimmicksList));
                    break;
                case "template":
                    List<string> templates = GameConfig.ArenaJson.ListArenaNames();
                    args.Player.SendMessage("Templates:", Color.OrangeRed);
                    args.Player.SendInfoMessage(string.Join(", ", templates));
                    break;
                case "map":
                    if (args.Parameters.Count < 3)
                    {
                        foreach (string arenaName in ArenaJson.ListArenaNames())
                        {
                            List<string> mapsList = MapJson.ListMapNames(arenaName);
                            args.Player.SendMessage($"{arenaName}:", Color.OrangeRed);
                            args.Player.SendInfoMessage(string.Join(", ", mapsList));
                        }
                        return;
                    }
                    string templateNameToList = args.Parameters[2];
                    List<string> maps = GameConfig.MapJson.ListMapNames(templateNameToList);
                    args.Player.SendMessage($"Maps for template {templateNameToList}:", Color.OrangeRed);
                    args.Player.SendInfoMessage(string.Join(", ", maps));
                    break;
                default:
                    args.Player.SendErrorMessage("invalid list type! Use gimmick, template or map.");
                    break;
            }
        }

        private static void SendHelp(TSPlayer player)
        {
            player.SendInfoMessage("/game list (gimmick, template, map <templatename>)");
            player.SendInfoMessage("/game template <templateName> [isJoinable] [isBettable] - creates a new game. By default it's joinable and people can't place bets(bets aren't implemented yet).");
            player.SendMessage("these commands only work if there's a game going on!", Color.OrangeRed);
            player.SendInfoMessage("/game start <gimmickAmount> <list gimmicks> <map> or /game start <gimmick> <map> or  - starts a round");
            player.SendInfoMessage("/game stop - ends the game (alias /game end), however if there's a round active, stops the round.");
            player.SendInfoMessage("/game add <playername> - adds a player to the ongoing game");
            player.SendInfoMessage("/game remove <playername> - removes a player from the game");
            player.SendInfoMessage("/game score - shows the current score");
            player.SendInfoMessage("/game edit score/payout <playername> <amount> - changes the player's score by the given amount");
            player.SendInfoMessage("/game bet open/close/off/pay - opens/closes bets, turns them off completely or pays out the bets immediately");
            player.SendInfoMessage("/game reload - reloads stuff duh, useful for bet payouts in 1v1s");
        }
        
        public static void JoinGame(CommandArgs args)
        {
            if (Games.Count == 0)
            {
                args.Player.SendErrorMessage("There is no game to join!");
                return;
            }

            if (Games.Exists(g => g.isPlayerIngame(args.Player.Name)))
            {
                args.Player.SendErrorMessage("You are already in a game!");
                return;
            }

            int gameId = 0;

            if (Games.Exists(g => g.Players.Exists(p => p.Name == args.Player.Name && !p.isIngame)))
                gameId = Games.FindIndex(g => g.Players.Exists(p => p.Name == args.Player.Name && !p.isIngame));

            if (Games.Count > 1)
            {
                if (args.Parameters.Count == 0)
                {
                    args.Player.SendErrorMessage("There are multiple games available. Please specify which game you want to join.");
                    return;
                }

                if (!int.TryParse(args.Parameters[0], out gameId) || gameId < 0 || gameId >= Games.Count)
                {
                    args.Player.SendErrorMessage("Invalid game ID specified.");
                    return;
                }
            }

            SpleefGame game = Games[gameId];

            if (!game.isJoinable)
            {
                args.Player.SendErrorMessage("You can't join this game!");
                return;
            }

            if (game.isPlayerIngame(args.Player.Name))
            {
                args.Player.SendErrorMessage("You are already in the game!");
                return;
            }

            game.AddPlayer(args.Player.Name, args.Player.Account.Name);
        }

        public static void LeaveGame(CommandArgs args)
        {
            if (Games.Count == 0)
            {
                args.Player.SendErrorMessage("There is no game to leave!");
                return;
            }
            SpleefGame game = Games.Find(g => g.Players.Exists(p => p.Name == args.Player.Name && p.isIngame));
            if (game == null)
            {
                args.Player.SendErrorMessage("You are not in any game!");
                return;
            }

            if (game.is1v1)
            {
                args.Player.SendErrorMessage("You can't leave a duel! Do /forfeit instead.");
                return;
            }

            game.RemovePlayer(args.Player.Name, args.Player.Account.Name);
        }

        public static void Score(CommandArgs args)
        {
            if (Games.Count == 0)
            {
                args.Player.SendErrorMessage("There is no game going on!");
                return;
            }

            int gameId = 0;

            if (Games.Exists(g => g.isPlayerIngame(args.Player.Name)))
                gameId = Games.FindIndex(g => g.isPlayerIngame(args.Player.Name));

            if (Games.Count > 1 && args.Parameters.Count > 0)
            {
                if (!int.TryParse(args.Parameters[0], out gameId) || gameId < 0 || gameId >= Games.Count)
                {
                    args.Player.SendErrorMessage("Invalid game ID specified.");
                    return;
                }
            }

            args.Player.SendInfoMessage(Games[gameId].ShowScore());
        }

        public static void Bet(CommandArgs args) // /bet [id] <list|check|add|remove> <username> <amount>
        {
            var gambler = args.Player;
            var bettableGames = Games.Select(g => g.isBettable).ToList();

            if (bettableGames.Count() == 0)
            {
                args.Player.SendErrorMessage("There are no games you can bet on!");
                return;
            }

            int GameID;
            switch (args.Parameters[0])
            {
                case "list":
                case "check":
                case "add":
                case "remove":
                    GameID = 0;
                    break;
                default:
                    if (!int.TryParse(args.Parameters[0], out GameID) || GameID < 0 || GameID >= Games.Count)
                    {
                        args.Player.SendErrorMessage("Invalid game ID specified.");
                        return;
                    }
                    args.Parameters.RemoveAt(0);
                    break;

            }

            SpleefGame betGame = Games[GameID];

            if (betGame.betsLocked)
            {
                args.Player.SendErrorMessage("You can't bet right now!");
                return;
            }

            if (args.Parameters[0] == "list")
            {
                if (betGame.Bets.Count == 0)
                {
                    args.Player.SendInfoMessage("There are no bets!");
                    return;
                }
                foreach (Bet bet in betGame.Bets)
                    args.Player.SendInfoMessage($"{bet.gamblerUsername} - {bet.goat.Name} : {bet.amount} (+{bet.Payout})");
                return;
            }

            if (betGame.isPlayerIngame(gambler.Name))
            {
                gambler.SendErrorMessage("Hey! You're in the game, you can't bet!");
                return;
            }

            string gamblerUsername = gambler.Account.Name;

            if (args.Parameters[0] == "check")
            {
                if (betGame.Bets.Count(b => b.gamblerUsername == gamblerUsername) == 0)
                {
                    gambler.SendInfoMessage("You don't have any bets!");
                    return;
                }
                foreach (Bet bet in betGame.Bets.FindAll(b => b.gamblerUsername == gamblerUsername))
                    gambler.SendInfoMessage($"{bet.goat} : {bet.amount} (+{bet.payout})");
                return;
            }

            if (betGame.betsLocked)
            {
                gambler.SendErrorMessage("The bets are locked now!");
                return;
            }

            if (args.Parameters[0] != "add" || args.Parameters[0] != "remove")
            {
                gambler.SendErrorMessage("uh wrong do /bet add/remove username amount");
                return;
            }

            string goat = args.Parameters[1];
            int amount = Convert.ToInt32(args.Parameters[2]);
            if (args.Parameters[0] == "remove")
                amount = -amount;

            if (SpleefCoin.GetCoins(gambler.Account.Name) < betGame.GetAllBets(gambler.Account.Name) + amount)
            {
                gambler.SendErrorMessage("You can't bet more than you have!");
                return;
            }

            betGame.SetBet(gambler, goat, amount);
        }
    }
}
