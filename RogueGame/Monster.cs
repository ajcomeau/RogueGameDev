using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Data;
using RogueCSharp.Data;

namespace RogueGame
{
    internal class Monster : Character
    {
        private static Random rand = new Random();
        private const int COIN_TOSS = 50;

        #region Constants and Properties            
        /// <summary>
        /// Monster templates - program grabs these at random to spawn new monsters on map.
        /// </summary>

        private List<Monster> monsterInc = new List<Monster>();
        
        public void LoadMonsters()
        {
            DataMgmt dm = new DataMgmt();
            ImmutableList<DbMonster> monsterList = dm.GetMonsterList();
            GameMonster gMonster;            

            foreach (DbMonster monster in monsterList)
            {
                gMonster = new GameMonster(
                    monster.CharacterName,
                    monster.MinStartingHp,
                    monster.MaxStartingHp,
                    monster.ArmorClass,
                    monster.ExpReward,
                    monster.MinLevel,
                    monster.MaxLevel,
                    monster.AppearanceProb,
                    monster.MinAttackDmg,
                    monster.MaxAttackDmg,
                    new MapGlyph(monster.DisplayChar[0], Color.FromName(monster.ForeColor), Color.FromName(monster.BackColor)),
                    monster.SpecialAttackProb,
                    monster.SpecialAttack != null ? GetAction(monster.SpecialAttack) : null,
                    (monster.Aggressive != 0),
                    monster.Inertia,
                    (monster.CanRegenerate != 0)
                    );

                monsterInc.Add(gMonster);
            }
        }

        private static Func<Monster, Character, int, string>? GetAction(string methodName)
        {
            var method = typeof(Monster).GetMethod(
                methodName,
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static
            );

            if (method != null)
                return (Func<Monster, Character, int, string>)Delegate.CreateDelegate(
                    typeof(Func<Monster, Character, int, string>),
                    method
                );
            else
                return null;
        }


        /// <summary>
        /// Read-only collection of monster templates.
        /// </summary>
        public ReadOnlyCollection<Monster> Monsters => monsterInc.AsReadOnly();
        /// <summary>
        /// Min limit for starting HP to be determined randomly.
        /// </summary>
        public int MinStartingHP { get; }
        /// <summary>
        /// Max limit for starting HP to be determined randomly.
        /// </summary>
        public int MaxStartingHP { get; }
        /// <summary>
        /// Armor class
        /// </summary>
        public int ArmorClass { get; set; }
        /// <summary>
        /// Experience gained for defeating monster.
        /// </summary>
        public int ExpReward { get; set; }
        /// <summary>
        /// First level on which monster appears
        /// </summary>
        public int MinLevel { get; set; }
        /// <summary>
        /// Last level on which monster appears
        /// </summary>
        public int MaxLevel { get; set; }
        /// <summary>
        /// Probability of monster appearing
        /// </summary>
        public int AppearancePct { get; set; }
        /// <summary>
        /// Minimum amount of damage to be dealt by monster
        /// </summary>
        public int MinAttackDmg { get; set; }
        /// <summary>
        /// Maximum amount of damage to be dealt by monster
        /// </summary>
        public int MaxAttackDmg { get; set; }
        /// <summary>
        /// Character used to show monster
        /// </summary>
        public MapGlyph DisplayCharacter { get; set; }
        /// <summary>
        /// Probability of monster using special attack
        /// </summary>
        public int SpecialAttackPct { get; set; }
        /// <summary>
        /// Special attack function - requires Character object and current turn number.
        /// </summary>
        public Func<Monster, Character, int, string>? SpecialAttack { get; set; }
        /// <summary>
        /// Does the monster initiate attacks on sight?
        /// </summary>
        public bool Aggressive { get; set; }
        /// <summary>
        /// How likely is the monster to rest on a turn? Higher setting slows movement.
        /// </summary>
        public int Inertia { get; set; }        
        /// <summary>
        /// Trolls, vampires and griffins (oh my!) can regenerate hit points.
        /// </summary>
        public bool CanRegenerate { get; set; }
        /// <summary>
        /// A persistent direction of movement for the monster. Maintained between turns.
        /// </summary>
        public MapLevel.Direction? Direction { get; set; }
        /// <summary>
        /// Monster should teleport to another part at the end of move.
        /// Often used after special attacks
        /// </summary>
        public bool Teleport { get; set; } = false;

        #endregion

        /// <summary>
        /// Main constructor for creating monster from scratch with defaults.
        /// </summary>
        /// <param name="monsterName">Aquator, Centaur, Griffin, etc..</param>
        /// <param name="minStartingHP">Min limit for starting HP to be determined randomly.</param>
        /// <param name="maxStartingHP">Max limit for starting HP to be determined randomly.</param>
        /// <param name="armorClass">Armor class</param>
        /// <param name="expReward">Exp. reward for defeating monster</param>
        /// <param name="minLevel">First level on which monster appears</param>
        /// <param name="maxLevel">Last level on which monster appears</param>
        /// <param name="appearancePct">Probability of monster appearing</param>
        /// <param name="minAttackDmg">Minimum amount of damage to be dealt by monster</param>
        /// <param name="maxAttackDmg">Maximum amount of damage to be dealt by monster</param>
        /// <param name="displayCharacter">Character used to show monster</param>
        /// <param name="specialAttackPct">Probability of monster using special attack</param>
        /// <param name="specialAttack">Special attack function</param>
        /// <param name="aggressive">Does the monster initiate attacks on sight?</param>
        /// <param name="inertia">How likely is the monster to continue moving?</param>
        /// <param name="canRegenerate">Can this monster regenerate hit points?</param>
        public Monster(string monsterName, int minStartingHP, int maxStartingHP,  
            int armorClass, int expReward, int minLevel, int maxLevel, int appearancePct, 
            int minAttackDmg, int maxAttackDmg, MapGlyph displayCharacter, int specialAttackPct, 
            Func<Monster, Character, int, string>? specialAttack, bool aggressive, int inertia, bool canRegenerate)
        {
            this.CharacterName = monsterName;
            this.MinStartingHP = minStartingHP;
            this.MaxStartingHP = maxStartingHP;
            this.MaxHP = Game.rand.Next(this.MinStartingHP, this.MaxStartingHP + 1);
            this.ArmorClass = armorClass;
            this.ExpReward = expReward;
            this.MinLevel = minLevel;
            this.MaxLevel = maxLevel;
            this.AppearancePct = appearancePct;
            this.MinAttackDmg = minAttackDmg;
            this.MaxAttackDmg = maxAttackDmg;
            this.DisplayCharacter = displayCharacter;
            this.SpecialAttackPct = specialAttackPct;
            this.SpecialAttack = specialAttack;
            this.Aggressive = aggressive;
            this.Inertia = inertia;
            this.CanRegenerate = canRegenerate;
            this.CharacterInventory = new List<Inventory>();
        }
        /// <summary>
        /// Clone a monster from one of the incubator definitions.
        /// </summary>
        /// <param name="original">Original monster object for cloning.</param>
        public Monster(Monster original)
        {
            this.CharacterName = original.CharacterName;
            this.MinStartingHP = original.MinStartingHP;
            this.MaxStartingHP = original.MaxStartingHP;
            this.MaxHP = Game.rand.Next(this.MinStartingHP, this.MaxStartingHP + 1);
            this.HPDamage = original.HPDamage;
            this.ArmorClass = original.ArmorClass;
            this.ExpReward = original.ExpReward;
            this.MinLevel = original.MinLevel;
            this.MaxLevel = original.MaxLevel;
            this.AppearancePct = original.AppearancePct;
            this.MinAttackDmg = original.MinAttackDmg;
            this.MaxAttackDmg = original.MaxAttackDmg;
            this.DisplayCharacter = original.DisplayCharacter;
            this.SpecialAttackPct = original.SpecialAttackPct;
            this.SpecialAttack = original.SpecialAttack;
            this.Aggressive = original.Aggressive;
            this.Inertia = original.Inertia;
            this.CanRegenerate = original.CanRegenerate;
            this.CharacterInventory = new List<Inventory>();            
        }
        /// <summary>
        /// Blank monster object for access to list of monsters
        /// and functions.
        /// </summary>
        /// <param name="LoadMonsterList"></param>
        public Monster(bool LoadMonsterList)
        {
            if (LoadMonsterList)
                LoadMonsters();
        }

        /// <summary>
        /// Returns the special attack probability for the 
        /// specified monster.
        /// </summary>
        /// <param name="original"></param>
        /// <returns></returns>
        public static int AttackProb(Character original)
        {
            int returnVal = 0;
            Monster? monster = null;

            // Get the monster depending on what was passed.
            if (original is Monster)
                monster = (Monster)original;
            else if (original is Player)
            {
                if (((Player)original).Opponent != null)
                    monster = ((Player)original).Opponent!;
            }

            // If there's a monster, get the probability
            // of special attack.
            if (monster != null)
                returnVal = monster.SpecialAttackPct;

            return returnVal;
        }
        /// <summary>
        /// Generates random item from inventory template list.
        /// 8/15/2026 - Changed to accept probability limit and changed probability calculation.
        /// </summary>
        /// <param name="Location">MapSpace where items should be placed.</param>
        /// <param name="Probability">Returns items with probability occurrence below this limit.</param>
        /// <returns></returns>
        public Monster? SpawnMonster(int LevelNumber)
        {
            Monster? returnVal = null;
            int probabilityTotal;

            // Clone a new object from template. Exclude gold and amulet.
            // Get list of available monsters for specified level.
            List<Monster> retList = (from Monster item in Monsters
                                     where item.MinLevel <= LevelNumber && item.MaxLevel >= LevelNumber
                                     select item).ToList()
                                     .OrderBy(x => Random.Shared.Next()).ToList();

            // Get a sum of the probability weights and a random number within that limit.
            probabilityTotal = rand.Next(retList.Sum(item => item.AppearancePct));

            // Iterate through the list, subtracting weights from
            // the random number until we get to 0. Return that item.
            if (retList.Count > 0)
            {
                foreach (Monster item in retList)
                {
                    probabilityTotal -= item.AppearancePct;

                    if (probabilityTotal < 0)
                    {
                        returnVal = new Monster(item);
                        break;
                    }
                }
            }

            return returnVal;
        }


        #region MonsterPowers
        /// <summary>
        /// Ice monster has a 50% chance of freezing the opponent for a few turns.
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string IceMonster(Monster attacker, Character defender, int currentTurn) 
        {
            string returnMsg = "";

            if (defender is Player)
            {
                defender.Immobile = currentTurn + rand.Next(1, 4);
                returnMsg = "A touch from the Ice Monster freezes your limbs. You can't move ... so cold ...";
            }

            return returnMsg;
        }

        /// <summary>
        /// The nymph steals a random object from inventory and teleports away.
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Nymph(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";
            Inventory? item = null;
            

            if (defender is Player)
            {
                item = defender.CharacterInventory[rand.Next(defender.CharacterInventory.Count - 1)];
                
                defender.CharacterInventory.Remove(item);
                attacker.CharacterInventory.Add(item);
                attacker.Teleport = true;
                returnMsg = $"The nymph stole {Inventory.ListingDescription(1, item)}!";
            }

            return returnMsg;
        }

        /// <summary>
        /// The flytrap grabs and holds the player immobile.
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Flytrap(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";

            if (defender is Player)
            {
                defender.Immobile = currentTurn + rand.Next(1, 8);
                returnMsg = "The flytrap grabs and holds you. You sense great hunger in its grip.";

                // Damage gets progressively worse with each attack.
                if (defender.HPDamage < 5)
                    defender.HPDamage += 5;
                else
                    defender.HPDamage += (int)(defender.HPDamage * 0.5);                
            }

            return returnMsg;
        }

        /// <summary>
        /// The medusa confuses the player with her gaze.
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Medusa(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";

            if (defender is Player)
            {
                defender.Confused = currentTurn + rand.Next(1, 10);
                returnMsg = "The medusa gazes at you, you look in her eyes and feel your sanity slipping ...";
            }

            return returnMsg;
        }

        /// <summary>
        /// The dragon breathes fire for a potential loss of 30 hit points.
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Dragon(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";

            if (defender is Player)
            {
                defender.HPDamage += rand.Next(3, 30);                
                returnMsg = "The dragon opens its mouth and you feel yourself bathed in fire.";
            }

            return returnMsg;
        }

        /// <summary>
        /// Vampire bites reduce max hit points by up to 5. 
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Vampire(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";

            if (defender is Player)
            {
                ((Player)defender).MaxHP -= rand.Next(1, 6);
                returnMsg = "The vampire sinks his teeth into you and you feel your resistance fade.";
            }

            return returnMsg;

        }

        /// <summary>
        /// Rattlesnake bites drain strength. 
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Rattlesnake(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";

            if (defender is Player)
            {
                ((Player)defender).StrengthMod -= 1;
                returnMsg = "The rattlesnake bites you and you feel a little weaker.";
            }

            return returnMsg;

        }

        /// <summary>
        /// The wraith sends the player back to a previous experience level.
        /// In this case, just take half the experience points and decrease max hit points.
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Wraith(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";
            int expLevelUp = 10;
            Player player;

            if (defender is Player)
            {
                player = (Player)defender;
                player.Experience = (int)player.Experience / 2;
                player.MaxHP -= rand.Next(1, GameTools.HP_LEVEL_INCREASE + 1);

                while (expLevelUp < player.Experience)
                    expLevelUp *= 2;

                player.NextExpLevelUp = expLevelUp;

                returnMsg = "This place suddenly feels a lot less familiar to you.";
            }

            return returnMsg;

        }

        /// <summary>
        /// Aquator rusts armor. 
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Aquator(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";
            Player player;

            if (defender is Player)
            {
                player = (Player)defender;
                if (player.Armor != null && !player.Armor.IsProtected)
                {
                    if(player.Armor!.Increment > 0)
                        player.Armor!.Increment -= 1;
                    else if (player.Armor!.ArmorClass > 0)
                        player.Armor!.ArmorClass -= 1;

                    returnMsg = "Oh no ... your armor is rusting away!";
                }
                else if (player.Armor != null && player.Armor.IsProtected)
                {
                    returnMsg = "The aquator drenches your armor but its protection holds.";
                }
                else
                {
                    returnMsg = "The aquator hits you with a wave of brackish water.";
                }
            }

            return returnMsg;

        }

        /// <summary>
        /// Leprechaun steals gold and disappears. 
        /// </summary>
        /// <param name="character">Current player or monster</param>
        /// <param name="currentTurn">Current turn number for lingering effects</param>
        /// <returns></returns>
        private static string Leprechaun(Monster attacker, Character defender, int currentTurn)
        {
            string returnMsg = "";
            int tax = 0;
            Player player;

            if (defender is Player)
            {
                player = (Player)defender;

                // Take up to 25% of the player's gold and transfer it
                // to the Leprechaun.

                if(player.Gold > 4)
                {
                    tax = rand.Next(1, (int)(player.Gold * .25) + 1);
                    player.Gold -= tax;
                    attacker.Gold += tax;
                    attacker.Teleport = true;
                    returnMsg = "Your purse feels lighter.";                    
                }
            }

            return returnMsg;

        }
        #endregion

    }
}
