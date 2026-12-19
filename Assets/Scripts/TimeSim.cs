using System.Collections.Generic;

// The rules of the time rooms, with no Unity code inside.
// TIME MOVES ONLY WHEN YOU MOVE: every step (or a "wait") is one tick of the clock.
// After each tick the lions move, the fire floors switch, and the clock hand moves.
// TimeRoomManager draws this; the automated tests use it to prove every room can be solved.

public struct Cell
{
    public int x, y;
    public Cell(int x, int y) { this.x = x; this.y = y; }
    public static Cell operator +(Cell a, Cell b) => new Cell(a.x + b.x, a.y + b.y);
    public static bool operator ==(Cell a, Cell b) => a.x == b.x && a.y == b.y;
    public static bool operator !=(Cell a, Cell b) => !(a == b);
    public override bool Equals(object o) => o is Cell c && c == this;
    public override int GetHashCode() => x * 397 ^ y;
    public override string ToString() => "(" + x + "," + y + ")";

    public static readonly Cell Up = new Cell(0, -1);
    public static readonly Cell Down = new Cell(0, 1);
    public static readonly Cell Left = new Cell(-1, 0);
    public static readonly Cell Right = new Cell(1, 0);
    public static readonly Cell Wait = new Cell(0, 0);
    public static readonly Cell[] Moves = { Up, Down, Left, Right, Wait };
}

// A lion that walks a fixed path. "Ping-pong" paths walk to the end and back.
public class EnemyDef
{
    public Cell start;
    public string moves;   // from start, e.g. "RRRRDD"  (U, D, L, R)
    public bool loop;      // true: after the last cell it goes back to the first one
    public int speed = 1;  // cells per tick
    public int offset;     // where on the path it starts

    public EnemyDef(int x, int y, string moves, bool loop = false, int speed = 1, int offset = 0)
    {
        start = new Cell(x, y); this.moves = moves; this.loop = loop; this.speed = speed; this.offset = offset;
    }

    Cell[] path;
    public Cell[] Path
    {
        get
        {
            if (path != null) return path;
            var list = new List<Cell> { start };
            Cell c = start;
            foreach (char m in moves)
            {
                c = c + (m == 'U' ? Cell.Up : m == 'D' ? Cell.Down : m == 'L' ? Cell.Left : Cell.Right);
                list.Add(c);
            }
            path = list.ToArray();
            return path;
        }
    }

    public int CycleLength => loop ? Path.Length : System.Math.Max(1, 2 * Path.Length - 2);

    public Cell AtIndex(int i)
    {
        int n = Path.Length;
        if (n == 1) return Path[0];
        i %= CycleLength;
        if (loop) return Path[i];
        return i < n ? Path[i] : Path[CycleLength - i];
    }

    public Cell At(int t) => AtIndex(offset + t * speed);
}

public class RoomDef
{
    public string title;        // "Room 2 - The Watcher"
    public string hint;         // shown at the start
    public string winText;      // shown when the gate is reached
    public string[] map;        // # wall  . floor  P start  E exit  G gate  S lucky switch  O pressure plate
                                // a b c d fire floors (4 different timings)  K memory shard
    public int trapPeriod = 4;  // fire floors repeat every N ticks
    public int trapOn = 2;      // ...and burn for this many of them
    public EnemyDef[] enemies = new EnemyDef[0];
    public string[] shardTexts = new string[0];
    public int background;      // which picture of the story is behind the room
}

public enum StepResult { Blocked, Moved, Caught, Burned, Won }

public class TimeSim
{
    public readonly RoomDef room;
    public readonly int lucky;
    public readonly int width, height;

    public Cell player;
    public int time;                  // number of ticks so far
    public bool switchOn;             // the lucky switch was pressed at the right time
    public int shards;                // bit mask of collected shards
    public bool dead, won;
    public Cell lastMoveFrom;

    readonly List<Cell> shardCells = new List<Cell>();
    public readonly bool hasPlates;
    public readonly bool hasGate;

    public TimeSim(RoomDef room, int luckyNumber)
    {
        this.room = room;
        lucky = luckyNumber;
        height = room.map.Length;
        width = 0;
        foreach (string row in room.map) if (row.Length > width) width = row.Length;

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            char c = Tile(x, y);
            if (c == 'P') player = new Cell(x, y);
            if (c == 'K') shardCells.Add(new Cell(x, y));
            if (c == 'O') hasPlates = true;
            if (c == 'G') hasGate = true;
        }
        lastMoveFrom = player;
    }

    public TimeSim Clone()
    {
        var s = (TimeSim)MemberwiseClone();
        return s;
    }

    // ---------------------------------------------------------------- the map

    public char Tile(int x, int y)
    {
        if (y < 0 || y >= height || x < 0 || x >= room.map[y].Length) return '#';
        return room.map[y][x];
    }

    public char Tile(Cell c) => Tile(c.x, c.y);

    public int ShardCount => shardCells.Count;
    public Cell ShardCell(int i) => shardCells[i];
    public int ShardIndex(Cell c) => shardCells.IndexOf(c);
    public bool HasShard(int i) => (shards & (1 << i)) != 0;
    public bool AllShards => shards == (1 << shardCells.Count) - 1;

    // The clock has the numbers 1..10. It shows 10 at the start, 1 after the first step, ...
    public static int ClockAt(int t) { int h = t % 10; return h == 0 ? 10 : h; }
    public int Clock => ClockAt(time);

    public static int TrapPhase(char c) => c >= 'a' && c <= 'd' ? c - 'a' : -1;

    public bool TrapBurning(Cell c, int t)
    {
        int p = TrapPhase(Tile(c));
        if (p < 0) return false;
        return (t + p) % room.trapPeriod < room.trapOn;
    }

    // How many ticks until this fire floor changes (shown on the tile).
    public int TrapTicksToChange(Cell c, int t)
    {
        bool now = TrapBurning(c, t);
        for (int k = 1; k <= room.trapPeriod; k++)
            if (TrapBurning(c, t + k) != now) return k;
        return room.trapPeriod;
    }

    public Cell EnemyAt(int i, int t) => room.enemies[i].At(t);

    public bool PlateHeld(int t, Cell playerCell)
    {
        if (!hasPlates) return false;
        if (Tile(playerCell) == 'O') return true;
        for (int i = 0; i < room.enemies.Length; i++)
            if (Tile(EnemyAt(i, t)) == 'O') return true;
        return false;
    }

    public bool GateOpenAt(int t, Cell playerCell) => switchOn || PlateHeld(t, playerCell);
    public bool GateOpen => GateOpenAt(time, player);

    public bool ExitOpen => AllShards;

    public bool CanEnter(Cell c)
    {
        char t = Tile(c);
        if (t == '#') return false;
        if (t == 'G' && !GateOpen && player != c) return false;
        return true;
    }

    // ---------------------------------------------------------------- one tick

    public StepResult Step(Cell move)
    {
        if (dead || won) return StepResult.Blocked;

        Cell from = player;
        Cell to = from + move;
        if (move != Cell.Wait && !CanEnter(to))
            return StepResult.Blocked;          // bumping a wall does NOT move time

        lastMoveFrom = from;
        player = to;
        time++;

        // Lions: caught if a lion lands on you, walks through you, or you swap places.
        for (int i = 0; i < room.enemies.Length; i++)
        {
            EnemyDef e = room.enemies[i];
            Cell before = e.At(time - 1);
            for (int k = 1; k <= e.speed; k++)
            {
                Cell c = e.AtIndex(e.offset + (time - 1) * e.speed + k);
                if (c == player) { dead = true; return StepResult.Caught; }
                if (k == 1 && c == from && before == player) { dead = true; return StepResult.Caught; }
            }
        }

        if (TrapBurning(player, time)) { dead = true; return StepResult.Burned; }

        char tile = Tile(player);
        if (tile == 'K')
        {
            int s = ShardIndex(player);
            if (s >= 0) shards |= 1 << s;
        }
        if (tile == 'S' && Clock == lucky)
            switchOn = true;

        if (tile == 'E' && ExitOpen)
        {
            won = true;
            return StepResult.Won;
        }
        return StepResult.Moved;
    }

    // ---------------------------------------------------------------- solver (used by tests and the hint)

    static int Gcd(int a, int b) { while (b != 0) { int t = a % b; a = b; b = t; } return a; }
    static int Lcm(int a, int b) => a / Gcd(a, b) * b;

    public int TimeCycle()
    {
        int l = Lcm(10, room.trapPeriod);
        foreach (EnemyDef e in room.enemies) l = Lcm(l, e.CycleLength);
        return l;
    }

    // Breadth-first search for the shortest winning list of moves. Returns null if impossible.
    public List<Cell> Solve(int maxStates = 2000000)
    {
        int cycle = TimeCycle();
        var seen = new HashSet<long>();
        var queue = new Queue<(TimeSim sim, List<Cell> moves)>();
        queue.Enqueue((Clone(), new List<Cell>()));
        seen.Add(Key(this, cycle));

        while (queue.Count > 0 && seen.Count < maxStates)
        {
            var (sim, moves) = queue.Dequeue();
            foreach (Cell m in Cell.Moves)
            {
                TimeSim next = sim.Clone();
                StepResult r = next.Step(m);
                if (r == StepResult.Blocked || r == StepResult.Caught || r == StepResult.Burned) continue;
                var list = new List<Cell>(moves) { m };
                if (r == StepResult.Won) return list;
                if (seen.Add(Key(next, cycle))) queue.Enqueue((next, list));
            }
        }
        return null;
    }

    static long Key(TimeSim s, int cycle)
    {
        long k = s.player.x;
        k = k * 64 + s.player.y;
        k = k * 100000 + s.time % cycle;
        k = k * 2 + (s.switchOn ? 1 : 0);
        k = k * 1024 + s.shards;
        return k;
    }
}
