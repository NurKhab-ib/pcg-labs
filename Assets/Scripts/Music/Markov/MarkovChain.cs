using System;
using Music.Common;

namespace Music.Markov {
    public class MarkovChain {
        private readonly float[,] weights;
        private readonly int size;

        public MarkovChain(int size) {
            this.size = size;
            weights = new float[size, size];
        }

        public MarkovChain(float[][] rows) : this(rows.Length) {
            for (int from = 0; from < size; from++)
            for (int to = 0; to < size; to++)
                weights[from, to] = rows[from][to];
        }

        public void Add(int from, int to, float value) {
            weights[from, to] += value;
        }

        public static MarkovChain Blend(MarkovChain calm, MarkovChain danger, float tension) {
            var result = new MarkovChain(calm.size);
            for (int from = 0; from < calm.size; from++)
            for (int to = 0; to < calm.size; to++)
                result.weights[from, to] = calm.weights[from, to] * (1f - tension) + danger.weights[from, to] * tension;
            return result;
        }

        public int Next(int current, Random random, Func<int, float> bias = null) {
            var options = new float[size];
            float total = 0f;
            for (int next = 0; next < size; next++) {
                options[next] = weights[current, next] * (bias == null ? 1f : bias(next));
                total += options[next];
            }

            return total > 0f ? MusicTheory.PickWeighted(options, random) : current;
        }
    }
}