using System;
using System.Collections.Generic;
using Music.Common;

namespace Music.Grammar {
    public class Grammar {
        private class Rule {
            public float Calm;
            public float Danger;
            public string[] Symbols;
        }

        private readonly Dictionary<string, List<Rule>> rules = new Dictionary<string, List<Rule>>();
        private readonly Stack<string> stack = new Stack<string>();
        private readonly string start;
        private readonly Random random;

        public Grammar(string start, Random random) {
            this.start = start;
            this.random = random;
        }

        public void Add(string symbol, float calm, float danger, string production) {
            if (!rules.ContainsKey(symbol)) rules[symbol] = new List<Rule>();
            rules[symbol].Add(new Rule { Calm = calm, Danger = danger, Symbols = production.Split(' ') });
        }

        public string NextTerminal(float tension) {
            for (int step = 0; step < 1000; step++) {
                if (stack.Count == 0) stack.Push(start);

                string symbol = stack.Pop();
                if (!rules.TryGetValue(symbol, out List<Rule> options)) return symbol;

                var weights = new float[options.Count];
                for (int i = 0; i < options.Count; i++)
                    weights[i] = options[i].Calm * (1f - tension) + options[i].Danger * tension;

                Rule rule = options[MusicTheory.PickWeighted(weights, random)];
                for (int i = rule.Symbols.Length - 1; i >= 0; i--)
                    stack.Push(rule.Symbols[i]);
            }

            throw new InvalidOperationException("Grammar does not reach a terminal symbol");
        }
    }
}