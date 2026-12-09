using NUnit.Framework;
using PilotCat.Core;

public class LeaderboardTests
{
    // A full board: scores 1000, 900, 800 ... 100
    static Leaderboard FullBoard()
    {
        var board = new Leaderboard();
        for (int i = 10; i >= 1; i--) board.Add("P" + i, 1, 1, i * 100);
        return board;
    }

    // Normal: scores are kept best first
    [Test]
    public void Scores_AreSortedBestFirst()
    {
        var board = new Leaderboard();
        board.Add("AAA", 1, 2, 200);
        board.Add("BBB", 3, 4, 500);
        board.Add("CCC", 0, 1, 300);
        Assert.AreEqual("BBB", board.entries[0].name);
        Assert.AreEqual("CCC", board.entries[1].name);
        Assert.AreEqual("AAA", board.entries[2].name);
    }

    // Normal: a new best score goes to 1st place and keeps its fish and kills
    [Test]
    public void NewBestScore_GoesToFirstPlace()
    {
        var board = FullBoard();
        Assert.AreEqual(0, board.Add("ACE", 7, 30, 2000));
        Assert.AreEqual(7, board.entries[0].fish);
        Assert.AreEqual(30, board.entries[0].kills);
    }

    // Boundary: a full board stays at 10 and the lowest score is deleted
    [Test]
    public void FullBoard_DeletesTheLowestScore()
    {
        var board = FullBoard();
        Assert.AreEqual(9, board.Add("NEW", 1, 1, 150));
        Assert.AreEqual(10, board.Count);
        Assert.AreEqual(150, board.entries[9].score, "the old 100 should be gone");
    }

    // Boundary: tying 10th place isn't enough, and a tie goes below the older score
    [Test]
    public void TyingTenthPlace_IsNotEnough()
    {
        var board = FullBoard();
        Assert.IsFalse(board.Qualifies(100));
        Assert.AreEqual(-1, board.Add("TIE", 1, 1, 100));
        Assert.AreEqual(10, board.Count);

        var small = new Leaderboard();
        small.Add("OLD", 1, 1, 300);
        Assert.AreEqual(1, small.Add("NEW", 1, 1, 300), "a tie goes below the score that was there first");
    }

    // Failure: zero or negative scores never go on the board
    [Test]
    public void ZeroOrNegativeScore_IsRefused()
    {
        var board = new Leaderboard();
        Assert.AreEqual(-1, board.Add("ZERO", 1, 0, 0));
        Assert.AreEqual(-1, board.Add("NEG", 1, 1, -50));
        Assert.AreEqual(0, board.Count);
    }

    // Failure: names are cut to 5, made uppercase and stripped of symbols; blank becomes DUKE
    [Test]
    public void Names_AreCleaned()
    {
        Assert.AreEqual("PILOT", Leaderboard.CleanName("pilotcat"));
        Assert.AreEqual("B1X", Leaderboard.CleanName("<b>1x"));
        Assert.AreEqual("DUKE", Leaderboard.CleanName(""));
        Assert.AreEqual("DUKE", Leaderboard.CleanName(null));
        Assert.AreEqual("DUKE", Leaderboard.CleanName("!!!"));
    }

    // Failure: a damaged save is repaired: broken entries removed, re-sorted, cut to 10
    [Test]
    public void DamagedSave_IsRepaired()
    {
        var board = new Leaderboard();
        board.entries.Add(null);
        board.entries.Add(new LeaderboardEntry("low", 1, 1, 50));
        board.entries.Add(new LeaderboardEntry("BAD", 1, 1, -5));
        for (int i = 0; i < 12; i++) board.entries.Add(new LeaderboardEntry("x" + i, -3, 2, 100 + i));

        board.Repair();

        Assert.AreEqual(10, board.Count);
        Assert.AreEqual(111, board.entries[0].score);
        Assert.AreEqual(102, board.entries[9].score);
        Assert.AreEqual(0, board.entries[0].fish, "negative fish should be fixed");
        Assert.AreEqual("X11", board.entries[0].name);
    }
}