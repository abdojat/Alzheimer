using Alzheimer.Client.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class MainMenuScreen : MonoBehaviour
    {
        private const string ServerUrl = "https://alzheimer-server.onrender.com";
        private Text _status;
        private InputField _name;
        private InputField _roomCode;
        private InputField _deckCount;
        private InputField _maxPlayers;
        private Text _lobbyText;
        private Button _startButton;
        private Button _createButton;
        private Button _joinButton;
        private Button _leaveButton;
        private Button _retryButton;
        private Coroutine _retryLoop;
        private bool _lobbyPending;
        private NetworkManager _network;
        private bool _navigating;
        private bool _initialized;

        public void Initialize(GameObject root)
        {
            if (_initialized) return;
            _initialized = true;
            var panel = CreatePanel(root.transform, "Background", GameTheme.Background);
            PartyBackdrop.Menu(panel.transform);
            var language = CreateButton(panel.transform, "Language", "English / \u0627\u0644\u0639\u0631\u0628\u064a\u0629", 24, new Vector2(0, 1), ClientLanguage.Toggle);
            var languageRect = language.GetComponent<RectTransform>();
            languageRect.pivot = new Vector2(0, 1);
            languageRect.anchoredPosition = new Vector2(24, -20);
            languageRect.sizeDelta = new Vector2(280, 64);
            var settings = panel.gameObject.AddComponent<TableSettingsPanel>();
            settings.Initialize(panel.transform);
            var settingsButton = CreateButton(panel.transform, "Settings", "SETTINGS", 24, new Vector2(.9f, .95f), settings.Show);
            settingsButton.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 64);
            var helpButton = CreateButton(panel.transform, "HowToPlay", "How to play", 26, new Vector2(.25f, .29f), ShowHowToPlay);
            helpButton.GetComponent<RectTransform>().sizeDelta = new Vector2(460, 64);
            var title = CreateText(panel.transform, "Title", "ALZHEIMER", 76);
            title.fontStyle = FontStyle.Normal;
            title.rectTransform.localRotation = Quaternion.Euler(0, 0, -3);
            title.color = GameTheme.Accent;
            SetAnchored(title.rectTransform, new Vector2(0.25f, 0.84f), new Vector2(0.25f, 0.84f), new Vector2(850f, 110f));
            var subtitle = CreateText(panel.transform, "Subtitle", "Keep your cards close. Remember what matters.", 28);
            SetAnchored(subtitle.rectTransform, new Vector2(0.25f, 0.74f), new Vector2(0.25f, 0.74f), new Vector2(850f, 60f));
            var heading = CreateText(panel.transform, "RoomHeading", "YOUR TABLE", 42);
            SetAnchored(heading.rectTransform, new Vector2(0.75f, 0.86f), new Vector2(0.75f, 0.86f), new Vector2(800f, 70f));

            _network = NetworkManager.Instance;
            if (_network != null)
            {
                UnsubscribeNetworkEvents();
                _network.StatusChanged += HandleStatus;
                _network.LobbyChanged += HandleLobby;
                _network.CommandRejected += HandleRejected;
                _network.RoomClosed += HandleRoomClosed;
                _network.PublicStateChanged += HandleMatchStarted;
            }

            _status = CreateText(panel.transform, "Status", "Create a table or join a friend.", 26);
            SetAnchored(_status.rectTransform, new Vector2(0.75f, 0.76f), new Vector2(0.75f, 0.76f), new Vector2(800f, 90f));
            _retryButton = CreateButton(panel.transform, "RetryConnection", "CONNECT", 22, new Vector2(.75f, .695f), Connect);
            _retryButton.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 42f);

            AddCaption(panel.transform, "YOUR NAME", 0.25f, 0.46f);
            _name = CreateInput(panel.transform, "DisplayName", "Display name", 0.25f, 0.39f);
            _name.text = PlayerPrefs.GetString("Alzheimer.PlayerName", "Player");
            AddCaption(panel.transform, "DECKS · 1–4", 0.65f, 0.65f);
            _deckCount = CreateInput(panel.transform, "DeckCount", "Deck count (1-4)", 0.65f, 0.58f);
            _deckCount.text = "1";
            AddCaption(panel.transform, "SEATS · 2–10", 0.85f, 0.65f);
            _maxPlayers = CreateInput(panel.transform, "MaxPlayers", "Max players (2-10)", 0.85f, 0.58f);
            _maxPlayers.text = "4";

            if (Application.platform != RuntimePlatform.Android)
                CreateButton(panel.transform, "Connect", "CONNECT", 32, new Vector2(.25f, .19f), Connect);
            var createRoom = _createButton = CreateButton(panel.transform, "Create Room", "CREATE ROOM", 28, new Vector2(0.65f, 0.29f), CreateRoom);
            createRoom.GetComponent<RectTransform>().sizeDelta = new Vector2(330f, 90f);
            var joinRoom = _joinButton = CreateButton(panel.transform, "Join Room", "JOIN ROOM", 28, new Vector2(0.85f, 0.29f), JoinRoom);
            joinRoom.GetComponent<RectTransform>().sizeDelta = new Vector2(330f, 90f);
            _startButton = CreateButton(panel.transform, "Start Match", "START MATCH", 32, new Vector2(0.75f, 0.17f), StartMatch);
            _startButton.interactable = false;

            _leaveButton = CreateButton(panel.transform, "Leave Room", "LEAVE ROOM", 24, new Vector2(.25f,.10f), LeaveRoom);
            _leaveButton.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 64f);
            _leaveButton.gameObject.SetActive(false);
            AddCaption(panel.transform, "ROOM CODE · TO JOIN", 0.75f, 0.48f);
            _roomCode = CreateInput(panel.transform, "RoomCode", "6-digit room code", 0.75f, 0.41f);
            _roomCode.characterLimit = 6;
            _roomCode.keyboardType = TouchScreenKeyboardType.NumberPad;
            _roomCode.onValidateInput = (text, index, character) => RoomCodeDigit(character);
            _lobbyText = CreateText(panel.transform, "Lobby", "", 22);
            SetAnchored(_lobbyText.rectTransform, new Vector2(0.75f, 0.065f), new Vector2(0.75f, 0.065f), new Vector2(850f, 90f));
            if (_network?.Lobby != null) HandleLobby(_network.Lobby);
            else RefreshLobbyButtons();
            panel.gameObject.AddComponent<FriendsPanel>().Initialize(panel.transform, false, _name);
            StartRetryLoop();
        }

        private void OnDisable()
        {
            if (_retryLoop != null) StopCoroutine(_retryLoop);
            _retryLoop = null;
            UnsubscribeNetworkEvents();
        }

        private void OnEnable()
        {
            if (_network == null || _startButton == null) return;
            UnsubscribeNetworkEvents();
            _network.StatusChanged += HandleStatus;
            _network.LobbyChanged += HandleLobby;
            _network.CommandRejected += HandleRejected;
            _network.RoomClosed += HandleRoomClosed;
            _network.PublicStateChanged += HandleMatchStarted;
            _navigating = false;
            HandleLobby(_network.Lobby);
            StartRetryLoop();
        }

        private void UnsubscribeNetworkEvents()
        {
            if (_network == null)
                return;
            _network.StatusChanged -= HandleStatus;
            _network.LobbyChanged -= HandleLobby;
            _network.CommandRejected -= HandleRejected;
            _network.RoomClosed -= HandleRoomClosed;
            _network.PublicStateChanged -= HandleMatchStarted;
        }

        private void StartRetryLoop()
        {
            if (_retryLoop == null && _network != null && isActiveAndEnabled && Application.platform == RuntimePlatform.Android)
                _retryLoop = StartCoroutine(RetryConnection());
        }

        private System.Collections.IEnumerator RetryConnection()
        {
            if (Application.platform != RuntimePlatform.Android) yield break;
            var retry = 2f;
            while (true)
            {
                if (_network?.IsConnected == true) retry = 2f;
                if (_network != null && !_network.IsConnected && !_network.IsConnecting)
                {
                    HandleStatus("Connecting automatically...");
                    Connect();
                }
                RefreshLobbyButtons();
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.8f, 1.2f) * retry);
                retry = Mathf.Min(60f, retry * 2f);
            }
        }

        private void ShowHowToPlay()
        {
            var popup = InformationPopup.Show(transform, "How to play", "Remember two\nPeek at two of your four hidden cards. Then turn them back down.\n\nMake your move\nDraw every turn. Replace a card, discard, or activate a drawn Jack, Queen or King.\n\nTrust your memory\nAfter an ended turn, throw matching ranks. A wrong guess brings a penalty.\n\nCall Alzheimer\nAfter resolving your draw, call when you think your score is lowest. Everyone else gets a final turn.\nCard values: Joker \u22121 \u00b7 Ace 1 \u00b7 2\u20139 face value \u00b7 10 zero \u00b7 J/Q/K 20. Lowest cumulative score wins when someone reaches 100.");
            var bounds = (RectTransform)popup.transform.Find("Dialog");
            bounds.anchorMin = new Vector2(.12f, .13f);
            bounds.anchorMax = new Vector2(.88f, .87f);
        }

        private void Connect()
        {
            PlayerPrefs.SetString("Alzheimer.PlayerName", _name.text.Trim());
            var configured = Resources.Load<TextAsset>("client-server");
            _network?.Connect(configured != null ? configured.text.Trim() : ServerUrl);
        }

        private void CreateRoom()
        {
            if (!ValidateName()) return;
            if (!int.TryParse(_deckCount.text, out var decks) || decks < 1 || decks > 4)
            { HandleStatus("Deck count must be 1-4."); InformationPopup.Show(transform, "Check your details", "Deck count must be 1-4."); return; }
            if (!int.TryParse(_maxPlayers.text, out var capacity) || capacity < 2 || capacity > 10)
            { HandleStatus("Max players must be 2-10."); InformationPopup.Show(transform, "Check your details", "Max players must be 2-10."); return; }
            if (_lobbyPending || _network?.Lobby != null) return;
            _lobbyPending = true; RefreshLobbyButtons();
            _network?.CreateRoom(_name.text.Trim(), decks, capacity);
        }

        // Number-pad keyboards can emit localized digits; send only ASCII digits to the server.
        private static char RoomCodeDigit(char character)
        {
            if (character >= '\u0660' && character <= '\u0669') character = (char)('0' + character - '\u0660');
            if (character >= '\u06f0' && character <= '\u06f9') character = (char)('0' + character - '\u06f0');
            return character >= '0' && character <= '9' ? character : '\0';
        }

        private void JoinRoom()
        {
            if (!ValidateName()) return;
            if (_roomCode.text.Length != 6 || !System.Array.TrueForAll(_roomCode.text.ToCharArray(), c => c >= '0' && c <= '9'))
            { HandleStatus("Enter a 6-digit room code."); InformationPopup.Show(transform, "Check your details", "Enter a 6-digit room code."); return; }
            if (_lobbyPending || _network?.Lobby != null) return;
            _lobbyPending = true; RefreshLobbyButtons();
            _network?.JoinRoom(_roomCode.text.Trim(), _name.text.Trim());
        }

        private void LeaveRoom()
        {
            if (_lobbyPending || _network?.Lobby == null) return;
            _lobbyPending = true;
            RefreshLobbyButtons();
            _status.text = "Leaving room?";
            _network.LeaveRoom();
        }

        private void RefreshLobbyButtons()
        {
            var inRoom = _network?.Lobby != null;
            var ready = _network != null && _network.Operation == LobbyOperation.Idle
                && (_network.IsConnected || Application.platform != RuntimePlatform.Android);
            if (_retryButton != null)
            {
                _retryButton.gameObject.SetActive(_network != null && !_network.IsConnected);
                _retryButton.interactable = _network != null && !_network.IsConnecting;
            }
            if (_createButton != null) _createButton.interactable = ready && !_lobbyPending && !inRoom;
            if (_joinButton != null) _joinButton.interactable = ready && !_lobbyPending && !inRoom;
            if (_leaveButton != null)
            {
                _leaveButton.gameObject.SetActive(inRoom);
                _leaveButton.interactable = !_lobbyPending;
            }
        }

        private void HandleRejected(string message)
        {
            _lobbyPending = false;
            HandleStatus(message);
            if (_network?.Lobby != null) HandleLobby(_network.Lobby);
            InformationPopup.Show(transform, "Unable to continue", message);
            RefreshLobbyButtons();
        }

        private bool ValidateName()
        {
            if (string.IsNullOrWhiteSpace(_name.text) || _name.text.Trim().Length > 24)
            { HandleStatus("Display name must be 1-24 characters."); InformationPopup.Show(transform, "Check your details", "Display name must be 1-24 characters."); return false; }
            PlayerPrefs.SetString("Alzheimer.PlayerName", _name.text.Trim());
            return true;
        }

        private void HandleStatus(string message)
        {
            _status.text = Application.platform == RuntimePlatform.Android && _network != null && !_network.IsConnected
                ? "Connecting automatically. Retrying when the server is available..."
                : message;
            RefreshLobbyButtons();
        }

        private void HandleLobby(Alzheimer.Client.Networking.LobbySnapshotV1 lobby)
        {
            if (lobby == null)
            {
                _lobbyPending = false;
                _lobbyText.text = "";
                _roomCode.text = "";
                _startButton.interactable = false;
                RefreshLobbyButtons();
                return;
            }
            if (!string.IsNullOrEmpty(lobby.LocalPlayerId)) _lobbyPending = false;
            RefreshLobbyButtons();
            var names = new System.Collections.Generic.List<string>();
            if (lobby.Players != null)
                foreach (var player in lobby.Players)
                {
                    var playerTag = string.IsNullOrEmpty(player.PlayerId)
                        ? ""
                        : " [" + player.PlayerId.Substring(0, System.Math.Min(6, player.PlayerId.Length)) + "]";
                    names.Add(player.DisplayName + playerTag
                        + (player.IsHost ? " (host)" : "")
                        + (player.PlayerId == lobby.LocalPlayerId ? " (you)" : ""));
                }
            var roster = string.Join(" | ", names);
            _lobbyText.text = $"Room {lobby.Code}  |  {lobby.Players?.Length ?? 0}/{lobby.MaxPlayers}  |  {lobby.DeckCount} deck(s)\n{roster}";
            _roomCode.text = lobby.Code;
            if (_startButton != null)
            {
                var host = lobby.Players == null ? null : System.Array.Find(lobby.Players, player => player.IsHost);
                _startButton.interactable = lobby.LocalPlayerId != null
                    && lobby.LocalPlayerId == host?.PlayerId
                    && lobby.Players != null
                    && lobby.Players.Length >= 2;
            }
        }

        private void HandleMatchStarted(PublicGameViewV1 view)
        {
            if (view != null && !_navigating && _network?.HasCoherentState == true)
            {
                _navigating = true;
                _roomCode.DeactivateInputField();
                _name.DeactivateInputField();
                SceneManager.LoadScene("GameTable");
            }
        }

        private void HandleRoomClosed()
        {
            _lobbyText.text = "";
            if (_startButton != null)
                _startButton.interactable = false;
            HandleStatus("The active match ended because a player disconnected.");
            InformationPopup.Show(transform, "Room closed", "The active match ended because a player disconnected.");
        }

        private void StartMatch()
        {
            if (_network?.Operation != LobbyOperation.Idle) return;
            _startButton.interactable = false;
            _network?.StartMatch();
        }

        internal static InputField CreateInput(Transform parent, string name, string placeholder, float x, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(x, y);
            rect.sizeDelta = new Vector2(name == "DeckCount" || name == "MaxPlayers" ? 330f : 700f, 86f);
            var image = go.AddComponent<Image>();
            image.color = GameTheme.Surface;
            GameTheme.Rounded(image);
            var input = go.AddComponent<InputField>();
            input.targetGraphic = image;

            var textObject = new GameObject("Text");
            textObject.transform.SetParent(go.transform, false);
            var textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(18f, 8f);
            textRect.offsetMax = new Vector2(-18f, -8f);
            var text = textObject.AddComponent<Text>();
            text.text = "";
            var numericInput = name == "DeckCount" || name == "MaxPlayers" || name == "RoomCode";
            GameTheme.StyleText(text, false, TypographyWeight.Medium,
                numericInput ? TextDirection.LeftToRight : TextDirection.Auto);
            text.fontSize = 34;
            text.color = GameTheme.Background;
            text.alignment = TextAnchor.MiddleLeft;

            var placeholderObject = new GameObject("Placeholder");
            placeholderObject.transform.SetParent(go.transform, false);
            var placeholderRect = placeholderObject.AddComponent<RectTransform>();
            placeholderRect.anchorMin = Vector2.zero;
            placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = new Vector2(18f, 8f);
            placeholderRect.offsetMax = new Vector2(-18f, -8f);
            var placeholderText = placeholderObject.AddComponent<Text>();
            placeholderText.text = placeholder;
            GameTheme.StyleText(placeholderText, false, TypographyWeight.Medium);
            placeholderText.fontSize = 30;
            placeholderText.color = GameTheme.Background;

            input.textComponent = text;
            input.placeholder = placeholderText;
            return input;
        }

        private static Image CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(800f, 100f);
            var text = go.AddComponent<Text>();
            text.text = value;
            var display = fontSize >= 38 || name == "Label";
            var weight = name == "Title" ? TypographyWeight.Bold
                : name == "Label" || fontSize >= 38 ? TypographyWeight.SemiBold
                : name == "Status" || name == "Lobby" ? TypographyWeight.Medium
                : TypographyWeight.Regular;
            GameTheme.StyleText(text, display, weight);
            text.fontSize = fontSize;
            if (fontSize >= 38)
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 18;
                text.resizeTextMaxSize = fontSize;
            }
            text.alignment = TextAnchor.MiddleCenter;
            text.color = GameTheme.Card;
            return text;
        }

        internal static Button CreateButton(Transform parent, string name, string label, int fontSize, Vector2 anchor, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(700f, 90f);
            var image = go.AddComponent<Image>();
            image.color = GameTheme.Surface;
            GameTheme.Rounded(image);
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(action);
            ButtonAppearance.Apply(button);

            var text = CreateText(go.transform, "Label", label, fontSize);
            text.color = GameTheme.Background;
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return button;
        }

        private static void AddCaption(Transform parent, string label, float x, float y)
        {
            var text = CreateText(parent, label, label, 22);
            GameTheme.StyleText(text, false, TypographyWeight.Medium);
            text.color = GameTheme.Surface;
            SetAnchored(text.rectTransform, new Vector2(x, y), new Vector2(x, y), new Vector2(700f, 40f));
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }
    }
}
