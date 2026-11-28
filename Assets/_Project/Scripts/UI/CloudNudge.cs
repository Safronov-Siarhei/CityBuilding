using System.Collections;
using CityBuilder.Core;
using UnityEngine;

namespace CityBuilder.UI
{
    /// <summary>
    /// The «not signed in» warning after a purchase (the user, 2026-11-28; Design/RELEASE_PLAN.md «CLOUD SIGN-IN UI» (1)):
    /// crystals bought (crystals_*, sale_crystals_*, piggy_*) while the cloud exists but the player is not signed in to
    /// Play Games live only on this phone. A moment after the purchase a window says so: «Войти» (Google's sign-in, then
    /// the cloud read) or «Позже». Not for the Crystal Mine and «Свобода песочницы»: Google Play gives those back by
    /// itself. Not when the player turned the cloud off in the settings (their choice).
    /// </summary>
    public static class CloudNudge
    {
        private const float Delay = 1.5f;   // the shop's «bought» first

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            Store.Granted -= OnGranted;
            Store.Granted += OnGranted;
        }

        /// <summary>The warning is due for this product now.</summary>
        public static bool Due(string id) =>
            !Store.IsMine(id) && id != Store.Freedom && CloudSave.Available && CloudSave.Enabled && !CloudSave.SignedIn;

        private static void OnGranted(string id)
        {
            if (!Due(id)) return;
            var go = new GameObject("CloudNudge") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>().StartCoroutine(Later(go));
        }

        private static IEnumerator Later(GameObject host)
        {
            yield return new WaitForSecondsRealtime(Delay);
            if (!CloudSave.SignedIn) Show();
            Object.Destroy(host);
        }

        public static Canvas Show() =>
            SimpleDialog.Show("#cloud_nudge_title", "#cloud_nudge_body",
                new[]
                {
                    new SimpleDialog.Choice("#settings_sign_in", true, () => CloudSave.SignInNow(null)),
                    new SimpleDialog.Choice("#cloud_nudge_later", false, null),
                },
                height: 480f);

        private sealed class Runner : MonoBehaviour { }
    }
}
