using UnityEngine;

namespace AirBridge.Mission
{
    internal readonly struct ChallengeScore
    {
        internal const int CoinCount = 100, CoinPoints = 5, CrashPenalty = 50, Maximum = 1000;
        internal const int FastSeconds = 80, TimeCap = 200, TimeLoss = 2;
        internal const int TwoStars = 600, ThreeStars = 850;
        internal const float Gold = 2, Green = 5, Blue = 8, Radius = 12;
        internal readonly int Coins, Crashes;
        internal readonly float Seconds, Distance;
        internal int Collection => Coins * CoinPoints;
        internal int Speed => Mathf.Clamp(Mathf.RoundToInt(TimeCap-(Seconds-FastSeconds)*TimeLoss),0,TimeCap);
        internal int Precision => LandingPoints(Distance);
        internal int Penalty => CrashPenalty * Crashes;
        internal int Total => Mathf.Clamp(Collection+Speed+Precision-Penalty,0,Maximum);
        internal int Stars => StarsFor(Total);
        internal static int StarsFor(int score) => score>=ThreeStars ? 3 : score>=TwoStars ? 2 : 1;

        internal static int LandingPoints(float distance) => distance <= Gold ? 300 : distance <= Green ? 230 :
            distance <= Blue ? 150 : distance <= Radius ? 70 : 0;

        internal ChallengeScore(int coins, float time, float distance, int crashes)
        {
            Coins = coins;
            Seconds = time;
            Distance = distance;
            Crashes = crashes;
        }
    }
}
