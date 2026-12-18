using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const string SpaceportId = "spaceport";
        private static readonly Vector3 SpaceportSite = new(17f, 0.14f, -13.6f);
        private static readonly Vector2 SpaceportFoundation = new(15.7f, 10.1f);
        private static readonly Vector3 SpaceportArrival = new Vector3(12.8f, 0.18f, -16.7f);
        private static readonly Vector3 SpaceportPad = new Vector3(17.8f, 0.93f, -13.6f);

        private void BuildSpaceport(Transform outpost)
        {
            Transform port = Building(outpost, "Космопорт Новой Эдем", SpaceportSite);
            Part(port, PrimitiveType.Cube, new Vector3(0, -0.07f, 0),
                new Vector3(SpaceportFoundation.x, 0.19f, SpaceportFoundation.y),
                Alloy, true, concreteTexture, 0.48f);
            Panel(port, new Vector3(0.7f, 0.03f, 0), new Vector3(9.4f, 0.08f, 8.6f), Frame);
            Panel(port, new Vector3(0.8f, 0.09f, 0f), new Vector3(0.15f, 0.024f, 6.4f), Ceramic);
            for (int side = -1; side <= 1; side += 2)
            for (int step = -2; step <= 2; step++)
                Panel(port, new Vector3(0.8f + side * 4.2f, 0.13f, step * 1.77f),
                    new Vector3(0.48f, 0.065f, 0.24f), Aqua, glow: 0.92f);
            Panel(port, new Vector3(-5.4f, 1.61f, 0.7f), new Vector3(0.28f, 3.2f, 0.28f), Alloy);
            Panel(port, new Vector3(-5.4f, 3.24f, 0.45f), new Vector3(4.7f, 0.25f, 1.85f), Ceramic);
            Panel(port, new Vector3(-5.4f, 2.92f, 0f), new Vector3(4.3f, 0.54f, 0.18f), Frame);
            AddFacilitySign(port, new Vector3(-5.4f, 3.01f, -0.13f), "КОСМОПОРТ", Aqua);
            for (int i = 0; i < 3; i++)
                AddCargoCrate(port, new Vector3(5.5f, 0.06f, -2.35f + i * 1.18f), 90);
            AddEdenSite(port, SpaceportArrival - port.position, SpaceportId, "Космопорт", "Рэй · диспетчер космопорта",
                "Первый «Керн», рейсы между городами и станциями. Учебный «Кадет» выдаётся в Академии ВКС.",
                false, Alloy);
            AddEdenRoad(outpost, new Vector2(3.2f, -15.75f), new Vector2(11.9f, -15.75f));
        }

        private void DrawSpaceport(Rect area)
        {
            if (DrawHudButton(new Rect(area.x, area.y, area.width, 34), "Терминал «Керна»", true))
                OpenKernDispatcher();
            if (AcademyProgressBusy)
                return;

            var course = new Rect(area.x, area.y + 41, area.width, 34);
            if (quests.CadetReturnDue)
            {
                if (DrawHudButton(course, "Сдать учебный «Кадет» Рэю", true))
                {
                    int previousProgress = quests.Progress;
                    quests.ReturnCadet();
                    SaveQuestProgress(previousProgress);
                    AddSystemLine("Рэй · диспетчер: «Кадет» принят. Курс Академии ВКС закрыт.");
                }
                return;
            }

            if (quests.CadetReturned)
            {
                if (firstContractReward > 0 && firstContract == null)
                {
                    if (!firstContractBusy && DrawHudButton(course, $"Доставить пакет Льву · {firstContractReward} кр.", true))
                        ActOnFirstContract(false);
                }
                else if (FirstContractInProgress)
                    GUI.Label(course, "Пакет выдан. Получатель — терминал Льва.", dialogueText);
                else if (DrawHudButton(course, "Свободный учебный вылет · 0 кр."))
                    StartAcademyFlight(true);
            }
            else if (quests.VisitAcademy || quests.AcademyEnrolled)
                GUI.Label(course, "Курс пилота · инструктор Тая в Академии ВКС", dialogueText);
        }

        private void ArriveAtSpaceport()
        {
            walker.enabled = false;
            walker.transform.position = SpaceportArrival;
            walker.enabled = true;
            fallSpeed = 0f;
            cameraYaw = 20f;
            actorYaw = cameraYaw + 180f;
            cameraTilt = 0f;
        }
    }
}
