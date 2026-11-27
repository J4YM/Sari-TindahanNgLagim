using System.Collections.Generic;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Register;

namespace Tindahan.Save
{
    /// <summary>Everything one finished visit writes to the database.</summary>
    public class VisitRows
    {
        public CustomerVisitRow Visit;
        public SaleRow Sale;                       // null when there was no sale
        public List<SaleItemRow> Items = new List<SaleItemRow>();
        public List<ChangePieceRow> Pieces = new List<ChangePieceRow>();
        public List<SkillAttempt> Skills = new List<SkillAttempt>();
    }

    /// <summary>Turns the in-memory objects of a finished visit into database rows.</summary>
    public static class SaveMapper
    {
        public static VisitRows Map(VisitRecord record, int resultId)
        {
            var rows = new VisitRows
            {
                Visit = new CustomerVisitRow
                {
                    result_id = resultId,
                    template_guid = record.Template.Guid,
                    arrived_at_sec = (int)record.ArrivedAtSec,
                    decision = DecisionText(record.Decision),
                    was_anomaly = record.WasAnomaly,
                    tools_used = record.ToolsUsed ?? "",
                    hints_used = record.HintsUsed,
                    identified_creature_guid = record.IdentifiedCreature != null ? record.IdentifiedCreature.Guid : null,
                    id_correct = record.IdCorrect
                }
            };

            if (record.Sale != null) MapSale(record.Sale, rows);

            // Folklore skill: every time the player named a creature.
            if (record.IdentifiedCreature != null)
                rows.Skills.Add(new SkillAttempt(SkillNames.FolkloreId, record.IdCorrect == true, 0));

            return rows;
        }

        private static void MapSale(SaleResult sale, VisitRows rows)
        {
            rows.Sale = new SaleRow
            {
                total_due_centavos = sale.TotalDue,
                tendered_centavos = sale.Tendered.TotalCentavos,
                change_expected_centavos = sale.ChangeExpected,
                change_given_centavos = sale.ChangeGiven,
                is_correct = sale.IsCorrect,
                seconds_taken = sale.SecondsTaken
            };

            // Prices are copied now (rule 6), so changing a ProductSO later never rewrites old results.
            bool anyMultiple = false, anyTingi = false;
            foreach (OrderLine line in sale.Order.Lines)
            {
                rows.Items.Add(new SaleItemRow
                {
                    product_guid = line.Product.Guid,
                    qty = line.Qty,
                    unit_price_centavos = line.UnitPrice,
                    line_total_centavos = line.LineTotal
                });
                if (line.Qty > 1) anyMultiple = true;
                if (line.Product.isTingi) anyTingi = true;
            }

            AddPieces(sale.Tendered, "tendered", rows);
            AddPieces(sale.Given, "given", rows);

            // Rule 7: each step of the sale is one practice attempt for a skill.
            rows.Skills.Add(new SkillAttempt(anyMultiple ? SkillNames.Multiplication : SkillNames.Addition,
                                             sale.TotalCorrect, sale.SecondsTaken));
            if (anyTingi)
                rows.Skills.Add(new SkillAttempt(SkillNames.Tingi, sale.TotalCorrect, sale.SecondsTaken));
            rows.Skills.Add(new SkillAttempt(SkillNames.SubtractionChange, sale.ChangeCorrect, sale.SecondsTaken));
        }

        private static void AddPieces(MoneyTray tray, string direction, VisitRows rows)
        {
            foreach (KeyValuePair<DenominationSO, int> pair in tray.Counts)
                rows.Pieces.Add(new ChangePieceRow
                {
                    denomination_guid = pair.Key.Guid,
                    direction = direction,
                    count = pair.Value
                });
        }

        private static string DecisionText(Decision decision)
        {
            switch (decision)
            {
                case Decision.Served: return "served";
                case Decision.Refused: return "refused";
                case Decision.Fled: return "fled";
                default: return "timed_out";
            }
        }
    }
}
