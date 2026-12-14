using System;
using System.Text;
using UnityEngine;

namespace FinalProject.Network
{
    [Serializable]
    public sealed class ConnectionPayload
    {
        public const int CurrentVersion = 1;

        public int protocolVersion = CurrentVersion;
        public string displayName = string.Empty;
        public string playerId = string.Empty;

        public byte[] ToBytes()
        {
            return Encoding.UTF8.GetBytes(JsonUtility.ToJson(this));
        }

        public static ConnectionPayload FromBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<ConnectionPayload>(Encoding.UTF8.GetString(bytes));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ConnectionPayload] Could not parse payload: " + exception.Message);
                return null;
            }
        }
    }
}
