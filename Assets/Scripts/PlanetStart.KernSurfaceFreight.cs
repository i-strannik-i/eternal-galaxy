using System;
using System.Linq;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private bool surfaceFreightPanel;
        private string surfaceItemId;
        private string surfaceQuantity = "1";

        private void DrawSurfaceFreightPanel()
        {
            DrawHudCard(new Rect(231, 43, 538, 371), Aqua);
            GUI.Label(new Rect(246, 57, 387, 34), "Керн · перевозка товара", dialogueTitle);
            if (DrawHudButton(new Rect(651, 57, 101, 34), "Назад"))
                surfaceFreightPanel = false;
            if (kernState == null)
                return;
            if (kernState.trip?.Active == true)
            {
                if (DrawHudButton(new Rect(246, 118, 506, 42), "Камера грузового рейса", true))
                    FollowKernJourney();
                return;
            }
            if (kernState.trip is { status: "BLOCKED", freight: not null })
            {
                GUI.Label(new Rect(246, 105, 506, 63), $"Грузовой рейс остановлен · {kernState.trip.freight.error}", dialogueText);
                return;
            }
            GUI.Label(new Rect(246, 102, 506, 30), $"Склад отправления · {KernPlace(kernState.locationId)}", dialogueText);

            var stock = kernState.surfaceStock ?? Array.Empty<KernSurfaceStock>();
            if (stock.Length == 0)
            {
                GUI.Label(new Rect(246, 151, 506, 58), "Здесь нет доступного товара для трюма «Керна».", dialogueText);
                if (!kernBusy && DrawHudButton(new Rect(246, 225, 228, 37), "Обновить склад"))
                    StartCoroutine(KernRequest(null));
                return;
            }
            var destinations = kernCities.Where(city => city.id != kernState.locationId).ToArray();
            if (destinations.Length == 0)
                return;
            int cityIndex = Math.Max(0, Array.FindIndex(destinations, city => city.id == kernDestination));
            var city = destinations[cityIndex];
            if (DrawHudButton(new Rect(246, 139, 506, 38), $"Назначение · {city.displayName}  ›"))
                city = destinations[(cityIndex + 1) % destinations.Length];
            kernDestination = city.id;

            int itemIndex = Math.Max(0, Array.FindIndex(stock, item => item.itemId == surfaceItemId));
            var item = stock[itemIndex];
            if (DrawHudButton(new Rect(246, 184, 506, 38), $"{item.name} · до {item.available} {item.unit}  ›"))
                item = stock[(itemIndex + 1) % stock.Length];
            surfaceItemId = item.itemId;
            GUI.Label(new Rect(246, 232, 335, 30), $"Количество, {item.unit}", dialogueText);
            surfaceQuantity = GUI.TextField(new Rect(583, 232, 169, 30), surfaceQuantity, 9);
            bool valid = int.TryParse(surfaceQuantity, out int quantity) && quantity > 0 && quantity <= item.available;
            GUI.Label(new Rect(246, 272, 506, 26), "Погрузка → перелёт → посадка → разгрузка", hudCaption);
            bool previous = GUI.enabled;
            GUI.enabled = previous && !kernBusy && valid && kernState.shipStatus == "OPERATIONAL";
            if (DrawHudButton(new Rect(246, 307, 506, 42), "Отправить грузовой рейс", true))
                DispatchSurfaceFreight(item.itemId, quantity);
            GUI.enabled = previous;
            if (kernError != null)
                GUI.Label(new Rect(246, 355, 506, 41), KernErrorText(kernError), hudSmall);
        }

        private void DispatchSurfaceFreight(string itemId, int quantity)
        {
            if (pendingKernDispatch == null || pendingKernDispatch.destination != kernDestination
                || pendingKernDispatch.itemId != itemId || pendingKernDispatch.quantity != quantity)
                pendingKernDispatch = new ArrivalServer.KernDispatch
                {
                    requestId = Guid.NewGuid().ToString("D"), destination = kernDestination,
                    itemId = itemId, quantity = quantity
                };
            StartCoroutine(KernRequest("dispatch", pendingKernDispatch));
        }
    }
}
