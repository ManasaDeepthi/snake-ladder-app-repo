   using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;

namespace SnakesandLadderApp
{
 

    class Program
    {
        static void Main(string[] args)
        {
            

            if (args.Length > 0 && args[0].Equals("test", StringComparison.OrdinalIgnoreCase))
            {
                RunSelfTest();
                return;
            }

            string boardPath = args.Length > 0 ? args[0] : "board.json";
            string playsPath = args.Length > 1 ? args[1] : "plays.txt";

            if (!File.Exists(boardPath))
            {
                Console.WriteLine($"Board file not found: {boardPath}");
                return;
            }

            if (!File.Exists(playsPath))
            {
                Console.WriteLine($"Plays file not found: {playsPath}");
                return;
            }

            Board board;
            try
            {
                board = Board.LoadFromFile(boardPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load board file: {ex.Message}");
                return;
            }

            var plays = ParsePlaysFile(playsPath);
            if (plays == null || plays.Count == 0)
            {
                Console.WriteLine("No valid play sequences found in plays file.");
                return;
            }

            var game = new Game(board, plays);
            game.Play();

            Console.WriteLine("\nFinal Positions:");
            foreach (var p in game.Players)
                Console.WriteLine($"{p.Name}: {p.Position}");

            if (game.Winner != null)
                Console.WriteLine($"\nWinner: {game.Winner.Name} (reached {game.Winner.Position})");
            else
                Console.WriteLine("\nNo winner in provided play sequences.");
        }

        static Dictionary<string, string> ParsePlaysFileToDict(string path)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw?.Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;
                // Accept "Player 1: 345123..." or "Player1:345..."
                var sep = line.IndexOf(':');
                if (sep < 0) continue;
                var name = line.Substring(0, sep).Trim();
                var seq = new string(line.Substring(sep + 1).Where(char.IsDigit).ToArray());
                if (seq.Length == 0) continue;
                dict[name] = seq;
            }
            return dict;
        }

        static List<PlayerPlaySequence> ParsePlaysFile(string path)
        {
            var dict = ParsePlaysFileToDict(path);
            var list = new List<PlayerPlaySequence>();
            int i = 1;
            foreach (var kv in dict)
            {
                var name = kv.Key;
                if (string.IsNullOrWhiteSpace(name))
                    name = $"Player{i}";
                list.Add(new PlayerPlaySequence(name, kv.Value));
                i++;
            }
            return list;
        }

        static void RunSelfTest()
        {
            Console.WriteLine("Running self-test...");

            // Create simple board programmatically
            var board = new Board();
            // Add ladders to the board: key = bottom, value = top
            // Ladder example: bottom 2 -> top 38
            board.Ladders[2] = 38;
            board.Ladders[7] = 14;
            board.Ladders[8] = 31;
            // Snakes example: head 98 -> tail 78
            // Add snakes to the board: key = head, value = tail
// Example: landing on 16 moves player down to 6
            board.Snakes[16] = 6;
            board.Snakes[49] = 11;
            board.Snakes[62] = 19;

           // Define test play sequences for two players
// Each string represents a sequence of dice rolls for the player
           var plays = new List<PlayerPlaySequence>{
            new PlayerPlaySequence("Player 1", "34512354612456"),
            new PlayerPlaySequence("Player 2", "65123412334514")
        };

            var game = new Game(board, plays);
            game.Play();

            Console.WriteLine("Self-test completed.");
        }
    }

    class Board
    {
        // ladders: bottom -> top
        public Dictionary<int, int> Ladders { get; set; } = new Dictionary<int, int>();
        // snakes: head -> tail
        public Dictionary<int, int> Snakes { get; set; } = new Dictionary<int, int>();

        public static Board LoadFromFile(string path)
        {
            var json = File.ReadAllText(path);
            var doc = JsonDocument.Parse(json);
            var board = new Board();

            if (doc.RootElement.TryGetProperty("ladders", out var ladders))
            {
                foreach (var prop in ladders.EnumerateObject())
                {
                    if (int.TryParse(prop.Name, out int bottom) && prop.Value.TryGetInt32(out int top))
                        board.Ladders[bottom] = top;
                }
            }

            if (doc.RootElement.TryGetProperty("snakes", out var snakes))
            {
                foreach (var prop in snakes.EnumerateObject())
                {
                    if (int.TryParse(prop.Name, out int head) && prop.Value.TryGetInt32(out int tail))
                        board.Snakes[head] = tail;
                }
            }

            return board;
        }

        public int Resolve(int position)
        {
            // If landing at bottom of ladder -> move up
            if (Ladders.TryGetValue(position, out int top))
                return top;
            // If landing at head of snake -> move down
            if (Snakes.TryGetValue(position, out int tail))
                return tail;
            return position;
        }
    }

    class Player
    {
        public string Name { get; }
        public int Position { get; set; }

        public Player(string name)
        {
            Name = name;
            Position = 0; // starting point zero as per assignment
        }
    }

    class PlayerPlaySequence
    {
        public string Name { get; }
        public List<int> Rolls { get; } = new List<int>();
        public PlayerPlaySequence(string name, string digits)
        {
            Name = name;
            foreach (var ch in digits)
            {
                if (char.IsDigit(ch))
                {
                    int d = ch - '0';
                    if (d >= 1 && d <= 6)
                        Rolls.Add(d);
                    // ignore invalid dice faces (not 1-6)
                }
            }
        }
    }

    class Game
    {
        public Board Board { get; }
        public List<Player> Players { get; } = new List<Player>();
        List<PlayerPlaySequence> playSequences;
        public Player Winner { get; private set; } = null;

        public Game(Board board, List<PlayerPlaySequence> sequences)
        {
            Board = board;
            playSequences = sequences;
            foreach (var s in sequences)
                Players.Add(new Player(s.Name));
        }

        public void Play()
        {
            Console.WriteLine("Starting Snakes & Ladders simulation...\n");
            int round = 0;
            int maxRolls = playSequences.Max(p => p.Rolls.Count);

            // iterate over rolls turn-by-turn
            for (int i = 0; i < maxRolls && Winner == null; i++)
            {
                round++;
                Console.WriteLine($"--- Round {round} ---");
                for (int pI = 0; pI < Players.Count && Winner == null; pI++)
                {
                    var player = Players[pI];
                    var seq = playSequences[pI];
                    if (i >= seq.Rolls.Count)
                    {
                        Console.WriteLine($"{player.Name} has no roll for this round.");
                        continue; // this player has no more rolls
                    }

                    int roll = seq.Rolls[i];
                    int oldPos = player.Position;
                    int newPos = oldPos + roll;
                    if (newPos > 100)
                    {
                        // standard rule: if move exceeds 100, do not move (commonly)
                        // But assignment doesn't specify—we will cap at 100 (win) only if equals exactly 100.
                        // Here we choose to not move if >100
                        Console.WriteLine($"{player.Name} rolled {roll} (from {oldPos}) -> would go to {newPos} (>100) => stays at {oldPos}");
                    }
                    else
                    {
                        player.Position = newPos;
                        // resolve snakes or ladders
                        int resolved = Board.Resolve(player.Position);
                        if (resolved != player.Position)
                        {
                            if (resolved > player.Position)
                                Console.WriteLine($"{player.Name} rolled {roll}: {oldPos} -> {player.Position} (ladder!) -> {resolved}");
                            else
                                Console.WriteLine($"{player.Name} rolled {roll}: {oldPos} -> {player.Position} (snake!) -> {resolved}");
                            player.Position = resolved;
                        }
                        else
                            Console.WriteLine($"{player.Name} rolled {roll}: {oldPos} -> {player.Position}");
                    }

                    if (player.Position == 100)
                    {
                        Winner = player;
                        Console.WriteLine($"\n{player.Name} reached 100 and wins!");
                    }
                }

                // small pause for readability
                Thread.Sleep(200);
            }
        }
    }

}
