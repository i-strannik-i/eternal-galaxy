using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float ChatContentX = 139f;
        private const float ChatComposerY = 218f;
        private const float ChatHeaderButtonsWidth = 147f;
        private static readonly Rect ChatTimeline = new Rect(ChatContentX, 43, 298, 166);
        private Rect ChatHitArea => chatPlacement.Area;
        private static readonly string[] ChatChannels = { "system", "local", "rookies" };
        private const int ChatLimit = 240;
        private const string ChatInput = "new-eden-chat-input";
        private readonly List<ArrivalServer.ChatMessage> chatLog = new List<ArrivalServer.ChatMessage>();
        private string chatStream;
        private long chatAfter;
        private int? heliosPlayers;
        private string lastChatObjective;
        private string chatDraft = "";
        private string chatStatus;
        private ArrivalServer.ChatDraft pendingChat;
        private bool chatOpen;
        private bool chatTyping;
        private bool chatAvailable;
        private bool chatSending;
        private int chatChannel;
        private int chatScrollFinger = -1;
        private float chatScrollLimit;
        private Vector2 chatScroll;
        private bool chatFollow = true;
        private GUIStyle chatText;
        private GUIStyle chatSender;
        private GUIStyle chatPreviewText;
        private GUIStyle chatInputStyle;
        private TouchScreenKeyboard chatKeyboard;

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
                yield return ArrivalServer.ReadChat(worldCharacterId, chatStream, chatAfter, feed =>
                {
                    chatAvailable = feed != null;
                    heliosPlayers = feed?.presence?.systemId == "HELIOS" ? feed.presence.players : null;
                    if (feed == null)
                        return;
                    if (chatStream != feed.stream)
                    {
                        chatLog.RemoveAll(message => message.id > 0);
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
                });
                yield return interval;
            }
            chatAvailable = false;
            heliosPlayers = null;
        }

        private void AddSystemLine(string message, string author = "Система") => AppendChat(new ArrivalServer.ChatMessage
        {
            channel = "system", author = author, text = message
        });

        private void AppendChat(ArrivalServer.ChatMessage message)
        {
            if (chatLog.Count >= 160)
                chatLog.RemoveAt(0);
            chatLog.Add(message);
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
                    chatDraft = chatKeyboard.text;
                if (chatKeyboard.status != TouchScreenKeyboard.Status.Visible)
                    chatKeyboard = null;
            }
            if (!chatOpen)
                return;
            if (Input.touchCount == 0)
                chatScrollFinger = -1;
            Rect area = InterfaceArea(out float scale);
            var scrollArea = new Rect(ChatHitArea.position + ChatTimeline.position, ChatTimeline.size);
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && chatScrollFinger < 0 &&
                    scrollArea.Contains(InterfacePoint(touch.position, area, scale)))
                    chatScrollFinger = touch.fingerId;
                if (touch.fingerId != chatScrollFinger)
                    continue;
                if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
                    chatScrollFinger = -1;
                else if (touch.phase == TouchPhase.Moved)
                {
                    chatScroll.y = Mathf.Clamp(chatScroll.y + touch.deltaPosition.y / scale, 0, chatScrollLimit);
                    chatFollow = chatScroll.y >= chatScrollLimit - 4f;
                }
            }
        }

        private void SetChatOpen(bool open)
        {
            chatOpen = open;
            chatFollow = true;
            if (open)
                return;
            chatScrollFinger = -1;
            chatTyping = false;
            if (chatKeyboard != null)
                chatKeyboard.active = false;
            chatKeyboard = null;
            if (Event.current != null)
                GUI.FocusControl(null);
        }

        private void DrawWorldChat()
        {
            if (!chatOpen)
                return;
            chatText ??= new GUIStyle(dialogueText) { fontSize = 15, richText = false };
            chatSender ??= new GUIStyle(hudCaption) { fontSize = 13, richText = false, wordWrap = false };
            chatPreviewText ??= new GUIStyle(chatText) { wordWrap = false, clipping = TextClipping.Clip };
            chatInputStyle ??= new GUIStyle(GUI.skin.textField) { fontSize = 16, richText = false };
            Rect panel = chatPlacement.Area;
            chatPlacement.Drag(new Rect(panel.x, panel.y, panel.width - ChatHeaderButtonsWidth, 40));
            GUI.BeginGroup(chatPlacement.Area);
            DrawChatContents();
            GUI.EndGroup();
        }

        private void DrawChatContents()
        {
            Vector2 size = chatPlacement.Area.size;
            DrawHudCard(new Rect(Vector2.zero, size), Aqua);
            GUI.Label(new Rect(12, 6, 116, 30), "Каналы", dialogueTitle);
            GUI.Label(new Rect(ChatContentX, 6, 160, 30), ChannelName(ChatChannels[chatChannel]), dialogueTitle);
            if (DrawHudButton(new Rect(size.x - 39, 7, 27, 28), "×"))
            {
                SetChatOpen(false);
                return;
            }
            if (DrawHudButton(new Rect(size.x - 147, 7, 103, 28), "Навигатор"))
            {
                SetChatOpen(false);
                eskinOpen = true;
                return;
            }

            FillPanel(new Rect(ChatContentX - 8, 41, 1, size.y - 53), HudRule);
            for (int i = 0; i < ChatChannels.Length; i++)
                if (DrawHudButton(new Rect(11, 43 + 32 * i, 114, 28), ChannelName(ChatChannels[i]), i == chatChannel))
                {
                    chatChannel = i;
                    chatFollow = true;
                    chatTyping = false;
                    GUI.FocusControl(null);
                }

            DrawChatTimeline();
            DrawChatComposer();
        }

        private void DrawChatTimeline()
        {
            string channel = ChatChannels[chatChannel];
            float width = ChatTimeline.width - 18;
            float height = 0;
            foreach (ArrivalServer.ChatMessage entry in chatLog)
                if (chatChannel == 0 || entry.channel == channel)
                    height += 22 + MeasureHudText(entry.text, width, chatText);

            if (height <= 0f)
            {
                chatScrollLimit = 0;
                chatScroll = Vector2.zero;
                GUI.Label(new Rect(ChatTimeline.x + 5, ChatTimeline.y + 8, width, 28), "Сообщений пока нет", chatText);
                return;
            }

            chatScrollLimit = Mathf.Max(0, height - ChatTimeline.height);
            if (chatFollow)
                chatScroll.y = chatScrollLimit;
            float previous = chatScroll.y;
            chatScroll = GUI.BeginScrollView(ChatTimeline, chatScroll, new Rect(0, 0, width + 3, height));
            float y = 0;
            foreach (ArrivalServer.ChatMessage entry in chatLog)
            {
                if (chatChannel != 0 && entry.channel != channel)
                    continue;
                string sender = chatChannel == 0 && entry.channel != "system" ?
                    $"{ChannelName(entry.channel)} · {entry.author}" : entry.author;
                float textHeight = MeasureHudText(entry.text, width, chatText);
                GUI.Label(new Rect(0, y, width, 16), sender, chatSender);
                GUI.Label(new Rect(0, y + 16, width, textHeight), entry.text, chatText);
                y += textHeight + 22;
            }
            GUI.EndScrollView();
            if (!Mathf.Approximately(chatScroll.y, previous))
                chatFollow = chatScroll.y >= chatScrollLimit - 4f;
        }

        private void DrawChatComposer()
        {
            if (chatChannel == 0 || !chatAvailable)
            {
                chatTyping = false;
                GUI.Label(new Rect(ChatContentX, ChatComposerY, 298, 28), chatChannel == 0 ? "Общая лента колонии" :
                    "Подключитесь к серверу для чата.", chatSender);
                return;
            }

            bool mobile = Application.isMobilePlatform;
            var field = new Rect(ChatContentX, ChatComposerY, mobile ? 151 : 200, 28);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !chatSending;
            GUI.SetNextControlName(ChatInput);
            if (chatKeyboard == null)
                chatDraft = GUI.TextField(field, chatDraft, ChatLimit, chatInputStyle);
            else
                GUI.Label(field, chatDraft, chatPreviewText);
            if (mobile && DrawHudButton(new Rect(field.xMax + 5, ChatComposerY, 44, 28), "Ввод"))
            {
                chatKeyboard = TouchScreenKeyboard.Open(chatDraft, TouchScreenKeyboardType.Default,
                    false, false, false, false, "Сообщение", ChatLimit);
            }
            chatTyping = chatKeyboard != null || GUI.GetNameOfFocusedControl() == ChatInput;
            bool submit = DrawHudButton(new Rect(ChatContentX + 205, ChatComposerY, 93, 28), "Отправить", primary: true);
            Event input = Event.current;
            if (chatTyping && input.type == EventType.KeyDown && input.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
            {
                submit = true;
                input.Use();
            }
            GUI.enabled = enabled;
            if (submit && !chatSending && !string.IsNullOrWhiteSpace(chatDraft))
                PostChatMessage();
            if (!string.IsNullOrEmpty(chatStatus))
                GUI.Label(new Rect(ChatContentX, ChatComposerY + 28, 298, 17), chatStatus, chatSender);
        }

        private void PostChatMessage()
        {
            string text = chatDraft.Trim();
            string channel = ChatChannels[chatChannel];
            if (pendingChat == null || pendingChat.text != text || pendingChat.channel != channel)
                pendingChat = new ArrivalServer.ChatDraft { channel = channel, text = text, clientId = Guid.NewGuid().ToString("D") };
            chatSending = true;
            chatStatus = null;
            StartCoroutine(ArrivalServer.SendChat(worldCharacterId, pendingChat, error =>
            {
                chatSending = false;
                chatStatus = error;
                if (error == null)
                {
                    if (chatDraft.Trim() == text)
                        chatDraft = "";
                    pendingChat = null;
                    chatFollow = true;
                }
            }));
        }

        private static string ChannelName(string id) => id switch
        {
            "local" => "Локальный",
            "rookies" => "Новички",
            _ => "Система"
        };
    }
}
