using System;
using CityBuilder.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>
    /// «Доска славы»: the banner in front of the Invasion for a player not signed in to Google Play (the user, 2026-11-28,
    /// concept A of Tools/ui/invasion_signin_concepts.py; card invasion-mode.md). The rating and its prizes need the
    /// account, so the mode waits for it: «Войти» = Google's sign-in, and on success the Invasion's hall opens; «Позже»
    /// (or a failed sign-in) = back to the choice of mode. Built by SetupProject.BuildInvasionSignInBanner.
    /// </summary>
    public class InvasionSignInBanner : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Text laterText;
        [SerializeField] private RectTransform underline;

        private Action _signedIn;

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake()
        {
            if (root != null) root.SetActive(false);
        }

        /// <summary>Puts the banner up; <paramref name="signedIn"/> runs once the player signed in through it.</summary>
        public void Show(Action signedIn)
        {
            _signedIn = signedIn;
            if (root == null) return;
            GameAnalytics.Log("inv_signin_shown");
            root.SetActive(true);
            transform.SetAsLastSibling();
            if (laterText != null && underline != null)
            {
                Canvas.ForceUpdateCanvases();
                underline.sizeDelta = new Vector2(laterText.preferredWidth, underline.sizeDelta.y);
            }
        }

        public void SignIn()
        {
            var then = _signedIn;
            Close();
            GameAnalytics.Log("inv_signin_tap");
            CloudSave.SignInNow(ok =>
            {
                GameAnalytics.Log(ok ? "inv_signin_ok" : "inv_signin_failed");
                if (ok) then?.Invoke();
            });
        }

        public void Later()
        {
            GameAnalytics.Log("inv_signin_later");
            Close();
        }

        private void Close()
        {
            _signedIn = null;
            if (root != null) root.SetActive(false);
        }
    }
}
