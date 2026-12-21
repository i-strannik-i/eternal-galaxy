using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const string DialogueChannel = "dialogue";
        private const string EskinDialogueChannel = "eskin";
        private const string ChatInput = "new-eden-chat-input";
        private const int ChatLimit = 240;
        private const int EskinChatLimit = 1000;
        private const float EskinActionRow = 35f;
        private const int ChannelHistoryLimit = 160;
        private const float ChatWidth = 416f;
        private const float ChatHeight = 474f;
        private const float ChatContentX = 119f;
        private const float ChatDockButtonWidth = 58f;
        private const float ChatDockButtonHeight = 32f;
        private const float ChatDockColumnStep = ChatDockButtonWidth + 6f;
        private const float ChatDockRowStep = ChatDockButtonHeight + 5f;
        private int DockBadgesPerRow => HasPlanetCruise ? 2 : 3;
        private const float ChatHeaderHeight = 42f;
        private const float ChatBodyTop = 49f;
        private static readonly string[] ChatChannels = { DialogueChannel, "system", "local", "rookies", EskinDialogueChannel };
        private static readonly Color MessagePanel = new Color32(11, 24, 34, 249);
        private static readonly Color MessageCard = new Color32(25, 45, 59, 255);
        private static readonly Color MessageAccent = new Color32(117, 230, 209, 255);
        private static readonly Color MessageNew = new Color32(239, 191, 111, 255);
        private static readonly Color MessageMuted = new Color32(170, 192, 203, 255);
        private enum ChatDockIcon { Chat, Mail, System, Local, Rookies }

        private sealed class ChannelLine
        {
            public readonly ArrivalServer.ChatMessage Message;
            public readonly DateTimeOffset Sent;
            public readonly string Time;
            public bool Unread = true;
            public float HighlightUntil;

            public ChannelLine(ArrivalServer.ChatMessage message)
            {
                Message = message;
                Sent = DateTimeOffset.TryParse(message.sentAt, out DateTimeOffset serverTime)
                    ? serverTime.ToLocalTime() : DateTimeOffset.Now;
                Time = Sent.ToString("dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        private sealed class ChannelView
        {
            public readonly List<ChannelLine> Lines = new();
            public int Unread
            {
                get
                {
                    int count = 0;
                    foreach (ChannelLine line in Lines)
                        if (line.Unread)
                            count++;
                    return count;
                }
            }
            public float Scroll;
            public float ScrollLimit;
            public bool Follow = true;
            public string Draft = "";
            public string Status;
            public ArrivalServer.ChatDraft Pending;
        }

        private readonly ChannelView[] channelViews = { new(), new(), new(), new(), new() };
        private ChannelView ActiveChannel => channelViews[chatChannel];
        private bool ChattingWithEskin => ChatChannels[chatChannel] == EskinDialogueChannel;
        private int ActiveChatLimit => ChattingWithEskin ? EskinChatLimit : ChatLimit;
        private bool HasEskinConfirmation =>
            eskinKernQuote is { } build && build.Character == worldCharacterId && build.Expires >= Time.unscaledTime
            || eskinSupplyQuote is { } supply && supply.Character == worldCharacterId && supply.Expires >= Time.unscaledTime;
        private float EskinActionsHeight => !ChattingWithEskin ? 0f
            : HasEskinConfirmation ? EskinActionRow
            : eskinKernSupply is { } supply ? (supply.Elsewhere ? 2f : 1f) * EskinActionRow
            : eskinKernTaskId != null ? EskinActionRow : 0f;
        private bool CanPostToChat => ChattingWithEskin || ChatChannels[chatChannel] is "local" or "rookies";
        private EskinTopic eskinTopic;
        private string eskinDialogueCharacter;
        private bool ShowingConversation => ChatChannels[chatChannel] == DialogueChannel
            && (activeDialogue != null || edenOpen != null);
        private string chatStream;
        private long chatAfter;
        private int? heliosPlayers;
        private string lastChatObjective;
        private bool chatOpen;
        private bool chatTyping;
        private bool chatAvailable;
        private bool chatSending;
        private int chatChannel = 1;
        private int chatScrollFinger = -1;
        private Rect chatSafeBounds = new(3, 3, 994, 474);
        private Rect ChatHitArea => chatOpen ? chatPlacement.Area : ChatDockArea;
        private Rect ChatDockArea
        {
            get
            {
                int count = UnreadChannelCount();
                float extraRow = (Mathf.Max(1, Mathf.CeilToInt(count / (float)DockBadgesPerRow)) - 1) * ChatDockRowStep;
                return new Rect(chatSafeBounds.xMin + 9f,
                    chatSafeBounds.yMax - ChatDockButtonHeight - 11f - extraRow,
                    ChatDockButtonWidth + ChatDockColumnStep * Mathf.Min(count, DockBadgesPerRow), ChatDockButtonHeight + extraRow);
            }
        }
        private GUIStyle chatText, chatSender, chatTitle, chatTime, chatPreviewText, chatInputStyle, chatButtonText, chatBadge;
        private TouchScreenKeyboard chatKeyboard;

        private int UnreadChannelCount()
        {
            int count = 0;
            foreach (ChannelView channel in channelViews)
                if (channel.Unread > 0)
                    count++;
            return count;
        }

        private void BeginWorldChat()
        {
            AddSystemLine(string.IsNullOrEmpty(worldCharacterId) ? "Новая Эдем · локальная игра" : "Вы прибыли на Новую Эдем.");
            if (!string.IsNullOrEmpty(worldCharacterId))
                StartCoroutine(WatchColonyChat());
        }

        private IEnumerator WatchColonyChat()
        {
            var interval = new WaitForSecondsRealtime(2.5f);
            while (ArrivalServer.SignedIn)
            {
                yield return ArrivalServer.ReadChat(worldCharacterId, chatStream, chatAfter, ReadChatFeed);
                yield return interval;
            }
            chatAvailable = false;
            heliosPlayers = null;
        }

        private void ReadChatFeed(ArrivalServer.ChatFeed feed)
        {
            chatAvailable = feed != null;
            heliosPlayers = feed?.presence?.systemId == "HELIOS" ? feed.presence.players : null;
            if (feed == null)
                return;
            if (chatStream != feed.stream)
            {
                foreach (ChannelView channel in channelViews)
                    channel.Lines.RemoveAll(line => line.Message.id > 0);
                chatStream = feed.stream;
                chatAfter = 0;
            }
            if (feed.messages == null)
                return;
            foreach (ArrivalServer.ChatMessage message in feed.messages)
            {
                if (message == null || message.id <= chatAfter)
                    continue;
                AppendChat(message);
                chatAfter = message.id;
            }
        }

        private void AddSystemLine(string message, string author = "Система") => AppendChat(new ArrivalServer.ChatMessage
        {
            channel = "system", author = author, text = message
        });

        private void AddDialogueLine(string author, string message, bool openConversation = false)
        {
            AppendChat(new ArrivalServer.ChatMessage
            {
                channel = DialogueChannel, author = author, text = message
            });
            if (!openConversation)
                return;
            SelectChatChannel(0);
            SetChatOpen(true);
            ActiveChannel.Follow = true;
        }

        private void AppendChat(ArrivalServer.ChatMessage message)
        {
            int index = Array.IndexOf(ChatChannels, message.channel);
            if (index < 0 || string.IsNullOrWhiteSpace(message.text))
                return;
            ChannelView channel = channelViews[index];
            var line = new ChannelLine(message);
            int previous = channel.Lines.FindLastIndex(existing => existing.Sent <= line.Sent);
            channel.Lines.Insert(previous + 1, line);
            if (channel.Lines.Count > ChannelHistoryLimit)
                channel.Lines.RemoveAt(0);
        }

        private void TickChat()
        {
            string instruction = quests.Instruction;
            if (instruction != lastChatObjective)
            {
                lastChatObjective = instruction;
                if (!string.IsNullOrEmpty(instruction))
                    AddSystemLine(instruction, "Задание");
            }

            if (chatKeyboard != null)
            {
                if (chatKeyboard.status != TouchScreenKeyboard.Status.Canceled)
                    ActiveChannel.Draft = chatKeyboard.text;
                if (chatKeyboard.status != TouchScreenKeyboard.Status.Visible)
                    chatKeyboard = null;
            }
            if (!chatOpen)
                return;
            if (chatKeyboard == null && Input.GetKeyDown(KeyCode.Escape))
            {
                SetChatOpen(false);
                return;
            }

            if (Input.touchCount == 0)
                chatScrollFinger = -1;
            Rect area = InterfaceArea(out float scale);
            Rect transcript = ChatTranscript(chatPlacement.Area.size);
            transcript.position += ChatHitArea.position;
            ChannelView channel = ActiveChannel;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && chatScrollFinger < 0 &&
                    transcript.Contains(InterfacePoint(touch.position, area, scale)))
                    chatScrollFinger = touch.fingerId;
                if (touch.fingerId != chatScrollFinger)
                    continue;
                if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
                    chatScrollFinger = -1;
                else if (touch.phase == TouchPhase.Moved)
                {
                    channel.Scroll = Mathf.Clamp(channel.Scroll + touch.deltaPosition.y / scale, 0, channel.ScrollLimit);
                    channel.Follow = channel.Scroll >= channel.ScrollLimit - 4f;
                }
            }
        }

        private void SelectChatChannel(int channel)
        {
            if (channel == chatChannel)
                return;
            ReleaseChatInput();
            chatChannel = channel;
            if (ChattingWithEskin)
                PrepareEskinDialogue();
        }

        private void ReleaseChatInput()
        {
            chatScrollFinger = -1;
            chatTyping = false;
            TouchScreenKeyboard keyboard = chatKeyboard;
            chatKeyboard = null;
            if (keyboard != null)
            {
                if (keyboard.status != TouchScreenKeyboard.Status.Canceled)
                    ActiveChannel.Draft = keyboard.text;
                keyboard.active = false;
            }
            if (Event.current != null)
                GUI.FocusControl(null);
        }

        private void SetChatOpen(bool open)
        {
            chatOpen = open;
            if (open)
            {
                ActiveChannel.Follow = true;
                edenMapOpen = false;
                ClosePlanetMap();
                return;
            }
            ReleaseChatInput();
            CloseActiveConversation();
        }

        private void CloseActiveConversation()
        {
            activeDialogue = null;
            dialogueSpeaker = null;
            edenOpen = null;
        }

        private void EnsureMessageStyles()
        {
            chatText ??= new GUIStyle(dialogueText)
                { fontSize = 17, richText = false, alignment = TextAnchor.UpperLeft, wordWrap = true, clipping = TextClipping.Clip };
            chatSender ??= new GUIStyle(hudSmall) { fontSize = 13, richText = false, wordWrap = false, clipping = TextClipping.Clip };
            chatTitle ??= NavigatorStyle(17, NavigatorText, TextAnchor.MiddleLeft, FontStyle.Bold);
            chatTime ??= NavigatorStyle(11, MessageMuted, TextAnchor.MiddleRight);
            chatPreviewText ??= new GUIStyle(chatText) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            chatInputStyle ??= new GUIStyle(GUI.skin.textArea) { fontSize = 17, richText = false, wordWrap = true };
            chatButtonText ??= NavigatorStyle(14, NavigatorText, TextAnchor.MiddleCenter, FontStyle.Bold);
            chatBadge ??= NavigatorStyle(11, MessagePanel, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void DrawWorldChat()
        {
            EnsureMessageStyles();
            if (!chatOpen)
            {
                DrawChatDock();
                return;
            }

            Rect panel = chatPlacement.Area;
            chatPlacement.Drag(new Rect(panel.x, panel.y, panel.width - 44f, ChatHeaderHeight));
            GUI.BeginGroup(chatPlacement.Area);
            DrawChatContents();
            GUI.EndGroup();
        }

        private void DrawChatDock()
        {
            Rect dock = ChatDockArea;
            Rect open = new(dock.x, dock.yMax - ChatDockButtonHeight, ChatDockButtonWidth, ChatDockButtonHeight);
            int unread = 0;
            foreach (ChannelView channel in channelViews)
                unread += channel.Unread;
            if (ChatDockButton(open, ChatDockIcon.Chat, "Диалоги", unread))
                SetChatOpen(true);

            int badge = 0;
            for (int i = 0; i < channelViews.Length; i++)
            {
                int count = channelViews[i].Unread;
                if (count == 0)
                    continue;
                float x = open.x + (1 + badge % DockBadgesPerRow) * ChatDockColumnStep;
                float y = open.y - badge / DockBadgesPerRow * ChatDockRowStep;
                string channel = ChatChannels[i];
                ChatDockIcon icon = channel switch
                {
                    DialogueChannel or EskinDialogueChannel => ChatDockIcon.Mail,
                    "local" => ChatDockIcon.Local,
                    "rookies" => ChatDockIcon.Rookies,
                    _ => ChatDockIcon.System
                };
                if (ChatDockButton(new Rect(x, y, ChatDockButtonWidth, ChatDockButtonHeight),
                    icon, ChannelName(channel), count))
                {
                    SelectChatChannel(i);
                    SetChatOpen(true);
                }
                badge++;
            }
        }

        private bool ChatDockButton(Rect area, ChatDockIcon icon, string title, int unread)
        {
            bool hover = GUI.enabled && !Application.isMobilePlatform && area.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                NavigatorBox(area, hover ? new Color32(43, 69, 84, 255) : new Color32(21, 40, 52, 235), 7f);
                var center = new Vector2(unread > 0 ? area.x + 16f : area.center.x, area.center.y);
                DrawChatDockIcon(center, icon, unread > 0 && icon != ChatDockIcon.Chat ? MessageNew : MessageAccent);
                if (unread > 0)
                {
                    var mark = new Rect(area.xMax - 28f, area.center.y - 8.5f, 23f, 17f);
                    NavigatorBox(mark, MessageNew, 5f);
                    GUI.Label(mark, UnreadText(unread), chatBadge);
                }
                if (hover)
                {
                    var content = new GUIContent(title);
                    float width = Mathf.Ceil(chatSender.CalcSize(content).x) + 16f;
                    float x = Mathf.Clamp(area.center.x - width * .5f, chatSafeBounds.xMin, chatSafeBounds.xMax - width);
                    var tooltip = new Rect(x, area.yMin - 29f, width, 24f);
                    NavigatorBox(tooltip, MessagePanel, 5f);
                    tooltip.xMin += 8f;
                    GUI.Label(tooltip, content, chatSender);
                }
            }
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private static void DrawChatDockIcon(Vector2 center, ChatDockIcon icon, Color color)
        {
            void Stroke(float x1, float y1, float x2, float y2) =>
                DrawCompassLine(center + new Vector2(x1, y1), center + new Vector2(x2, y2), 1.65f, color);

            switch (icon)
            {
                case ChatDockIcon.Chat:
                    Stroke(-9, -6, 9, -6); Stroke(9, -6, 9, 5); Stroke(9, 5, -2, 5);
                    Stroke(-2, 5, -7, 9); Stroke(-7, 9, -7, 5); Stroke(-7, 5, -9, 5); Stroke(-9, 5, -9, -6);
                    NavigatorDisc(center + Vector2.left * 4f, 1f, color);
                    NavigatorDisc(center, 1f, color);
                    NavigatorDisc(center + Vector2.right * 4f, 1f, color);
                    break;
                case ChatDockIcon.Mail:
                    Stroke(-9, -6, 9, -6); Stroke(9, -6, 9, 6); Stroke(9, 6, -9, 6); Stroke(-9, 6, -9, -6);
                    Stroke(-9, -5, 0, 1); Stroke(0, 1, 9, -5);
                    break;
                case ChatDockIcon.System:
                    Stroke(-8, 5, 8, 5); Stroke(-8, 5, -5, 2); Stroke(8, 5, 5, 2);
                    Stroke(-5, 2, -5, -3); Stroke(5, 2, 5, -3);
                    Stroke(-5, -3, -3, -6); Stroke(5, -3, 3, -6); Stroke(-3, -6, 3, -6);
                    Stroke(0, -6, 0, -8); Stroke(-1.5f, 8, 1.5f, 8);
                    break;
                case ChatDockIcon.Local:
                    NavigatorDisc(center + new Vector2(5f, -4f), 3f, color);
                    NavigatorBox(new Rect(center.x + 3f, center.y + 1f, 7f, 6f), color, 2.5f);
                    NavigatorDisc(center + new Vector2(-4f, -4f), 3.5f, color);
                    NavigatorBox(new Rect(center.x - 10f, center.y + 1f, 11f, 7f), color, 3f);
                    break;
                case ChatDockIcon.Rookies:
                    Stroke(-10, -2, 0, -7); Stroke(0, -7, 10, -2); Stroke(10, -2, 0, 3); Stroke(0, 3, -10, -2);
                    Stroke(-5, 1, -5, 5); Stroke(-5, 5, 0, 7); Stroke(0, 7, 5, 5); Stroke(5, 5, 5, 1);
                    Stroke(10, -2, 10, 4);
                    break;
            }
        }

        private void DrawChatContents()
        {
            Vector2 size = chatPlacement.Area.size;
            NavigatorBox(new Rect(Vector2.zero, size), MessagePanel, 12f);
            NavigatorBox(new Rect(4, 4, ChatContentX - 11, size.y - 8), new Color32(20, 37, 49, 255), 9f);
            FillPanel(new Rect(ChatContentX, ChatHeaderHeight, size.x - ChatContentX - 12, 1), HudRule);
            GUI.Label(new Rect(15, 5, ChatContentX - 24, 30), "Связь", chatTitle);

            bool portrait = ShowingConversation &&
                (dialogueSpeaker != null && residents.ContainsKey(dialogueSpeaker) ||
                    edenOpen != null && residents.ContainsKey(edenOpen.Anchor));
            float titleX = ChatContentX;
            if (portrait)
            {
                DrawPortraitFrame(new Rect(titleX, 7, 28, 28));
                titleX += 36;
            }
            string header = ShowingConversation ? ConversationHeading() : ChannelName(ChatChannels[chatChannel]);
            GUI.Label(new Rect(titleX, 5, size.x - titleX - 47, 31), header, chatTitle);
            if (MessageButton(new Rect(size.x - 39, 7, 28, 28), "×"))
            {
                SetChatOpen(false);
                return;
            }

            for (int i = 0; i < ChatChannels.Length; i++)
            {
                int unread = channelViews[i].Unread;
                Rect row = new(10, ChatBodyTop + 40f * i, ChatContentX - 24, 36);
                if (MessageButton(row, ChannelName(ChatChannels[i]), selected: i == chatChannel, small: true,
                    badge: unread > 0 ? UnreadText(unread) : null))
                    SelectChatChannel(i);
            }
            if (!ShowingConversation && MessageButton(new Rect(10, size.y - 42, ChatContentX - 24, 31), "Навигатор", small: true))
            {
                OpenEskin(EskinSection.Navigation);
                return;
            }

            if (ChattingWithEskin)
                PrepareEskinDialogue();
            Rect transcript = ChatTranscript(size);
            DrawChatTimeline(transcript);
            if (ShowingConversation)
                DrawConversationActions(new Rect(transcript.x, transcript.yMax + 9f, transcript.width,
                    size.y - transcript.yMax - 18f));
            else if (CanPostToChat)
                DrawChatComposer(new Rect(transcript.x, transcript.yMax + 7f, transcript.width,
                    size.y - transcript.yMax - 13f));
        }

        private Rect ChatTranscript(Vector2 size)
        {
            float width = size.x - ChatContentX - 12f;
            float reserved = ShowingConversation ? ConversationActionsHeight(width) + 18f
                : CanPostToChat ? (string.IsNullOrEmpty(ActiveChannel.Status) ? 108f : 128f) : 11f;
            reserved += EskinActionsHeight;
            return new Rect(ChatContentX, ChatBodyTop, width, size.y - ChatBodyTop - reserved);
        }

        private void DrawChatTimeline(Rect viewport)
        {
            ChannelView channel = ActiveChannel;
            float width = viewport.width - 18f;
            if (channel.Lines.Count == 0)
            {
                channel.Scroll = channel.ScrollLimit = 0f;
                GUI.Label(new Rect(viewport.x + 5, viewport.y + 8, width - 5, 28), "Сообщений пока нет", chatText);
                return;
            }

            const float header = 23f;
            const float gap = 9f;
            float contentWidth = width - 22f;
            float height = 0f;
            foreach (ChannelLine line in channel.Lines)
                height += header + MeasureHudText(line.Message.text, contentWidth, chatText) + gap;
            channel.ScrollLimit = Mathf.Max(0, height - viewport.height);
            if (channel.Follow)
                channel.Scroll = channel.ScrollLimit;

            float previous = channel.Scroll;
            Vector2 scroll = GUI.BeginScrollView(viewport, new Vector2(0, Mathf.Clamp(previous, 0, channel.ScrollLimit)),
                new Rect(0, 0, width, Mathf.Max(height, viewport.height)), false, height > viewport.height);
            channel.Scroll = scroll.y;
            float y = Mathf.Max(0, viewport.height - height);
            foreach (ChannelLine line in channel.Lines)
            {
                float body = MeasureHudText(line.Message.text, contentWidth, chatText);
                float bottom = y + header + body;
                if (bottom >= scroll.y && y < scroll.y + viewport.height)
                {
                    NavigatorBox(new Rect(1, y + 1, width - 2, header + body + 3), MessageCard, 6);
                    if (line.Unread || Time.unscaledTime < line.HighlightUntil)
                        FillPanel(new Rect(2, y + 5, 2, header + body - 5), MessageNew);
                    GUI.Label(new Rect(10, y + 3, width - 129, 17), line.Message.author, chatSender);
                    GUI.Label(new Rect(width - 115, y + 3, 106, 17), line.Time, chatTime);
                    GUI.Label(new Rect(10, y + header, contentWidth, body), line.Message.text, chatText);
                    if (line.Unread && Event.current.type == EventType.Repaint && bottom <= scroll.y + viewport.height &&
                        bottom >= scroll.y + 6f)
                    {
                        line.Unread = false;
                        line.HighlightUntil = Time.unscaledTime + 2.5f;
                    }
                }
                y = bottom + gap;
            }
            GUI.EndScrollView();
            if (!Mathf.Approximately(previous, scroll.y))
                channel.Follow = scroll.y >= channel.ScrollLimit - 4f;

            if (channel.Unread > 0 && channel.Scroll < channel.ScrollLimit - 5f &&
                MessageButton(new Rect(viewport.xMax - 126, viewport.yMax - 31, 108, 27), "К новым ↓", small: true))
                channel.Follow = true;
        }

        private void DrawChatComposer(Rect area)
        {
            ChannelView channel = ActiveChannel;
            if (!ChattingWithEskin && !chatAvailable)
            {
                chatTyping = false;
                GUI.Label(new Rect(area.x, area.y, area.width, 30), "Подключитесь к серверу для чата.", chatSender);
                return;
            }

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !chatSending;
            float actionHeight = EskinActionsHeight;
            if (actionHeight > 0f)
            {
                if (DrawEskinChatActions(new Rect(area.x, area.y, area.width, actionHeight)))
                {
                    GUI.enabled = enabled;
                    return;
                }
                area.yMin += actionHeight;
            }

            bool mobile = Application.isMobilePlatform;
            var field = new Rect(area.x, area.y, area.width, 56);
            float buttonsY = field.yMax + 3f;
            GUI.SetNextControlName(ChatInput);
            if (mobile)
            {
                string preview = string.IsNullOrEmpty(channel.Draft) ? "Нажмите, чтобы ввести сообщение" : channel.Draft;
                if (GUI.Button(field, preview, chatPreviewText) && chatKeyboard == null)
                    chatKeyboard = TouchScreenKeyboard.Open(channel.Draft, TouchScreenKeyboardType.Default,
                        false, true, false, false, ChattingWithEskin ? "Вопрос Эскину" : "Сообщение", ActiveChatLimit);
            }
            else
                channel.Draft = GUI.TextArea(field, channel.Draft, ActiveChatLimit, chatInputStyle);
            chatTyping = chatKeyboard != null || GUI.GetNameOfFocusedControl() == ChatInput;
            bool submit = MessageButton(new Rect(area.xMax - 110, buttonsY, 110, 31), "Отправить", selected: true);
            Event input = Event.current;
            if (chatTyping && input.control && input.type == EventType.KeyDown && input.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
            {
                submit = true;
                input.Use();
            }
            GUI.enabled = enabled;
            if (submit && !chatSending)
                PostChatMessage();
            if (!string.IsNullOrEmpty(channel.Status))
                GUI.Label(new Rect(area.x, buttonsY + 33, area.width, 19), channel.Status, chatSender);
        }

        private string TakeChatDraft()
        {
            ReleaseChatInput();
            string draft = ActiveChannel.Draft;
            ActiveChannel.Draft = "";
            return draft;
        }

        private void PostChatMessage()
        {
            ChannelView view = ActiveChannel;
            string draft = TakeChatDraft();
            string text = draft.Trim();
            if (text.Length == 0)
                return;
            view.Follow = true;

            string channel = ChatChannels[chatChannel];
            if (ChattingWithEskin)
            {
                SendEskinRequest(text);
                return;
            }
            if (view.Pending == null || view.Pending.text != text)
                view.Pending = new ArrivalServer.ChatDraft { channel = channel, text = text, clientId = Guid.NewGuid().ToString("D") };
            chatSending = true;
            view.Status = null;
            StartCoroutine(ArrivalServer.SendChat(worldCharacterId, view.Pending, error =>
            {
                chatSending = false;
                view.Status = error;
                if (error == null)
                    view.Pending = null;
                else if (string.IsNullOrEmpty(view.Draft))
                    view.Draft = draft;
            }));
        }

        private bool DrawEskinChatActions(Rect area)
        {
            bool confirm = HasEskinConfirmation;
            const float rowHeight = EskinActionRow - 4f;
            if (!confirm && eskinKernSupply == null)
            {
                if (!MessageButton(new Rect(area.x, area.y, area.width, rowHeight), "Продолжить поручение", small: true))
                    return false;
                SendEskinRequest("Продолжи");
                return true;
            }

            float width = (area.width - 6f) * .5f;
            var left = new Rect(area.x, area.y, width, rowHeight);
            var right = new Rect(left.xMax + 6f, area.y, width, rowHeight);
            if (MessageButton(left, confirm ? "Подтвердить" : "Купить недостающее", selected: true, small: true))
            {
                SendEskinRequest(confirm ? "Подтверждаю" : "Купи недостающее");
                return true;
            }
            if (MessageButton(right, confirm ? "Отмена" : "Изготовить детали", small: true))
            {
                SendEskinRequest(confirm ? "Отмена" : "Изготовь недостающие детали");
                return true;
            }
            if (!confirm && eskinKernSupply is { Elsewhere: true }
                && MessageButton(new Rect(area.x, area.y + EskinActionRow, area.width, rowHeight),
                    "Склады и доставка", small: true))
            {
                SendEskinRequest("Доставка недостающих деталей");
                return true;
            }
            return false;
        }

        private void SendEskinRequest(string text)
        {
            ActiveChannel.Follow = true;
            AppendEskinLine("Вы", text);
            StartCoroutine(AnswerEskin(text));
        }

        private const string EskinHelp = "Спроси, что делать дальше, где оформить разрешение на добычу, "
            + "сколько у тебя кредитов или чем закончилось последнее поручение. Можно также поручить покупку чертежа и постройку «Керна».";
        private const string KernBlueprintId = "BP_INDUSTRIAL_KERN";
        private (string Character, string OfferId, long Price, float Expires)? eskinKernQuote;
        private (ArrivalServer.ShipyardBlueprint Plan, string Site, string Location, bool Elsewhere)? eskinKernSupply;
        private string eskinKernTaskId;
        private (string Character, ArrivalServer.GoodsPurchaseLine[] Lines, float Expires)? eskinSupplyQuote;

        private void PrepareEskinDialogue()
        {
            ChannelView view = ActiveChannel;
            if (eskinDialogueCharacter != worldCharacterId)
            {
                eskinDialogueCharacter = worldCharacterId;
                eskinTopic = EskinTopic.Unknown;
                eskinKernQuote = null;
                eskinSupplyQuote = null;
                eskinKernSupply = null;
                eskinKernTaskId = null;
                view.Lines.Clear();
                if (ArrivalServer.SignedIn && !string.IsNullOrEmpty(worldCharacterId))
                    StartCoroutine(LoadEskinTaskShortcut(worldCharacterId));
                view.Draft = "";
                view.Status = null;
                view.Follow = true;
            }
            if (view.Lines.Count == 0)
                AppendEskinLine("Эскин", EskinHelp);
        }

        private IEnumerator LoadEskinTaskShortcut(string character)
        {
            yield return ArrivalServer.ReadEskinKernTask(character, false, (task, _) =>
            {
                if (character == worldCharacterId && eskinKernTaskId == null)
                    eskinKernTaskId = task?.taskId;
            });
        }

        private void AppendEskinLine(string author, string text) => AppendChat(new ArrivalServer.ChatMessage
        {
            channel = EskinDialogueChannel, author = author, text = text, sentAt = DateTimeOffset.UtcNow.ToString("O")
        });

        private IEnumerator AnswerEskin(string question)
        {
            string character = worldCharacterId;
            EskinTopic topic = EskinDialogueIntent.Classify(question, eskinTopic);
            if (topic is not (EskinTopic.Unknown or EskinTopic.Help or EskinTopic.Confirm or EskinTopic.Cancel
                or EskinTopic.KernSupplyBuy or EskinTopic.KernSupplyCraft or EskinTopic.KernSupplyTransport
                or EskinTopic.KernResume))
                eskinTopic = topic;
            string answer;
            switch (topic)
            {
                case EskinTopic.KernResume:
                    eskinKernQuote = null;
                    eskinSupplyQuote = null;
                    eskinKernSupply = null;
                    chatSending = true;
                    yield return ResumeEskinKern(character, false);
                    chatSending = false;
                    yield break;
                case EskinTopic.KernSupplyBuy:
                    eskinKernQuote = null;
                    eskinSupplyQuote = null;
                    chatSending = true;
                    yield return PlanEskinSupplyPurchase(character);
                    chatSending = false;
                    yield break;
                case EskinTopic.KernSupplyCraft:
                    eskinKernQuote = null;
                    eskinSupplyQuote = null;
                    if (eskinKernSupply is { } supply && ArrivalServer.SignedIn)
                    {
                        AppendEskinLine("Эскин", "Открываю список «Керна». Выбери «Изготовить» напротив нужной детали.");
                        OpenEskin(EskinSection.Production);
                        eskinProductionTaskId = eskinKernTaskId;
                        shipyardIndustryOpen = recipeMissingOpen = false;
                        shipyardMissingOpen = true;
                        shipyardMissingScroll = Vector2.zero;
                        SelectShipyardPlan(supply.Plan);
                        yield break;
                    }
                    answer = "Сначала попроси «Проверь Керн», чтобы я определил недостающие детали.";
                    break;
                case EskinTopic.KernSupplyTransport:
                    if (eskinKernSupply is { Elsewhere: true } && ArrivalServer.SignedIn)
                    {
                        eskinSupplyQuote = null;
                        AppendEskinLine("Эскин", "Часть деталей есть или продаётся на других складах. Открываю маршруты грузоперевозок. Сначала проверь доступный маршрут и корабль.");
                        OpenEskin(EskinSection.Contracts);
                        yield break;
                    }
                    answer = "Пока нет подтверждённого запаса или лотов на других складах для этой постройки.";
                    break;
                case EskinTopic.Confirm when eskinSupplyQuote is { } purchase:
                    eskinSupplyQuote = null;
                    ConfirmEskinSupplyPurchase(character, purchase);
                    yield break;
                case EskinTopic.KernBuild:
                case EskinTopic.Confirm:
                    var quote = eskinKernQuote;
                    eskinKernQuote = null;
                    eskinSupplyQuote = null;
                    eskinKernSupply = null;
                    chatSending = true;
                    if (topic == EskinTopic.KernBuild)
                        yield return ResumeEskinKern(character, true);
                    else
                        yield return PlanEskinKern(character, true, quote);
                    chatSending = false;
                    yield break;
                case EskinTopic.Cancel:
                    eskinKernQuote = null;
                    eskinSupplyQuote = null;
                    answer = "Подтверждение сброшено.";
                    break;
                case EskinTopic.Objective:
                    answer = string.IsNullOrWhiteSpace(CampaignInstruction)
                        ? "Сейчас нет активной подсказки. Открой «Задания», чтобы проверить, что доступно."
                        : CampaignInstruction;
                    break;
                case EskinTopic.Map:
                    answer = "Открой «Навигатор» под списком диалогов. На карте можно выбрать цель, и маршрут появится в мире.";
                    break;
                case EskinTopic.Permit:
                case EskinTopic.Balance:
                    answer = "Данные профиля сейчас недоступны. Подключись к серверу и спроси меня ещё раз.";
                    if (ArrivalServer.SignedIn && !string.IsNullOrEmpty(character))
                    {
                        chatSending = true;
                        yield return ArrivalServer.Eden(character, null, (state, _) =>
                        {
                            if (state == null)
                                return;
                            answer = topic == EskinTopic.Balance
                                ? $"У тебя {state.credits} кр."
                                : state.permit ? $"Разрешение уже получено. Остаток дневной квоты — {state.remainingQuota} PU."
                                : $"Разрешение выдаёт Ная в Земельном бюро Стартовой долины. Стоимость — {state.permitFee} кр. "
                                    + "Маршрут можно открыть в разделе «Наземная добыча».";
                        });
                        chatSending = false;
                    }
                    break;
                case EskinTopic.Assign:
                    answer = "Открой «Контракты» → «Поручения агентам». Выбери покупку или наземную добычу, "
                        + "затем проверь условия и подтверди поручение.";
                    break;
                case EskinTopic.Orders:
                    answer = "Сейчас не могу проверить поручения. Подключись к серверу и спроси меня ещё раз.";
                    if (ArrivalServer.SignedIn && !string.IsNullOrEmpty(character))
                    {
                        chatSending = true;
                        yield return ArrivalServer.ReadEskinAgents(character, snapshot =>
                        {
                            if (snapshot == null)
                                return;
                            var orders = snapshot.orders;
                            if (orders == null || orders.Length == 0)
                            {
                                answer = "Поручений пока нет. Их можно выдавать через «Контракты» → «Поручения агентам».";
                                return;
                            }
                            var order = orders[0];
                            string name = order.command?.action == "TRADE_BUY"
                                ? "Покупка лота" : order.miningCrew?.name ?? "Наземная добыча";
                            answer = order.state switch
                            {
                                "QUEUED" => $"{name} · поручение в очереди на исполнение.",
                                "FAILED" => $"{name} · {AgentError(order.error)}",
                                "COMPLETED" when order.receipt != null =>
                                    $"{name} · {order.receipt.itemName} × {order.receipt.quantity}. "
                                    + $"Выдача — {MarketLocation(order.receipt.locationId) ?? order.receipt.locationId}."
                                    + (order.receipt.spentCredits > 0 ? $" Расход — {order.receipt.spentCredits} кр." : ""),
                                _ => $"{name} · итог пока недоступен."
                            };
                        });
                        chatSending = false;
                    }
                    break;
                default:
                    answer = topic == EskinTopic.Help ? EskinHelp : "Уточни, пожалуйста, что тебе нужно. " + EskinHelp;
                    break;
            }
            if (character == worldCharacterId)
                AppendEskinLine("Эскин", answer);
        }

        private IEnumerator ResumeEskinKern(string character, bool start)
        {
            if (!ArrivalServer.SignedIn || string.IsNullOrEmpty(character))
            {
                AppendEskinLine("Эскин", "Подключись к серверу, чтобы сохранить или продолжить поручение.");
                yield break;
            }
            ArrivalServer.EskinKernTask task = null;
            long code = 0;
            yield return ArrivalServer.ReadEskinKernTask(character, start, (result, status) =>
            {
                task = result;
                code = status;
            });
            if (character != worldCharacterId)
                yield break;
            if (task == null)
            {
                if (start && code == 404)
                {
                    AppendEskinLine("Эскин", "На этом сервере поручение доступно только до выхода из игры.");
                    yield return PlanEskinKern(character, false, null);
                }
                else
                    AppendEskinLine("Эскин", "Не могу прочитать сохранённое поручение. Проверь связь и попробуй снова.");
                yield break;
            }
            if (string.IsNullOrEmpty(task.taskId))
            {
                AppendEskinLine("Эскин", "Активного поручения о «Керне» пока нет. Скажи «Построй Керн».");
                yield break;
            }
            eskinKernTaskId = task.taskId;
            eskinTopic = EskinTopic.KernBuild;

            RefreshEskinMarket();
            if (pendingMarketAction != null)
            {
                if (marketSending || pendingMarketAction.request.eskinKernTaskId != task.taskId)
                {
                    AppendEskinLine("Эскин", "Есть рыночная операция без подтверждения. Сначала проверь её в разделе «Рынок».");
                    yield break;
                }
                string failure = null;
                yield return CommitEskinMarket(character, pendingMarketAction, error => failure = error);
                if (character != worldCharacterId)
                    yield break;
                if (failure != null)
                    AppendEskinLine("Эскин", failure);
                if (pendingMarketAction != null)
                    yield break;
                yield return ArrivalServer.ReadEskinKernTask(character, false, (result, _) => task = result);
                if (character != worldCharacterId)
                    yield break;
                if (task == null)
                {
                    AppendEskinLine("Эскин", "Не удалось обновить поручение. Скажи «Продолжи» ещё раз.");
                    yield break;
                }
            }

            if (task.lastStep is { } step)
            {
                string completed = step.kind switch
                {
                    "BLUEPRINT_PURCHASE" => $"Куплен чертёж за {step.spentCredits:N0} кр.",
                    "MATERIALS_PURCHASE" => $"Куплены детали за {step.spentCredits:N0} кр.",
                    "COMPONENT_ORDER" => "Передан заказ на " + string.Join(", ",
                        (step.items ?? Array.Empty<ArrivalServer.EskinKernItem>())
                        .Select(item => $"{ShipyardItemName(item.itemId)} × {item.quantity:N0}")) + ". "
                        + (task.lastStepState == "COMPLETED" ? "Детали готовы." : "Статус есть в разделе «Производство»."),
                    "SHIP_ORDER" => "Заказ на корабль принят верфью.",
                    _ => null
                };
                if (completed != null)
                    AppendEskinLine("Эскин", completed);
            }

            switch (task.state)
            {
                case "COMPLETED":
                    AppendEskinLine("Эскин", "«Керн» зарегистрирован. Открой «Имущество», чтобы найти корабль.");
                    yield break;
                case "BUILDING":
                    AppendEskinLine("Эскин", $"Верфь выполняет заказ. Прогресс {task.completedTicks:N0} из {task.workTicks:N0} тактов.");
                    yield break;
                case "BUILD_BLOCKED":
                case "SHIPYARD_BLOCKED":
                    AppendEskinLine("Эскин", EskinKernBlocker(task.reason));
                    yield break;
            }
            yield return PlanEskinKern(character, false, null);
        }

        private static string EskinKernBlocker(string reason) => reason switch
        {
            "production-site-unconfigured" => "Верфь «Керна» не настроена.",
            "production-shift-unavailable" or "shift-unavailable" => "Рабочая смена на верфи ещё не началась.",
            "production-equipment-unavailable" or "equipment-unavailable" => "Оборудование верфи недоступно.",
            _ => "Верфь приостановила работу. Проверь состояние заказа в разделе «Производство»."
        };

        private IEnumerator PlanEskinKern(string character, bool confirmed,
            (string Character, string OfferId, long Price, float Expires)? quote)
        {
            void Say(string text)
            {
                if (character == worldCharacterId)
                    AppendEskinLine("Эскин", text);
            }

            if (!ArrivalServer.SignedIn || string.IsNullOrEmpty(character))
            {
                Say("Подключись к серверу. Мне нужны данные рынка и верфи.");
                yield break;
            }
            if (confirmed && (!quote.HasValue || quote.Value.Character != character || Time.unscaledTime > quote.Value.Expires))
            {
                Say("Нет действующего подтверждения. Попроси меня проверить покупку и постройку «Керна» ещё раз.");
                yield break;
            }

            RefreshEskinMarket();
            if (pendingMarketAction != null)
            {
                Say("На рынке есть операция без подтверждения. Сначала проверь её в Эскине.");
                yield break;
            }

            ArrivalServer.ShipyardCatalog catalog = null;
            ArrivalServer.ShipyardOrder[] orders = null;
            ArrivalServer.ShipyardBlueprint[] blueprints = null;
            string ordersError = null;
            yield return ArrivalServer.ReadShipyardList<ArrivalServer.ShipyardOrder>(character, "orders", (value, error) =>
            {
                orders = value;
                ordersError = error;
            });
            if (orders == null)
            {
                Say("Не удалось проверить заказы верфи. " + ordersError);
                yield break;
            }
            if (orders.Any(order => order.blueprintId == KernBlueprintId &&
                order.state is "MATERIALS_RESERVED" or "IN_PROGRESS" or "BLOCKED" or "COMPLETED" or "REGISTERED"))
            {
                Say("Заказ на «Керн» уже существует. Проверь его состояние в разделе «Производство».");
                yield break;
            }
            yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardCatalog>(character, "catalog", (value, _) => catalog = value);
            yield return ArrivalServer.ReadShipyardList<ArrivalServer.ShipyardBlueprint>(character, "blueprints", (value, _) => blueprints = value);
            ArrivalServer.MarketSnapshot market = null;
            yield return ArrivalServer.ReadMarket(character, (value, _) => market = value);
            if (character != worldCharacterId)
                yield break;
            var design = catalog?.blueprints?.FirstOrDefault(item => item.blueprintId == KernBlueprintId);
            if (design?.inputs == null || blueprints == null || market?.holdings == null)
            {
                Say("Не удалось получить чертёж, склад или доступную площадку «Керна».");
                yield break;
            }

            var plan = blueprints.FirstOrDefault(item => item.blueprintId == KernBlueprintId
                && item.version == design.version && item.state == "AVAILABLE");
            if (plan == null)
            {
                var offer = market.offers?.Where(item => item.itemKey == $"{KernBlueprintId}@{design.version}" && item.canBuy
                    && item.quantity > 0 && (!confirmed || item.id == quote.Value.OfferId))
                    .OrderBy(item => item.priceCredits).FirstOrDefault();
                if (offer == null)
                {
                    Say("Подходящего предложения на чертёж «Керна» сейчас нет.");
                    yield break;
                }
                if (market.credits < offer.priceCredits)
                {
                    Say($"Чертёж стоит {offer.priceCredits:N0} кр., на счёте {market.credits:N0} кр.");
                    yield break;
                }
                if (!confirmed)
                {
                    string location = catalog.sites?.FirstOrDefault(site => site.siteId == design.siteId)?.inputLocationId;
                    string check = location == null ? "Верфь не настроена."
                        : KernMissing(design, market, location);
                    eskinKernQuote = (character, offer.id, offer.priceCredits, Time.unscaledTime + 120f);
                    Say($"Чертёж «Керна» стоит {offer.priceCredits:N0} кр. {check} "
                        + "Напиши «подтверждаю», чтобы купить чертёж и передать его верфи, если она готова и материалы доступны.");
                    yield break;
                }
                if (offer.priceCredits > quote.Value.Price)
                {
                    Say("Цена выросла. Попроси проверить покупку повторно.");
                    yield break;
                }
                if (!market.goodsCartSupported)
                {
                    Say("Для покупки из диалога требуется обновление сервера. Чертёж можно выбрать на рынке.");
                    yield break;
                }

                bool bought = false;
                string outcome = null;
                string route = offer.source == "NPC_BLUEPRINT" ? "ship-production/offers/purchase"
                    : $"ship-production/listings/{offer.id}/purchase";
                QueueMarketAction(route, new ArrivalServer.MarketRequest
                {
                    offerId = offer.id, maxPriceCredits = quote.Value.Price, eskinKernTaskId = eskinKernTaskId
                }, error => { outcome = error; bought = true; });
                yield return new WaitUntil(() => bought || character != worldCharacterId);
                if (character != worldCharacterId)
                    yield break;
                if (outcome != null)
                {
                    Say(outcome);
                    yield break;
                }
                Say("Чертёж куплен. Проверяю верфь и комплектующие.");
                yield return ArrivalServer.ReadShipyardList<ArrivalServer.ShipyardBlueprint>(character, "blueprints", (value, _) => blueprints = value);
                plan = blueprints?.FirstOrDefault(item => item.blueprintId == KernBlueprintId
                    && item.version == design.version && item.state == "AVAILABLE");
            }

            if (plan == null || character != worldCharacterId)
            {
                Say("Не удалось подтвердить наличие чертежа после покупки. Проверь раздел «Производство».");
                yield break;
            }
            ArrivalServer.ShipyardPreview preview = null;
            yield return ReadEskinBuildPreview(character, plan, design.siteId, value => preview = value);
            if (character != worldCharacterId)
                yield break;
            if (preview?.shortfalls is { Length: > 0 })
            {
                string location = catalog.sites?.FirstOrDefault(site => site.siteId == design.siteId)?.inputLocationId;
                var missingItems = preview.shortfalls.Select(row => row.input.itemId).ToHashSet();
                bool elsewhere = location != null && (market.holdings.Any(stock => stock.quantity > 0
                    && stock.locationId != location && missingItems.Contains(stock.itemKey))
                    || (market.offers ?? Array.Empty<ArrivalServer.MarketOffer>()).Any(offer =>
                        offer.canBuy && offer.quantity > 0 && offer.locationId != null && offer.locationId != location
                        && missingItems.Contains(offer.itemKey)));
                eskinKernSupply = (plan, design.siteId, location, elsewhere);
                Say("Чертёж «Керна» уже есть. На складе верфи не хватает: " + string.Join(", ", preview.shortfalls.Select(row =>
                    $"{ShipyardItemName(row.input.itemId)} {Mathf.Max(0, row.input.quantity - row.available):N0} {row.input.unit}"
                    + (row.definitionConflict ? " (конфликт запаса)" : "")))
                    + ". Выбери покупку или открой изготовление деталей.");
                yield break;
            }
            if (preview == null || preview.error != null || preview.shortfalls == null)
            {
                Say(EskinKernBlocker(preview?.error));
                yield break;
            }
            if (!confirmed)
            {
                eskinKernQuote = (character, null, 0, Time.unscaledTime + 120f);
                Say("Чертёж, комплектующие и верфь доступны. Напиши «подтверждаю», чтобы зарезервировать комплектующие и запустить заказ.");
                yield break;
            }
            if (character != worldCharacterId)
                yield break;

            QueueMarketAction("ship-production/orders", new ArrivalServer.MarketRequest
            {
                blueprintInstanceId = plan.blueprintInstanceId, siteId = design.siteId, eskinKernTaskId = eskinKernTaskId
            }, error => Say(error ?? "Заказ на «Керн» принят верфью. Следи за ним в разделе «Производство»."));
        }

        private static IEnumerator ReadEskinBuildPreview(string character, ArrivalServer.ShipyardBlueprint plan,
            string site, Action<ArrivalServer.ShipyardPreview> complete)
        {
            string query = $"preview?blueprintId={Uri.EscapeDataString(plan.blueprintInstanceId)}&siteId={Uri.EscapeDataString(site)}";
            return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardPreview>(character, query, (value, _) => complete(value), preview: true);
        }

        private IEnumerator PlanEskinSupplyPurchase(string character)
        {
            void Say(string text)
            {
                if (character == worldCharacterId)
                    AppendEskinLine("Эскин", text);
            }

            if (eskinKernSupply is not { } supply || !ArrivalServer.SignedIn)
            {
                Say("Сначала попроси «Проверь Керн», чтобы я определил недостающие детали.");
                yield break;
            }
            if (string.IsNullOrEmpty(supply.Location))
            {
                Say("Верфь не сообщила склад для комплектующих. Открой «Изготовить детали», чтобы проверить производство.");
                yield break;
            }

            ArrivalServer.ShipyardPreview preview = null;
            yield return ReadEskinBuildPreview(character, supply.Plan, supply.Site, value => preview = value);
            if (preview?.shortfalls == null)
            {
                Say("Не удалось обновить остатки по чертежу. Попроси «Проверь Керн» ещё раз.");
                yield break;
            }
            if (preview.shortfalls.Length == 0)
            {
                Say("Теперь деталей хватает. Проверяю, можно ли запустить постройку.");
                eskinKernSupply = null;
                yield return PlanEskinKern(character, false, null);
                yield break;
            }

            ArrivalServer.MarketSnapshot market = null;
            yield return ArrivalServer.ReadMarket(character, (value, _) => market = value);
            if (character != worldCharacterId)
                yield break;
            if (market?.goodsCartSupported != true)
            {
                Say("Рынок не подтвердил возможность покупки. Попробуй ещё раз или открой изготовление деталей.");
                yield break;
            }
            var (rows, lines, total) = QuoteProductionCart(market, preview.shortfalls.Select(row =>
                (row.input.itemId, PurchaseQuantity(row.input.quantity - (decimal)row.available), row.definitionConflict)),
                supply.Location);
            if (lines.Length == 0)
            {
                Say("На складе верфи сейчас нет подходящих лотов. Нажми «Изготовить детали», чтобы открыть список с действиями по каждой позиции.");
                yield break;
            }
            if (lines.Length > 100)
            {
                Say("В расчёте больше 100 лотов. Открой список деталей, чтобы купить их по отдельности.");
                yield break;
            }
            string items = string.Join(", ", rows.Where(row => row.Available > 0)
                .Select(row => $"{row.Name} × {row.Available:N0}"));
            int unavailable = rows.Count(row => row.Available < row.Needed);
            string remaining = unavailable > 0
                ? $" После покупки дефицит сохранится в {unavailable} поз." : "";
            if (total > market.credits)
            {
                Say($"Доступно к покупке: {items}. Нужно {total:N0} кр., на счёте {market.credits:N0} кр.{remaining}");
                yield break;
            }
            eskinSupplyQuote = (character, lines, Time.unscaledTime + 120f);
            Say($"Могу купить: {items}. Стоимость {total:N0} кр.{remaining} Подтверди покупку.");
        }

        private void ConfirmEskinSupplyPurchase(string character,
            (string Character, ArrivalServer.GoodsPurchaseLine[] Lines, float Expires) quote)
        {
            if (quote.Character != character || Time.unscaledTime > quote.Expires || !ArrivalServer.SignedIn)
            {
                AppendEskinLine("Эскин", "Расчёт устарел. Нажми «Купить недостающее» ещё раз.");
                return;
            }

            RefreshEskinMarket();
            QueueMarketAction(GoodsCartRoute, new ArrivalServer.MarketRequest
            {
                lines = quote.Lines, eskinKernTaskId = eskinKernTaskId
            }, error =>
            {
                if (character != worldCharacterId)
                    return;
                AppendEskinLine("Эскин", error ?? "Покупка выполнена. Проверяю оставшиеся детали.");
                if (error == null && !chatSending && eskinTopic == EskinTopic.KernBuild)
                    StartCoroutine(AnswerEskin("Проверь Керн"));
            });
        }

        private string KernMissing(ArrivalServer.ShipyardDesign design, ArrivalServer.MarketSnapshot market, string location)
        {
            var missing = design.inputs.Select(input => (Input: input, Count: input.quantity - market.holdings
                .Where(stock => stock.locationId == location && stock.itemKey == input.itemId)
                .Sum(stock => (long)stock.quantity))).Where(row => row.Count > 0).ToArray();
            return missing.Length == 0 ? "По остаткам комплектующих хватает."
                : "На складе верфи не хватает: " + string.Join(", ", missing.Select(row =>
                    $"{ShipyardItemName(row.Input.itemId)} {row.Count:N0} {row.Input.unit}")) + ".";
        }

        private bool MessageButton(Rect area, string title, bool selected = false, bool small = false, string badge = null)
        {
            bool hover = GUI.enabled && area.Contains(Event.current.mousePosition);
            NavigatorBox(area, selected ? new Color32(41, 79, 84, 255) : hover ? new Color32(43, 69, 84, 255)
                : new Color32(28, 49, 64, 250), 7f);
            if (selected)
                FillPanel(new Rect(area.x + 2, area.y + 6, 2, area.height - 12), MessageAccent);
            chatButtonText.normal.textColor = !GUI.enabled ? MessageMuted : selected ? MessageAccent : NavigatorText;
            chatButtonText.fontSize = small ? badge == null ? 12 : 11 : 14;
            Rect label = area;
            if (badge != null)
            {
                label.width -= 27f;
                Rect mark = new(area.xMax - 25, area.center.y - 10, 23, 20);
                NavigatorBox(mark, MessageNew, 6f);
                GUI.Label(mark, badge, chatBadge);
            }
            GUI.Label(label, title, chatButtonText);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private static string UnreadText(int unread) => unread > 99 ? "99+" : unread.ToString();

        private static string ChannelName(string id) => id switch
        {
            DialogueChannel => "Диалоги",
            EskinDialogueChannel => "Эскин",
            "local" => "Локальный",
            "rookies" => "Новички",
            _ => "Система"
        };
    }
}
