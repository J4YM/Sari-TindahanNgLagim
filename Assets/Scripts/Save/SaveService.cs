using System;
using System.Collections.Generic;
using System.IO;
using SQLite;
using UnityEngine;

namespace Tindahan.Save
{
    /// <summary>
    /// Reads and writes the save database (SQLite via sqlite-net) at Application.persistentDataPath/save.db.
    /// Plain C#, no scene needed, so it can be unit tested with a temp file or ":memory:".
    /// Every method that writes several rows does it in ONE transaction: all rows are saved or none.
    /// </summary>
    public class SaveService : IDisposable
    {
        public const int StartingLives = 3;
        public const int StartingReputation = 5;

        /// <summary>Works on Windows and Android (and iOS).</summary>
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "save.db");

        private readonly SQLiteConnection db;

        public SaveService(string path)
        {
            db = new SQLiteConnection(path);
            // Creates the tables if they do not exist yet. Safe to run every launch.
            db.CreateTable<PlayerRow>();
            db.CreateTable<RunRow>();
            db.CreateTable<InventoryRow>();
            db.CreateTable<NightResultRow>();
            db.CreateTable<CustomerVisitRow>();
            db.CreateTable<SaleRow>();
            db.CreateTable<SaleItemRow>();
            db.CreateTable<ChangePieceRow>();
            db.CreateTable<BestiaryUnlockRow>();
            db.CreateTable<MathSkillStatRow>();
        }

        public void Dispose() => db.Dispose();

        // ---------------------------------------------------------------- player and run

        /// <summary>The device's one profile. Created the first time the game runs.</summary>
        public PlayerRow GetOrCreatePlayer(string platform, string language)
        {
            PlayerRow player = db.Table<PlayerRow>().FirstOrDefault();
            if (player != null) return player;

            player = new PlayerRow
            {
                display_name = "Player",
                created_at = DateTime.UtcNow.ToString("o"),
                platform = platform,
                language = language,
                settings_json = "{}"
            };
            db.Insert(player);   // fills in player.player_id
            return player;
        }

        /// <summary>Starts a new playthrough (a save slot) on Night 1.</summary>
        public RunRow StartRun(int playerId, string mode = "story")
        {
            var run = new RunRow
            {
                player_id = playerId,
                started_at = DateTime.UtcNow.ToString("o"),
                current_night = 1,
                cash_centavos = 0,
                lives = StartingLives,
                reputation = StartingReputation,
                status = "active",
                mode = mode
            };
            db.Insert(run);
            return run;
        }

        /// <summary>The newest run that is still being played, or null if there is none.</summary>
        public RunRow LoadLatestRun(int playerId)
        {
            return db.Table<RunRow>()
                     .Where(r => r.player_id == playerId && r.status == "active")
                     .OrderByDescending(r => r.run_id)
                     .FirstOrDefault();
        }

        public void UpdateRun(RunRow run) => db.Update(run);

        // ---------------------------------------------------------------- nights

        /// <summary>Opens the score row for a night. EndNight fills in the totals.</summary>
        public NightResultRow StartNight(int runId, string nightGuid)
        {
            var result = new NightResultRow { run_id = runId, night_guid = nightGuid };
            db.Insert(result);
            return result;
        }

        /// <summary>
        /// Closes the night: writes its totals, the run's cash, lives and reputation, and the supplies
        /// left (supply GUID and uses), all together.
        /// </summary>
        public void EndNight(NightResultRow result, RunRow run, IReadOnlyDictionary<string, int> usesByGuid = null)
        {
            db.RunInTransaction(() =>
            {
                db.Update(result);
                db.Update(run);
                SetStocks(run.run_id, usesByGuid);
            });
        }

        /// <summary>A purchase in the shop: the new cash and the new supplies are saved together or not at all.</summary>
        public void SavePurchase(RunRow run, IReadOnlyDictionary<string, int> usesByGuid)
        {
            db.RunInTransaction(() =>
            {
                db.Update(run);
                SetStocks(run.run_id, usesByGuid);
            });
        }

        private void SetStocks(int runId, IReadOnlyDictionary<string, int> usesByGuid)
        {
            if (usesByGuid == null) return;
            foreach (var pair in usesByGuid) SetStock(runId, pair.Key, pair.Value);
        }

        // ---------------------------------------------------------------- visits and sales

        /// <summary>
        /// Saves one finished customer visit. In ONE transaction it writes the visit, the sale (if the
        /// player served a human), its items and coins, and updates the math skill stats (rule 7).
        /// sale, items, pieces and skills may be null for visits with no sale (refused, timed out).
        /// </summary>
        public void SaveVisit(CustomerVisitRow visit, SaleRow sale, IList<SaleItemRow> items,
                              IList<ChangePieceRow> pieces, IList<SkillAttempt> skills)
        {
            int playerId = PlayerIdForResult(visit.result_id);

            db.RunInTransaction(() =>
            {
                db.Insert(visit);                       // fills in visit.visit_id

                if (sale != null)
                {
                    sale.visit_id = visit.visit_id;
                    db.Insert(sale);                    // fills in sale.sale_id

                    if (items != null)
                        foreach (SaleItemRow item in items) { item.sale_id = sale.sale_id; db.Insert(item); }
                    if (pieces != null)
                        foreach (ChangePieceRow piece in pieces) { piece.sale_id = sale.sale_id; db.Insert(piece); }
                }

                if (skills != null)
                    foreach (SkillAttempt attempt in skills) AddSkillAttempt(playerId, attempt);
            });
        }

        private int PlayerIdForResult(int resultId)
        {
            NightResultRow result = db.Find<NightResultRow>(resultId);
            return db.Find<RunRow>(result.run_id).player_id;
        }

        // ---------------------------------------------------------------- math skills

        /// <summary>Adds one attempt to a skill: attempts + 1, correct + 1 if right, average time recalculated.</summary>
        public void UpdateMathStats(int playerId, SkillAttempt attempt) =>
            db.RunInTransaction(() => AddSkillAttempt(playerId, attempt));

        // Call only inside a transaction (or on its own for a single row).
        private void AddSkillAttempt(int playerId, SkillAttempt attempt)
        {
            MathSkillStatRow stat = db.Table<MathSkillStatRow>()
                .Where(s => s.player_id == playerId && s.skill == attempt.Skill)
                .FirstOrDefault();

            if (stat == null)
            {
                db.Insert(new MathSkillStatRow
                {
                    player_id = playerId,
                    skill = attempt.Skill,
                    attempts = 1,
                    correct = attempt.Correct ? 1 : 0,
                    avg_seconds = attempt.Seconds
                });
                return;
            }

            // Running average: (old average x old attempts + new time) / new attempts.
            stat.avg_seconds = (stat.avg_seconds * stat.attempts + attempt.Seconds) / (stat.attempts + 1);
            stat.attempts += 1;
            if (attempt.Correct) stat.correct += 1;
            db.Update(stat);
        }

        public MathSkillStatRow GetMathStat(int playerId, string skill) =>
            db.Table<MathSkillStatRow>().Where(s => s.player_id == playerId && s.skill == skill).FirstOrDefault();

        // ---------------------------------------------------------------- bestiary

        /// <summary>
        /// Unlocks a creature's journal entry the first time, and counts every later catch.
        /// Returns true if this was the first time.
        /// </summary>
        public bool UnlockBestiary(int playerId, string creatureGuid)
        {
            BestiaryUnlockRow row = db.Table<BestiaryUnlockRow>()
                .Where(b => b.player_id == playerId && b.creature_guid == creatureGuid)
                .FirstOrDefault();

            if (row == null)
            {
                db.Insert(new BestiaryUnlockRow
                {
                    player_id = playerId,
                    creature_guid = creatureGuid,
                    unlocked_at = DateTime.UtcNow.ToString("o"),
                    times_caught = 1
                });
                return true;
            }

            row.times_caught += 1;
            db.Update(row);
            return false;
        }

        public bool IsUnlocked(int playerId, string creatureGuid) =>
            db.Table<BestiaryUnlockRow>().Count(b => b.player_id == playerId && b.creature_guid == creatureGuid) > 0;

        // ---------------------------------------------------------------- inventory

        /// <summary>Sets how many of a product the run has in stock (restocked between nights).</summary>
        public void SetStock(int runId, string productGuid, int qty)
        {
            InventoryRow row = db.Table<InventoryRow>()
                .Where(i => i.run_id == runId && i.product_guid == productGuid)
                .FirstOrDefault();

            if (row == null)
                db.Insert(new InventoryRow { run_id = runId, product_guid = productGuid, qty_on_hand = qty });
            else
            {
                row.qty_on_hand = qty;
                db.Update(row);
            }
        }

        public int GetStock(int runId, string productGuid)
        {
            InventoryRow row = db.Table<InventoryRow>()
                .Where(i => i.run_id == runId && i.product_guid == productGuid)
                .FirstOrDefault();
            return row == null ? 0 : row.qty_on_hand;
        }

        // ---------------------------------------------------------------- runs, player settings, bestiary (menu and game manager)

        public void UpdatePlayer(PlayerRow player) => db.Update(player);

        /// <summary>
        /// Starting a New Game closes any run still in progress. Their status becomes "abandoned"
        /// (the ERD lists active, won, lost; abandoned is added so old runs are not mistaken for Continue targets).
        /// </summary>
        public void AbandonActiveRuns(int playerId)
        {
            foreach (RunRow run in db.Table<RunRow>().Where(r => r.player_id == playerId && r.status == "active").ToList())
            {
                run.status = "abandoned";
                db.Update(run);
            }
        }

        /// <summary>True once any run has been won. This unlocks the teaser for Endless Mode.</summary>
        public bool HasFinishedStory(int playerId) =>
            db.Table<RunRow>().Count(r => r.player_id == playerId && r.status == "won") > 0;

        public List<NightResultRow> GetNightResults(int runId) =>
            db.Table<NightResultRow>().Where(n => n.run_id == runId).OrderBy(n => n.result_id).ToList();

        /// <summary>Average accuracy of the nights the player finished in this run (100 if none yet).</summary>
        public double GetRunAccuracy(int runId)
        {
            double sum = 0;
            int count = 0;
            foreach (NightResultRow night in GetNightResults(runId))
            {
                if (!night.completed) continue;
                sum += night.accuracy_pct;
                count++;
            }
            return count == 0 ? 100.0 : sum / count;
        }

        public List<BestiaryUnlockRow> GetBestiaryUnlocks(int playerId) =>
            db.Table<BestiaryUnlockRow>().Where(b => b.player_id == playerId).ToList();

        public List<string> GetUnlockedCreatureGuids(int playerId)
        {
            var guids = new List<string>();
            foreach (BestiaryUnlockRow row in db.Table<BestiaryUnlockRow>().Where(b => b.player_id == playerId).ToList())
                guids.Add(row.creature_guid);
            return guids;
        }

        /// <summary>Counts another catch of a creature that is already in the bestiary. Does nothing for a locked one.</summary>
        public void CountCatch(int playerId, string creatureGuid)
        {
            BestiaryUnlockRow row = db.Table<BestiaryUnlockRow>()
                .Where(b => b.player_id == playerId && b.creature_guid == creatureGuid)
                .FirstOrDefault();
            if (row == null) return;
            row.times_caught += 1;
            db.Update(row);
        }

        // ---------------------------------------------------------------- reading back (results screen, tests)

        public List<CustomerVisitRow> GetVisits(int resultId) =>
            db.Table<CustomerVisitRow>().Where(v => v.result_id == resultId).OrderBy(v => v.visit_id).ToList();

        public SaleRow GetSale(int visitId) =>
            db.Table<SaleRow>().Where(s => s.visit_id == visitId).FirstOrDefault();

        public List<SaleItemRow> GetSaleItems(int saleId) =>
            db.Table<SaleItemRow>().Where(i => i.sale_id == saleId).ToList();

        public List<ChangePieceRow> GetChangePieces(int saleId) =>
            db.Table<ChangePieceRow>().Where(p => p.sale_id == saleId).ToList();

        public NightResultRow GetNightResult(int resultId) => db.Find<NightResultRow>(resultId);
        public RunRow GetRun(int runId) => db.Find<RunRow>(runId);
    }
}
