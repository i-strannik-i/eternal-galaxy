using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace EternalGalaxy
{
    internal enum EskinTopic { Unknown, Help, Objective, Permit, Orders, Assign, Balance, Map, KernBuild, KernResume, KernSupplyBuy, KernSupplyCraft, KernSupplyTransport, Confirm, Cancel }

    internal static class EskinDialogueIntent
    {
        private static readonly Regex Token = new("[а-яa-z0-9]+", RegexOptions.CultureInvariant);

        internal static EskinTopic Classify(string text, EskinTopic previous)
        {
            string query = text.Trim().ToLowerInvariant().Replace('ё', 'е');
            string[] words = Token.Matches(query).Cast<Match>().Select(match => match.Value).ToArray();
            bool Word(string value) => Array.IndexOf(words, value) >= 0;
            bool Stem(string prefix) => words.Any(word => word.StartsWith(prefix, StringComparison.Ordinal));

            if (words.Length <= 2 && (Word("подтверждаю") || Word("подтверди")))
                return EskinTopic.Confirm;
            if (words.Length <= 2 && (Word("отмена") || Word("отмени")))
                return EskinTopic.Cancel;
            if (Word("продолжи") || Word("возобнови")
                || Stem("керн") && (Stem("статус") || Word("готов") || Word("готово")))
                return EskinTopic.KernResume;
            bool shortage = Stem("недост") || Word("не") && Stem("достающ") || Stem("нехвата");
            if (shortage && (Stem("куп") || Stem("закуп")))
                return EskinTopic.KernSupplyBuy;
            if (shortage && (Stem("перевез") || Stem("достав") || Stem("перемест")))
                return EskinTopic.KernSupplyTransport;
            if (shortage && (Stem("изготов") || Stem("произвед") || Stem("сдела") || Stem("сделай")))
                return EskinTopic.KernSupplyCraft;
            if (Stem("керн") && (Stem("куп") || Stem("изготов") || Stem("постро") || Stem("собер") || Stem("провер")))
                return EskinTopic.KernBuild;

            if (Stem("разрешен") || Stem("лиценз") || Stem("пропуск") || Stem("земельн") || Word("ная") || Word("бюро"))
                return EskinTopic.Permit;
            if (Stem("наня") || Word("найми") || Word("поручи") || Word("закажи")
                || Word("как") && Stem("отправ"))
                return EskinTopic.Assign;
            if (Stem("поручен") || Stem("бригад") || Stem("квитанц")
                || Word("что") && Stem("добыч") || Stem("руд") && Stem("достав"))
                return EskinTopic.Orders;
            if (Stem("баланс") || Stem("деньг") || Stem("кредит") || Stem("средств") || Word("счете")
                || Word("сколько") && Word("меня"))
                return EskinTopic.Balance;
            if (Stem("карт") || Stem("навигатор") || Stem("маршрут"))
                return EskinTopic.Map;

            bool objective = Stem("задан") || Word("цель") || Word("цели")
                || Word("что") && (Stem("дела") || Word("дальше"))
                || Word("куда") && (Stem("идт") || Stem("лет"))
                || Word("чего") && Stem("нача") || Word("первый") && Word("шаг");
            if (objective)
                return EskinTopic.Objective;

            bool followUp = Word("сколько") || Word("когда") || Word("где") || Word("почему") || Word("уже")
                || Word("туда") && (Word("как") || Stem("добра"));
            if (followUp && (words.Length <= 2 || Word("туда") || words.FirstOrDefault() == "а"))
                return previous;
            if (Stem("привет") || Stem("здравствуй") || Stem("помо") || Word("что") && Stem("уме"))
                return EskinTopic.Help;
            return EskinTopic.Unknown;
        }
    }
}
