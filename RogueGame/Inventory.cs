using RogueCSharp.Data;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Diagnostics.Eventing.Reader;
using static RogueGame.GameTools;

namespace RogueGame
{
    /// <summary>
    /// Encapsulates all inventory item properties and special functions.
    /// </summary>
    internal class Inventory
    {
        #region Constants and Properties
        /// <summary>
        /// Inventory category
        /// </summary>
        public enum InvCategory
        {
            Food = 0,
            Ring = 1,
            Scroll = 2,
            Wand = 3,
            Staff = 4,
            Potion = 5,
            Armor = 6,
            Weapon = 7,
            Ammunition = 8,
            Amulet = 9,
            Gold = 10
        }
        public const int ZAP_CHARGE_COST = 50;
        /// <summary>
        /// Random number generator
        /// </summary>
        private static Random rand = new Random();
        /// <summary>
        /// List to contain potential code names for non-identified items.
        /// </summary>
        private List<(InvCategory, string)> CodeNames;
        /// <summary>
        /// Item category from enumeration
        /// </summary>
        public InvCategory ItemCategory { get; set; }
        /// <summary>
        /// Unique ID used for ordering.
        /// </summary>
        public InvTemplateID PriorityId { get; set; }
        /// <summary>
        /// Name if unidentified.
        /// </summary>
        public string? CodeName { get; set; }
        /// <summary>
        /// Identified name.
        /// </summary>
        public string RealName { get; set; }
        /// <summary>
        /// Plural of RealName
        /// </summary>
        public string PluralName { get; set; }
        /// <summary>
        /// Has the item been identified?
        /// </summary>
        public bool IsIdentified { get; set; }
        /// <summary>
        /// Can more than one of these fit in an inventory slot?
        /// </summary>
        public bool IsGroupable { get; set; }
        /// <summary>
        /// Is the item assigned to the player at the start of the game?
        /// </summary>
        public bool IsAssigned { get; set;  }
        /// <summary>
        /// Can the item be wielded as a weapon?
        /// </summary>
        public bool IsWieldable { get; set; }
        /// <summary>
        /// Is the item cursed?
        /// </summary>
        public bool IsCursed { get; set; }
        /// <summary>
        /// Is item protected from curse, attack, theft, etc..
        /// </summary>
        public bool IsProtected { get; set; }
        /// <summary>
        /// Armor class rating
        /// </summary>        
        public int ArmorClass { get; set; }
        /// <summary>
        /// Effectiveness bonus
        /// </summary>
        public int Increment { get; set; }
        /// <summary>
        /// Damage bonus
        /// </summary>
        public int DmgIncrement { get; set; }
        /// <summary>
        /// Accuracy bonus
        /// </summary>
        public int AccIncrement { get; set; }
        /// <summary>
        /// Minimum damage for weapon
        /// </summary>
        public int MinDamage { get; set; }
        /// <summary>
        /// Maximum damage for weapon
        /// </summary>
        public int MaxDamage { get; set; }
        /// <summary>
        /// Positive or negative bonus for weapon when thrown rather than wielded.
        /// </summary>
        public int ThrowingBonus { get; set; }
        /// <summary>
        /// Probability of item being generated when selected randomly.
        /// </summary>
        public int Probability { get; set; }
        /// <summary>
        /// Value of item when sold at end of game.
        /// </summary>
        public int SaleValue { get; set; }
        /// <summary>
        /// Symbol to be displayed.
        /// </summary>
        public MapGlyph DisplayCharacter { get; set; }
        /// <summary>
        /// Optional message to display when item is put to use.
        /// </summary>
        public string ActivateMessage { get; set; }
        /// <summary>
        /// Optional messsage to display when item is put away.
        /// </summary>
        public string DeactivateMessage { get; set; }        
        /// <summary>
        /// Location of the item on the map.
        /// </summary>
        public MapSpace Location { get; set; }
        /// <summary>
        /// Item templates - program grabs these at random to create new inventory on map.
        /// PriorityID values MUST BE UNIQUE. These will be used to identify the item elsewhere and to order the
        /// items in the inventory listing.
        /// </summary>
        private List<Inventory> invItems;
        /// <summary>
        /// Read-only collection of inventory templates.
        /// </summary>
        public ReadOnlyCollection<Inventory> InventoryItems => invItems.AsReadOnly();
        /// <summary>
        /// Item ID 
        /// </summary>
        private static int objID = 0;
        public int InstanceID = objID++;
        #endregion

        #region Procedures
        /// <summary>
        /// Creates a dummy inventory object for use by Game class.
        /// </summary>
        public Inventory(bool InitInventory)
        {
            // Setup inventory list with random code names.
            if (InitInventory) { 
                LoadCodeNames();
                LoadInventory();
                InitializeInventory();
            }
        }
        /// <summary>
        /// Clone a new object off of another. To be used with inventory object templates.
        /// </summary>
        /// <param name="Original">Original object to be cloned.</param>
        /// <returns></returns>
        public Inventory(Inventory Original)
        {        
            this.ItemCategory = Original.ItemCategory;
            this.PriorityId = Original.PriorityId;
            this.CodeName = Original.CodeName;
            this.RealName = Original.RealName;
            this.PluralName = Original.PluralName;
            this.IsIdentified = Original.IsIdentified;
            this.IsGroupable = Original.IsGroupable;
            this.IsAssigned = Original.IsAssigned;
            this.IsWieldable = Original.IsWieldable;
            this.IsCursed = Original.IsCursed;
            this.IsProtected = Original.IsProtected;
            this.ArmorClass = Original.ArmorClass;
            this.Increment = Original.Increment;
            this.AccIncrement = Original.AccIncrement;
            this.DmgIncrement = Original.DmgIncrement;
            this.MinDamage = Original.MinDamage;
            this.MaxDamage = Original.MaxDamage;
            this.ThrowingBonus = Original.ThrowingBonus;
            this.Probability = Original.Probability;
            this.SaleValue = Original.SaleValue;
            this.DisplayCharacter = Original.DisplayCharacter;
            this.ActivateMessage = Original.ActivateMessage;
            this.DeactivateMessage = Original.DeactivateMessage;
        }

        /// <summary>
        /// Constructor for creating inventory item from scratch.
        /// </summary>
        /// <param name="InvType">Inventory category</param>
        /// <param name="PriorityID">Template ID</param>
        /// <param name="CodeName">Name for unidentified item</param>
        /// <param name="RealName">Actual item name</param>
        /// <param name="PluralName">Plural form of name for display</param>
        /// <param name="Identified">Is the item identified?</param>
        /// <param name="Groupable">Can the item be part of a collection in inventory?</param>
        /// <param name="Wieldable">Can this be used as a weapon?</param>
        /// <param name="Cursed">Is it cursed?</param>
        /// <param name="Protected">Is the item protected from attack, theft, etc.?</param>
        /// <param name="ArmorClass">Class level for armor items</param>
        /// <param name="Increment">Item increment level</param>
        /// <param name="DamageInc">Damage increment</param>
        /// <param name="AccuracyInc">Accuracy increment</param>
        /// <param name="MinDamage">For weapons - minimum damage inflicted</param>
        /// <param name="MaxDamage">For weapons - maximum damage inflicted</param>
        /// <param name="ThrowingBonus">Positive or negative bonus for weapon when thrown rather than wielded.</param>
        /// <param name="Probability">Probability percentage of item being on map</param>
        /// <param name="SaleValue">Value of item when sold at end of game</param>
        /// <param name="DisplayChar">Symbol used for display</param>
        /// <param name="mainFunction">Delegate function for primary use</param>
        /// <param name="Throw">Delegate function when thrown</param>
        /// <param name="Zap">Delegate function for staffs and wands</param>
        public Inventory(InvCategory InvType, InvTemplateID PriorityID, string CodeName, string RealName, string PluralName, bool Identified,
            bool Groupable, bool Assigned, bool Wieldable, bool Cursed, bool Protected, int ArmorClass, int Increment, int DamageInc, int AccuracyInc,
            int MinDamage, int MaxDamage, int ThrowingBonus, int Probability, int SaleValue, MapGlyph DisplayChar, string ActivateMsg, string DeactivateMsg)
        {
            // Apply parameters
            this.ItemCategory = InvType; 
            this.PriorityId = PriorityID;
            this.CodeName = CodeName; 
            this.RealName = RealName;
            this.PluralName = PluralName;
            this.IsIdentified = Identified;
            this.IsGroupable = Groupable;
            this.IsAssigned = Assigned;
            this.IsWieldable = Wieldable;
            this.IsCursed = Cursed;
            this.IsProtected = Protected;
            this.ArmorClass = ArmorClass;
            this.Increment = Increment;
            this.DmgIncrement = DamageInc;
            this.AccIncrement = AccuracyInc;
            this.MinDamage = MinDamage;
            this.MaxDamage = MaxDamage;
            this.ThrowingBonus = ThrowingBonus;
            this.Probability = Probability;
            this.SaleValue = SaleValue;
            this.DisplayCharacter = DisplayChar;
            this.ActivateMessage = ActivateMsg;
            this.DeactivateMessage = DeactivateMsg;
        }

        /// <summary>
        /// Primary constructor for randomly selecting item from template collection
        /// </summary>
        /// <param name="InvType">Inventory category</param>
        /// <param name="PriorityID">Template ID</param>
        /// <param name="CodeName">Name for unidentified item</param>
        /// <param name="RealName">Actual item name</param>
        /// <param name="PluralName">Plural form of name for display</param>
        /// <param name="Probability">Probability percentage of item being on map</param>
        /// <param name="DisplayChar">Symbol used for display</param>
        /// <param name="mainFunction">Delegate function for primary use</param>
        /// <param name="Throw">Delegate function when thrown</param>
        /// <param name="Zap">Delegate function for staffs and wands</param>
        public Inventory(InvCategory InvType, InvTemplateID PriorityID, string CodeName, string RealName, string PluralName, MapGlyph DisplayChar, 
            int Probability, bool Assigned)
        {
            // Apply parameters and most common settings
            this.ItemCategory = InvType;
            this.PriorityId = PriorityID;
            this.CodeName = CodeName;
            this.RealName = RealName;
            this.PluralName = PluralName;
            this.DisplayCharacter = DisplayChar;
            this.IsGroupable = true;
            this.IsAssigned = Assigned;
            this.Probability = Probability;

            // If decide if it's wieldable based on type
            this.IsWieldable = ((int)InvType is >= 3 and <= 9);

            // If the two names are the same or the type is greater than 6, it's identified.
            this.IsIdentified = (this.RealName == this.CodeName || (int)this.ItemCategory > 5);
        }
        /// <summary>
        /// For every inventory template that is marked as non-identified, select a random
        /// code name from the same category and then remove it from the list.
        /// </summary>
        public void InitializeInventory()
        {
            List<(InvCategory, string)> names = new List<(InvCategory, string)>();
            (InvCategory, string) code;

            // Iterate through template collection and assign code names.

            foreach (Inventory item in invItems)
            {
                if (!item.IsIdentified)
                {
                    names = CodeNames.Where(c => c.Item1 == item.ItemCategory).ToList();
                    if (names.Count > 0)
                    {
                        code = names[rand.Next(0, names.Count)];
                        item.CodeName = code.Item2;
                        CodeNames.Remove(code);
                    }
                }
            }
        }
        /// <summary>
        /// Instantiate code names list
        /// </summary>
        private void LoadCodeNames()
        {
            this.CodeNames =[
                (InvCategory.Ring, "agate"),
                (InvCategory.Ring, "adamite"),
                (InvCategory.Ring, "amethyst"),
                (InvCategory.Ring, "beryl"),
                (InvCategory.Ring, "bloodstone"),
                (InvCategory.Ring, "carnelian"),
                (InvCategory.Ring, "diamond"),
                (InvCategory.Ring, "emerald"),
                (InvCategory.Ring, "garnet"),
                (InvCategory.Ring, "iolite"),
                (InvCategory.Ring, "jade"),
                (InvCategory.Ring, "lapis-lazuli"),
                (InvCategory.Ring, "moonstone"),
                (InvCategory.Ring, "onyx"),
                (InvCategory.Ring, "opal"),
                (InvCategory.Ring, "pearl"),
                (InvCategory.Ring, "sapphire"),
                (InvCategory.Ring, "stibotantalite"),
                (InvCategory.Ring, "tiger-eye"),
                (InvCategory.Ring, "turquoise"),
                (InvCategory.Scroll, "Forsan et haec olim meminisse iuvabit."), // Perhaps even these things will be pleasing to remember one day.
                (InvCategory.Scroll, "Ab antiquo"), // From antiquity
                (InvCategory.Scroll, "Acta deos numquam mortalia fallunt."), // Mortal deeds never deceive the gods.
                (InvCategory.Scroll, "Ad astra per aspera"), // To the stars through difficulties
                (InvCategory.Scroll, "Aquila non capit muscas."), // The eagle does not catch flies
                (InvCategory.Scroll, "Audentes fortuna iuvat."), // Fortune favors the brave.
                (InvCategory.Scroll, "Audi, vide, tace."), // Hear, see, be silent.
                (InvCategory.Scroll, "Aurum potestas est."),  // Gold is power.
                (InvCategory.Scroll, "Carpe noctem."), // Seize the night.
                (InvCategory.Scroll, "Charta pardonationis utlagariae"), // A letter of pardon for the outlaw.
                (InvCategory.Scroll, "Comedamus et bibamus, cras enim moriemur."), // Let us eat and drink for tomorrow we die.
                (InvCategory.Scroll, "Cuncti adsint meritaeque expectent praemia palmae."), // Let all come who by merit deserve the most reward
                (InvCategory.Scroll, "Defendit numerus"), // Safety in numbers.
                (InvCategory.Scroll, "Descensus in cuniculi cavum"), // The descent into the cave of the rabbit (Down the rabbit hole)
                (InvCategory.Scroll, "Dies tenebrosa sicut nox"),  // A day as dark as night.
                (InvCategory.Scroll, "Ducunt volentem fata, nolentem trahunt."), // Fates lead the willing, drag the unwilling.
                (InvCategory.Scroll, "Troglodytae dormientes titillari non debent."), // Sleeping trolls should not be tickled.
                (InvCategory.Scroll, "Dum vivimus, vivamus."),  // While we live, let us live.
                (InvCategory.Scroll, "Heu, fugaces labuntur horae!"), // Alas the fleeting hours slip away.
                (InvCategory.Scroll, "Errare humanum est."), // To err is human.
                (InvCategory.Scroll, "Videre nec videre."), // To see and not be seen.
                (InvCategory.Scroll, "Experientia docet."),  // Experience teaches.
                (InvCategory.Scroll, "Faber est suae quisque fortunae."), // every man is the artisan of his own fortune
                (InvCategory.Scroll, "Fac fortia et patere."), // Do brave deeds and endure.
                (InvCategory.Scroll, "Factum fieri infectum non potest."), // It is impossible for a deed to be undone.
                (InvCategory.Scroll, "Fortis cadere, cedere non potest."), // The brave may fall but cannot yield.
                (InvCategory.Scroll, "Hic sunt monstra."), // Here there be monsters.
                (InvCategory.Scroll, "Ignis aurum probat."), // Fire tests gold.
                (InvCategory.Wand, "copper"),
                (InvCategory.Wand, "gold"),
                (InvCategory.Wand, "iron"),
                (InvCategory.Wand, "nickel"),
                (InvCategory.Wand, "silver"),
                (InvCategory.Wand, "titanium"),
                (InvCategory.Wand, "steel"),
                (InvCategory.Wand, "aluminum"),
                (InvCategory.Wand, "brass"),
                (InvCategory.Wand, "bronze"),
                (InvCategory.Wand, "glass"),
                (InvCategory.Wand, "granite"),
                (InvCategory.Wand, "platinum"),
                (InvCategory.Staff, "birch"),
                (InvCategory.Staff, "cedar"),
                (InvCategory.Staff, "elm"),
                (InvCategory.Staff, "maple"),
                (InvCategory.Staff, "redwood"),
                (InvCategory.Staff, "teak"),
                (InvCategory.Staff, "walnut"),
                (InvCategory.Staff, "pine"),
                (InvCategory.Staff, "oak"),
                (InvCategory.Staff, "dogwood"),
                (InvCategory.Staff, "fir"),
                (InvCategory.Staff, "acacia"),
                (InvCategory.Potion, "crimson"),
                (InvCategory.Potion, "blue"),
                (InvCategory.Potion, "green"),
                (InvCategory.Potion, "brown"),
                (InvCategory.Potion, "orange"),
                (InvCategory.Potion, "jade"),
                (InvCategory.Potion, "pale"),
                (InvCategory.Potion, "electric blue"),
                (InvCategory.Potion, "pink"),
                (InvCategory.Potion, "clear"),
                (InvCategory.Potion, "black"),
                (InvCategory.Potion, "purple"),
                (InvCategory.Potion, "magenta"),
                (InvCategory.Potion, "red"),
                (InvCategory.Potion, "golden"),
                (InvCategory.Potion, "amber"),
            ];
        }
        /// <summary>
        /// PropertyID enumeration for inventory templates.
        /// </summary>
        public enum InvTemplateID
        {
            TheAmulet = 0,

            // Food
            SomeFood = 1,
            Mango = 2,

            // Scrolls
            ScrollOfIdentify = 3,
            ScrollOfMagicMapping = 4,
            ScrollOfEnchantArmor = 5,
            ScrollOfEnchantWeapon = 6,
            ScrollOfFoodDetection = 7,
            ScrollOfLight = 8,
            ScrollOfConfuseMonster = 9,
            ScrollOfRemoveCurse = 10,
            ScrollOfSleep = 11,
            ScrollOfTeleportation = 12,
            ScrollOfAggravateMonsters = 13,
            ScrollOfCreateMonster = 14,
            ScrollOfGoldDetection = 15,
            ScrollOfHoldMonsters = 16,
            ScrollOfProtectArmor = 17,
            ScrollOfClearMonsters = 18,
            ScrollOfBlankPaper = 19,

            // Potions
            PotionOfGainStrength = 20,
            PotionOfHealing = 21,
            PotionOfLevitation = 22,
            PotionOfMagicDetection = 23,
            PotionOfMonsterDetection = 24,
            PotionOfSeeInvisible = 25,
            PotionOfExtraHealing = 26,
            PotionOfHasteSelf = 27,
            PotionOfRaiseLevel = 28,
            PotionOfRestoreStrength = 29,
            PotionOfBlindness = 30,
            PotionOfConfusion = 31,
            PotionOfHallucination = 32,
            PotionOfParalysis = 33,
            PotionOfPoison = 34,
            PotionOfThirstQuenching = 35,

            // Rings
            RingOfAddStrength = 36,
            RingOfProtection = 37,
            RingOfSearching = 38,
            RingOfIncreaseDamage = 39,
            RingOfMaintainArmor = 40,
            RingOfRegeneration = 41,
            RingOfSlowDigestion = 42,
            RingOfStealth = 43,
            RingOfSustainStrength = 44,
            RingOfTeleportation = 45,
            RingOfAggravateMonster = 46,
            RingOfAdornment = 47,

            // Armor
            StuddedLeatherArmor = 48,
            LeatherArmor = 49,
            RingMail = 50,
            ScaleMail = 51,
            ChainMail = 52,
            SplintMail = 53,
            BandedMail = 54,
            PlateMail = 55,

            // Staves
            StaffOfLight = 56,
            StaffOfStriking = 57,
            StaffOfMagicMissile = 58,
            StaffOfDrainLife = 59,
            StaffOfCancellation = 60,
            StaffOfNothing = 61,

            // Wands
            WandOfFire = 62,
            WandOfCold = 63,
            WandOfHasteMonster = 64,
            WandOfPolymorph = 65,
            WandOfHoldMonster = 66,
            WandOfTeleportAway = 67,
            WandOfNothing = 68,
            
            // Weapons
            Mace = 69,
            ShortBow = 70,
            Crossbow = 71,
            Dagger = 72,
            LongSword = 73,
            Spear = 74,
            TwoHandedSword = 75,
            
            // Ammunition
            Arrow = 76,
            CrossbowBolt = 77,
            Dart = 78,
            
            // Gold
            Gold = 79
        }
        /// <summary>
        /// Load inventory items into this instance of the class. PriorityID and names values MUST BE UNIQUE.
        /// New property ID members can be added to the InvTempalate ID enuemration above.
        /// These will be used to identify the item elsewhere and to order the items in the inventory listing.
        /// </summary>
        private void LoadInventory()
        {            
            DataMgmt dm = new DataMgmt();
            ImmutableList<DbInventory> inventoryList = dm.GetInventoryList();
            GameInventory gInventory;
            InvTemplateID template;
           
            this.invItems = new List<GameInventory>();
            
            foreach (DbInventory inv in inventoryList)
            {
                if (Enum.TryParse<InvTemplateID>(inv.TemplateId, true, out template))
                {
                    gInventory = new GameInventory(
                        (RogueGame.Inventory.InvCategory)inv.InvCategory,
                        template,
                        inv.CodeName != null ? inv.CodeName : "",
                        inv.RealName,
                        inv.PluralName,
                        inv.Identified != 0,
                        inv.Groupable != 0,
                        inv.Assigned != 0,
                        inv.Wieldable != 0,
                        inv.Cursed != 0,
                        inv.Protected != 0,
                        inv.AmorClass,
                        inv.Increment,
                        inv.DamageInc,
                        inv.AccuracyInc,
                        inv.MinDamage,
                        inv.MaxDamage,
                        inv.ThrowingBonus,
                        inv.Probability,
                        inv.SaleValue,
                        new MapGlyph(inv.DisplayChar[0], Color.FromName(inv.ForeColor), Color.FromName(inv.BackColor)),
                        inv.ActivateMsg != null ? inv.ActivateMsg : "",
                        inv.DeactivateMsg != null ? inv.DeactivateMsg : ""
                        );

                    invItems.Add(gInventory);
                }
            }

            /*
            this.invItems = new List<GameInventory>()
            {
                new Inventory(InvCategory.Amulet, InvTemplateID.TheAmulet, "The Amulet", "The Amulet", "The Amulets", true, false, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 0, 0, new MapGlyph(AMULET.DisplayChar, Color.Yellow, Color.Black), "", ""),
                new Inventory(InvCategory.Food, InvTemplateID.SomeFood, "some food", "some food", "rations of food", new MapGlyph('♣', Color.Red, Color.Black), 60, true),
                new Inventory(InvCategory.Food, InvTemplateID.Mango, "a mango", "a mango", "mangoes", new MapGlyph('♣', Color.Red, Color.Black), 60, false),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfIdentify, "", "Identify", "Identify", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 15, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfMagicMapping, "", "Magic Mapping", "Magic Mapping", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfEnchantArmor, "", "Enchant Armor", "Enchant Armor", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfEnchantWeapon, "", "Enchant Weapon", "Enchant Weapon", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfFoodDetection, "", "Food Detection", "Food Detection", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfLight, "", "Light", "Light", false, true, false, true, false,  false,0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfConfuseMonster, "", "Confuse Monster", "Confuse Monster", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfRemoveCurse, "", "Remove Curse", "Remove Curse", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfSleep, "", "Sleep", "Sleep", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfTeleportation, "", "Teleportation", "Teleportation", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfAggravateMonsters, "", "Aggravate Monsters", "Aggravate Monsters", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfCreateMonster, "", "Create Monster", "Create Monster", false, true, false, true, false, false,0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfGoldDetection, "", "Gold Detection", "Gold Detection", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfHoldMonsters, "", "Hold Monsters", "Hold Monsters", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfProtectArmor, "", "Protect Armor", "Protect Armor", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfClearMonsters, "", "Clear Monsters", "Clear Monsters", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Scroll, InvTemplateID.ScrollOfBlankPaper, "", "Blank Paper", "Blank Paper", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('♪', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfGainStrength, "", "Gain Strength", "Gain Strength", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfHealing, "", "Healing", "Healing", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfLevitation, "", "Levitation", "Levitation", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfMagicDetection, "", "Magic Detection", "Magic Detection", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfMonsterDetection, "", "Monster Detection", "Monster Detection", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfSeeInvisible, "", "See Invisible", "See Invisible", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfExtraHealing, "", "Extra Healing", "Extra Healing", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfHasteSelf, "", "Haste Self", "Haste Self", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfRaiseLevel, "", "Raise Level", "Raise Level", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfRestoreStrength, "", "Restore Strength", "Restore Strength", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfBlindness, "", "Blindness", "Blindness", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfConfusion, "", "Confusion", "Confusion", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfHallucination, "", "Hallucination", "Hallucination", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfParalysis, "", "Paralysis", "Paralysis", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfPoison, "", "Poison", "Poison", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Potion, InvTemplateID.PotionOfThirstQuenching, "", "Thirst Quenching", "Thirst Quenching", false, true, false, true, false, false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('¡', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfAddStrength, "", "Add Strength", "Add Strength", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "You feel a little stronger now.", "You feel a little weaker."),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfProtection, "", "Protection", "Protection", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfSearching, "", "Searching", "Searching", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfIncreaseDamage, "", "Increase Damage", "Increase Damage", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfMaintainArmor, "", "Maintain Armor", "Maintain Armor", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfRegeneration, "", "Regeneration", "Regeneration", false, false, false, false, false, false, 0, 2, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfSlowDigestion, "", "Slow Digestion", "Slow Digestion", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfStealth, "", "Stealth", "Stealth", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfSustainStrength, "", "Sustain Strength", "Sustain Strength", false, false, false, false, false, false, 0, 1, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfTeleportation, "", "Teleportation", "Teleportation", false, false, false, false, false, false, 0, 0, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfAggravateMonster, "", "Aggravate Monster", "Aggravate Monster", false, false, false, false, false, false, 0, 0, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "", ""),
                new Inventory(InvCategory.Ring, InvTemplateID.RingOfAdornment, "", "Adornment", "Adornment", false, false, false, false, false, false, 0, 0, 0, 0, 0, 0, 0, 10, 0, new MapGlyph('ö', Color.Orange, Color.Black), "Such a stylish ring ... it reflects the torchlight nicely.", "It really was kind of useless."),
                new Inventory(InvCategory.Armor, InvTemplateID.StuddedLeatherArmor, "Studded leather armor", "Studded leather armor", "Studded leather armor", false, false, true, true, false, false,3, 1, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Armor, InvTemplateID.LeatherArmor, "Leather armor", "Leather armor", "Leather armor", false, false, false, true, false,  false, 2, 1, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Armor, InvTemplateID.RingMail, "ring mail", "ring mail", "ring mail", false, false, false, false, false, false,3, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Armor, InvTemplateID.ScaleMail, "scale mail", "scale mail", "scale mail", false, false, false, false, false, false,4, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Armor, InvTemplateID.ChainMail, "chain mail", "chain mail", "chain mail", false, false, false, false, false, false,5, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Armor, InvTemplateID.SplintMail, "splint mail", "splint mail", "splint mail", false, false, false, false, false, false,6, 0, 0, 0, 0, 0, 0, 25, 0,new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Armor, InvTemplateID.BandedMail, "banded mail", "banded mail", "banded mail", false, false, false, false, false, false,6, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Armor, InvTemplateID.PlateMail, "plate mail", "plate mail", "plate mail", false, false, false, false, false,  false,7, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('◘', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Staff, InvTemplateID.StaffOfLight, "Light", "Light", "Light", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('ƒ', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Staff, InvTemplateID.StaffOfStriking, "Striking", "Striking", "Striking", false, false, false, true, false, false, 0, 1, 3, 10, 1, 8, 0, 15, 300, new MapGlyph('ƒ', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Staff, InvTemplateID.StaffOfMagicMissile, "Magic Missile", "Magic Missile", "Magic Missile", false, false, false, true, false, false, 0, 1, 1, 1, 1, 4, 0, 15, 300, new MapGlyph('ƒ', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Staff, InvTemplateID.StaffOfDrainLife, "Drain Life", "Drain Life", "Drain Life", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('ƒ', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Staff, InvTemplateID.StaffOfCancellation, "Cancellation", "Cancellation", "Cancellation", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('ƒ', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Staff, InvTemplateID.StaffOfNothing, "Hiking", "Hiking", "Hiking", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('ƒ', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Wand, InvTemplateID.WandOfFire, "Fire", "Fire", "Fire", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('/', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Wand, InvTemplateID.WandOfCold, "Cold", "Cold", "Cold", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('/', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Wand, InvTemplateID.WandOfHasteMonster, "Haste Monster", "Haste Monster", "Haste Monster", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('/', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Wand, InvTemplateID.WandOfPolymorph, "Polymorph", "Polymorph", "Polymorph", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('/', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Wand, InvTemplateID.WandOfHoldMonster, "Hold Monster", "Hold Monster", "Hold Monster", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('/', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Wand, InvTemplateID.WandOfTeleportAway, "Teleport", "Teleport", "Teleport", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('/', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Wand, InvTemplateID.WandOfNothing, "Ornamentation", "Ornamentation", "Ornamentation", false, false, false, true, false, false, 0, 1, 1, 1, 0, 0, 0, 15, 300, new MapGlyph('/', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Weapon, InvTemplateID.Mace, "mace", "mace", "maces", false, false, true, true, false,  false,0, 0, 1, 1, 2, 8, -3, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Weapon, InvTemplateID.ShortBow, "short bow", "short bow", "short bows", false, false, true, true, false, false, 0, 0, 0, 2, 1, 1, 0, 30, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Weapon, InvTemplateID.Crossbow, "crossbow", "crossbow", "crossbows", false, false, false, true, false, false, 0, 0, 0, 3, 1, 1, 0, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Weapon, InvTemplateID.Dagger, "dagger", "dagger", "daggers", false, false, false, true, false, false,0, 0, 0, 1, 1, 4, 2, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Weapon, InvTemplateID.LongSword, "long sword", "long sword", "long swords", false, false, false, true, false,  false,0, 0, 0, 1, 3, 12, -10, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Weapon, InvTemplateID.Spear, "spear", "spear", "spears", false, false, false, true, false,  false,0, 0, 0, 1, 1, 8, -2, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Weapon, InvTemplateID.TwoHandedSword, "two-handed sword", "two-handed sword", "two-handed swords", false, false, false, true, false,  false,0, 0, 0, 1, 4, 16, -14, 20, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Ammunition, InvTemplateID.Arrow, "arrow", "arrow", "arrows", false, true, true, true, false,  false,0, 0, 0, 0, 1, 1, 4, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Ammunition, InvTemplateID.CrossbowBolt, "crossbow bolt", "crossbow bolt", "crossbow bolts", false, true, false, true, false, false, 0, 0, 0, 1, 1,2, 8, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Ammunition, InvTemplateID.Dart, "dart", "dart", "darts", false, true, false, true, false,  false,0, 0, 0, 0, 1, 1, 2, 25, 0, new MapGlyph('↑', Color.Blue, Color.Black), "", ""),
                new Inventory(InvCategory.Gold, InvTemplateID.Gold, "gold", "gold", "gold", true, true, false, false, false,  false, 0, 0, 0, 0, 0, 0, 0, 25, 0, new MapGlyph('*', Color.Gold, Color.Black), "", "")
            };
            */
        }
        /// <summary>
        /// Generates grouped inventory listing for inventory display screen.
        /// </summary>
        /// <param name="PlayerInventory"></param>
        /// <returns></returns>
        public static List<InventoryLine> InventoryDisplay(List<Inventory> PlayerInventory)
        {
            char charID = 'a';

            // Get the player's current inventory in a grouped format.

            List<InventoryLine> lines = new List<InventoryLine>();

            // Get groupable inventory.
            var groupedInventory =
                (from invEntry in PlayerInventory
                    where invEntry.IsGroupable && invEntry.ItemCategory !=  InvCategory.Gold
                    group invEntry by new { invEntry.PriorityId, invEntry.Increment } into itemGroup
                    select itemGroup).ToList();

            // Get non-groupable inventory.
            var individualItems =
                (from invEntry in PlayerInventory
                    where !invEntry.IsGroupable
                    select invEntry).ToList();

            // Create a unique list of grouped items and count of each.
            foreach (var itemGroup in groupedInventory)
                lines.Add(new InventoryLine { Count = itemGroup.Count(), 
                    InvItem = itemGroup.First() });

            // Add non-grouped items.
            foreach (var invEntry in individualItems)
                lines.Add(new InventoryLine { Count = 1, InvItem = invEntry });

            // Order new list by item category.
            lines = lines.OrderBy(x => x.InvItem.PriorityId).ToList();

            // Call the ListingDescription function to get a finished description.
            foreach (InventoryLine line in lines)
            {
                line.ID = charID;
                line.Description = line.ID + ".) " + ListingDescription(line.Count, line.InvItem);
                charID++;
            }

            return lines;
        }
        /// <summary>
        /// Main function for generating item description for inventory display.
        /// </summary>
        /// <param name="Number">Number of items in inventory slot</param>
        /// <param name="Item">Actual item</param>
        /// <returns></returns>
        public static string ListingDescription(int Number, Inventory Item)
        {
            // Single function to create inventory listing description for item and 
            // handle all the grammatical adjustments.


            string increments = "";
            string retValue = "";
            string categoryName() => Number == 1 ? AddEnglishArticle(Item.ItemCategory.ToString().ToLower()) : Number.ToString() + " " + Item.ItemCategory.ToString().ToLower() + "s";
            string unIdentified() => Number == 1 ? AddEnglishArticle(Item.CodeName!.ToLower()) + " " + Item.ItemCategory.ToString().ToLower()
                            : Number.ToString() + " " + Item.CodeName!.ToLower() + " " + Item.ItemCategory.ToString().ToLower() + "s";
            string Identified() => Number == 1 ? "a " + Item.ItemCategory.ToString().ToLower() + " of " + Item.RealName
                            : Number.ToString() + " " + Item.ItemCategory.ToString().ToLower() + "s of " + Item.RealName;

            switch (Item.ItemCategory)
            {
                // Make adjustments by inventory category.
                case InvCategory.Food:
                    if (Number == 1)
                        retValue = Item.RealName;
                    else
                        retValue = Number.ToString() + " " + Item.PluralName;
                    break;
                case InvCategory.Ammunition:
                    retValue = Number == 1 ? AddEnglishArticle(Item.RealName) : Number.ToString() + " " + Item.PluralName;
                    break;
                case InvCategory.Weapon:
                    retValue = AddEnglishArticle(Item.RealName);
                    break;
                case InvCategory.Ring:                
                case InvCategory.Wand:
                case InvCategory.Potion:
                case InvCategory.Staff:
                    if (Item.IsIdentified)
                        retValue = Identified();
                    else
                        retValue = unIdentified();
                    break;                
                case InvCategory.Scroll:
                    if (Item.IsIdentified)
                        retValue = Identified();
                    else
                        retValue = Number == 1 ? categoryName() + " called \"" + Item.CodeName + "\""
                            : categoryName() + " called \"" + Item.CodeName + "\"";
                    break;
                case InvCategory.Armor:
                    retValue = Item.RealName;
                    break;
                default:
                    retValue = Item.RealName;
                    break;
            }

            if (Item.IsIdentified)
            {
                // Add increments if there are any.
                switch (Item.ItemCategory)
                {
                    case InvCategory.Ring:
                        if (Item.Increment != 0) increments = Item.Increment.ToString("+0;-#");
                        break;
                    case InvCategory.Armor:
                        increments += $"class {Item.ArmorClass} ";
                        if (Item.Increment != 0) increments += Item.Increment.ToString("+0;-#");
                        break;
                    case InvCategory.Wand:
                    case InvCategory.Staff:
                    case InvCategory.Weapon:
                    case InvCategory.Ammunition:
                        if (Item.Increment != 0) increments = Item.Increment.ToString("+0;-#") + " ";
                        increments += " Acc: " + Item.AccIncrement.ToString("+0;-#") + " ";
                        increments += " Dmg: " + Item.DmgIncrement.ToString("+0;-#");
                        break;
                    default:
                        break;
                }
            }

            if (increments.Length > 0)
            {
                increments = increments.TrimEnd();
                increments = $" ({increments})";
                retValue += increments;
            }

            return retValue;
        }

        /// <summary>
        /// Get a specific inventory item by name from the list of templates.
        /// </summary>
        /// <param name="Item"></param>
        /// <returns></returns>
        public Inventory? GetInventoryItem(Inventory.InvTemplateID Item, int Increment)
        {
            Inventory? retInv = null;

            List<Inventory> retList = (from Inventory item in InventoryItems
                        where item.PriorityId == Item
                        select item).ToList();

            // Clone a new object from template and make some adjustments.
            if (retList.Count > 0) {
                retInv = new Inventory(retList[0]);
                retInv.Increment = Increment;
                InventoryVariation(retInv);
            }

            return retInv;
        }
        /// <summary>
        /// Introduces random variations into inventory items.
        /// </summary>
        /// <param name="item"></param>
        public void InventoryVariation(Inventory item)
        {
            item.IsCursed = (!item.IsProtected && rand.Next(1, 101) < ITEM_CURSE_PROB);

            switch (item.ItemCategory)
            {
                case InvCategory.Gold:
                    if (item.Increment < MIN_GOLD_AMT)
                        item.Increment = rand.Next(MIN_GOLD_AMT, MAX_GOLD_AMT + 1);
    
                    break;
                case InvCategory.Armor:
                case InvCategory.Ring:
                    item.Increment = item.IsCursed ? rand.Next(-5, 0) : rand.Next(1, 6);
                    break;
                case InvCategory.Wand:
                case InvCategory.Staff:
                    // Sale value based on number of charges * 50.
                    item.SaleValue = ZAP_CHARGE_COST * rand.Next(2, 11); 
                    break;
            }
        }

        /// <summary>
        /// Generates random item of specific category from inventory template list.
        /// </summary>
        /// <param name="InvType">Specific category</param>
        /// <returns></returns>
        public Inventory GetInventoryItem(InvCategory InvType, MapSpace Location)
        {
            Inventory returnVal;

            // Get a random item from a specific inventory category.
            List<Inventory> invSelect = (from Inventory item in InventoryItems
                                            where item.ItemCategory == InvType
                                            select item).ToList();

            // Clone a new object from template.
            returnVal = new Inventory(invSelect[rand.Next(invSelect.Count)]);
            returnVal.Location = Location;
            returnVal.InventoryVariation(returnVal);

            return returnVal;
        }
        /// <summary>
        /// Generates random item from inventory template list.
        /// 8/15/2026 - Changed to accept probability limit and changed probability calculation.
        /// </summary>
        /// <param name="Location">MapSpace where items should be placed.</param>
        /// <param name="Probability">Returns items with probability occurrence below this limit.</param>
        /// <returns></returns>
        public Inventory? GetInventoryItem(MapSpace Location)
        {
            Inventory? returnVal = null;
            int probabilityTotal;

            // Clone a new object from template. Exclude gold and amulet.
            List<Inventory> invSelect = (from Inventory item in InventoryItems
                                         where item.ItemCategory != InvCategory.Gold
                                         && item.ItemCategory != InvCategory.Amulet
                                         select item)
                                         .OrderBy(x => Random.Shared.Next()).ToList();

            // Get a sum of the probability weights and a random number within that limit.
            probabilityTotal = rand.Next(invSelect.Sum(item => item.Probability));

            // Iterate through the list, subtracting weights from
            // the random number until we get to 0. Return that item.
            foreach(Inventory item in invSelect)
            {
                probabilityTotal -= item.Probability;
                
                if (probabilityTotal < 0)
                {
                    returnVal = new Inventory(item);
                    returnVal.Location = Location;
                    InventoryVariation(item);
                    break;
                }
            }
            
            return returnVal;
        }
        /// <summary>
        /// Get the list of inventory assigned at the start of the game.
        /// </summary>
        /// <returns></returns>
        public List<Inventory>? GetAssignedInventory()
        {
            List<Inventory> retList = (from Inventory item in this.InventoryItems
                                       where item.IsAssigned
                                       select item).ToList();

            // Return the list of templates.
            if (retList.Count > 0) return retList; else return null;
        }
    }
    #endregion

    /// <summary>
    /// Class used for constructing inventory display lines.
    /// </summary>
    internal class InventoryLine
    {
        // InventoryLine class for formatting inventory display.
        public char ID;
        public int Count;
        public Inventory InvItem;
        public string Description;
    }


}
