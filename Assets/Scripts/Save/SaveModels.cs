using SQLite;

// One class per save table, from domain C of the ERD plan. Property names match the ERD columns
// so the real tables can be shown in the project defense. Money is int centavos.
// References to static content (products, creatures, nights...) are the ScriptableObject GUIDs.
namespace Tindahan.Save
{
    [Table("player")]
    public class PlayerRow
    {
        [PrimaryKey, AutoIncrement] public int player_id { get; set; }
        public string display_name { get; set; }
        public string created_at { get; set; }     // ISO 8601, UTC
        public string platform { get; set; }       // pc | android | ios
        public string language { get; set; }       // fil | en
        public string settings_json { get; set; }
    }

    [Table("run")]
    public class RunRow
    {
        [PrimaryKey, AutoIncrement] public int run_id { get; set; }
        public int player_id { get; set; }
        public string ending_guid { get; set; }    // null until the run ends
        public string started_at { get; set; }
        public int current_night { get; set; }
        public int cash_centavos { get; set; }
        public int lives { get; set; }
        public int reputation { get; set; }
        public string status { get; set; }         // active | won | lost | abandoned
        public string mode { get; set; }           // story | endless (empty on old saves = story)
    }

    [Table("inventory")]
    public class InventoryRow
    {
        [PrimaryKey, AutoIncrement] public int row_id { get; set; }
        // (run_id, product_guid) is unique, like a composite primary key.
        [Indexed(Name = "ux_inventory", Order = 1, Unique = true)] public int run_id { get; set; }
        [Indexed(Name = "ux_inventory", Order = 2, Unique = true)] public string product_guid { get; set; }
        public int qty_on_hand { get; set; }
    }

    [Table("night_result")]
    public class NightResultRow
    {
        [PrimaryKey, AutoIncrement] public int result_id { get; set; }
        public int run_id { get; set; }
        public string night_guid { get; set; }
        public int earnings_centavos { get; set; }
        public double accuracy_pct { get; set; }
        public int anomalies_caught { get; set; }
        public int anomalies_served { get; set; }
        public int humans_refused { get; set; }
        public bool completed { get; set; }
    }

    [Table("customer_visit")]
    public class CustomerVisitRow
    {
        [PrimaryKey, AutoIncrement] public int visit_id { get; set; }
        public int result_id { get; set; }
        public string template_guid { get; set; }
        public int arrived_at_sec { get; set; }
        public string decision { get; set; }       // served | refused | timed_out
        public bool was_anomaly { get; set; }
        public string tools_used { get; set; }
        public int hints_used { get; set; }
        public string identified_creature_guid { get; set; }
        public bool? id_correct { get; set; }      // null = the player did not guess
    }

    [Table("sale")]
    public class SaleRow
    {
        [PrimaryKey, AutoIncrement] public int sale_id { get; set; }
        [Unique] public int visit_id { get; set; } // one sale per visit at most
        public int total_due_centavos { get; set; }
        public int tendered_centavos { get; set; }
        public int change_expected_centavos { get; set; }
        public int change_given_centavos { get; set; }
        public bool is_correct { get; set; }
        public double seconds_taken { get; set; }
    }

    [Table("sale_item")]
    public class SaleItemRow
    {
        [PrimaryKey, AutoIncrement] public int row_id { get; set; }
        [Indexed(Name = "ux_sale_item", Order = 1, Unique = true)] public int sale_id { get; set; }
        [Indexed(Name = "ux_sale_item", Order = 2, Unique = true)] public string product_guid { get; set; }
        public int qty { get; set; }
        public int unit_price_centavos { get; set; }   // copied at sale time (rule 6)
        public int line_total_centavos { get; set; }   // qty x unit price (rule 1)
    }

    [Table("change_piece")]
    public class ChangePieceRow
    {
        [PrimaryKey, AutoIncrement] public int row_id { get; set; }
        [Indexed(Name = "ux_change_piece", Order = 1, Unique = true)] public int sale_id { get; set; }
        [Indexed(Name = "ux_change_piece", Order = 2, Unique = true)] public string denomination_guid { get; set; }
        [Indexed(Name = "ux_change_piece", Order = 3, Unique = true)] public string direction { get; set; } // tendered | given
        public int count { get; set; }
    }

    [Table("bestiary_unlock")]
    public class BestiaryUnlockRow
    {
        [PrimaryKey, AutoIncrement] public int row_id { get; set; }
        [Indexed(Name = "ux_bestiary", Order = 1, Unique = true)] public int player_id { get; set; }
        [Indexed(Name = "ux_bestiary", Order = 2, Unique = true)] public string creature_guid { get; set; }
        public string unlocked_at { get; set; }
        public int times_caught { get; set; }
    }

    [Table("math_skill_stat")]
    public class MathSkillStatRow
    {
        [PrimaryKey, AutoIncrement] public int row_id { get; set; }
        [Indexed(Name = "ux_skill", Order = 1, Unique = true)] public int player_id { get; set; }
        [Indexed(Name = "ux_skill", Order = 2, Unique = true)] public string skill { get; set; }
        public int attempts { get; set; }
        public int correct { get; set; }
        public double avg_seconds { get; set; }
    }

    /// <summary>The skill names stored in math_skill_stat.skill.</summary>
    public static class SkillNames
    {
        public const string Addition = "addition";
        public const string Multiplication = "multiplication";
        public const string SubtractionChange = "subtraction_change";
        public const string Tingi = "tingi";
        public const string FolkloreId = "folklore_id";
    }

    /// <summary>One practice attempt for a skill, to be added to math_skill_stat (rule 7).</summary>
    public struct SkillAttempt
    {
        public string Skill;
        public bool Correct;
        public double Seconds;

        public SkillAttempt(string skill, bool correct, double seconds)
        {
            Skill = skill; Correct = correct; Seconds = seconds;
        }
    }
}
