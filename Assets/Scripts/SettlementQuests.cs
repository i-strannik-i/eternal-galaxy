namespace EternalGalaxy
{
    internal sealed class SettlementQuests
    {
        public enum Place { Mira, Relay, Lev, SampleOne, SampleTwo, SampleThree, Medic }
        private enum Stage { MeetMira, CheckRelay, ReportMira, MeetLev, Collect, ReportLev, Complete }

        private Stage stage;
        private int samples;

        internal sealed class Dialogue
        {
            public readonly string Name;
            public readonly string Text;
            public readonly string Action;
            private readonly System.Action confirm;

            public Dialogue(string name, string text, string action, System.Action confirm = null)
            {
                Name = name;
                Text = text;
                Action = action;
                this.confirm = confirm;
            }

            public void Confirm() => confirm?.Invoke();
        }

        public int SampleCount => ((samples & 1) != 0 ? 1 : 0) + ((samples & 2) != 0 ? 1 : 0)
            + ((samples & 4) != 0 ? 1 : 0);
        public bool Collecting => stage == Stage.Collect;
        public bool Complete => stage == Stage.Complete;

        public string Title => stage <= Stage.ReportMira ? "Первый сигнал" : "Полевые образцы";

        public string Instruction => stage switch
        {
            Stage.MeetMira => "Поговорите с Мирой у площадки прибытия",
            Stage.CheckRelay => "Включите ретранслятор на площади",
            Stage.ReportMira => "Сообщите Мире, что сигнал восстановлен",
            Stage.MeetLev => "Найдите Льва у мастерской",
            Stage.Collect => $"Соберите образцы у заводи · {SampleCount}/3",
            Stage.ReportLev => "Передайте образцы Льву",
            _ => "Ретранслятор работает. Образцы переданы."
        };

        public bool IsObjective(Place place) => stage switch
        {
            Stage.MeetMira or Stage.ReportMira => place == Place.Mira,
            Stage.CheckRelay => place == Place.Relay,
            Stage.MeetLev or Stage.ReportLev => place == Place.Lev,
            Stage.Collect => SampleIndex(place) >= 0 && !HasSample(place),
            _ => false
        };

        public bool Available(Place place) => SampleIndex(place) < 0 || (Collecting && !HasSample(place));

        public bool HasSample(Place place)
        {
            int index = SampleIndex(place);
            return index >= 0 && (samples & (1 << index)) != 0;
        }

        public Dialogue Open(Place place)
        {
            switch (place)
            {
                case Place.Mira:
                    if (stage == Stage.MeetMira)
                        return Advance("Мира · диспетчер",
                            "Добро пожаловать на Новую Эдем. Ретранслятор на площади замолчал. Включи его и возвращайся.",
                            "Взяться", Stage.CheckRelay);
                    if (stage == Stage.ReportMira)
                        return Advance("Мира · диспетчер",
                            "Сигнал чистый. Теперь Лев сможет сверить данные по заводи. Загляни к нему в мастерскую.",
                            "Я поговорю с ним", Stage.MeetLev);
                    return new Dialogue("Мира · диспетчер", "Площадь прямо по дорожке. Мастерская — справа.", "Закрыть");
                case Place.Relay:
                    if (stage == Stage.CheckRelay)
                        return Advance("Ретранслятор",
                            "Резервное питание включено. EGO подтверждает связь с поселением.",
                            "Подтвердить сигнал", Stage.ReportMira);
                    return new Dialogue("Ретранслятор", "К обслуживанию допускает диспетчер Мира.", "Закрыть");
                case Place.Lev:
                    if (stage == Stage.MeetLev)
                        return Advance("Лев · техник",
                            "Собери три образца синих растений у заводи. Я проверю, можно ли выращивать их рядом с колонией.",
                            "Взять контейнеры", Stage.Collect);
                    if (stage == Stage.ReportLev)
                        return Advance("Лев · техник",
                            "Все три на месте. Запишу результаты и передам их в медпункт. Для первого выхода ты отлично справился.",
                            "Передать образцы", Stage.Complete);
                    return new Dialogue("Лев · техник", "Заходи, когда Мира восстановит связь.", "Закрыть");
                case Place.Medic:
                    return new Dialogue("Ада · медик",
                        "Это медпункт. Если идёшь к заводи, держись тропы и обходи глубокую воду.", "Закрыть");
                default:
                    int index = SampleIndex(place);
                    if (index < 0 || !Available(place))
                        return null;
                    samples |= 1 << index;
                    if (SampleCount == 3)
                        stage = Stage.ReportLev;
                    return null;
            }
        }

        private Dialogue Advance(string name, string text, string action, Stage next)
        {
            Stage expected = stage;
            return new Dialogue(name, text, action, () =>
            {
                if (stage == expected)
                    stage = next;
            });
        }

        private static int SampleIndex(Place place) => place >= Place.SampleOne && place <= Place.SampleThree
            ? (int)place - (int)Place.SampleOne : -1;
    }
}
