using System;
using UnityEngine;

namespace AirBridge.Mission
{
    // A bounded tally allows an exact rank even below fifth place. Equal scores share a rank.
    internal sealed class ChallengeLeaderboard
    {
        internal const int Capacity = 5;
        internal const int NameLimit = 8;
        internal const string Anonymous = "PILOT";
        private const int Bins = ChallengeScore.Maximum+1;
        [Serializable] private sealed class History
        {
            public int[] counts = new int[Bins];
            // The existing v1 tally still supplies ranks outside the five displayed slots.
            public string[] names = new string[Capacity];
        }
        private readonly string key;
        private History history = new();
        private readonly int[] top = new int[Capacity];

        internal int Flights { get; private set; }
        internal int Rank { get; private set; }
        internal bool Record { get; private set; }
        internal int CurrentSlot { get; private set; } = -1;
        // Competition rank counts higher scores. Names also have to fit behind earlier ties.
        internal bool TiedOutsideBoard => Rank>0 && Rank<=Capacity && CurrentSlot<0;
        internal int Entry(int index) => top[index];
        internal string Name(int index) => history.names[index];

        internal static bool Allowed(char c) => c is >= 'A' and <= 'Z' or >= '0' and <= '9';

        internal ChallengeLeaderboard(string key = "AirBridge.Challenge.v1")
        {
            this.key = key;
            if (PlayerPrefs.HasKey(key))
            {
                try
                {
                    var saved = JsonUtility.FromJson<History>(PlayerPrefs.GetString(key));
                    if (saved?.counts?.Length==Bins && Array.TrueForAll(saved.counts,n=>n>=0))
                        history = saved;
                }
                catch (ArgumentException) { /* Unreadable local data must not block a flight. */ }
            }
            if (history.names?.Length!=Capacity) history.names=new string[Capacity];
            for (int i=0;i<Capacity;i++)
            {
                var name=history.names[i];
                if (string.IsNullOrEmpty(name) || name.Length>NameLimit || !Array.TrueForAll(name.ToCharArray(),Allowed))
                    history.names[i]=Anonymous;
            }
            foreach (int count in history.counts) Flights+=count;
            Refresh();
        }

        private void Refresh()
        {
            Array.Fill(top,-1);
            int slot=0;
            for (int score=Bins-1;score>=0 && slot<Capacity;score--)
                for (int n=0;n<history.counts[score] && slot<Capacity;n++) top[slot++]=score;
        }

        internal void Submit(int score)
        {
            Record = score>top[0];
            Rank = 1;
            for (int higher=score+1;higher<Bins;higher++) Rank+=history.counts[higher];
            // Earlier flights keep their rows in a tie, including at the cutoff.
            int slot = Rank-1+history.counts[score];
            CurrentSlot = slot<Capacity ? slot : -1;
            if (CurrentSlot>=0)
            {
                for (int i=Capacity-1;i>slot;i--) history.names[i]=history.names[i-1];
                history.names[slot]=Anonymous;
            }
            history.counts[score]++;
            Flights++;
            Refresh();
            Save();
        }

        internal void NameCurrent(string name)
        {
            if (CurrentSlot<0 || string.IsNullOrEmpty(name) || name.Length>NameLimit) return;
            name=name.ToUpperInvariant();
            foreach (char c in name) if (!Allowed(c)) return;
            history.names[CurrentSlot]=name;
            Save();
        }

        private void Save()
        {
            PlayerPrefs.SetString(key,JsonUtility.ToJson(history));
            PlayerPrefs.Save();
        }

        internal void Clear()
        {
            Flights = Rank = 0;
            Record = false;
            CurrentSlot = -1;
            history = new History();
            Refresh();
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
