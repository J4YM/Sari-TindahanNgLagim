namespace Tindahan.Loc
{
    /// <summary>
    /// Every text key in the "UI" string table. Use these constants in code instead of typing the key as
    /// a string, so a typo is a compile error and not a "No translation found" message on screen.
    /// The Filipino and English texts live in Assets/Scripts/Editor/UiStrings.cs.
    /// </summary>
    public static class K
    {
        public const string TableName = "UI";

        // ---- main menu ----
        public const string MenuTitle = "menu.title";
        public const string MenuOptions = "menu.options";
        public const string MenuBack = "menu.back";
        public const string MenuContinue = "menu.continue";
        public const string MenuContinueNight = "menu.continue_night";   // {0} night number
        public const string MenuNewGame = "menu.new_game";
        public const string MenuBestiary = "menu.bestiary";
        public const string MenuLanguage = "menu.language";             // {0} language name
        public const string MenuQuit = "menu.quit";
        public const string MenuConfirmNew = "menu.confirm_new";
        public const string MenuYes = "menu.yes";
        public const string MenuNo = "menu.no";
        public const string MenuRunInfo = "menu.run_info";              // {0} lives {1} reputation {2} cash
        public const string LangFilipino = "lang.fil";
        public const string LangEnglish = "lang.en";

        // ---- night HUD ----
        public const string HudStatus = "hud.status";                   // {0} lives {1} rep {2} cash {3} arrived {4} total
        public const string HudSupplies = "hud.supplies";               // {0} flashlight {1} garlic {2} salt (uses left)
        public const string HudCustomer = "hud.customer";               // {0} name {1} patience seconds
        public const string HudNightOver = "hud.night_over";            // {0} cash {1} caught {2} served {3} refused
        public const string HudGameOver = "hud.game_over";
        public const string ActionServe = "action.serve";
        public const string ActionRefuse = "action.refuse";
        public const string ToolShirt = "tool.shirt";
        public const string ToolHint = "tool.hint";

        // ---- tool and counter names (buttons, log lines, bestiary) ----
        public const string ToolMirror = "tool.mirror";
        public const string ToolFlashlight = "tool.flashlight";
        public const string ToolShadow = "tool.shadow";
        public const string ToolGarlic = "tool.garlic";
        public const string ToolSalt = "tool.salt";
        public const string ToolMoney = "tool.money";
        public const string ToolNone = "tool.none";
        public const string CounterSalt = "counter.salt";
        public const string CounterGarlic = "counter.garlic";
        public const string CounterShirt = "counter.shirt";
        public const string CounterNone = "counter.none";

        // ---- night log ----
        public const string LogArrived = "log.arrived";                 // {0} customer
        public const string LogToolNoSupply = "log.tool_no_supply";     // {0} tool
        public const string LogBatteryEmpty = "log.battery_empty";

        // The supply shop before a night
        public const string ShopTitle = "shop.title";
        public const string ShopCash = "shop.cash";                     // {0} cash
        public const string ShopItem = "shop.item";                     // {0} name {1} price {2} uses
        public const string ShopHave = "shop.have";                     // {0} uses owned
        public const string ShopTotal = "shop.total";                   // {0} basket {1} cash left
        public const string ShopOpen = "shop.open";

        // Buying more of a supply during a night
        public const string RestockTitle = "restock.title";             // {0} supply
        public const string RestockOffer = "restock.offer";             // {0} price {1} uses
        public const string RestockLeft = "restock.left";               // {0} purchases left {1} per night
        public const string RestockBuy = "restock.buy";
        public const string RestockNo = "restock.no";
        public const string RestockHurry = "restock.hurry";             // {0} supply
        public const string LogToolNothing = "log.tool_nothing";        // {0} tool
        public const string LogToolFound = "log.tool_found";            // {0} tool {1} tell description
        public const string LogServedHuman = "log.served_human";
        public const string LogServedMonster = "log.served_monster";
        public const string LogRefusedHuman = "log.refused_human";
        public const string LogRefusedMonster = "log.refused_monster";
        public const string LogTimedOutHuman = "log.timed_out_human";
        public const string LogTimedOutMonster = "log.timed_out_monster";
        public const string LogAttack = "log.attack";                   // {0} creature
        public const string LogBestiary = "log.bestiary";               // {0} creature
        public const string LogIdentified = "log.identified";           // {0} creature {1} bonus
        public const string LogAngry = "log.angry";                     // {0} creature
        public const string LogStays = "log.stays";
        public const string LogCounterWorked = "log.counter_worked";
        public const string LogHint = "log.hint";                       // {0} hints left {1} hint text
        public const string LogNoHints = "log.no_hints";
        public const string LogKidFled = "log.kid_fled";

        // ---- kutob hints ----
        public const string HintMirror = "hint.mirror";
        public const string HintFlashlight = "hint.flashlight";
        public const string HintShadow = "hint.shadow";
        public const string HintGarlic = "hint.garlic";
        public const string HintSalt = "hint.salt";
        public const string HintMoney = "hint.money";
        public const string HintNone = "hint.none";

        // ---- cash register ----
        public const string RegPaid = "register.paid";
        public const string RegPromptTotal = "register.prompt_total";
        public const string RegPromptChange = "register.prompt_change";
        public const string RegTapForPrice = "register.tap_for_price";
        public const string RegItem = "register.item";                  // {0} quantity {1} product
        public const string RegEach = "register.each";                  // {0} unit price
        public const string RegDeposit = "register.deposit";            // {0} deposit
        public const string FeedbackCorrect = "feedback.correct";
        public const string FeedbackWrongTotal = "feedback.wrong_total";    // {0} should be {1} typed
        public const string FeedbackWrongChange = "feedback.wrong_change";  // {0} should be {1} given
        public const string RegNext = "register.next";

        // ---- night flow (results, ending, game over, pause) ----
        public const string FlowNightComplete = "flow.night_complete";  // {0} night
        public const string FlowEarned = "flow.earned";                 // {0}
        public const string FlowAccuracy = "flow.accuracy";             // {0}
        public const string FlowCaught = "flow.caught";                 // {0}
        public const string FlowServedMonsters = "flow.served_monsters";// {0}
        public const string FlowRefusedHumans = "flow.refused_humans";  // {0}
        public const string FlowStatus = "flow.status";                 // {0} lives {1} rep {2} cash
        public const string FlowCleanNight = "flow.clean_night";        // {0} reputation gained
        public const string FlowSukiBonus = "flow.suki_bonus";          // {0} money
        public const string FlowSukiPenalty = "flow.suki_penalty";      // {0} money
        public const string FlowNextNight = "flow.next_night";
        public const string FlowFinish = "flow.finish";
        public const string FlowGameOver = "flow.game_over";            // {0} night
        public const string FlowTheEnd = "flow.the_end";
        public const string FlowRetry = "flow.retry";
        public const string FlowMenu = "flow.menu";
        public const string FlowPause = "flow.pause";
        public const string FlowResume = "flow.resume";
        public const string FlowBestiary = "flow.bestiary";

        // ---- identify (Kilalanin) ----
        public const string IdentifyTitle = "identify.title";
        public const string IdentifySkip = "identify.skip";
        public const string IdentifyBack = "identify.back";

        // ---- bestiary ----
        public const string BestiaryTitle = "bestiary.title";
        public const string BestiaryProgress = "bestiary.progress";    // {0} discovered {1} total
        public const string BestiaryBack = "bestiary.back";
        public const string BestiaryLocked = "bestiary.locked";
        public const string BestiaryHeader = "bestiary.header";        // {0} name {1} region
        public const string BestiaryStats = "bestiary.stats";          // {0} threat {1} times caught
        public const string BestiaryTellsHeading = "bestiary.tells_heading";
        public const string BestiaryTellLine = "bestiary.tell_line";   // {0} description {1} tool
        public const string BestiaryCounter = "bestiary.counter";      // {0} counter name

        // ---- Lola Sari's note at the start of a night ----
        public const string NoteTitle = "note.title";                   // {0} night number
        public const string NoteFrom = "note.from";
        public const string NoteStart = "note.start";

        // ---- the last scene (DRAFT dialogue, for the author to rewrite) ----
        public const string StoryTap = "story.tap";
        public const string SpeakerMother = "story.speaker_mother";
        public const string SpeakerBerto = "story.speaker_berto";
        public const string StoryFinal01 = "story.final_01";
        public const string StoryFinal02 = "story.final_02";
        public const string StoryFinal03 = "story.final_03";
        public const string StoryFinal04 = "story.final_04";
        public const string StoryFinal05 = "story.final_05";
        public const string StoryFinal06 = "story.final_06";
        public const string StoryFinal07 = "story.final_07";
        public const string StoryFinal08 = "story.final_08";
        public const string StoryFinal09 = "story.final_09";
        public const string StoryFinal10 = "story.final_10";
        public const string StoryFinal11 = "story.final_11";

        // ---- the opening scene: Lola Sari's voice over a black screen (DRAFT) ----
        public const string SpeakerLola = "story.speaker_lola";
        public const string StoryOpening01 = "story.opening_01";
        public const string StoryOpening02 = "story.opening_02";
        public const string StoryOpening03 = "story.opening_03";
        public const string StoryOpening04 = "story.opening_04";
        public const string StoryOpening05 = "story.opening_05";

        // ---- Endless Night: banish 50 monsters and become human again (DRAFT scene) ----
        public const string EndlessProgress = "endless.progress";      // {0} banished {1} goal
        public const string EndlessEnding = "endless.ending";
        public const string EndlessWin01 = "story.endless_win_01";
        public const string EndlessWin02 = "story.endless_win_02";
        public const string EndlessWin03 = "story.endless_win_03";
        public const string EndlessWin04 = "story.endless_win_04";
        public const string EndlessWin05 = "story.endless_win_05";
        public const string EndlessWin06 = "story.endless_win_06";

        // ---- teaser for the mode that unlocks after the story ----
        public const string MenuEndless = "menu.endless";

        // ---- walking around the store ----
        public const string PlayerServe = "player.serve";
        public const string PlayerWalk = "player.walk";
        public const string PlayerCustomerWaiting = "player.customer_waiting";
    }
}
