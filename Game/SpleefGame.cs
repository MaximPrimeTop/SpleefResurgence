using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Timers;
using Terraria;
using Terraria.ID;
using TerrariaApi.Server;
using TShockAPI;
using Timer = System.Timers.Timer;
namespace SpleefResurgence.Game
{
    public class Player
    {
        public string Name;
        public int Score = 0;
        public string AccountName;
        public double Elo = 1000;
        public int Place = 0;
        public double BetPayout;
        public bool isIngame = true;
        public bool isAlive = false;
        public Player(string name, string accountName, double elo = 1000f)
        {
            Name = name;
            AccountName = accountName;
            Elo = elo;
        }
        public Player(TSPlayer player)
        {
            Name = player.Name;
            AccountName = player.Account.Name;
        }
    }

    public enum RiseType
    {
        Water,
        Lava,
        Shimmer,
        Honey,
    }

    public class ArenaSpawn
    {
        [JsonProperty("X")]
        public int X { get; set; }
        [JsonProperty("Y")]
        public int Y { get; set; }

        public ArenaSpawn(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    public class Map
    {
        public string Name { get; set; }
        public string SchematicName { get; set; }
        public string OwnerName { get; set; }
        public RiseType RiseType { get; set; }
        public string AnnounceText { get; set; }
        public List<ArenaSpawn> Spawns { get; set; }
        public List<Gimmick> AdditionalGimmicks { get; set; }

        public Map(string name, string schematicName, string ownerName, RiseType riseType, List<ArenaSpawn> spawns, List<Gimmick> additionalGimmicks, string announceText = "")
        {
            Name = name;
            SchematicName = schematicName;
            OwnerName = ownerName;
            RiseType = riseType;
            Spawns = spawns;
            AdditionalGimmicks = additionalGimmicks;
            if (announceText == "")
                AnnounceText = $"[i:776] [c/00FFFF:{Name} arena] [i:776]";
            else
                AnnounceText = announceText;
        }
    }

    public class Arena
    {
        public string Name { get; set; }
        // this is the top left corner of the arena
        public int TilePositionX { get; set; }
        public int TilePositionY { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }

        public bool is1v1 { get; set; }

        public string DefaultCustomLavariseCommand { get; set; } = "null";
        [JsonIgnore]
        public List<string> MapNames { get; set; } = new();
        [JsonIgnore]
        public byte CurrentPaint;
        [JsonIgnore]
        public Map CurrentMap;
        [JsonIgnore]
        public List<Map> Maps;

        public Arena(string name, int tilePositionX, int tilePositionY, int width, int height, List<string> mapNames, bool is1v1)
        {
            Name = name;
            TilePositionX = tilePositionX;
            TilePositionY = tilePositionY;
            Width = width;
            Height = height;
            MapNames = mapNames;
            this.is1v1 = is1v1;
        }

        public void Initialize()
        {
            Maps = GameConfig.MapJson.LoadMaps(Name);
            MapNames = Maps.Select(m => m.Name).ToList();
        }

        public void TeleportPlayers(List<TSPlayer> players)
        {
            List<ArenaSpawn> spawns = CurrentMap.Spawns;
            if (players == null || players.Count == 0 || spawns.Count == 0)
                return;

            var ShuffledList = players.OrderBy(p => Spleef.rnd.Next());
            int counter = 0;
            foreach (var player in ShuffledList)
            {
                // will change this
                int spawnX = (spawns[counter % spawns.Count].X) * 16;
                int spawnY = (spawns[counter % spawns.Count].Y) * 16;
                counter++;

                player.Teleport(spawnX, spawnY);
            }
        }

        public bool[,] GetAirTiles()
        {
            bool[,] airTiles = new bool[Width, Height];
            for (int i = 0; i < Width; i++)
            {
                for (int j = 0; j < Height; j++)
                {
                    int tileX = i + TilePositionX;
                    int tileY = j + TilePositionY;
                    if (Main.tile[tileX, tileY].active())
                        airTiles[i, j] = true;
                }
            }
            return airTiles;
        }

        public void PasteMap()
        {
            if (CurrentMap == null || CurrentMap.SchematicName == null || CurrentMap.SchematicName == "")
                return;

            //safer to do this instead of /sc paste because you can't undo it otherwise, i'll prob make a schematic system at some point so whatv
            Commands.HandleCommand(TSPlayer.Server, $"/sc load {CurrentMap.SchematicName}");
            Commands.HandleCommand(TSPlayer.Server, $"//p1 {TilePositionX} {TilePositionY}");
            Commands.HandleCommand(TSPlayer.Server, $"//paste");
            /*
            if (!CurrentMap.EmptyTilesSet)
            {
                CurrentMap.EmptyTiles = GetAirTiles();
                CurrentMap.EmptyTilesSet = true;
            }
            */
        }

        public void StartRise()
        {
            //wanna do a custom rise function that does it differently depending on the map and its rise type but for now this'll do
            Commands.HandleCommand(TSPlayer.Server, DefaultCustomLavariseCommand);
        }

        private bool isBlockInsideArena(int x, int y)
        {
            //thing
            return true;
        }

        public void FillArena(object sender, ElapsedEventArgs args)
        {
            for (int i = TilePositionX; i < TilePositionX + Width; i++)
            {
                for (int j = TilePositionY; j < TilePositionY + Height; j++)
                {
                    if (!Main.tile[i, j].active() && isBlockInsideArena(i, j))
                    {
                        NetMessage.SendTileSquare(-1, i, j, 1);
                        WorldGen.PlaceLiquid(i, j, 1, 255);
                    }
                }
            }
            Liquid.UpdateLiquid();
        }

        /*
        public void SetRegions()
        {
            Point p1 = new(-1, -1), p2 = new(-1, -1);
            int counter = 0;
            for (int i = TilePositionY; i < TilePositionY + Height - 1; i++)
            {
                for (int j = TilePositionX; j < TilePositionX + Width - 1; j++)
                    if (Main.tile[i, j].type == TileID.Titanium)
                    {
                        if (p1 == new Point(-1, -1))
                            p1 = new(j, i);
                        else if (p2 == new Point(-1, -1))
                        {
                            p2 = new(j, i);
                        }
                        else
                        {
                            TShock.Regions.AddRegion(p1.X, p2.Y, p2.X - p1.X + 1, p2.Y - p1.Y + 1, $"{Name}{counter}", "server", Main.worldID.ToString());
                            counter++;
                            p1 = new Point(j, i);
                            p2 = new Point(-1, -1);
                        }
                    }
                if (p1 != new Point(-1, -1) && p2 != new Point(-1, -1))
                {
                    TShock.Regions.AddRegion(p1.X, p2.Y, p2.X - p1.X + 1, p2.Y - p1.Y + 1, $"{Name}{counter}", "server", Main.worldID.ToString());
                    counter++;
                }
                p1 = new Point(-1, -1);
                p2 = new Point(-1, -1);
            }
        }
        */
    }

    public class SpleefGame
    {
        public class Bet
        {
            public string gamblerUsername;
            public int amount;
            public Player goat;
            public int payout => (int)Math.Round(amount * goat.BetPayout);
            public Bet(string accName, int amount, Player goat)
            {
                gamblerUsername = accName;
                this.amount = amount;
                this.goat = goat;
            }
            public void Payout(bool win)
            {
                if (win)
                {
                    SpleefCoin.AddCoins(gamblerUsername, payout, false);
                    TSPlayer.All.SendMessage($"{gamblerUsername} bet on {goat.Name} {amount} Spleef Coin(s) and won {payout}!", Color.Chocolate);
                }
                else
                {
                    SpleefCoin.AddCoins(gamblerUsername, -amount, false);
                    TSPlayer.All.SendMessage($"{gamblerUsername} bet on {goat.Name} {amount} Spleef Coin(s) and lost their bet, what a loser.", Color.Aquamarine);
                }
            }
        }
        public Arena Arena;
        public Dictionary<string, Gimmick> Gimmicks;
        public List<Player> Players = new();
        private List<Player> RoundPlayers = new();
        public List<Bet> Bets = new();
        public List<string> Hosters;
        public int PlaceCounter = 0;
        public int RoundCounter = 1;
        public bool isJoinable;
        public bool isBettable;
        public bool is1v1;
        public bool betsLocked = false;
        public bool isRound;
        private int CurrentMusicBoxID;
        private Stopwatch SuicideTimer = new();
        private Timer timer = new();
        public class RoundResult
        {
            public bool isForced;
            public string playerWonName;
            public bool isSuicide;

            public RoundResult(bool isForced, string playerWonName, bool isSuicide)
            {
                this.isForced = isForced;
                this.playerWonName = playerWonName;
                this.isSuicide = isSuicide;
            }

        }
        private TaskCompletionSource<RoundResult> RoundEnd = new();
        public Task<RoundResult> WaitForRoundEnd => RoundEnd.Task;

        private Sidebar.ScoreSidebar scoreSidebar = new();
        private Sidebar.RoundSidebar roundSidebar = new();

        private Logger logger;

        public SpleefGame(Arena arena, string hosterName, bool isJoinable = true, bool isBettable = false, bool is1v1 = false)
        {
            logger = new();
            isRound = false;
            Arena = arena;
            Arena.Initialize();
            Gimmicks = GameConfig.GimmickJson.LoadGimmicks();
            Players = new();
            this.isJoinable = isJoinable;
            this.isBettable = isBettable;
            this.is1v1 = is1v1;
            RoundCounter = 1;
            Hosters = new() { hosterName };
            ServerApi.Hooks.ServerLeave.Register(Spleef.Instance, OnPlayerLeave);
            ServerApi.Hooks.GameUpdate.Register(Spleef.Instance, UpdateScoreSidebar);
            logger.LogGameInfo(this);
        }

        private void UpdateScoreSidebar(EventArgs args)
        {
            scoreSidebar.message = ShowScore();
        }

        public bool isPlayerHoster(TSPlayer player)
        {
            return player == null || Hosters.Contains(player.Account.Name);
        }

        public readonly int[] MusicBoxIDs = { 562, 1600, 564, 1601, 1596, 1602, 1603, 1604, 4077, 4079, 1597, 566, 1964, 1610, 568, 569, 570, 1598, 2742, 571, 573, 3237, 1605, 1608, 567, 572, 574,
            1599, 1607, 5112, 4979, 1606, 4985, 4990, 563, 1609, 3371, 3236, 3235, 1963, 1965, 3370, 3044, 3796, 3869, 4078, 4080, 4081, 4082, 4237, 4356, 4357, 4358, 4421, 4606, 4991, 4992, 5006,
            5014, 5015, 5016, 5017, 5018, 5019, 5020, 5021, 5022, 5023,5024, 5025, 5026, 5027, 5028, 5029, 5030, 5031, 5032, 5033, 5034, 5035, 5036, 5037, 5038, 5039, 5040, 5362, 565 };

        Dictionary<(int min, int max), int[]> rewardTable = new()
        {
            [(2, 2)] = new[] { 1, 0 },
            [(3, 6)] = new[] { 2, 1 },
            [(7, 9)] = new[] { 3, 2, 1 },
            [(10, 13)] = new[] { 4, 3, 2, 1 }
        };

        public static bool isPlayerOnline(string playername, out TSPlayer player)
        {
            var players = TSPlayer.FindByNameOrID(playername);
            if (players == null || players.Count == 0)
            {
                player = null;
                return false;
            }
            player = players[0];
            return true;
        }

        public bool isPlayerIngame(string name)
        {
            if (isPlayerOnline(name, out var player))
                return Players.Exists(p => p.AccountName == player.Account.Name && p.isIngame);
            return Players.Exists(p => p.Name == name && p.isIngame);
        }

        public Player FindPlayer(string name)
        {
            if (isPlayerIngame(name))
            {
                if (isPlayerOnline(name, out var player))
                    return Players.Find(p => p.AccountName == player.Account.Name);
                else
                    return Players.Find(p => p.Name == name);
            }
            return null;
        }

        public void AddPlayer(string name, string accountName)
        {
            if (Players.Exists(p => p.AccountName == accountName))
            {
                var playerToAddBack = Players.Find(p => p.AccountName == accountName);
                playerToAddBack.Name = name;
                playerToAddBack.isIngame = true;
                TShock.Utils.Broadcast($"{name} has joined back into the game!", Color.Green);
                logger.Log($"[JOIN] {name} joined back.");
                return;
            }

            Players.Add(new Player(name, accountName));
            TShock.Utils.Broadcast($"{name} has joined the game!", Color.Green);
            logger.Log($"[JOIN] {name} joined.");
            return;
        }

        public void AddPlayer(Player player)
        {
            AddPlayer(player.Name, player.AccountName);
        }

        public void RemovePlayer(string name, string accountName)
        {
            if (Players.Exists(p => p.AccountName == accountName))
            {
                var playerToRemove = Players.Find(p => p.AccountName == accountName);
                playerToRemove.isIngame = false;
                TShock.Utils.Broadcast($"{name} has left the game!", Color.Red);
                logger.Log($"[LEAVE] {name} left.");
                return;
            }
        }

        public void RemovePlayerCompletely(string name, string accountName)
        {
            if (Players.Exists(p => p.AccountName == accountName))
            {
                var playerToRemove = Players.Find(p => p.AccountName == accountName);
                SpleefCoin.MigrateUsersToSpleefDatabase();
                SpleefCoin.AddCoins(playerToRemove.AccountName, playerToRemove.Score, false);
                TShock.Utils.Broadcast($"{name} has been removed from the game!", Color.Red);
                logger.Log($"[LEAVE] {name} removed.");
                Players.Remove(playerToRemove);
                return;
            }
        }

        public void EditPlayerScore(string name, string accountName, int amount)
        {
            if (Players.Exists(p => p.AccountName == accountName))
            {
                var playerToEdit = Players.Find(p => p.AccountName == accountName);
                string diffString = amount > 0 ? $"+{amount}" : amount.ToString();
                playerToEdit.Score += amount;
                TShock.Utils.Broadcast($"{name}'s score has been edited to {playerToEdit.Score}! ({diffString})", Color.Orange);
                logger.Log($"[EDIT] {name}'s score changed from {playerToEdit.Score - amount} to {playerToEdit.Score}");
                return;
            }
        }

        public int GetAllBets(string username)
        {
            int sum = 0;
            foreach (Bet bet in Bets.FindAll(b => b.gamblerUsername == username))
                sum += bet.amount;
            return sum;
        }

        public void SetBet(TSPlayer gambler, string name, int amount)
        {
            var player = FindPlayer(name);
            if (player == null)
                return;

            if (Bets.Exists(b => b.gamblerUsername == gambler.Account.Name && b.goat == player))
            {
                var bet = Bets.Find(b => b.gamblerUsername == gambler.Account.Name && b.goat == player);
                bet.amount += amount;
                if (bet.amount <= 0)
                {
                    gambler.SendSuccessMessage("Removed your entire bet!");
                    logger.Log($"[BET] {bet.gamblerUsername} removed their bet on {bet.goat}");
                    Bets.Remove(bet);
                    return;
                }
                gambler.SendSuccessMessage($"Edited your bet on {name}! In total making it {bet.amount}! (+{bet.payout})");
                logger.Log($"[BET] {bet.gamblerUsername} changed their bet on {bet.goat} from {bet.amount - amount} to {bet.amount} (+{bet.payout})");
            }

            var newbet = new Bet(gambler.Account.Name, amount, player);
            Bets.Add(newbet);
            gambler.SendSuccessMessage($"Made a bet on {newbet.goat} - {newbet.amount}! (+{newbet.payout})");
            logger.Log($"[BET] {newbet.gamblerUsername} made a bet on {newbet.goat} - {newbet.amount} (+{newbet.payout})");
        }

        public void PayoutBets()
        {
            foreach (var bet in Bets)
            {
                if (bet.goat == Players[0])
                    bet.Payout(true);
                else
                    bet.Payout(false);
            }
            Bets.Clear();
            logger.Log($"[BET] All bets have been payed out.");
        }

        private int GeneratePaintItemID()
        {
            Arena.CurrentPaint = (byte)Spleef.rnd.Next(31);
            if (Arena.CurrentPaint == 13) //deep red paint
                Arena.CurrentPaint = 29; //shadow paint goated
            return Spleef.PaintIDtoItemID(Arena.CurrentPaint);
        }

        private string GenerateMusicBoxName()
        {
            CurrentMusicBoxID = Spleef.MusicBoxIDs[Spleef.rnd.Next(Spleef.MusicBoxIDs.Length)];
            Item MusicBox = new Item();
            MusicBox.SetDefaults(CurrentMusicBoxID);
            string SongName = MusicBox.Name.Substring(MusicBox.Name.IndexOf('(') + 1, MusicBox.Name.IndexOf(')') - MusicBox.Name.IndexOf('(') - 1);
            if (MusicBox.Name.Split(' ')[0] == "Otherworldly")
                SongName = "Otherworldly " + SongName;
            return SongName;
        }

        private void SetDefaultPlayerShi(List<TSPlayer> players, List<Gimmick> gimmicks)
        {
            int paintItemID = GeneratePaintItemID();
            players.ForEach(player =>
            {
                InventoryEdit.ClearPlayerEverything(player);
                InventoryEdit.ClearPlayerBuffs(player);
                InventoryEdit.AddItem(player, 0, 1, ItemID.CobaltPickaxe);
                InventoryEdit.AddItem(player, 9, 1, ItemID.Binoculars);
                InventoryEdit.AddItem(player, 40, 1, ItemID.CobaltPickaxe);
                player.SetBuff(BuffID.Honey, 1000000);
                player.SetBuff(BuffID.HeartLamp, 10000000);
                player.SetBuff(BuffID.Shine, 1000000);
                player.SetBuff(BuffID.NightOwl, 1000000);
                player.SetBuff(BuffID.Campfire, 1000000);

                if (SpleefUserSettings.GetSettings(player.Account.Name).GetPaintSprayer)
                {
                    InventoryEdit.AddArmor(player, ItemID.PaintSprayer);
                    InventoryEdit.AddItem(player, 20, 9999, paintItemID);
                }
                if (SpleefUserSettings.GetSettings(player.Account.Name).GetMusicBox)
                    InventoryEdit.AddArmor(player, CurrentMusicBoxID);
            });
        }

        public void StartRound(List<Gimmick> gimmicks, string mapName)
        {
            TShock.Utils.Broadcast($"Round {RoundCounter} started", Color.DarkSeaGreen);
            string log = $"[INFO] Round {RoundCounter} started ";
            ServerApi.Hooks.NetGetData.Register(Spleef.Instance, OnGetData);
            isRound = true;
            RoundCounter++;
            betsLocked = true;

            RoundPlayers = Players.FindAll(p => p.isIngame);
            PlaceCounter = RoundPlayers.Count;

            RoundPlayers.ForEach(player => player.isAlive = true);

            List<TSPlayer> players = RoundPlayers.Select(player => TShock.Players.FirstOrDefault(p => p.Name == player.Name)).ToList();

            Arena.CurrentMap = Arena.Maps.FirstOrDefault(m => m.Name == mapName);
            Arena.PasteMap();
            Arena.TeleportPlayers(players);
            Arena.StartRise();

            SetDefaultPlayerShi(players, gimmicks);

            TShock.Utils.Broadcast(Arena.CurrentMap.AnnounceText, Color.White);
            roundSidebar.message = $"[c/8FBC8F:Round {RoundCounter}]\n{Arena.CurrentMap.AnnounceText}\n";

            foreach (var gimmick in gimmicks)
            {
                gimmick.Apply(players);
                roundSidebar.message += gimmick.AnnounceText + "\n";
            }
            if (Arena.CurrentMap.AdditionalGimmicks.Count > 0)
            {
                foreach (var gimmick in Arena.CurrentMap.AdditionalGimmicks)
                {
                    gimmick.Apply(players);
                    roundSidebar.message += gimmick.AnnounceText + "\n";
                }
            }

            string SongName = GenerateMusicBoxName();

            players.ForEach(player =>
            {
                player.SetBuff(BuffID.Webbed, 200);
                player.SendMessage($"[i:{CurrentMusicBoxID}] Playing {SongName} [i:{CurrentMusicBoxID}]", Color.LightPink);
            });
            log += $"Map: {Arena.CurrentMap.Name} Gimmicks: {string.Join(", ", gimmicks.Select(g => g.AnnounceText).ToList())}";
            logger.Log(log);
        }

        private void PlayerCountCheck()
        {
            if (PlaceCounter == 1)
            {
                SuicideTimer.Restart();
                Commands.HandleCommand(TSPlayer.Server, $"{Arena.DefaultCustomLavariseCommand} stop");
                Spleef.ResetTimer(ref timer, Arena.FillArena, suicideTimerCheckSeconds * 1000, false);
            }

            if (PlaceCounter <= 0)
            {
                SuicideTimer.Stop();
                Arena.PasteMap();
                StopRound();
            }
        }

        int suicideTimerCheckSeconds = 3;
        public void OnGetData(GetDataEventArgs args)
        {
            if (args.MsgID != PacketTypes.PlayerDeathV2)
                return;

            using var reader = new BinaryReader(new MemoryStream(args.Msg.readBuffer, args.Index, args.Length));

            byte playerID = reader.ReadByte();

            var plr = TShock.Players[playerID];

            if (plr == null || !plr.Active || !isPlayerIngame(plr.Account.Name))
                return;

            var gamePlayer = Players.Find(p => p.AccountName == plr.Account.Name);

            if (gamePlayer == null || !gamePlayer.isAlive)
                return;

            gamePlayer.isAlive = false;
            gamePlayer.Place = PlaceCounter;
            plr.SendMessage($"You got {PlaceCounter}{(gamePlayer.Place == 1 ? "st" : gamePlayer.Place == 2 ? "nd" : gamePlayer.Place == 3 ? "rd" : "th")} place!", Color.OrangeRed);
            PlaceCounter--;

            InventoryEdit.ClearPlayerEverything(plr);
            InventoryEdit.AddItem(plr, 0, 1, ItemID.CobaltPickaxe);
            InventoryEdit.AddItem(plr, 9, 1, ItemID.Binoculars);
            InventoryEdit.AddItem(plr, 40, 1, ItemID.CobaltPickaxe);
            InventoryEdit.AddArmor(plr, ItemID.LuckyHorseshoe);
            if (SpleefUserSettings.GetSettings(plr.Account.Name).GetMusicBox)
                InventoryEdit.AddArmor(plr, CurrentMusicBoxID);
            logger.Log($"[INFO] {gamePlayer.Name} died.");
            PlayerCountCheck();
        }

        private void OnPlayerLeave(LeaveEventArgs args)
        {
            int playerID = args.Who;
            var tsplayer = TShock.Players[playerID];
            if (!isRound)
            {
                Commands.HandleCommand(tsplayer, "/l");
                return;
            }

            var player = FindPlayer(tsplayer.Name);

            if (player.isAlive)
            {
                player.isAlive = false;
                player.isIngame = false;
                player.Place = PlaceCounter;
                PlaceCounter--;
                TShock.Utils.Broadcast($"{player.Name} has left the game midround! What a stinker...", Color.LightYellow);
                PlayerCountCheck();
            }
            else
            {
                player.isIngame = false;
                TSPlayer.All.SendMessage($"{player.Name} has left the game midround! But he died so it's alright.", Color.LightYellow);
            }
            logger.Log($"[LEAVE] {player.Name} left.");
        }

        public void StopRound()
        {
            isRound = false;
            RoundPlayers = RoundPlayers.OrderBy(p => p.Place).ToList();
            bool isSuicide = SuicideTimer.Elapsed.TotalSeconds <= 3;
            int[] rewards = rewardTable.FirstOrDefault(r => RoundPlayers.Count >= r.Key.min && RoundPlayers.Count <= r.Key.max).Value.ToArray();

            if (isSuicide)
                rewards[0] = rewards[1];

            for (int i = 0; i < rewards.Length; i++)
                RoundPlayers[i].Score += rewards[i];

            var placements = string.Join(" ", RoundPlayers.Take(rewards.Length).Select((p, i) => $"{p.Name} got place {i + 1} ({rewards[i]} pts)"));

            if (!isSuicide)
            {
                TShock.Utils.Broadcast($"Round {RoundCounter - 1} ended! {placements}", Color.LimeGreen);
                logger.Log($"[INFO] Round {RoundCounter - 1} ended.");
            }
            else
            {
                TShock.Utils.Broadcast($"Round {RoundCounter - 1} ended! It's a suicide so {placements}", Color.DarkRed);
                logger.Log($"[INFO] Round {RoundCounter - 1} ended in a suicide.");
            }
            RoundEnd.TrySetResult(new(false, RoundPlayers[0].AccountName, isSuicide));
            RoundEnd = new();
            ServerApi.Hooks.NetGetData.Deregister(Spleef.Instance, OnGetData);
        }

        public void ForceStopRound()
        {
            ServerApi.Hooks.NetGetData.Deregister(Spleef.Instance, OnGetData);
            isRound = false;
            RoundEnd.TrySetResult(new(true, "", false));
            RoundEnd = new();
            logger.Log($"[INFO] Round {RoundCounter - 1} ended (forced).");
        }

        public void EndGame()
        {
            logger.Log($"[INFO] The game has ended.");
            logger.LogScore(Players);
            SpleefCoin.MigrateUsersToSpleefDatabase();
            Players.ForEach(p => SpleefCoin.AddCoins(p.AccountName, p.Score, false));
            PayoutBets();
            scoreSidebar.Kill();
            roundSidebar.Kill();
        }

        public string ShowScore()
        {
            Players = Players.OrderByDescending(p => p.Score).ToList();
            string score = "[c/FF1493:Game score:]\n";
            foreach (var p in Players)
            {
                if (p.isIngame)
                {
                    score += $"[c/FF8559:{p.Name} : {p.Score}] ";
                    if (p.isAlive)
                        score += "[i:58]";
                    else
                    {
                        switch (p.Place)
                        {
                            case 1:
                                score += "[i:4601]";
                                break;
                            case 2:
                                score += "[i:4600]";
                                break;
                            case 3:
                                score += "[i:4599]";
                                break;
                            default:
                                score += "[i:321]";
                                break;
                        }
                    }
                }
                else
                    score += $"[c/898989:{p.Name} : {p.Score}]";
                score += "\n";
            }
            return score;
        }
    }
}
