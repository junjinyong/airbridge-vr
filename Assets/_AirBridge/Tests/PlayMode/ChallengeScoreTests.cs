using AirBridge.Mission;
using NUnit.Framework;
using UnityEngine;

namespace AirBridge.Tests
{
    public sealed class ChallengeScoreTests
    {
        [Test]
        public void AnonymousScoresMigrateAndTiedNamesRemainDistinct()
        {
            string key="AirBridge.Test."+System.Guid.NewGuid();
            try
            {
                var bins=new int[ChallengeScore.Maximum+1];
                bins[850]=1;
                PlayerPrefs.SetString(key,"{\"counts\":["+string.Join(",",bins)+"]}");
                var board=new ChallengeLeaderboard(key);
                Assert.That(board.Name(0),Is.EqualTo("PILOT"));
                board.Submit(850);
                Assert.That(board.Rank,Is.EqualTo(1));
                Assert.That(board.CurrentSlot,Is.EqualTo(1));
                board.NameCurrent("kim123");
                board.Submit(900);
                board.NameCurrent("WWW88888");
                board.Submit(500);
                board.NameCurrent("too-long!");
                board.Submit(500);
                board.NameCurrent("FIFTH");
                board.Submit(500);
                Assert.That(board.Rank,Is.EqualTo(4));
                Assert.That(board.CurrentSlot,Is.EqualTo(-1));
                board.NameCurrent("OTHER");
                board=new ChallengeLeaderboard(key);
                CollectionAssert.AreEqual(new[]{"WWW88888","PILOT","KIM123","PILOT","FIFTH"},
                    System.Array.ConvertAll(new[]{0,1,2,3,4},board.Name));
                board.Clear();
                board.Submit(500);
                Assert.That(board.Name(0),Is.EqualTo("PILOT"));
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }

        [Test]
        public void LocalRankingSurvivesReloadAndClear()
        {
            string key="AirBridge.Test."+System.Guid.NewGuid();
            var board=new ChallengeLeaderboard(key);
            try
            {
                board.Submit(780);
                Assert.That(board.Record);
                board.Submit(780);
                Assert.False(board.Record);
                Assert.That(board.Rank,Is.EqualTo(1));
                foreach (int points in new[]{604,990,500,620,600,190}) board.Submit(points);
                Assert.That(board.Rank,Is.EqualTo(8));
                board=new ChallengeLeaderboard(key);
                CollectionAssert.AreEqual(new[]{990,780,780,620,604},System.Array.ConvertAll(new[]{0,1,2,3,4},board.Entry));
                board.Submit(995);
                Assert.That(board.Record);
                Assert.That(board.Rank,Is.EqualTo(1));
            }
            finally { board.Clear(); }
            Assert.That(new ChallengeLeaderboard(key).Entry(0),Is.EqualTo(-1));
        }

        [Test]
        public void BoundaryScores()
        {
            Assert.That(new ChallengeScore(100,80,0,0).Total,Is.EqualTo(1000));
            Assert.That(new ChallengeScore(0,195,10,2).Total,Is.Zero);
            Assert.That(new ChallengeScore(76,110,4,1).Total,Is.EqualTo(700));
            Assert.That(new ChallengeScore(0,180,0,0).Speed,Is.Zero);
            Assert.That(new ChallengeScore(0,81,0,0).Speed,Is.EqualTo(198));
            foreach (var (d,points) in new[]{(2f,300),(2.01f,230),(5f,230),(5.01f,150),(8f,150),(8.01f,70),(12f,70),(12.01f,0)})
                Assert.That(ChallengeScore.LandingPoints(d),Is.EqualTo(points));
            foreach (var (points,stars) in new[]{(0,1),(599,1),(600,2),(849,2),(850,3),(1000,3)})
                Assert.That(ChallengeScore.StarsFor(points),Is.EqualTo(stars));
        }

        [Test]
        public void PickupSweepsTheWholeFrame()
        {
            Assert.That(CoinCourse.WithinReach(Vector3.back*12, Vector3.forward*12,Vector3.right*2));
            Assert.False(CoinCourse.WithinReach(Vector3.back*12, Vector3.forward*12,Vector3.right*3));
            Assert.False(CoinCourse.WithinReach(Vector3.zero,Vector3.zero,Vector3.forward*3));
        }
    }
}
