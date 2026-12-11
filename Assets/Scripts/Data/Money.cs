using System.Globalization;

namespace Tindahan.Data
{
    /// <summary>
    /// All money in the game is an int number of centavos (P7.50 = 750).
    /// Never use float or double for money. This class only formats it for display.
    /// </summary>
    public static class Money
    {
        public const string PesoSign = "₱";

        /// <summary>800 -> "₱8", 750 -> "₱7.50", -1200 -> "-₱12".</summary>
        public static string Format(int centavos)
        {
            string sign = centavos < 0 ? "-" : "";
            int abs = centavos < 0 ? -centavos : centavos;
            int pesos = abs / 100;
            int cents = abs % 100;
            string text = sign + PesoSign + pesos.ToString(CultureInfo.InvariantCulture);
            // Prices are whole pesos, so centavos only show if there are any (a mistyped amount).
            return cents == 0 ? text : text + "." + cents.ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Turns what the player typed on the keypad into centavos:
        /// "37.5" -> 3750, "12" -> 1200, ".5" -> 50. Returns false for empty or invalid text.
        /// Done with whole numbers only, so there are no float rounding errors.
        /// </summary>
        public static bool TryParse(string text, out int centavos)
        {
            centavos = 0;
            if (string.IsNullOrEmpty(text)) return false;

            int dot = text.IndexOf('.');
            string pesoPart = dot < 0 ? text : text.Substring(0, dot);
            string centPart = dot < 0 ? "" : text.Substring(dot + 1);

            if (pesoPart.Length == 0 && centPart.Length == 0) return false; // just "."
            if (pesoPart.Length > 6 || centPart.Length > 2) return false;   // too big / too precise

            int pesos = 0;
            foreach (char c in pesoPart)
            {
                if (c < '0' || c > '9') return false;
                pesos = pesos * 10 + (c - '0');
            }

            int cents = 0;
            foreach (char c in centPart)
            {
                if (c < '0' || c > '9') return false;
                cents = cents * 10 + (c - '0');
            }
            if (centPart.Length == 1) cents *= 10; // "37.5" means 50 centavos, not 5

            centavos = pesos * 100 + cents;
            return true;
        }
    }
}
