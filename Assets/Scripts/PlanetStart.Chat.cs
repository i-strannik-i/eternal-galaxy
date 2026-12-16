using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const string DialogueChannel = "dialogue";
        private const string ChatInput = "new-eden-chat-input";
        private const int ChatLimit = 240;
        private const int ChannelHistoryLimit = 160;
        private const float ChatWidth = 416f;
        private const float ChatHeight = 300f;
        private const float ChatContentX = 119f;
        private const float ChatDockButtonWidth = 94f;
        private int DockBadgesPerRow => HasPlanetCruise ? 2 : 3;
        private const float ChatHeaderHeight = 42f;
        private const float ChatBodyTop = 49f;
        private static readonly string[] ChatChannels = { DialogueChannel, "system", "local", "rookies" };
        private static readonly Color MessagePanel = new Color32(11, 24, 34, 249);
        private static readonly Color MessageCard = new Color32(25, 45, 59, 255);
        private static readonly Color MessageAccent = new Color32(117, 230, 209, 255);
        private static readonly Color MessageNew = new Color32(239, 191, 111, 255);
        private static readonly Color MessageMuted = new Color32(170, 192, 203, 255);

        private sealed class ChannelLine
        {
            public readonly ArrivalServer.ChatMessage Message;
            public readonly string Time;
            public bool Unread = true;
            public float HighlightUntil;

            public ChannelLine(ArrivalServer.ChatMessage message)
            {
                Message = message;
                DateTimeOffset sent = DateTimeOffset.TryParse(message.sentAt, out DateTimeOffset serverTime)
                    ? serverTime.ToLocalTime() : DateTimeOffset.Now;
                Time = sent.ToString("HH:mm");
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
            public ChannelLine Reveal;
            public string Draft = "";
            public string Status;
            public ArrivalServer.ChatDraft Pending;
        }

        private readonly ChannelView[] channelViews = { new(), new(), new(), new() };
        private ChannelView ActiveChannel => channelViews[chatChannel];
        private bool CanPostToChat => ChatChannels[chatChannel] is "local" or "rookies";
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
                float extraRow = (Mathf.Max(1, Mathf.CeilToInt(count / (float)DockBadgesPerRow)) - 1) * 31f;
                return new Rect(chatSafeBounds.xMin + 9f,
                    chatSafeBounds.yMax - (inAcademyFlight ? 43f : 128f) - extraRow,
                    113f + ChatDockButtonWidth * Mathf.Min(count, DockBadgesPerRow), 32f + extraRow);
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
            ChannelLine line = AppendChat(new ArrivalServer.ChatMessage
            {
                channel = DialogueChannel, author = author, text = message
            });
            if (!openConversation)
                return;
            SelectChatChannel(0);
            SetChatOpen(true);
            // Show the beginning of a briefing even if it is taller than the transcript.
            ActiveChannel.Reveal = line;
            ActiveChannel.Follow = false;
        }

        private ChannelLine AppendChat(ArrivalServer.ChatMessage message)
        {
            int index = Array.IndexOf(ChatChannels, message.channel);
            if (index < 0 || string.IsNullOrWhiteSpace(message.text))
                return null;
            ChannelView channel = channelViews[index];
            if (channel.Lines.Count >= ChannelHistoryLimit)
                channel.Lines.RemoveAt(0);
            var line = new ChannelLine(message);
            channel.Lines.Add(line);
            return line;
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
        }

        private void ReleaseChatInput()
        {
            chatScrollFinger = -1;
            chatTyping = false;
            if (chatKeyboard != null)
            {
                if (chatKeyboard.status != TouchScreenKeyboard.Status.Canceled)
                    ActiveChannel.Draft = chatKeyboard.text;
                chatKeyboard.active = false;
                chatKeyboard = null;
            }
            if (Event.current != null)
                GUI.FocusControl(null);
        }

        private void SetChatOpen(bool open)
        {
            chatOpen = open;
            if (open)
            {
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
            chatPreviewText ??= new GUIStyle(chatText) { wordWrap = false, alignment = TextAnchor.MiddleLeft };
            chatInputStyle ??= new GUIStyle(GUI.skin.textField) { fontSize = 17, richText = false };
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
            Rect open = new(dock.x, dock.yMax - 32f, 107, 32f);
            int unread = 0;
            foreach (ChannelView channel in channelViews)
                unread += channel.Unread;
            if (MessageButton(open, unread == 0 ? "Диалоги" : $"Диалоги · {UnreadText(unread)}"))
                SetChatOpen(true);

            int badge = 0;
            for (int i = 0; i < channelViews.Length; i++)
            {
                int count = channelViews[i].Unread;
                if (count == 0)
                    continue;
                float x = open.xMax + 6f + badge % DockBadgesPerRow * ChatDockButtonWidth;
                float y = open.y + 2f - badge / DockBadgesPerRow * 31f;
                if (MessageButton(new Rect(x, y, ChatDockButtonWidth - 5f, 28f),
                    $"{ChannelName(ChatChannels[i])} {UnreadText(count)}", small: true, accent: true))
                {
                    SelectChatChannel(i);
                    SetChatOpen(true);
                }
                badge++;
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
                Rect row = new(10, ChatBodyTop + 43f * i, ChatContentX - 24, 38);
                if (MessageButton(row, ChannelName(ChatChannels[i]), selected: i == chatChannel, small: true,
                    badge: unread > 0 ? UnreadText(unread) : null))
                    SelectChatChannel(i);
            }
            if (!ShowingConversation && MessageButton(new Rect(10, size.y - 42, ChatContentX - 24, 31), "Навигатор", small: true))
            {
                OpenEskin(EskinSection.Navigation);
                return;
            }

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
            float reserved = ShowingConversation ? ConversationActionsHeight() + 18f
                : CanPostToChat ? (string.IsNullOrEmpty(ActiveChannel.Status) ? 52f : 70f) : 11f;
            return new Rect(ChatContentX, ChatBodyTop, size.x - ChatContentX - 12f, size.y - ChatBodyTop - reserved);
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
            float revealAt = -1f;
            foreach (ChannelLine line in channel.Lines)
            {
                if (line == channel.Reveal)
                    revealAt = height;
                height += header + MeasureHudText(line.Message.text, contentWidth, chatText) + gap;
            }
            channel.ScrollLimit = Mathf.Max(0, height - viewport.height);
            if (revealAt >= 0f)
            {
                channel.Scroll = Mathf.Clamp(revealAt, 0f, channel.ScrollLimit);
                channel.Reveal = null;
            }
            else if (channel.Follow)
                channel.Scroll = channel.ScrollLimit;

            float previous = channel.Scroll;
            Vector2 scroll = GUI.BeginScrollView(viewport, new Vector2(0, Mathf.Clamp(previous, 0, channel.ScrollLimit)),
                new Rect(0, 0, width, height), false, height > viewport.height);
            channel.Scroll = scroll.y;
            float y = 0;
            foreach (ChannelLine line in channel.Lines)
            {
                float body = MeasureHudText(line.Message.text, contentWidth, chatText);
                float bottom = y + header + body;
                if (bottom >= scroll.y && y < scroll.y + viewport.height)
                {
                    NavigatorBox(new Rect(1, y + 1, width - 2, header + body + 3), MessageCard, 6);
                    if (line.Unread || Time.unscaledTime < line.HighlightUntil)
                        FillPanel(new Rect(2, y + 5, 2, header + body - 5), MessageNew);
                    GUI.Label(new Rect(10, y + 3, width - 67, 17), line.Message.author, chatSender);
                    GUI.Label(new Rect(width - 49, y + 3, 40, 17), line.Time, chatTime);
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
            if (!chatAvailable)
            {
                chatTyping = false;
                GUI.Label(new Rect(area.x, area.y, area.width, 30), "Подключитесь к серверу для чата.", chatSender);
                return;
            }

            bool mobile = Application.isMobilePlatform;
            var field = new Rect(area.x, area.y, area.width - (mobile ? 161 : 110), 34);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !chatSending;
            GUI.SetNextControlName(ChatInput);
            if (chatKeyboard == null)
                channel.Draft = GUI.TextField(field, channel.Draft, ChatLimit, chatInputStyle);
            else
                GUI.Label(field, channel.Draft, chatPreviewText);
            if (mobile && MessageButton(new Rect(field.xMax + 5, area.y, 45, 34), "Ввод", small: true))
                chatKeyboard = TouchScreenKeyboard.Open(channel.Draft, TouchScreenKeyboardType.Default,
                    false, false, false, false, "Сообщение", ChatLimit);
            chatTyping = chatKeyboard != null || GUI.GetNameOfFocusedControl() == ChatInput;
            bool submit = MessageButton(new Rect(area.xMax - 103, area.y, 103, 34), "Отправить", selected: true);
            Event input = Event.current;
            if (chatTyping && input.type == EventType.KeyDown && input.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
            {
                submit = true;
                input.Use();
            }
            GUI.enabled = enabled;
            if (submit && !chatSending && !string.IsNullOrWhiteSpace(channel.Draft))
                PostChatMessage();
            if (!string.IsNullOrEmpty(channel.Status))
                GUI.Label(new Rect(area.x, area.y + 36, area.width, 17), channel.Status, chatSender);
        }

        private void PostChatMessage()
        {
            ChannelView view = ActiveChannel;
            string text = view.Draft.Trim();
            string channel = ChatChannels[chatChannel];
            if (view.Pending == null || view.Pending.text != text)
                view.Pending = new ArrivalServer.ChatDraft { channel = channel, text = text, clientId = Guid.NewGuid().ToString("D") };
            chatSending = true;
            view.Status = null;
            StartCoroutine(ArrivalServer.SendChat(worldCharacterId, view.Pending, error =>
            {
                chatSending = false;
                view.Status = error;
                if (error == null)
                {
                    if (view.Draft.Trim() == text)
                        view.Draft = "";
                    view.Pending = null;
                    view.Follow = true;
                }
            }));
        }

        private bool MessageButton(Rect area, string title, bool selected = false, bool small = false,
            bool accent = false, string badge = null)
        {
            bool hover = GUI.enabled && area.Contains(Event.current.mousePosition);
            NavigatorBox(area, selected ? new Color32(41, 79, 84, 255) : hover ? new Color32(43, 69, 84, 255)
                : new Color32(28, 49, 64, 250), 7f);
            if (selected)
                FillPanel(new Rect(area.x + 2, area.y + 6, 2, area.height - 12), MessageAccent);
            chatButtonText.normal.textColor = !GUI.enabled ? MessageMuted : accent ? MessageNew : selected ? MessageAccent : NavigatorText;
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
            "local" => "Локальный",
            "rookies" => "Новички",
            _ => "Система"
        };
    }
}
