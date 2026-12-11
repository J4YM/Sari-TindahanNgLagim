using System.Text;

namespace Tindahan.Game
{
    /// <summary>
    /// The longer texts of the game in Filipino and English: the opening warning, How to Play and the credits.
    /// Edit the words here; the screens lay themselves out.
    /// </summary>
    public static class GameText
    {
        // ---------------------------------------------------------------- warning

        public const string WarningFil =
            "Ang larong ito ay may mga biglaang pananakot (jumpscare), malalakas na tunog, at kumikislap na ilaw na maaaring makaapekto sa ilang manlalaro.\n\nMag-ingat sa paglalaro. Maaaring hinaan ang tunog sa Mga Setting.";

        public const string WarningEn =
            "This game contains jumpscares, loud sounds and flashing lights that can affect some players.\n\nPlayer discretion is advised. You can lower the volume in Settings.";

        // ---------------------------------------------------------------- how to play

        public struct Section { public string TitleFil, TitleEn, TextFil, TextEn; }

        public static readonly Section[] HowToPlay =
        {
            new Section
            {
                TitleFil = "Ang Iyong Layunin", TitleEn = "Your Goal",
                TextFil = "Ikaw si Berto, ang bagong bantay ng tindahan ni Lola Sari. Pagbilhan ang mga tao, tanggihan ang mga halimaw, at tapusin ang limang gabi.",
                TextEn = "You are Berto, the new keeper of Lola Sari's store. Serve the humans, turn away the monsters, and get through five nights."
            },
            new Section
            {
                TitleFil = "Pagbebenta", TitleEn = "Serving a Customer",
                TextFil = "1. Pumwesto sa counter at pindutin ang Ibenta.\n2. Basahin ang order at kwentahin ang kabuuan sa isip. Mag-ingat sa tingi at sa deposito ng bote.\n3. I-type ang kabuuan at pindutin ang OK.\n4. Tingnan ang bayad, ibawas ang kabuuan, at i-type ang eksaktong sukli.\n\nKapag sobra ang isinukli mo, bawas iyon sa kita mo. Nakaaapekto sa wakas ng kuwento kung gaano ka katumpak.",
                TextEn = "1. Stand at the counter and press Serve.\n2. Read the order and work out the total in your head. Watch for per-piece (tingi) items and bottle deposits.\n3. Type the total and press OK.\n4. Look at what the customer paid, subtract the total, and type the exact change.\n\nGiving too much change comes out of your earnings. Your accuracy affects how the story ends."
            },
            new Section
            {
                TitleFil = "Mga Halimaw", TitleEn = "Monsters",
                TextFil = "May mga mamimiling halimaw na nagbabalatkayo. Kapag duda ka, pindutin ang Wala po. Sa mga huling gabi, huhulaan mo rin kung anong nilalang ito.",
                TextEn = "Some customers are monsters in disguise. If you suspect one, press Refuse. On later nights you also name the creature."
            },
            new Section
            {
                TitleFil = "Mga Buhay at Reputasyon", TitleEn = "Lives and Reputation",
                TextFil = "Tatlo ang buhay mo. Nawawala ang isa kapag nabentahan mo ang halimaw, at isa ang bumabalik pagkatapos ng bawat gabi. Kapag naubos, tapos ang laro.\n\nBumababa ang reputasyon kapag tinanggihan mo ang tao, at tumataas kapag natukoy mo ang halimaw o natapos ang gabi nang walang taong tinanggihan. Sa dulo ng gabi, ₱5 ang bawat puntos na lampas o kulang sa 5 (hanggang ₱30): dagdag mula sa mga suki, o bawas sa kita.",
                TextEn = "You have three lives. You lose one when you sell to a monster, and one comes back after each night. Lose them all and the game is over.\n\nYour reputation drops when you turn away a human, and rises when you name a monster correctly or finish a night without turning away a human. At the end of a night, each point above or below 5 is worth ₱5 (up to ₱30): a bonus from your regulars (suki), or money lost."
            },
            new Section
            {
                TitleFil = "Mga Kagamitan", TitleEn = "Your Tools",
                TextFil = "Flashlight: ilawan ang mga mata.\nSalamin: walang repleksyon, hindi tao.\nBawang at asin: may mga uurong.\nLente: suriin ang perang ibinayad.\nTali ng bumbilya: tingnan ang anino.\nBaliktad na damit: panlaban sa ilang nilalang.\n\nNauubos ang flashlight, bawang at asin. Bumili bago ang gabi (2 gamit ang isang baterya); ang matitira ay dadalhin sa susunod. Kapag naubusan sa gabi, pindutin ang gamit para bumili (3 beses bawat isa kada gabi).\n\nMahalaga rin ang pakikinig: may mga halimaw na may sariling tunog.",
                TextEn = "Flashlight: light up their eyes.\nMirror: no reflection means not human.\nGarlic and salt: some creatures recoil.\nLens: check the money they paid with.\nBulb cord: check their shadow.\nInside-out shirt: a counter to some creatures.\n\nThe flashlight, garlic and salt run out. Buy more before a night (one battery is 2 uses); leftovers carry over. If one runs out during a night, tap it to buy more (3 times each per night).\n\nListen too: some monsters make sounds of their own."
            },
            new Section
            {
                TitleFil = "Journal ni Lola", TitleEn = "Lola's Journal",
                TextFil = "Nakasulat doon ang bawat halimaw at ang mga palatandaan nito. Basahin kahit kailan; hihintayin ka ng mamimili.",
                TextEn = "Every monster and its warning signs are written there. Read it any time; customers will wait."
            },
            new Section
            {
                TitleFil = "Kontrol sa PC", TitleEn = "PC Controls",
                TextFil = "Mouse: tumingin at pumili\nWASD o arrow: maglakad (Shift para tumakbo)\nE: pumwesto o umalis sa counter\nRight-click o Esc: ibalik ang hawak\nEsc: pahinga",
                TextEn = "Mouse: look and click\nWASD or arrows: walk (Shift to run)\nE: take or leave the counter\nRight-click or Esc: put the tool back\nEsc: pause"
            },
            new Section
            {
                TitleFil = "Kontrol sa Telepono", TitleEn = "Phone Controls",
                TextFil = "Bilog sa kaliwa: maglakad\nI-drag ang screen: tumingin\nPindutin ang kagamitan para kunin; pindutin ulit ito para ibalik\nII: pahinga",
                TextEn = "Left stick: walk\nDrag the screen: look\nTap a tool to pick it up; tap it again to put it back\nII: pause"
            },
        };

        /// <summary>All the How to Play sections as one rich-text page.</summary>
        public static string HowToPlayPage(bool filipino)
        {
            var sb = new StringBuilder();
            foreach (Section s in HowToPlay)
            {
                sb.Append(Heading(filipino ? s.TitleFil : s.TitleEn));
                sb.Append(filipino ? s.TextFil : s.TextEn).Append("\n\n");
            }
            return sb.ToString().TrimEnd();
        }

        // ---------------------------------------------------------------- credits

        // Each entry is "English|Filipino". A line starting with "#" is a heading.
        private static readonly string[] CreditLines =
        {
            "#SARI|#SARI",
            "A game by RAVEN STUDIOS|Isang laro ng RAVEN STUDIOS",
            "",
            "#Programming|#Pagprograma",
            "Ruben Bañaga|Ruben Bañaga",
            "",
            "#Story and Development|#Kuwento at Pagbuo",
            "Nyco Geronimo|Nyco Geronimo",
            "Carl Vinson Ventura|Carl Vinson Ventura",
            "",
            "#3D Art|#3D na Sining",
            "Nigel Paul Matunan|Nigel Paul Matunan",
            "",
            "#Folklore|#Alamat",
            "Aswang, Manananggal, Tikbalang, Kapre, Tiyanak,|Aswang, Manananggal, Tikbalang, Kapre, Tiyanak,",
            "Duwende, White Lady, Sigbin, Mangkukulam, Bakunawa|Duwende, White Lady, Sigbin, Mangkukulam, Bakunawa",
            "",
            "#Sound Design|#Disenyo ng Tunog",
            "Kier Magat|Kier Magat",
            "",
            "#Music and Sound|#Musika at Tunog",
            "Horror music box by leberch|Horror music box ni leberch",
            "Wind ambience by soundreality|Ihip ng hangin ni soundreality",
            "",
            "#Made with|#Ginawa gamit ang",
            "Unity|Unity",
            "",
            "#Thank you for playing|#Salamat sa paglalaro",
            "",
            "For Lola Sari|Para kay Lola Sari",
        };

        /// <summary>The credits as rich text, used by the Credits screen and by the end of the story.</summary>
        public static string Credits(bool filipino)
        {
            var sb = new StringBuilder();
            foreach (string entry in CreditLines)
            {
                if (entry.Length == 0) { sb.Append("\n\n"); continue; }
                string[] pair = entry.Split('|');
                string line = filipino && pair.Length > 1 ? pair[1] : pair[0];
                if (line.StartsWith("#")) sb.Append(Heading(line.Substring(1)));
                else sb.Append(line).Append('\n');
            }
            return sb.ToString();
        }

        private static string Heading(string text) => "<size=130%><color=#E6BF4C>" + text + "</color></size>\n";
    }
}
