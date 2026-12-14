using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace FinalProject.Infrastructure
{
    public sealed class UgsAuthService
    {
        public static UgsAuthService Instance { get; } = new UgsAuthService();

        private Task _signInTask;

        public bool IsInitialized { get; private set; }
        public string Profile { get; private set; } = "default";

        public bool IsSignedIn
        {
            get
            {
                try
                {
                    return AuthenticationService.Instance.IsSignedIn;
                }
                catch (ServicesInitializationException)
                {
                    return false;
                }
            }
        }

        public string PlayerId
        {
            get
            {
                try
                {
                    return AuthenticationService.Instance.PlayerId;
                }
                catch (ServicesInitializationException)
                {
                    return string.Empty;
                }
            }
        }

        public Task InitializeAndSignInAsync(string profile)
        {
            if (_signInTask == null || _signInTask.IsFaulted || _signInTask.IsCanceled)
            {
                _signInTask = InitializeAndSignInInternalAsync(profile);
            }

            return _signInTask;
        }

        private async Task InitializeAndSignInInternalAsync(string profile)
        {
            Profile = NormalizeProfile(profile);

            if (!IsInitialized)
            {
                await UnityServices.InitializeAsync();
                IsInitialized = true;
            }

            if (AuthenticationService.Instance.IsSignedIn)
            {
                Debug.Log($"[UgsAuth] Already signed in as {AuthenticationService.Instance.PlayerId}.");
                return;
            }

            AuthenticationService.Instance.SwitchProfile(Profile);
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

            Debug.Log($"[UgsAuth] Signed in anonymously. Profile={Profile} PlayerId={AuthenticationService.Instance.PlayerId}");
        }

        public static string NormalizeProfile(string profile)
        {
            if (string.IsNullOrWhiteSpace(profile))
            {
                return "default";
            }

            var builder = new StringBuilder(profile.Length);
            foreach (var character in profile.Trim())
            {
                var valid = char.IsLetterOrDigit(character) || character == '-' || character == '_';
                if (valid)
                {
                    builder.Append(character);
                }

                if (builder.Length == 30)
                {
                    break;
                }
            }

            return builder.Length > 0 ? builder.ToString() : "default";
        }
    }
}
