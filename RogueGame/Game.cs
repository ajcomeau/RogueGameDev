using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using static RogueGame.GameTools;
using static RogueGame.Inventory;

namespace RogueGame
{    
    /// <summary>
    /// Main class for managing game state and progress.
    /// </summary>
    internal class Game
    {
        #region Constants
        // Movement keys
        private const int KEY_WEST = 37;
        private const int KEY_NORTH = 38;
        private const int KEY_EAST = 39;
        private const int KEY_SOUTH = 40;
        // Stairway keys
        private const int KEY_UPLEVEL = 188;
        private const int KEY_DOWNLEVEL = 190;
        // Command keys
        private const int KEY_P = 80;
        private const int KEY_Q = 81;
        private const int KEY_R = 82;
        private const int KEY_S = 83;
        private const int KEY_D = 68;
        private const int KEY_H = 72;
        private const int KEY_N = 78;
        private const int KEY_E = 69;
        private const int KEY_I = 73;
        private const int KEY_F = 70;
        private const int KEY_T = 84;
        private const int KEY_W = 87;
        private const int KEY_Z = 90;
        private const int KEY_LBRACE = 219;
        private const int KEY_RBRACE = 221;
        private const int KEY_ESC = 27;
        private const int KEY_HELP = 191;        
        /// <summary>
        /// Lists modes to be used for displaying different screens.
        /// </summary>
        public enum DisplayMode {
            Titles = 1,
            Primary = 2,
            Inventory = 3,
            Help = 4,
            GameOver = 5,
            Victory = 6,
            Scoreboard = 7
        }
        public enum RingHand
        {
            Left = 0,
            Right = 1
        }
        #endregion
        
        #region Properties
        /// <summary>
        /// Game level Inventory instance for accessing functions.
        /// </summary>
        private Inventory GameInventory { get; }
        /// <summary>
        /// Current map object being shown.
        /// </summary>
        public MapLevel CurrentMap { get; set; }                    
        /// <summary>
        /// Current game level.
        /// </summary>
        public int CurrentLevel { get; set; }
        /// <summary>
        /// Current player object
        /// </summary>
        public Player CurrentPlayer { get; }
        /// <summary>
        /// Current turn number
        /// </summary>
        public int CurrentTurn { get; set; }
        /// <summary>
        /// Current display mode indicating which screen is showing
        /// </summary>
        public DisplayMode GameMode { get; set; }
        /// <summary>
        /// Developer mode ON / OFF
        /// </summary>
        public bool DevMode { get; set; }
        /// <summary>
        /// Hulk Mode - Monsters killed with a single punch
        /// </summary>
        public bool HulkMode { get; set; }
        /// <summary>
        /// Fast Play mode ON / OFF
        /// </summary>
        public bool FastPlay { get; set; }
        /// <summary>
        /// How did the player die?
        /// </summary>
        public string? CauseOfDeath { get; set; }
        /// <summary>
        /// Tuple used to store user key input and return functions.
        /// </summary>
        private (Action? ReturnFunction, char? UserKey, MapLevel.Direction? UserDirect) UserInput;
        /// <summary>
        /// Status message for top of screen.
        /// </summary>
        public BindingList<string> StatusList = new BindingList<string>();
        /// <summary>
        /// Record field to store KeyPress and CTRL / SHIFT options.
        /// </summary>
        /// <param name="KeyPressed"></param>
        /// <param name="Ctrl"></param>
        /// <param name="Shift"></param>
        private record struct recKeyChord(int KeyPressed, bool Ctrl, bool Shift);
        /// <summary>
        /// Searchable dictionary field to hold possible key presses in game.
        /// </summary>
        private Dictionary<recKeyChord, (Action method, string desc)> KeyActions;
        /// <summary>
        /// Searchable dictionary field to hold delegates for inventory items.
        /// </summary>
        private Dictionary<InvTemplateID, Action<Character>> InventoryActions;
        /// <summary>
        /// Searchable dictionary field to hold delegates for traps.
        /// </summary>
        private Dictionary<Action<Character>, int> Traps;
        /// <summary>
        /// Random number generator
        /// </summary>
        public static Random rand = new Random();
        /// <summary>
        /// Class boolean to indicate if there's a turn in progress.
        /// </summary>
        private bool TurnInProgress = false;
        /// <summary>
        /// Property to allow player to take extra turns when sped up.
        /// </summary>    
        private int MonstersNextTurn = 0;
        /// <summary>
        /// Class boolean to indicate if a key command has been processed.
        /// </summary>
        private bool keyHandled = false;

        #endregion

        #region DisplayFunctions

        /// <summary>
        /// Returns help screen text.
        /// </summary>
        /// <returns></returns>
        private string HelpScreen()
        {
            string screenText = "Command list - Press ESC to return.\n\n";
            bool firstColumn = true;

            foreach (var (keyChord, (method, desc)) in KeyActions)
            {
                if (firstColumn)
                    screenText += desc + new string(' ', 40 - desc.Length);
                else
                    screenText += desc + "\n";

                firstColumn = !firstColumn;
            }

            return screenText;
        }
        /// <summary>
        /// Creates and returns R.I.P. screen.
        /// </summary>
        /// <returns></returns>
        private string RIPScreen()
        {
            string screenText;

            if (CauseOfDeath == null) CauseOfDeath = "mysterious forces.";

            // Assemble the ASCII graphic and return it.
            screenText = "\n\n\n\n\n" +
            "\n                        ╔═════════════════════════════╗" +
            "\n                        ║                             ║" +
            "\n                        ║                             ║" +
            "\n                        ║                             ║" +
            "\n                        ║        REST IN PEACE        ║" +
            "\n                        ║                             ║" +
            $"\n                        ║{CenterString(CurrentPlayer.CharacterName, 29)}║" +
            "\n                        ║          Killed by          ║" +
            $"\n                        ║{CenterString(string.Concat(CauseOfDeath, "."), 29)}║" +
            $"\n                        ║{CenterString(string.Concat("Level ", CurrentLevel), 29)}║" +
            "\n                        ║                             ║" +
            $"\n                        ║{CenterString(CurrentPlayer.Gold.ToString() + " Au", 29)}║" +
            $"\n                        ║           {DateTime.Now.Year + " "}             ║" +
            "\n                        ║                             ║" +
            "\n                        ║                             ║" +
            "\n                      __\\/ (\\//(\\/ \\(//)\\)\\/(//)\\)//(\\__" +
            "\n";

            return screenText;

        }
        private string VictoryScreen()
        {
            string screenText;
            // Assemble the ASCII graphic and return it.
            screenText = "\n\n\n\n" +
            "   ╔════════════════════════════════════════════════════════════════════════╗\n" +
            "   ║~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*║\n" +
            "   ║                                                                        ║\n" +
            $"   ║{CenterString("CONGRATULATIONS!", 72)}║\n" +
            $"   ║{CenterString("You escape the dungeon with", 72)}║\n" +
            $"   ║{CenterString("the Amulet of Yendor and claim", 72)}║\n" +
            $"   ║{CenterString("a place of high honor in the", 72)}║\n" +
            $"   ║{CenterString("Hall of Rogues!", 72)}║\n" +
            "   ║                                                                        ║\n" +
            "   ║                                                                        ║\n" +
            "   ║                                                                        ║\n" +
            $"   ║{CenterString(CurrentPlayer.CharacterName, 72)}║\n" +
            $"   ║{CenterString(CurrentPlayer.Gold.ToString() + " Au", 72)}║\n" +
            "   ║                                                                        ║\n" +
            "   ║                                                                        ║\n" +
            "   ║                                                                        ║\n" +
            "   ║                                                                        ║\n" +
            "   ║~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*~*║\n" +
            "   ╚════════════════════════════════════════════════════════════════════════╝\n" +
            "\n";

            return screenText;

        }
        /// <summary>
        /// Add status line to status box. A zero-length status will remove a temporary line.
        /// </summary>
        /// <param name="Status">Message to add to status display.</param>
        /// <param name="Confirm">True to display a message box requiring user confirmation.</param>
        private void UpdateStatus(string Status, bool Confirm)
        {
            // If the last message started with a space, it was temporary so remove it.
            if(StatusList.Count > 0 && StatusList[0].ToString().StartsWith(' '))
                StatusList.RemoveAt(0);

            // Add new message.
            if (Status.Length > 0)
            {
                if (Confirm)
                {
                    StatusList.Insert(0, Status);
                    MessageBox.Show(Status);
                }
                else StatusList.Insert(0, Status);
            }
        }
        
        /// <summary>
        /// Get current player stats display for bottom of screen.
        /// </summary>
        /// <returns></returns>
        public string StatsDisplay()
        {
            string retValue = "";

            if (GameMode == DisplayMode.Primary)
            {
                // Assemble stats display for the bottom of the screen.
                retValue = $"Lvl: {CurrentLevel} ";
                retValue += $"HP: {CurrentPlayer.CurrentHP}/{CurrentPlayer.MaxHP} ";
                retValue += $"Str: {CurrentPlayer.TotalStrength()}/{CurrentPlayer.MaxStrength} ";
                retValue += $"AU: {CurrentPlayer.Gold} ";
                retValue += $"Armor: {(CurrentPlayer.TotalProtection())} ";
                retValue += $"Turn: {CurrentTurn} ";
                retValue += $"Exp: {CurrentPlayer.ExperienceLevel()}/{CurrentPlayer.Experience}";
                
                if (CurrentPlayer.HungerState < Player.HungerLevel.Satisfied)
                    retValue += $"  {CurrentPlayer.HungerState}     ";

                retValue += "   Press ? for help.";
            }
            else
                retValue = "";

            return retValue;
        }
        /// <summary>
        /// Restore current map after viewing another screen.
        /// </summary>
        private void RestoreMap()
        {
            // Restore the map display.
            if (DevMode)
                CurrentMap.MapCheck();
            else
                CurrentMap.MapText();
        }
        /// <summary>
        /// Dev mode: Change out current map for a new one.
        /// </summary>
        private void ReplaceMap()
        {
            // Dev mode only - replace the map for testing.
            CurrentMap = new MapLevel(CurrentLevel, CurrentPlayer, GameInventory);
            CurrentPlayer.Location = CurrentMap.GetOpenSpace(false);
        }
        /// <summary>
        /// Bring up inventory screen for viewing.
        /// </summary>
        public string DisplayInventory()
        {
            string screenText = "\n\nInventory:\n";
            
            // Build list of player's inventory and display.
            foreach (InventoryLine line in InventoryDisplay(CurrentPlayer.CharacterInventory))
                if (line.InvItem == CurrentPlayer.Armor)
                    screenText += line.Description + " (being worn)\n";  // current armor
                else if (CurrentPlayer.Wielding != null && line.InvItem == CurrentPlayer.Wielding)
                    screenText += line.Description + " (wielding)\n";  // weapon
                else if (CurrentPlayer.RightHand != null && line.InvItem == CurrentPlayer.RightHand)
                    screenText += line.Description + " (on right hand)\n";  // ring
                else if (CurrentPlayer.LeftHand != null && line.InvItem == CurrentPlayer.LeftHand)
                    screenText += line.Description + " (on left hand)\n";  // ring
                else
                    screenText += line.Description + "\n";

            return screenText;
        }
        #endregion

        #region Constructor

        /// <summary>
        /// Primary constructor for starting new game.
        /// </summary>
        /// <param name="PlayerName">Name of current player.</param>
        public Game(string PlayerName)
        {
            this.GameInventory = new Inventory(true);
            // Setup a new game with a map and a player.
            // Put the player on the map and set the opening status.

            this.CurrentLevel = 1;
            // Create new player.
            this.CurrentPlayer = new Player(PlayerName, GameInventory.GetAssignedInventory());
            // Initialize possible commands
            InitializeCommands();
            // Generate the new map, add player and shroud the map.
            this.CurrentMap = new MapLevel(CurrentLevel, CurrentPlayer, GameInventory);
            //this.CurrentPlayer.Location = CurrentMap.GetOpenSpace(false);
            this.CurrentMap.ShroudMap();

            // Activate the player's current room.
            this.CurrentMap.DiscoverRoom(CurrentPlayer.Location!.X, CurrentPlayer.Location.Y);

            // Set starting turn and show welcome message.
            this.CurrentTurn = 1;
            this.GameMode = DisplayMode.Primary;
            UpdateStatus($"Welcome to the Dungeon, {CurrentPlayer.CharacterName} ... (Press ? for list of commands.)", false);

            // Set the current screen display.
            RestoreMap();
        }

        /// <summary>
        /// Search Traps Dictionary to find a trap to spring
        /// </summary>
        /// <param name="character"></param>
        /// <param name="trap"></param>
        private void SpringTrap(Character character, MapSpace trap)
        {
            int trapProbabilityTotal = 0;

            // If trap is found by player
            if (character is Player)
            {
                trap.SearchRequired = false;
                trap.AltMapCharacter = null;
            }

            if (trap.LandingAction != null)
            {
                trap.LandingAction.Invoke(character);
            }
            else
            {
                // Randomly search trap delegates
                List<KeyValuePair<Action<Character>, int>> trapList =
                    (from KeyValuePair<Action<Character>, int> trapItem in Traps
                     select trapItem).OrderBy(x => Random.Shared.Next()).ToList();

                // Get a sum of the probability weights and a random number within that limit.
                trapProbabilityTotal = rand.Next(trapList.Sum(item => item.Value));

                // Iterate through the list, subtracting weights from
                // the random number until we get to 0. Return that item.
                foreach (KeyValuePair<Action<Character>, int> trapItem in trapList)
                {
                    trapProbabilityTotal -= trapItem.Value;

                    if (trapProbabilityTotal < 0)
                    {
                        trap.LandingAction = trapItem.Key;
                        trapItem.Key.Invoke(character);
                        break;
                    }
                }
            }            
        }
        /// <summary>
        /// Method for springing arrow trap.
        /// </summary>
        /// <param name="character"></param>
        private void TrapArrow(Character character)
        {
            Inventory? arrow = GameInventory.GetInventoryItem(InvTemplateID.Arrow, 1);
            MapSpace? landing;
            bool arrowHit = rand.Next(100) > GameTools.COIN_FLIP;

            // If an arrow item was found in inventory and if it hit.
            if (arrow != null && arrowHit)
            {
                // Tell the player they've been it.
                if (character is Player)
                    UpdateStatus("You were shot by an arrow!", false);

                // Register damage and destroy the arrow.
                character.HPDamage++;
                arrow = null;
            }
            else
            {
                // Find a place for the arrow to land.
                landing = CurrentMap.GetOpenSpace(false, CurrentMap
                    .GetSurrounding(character.Location!, 2));
                
                // Add the arrow to the map.
                if(arrow != null && landing  != null)
                    CurrentMap.AddInventory(arrow, landing, false);
                
                // Let the player know they dodged one.
                if (character is Player)
                    UpdateStatus("An arrow goes whizzing by your head.", false);
            }
        }
        /// <summary>
        /// Method for springing poison dart trap.
        /// </summary>
        /// <param name="character"></param>
        private void TrapDart(Character character)
        {
            // Tell the player they've been it.
            if (character is Player)
            {
                UpdateStatus("You were shot by an poison dart!", false);
                UpdateStatus("You suddenly feel weaker.", false);
                CurrentPlayer.HPDamage++;
                CurrentPlayer.StrengthMod -= 1;
            }
        }

        /// <summary>
        /// Method for springing armor rust trap.
        /// </summary>
        /// <param name="character"></param>
        private void TrapRust(Character character)
        {
            // Tell the player they've been it.
            if (character is Player)
            {
                UpdateStatus("You stepped in a trap!", false);

                if (CurrentPlayer.Armor != null && !CurrentPlayer.Armor.IsProtected)
                {
                    UpdateStatus("You hear a creaking sound in your armor and notice it has rusted.", false);
                    CurrentPlayer.Armor.ArmorClass -= 1;
                }                    
            }
        }

        /// <summary>
        /// Method for springing trap door to next level.
        /// </summary>
        /// <param name="character"></param>
        private void TrapDoor(Character character)
        {
            if(character is Player)
            {
                UpdateStatus("You stepped on a level trap.", false);
                ChangeLevel(1);
            }
        }
        /// <summary>
        /// Bear trap method, player immobile for 4 turns.
        /// </summary>
        /// <param name="character"></param>
        private void TrapBear(Character character)
        {
            if (character is Player)
            {
                UpdateStatus("You stepped in a bear trap.", false);
                CurrentPlayer.Immobile = CurrentTurn + 4;
            }
        }
        /// <summary>
        /// Sleeping gas trap - player sleeps for six turns.
        /// </summary>
        /// <param name="character"></param>
        private void TrapSleepingGas(Character character)
        {
            if (character is Player)
            {
                UpdateStatus("There's a strange smell ... you feel woozy ...", false);
                UpdateStatus("You stepped in a sleeping gas trap.", false);
                CurrentPlayer.Immobile = CurrentTurn + 6;
            }
        }
        /// <summary>
        /// Teleport trap
        /// </summary>
        /// <param name="character"></param>
        private void TrapTeleport(Character character)
        {
            if (character is Player)
            {
                character.Location = CurrentMap.GetOpenSpace(true);
                character.Confused = CurrentTurn + rand.Next(3, 10);

                UpdateStatus("You stepped in a trap!", false);
                UpdateStatus("You feel rather disoriented ...", false);                   
            }
        }

        #endregion

        #region Procedures
        /// <summary>
        /// Carries out necessary actions to finish the turn.
        /// </summary>
        private void CompleteTurn()
        {   
            do
            {
                // If the player is sped up, set the next turn for the monsters.
                if (MonstersNextTurn == 0 && CurrentPlayer.RelativeSpeed.Speed > 1)
                    MonstersNextTurn = CurrentTurn + CurrentPlayer.RelativeSpeed.Speed - 1;

                // Perform whatever actions needed to complete turn
                // (i.e. monster moves)
                if (MonstersNextTurn <= CurrentTurn)
                {
                    foreach (Monster monster in CurrentMap.ActiveMonsters)
                    {
                        for(int i = 1; i <= monster.RelativeSpeed.Speed; i++)
                            MoveMonster(monster);
                    }

                    if (MonstersNextTurn > 0) MonstersNextTurn = 0;
                }

                // Increment current turn number
                CurrentTurn++;

                // Spawn a new monster if needed.
                if (CurrentTurn % SPAWN_MONSTER == 0)
                    CurrentMap.AddMonsters(1);

                // Remove any paralysis.
                if (CurrentPlayer.Immobile > 0)
                {
                    CurrentPlayer.Immobile = CurrentPlayer.Immobile <= CurrentTurn ? 0 : CurrentPlayer.Immobile;

                    if (CurrentPlayer.Immobile == 0) UpdateStatus("You can move again.", false);
                }
            } while (CurrentPlayer.Immobile > CurrentTurn);

            // Then, evaluate the player's current condition.
            EvaluatePlayer();

            // End turn
            TurnInProgress = false;
        }
        /// <summary>
        /// Evaluate and adjust all player stats at end of turn.
        /// </summary>
        private void EvaluatePlayer()
        {
            // Evaluate if the player is healthy enough to continue.
            // If not, end the game.
            if (GameMode < DisplayMode.GameOver)
            {
                // If the player's scheduled to get hungry on the current turn, update the properties.
                if (CurrentPlayer.HungerTurn <= CurrentTurn)
                {
                    CurrentPlayer.HungerState = (CurrentPlayer.HungerState > 0)
                        ? --CurrentPlayer.HungerState : 0;

                    // If the player is now hungry, weak or faint, add some turns.
                    if (CurrentPlayer.HungerState < Player.HungerLevel.Satisfied
                        && CurrentPlayer.HungerState > Player.HungerLevel.Dead)
                    {
                        CurrentPlayer.HungerTurn += HUNGER_TURNS * CurrentPlayer.DigestionAdjustment();
                        UpdateStatus($"You are starting to feel {CurrentPlayer.HungerState.ToString().ToLower()}", false);
                    }
                }

                // If the player is FAINT, decide if they should faint on this move.
                if (CurrentPlayer.HungerState == Player.HungerLevel.Faint && CurrentPlayer.Immobile == 0)
                {
                    if (rand.Next(1, 101) <= FAINT_PCT)
                    {
                        CurrentPlayer.Immobile = CurrentTurn + rand.Next(1, MAX_TURN_LOSS + 1);
                        UpdateStatus("You fainted from lack of food.", true);
                    }
                }
                // If the player is now dead, signal the game over.                
                else if (CurrentPlayer.HungerState == Player.HungerLevel.Dead)
                {
                    CauseOfDeath = "starvation";
                    GameMode = DisplayMode.GameOver;
                }

                // Test for any other death.                
                if (CurrentPlayer.TotalStrength() <= 0 || CurrentPlayer.CurrentHP < 1)
                {
                    CauseOfDeath = "misadventure";
                    GameMode = DisplayMode.GameOver;
                }
            }

            // Don't bother evaluating further if the game has ended.
            if (GameMode < DisplayMode.GameOver)
            {
                // Regenerate hit points.
                if (CurrentTurn % CurrentPlayer.HealingFactor().Turns == 0 && CurrentPlayer.HPDamage > 0)
                    CurrentPlayer.HPDamage -= CurrentPlayer.HealingFactor().HP;                 

                if (CurrentPlayer.HPDamage < 0) CurrentPlayer.HPDamage = 0;

                // Check for experience level increase.
                if (CurrentPlayer.Experience >= CurrentPlayer.NextExpLevelUp)
                {
                    int HPIncrease = rand.Next(1, HP_LEVEL_INCREASE + 1);
                    CurrentPlayer.MaxHP += HPIncrease;
                    CurrentPlayer.NextExpLevelUp *= 2;

                    if (CurrentPlayer.HPDamage > 0)
                        CurrentPlayer.HPDamage += (int)(HPIncrease / 2);

                    UpdateStatus($"Welcome to Level {CurrentPlayer.ExperienceLevel()}.", false);
                }

                // Apply any inventory effects that haven't ended and end those that have.
                if (CurrentPlayer.InventoryEffect != null)
                {
                    if (CurrentPlayer.InventoryEffect?.EndingTurn >= CurrentTurn)
                        CurrentPlayer.InventoryEffect?.TargetFunction.Invoke();
                    else
                        CurrentPlayer.InventoryEffect = null;
                }

                // Clear confusion, blindness, levitation, enhanced speed
                // 8/16/2026 - Added levitation and enhanced speed, hallucination.
                if (CurrentPlayer.Confused > 0 && CurrentPlayer.Confused <= CurrentTurn)
                {
                    UpdateStatus("You feel less confused now.", false);
                    CurrentPlayer.Confused = 0;
                }

                if (CurrentPlayer.Blind > 0 && CurrentPlayer.Blind <= CurrentTurn)
                {
                    UpdateStatus("You can see again.", false);
                    CurrentPlayer.Blind = 0;
                }

                if (CurrentPlayer.Floating > 0 && CurrentPlayer.Floating <= CurrentTurn)
                {
                    UpdateStatus("You slowly settle down the floor again.", false);
                    CurrentPlayer.Floating = 0;
                }

                if (CurrentPlayer.RelativeSpeed.ExpTurn > 0 && CurrentPlayer.RelativeSpeed.ExpTurn <= CurrentTurn)
                {
                    UpdateStatus("You feel yourself slowing down again.", false);
                    CurrentPlayer.RelativeSpeed = (1, 0);
                }

                if (CurrentPlayer.Hallucinating > 0 && CurrentPlayer.Hallucinating <= CurrentTurn)
                {
                    UpdateStatus("Anything you still can't deal with is here to stay.", false);
                    UpdateStatus("The potion wears off and things start to look normal again.", false);                    
                    CurrentPlayer.Hallucinating = 0;
                }                
            }
        }
        /// <summary>
        /// Change the current map level number.
        /// </summary>
        /// <param name="Change">Number of levels to move.</param>
        private void ChangeLevel(int Change)
        {
            bool allowPass = false;
            string failMessage = "";

            // Player can go down a level until the final level.
            // They can only go up if they have the Amulet.
            if (Change < 0)
            {
                allowPass = CurrentPlayer.HasAmulet();
                failMessage = "You can't go that way.";
            }
            else if (Change > 0)
            {
                allowPass = CurrentLevel < MAX_LEVEL;
                failMessage = "You have reached the final level. You must find the Amulet and return to the surface.";
            }

            // Change the level or show the fail message.
            if (allowPass)
            {
                if (Change < 0 && CurrentLevel == 1)  // Player exits the dungeon
                    GameMode = DisplayMode.Victory;
                else
                {
                    CurrentLevel += Change;
                    CurrentMap = new MapLevel(CurrentLevel, CurrentPlayer, GameInventory);
                    CurrentMap.ShroudMap();
                    CurrentPlayer.Location = CurrentMap.GetOpenSpace(false);
                    CurrentMap.DiscoverRoom(CurrentPlayer.Location!.X, CurrentPlayer.Location.Y);
                }
            }
            else
                UpdateStatus(failMessage, false);

        }
        /// <summary>
        /// When the player identifies a certain inventory type, mark it
        /// so that future items will be identified.
        /// </summary>
        /// <param name="PriorityID">PriorityID of selected item</param>
        public void SetInventoryAsIdentified(InvTemplateID PriorityID)
        {
            Inventory? template = GameInventory.InventoryItems.FirstOrDefault(x => x.PriorityId == PriorityID);

            // Set the inventory template as identified
            if (template != null)
            {
                Debug.Print($"The player discovered a {template.ItemCategory.ToString()} called {template.RealName}.");
                template.IsIdentified = true;
            }

            // Set all instances in the player's inventory as identified.
            foreach (Inventory item in CurrentPlayer.CharacterInventory)
            {
                if (item.PriorityId == PriorityID)
                    item.IsIdentified = true;
            }

            // Take care of any remaining instances on the map.
            foreach (Inventory item in CurrentMap.MapInventory)
            {
                if (item.PriorityId == PriorityID)
                    item.IsIdentified = true;
            }
        }
        /// <summary>
        /// Search surrounding area for hidden items and display them.
        /// </summary>
        private void SearchForHidden()
        {
            // Search for hiden items and reveal them if found.            
            List<MapSpace> spaces;

            // Search if we roll within probability constant.
            if (rand.Next(1, 101) <= SEARCH_PCT)
            {
                UpdateStatus(" Searching ...", false);
                spaces = CurrentMap.GetSurrounding(CurrentPlayer.Location!, 1);

                foreach (MapSpace space in spaces)
                {
                    if (space.SearchRequired)
                    {
                        space.SearchRequired = false;
                        space.AltMapCharacter = null;
                    }
                }
            }
        }
        /// <summary>
        /// Move character in specified direction.
        /// </summary>
        /// <param name="player">Player object to be moved</param>
        /// <param name="direct">Direction enumeration reference</param>
        public void MovePlayer(Player player, MapLevel.Direction direct)
        {
            char visibleCharacter;
            bool canMove, stopMoving = false, turnComplete = false;
            int teleport = CurrentPlayer.Teleportation() * 10;
            int aggravate = CurrentPlayer.AggravationFactor() * 10;
            List<(bool Added, string Message, Inventory item)> addInventory;
            List<Inventory> invFound = new List<Inventory>(); Monster? monster = null;
            Dictionary<MapLevel.Direction, MapSpace> adjacent =
                CurrentMap.SearchAdjacent(player.Location!.X, player.Location.Y);            

            // If player is confused, there's a chance of reversed movement.
            if (player.Confused > 0 && rand.Next(100) > COIN_FLIP)
                direct = CurrentMap.GetDirection180(direct);

            // Move character if possible.
            // If player is currently teleporting around the map, they have
            // a 10% chance of teleporting on this move multipled by the teleportation
            // increment returned.
            if (teleport > 0 && rand.Next(1, 101) < teleport)
            {
                CurrentPlayer.Location = CurrentMap.GetOpenSpace(true);
                UpdateStatus("You feel a tug on your finger and the room changes around you.", false);
            }
            else
            {
                do
                {
                    // Inspect target character
                    if (adjacent.ContainsKey(direct))
                    {
                        visibleCharacter = CurrentMap.PriorityChar(adjacent[direct], false).DisplayChar;
                        invFound = CurrentMap.DetectInventory(adjacent[direct]);
                        monster = CurrentMap.DetectMonster(adjacent[direct]);
                    }
                    else
                    {
                        visibleCharacter = EMPTY.DisplayChar;
                        invFound!.Clear();
                        monster = null;
                    }

                    // The player can move if the visible character is within a room or a hallway and there's no monster there.
                    canMove = MapLevel.InhabitableSpacesGlyphList.Contains(visibleCharacter) ||
                        ((invFound.Count > 0) && monster == null);

                    if (canMove)
                    {
                        // Move the character.
                        player.Location = adjacent[direct];

                        // If the player has an automatic search activated ...
                        for (int i = 1; i <= player.AutoSearch(); i++)
                            SearchForHidden();

                        // If this is a doorway, determine if the room is lighted.
                        if (player.Location.MapCharacter.DisplayChar == ROOM_DOOR.DisplayChar && player.Blind == 0)
                            CurrentMap.DiscoverRoom(player.Location.X, player.Location.Y);

                        // Show the surrounding spaces if the player can see.
                        if (CurrentPlayer.Blind == 0)
                            CurrentMap.ShowSurrounding(player.Location);

                        // Discover the spaces surrounding the player and note if something is found.
                        stopMoving = CurrentMap.DetectObstruction(player.Location);

                        // If the player has just stepped on a trap ...
                        // 8/16/2026 - Levitation avoids traps and inventory.
                        if (adjacent[direct].MapCharacter.DisplayChar == TRAP.DisplayChar)
                            if (player.Floating == 0) { SpringTrap(CurrentPlayer, adjacent[direct]); }

                        // Respond to items on map.
                        if (invFound.Count > 0)
                        {
                            if (player.Floating == 0)
                            {
                                addInventory = CurrentPlayer.AddInventory(invFound);

                                // In this case, either everything will be added or nothing.
                                // Iterating to test for add is simple enough here ...
                                foreach (var (added, _, item) in addInventory)
                                {
                                    if (added)
                                        CurrentMap.MapInventory.Remove(item);
                                }                                

                                // ... but just look at the first item for the messages.
                                if (addInventory[0].Added)
                                {
                                    if (addInventory.Count > 1)
                                        UpdateStatus($"You picked up {ListingDescription(addInventory.Count, addInventory[0].item)}.", false);
                                    else
                                        UpdateStatus(addInventory[0].Message, false);
                                }
                                else
                                    UpdateStatus("You're carrying too much. You need to drop something first.", false);

                            }
                            else
                                UpdateStatus("You are not able to grab the object while levitating.", false);
                        }

                        // Player turn completed.
                        turnComplete = true;
                    }
                    else if (monster != null)
                    {
                        Attack(CurrentPlayer, monster, null, false);

                        // Player turn completed.
                        turnComplete = true;
                    }

                    // Complete turn if indicated.
                    if (turnComplete) { CompleteTurn(); }

                    // Determine if player can move automatically on FastPlay.  Three or more adjacent
                    // hallway spaces indicate a junction which needs to stop FastPlay.
                    adjacent = CurrentMap.SearchAdjacent(player.Location!.X, player.Location.Y);

                    // Stop moving if the dictionary doesn't contain the direction.
                    if (!stopMoving)
                        stopMoving = !adjacent.ContainsKey(direct);
                        
                } while (!stopMoving && invFound.Count == 0 && CanAutoMove(player.Location, adjacent[direct]));
            }

            // Check for the Ring of Aggravate Monsters or other irritating qualities.
            if (aggravate > 0 && rand.Next(1, 101) < aggravate)
                AggravateMonsters();

        }

        /// <summary>
        /// Attack routine with calculations - player attacking q
        /// </summary>
        /// <param name="Attacker">Player object as attacker</param>
        /// <param name="Defender">Monster object as defender</param>
        private void Attack(Player Attacker, Monster Defender, Inventory? Item, bool Charged = false)
        {
            int hitChance;
            bool hitSuccess;
            bool complete = false;
            int damage = 0;
            (int Min, int Max) damagePotential = Attacker.DamagePotential();
            Inventory? weapon = (Item == null ? CurrentPlayer.Wielding : Item);

            // Set the monster as the current opponent.
            CurrentPlayer.Opponent = Defender;

            // Chance of hitting - 30% + (5% * XP level) - (5% * monster armor class).
            // Hulk mode can be used for "testing" - certain punch with immediate kill.            
            hitChance = Attacker.Accuracy(Attacker, Defender);

            hitSuccess = (HulkMode || Charged) ? true : rand.Next(1, 101) <= hitChance;

            // Either way, if the monster wasn't angry before, it sure is now.
            Defender.Aggressive = true;

            // Random HP damage within weapon potential.
            if (hitSuccess)
            {
                UpdateStatus($"You hit the {Defender.CharacterName.ToLower()}.", false);
                Debug.Print($"The player hit the {Defender.CharacterName} with a {hitChance.ToString()} chance of hitting.");
                // Find and invoke the delegate if there is one.
                if (weapon != null && InventoryActions.TryGetValue(weapon.PriorityId, out var taskInfo))
                {
                    // Remove scrolls and potions from the player's inventory and invoke delegate.
                    if (weapon.ItemCategory == InvCategory.Potion || weapon.ItemCategory == InvCategory.Scroll)
                    {
                        CurrentPlayer.CharacterInventory.Remove(weapon);
                        CurrentPlayer.Wielding = null;
                    }
                    else if (weapon.ItemCategory == InvCategory.Wand || weapon.ItemCategory == InvCategory.Staff)
                    {
                        // If the player is wielding the item don't invoke the delegate.                        
                        if (!Charged)
                            taskInfo = null;
                    }
                    
                    if (weapon.ItemCategory == InvCategory.Potion)
                        UpdateStatus("The sound of the flask shattering echoes strangely and its contents spill over your opponent.", false);
                    else if (weapon.ItemCategory == InvCategory.Scroll)
                        UpdateStatus("The scroll gives off a quick flash of octarine light and disappears from your hand.", false);

                    // Delegates deal out any damage so the attack should be
                    // considered complete.
                    if (taskInfo != null) { 
                        taskInfo.Invoke(Defender);
                        complete = true;
                    }
                }

                if (!complete)
                {
                    // Hulk Mode cheat code for (*ahem*) testing.
                    damage = HulkMode ? Defender.MaxHP : rand.Next(damagePotential.Min, damagePotential.Max + 1);
                    Defender.HPDamage += damage;
                }

                // Invoke any inventory effects (e.g. Scroll of Confuse Monster) the player has right now.
                if (CurrentPlayer.InventoryEffect != null)
                    CurrentPlayer.InventoryEffect?.TargetFunction.Invoke();
            }
            else
            {
                // If an item was thrown, drop it on the map somewhere near the monster.
                if (Item != null && !Charged)
                    CurrentMap.AddInventoryNearby(Item, Defender.Location!, 3);
                Debug.Print($"The player missed the {Defender.CharacterName} with a {hitChance.ToString()} chance of hitting.");
                UpdateStatus($"You missed the {Defender.CharacterName.ToLower()}.", false);
            }

            // If the monster has been defeated, drop its inventory and remove it from the map.
            if (Defender.CurrentHP < 1)
            {
                CurrentPlayer.Opponent = null;

                if (Defender.Gold > 0)
                    CurrentMap.AddInventory(GameInventory.GetInventoryItem(InvTemplateID.Gold, Defender.Gold)!, Defender.Location!, true);

                foreach (Inventory item in Defender.CharacterInventory)
                    CurrentMap.AddInventoryNearby(item, Defender.Location!, 2);

                CurrentMap.ActiveMonsters.Remove(Defender);
                UpdateStatus($"You defeated the {Defender.CharacterName.ToLower()}.", false);
                CurrentPlayer.Experience += Defender.ExpReward + (int)(Defender.MaxHP / 6);
            }
        }
        /// <summary>
        /// Attack routine with calculation - monster attacking
        /// </summary>
        /// <param name="Attacker">Monster object as attacker</param>
        /// <param name="Defender">Player object as defender</param>
        private void Attack(Monster Attacker, Player Defender)
        {
            int hitChance, damage = 0;
            string statusUpdate;
            bool hitSuccess, strike;
            Inventory? armor = CurrentPlayer.Armor;

            // Set the attacker as the player's current opponent.
            Defender.Opponent = Attacker;

            // Chance of landing a punch: 50% + (5% * attacker min hit points)  - (5% * defender's total protecton)        

            hitChance = Attacker.Accuracy(Attacker, Defender);

            hitSuccess = rand.Next(1, 101) <= hitChance;

            // Random HP between monster's min and max attack damage.
            // Invoke special attack if there is one.
            if (hitSuccess)
            {
                UpdateStatus($"The {Attacker.CharacterName.ToLower()} hit you.", false);
                Debug.Print($"The {Attacker.CharacterName} hit you with a {hitChance.ToString()} chance of hitting.");
                if (Attacker.SpecialAttack != null)
                {
                    // Roll the dice on whether a special attack should be used.
                    strike = rand.Next(1, 101) < Attacker.SpecialAttackPct;

                    // No special attacks on Hulk Mode
                    if (strike && !HulkMode)
                    {
                        statusUpdate = Attacker.SpecialAttack.Invoke(Attacker, Defender, CurrentTurn);
                        if (statusUpdate.Length > 0)
                            UpdateStatus(statusUpdate, false);
                    }
                }

                // No damage on Hulk Mode
                damage = HulkMode ? 0 : rand.Next(Attacker.MinAttackDmg, Attacker.MaxAttackDmg + 1);

                // If the monster needs relocation, do that now.
                if (Attacker.Teleport)
                {
                    Attacker.Location = CurrentMap.GetOpenSpace(true);
                    Attacker.Teleport = false;
                }

                Defender.HPDamage += damage;
            }
            else
            {
                UpdateStatus($"The {Attacker.CharacterName.ToLower()} missed you.", false);
                Debug.Print($"The {Attacker.CharacterName} missed with a {hitChance.ToString()} chance of hitting.");
            }

            // If the player has been defeated, end the game.
            if (Defender.CurrentHP < 1)
            {
                CauseOfDeath = (GameTools.AddEnglishArticle(Attacker.CharacterName.ToLower()));
                GameMode = DisplayMode.GameOver;                
            }
        }
        /// <summary>
        /// Move the monster in response to player's move.
        /// </summary>
        /// <param name="monster">Monster object</param>
        public void MoveMonster(Monster monster)
        {
            int playerDistance;
            bool readyToMove;
            bool playerAdjacent = false;
            MapSpace? destinationSpace = null;

            // If the monster is confused, paralyzed, blind, decide if it's time to snap out of it.
            if (monster.Confused > 0 && monster.Confused <= CurrentTurn)
                monster.Confused = 0;

            if (monster.Immobile > 0 && monster.Immobile <= CurrentTurn)
                monster.Immobile = 0;

            if (monster.Blind > 0 && monster.Blind <= CurrentTurn)
                monster.Blind = 0;

            if (monster.Floating > 0 && monster.Floating <= CurrentTurn)
                monster.Floating = 0;

            // If the monster is sped up, check if it's time to slow down.
            if (monster.RelativeSpeed.ExpTurn > 0 && monster.RelativeSpeed.ExpTurn <= CurrentTurn)
                monster.RelativeSpeed = (1, 0);

            // Move monster if it's not paralyzed AND
            // (feels like moving OR is aggressive).
            readyToMove = monster.Immobile == 0 && 
                (rand.Next(1, 101) >= monster.Inertia || monster.Aggressive);

            if (readyToMove)
            {
                // EVALUATE THE MONSTER'S SURROUNDINGS

                // Get adjacent spaces.
                // Filter for inhabitable spaces, inventory or the player.
                Dictionary<MapLevel.Direction, MapSpace> adjacent =
                    CurrentMap.SearchAdjacent(monster.Location!.X, monster.Location.Y)
                        .Where(space =>
                        MapLevel.InhabitableSpacesGlyphList
                        .Contains(CurrentMap.PriorityChar(space.Value, false).DisplayChar) ||
                        CurrentMap.DetectInventory(space.Value).Count > 0 ||
                        CurrentPlayer.Location! == space.Value).ToDictionary();

                // Determine if player is in one of the adjacent spaces.
                // If the player has any stealth activated, don't see them.
                playerAdjacent = (adjacent.ContainsValue(CurrentPlayer.Location!) && CurrentPlayer.Stealth() == 0);

                // Get the current distance of the player from the monster.
                // Use whatever stealth increment the player has to fudge the distance.
                playerDistance = playerAdjacent ? 1 :
                    CurrentMap.GetDistance(CurrentPlayer.Location!, monster.Location) + CurrentPlayer.Stealth();

                // DECIDE ON A MOVE
                if(adjacent.Count > 0)  // If there are available spaces to move to.
                { 
                    // If the monster is confused, just pull a random element from the dictionary.
                    if (monster.Confused > 0 && rand.Next(100) < COIN_FLIP)
                        destinationSpace = adjacent.ElementAt(rand.Next(adjacent.Count - 1)).Value;

                    // Move toward the player if they are close enough and the monster is angry.
                    if (destinationSpace == null && monster.Aggressive)
                    {
                        if (playerAdjacent && monster.Aggressive)
                            destinationSpace = CurrentPlayer.Location!;
                        else if (playerDistance <= MAX_PURSUIT && monster.Aggressive)
                        {
                            // If the player is within pursuit distance, search the adjacent spaces
                            // for one that's available and closest to the player.
                            destinationSpace = adjacent
                                .MinBy(space => CurrentMap.GetDistance(space.Value, CurrentPlayer.Location!)).Value;
                        }
                    }
                    
                    // If there's a room door, let the monster decide if it should go through.
                    if (destinationSpace == null)
                    {                        
                        destinationSpace = adjacent
                            .Where(space => ROOM_DOOR.DisplayChar == space.Value.MapCharacter.DisplayChar).FirstOrDefault().Value;

                        if (destinationSpace != null && rand.Next(100) < COIN_FLIP) { destinationSpace = null; }
                    }

                    // If we still don't have a destination ...
                    if (destinationSpace == null)
                    {
                        if (monster.Direction != null 
                            && adjacent.ContainsKey((MapLevel.Direction)monster.Direction))
                            destinationSpace = adjacent[(MapLevel.Direction)monster.Direction];
                        else
                        {
                            monster.Direction = adjacent.ElementAt(rand.Next(adjacent.Count)).Key;
                            destinationSpace = adjacent[(MapLevel.Direction)monster.Direction];
                        }
                    }
                }

                // MOVE OR ATTACK
                if (destinationSpace != null)
                {
                    if (destinationSpace == CurrentPlayer.Location)
                        Attack(monster, CurrentPlayer);
                    else
                    {
                        monster.Location = destinationSpace;

                        if (destinationSpace.MapCharacter.DisplayChar == TRAP.DisplayChar)
                            SpringTrap(monster, destinationSpace);
                    }                        
                }
            }
        }

        /// <summary>
        /// In Fast Play, evaluate the next space in a given direciton for moving.
        /// </summary>
        /// <param name="Origin">Starting or current space</param>
        /// <param name="Target">Target space</param>
        /// <returns></returns>
        private bool CanAutoMove(MapSpace Origin, MapSpace Target)
        {
            // Determine if the player can keep moving in the
            // current direction. Target space must be eligible
            // and the same map character as the current space.
            // If the player is in a hallway, they must stop at any junctions.
            return FastPlay
                & CurrentMap.DetectMonster(Target) == null // No monster
                & CurrentMap.DetectInventory(Target).Count == 0 // No inventory  
                & Target.MapCharacter.DisplayChar == Origin.MapCharacter.DisplayChar
                & MapLevel.InhabitableSpacesGlyphList.Contains(CurrentMap.PriorityChar(Target, false).DisplayChar)
                & CurrentMap.SearchAdjacent(HALLWAY.DisplayChar, Origin.X, Origin.Y).Count < 3;
        }

        #endregion

        #region Command Keys
        /// <summary>
        /// Method for responding to key presses.
        /// </summary>
        /// <param name="KeyVal">ASCII value of key pressed.</param>
        /// <param name="Shift">If SHIFT is held down.</param>
        /// <param name="Control">If CTRL is held down.</param>
        public void KeyHandler(int KeyVal, bool Shift, bool Control)
        {
            // Process whatever key is sent by the form.
            // Putting a break point in this function to test causes it to lose keystrokes
            // following CTRL and SHIFT so they're not being sent here on their own anymore.
            // Transfer retained user input to local tuple for editing.

            keyHandled = false;
            char lowerCase = char.ToLower((char)KeyVal);            

            if (KeyVal == KEY_ESC)
            {
                // The ESC key cancels inventory operations in process.
                UserInput = (null, null, null);
                GameMode = DisplayMode.Primary;
                keyHandled = true;
                UpdateStatus("", false);
            }

            if (!keyHandled)
            {
                if (UserInput.ReturnFunction != null)
                {
                    // For letters, call the current return function.
                    if (lowerCase >= 'a' && lowerCase <= 'z')
                    {
                        UserInput.UserKey = lowerCase;
                        UserInput.ReturnFunction!();
                    }
                    else if (KeyVal >= (int)MapLevel.Direction.West &&
                        KeyVal <= (int)MapLevel.Direction.South)
                    {
                        UserInput.UserDirect = (MapLevel.Direction)KeyVal;
                        UserInput.ReturnFunction!();
                    }
                }
                else
                {
                    // If the map is showing, evaluate key presses by dictionary.
                    if (GameMode == DisplayMode.Primary)
                        if (KeyActions.TryGetValue(new recKeyChord(KeyVal, Control, Shift), out var taskInfo))
                            taskInfo.method.Invoke();
                }
                keyHandled = true;
            }

            // Complete turn if one was started.
            if (GameMode < DisplayMode.GameOver)
                if (TurnInProgress && UserInput.ReturnFunction == null) CompleteTurn();

            // Display the appropriate map mode
            switch (GameMode)
            {
                case DisplayMode.Primary:
                    RestoreMap();
                    break;
                case DisplayMode.Inventory:
                    CurrentMap.UpdateDisplayFromText(DisplayInventory());
                    break;
                case DisplayMode.Help:
                    CurrentMap.UpdateDisplayFromText(HelpScreen());
                    break;
                case DisplayMode.GameOver:
                    CurrentMap.UpdateDisplayFromText(RIPScreen());
                    break;
                case DisplayMode.Victory:
                    CurrentMap.UpdateDisplayFromText(VictoryScreen());
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Initialize all key commands with Action delegates and descriptions.
        /// </summary>
        private void InitializeCommands()
        {
            // Create searchable dictionary of key commands and delegates to methods.            
            KeyActions = new Dictionary<recKeyChord, (Action, string)>
            {
                {new recKeyChord(KEY_DOWNLEVEL, false, true), (DownStairsProc, "> - Go downstairs")},
                {new recKeyChord(KEY_UPLEVEL, false, true), (UpstairsProc, "< - Go upstairs (requires amulet)")},
                {new recKeyChord(KEY_F, false, true), (FastPlayProc, "F - Fast Play ON / OFF")},
                {new recKeyChord(KEY_P, false, true), (PutOnRing, "P - Put on ring")},
                {new recKeyChord(KEY_LBRACE, false, true), (RemoveLeftRing, "{ - Remove ring from left hand")},
                {new recKeyChord(KEY_RBRACE, false, true), (RemoveRightRing, "} - Remove ring from right hand")},
                {new recKeyChord(KEY_W, false, true), (WearArmor, "W - Wear armor")},
                {new recKeyChord(KEY_T, false, true), (RemoveArmorProc, "T - Remove armor")},
                {new recKeyChord(KEY_SOUTH, false, false), (SouthProc, "Down arrow - Move south")},
                {new recKeyChord(KEY_WEST, false, false), (WestProc, "Left arrow - Move west")},
                {new recKeyChord(KEY_NORTH, false, false), (NorthProc, "Up arrow - Move north")},
                {new recKeyChord(KEY_EAST, false, false), (EastProc, "Right arrow - Move east")},
                {new recKeyChord(KEY_Q, false, false), (QuaffPotion, "q - Quaff potion")},
                {new recKeyChord(KEY_R, false, false), (ReadScroll, "r - Read scroll")},
                {new recKeyChord(KEY_S, false, false), (SearchProc, "s - Search for item")},
                {new recKeyChord(KEY_E, false, false), (Eat, "e - Eat food")},
                {new recKeyChord(KEY_I, false, false), (InventoryProc, "i - Show inventory")},
                {new recKeyChord(KEY_D, false, false), (DropInventory, "d - Drop item")},
                {new recKeyChord(KEY_W, false, false), (Wield, "w - Wield a weapon")},
                {new recKeyChord(KEY_T, false, false), (ThrowItem, "t - Throw item")},
                {new recKeyChord(KEY_Z, false, false), (Zap, "z - Zap with wand / staff")},
                {new recKeyChord(KEY_HELP, false, true), (HelpProc, "? - Show help screen")},
                {new recKeyChord(KEY_D, true, false), (DevModeProc, "CTRL-D - Dev Mode ON / OFF")},
                {new recKeyChord(KEY_N, true, false), (NewMapProc, "CTRL-N - Draw new map (Dev mode)")},
                {new recKeyChord(KEY_H, true, false), (HulkModeProc, "CTRL-H - Hulk mode (cheat)")},
            };

            //Searchable dictionary field to hold delegates for inventory items.
            // Matches inventory templates from the Inventory class to delegate methods in Game.
            InventoryActions = new Dictionary<InvTemplateID, Action<Character>>
            {
                {InvTemplateID.ScrollOfIdentify, ScrollOfIdentifyBegin},
                {InvTemplateID.ScrollOfMagicMapping, ScrollOfMagicMapping},
                {InvTemplateID.ScrollOfEnchantArmor, ScrollOfEnchantArmor},
                {InvTemplateID.ScrollOfEnchantWeapon, ScrollOfEnchantWeapon},
                {InvTemplateID.ScrollOfFoodDetection, ScrollOfFoodDetection},
                {InvTemplateID.ScrollOfLight, ScrollOfLight},
                {InvTemplateID.ScrollOfConfuseMonster, ScrollOfConfuseMonsterBegin},
                {InvTemplateID.ScrollOfRemoveCurse, ScrollOfRemoveCurse},
                {InvTemplateID.ScrollOfSleep, ScrollOfSleep},
                {InvTemplateID.ScrollOfTeleportation, ScrollOfTeleportation},
                {InvTemplateID.ScrollOfAggravateMonsters, ScrollOfAggravateMonsters},
                {InvTemplateID.ScrollOfCreateMonster, ScrollOfCreateMonster},
                {InvTemplateID.ScrollOfGoldDetection, ScrollOfGoldDetection},
                {InvTemplateID.ScrollOfHoldMonsters, ScrollofHoldMonsters},
                {InvTemplateID.ScrollOfProtectArmor, ScrollOfProtectArmor},
                {InvTemplateID.ScrollOfClearMonsters, ScrollOfClearMonsters},
                {InvTemplateID.ScrollOfBlankPaper, ScrollOfPaper},
                {InvTemplateID.PotionOfGainStrength, PotionOfGainStrength},
                {InvTemplateID.PotionOfHealing, PotionOfHealing},
                {InvTemplateID.PotionOfLevitation, PotionOfLevitation},
                {InvTemplateID.PotionOfMagicDetection, PotionOfMagicDetection},
                {InvTemplateID.PotionOfMonsterDetection, PotionOfMonsterDetection},
                {InvTemplateID.PotionOfSeeInvisible, PotionOfSeeInvisible},
                {InvTemplateID.PotionOfExtraHealing, PotionOfExtraHealing},
                {InvTemplateID.PotionOfHasteSelf, PotionOfHasteSelf},
                {InvTemplateID.PotionOfRaiseLevel, PotionOfRaiseLevel},
                {InvTemplateID.PotionOfRestoreStrength, PotionOfRestoreStrength},
                {InvTemplateID.PotionOfBlindness, PotionOfBlindness},
                {InvTemplateID.PotionOfConfusion, PotionOfConfusion},
                {InvTemplateID.PotionOfHallucination, PotionOfHallucination},
                {InvTemplateID.PotionOfParalysis, PotionOfParalysis},
                {InvTemplateID.PotionOfPoison, PotionOfPoison},
                {InvTemplateID.PotionOfThirstQuenching, PotionOfThirstQuenching},
                {InvTemplateID.StaffOfLight, StaffOfLight},
                {InvTemplateID.StaffOfStriking, StaffOfStriking},
                {InvTemplateID.StaffOfMagicMissile, StaffOfMagicMissile},
                {InvTemplateID.StaffOfDrainLife, StaffOfDrainLife},
                {InvTemplateID.StaffOfCancellation, StaffOfCancellation},
                {InvTemplateID.StaffOfNothing, StaffOfNothing},
                {InvTemplateID.WandOfFire, WandOfFire},
                {InvTemplateID.WandOfCold, WandOfCold},
                {InvTemplateID.WandOfHasteMonster, WandOfHasteMonster},
                {InvTemplateID.WandOfPolymorph, WandOfPolymorph},
                {InvTemplateID.WandOfHoldMonster, WandOfHoldMonster},
                {InvTemplateID.WandOfTeleportAway, WandOfTeleportAway},
                {InvTemplateID.WandOfNothing, WandOfNothing},
            };

            // Trap delegates and probability of occurrence.
            Traps = new Dictionary<Action<Character>, int>
            {
                {TrapArrow, 100},
                {TrapDoor, 100 },
                {TrapBear, 100 },
                {TrapSleepingGas, 100 },
                {TrapDart, 100 },
                {TrapRust, 100 },
                {TrapTeleport, 100 }
            };
        }

        private void WandOfNothing(Character character)
        {
            UpdateStatus($"The wand sparks fitfully and then ... nothing.", false);
        }

        private void WandOfTeleportAway(Character character)
        {
            if (character is Player)
            {
                UpdateStatus($"There is nothing there to teleport.", false);
            }
            else
            {
                ((Monster)character).Location = CurrentMap.GetOpenSpace(true);
                UpdateStatus($"Won't be seeing him for a little while ...", false);
            }
        }

        private void WandOfHoldMonster(Character character)
        {
            if (character is Player)
            {
                UpdateStatus($"The air becomes very still.", false);
            }
            else
            {
                ((Monster)character).Immobile = CurrentTurn + 100;
                UpdateStatus($"A blast of energy shooots out from the wand and envelopes the monster, holding it in place.", false);
            }
        }

        private void WandOfPolymorph(Character character)
        {
            MapSpace location;

            if (character is Player)
            {
                UpdateStatus($"You sense endless possibilities, none of them really great.", false);
            }
            else
            {
                // Remove monster from ActiveMonsters list and create another one in its place.
                location = ((Monster)character).Location!;
                CurrentPlayer.Opponent = null;
                CurrentMap.ActiveMonsters.Remove((Monster)character);
                CurrentMap.AddMonsters(1, [location]);
            }
        }

        private void WandOfHasteMonster(Character character)
        {
            if (character is Player)
            {
                UpdateStatus($"You feel a strange quickening sensation from the wand but nothing happens.", false);
            }
            else
            {
                ((Monster)character).RelativeSpeed = (2, CurrentTurn + 999);
                UpdateStatus($"The monster starts moving much faster.", false);
            }
        }

        private void WandOfCold(Character character)
        {
            if (character is Player)
            {
                UpdateStatus($"A blast of ice jumps from the wand and hits the far wall.", false);
            }
            else
            {
                UpdateStatus($"A blast of ice shoots from the wand and hits the {((Monster)character).CharacterName}.", false);
                ((Monster)character).HPDamage += rand.Next(6, 37);
            }
        }

        private void WandOfFire(Character character)
        {
            if (character is Player)
            {
                UpdateStatus($"Fire jumps from the wand and hits the far wall.", false);
            }
            else
            {
                UpdateStatus($"Fire shoots from the wand and hits the {((Monster)character).CharacterName}.", false);
                ((Monster)character).HPDamage += rand.Next(6, 37);
            }
        }

        private void StaffOfNothing(Character character)
        {
            UpdateStatus($"The staff sparks briefly and then ... nothing.", false);
        }

        private void StaffOfCancellation(Character character)
        {
            if (character is Player)
            {
                UpdateStatus($"The charge from the staff fades into the distance.", false);
            }
            else
            {
                ((Monster)character).SpecialAttack = null;
                UpdateStatus($"The {((Monster)character).CharacterName} is surrounded by a glow which flickers to nothing. It looks unsettled.", false);
            }
        }

        private void StaffOfDrainLife(Character character)
        {
            int hpCost;

            if (CurrentPlayer.CurrentHP < 2)
                hpCost = 0;
            else
                hpCost = (int)(CurrentPlayer.CurrentHP / 2);

            if (hpCost > 0)
            {
                // Substract half of player's remaining hit points.
                CurrentPlayer.HPDamage += hpCost;
                UpdateStatus("You feel some of the life drain out of you.", false);

                if (character is Monster)
                {
                    ((Monster)character).HPDamage += hpCost;
                    UpdateStatus($"The {((Monster)character).CharacterName} looks weaker now..", false);
                }
            }
            else
            {
                UpdateStatus("You are too weak to use this staff.", false);
            }
        }

        private void StaffOfMagicMissile(Character character)
        {
            if (character is Player)
                UpdateStatus($"The missle explodes against the far wall.", false);
            else
            {
                ((Monster)character).HPDamage += rand.Next(5, 11);
                UpdateStatus($"The missile hits the {((Monster)character).CharacterName} and dazes it for a moment.", false);
            }
                
        }

        private void StaffOfStriking(Character character)
        {
            bool damageBonus = rand.Next(1, 101) <= 20;

            if (character is Player)
                UpdateStatus("The bolt from the staff dissipates harmlessly in the distance.", false);
            else
            {
                if (damageBonus)
                    ((Monster)character).HPDamage += rand.Next(3, 25) + 9;
                else
                    ((Monster)character).HPDamage += rand.Next(1, 9) + 3;
                UpdateStatus($"The bolt from the staff strikes {((Monster)character).CharacterName} dead on.", false);
            }
        }

        private void StaffOfLight(Character character)
        {
            if (CurrentPlayer.Location != null)
                CurrentMap.LightUpRoom(CurrentPlayer.Location.X, CurrentPlayer.Location.Y);

            if (character is Player)
                UpdateStatus("The entire room is lit with an unearthly glow.", false);
            else
                UpdateStatus("The monster seems dazzled for a moment.", false);
        }

        #endregion

        #region Potion Methods

        /// <summary>
        /// A potion that just displays a message - thirst quencher.
        /// </summary>
        private void PotionOfThirstQuenching(Character character)
        {
            List<string> fruits = ["lemon", "blueberry", "mango", "banana", "kiwi", "orange", "nectarine",
                "blackberry", "cranberry", "watermelon", "grape", "cherry", "peach", "apple", "dates", "papaya"];

            if (character is Player)
                UpdateStatus($"An excellent thirst quencher with a hint of {fruits[rand.Next(fruits.Count - 1)]} and a slight fizz.", false);
            else
                UpdateStatus($"'Mmmm .... {fruits[rand.Next(fruits.Count - 1)]}!'", false);
        }

        /// <summary>
        /// A potion that takes from 1 to 3 hit points away from the player, or monster if thrown.
        /// </summary>
        private void PotionOfPoison(Character character)
        {
            character.HPDamage += rand.Next(4);

            if (character is Player)
                UpdateStatus("You feel rather sick now.", false);
            else
                UpdateStatus("The monster looks a little greener than usual ... 'Uuurp ...'", false);
        }

        /// <summary>
        /// Paralyzes the player for three turns.
        /// </summary>
        private void PotionOfParalysis(Character character)
        {
            character.Immobile = CurrentTurn + 3;

            if (character is Player)
                UpdateStatus("This is a potion of paralysis. You can't move.", false);
            else
                UpdateStatus("The monster is frozen in place.", false);
        }
        /// <summary>
        /// Make the player hallucinate for the next 250 turns.
        /// </summary>
        private void PotionOfHallucination(Character character)
        {
            if (character is Player)
            {
                CurrentPlayer.Hallucinating = CurrentTurn + 250;
                UpdateStatus("Ooooh ... pretty colors ... why are the walls melting ...?", false);
                UpdateStatus("That was a Potion of Hallucination. Enjoy the show.", false);
            }
            else
            {
                character.Confused = CurrentTurn + 250;
                UpdateStatus("The creature looks very confused and starts pawing at the air.", false);
            }
        }

        /// <summary>
        /// Confuses the player for 25 turns.
        /// </summary>
        private void PotionOfConfusion(Character character)
        {
            character.Confused = CurrentTurn + 25;

            if (character is Player)
                UpdateStatus("You feel very confused.", false);
            else
                UpdateStatus($"The {character.CharacterName} appears confused.", false);
        }

        /// <summary>
        /// Blinds the player for 250 turns.
        /// </summary>
        private void PotionOfBlindness(Character character)
        {
            if (character is Player)
            {
                character.Blind = CurrentTurn + 250;
                UpdateStatus("You can't see.", false);
            }
            else
            {
                character.Confused = CurrentTurn + 250;
                UpdateStatus("The monster looks very disoriented.", false);
            }                
        }

        /// <summary>
        /// Restores the user to full strength.
        /// </summary>
        private void PotionOfRestoreStrength(Character character)
        {
            if(character is Player)
            {
                if (CurrentPlayer.StrengthMod < 0)
                    CurrentPlayer.StrengthMod = 0;

                UpdateStatus("You feel a warm surge of energy flow through you.", false);
            }
            else
                UpdateStatus("'That must be a real buzz for you but it doesn't do anything for me.'", false);
        }
        /// <summary>
        /// Raise the player to the next experience level by increasing
        /// their hit points.
        /// </summary>
        private void PotionOfRaiseLevel(Character character)
        {
            if (character is Player)
                CurrentPlayer.Experience = CurrentPlayer.NextExpLevelUp + 1;

            UpdateStatus("You suddenly feel much more skillful.", false);
        }
        /// <summary>
        /// Make the character (player or monster) faster for 50 turns.
        /// </summary>
        /// <param name="character"></param>
        private void PotionOfHasteSelf(Character character)
        {
            character.RelativeSpeed = (character.RelativeSpeed.Speed + 1, CurrentTurn + 50);
            UpdateStatus("You feel yourself moving much faster.", false);
        }
        /// <summary>
        /// Like a potion of healing but double-strength.
        /// </summary>
        private void PotionOfExtraHealing(Character character)
        {
            if (character is Player)
            {
                int healing = CurrentPlayer.ExperienceLevel() * rand.Next(1, 9);
                CurrentPlayer.Healing(healing, CurrentTurn - 1);
                UpdateStatus("Oh, that feels MUCH better ...", false);
            }
            else
            {
                character.HPDamage = 0;
                character.Blind = 0;
                character.Confused = 0;
                UpdateStatus("That might have been a mistake. The monster suddenly looks much healthier.", false);
            }

        }
        /// <summary>
        /// See invisible creatures. Since we don't have any yet, let's just cure blindness.
        /// </summary>
        /// <param name="character"></param>
        private void PotionOfSeeInvisible(Character character)
        {
            if (character is Player)
            {
                if (character.Blind > 0)
                {
                    character.Blind = 0;
                    UpdateStatus("You can see again.", false);
                }
                else
                    UpdateStatus("You see odd movements you can't quite explain out of the corner of your eye.", false);
            }
            else
            {
                if (character.Blind > 0)
                {
                    character.Blind = 0;
                    UpdateStatus("The creature's eyes clear, it looks at you and grins ...", false);
                }
                else
                    UpdateStatus("'I see all I need to see, just fine ...'", false);
            }                

        }
        /// <summary>
        /// Turn on monster detection for 50 turns.
        /// </summary>
        private void PotionOfMonsterDetection(Character character)
        {
            if (character is Player)
            {
                CurrentPlayer.InventoryEffect = (CurrentTurn + 50, PotionOfMonsterDetectionTrack);
                CurrentMap.ShowAllMonsters();
                UpdateStatus("This place is getting really popular lately.", false);
            }
            else
                UpdateStatus("The monster growls at you 'If I fall, my friends will avenge me.'", false);
        }
        /// <summary>
        /// Renew monster visiblity
        /// </summary>
        private void PotionOfMonsterDetectionTrack()
        {
            CurrentMap.ShowAllMonsters();
        }
        /// <summary>
        /// Show all protected or cursed items on map.
        /// 8/17/2026 - InventoryEffect needs to be used since RemoteSight spaces
        /// need to be cleared on each turn.
        /// </summary>
        private void PotionOfMagicDetection(Character character)
        {
            if (character is Player)
            {
                if (CurrentMap.ShowMagicItems()) {
                    CurrentPlayer.InventoryEffect = (CurrentTurn + 50, PotionOfMagicDetectionTrack);
                    UpdateStatus("You sense the presence of magic on this level.", false);
                }
                else
                    UpdateStatus("The magic seems to be gone from this place.", false);
            }
        }
        /// <summary>
        /// Renew magic item visibility
        /// </summary>
        /// <param name="character"></param>
        private void PotionOfMagicDetectionTrack()
        {
            CurrentMap.ShowMagicItems();
        }
        /// <summary>
        /// Turn on the Floating property for the character.
        /// </summary>
        /// <param name="character"></param>
        private void PotionOfLevitation(Character character)
        {
            character.Floating = CurrentTurn + 250;

            if (character is Player)
                UpdateStatus("You find yourself floating a few feet above the floor.", false);
            else
                UpdateStatus("The monster is now airborne and looking very annoyed ... '*sigh*, really??'", false);
        }
        /// <summary>
        /// From Sicherman.net/rvm.html - Increase player's hit points, though not above maximum, by throwing 
        /// a number of four-sided dice equal to experience level. If hit points are at maximum, raise 
        /// the maximum +1. Also cures blindness, confusion, and hallucination.
        /// </summary>
        private void PotionOfHealing(Character character)
        {
            int healing = CurrentPlayer.ExperienceLevel() * rand.Next(1, 5);

            if (character is Player)
            {
                CurrentPlayer.Healing(healing, CurrentTurn - 1);
                UpdateStatus("You feel better now.", false);
            }
            else
            {
                character.HPDamage -= healing;
                character.Blind = 0;
                character.Confused = 0;
                UpdateStatus("The monster looks healthier now. - 'Gee, thanks! I'll try to make this quick.'", false);
            }
        }

        /// <summary>
        /// Raise the player's strength by 1.
        /// </summary>
        private void PotionOfGainStrength(Character character)
        {
            if (character is Player)
            {
                if (CurrentPlayer.StrengthMod < 0)
                    CurrentPlayer.StrengthMod++;
                else
                    CurrentPlayer.MaxStrength++;

                UpdateStatus("You suddenly feel much stronger.", false);
            }
            else
                UpdateStatus("The monster looks at you ... 'What was that?'", false);
        }
        #endregion

        #region KeyProcs

        private void InventoryProc()
        {
            //Show the inventory.
            GameMode = DisplayMode.Inventory;
        }
        private void SearchProc()
        {
            // Search for hidden items
            TurnInProgress = true;
            SearchForHidden();
        }
        private void WestProc()
        {
            // Move player west
            MovePlayer(CurrentPlayer, MapLevel.Direction.West);
        }
        private void NorthProc()
        {
            // Move player north
            MovePlayer(CurrentPlayer, MapLevel.Direction.North);
        }
        private void EastProc()
        {
            // Move player east
            MovePlayer(CurrentPlayer, MapLevel.Direction.East);
        }
        private void SouthProc()
        {
            // Move player south
            MovePlayer(CurrentPlayer, MapLevel.Direction.South);
        }
        /// <summary>
        /// Allows the dev to cycle through many maps for testing
        /// </summary>
        private void NewMapProc()
        {
            // Show new map if in Dev mode.
            if (DevMode)
                ReplaceMap();
        }
        /// <summary>
        /// Hulk mode is a cheat code that lets the player quickly kill monsters.
        /// </summary>
        private void HulkModeProc()
        {
            // Enable / disable hulk mode.
            // Monsters killed with a single punch.
            HulkMode = !HulkMode;
            UpdateStatus(HulkMode ? "Hulk Mode ON" : "Hulk Mode OFF", false);

        }
        /// <summary>
        /// Turn Dev Mode ON / OFF
        /// </summary>
        private void DevModeProc()
        {
            // Toggle Dev mode
            DevMode = !DevMode;
            UpdateStatus(DevMode ? "Developer Mode ON" : "Developer Mode OFF", false);
        }
        private void RemoveArmorProc()
        {
            // Take off armor
            TurnInProgress = true;
            RemoveArmor();
        }
        private void RemoveLeftRing()
        {
            // Take off ring
            TurnInProgress = true;
            RemoveRing(RingHand.Left);
        }
        private void RemoveRightRing()
        {
            // Take off ring
            TurnInProgress = true;
            RemoveRing(RingHand.Right);
        }
        private void HelpProc()
        {
            // Display help screen.
            GameMode = DisplayMode.Help;
        }
        /// <summary>
        /// Go up staircase if possible.
        /// </summary>
        private void UpstairsProc()
        {           
            TurnInProgress = true;
            if (CurrentPlayer.Location!.MapCharacter.DisplayChar == STAIRWAY.DisplayChar)
                ChangeLevel(-1);
            else
                UpdateStatus("There's no stairway here.", false);
        }
        /// <summary>
        /// Go down staircase if possible. 
        /// </summary>
        private void DownStairsProc()
        {            
            TurnInProgress = true;

            if (CurrentPlayer.Location!.MapCharacter.DisplayChar == STAIRWAY.DisplayChar)
                if (CurrentPlayer.Floating == 0)
                    ChangeLevel(1);
                else
                    UpdateStatus(" You're too far off the ground to reach the stairway.", false);
            else
                UpdateStatus(" There's no stairway here.", false);
        }
        /// <summary>
        /// Turn Fast Play ON / OFF, enables player to continuously move until an obstruction.
        /// </summary>
        private void FastPlayProc()
        {
            // Fast Play Toggle
            FastPlay = !FastPlay;
            UpdateStatus(FastPlay ? "Fast Play mode ON." : "Fast Play mode OFF", false);
        }
        /// <summary>
        /// Wield a specific weapon.
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns></returns>
        private void Wield()
        {
            bool slotsAvail = InventoryDisplay(CurrentPlayer.CharacterInventory).Count + 1 <= Player.INVENTORY_LIMIT;
            List<Inventory> items;            

            if (UserInput.UserKey == null)
                TurnInProgress = true;

            if (GameMode != DisplayMode.Inventory)
            {
                // Verify the player has something they can wield.
                items = (from inv in CurrentPlayer.CharacterInventory
                         where inv.IsWieldable
                         select inv).ToList();

                if (items.Count > 0)
                {
                    // If there's a weapon, show the inventory
                    // and let the player select it.  Set to return and exit.
                    GameMode = DisplayMode.Inventory;
                    UpdateStatus(" Please select an item to wield.", false);
                    UserInput = (Wield, null, null);
                }
                else
                    // Otherwise, their hand-to-hand skills better be good.
                    UpdateStatus(" You don't have anything that can be used as a weapon.", false);
            }
            else
            {
                // Get the selected item.
                items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                         where InventoryLine.ID == UserInput.UserKey
                         select InventoryLine.InvItem).ToList();

                if (items.Count > 0)
                {
                    // Call the appropriate delegate and remove the item
                    // from inventory.
                    if (!items[0].IsWieldable)
                    {
                        if (items[0].ItemCategory == InvCategory.Food)
                            if (rand.Next(1, 101) < COIN_FLIP)
                                UpdateStatus(" Dungeon food is only dangerous to you. Try something else.", false);
                            else
                                UpdateStatus(" What is this ... a food fight? Try something else.", false);
                        else if (items[0].ItemCategory == InvCategory.Gold)
                                UpdateStatus(" Save your gold and use an actual weapon.", false);
                        else
                            UpdateStatus(" That's not an effective weapon. Pick something else.", false);
                    }
                    else
                    {
                        if ((items[0].IsGroupable && slotsAvail) || !items[0].IsGroupable)
                        {
                            // If the player is wielding something already, set it's groupable setting 
                            // back to default.
                            if(CurrentPlayer.Wielding != null)
                            {
                                CurrentPlayer.Wielding.IsGroupable = 
                                    GameInventory.GetInventoryItem(CurrentPlayer.Wielding.PriorityId, 1)!.IsGroupable;                                
                            }
                            
                            // Ungroup selected item and set it as wielded.
                            items[0].IsGroupable = false;
                            CurrentPlayer.Wielding = items[0];
                            UpdateStatus($"You are now wielding {ListingDescription(1, items[0])}.", false);
                        }
                        else
                        {
                            UpdateStatus($"You're carrying too much to wield that right now.", false);
                        }
                    }
                }
                else
                {
                    // Process non-existent option.
                    UpdateStatus(" Please select something to wield.", false);
                }

                UserInput = (null, null, null);
                GameMode = DisplayMode.Primary;
            }
        }
        /// <summary>
        /// Put on a specific ring.
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns>True / False indicating if item was sucessfuly worn</returns>
        private void PutOnRing()
        {
            string hand = "";
            List<Inventory> items;

            if (UserInput.UserKey == null)
                TurnInProgress = true;

            if (GameMode != DisplayMode.Inventory)
            {
                if (CurrentPlayer.LeftHand != null && CurrentPlayer.RightHand != null)
                    UpdateStatus(" You have rings on both hands. You must remove one first.", false);
                else
                {
                    // Verify the player has a ring in inventory.
                    items = (from inv in CurrentPlayer.CharacterInventory
                             where inv.ItemCategory == InvCategory.Ring
                             select inv).ToList();

                    if (items.Count > 0)
                    {
                        // If there are rings, show the inventory
                        // and let the player select it.  Set to return and exit.
                        GameMode = DisplayMode.Inventory;
                        UpdateStatus(" Please select a ring to wear.", false);
                        UserInput = (PutOnRing, null, null);
                    }
                    else
                        // Otherwise, they're stuck with whatever they have.
                        UpdateStatus(" You don't have any rings in inventory.", false);
                }
            }
            else
            {
                // Get the selected item.
                items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                         where InventoryLine.ID == UserInput.UserKey
                         select InventoryLine.InvItem).ToList();

                if (items.Count > 0)
                {
                    if (items[0].ItemCategory != InvCategory.Ring)
                    {
                        UpdateStatus(" You can't wear that on your finger!", false);
                        GameMode = DisplayMode.Primary;
                    }
                    else
                    {
                        // If the player selects a valid item, add it to an available hand..
                        if (CurrentPlayer.LeftHand == null)
                        {
                            CurrentPlayer.LeftHand = items[0];
                            hand = "left";
                        }
                        else if (CurrentPlayer.RightHand == null)                            
                        {
                            CurrentPlayer.RightHand = items[0];
                            hand = "right";
                        }                            
                        else
                            UpdateStatus(" You have rings on both hands. You must remove one first.", false);

                        if (hand.Length > 0)
                        {   
                            // Identify rings when they are put on a hand. They might not come off, after all.
                            if (!items[0].IsIdentified)
                            {
                                SetInventoryAsIdentified(items[0].PriorityId);

                                if(items[0].ActivateMessage.Length > 1)
                                    UpdateStatus(items[0].ActivateMessage, false);
                            }

                            UpdateStatus($"You are now wearing {ListingDescription(1, items[0])} on your {hand} hand.", false);
                        }
                    }
                }
                else
                {
                    // Process non-existent option.
                    UpdateStatus(" Please select a ring to wear.", false);
                }

                UserInput = (null, null, null);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;

        }
        /// <summary>
        /// Remove ring from player hand.
        /// </summary>
        private void RemoveRing(RingHand LeftOrRight)
        {
            string status = "";
            Inventory? ring;

            // Get the correct hand.
            ring = (LeftOrRight == RingHand.Left) ? CurrentPlayer.LeftHand : CurrentPlayer.RightHand;            

            if (ring != null && !ring.IsCursed)
            {
                // If there's a ring and it's not cursed, remove it.
                if (LeftOrRight == RingHand.Left)
                    CurrentPlayer.LeftHand = null;
                else
                    CurrentPlayer.RightHand = null;
                
                status = $"You removed {ListingDescription(1, ring)}. ";
                
                // Show the deactivation message if there is one.
                if (ring.DeactivateMessage.Length > 0)
                    status += ring.DeactivateMessage;
            }
            else if (ring != null && ring.IsCursed)
                status = "You try to remove the ring but it's cursed.";
            else
                status = "You aren't wearing a ring on that hand.";

            UpdateStatus(status, false);
        }
        /// <summary>
        /// Wear specified armor.
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns>True / False indicating if item was sucessfuly worn</returns>
        private void WearArmor()
        {
            List<Inventory> items;

            if (UserInput.UserKey == null)
                TurnInProgress = true;

            if (GameMode != DisplayMode.Inventory)
            {
                if (CurrentPlayer.Armor != null)
                    UpdateStatus(" You are already wearing armor. You must take it off first.", false);
                else
                {
                    // Verify the player has armor in inventory.
                    items = (from inv in CurrentPlayer.CharacterInventory
                             where inv.ItemCategory == InvCategory.Armor
                             select inv).ToList();

                    if (items.Count > 0)
                    {
                        // If there's armor, show the inventory
                        // and let the player select it.  Set to return and exit.
                        GameMode = DisplayMode.Inventory;
                        UpdateStatus(" Please select an armor to wear.", false);
                        UserInput = (WearArmor, null, null);
                    }
                    else
                        // Otherwise, they're stuck with whatever they have.
                        UpdateStatus(" You don't have any armor in inventory.", false);
                }
            }
            else
            {
                // Get the selected item.
                items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                         where InventoryLine.ID == UserInput.UserKey
                         select InventoryLine.InvItem).ToList();

                if (items.Count > 0)
                {
                    if (items[0].ItemCategory != InvCategory.Armor)
                    {
                        UpdateStatus(" You can't wear that.", false);
                        GameMode = DisplayMode.Primary;
                    }
                    else
                    {
                        // If the player selects a valid item, add it as their armor and identify it.
                        CurrentPlayer.Armor = items[0];

                        if (!items[0].IsIdentified)
                            items[0].IsIdentified = true;

                        UpdateStatus($"You are now wearing {ListingDescription(1, items[0])}.", false);
                    }
                }
                else
                {
                    // Process non-existent option.
                    UpdateStatus(" Please select some armor to wear.", false);
                }

                UserInput  = (null, null, null);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;

        }
        /// <summary>
        /// Remove current armor from player.
        /// </summary>
        private void RemoveArmor()
        {
            string status = "";
            Inventory? armor = CurrentPlayer.Armor;

            if (armor != null && !armor.IsCursed)
            {
                CurrentPlayer.Armor = null;
                status = $"You removed {armor.RealName}";
            }
            else if (armor != null && armor.IsCursed)
                status = "You try to remove the armor but it's cursed.";
            else
                status = "You aren't wearing any armor.";

            UpdateStatus(status, false);
        }
        /// <summary>
        /// Eat specified food.
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns>True / False indicating if item was eaten</returns>
        private void Eat()
        {
            List<Inventory> items;
            int foodValue = 0;

            if (UserInput.UserKey == null)
                TurnInProgress = true;

            if (GameMode != DisplayMode.Inventory)
            {
                // Verify the player has something they can eat.
                items = (from inv in CurrentPlayer.CharacterInventory
                         where inv.ItemCategory == InvCategory.Food
                         select inv).ToList();

                if (items.Count > 0)
                {
                    // If there's something edible, show the inventory
                    // and let the player select it.  Set to return and exit.
                    GameMode = DisplayMode.Inventory;
                    UpdateStatus(" Please select something to eat.", false);
                    UserInput = (Eat, null, null);
                }
                else
                    // Otherwise, they'll be hungry for awhile.
                    UpdateStatus("You don't have anything to eat.", false);
            }
            else
            {
                // Get the selected item.
                items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                         where InventoryLine.ID == UserInput.UserKey
                         select InventoryLine.InvItem).ToList();

                if (items.Count > 0)
                {
                    // Call the appropriate delegate and remove the item
                    // from inventory.
                    if (items[0].ItemCategory != InvCategory.Food)
                        UpdateStatus(" You can't eat THAT!", false);
                    else
                    {
                        // Determine next hunger turn.
                        foodValue = rand.Next(MIN_FOODVALUE, MAX_FOODVALUE + 1);
                        CurrentPlayer.HungerTurn += foodValue;
                        CurrentPlayer.HungerState = Player.HungerLevel.Satisfied;
                        
                        // Cursed food just tastes really bad ... for now.
                        if (items[0].IsCursed)
                            UpdateStatus("Ugh...that food tastes awful.", false);
                        else
                            UpdateStatus("Mmmm, that hit the spot.", false);

                        CurrentPlayer.CharacterInventory.Remove(items[0]);                        
                        // Reward a strength point if needed.
                        if (CurrentPlayer.StrengthMod > 0) CurrentPlayer.StrengthMod--;
                    }
                }
                else
                {
                    // Process non-existent option.
                    UpdateStatus(" Please select something to eat.", false);
                }

                UserInput = (null, null, null);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;
        }
        /// <summary>
        /// Drop specified inventory on map.
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns>True / False indicating success</returns>
        private void DropInventory()
        {
            List<InventoryLine> items;
            List<Inventory> playerItems;

            if (GameMode != DisplayMode.Inventory)
            {
                GameMode = DisplayMode.Inventory;
                UpdateStatus(" Please select an item to drop.", false);
                UserInput = (DropInventory, null, null);
            }
            else
            {
                items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                         where InventoryLine.ID == UserInput.UserKey
                         select InventoryLine).ToList();

                if (items.Count > 0)
                {
                    if (CurrentMap.DetectInventory(CurrentPlayer.Location!).Count == 0)
                    {
                        if (items[0].InvItem.ItemCategory == InvCategory.Ammunition
                            && items[0].InvItem.IsGroupable)
                        {
                            // We're dropping the entire batch so get all the items
                            playerItems = (from item in CurrentPlayer.CharacterInventory
                                           where item.PriorityId == items[0].InvItem.PriorityId &&
                                           item.Increment == items[0].InvItem.Increment && item.IsGroupable
                                           select item).ToList();
                            
                            foreach (Inventory item in playerItems)
                            {
                                item.Location = CurrentPlayer.Location!;
                                CurrentMap.MapInventory.Add(item);
                                CurrentPlayer.CharacterInventory.Remove(item);
                            }

                            // For ammunition, remove all items from the slot.
                            //CurrentPlayer.CharacterInventory =
                            //    CurrentPlayer.CharacterInventory.Where(x => x.PriorityId != items[0].InvItem.PriorityId && x.IsGroupable).ToList();

                            UpdateStatus($"You dropped {ListingDescription(items[0].Count, items[0].InvItem)}.", false);
                        }
                        else if (items[0].InvItem.ItemCategory == InvCategory.Armor &&
                                    items[0].InvItem == CurrentPlayer.Armor)
                        {
                            UpdateStatus($"You are currently wearing that armor. You need to remove it first.", false);
                        }
                        else
                        {
                            CurrentPlayer.CharacterInventory.Remove(items[0].InvItem);
                            items[0].InvItem.Location = CurrentPlayer.Location!;
                            items[0].InvItem.Location.RemoteSight = false;
                            CurrentMap.MapInventory.Add(items[0].InvItem);
                            UpdateStatus($"You dropped {ListingDescription(1, items[0].InvItem)}.", false);
                        }
                    }
                    else
                    {
                        UpdateStatus(" There is already an item there.", false);
                        GameMode = DisplayMode.Primary;
                    }
                }
                else
                {
                    UpdateStatus(" Please select an inventory item to drop.", false);
                }

                UserInput = (null, null, null);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;

        }
        
        /// <summary>
        /// Read a selected scroll item.
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns></returns>
        private void ReadScroll()
        {
            List<Inventory> items;

            if (UserInput.UserKey == null)
                TurnInProgress = true;

            try
            {
                if (GameMode != DisplayMode.Inventory)
                {
                    // Verify the player has something they can read.
                    items = (from inv in CurrentPlayer.CharacterInventory
                             where inv.ItemCategory == InvCategory.Scroll
                             select inv).ToList();

                    if (items.Count > 0)
                    {
                        // If there are any scrolls, show the inventory
                        // and let the player select it.  Set to return and exit.
                        GameMode = DisplayMode.Inventory;
                        UpdateStatus(" Please select an item to read.", false);
                        UserInput = (ReadScroll, null, null);
                    }
                    else
                        // Otherwise, notify the player.
                        UpdateStatus(" You don't have any scrolls.", false);
                }
                else
                {
                    // Get the selected item.
                    items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                             where InventoryLine.ID == UserInput.UserKey
                             select InventoryLine.InvItem).ToList();

                    if (items.Count > 0)
                    {
                        // Call the appropriate delegate and remove the item
                        // from inventory.
                        if (items[0].ItemCategory != InvCategory.Scroll)
                        {
                            UpdateStatus(" There's nothing on it to read.", false);
                        }
                        else
                        {
                            GameMode = DisplayMode.Primary;

                            // Set the inventory item as identified if necessary.
                            
                            if (!items[0].IsIdentified) SetInventoryAsIdentified(items[0].PriorityId);

                            // Find and invoke the delegate
                            if (InventoryActions.TryGetValue(items[0].PriorityId, out var taskInfo))
                            {
                                // Remove the item from the player's inventory and invoke delegate.
                                UserInput = (null, null, null);
                                CurrentPlayer.CharacterInventory.Remove(items[0]);
                                taskInfo.Invoke(CurrentPlayer);                                
                            }                                                    
                        }
                    }
                    else
                    {
                        // Process non-existent option.
                        UpdateStatus(" Please select something to read.", false);                        
                    }                    
                }

                if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;

            }
            catch (NotImplementedException)
            {
                UpdateStatus("This scroll doesn't seem to do anything at all ... yet.", false);
                UpdateStatus("Watch for side effects like headache, itchiness, sudden metamorphosis, etc.", false);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;
        }

        /// <summary>
        /// Throw a specific item
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns></returns>
        private void ThrowItem()
        {
            List<InventoryLine> items;
            Monster? target;
            Inventory thrownItem;

            if (UserInput.UserKey == null)
            {
                TurnInProgress = true;
                GameMode = DisplayMode.Inventory;
                UpdateStatus(" Please select an item to throw.", false);
                UserInput.ReturnFunction = ThrowItem;
            }
            else if (UserInput.UserKey != null && UserInput.UserDirect == null)
            {
                GameMode = DisplayMode.Primary;
                UpdateStatus(" Which direction?", false);
                UserInput.ReturnFunction = ThrowItem;
            }
            else if (UserInput.UserKey != null && UserInput.UserDirect != null)
            {
                items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                         where InventoryLine.ID == UserInput.UserKey
                         select InventoryLine).ToList();

                if (items.Count > 0)
                {
                    if (items[0].InvItem.IsGroupable && items[0].Count > 1) 
                    { 
                        thrownItem = CurrentPlayer.CharacterInventory.First(x => x.PriorityId == items[0].InvItem.PriorityId 
                            && x.Increment == items[0].InvItem.Increment);
                    }
                    else
                        thrownItem = items[0].InvItem;                    

                    // Look for a monster in the direction chosen.
                    target = CurrentMap.DetectMonster(CurrentPlayer.Location!, (MapLevel.Direction)UserInput.UserDirect);
                    
                    // Remove item from player's inventory.
                    CurrentPlayer.CharacterInventory.Remove(thrownItem);

                    // If there's a monster in the path of the throw treat this as an attack.
                    // Otherwise, just pick a surrounding spot and drop the inventory.
                    if (target != null)
                        Attack(CurrentPlayer, target, thrownItem, false);
                    else
                    {
                        CurrentMap.AddInventoryNearby(thrownItem, CurrentPlayer.Location!, 3);
                        UpdateStatus($"You threw away {ListingDescription(1, thrownItem)}.", false);
                    }
                }
                else
                    UpdateStatus(" Please select an item to throw.", false);

                UserInput = (null, null, null);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;
        }


        /// <summary>
        /// Zap with a wand or stave
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns></returns>
        private void Zap()
        {
            List<InventoryLine> items;
            Monster? target;
            Inventory? zappingItem = null;

            if (UserInput.UserKey == null)
            {
                TurnInProgress = true;
                GameMode = DisplayMode.Inventory;
                UpdateStatus("Please select an wand or staff to zap with.", false);
                UserInput.ReturnFunction = Zap;
            }
            else if (UserInput.UserKey != null && UserInput.UserDirect == null)
            {
                GameMode = DisplayMode.Primary;
                UpdateStatus(" Which direction?", false);
                UserInput.ReturnFunction = Zap;
            }
            else if (UserInput.UserKey != null && UserInput.UserDirect != null)
            {
                items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                         where InventoryLine.ID == UserInput.UserKey
                         select InventoryLine).ToList();

                if (items.Count > 0)
                {
                    if (items[0].InvItem.ItemCategory == InvCategory.Wand || items[0].InvItem.ItemCategory == InvCategory.Staff)
                        zappingItem = items[0].InvItem;
                    else
                        UpdateStatus(" You can't zap with that.", false);

                    if (zappingItem != null)
                    {
                        if (zappingItem.SaleValue <= ZAP_CHARGE_COST)
                            UpdateStatus(" Nothing happens.", false);
                        else
                        {
                            zappingItem.SaleValue -= ZAP_CHARGE_COST;
                            // Look for a monster in the direction chosen.
                            target = CurrentMap.DetectMonster(CurrentPlayer.Location!, (MapLevel.Direction)UserInput.UserDirect);

                            // If there's a monster in the path of the throw treat this as an attack.
                            // Otherwise, just call the associated delegate and pass the player.
                            if (target != null)
                                Attack(CurrentPlayer, target, zappingItem, true);
                            else
                            {
                                if (InventoryActions.TryGetValue(zappingItem.PriorityId, out var taskInfo))
                                    taskInfo.Invoke(CurrentPlayer);
                            }

                            //Identify item if necessary.
                            if (zappingItem != null && !zappingItem.IsIdentified)
                                SetInventoryAsIdentified(zappingItem.PriorityId);
                        }
                    }
                }
                else
                    UpdateStatus(" Please select an item to zap with.", false);

                UserInput = (null, null, null);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;
        }

        /// <summary>
        /// Quaff the selected potion.
        /// </summary>
        /// <param name="ListItem">Menu character of chosen item</param>
        /// <returns></returns>
        private void QuaffPotion()
        {
            List<Inventory> items;

            if (UserInput.UserKey == null)
                TurnInProgress = true;

            try
            {
                if (GameMode != DisplayMode.Inventory)
                {
                    // Verify the player has something they can drink.
                    items = (from inv in CurrentPlayer.CharacterInventory
                             where inv.ItemCategory == InvCategory.Potion
                             select inv).ToList();

                    if (items.Count > 0)
                    {
                        // If there are any potions, show the inventory
                        // and let the player select it.  Set to return and exit.
                        GameMode = DisplayMode.Inventory;
                        UpdateStatus(" Please select a potion to drink.", false);
                        UserInput = (QuaffPotion, null, null);
                    }
                    else
                        // Otherwise, notify the player.
                        UpdateStatus("You don't have anything to drink.", false);
                }
                else
                {
                    // Get the selected item.
                    items = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                             where InventoryLine.ID == UserInput.UserKey
                             select InventoryLine.InvItem).ToList();

                    if (items.Count > 0)
                    {
                        // Call the appropriate delegate and remove the item
                        // from inventory.
                        if (items[0].ItemCategory != InvCategory.Potion)
                        {
                            UpdateStatus(" You can't drink that.", false);
                        }
                        else
                        {
                            // Set the inventory item as identified if necessary.
                            if (!items[0].IsIdentified) SetInventoryAsIdentified(items[0].PriorityId);

                            // Find and invoke the delegate
                            if (InventoryActions.TryGetValue(items[0].PriorityId, out var taskInfo))
                            {
                                // Remove the item from the player's inventory and invoke delegate.
                                UserInput = (null, null, null);
                                CurrentPlayer.CharacterInventory.Remove(items[0]);
                                taskInfo.Invoke(CurrentPlayer);                                                                
                            }                                                        
                        }

                        // If the player's health is now 0, end the game.
                        if (CurrentPlayer.TotalStrength() <= 0 || CurrentPlayer.CurrentHP < 1)
                        {
                            CauseOfDeath = "a potion";
                            GameMode = DisplayMode.GameOver;
                        }
                        else
                            GameMode = DisplayMode.Primary;
                    }
                    else
                    {
                        // Process non-existent option.
                        UpdateStatus(" Please select something to drink.", false);                        
                    }                   
                }                
            }
            catch (NotImplementedException)
            {
                UpdateStatus("This potion doesn't seem to do anything at all ... yet.", false);
                UpdateStatus("Watch for side effects like headache, itchiness, sudden metamorphosis, etc.", false);
            }

            if (UserInput.ReturnFunction == null) GameMode = DisplayMode.Primary;
        }

        #endregion

        #region Scroll Methods
        /// <summary>
        /// Player has read a scroll of identify. Ask them to select another item to identify.
        /// </summary>
        /// <returns></returns>
        public void ScrollOfIdentifyBegin(Character character)
        {
            if (UserInput.UserKey == null)
                TurnInProgress = true;

            UpdateStatus(" This is a Scroll of Identify. Please select an item to identify.", false);
            GameMode = DisplayMode.Inventory;
            // Set return function to respond to next key command.
            UserInput = (ScrollOfIdentifyEnd, null, null);
        }
        /// <summary>
        /// Process user choice for inventory item to identify.
        /// </summary>
        /// <param name="ListItem"></param>
        /// <returns></returns>
        private void ScrollOfIdentifyEnd()
        {
            List<InventoryLine> lines;
            string description = "";

            // Get the selected item.
            lines = (from InventoryLine in InventoryDisplay(CurrentPlayer.CharacterInventory)
                     where InventoryLine.ID == UserInput.UserKey
                     select InventoryLine).ToList();

            if (lines.Count > 0)
            {
                // Update inventory template to Identified and then update player's inventory.
                SetInventoryAsIdentified(lines[0].InvItem.PriorityId);

                description = ListingDescription(lines[0].Count, lines[0].InvItem);
                description = " " + char.ToUpper(description[0]) + description.Substring(1);
                UpdateStatus(description, false);
            }
            else
            {
                // Process non-existent option.
                UpdateStatus(" That item doesn't exist.", false);
            }

            UserInput = (null, null, null);
            GameMode = DisplayMode.Primary;
        }
        /// <summary>
        /// Reveal entire map
        /// </summary>
        /// <returns></returns>
        private void ScrollOfMagicMapping(Character character)
        {   
            if(character is Player)
            {
                UpdateStatus("This scroll has a map on it!", false);
                CurrentMap.DiscoverMap();
            }
            else
                UpdateStatus("'Yes, the Dungeon is a large and interesting place.'", false);

        }
        /// <summary>
        /// Raise the player's current armor by one level and remove any curse.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfEnchantArmor(Character character)
        {
            if (character is Player)
            {
                if (CurrentPlayer.Armor != null)
                {
                    UpdateStatus($"Your armor's rating has been upgraded to {CurrentPlayer.Armor.ArmorClass + ++CurrentPlayer.Armor.Increment}.", false);
                    CurrentPlayer.Armor.IsCursed = false;
                }
                else
                    UpdateStatus($"This is a scroll of enchant armor. Alas, you aren't wearing any.", false);
            }
            else 
            { 
                Monster target = (Monster)character;
                target.ArmorClass++;
                UpdateStatus("The monster smiles - 'Thanks! I needed an armor upgrade!'", false);
            }

        }
        /// <summary>
        /// Increase the damage for the player's current weapon.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfEnchantWeapon(Character character)
        {
            if (character is Player)
            {
                if (CurrentPlayer.Wielding != null)
                {
                    CurrentPlayer.Wielding.DmgIncrement++;
                    CurrentPlayer.Wielding.IsCursed = false;
                    UpdateStatus($"Your {CurrentPlayer.Wielding.RealName} gives off a bright flash of light.", false);
                }
                else
                    UpdateStatus($"This is a scroll of enchant weapon. Too bad you aren't wielding one.", false);
            }
            else
            {
                Monster target = (Monster)character;
                target.MaxAttackDmg += 5;
                UpdateStatus("Uh, oh ... he suddenly looks a lot more dangerous.", false);
            }            
        }
        /// <summary>
        /// Reveal all the food on the map.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfFoodDetection(Character character)
        {
            bool foodCheck = CurrentMap.ShowInventoryByCat(InvCategory.Food);
            
            if (character is Player)
            {
                if (foodCheck)
                    UpdateStatus("Your nose tingles as you smell food nearby.", false);
                else
                    UpdateStatus("You hear a growling noise very close to you.", false);
            }
            else
            {
                if (foodCheck)
                    UpdateStatus("The monster sniffs the air ...'Mmmm ... I smell dinner.'", false);
                else
                    UpdateStatus("The monster looks at you ravenously.", false);
            }
        }
        /// <summary>
        /// Reveal all the gold on the map.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfGoldDetection(Character character)
        {
            bool goldCheck = CurrentMap.ShowInventoryByCat(InvCategory.Gold);
            CurrentPlayer.InventoryEffect = (CurrentTurn + 50, ScrollOfGoldDetectionTrack);
            
            if(goldCheck)
                CurrentPlayer.InventoryEffect = (CurrentTurn + 50, ScrollOfGoldDetectionTrack);

            if (character is Player)
            {
                if (goldCheck)
                    UpdateStatus("You hear the jingle of coins somewhere on this level.", false);
                else
                    UpdateStatus("'Check out the Dungeon,' they said. 'There's PLENTY of gold down there!' they said.", false);
            }
            else
            {
                if (goldCheck)
                    UpdateStatus("'Ah, now I see what brought you here ...'", false);
                else
                    UpdateStatus("The monster eyes your purse greedily.", false);
            }            

        }
        /// <summary>
        /// Reveal all the gold on the map.
        /// </summary>
        private void ScrollOfGoldDetectionTrack()
        {
            CurrentMap.ShowInventoryByCat(InvCategory.Gold);
        }
        /// <summary>
        /// Reveal the player's current room.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfLight(Character character)
        {
            if (CurrentPlayer.Location != null)
                CurrentMap.LightUpRoom(CurrentPlayer.Location.X, CurrentPlayer.Location.Y);                

            if (character is Player)
                UpdateStatus("The entire room is lit with an unearthly glow.", false);
            else
                UpdateStatus("The monster seems dazzled for a moment.", false);
        }
        /// <summary>
        /// Activate the player's ability to confuse the next monster hit.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfConfuseMonsterBegin(Character character)
        {
            if (character is Player)
            {
                int turns = rand.Next(100, 150);
                CurrentPlayer.InventoryEffect = (CurrentTurn + turns, ScrollOfConfuseMonsterEnd);
                UpdateStatus("Your hands begin to glow red.", false);
            }
            else
            {
                Monster target = (Monster)character;
                target.Confused = CurrentTurn + rand.Next(2, 7);
                UpdateStatus("'Was that the game documentation?' The monster seems a little confused.", false);
            }
        }
        /// <summary>
        /// Confuse the next monster the player hits for a random number of turns.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfConfuseMonsterEnd()
        {            
            if(CurrentPlayer.Opponent != null)
            { 
                CurrentPlayer.Opponent.Confused = CurrentTurn + rand.Next(2, 7);
                UpdateStatus($"The {CurrentPlayer.Opponent.CharacterName.ToLower()} appears confused.", false);
                CurrentPlayer.InventoryEffect = null;
                UpdateStatus("Your hands stop glowing red.", false);
            }
            
        }
        /// <summary>
        /// Remove any curses on weapons, armor and rings in use.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfRemoveCurse(Character character)
        {
            
            if (character is Player)
            {
                if (CurrentPlayer.Armor != null)
                {
                    CurrentPlayer.Armor.IsCursed = false;
                    CurrentPlayer.Armor.Increment *= -1;
                }                    

                if (CurrentPlayer.Wielding != null)
                {
                    CurrentPlayer.Wielding.IsCursed = false;
                    CurrentPlayer.Wielding.Increment *= -1;
                }

                if (CurrentPlayer.RightHand != null)
                {
                    CurrentPlayer.RightHand.IsCursed = false;
                    CurrentPlayer.RightHand.Increment *= -1;
                }

                if (CurrentPlayer.LeftHand != null)
                {
                    CurrentPlayer.LeftHand.IsCursed = false;
                    CurrentPlayer.LeftHand.Increment *= -1;
                }

                UpdateStatus("You suddenly feel someone watching over you.", false);
            }
            else
                UpdateStatus("'Your blessings won't work on me but thanks all the same, ' the monster says with a grin.", false);
            
        }
        /// <summary>
        /// Put the player to sleep for a few turns.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfSleep(Character character)
        {
            character.Immobile = CurrentTurn + rand.Next(2, 5);

            if (character is Player)
                UpdateStatus("You fall asleep.", false);
            else
                UpdateStatus("The monster suddenly decides to lie down for a nap.", false);
        }
        /// <summary>
        /// Move the player to a random spot on the map and confuse them for a few movesCollect.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfTeleportation(Character character)
        {
            character.Location = CurrentMap.GetOpenSpace(true);
            character.Confused = CurrentTurn + rand.Next(3, 10);

            UpdateStatus("This is a scroll of teleportation!", false);

            if (character is Player)
                UpdateStatus("You feel rather disoriented ...", false);
            else
                UpdateStatus("The monster disappears from in front of your eyes.", false);
        }
        /// <summary>
        /// Make every monster on the map aggressive.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfAggravateMonsters(Character character)
        {
            foreach (Monster monster in (from Monster in CurrentMap.ActiveMonsters 
                                         select Monster))
                monster.Aggressive = true;
            
            UpdateStatus("The scroll emits a high pitched whistling noise.", false);
            UpdateStatus("From every direction, you hear howls of outrage.", false);
        }
        /// <summary>
        /// Make every monster on the map aggressive.
        /// </summary>
        /// <returns></returns>
        private void AggravateMonsters()
        {
            foreach (Monster monster in (from Monster in CurrentMap.ActiveMonsters
                                         select Monster))
                monster.Aggressive = true;

            UpdateStatus("Your ring-bearing hand involuntarily jerks upward in a very obscene gesture.", false);
            UpdateStatus("From every direction, you hear howls of outrage.", false);
        }
        /// <summary>
        /// Create a new monster near the player.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfCreateMonster(Character character)
        {
            List<MapSpace> spaces = CurrentMap.GetSurrounding(CurrentPlayer.Location!, 1);

            CurrentMap.AddMonsters(1, spaces);
            UpdateStatus("The room suddenly got a bit more crowded.", false);

            if (character is Monster)
                UpdateStatus("'Oh hey, look, it's a party!'", false);
        }
        /// <summary>
        /// Make every monster within two paces immobile for up to 25 turns.
        /// </summary>
        /// <returns></returns>
        private void ScrollofHoldMonsters(Character character)
        {
            List<MapSpace> surrounding = CurrentMap.GetSurrounding(CurrentPlayer.Location!, 2);

            List<Monster> monsters = 
                CurrentMap.ActiveMonsters.Where(monster => surrounding
                .Any(space => space == monster.Location))
                .ToList();

            foreach (Monster monster in monsters)
                monster.Immobile = CurrentTurn + rand.Next(25);

            if(monsters.Count > 0)
            {
                UpdateStatus("The monsters around you suddenly freeze in their tracks.", false);
                UpdateStatus("A fast and quiet exit would be wise at this point.", false);
            }
            else
                UpdateStatus("The air around you suddenly feels very still.", false);
        }
        /// <summary>
        /// Set the player's current armor as protected.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfProtectArmor(Character character)
        {
            if (character is Player)
            {
                if (CurrentPlayer.Armor != null)
                {
                    CurrentPlayer.Armor.IsProtected = true;
                    CurrentPlayer.Armor.IsCursed = false;
                    UpdateStatus($"At Dungeon Insurance, your safety is our first concern!", false);
                    UpdateStatus($"and arcane curses up to 1,000,000 gold.", false);
                    UpdateStatus($"Great news! Your {CurrentPlayer.Armor.RealName} is protected against damage, theft", false);
                }
                else
                    UpdateStatus($"Hello, {CurrentPlayer.CharacterName}. We've been trying to reach you about your extended armor insurance.", false);
            }
            else
            {
                UpdateStatus("'Was that supposed to do something?'", false);
            }
        }
        /// <summary>
        /// Transfer monsters gold and inventory back to map.
        /// </summary>
        /// <returns></returns>
        private void ScrollOfClearMonsters(Character character)
        {
            Inventory invItem;

            foreach (Monster monster in CurrentMap.ActiveMonsters)
            {
                if (monster.Gold > 0)
                {
                    invItem = GameInventory.GetInventoryItem(InvCategory.Gold, CurrentMap.GetOpenSpace(true)!);
                    CurrentMap.AddInventory(invItem, invItem.Location, false);
                }

                foreach(Inventory item in monster.CharacterInventory)
                {
                    invItem = GameInventory.GetInventoryItem(item.PriorityId, 1)!;
                    CurrentMap.AddInventory(item, CurrentMap.GetOpenSpace(true)!, true);
                }                    
            }

            if(character is Monster)
                UpdateStatus("'Ooooh, you bas...'", false);

            // Clear the monsters off the current level map.
            CurrentMap.ActiveMonsters.Clear();
            UpdateStatus($"Somewhere near, you hear a disembodied voice whisper 'No more monsters ...'", false);
            UpdateStatus($"You feel a chill in your bones as these rooms suddenly go quiet.", false);

        }
        /// <summary>
        /// Blank scroll
        /// </summary>
        /// <returns></returns>
        private void ScrollOfPaper(Character character)
        {
            UpdateStatus($"The scroll's parchment has a rich and elegant feel to it but is otherwise blank.", false);

            if (character is Monster)
                UpdateStatus("'Get a deal on office supplies or something?'", false);
        }

        #endregion

    }
}
