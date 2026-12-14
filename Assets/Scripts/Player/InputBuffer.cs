using System.Collections.Generic;

namespace FinalProject.Player
{
    public sealed class InputBuffer
    {
        private readonly List<InputSample> _samples = new List<InputSample>();
        private int _head;

        public int Count => _samples.Count - _head;

        public void Add(InputSample sample)
        {
            if (Count > 0 && sample.Tick <= _samples[_samples.Count - 1].Tick)
            {
                return;
            }

            _samples.Add(sample);
        }

        public bool TryDequeue(out InputSample sample)
        {
            if (Count == 0)
            {
                sample = default;
                return false;
            }

            sample = _samples[_head++];
            CompactIfNeeded();
            return true;
        }

        public void RemoveUpTo(int tick)
        {
            while (Count > 0 && _samples[_head].Tick <= tick)
            {
                _head++;
            }

            CompactIfNeeded();
        }

        public int DiscardOldest(int keep)
        {
            var lastRemoved = -1;
            while (Count > keep)
            {
                lastRemoved = _samples[_head].Tick;
                _head++;
            }

            CompactIfNeeded();
            return lastRemoved;
        }

        public int FillRecent(InputSample[] target)
        {
            for (var index = 0; index < target.Length; index++)
            {
                target[index] = new InputSample { Tick = -1 };
            }

            var count = Count;
            if (count == 0)
            {
                return 0;
            }

            var first = count > target.Length ? count - target.Length : 0;
            var written = 0;
            for (var index = first; index < count; index++)
            {
                target[written++] = _samples[_head + index];
            }

            return written;
        }

        public void CopyPendingTo(List<InputSample> target)
        {
            target.Clear();
            for (var index = _head; index < _samples.Count; index++)
            {
                target.Add(_samples[index]);
            }
        }

        public void Clear()
        {
            _samples.Clear();
            _head = 0;
        }

        private void CompactIfNeeded()
        {
            if (_head <= 32 || _head * 2 < _samples.Count)
            {
                return;
            }

            _samples.RemoveRange(0, _head);
            _head = 0;
        }
    }
}
