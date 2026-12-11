using System.Collections.Generic;
using System.IO;
using Tindahan.Data;
using UnityEditor;
using UnityEngine;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Menu: Tindahan > Generate Seed Data.
    /// Creates the starter ScriptableObject assets from the ERD plan under Assets/Data/.
    /// Safe to run again: assets that already exist are NOT overwritten, so your edits are kept.
    /// Prices are placeholder game values. Brand names are parodies.
    /// </summary>
    public static class SeedDataGenerator
    {
        private const string Root = "Assets/Data";

        // Lookup tables so later steps can find what earlier steps made.
        private static readonly Dictionary<string, CategorySO> categories = new Dictionary<string, CategorySO>();
        private static readonly Dictionary<string, TellSO> tells = new Dictionary<string, TellSO>();
        private static readonly Dictionary<string, CreatureSO> creatures = new Dictionary<string, CreatureSO>();
        private static readonly Dictionary<string, ArchetypeSO> archetypes = new Dictionary<string, ArchetypeSO>();

        [MenuItem("Tindahan/Generate Seed Data")]
        public static void Generate()
        {
            categories.Clear(); tells.Clear(); creatures.Clear(); archetypes.Clear();

            MakeCategories();
            MakeProducts();
            MakeDenominations();
            MakeTells();
            MakeCreatures();
            MakeArchetypes();
            MakeTemplates();
            MakeNights();
            MakeEndings();
            MakeSupplies();

            AssetDatabase.SaveAssets();
            BuildDatabase();
            Debug.Log("Tindahan seed data ready in " + Root);
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Load the asset if it exists, otherwise create it. "created" says which.</summary>
        private static T GetOrCreate<T>(string folder, string fileName, out bool created) where T : ContentSO
        {
            EnsureFolder(folder);
            string path = $"{folder}/{fileName}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (created)
            {
                asset = ScriptableObject.CreateInstance<T>();
                asset.EnsureGuid();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static void Save(Object asset) => EditorUtility.SetDirty(asset);

        // ---------------------------------------------------------------- categories

        private static void MakeCategories()
        {
            AddCategory("Chichirya", "Chichirya", "Snacks", "Hanging rack");
            AddCategory("Kendi", "Kendi", "Candy", "Candy jars");
            AddCategory("Inumin", "Inumin", "Drinks", "Fridge");
            AddCategory("Pagkain", "Pagkain", "Food", "Shelf");
            AddCategory("PangAraw", "Pang-araw-araw", "Daily needs", "Shelf");
            AddCategory("Panlaban", "Panlaban", "Protection", "Under counter");
        }

        private static void AddCategory(string key, string fil, string en, string zone)
        {
            CategorySO c = GetOrCreate<CategorySO>(Root + "/Categories", "Category_" + key, out bool created);
            if (created) { c.nameFil = fil; c.nameEn = en; c.shelfZone = zone; Save(c); }
            categories[key] = c;
        }

        // ---------------------------------------------------------------- products

        private static void MakeProducts()
        {
            // category, file key, name, local name, price (centavos), tingi, unit label, deposit, unlock night
            AddProduct("Chichirya", "CornChips", "Corn chips, small pack", "Chipsy", 1200, false, "pack", 0, 1);
            AddProduct("Chichirya", "GarlicCornick", "Garlic cornick", "Mani-Bawang", 800, false, "pack", 0, 1);
            AddProduct("Chichirya", "Crackers", "Crackers", "Skyflake-style", 800, true, "pack", 0, 1);
            AddProduct("Kendi", "PeanutChoco", "Peanut chocolate bar", "Choco-Mani", 300, true, "piece", 0, 1);
            AddProduct("Kendi", "MilkCandy", "Milk candy", "Kendi", 100, true, "piece", 0, 1);
            AddProduct("Inumin", "Softdrink", "Softdrink, 8 oz bottle", "Sofdrink", 1500, false, "bottle", 500, 1);
            AddProduct("Inumin", "JuicePouch", "Powdered juice", "Juice", 1000, false, "pouch", 0, 1);
            AddProduct("Inumin", "Coffee3in1", "3-in-1 coffee sachet", "Kopi-Oh", 900, true, "sachet", 0, 1);
            AddProduct("Inumin", "ChocoMalt", "Chocolate malt sachet", "Tsokolate", 900, true, "sachet", 0, 2);
            AddProduct("Pagkain", "Pancit", "Instant pancit canton", "Pansit Kanton", 1600, false, "pack", 0, 1);
            AddProduct("Pagkain", "Sardines", "Canned sardines", "Sardinas", 2400, false, "can", 0, 2);
            AddProduct("Pagkain", "Egg", "Egg", "Itlog", 900, true, "piece", 0, 2);
            AddProduct("Pagkain", "Pandesal", "Pandesal", "Pandesal", 300, true, "piece", 0, 1);
            AddProduct("PangAraw", "ShampooSachet", "Shampoo sachet", "Shampu", 800, true, "sachet", 0, 1);
            AddProduct("PangAraw", "BarSoap", "Bar soap", "Sabon", 2500, false, "bar", 0, 2);
            AddProduct("PangAraw", "Candle", "Candle", "Kandila", 700, true, "piece", 0, 3);
            AddProduct("PangAraw", "Matches", "Matches", "Posporo", 200, true, "box", 0, 1);
            AddProduct("Panlaban", "Garlic", "Garlic bulb", "Bawang", 500, true, "bulb", 0, 3);
            AddProduct("Panlaban", "RockSalt", "Rock salt", "Asin", 1000, false, "pack", 0, 3);
        }

        private static void AddProduct(string cat, string key, string name, string local,
            int price, bool tingi, string unit, int deposit, int unlock)
        {
            ProductSO p = GetOrCreate<ProductSO>(Root + "/Products", "Product_" + key, out bool created);
            if (!created) return;
            p.category = categories[cat];
            p.productName = name; p.localName = local;
            p.priceCentavos = price; p.isTingi = tingi; p.unitLabel = unit;
            p.depositCentavos = deposit; p.unlockNight = unlock;
            Save(p);
        }

        // ---------------------------------------------------------------- denominations

        private static void MakeDenominations()
        {
            AddDenom("Coin1", "₱1 coin", 100, DenominationKind.Coin, true);
            AddDenom("Coin5", "₱5 coin", 500, DenominationKind.Coin, true);
            AddDenom("Coin10", "₱10 coin", 1000, DenominationKind.Coin, true);
            AddDenom("Coin20", "₱20 coin", 2000, DenominationKind.Coin, true);
            AddDenom("Bill20", "₱20 bill", 2000, DenominationKind.Bill, true);
            AddDenom("Bill50", "₱50 bill", 5000, DenominationKind.Bill, true);
            AddDenom("Bill100", "₱100 bill", 10000, DenominationKind.Bill, true);
            AddDenom("Bill200", "₱200 bill", 20000, DenominationKind.Bill, true);
            AddDenom("Bill500", "₱500 bill", 50000, DenominationKind.Bill, true);
            AddDenom("Bill1000", "₱1000 bill", 100000, DenominationKind.Bill, true);
            // Anomaly money: only monsters pay with these (is_legal = false).
            AddDenom("OldCentavo", "Old centavo coin", 100, DenominationKind.Coin, false);
            AddDenom("LeafBill", "Dried leaf 'bill'", 2000, DenominationKind.Bill, false);
            AddDenom("WetCoin", "Warm wet coin", 500, DenominationKind.Coin, false);
        }

        private static void AddDenom(string key, string label, int value, DenominationKind kind, bool legal)
        {
            DenominationSO d = GetOrCreate<DenominationSO>(Root + "/Denominations", "Denom_" + key, out bool created);
            if (!created) return;
            d.label = label; d.valueCentavos = value; d.kind = kind; d.isLegal = legal;
            Save(d);
        }

        // ---------------------------------------------------------------- tells

        private static void MakeTells()
        {
            // key, type, description, subtlety, tool that confirms it
            AddTell("EyeReflection", TellType.Visual, "Your reflection is upside-down in its eyes.", 4, DetectTool.Flashlight);
            AddTell("TikTik", TellType.Audio, "A 'tik-tik' sound grows louder as it gets farther away.", 3, DetectTool.None);
            AddTell("WaistSeam", TellType.Visual, "A visible seam or cloth tied at the waist.", 2, DetectTool.None);
            AddTell("SaltFlinch", TellType.Behavior, "Flinches when salt is on the counter.", 3, DetectTool.Salt);
            AddTell("HoofShadow", TellType.Visual, "Its shadow on the wall has hooves.", 3, DetectTool.Shadow);
            AddTell("HoofSteps", TellType.Audio, "Hoof steps on the concrete, no shoe sound.", 2, DetectTool.None);
            AddTell("LoopingDirections", TellType.Dialogue, "Gives confusing, looping directions.", 3, DetectTool.None);
            AddTell("CigarSmoke", TellType.Smell, "Heavy cigar smoke smell.", 2, DetectTool.None);
            AddTell("GlowingEyes", TellType.Visual, "Eyes glow in the flashlight beam.", 3, DetectTool.Flashlight);
            AddTell("BabyCry", TellType.Audio, "Its voice turns into a baby's cry.", 2, DetectTool.None);
            if (tells["BabyCry"].audioClip == null)
            {
                tells["BabyCry"].audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/babycry.mp3");
                Save(tells["BabyCry"]);
            }
            AddTell("NoShadow", TellType.Visual, "Casts no shadow under the bulb.", 3, DetectTool.Shadow);
            AddTell("OldCentavo", TellType.Payment, "Pays with an old centavo coin.", 3, DetectTool.MoneyCheck);
            AddTell("KnowsName", TellType.Dialogue, "Knows your name.", 2, DetectTool.None);
            AddTell("NoReflection", TellType.Visual, "No reflection in the store mirror.", 2, DetectTool.Mirror);
            AddTell("NoFootsteps", TellType.Audio, "Makes no footsteps.", 3, DetectTool.None);
            AddTell("WalksBackward", TellType.Behavior, "Walks in backward.", 1, DetectTool.None);
            AddTell("DogShadow", TellType.Visual, "Its head shadow looks like a dog's.", 4, DetectTool.Shadow);
            AddTell("AsksHair", TellType.Order, "Orders candles and needles, asks for your hair.", 2, DetectTool.None);
            AddTell("GarlicRecoil", TellType.Behavior, "Recoils from garlic on the counter.", 3, DetectTool.Garlic);
            // Red herrings: odd but harmless, no tool confirms them.
            AddTell("BloodshotEyes", TellType.Visual, "Bloodshot eyes (just a tired tambay).", 2, DetectTool.None);
            AddTell("KidOutLate", TellType.Behavior, "A kid out late on an errand.", 2, DetectTool.None);
        }

        private static void AddTell(string key, TellType type, string desc, int subtlety, DetectTool tool)
        {
            TellSO t = GetOrCreate<TellSO>(Root + "/Tells", "Tell_" + key, out bool created);
            if (created)
            {
                t.tellType = type; t.description = desc; t.subtlety = subtlety; t.detectTool = tool;
                Save(t);
            }
            tells[key] = t;
        }

        // ---------------------------------------------------------------- creatures

        private static void MakeCreatures()
        {
            // The first tell listed is the primary one.
            AddCreature("Aswang", "Visayas", 4, CounterTool.None, "EyeReflection", "TikTik");
            AddCreature("Manananggal", "Visayas", 4, CounterTool.Salt, "WaistSeam", "SaltFlinch");
            AddCreature("Tikbalang", "Luzon", 3, CounterTool.InsideOutShirt, "HoofShadow", "HoofSteps", "LoopingDirections");
            AddCreature("Kapre", "Nationwide", 3, CounterTool.None, "CigarSmoke", "GlowingEyes");
            AddCreature("Tiyanak", "Luzon", 3, CounterTool.None, "BabyCry", "NoShadow");
            AddCreature("Duwende", "Nationwide", 2, CounterTool.None, "OldCentavo", "KnowsName");
            AddCreature("WhiteLady", "Nationwide", 3, CounterTool.None, "NoReflection", "NoFootsteps");
            AddCreature("Sigbin", "Visayas", 4, CounterTool.None, "WalksBackward", "DogShadow");
            AddCreature("Mangkukulam", "Nationwide", 3, CounterTool.Garlic, "AsksHair", "GarlicRecoil");
        }

        private static void AddCreature(string key, string region, int threat, CounterTool counter, params string[] tellKeys)
        {
            CreatureSO c = GetOrCreate<CreatureSO>(Root + "/Creatures", "Creature_" + key, out bool created);
            if (created)
            {
                c.creatureName = key; c.regionOrigin = region;
                c.threatLevel = threat; c.counterTool = counter;
                ApplyCreatureText(c, key);
                for (int i = 0; i < tellKeys.Length; i++)
                    c.tells.Add(new CreatureTell { tell = tells[tellKeys[i]], isPrimary = i == 0 });
                Save(c);
            }
            creatures[key] = c;
        }

        // ---------------------------------------------------------------- creature lore

        // Short folklore summaries for the bestiary. First draft written from general knowledge:
        // check each one against sources (e.g. Maximo Ramos, "Creatures of Philippine Lower Mythology")
        // and note that folklore differs from province to province. The game's detection tells are
        // inventions for gameplay and are listed separately in the bestiary.
        private static readonly Dictionary<string, (string name, string lore)> CreatureText =
            new Dictionary<string, (string, string)>
        {
            ["Aswang"] = ("Aswang",
                "A shapeshifting creature from Visayan folklore, strongest in stories from Capiz and Antique. By day it passes as an ordinary neighbor; by night it hunts. Tales describe a long tongue and a dread of garlic, salt and holy objects."),
            ["Manananggal"] = ("Manananggal",
                "A Visayan creature, usually a woman, whose upper body detaches at night and flies on bat-like wings to prey on the unwary. Stories say salt or garlic rubbed on the abandoned lower half keeps it from rejoining before dawn."),
            ["Tikbalang"] = ("Tikbalang",
                "A tall, long-limbed creature with the head of a horse, from Tagalog folklore. It misleads travelers on forest and mountain paths so they walk in circles. A well-known remedy is to wear your shirt inside out."),
            ["Kapre"] = ("Kapre",
                "A tall, dark, hairy giant who sits in old trees such as balete, acacia and mango, smoking an enormous cigar. Travelers say the smell of tobacco smoke warns of one nearby."),
            ["Tiyanak"] = ("Tiyanak",
                "A creature that mimics a crying baby in the forest or on lonely roads, said to come from the spirit of an infant who died unbaptized. Anyone who picks up the \"baby\" meets its true form."),
            ["Duwende"] = ("Duwende",
                "A small spirit, often pictured as a dwarf, that lives in anthills, old trees and the corners of houses. It can bring luck or mischief depending on how it is treated. People say \"tabi-tabi po\" to ask permission when passing its home."),
            ["WhiteLady"] = ("White Lady",
                "The ghost of a woman in white, a staple of urban legends across the country, often tied to a lonely road and a tragic death. She appears to drivers and late-night walkers, and is said to leave no trace behind."),
            ["Sigbin"] = ("Sigbin",
                "A creature from Visayan folklore described as a hornless goat or a dog-like animal with long ears. It is said to walk backward with its head low and to come out at night, often linked to a family that keeps it as a charm."),
            ["Mangkukulam"] = ("Mangkukulam",
                "A practitioner of black magic in Tagalog tradition who curses people from a distance, using things like a person's hair or nail clippings, pins and a doll. Stories tell of old women whose grudges bring sudden illness."),
        };

        private static void ApplyCreatureText(CreatureSO creature, string key)
        {
            if (!CreatureText.TryGetValue(key, out var text)) return;
            creature.creatureName = text.name;
            creature.loreSummary = text.lore;
        }

        /// <summary>
        /// Menu: Tindahan > Fill Creature Lore.
        /// Writes the draft lore and display names into existing creature assets, but only where the lore
        /// is still the "TODO" placeholder, so lore you have edited yourself is kept.
        /// </summary>
        [MenuItem("Tindahan/Fill Creature Lore")]
        public static void FillCreatureLore()
        {
            int filled = 0;
            foreach (string id in AssetDatabase.FindAssets("t:CreatureSO", new[] { Root + "/Creatures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(id);
                var creature = AssetDatabase.LoadAssetAtPath<CreatureSO>(path);
                string key = Path.GetFileNameWithoutExtension(path).Replace("Creature_", "");
                if (creature == null || !creature.loreSummary.StartsWith("TODO")) continue;

                ApplyCreatureText(creature, key);
                EditorUtility.SetDirty(creature);
                filled++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Creature lore filled for " + filled + " creature(s).");
        }

        // ---------------------------------------------------------------- archetypes + templates

        private static void MakeArchetypes()
        {
            AddArchetype("AlingNena", "Aling Nena", AgeGroup.Adult, true);
            AddArchetype("Tambay", "Tambay", AgeGroup.Adult, false);
            AddArchetype("TricycleDriver", "Tricycle driver", AgeGroup.Adult, false);
            AddArchetype("Student", "Student", AgeGroup.Teen, false);
            AddArchetype("KidErrand", "Kid on an errand", AgeGroup.Child, false);
            AddArchetype("Lola", "Lola", AgeGroup.Elder, false);
            AddArchetype("CallCenter", "Call-center worker", AgeGroup.Adult, false);
        }

        private static void AddArchetype(string key, string name, AgeGroup age, bool suki)
        {
            ArchetypeSO a = GetOrCreate<ArchetypeSO>(Root + "/Archetypes", "Archetype_" + key, out bool created);
            if (created) { a.archetypeName = name; a.ageGroup = age; a.isSuki = suki; Save(a); }
            archetypes[key] = a;
        }

        private static void MakeTemplates()
        {
            // Humans: one per archetype. Two carry a red herring.
            AddTemplate("Human_AlingNena", "AlingNena", null, "Aling Nena", 40, null);
            AddTemplate("Human_Tambay", "Tambay", null, "Tambay", 30, "BloodshotEyes");
            AddTemplate("Human_TricycleDriver", "TricycleDriver", null, "Tricycle driver", 30, null);
            AddTemplate("Human_Student", "Student", null, "Student", 35, null);
            AddTemplate("Human_KidErrand", "KidErrand", null, "Kid on an errand", 35, "KidOutLate");
            AddTemplate("Human_Lola", "Lola", null, "Lola", 45, null);
            AddTemplate("Human_CallCenter", "CallCenter", null, "Call-center worker", 30, null);
            AddTemplate("Human_ScaredKid", "KidErrand", null, "Kid on an errand", 10, null, scared: true);

            // Monsters: a creature in the costume of a human archetype.
            AddTemplate("Aswang", "AlingNena", "Aswang", "Polite neighbor", 35, null);
            AddTemplate("Manananggal", "CallCenter", "Manananggal", "Woman in a long coat", 35, null);
            AddTemplate("Tikbalang", "TricycleDriver", "Tikbalang", "Very tall man", 30, null);
            AddTemplate("Kapre", "Tambay", "Kapre", "Huge man in the dark", 30, null);
            AddTemplate("Tiyanak", "KidErrand", "Tiyanak", "Lost child", 30, null);
            AddTemplate("Duwende", "Student", "Duwende", "Small customer", 30, null);
            AddTemplate("WhiteLady", "CallCenter", "WhiteLady", "Pale woman in white", 30, null);
            AddTemplate("Sigbin", "Tambay", "Sigbin", "Hunched figure", 30, null);
            AddTemplate("Mangkukulam", "Lola", "Mangkukulam", "Old woman", 35, null);
        }

        private static void AddTemplate(string key, string archetype, string creature, string display, int patience, string redHerring, bool scared = false)
        {
            CustomerTemplateSO t = GetOrCreate<CustomerTemplateSO>(Root + "/CustomerTemplates", "Customer_" + key, out bool created);
            if (!created) return;
            t.archetype = archetypes[archetype];
            t.creature = creature == null ? null : creatures[creature];
            t.displayName = display; t.patienceSec = patience;
            t.redHerringTell = redHerring == null ? null : tells[redHerring];
            t.runsAwayScared = scared;
            Save(t);
        }

        // ---------------------------------------------------------------- nights + endings

        private static void MakeNights()
        {
            // no, customers, anomaly ratio, max items, math, brownout, hints, idRequired, rule tell, rule fil, rule en
            AddNight(1, 4, 0.40f, 2, MathMode.Add, false, 3, false, "NoReflection",
                "Tingnan ang salamin. Huwag pagbilhan ang walang repleksyon.",
                "Check the mirror. Never sell to someone with no reflection.");
            AddNight(2, 6, 0.45f, 3, MathMode.Multiply, false, 3, false, "NoShadow",
                "Huwag pagbilhan ang walang anino. Suriin din ang pera.",
                "Never sell to someone with no shadow. Check the money too.");
            AddNight(3, 8, 0.50f, 4, MathMode.Tingi, false, 2, false, "SaltFlinch",
                "May asin at bawang sa ilalim ng counter. Subukan sila.",
                "Salt and garlic are under the counter. Try them.");
            AddNight(4, 10, 0.55f, 4, MathMode.Mixed, true, 2, true, "HoofShadow",
                "Kilalanin ang bisita. Ang maling panlaban ay hindi aalis.",
                "Name your visitor. The wrong counter will not make it leave.");
            AddNight(5, 12, 0.55f, 5, MathMode.Mixed, true, 2, true, null,
                "Huwag magtiwala sa kahit sino.",
                "Trust no one.");
        }

        private static void AddNight(int no, int count, float ratio, int maxItems, MathMode math,
            bool brownout, int hints, bool idRequired, string ruleTell, string fil, string en)
        {
            NightSO n = GetOrCreate<NightSO>(Root + "/Nights", "Night_" + no, out bool created);
            if (!created) return;
            n.nightNo = no; n.customerCount = count; n.anomalyRatio = ratio;
            n.maxItemsPerOrder = maxItems; n.mathMode = math; n.hasBrownout = brownout;
            n.hintsAllowed = hints; n.idRequired = idRequired;
            n.endHour = 29f;   // closing time is 5 AM
            n.rules.Add(new NightRule
            {
                taughtTell = ruleTell == null ? null : tells[ruleTell],
                textFil = fil, textEn = en
            });
            Save(n);
        }

        private static void MakeEndings()
        {
            AddEnding("Good", "You survived with most of your lives and good math.", 2, 80f);
            AddEnding("Bad", "You survived, but barely.", 1, 0f);
            AddEnding("Secret", "A perfect run: no lives lost, every creature named.", 3, 95f);
        }

        private static void AddEnding(string key, string cond, int lives, float accuracy)
        {
            EndingSO e = GetOrCreate<EndingSO>(Root + "/Endings", "Ending_" + key, out bool created);
            if (!created) return;
            e.endingName = key; e.conditionDesc = cond; e.minLives = lives; e.minAccuracy = accuracy;
            Save(e);
        }

        // ---------------------------------------------------------------- supplies (the shop before a night)

        private static void MakeSupplies()
        {
            // key, tool, Filipino, English, price (centavos), uses per purchase, free minimum, new run starts with
            AddSupply("Battery", DetectTool.Flashlight, "Baterya", "Battery", 1500, 2, 2, 2);
            AddSupply("Garlic", DetectTool.Garlic, "Bawang", "Garlic", 500, 1, 1, 2);
            AddSupply("Salt", DetectTool.Salt, "Asin", "Salt", 1000, 2, 1, 2);
        }

        private static void AddSupply(string key, DetectTool tool, string fil, string en,
            int price, int uses, int minimum, int starting)
        {
            SupplySO s = GetOrCreate<SupplySO>(Root + "/Supplies", "Supply_" + key, out bool created);
            if (!created) return;
            s.tool = tool; s.nameFil = fil; s.nameEn = en; s.priceCentavos = price;
            s.usesPerPurchase = uses; s.freeMinimumUses = minimum; s.startingUses = starting;
            // The flashlight is used the most, so busy nights give more free flashes: one per two customers.
            s.freeShareOfCustomers = tool == DetectTool.Flashlight ? 0.5f : 0f;
            Save(s);
        }

        // ---------------------------------------------------------------- database

        private static void BuildDatabase()
        {
            string path = Root + "/ContentDatabase.asset";
            ContentDatabase db = AssetDatabase.LoadAssetAtPath<ContentDatabase>(path);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ContentDatabase>();
                AssetDatabase.CreateAsset(db, path);
            }
            Fill(db.categories); Fill(db.products); Fill(db.denominations); Fill(db.nights);
            Fill(db.endings); Fill(db.tells); Fill(db.creatures); Fill(db.archetypes);
            Fill(db.customerTemplates); Fill(db.dialogueLines); Fill(db.supplies);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }

        private static void Fill<T>(List<T> list) where T : ContentSO
        {
            list.Clear();
            foreach (string id in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Root }))
                list.Add(AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(id)));
        }
    }
}
