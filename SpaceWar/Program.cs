using System;
using System.Threading.Tasks;
using System.Threading;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics; // Kell az időhöz

namespace SpaceGame
{
    internal class Program
    {
        static Random r = new Random();

        const int minimumWidth = 80;
        const int minimumHeight = 30;

        const int tickRate = 10;
        const int shootingCooldown = 10 * tickRate;
        const int bulletSpeed = tickRate;
        const int distance_from_floor = 3;
        const int enemy_spawnrate = 100 * tickRate;
        static int enemy_moverate = 275;
        const int enemyStartY = 3;

        static int kills = 1000;
        static int shotIndex = 0;
        static int gameTimer = 0;

        static int lastEnemySpawn = 0;
        static int nextShotAt = 0;

        static int playerCoordX = 0;
        static int playerCoordY = 0;

        static int selectedMenuItem = 0;
        static int selectedSettingsItem = 0;

        static int lives = 6;
        static int totalSeconds = 0;

        static ConsoleKey moveLeftKey = ConsoleKey.LeftArrow;
        static ConsoleKey moveRightKey = ConsoleKey.RightArrow;
        static ConsoleKey shootKey = ConsoleKey.Spacebar;

        static ConsoleColor[,] boardColors = new ConsoleColor[Console.WindowWidth, Console.WindowHeight];
        static ConsoleColor[,] previousBoardColors = new ConsoleColor[Console.WindowWidth, Console.WindowHeight];
        static int[,] shots = new int[200, 3];
        static int[,] enemys = new int[8, 3];

        static int currentWidth = Console.WindowWidth;
        static int currentHeight = Console.WindowHeight;

        static char[,] board = new char[currentWidth, currentHeight];
        static char[,] previousBoard = new char[currentWidth, currentHeight];

        static void Game()
        {
            bool isPlaying = true;

            IsResolutionValid();

            //----------------PREWORK----------------------- 

            Console.CursorVisible = false;
            Console.Clear();

            kills = 1000;
            shotIndex = 0;
            gameTimer = 0;
            lastEnemySpawn = 0;
            nextShotAt = 0;


            Array.Clear(shots, 0, shots.Length);
            Array.Clear(enemys, 0, enemys.Length);

            currentWidth = Console.WindowWidth;
            currentHeight = Console.WindowHeight;

            board = new char[currentWidth, currentHeight];
            previousBoard = new char[currentWidth, currentHeight];
            boardColors = new ConsoleColor[currentWidth, currentHeight];
            previousBoardColors = new ConsoleColor[currentWidth, currentHeight];

            for (int i = 0; i < previousBoard.GetLength(0); i++)
            {
                for (int j = 0; j < previousBoard.GetLength(1); j++)
                {
                    previousBoard[i, j] = '\0';
                }
            }

            int startCoordX = currentWidth / 2;
            int startCoordY = currentHeight - distance_from_floor;

            playerCoordX = startCoordX;
            playerCoordY = startCoordY;

            Stopwatch stopwatch = Stopwatch.StartNew();

            //----------------------------------------------

            while (isPlaying)
            {

                if (lives <= 0)
                {
                    isPlaying = false;
                    DrawEndScreen();
                    lives = 6;
                }

                int leftBorder = 3;
                int rightBorder = currentWidth - 3;

                if (currentWidth != Console.WindowWidth ||
                    currentHeight != Console.WindowHeight)
                {
                    for (int i = 0; i < enemys.GetLength(0); i++)
                    {
                        double ratio = Convert.ToDouble(enemys[i, 0]) / currentWidth;
                        enemys[i, 0] = Convert.ToInt32(Math.Round(ratio * Console.WindowWidth));
                    }

                    currentWidth = Console.WindowWidth;
                    currentHeight = Console.WindowHeight;

                    board = new char[currentWidth, currentHeight];
                    previousBoard = new char[currentWidth, currentHeight];
                    boardColors = new ConsoleColor[currentWidth, currentHeight];
                    previousBoardColors = new ConsoleColor[currentWidth, currentHeight];

                    playerCoordX = currentWidth / 2;
                    playerCoordY = currentHeight - distance_from_floor;
                }

                for (int i = 0; i < board.GetLength(0); i++)
                {
                    for (int j = 0; j < board.GetLength(1); j++)
                    {
                        board[i, j] = ' ';
                        boardColors[i, j] = ConsoleColor.White;
                    }
                }

                for (int i = 0; i < shots.GetLength(0); i++)
                {
                    if (shots[i, 1] <= 1)
                    {
                        board[shots[i, 0], shots[i, 1]] = ' ';

                        for (int j = 0; j < shots.GetLength(1); j++)
                        {
                            shots[i, j] = 0;
                        }
                    }
                    else if (shots[i, 2] <= gameTimer)
                    {
                        board[shots[i, 0], shots[i, 1]] = ' ';
                        shots[i, 2] = gameTimer + bulletSpeed;
                        shots[i, 1] = shots[i, 1] - 1;
                    }

                    for (int j = 0; j < enemys.GetLength(0); j++)
                    {
                        // Ha eltalalja az urhajot, a core kordinatat vagy a korulotte levoket talalja el.

                        if (enemys[j, 0] != 0 &&
                            enemys[j, 1] != 0 &&
                            shots[i, 2] > 0 &&
                            shots[i, 1] == enemys[j, 1] &&
                            Math.Abs(enemys[j, 0] - shots[i, 0]) <= 1)
                        {
                            shots[i, 0] = 0;
                            shots[i, 1] = 0;
                            shots[i, 2] = 0;

                            enemys[j, 0] = 0;
                            enemys[j, 1] = 0;
                            enemys[j, 2] = 0;

                            kills++;

                            Task.Run(EnemyKilledSound);
                        }
                    }
                }

                for (int i = 0; i < enemys.GetLength(0); i++)
                {
                    if (gameTimer >= enemys[i, 2] &&
                        enemys[i, 1] >= enemyStartY)
                    {
                        enemys[i, 2] = gameTimer + enemy_moverate;
                        enemys[i, 1] += 1;
                    }

                    if (enemys[i, 1] >= currentHeight - 1)
                    {
                        for (int j = 0; j < enemys.GetLength(1); j++)
                        {
                            enemys[i, j] = 0;
                        }

                        lives--;

                        if (lives > 0)
                        {
                            Task.Run(LiveSound);
                        }
                    }
                }

                if (gameTimer > lastEnemySpawn + enemy_spawnrate ||
                    gameTimer == 0)
                {
                    SpawnEnemy(currentWidth, currentHeight);
                }

                DrawEnemys();
                DrawPlayer(playerCoordX, playerCoordY, board);
                DrawBullets();
                Hud(board, stopwatch);

                PrintBoard(board, previousBoard);

                ClearPlayer(playerCoordX, playerCoordY, board);

                if (Console.KeyAvailable)
                {
                    ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                    while (Console.KeyAvailable)
                    {
                        Console.ReadKey(true);
                    }

                    if (keyInfo.Key == ConsoleKey.Escape)
                    {
                        isPlaying = false;
                    }
                    else if (keyInfo.Key == moveLeftKey &&
                             playerCoordX > leftBorder)
                    {
                        playerCoordX--;
                    }
                    else if (keyInfo.Key == moveRightKey &&
                             playerCoordX < rightBorder)
                    {
                        playerCoordX++;
                    }
                    else if (keyInfo.Key == shootKey &&
                             nextShotAt < gameTimer)
                    {
                        Shoot(playerCoordX, playerCoordY);
                        nextShotAt = gameTimer + shootingCooldown;
                    }
                }

                if (shotIndex >= shots.GetLength(0) - 10)
                {
                    shotIndex = 0;
                }

                Thread.Sleep(tickRate);
                gameTimer += tickRate;
            }

            Console.CursorVisible = true;
            Console.Clear();
        }

        static void PrintBoard(char[,] board, char[,] previousBoard)
        {
            for (int j = board.GetLength(1) - 1; j >= 0; j--)
            {
                for (int i = 0; i < board.GetLength(0); i++)
                {
                    if (board[i, j] != previousBoard[i, j] || boardColors[i, j] != previousBoardColors[i, j])
                    {
                        ConsoleColor color = boardColors[i, j];
                        if (color == ConsoleColor.Black)
                        {
                            color = ConsoleColor.White;
                        }
                        Console.SetCursorPosition(i, j);
                        Console.ForegroundColor = color;
                        Console.Write(board[i, j]);
                        previousBoard[i, j] = board[i, j];
                        previousBoardColors[i, j] = boardColors[i, j];
                    }
                }
            }
        }

        static void DrawEndScreen()
        {
            Console.Clear();
            Console.CursorVisible = false;
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.ForegroundColor = ConsoleColor.Red;

            Task.Run(GameOverSound);

            string[] text =
            {
                @"
                 ██████╗  █████╗ ███╗   ███╗███████╗
                ██╔════╝ ██╔══██╗████╗ ████║██╔════╝
                ██║  ███╗███████║██╔████╔██║█████╗
                ██║   ██║██╔══██║██║╚██╔╝██║██╔══╝
                ╚██████╔╝██║  ██║██║ ╚═╝ ██║███████╗
                 ╚═════╝ ╚═╝  ╚═╝╚═╝     ╚═╝╚══════╝

                 ██████╗ ██╗   ██╗███████╗██████╗
                ██╔═══██╗██║   ██║██╔════╝██╔══██╗
                ██║   ██║██║   ██║█████╗  ██████╔╝
                ██║   ██║╚██╗ ██╔╝██╔══╝  ██╔══██╗
                ╚██████╔╝ ╚████╔╝ ███████╗██║  ██║
                 ╚═════╝   ╚═══╝  ╚══════╝╚═╝  ╚═╝
                "
            };

            string[] lines = text[0]
                .Replace("\r", "")
                .TrimEnd()
                .TrimStart('\n')
                .Split('\n');

            int maxWidth = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length > maxWidth)
                {
                    maxWidth = lines[i].Length;
                }
            }

            int startX = (Console.WindowWidth - maxWidth) / 2;
            int startY = (Console.WindowHeight - lines.Length) / 2;

            for (int i = 0; i < lines.Length; i++)
            {
                Console.SetCursorPosition(startX, startY + i);
                Console.Write(lines[i]);
            }
            string killsText = $"Kills: {kills-1000}";
            int killsStartX = (Console.WindowWidth - killsText.Length + 5) / 2;
            Console.SetCursorPosition(killsStartX, startY + lines.Length + 2);
            Console.Write(killsText);

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            string totalTimeText = $"Total Time: {minutes}:{seconds}";
            Console.SetCursorPosition(killsStartX, startY + lines.Length + 3);
            Console.Write(totalTimeText);

            Stopwatch stopwatch = Stopwatch.StartNew();

            while (stopwatch.ElapsedMilliseconds < 2500)
            {
                while (Console.KeyAvailable)
                {
                    Console.ReadKey(true);
                }

                Thread.Sleep(10);
            }

            string exitText = "Press any key to exit...";
            int exitStartX = (Console.WindowWidth - exitText.Length) / 2;
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.SetCursorPosition(exitStartX, startY + lines.Length + 6);
            Console.Write(exitText);

            Console.ResetColor();
            Console.ReadKey(true);
            Console.Clear();
        }

        static void IsResolutionValid()
        {
            if (Console.WindowWidth < minimumWidth || Console.WindowHeight < minimumHeight)
            {
                Console.Clear();
                Console.WriteLine("Minimum felbontás: 80x25 (vedd nagyobbra az ablakot!)");
            }

            while (Console.WindowWidth < minimumWidth || Console.WindowHeight < minimumHeight)
            {
                Thread.Sleep(100);
            }
        }

        static void Hud(char[,] board, Stopwatch stopwatch)
        {
            for (int j = 0; j < 4; j++)  //Hud+Kills
            {
                for (int i = 0; i < board.GetLength(0); i++)
                {
                    if (j < 3)
                    {
                        board[i, j] = ' '; //Hud helyének letisztítása

                        if (j == 1)
                        {
                            board[3, j] = 'K'; //A "Kills" szöveg kiíratása
                            board[4, j] = 'i';
                            board[5, j] = 'l';
                            board[6, j] = 'l';
                            board[7, j] = 's';
                            board[8, j] = ':';
                            board[10, j] = kills.ToString()[1]; //A "kills" változó utolsó háram karakterének kiíratása 1[000]
                            board[11, j] = kills.ToString()[2];
                            board[12, j] = kills.ToString()[3];
                        }
                    }
                    else
                    {
                        board[i, j] = '_'; //Hud alá vonal "________"
                        boardColors[i, j] = ConsoleColor.White;
                    }
                }
            }

            //Élet rendszer
            int maxLives = 6;

            int middle = currentWidth / 2;

            for (int i = 0; i < maxLives; i++)
            {
                board[middle + i + 1, 1] = i < lives ? '■' : '_';
            }
            board[middle - 6, 1] = 'L'; //A "Lives" szöveg kiíratása
            board[middle - 5, 1] = 'i';
            board[middle - 4, 1] = 'v';
            board[middle - 3, 1] = 'e';
            board[middle - 2, 1] = 's';
            board[middle - 1, 1] = ':';

            //Playtime
            totalSeconds = (int)stopwatch.Elapsed.TotalSeconds;

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            string time = $"{minutes:D2}:{seconds:D2}"; //A "time" string létrehozása | Az időnek a formája: xx:xx

            int startX = currentWidth - time.Length - 3; //Jobbra igazítás

            for (int i = 0; i < time.Length; i++) //Kiíratás
            {
                board[startX + i, 1] = time[i];
            }

        }

        static void LiveSound()
        {
            Console.Beep(577, 50);
            Console.Beep(477, 50);
            Console.Beep(377, 50);
        
        }

        static void EnemyKilledSound()
        {
            Console.Beep(784, 60);
            Console.Beep(988, 60);
            Console.Beep(1175, 60);
            Console.Beep(1568, 120);
        }

        //static void ShootingSound()
        //{
        //    Console.Beep(137, 35);
        //}

        static void GameOverSound()
        {
            Console.Beep(466, 300);
            Console.Beep(440, 300);
            Console.Beep(415, 300);
            Console.Beep(392, 1000);
        }
        static void Shoot(int sourceX, int sourceY)
        {
            shots[shotIndex, 0] = sourceX;
            shots[shotIndex, 1] = sourceY - 1;
            shots[shotIndex, 2] = gameTimer + bulletSpeed;
            shotIndex++;
            //Task.Run(ShootingSound);
        }


        static void DrawBullets()
        {
            for (int i = 0; i < shots.GetLength(0); i++)
            {
                if (shots[i, 2] > 0 && shots[i, 1] > 0)
                {
                    board[shots[i, 0], shots[i, 1]] = '|';
                    boardColors[shots[i, 0], shots[i, 1]] = ConsoleColor.Yellow;
                }
            }
        }

        static void DrawPlayer(int playerCoordX, int playerCoordY, char[,] board)
        {
            board[playerCoordX, playerCoordY] = '#';
            boardColors[playerCoordX, playerCoordY] = ConsoleColor.Green;
            board[playerCoordX, playerCoordY - 1] = '#';
            boardColors[playerCoordX, playerCoordY - 1] = ConsoleColor.Green;
            board[playerCoordX - 1, playerCoordY] = '#';
            boardColors[playerCoordX - 1, playerCoordY] = ConsoleColor.Green;
            board[playerCoordX + 1, playerCoordY] = '#';
            boardColors[playerCoordX + 1, playerCoordY] = ConsoleColor.Green;
            board[playerCoordX - 2, playerCoordY] = '#';
            boardColors[playerCoordX - 2, playerCoordY] = ConsoleColor.Green;
            board[playerCoordX + 2, playerCoordY] = '#';
            boardColors[playerCoordX + 2, playerCoordY] = ConsoleColor.Green;
        }

        static void ClearPlayer(int playerCoordX, int playerCoordY, char[,] board)
        {
            board[playerCoordX, playerCoordY] = ' ';
            board[playerCoordX, playerCoordY - 1] = ' ';
            board[playerCoordX - 1, playerCoordY] = ' ';
            board[playerCoordX + 1, playerCoordY] = ' ';
            board[playerCoordX - 2, playerCoordY] = ' ';
            board[playerCoordX + 2, playerCoordY] = ' ';
        }

        static void DrawEnemys()
        {
            for (int i = 0; i < enemys.GetLength(0); i++)
            {
                if (enemys[i, 0] != 0 || enemys[i, 1] != 0)
                {
                    board[enemys[i, 0], enemys[i, 1]] = '#';
                    boardColors[enemys[i, 0], enemys[i, 1]] = ConsoleColor.Red;
                    board[enemys[i, 0], enemys[i, 1] - 1] = '#';
                    boardColors[enemys[i, 0], enemys[i, 1] - 1] = ConsoleColor.Red;
                    board[enemys[i, 0] - 1, enemys[i, 1] - 1] = '#';
                    boardColors[enemys[i, 0] - 1, enemys[i, 1] - 1] = ConsoleColor.Red;
                    board[enemys[i, 0] + 1, enemys[i, 1] - 1] = '#';
                    boardColors[enemys[i, 0] + 1, enemys[i, 1] - 1] = ConsoleColor.Red;
                }
            }
        }

        static int CanSpawnEnemy()
        {
            int freeSlot = -1;

            for (int i = 0; i < enemys.GetLength(0); i++)
            {
                int freeSlots = 0;

                for (int j = 0; j < enemys.GetLength(1); j++)
                {
                    if (enemys[i, j] == 0)
                    {
                        freeSlots++;
                    }
                }

                if (freeSlots >= enemys.GetLength(1))
                {
                    freeSlot = i;
                    i = enemys.GetLength(0);
                }
            }

            return freeSlot;
        }
        
        static void SpawnEnemy(int currentWidth, int currentHeight)
        {
            if (currentWidth >= 7 && currentHeight > enemyStartY)
            {
                int spawnIndex = CanSpawnEnemy();

                if (spawnIndex != -1)
                {
                    int coordX;
                    bool foundAcceptableCoord = false;
                    int tries = 0;

                    do
                    {
                        coordX = r.Next(3, currentWidth - 3);
                        foundAcceptableCoord = true;

                        for (int i = 0; i < enemys.GetLength(0); i++)
                        {
                            if (enemys[i, 0] != 0 &&
                                Math.Abs(enemys[i, 0] - coordX) < 5)
                            {
                                foundAcceptableCoord = false;
                            }
                        }

                        tries++;
                    }
                    while (!foundAcceptableCoord && tries < 50);

                    if (foundAcceptableCoord)
                    {
                        enemys[spawnIndex, 0] = coordX;
                        enemys[spawnIndex, 1] = enemyStartY;
                        enemys[spawnIndex, 2] = gameTimer + enemy_moverate;

                    }

                    lastEnemySpawn = gameTimer;

                }
            }
        }

        static bool MainMenu()
        {
            Console.CursorVisible = false;
            bool inMenu = true;

            DrawMainMenu();

            while (inMenu)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                if (keyInfo.Key == ConsoleKey.UpArrow && selectedMenuItem > 0)
                {
                    selectedMenuItem--;
                }
                else if (keyInfo.Key == ConsoleKey.DownArrow && selectedMenuItem < 2)
                {
                    selectedMenuItem++;
                }

                if (keyInfo.Key == ConsoleKey.Enter)
                {
                    if (selectedMenuItem == 0)
                    {
                        Game();
                        inMenu = false;
                    }
                    else if (selectedMenuItem == 1)
                    {
                        SettingsMenu();
                        DrawMainMenu();
                    }
                    else if (selectedMenuItem == 2)
                    {
                        return false;
                    }
                }

                DrawMainMenu();
            }

            return true;
        }

        static void DrawMainMenu()
        {
            Console.Clear();

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("==== SPACE WAR ====");
            Console.ResetColor();

            Console.ForegroundColor = selectedMenuItem == 0 ? ConsoleColor.Cyan : ConsoleColor.Gray;
            Console.WriteLine((selectedMenuItem == 0 ? "> " : "  ") + "Start");

            Console.ForegroundColor = selectedMenuItem == 1 ? ConsoleColor.Cyan : ConsoleColor.Gray;
            Console.WriteLine((selectedMenuItem == 1 ? "> " : "  ") + "Settings");

            Console.ForegroundColor = selectedMenuItem == 2 ? ConsoleColor.Cyan : ConsoleColor.Gray;
            Console.WriteLine((selectedMenuItem == 2 ? "> " : "  ") + "Exit");

            Console.ResetColor();
        }

        static void SettingsMenu()
        {
            selectedSettingsItem = 0;

            DrawSettings();

            bool inSettings = true;

            while (inSettings)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                if (keyInfo.Key == ConsoleKey.UpArrow && selectedSettingsItem > 0)
                {
                    selectedSettingsItem--;
                }
                else if (keyInfo.Key == ConsoleKey.DownArrow && selectedSettingsItem < 3)
                {
                    selectedSettingsItem++;
                }
                else if (keyInfo.Key == ConsoleKey.Enter)
                {
                    if (selectedSettingsItem == 0)
                    {
                        moveLeftKey = GetNewKey(moveLeftKey);
                    }
                    else if (selectedSettingsItem == 1)
                    {
                        moveRightKey = GetNewKey(moveRightKey);
                    }
                    else if (selectedSettingsItem == 2)
                    {
                        shootKey = GetNewKey(shootKey);
                    }
                    else if (selectedSettingsItem == 3)
                    {
                        inSettings = false;
                    }
                }

                DrawSettings();
            }
        }

        static void DrawSettings()
        {
            Console.Clear();

            Console.ForegroundColor = ConsoleColor.Cyan;

            Console.WriteLine("==== SETTINGS ====");
            Console.WriteLine();

            Console.ForegroundColor = selectedSettingsItem == 0 ? ConsoleColor.Cyan : ConsoleColor.Gray;
            Console.WriteLine((selectedSettingsItem == 0 ? "> " : "  ") + "Move Left: " + moveLeftKey);

            Console.ForegroundColor = selectedSettingsItem == 1 ? ConsoleColor.Cyan : ConsoleColor.Gray;
            Console.WriteLine((selectedSettingsItem == 1 ? "> " : "  ") + "Move Right: " + moveRightKey);

            Console.ForegroundColor = selectedSettingsItem == 2 ? ConsoleColor.Cyan : ConsoleColor.Gray;
            Console.WriteLine((selectedSettingsItem == 2 ? "> " : "  ") + "Shoot: " + shootKey);

            Console.ForegroundColor = selectedSettingsItem == 3 ? ConsoleColor.Cyan : ConsoleColor.Gray;
            Console.WriteLine((selectedSettingsItem == 3 ? "> " : "  ") + "Back");

            Console.ResetColor();
        }

        static ConsoleKey GetNewKey(ConsoleKey currentKey)
        {
            bool keySelected = false;
            ConsoleKey selectedKey = currentKey;

            while (!keySelected)
            {
                Console.WriteLine("Press a new key:");

                ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                if (keyInfo.Key != currentKey && KeyAlreadyUsed(keyInfo.Key))
                {
                    Console.WriteLine("This key is already in use!");
                }
                else
                {
                    selectedKey = keyInfo.Key;
                    keySelected = true;
                }
            }

            return selectedKey;
        }

        static bool KeyAlreadyUsed(ConsoleKey key)
        {
            if (key == moveLeftKey ||
                key == moveRightKey ||
                key == shootKey)
            {
                return true;
            }

            return false;
        }

        static void Main(string[] args)
        {
            bool r = true;

            while (r)
            {
                r = MainMenu();
            }
        }
    }
}