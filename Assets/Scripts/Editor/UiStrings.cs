using System.Collections.Generic;
using Tindahan.Loc;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// All the game's UI text, in Filipino and English, with a note on where each one appears.
    /// "Tindahan > Setup Localization" writes this list into the "UI" string table.
    /// To change a text: edit it here and run that menu again (or edit it in the Localization Tables window).
    /// Texts are smart strings: {0}, {1} are filled in by the game; a literal \n is a new line.
    /// </summary>
    public static class UiStrings
    {
        public struct Entry
        {
            public string Key, Fil, En, Context;
            public Entry(string key, string fil, string en, string context)
            {
                Key = key; Fil = fil; En = en; Context = context;
            }
        }

        public static readonly List<Entry> All = new List<Entry>
        {
            // ---- main menu ----
            new Entry(K.MenuTitle, "SARI", "SARI", "The game title on the main menu. SARI is the final title. Same in both languages on purpose."),
            new Entry(K.MenuOptions, "Mga Opsyon", "Options", "Main menu button that opens the options (language, bestiary)."),
            new Entry(K.MenuBack, "Bumalik", "Back", "Button that closes the options."),
            new Entry(K.MenuContinue, "Magpatuloy", "Continue", "Main menu button, no run to continue (greyed out)."),
            new Entry(K.MenuContinueNight, "Magpatuloy (Gabi {0})", "Continue (Night {0})", "Main menu button. {0} = night number of the saved run."),
            new Entry(K.MenuNewGame, "Bagong laro", "New game", "Main menu button."),
            new Entry(K.MenuBestiary, "Journal ni Lola Sari", "Lola Sari's Journal", "Button in the options: the bestiary. In the story it is Lola Sari's journal of the creatures she faced."),
            new Entry(K.MenuLanguage, "Wika: {0}", "Language: {0}", "Options button that switches language. {0} = name of the current language."),
            new Entry(K.MenuQuit, "Lumabas", "Quit", "Main menu button."),
            new Entry(K.MenuConfirmNew, "Burahin ang kasalukuyang laro?", "Discard the current run?", "Question shown when starting a new game would erase a run in progress."),
            new Entry(K.MenuYes, "Oo", "Yes", "Answer button."),
            new Entry(K.MenuNo, "Hindi", "No", "Answer button."),
            new Entry(K.MenuRunInfo, "Buhay {0}   Reputasyon {1}   Pera {2}", "Lives {0}   Reputation {1}   Cash {2}", "Line at the bottom of the menu describing the run to continue."),
            new Entry(K.LangFilipino, "Filipino", "Filipino", "Name of the language, shown in its own name. Same in both on purpose."),
            new Entry(K.LangEnglish, "English", "English", "Name of the language, shown in its own name. Same in both on purpose."),

            // ---- night HUD ----
            new Entry(K.HudStatus, "Buhay: {0}    Reputasyon: {1}    Pera: {2}    Mamimili {3}/{4}", "Lives: {0}    Reputation: {1}    Cash: {2}    Customer {3}/{4}", "Top bar during a night. {3}/{4} = customers arrived out of the night's total."),
            new Entry(K.HudSupplies, "Flashlight {0}   Bawang {1}   Asin {2}", "Flashlight {0}   Garlic {1}   Salt {2}", "Top right during a night: flashlight, garlic and salt uses left."),
            new Entry(K.HudCustomer, "{0}\nPasensya: {1}s", "{0}\nPatience: {1}s", "Under the top bar. {0} = customer name, {1} = seconds before they walk away."),
            new Entry(K.HudNightOver, "TAPOS ANG GABI\nPera {0}   Nahuli {1}   Naibenta sa halimaw {2}   Tinanggihang tao {3}", "NIGHT OVER\nCash {0}   Caught {1}   Served to monsters {2}   Humans refused {3}", "Banner when the last customer has left."),
            new Entry(K.HudGameOver, "GAME OVER\nNawalan ka ng lahat ng buhay", "GAME OVER\nYou ran out of lives", "Banner when the last life is lost."),
            new Entry(K.ActionServe, "Ibenta", "Serve", "Button: sell to the customer at the grille."),
            new Entry(K.ActionRefuse, "Wala po", "Refuse", "Button: turn the customer away. 'Wala po' is what a store owner says when they do not have something."),
            new Entry(K.ToolShirt, "Damit", "Shirt", "Tool button: turn your shirt inside out (counter against Tikbalang). Short, it must fit a small button."),
            new Entry(K.ToolHint, "Kutob", "Hint", "Button: a gut-feeling hint. Short, it must fit a small button."),

            // ---- tools and counters ----
            new Entry(K.ToolMirror, "Salamin", "Mirror", "Tool name."),
            new Entry(K.ToolFlashlight, "Flashlight", "Flashlight", "Tool name. Same in both on purpose; Filipinos say flashlight."),
            new Entry(K.ToolShadow, "Bombilya", "Bulb", "Tool name: flick the bulb to check a customer's shadow."),
            new Entry(K.ToolGarlic, "Bawang", "Garlic", "Tool name."),
            new Entry(K.ToolSalt, "Asin", "Salt", "Tool name."),
            new Entry(K.ToolMoney, "Pera", "Money", "Tool name: check the customer's money."),
            new Entry(K.ToolNone, "walang kasangkapan, mapapansin mo lang", "no tool, just notice it", "Shown in a bestiary clue line when no tool can confirm that clue. Appears inside [ ]."),
            new Entry(K.CounterSalt, "Asin", "Salt", "Counter against a creature."),
            new Entry(K.CounterGarlic, "Bawang", "Garlic", "Counter against a creature."),
            new Entry(K.CounterShirt, "Baliktad na damit", "Shirt inside out", "Counter against a creature."),
            new Entry(K.CounterNone, "wala", "none", "A creature with no counter."),

            // ---- night log ----
            new Entry(K.LogArrived, "Dumating: {0}", "Arrived: {0}", "Log line. {0} = customer description."),
            new Entry(K.LogToolNoSupply, "{0}: ubos na ang supply", "{0}: out of supply", "Log line. {0} = tool name."),
            new Entry(K.LogBatteryEmpty, "Ubos na ang baterya ng flashlight.", "The flashlight battery is empty.", "Said when the flashlight is used with no battery left."),

            // ---- the supply shop before a night ----
            new Entry(K.ShopTitle, "Bumili ng pangontra", "Buy supplies", "Title of the shop shown before a night."),
            new Entry(K.ShopCash, "Pera: {0}", "Cash: {0}", "Shop: the money you have. {0} = amount."),
            new Entry(K.ShopItem, "{0}  {1}  (gamit: {2})", "{0}  {1}  (uses: {2})", "Shop row. {0} = supply, {1} = price, {2} = uses per purchase."),
            new Entry(K.ShopHave, "Natitirang gamit: {0}", "Uses left: {0}", "Shop row: uses already owned."),
            new Entry(K.ShopTotal, "Kabuuan: {0}   Matitira: {1}", "Total: {0}   Left: {1}", "Shop: cost of the basket and the money left after it."),
            new Entry(K.ShopOpen, "Buksan ang tindahan", "Open the store", "Shop button: pay and start the night."),

            // ---- buying more during a night ----
            new Entry(K.RestockTitle, "Ubos na ang {0}", "Out of {0}", "Box shown when a tool that ran out is tapped. {0} = supply."),
            new Entry(K.RestockOffer, "Bumili ng isa sa halagang {0}  (gamit: {1})", "Buy one for {0}  (uses: {1})", "The offer. {0} = price, {1} = uses it gives."),
            new Entry(K.RestockLeft, "Natitirang bili ngayong gabi: {0}/{1}", "Purchases left tonight: {0}/{1}", "How many more times this item can be bought tonight."),
            new Entry(K.RestockBuy, "Bumili", "Buy", "Button: buy one."),
            new Entry(K.RestockNo, "Huwag na", "Not now", "Button: close the box without buying."),
            new Entry(K.RestockHurry, "Ubos na ang {0}! Bumili, bilis!", "Out of {0}! Buy more, quickly!", "Said when a creature waits for an item the player can still buy. {0} = supply."),
            new Entry(K.LogToolNothing, "{0}: walang kakaiba", "{0}: nothing unusual", "Log line when a tool shows nothing. {0} = tool name."),
            new Entry(K.LogToolFound, "{0}: {1}", "{0}: {1}", "Log line when a tool reveals a clue. {0} = tool name, {1} = the clue."),
            new Entry(K.LogServedHuman, "Nabenta sa tao", "Served a human", "Log line, end of a visit."),
            new Entry(K.LogServedMonster, "Naibenta sa halimaw!", "Sold to a monster!", "Log line, end of a visit. A mistake."),
            new Entry(K.LogRefusedHuman, "Tinanggihan ang tao", "Refused a human", "Log line, end of a visit. A mistake."),
            new Entry(K.LogRefusedMonster, "Tinanggihan ang halimaw", "Refused a monster", "Log line, end of a visit. Correct."),
            new Entry(K.LogTimedOutHuman, "Umalis ang tao (naghintay nang matagal)", "A human left (waited too long)", "Log line, end of a visit."),
            new Entry(K.LogTimedOutMonster, "Umalis ang halimaw", "A monster left", "Log line, end of a visit."),
            new Entry(K.LogAttack, "ATAKE! {0} - nawalan ka ng buhay", "ATTACK! {0} - you lost a life", "Log line. {0} = creature name."),
            new Entry(K.LogBestiary, "Journal ni Lola: {0}", "Lola's Journal: {0}", "Log line when a creature page is unlocked. {0} = creature name."),
            new Entry(K.LogIdentified, "Tama! {0}. Bonus {1}", "Correct! {0}. Bonus {1}", "Log line when the player names a creature correctly. {1} = bonus money."),
            new Entry(K.LogAngry, "Umalis na galit ang {0}. Babalik ito.", "{0} left angry. It will come back.", "Log line when a creature was refused without being named."),
            new Entry(K.LogStays, "Hindi siya umaalis! Gamitin ang panlaban.", "It will not leave! Use its counter.", "Log line on later nights: the creature stays until the right counter is used."),
            new Entry(K.LogCounterWorked, "Tumalab ang panlaban.", "The counter worked.", "Log line."),
            new Entry(K.LogHint, "Kutob ({0} natitira): {1}", "Hint ({0} left): {1}", "Log line. {0} = hints left, {1} = the hint."),
            new Entry(K.LogNoHints, "Wala nang kutob.", "No hints left.", "Log line."),
            new Entry(K.LogKidFled, "Tumakbo palayo ang bata. Takot na takot.", "The kid ran away, terrified.", "Log line when a scared child runs off. Do not explain why."),

            // ---- kutob hints: name a tool but never say 'monster' ----
            new Entry(K.HintMirror, "May kakaiba sa repleksyon niya...", "Something is off about their reflection...", "Gut-feeling hint pointing at the mirror. Must never say the word monster."),
            new Entry(K.HintFlashlight, "May kakaiba sa mata niya...", "Something is off about their eyes...", "Gut-feeling hint pointing at the flashlight."),
            new Entry(K.HintShadow, "May kakaiba sa anino niya...", "Something is off about their shadow...", "Gut-feeling hint pointing at the bulb."),
            new Entry(K.HintGarlic, "Parang hindi siya komportable sa bawang...", "They seem uneasy around garlic...", "Gut-feeling hint pointing at garlic."),
            new Entry(K.HintSalt, "Parang kinakabahan siya sa asin...", "They seem nervous around salt...", "Gut-feeling hint pointing at salt."),
            new Entry(K.HintMoney, "May kakaiba sa pera niya...", "Something is off about their money...", "Gut-feeling hint pointing at the money check."),
            new Entry(K.HintNone, "Wala akong maramdaman...", "I feel nothing in particular...", "Hint when nothing has been taught yet."),

            // ---- cash register ----
            new Entry(K.RegPaid, "Bayad", "Paid", "Receipt row: the money the customer handed over."),
            new Entry(K.RegPromptTotal, "Kabuuan", "Total", "Keypad title while typing the total of the order."),
            new Entry(K.RegPromptChange, "Sukli", "Change", "Keypad title while typing the change to give back. 'Sukli' is the everyday word."),
            new Entry(K.RegTapForPrice, "(pindutin para sa presyo)", "(tap for price)", "Under an item on the counter until it is tapped."),
            new Entry(K.RegItem, "{0} x {1}", "{0} x {1}", "An item line. {0} = quantity, {1} = product name."),
            new Entry(K.RegEach, "{0} bawat isa", "{0} each", "Unit price shown after tapping an item."),
            new Entry(K.RegDeposit, "+ {0} deposito", "+ {0} deposit", "Bottle deposit shown on a take-out bottle."),
            new Entry(K.FeedbackCorrect, "Tama! Salamat po.", "Correct! Thank you.", "Result after a sale with no mistakes."),
            new Entry(K.FeedbackWrongTotal, "Mali ang total. Dapat {0}, hindi {1}.", "Wrong total. It should be {0}, not {1}.", "Result line. {0} = the right total, {1} = what the player typed."),
            new Entry(K.FeedbackWrongChange, "Mali ang sukli. Dapat {0}, ang naibigay mo ay {1}.", "Wrong change. It should be {0}, you gave {1}.", "Result line. {0} = the right change, {1} = what the player gave."),
            new Entry(K.RegNext, "OK", "OK", "Button that closes the sale result."),

            // ---- night flow ----
            new Entry(K.FlowNightComplete, "Tapos ang Gabi {0}", "Night {0} complete", "Title of the results screen. {0} = night number."),
            new Entry(K.FlowEarned, "Kita: {0}", "Earned: {0}", "Results line."),
            new Entry(K.FlowAccuracy, "Katumpakan: {0}%", "Accuracy: {0}%", "Results line: how many sales had no math mistakes."),
            new Entry(K.FlowCaught, "Nahuli: {0}", "Caught: {0}", "Results line: monsters correctly refused."),
            new Entry(K.FlowServedMonsters, "Naibenta sa halimaw: {0}", "Served to monsters: {0}", "Results line."),
            new Entry(K.FlowRefusedHumans, "Tinanggihang tao: {0}", "Humans refused: {0}", "Results line."),
            new Entry(K.FlowCleanNight, "Walang taong tinanggihan: reputasyon +{0}", "No one turned away: reputation +{0}", "Results line after a night with no human refused. {0} = points."),
            new Entry(K.FlowSukiBonus, "Dagdag mula sa mga suki: +{0}", "Suki bonus: +{0}", "Results line: good reputation brought extra money. {0} = amount."),
            new Entry(K.FlowSukiPenalty, "Nawalang suki: -{0}", "Lost suki: -{0}", "Results line: bad reputation cost money. {0} = amount."),
            new Entry(K.FlowStatus, "Buhay: {0}    Reputasyon: {1}    Pera: {2}", "Lives: {0}    Reputation: {1}    Cash: {2}", "Results line."),
            new Entry(K.FlowNextNight, "Susunod na Gabi", "Next Night", "Button on the results screen."),
            new Entry(K.FlowFinish, "Tapusin", "Finish", "Button on the results screen after the last night."),
            new Entry(K.FlowGameOver, "GAME OVER\nNawalan ka ng lahat ng buhay sa Gabi {0}.", "GAME OVER\nYou ran out of lives on Night {0}.", "Game over screen. {0} = night number."),
            new Entry(K.FlowTheEnd, "TAPOS ANG LARO", "THE END", "Title of the ending screen."),
            new Entry(K.FlowRetry, "Subukan Muli", "Retry", "Button on the game over screen."),
            new Entry(K.FlowMenu, "Menu", "Menu", "Button back to the main menu."),
            new Entry(K.FlowPause, "PAUSA", "PAUSED", "Title of the pause screen."),
            new Entry(K.FlowResume, "Ituloy", "Resume", "Button on the pause screen."),
            new Entry(K.FlowBestiary, "Journal ni Lola", "Lola's Journal", "Button on the pause screen: the bestiary, which is Lola Sari's journal. Short, it must fit a button."),

            // ---- identify (Kilalanin) ----
            new Entry(K.IdentifyTitle, "Sino siya?", "Who is it?", "Title of the panel where the player names the creature."),
            new Entry(K.IdentifySkip, "Hindi ko alam", "I don't know", "Button: refuse without naming the creature."),
            new Entry(K.IdentifyBack, "Bumalik", "Back", "Button: close the panel without deciding."),

            // ---- bestiary ----
            new Entry(K.BestiaryTitle, "Journal ni Lola Sari", "Lola Sari's Journal", "Title of the bestiary screen: her journal of the creatures she faced."),
            new Entry(K.BestiaryProgress, "Natuklasan: {0}/{1}", "Discovered: {0}/{1}", "How many creature pages are unlocked."),
            new Entry(K.BestiaryBack, "Bumalik", "Back", "Button that closes the bestiary."),
            new Entry(K.BestiaryLocked, "<b>???</b>\n\nHindi pa natutuklasan.\n\nTanggihan ang isa sa mga ito para malaman ang tungkol dito.", "<b>???</b>\n\nNot discovered yet.\n\nRefuse one to learn about it.", "Page of a creature the player has not unlocked. Must reveal nothing."),
            new Entry(K.BestiaryHeader, "<b>{0}</b>   ({1})", "<b>{0}</b>   ({1})", "Top of a creature page. {0} = name, {1} = region of origin."),
            new Entry(K.BestiaryStats, "Panganib: {0}/5     Nahuli: {1}", "Threat: {0}/5     Times caught: {1}", "Under the name on a creature page."),
            new Entry(K.BestiaryTellsHeading, "<b>Mga palatandaan</b>", "<b>Tells</b>", "Heading of the list of clues that give a creature away."),
            new Entry(K.BestiaryTellLine, "- {0}  [{1}]", "- {0}  [{1}]", "One clue. {0} = description of the clue, {1} = the tool that shows it."),
            new Entry(K.BestiaryCounter, "<b>Panlaban:</b> {0}", "<b>Counter:</b> {0}", "What makes the creature leave. {0} = the counter's name."),

            // ---- Lola Sari's note at the start of a night ----
            new Entry(K.NoteTitle, "Gabi {0}", "Night {0}", "Title of the card shown before each night. {0} = night number."),
            new Entry(K.NoteFrom, "Paalala ni Lola Sari", "A note from Lola Sari", "Line above the night's note. The rule texts on the Night assets are her notes to Berto."),
            new Entry(K.NoteStart, "Buksan ang tindahan", "Open the store", "Button that closes the note and starts the night."),

            // ---- the last scene: DRAFT dialogue written from the author's outline, for the author to rewrite ----
            new Entry(K.StoryTap, "(pindutin para magpatuloy)", "(tap to continue)", "Hint at the bottom of the last scene."),
            new Entry(K.SpeakerMother, "Inay", "Mother", "Name of the speaker: Berto's mother."),
            new Entry(K.SpeakerBerto, "Berto", "Berto", "Name of the speaker: the player character."),
            new Entry(K.StoryFinal01, "Berto? Berto, anak... nasaan ka na?", "Berto? Berto, my son... where are you?", "DRAFT. Last scene. His mother calls for him."),
            new Entry(K.StoryFinal02, "Narito po ako, Inay. Nasa tindahan po ni Lola.", "I'm here, Mother. At Lola's store.", "DRAFT. Last scene. Berto answers."),
            new Entry(K.StoryFinal03, "Ilang gabi na, anak. Bakit hindi pa sumisikat ang araw?", "It's been so many nights, son. Why hasn't the sun come up?", "DRAFT. Last scene. First hint that something is wrong with the sun."),
            new Entry(K.StoryFinal04, "Wala akong maalala na kahit isang umaga.", "I can't remember a single morning.", "DRAFT. Last scene. Berto, narration."),
            new Entry(K.StoryFinal05, "Berto... ang mga kamay mo.", "Berto... your hands.", "DRAFT. Last scene. His mother sees him change."),
            new Entry(K.StoryFinal06, "Inay... bakit ang bigat ng katawan ko?", "Mother... why is my body so heavy?", "DRAFT. Last scene. The transformation begins."),
            new Entry(K.StoryFinal07, "Ang liwanag na hindi dumating... ay nasa loob ko na.", "The light that never came... is already inside me.", "DRAFT. Last scene. Narration: he swallowed the sun."),
            new Entry(K.StoryFinal08, "Berto! Anak, sumagot ka!", "Berto! Son, answer me!", "DRAFT. Last scene. His mother calls again."),
            new Entry(K.StoryFinal09, "Nilunok ng Bakunawa ang araw.", "The Bakunawa swallowed the sun.", "DRAFT. Last scene. The reveal. Note: in the traditional stories the Bakunawa swallows the moon; see docs/STORY.md."),
            new Entry(K.StoryFinal10, "At ang Bakunawa... ay ako.", "And the Bakunawa... is me.", "DRAFT. Last scene. The twist stated."),
            new Entry(K.StoryFinal11, "Hindi pa tapos ang gabi. Baka may paraan pa para maging tao akong muli.", "The night is not over. Maybe there is still a way for me to become human again.", "DRAFT. Last scene. Points to Endless Mode."),

            // ---- the opening scene: Lola Sari's voice over a black screen. DRAFT, for the author to rewrite ----
            new Entry(K.SpeakerLola, "Lola Sari", "Lola Sari", "Name of the speaker: Berto's grandmother, heard as a voice over a black screen."),
            new Entry(K.StoryOpening01, "Berto... apo. Kung naririnig mo ito, wala na ako.", "Berto... my grandson. If you are hearing this, I am gone.", "DRAFT. Opening scene. Lola Sari's voice."),
            new Entry(K.StoryOpening02, "Ikaw na ang bahala sa tindahan. Bubuksan mo ito paglubog ng araw.", "The store is yours now. You open it when the sun goes down.", "DRAFT. Opening scene."),
            new Entry(K.StoryOpening03, "Huwag mong itanong kung bakit gabi lamang. Malalaman mo rin, balang araw.", "Do not ask why only at night. You will learn, someday.", "DRAFT. Opening scene. Must not reveal the twist."),
            new Entry(K.StoryOpening04, "Pagsilbihan mo ang mga dumarating. Pero sundin mo ang mga paalala ko.", "Serve the ones who come. But follow my notes.", "DRAFT. Opening scene. Points to the notes shown before each night."),
            new Entry(K.StoryOpening05, "At anuman ang mangyari, apo... huwag mong kalilimutan kung sino ka.", "And whatever happens, my grandson... never forget who you are.", "DRAFT. Opening scene. A quiet foreshadowing; it must not reveal the twist."),

            // ---- Endless Night ----
            new Entry(K.EndlessProgress, "Napalayas: {0}/{1}", "Banished: {0}/{1}", "Top right during Endless Night: how many monsters have been banished out of the goal."),
            new Entry(K.EndlessEnding, "NAGING TAO MULI", "HUMAN AGAIN", "Title of the ending screen of Endless Night."),
            new Entry(K.EndlessWin01, "Ang ika-limampung halimaw ay naglaho sa dilim.", "The fiftieth monster vanished into the dark.", "DRAFT. Scene when Berto becomes human again. Narration."),
            new Entry(K.EndlessWin02, "May bumigat sa dibdib ko... at pagkatapos, gumaan.", "Something heavy sat in my chest... and then it lifted.", "DRAFT. Narration."),
            new Entry(K.EndlessWin03, "Sa unang pagkakataon, may liwanag sa labas ng rehas.", "For the first time, there was light beyond the grille.", "DRAFT. Narration. The sun returns."),
            new Entry(K.EndlessWin04, "Berto? Anak... sumikat na ang araw.", "Berto? Son... the sun has come up.", "DRAFT. His mother."),
            new Entry(K.EndlessWin05, "Opo, Inay. Narito na po ako.", "Yes, Mother. I am here.", "DRAFT. Berto answers."),
            new Entry(K.EndlessWin06, "At sa pagkakataong ito, ang kamay na hawak ko ay kamay ng tao.", "And this time, the hand I held was a human hand.", "DRAFT. Narration. The end."),

            // ---- teaser for the mode that unlocks after the story ----
            new Entry(K.MenuEndless, "Walang Hanggang Gabi", "Endless Night", "Main menu entry that appears after the story is finished. Banish 50 monsters to become human again."),

            // ---- walking around the store ----
            new Entry(K.PlayerServe, "Bantayan ang tindahan", "Tend the counter", "Prompt / button: go back to the grille window to serve. On PC it is shown as \"[E] ...\"."),
            new Entry(K.PlayerWalk, "Maglakad", "Walk", "Button while serving: leave the counter and walk around the store."),
            new Entry(K.PlayerCustomerWaiting, "May bumibili sa bintana!", "A customer is at the window!", "Shown while walking when a customer is waiting at the grille."),
        };
    }
}
