using System;
using System.Linq;
using System.Threading.Tasks;
using Alzheimer.Client.Networking;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    // One instance per scene. The account outlives either scene on NetworkManager.
    public sealed class FriendsPanel : MonoBehaviour
    {
        private NetworkManager _net;
        private GameObject _overlay;
        private RectTransform _rows;
        private ScrollRect _scroll;
        private Text _trigger, _title, _status, _toast;
        private InputField _display, _user, _password, _query, _draft;
        private Button _send, _find, _back, _login, _register;
        private string _peer, _room;
        private JArray _results = new JArray();
        private int _revision, _tableUnread, _badge;
        private bool _busy, _arabic, _hasInvites;
        private float _expires, _nextCheck;
        private string Me => _net == null ? null : _net.AccountName;
        private static string T(string en, string ar) => ClientLanguage.Arabic ? ar : en;

        public void Initialize(Transform parent, bool playing, InputField display = null)
        {
            _net = NetworkManager.Instance;
            _display = display;
            if (_display != null && Me != null) _display.text = Me;
            _arabic = ClientLanguage.Arabic;
            _room = _net?.Lobby?.Code;
            var trigger = MainMenuScreen.CreateButton(parent, "Friends", "", 23,
                playing ? new Vector2(.939f, .115f) : new Vector2(.403f, .95f), Show);
            trigger.GetComponent<RectTransform>().sizeDelta = new Vector2(playing ? 166 : 280, 60);
            _trigger = trigger.GetComponentInChildren<Text>();
            _trigger.resizeTextForBestFit = true;
            _trigger.resizeTextMinSize = 16;
            _trigger.resizeTextMaxSize = 23;
            Badge();

            _toast = RoundTableLayout.Label(parent, "SocialNotice", 27);
            _toast.color = GameTheme.Reward;
            Place(_toast.transform, .888f, .795f, .20f, .04f);
            if (!playing) Place(_toast.transform, .25f, .685f, .45f, .05f);

            _overlay = new GameObject("FriendsOverlay", typeof(RectTransform), typeof(Image));
            _overlay.transform.SetParent(parent, false);
            Place(_overlay.transform, .5f, .5f, 1, 1);
            _overlay.GetComponent<Image>().color = GameTheme.Alpha(GameTheme.Ink, .64f);
            var panel = new GameObject("FriendsPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(_overlay.transform, false);
            Place(panel.transform, .5f, .5f, .68f, .9f);
            GameTheme.PaperPanel(panel.GetComponent<Image>(), GameTheme.DeepSurface);
            var root = panel.transform;
            _title = RoundTableLayout.Label(root, "Title", 36);
            _title.GetComponent<PartyTextTypography>().UserContent = true;
            Place(_title.transform, .50f, .94f, .56f, .08f);
            _status = RoundTableLayout.Label(root, "Status", 24);
            Place(_status.transform, .5f, .86f, .93f, .065f);
            _status.color = GameTheme.Reward;
            FixedButton(root, "Close", T("Close","إغلاق"), .89f, .94f, .16f, Close);
            _back = FixedButton(root, "Back", T("Back","رجوع"), .11f, .94f, .16f, () => Select(null));
            _user = Field(root, "Username", T("Username","اسم المستخدم"), .50f, .67f, .65f, 20);
            _password = Field(root, "Password", T("Password","كلمة المرور"), .50f, .53f, .65f, 128);
            _password.contentType = InputField.ContentType.Password;
            _login = FixedButton(root, "SignIn", T("Sign in","تسجيل الدخول"), .33f, .35f, .29f, () => Authenticate(false));
            _register = FixedButton(root, "Register", T("Create account","إنشاء حساب"), .67f, .35f, .29f, () => Authenticate(true));
            _query = Field(root, "FindPlayer", T("Search by username","ابحث باسم المستخدم"), .395f, .76f, .72f, 20);
            _find = FixedButton(root, "Search", T("Search","بحث"), .87f, .76f, .19f, Search);
            _draft = Field(root, "Message", T("Write a message","اكتب رسالة"), .395f, .084f, .72f, 500);
            _send = FixedButton(root, "Send", T("Send","إرسال"), .87f, .084f, .19f, Send);
            var view = new GameObject("Conversation", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            view.transform.SetParent(root, false);
            view.GetComponent<Image>().color = GameTheme.Alpha(GameTheme.Ink, .16f);
            _scroll = view.GetComponent<ScrollRect>();
            _scroll.viewport = (RectTransform)view.transform;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 30;
            _rows = (RectTransform)new GameObject("Rows", typeof(RectTransform)).transform;
            _rows.SetParent(view.transform, false);
            _rows.anchorMin = new Vector2(0, 1);
            _rows.anchorMax = Vector2.one;
            _rows.pivot = new Vector2(.5f, 1);
            _rows.sizeDelta = Vector2.zero;
            var group = _rows.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(14,14,12,16);
            group.spacing = 16;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            _rows.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.content = _rows;
            _overlay.SetActive(false);
            if (_net != null)
            {
                _net.SocialChanged += Changed;
                _net.LobbyChanged += Membership;
                Refresh();
            }
        }

        private void OnDestroy()
        {
            if (_net == null) return;
            _net.SocialChanged -= Changed;
            _net.LobbyChanged -= Membership;
        }

        private void Update()
        {
            if (_toast == null) return;
            if (_expires > 0 && Time.unscaledTime >= _expires) { _toast.text = ""; _expires = 0; }
            if (_arabic != ClientLanguage.Arabic)
            {
                _arabic = ClientLanguage.Arabic;
                Badge();
                Relabel();
            }
            if (_hasInvites && Time.unscaledTime >= _nextCheck && !_busy)
            {
                _nextCheck = Time.unscaledTime + 15;
                Refresh(false);
            }
        }

        private void Relabel()
        {
            _back.GetComponentInChildren<Text>(true).text = T("Back","رجوع");
            _overlay.transform.Find("FriendsPanel/Close/Label").GetComponent<Text>().text = T("Close","إغلاق");
            _login.GetComponentInChildren<Text>(true).text = T("Sign in","تسجيل الدخول");
            _register.GetComponentInChildren<Text>(true).text = T("Create account","إنشاء حساب");
            _find.GetComponentInChildren<Text>(true).text = T("Search","بحث");
            _send.GetComponentInChildren<Text>(true).text = T("Send","إرسال");
            ((Text)_user.placeholder).text = T("Username","اسم المستخدم");
            ((Text)_password.placeholder).text = T("Password","كلمة المرور");
            ((Text)_query.placeholder).text = T("Search by username","ابحث باسم المستخدم");
            ((Text)_draft.placeholder).text = T("Write a message","اكتب رسالة");
        }

        private void Membership(LobbySnapshotV1 lobby)
        {
            if (_room != lobby?.Code)
            {
                _room = lobby?.Code;
                _tableUnread = 0;
                if (_overlay.activeSelf) Close();
            }
            Refresh(false);
        }

        private void Badge()
        {
            var n = _badge + _tableUnread;
            _trigger.text = T("Friends","الأصدقاء") + (n > 0 ? " (" + n + ")" : "");
        }

        private void Changed(string kind)
        {
            if (kind == "table" && _net?.Lobby == null) return;
            if (kind == "table" && (!_overlay.activeSelf || _peer != "")) _tableUnread++;
            if (kind == "SignInRequired") { ClearPrivate(); if (_overlay.activeSelf) Select(null); }
            var notice = kind switch
            {
                "message" => T("New private message","رسالة خاصة جديدة"),
                "request" => T("New friend request","طلب صداقة جديد"),
                "accepted" => T("Friend request accepted","تم قبول طلب الصداقة"),
                "invite" => T("New game invitation","دعوة جديدة للعب"),
                "table" => T("New table message","رسالة جديدة على الطاولة"),
                "InviteExpired" => T("Invitation expired","انتهت صلاحية الدعوة"),
                "SignInRequired" => T("Please sign in again","سجّل الدخول من جديد"),
                _ => null
            };
            if (notice != null)
            {
                if (_overlay.activeSelf) _status.text = notice;
                else { _toast.text = notice; _expires = Time.unscaledTime + 4; }
            }
            Refresh(kind != "read");
        }

        private void Show()
        {
            _toast.text = "";
            _overlay.SetActive(true);
            _overlay.transform.SetAsLastSibling();
            Select(null);
        }

        private void Close()
        {
            _overlay.SetActive(false);
            _password.text = _draft.text = _query.text = "";
            _results.Clear();
            ClearRows();
            _peer = null;
            Refresh(false);
        }

        private void Select(string peer)
        {
            _peer = peer;
            _results.Clear();
            _query.text = _draft.text = _status.text = "";
            ClearRows();
            var auth = Me == null;
            var chat = peer != null;
            _title.text = auth ? T("Friends","الأصدقاء") : chat ? (peer == "" ? T("Table chat","دردشة الطاولة") : "@" + peer) : "@" + Me;
            if (auth) _status.text = T("Username 3–20 letters or digits · Password 10–128 characters",
                "اسم المستخدم ٣–٢٠ حرفاً أو رقماً · كلمة المرور ١٠–١٢٨ محرفاً");
            foreach (var control in new Component[] { _user, _password, _login, _register }) control.gameObject.SetActive(auth);
            foreach (var control in new Component[] { _back, _draft, _send }) control.gameObject.SetActive(chat);
            _query.gameObject.SetActive(!auth && !chat);
            _find.gameObject.SetActive(!auth && !chat);
            _scroll.gameObject.SetActive(!auth);
            Place(_scroll.transform, .5f, chat ? .49f : .36f, .94f, chat ? .66f : .64f);
            _scroll.verticalNormalizedPosition = 1;
            Refresh();
        }

        private void ClearPrivate()
        {
            _hasInvites = false;
            _badge = _tableUnread = 0;
            _user.text = _password.text = _draft.text = "";
            _results.Clear();
            ClearRows();
            Badge();
        }

        private void Authenticate(bool register) => Run(async () =>
        {
            var secret = _password.text;
            _password.text = "";
            await _net.SocialAsync("SignInV1", _user.text.Trim(), secret, register);
            if (this == null) return;
            if (_display != null) _display.text = Me;
            Select(null);
        });

        private void Search() => Run(async () =>
        {
            var result = await _net.SocialAsync("FindPlayersV1", _query.text.Trim());
            if (this == null || !_overlay.activeSelf || _peer != null) return;
            _results = (JArray)result;
            _status.text = _results.Count == 0 ? T("No players found","لا يوجد لاعبون") : "";
            _scroll.verticalNormalizedPosition = 1;
        });

        private void Send() => Run(async () =>
        {
            var body = _draft.text;
            if (string.IsNullOrWhiteSpace(body)) return;
            var peer = _peer;
            await _net.SocialAsync("SendMessageV1", peer, body);
            if (this != null && _peer == peer && _draft.text == body) _draft.text = "";
        });

        private void Friend(string name, string action) => Run(async () =>
        {
            await _net.SocialAsync("FriendV1", name, action);
            _results.Clear();
        });

        private async void Run(Func<Task> work)
        {
            if (_busy) return;
            if (_net == null || !_net.IsConnected)
            {
                _password.text = "";
                Error("Offline");
                return;
            }
            _busy = true;
            _status.text = "";
            try { await work(); }
            catch (Exception ex) { if (this != null) Error(ex.Message); }
            finally
            {
                _busy = false;
                if (this != null) Refresh();
            }
        }

        private void Error(string error)
        {
            _status.text = error.Contains("NameTaken") ? T("Username taken","اسم المستخدم محجوز")
                : error.Contains("InvalidLogin") ? T("Incorrect username or password","اسم المستخدم أو كلمة المرور غير صحيحة")
                : error.Contains("InvalidName") ? T("Use Arabic or English letters, digits or underscores","استخدم أحرفاً عربية أو إنكليزية أو أرقاماً أو شرطة سفلية")
                : error.Contains("InvalidPassword") ? T("Password must have 10–128 characters","كلمة المرور من ١٠ إلى ١٢٨ محرفاً")
                : error.Contains("AlreadyHere") ? T("Already at your table","موجود على طاولتك بالفعل")
                : error.Contains("AlreadyInvited") ? T("Invitation pending","الدعوة معلّقة")
                : error.Contains("SlowDown") ? T("Please wait a minute","انتظر دقيقة")
                : error.Contains("SignInRequired") ? T("Please sign in again","سجّل الدخول من جديد")
                : T("Check your connection or refresh the list","تحقق من اتصالك أو حدّث القائمة");
        }

        private async void Refresh(bool messages = true)
        {
            int revision = ++_revision;
            if (Me == null || !_net.IsConnected) return;
            try
            {
                JArray lines = null;
                if (_overlay.activeSelf && _peer != null && messages)
                {
                    lines = (JArray)await _net.SocialAsync("MessagesV1", _peer);
                    if (this == null || revision != _revision) return;
                    if (_peer == "") _tableUnread = 0;
                }
                var inbox = await _net.SocialAsync("SocialInboxV1");
                if (this == null || revision != _revision) return;
                var contacts = (JArray)inbox["contacts"];
                var invites = (JArray)inbox["invites"];
                _hasInvites = invites.Count != 0;
                _nextCheck = Time.unscaledTime + 15;
                _badge = invites.Count + contacts.Sum(c => (int)c["unread"] +
                    ((string)c["status"] == "incoming" || (bool)c["justAccepted"] ? 1 : 0));
                Badge();
                if (!_overlay.activeSelf) return;
                if (_peer == null) RenderList(contacts, invites);
                else if (lines != null) RenderChat(lines);
            }
            catch (Exception ex)
            {
                if (this == null || revision != _revision) return;
                if (ex.Message.Contains("FriendsOnly") || ex.Message.Contains("LobbyRequired")) Select(null);
                Error(ex.Message);
            }
        }

        private void RenderList(JArray contacts, JArray invites)
        {
            ClearRows();
            var lobby = _net.Lobby;
            if (lobby != null)
                RowButton(Row(), T("Table chat","دردشة الطاولة") + (_tableUnread > 0 ? " (" + _tableUnread + ")" : ""), () => Select(""));
            foreach (var hit in _results)
            {
                string name = (string)hit;
                if (contacts.Any(c => (string)c["name"] == name)) continue;
                var row = Row();
                Label(row, "@" + name);
                RowButton(row, T("Add friend","إضافة صديق"), () => Friend(name, "request"));
            }
            foreach (var invite in invites)
            {
                var row = Row();
                var id = (string)invite["id"];
                Label(row, "@" + (string)invite["from"] + " · " + (string)invite["code"]);
                RowButton(row, T("Join game","انضم للعبة"), () => _net.JoinInvitation(id)).interactable = lobby == null;
                RowButton(row, T("Decline","رفض"), () => Run(() => _net.SocialAsync("DeclineInviteV1", id)), true);
            }
            foreach (var contact in contacts.OrderBy(c => (string)c["status"] == "friend"))
            {
                string name = (string)contact["name"];
                var row = Row();
                if ((string)contact["status"] == "incoming")
                {
                    Label(row, "@" + name + T(" · Friend request"," · طلب صداقة"));
                    RowButton(row, T("Accept","قبول"), () => Friend(name, "accept"));
                    RowButton(row, T("Decline","رفض"), () => Friend(name, "decline"), true);
                }
                else if ((string)contact["status"] == "outgoing")
                {
                    Label(row, "@" + name + T(" · Pending"," · معلّق"));
                    RowButton(row, T("Cancel request","إلغاء الطلب"), () => Friend(name, "cancel"), true);
                }
                else
                {
                    var n = (int)contact["unread"];
                    RowButton(row, "@" + name + (n > 0 ? " (" + n + ")" : "") + T(" · Chat"," · مراسلة"), () =>
                    {
                        if ((bool)contact["justAccepted"]) Friend(name, "seen");
                        Select(name);
                    });
                    if (lobby != null && _net.PublicGame == null && lobby.Players.Length < lobby.MaxPlayers && !contact.Value<bool>("atTable"))
                        RowButton(row, T("Invite","دعوة"), () => Run(async () =>
                        {
                            await _net.SocialAsync("InviteV1", name);
                            if (this != null) _status.text = T("Invitation sent","أُرسلت الدعوة");
                        }));
                    if ((bool)contact["justAccepted"])
                        RowButton(row, T("Accepted ✓","تم القبول ✓"), () => Friend(name, "seen"), true);
                    else
                    {
                        Button remove = null;
                        bool confirm = false;
                        remove = RowButton(row, T("Remove","إزالة"), () =>
                        {
                            if (confirm) Friend(name, "remove");
                            else { confirm = true; remove.GetComponentInChildren<Text>().text = T("Confirm removal","تأكيد الإزالة"); }
                        }, true);
                    }
                }
            }
            if (lobby == null)
                Label(Row(), T("Create or join a room to invite friends. Tap a friend to chat.",
                    "أنشئ غرفة أو انضم إليها لدعوة أصدقائك. اضغط على صديق للدردشة."));
            RowButton(Row(), T("Sign out","تسجيل الخروج"), () => Run(async () =>
            {
                await _net.SocialAsync("SignOutV1");
                if (this == null) return;
                ClearPrivate();
                Select(null);
            }), true);
        }

        private void RenderChat(JArray messages)
        {
            ClearRows();
            if (messages.Count == 0) Label(Row(), T("Send the first message","أرسل أول رسالة"));
            foreach (var message in messages)
            {
                var sender = (string)message["sender"];
                var time = DateTimeOffset.FromUnixTimeMilliseconds((long)message["sentAt"]).ToLocalTime().ToString("HH:mm");
                string body = (string)message["body"];
                var row = Row();
                var text = Label(row, "@" + sender + " · " + time + "\n" + body);
                text.resizeTextForBestFit = false;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.alignment = sender == Me ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                text.color = sender == Me ? GameTheme.Reward : GameTheme.Card;
                row.GetComponent<LayoutElement>().preferredHeight = Mathf.Max(82, text.cachedTextGeneratorForLayout
                    .GetPreferredHeight(text.text, text.GetGenerationSettings(new Vector2(Mathf.Max(300, _scroll.viewport.rect.width - 44), 0)))
                    / text.pixelsPerUnit + 20);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rows);
            _scroll.verticalNormalizedPosition = 0;
        }

        private void ClearRows()
        {
            foreach (Transform child in _rows)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private Transform Row()
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(_rows, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            row.GetComponent<LayoutElement>().preferredHeight = 72;
            return row.transform;
        }

        private static Text Label(Transform parent, string value)
        {
            var label = RoundTableLayout.Label(parent, "Entry", 26);
            label.GetComponent<PartyTextTypography>().UserContent = true;
            label.text = value;
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 2;
            return label;
        }

        private static Button RowButton(Transform parent, string caption, UnityAction action, bool secondary = false)
        {
            var button = MainMenuScreen.CreateButton(parent, "SocialAction", caption, 25, Vector2.zero, action);
            var label = button.GetComponentInChildren<Text>();
            label.supportRichText = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 25;
            button.gameObject.AddComponent<LayoutElement>().flexibleWidth = caption.StartsWith("@") ? 2 : 1;
            if (secondary) ButtonAppearance.Apply(button, secondary: true);
            return button;
        }

        private static InputField Field(Transform parent, string name, string placeholder, float x, float y, float width, int length)
        {
            var field = MainMenuScreen.CreateInput(parent, name, placeholder, x, y);
            Place(field.transform, x, y, width, .09f);
            field.characterLimit = length;
            field.textComponent.supportRichText = false;
            field.textComponent.GetComponent<PartyTextTypography>().UserContent = true;
            return field;
        }

        private static Button FixedButton(Transform parent, string name, string caption,
            float x, float y, float width, UnityAction action)
        {
            var button = MainMenuScreen.CreateButton(parent, name, caption, 26, Vector2.zero, action);
            Place(button.transform, x, y, width, .075f);
            return button;
        }

        private static void Place(Transform item, float x, float y, float width, float height)
        {
            var rect = (RectTransform)item;
            rect.anchorMin = new Vector2(x - width / 2, y - height / 2);
            rect.anchorMax = new Vector2(x + width / 2, y + height / 2);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
