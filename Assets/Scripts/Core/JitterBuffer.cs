using System;
using System.Threading;

namespace Phasmo.Core
{
    /// <summary>Bounded voice playout in packet order. Delay is in frames and Lost counts concealed gaps.</summary>
    public sealed class JitterBuffer
    {
        readonly object gate = new object();
        readonly int size, min, max, fade;
        readonly float[][] slots;
        readonly int[] tags;
        readonly float[] frame, last;
        int next, span, offset, good, gaps, delay, lost;
        bool playing, active, stretch, blend;

        public bool Active => Volatile.Read(ref active);
        public int Delay => Volatile.Read(ref delay);
        public int Lost => Volatile.Read(ref lost);

        public JitterBuffer(int frameSamples = 640, int minFrames = 2, int maxFrames = 6)
        {
            if (frameSamples < 1 || minFrames < 1 || maxFrames < minFrames || maxFrames > 8192)
                throw new ArgumentOutOfRangeException();
            size = frameSamples;
            min = minFrames;
            max = maxFrames;
            fade = Math.Max(1, size / 8);
            frame = new float[size];
            last = new float[size];
            // Power of two so slot order is continuous across ushort rollover.
            int capacity = 8;
            while (capacity < 4 * max) capacity *= 2;
            slots = new float[capacity][];
            tags = new int[capacity];
            for (int i = 0; i < capacity; i++) slots[i] = new float[size];
            Reset();
        }

        public void Reset()
        {
            lock (gate)
            {
                Stop();
                lost = 0;
            }
        }

        void Stop()
        {
            Array.Fill(tags, -1);
            playing = active = stretch = blend = false;
            good = gaps = span = 0;
            offset = size;
            delay = min;
            tail = 0;
        }

        int Slot(int seq) => seq & (slots.Length - 1);

        public void Push(ushort seq, float[] pcm)
        {
            if (pcm == null || pcm.Length != size) return;
            lock (gate)
            {
                if (!active) next = seq;
                int d = unchecked((short)(seq - next));
                if (d < 0)
                {
                    // Only move the beginning backwards before starting playout.
                    if (playing || span - d > slots.Length) return;
                    next = seq;
                    span -= d;
                    d = 0;
                }
                if (d >= slots.Length)
                {
                    Stop();
                    next = seq;
                    d = 0;
                }
                int slot = Slot(seq);
                if (tags[slot] == seq) return;
                for (int i = 0; i < size; i++)
                {
                    float v = pcm[i];
                    slots[slot][i] = v >= -1 && v <= 1 ? v : 0;
                }
                tags[slot] = seq;
                span = Math.Max(span, d + 1);
                active = true;
            }
        }

        public void Read(float[] output)
        {
            if (output == null) return;
            int at = 0;
            while (at < output.Length)
            {
                // Never wait for the producer on the audio thread.
                if (!Monitor.TryEnter(gate)) break;
                try
                {
                    if (offset == size && !Prepare()) break;
                    int count = Math.Min(size - offset, output.Length - at);
                    Array.Copy(frame, offset, output, at, count);
                    at += count;
                    offset += count;
                }
                finally { Monitor.Exit(gate); }
            }
            if (at < output.Length) Array.Clear(output, at, output.Length - at);
        }

        void Advance()
        {
            tags[Slot(next)] = -1;
            next = (next + 1) & 65535;
            if (span > 0) span--;
        }

        bool Prepare()
        {
            if (!playing)
            {
                if (!active) return false;
                // A short utterance might contain just one packet. Count elapsed
                // audio samples in Read via a silent frame instead of waiting forever.
                if (span < delay && good++ < delay - 1)
                {
                    Array.Clear(frame, 0, size);
                    offset = 0;
                    return true;
                }
                good = 0;
                playing = true;
                Array.Clear(last, 0, size);
                blend = true;
            }

            if (stretch || tags[Slot(next)] != next)
            {
                if (gaps >= 3 && span == 0) { Stop(); return false; }
                if (stretch) stretch = false;
                else
                {
                    lost++;
                    // Conceal this sequence once, then stretch without consuming another.
                    if (delay < max)
                    {
                        delay++;
                        stretch = true;
                    }
                    Advance();
                }
                good = 0;
                gaps++;
                float start = Math.Max(0, 4 - gaps) / 3f;
                for (int i = 0; i < size; i++)
                    frame[i] = last[i] * Math.Max(0, start - (i + 1f) / size / 3);
                Join();
                blend = true;
            }
            else
            {
                // After five clean seconds, take back one queued frame, smoothly.
                if (++good >= 125 && delay > min && span > 1 &&
                    tags[Slot(next + 1)] == ((next + 1) & 65535))
                {
                    Advance();
                    delay--;
                    good = 0;
                    blend = true;
                }
                Array.Copy(slots[Slot(next)], frame, size);
                if (blend) Join();
                Array.Copy(frame, last, size);
                blend = false;
                gaps = 0;
                Advance();
            }
            tail = frame[size - 1];
            offset = 0;
            return true;
        }

        float tail;
        void Join()
        {
            for (int i = 0; i < fade; i++)
                frame[i] = tail + (frame[i] - tail) * ((i + 1f) / fade);
        }
    }
}
