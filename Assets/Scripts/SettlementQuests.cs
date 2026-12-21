namespace EternalGalaxy
{
    internal sealed class SettlementQuests
    {
        public enum Place { Mira, Relay, Lev, SampleOne, SampleTwo, SampleThree, Medic }
        public enum Mission { FirstSignal, FieldSamples }
        public enum MissionStatus { Locked, Available, Active, Completed }
        private enum Stage
        {
            MeetMira, CheckRelay, ReportMira, MeetLev, Collect, ReportLev, VisitAcademy, Enrolled,
            LaunchPassed, GatesPassed, DockPassed, FreightPassed, SurveyPassed, PilotQualified, CadetReturned
        }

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
        public bool AcademyEnrolled => stage >= Stage.Enrolled;
        public bool VisitAcademy => stage == Stage.VisitAcademy;
        public int LessonsPassed => stage < Stage.Enrolled ? 0
            : System.Math.Min((int)stage - (int)Stage.Enrolled, (int)Stage.SurveyPassed - (int)Stage.Enrolled);
        public bool AcademyDebriefDue => stage == Stage.SurveyPassed;
        public bool CadetReturnDue => stage == Stage.PilotQualified;
        public bool CadetReturned => stage == Stage.CadetReturned;

        public string Title => stage >= Stage.VisitAcademy ? "Академия ВКС"
            : MissionTitle(stage <= Stage.ReportMira ? Mission.FirstSignal : Mission.FieldSamples);

        public static string MissionTitle(Mission mission) => mission == Mission.FirstSignal ? "Первый сигнал" : "Полевые образцы";

        public MissionStatus Status(Mission mission) => mission == Mission.FirstSignal ? stage switch
        {
            Stage.MeetMira => MissionStatus.Available,
            Stage.CheckRelay or Stage.ReportMira => MissionStatus.Active,
            _ => MissionStatus.Completed
        } : stage switch
        {
            Stage.MeetLev => MissionStatus.Available,
            Stage.Collect or Stage.ReportLev => MissionStatus.Active,
            >= Stage.VisitAcademy => MissionStatus.Completed,
            _ => MissionStatus.Locked
        };

        public int Progress => (int)stage * 8 + samples;

        public void Restore(int progress)
        {
            if (progress < 0 || progress > (int)Stage.CadetReturned * 8 + 7)
                return;
            Stage savedStage = (Stage)(progress / 8);
            int savedSamples = progress % 8;
            if ((savedStage < Stage.Collect && savedSamples != 0) ||
                (savedStage == Stage.Collect && savedSamples == 7) ||
                (savedStage > Stage.Collect && savedSamples != 7))
                return;
            stage = savedStage;
            samples = savedSamples;
        }

        public string Instruction => stage switch
        {
            Stage.MeetMira => "Поговорите с Мирой у площадки прибытия",
            Stage.CheckRelay => "Включите ретранслятор на площади",
            Stage.ReportMira => "Сообщите Мире, что сигнал восстановлен",
            Stage.MeetLev => "Найдите Льва у мастерской",
            Stage.Collect => $"Соберите образцы у заводи · {SampleCount}/3",
            Stage.ReportLev => "Передайте образцы Льву",
            Stage.VisitAcademy => "Посетите Академию ВКС и поговорите с Таей",
            Stage.SurveyPassed => "Вернитесь в Академию на итоговый разбор у Таи",
            Stage.PilotQualified => "Сдайте учебный «Кадет» Рэю в космопорту",
            _ => "Курс завершён. Учебный «Кадет» сдан."
        };

        public bool IsObjective(Place place) => stage switch
        {
            Stage.MeetMira or Stage.ReportMira => place == Place.Mira,
            Stage.CheckRelay => place == Place.Relay,
            Stage.MeetLev or Stage.ReportLev => place == Place.Lev,
            Stage.Collect => SampleIndex(place) >= 0 && !HasSample(place),
            _ => false
        };

        public bool Available(Place place) => place == Place.Medic || IsObjective(place);

        public bool HasSample(Place place)
        {
            int index = SampleIndex(place);
            return index >= 0 && (samples & (1 << index)) != 0;
        }

        public Dialogue Open(Place place)
        {
            if (!Available(place))
                return null;

            switch (place)
            {
                case Place.Mira:
                    if (stage == Stage.MeetMira)
                        return Advance("Мира · диспетчер",
                            "Добро пожаловать на Новую Эдем. Ретранслятор на площади замолчал. Включи его и возвращайся.",
                            "Взяться", Stage.CheckRelay);
                    return Advance("Мира · диспетчер",
                        "Сигнал чистый. Теперь Лев сможет сверить данные по заводи. Загляни к нему в мастерскую.",
                        "Я поговорю с ним", Stage.MeetLev);
                case Place.Relay:
                    return Advance("Ретранслятор",
                        "Резервное питание включено. EGO подтверждает связь с поселением.",
                        "Подтвердить сигнал", Stage.ReportMira);
                case Place.Lev:
                    if (stage == Stage.MeetLev)
                        return Advance("Лев · техник",
                            "Собери три образца синих растений у заводи. Я проверю, можно ли выращивать их рядом с колонией.",
                            "Взять контейнеры", Stage.Collect);
                    return Advance("Лев · техник",
                        "Все три на месте. Запишу результаты. Для первого выхода ты отлично справился. Теперь тебе стоит получить допуск пилота. Найди Таю в Академии ВКС — она расскажет, как начать обучение.",
                        "Передать образцы и отправиться в Академию", Stage.VisitAcademy);
                case Place.Medic:
                    return new Dialogue("Ада · медик",
                        "Это медпункт. Если идёшь к заводи, держись тропы и обходи глубокую воду.", "Закрыть");
                default:
                    int index = SampleIndex(place);
                    samples |= 1 << index;
                    if (SampleCount == 3)
                        stage = Stage.ReportLev;
                    return null;
            }
        }

        public void EnrollInAcademy()
        {
            if (stage == Stage.VisitAcademy)
                stage = Stage.Enrolled;
        }

        public void RecordAcademyLesson(int completed)
        {
            if (stage >= Stage.Enrolled && stage < Stage.SurveyPassed && completed == LessonsPassed + 1)
                stage = (Stage)((int)stage + 1);
        }

        public void ConfirmAcademyDebrief()
        {
            if (AcademyDebriefDue)
                stage = Stage.PilotQualified;
        }

        public void ReturnCadet()
        {
            if (CadetReturnDue)
                stage = Stage.CadetReturned;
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
