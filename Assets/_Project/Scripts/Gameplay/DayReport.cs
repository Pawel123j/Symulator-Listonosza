namespace Listonosz.Gameplay
{
    /// <summary>
    /// Podsumowanie zakończonego dnia pracy (ekran „Koniec dnia"). Tworzy je <see cref="GameLoopManager"/>
    /// w chwili przejścia do DayEnd, więc liczby są spójne z wynikiem zapisanym jako rekord.
    /// </summary>
    public readonly struct DayReport
    {
        public DayReport(string dayLabel, int goal, int delivered, int failedInBag, int score, int baseScore,
            int timeBonus, int comboBonus, int maxCombo, int bestScore, bool newBest, int stars,
            float timeLeft, float dayDuration)
        {
            DayLabel = dayLabel;
            Goal = goal;
            Delivered = delivered;
            FailedInBag = failedInBag;
            Score = score;
            BaseScore = baseScore;
            TimeBonus = timeBonus;
            ComboBonus = comboBonus;
            MaxCombo = maxCombo;
            BestScore = bestScore;
            NewBest = newBest;
            Stars = stars;
            TimeLeft = timeLeft;
            DayDuration = dayDuration;
        }

        public string DayLabel { get; }

        /// <summary>Cel dnia (liczba dostaw).</summary>
        public int Goal { get; }

        public int Delivered { get; }

        /// <summary>Przesyłki, które listonosz miał w torbie, gdy dzień się skończył (oznaczone jako nieudane).</summary>
        public int FailedInBag { get; }

        /// <summary>Ile brakowało do celu (nieodebrane + nieudane z torby).</summary>
        public int Undelivered => Goal > Delivered ? Goal - Delivered : 0;

        /// <summary>Czy cel dnia został osiągnięty.</summary>
        public bool GoalReached => Goal > 0 && Delivered >= Goal;

        public int Score { get; }

        /// <summary>Punkty za przesyłki wg priorytetu (70 / 100 / 150).</summary>
        public int BaseScore { get; }

        /// <summary>Premia za szybkość (0,25 pkt za każdą sekundę pozostałą przy dostawie).</summary>
        public int TimeBonus { get; }

        /// <summary>Premia za serię dostaw (25 pkt za każdą kolejną, maks. 150 za jedną dostawę).</summary>
        public int ComboBonus { get; }

        public int MaxCombo { get; }

        public int BestScore { get; }

        /// <summary>Czy ten dzień ustanowił nowy rekord.</summary>
        public bool NewBest { get; }

        public int Stars { get; }

        public float TimeLeft { get; }

        public float DayDuration { get; }
    }
}
