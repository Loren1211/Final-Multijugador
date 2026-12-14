using System;
using Unity.Netcode;
using UnityEngine;

namespace FinalProject.Player
{
    [Serializable]
    public struct InputSample : INetworkSerializable
    {
        public int Tick;
        public Vector2 Move;
        public bool Jump;

        public float Speed;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Tick);
            serializer.SerializeValue(ref Move);
            serializer.SerializeValue(ref Jump);
            serializer.SerializeValue(ref Speed);
        }
    }
}
