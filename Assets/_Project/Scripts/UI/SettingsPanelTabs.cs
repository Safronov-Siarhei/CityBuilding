using System;
using CityBuilder.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>The settings' tabs and the «Аккаунт» / «Помощь» pages (concept A, the user 2026-11-28).</summary>
    public partial class SettingsPanelController
    {
        public const string PlayerIdKey = "player.id";

        /// <summary>The ad consent window, set by whoever owns it; while null the «Настройки рекламы» row is hidden.</summary>
        public static Action OpenAdSettings;

        private int _tab;
        private bool _tabsWired;
        private Text _statusTitle, _statusBody, _idLabel;
        private Image _statusBox;
        private GameObject _signIn;
        private Image _cloudOn, _cloudOff;
        private GameObject _cloudRow, _adsRow;
        private float _copiedUntil;

        private void WireTabs()
        {
            if (_tabsWired) return;
            _tabsWired = true;
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                var button = tabs[i] != null ? tabs[i].GetComponent<Button>() : null;
                if (button != null) button.onClick.AddListener(() => ShowTab(index));
            }
            if (pages.Length > 1 && pages[1] != null) BuildAccountPage(pages[1]);
            if (pages.Length > 2 && pages[2] != null) BuildHelpPage(pages[2]);
            CloudSave.Changed += RefreshAccount;
        }

        private void OnDestroy() => CloudSave.Changed -= RefreshAccount;

        public void ShowTab(int index)
        {
            _tab = Mathf.Clamp(index, 0, Mathf.Max(0, pages.Length - 1));
            for (var i = 0; i < pages.Length; i++)
                if (pages[i] != null) pages[i].gameObject.SetActive(i == _tab);
            for (var i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null) continue;
                var open = i == _tab;
                tabs[i].color = open ? UiTheme.Parchment : UiTheme.TabIdle;
                // the open tab slides out a little, the closed ones stay tucked under the card
                var rect = tabs[i].rectTransform;
                rect.anchoredPosition = new Vector2(open ? -718f : -698f, rect.anchoredPosition.y);
            }
            if (_tab == 1) RefreshAccount();
            if (_adsRow != null) _adsRow.SetActive(OpenAdSettings != null);
        }

        private void Update()
        {
            if (_idLabel != null && _copiedUntil > 0f && Time.unscaledTime > _copiedUntil)
            {
                _copiedUntil = 0f;
                _idLabel.text = PlayerId;
            }
        }

        // ---- «Аккаунт» -------------------------------------------------------------------------

        private void BuildAccountPage(RectTransform page)
        {
            var top = page.rect.height * 0.5f;
            var w = page.rect.width - 80f;
            _statusBox = Panel(page, "Status", 0f, top - 10f, w, 230f);
            _statusTitle = Label(_statusBox.transform, "Title", 34, UiTheme.Bold, new Vector2(0f, 72f), w - 60f);
            _statusBody = Label(_statusBox.transform, "Body", 24, UiTheme.Regular, new Vector2(0f, 20f), w - 60f);
            var signIn = CreateRowButton((RectTransform)_statusBox.transform, "SignIn", 0f, 520f, out var signInLabel);
            signIn.rectTransform.anchoredPosition = new Vector2(0f, -62f);
            signIn.color = UiTheme.Gold;
            signInLabel.gameObject.AddComponent<LocalizedText>().SetKey("#settings_sign_in");
            signIn.GetComponent<Button>().onClick.AddListener(() => CloudSave.SignInNow(_ => RefreshAccount()));
            _signIn = signIn.gameObject;

            // the on/off switch: two buttons like every other choice here
            _cloudRow = new GameObject("CloudSwitch", typeof(RectTransform));
            var row = (RectTransform)_cloudRow.transform;
            row.SetParent(page, false);
            row.sizeDelta = new Vector2(w, 110f);
            row.anchoredPosition = new Vector2(0f, top - 320f);
            Caption2(row, "#settings_cloud_switch", "#settings_cloud_switch_note");
            _cloudOn = CreateRowButton(row, "On", w * 0.5f - 200f, 120f, out var on);
            on.gameObject.AddComponent<LocalizedText>().SetKey("#settings_gfx_on");
            _cloudOn.GetComponent<Button>().onClick.AddListener(() => { CloudSave.Enabled = true; RefreshAccount(); });
            _cloudOff = CreateRowButton(row, "Off", w * 0.5f - 70f, 120f, out var off);
            off.gameObject.AddComponent<LocalizedText>().SetKey("#settings_gfx_off");
            _cloudOff.GetComponent<Button>().onClick.AddListener(() => { CloudSave.Enabled = false; RefreshAccount(); });

            // the player's ID: tap copies it (for a letter to support)
            var idRow = new GameObject("PlayerId", typeof(RectTransform));
            var idRect = (RectTransform)idRow.transform;
            idRect.SetParent(page, false);
            idRect.sizeDelta = new Vector2(w, 110f);
            idRect.anchoredPosition = new Vector2(0f, top - 440f);
            Caption2(idRect, "#settings_player_id", "#settings_player_id_note");
            var id = CreateRowButton(idRect, "Copy", w * 0.5f - 160f, 300f, out _idLabel);
            _idLabel.text = PlayerId;
            id.GetComponent<Button>().onClick.AddListener(() =>
            {
                GUIUtility.systemCopyBuffer = PlayerId;
                _idLabel.text = Localization.Get("#settings_copied");
                _copiedUntil = Time.unscaledTime + 1.5f;
            });
        }

        private void RefreshAccount()
        {
            if (_statusBox == null) return;
            var available = CloudSave.Available;
            var inCloud = available && CloudSave.SignedIn;
            _statusBox.color = inCloud ? UiTheme.RowSelected : UiTheme.Rgb(0xf6d6c8);
            _statusTitle.color = inCloud ? UiTheme.Good : UiTheme.Danger;
            _statusTitle.text = Localization.Get(!available ? "#settings_cloud_none" : inCloud ? "#settings_cloud_in_title"
                : CloudSave.Enabled ? "#settings_cloud_out_title" : "#settings_cloud_off_title");
            _statusBody.text = Localization.Get(inCloud ? "#settings_cloud_in_body" : "#settings_cloud_out_body");
            _signIn.SetActive(available && CloudSave.Enabled && !CloudSave.SignedIn);
            _cloudRow.SetActive(available);
            _cloudOn.color = CloudSave.Enabled ? SelectedColor : UnselectedColor;
            _cloudOff.color = CloudSave.Enabled ? UnselectedColor : SelectedColor;
        }

        /// <summary>A short code made once and kept in the account's progress (so the cloud brings it back).</summary>
        public static string PlayerId
        {
            get
            {
                var id = PlayerPrefs.GetString(PlayerIdKey, "");
                if (id.Length > 0) return id;
                const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
                var random = new System.Random();
                var chars = new char[8];
                for (var i = 0; i < chars.Length; i++) chars[i] = letters[random.Next(letters.Length)];
                id = "CC-" + new string(chars, 0, 4) + "-" + new string(chars, 4, 4);
                Prefs.SetString(PlayerIdKey, id);
                PlayerPrefs.Save();
                return id;
            }
        }

        // ---- «Помощь» -------------------------------------------------------------------------

        private void BuildHelpPage(RectTransform page)
        {
            var top = page.rect.height * 0.5f;
            var y = top - 20f;
            LinkRow(page, ref y, "#settings_support", "#link_support", MailSupport);
            LinkRow(page, ref y, "#settings_privacy", null, () => OpenUrl("#link_privacy"));
            LinkRow(page, ref y, "#settings_terms", null, () => OpenUrl("#link_terms"));
            // last of the rows: hidden while no consent window is set, it leaves no hole
            _adsRow = LinkRow(page, ref y, "#settings_ads", "#settings_ads_note", () => OpenAdSettings?.Invoke());

            y = -top + 110f;
            var left = -page.rect.width * 0.5f + 40f;
            Round(page, new Vector2(left + 46f, y - 50f), UiTheme.Info, discordGlyph, () => OpenUrl("#link_discord"));
            Round(page, new Vector2(left + 156f, y - 50f), UiTheme.Danger, youTubeGlyph, () => OpenUrl("#link_youtube"));
            var community = Label(page, "Community", 28, UiTheme.Bold, new Vector2(left + 420f, y - 50f), 380f);
            community.alignment = TextAnchor.MiddleLeft;
            community.gameObject.AddComponent<LocalizedText>().SetKey("#settings_community");
            var version = Label(page, "Version", 22, UiTheme.Regular, new Vector2(0f, y - 50f), page.rect.width - 80f);
            version.alignment = TextAnchor.MiddleRight;
            version.color = UiTheme.InkSoft;
            version.text = string.Format(Localization.Get("#settings_version"), Application.version);
        }

        private GameObject LinkRow(RectTransform page, ref float y, string titleKey, string subKey, Action tap)
        {
            var w = page.rect.width - 80f;
            var box = Panel(page, titleKey.TrimStart('#'), 0f, y, w, 100f);
            box.color = UiTheme.RowNormal;
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            button.onClick.AddListener(() => tap());
            var title = Label(box.transform, "Title", 30, UiTheme.Bold, new Vector2(-10f, subKey != null ? 16f : 0f), w - 80f);
            title.alignment = TextAnchor.MiddleLeft;
            title.gameObject.AddComponent<LocalizedText>().SetKey(titleKey);
            if (subKey != null)
            {
                var sub = Label(box.transform, "Sub", 22, UiTheme.Regular, new Vector2(-10f, -22f), w - 80f);
                sub.alignment = TextAnchor.MiddleLeft;
                sub.color = UiTheme.InkSoft;
                sub.gameObject.AddComponent<LocalizedText>().SetKey(subKey);
            }
            var arrow = Label(box.transform, "Arrow", 40, UiTheme.Bold, new Vector2(w * 0.5f - 40f, 0f), 50f);
            arrow.text = "›";
            arrow.color = UiTheme.Warning;
            y -= 114f;
            return box.gameObject;
        }

        private static void MailSupport()
        {
            var to = Localization.Get("#link_support");
            if (string.IsNullOrEmpty(to) || !to.Contains("@")) return;
            var subject = Uri.EscapeDataString(Localization.Get("#settings_mail_subject"));
            var body = Uri.EscapeDataString($"\n\n--\nID: {PlayerId}\n{Application.version} / {SystemInfo.deviceModel} / {SystemInfo.operatingSystem}");
            Application.OpenURL($"mailto:{to}?subject={subject}&body={body}");
        }

        private static void OpenUrl(string key)
        {
            var url = Localization.Get(key);
            if (!string.IsNullOrEmpty(url) && url.StartsWith("http")) Application.OpenURL(url);
        }

        // ---- small pieces ----------------------------------------------------------------------

        /// <summary>A rounded panel (the buttons' sprite) placed by its top edge.</summary>
        private Image Panel(RectTransform parent, string name, float x, float top, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, top - height * 0.5f);
            var image = go.GetComponent<Image>();
            image.sprite = buttonSprite;
            image.type = Image.Type.Sliced;
            return image;
        }

        private static Text Label(Transform parent, string name, int size, Font font, Vector2 at, float width)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = new Vector2(width, size * 1.6f);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = UiTheme.Ink;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>A row's caption on the left: the name, and a small grey note under it.</summary>
        private static void Caption2(RectTransform row, string key, string noteKey)
        {
            var x = -row.sizeDelta.x * 0.5f + 300f;
            var title = Label(row, "Label", 30, UiTheme.Bold, new Vector2(x, 16f), 600f);
            title.alignment = TextAnchor.MiddleLeft;
            title.gameObject.AddComponent<LocalizedText>().SetKey(key);
            var note = Label(row, "Note", 21, UiTheme.Regular, new Vector2(x, -22f), 600f);
            note.alignment = TextAnchor.MiddleLeft;
            note.color = UiTheme.InkSoft;
            note.gameObject.AddComponent<LocalizedText>().SetKey(noteKey);
        }

        private void Round(RectTransform parent, Vector2 at, Color colour, Sprite glyph, Action tap)
        {
            var go = new GameObject("Round", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = new Vector2(92f, 92f);
            var image = go.GetComponent<Image>();
            image.sprite = roundSprite;
            image.color = colour;
            go.GetComponent<Button>().targetGraphic = image;
            go.GetComponent<Button>().onClick.AddListener(() => tap());
            if (glyph == null) return;
            var icon = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(go.transform, false);
            ((RectTransform)icon.transform).sizeDelta = new Vector2(54f, 54f);
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = glyph;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
        }
    }
}
