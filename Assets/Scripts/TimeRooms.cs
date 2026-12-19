// The 8 time rooms of "Land of Dangers".
// Map letters:  # wall   . floor   P start   E exit gate   G gate   S lucky switch
//               O pressure plate   a b c d fire floors   K memory shard
// Backgrounds: 0 bedroom, 1 fire hallway, 2 lion garden, 3 sea, 4 dark night
public static class TimeRooms
{
    public static readonly RoomDef[] All =
    {
        new RoomDef
        {
            title = "Room 1 - The Rules",
            hint = "The clock is frozen. It moves ONLY when you move.\nEvery step = one tick. Reach the glowing exit.",
            winText = "You learned the first rule: time waits for you.",
            background = 0,
            map = new[]
            {
                "###########",
                "#P....#...#",
                "#.###.#.#.#",
                "#...#...#E#",
                "###########",
            },
        },

        new RoomDef
        {
            title = "Room 2 - The Watcher",
            hint = "The lion moves ONE step every time you move.\nWatch its path, then cross when it is far away. (Space = wait one tick)",
            winText = "You slipped past the Watcher without a single scratch.",
            background = 2,
            map = new[]
            {
                "###########",
                "#P#.......#",
                "#.#.#####.#",
                "#.........#",
                "#.#####.#.#",
                "#.......#E#",
                "###########",
            },
            enemies = new[] { new EnemyDef(9, 3, "LLLLLLLL") },
        },

        new RoomDef
        {
            title = "Room 3 - The Trap",
            hint = "The fire floors burn for 2 ticks, then rest for 2.\nThe number on a floor = ticks until it changes.",
            winText = "You walked through the fire by counting, not running.",
            background = 1,
            trapPeriod = 4, trapOn = 2,
            map = new[]
            {
                "#############",
                "#P..dcbadcba#",
                "###########.#",
                "#E.abcd.abcd#",
                "#############",
            },
        },

        new RoomDef
        {
            title = "Room 4 - The Switch",
            hint = "The gate opens only if you stand on the switch\nwhen the clock shows YOUR lucky number.",
            winText = "Your lucky number opened the gate - at exactly the right time.",
            background = 3,
            map = new[]
            {
                "###########",
                "#P...#....#",
                "#....G..E.#",
                "#.S..#....#",
                "###########",
            },
        },

        new RoomDef
        {
            title = "Room 5 - The Loop",
            hint = "The gate is open only while something stands on the plate.\nLet the lion's own steps open the way for you.",
            winText = "You used the lion's walk as your key.",
            background = 2,
            map = new[]
            {
                "#############",
                "#P..........#",
                "#.#######.#.#",
                "#O........GE#",
                "#############",
            },
            enemies = new[] { new EnemyDef(9, 3, "LLLLLLLL") },
        },

        new RoomDef
        {
            title = "Room 6 - The Double Move",
            hint = "Two lions now. The big one moves TWO steps for every step you take!",
            winText = "Two hunters, one plan - and you were faster in your head.",
            background = 2,
            map = new[]
            {
                "#############",
                "#P..........#",
                "#.#.#.#.#.#.#",
                "#...........#",
                "#.#.#.#.#.#.#",
                "#..........E#",
                "#############",
            },
            enemies = new[]
            {
                new EnemyDef(1, 3, "RRRRRRRRRR"),
                new EnemyDef(7, 1, "DDDD", speed: 2),
            },
        },

        new RoomDef
        {
            title = "Room 7 - The Clock",
            hint = "Everything together: fire, a lion and the lucky switch.\nPlan every tick before you move.",
            winText = "Fire, lion and clock - you mastered all of time's tricks.",
            background = 1,
            trapPeriod = 4, trapOn = 2,
            map = new[]
            {
                "#############",
                "#P..ab.#....#",
                "#.####.G.##.#",
                "#S.....#..E.#",
                "#############",
            },
            enemies = new[] { new EnemyDef(6, 1, "DDLLLL") },
        },

        new RoomDef
        {
            title = "Final Room - Why Time Stopped",
            hint = "Collect the 3 memory shards to learn why time stopped.\nThen the clock's heart will open.",
            winText = "The clock's heart is open. Time can move again.",
            background = 4,
            trapPeriod = 4, trapOn = 2,
            map = new[]
            {
                "#############",
                "#P....a....K#",
                "#.##.#.#.##.#",
                "#K...b.c...E#",
                "#.##.#.#.##.#",
                "#.....d....K#",
                "#############",
            },
            enemies = new[] { new EnemyDef(6, 1, "DDDD"), new EnemyDef(11, 4, "UUU", offset: 1) },
            shardTexts = new[]
            {
                "Memory 1/3: The old clock stopped on the night you were too scared to move.",
                "Memory 2/3: Fear froze time... but it also froze every danger around you.",
                "Memory 3/3: Your lucky number was never magic. It was the step you dared to take.",
            },
        },
    };

    public const string Secret =
        "Time stopped so that you could THINK.\nThe secret of survival: don't run - plan every step, and luck will follow you.";
}
