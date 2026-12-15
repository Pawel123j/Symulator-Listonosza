using System.Collections.Generic;
using System.Text;
using Listonosz.Data;
using Listonosz.Gameplay;

namespace Listonosz.UI
{
    /// <summary>
    /// Treść ekranów dnia (briefing i podsumowanie) jako czysty tekst — bez Canvas/Text, żeby dało się
    /// ją sprawdzić testami logiki. <see cref="DayScreenHud"/> tylko wyświetla wynik.
    /// Bez polskich znaków diakrytycznych, jak reszta ekranów dnia.
    /// </summary>
    public static class DayScreenText
    {
        /// <summary>Ile adresów pokazać na briefingu, zanim lista zostanie skrócona.</summary>
        public const int MaxBriefingStops = 6;

        public const string StartHint = "Dotknij ekran / [Enter], aby rozpoczac.";
        public const string NextDayHint = "Dotknij ekran / [Enter], aby zaczac nowy dzien.";
        public const string ControlsHint = "Lewa polowa ekranu: ruch  |  prawa polowa: odbierz / dorecz";

        /// <summary>Briefing: nazwa dnia, cel, czas, rekord, lista adresów i sterowanie.</summary>
        public static string Briefing(DeliveryDatabaseSO day, int goal, float durationSeconds, int bestScore)
        {
            var sb = new StringBuilder();
            string label = day != null && !string.IsNullOrEmpty(day.DayLabel) ? day.DayLabel : null;
            sb.Append("DZIEN PRACY");
            if (label != null)
            {
                sb.Append(" - ").Append(label);
            }

            sb.Append("\n\n");
            if (goal > 0)
            {
                sb.Append($"Cel: dostarcz {goal} {Parcels(goal)} w {Clock(durationSeconds)}.\n");
            }
            else
            {
                sb.Append($"Czas pracy: {Clock(durationSeconds)}.\n");
            }

            sb.Append(bestScore > 0 ? $"Rekord: {bestScore} pkt\n" : "Rekord: jeszcze brak\n");

            List<string> stops = Stops(day);
            if (stops.Count > 0)
            {
                sb.Append("\nNa dzis:\n");
                int shown = stops.Count > MaxBriefingStops ? MaxBriefingStops : stops.Count;
                for (int i = 0; i < shown; i++)
                {
                    sb.Append("- ").Append(stops[i]).Append('\n');
                }

                if (stops.Count > shown)
                {
                    sb.Append($"... i {stops.Count - shown} wiecej\n");
                }
            }

            sb.Append("\nOdbierz przesylki na poczcie, potem dorecz je pod adresy.\n");
            sb.Append(ControlsHint).Append("\n\n");
            sb.Append(StartHint);
            return sb.ToString();
        }

        /// <summary>Podsumowanie: dostawy, nieudane, rozbicie wyniku, gwiazdki i rekord.</summary>
        public static string Summary(DayReport r)
        {
            var sb = new StringBuilder();
            sb.Append(r.GoalReached ? "KONIEC DNIA - CEL OSIAGNIETY!" : "KONIEC DNIA - CZAS MINAL");
            sb.Append("\n\n");
            sb.Append(r.Goal > 0 ? $"Dostarczone: {r.Delivered} / {r.Goal}\n" : $"Dostarczone: {r.Delivered}\n");
            if (r.Undelivered > 0)
            {
                sb.Append($"Niedostarczone: {r.Undelivered} (w tym w torbie: {r.FailedInBag})\n");
            }

            if (r.GoalReached)
            {
                sb.Append($"Zostalo czasu: {Clock(r.TimeLeft)}\n");
            }

            sb.Append($"\nZa przesylki: {r.BaseScore}\n");
            sb.Append($"Premia za czas: {r.TimeBonus}\n");
            sb.Append($"Premia za serie: {r.ComboBonus} (najdluzsza seria: {r.MaxCombo})\n");
            sb.Append($"\nWYNIK: {r.Score}{(r.NewBest ? "  - NOWY REKORD!" : string.Empty)}\n");
            sb.Append($"GWIAZDKI: {Stars(r.Stars)}\n");
            sb.Append($"REKORD: {r.BestScore}\n\n");
            sb.Append(NextDayHint);
            return sb.ToString();
        }

        /// <summary>m:ss, czas ujemny jako 0:00, ułamki sekund zaokrąglane w górę (jak stoper w HUD).</summary>
        public static string Clock(float seconds)
        {
            int total = seconds <= 0f ? 0 : (int)System.Math.Ceiling(seconds - 0.0001f);
            return $"{total / 60}:{total % 60:00}";
        }

        public static string Stars(int count)
        {
            switch (count < 0 ? 0 : (count > 3 ? 3 : count))
            {
                case 3: return "***";
                case 2: return "**";
                case 1: return "*";
                default: return "-";
            }
        }

        /// <summary>„przesylke / przesylki / przesylek" wg polskiej odmiany liczebnika.</summary>
        public static string Parcels(int n)
        {
            if (n == 1)
            {
                return "przesylke";
            }

            int lastTwo = n % 100;
            int last = n % 10;
            return last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? "przesylki" : "przesylek";
        }

        private static List<string> Stops(DeliveryDatabaseSO day)
        {
            var result = new List<string>();
            if (day == null || day.Deliveries == null)
            {
                return result;
            }

            var seen = new HashSet<DeliverySO>();
            foreach (DeliverySO d in day.Deliveries)
            {
                if (d == null || !seen.Add(d))
                {
                    continue; // jak DeliveryDatabaseSO.Count: puste i powtórzone pozycje się nie liczą
                }

                string address = d.Destination != null ? d.Destination.DisplayName : "(brak adresu)";
                string prio = d.Priority == DeliveryPriority.High ? " [PILNE]" : string.Empty;
                result.Add($"{d.Label} -> {address}{prio}");
            }

            return result;
        }
    }
}
