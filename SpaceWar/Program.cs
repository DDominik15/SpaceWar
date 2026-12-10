
using System;
using System.Threading.Tasks;
using System.Threading;
using System.ComponentModel.DataAnnotations;

namespace SpaceGame
{
    internal class Program
    {
        static Random r = new Random();

        const int tickRate = 10;
        const int shootingCooldown = 10 * tickRate;
        const int bulletSpeed = tickRate;
        const int distance_from_floor = 3;
        const int enemy_spawnrate = 100 * tickRate;

        const int enemyStartY = 3;

        static int kills = 1000;
        static int shotIndex = 0;
        static int gameTimer = 0;

        static int lastEnemySpawn = 0;
        static int nextShotAt = 0;

        static int playerCoordX = 0;
        static int playerCoordY = 0;

        static ConsoleKey moveLeftKey = ConsoleKey.LeftArrow;
        static ConsoleKey moveRightKey = ConsoleKey.RightArrow;
        static ConsoleKey shootKey = ConsoleKey.Spacebar;

        static int[,] shots = new int[200, 3];
        static int[,] enemys = new int[8, 3];

        static int currentWidth = Console.WindowWidth;
        static int currentHeight = Console.WindowHeight;

        static char[,] board = new char[currentWidth, currentHeight];
        static char[,] previousBoard = new char[currentWidth, currentHeight];

        static void Game()
        {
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

            //----------------------------------------------

            while (true)
            {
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

                    playerCoordX = currentWidth / 2;
                    playerCoordY = currentHeight - distance_from_floor;
                }

                for (int i = 0; i < board.GetLength(0); i++)
                {
                    for (int j = 0; j < board.GetLength(1); j++)
                    {
                        board[i, j] = ' ';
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
                        }
                    }
                }

                for (int i = 0; i < enemys.GetLength(0); i++)
                {
                    if (gameTimer >= enemys[i, 2] &&
                        enemys[i, 1] >= enemyStartY)
                    {
                        enemys[i, 2] = gameTimer + 50 * tickRate;
                        enemys[i, 1] += 1;
                    }

                    if (enemys[i, 1] >= currentHeight - 1)
                    {
                        for (int j = 0; j < enemys.GetLength(1); j++)
                        {
                            enemys[i, j] = 0;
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
                Hud(board);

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
                        break;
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
                    if (board[i, j] != previousBoard[i, j])
                    {
                        Console.SetCursorPosition(i, j);
                        Console.Write(board[i, j]);
                        previousBoard[i, j] = board[i, j];
                    }
                }
            }
        }

        static void Hud(char[,] board)
        {
            for (int j = 0; j < 4; j++)
            {
                for (int i = 0; i < board.GetLength(0); i++)
                {
                    if (j < 3)
                    {
                        board[i, j] = ' ';

                        if (j == 1)
                        {
                            board[3, j] = 'K';
                            board[4, j] = 'i';
                            board[5, j] = 'l';
                            board[6, j] = 'l';
                            board[7, j] = 's';
                            board[8, j] = ':';
                            board[10, j] = kills.ToString()[1];
                            board[11, j] = kills.ToString()[2];
                            board[12, j] = kills.ToString()[3];
                        }
                    }
                    else
                    {
                        board[i, j] = '_';
                    }
                }
            }
        }

        static void Shoot(int sourceX, int sourceY)
        {
            shots[shotIndex, 0] = sourceX;
            shots[shotIndex, 1] = sourceY - 1;
            shots[shotIndex, 2] = gameTimer + bulletSpeed;
            shotIndex++;
        }

        static void DrawBullets()
        {
            for (int i = 0; i < shots.GetLength(0); i++)
            {
                if (shots[i, 2] > 0 && shots[i, 1] > 0)
                {
                    board[shots[i, 0], shots[i, 1]] = '|';
                }
            }
        }

        static void DrawPlayer(int playerCoordX, int playerCoordY, char[,] board)
        {
            board[playerCoordX, playerCoordY] = '#';
            board[playerCoordX, playerCoordY - 1] = '#';
            board[playerCoordX - 1, playerCoordY] = '#';
            board[playerCoordX + 1, playerCoordY] = '#';
            board[playerCoordX - 2, playerCoordY] = '#';
            board[playerCoordX + 2, playerCoordY] = '#';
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
                    board[enemys[i, 0], enemys[i, 1] - 1] = '#';
                    board[enemys[i, 0] - 1, enemys[i, 1] - 1] = '#';
                    board[enemys[i, 0] + 1, enemys[i, 1] - 1] = '#';
                }
            }
        }

        // ELSO KOD CANSPAWNENEMY MEGOLDASA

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
                    break;
                }
            }

            return freeSlot;
        }

        static void SpawnEnemy(int currentWidth, int currentHeight)
        {
            int spawnIndex = CanSpawnEnemy();

            if (spawnIndex != -1)
            {
                int coordX;
                bool foundAcceptableCoord = false;

                do
                {
                    coordX = r.Next(currentWidth - 3) + 3;
                    foundAcceptableCoord = true;

                    for (int i = 0; i < enemys.GetLength(0); i++)
                    {
                        if (enemys[i, 0] != 0 &&
                            Math.Abs(enemys[i, 0] - coordX) < 5)
                        {
                            foundAcceptableCoord = false;
                        }
                    }
                }
                while (!foundAcceptableCoord);

                enemys[spawnIndex, 0] = coordX;
                enemys[spawnIndex, 1] = enemyStartY;
                enemys[spawnIndex, 2] = gameTimer + 50 * tickRate;

                lastEnemySpawn = gameTimer;
            }
        }

        // MAIN MENU

        static void MainMenu()
        {
            Console.Clear();

            Console.WriteLine("==== SPACE GAME ====");
            Console.WriteLine();
            Console.WriteLine("1. Start");
            Console.WriteLine("2. Settings");
            Console.WriteLine("3. Exit");

            while (true)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                if (keyInfo.Key == ConsoleKey.D1)
                {
                    Game();
                    break;
                }
                else if (keyInfo.Key == ConsoleKey.D2)
                {
                    SettingsMenu();
                    break;
                }
                else if (keyInfo.Key == ConsoleKey.D3)
                {
                    Environment.Exit(0);
                }
            }
        }

        static void SettingsMenu()
        {
            DrawSettings();

            while (true)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                if (keyInfo.Key == ConsoleKey.D1)
                {
                    moveLeftKey = GetNewKey(moveLeftKey);
                    DrawSettings();
                }
                else if (keyInfo.Key == ConsoleKey.D2)
                {
                    moveRightKey = GetNewKey(moveRightKey);
                    DrawSettings();
                }
                else if (keyInfo.Key == ConsoleKey.D3)
                {
                    shootKey = GetNewKey(shootKey);
                    DrawSettings();
                }
                else if (keyInfo.Key == ConsoleKey.D4)
                {
                    break;
                }
            }
        }

        static ConsoleKey GetNewKey(ConsoleKey currentKey)
        {
            while (true)
            {
                Console.WriteLine("Press a new key:");

                ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                if (keyInfo.Key != currentKey && KeyAlreadyUsed(keyInfo.Key))
                {
                    Console.WriteLine("This key is already in use!");
                }
                else
                {
                    return keyInfo.Key;
                }
            }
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

        static void DrawSettings()
        {
            Console.Clear();

            Console.WriteLine("==== SETTINGS ====");
            Console.WriteLine();
            Console.WriteLine("1. Move Left: " + moveLeftKey);
            Console.WriteLine("2. Move Right: " + moveRightKey);
            Console.WriteLine("3. Shoot: " + shootKey);
            Console.WriteLine();
            Console.WriteLine("4. Back");
        }

        static void Main(string[] args)
        {
            while (true)
            {
                MainMenu();
            }
        }
    }
}